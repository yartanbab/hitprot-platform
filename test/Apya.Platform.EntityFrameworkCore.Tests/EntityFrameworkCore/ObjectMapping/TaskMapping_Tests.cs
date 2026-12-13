using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Apya.Platform.Tasks;
using Shouldly;
using Volo.Abp.Identity;
using Volo.Abp.ObjectMapping;
using Xunit;
using TaskStatus = Apya.Platform.Tasks.TaskStatus;

namespace Apya.Platform.EntityFrameworkCore.ObjectMapping;

/// <summary>
/// SÖZLEŞME: görev eşlemelerinin çıktısı. Testler eşlemenin hangi kütüphaneyle yapıldığını bilmez;
/// AutoMapper'dan Mapperly'ye geçmeden ÖNCE AutoMapper üzerinde yazılıp geçirildi ve taşımadan sonra
/// değiştirilmeden koşuyor. Burada düşen bir test, davranışın değiştiği anlamına gelir.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class TaskMapping_Tests : PlatformEntityFrameworkCoreTestBase
{
    private const int MaxDepth = 64;

    private static readonly DateTime Day = new(2026, 3, 1, 9, 30, 0);

    private readonly IObjectMapper _objectMapper;

    public TaskMapping_Tests()
    {
        _objectMapper = GetRequiredService<IObjectMapper>();
    }

    // ==================== TaskItem -> TaskDto ====================

    [Fact]
    public void Dolu_gorevin_her_uyesi_beklenen_degeri_alir()
    {
        var task = FullTask("Görev", 1);
        task.ParentTask = FullTask("Üst görev", 2);
        task.Comments.Add(Comment("Yorum"));
        task.Attachments.Add(Attachment("Rapor.pdf"));
        var child = FullTask("Alt görev", 3);
        child.SubTasks.Add(FullTask("Torun", 4));
        child.Comments.Add(Comment("Alt yorum"));
        task.SubTasks.Add(child);

        var dto = _objectMapper.Map<TaskItem, TaskDto>(task);

        AssertScalars(dto, task, parentTitle: "Üst görev");
        dto.Comments.Select(x => x.Text).ShouldBe(new[] { "Yorum" });
        dto.Attachments.Select(x => x.FileName).ShouldBe(new[] { "Rapor.pdf" });

        var childDto = dto.SubTasks.ShouldHaveSingleItem();
        AssertScalars(childDto, child, parentTitle: null);
        childDto.Comments.Select(x => x.Text).ShouldBe(new[] { "Alt yorum" });
        childDto.Attachments.ShouldBeEmpty();

        var grandChildDto = childDto.SubTasks.ShouldHaveSingleItem();
        AssertScalars(grandChildDto, child.SubTasks.Single(), parentTitle: null);
        grandChildDto.SubTasks.ShouldBeEmpty();
    }

    /// <summary>Koleksiyon dışındaki her TaskDto üyesi: ya görevden gelir ya da servise bırakılır.</summary>
    private static void AssertScalars(TaskDto dto, TaskItem task, string? parentTitle)
    {
        var expected = new Dictionary<string, object?>
        {
            // Görevden gelenler
            [nameof(TaskDto.Id)] = task.Id,
            [nameof(TaskDto.CreationTime)] = task.CreationTime,
            [nameof(TaskDto.CreatorId)] = task.CreatorId,
            [nameof(TaskDto.LastModificationTime)] = task.LastModificationTime,
            [nameof(TaskDto.LastModifierId)] = task.LastModifierId,
            [nameof(TaskDto.Number)] = task.Number,
            [nameof(TaskDto.Code)] = $"GRV-{task.Number}",
            [nameof(TaskDto.Title)] = task.Title,
            [nameof(TaskDto.Description)] = task.Description,
            [nameof(TaskDto.EstimatedHours)] = task.EstimatedHours,
            [nameof(TaskDto.WorkStepId)] = task.WorkStepId,
            [nameof(TaskDto.BudgetLineId)] = task.BudgetLineId,
            [nameof(TaskDto.PlannedAmount)] = task.PlannedAmount,
            [nameof(TaskDto.TaskType)] = task.TaskType,
            [nameof(TaskDto.Sprint)] = task.Sprint,
            [nameof(TaskDto.StartDate)] = task.StartDate,
            [nameof(TaskDto.DueDate)] = task.DueDate,
            [nameof(TaskDto.CompletedDate)] = task.CompletedDate,
            [nameof(TaskDto.Status)] = task.Status,
            [nameof(TaskDto.Priority)] = task.Priority,
            [nameof(TaskDto.CancelReason)] = task.CancelReason,
            [nameof(TaskDto.CancelledDate)] = task.CancelledDate,
            [nameof(TaskDto.AssigneeId)] = task.AssigneeId,
            [nameof(TaskDto.AssigneeName)] = "Mehmet Demir",
            [nameof(TaskDto.ParentTaskId)] = task.ParentTaskId,
            [nameof(TaskDto.ParentTaskTitle)] = parentTitle,
            [nameof(TaskDto.ProjectId)] = task.ProjectId,
            [nameof(TaskDto.BoardColumnId)] = task.BoardColumnId,
            [nameof(TaskDto.IsPrivate)] = task.IsPrivate,

            // Servisin doldurdukları: eşleme dokunmaz
            [nameof(TaskDto.BudgetLineName)] = null,
            [nameof(TaskDto.BudgetLineRemaining)] = null,
            [nameof(TaskDto.SpentHours)] = 0m,
            [nameof(TaskDto.IsWatched)] = false,
            [nameof(TaskDto.SubTaskCount)] = 0,
            [nameof(TaskDto.CompletedSubTaskCount)] = 0,
            [nameof(TaskDto.CommentCount)] = 0,
            [nameof(TaskDto.AttachmentCount)] = 0,
            [nameof(TaskDto.ProjectName)] = null,
            [nameof(TaskDto.BoardColumnName)] = null,
            [nameof(TaskDto.IsFavorite)] = false,
        };
        var serviceFilledLists = new[]
        {
            nameof(TaskDto.WatcherNames), nameof(TaskDto.BlockedByCodes), nameof(TaskDto.Expenses), nameof(TaskDto.Incomes),
            nameof(TaskDto.Invoices), nameof(TaskDto.PredecessorIds), nameof(TaskDto.Tags),
        };
        var mappedLists = new[] { nameof(TaskDto.SubTasks), nameof(TaskDto.Comments), nameof(TaskDto.Attachments) };

        // TaskDto'ya yeni üye eklenirse burada düşer: eşlenecek mi, servis mi dolduracak karar verilsin.
        PropertyNames(typeof(TaskDto)).ShouldBe(expected.Keys.Concat(serviceFilledLists).Concat(mappedLists), ignoreOrder: true);

        foreach (var (name, value) in expected)
        {
            Get(dto, name).ShouldBe(value, name);
        }

        foreach (var name in serviceFilledLists)
        {
            ((System.Collections.ICollection)Get(dto, name)!).Count.ShouldBe(0, name);
        }
    }

    [Theory]
    [InlineData("Mehmet", "Demir", "Mehmet Demir")]
    [InlineData("Mehmet", "", "Mehmet")]
    [InlineData("Mehmet", null, "Mehmet")]
    [InlineData("", "Demir", "pm1")]
    [InlineData(null, "Demir", "pm1")]
    [InlineData(null, null, "pm1")]
    public void Sorumlu_adi_ad_soyad_yoksa_kullanici_adidir(string? name, string? surname, string expected)
    {
        var task = NewTask("Görev");
        task.Assignee = User(name, surname);

        _objectMapper.Map<TaskItem, TaskDto>(task).AssigneeName.ShouldBe(expected);
    }

    [Fact]
    public void Bos_gorevde_null_metin_null_kalir_null_koleksiyon_bos_doner()
    {
        var task = NewTask("Görev");
        task.SubTasks = null!;
        task.Comments = null!;
        task.Attachments = null!;

        var dto = _objectMapper.Map<TaskItem, TaskDto>(task);

        dto.Description.ShouldBeNull();
        dto.AssigneeName.ShouldBeNull();
        dto.ParentTaskTitle.ShouldBeNull();
        dto.SubTasks.ShouldNotBeNull().ShouldBeEmpty();
        dto.Comments.ShouldNotBeNull().ShouldBeEmpty();
        dto.Attachments.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Fact]
    public void Var_olan_DTOya_esleme_servisin_doldurduklarini_korur()
    {
        var task = NewTask("Yeni başlık");
        task.SubTasks.Add(NewTask("Yeni alt"));
        var tags = new List<TagDto> { new() };
        var oldSubTasks = new List<TaskDto> { new() { Title = "Eski alt" } };
        var dto = new TaskDto
        {
            Title = "Eski başlık",
            Description = "Eski açıklama",
            AssigneeName = "Eski sorumlu",
            IsFavorite = true,
            SubTaskCount = 5,
            CompletedSubTaskCount = 2,
            CommentCount = 3,
            ProjectName = "Proje",
            Tags = tags,
            SubTasks = oldSubTasks,
        };

        _objectMapper.Map(task, dto).ShouldBeSameAs(dto);

        dto.Title.ShouldBe("Yeni başlık");
        dto.Description.ShouldBeNull();
        dto.AssigneeName.ShouldBeNull();
        dto.IsFavorite.ShouldBeTrue();
        dto.SubTaskCount.ShouldBe(5);
        dto.CompletedSubTaskCount.ShouldBe(2);
        dto.CommentCount.ShouldBe(3);
        dto.ProjectName.ShouldBe("Proje");
        dto.Tags.ShouldBeSameAs(tags);
        dto.SubTasks.ShouldBeSameAs(oldSubTasks); // var olan liste yerinde temizlenip doldurulur
        dto.SubTasks.Select(x => x.Title).ShouldBe(new[] { "Yeni alt" });

        task.SubTasks = null!;
        _objectMapper.Map(task, dto).SubTasks.ShouldNotBeNull().ShouldBeEmpty();
    }

    // ==================== Ağaç, döngü, derinlik ====================

    [Fact]
    public void Alt_gorev_zinciri_tam_altmis_dort_duzeyde_kesilir()
    {
        var chain = Chain(500);
        foreach (var task in chain)
        {
            task.Comments.Add(Comment("yorum"));
            task.Attachments.Add(Attachment("ek.pdf"));
        }

        var dto = _objectMapper.Map<TaskItem, TaskDto>(chain[0]);

        var levels = Levels(dto);
        levels.Count.ShouldBe(MaxDepth);
        levels[^1].Title.ShouldBe("düzey 64");

        // Sınırdaki görevin kendi alanları gelir, koleksiyonlarının hiçbiri gelmez.
        levels[^2].Comments.Count.ShouldBe(1);
        levels[^2].Attachments.Count.ShouldBe(1);
        levels[^1].SubTasks.ShouldBeEmpty();
        levels[^1].Comments.ShouldBeEmpty();
        levels[^1].Attachments.ShouldBeEmpty();
    }

    [Fact]
    public void Liste_eslemesi_de_zinciri_keser_ve_ayni_gorev_icin_tek_DTO_uretir()
    {
        var chain = Chain(500);

        var dtos = _objectMapper.Map<List<TaskItem>, List<TaskDto>>(chain);

        dtos.Select(x => x.Title).ShouldBe(chain.Select(x => x.Title));
        dtos.Max(x => Levels(x).Count).ShouldBe(MaxDepth);
        Levels(dtos[0]).Count.ShouldBe(MaxDepth);
        dtos[0].SubTasks[0].ShouldBeSameAs(dtos[1]); // EF'in bağladığı alt görev listede de varsa aynı nesne
        dtos.SelectMany(Levels).Distinct(ReferenceEqualityComparer.Instance).Count().ShouldBe(500);
    }

    [Fact]
    public void Liste_eslemesi_gorevlerin_agacini_ve_iliskilerini_tasir()
    {
        var parent = FullTask("Üst", 1);
        var child = FullTask("Alt", 2);
        parent.SubTasks.Add(child);
        child.ParentTask = parent;

        var dtos = _objectMapper.Map<List<TaskItem>, List<TaskDto>>(new List<TaskItem> { child, parent });

        dtos.Count.ShouldBe(2);
        AssertScalars(dtos[0], child, parentTitle: "Üst");
        AssertScalars(dtos[1], parent, parentTitle: null);
        dtos[1].SubTasks.ShouldHaveSingleItem().ShouldBeSameAs(dtos[0]);
    }

    [Fact]
    public void Bos_liste_bos_doner_var_olan_liste_temizlenip_doldurulur()
    {
        _objectMapper.Map<List<TaskItem>, List<TaskDto>>(new List<TaskItem>()).ShouldBeEmpty();

        var target = new List<TaskDto> { new() { Title = "eski" } };
        _objectMapper.Map(new List<TaskItem> { NewTask("yeni") }, target).ShouldBeSameAs(target);
        target.Select(x => x.Title).ShouldBe(new[] { "yeni" });
    }

    [Fact]
    public void Kendine_bagli_gorev_sonsuz_donguye_girmez()
    {
        var first = NewTask("bir");
        var second = NewTask("iki");
        first.SubTasks.Add(second);
        second.SubTasks.Add(first);

        var dto = _objectMapper.Map<TaskItem, TaskDto>(first);

        dto.SubTasks.ShouldHaveSingleItem().SubTasks.ShouldHaveSingleItem().ShouldBeSameAs(dto);
    }

    // ==================== CreateUpdateTaskDto -> TaskItem ====================

    [Fact]
    public void Giristen_yeni_gorev_kurulur()
    {
        var input = Input();

        var task = _objectMapper.Map<CreateUpdateTaskDto, TaskItem>(input);

        AssertInputApplied(task, input);
        task.Id.ShouldBe(Guid.Empty);
        task.TenantId.ShouldBeNull();
        task.Number.ShouldBe(0);
        task.CompletedDate.ShouldBeNull(); // alanlar doğrudan yazılır, ChangeStatus çalışmaz
        task.SubTasks.ShouldBeEmpty();
        task.Comments.ShouldBeEmpty();
        task.Attachments.ShouldBeEmpty();
        task.ExtraProperties.ShouldNotBeNull();
        task.ConcurrencyStamp.ShouldNotBeNull();
    }

    [Fact]
    public void Giris_var_olan_gorevde_yalniz_kendi_alanlarini_degistirir()
    {
        var task = FullTask("Eski", 1);
        task.SubTasks.Add(NewTask("Alt"));
        var inputNames = PropertyNames(typeof(CreateUpdateTaskDto)).ToHashSet();
        var untouched = PropertyNames(typeof(TaskItem)).Where(x => !inputNames.Contains(x))
            .ToDictionary(x => x, x => Get(task, x));
        untouched.Keys.ShouldContain(nameof(TaskItem.TenantId));
        untouched.Keys.ShouldContain(nameof(TaskItem.CompletedDate));
        var input = Input();

        _objectMapper.Map(input, task).ShouldBeSameAs(task);

        AssertInputApplied(task, input);
        foreach (var (name, value) in untouched)
        {
            Get(task, name).ShouldBe(value, name);
        }

        // Boş girişler eski değeri SİLER (kısmi güncelleme değil).
        _objectMapper.Map(new CreateUpdateTaskDto { Title = "Boş" }, task);
        task.Description.ShouldBeNull();
        task.DueDate.ShouldBeNull();
        task.AssigneeId.ShouldBeNull();
        task.ProjectId.ShouldBeNull();
        task.PlannedAmount.ShouldBeNull();
        task.Sprint.ShouldBeNull();
        task.SubTasks.Count.ShouldBe(1);
    }

    private static void AssertInputApplied(TaskItem task, CreateUpdateTaskDto input)
    {
        // TaskItem'da karşılığı olmayanları TaskAppService ayrı tablolara yazar.
        var names = PropertyNames(typeof(CreateUpdateTaskDto))
            .Except(new[] { nameof(CreateUpdateTaskDto.PredecessorIds), nameof(CreateUpdateTaskDto.TagNames) })
            .ToList();
        names.Count.ShouldBe(16);
        foreach (var name in names)
        {
            Get(task, name).ShouldBe(Get(input, name), name);
        }
    }

    // ==================== Yorum, ek, kontrol listesi ====================

    [Fact]
    public void Yorum_eslenir_yazar_bilgisi_servise_kalir()
    {
        var comment = Comment("Yorum");

        var dto = _objectMapper.Map<TaskComment, TaskCommentDto>(comment);

        dto.Id.ShouldBe(comment.Id);
        dto.Text.ShouldBe("Yorum");
        dto.ParentCommentId.ShouldBe(comment.ParentCommentId);
        dto.CreationTime.ShouldBe(comment.CreationTime);
        dto.AuthorName.ShouldBe("Bilinmeyen");
        dto.AuthorId.ShouldBeNull();
        dto.IsOwn.ShouldBeFalse();
        dto.Replies.ShouldBeEmpty();
        PropertyNames(typeof(TaskCommentDto)).Count.ShouldBe(8);

        var existing = new TaskCommentDto { AuthorName = "Ayşe", AuthorId = comment.Id, IsOwn = true };
        _objectMapper.Map(comment, existing).ShouldBeSameAs(existing);
        existing.Text.ShouldBe("Yorum");
        existing.AuthorName.ShouldBe("Ayşe");
        existing.AuthorId.ShouldBe(comment.Id);
        existing.IsOwn.ShouldBeTrue();
    }

    [Fact]
    public void Ek_eslenir_baglanti_ve_yukleyen_servise_kalir()
    {
        var attachment = Attachment("Rapor.pdf");

        var dto = _objectMapper.Map<TaskAttachment, TaskAttachmentDto>(attachment);

        dto.Id.ShouldBe(attachment.Id);
        dto.CreationTime.ShouldBe(attachment.CreationTime);
        dto.CreatorId.ShouldBe(attachment.CreatorId);
        dto.FileName.ShouldBe("Rapor.pdf");
        dto.FileSize.ShouldBe(1234);
        dto.IsVisibleToGuests.ShouldBeTrue();
        dto.DownloadUrl.ShouldBe(string.Empty);
        dto.UploaderName.ShouldBe(string.Empty);
        dto.IsGuestUpload.ShouldBeFalse();
        PropertyNames(typeof(TaskAttachmentDto)).Count.ShouldBe(9);

        var existing = new TaskAttachmentDto { DownloadUrl = "/x", UploaderName = "Ayşe", IsGuestUpload = true };
        _objectMapper.Map(attachment, existing).ShouldBeSameAs(existing);
        existing.FileName.ShouldBe("Rapor.pdf");
        existing.DownloadUrl.ShouldBe("/x");
        existing.UploaderName.ShouldBe("Ayşe");
        existing.IsGuestUpload.ShouldBeTrue();
    }

    [Fact]
    public void Kontrol_listesi_maddesi_butun_alanlariyla_eslenir()
    {
        var item = new TaskChecklistItem { TaskId = Guid.NewGuid(), ProjectId = Guid.NewGuid(), Text = "Madde", IsDone = true };
        Set(item, nameof(item.Id), Guid.NewGuid());
        Set(item, nameof(item.CreationTime), Day);
        Set(item, nameof(item.CreatorId), Guid.NewGuid());

        foreach (var dto in new[]
                 {
                     _objectMapper.Map<TaskChecklistItem, TaskChecklistItemDto>(item),
                     _objectMapper.Map(item, new TaskChecklistItemDto { Text = "eski" }),
                 })
        {
            foreach (var name in PropertyNames(typeof(TaskChecklistItemDto)))
            {
                Get(dto, name).ShouldBe(Get(item, name), name);
            }
        }
    }

    // ==================== Yardımcılar ====================

    private static TaskItem NewTask(string title) => new(Guid.NewGuid(), title, now: Day);

    /// <summary>Koleksiyonlar dışında her alanı, tohuma göre değişen ve varsayılan olmayan bir değerle dolu görev.</summary>
    private static TaskItem FullTask(string title, int seed)
    {
        var task = new TaskItem(Guid.NewGuid(), title, projectId: Guid.NewGuid(), parentTaskId: Guid.NewGuid(),
            description: title + " açıklaması", startDate: Day.AddDays(seed), dueDate: Day.AddDays(seed + 10),
            priority: TaskPriority.High, assigneeId: Guid.NewGuid(), isPrivate: true, tenantId: Guid.NewGuid());
        task.AssignNumber(100 + seed);
        task.SetPlanningInfo(seed + 0.5m, "Tip " + seed, "Sprint " + seed);
        task.SetBudgetLink(Guid.NewGuid(), 1000m + seed);
        task.SetWorkStep(Guid.NewGuid());
        task.MoveToColumn(Guid.NewGuid());
        task.MarkDeadlineWarningAsSent();
        task.Cancel("Gerekçe " + seed, Day.AddDays(seed + 1));
        Set(task, nameof(task.CompletedDate), Day.AddDays(seed + 2));
        task.CreationTime = Day.AddDays(-seed);
        task.CreatorId = Guid.NewGuid();
        task.LastModificationTime = Day.AddDays(seed + 3);
        task.LastModifierId = Guid.NewGuid();
        task.Assignee = User("Mehmet", "Demir");
        return task;
    }

    private static IdentityUser User(string? name, string? surname)
        => new(Guid.NewGuid(), "pm1", "pm1@ornek.test") { Name = name, Surname = surname };

    private static TaskComment Comment(string text)
    {
        var comment = new TaskComment(Guid.NewGuid(), Guid.NewGuid(), text, parentCommentId: Guid.NewGuid());
        Set(comment, nameof(comment.Id), Guid.NewGuid());
        Set(comment, nameof(comment.CreationTime), Day);
        Set(comment, nameof(comment.CreatorId), Guid.NewGuid());
        return comment;
    }

    private static TaskAttachment Attachment(string fileName)
    {
        var attachment = new TaskAttachment
        {
            TaskId = Guid.NewGuid(), FileName = fileName, StoredFileName = "saklanan", ContentType = "application/pdf",
            FileSize = 1234, ShareLinkId = Guid.NewGuid(), IsVisibleToGuests = true,
        };
        Set(attachment, nameof(attachment.Id), Guid.NewGuid());
        Set(attachment, nameof(attachment.CreationTime), Day);
        Set(attachment, nameof(attachment.CreatorId), Guid.NewGuid());
        return attachment;
    }

    private static CreateUpdateTaskDto Input() => new()
    {
        Title = "Girişten", Description = "Açıklama", StartDate = Day, DueDate = Day.AddDays(5), Status = TaskStatus.Done,
        BoardColumnId = Guid.NewGuid(), Priority = TaskPriority.Low, ProjectId = Guid.NewGuid(), AssigneeId = Guid.NewGuid(),
        ParentTaskId = Guid.NewGuid(), IsPrivate = true, EstimatedHours = 3.5m, BudgetLineId = Guid.NewGuid(),
        PlannedAmount = 750m, TaskType = "Tip", Sprint = "Sprint", PredecessorIds = { Guid.NewGuid() }, TagNames = new() { "etiket" },
    };

    /// <summary>Tek çocuklu zincir; liste sırası kökten yaprağa.</summary>
    private static List<TaskItem> Chain(int length)
    {
        var tasks = Enumerable.Range(1, length).Select(i => NewTask("düzey " + i)).ToList();
        for (var i = 1; i < length; i++)
        {
            tasks[i - 1].SubTasks.Add(tasks[i]);
        }

        return tasks;
    }

    private static List<TaskDto> Levels(TaskDto root)
    {
        var levels = new List<TaskDto>();
        for (var current = root; current != null; current = current.SubTasks.FirstOrDefault())
        {
            levels.Add(current);
        }

        return levels;
    }

    private static List<string> PropertyNames(Type type)
        => type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(x => x.Name).ToList();

    private static object? Get(object target, string name) => target.GetType().GetProperty(name)!.GetValue(target);

    private static void Set(object target, string name, object? value)
    {
        // Korumalı/özel setter, üyeyi TANIMLAYAN tip üzerinden bulunur.
        var property = target.GetType().GetProperty(name)!;
        property.DeclaringType!.GetProperty(name)!.GetSetMethod(nonPublic: true)!.Invoke(target, new[] { value });
    }
}
