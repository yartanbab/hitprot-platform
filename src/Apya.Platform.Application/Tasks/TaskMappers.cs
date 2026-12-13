using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace Apya.Platform.Tasks;

/* AutoMapper'dan taşındı (ABP çıkışı, görev kümesi). Davranış eski CreateMap ile aynı: aynı adlı
   üyeler kopyalanır, yok sayılan hedef üyeleri TaskAppService doldurur. TaskMapping_Tests korur. */

/* GÜVENLİK: alt görev ağacını kullanıcı verisi derinleştirir; sınırsız özyineleme yığını taşırır ve
   süreci çökertir (AutoMapper'daki adı CVE-2026-32933). Mapperly'de hazır sınır yok, bu yüzden alt
   görevler burada elle gezilir ve derinlik SAYILARAK taşınır. Sayaç ile eşlenenler sözlüğü her Map
   çağrısında yeniden kurulup parametreyle geçer: eşzamanlı istekler birbirini etkilemez.

   Aynı görev bir çağrıda birden çok yerde geçerse (EF, listedeki alt görevi üst görevine de bağlar)
   tek DTO üretilir; döngülü veri de bu sayede sonsuza gitmez. */
[Mapper]
public partial class TaskItemToTaskDtoMapper : MapperBase<TaskItem, TaskDto>
{
    /// <summary>Kök dahil eşlenen en fazla düzey; bu düzeydeki görevin koleksiyonları boş bırakılır.</summary>
    public const int MaxDepth = 64;

    private readonly TaskCommentToTaskCommentDtoMapper _commentMapper = new();
    private readonly TaskAttachmentToTaskAttachmentDtoMapper _attachmentMapper = new();

    public override TaskDto Map(TaskItem source)
    {
        var destination = new TaskDto();
        Map(source, destination);
        return destination;
    }

    public override void Map(TaskItem source, TaskDto destination)
        => Fill(source, destination, depth: 1, NewMappedSet());

    internal static Dictionary<TaskItem, TaskDto> NewMappedSet() => new(ReferenceEqualityComparer.Instance);

    /// <param name="depth">Görevin ağaçtaki düzeyi (kök 1).</param>
    /// <param name="mapped">Bu çağrıda şimdiye dek eşlenen görevler.</param>
    internal TaskDto MapTree(TaskItem source, int depth, Dictionary<TaskItem, TaskDto> mapped)
    {
        if (mapped.TryGetValue(source, out var existing))
        {
            return existing;
        }

        var destination = new TaskDto();
        Fill(source, destination, depth, mapped);
        return destination;
    }

    private void Fill(TaskItem source, TaskDto destination, int depth, Dictionary<TaskItem, TaskDto> mapped)
    {
        mapped[source] = destination;
        MapMembers(source, destination);

        var atLimit = depth >= MaxDepth;
        destination.SubTasks = FillList(source.SubTasks, destination.SubTasks, atLimit, x => MapTree(x, depth + 1, mapped));
        destination.Comments = FillList(source.Comments, destination.Comments, atLimit, _commentMapper.Map);
        destination.Attachments = FillList(source.Attachments, destination.Attachments, atLimit, _attachmentMapper.Map);
    }

    /// <summary>Var olan listeyi yerinde yeniler; kaynağı yüklenmemiş (null) koleksiyon yeni boş listedir.</summary>
    private static List<TTarget> FillList<TSource, TTarget>(
        ICollection<TSource>? source, List<TTarget>? target, bool atLimit, Func<TSource, TTarget> map)
    {
        if (source == null || target == null)
        {
            target = new List<TTarget>();
        }

        target.Clear();
        if (source != null && !atLimit)
        {
            target.AddRange(source.Select(map));
        }

        return target;
    }

    [MapperIgnoreSource(nameof(TaskItem.TenantId))]
    [MapperIgnoreSource(nameof(TaskItem.IsDeadlineWarningSent))]
    [MapperIgnoreSource(nameof(TaskItem.StatusBeforeCancel))]
    [MapperIgnoreSource(nameof(TaskItem.Assignee))]
    [MapperIgnoreSource(nameof(TaskItem.ParentTask))]
    [MapperIgnoreSource(nameof(TaskItem.IsDeleted))]
    [MapperIgnoreSource(nameof(TaskItem.DeleterId))]
    [MapperIgnoreSource(nameof(TaskItem.DeletionTime))]
    [MapperIgnoreSource(nameof(TaskItem.ExtraProperties))]
    [MapperIgnoreSource(nameof(TaskItem.ConcurrencyStamp))]
    // Fill içinde eşlenir
    [MapperIgnoreSource(nameof(TaskItem.SubTasks))]
    [MapperIgnoreSource(nameof(TaskItem.Comments))]
    [MapperIgnoreSource(nameof(TaskItem.Attachments))]
    [MapperIgnoreTarget(nameof(TaskDto.SubTasks))]
    [MapperIgnoreTarget(nameof(TaskDto.Comments))]
    [MapperIgnoreTarget(nameof(TaskDto.Attachments))]
    // TaskFavorite join'inden AppService'te doldurulur
    [MapperIgnoreTarget(nameof(TaskDto.IsFavorite))]
    // Alt görev sayaçları gizlilik (APYA-22) süzgecinden geçmek zorunda,
    // bu yüzden navigasyondan türetilmez; AppService doldurur.
    [MapperIgnoreTarget(nameof(TaskDto.SubTaskCount))]
    [MapperIgnoreTarget(nameof(TaskDto.CompletedSubTaskCount))]
    // Görevde karşılığı yok; AppService doldurur
    [MapperIgnoreTarget(nameof(TaskDto.BudgetLineName))]
    [MapperIgnoreTarget(nameof(TaskDto.BudgetLineRemaining))]
    [MapperIgnoreTarget(nameof(TaskDto.SpentHours))]
    [MapperIgnoreTarget(nameof(TaskDto.IsWatched))]
    [MapperIgnoreTarget(nameof(TaskDto.WatcherNames))]
    [MapperIgnoreTarget(nameof(TaskDto.CommentCount))]
    [MapperIgnoreTarget(nameof(TaskDto.AttachmentCount))]
    [MapperIgnoreTarget(nameof(TaskDto.BlockedByCodes))]
    [MapperIgnoreTarget(nameof(TaskDto.ProjectName))]
    [MapperIgnoreTarget(nameof(TaskDto.BoardColumnName))]
    [MapperIgnoreTarget(nameof(TaskDto.Expenses))]
    [MapperIgnoreTarget(nameof(TaskDto.Incomes))]
    [MapperIgnoreTarget(nameof(TaskDto.Invoices))]
    [MapperIgnoreTarget(nameof(TaskDto.PredecessorIds))]
    [MapperIgnoreTarget(nameof(TaskDto.Tags))]
    [MapProperty(nameof(TaskItem.Description), nameof(TaskDto.Description), Use = nameof(KeepNull))]
    [MapPropertyFromSource(nameof(TaskDto.AssigneeName), Use = nameof(AssigneeNameOf))]
    [MapPropertyFromSource(nameof(TaskDto.ParentTaskTitle), Use = nameof(ParentTaskTitleOf))]
    private partial void MapMembers(TaskItem source, TaskDto destination);

    // DTO'da null olamaz görünse de açıklamasız görev null döner; Mapperly kendi hâline
    // bırakılırsa null'ı atlar ve alanda boş metin (ya da güncellemede ESKİ açıklama) kalırdı.
    [UserMapping(Default = false)]
    private static string KeepNull(string? value) => value!;

    // Sorumlu adı ad+soyad olarak gösterilir; ikisi de boşsa kullanıcı adına düşülür.
    // Daha önce doğrudan UserName'e eşleniyordu, bu yüzden görev LİSTESİNDE "pm1"
    // görünürken görev DETAYINDA (TaskAppService, ad+soyad kurar) "Mehmet Demir"
    // yazıyordu. Tek kaynak burası olsun diye eşleme buraya taşındı.
    [UserMapping(Default = false)]
    private static string? AssigneeNameOf(TaskItem source)
    {
        var assignee = source.Assignee;
        if (assignee == null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(assignee.Name))
        {
            return assignee.UserName;
        }

        return string.IsNullOrEmpty(assignee.Surname) ? assignee.Name : assignee.Name + " " + assignee.Surname;
    }

    [UserMapping(Default = false)]
    private static string? ParentTaskTitleOf(TaskItem source) => source.ParentTask?.Title;
}

/* Liste tek çağrıdır: görevler aynı "eşlenenler" sözlüğünü paylaşır. Öğeler ayrı ayrı eşlenseydi
   listedeki her görevin alt ağacı, üst görevlerinin her biri için baştan kopyalanırdı. */
public class TaskItemListToTaskDtoListMapper : MapperBase<List<TaskItem>, List<TaskDto>>
{
    private readonly TaskItemToTaskDtoMapper _taskMapper = new();

    public override List<TaskDto> Map(List<TaskItem> source)
    {
        var destination = new List<TaskDto>(source.Count);
        Map(source, destination);
        return destination;
    }

    public override void Map(List<TaskItem> source, List<TaskDto> destination)
    {
        destination.Clear();
        var mapped = TaskItemToTaskDtoMapper.NewMappedSet();
        destination.AddRange(source.Select(x => _taskMapper.MapTree(x, depth: 1, mapped)));
    }
}

/* Elle yazıldı, çünkü Mapperly üretemiyor: TaskItem'ın setter'ları private ve derleyicinin gördüğü başvuru
   derlemesinde (ref) hiç yer almıyor; [Mapper] boş gövde üretir ve alanlar sessizce yazılmaz.

   Alanlar setter'lara doğrudan yazılır (AutoMapper da öyle yapıyordu): durum geçişi gibi alan kuralları
   ÇALIŞMAZ. TaskAppService bu yüzden görevi kendi metotlarıyla kurar ve günceller.
   Kimlik, kiracı, denetim ve girişte karşılığı olmayan alanlar yazılmaz; güncellemede korunur.
   PredecessorIds ve TagNames ayrı tablolardadır (TaskAppService yazar). */
public class CreateUpdateTaskDtoToTaskItemMapper : MapperBase<CreateUpdateTaskDto, TaskItem>
{
    public override TaskItem Map(CreateUpdateTaskDto source)
    {
        var destination = NewTaskItem();
        Map(source, destination);
        return destination;
    }

    public override void Map(CreateUpdateTaskDto source, TaskItem destination)
    {
        SetTitle(destination, source.Title);
        SetDescription(destination, source.Description);
        SetStartDate(destination, source.StartDate);
        SetDueDate(destination, source.DueDate);
        SetStatus(destination, source.Status);
        SetBoardColumnId(destination, source.BoardColumnId);
        SetPriority(destination, source.Priority);
        SetProjectId(destination, source.ProjectId);
        SetAssigneeId(destination, source.AssigneeId);
        SetParentTaskId(destination, source.ParentTaskId);
        SetIsPrivate(destination, source.IsPrivate);
        SetEstimatedHours(destination, source.EstimatedHours);
        SetBudgetLineId(destination, source.BudgetLineId);
        SetPlannedAmount(destination, source.PlannedAmount);
        SetTaskType(destination, source.TaskType);
        SetSprint(destination, source.Sprint);
    }

    // Varlığın korumalı parametresiz kurucusu (AutoMapper da onu kullanıyordu).
    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    private static extern TaskItem NewTaskItem();

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Title")]
    private static extern void SetTitle(TaskItem task, string value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Description")]
    private static extern void SetDescription(TaskItem task, string? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_StartDate")]
    private static extern void SetStartDate(TaskItem task, DateTime value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_DueDate")]
    private static extern void SetDueDate(TaskItem task, DateTime? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Status")]
    private static extern void SetStatus(TaskItem task, TaskStatus value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_BoardColumnId")]
    private static extern void SetBoardColumnId(TaskItem task, Guid? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Priority")]
    private static extern void SetPriority(TaskItem task, TaskPriority value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_ProjectId")]
    private static extern void SetProjectId(TaskItem task, Guid? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_AssigneeId")]
    private static extern void SetAssigneeId(TaskItem task, Guid? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_ParentTaskId")]
    private static extern void SetParentTaskId(TaskItem task, Guid? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_IsPrivate")]
    private static extern void SetIsPrivate(TaskItem task, bool value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_EstimatedHours")]
    private static extern void SetEstimatedHours(TaskItem task, decimal? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_BudgetLineId")]
    private static extern void SetBudgetLineId(TaskItem task, Guid? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_PlannedAmount")]
    private static extern void SetPlannedAmount(TaskItem task, decimal? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_TaskType")]
    private static extern void SetTaskType(TaskItem task, string? value);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "set_Sprint")]
    private static extern void SetSprint(TaskItem task, string? value);
}

/* Yazar bilgisi ve yanıt ağacı ilişkili kayıtlardan gelir (TaskAppService doldurur). */
[Mapper]
public partial class TaskCommentToTaskCommentDtoMapper : MapperBase<TaskComment, TaskCommentDto>
{
    [MapperIgnoreSource(nameof(TaskComment.TenantId))]
    [MapperIgnoreSource(nameof(TaskComment.TaskId))]
    [MapperIgnoreSource(nameof(TaskComment.ShareLinkId))]
    [MapperIgnoreSource(nameof(TaskComment.CreatorId))]
    [MapperIgnoreSource(nameof(TaskComment.LastModificationTime))]
    [MapperIgnoreSource(nameof(TaskComment.LastModifierId))]
    [MapperIgnoreSource(nameof(TaskComment.IsDeleted))]
    [MapperIgnoreSource(nameof(TaskComment.DeleterId))]
    [MapperIgnoreSource(nameof(TaskComment.DeletionTime))]
    [MapperIgnoreTarget(nameof(TaskCommentDto.AuthorName))]
    [MapperIgnoreTarget(nameof(TaskCommentDto.AuthorId))]
    [MapperIgnoreTarget(nameof(TaskCommentDto.IsOwn))]
    [MapperIgnoreTarget(nameof(TaskCommentDto.Replies))]
    [NamedMapping("TaskCommentToTaskCommentDto")]
    public override partial TaskCommentDto Map(TaskComment source);

    [IncludeMappingConfiguration("TaskCommentToTaskCommentDto")]
    public override partial void Map(TaskComment source, TaskCommentDto destination);
}

/* İndirme adresi ve yükleyen bilgisi TaskAppService'te doldurulur. */
[Mapper]
public partial class TaskAttachmentToTaskAttachmentDtoMapper : MapperBase<TaskAttachment, TaskAttachmentDto>
{
    [MapperIgnoreSource(nameof(TaskAttachment.TenantId))]
    [MapperIgnoreSource(nameof(TaskAttachment.TaskId))]
    [MapperIgnoreSource(nameof(TaskAttachment.StoredFileName))]
    [MapperIgnoreSource(nameof(TaskAttachment.ContentType))]
    [MapperIgnoreSource(nameof(TaskAttachment.ShareLinkId))]
    [MapperIgnoreTarget(nameof(TaskAttachmentDto.DownloadUrl))]
    [MapperIgnoreTarget(nameof(TaskAttachmentDto.UploaderName))]
    [MapperIgnoreTarget(nameof(TaskAttachmentDto.IsGuestUpload))]
    [NamedMapping("TaskAttachmentToTaskAttachmentDto")]
    public override partial TaskAttachmentDto Map(TaskAttachment source);

    [IncludeMappingConfiguration("TaskAttachmentToTaskAttachmentDto")]
    public override partial void Map(TaskAttachment source, TaskAttachmentDto destination);
}

[Mapper]
public partial class TaskChecklistItemToTaskChecklistItemDtoMapper : MapperBase<TaskChecklistItem, TaskChecklistItemDto>
{
    public override partial TaskChecklistItemDto Map(TaskChecklistItem source);

    public override partial void Map(TaskChecklistItem source, TaskChecklistItemDto destination);
}
