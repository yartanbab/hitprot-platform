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

    /// <summary>Dosyanın programı; başlıktaki "Program künyesi" bağlantısı.</summary>
    public Guid GrantId { get; set; }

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

    /// <summary>İşin yapıldığı bölüm; Özet'teki satır buraya bağlanır.</summary>
    public GrantFileSection Section { get; set; }
}

/// <summary>
/// Hibe dosyaları listesinin satırı. Başvuru kaydı doğmamış dosyada <see cref="ApplicationId"/> boştur
/// ve dosya <see cref="InterestId"/> ile açılır. İki taraf da aynı ucu okur (bkz. <see cref="GrantFileHeaderDto"/>).
/// </summary>
public class GrantFileListItemDto
{
    public Guid? ApplicationId { get; set; }
    public Guid? InterestId { get; set; }

    /// <summary>Yalnız danışmanda dolu.</summary>
    public string? FirmName { get; set; }

    public string GrantName { get; set; } = null!;
    public string Issuer { get; set; } = null!;
    public string? Period { get; set; }

    public GrantFilePhase Phase { get; set; }
    public GrantFilePhaseDetail Detail { get; set; }
    public GrantFileListGroup Group { get; set; }

    /// <summary>Dosya başlığındaki listenin ilk işi; satır ile dosya aynı şeyi söyler.</summary>
    public GrantFileActionDto Next { get; set; } = null!;

    /// <summary>Sıradaki işin son tarihine kalan gün; geçtiyse eksi, tarihi yoksa null.</summary>
    public int? DaysRemaining { get; set; }

    public DateTime? AppliedDate { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public decimal? ApprovedAmount { get; set; }
}

/// <summary>
/// Özet bölümü: program koşulları, dosyanın tarihleri ve son hareketler.
/// 🔴 Başlıkla aynı kural: danışmanlık saati, başarı primi, tahmini gelir ve iç not buraya KONMAZ.
/// </summary>
public class GrantFileSummaryDto
{
    public int? SupportRatePercent { get; set; }
    public bool SupportRateUnspecified { get; set; }

    /// <summary>Programın azami desteği; 0 "üst sınır girilmemiş" demektir (katalog sözleşmesi).</summary>
    public decimal MaxAmount { get; set; }
    public string Currency { get; set; } = null!;

    public int? ProjectDurationMonths { get; set; }
    public bool ProjectDurationUnspecified { get; set; }

    public DateTime? InterestSentAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public GrantDecisionOutcome? DecisionOutcome { get; set; }
    public DateTime? DecidedOn { get; set; }
    public decimal? ApprovedAmount { get; set; }

    public List<GrantFileDateDto> Dates { get; set; } = new();
    public List<GrantDetailActivityDto> Activities { get; set; } = new();

    /// <summary>Yazma izni var ve dosya açık: karara bağlanmış ilgide yazışma yalnız okunur.</summary>
    public bool CanSendMessage { get; set; }
}

/// <summary>Süreç açılmadan hibe dosyasına yazılan mesaj.</summary>
public class SendGrantInterestMessageInput
{
    [Required(ErrorMessage = "İlgi kaydı zorunludur.")]
    public Guid InterestId { get; set; }

    [Required(ErrorMessage = "Mesaj boş olamaz.")]
    [StringLength(1000, ErrorMessage = "Mesaj en fazla 1000 karakter olabilir.")]
    public string Body { get; set; } = null!;
}

public enum GrantFileDateKind
{
    CallDeadline = 0,
    Meeting = 1,
    AppealDeadline = 2,
    Milestone = 3,
    Report = 4,
    Payment = 5,
    ProjectEnd = 6
}

/// <summary>Dosyada hâlâ açık olan bir tarih. Tamamlanan iş listeye girmez.</summary>
public class GrantFileDateDto
{
    public GrantFileDateKind Kind { get; set; }
    public DateTime Date { get; set; }

    /// <summary>Kilometre taşı ya da rapor adı, ödemede sıra numarası; diğerlerinde null.</summary>
    public string? Subject { get; set; }

    public bool IsOverdue { get; set; }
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

    /// <summary>Başvuru dosyasını yükleyebilir mi; gönderimden sonra da açık kalır.</summary>
    public bool CanWrite { get; set; }

    /// <summary>Onaylı evrak yoksa dosya evraklardan üretilemez.</summary>
    public bool HasApprovedDocument { get; set; }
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
