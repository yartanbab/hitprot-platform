using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Apya.Platform.Features;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Apya.Platform.Permissions;
using Apya.Platform.Tasks;
using Apya.Platform.Tenants;
using Apya.Platform.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Apya.Platform.Application.Projects;

// SEC-013: Çıplak [Authorize] otomatik API'de (/api/app/project) Projects.Default'ı atlıyordu —
// sayfa uyguluyor ama API izinsiz kiracı kullanıcısına proje listeleme/oluşturma/güncelleme veriyordu.
[Authorize(PlatformPermissions.Projects.Default)]
public class ProjectAppService :
    CrudAppService<
        Project,
        ProjectDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateProjectDto>,
    IProjectAppService
{
    private readonly ProjectManager _projectManager;
    private readonly IRepository<ProjectAttachment, Guid> _projectAttachmentRepository;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly TaskManager _taskManager;
    private readonly IRepository<TaskTimeLog, Guid> _timeLogRepository;
    private readonly IRepository<Customer, Guid> _customerRepository;
    private readonly ITenantStore _tenantStore;
    private readonly IRepository<Volo.Abp.TenantManagement.Tenant, Guid> _tenantRepository;
    private readonly IFeatureChecker _featureChecker;
    private readonly ProjectCategoryStore _categoryStore;
    private readonly IRepository<Apya.Platform.Expenses.Expense, Guid> _expenseRepository;
    private readonly IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid> _budgetLineRepository;

    public ProjectAppService(
        IRepository<Project, Guid> repository,
        ProjectManager projectManager,
        IRepository<ProjectAttachment, Guid> projectAttachmentRepository,
        IRepository<TaskItem, Guid> taskRepository,
        TaskManager taskManager,
        IRepository<TaskTimeLog, Guid> timeLogRepository,
        IRepository<Customer, Guid> customerRepository,
        ITenantStore tenantStore,
        IRepository<Volo.Abp.TenantManagement.Tenant, Guid> tenantRepository,
        IFeatureChecker featureChecker,
        ProjectCategoryStore categoryStore,
        IRepository<Apya.Platform.Expenses.Expense, Guid> expenseRepository,
        IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid> budgetLineRepository)
        : base(repository)
    {
        _expenseRepository = expenseRepository;
        _budgetLineRepository = budgetLineRepository;
        _projectManager = projectManager;
        _projectAttachmentRepository = projectAttachmentRepository;
        _taskRepository = taskRepository;
        _taskManager = taskManager;
        _timeLogRepository = timeLogRepository;
        _customerRepository = customerRepository;
        _tenantStore = tenantStore;
        _tenantRepository = tenantRepository;
        _featureChecker = featureChecker;
        _categoryStore = categoryStore;
    }

    // --- CREATE ---
    // SEC: CrudAppService'in CreatePolicyName'i set edilmediği ve override CheckCreatePolicyAsync'i
    // çağırmadığı için oluşturma yalnız Projects.Default'a bakıyordu — izin açıkça bağlandı.
    [Authorize(PlatformPermissions.Projects.Create)]
    public override async Task<ProjectDto> CreateAsync(CreateProjectDto input)
    {
        // Paket kotası: tenant'ın MaxProjects limitini aşması engellenir (host'a uygulanmaz).
        if (CurrentTenant.Id.HasValue)
        {
            var maxProjects = await _featureChecker.GetAsync<int>(PlatformFeatures.MaxProjects);
            var currentCount = await Repository.GetCountAsync();
            if (currentCount >= maxProjects)
            {
                throw new BusinessException(PackageQuotaErrorCodes.MaxProjectsReached)
                    .WithData("Max", maxProjects);
            }
        }

        var overrideTenantId = CurrentTenant.Id == null ? input.TenantId : null;

        // Proje kodu hedef kiracıda benzersiz olmalı. Veritabanında tekil indeks de var (CNV-07);
        // buradaki ön denetim kullanıcıya okunur bir hata vermek için — indeks yalnız yarışı kapatır,
        // formdaki canlı uyarı tek başına yeterli değil.
        var targetTenantId = overrideTenantId ?? CurrentTenant.Id;
        if (await IsCodeTakenAsync(input.Code, targetTenantId))
        {
            throw new BusinessException(PlatformDomainErrorCodes.ProjectCodeAlreadyExists)
                .WithData("Code", input.Code);
        }

        // PRJ-06: bütçe yetkisi oluşturmada da uygulanır (bkz. ProjectUpdateGuard).
        var budget = ProjectUpdateGuard.ResolveForCreate(
            input,
            canEditBudget: await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget));

        var project = await _projectManager.CreateAsync(
            input.GrantId,
            input.Name,
            input.Code,
            input.Description ?? "",
            budget.TotalBudget,
            budget.HourlyRate,
            input.Currency,
            input.Purpose,
            input.TargetAudience,
            input.Activities,
            input.StartDate,
            input.EndDate,
            input.CustomerId,
            await ResolveCategoryIdAsync(input.CategoryId, targetTenantId),
            overrideTenantId: overrideTenantId
        );

        // autoSave: "Yeni Proje" sayfası CreateAsync'i ve hemen ardından AddAttachmentAsync'i
        // AYNI dış UoW içinde çağırıyor. Flush olmadan AddAttachmentAsync'teki GetAsync
        // projeyi DB'de bulamıyor → EntityNotFound (404, "kayıt bulunamadı"). İşlem yine
        // sayfanın transaction'ı içinde; ek düşerse proje de geri alınır.
        await Repository.InsertAsync(project, autoSave: true);

        if (input.AddTemplateTasks)
        {
            await CreateTemplateTasksAsync(project, targetTenantId);
        }

        return ObjectMapper.Map<Project, ProjectDto>(project);
    }

    /// <summary>
    /// Kategori adını/ikonunu DTO'ya basar. Kategori silinmiş ya da görünmüyorsa
    /// alanlar boş bırakılır — UI kapak görseli yoksa varsayılan ikona düşer.
    /// </summary>
    private static void ApplyCategory(ProjectDto dto, Dictionary<Guid, ProjectCategoryDefinition> map)
    {
        if (!map.TryGetValue(dto.CategoryId, out var category))
        {
            return;
        }

        dto.CategoryName = category.Name;
        dto.CategoryIcon = category.Icon;
        dto.CategoryTone = category.Tone;
        dto.CategorySystemKey = category.SystemKey;
    }

    /// <summary>
    /// Gelen kategori Id'sini doğrular. Boş gelirse ya da hedef kiracıda seçilebilir
    /// değilse "Diğer / Genel" sistem kategorisine düşer — böylece başka kiracının
    /// kategorisi Id tahminiyle projeye iliştirilemez.
    ///
    /// <paramref name="currentCategoryId"/> güncellemede geçilir: projenin ZATEN sahip
    /// olduğu kategori bu arada pasife alınmış ya da gizlenmiş olabilir. O durumda
    /// kullanıcı kategoriye hiç dokunmadan kaydetse bile kategori sessizce sıfırlanırdı;
    /// mevcut değer bu yüzden her zaman geçerli sayılır.
    /// </summary>
    private async Task<Guid> ResolveCategoryIdAsync(
        Guid? categoryId, Guid? targetTenantId, Guid? currentCategoryId = null)
    {
        if (!categoryId.HasValue || categoryId.Value == Guid.Empty)
        {
            return currentCategoryId ?? ProjectCategoryConsts.SystemIds.Other;
        }

        if (categoryId == currentCategoryId)
        {
            return categoryId.Value;
        }

        using (CurrentTenant.Change(targetTenantId))
        {
            var category = await _categoryStore.FindAsync(categoryId.Value);
            return category == null ? ProjectCategoryConsts.SystemIds.Other : category.Id;
        }
    }

    /// <summary>
    /// Kategorinin hazır görev takvimini projeyle AYNI iş biriminde kurar —
    /// AppService metodu tek UoW'da sarılı olduğu için proje ve görevler birlikte
    /// commit olur, biri düşerse ikisi de yazılmaz.
    /// </summary>
    private async Task CreateTemplateTasksAsync(Project project, Guid? targetTenantId)
    {
        // Şablon, kategori TANIMINDAKİ davranış anahtarına bağlıdır; kullanıcının
        // kendi eklediği kategoride anahtar null olur ve şablon kurulmaz.
        ProjectCategory? systemKey;
        using (CurrentTenant.Change(targetTenantId))
        {
            systemKey = await _categoryStore.GetSystemKeyAsync(project.CategoryId);
        }

        var items = ProjectTaskTemplate.For(systemKey);
        if (items.Count == 0)
        {
            return;
        }

        var start = project.StartDate ?? Clock.Now;
        var end = project.EndDate ?? start;

        using (CurrentTenant.Change(targetTenantId))
        {
            foreach (var item in items)
            {
                var task = new TaskItem(
                    GuidGenerator.Create(),
                    item.Title,
                    projectId: project.Id,
                    startDate: start,
                    dueDate: ProjectTaskTemplate.DueDateFor(item, start, end),
                    tenantId: targetTenantId,
                    now: Clock.Now
                );

                // Kaydedilmemiş insert'leri GetNextNumberAsync UoW üzerinden sayar.
                task.AssignNumber(await _taskManager.GetNextNumberAsync());
                await _taskRepository.InsertAsync(task);
            }
        }
    }

    // --- UPDATE --- domain metodu üzerinden; AutoMapper direct mapping yok
    // SEC: CreateAsync ile aynı boşluk — güncelleme de Projects.Default ile yapılabiliyordu.
    [Authorize(PlatformPermissions.Projects.Edit)]
    public override async Task<ProjectDto> UpdateAsync(Guid id, CreateProjectDto input)
    {
        // GetAccessibleProjectAsync: host, listede gördüğü kiracı projesini
        // düzenleyebilmeli. Düz Repository.GetAsync ile kaydetme 404 veriyordu.
        var project = await GetAccessibleProjectAsync(id);

        // 🔴 PRJ-02: Bağlar ve bütçe artık SUNUCUDA korunuyor (bkz. ProjectUpdateGuard).
        // Koruma eskiden yalnız Projects/Edit sayfasındaydı; bu uç otomatik API'de de
        // yayında olduğu için sayfayı atlayan her çağrı bağı koparabiliyor, bütçe yetkisi
        // olmayan kullanıcı bütçeyi yazabiliyordu.
        var guarded = ProjectUpdateGuard.Resolve(
            project, input,
            canEditBudget: await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget));

        project.Update(
            input.Name,
            input.Code,
            input.Description ?? "",
            guarded.GrantId,
            guarded.CustomerId,
            await ResolveCategoryIdAsync(input.CategoryId, project.TenantId, project.CategoryId),
            guarded.TotalBudget,
            guarded.HourlyRate,
            guarded.Currency,
            input.Purpose,
            input.TargetAudience,
            input.Activities,
            input.StartDate,
            input.EndDate
        );

        await Repository.UpdateAsync(project);

        return ObjectMapper.Map<Project, ProjectDto>(project);
    }

    // --- LIST ---
    public override async Task<PagedResultDto<ProjectDto>> GetListAsync(PagedAndSortedResultRequestDto input)
    {
        try
        {
            using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
            {
                var sorting = NormalizeSorting(input.Sorting);

                var queryable = await Repository.GetQueryableAsync();
                if (CurrentTenant.Id == null)
                {
                    // D-2 · Kiracı süzgeci kapalıyken silinmiş kiracıların projeleri de gelir ("Bilinmeyen
                    // Müşteri" ve şişen sayaçlar). Kiracı deposu silinmişleri zaten dışarıda bırakır.
                    var liveTenantIds = (await _tenantRepository.GetListAsync()).Select(t => t.Id).ToList();
                    queryable = queryable.Where(p => p.TenantId == null || liveTenantIds.Contains(p.TenantId.Value));
                }
                var query = queryable.OrderBy(sorting).PageBy(input.SkipCount, input.MaxResultCount);

                var totalCount = await AsyncExecuter.CountAsync(queryable);
                var items = await AsyncExecuter.ToListAsync(query);
                var dtos = ObjectMapper.Map<List<Project>, List<ProjectDto>>(items);

                bool canViewBudget = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget);

                // Görev listesi bütçe iznine bakılmaksızın çekilir: ilerleme%/risk/atanan sayısı
                // görev-bazlı bilgidir, bütçe rakamı değildir (yalnız time-log'dan türeyen SpentBudget bütçeye bağlı).
                List<TaskItem> allTaskItems = new();
                var budgetFigures = new Dictionary<Guid, BudgetFigures>();
                if (items.Any())
                {
                    var projectIds = items.Select(x => x.Id).ToList();
                    // FN-001 (liste tarafı): Assignee navigasyonu include edilmezse AutoMapper
                    // AssigneeName'i null bırakır → proje kartındaki ekip baş harfleri "?" çıkıyordu
                    // (EnrichProgressAndRisk baş harfleri AssigneeName'den türetir).
                    // GetDetailAsync'te aynı düzeltme zaten vardı; liste yolu atlanmıştı.
                    allTaskItems = await AsyncExecuter.ToListAsync(
                        (await _taskRepository.GetQueryableAsync())
                            .Include(t => t.Assignee)
                            .Where(x => x.ProjectId.HasValue && projectIds.Contains(x.ProjectId.Value)));
                    if (canViewBudget)
                    {
                        budgetFigures = await LoadBudgetFiguresAsync(projectIds);
                    }
                }
                var allTasks = ObjectMapper.Map<List<TaskItem>, List<Apya.Platform.Tasks.TaskDto>>(allTaskItems);

                var tenantNameMap = await ResolveTenantNamesAsync(dtos);
                var customerNameMap = await ResolveCustomerNamesAsync(dtos);
                var categoryMap = await _categoryStore.GetMapAsync();
                var now = Clock.Now;

                foreach (var dto in dtos)
                {
                    EnrichBudget(dto, budgetFigures, canViewBudget);
                    EnrichProgressAndRisk(dto, allTasks.Where(t => t.ProjectId == dto.Id).ToList(), now, CurrentUser.Id);

                    if (CurrentTenant.Id == null)
                        dto.TenantName = dto.TenantId.HasValue
                            ? tenantNameMap.GetValueOrDefault(dto.TenantId.Value, "Bilinmeyen Müşteri")
                            : "Platform (Host)";

                    if (dto.CustomerId.HasValue && customerNameMap.TryGetValue(dto.CustomerId.Value, out var custName))
                        dto.CustomerName = custName;

                    ApplyCategory(dto, categoryMap);
                }

                return new PagedResultDto<ProjectDto>(totalCount, dtos);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "ProjectAppService.GetListAsync sırasında hata oluştu! Sorting: {Sorting}", input.Sorting);
            throw;
        }
    }

    // --- DELETE ---
    [Authorize(PlatformPermissions.Projects.Delete)]
    public override async Task DeleteAsync(Guid id)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            await base.DeleteAsync(id);

            // Görevler projeyle birlikte gitmezse pano/takvim onları göstermeye devam
            // ediyordu. Aynı filtre kapsamında: host kiracının projesini silerken
            // kiracının görevlerini de görmeli.
            await _taskManager.DeleteByProjectAsync(id);
        }
    }

    /// <summary>
    /// Tekil okuma da host bağlamında kiracı projesini görmeli: düzenleme ekranı
    /// (/Projects/Edit/{id}) bunu çağırıyor ve listedeki karttan gelen host
    /// kullanıcısına 404 veriyordu.
    /// </summary>
    public override async Task<ProjectDto> GetAsync(Guid id)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var dto = await base.GetAsync(id);
            ApplyCategory(dto, await _categoryStore.GetMapAsync());
            await MaskBudgetWithoutPermissionAsync(dto);
            return dto;
        }
    }

    /// <summary>
    /// Faz 3 · Proje durumunu değiştirir. Kapandı'da görev/finans yazımı kilitlenir
    /// (<see cref="Project.EnsureOpenForWrites"/>); yeniden açma gerekçe ister. Host, okuma
    /// tarafıyla aynı kapsamda kiracı projesinin durumunu değiştirebilir.
    /// </summary>
    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<ProjectDto> ChangeStatusAsync(Guid id, ChangeProjectStatusDto input)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var project = await Repository.GetAsync(id);
            project.ChangeStatus(input.Status, input.Reason);
            await Repository.UpdateAsync(project, autoSave: true);
        }

        return await GetAsync(id);
    }

    // --- ATTACHMENTS ---
    [Authorize(PlatformPermissions.Projects.Edit)]
    // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
    [RemoteService(IsEnabled = false)]
    public async Task<ProjectAttachmentDto> AddAttachmentAsync(
        Guid projectId, string fileName, string storedFileName, string contentType, long fileSize, string? title = null)
    {
        var project = await GetAccessibleProjectAsync(projectId);

        var attachment = new ProjectAttachment
        {
            // CurrentTenant.Id DEĞİL: ek, projenin kiracısına ait olmalı; aksi
            // hâlde host'un eklediği dosya kiracının listesinde hiç görünmezdi.
            TenantId = project.TenantId,
            ProjectId = projectId,
            FileName = fileName,
            StoredFileName = storedFileName,
            ContentType = contentType ?? "",
            Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim(),
            FileSize = fileSize
        };

        // Kayıt projenin kiracı bağlamında yapılır: ABP, kaydederken entity'nin
        // TenantId'si ile CurrentTenant'ı karşılaştırır (MultiTenancyConflict).
        // autoSave içeride SaveChanges çağırdığı için kapsam onu da örtmeli.
        using (CurrentTenant.Change(project.TenantId))
        {
            await _projectAttachmentRepository.InsertAsync(attachment, autoSave: true);
        }

        return MapAttachment(attachment);
    }

    public async Task<List<ProjectAttachmentDto>> GetAttachmentsAsync(Guid projectId)
    {
        var project = await GetAccessibleProjectAsync(projectId);

        // Sorgu projenin kiracı bağlamında koşar: ekin TenantId'si projeyle aynı,
        // host bağlamında filtre TenantId == null eşlediği için liste boş dönerdi.
        using (CurrentTenant.Change(project.TenantId))
        {
            var queryable = await _projectAttachmentRepository.GetQueryableAsync();
            var items = await AsyncExecuter.ToListAsync(
                queryable.AsNoTracking()
                         .Where(x => x.ProjectId == projectId)
                         .OrderByDescending(x => x.CreationTime));

            return items.Select(MapAttachment).ToList();
        }
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<string> DeleteAttachmentAsync(Guid attachmentId)
    {
        // Ek satırının kendisi de kiracıya ait — host bağlamında filtre onu da
        // gizler, bu yüzden okuma projeyle aynı istisnadan geçer.
        ProjectAttachment attachment;
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            attachment = await _projectAttachmentRepository.GetAsync(attachmentId);
        }

        // Ekin projesi bu bağlamdan görülebiliyor mu? Ek satırının kendi TenantId'si
        // tek başına yetmez — yetki projeye bakar.
        var project = await GetAccessibleProjectAsync(attachment.ProjectId);

        var storedFileName = attachment.StoredFileName;
        using (CurrentTenant.Change(project.TenantId))
        {
            await _projectAttachmentRepository.DeleteAsync(attachment);
        }

        return storedFileName;
    }

    // --- COVER IMAGE ---
    [Authorize(PlatformPermissions.Projects.Edit)]
    // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
    [RemoteService(IsEnabled = false)]
    public async Task<string?> SetCoverImageAsync(Guid projectId, string storedFileName)
    {
        var project = await GetAccessibleProjectAsync(projectId);
        var previous = project.CoverImageFileName;

        project.SetCoverImage(storedFileName);
        await Repository.UpdateAsync(project);

        // Eskisi yenisiyle aynıysa çağıran diski silmesin.
        return string.Equals(previous, storedFileName, StringComparison.OrdinalIgnoreCase) ? null : previous;
    }

    [Authorize(PlatformPermissions.Projects.Edit)]
    public async Task<string?> RemoveCoverImageAsync(Guid projectId)
    {
        var project = await GetAccessibleProjectAsync(projectId);
        var previous = project.CoverImageFileName;

        project.SetCoverImage(null);
        await Repository.UpdateAsync(project);

        return previous;
    }

    private static ProjectAttachmentDto MapAttachment(ProjectAttachment x) => new()
    {
        Id = x.Id,
        ProjectId = x.ProjectId,
        FileName = x.FileName,
        StoredFileName = x.StoredFileName,
        ContentType = x.ContentType,
        Title = x.Title,
        FileSize = x.FileSize,
        CreationTime = x.CreationTime,
        IsImage = !string.IsNullOrEmpty(x.ContentType)
                  && x.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
    };


    // --- DETAIL ---
    public async Task<ProjectDetailDto> GetDetailAsync(Guid id)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var project = await Repository.GetAsync(id);
            var dto = ObjectMapper.Map<Project, ProjectDetailDto>(project);

            ApplyCategory(dto, await _categoryStore.GetMapAsync());

            // FN-001: Assignee navigasyonu include edilmeden map'lenirse AssigneeName
            // null kalır (bkz. TaskItemToTaskDtoMapper: AssigneeName ← Assignee)
            // → Proje Detay'daki "Atanan" filtresi hep boş kalıyordu. Include ile düzeltildi.
            var taskItems = await AsyncExecuter.ToListAsync(
                (await _taskRepository.GetQueryableAsync())
                    .Include(t => t.Assignee)
                    .Where(t => t.ProjectId == id));
            dto.Tasks = ObjectMapper.Map<List<TaskItem>, List<Apya.Platform.Tasks.TaskDto>>(taskItems);

            var taskIds = taskItems.Select(t => t.Id).ToList();
            var timeLogs = taskIds.Count > 0
                ? await _timeLogRepository.GetListAsync(x => taskIds.Contains(x.TaskId))
                : new List<TaskTimeLog>();

            // ARCH-046: Clock.Now (IClock) — DateTime.Now yerine ABP zaman soyutlaması
            var now = Clock.Now;

            if (project.TenantId.HasValue)
            {
                var tenant = await _tenantStore.FindAsync(project.TenantId.Value);
                dto.TenantDisplayName = tenant?.Name ?? "Bilinmeyen";
                dto.IsInternalProject = false;
            }
            else
            {
                dto.TenantDisplayName = "Platform (Host)";
                dto.IsInternalProject = true;
            }

            dto.CurrencySymbol = ProjectMetricsCalculator.ResolveCurrencySymbol(project.Currency);

            var time = ProjectMetricsCalculator.CalculateTimeMetrics(dto, dto.Tasks, now);
            dto.RemainingDays = time.remainingDays;
            dto.TotalProjectDays = time.totalProjectDays;
            dto.TimeUsagePercent = time.timeUsagePercent;
            dto.TimeHealthColor = time.color;
            dto.TimeHealthLabel = time.label;
            dto.TimeNotStarted = time.notStarted;

            dto.SpentBudget = ProjectMetricsCalculator.CalculateBudgetSpent(timeLogs, project.HourlyRate);
            dto.BudgetPercent = ProjectMetricsCalculator.CalculateBudgetPercent(dto.SpentBudget, project.TotalBudget);

            // Şerit (İlerleme / Gecikmiş / 7 Gün İçinde) ve Finans sekmesi liste kartıyla aynı
            // kuraldan okur. Eskiden detay bu alanları hiç doldurmuyordu: Finans sekmesi her
            // projede "Görev ilerlemesi %0" gösteriyordu, şerit ise kendi Razor hesabını yapıyordu.
            ApplyTaskProgress(dto, ProjectTaskProgress.Summarize(dto.Tasks, now));

            var risk = ProjectMetricsCalculator.CalculateAiRisk(dto, dto.Tasks, now);
            dto.AiRiskScore = risk.score;
            dto.AiRiskColor = risk.color;
            dto.AiRiskMessage = risk.message;

            // APYA-22: metrikler projenin TÜM görevlerinden hesaplanır (oranlar bakan kişiye göre
            // değişmesin); DÖNEN liste ise görev listesiyle aynı gizlilik süzgecinden geçer. Süzgeç
            // yokken gizli görevin başlığı, açıklaması ve tutarı Projects.Default'u olan herkese
            // gidiyordu (proje detayı sayfası ve /api/app/project/{id}/detail).
            bool isImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
            bool canManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);
            var visibleTaskIds = TaskPrivacyQueryFilter
                .Apply(taskItems.AsQueryable(), isImpersonated, canManageTeam, CurrentUser.Id)
                .Select(t => t.Id)
                .ToHashSet();
            dto.Tasks = dto.Tasks.Where(t => visibleTaskIds.Contains(t.Id)).ToList();

            // Listeden düşen gizli görev, görünür görevlerin İÇİNDE kalıyordu: EF aynı sorgunun
            // görevlerini birbirine bağlar, eşleme de alt görevi SubTasks'a, üst görevin başlığını
            // ParentTaskTitle'a yazar.
            foreach (var task in dto.Tasks)
            {
                task.SubTasks.RemoveAll(s => !visibleTaskIds.Contains(s.Id));
                if (task.ParentTaskId.HasValue && !visibleTaskIds.Contains(task.ParentTaskId.Value))
                {
                    task.ParentTaskTitle = null;
                }
            }

            if (await MaskBudgetWithoutPermissionAsync(dto))
            {
                dto.BudgetPercent = 0;
            }

            return dto;
        }
    }

    public async Task<ProjectTaskSummaryDto> GetTaskSummaryAsync(Guid id)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            // Erişim GetDetailAsync ile aynı: kiracı kullanıcısı başka kiracının projesini
            // göremez (404), host tüm kiracıları görür.
            await Repository.GetAsync(id);

            var taskItems = await AsyncExecuter.ToListAsync(
                (await _taskRepository.GetQueryableAsync()).Where(t => t.ProjectId == id));
            var tasks = ObjectMapper.Map<List<TaskItem>, List<Apya.Platform.Tasks.TaskDto>>(taskItems);
            var progress = ProjectTaskProgress.Summarize(tasks, Clock.Now);

            return new ProjectTaskSummaryDto
            {
                Total = progress.Total,
                Done = progress.Done,
                CompletionPercent = progress.CompletionPercent,
                Overdue = progress.Overdue,
                DueSoon = progress.DueSoon
            };
        }
    }

    // ==================== PROJE KODU ====================

    public async Task<string> GetNextCodeAsync(Guid? tenantId = null)
    {
        return await BuildNextCodeAsync(ResolveTargetTenantId(tenantId));
    }

    public async Task<ProjectCodeCheckDto> CheckCodeAsync(string code, Guid? tenantId = null)
    {
        var trimmed = (code ?? string.Empty).Trim();
        var targetTenantId = ResolveTargetTenantId(tenantId);

        if (trimmed.Length == 0 || !await IsCodeTakenAsync(trimmed, targetTenantId))
        {
            return new ProjectCodeCheckDto { IsAvailable = true, Suggestion = trimmed };
        }

        return new ProjectCodeCheckDto
        {
            IsAvailable = false,
            Suggestion = await BuildNextCodeAsync(targetTenantId)
        };
    }

    // ==================== PRIVATE HELPERS ====================

    /// <summary>
    /// Projeyi çağıranın erişebildiği kapsamda getirir; yoksa EntityNotFoundException.
    ///
    /// Kiracı kullanıcısında kiracı filtresi AÇIK kalır — çapraz kiracı erişimi
    /// kapalıdır. HOST için filtre kapatılır: host zaten tüm kiracıların projelerini
    /// listeliyor (GetListAsync aynı kalıbı kullanır) ve "Yeni Proje" formunda
    /// hesap seçip proje açabiliyor. Filtre host bağlamında TenantId == null
    /// eşlediğinden, kiracıya ait proje "bulunamadı" sayılıyordu; sonuç olarak
    /// host'un açtığı kiracı projesine dosya eklenemiyor, ek listesi okunamıyor
    /// ve kapak görseli değiştirilemiyordu.
    /// </summary>
    private async Task<Project> GetAccessibleProjectAsync(Guid projectId)
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            return await Repository.GetAsync(projectId);
        }
    }

    /// <summary>
    /// Kod işlemlerinin hangi kiracıda yürüyeceğini belirler. Kiracı kullanıcısı
    /// başka kiracıya bakamaz — yalnız host, adına proje açtığı kiracıyı seçebilir.
    /// CreateAsync'teki overrideTenantId ile aynı kural.
    /// </summary>
    private Guid? ResolveTargetTenantId(Guid? requestedTenantId)
    {
        return CurrentTenant.Id == null ? requestedTenantId : CurrentTenant.Id;
    }

    private async Task<bool> IsCodeTakenAsync(string code, Guid? targetTenantId)
    {
        using (CurrentTenant.Change(targetTenantId))
        {
            var queryable = await Repository.GetQueryableAsync();
            return await AsyncExecuter.AnyAsync(queryable.Where(x => x.Code == code));
        }
    }

    /// <summary>
    /// PRJ-{yıl}-{sıra}: hedef kiracıda bu yıla ait en büyük sıra + 1, üç hane.
    /// Elle girilmiş farklı biçimdeki kodlar (ör. "PRJ-009") sayıma girmez.
    /// </summary>
    private async Task<string> BuildNextCodeAsync(Guid? targetTenantId)
    {
        var prefix = $"PRJ-{Clock.Now.Year}-";

        using (CurrentTenant.Change(targetTenantId))
        {
            var queryable = await Repository.GetQueryableAsync();
            var existing = await AsyncExecuter.ToListAsync(
                queryable.Where(x => x.Code.StartsWith(prefix)).Select(x => x.Code));

            var next = 1;
            foreach (var code in existing)
            {
                if (int.TryParse(code.Substring(prefix.Length), out var seq) && seq >= next)
                {
                    next = seq + 1;
                }
            }

            return prefix + next.ToString("D3");
        }
    }

    private static string NormalizeSorting(string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting)) return "Name asc";
        return sorting
            .Replace("name", "Name", StringComparison.OrdinalIgnoreCase)
            .Replace("code", "Code", StringComparison.OrdinalIgnoreCase)
            .Replace("creationTime", "CreationTime", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<Dictionary<Guid, string>> ResolveTenantNamesAsync(List<ProjectDto> dtos)
    {
        if (CurrentTenant.Id != null) return new Dictionary<Guid, string>();
        var ids = dtos.Where(d => d.TenantId.HasValue).Select(d => d.TenantId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var tenants = await _tenantRepository.GetListAsync(t => ids.Contains(t.Id));
        return tenants.ToDictionary(t => t.Id, t => t.Name);
    }

    private async Task<Dictionary<Guid, string>> ResolveCustomerNamesAsync(List<ProjectDto> dtos)
    {
        var ids = dtos.Where(d => d.CustomerId.HasValue).Select(d => d.CustomerId!.Value).Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<Guid, string>();
        var customers = await _customerRepository.GetListAsync(c => ids.Contains(c.Id));
        return customers.ToDictionary(c => c.Id, c => c.Name);
    }

    /// <summary>
    /// Bütçe görme izni (Projects.ViewBudget) yoksa tutarları sıfırlar. Liste bunu yapıyordu,
    /// tekil okuma ve detay yapmıyordu: bütçeyi göremeyen kullanıcı aynı rakamları
    /// /api/app/project/{id} ve /detail üzerinden okuyabiliyordu. Para birimi tutar değildir,
    /// korunur (düzenleme formu onu geri gönderir; sunucu izinsiz gelen bütçeyi zaten yok sayar).
    /// </summary>
    private async Task<bool> MaskBudgetWithoutPermissionAsync(ProjectDto dto)
    {
        if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget))
        {
            return false;
        }

        dto.TotalBudget = 0;
        dto.HourlyRate = 0;
        dto.SpentBudget = 0;
        return true;
    }

    /// <summary>Bir projenin gider toplamı ve (varsa) onaylı bütçe kalemlerinin toplamı.</summary>
    private readonly record struct BudgetFigures(decimal Spent, decimal? ApprovedLines);

    /// <summary>
    /// FIN-12 · Proje listesi "Bütçe" diye emek maliyetini (zaman kaydı × saatlik ücret) proje
    /// bütçesine oranlıyordu; konsol ve Finans Merkezi ise gider toplamını kalem toplamına. Aynı
    /// proje listede ₺0, konsolda ₺1.088.363 görünebiliyordu. Liste artık konsolla AYNI kaynaktan
    /// okur (<c>ProjectBudgetAppService.GetOverviewAsync</c> ile aynı tanım): harcanan = gider
    /// toplamı; bütçe = kalem varsa onaylı kalem toplamı, yoksa projenin tek tutarı.
    /// </summary>
    private async Task<Dictionary<Guid, BudgetFigures>> LoadBudgetFiguresAsync(List<Guid> projectIds)
    {
        var spent = await AsyncExecuter.ToListAsync(
            (await _expenseRepository.GetQueryableAsync())
                .Where(e => e.ProjectId != null && projectIds.Contains(e.ProjectId.Value))
                .GroupBy(e => e.ProjectId!.Value)
                .Select(g => new { ProjectId = g.Key, Total = g.Sum(e => e.Amount) }));

        var lines = await AsyncExecuter.ToListAsync(
            (await _budgetLineRepository.GetQueryableAsync())
                .Where(l => projectIds.Contains(l.ProjectId))
                .GroupBy(l => l.ProjectId)
                .Select(g => new { ProjectId = g.Key, Total = g.Sum(l => l.ApprovedAmount) }));

        var spentMap = spent.ToDictionary(x => x.ProjectId, x => x.Total);
        var lineMap = lines.ToDictionary(x => x.ProjectId, x => x.Total);

        return projectIds.Distinct().ToDictionary(
            id => id,
            id => new BudgetFigures(
                spentMap.GetValueOrDefault(id),
                lineMap.TryGetValue(id, out var total) ? total : null));
    }

    private async Task<decimal> SumEffectiveBudgetAsync(List<ProjectDto> dtos)
    {
        if (dtos.Count == 0)
        {
            return 0;
        }

        var figures = await LoadBudgetFiguresAsync(dtos.Select(d => d.Id).ToList());
        return dtos.Sum(d => figures.TryGetValue(d.Id, out var f) && f.ApprovedLines.HasValue
            ? f.ApprovedLines.Value
            : d.TotalBudget);
    }

    private static void EnrichBudget(ProjectDto dto, Dictionary<Guid, BudgetFigures> figures, bool canViewBudget)
    {
        if (canViewBudget)
        {
            if (figures.TryGetValue(dto.Id, out var f))
            {
                dto.SpentBudget = f.Spent;
                if (f.ApprovedLines.HasValue)
                {
                    dto.TotalBudget = f.ApprovedLines.Value;
                }
            }
        }
        else
        {
            dto.TotalBudget = 0;
            dto.HourlyRate = 0;
            dto.SpentBudget = 0;
            dto.Currency = "***";
        }
    }

    /// <summary>
    /// Kart/KPI için görev-bazlı türetilmiş alanlar. Faz 3: elle verilen <see cref="ProjectDto.Status"/>
    /// Planlandı/Beklemede/Kapandı'da etiketi belirler; Devam ediyor'da etiket görev-tamamlanma/risk skorundan türetilir.
    /// </summary>
    private static void EnrichProgressAndRisk(ProjectDto dto, List<Apya.Platform.Tasks.TaskDto> projectTasks, DateTime now, Guid? currentUserId = null)
    {
        var time = ProjectMetricsCalculator.CalculateTimeMetrics(dto, projectTasks, now);
        var risk = ProjectMetricsCalculator.CalculateAiRisk(dto, projectTasks, now);

        // Tamamlanma kuralı ProjectTaskProgress'te: rapor da aynı yerden okuyor, iki ekran
        // aynı proje için farklı yüzde gösteremez.
        var progress = ProjectTaskProgress.Summarize(projectTasks, now);
        ApplyTaskProgress(dto, progress);

        // Gecikme/son tarih metrikleri — Projeler listesindeki risk kenarı, gecikme
        // rozeti ve "sonraki <tarih>" metni tek yerden beslensin diye burada türetilir.
        // İptal edilen görev ne gecikir ne de sıradaki son tarihi belirler.
        var openTasks = projectTasks
            .Where(t => t.Status != Apya.Platform.Tasks.TaskStatus.Done
                     && t.Status != Apya.Platform.Tasks.TaskStatus.Cancelled)
            .ToList();
        // Gün düzeyi (ProjectTaskProgress ile aynı kural): bugün biten görev gecikmiş değil,
        // "sıradaki son tarih"tir.
        var overdue = openTasks.Where(t => t.DueDate.HasValue && t.DueDate.Value.Date < now.Date).ToList();
        dto.OldestOverdueDays = overdue.Count > 0
            ? (int)(now.Date - overdue.Min(t => t.DueDate!.Value).Date).TotalDays
            : null;
        dto.NextDueDate = openTasks
            .Where(t => t.DueDate.HasValue && t.DueDate.Value.Date >= now.Date)
            .Select(t => t.DueDate)
            .DefaultIfEmpty(null)
            .Min();

        var assignees = projectTasks
            .Where(t => t.AssigneeId.HasValue)
            .GroupBy(t => t.AssigneeId!.Value)
            .Select(g => g.First().AssigneeName)
            .ToList();
        dto.AssigneeCount = assignees.Count;
        dto.AssigneeInitials = assignees.Take(5).Select(ToInitials).ToList();
        dto.IsAssignedToMe = currentUserId.HasValue
                             && projectTasks.Any(t => t.AssigneeId == currentUserId.Value);

        dto.RiskColor = risk.color;
        // KIRPMA YOK: süresi geçmiş proje negatif döner. Projeler listesinin risk
        // kuralı "daysLeft < 0 → yüksek risk" bu işarete dayanıyor; Math.Max(0, …)
        // ile kırpıldığında geçmiş bitiş tarihi "bugün bitiyor"dan ayırt edilemiyordu.
        dto.DaysRemaining = (dto.StartDate.HasValue && dto.EndDate.HasValue)
            ? (int)Math.Floor((dto.EndDate.Value.Date - now.Date).TotalDays)
            : null;

        // Faz 3 · Elle verilen durum türetilmiş etiketi ezer: Planlandı/Beklemede/Kapandı
        // görevlerden çıkarılamaz. Devam eden projede eski türetme (Planlama/Risk/Aktif) sürer.
        dto.DisplayStatus = dto.Status switch
        {
            ProjectStatus.Planned => "Planlama",
            ProjectStatus.OnHold => "Beklemede",
            ProjectStatus.Closed => "Kapandı",
            _ => (progress.Total == 0 || time.notStarted)
                ? "Planlama"
                : risk.color == "danger" ? "Risk" : "Aktif"
        };
    }

    /// <summary>İlerleme/gecikme alanları — liste kartı, proje detayı şeridi ve Finans sekmesi
    /// aynı yerden dolar.</summary>
    private static void ApplyTaskProgress(ProjectDto dto, ProjectTaskProgress.Summary progress)
    {
        dto.ProgressPercent = progress.CompletionPercent;
        dto.TaskCount = progress.Total;
        dto.CompletedTaskCount = progress.Done;
        dto.OverdueTaskCount = progress.Overdue;
        dto.DueSoonTaskCount = progress.DueSoon;
    }

    private static string ToInitials(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName)) return "?";
        var parts = displayName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2
            ? $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant()
            : parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
    }

    // --- SUMMARY (Projeler KPI şeridi) ---
    public async Task<ProjectsSummaryDto> GetProjectsSummaryAsync()
    {
        using (CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null)
        {
            var queryable = await Repository.GetQueryableAsync();
            var items = await AsyncExecuter.ToListAsync(queryable);
            var dtos = ObjectMapper.Map<List<Project>, List<ProjectDto>>(items);

            bool canViewBudget = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget);

            List<TaskItem> allTaskItems = new();
            if (items.Any())
            {
                var projectIds = items.Select(x => x.Id).ToList();
                // FN-001 (özet tarafı): baş harfler AssigneeName'den türediği için Assignee şart.
                allTaskItems = await AsyncExecuter.ToListAsync(
                    (await _taskRepository.GetQueryableAsync())
                        .Include(t => t.Assignee)
                        .Where(x => x.ProjectId.HasValue && projectIds.Contains(x.ProjectId.Value)));
            }
            var allTasks = ObjectMapper.Map<List<TaskItem>, List<Apya.Platform.Tasks.TaskDto>>(allTaskItems);

            var now = Clock.Now;
            foreach (var dto in dtos)
            {
                EnrichProgressAndRisk(dto, allTasks.Where(t => t.ProjectId == dto.Id).ToList(), now);
            }

            var summary = new ProjectsSummaryDto
            {
                TotalCount = dtos.Count,
                ActiveCount = dtos.Count(d => d.DisplayStatus != "Planlama"),
                AtRiskCount = dtos.Count(d => d.DisplayStatus == "Risk"),
                AverageProgressPercent = dtos.Count > 0 ? (int)Math.Round(dtos.Average(d => d.ProgressPercent)) : 0,
                TotalBudget = canViewBudget ? await SumEffectiveBudgetAsync(dtos) : 0
            };
            return summary;
        }
    }
}
