using System;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// 1b · Hibe Parametre Formu'nun okuma modeli. Programın tüm parametreleri + formun
/// durum göstergeleri (tamamlanma, eksik zorunlu alanlar, yayına uygunluk) tek yükte döner.
/// </summary>
public class GrantParameterDto : EntityDto<Guid>
{
    // --- Program Kimliği ---
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SourceUrl { get; set; }
    /// <summary>Program logosunun adresi; yalnız aktarmada taşınır, ekranda gösterilmez.</summary>
    public string? LogoUrl { get; set; }
    public string? Objective { get; set; }
    public string? Priorities { get; set; }
    public string? EligibleApplicants { get; set; }

    /// <summary>12b · Afişin saklanan adı; adres istemcide /file/get/ ile kurulur (proje kapağıyla aynı).</summary>
    public string? PosterFileName { get; set; }

    // --- Uygunluk Şartları ---
    public int EligibleCompanySizes { get; set; }
    /// <summary>Başvurabilecek kurum türleri — OrganizationType bit maskesi (0 = kısıt yok).</summary>
    public int EligibleApplicantTypes { get; set; }
    /// <summary>Platform kurumlarına kapalı (yalnız birey/okul/kamu başvurur).</summary>
    public bool ClosedToPlatformApplicants { get; set; }
    /// <summary>Platformda hesabı olmayan başvuru sahipleri — ExternalApplicantType bit maskesi.</summary>
    public int ExternalApplicantTypes { get; set; }
    public GrantTurkeyParticipation TurkeyParticipation { get; set; }
    public GrantGeographicScope GeographicScope { get; set; }
    public GrantCallCycle CallCycle { get; set; }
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
    public bool PrefersFemaleEntrepreneur { get; set; }
    public bool PrefersYoungEntrepreneur { get; set; }
    public List<GrantCriteriaTagDto> CriteriaTags { get; set; } = new();

    // --- Finansal Yapı ---
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    /// <summary>Tutarların para birimi (TRY/EUR/USD/GBP).</summary>
    public string Currency { get; set; } = "TRY";
    public int? SupportRatePercent { get; set; }

    /// <summary>Türetilmiş, salt-okunur: 100 − destek oranı. Saklanmaz.</summary>
    public int? CoFinancingRatePercent { get; set; }

    public int? ProjectDurationMonths { get; set; }
    public bool SupportRateUnspecified { get; set; }
    public bool ProjectDurationUnspecified { get; set; }
    public GrantRepaymentType RepaymentType { get; set; }
    public GrantSupportType SupportType { get; set; }
    public bool HasAdvancePayment { get; set; }
    public bool RequiresGuaranteeLetter { get; set; }
    public List<GrantEligibleCostItemDto> EligibleCostItems { get; set; } = new();

    // --- Evrak & Belgeler ---
    public List<GrantDocumentRequirementDto> DocumentRequirements { get; set; } = new();

    // --- Süreç Şablonu ---
    public Guid? StageTemplateId { get; set; }
    public string? StageTemplateName { get; set; }
    public int StageStepCount { get; set; }

    // --- Eşleştirme eşiği ---
    public double MinMatchScore { get; set; }

    // --- Form durumu ---
    /// <summary>Dolu parametrelerin toplam parametreye oranı (%). Sol navdaki ilerleme çubuğu.</summary>
    public int CompletionPercent { get; set; }

    /// <summary>Yayın için eksik zorunlu alanların ANAHTARLARI — metin istemcide yerelleştirilir.</summary>
    public List<string> MissingRequiredFields { get; set; } = new();

    /// <summary>Yayınlanmayı bekleyen taslak çağrı sayısı.</summary>
    public int DraftCallCount { get; set; }

    /// <summary>Yayınla düğmesi: eksik zorunlu alan yoksa VE yayınlanacak taslak çağrı varsa aktif.</summary>
    public bool CanPublish { get; set; }

    // --- 10b · Nereden geldi ---

    /// <summary>Yedi eleme şartının her biri için kaynak. Çıkarıcının okumadığı şart daima Elle.</summary>
    public List<GrantRuleSourceDto> RuleSources { get; set; } = new();

    /// <summary>Son taslak çağrıda resmî metinden değer okunan alan sayısı (başlık cümlesi).</summary>
    public int DraftFieldCount { get; set; }

    /// <summary>Bunlardan host'un henüz onaylamadığı alan sayısı.</summary>
    public int DraftPendingCount { get; set; }
}

/// <summary>10b · Bir eleme şartının kaynağı.</summary>
public class GrantRuleSourceDto
{
    public GrantEligibilityRule Rule { get; set; }

    public GrantParameterSource Source { get; set; }

    /// <summary>
    /// Resmî metinden okunan değer — yalnız <see cref="GrantParameterSource.MetindenFarkli"/>
    /// durumunda dolu. Cümleyi istemci, programın kendi değeriyle AYNI biçimlendiriciyle kurar.
    /// </summary>
    public GrantRuleValuesDto? SourceValues { get; set; }
}

/// <summary>Kaynak metinden okunabilen şart değerleri (çıkarıcının tanıdığı alanlar).</summary>
public class GrantRuleValuesDto
{
    public int EligibleCompanySizes { get; set; }
    public int? MinCompanyAgeYears { get; set; }
    public int? MinTrl { get; set; }
    public int? MaxTrl { get; set; }
    public int? MinRdStaffCount { get; set; }
    public bool RequiresConsortium { get; set; }
}
