using System;
using System.Collections.Generic;

namespace Apya.Platform.Notifications;

/// <summary>Bir bildirim türü hakkında bilinen her şey.</summary>
/// <param name="Category">Bildirim merkezindeki üst başlık.</param>
/// <param name="DefaultSeverity">Üretici aksini söylemezse kullanılacak aciliyet.</param>
/// <param name="Icon">Satır ikonu (FontAwesome sınıfı).</param>
/// <param name="DeepLinkTemplate">Tıklanınca gidilecek adres; <c>{0}</c> varsa entityId ile doldurulur.</param>
/// <param name="GroupSimilar">
/// Aynı kayda ait okunmamış bildirim varsa yeni satır açmak yerine sayacı artır.
/// Tekrarlayabilen olaylar (yorum, durum değişikliği) için açılır; tekil olaylar
/// (atama, son tarih uyarısı) için kapalıdır — o üreticiler zaten "gönderildi"
/// bayrağı tutuyor.
/// </param>
/// <param name="Mandatory">
/// Kullanıcının kategori tercihi kapalı olsa bile bildirim üretilir. Yalnızca
/// kaçırılması hak kaybına yol açan olaylar için açılır (kurum kararı ve onunla
/// birlikte işleyen itiraz süresi). Tercih ekranı bu türü "kapatılamaz" gösterir.
/// </param>
public sealed record NotificationTypeInfo(
    NotificationCategory Category,
    NotificationSeverity DefaultSeverity,
    string Icon,
    string? DeepLinkTemplate,
    bool GroupSimilar,
    bool Mandatory = false);

/// <summary>
/// Bildirim türlerinin tek kaydı. Kategori, aciliyet, ikon ve derin link daha önce
/// üç ayrı yere dağılmıştı — event handler'daki emoji, AppService'teki switch ve
/// JS'teki sınıf adı — yeni tür eklerken üçünü de güncellemek gerekiyordu.
/// </summary>
public static class NotificationTypeRegistry
{
    private static readonly NotificationTypeInfo Fallback = new(
        NotificationCategory.System, NotificationSeverity.Normal,
        "fa fa-bell", DeepLinkTemplate: null, GroupSimilar: false);

    private static readonly IReadOnlyDictionary<NotificationType, NotificationTypeInfo> Map =
        new Dictionary<NotificationType, NotificationTypeInfo>
        {
            [NotificationType.TaskAssigned] = new(
                NotificationCategory.Tasks, NotificationSeverity.High,
                "fa fa-clipboard-list", "/Tasks/Detail/{0}", GroupSimilar: false),

            [NotificationType.TaskCommentAdded] = new(
                NotificationCategory.Tasks, NotificationSeverity.Normal,
                "fa fa-comment-dots", "/Tasks/Detail/{0}", GroupSimilar: true),

            [NotificationType.TaskDueSoon] = new(
                NotificationCategory.Tasks, NotificationSeverity.Critical,
                "fa fa-clock", "/Tasks/Detail/{0}", GroupSimilar: false),

            // 🔴 NTF-03: Gruplama KAPALI — gönderim PublishOnceAsync ile kendi
            // tekillik anahtarını (görev + vade) taşır. Registry ikinci bir anahtar
            // üretseydi "bir kez" sözleşmesi sessizce bozulurdu.
            [NotificationType.TaskOverdue] = new(
                NotificationCategory.Tasks, NotificationSeverity.Critical,
                "fa fa-calendar-xmark", "/Tasks/Detail/{0}", GroupSimilar: false),

            // B-16 · Fatura listesi ?invoiceId= ile o faturayı seçili açar.
            [NotificationType.InvoiceOverdue] = new(
                NotificationCategory.Finance, NotificationSeverity.High,
                "fa fa-file-invoice-dollar", "/Invoices?invoiceId={0}", GroupSimilar: false),

            // Faz 3 · Yönetici özeti: kayda değil ekibin bütününe ait; hibe ana sayfasına gider.
            [NotificationType.GrantManagerDigest] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-list-check", "/Grants", GroupSimilar: false),

            // B-13 · Yükseltme proje sorumlusunadır: işi o yapmıyor, haberdar olup müdahale ediyor → Yüksek.
            [NotificationType.TaskOverdueEscalated] = new(
                NotificationCategory.Tasks, NotificationSeverity.High,
                "fa fa-user-clock", "/Tasks/Detail/{0}", GroupSimilar: false),

            // NTF-05: Kayıt defterindeki önem "Normal"; 3 gün eşiğinde yayın sırasında
            // "High"a yükseltilir (bkz. NotificationDomainEventHandler).
            [NotificationType.ProjectEndingSoon] = new(
                NotificationCategory.Projects, NotificationSeverity.Normal,
                "fa fa-flag-checkered", "/Projects/ProjectDetails/{0}", GroupSimilar: false),

            [NotificationType.TaskStatusChanged] = new(
                NotificationCategory.Tasks, NotificationSeverity.Normal,
                "fa fa-arrow-right-arrow-left", "/Tasks/Detail/{0}", GroupSimilar: true),

            [NotificationType.Mention] = new(
                NotificationCategory.Tasks, NotificationSeverity.High,
                "fa fa-at", "/Tasks/Detail/{0}", GroupSimilar: true),

            [NotificationType.ProjectMemberAdded] = new(
                NotificationCategory.Projects, NotificationSeverity.Normal,
                "fa fa-user-plus", "/Projects/ProjectDetails/{0}", GroupSimilar: false),

            // N-03 · Görevin muhatabına giden değişiklikler. Son tarih aynı görevde art arda değişirse
            // tek satırda sayılır; yorum yanıtları da yorum gibi gruplanır.
            [NotificationType.CommentReplied] = new(
                NotificationCategory.Tasks, NotificationSeverity.Normal,
                "fa fa-reply", "/Tasks/Detail/{0}", GroupSimilar: true),

            [NotificationType.TaskUnassigned] = new(
                NotificationCategory.Tasks, NotificationSeverity.Normal,
                "fa fa-user-minus", "/Tasks/Detail/{0}", GroupSimilar: false),

            [NotificationType.TaskDueDateChanged] = new(
                NotificationCategory.Tasks, NotificationSeverity.Normal,
                "fa fa-calendar-day", "/Tasks/Detail/{0}", GroupSimilar: true),

            [NotificationType.TaskPriorityRaised] = new(
                NotificationCategory.Tasks, NotificationSeverity.High,
                "fa fa-angles-up", "/Tasks/Detail/{0}", GroupSimilar: false),

            [NotificationType.ProjectMemberRemoved] = new(
                NotificationCategory.Projects, NotificationSeverity.Normal,
                "fa fa-user-xmark", "/Projects/ProjectDetails/{0}", GroupSimilar: false),

            [NotificationType.ProjectMemberRoleChanged] = new(
                NotificationCategory.Projects, NotificationSeverity.Normal,
                "fa fa-user-gear", "/Projects/ProjectDetails/{0}", GroupSimilar: false),

            // N-06 · Evrak konsolu iki tarafın ortak ekranı; art arda yüklenen/onaylanan evrak tek satırda sayılır.
            [NotificationType.GrantDocumentUploaded] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-file-arrow-up", "/Grants/Documents?id={0}", GroupSimilar: true),

            [NotificationType.GrantDocumentApproved] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-file-circle-check", "/Grants/Documents?id={0}", GroupSimilar: true),

            [NotificationType.GrantApplicationAssigned] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-user-check", "/Grants/DetailHost?id={0}", GroupSimilar: false),

            // İlgi talepleri ekranı tekil kayda odaklanmıyor; listeye götürür.
            [NotificationType.GrantInterestAssigned] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-user-check", "/Grants/Requests", GroupSimilar: false),

            // N-05 · Yeni müşteri adayı: önem Yüksek (kilit ekranında kalır), liste "Yeni" süzgeciyle açılır.
            [NotificationType.RegistrationRequestReceived] = new(
                NotificationCategory.System, NotificationSeverity.High,
                "fa fa-file-signature", "/Admin/RegistrationRequests?Status=New", GroupSimilar: false),

            // Aşağıdaki hedef sayfalar henüz tekil kayda odaklanmayı desteklemiyor;
            // şablonda {0} yok, ilgili listeye götürüyoruz.
            // DOC-05 / NTF-07: Bağlantı belgenin durduğu klasörü açar. Önem "Normal"; 7 gün
            // eşiğinde ve dolduğunda yayın sırasında "High"a yükseltilir.
            [NotificationType.DocumentFileExpiry] = new(
                NotificationCategory.Documents, NotificationSeverity.Normal,
                "fa fa-file-circle-exclamation", "/Documents?folder={0}", GroupSimilar: false),

            [NotificationType.DocumentExpiring] = new(
                NotificationCategory.Documents, NotificationSeverity.High,
                "fa fa-file-circle-exclamation", "/Documents", GroupSimilar: false),

            [NotificationType.GrantRecommended] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-award", "/Grants", GroupSimilar: false),

            // Hibe süreci tetikleyicileri. Derin link {0} = başvuru kimliği
            // (çağrı yayınında çağrı kimliği) — sayfalar sorgu dizesiyle çalışıyor.
            [NotificationType.GrantDocumentReminder] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-file-circle-exclamation", "/Grants/Documents?id={0}", GroupSimilar: false),

            [NotificationType.GrantDocumentRevisionRequested] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-rotate-left", "/Grants/Documents?id={0}", GroupSimilar: false),

            // Aşama birden çok kez ilerleyebilir; okunmamış satır varsa sayacı artır.
            [NotificationType.GrantApplicationStageChanged] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-arrow-right-arrow-left", "/Grants/Wizard?id={0}", GroupSimilar: true),

            // Kaçırılırsa itiraz süresi kaçar: hem Critical hem Mandatory.
            [NotificationType.GrantDecisionIssued] = new(
                NotificationCategory.Grants, NotificationSeverity.Critical,
                "fa fa-gavel", "/Grants/Appeal?id={0}", GroupSimilar: false, Mandatory: true),

            [NotificationType.GrantReportDue] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-calendar-check", "/Grants/Implementation?id={0}", GroupSimilar: false),

            [NotificationType.GrantCallPublished] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-bullhorn", "/Grants/Detail?id={0}", GroupSimilar: false),

            // İlgi talebinin cevabı — olumlu da olumsuz da aynı sayfaya götürür:
            // "İlgi Taleplerim" listesi ikisini de gerekçesiyle gösteriyor.
            [NotificationType.GrantInterestAnswered] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-handshake", "/Grants/MyApplications", GroupSimilar: false),

            // Host'a giden tek hibe bildirimi. Aynı gün birden çok firma talep
            // bırakabilir; okunmamış satır varsa sayaç artar, kutu tek satır kalır.
            [NotificationType.GrantInterestReceived] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-inbox", "/Grants/Requests", GroupSimilar: true),

            // 18b · Kapanan çağrı firmanın dosya listesinde durur.
            [NotificationType.GrantCallClosed] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-calendar-xmark", "/Grants/MyApplications", GroupSimilar: false),

            // 18e · Görüşme önerisi talebin inceleme ekranında cevaplanır; kutu oraya götürür.
            [NotificationType.GrantMeetingProposed] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-calendar-plus", "/Grants/Requests", GroupSimilar: true),

            // 18e · Onaylanan saat ya da başka saat isteği firmanın hibe dosyasında durur.
            [NotificationType.GrantMeetingAnswered] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-calendar-check", "/Grants/MyApplications", GroupSimilar: false),

            // 20b · Fikrine uyan çağrı açıldı: bildirim çağrının detayına götürür ("Çağrıyı incele");
            // görüşme önerisi ve geri çekme hibe dosyasında.
            [NotificationType.GrantIdeaLinked] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-bullseye", "/Grants/Detail?id={0}", GroupSimilar: false),

            // 19b · Davet bağlamına göre ayrı yere gider (havuz → fikir formu, çağrı → çağrının detayı): yönlendirici sayfa karar verir.
            [NotificationType.GrantIdeaInvited] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-lightbulb", "/Grants/Invitation?id={0}", GroupSimilar: false),

            // 2d · HOST'a gider. Aynı gün birden çok firma gönderebilir; okunmamış satır
            // varsa sayaç artar (InterestReceived ile aynı desen). Derin link danışmanın
            // başvuruyu açtığı yere gider — kutuyu okuyup listeyi ayrıca aramasın.
            [NotificationType.GrantApplicationSubmitted] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-paper-plane", "/Grants/DetailHost?id={0}", GroupSimilar: true),

            // 2e · FİRMAYA gider ve derin link PROJEYE çıkar: firmanın bundan sonra
            // çalışacağı yer başvuru değil projedir.
            [NotificationType.GrantConvertedToProject] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-diagram-project", "/Projects/ProjectDetails/{0}", GroupSimilar: false),

            // 🔴 NTF-02: HOST'a gider. Gruplama KAPALI — gönderim GrantNotificationLog
            // ile eşik başına işaretlenir; registry ikinci bir anahtar üretseydi
            // "eşik başına bir kez" sözleşmesi sessizce bozulurdu.
            [NotificationType.GrantConversionPending] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-hourglass-half", "/Grants/DetailHost?id={0}", GroupSimilar: false),

            // 🔴 NTF-04: Sırası kimdeyse ona gider; derin link sihirbazın gönderim adımına
            // çıkar — kullanıcı bildirimden çıkıp başvuruyu ayrıca aramasın.
            [NotificationType.GrantSubmissionDeadlineNear] = new(
                NotificationCategory.Grants, NotificationSeverity.Critical,
                "fa fa-paper-plane", "/Grants/Wizard?id={0}", GroupSimilar: false),

            // 19a · HOST'a gider. Derin link Fikir Havuzu'nda fikrin detayını açar (?open=);
            // her fikir ayrı kayıt, gruplanacak bir şey yok.
            // LIF-11: Karar bildirimi gibi itiraz ekranına götürür. Zorunlu DEĞİL: karar
            // bildirimi bir hakkın süresini taşır, bu yalnız sonucu haber verir.
            // PRJ-08: bağlantı proje sayfasının Göstergeler sekmesine iner.
            // Kurum bilgisi kayda değil kurumun veri ekranına aittir: bağlantı Kurumsal Veriler'e gider.
            [NotificationType.GrantScrapeDigest] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-satellite-dish", "/Grants/Sources", GroupSimilar: false),

            [NotificationType.FirmDataStale] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-clock-rotate-left", "/CompanyProfile/Data", GroupSimilar: false),

            [NotificationType.ProjectIndicatorBehind] = new(
                NotificationCategory.Projects, NotificationSeverity.High,
                "fa fa-bullseye", "/Projects/ProjectDetails/{0}?view=indicators", GroupSimilar: false),

            // Danışman kararı dosyanın Karar bölümünde onaylar ya da düzeltir.
            [NotificationType.GrantDecisionRecorded] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-gavel", "/Grants/Appeal?id={0}", GroupSimilar: false),

            [NotificationType.GrantProjectPlanApproved] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-diagram-project", "/Grants/File?id={0}&section=ProjePlani", GroupSimilar: false),

            [NotificationType.GrantAppealResolved] = new(
                NotificationCategory.Grants, NotificationSeverity.High,
                "fa fa-scale-balanced", "/Grants/Appeal?id={0}", GroupSimilar: false),

            [NotificationType.GrantIdeaShared] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-lightbulb", "/Grants/Ideas?open={0}", GroupSimilar: false),

            // H-03 · İki taraflı sihirbaz: bağlantı sihirbazın kendisi (yazışma sağ panelde). Aynı
            // başvuruda art arda gelen mesajlar tek satırda sayılır.
            [NotificationType.GrantMessageReceived] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-comments", "/Grants/Wizard?id={0}", GroupSimilar: true),

            // Süreç açıldıktan sonra da çalışır: ilgi bağlantısı başvurunun dosyasına yönlenir.
            [NotificationType.GrantInterestMessageReceived] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-comments", "/Grants/File?interestId={0}", GroupSimilar: true),

            [NotificationType.GrantHandedOver] = new(
                NotificationCategory.Grants, NotificationSeverity.Normal,
                "fa fa-right-left", "/Grants/Wizard?id={0}", GroupSimilar: false),

            // ── Finans ────────────────────────────────────────────────────────
            // Derin link hepsinde projenin Finans Merkezi (/Finance): sayfa ve sekmeleri
            // kendi izinleriyle (Projects.ViewBudget…) denetlendiği için yetkisi olmayan
            // kullanıcı içeriği göremez — bildirim yetki açığı üretmez.
            //
            // Eşik/aşım/vade bildirimleri GroupSimilar KAPALI: bunlar
            // PublishOnceAsync ile kendi tekillik anahtarlarını taşır. Gruplama
            // açık olsaydı registry ikinci bir anahtar üretir ve "bir kez"
            // sözleşmesini sessizce bozardı.
            [NotificationType.BudgetRevisionApplied] = new(
                NotificationCategory.Finance, NotificationSeverity.Normal,
                "fa fa-file-pen", "/Finance?projectId={0}", GroupSimilar: true),

            [NotificationType.BudgetUsageThresholdReached] = new(
                NotificationCategory.Finance, NotificationSeverity.High,
                "fa fa-gauge-high", "/Finance?projectId={0}", GroupSimilar: false),

            // Aşım kritik: bütçesi aşılmış bir kalem donör denetiminde bulgu üretir.
            [NotificationType.BudgetOverrun] = new(
                NotificationCategory.Finance, NotificationSeverity.Critical,
                "fa fa-triangle-exclamation", "/Finance?projectId={0}", GroupSimilar: false),

            [NotificationType.FundingTrancheCollected] = new(
                NotificationCategory.Finance, NotificationSeverity.Info,
                "fa fa-hand-holding-dollar", "/Finance?projectId={0}", GroupSimilar: true),

            [NotificationType.FundingTrancheOverdue] = new(
                NotificationCategory.Finance, NotificationSeverity.High,
                "fa fa-hourglass-end", "/Finance?projectId={0}", GroupSimilar: false),

            [NotificationType.TrancheDeductionAdded] = new(
                NotificationCategory.Finance, NotificationSeverity.High,
                "fa fa-scissors", "/Finance?projectId={0}", GroupSimilar: true),

            [NotificationType.TrancheDisputed] = new(
                NotificationCategory.Finance, NotificationSeverity.Normal,
                "fa fa-flag", "/Finance?projectId={0}", GroupSimilar: true),

            [NotificationType.AiWorkflowTriggered] = new(
                NotificationCategory.Ai, NotificationSeverity.Info,
                "apya-ai-icon", "/AiCenter/Evaluations", GroupSimilar: false),

            // N-09 · Görevler sayfası ?drafts= ile taslak inceleme penceresini açar.
            [NotificationType.AiDraftsReady] = new(
                NotificationCategory.Ai, NotificationSeverity.Normal,
                "apya-ai-icon", "/Tasks?drafts={0}", GroupSimilar: false),

            [NotificationType.AiDraftsFailed] = new(
                NotificationCategory.Ai, NotificationSeverity.Normal,
                "fa fa-triangle-exclamation", DeepLinkTemplate: null, GroupSimilar: false),

            [NotificationType.FeedbackReceived] = new(
                NotificationCategory.Feedback, NotificationSeverity.Info,
                "fa fa-circle-check", "/Feedback", GroupSimilar: false),

            [NotificationType.FeedbackResponded] = new(
                NotificationCategory.Feedback, NotificationSeverity.Normal,
                "fa fa-reply", "/Feedback", GroupSimilar: false),

            [NotificationType.FeedbackStatusChanged] = new(
                NotificationCategory.Feedback, NotificationSeverity.Info,
                "fa fa-list-check", "/Feedback", GroupSimilar: false),

            // N-07 · Ekip tarafı: bağlantı yönetim panelinde kaydın detayını açar.
            [NotificationType.FeedbackSubmitted] = new(
                NotificationCategory.Feedback, NotificationSeverity.Normal,
                "fa fa-comment-dots", "/Admin/Feedback?open={0}", GroupSimilar: false),

            [NotificationType.FeedbackAssigned] = new(
                NotificationCategory.Feedback, NotificationSeverity.Normal,
                "fa fa-user-check", "/Admin/Feedback?open={0}", GroupSimilar: false),

            // Paket süresi → "Paketim" ekranı. Bildirim tekil kayda değil kiracının kendi
            // durumuna işaret eder; şablonda {0} yoktur.
            [NotificationType.SubscriptionExpiring] = new(
                NotificationCategory.System, NotificationSeverity.High,
                "fa fa-hourglass-half", "/Subscription", GroupSimilar: false),

            [NotificationType.SubscriptionDowngraded] = new(
                NotificationCategory.System, NotificationSeverity.Critical,
                "fa fa-circle-arrow-down", "/Subscription", GroupSimilar: false),

            [NotificationType.TrialEnded] = new(
                NotificationCategory.System, NotificationSeverity.Critical,
                "fa fa-lock", "/Subscription", GroupSimilar: false)
        };

    public static NotificationTypeInfo Get(NotificationType type)
        => Map.TryGetValue(type, out var info) ? info : Fallback;

    /// <summary>
    /// Tür gerçekten kayıtlı mı? Kapsama testi bunu sorar; "kategorisi System mi" diye
    /// bakmak YANILTIR — System meşru bir kategoridir (platform bildirimleri) ve o
    /// kategoriye kayıtlı türler fallback ile aynı görünürdü.
    /// </summary>
    public static bool IsRegistered(NotificationType type) => Map.ContainsKey(type);

    /// <summary>Tıklandığında gidilecek adres. Şablon kayda bağlıysa entityId şart.</summary>
    public static string? BuildDeepLink(NotificationType type, Guid? entityId)
    {
        var template = Get(type).DeepLinkTemplate;

        if (template == null)                return null;
        if (!template.Contains("{0}"))       return template;
        if (entityId == null)                return null;

        return string.Format(template, entityId);
    }

    /// <summary>
    /// Aynı kayda ait tekrarlayan bildirimleri tek satırda toplamak için kullanılan anahtar.
    /// Gruplama kapalı olan türlerde ve kayda bağlı olmayan bildirimlerde null döner.
    /// </summary>
    public static string? BuildGroupKey(NotificationType type, string? entityType, Guid? entityId)
        => Get(type).GroupSimilar && entityId != null
            ? $"{(int)type}:{entityType}:{entityId}"
            : null;
}
