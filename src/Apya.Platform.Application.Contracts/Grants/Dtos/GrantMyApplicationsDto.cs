using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// 6a · Kiracı · Başvurularım. Firmanın kendi başvuruları; her satır "sıradaki iş
/// kimde" sorusuna cevap verir.
/// </summary>
public class GrantMyApplicationsDto
{
    // --- Beşli KPI (tasarım 6a) ---
    public int OpenCount { get; set; }
    public int ApprovedCount { get; set; }

    /// <summary>Firmadan beklenen iş sayısı: evrak + doldurulmamış form bölümü.</summary>
    public int WaitingOnYouCount { get; set; }

    /// <summary>
    /// Onaylanan başvurularda tahsil edilen tutar, para birimi başına (programın para birimi).
    /// Farklı para birimleri toplanmaz: kur çevrimi yok.
    /// </summary>
    public List<GrantCurrencyAmountDto> CollectedAmounts { get; set; } = new();

    /// <summary>En yakın son başvuru tarihine kalan gün; açık başvuru yoksa null.</summary>
    public int? NearestDeadlineDays { get; set; }

    public List<GrantMyApplicationRowDto> Items { get; set; } = new();
}

public class GrantMyApplicationRowDto
{
    public Guid Id { get; set; }
    public Guid GrantCallId { get; set; }
    public string GrantName { get; set; } = null!;
    public string Issuer { get; set; } = null!;
    public string? Period { get; set; }

    /// <summary>Hibe dosyasındaki aşamanın adı (yerelleştirilmiş).</summary>
    public string? StageName { get; set; }
    public GrantApplicationStage Stage { get; set; }

    /// <summary>Aşama ilerlemesi (%).</summary>
    public int ProgressPercent { get; set; }

    /// <summary>Talep edilen destek; onaylandıysa onaylanan tutar.</summary>
    public decimal? Amount { get; set; }
    public bool IsApprovedAmount { get; set; }

    /// <summary>
    /// <see cref="Amount"/> para birimi: onaylıysa programınki (<see cref="Currency"/>); talep edilen
    /// destek başvuru bütçesinden hesaplanır, o bütçe TL girilir.
    /// </summary>
    public string AmountCurrency { get; set; } = GrantCurrencies.Try;

    public DateTime? Deadline { get; set; }
    public int? DaysRemaining { get; set; }
    public DateTime? SubmittedAt { get; set; }

    // --- Sıradaki iş ---
    public GrantPartyRole PendingParty { get; set; }
    public GrantNextAction NextAction { get; set; }

    /// <summary>Sıradaki işin sayısal bağlamı (eksik evrak, boş alan sayısı).</summary>
    public int NextActionValue { get; set; }

    public string? AssignedUserName { get; set; }

    /// <summary>Dönüştürülmüş başvuruda proje kimliği — "Projeye git" bağlantısı.</summary>
    public Guid? ProjectId { get; set; }

    public decimal CollectedAmount { get; set; }

    /// <summary>Programın para birimi: onaylanan ve tahsil edilen tutar bu birimdedir (kur çevrimi yok).</summary>
    public string Currency { get; set; } = GrantCurrencies.Try;

    public bool IsClosed { get; set; }

    /// <summary>6b · Kurum kararı red mi — satır uyarı zeminiyle gösterilir.</summary>
    public bool IsRejected { get; set; }

    /// <summary>İtiraz penceresine kalan gün; pencere kapalıysa null.</summary>
    public int? AppealDaysLeft { get; set; }

    /// <summary>
    /// LIF-11 · İtiraz gönderildi, kurum henüz yanıtlamadı. Bu sırada satır KAPANMIŞ sayılmaz:
    /// pencere "kapalı" (ikinci kez gönderilemez) ama dosya kurumda bekliyor.
    /// </summary>
    public bool AppealPending { get; set; }

    /// <summary>H-03 · Son mesaj danışmandan geldi; firma yanıt vermeli (açık başvurularda).</summary>
    public bool AwaitingReply { get; set; }
}

/// <summary>Tek para birimindeki tutar.</summary>
public class GrantCurrencyAmountDto
{
    public string Currency { get; set; } = GrantCurrencies.Try;
    public decimal Amount { get; set; }
}

/// <summary>
/// 6a · Satırdaki "sıradaki iş". Cümle sunucuda kurulmaz; anahtar + sayı döner,
/// metni istemci yerelleştirir.
/// </summary>
public enum GrantNextAction
{
    /// <summary>Form bölümleri eksik — firma dolduracak.</summary>
    CompleteForm = 0,

    /// <summary>Zorunlu evrak bekleniyor — firma yükleyecek.</summary>
    UploadDocuments = 1,

    /// <summary>Danışmanda: inceleme ya da kuruma gönderim.</summary>
    WaitingOnConsultant = 2,

    /// <summary>Kurumdan yanıt bekleniyor.</summary>
    WaitingOnInstitution = 3,

    /// <summary>Proje yürütülüyor.</summary>
    InProject = 4,

    /// <summary>Kapandı; yapılacak iş yok.</summary>
    Done = 5,

    // --- Hibe dosyası başlığındaki liste (GrantFileActionDto); yukarıdaki tekil cevap bunları üretmez. ---

    /// <summary>İlgi iletildi — danışman inceleyip süreci açacak.</summary>
    ReviewInterest = 6,

    /// <summary>Başvuru kuruma gönderildiğinde "Kuruma gönderdim" beyanı girilecek.</summary>
    DeclareSubmission = 7,

    /// <summary>Kurumun kararı geldiğinde kaydedilecek.</summary>
    RecordDecision = 8,

    /// <summary>İtiraz süresi açık.</summary>
    SubmitAppeal = 9,

    /// <summary>Kabul edildi — proje planı hazırlanacak.</summary>
    PrepareProjectPlan = 10,

    /// <summary>Sıradaki rapor hazırlanıp gönderilecek.</summary>
    SubmitReport = 11,

    /// <summary>Raporların tümü kabul edildi — dosya kapatılacak.</summary>
    CloseFile = 12
}
