using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

public class Grant : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }

    public string Name { get; set; } = null!;

    public string Issuer { get; set; } = null!;

    /// <summary>
    /// Kurum kaydı. <see cref="Issuer"/> metni kurumun adıyla eşit tutulur; liste, arama ve
    /// eşleştirme metni okumaya devam eder. Kiracının kendi programında boştur.
    /// </summary>
    public Guid? IssuerId { get; private set; }

    public string Description { get; set; } = null!;

    private decimal? _maxAmount;

    /// <summary>
    /// Azami destek tutarı. 0 = "üst limit yok" (katalog sözleşmesi). Kolon NOT NULL olduğu için
    /// <c>null</c> atanırsa 0'a çevrilir: tür nullable kaldığından null yazan her yol (ör. boş
    /// gelen form alanı) kayıt anında veritabanı hatasıyla düşüyordu (DOM-02).
    /// </summary>
    public decimal? MaxAmount
    {
        get => _maxAmount;
        set => _maxAmount = value ?? 0m;
    }

    /// <summary>Asgari destek tutarı. null = alt limit yok (MaxAmount'un aksine kolon nullable).</summary>
    public decimal? MinAmount { get; set; }

    private string _currency = GrantCurrencies.Try;

    /// <summary>
    /// <see cref="MinAmount"/> ve <see cref="MaxAmount"/>'un para birimi (bkz. <see cref="GrantCurrencies"/>).
    /// Desteklenmeyen ya da boş kod TRY'ye düşer. TRY dışında tutarlar firmanın TL verisiyle karşılaştırılmaz.
    /// </summary>
    public string Currency
    {
        get => _currency;
        set => _currency = GrantCurrencies.Normalize(value);
    }

    /// <summary>Tutarlar TL ise firmanın TL bütçesiyle karşılaştırılabilir.</summary>
    public bool HasTryAmounts => GrantCurrencies.IsTry(Currency);

    /// <summary>TL bütçeyle karşılaştırmada/kırpmada kullanılan tavan: tutarlar dövizse null ("tavan yok").</summary>
    public decimal? TryMaxAmount => HasTryAmounts ? MaxAmount : null;

    /// <summary>TL bütçeyle karşılaştırmada kullanılan alt limit: tutarlar dövizse null.</summary>
    public decimal? TryMinAmount => HasTryAmounts ? MinAmount : null;

    public double MinMatchScore { get; set; }

    /// <summary>Resmî çağrı metninin adresi (1b başlığında ve kaynak karşılaştırmada gösterilir).</summary>
    public string? SourceUrl { get; set; }

    /// <summary>
    /// Program logosunun resmî kaynaktaki adresi. Görsel indirilmez, uygulamada gösterilmez (karar 2026-11-28);
    /// yalnız aktarmada taşınır. Yüklenmiş afiş dosyası ayrıdır: <see cref="PosterFileName"/>.
    /// </summary>
    public string? LogoUrl { get; set; }

    // --- Kimlik · resmî duyurunun metin başlıkları ---
    // Eşleştirmeye GİRMEZ; kiracı detayında okunur. Öncelikler ve uygun başvuru sahipleri
    // satır başına bir madde olarak yazılır, istemci satırları listeye çevirir.
    public string? Objective { get; set; }
    public string? Priorities { get; set; }
    public string? EligibleApplicants { get; set; }

    // Faz A: eşleştirme kriterleri (Faz B'de FirmProfile ile örtüşme skoru).
    public int EligibleCompanySizes { get; set; } // CompanySize bit-maskesi (0 = kısıt yok)

    /// <summary>
    /// Başvurabilecek kurum türleri — <see cref="OrganizationType"/> bit maskesi (0 = kısıt yok).
    /// Türü listede olmayan kurum ELENİR (<see cref="GrantEligibilityRule.OrganizationType"/>).
    /// </summary>
    public int EligibleApplicantTypes { get; set; }

    /// <summary>
    /// Program platform kurumlarına hiç açık değil: başvuru sahibi yalnız birey, öğrenci,
    /// okul, üniversite ya da kamu olabilir. İşaretliyse maske ne olursa olsun her kurum elenir.
    /// </summary>
    public bool ClosedToPlatformApplicants { get; set; }

    /// <summary>
    /// Platformda hesabı olmayan başvuru sahipleri — <see cref="ExternalApplicantType"/> bit maskesi (0 = yok/bilinmiyor).
    /// Eşleştirmeye GİRMEZ; kime açık olduğunu anlatır (bkz. <see cref="ClosedToPlatformApplicants"/>).
    /// </summary>
    public int ExternalApplicantTypes { get; set; }

    /// <summary>Türkiye'den katılım koşulu; eleme kuralı <see cref="GrantEligibilityRule.CountryParticipation"/>.</summary>
    public GrantTurkeyParticipation TurkeyParticipation { get; set; }

    /// <summary>Coğrafi kapsam; il kuralını (<see cref="GrantEligibilityRule.Region"/>) yönlendirir.</summary>
    public GrantGeographicScope GeographicScope { get; set; }

    /// <summary>Çağrıların açılma biçimi (sürekli açık, dönemsel…). Eşleştirmeye girmez.</summary>
    public GrantCallCycle CallCycle { get; set; }

    // --- 1b · Uygunluk Şartları ---
    // Hepsi nullable: null = "bu programda böyle bir şart YOK", 0 değil. Firma tarafındaki
    // karşılığı boşsa kural Unknown döner ve firmayı ELEMEZ (bkz. GrantMatchManager.Evaluate).
    public int? MinCompanyAgeYears { get; set; }
    public int? MaxCompanyAgeYears { get; set; }
    public int? MinTrl { get; set; }
    public int? MaxTrl { get; set; }
    public int? MinStaffCount { get; set; }
    public int? MinRdStaffCount { get; set; }
    public decimal? MinRevenue { get; set; }
    public decimal? MaxRevenue { get; set; }
    public bool RequiresConsortium { get; set; }
    public int? MinConsortiumPartners { get; set; }

    // Öncelik puanı içindir, ELEYİCİ DEĞİLDİR — uygunluk değerlendirmesine girmez.
    public bool PrefersFemaleEntrepreneur { get; set; }
    public bool PrefersYoungEntrepreneur { get; set; }

    // --- 1b · Finansal Yapı ---
    // Eş finansman oranı SAKLANMAZ: 100 - SupportRatePercent olarak türetilir.
    public int? SupportRatePercent { get; set; }
    public int? ProjectDurationMonths { get; set; }

    /// <summary>
    /// Host "duyuruda belirtilmemiş" dedi: oran boş kalır ama yayın kapısı onu eksik saymaz. Boş alanla
    /// AYRI tutulur ki unutulan alan sessizce geçmesin. Yalnız host işaretler; kaynak tarayıcısı
    /// işaretlemez, otomatik yayın kapısı bu yüzden okunamayan oranda sıkı kalır.
    /// </summary>
    public bool SupportRateUnspecified { get; set; }

    /// <summary>Proje süresi için aynı sözleşme (<see cref="SupportRateUnspecified"/>).</summary>
    public bool ProjectDurationUnspecified { get; set; }

    public GrantRepaymentType RepaymentType { get; set; }

    /// <summary>Desteğin biçimi (nakdî hibe, teknik destek, kredi…). Eşleştirmeye girmez.</summary>
    public GrantSupportType SupportType { get; set; }

    public bool HasAdvancePayment { get; set; }
    public bool RequiresGuaranteeLetter { get; set; }

    // --- 1b · Süreç Şablonu ---
    /// <summary>Programın kullandığı aşama şablonu (3b). null = şablon seçilmemiş.</summary>
    public Guid? StageTemplateId { get; set; }

    // --- 12b · Program afişi ---
    /// <summary>
    /// Afişin App_Data/uploads altındaki saklanan adı. null = afiş yok; kiracı kartı kuruma
    /// özel iki tonlu zemin çizer. Proje kapağıyla aynı sözleşme: dosyayı diske yazmak ve
    /// eskisini silmek Web katmanının işidir, burada yalnız ad tutulur.
    /// </summary>
    public string? PosterFileName { get; private set; }

    public ICollection<GrantCall> Calls { get; set; } = new List<GrantCall>();
    public ICollection<GrantCriteriaTag> CriteriaTags { get; set; } = new List<GrantCriteriaTag>();
    public ICollection<GrantEligibleCostItem> EligibleCostItems { get; set; } = new List<GrantEligibleCostItem>();
    public ICollection<GrantDocumentRequirement> DocumentRequirements { get; set; } = new List<GrantDocumentRequirement>();

    public Grant()
    {
    }

    // GÜNCELLENEN CONSTRUCTOR:
    // 4. sıraya 'decimal maxAmount' koyduk ki hata düzelisn.
    public Grant(Guid id, string name, string issuer, decimal maxAmount, double minMatchScore)
        : base(id)
    {
        Name = name;
        Issuer = issuer;
        MaxAmount = maxAmount; // Gelen sayıyı buraya atıyoruz
        MinMatchScore = minMatchScore;
        Description = ""; // Açıklama boş kalsın şimdilik
    }

    public void SetIssuer(GrantIssuer issuer)
    {
        IssuerId = issuer.Id;
        Issuer = issuer.Name;
    }

    /// <summary>Değer girilmişse "belirtilmemiş" işareti anlamını yitirir; ikisi birlikte durmaz.</summary>
    public void ClearUnspecifiedWhenValued()
    {
        if (SupportRatePercent.HasValue)
        {
            SupportRateUnspecified = false;
        }
        if (ProjectDurationMonths.HasValue)
        {
            ProjectDurationUnspecified = false;
        }
    }

    /// <summary>
    /// Aralık şartlarında en az değer en fazla değeri geçemez. Ters aralık eşleştirmede her firma için
    /// "karşılamıyor" sayılır ve programı sessizce herkese kapatır; kayıt anında reddedilir.
    /// <see cref="MaxAmount"/> 0 ise "üst limit yok" demektir (katalog sözleşmesi) ve karşılaştırılmaz.
    /// </summary>
    public void EnsureRangesValid() => EnsureRangesValid(
        MinCompanyAgeYears, MaxCompanyAgeYears, MinTrl, MaxTrl, MinRevenue, MaxRevenue, MinAmount, MaxAmount);

    /// <summary>
    /// Aynı kural, entity'ye YAZMADAN önce girdi üzerinde. 🔴 Önce doğrula, sonra değiştir: izlenen entity
    /// değiştirildikten sonra atılan istisna, işlemsiz bir UoW'da (test ortamı) denetim önleyicisinin
    /// SaveChanges'ı ile yine de kalıcı olabiliyor.
    /// </summary>
    public static void EnsureRangesValid(
        int? minCompanyAgeYears, int? maxCompanyAgeYears,
        int? minTrl, int? maxTrl,
        decimal? minRevenue, decimal? maxRevenue,
        decimal? minAmount, decimal? maxAmount)
    {
        if (minCompanyAgeYears > maxCompanyAgeYears)
            throw new BusinessException(PlatformDomainErrorCodes.GrantRangeCompanyAgeInverted);
        if (minTrl > maxTrl)
            throw new BusinessException(PlatformDomainErrorCodes.GrantRangeTrlInverted);
        if (minRevenue > maxRevenue)
            throw new BusinessException(PlatformDomainErrorCodes.GrantRangeRevenueInverted);
        if (maxAmount is > 0 && minAmount > maxAmount)
            throw new BusinessException(PlatformDomainErrorCodes.GrantRangeAmountInverted);
    }

    /// <summary>12b · Boş ad afişi kaldırır.</summary>
    public void SetPoster(string? storedFileName)
    {
        PosterFileName = string.IsNullOrWhiteSpace(storedFileName) ? null : storedFileName.Trim();
    }
}
