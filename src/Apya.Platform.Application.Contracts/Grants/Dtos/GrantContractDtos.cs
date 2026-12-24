using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Sözleşmenin temel bilgileri. Taslakta hepsi boş kalabilir.</summary>
public abstract class GrantContractTermsDto
{
    [StringLength(GrantContractConsts.MaxContractNoLength, ErrorMessage = "Sözleşme no en fazla {1} karakter olabilir.")]
    public string? ContractNo { get; set; }
    public DateTime? SignedOn { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Currency { get; set; }

    [Range(0, 999_999_999_999.99, ErrorMessage = "Toplam bütçe geçersiz.")]
    public decimal? TotalBudget { get; set; }

    [Range(0, 999_999_999_999.99, ErrorMessage = "Hibe tutarı geçersiz.")]
    public decimal? GrantAmount { get; set; }

    [Range(0, 100, ErrorMessage = "Destek oranı 0 ile 100 arasında olmalıdır.")]
    public decimal? SupportRatePercent { get; set; }

    /// <summary>Sihirbazda kalınan adım.</summary>
    public int CurrentStep { get; set; } = 1;

    public GrantContractPlanDto Plan { get; set; } = new();

    /// <summary>
    /// Okunan sürümün damgası; arada başkası kaydettiyse kayıt reddedilir, yazdığı ezilmez.
    /// Boşsa "açtığımda kayıt yoktu" demektir: arada açılmış kaydın üstüne de yazılmaz.
    /// </summary>
    public string? ConcurrencyStamp { get; set; }
}

public class GrantContractDto : GrantContractTermsDto
{
    /// <summary>Kayıt henüz açılmadıysa null.</summary>
    public Guid? Id { get; set; }
    public Guid GrantApplicationId { get; set; }
    public GrantContractStatus Status { get; set; }
    public List<GrantContractFileDto> Files { get; set; } = [];

    public string? DifferenceReason { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovedByName { get; set; }
    public GrantPartyRole? ApprovedByRole { get; set; }

    public Guid? ProjectId { get; set; }
    public string SuggestedProjectName { get; set; } = string.Empty;

    /// <summary>Karar kaydındaki onaylanan tutar; hibe tutarıyla karşılaştırılır.</summary>
    public decimal? ApprovedAmount { get; set; }

    /// <summary>Onaylanan tutarın (programın) para birimi; sözleşmeninkinden farklıysa karşılaştırma yapılmaz.</summary>
    public string ApprovedCurrency { get; set; } = string.Empty;

    /// <summary>Taslak düzenlenebilir mi: yazma izni var, plan onaylanmamış, proje kurulmamış.</summary>
    public bool CanWrite { get; set; }

    /// <summary>Belge neden yapay zekâyla okunamıyor (paket, izin, rıza); okunabiliyorsa null.</summary>
    public string? AiUnavailableReason { get; set; }
}

public class GrantContractFileDto
{
    public Guid Id { get; set; }
    public GrantContractFileKind Kind { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string UploaderName { get; set; } = string.Empty;
    public DateTime CreationTime { get; set; }

    public GrantContractFileReadStatus ReadStatus { get; set; }

    /// <summary>Okuma neden sonuçsuz kaldı; kullanıcının dilinde.</summary>
    public string? ReadError { get; set; }

    /// <summary>Belge okuma sınırından uzundu; kalanı okunmadı.</summary>
    public bool IsTruncated { get; set; }

    /// <summary>Okuma şimdi istenebilir mi: türü okunabiliyor, okunmamış ve süren okuması yok.</summary>
    public bool CanRequestRead { get; set; }

    /// <summary>Belgeden okunan öneriler; okunmadıysa null.</summary>
    public GrantContractProposalDto? Proposal { get; set; }
}

/// <summary>Belgeden okunan öneri. Taslağa kendiliğinden geçmez, bölüm bölüm onaylanır.</summary>
public class GrantContractProposalDto
{
    public GrantContractProposalTermsDto Terms { get; set; } = new();
    public List<GrantContractPlanBudgetLineDto> BudgetLines { get; set; } = [];
    public List<GrantContractPlanWorkStepDto> WorkSteps { get; set; } = [];
    public List<GrantContractPlanTaskDto> Tasks { get; set; } = [];

    /// <summary>Karar bekleyen bölümler.</summary>
    public List<GrantContractProposalSection> Pending { get; set; } = [];
}

public class GrantContractProposalTermsDto
{
    public string? ContractNo { get; set; }
    public DateTime? SignedOn { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Currency { get; set; }
    public decimal? TotalBudget { get; set; }
    public decimal? GrantAmount { get; set; }
    public decimal? SupportRatePercent { get; set; }
}

public class RequestGrantContractReadInput
{
    public Guid ApplicationId { get; set; }
    public Guid FileId { get; set; }
    public string? ConcurrencyStamp { get; set; }
}

public class DecideGrantContractProposalInput
{
    public Guid ApplicationId { get; set; }
    public Guid FileId { get; set; }

    [EnumDataType(typeof(GrantContractProposalSection), ErrorMessage = "Öneri bölümü geçersiz.")]
    public GrantContractProposalSection Section { get; set; }

    /// <summary>Taslağa alınacak satırların anahtarları; boşsa bölümün hiçbir önerisi alınmaz.</summary>
    public List<string> AcceptedKeys { get; set; } = [];

    public string? ConcurrencyStamp { get; set; }
}

public class GrantContractPlanDto
{
    public List<GrantContractPlanBudgetLineDto> BudgetLines { get; set; } = [];
    public List<GrantContractPlanWorkStepDto> WorkSteps { get; set; } = [];
    public List<GrantContractPlanTaskDto> Tasks { get; set; } = [];

    /// <summary>Kalemlerin toplamı; sunucu hesaplar, girdide yok sayılır.</summary>
    public decimal BudgetTotal { get; set; }
}

public class GrantContractPlanBudgetLineDto
{
    [Required]
    public string Key { get; set; } = string.Empty;
    public string? ParentKey { get; set; }
    public string? Name { get; set; }

    [Range(0, 999_999_999_999.99, ErrorMessage = "Kalem tutarı geçersiz.")]
    public decimal Amount { get; set; }

    [Range(0, 999_999_999_999.99, ErrorMessage = "Hibe payı geçersiz.")]
    public decimal? GrantAmount { get; set; }
    public GrantContractPlanSourceDto? Source { get; set; }
}

public class GrantContractPlanWorkStepDto
{
    [Required]
    public string Key { get; set; } = string.Empty;
    public string? Name { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public GrantContractPlanSourceDto? Source { get; set; }
}

public class GrantContractPlanTaskDto
{
    [Required]
    public string Key { get; set; } = string.Empty;
    public string? Title { get; set; }
    public DateTime? DueDate { get; set; }
    public string? WorkStepKey { get; set; }
    public string? BudgetLineKey { get; set; }
    public GrantContractPlanSourceDto? Source { get; set; }
}

/// <summary>Satırın belgede okunduğu yer; elle ya da şablonla girilen satırda yoktur.</summary>
public class GrantContractPlanSourceDto
{
    public Guid FileId { get; set; }
    public int? Page { get; set; }
    public int Confidence { get; set; }
    public string? Excerpt { get; set; }
}

public class SaveGrantContractInput : GrantContractTermsDto
{
    public Guid ApplicationId { get; set; }
}

public class ApproveGrantContractInput
{
    public Guid ApplicationId { get; set; }

    [Required(ErrorMessage = "Proje adı zorunludur.")]
    [StringLength(GrantContractConsts.MaxProjectNameLength, ErrorMessage = "Proje adı en fazla {1} karakter olabilir.")]
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>Kalem toplamı sözleşme toplamını tutmuyorsa zorunlu.</summary>
    [StringLength(GrantContractConsts.MaxDifferenceReasonLength, ErrorMessage = "Gerekçe en fazla {1} karakter olabilir.")]
    public string? DifferenceReason { get; set; }

    public string? ConcurrencyStamp { get; set; }
}

public class GrantContractApprovalResultDto
{
    public Guid ProjectId { get; set; }
    public string ProjectCode { get; set; } = string.Empty;
    public int BudgetLineCount { get; set; }
    public int WorkStepCount { get; set; }
    public int TaskCount { get; set; }
}

/// <summary>Diske yazılmış dosyanın kaydı. Saklanan adı taşıdığı için uzaktan kabul edilmez.</summary>
public class RegisterGrantContractFileInput
{
    public Guid ApplicationId { get; set; }

    [EnumDataType(typeof(GrantContractFileKind), ErrorMessage = "Dosya türü geçersiz.")]
    public GrantContractFileKind Kind { get; set; }

    [Required]
    [StringLength(GrantContractConsts.MaxFileNameLength)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(GrantContractConsts.MaxFileNameLength, ErrorMessage = "Dosyanın adı en fazla {1} karakter olabilir.")]
    public string OriginalFileName { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public string? ConcurrencyStamp { get; set; }
}
