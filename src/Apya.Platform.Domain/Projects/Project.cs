using System;
using Apya.Platform.Invoices;
using Apya.Platform.ProjectBudgets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Projects;

/// <summary>
/// Proje Aggregate Root'u.
/// REV-GAP001: Rich Domain Model — İş kuralları entity içinde kapsüllenir.
/// </summary>
public class Project : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }

    /// <summary>
    /// Projenin bağlı olduğu hibe PROGRAMI. Boş olabilir.
    ///
    /// <para>🔴 PRJ-01 · Bu bağ YALNIZ hibe başvurusu projeye dönüştürülürken kurulur
    /// (<c>GrantApplicationConversionAppService</c>); arayüzden seçilmez ve düzeltilmez.
    /// Bir seçici bilerek YOK: projenin doğduğu BAŞVURU zaten
    /// <c>GrantApplication.ProjectId</c>'de duruyor ve proje konsolu onu oradan okuyor.
    /// Elle seçilebilen bir program, o bağla çelişebilecek ikinci bir doğruluk kaynağı
    /// olurdu. Güncelleme ucu da bu alanı <c>null</c> geldiğinde korur
    /// (<c>ProjectUpdateGuard</c>).</para>
    /// </summary>
    public Guid? GrantId { get; private set; }

    /// <summary>APYA-132: Project'in bağlı olduğu Cari (Müşteri). Eski projelerde boş olabilir.</summary>
    public Guid? CustomerId { get; private set; }

    /// <summary>
    /// Cari kategorisi — <see cref="ProjectCategoryDefinition"/>'a FK. Sistem tanımları
    /// global (TenantId null), kiracının kendi eklediği kategoriler kiracıya bağlıdır.
    /// Varsayılan sistem kaydı "Diğer / Genel".
    /// </summary>
    public Guid CategoryId { get; private set; } = ProjectCategoryConsts.SystemIds.Other;

    public string Name { get; private set; } = null!;

    public string Code { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public string? Purpose { get; private set; } // Amacı — opsiyonel
    public string? TargetAudience { get; private set; } // Hedef Kitlesi — opsiyonel
    public string? Activities { get; private set; } // Faaliyetleri — opsiyonel

    public DateTime? StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }

    /// <summary>
    /// Faz 3 · Projenin yaşam döngüsü. Eskiden yalnız hiç atanmayan bir <c>IsApproved</c> vardı;
    /// liste "durumu" görevlerden türetiliyordu. Mevcut projeler göçte <see cref="ProjectStatus.Active"/> olur.
    /// </summary>
    public ProjectStatus Status { get; private set; } = ProjectStatus.Active;

    /// <summary>Son durum değişikliğinin gerekçesi (kapatma/yeniden açma). Yeniden açarken zorunlu.</summary>
    public string? StatusReason { get; private set; }

    /// <summary>
    /// Kapak görselinin App_Data/uploads altındaki saklanan dosya adı (GUID.uzantı).
    /// Boşsa kartlarda kategori ikonu gösterilir.
    /// </summary>
    public string? CoverImageFileName { get; private set; }

    /* --- BÜTÇE & KAYNAK YÖNETİMİ --- */
    public decimal TotalBudget { get; private set; } = 0;
    public decimal HourlyRate { get; private set; } = 0; // Saatlik maliyet (opsiyonel)
    public string Currency { get; private set; } = "TRY";

    /// <summary>
    /// Donör para birimi (ör. "EUR"). BOŞSA proje tek defterlidir ve donör
    /// karşılığı hiç hesaplanmaz — dövizsiz projelerin hiçbir şeyi değişmez.
    /// </summary>
    public string? DonorCurrency { get; private set; }

    /// <summary>Donör karşılığının hangi günün kuruyla hesaplanacağı.</summary>
    public FxPolicy FxPolicy { get; private set; } = FxPolicy.SpendDate;

    /// <summary>
    /// <see cref="ProjectBudgets.FxPolicy.FixedContract"/> seçiliyse kullanılan
    /// sabit kur: 1 <see cref="Currency"/> = FixedDonorRate <see cref="DonorCurrency"/>.
    /// </summary>
    public decimal? FixedDonorRate { get; private set; }

    /// <summary>
    /// Hibenin bütçeyi karşıladığı oran (%). Kurum (eş finansman) payı SAKLANMAZ:
    /// 100 − bu oran. Boşsa bağlı hibe programının oranı kullanılır
    /// (<c>Grant.SupportRatePercent</c>); ikisi de boşsa pay hesaplanmaz.
    /// </summary>
    public decimal? SupportRatePercent { get; private set; }

    /// <summary>
    /// Projenin KDV istisna belgesi numarası (ör. yatırım teşvik belgesi). Doluysa ve belge
    /// fatura tarihinde geçerliyse yeni faturalar varsayılan olarak KDV istisnalı açılır.
    /// </summary>
    public string? VatExemptionCertificateNo { get; private set; }

    /// <summary>İstisna belgesinin son geçerlilik günü; boşsa süresiz sayılır.</summary>
    public DateTime? VatExemptionValidUntil { get; private set; }

    /// <summary>
    /// EF Core için zorunlu parametre-siz constructor.
    /// </summary>
    protected Project()
    {
    }

    /// <summary>
    /// Tam kapsamlı proje oluşturma constructor'ı.
    /// Tüm alanlar INSERT öncesinde set edilir — post-INSERT atama anti-pattern'i yok.
    /// </summary>
    public Project(
        Guid id,
        Guid? tenantId,
        Guid? grantId,
        string name,
        string code,
        string description,
        decimal totalBudget = 0,
        decimal hourlyRate = 0,
        string currency = "TRY",
        string? purpose = null,
        string? targetAudience = null,
        string? activities = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        Guid? customerId = null,
        Guid? categoryId = null)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        GrantId = grantId;
        CustomerId = customerId;
        CategoryId = categoryId ?? ProjectCategoryConsts.SystemIds.Other;
        Code = code;
        Description = description;
        SetBudgetInfo(totalBudget, hourlyRate, currency);
        SetProjectDetails(purpose, targetAudience, activities);
        SetSchedule(startDate, endDate);
    }

    // ==================== DOMAIN METHODS ====================

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessException(PlatformDomainErrorCodes.ProjectNameRequired)
                .WithData("Name", name);
        Name = name.Trim();
    }

    public void SetBudgetInfo(decimal totalBudget, decimal hourlyRate, string currency)
    {
        EnsureBudgetValid(totalBudget, hourlyRate);

        TotalBudget = totalBudget;
        HourlyRate = hourlyRate;
        Currency = currency ?? "TRY";
    }

    public void SetProjectDetails(string? purpose, string? targetAudience, string? activities)
    {
        Purpose = purpose;
        TargetAudience = targetAudience;
        Activities = activities;
    }

    public void SetSchedule(DateTime? startDate, DateTime? endDate)
    {
        EnsureScheduleValid(startDate, endDate);

        StartDate = startDate;
        EndDate = endDate;
    }

    private static void EnsureBudgetValid(decimal totalBudget, decimal hourlyRate)
    {
        if (totalBudget < 0 || hourlyRate < 0)
            throw new BusinessException(PlatformDomainErrorCodes.ProjectBudgetInvalid)
                .WithData("TotalBudget", totalBudget)
                .WithData("HourlyRate", hourlyRate);
    }

    private static void EnsureScheduleValid(DateTime? startDate, DateTime? endDate)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
            throw new BusinessException(PlatformDomainErrorCodes.ProjectScheduleInvalid)
                .WithData("StartDate", startDate)
                .WithData("EndDate", endDate);
    }

    /// <summary>
    /// Projenin tüm değiştirilebilir alanlarını tek metotta günceller.
    /// TenantId değiştirilemez — yaşam döngüsü boyunca sabittir.
    /// <para>ÖNCE DOĞRULA, SONRA DEĞİŞTİR (PRJ-01): bütçe ve tarih kuralı hiçbir atamadan önce
    /// denetlenir. İhlal yarım değiştirilmiş entity bırakırsa istisnayı yakalayıp formu yeniden
    /// çizen çağıran (Projects/Edit) iş birimini tamamlar ve ihlalden önce yazılan ad/kod/açıklama
    /// kaydedilirdi (ABP denetim önleyicisi istisnada da SaveChanges çağırır).</para>
    /// </summary>
    public void Update(
        string name,
        string code,
        string description,
        Guid? grantId,
        Guid? customerId,
        Guid categoryId,
        decimal totalBudget,
        decimal hourlyRate,
        string currency,
        string? purpose,
        string? targetAudience,
        string? activities,
        DateTime? startDate,
        DateTime? endDate)
    {
        EnsureBudgetValid(totalBudget, hourlyRate);
        EnsureScheduleValid(startDate, endDate);

        SetName(name);
        Code = code;
        Description = description;
        GrantId = grantId;
        CustomerId = customerId;
        CategoryId = categoryId;
        SetBudgetInfo(totalBudget, hourlyRate, currency);
        SetProjectDetails(purpose, targetAudience, activities);
        SetSchedule(startDate, endDate);
    }

    /// <summary>
    /// Kapak görselini ayarlar; null/boş geçilirse kaldırır.
    /// Dosyanın kendisi Web katmanında saklanır, burada yalnız ad tutulur.
    /// </summary>
    public void SetCoverImage(string? storedFileName)
    {
        CoverImageFileName = string.IsNullOrWhiteSpace(storedFileName) ? null : storedFileName.Trim();
    }

    /// <summary>
    /// Kur köprüsünü ayarlar. Donör para birimi boşaltılırsa politika ve sabit
    /// kur da temizlenir — donörü olmayan projede "hangi kurla" sorusunun cevabı
    /// yoktur, yarım bir yapılandırma bırakmak sonradan yanlış hesap üretir.
    /// </summary>
    public void SetFxBridge(string? donorCurrency, FxPolicy policy, decimal? fixedDonorRate)
    {
        var donor = string.IsNullOrWhiteSpace(donorCurrency)
            ? null
            : donorCurrency.Trim().ToUpperInvariant();

        if (donor == null)
        {
            DonorCurrency = null;
            FxPolicy = FxPolicy.SpendDate;
            FixedDonorRate = null;
            return;
        }

        if (donor == Currency)
            throw new BusinessException(PlatformDomainErrorCodes.FxDonorCurrencySameAsProject)
                .WithData("Currency", Currency);

        if (policy == FxPolicy.FixedContract && (fixedDonorRate is null || fixedDonorRate <= 0))
            throw new BusinessException(PlatformDomainErrorCodes.FxFixedRateRequired);

        DonorCurrency = donor;
        FxPolicy = policy;
        // Sabit kur yalnız o politikada anlamlı; başka politikada saklamak
        // "hangi değer geçerli" belirsizliği üretir.
        FixedDonorRate = policy == FxPolicy.FixedContract ? fixedDonorRate : null;
    }

    public void SetSupportRate(decimal? percent)
    {
        if (percent.HasValue && (percent.Value < 0 || percent.Value > 100))
            throw new BusinessException(PlatformDomainErrorCodes.ProjectSupportRateInvalid)
                .WithData("SupportRatePercent", percent);

        SupportRatePercent = percent;
    }

    /// <summary>Belge numarası boşsa istisna kaldırılır (tarih de silinir).</summary>
    public void SetVatExemption(string? certificateNo, DateTime? validUntil)
    {
        VatExemptionCertificateNo = string.IsNullOrWhiteSpace(certificateNo)
            ? null
            : Check.Length(certificateNo.Trim(), nameof(certificateNo), VatExemptionConsts.MaxCertificateNoLength);
        VatExemptionValidUntil = VatExemptionCertificateNo == null ? null : validUntil?.Date;
    }

    /// <summary>Belge var ve verilen günde geçerli mi.</summary>
    public bool HasVatExemptionOn(DateTime date)
        => VatExemptionCertificateNo != null
           && (VatExemptionValidUntil == null || date.Date <= VatExemptionValidUntil.Value.Date);

    public const int MaxStatusReasonLength = 500;

    /// <summary>
    /// Durumu değiştirir. Kapalı projeyi yeniden açmak gerekçe ister (kilit bilinçli kaldırılsın);
    /// kapatırken gerekçe isteğe bağlıdır. Gerekçe <see cref="StatusReason"/>'da kalır.
    /// </summary>
    public void ChangeStatus(ProjectStatus status, string? reason)
    {
        if (Status == status) return;
        if (Status == ProjectStatus.Closed && string.IsNullOrWhiteSpace(reason))
        {
            throw new BusinessException(PlatformDomainErrorCodes.ProjectReopenReasonRequired);
        }

        Status = status;
        StatusReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : Check.Length(reason.Trim(), nameof(reason), MaxStatusReasonLength);
    }

    /// <summary>Kapalı projeye görev/finans yazımını reddeder. Okuma ve rapor serbesttir.</summary>
    public void EnsureOpenForWrites()
    {
        if (Status == ProjectStatus.Closed)
        {
            throw new BusinessException(PlatformDomainErrorCodes.ProjectClosed).WithData("Code", Code);
        }
    }
}
