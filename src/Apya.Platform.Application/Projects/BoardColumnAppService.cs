using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Permissions;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Tasks;

namespace Apya.Platform.Projects;

/// <summary>Faz 2: Configure edilebilir kanban — kolon CRUD + sıralama + varsayılan seed.</summary>
[Authorize(PlatformPermissions.Projects.Default)]
public class BoardColumnAppService : PlatformAppService, IBoardColumnAppService
{
    private readonly IRepository<BoardColumn, Guid> _columnRepository;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly IRepository<Project, Guid> _projectRepository;
    private readonly TaskManager _taskManager;

    public BoardColumnAppService(
        IRepository<BoardColumn, Guid> columnRepository,
        IRepository<TaskItem, Guid> taskRepository,
        IRepository<Project, Guid> projectRepository,
        TaskManager taskManager)
    {
        _taskManager = taskManager;
        _projectRepository = projectRepository;
        _columnRepository = columnRepository;
        _taskRepository = taskRepository;
    }

    public async Task<List<BoardColumnDto>> GetListByProjectAsync(Guid projectId)
    {
        var cols = await _columnRepository.GetListAsync(c => c.ProjectId == projectId);
        if (cols.Count == 0)
        {
            // Bu OKUMA ucu ilk çağrıda dört varsayılan sütun YAZAR; proje doğrulanmadığında
            // herhangi bir kimlik için (başka kiracının projesi, uydurma kimlik) satır doğuyordu.
            await EnsureProjectExistsAsync(projectId);
            cols = await SeedDefaultsAsync(projectId);
        }
        return cols.OrderBy(c => c.Order).Select(ToDto).ToList();
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<BoardColumnDto> CreateAsync(CreateBoardColumnDto input)
    {
        await EnsureProjectExistsAsync(input.ProjectId);

        var existing = await _columnRepository.GetListAsync(c => c.ProjectId == input.ProjectId);
        var nextOrder = existing.Count == 0 ? 0 : existing.Max(c => c.Order) + 1;

        // Özel kolon her zaman bir temel duruma bağlıdır (raporlar/ilerleme onu sayar);
        // seçilmediyse Sürüyor.
        var col = new BoardColumn(
            GuidGenerator.Create(), input.ProjectId, input.Name, nextOrder,
            input.ColorClass, statusValue: input.StatusValue ?? (int)Apya.Platform.Tasks.TaskStatus.InProgress,
            isSystem: false, CurrentTenant.Id);

        await _columnRepository.InsertAsync(col, autoSave: true);
        return ToDto(col);
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<BoardColumnDto> UpdateAsync(Guid id, UpdateBoardColumnDto input)
    {
        var col = await _columnRepository.GetAsync(id);
        col.Update(input.Name, input.ColorClass, input.WipLimit);
        await _columnRepository.UpdateAsync(col, autoSave: true);
        return ToDto(col);
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task DeleteAsync(Guid id)
    {
        var col = await _columnRepository.GetAsync(id);
        if (col.IsSystem)
        {
            throw new UserFriendlyException("Varsayılan kolonlar silinemez.");
        }

        // Özel kolondaki görevleri kolon bağından kopar → Status'a göre varsayılan kolona döner.
        var tasks = await _taskRepository.GetListAsync(t => t.BoardColumnId == id);
        foreach (var t in tasks)
        {
            t.MoveToColumn(null);
            await _taskRepository.UpdateAsync(t);
        }

        await _columnRepository.DeleteAsync(col, autoSave: true);
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task ReorderAsync(Guid projectId, List<Guid> orderedColumnIds)
    {
        var cols = await _columnRepository.GetListAsync(c => c.ProjectId == projectId);
        for (var i = 0; i < orderedColumnIds.Count; i++)
        {
            var col = cols.FirstOrDefault(c => c.Id == orderedColumnIds[i]);
            if (col != null)
            {
                col.SetOrder(i);
                await _columnRepository.UpdateAsync(col);
            }
        }
    }

    [Authorize(PlatformPermissions.Tasks.ChangeStatus)]
    public async Task MoveTaskToColumnAsync(Guid taskId, Guid columnId)
    {
        var col = await _columnRepository.GetAsync(columnId);
        var task = await _taskRepository.GetAsync(taskId);

        // Bürünme oturumu gizli göreve hiçbir koşulda dokunamaz (APYA-22). Aşağıdaki sahiplik
        // kuralı bürünülen kullanıcının kendisi için "evet" der; görev listesindeki kapı
        // (TaskAppService.EnsureTaskPrivacyAllowedAsync) burada da aranır.
        if (task.IsPrivate
            && CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null)
        {
            throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskViewImpersonationDenied);
        }

        // Görevi değiştiren diğer uçlarla aynı sahiplik kuralı (TaskAppService.EnsureCanMutateTaskAsync):
        // oluşturan ya da atanan; değilse ekip yöneticisi. Kanbanın özel kolon yolu bunu atlıyordu.
        if (!task.IsOwnedBy(CurrentUser.Id)
            && !await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam))
        {
            throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskUpdateDenied);
        }

        // Kolonlar projeye ait: başka projenin kolonuna bağlanan kart o projenin
        // panosunda hayalet olurdu (genel panoda kartlar projelere yayılıyor).
        if (col.ProjectId != task.ProjectId)
        {
            throw new BusinessException("Apya:BoardColumn:CrossProjectMove");
        }

        // Faz 3 · Kapalı projenin panosunda kart taşınmaz.
        await LazyServiceProvider.LazyGetRequiredService<ProjectManager>().EnsureOpenAsync(task.ProjectId);

        // HER kolon Status'u kendi temel durumuna çeker; ayrım kolon bağında:
        // sistem kolonunda bağ TEMİZLENİR (kart durum kolonunda yaşar), özel
        // kolonda KORUNUR (kart kolonda durur, durumu da hizalanır).
        // Clock.Now ŞART: Done'a taşınınca CompletedDate dolsun (yoksa null kalır).
        var before = TaskChangeSnapshot.Of(task); // N-03
        task.ChangeStatus((Apya.Platform.Tasks.TaskStatus)col.GetEffectiveStatusValue(), Clock.Now);
        task.MoveToColumn(col.IsSystem ? (Guid?)null : columnId);

        await _taskRepository.UpdateAsync(task, autoSave: true);

        // N-03 · Panoda sütun taşıması durumu değiştirir; eskiden bildirimsizdi (durum ucundan farklı olarak).
        await _taskManager.PublishChangesAsync(task, before, CurrentUser.Id,
            TaskPersonName.Of(CurrentUser.Name, CurrentUser.SurName, CurrentUser.UserName));
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<BoardColumnDto> SetStatusMappingAsync(Guid id, SetStatusMappingDto input)
    {
        var col = await _columnRepository.GetAsync(id);
        if (col.IsSystem)
        {
            throw new UserFriendlyException("Sistem kolonunun temsil ettiği durum değiştirilemez.");
        }

        // Faz 3 · Mevcut kartlara uygulanacaksa görev durumunu değiştirmenin kapısı burada da
        // geçerli — eşleme kaydedilmeden ÖNCE: durum değiştirme izni ve açık proje.
        if (input.ApplyToExistingTasks)
        {
            await AuthorizationService.CheckAsync(PlatformPermissions.Tasks.ChangeStatus);
            await LazyServiceProvider.LazyGetRequiredService<ProjectManager>().EnsureOpenAsync(col.ProjectId);
        }

        col.SetStatusValue(input.StatusValue);
        await _columnRepository.UpdateAsync(col, autoSave: true);

        // Eşleme varsayılan olarak yalnız BUNDAN SONRA taşınan kartlara uygulanır;
        // kullanıcı isterse kolonda hâlihazırda duranları da hizalar.
        if (input.ApplyToExistingTasks)
        {
            // İptal edilmiş görev dokunulmaz (iptalden yalnız geri alma ile çıkılır); her değişiklik
            // pano sürüklemesindeki gibi bildirim yayınlar.
            var actorName = TaskPersonName.Of(CurrentUser.Name, CurrentUser.SurName, CurrentUser.UserName);
            var tasks = await _taskRepository.GetListAsync(t => t.BoardColumnId == id);
            foreach (var t in tasks.Where(t => t.Status != Apya.Platform.Tasks.TaskStatus.Cancelled))
            {
                var before = TaskChangeSnapshot.Of(t);
                t.ChangeStatus((Apya.Platform.Tasks.TaskStatus)col.GetEffectiveStatusValue(), Clock.Now);
                await _taskRepository.UpdateAsync(t, autoSave: true);
                await _taskManager.PublishChangesAsync(t, before, CurrentUser.Id, actorName);
            }
        }

        return ToDto(col);
    }

    /// <summary>
    /// Proje çağırandan gelen bir kimliktir ve hiç okunmuyordu. Kiracı yalnız kendi projesini
    /// görür; host, okuma tarafıyla aynı kapsamda kiracı projelerini de açar. Görünmeyen ya da
    /// var olmayan proje "bulunamadı" sayılır.
    /// </summary>
    private async Task EnsureProjectExistsAsync(Guid projectId)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            await _projectRepository.GetAsync(projectId);
        }
    }

    private async Task<List<BoardColumn>> SeedDefaultsAsync(Guid projectId)
    {
        // Mevcut 4 sabit kanban kolonu (TaskStatus 1-4). Cancelled(0) board'da gösterilmiyor.
        var defaults = new (string name, int status, string color)[]
        {
            ("Yapılacak", 1, "secondary"),
            ("Sürüyor",   2, "warning"),
            ("Testte",    3, "info"),
            ("Tamamlandı", 4, "success"),
        };

        var list = new List<BoardColumn>();
        var order = 0;
        foreach (var d in defaults)
        {
            var col = new BoardColumn(
                GuidGenerator.Create(), projectId, d.name, order++,
                d.color, d.status, isSystem: true, CurrentTenant.Id);
            await _columnRepository.InsertAsync(col, autoSave: true);
            list.Add(col);
        }
        return list;
    }

    private static BoardColumnDto ToDto(BoardColumn c) => new()
    {
        Id = c.Id,
        ProjectId = c.ProjectId,
        Name = c.Name,
        ColorClass = c.ColorClass,
        Order = c.Order,
        // Özel kolonda eşlemesiz eski kayıt da temel durumuyla (Sürüyor) döner —
        // istemciler "durumu değiştirmez" diye bir hâl bilmez.
        StatusValue = c.IsSystem ? c.StatusValue : c.GetEffectiveStatusValue(),
        IsSystem = c.IsSystem,
        WipLimit = c.WipLimit
    };
}
