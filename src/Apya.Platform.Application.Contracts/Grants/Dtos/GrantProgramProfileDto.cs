using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// Program künyesi: hibe programının merkezdeki tek tanımı. Bütün sekmeler tek çağrıda gelir.
/// Firma da okur; yalnız merkeze ait alanlar (eksikler, dosya sayısı, taslak dönem, şablonun
/// kaç programda kullanıldığı) firmada boştur.
/// </summary>
public class GrantProgramProfileDto
{
    public Guid GrantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public Guid? IssuerId { get; set; }
    public string? Description { get; set; }
    public string? SourceUrl { get; set; }

    /// <summary>Başvuruya açık dönem; yoksa null.</summary>
    public string? OpenPeriod { get; set; }

    /// <summary>Merkezde ve "Künyeyi yönet" izni var. false ise ekranda düzenleme öğesi hiç basılmaz.</summary>
    public bool CanEdit { get; set; }

    /// <summary>Bu programdaki hibe dosyası sayısı; firmada ve dosyaları göremeyen kullanıcıda null.</summary>
    public int? FileCount { get; set; }

    // --- İsterler ve finansal yapı ---
    public int? SupportRatePercent { get; set; }
    public bool SupportRateUnspecified { get; set; }
    public decimal? MinAmount { get; set; }

    /// <summary>0 = üst sınır yok (katalog sözleşmesi).</summary>
    public decimal? MaxAmount { get; set; }
    public string Currency { get; set; } = "TRY";
    public int? ProjectDurationMonths { get; set; }
    public bool ProjectDurationUnspecified { get; set; }
    public bool HasAdvancePayment { get; set; }
    public bool RequiresGuaranteeLetter { get; set; }

    /// <summary>OrganizationType bit maskesi (0 = kısıt yok).</summary>
    public int EligibleApplicantTypes { get; set; }
    public bool ClosedToPlatformApplicants { get; set; }
    public GrantGeographicScope GeographicScope { get; set; }
    public List<string> Provinces { get; set; } = new();
    public List<string> Sectors { get; set; } = new();

    public List<GrantProgramPeriodDto> Periods { get; set; } = new();

    /// <summary>Künye eksikleri; firmada boş.</summary>
    public List<GrantProgramGapDto> Gaps { get; set; } = new();

    /// <summary>Programda geçerli adresler: kurumdan gelenler ve programa özgü olanlar.</summary>
    public List<GrantSystemDto> Systems { get; set; } = new();

    /// <summary>Kurumun resmî dosyaları, yalnız güncel sürümler; aşama sırasıyla, aşamasızlar önde.</summary>
    public List<GrantProgramFileDto> Files { get; set; } = new();

    // --- Yapılacaklar ---
    public string? StageTemplateName { get; set; }

    /// <summary>Aynı şablonu kullanan program sayısı (bu program dahil); firmada 0.</summary>
    public int StageTemplateProgramCount { get; set; }
    public List<GrantProgramStepDto> Steps { get; set; } = new();
    public List<GrantReportRuleDto> ReportRules { get; set; } = new();

    // --- Evrak ve bütçe ---
    public List<GrantDocumentRequirementDto> Documents { get; set; } = new();
    public List<GrantEligibleCostItemDto> CostItems { get; set; } = new();
}

public class GrantProgramPeriodDto
{
    public Guid GrantCallId { get; set; }
    public string Period { get; set; } = string.Empty;
    public GrantCallStatus Status { get; set; }
    public DateTime? OpenDate { get; set; }
    public DateTime? Deadline { get; set; }
}

public class GrantProgramGapDto
{
    public GrantProgramGapKind Kind { get; set; }

    /// <summary>Boş alanın anahtarı; yalnız <see cref="GrantProgramGapKind.MissingField"/>.</summary>
    public string? Field { get; set; }

    /// <summary>Yapılacağı olmayan aşama; yalnız <see cref="GrantProgramGapKind.NoTasksInPhase"/>.</summary>
    public GrantFilePhase? Phase { get; set; }

    /// <summary>Adresi olmayan amaç; yalnız <see cref="GrantProgramGapKind.NoSystem"/>.</summary>
    public GrantSystemPurpose? Purpose { get; set; }

    /// <summary>Şablonu olmayan rapor; yalnız <see cref="GrantProgramGapKind.NoReportTemplate"/>.</summary>
    public string? ReportName { get; set; }
}

public class GrantProgramStepDto
{
    public Guid Id { get; set; }

    /// <summary>Adım bir aşamaya eşlenmemişse null.</summary>
    public GrantFilePhase? Phase { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Note { get; set; }
    public GrantPartyRole Owner { get; set; }

    /// <summary>İşin yapıldığı kurum sistemi; null = gerekmiyor.</summary>
    public GrantSystemPurpose? SystemPurpose { get; set; }

    /// <summary>O amaçla programda geçerli sistemin adı; adres tanımlı değilse null.</summary>
    public string? SystemName { get; set; }
    public string? SystemUrl { get; set; }

    /// <summary>true = kanıt ve danışman onayı; false = beyan yeter.</summary>
    public bool RequiresEvidence { get; set; }
    public string? RequiredDocumentsNote { get; set; }
    public string? CompletionCondition { get; set; }
}

/// <summary>Çağrılar › Programlar satırı.</summary>
public class GrantProgramListItemDto
{
    public Guid GrantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public Guid? IssuerId { get; set; }
    public string? OpenPeriod { get; set; }
    public DateTime? Deadline { get; set; }
    public int GapCount { get; set; }
}
