using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using System;
using System.Collections.Generic;

namespace Apya.Platform.Tasks;

/// <summary>
/// Görev Aggregate Root'u.
/// REV-001: Rich Domain Model — İş kuralları entity içinde kapsüllenir.
/// </summary>
public class TaskItem : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    /// <summary>Tenant içinde artan görev sırası; kullanıcıya "GRV-17" gibi gösterilen kodun
    /// sayısal kaynağı. DB sequence YERİNE TaskManager'da MAX+1 ile atanır — çift provider'da
    /// (Postgres/MSSQL) sequence taşıması güvenilir değil. 0 = henüz atanmamış.</summary>
    public int Number { get; private set; }

    public string Title { get; private set; } = null!;
    public string? Description { get; private set; }

    // --- Planlama (görev detayı "Detaylar" kartı + tahmin çubuğu) ---
    public decimal? EstimatedHours { get; private set; }
    public string? TaskType { get; private set; }
    public string? Sprint { get; private set; }

    // --- Bütçe bağı (görev detayı → Finans sekmesi) ---

    /// <summary>
    /// Görevin parasının yazıldığı bütçe kalemi. Boşsa görev bütçesizdir ve
    /// hiçbir şeyi değişmez — bordro/kira gibi göreve bağlanmayan harcamalar
    /// meşru olduğu gibi, bütçesi planlanmamış görev de meşrudur.
    /// </summary>
    public Guid? BudgetLineId { get; private set; }

    /// <summary>
    /// Bu göreve ayrılan tutar. Kalemin onaylanan tutarının bir DİLİMİDİR:
    /// aynı kalemdeki görev planlarının toplamı kalemi aşamaz
    /// (<c>ProjectBudgetManager.EnsureTaskBudgetIsValidAsync</c>).
    ///
    /// "Taahhüt" (onay bekleyen sipariş/talep) BİLEREK YOK: arkasında bir varlık
    /// olmadan eklenirse ekranda hep 0 gösteren bir kolon üretirdi.
    /// </summary>
    public decimal? PlannedAmount { get; private set; }

    /// <summary>
    /// Bütçe bağını kurar/kaldırır. Kalem boşaltılırsa tutar da temizlenir:
    /// kalemsiz bir "görev bütçesi" hiçbir yere yazılamaz.
    /// </summary>
    public void SetBudgetLink(Guid? budgetLineId, decimal? plannedAmount)
    {
        if (budgetLineId == null)
        {
            BudgetLineId = null;
            PlannedAmount = null;
            return;
        }

        if (plannedAmount is < 0)
            throw new BusinessException(PlatformDomainErrorCodes.TaskBudgetAmountInvalid)
                .WithData("PlannedAmount", plannedAmount);

        BudgetLineId = budgetLineId;
        PlannedAmount = plannedAmount;
    }

    // --- İş adımı bağı (PRJ-04) ---

    /// <summary>
    /// Görevin ait olduğu proje iş adımı. Boşsa görev adımsızdır. Adımın ilerlemesi, kendisine
    /// bağlı görevlerden hesaplanır (bkz. <c>WorkStepProgress</c>); bağlı görevi olmayan adımda
    /// elle girilen yüzde geçerli kalır.
    ///
    /// <para>FK KURULMADI (bütçe kalemiyle aynı gerekçe): adım silinirken bağ uygulama
    /// katmanında koparılır, ikinci bir kaskad davranışı sürpriz üretir.</para>
    /// </summary>
    public Guid? WorkStepId { get; private set; }

    /// <summary>İş adımı bağını kurar/kaldırır. Adımın görevin projesine aitliği çağıranda doğrulanır.</summary>
    public void SetWorkStep(Guid? workStepId) => WorkStepId = workStepId;

    // --- Zamanlama ---
    public DateTime StartDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public DateTime? CompletedDate { get; private set; }

    public bool IsDeadlineWarningSent { get; private set; } // FEA-002: Deadline uyarısı atıldı mı?

    // --- Durum ve Öncelik ---
    public TaskStatus Status { get; private set; }
    public TaskPriority Priority { get; private set; }

    // --- İptal (Faz 4b) ---
    // İptal edilen kart panoda kayboluyordu, kullanıcı silindi sanıyordu. Artık
    // daraltılmış bir İptal kolonunda duruyor; geri alınınca ESKİ durumuna dönsün
    // diye iptalden önceki durum saklanıyor.
    /// <summary>Neden iptal edildi (kartta görünür). Yalnız iptal edilmiş görevde dolu.</summary>
    public string? CancelReason { get; private set; }

    /// <summary>Ne zaman iptal edildi. Yalnız iptal edilmiş görevde dolu.</summary>
    public DateTime? CancelledDate { get; private set; }

    /// <summary>İptalden ÖNCEKİ durum (TaskStatus int). Geri alınınca buraya dönülür;
    /// yoksa Todo'ya düşülür.</summary>
    public int? StatusBeforeCancel { get; private set; }
    public Guid? ProjectId { get; private set; }

    /// <summary>Faz 2: Kullanıcı tanımlı kanban kolonundaki görevler için. Boşsa görev Status'a göre render edilir.</summary>
    public Guid? BoardColumnId { get; private set; }
    public void MoveToColumn(Guid? boardColumnId) => BoardColumnId = boardColumnId;

    /// <summary>Görevi başka projeye taşır. Board kolonu proje-kapsamlı olduğundan proje
    /// değişince kolon üyeliği düşürülür (görev yeni projede Status'a göre sistem kolonunda görünür).</summary>
    public void MoveToProject(Guid? projectId)
    {
        if (ProjectId == projectId) return;
        ProjectId = projectId;
        BoardColumnId = null;
        // İş adımı proje-kapsamlıdır: görev başka projeye geçince eski projenin adımı anlamsızlaşır.
        WorkStepId = null;
    }

    // --- Gizlilik ---
    public bool IsPrivate { get; private set; }

    // --- İlişkiler ---
    public Guid? AssigneeId { get; private set; }
    public virtual IdentityUser? Assignee { get; set; }

    /// <summary>
    /// Görevi oluşturan ya da göreve atanan kişi mi? Görevi değiştiren her uçtaki
    /// sahiplik kuralının tek tanımı (ekip yöneticisi istisnası izin katmanında).
    /// </summary>
    public bool IsOwnedBy(Guid? userId)
        => userId.HasValue && (CreatorId == userId || AssigneeId == userId);

    // --- Alt Görevler ---
    public Guid? ParentTaskId { get; private set; }
    public virtual TaskItem? ParentTask { get; set; }
    public virtual ICollection<TaskItem> SubTasks { get; set; }

    public virtual ICollection<TaskComment> Comments { get; set; }
    public virtual ICollection<TaskAttachment> Attachments { get; set; }

    // --- EF Core Constructor (protected) ---
    protected TaskItem()
    {
        SubTasks = new List<TaskItem>();
        Comments = new List<TaskComment>();
        Attachments = new List<TaskAttachment>();
    }

    /// <summary>
    /// Factory method — yeni görev oluşturma
    /// </summary>
    public TaskItem(
        Guid id,
        string title,
        Guid? projectId = null,
        Guid? parentTaskId = null,
        string? description = null,
        DateTime? startDate = null,
        DateTime? dueDate = null,
        TaskPriority priority = TaskPriority.Medium,
        Guid? assigneeId = null,
        bool isPrivate = false,
        Guid? tenantId = null,
        DateTime? now = null) : base(id)
    {
        TenantId = tenantId;
        SetTitle(title);
        Description = description;
        ProjectId = projectId;
        ParentTaskId = parentTaskId;
        StartDate = startDate ?? now ?? throw new ArgumentException("startDate veya now parametrelerinden biri zorunludur.", nameof(startDate));
        DueDate = dueDate;
        Priority = priority;
        AssigneeId = assigneeId;
        IsPrivate = isPrivate;

        Status = TaskStatus.Todo;

        SubTasks = new List<TaskItem>();
        Comments = new List<TaskComment>();
        Attachments = new List<TaskAttachment>();
    }

    // ==================== DOMAIN METHODS ====================

    /// <summary>
    /// Görev başlığını değiştirir. Boş olamaz.
    /// </summary>
    public void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskTitleRequired)
                .WithData("Title", title);
        Title = title.Trim();
    }

    /// <summary>
    /// Görev açıklamasını günceller.
    /// </summary>
    public void SetDescription(string? description)
    {
        Description = description;
    }

    /// <summary>
    /// Görev durumunu değiştirir. Done olursa tamamlanma tarihi otomatik atanır.
    /// <para>Faz 3 · Durum matrisi: Yapılacak/Sürüyor/Testte/Tamamlandı arası serbest (pano
    /// sürüklemesi). İptal'e YALNIZ <see cref="Cancel"/> ile (gerekçeli) girilir, iptalden YALNIZ
    /// <see cref="RestoreFromCancel"/> ile çıkılır — hangi uçtan gelinirse gelinsin.</para>
    /// </summary>
    public void ChangeStatus(TaskStatus newStatus, DateTime? now = null)
    {
        if (Status == newStatus) return;
        if (newStatus == TaskStatus.Cancelled)
        {
            throw new BusinessException(PlatformDomainErrorCodes.TaskCancelOnlyWithReason);
        }
        if (Status == TaskStatus.Cancelled)
        {
            throw new BusinessException(PlatformDomainErrorCodes.TaskCancelledRestoreFirst);
        }

        SetStatus(newStatus, now);
    }

    private void SetStatus(TaskStatus newStatus, DateTime? now)
    {
        if (Status == newStatus) return;

        var oldStatus = Status;
        Status = newStatus;

        if (newStatus == TaskStatus.Done && oldStatus != TaskStatus.Done)
        {
            CompletedDate = now; // Çağıran Clock.Now geçirmelidir (Domain'de DateTime.Now yasak)
        }
        else if (newStatus != TaskStatus.Done)
        {
            CompletedDate = null; // Done'dan geri alınırsa temizle
        }

        // İptal muhasebesi BURADA yapılır ki hangi yoldan gelinirse gelinsin
        // (pano sürükleme, liste toplu işlem, API) tutarlı olsun.
        if (newStatus == TaskStatus.Cancelled)
        {
            StatusBeforeCancel = (int)oldStatus;
            CancelledDate = now;
        }
        else if (oldStatus == TaskStatus.Cancelled)
        {
            // İptalden çıkıldı: iptal izleri temizlenir.
            StatusBeforeCancel = null;
            CancelledDate = null;
            CancelReason = null;
        }
    }

    /// <summary>
    /// Görevi gerekçesiyle iptal eder (Faz 3: gerekçe zorunlu). İptal muhasebesi
    /// (önceki durum, iptal tarihi) <see cref="SetStatus"/> içinde tutulur.
    /// </summary>
    public void Cancel(string? reason, DateTime? now = null)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessException(PlatformDomainErrorCodes.TaskCancelReasonRequired);
        }

        SetStatus(TaskStatus.Cancelled, now);
        CancelReason = Check.Length(reason.Trim(), nameof(reason), 256);
    }

    /// <summary>
    /// İptali geri alır: görev iptalden ÖNCEKİ durumuna döner. Önceki durum
    /// bilinmiyorsa (eski kayıt) Todo'ya düşülür.
    /// </summary>
    public void RestoreFromCancel(DateTime? now = null)
    {
        if (Status != TaskStatus.Cancelled) return;
        var target = StatusBeforeCancel.HasValue ? (TaskStatus)StatusBeforeCancel.Value : TaskStatus.Todo;
        if (target == TaskStatus.Cancelled) { target = TaskStatus.Todo; }
        SetStatus(target, now);
    }

    /// <summary>
    /// Öncelik seviyesini günceller.
    /// </summary>
    public void ChangePriority(TaskPriority newPriority)
    {
        Priority = newPriority;
    }

    /// <summary>
    /// Görevi bir kişiye atar. Null geçilirse atamayı kaldırır.
    /// </summary>
    public Guid? AssignTo(Guid? userId)
    {
        var previousAssignee = AssigneeId;
        AssigneeId = userId;
        return previousAssignee;
    }

    public void RemoveAssignee()
    {
        AssigneeId = null;
    }

    /// <summary>
    /// FEA-002: Deadline uyarısı atıldığını işaretler
    /// </summary>
    public void MarkDeadlineWarningAsSent()
    {
        IsDeadlineWarningSent = true;
    }

    /// <summary>
    /// Zamanlama bilgilerini günceller.
    /// </summary>
    public void UpdateSchedule(DateTime startDate, DateTime? dueDate)
    {
        StartDate = startDate;

        // 🔴 NTF-03: Vade DEĞİŞTİYSE uyarı hafızası sıfırlanır. Bayrak bir kez
        // açılınca kapanmadığı için ertelenen görev yeni vadesi için hiçbir sinyal
        // almıyordu. Koşulsuz sıfırlanamaz: Update() her alan düzenlemesinde bu
        // metodu çağırır, yalnız başlığı değişen görev aynı uyarıyı yeniden alırdı.
        if (DueDate != dueDate)
        {
            IsDeadlineWarningSent = false;
        }

        DueDate = dueDate;
    }

    /// <summary>
    /// Gizlilik ayarını günceller.
    /// </summary>
    public void SetPrivacy(bool isPrivate)
    {
        IsPrivate = isPrivate;
    }

    /// <summary>Tenant-içi görev sırasını atar. Yalnızca bir kez — kod kullanıcıya
    /// gösterildiği ve dış sistemlere kopyalandığı için sonradan değişmemeli.</summary>
    public void AssignNumber(int number)
    {
        if (Number != 0) return;
        if (number <= 0)
            throw new ArgumentOutOfRangeException(nameof(number), "Görev sırası 1'den küçük olamaz.");
        Number = number;
    }

    /// <summary>Planlama alanları (tahmini süre, görev tipi, sprint).</summary>
    public void SetPlanningInfo(decimal? estimatedHours, string? taskType, string? sprint)
    {
        if (estimatedHours is < 0)
            throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskEstimateNegative)
                .WithData("EstimatedHours", estimatedHours);

        EstimatedHours = estimatedHours;
        TaskType = string.IsNullOrWhiteSpace(taskType) ? null : taskType.Trim();
        Sprint = string.IsNullOrWhiteSpace(sprint) ? null : sprint.Trim();
    }

    /// <summary>
    /// Tüm düzenlenebilir alanları tek seferde günceller (Application Service kullanımı için).
    /// </summary>
    public Guid? Update(
        string title,
        string? description,
        DateTime startDate,
        DateTime? dueDate,
        TaskPriority priority,
        TaskStatus status,
        Guid? assigneeId,
        bool isPrivate,
        DateTime? now = null)
    {
        SetTitle(title);
        SetDescription(description);
        UpdateSchedule(startDate, dueDate);
        ChangePriority(priority);
        ChangeStatus(status, now);
        SetPrivacy(isPrivate);
        return AssignTo(assigneeId);
    }
}
