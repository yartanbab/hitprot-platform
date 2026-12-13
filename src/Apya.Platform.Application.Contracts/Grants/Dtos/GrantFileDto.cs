using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// Hibe dosyasının kimliği. Süreç açılmadan önce dosya ilgi kimliğiyle, açıldıktan sonra başvuru
/// kimliğiyle açılır; ikisi de verilirse başvuru geçerlidir.
/// </summary>
public class GrantFileKeyInput
{
    public Guid? ApplicationId { get; set; }
    public Guid? InterestId { get; set; }
}

/// <summary>
/// Dosyanın bütün sayfalarında aynı görünen başlık.
///
/// <para>🔴 İki taraf da aynı ucu okur: danışmanlık saati, başarı primi, tahmini gelir ve danışmanın
/// iç notu buraya KONMAZ.</para>
/// </summary>
public class GrantFileHeaderDto
{
    public Guid? ApplicationId { get; set; }
    public Guid? InterestId { get; set; }
    public Guid? ProjectId { get; set; }

    /// <summary>Yalnız danışmanda dolu: danışan kendi adını başlıkta görmek zorunda değil.</summary>
    public string? FirmName { get; set; }

    public string GrantName { get; set; } = null!;
    public string Issuer { get; set; } = null!;
    public string? Period { get; set; }
    public DateTime? CallDeadline { get; set; }

    public GrantFilePhase Phase { get; set; }
    public GrantFilePhaseDetail Detail { get; set; }

    public bool IsConsultant { get; set; }
    public bool CanWrite { get; set; }

    public List<GrantFileSectionDto> Sections { get; set; } = new();
    public List<GrantFileActionDto> Actions { get; set; } = new();
}

public class GrantFileSectionDto
{
    public GrantFileSection Section { get; set; }
    public bool IsEnabled { get; set; }

    /// <summary>Müdahaleyi açan olay; etkin olmayan bölümde kullanıcıya söylenir.</summary>
    public GrantFileUnlockEvent UnlockEvent { get; set; }
}

/// <summary>Hibe dosyasındaki tek bir "sıradaki iş": ne, kimde, ne zamana kadar.</summary>
public class GrantFileActionDto
{
    public GrantNextAction Action { get; set; }

    /// <summary>İşin sayısı (ör. eksik evrak adedi); sayısı olmayan işte 0.</summary>
    public int Value { get; set; }

    public GrantPartyRole Party { get; set; }
    public DateTime? DueDate { get; set; }

    /// <summary>İşin konusu (ör. rapor adı); yoksa null.</summary>
    public string? Subject { get; set; }
}

/// <summary>
/// "Fikir ve görüşme" bölümü: firmanın yazdığı fikir, danışmanın yanıtı ve görüşme.
/// 🔴 Danışmanın iç notu (<c>ConsultantNote</c>) burada YOKTUR.
/// </summary>
public class GrantFileIdeaDto
{
    /// <summary>Eski dosyalarda ilgi kaydı olmayabilir; o zaman false ve diğer alanlar boştur.</summary>
    public bool HasInterest { get; set; }

    public DateTime? SentAt { get; set; }
    public GrantInterestStatus? Status { get; set; }
    public string? HostFeedback { get; set; }

    public string? Note { get; set; }
    public string? ProblemStatement { get; set; }
    public string? TargetAudience { get; set; }
    public string? PlannedActivities { get; set; }
    public string? DurationAndPartners { get; set; }
    public string? SupportNeeds { get; set; }
    public string? PriorExperience { get; set; }
    public string? TeamStructure { get; set; }
    public string? Stakeholders { get; set; }
    public decimal? EstimatedBudget { get; set; }
    public DateTime? TargetStartDate { get; set; }

    public GrantMeetingDto? Meeting { get; set; }
}

/// <summary>"Başvuru kaydı" bölümü: başvuru tarihi, saklanan dosya ve gönderim beyanı.</summary>
public class GrantFileRecordDto
{
    public DateTime? SubmittedAt { get; set; }
    public DateTime? CallDeadline { get; set; }
    public bool HasPackage { get; set; }
    public DateTime? PackageCreatedAt { get; set; }

    /// <summary>Henüz onaylanmamış zorunlu evrak sayısı. Beyanı engellemez, yalnız uyarılır.</summary>
    public int MissingDocumentCount { get; set; }

    public bool CanDeclare { get; set; }
}

/// <summary>Programın istediği evrak; başvuru kaydı doğmadan Belgeler sekmesinde salt okunur gösterilir.</summary>
public class GrantFileRequirementDto
{
    public string Name { get; set; } = null!;
    public GrantDocumentObligation Obligation { get; set; }
    public GrantPartyRole UploaderParty { get; set; }
}

public class DeclareGrantSubmissionInput
{
    [Required]
    public Guid ApplicationId { get; set; }

    /// <summary>Başvurunun kurumun sistemine yapıldığı gün.</summary>
    [Required]
    public DateTime? AppliedOn { get; set; }
}
