namespace Apya.Platform.Notifications;

public enum NotificationType
{
    TaskAssigned        = 1,
    TaskCommentAdded    = 2,
    TaskDueSoon         = 3,
    TaskStatusChanged   = 4,
    ProjectMemberAdded  = 5,
    Mention             = 6,
    AiWorkflowTriggered = 7,
    DocumentExpiring    = 8,
    GrantRecommended    = 9,
    FeedbackReceived      = 10, // Gönderim onayı — kullanıcıya teşekkür
    FeedbackResponded     = 11, // Yönetici kullanıcıya görünen cevap yazdı
    FeedbackStatusChanged = 12, // Geri bildirimin durumu değişti

    SubscriptionExpiring   = 13, // Paket süresi dolmak üzere
    SubscriptionDowngraded = 14, // Süre doldu, kiracı Basic pakete indirildi

    // Hibe süreci — her tetikleyici ayrı tür: ikon, derin link ve aciliyet farklı.
    // Hepsi tek 'GrantRecommended' türüyle gitseydi evrak hatırlatması 'hibe önerisi'
    // ikonuyla çıkar ve katalog sayfasına götürürdü.
    GrantDocumentReminder          = 15, // Eksik evrak — son tarihe 7 / 3 / 1 gün
    GrantDocumentRevisionRequested = 16, // Danışman evrakta revizyon istedi
    GrantApplicationStageChanged   = 17, // Başvuru bir sonraki aşamaya geçti
    GrantDecisionIssued            = 18, // Kurum kararı girildi (red ise itiraz süresi)
    GrantReportDue                 = 19, // Ara/sonuç raporu — teslime 30 / 14 / 3 gün
    GrantCallPublished             = 20, // Yeni çağrı yayına alındı
    GrantInterestAnswered          = 21, // İlgi talebi karara bağlandı (başvuru açıldı / uygun değil)
    GrantInterestReceived          = 22, // Kiracı ilgi bildirdi — HOST'a gider
    GrantCallClosed                = 23, // 18b · Çağrı kapandı; yarım kalan firmaya benzer çağrılarla
    GrantMeetingProposed           = 24, // 18e · Firma ön görüşme saatleri önerdi — HOST'a gider
    GrantMeetingAnswered           = 25, // 18e · Danışman görüşmeyi onayladı ya da başka saat istedi
    GrantIdeaLinked                = 26, // 20b · Havuzdaki fikir yeni bir çağrıyla ilişkilendirildi
    GrantIdeaInvited               = 27, // 19b · Firma proje fikrini paylaşmaya davet edildi (ve hatırlatması)

    // Finans ekseni — proje bütçesi, fonlama dilimleri ve kesintiler.
    // Bu olaylar bugüne kadar sessizce gerçekleşiyordu: kalem bütçesi aşılıyor,
    // dilim vadesi geçiyor, kesinti yapılıyordu ve kimse haberdar olmuyordu.
    // Hepsi tek kayda (PROJE) işaret eder; kalem ayrıntısı gövdede taşınır —
    // bütçe ekranı zaten proje kırılımında açılıyor.
    BudgetRevisionApplied       = 28, // Bütçe revizyonu uygulandı (kalem tutarları değişti)
    BudgetUsageThresholdReached = 29, // Kalem kullanımı bir eşiği geçti (%50 / 75 / 90)
    BudgetOverrun               = 30, // Kalem onaylanan tutarı AŞTI
    FundingTrancheCollected     = 31, // Fonlama dilimi tahsil edildi
    FundingTrancheOverdue       = 32, // Planlanan tarihi geçti, hâlâ tahsil edilmedi
    TrancheDeductionAdded       = 33, // Dilime kesinti işlendi
    TrancheDisputed             = 34, // Dilim itirazlı olarak işaretlendi
    GrantApplicationSubmitted   = 35, // Firma başvuruyu kuruma gönderdi (HOST'a gider)

    // 🔴 NTF-03: Yalnız "yaklaşıyor" (TaskDueSoon) vardı; vadeyi GEÇEN görev
    // hiçbir sinyal üretmiyordu. Tekillik anahtarı görev + vade olduğu için
    // ertelenen görev yeni vadesini de geçerse ikinci kez uyarılır.
    TaskOverdue                 = 36, // Görevin vadesi geçti, hâlâ kapanmadı

    // 🔴 NTF-02: Dönüşüm sürecin en sevindirici geçişiydi ve tamamen sessizdi;
    // onaylanmış ama dönüştürülmemiş başvuru da hiç takip edilmiyordu.
    GrantConvertedToProject     = 37, // Başvuru projeye dönüştü (FİRMAYA gider)
    GrantConversionPending      = 38, // Karar onaylı, proje hâlâ kurulmadı (HOST'a gider)

    // 🔴 NTF-04: Evrakı tamam ama gönderilmemiş başvuru hiç uyarılmıyordu.
    GrantSubmissionDeadlineNear = 39, // Son tarih yaklaşıyor, başvuru hâlâ gönderilmedi

    GrantIdeaShared             = 40, // Firma havuza proje fikri bıraktı (HOST'a gider)

    // 🔴 NTF-05: Proje bitiş tarihi ekranlarda gösteriliyordu ama hiçbir iş tarafından
    // okunmuyordu; kapanışa yaklaşan proje için kimse uyarılmıyordu.
    ProjectEndingSoon           = 41, // Projenin bitişine 30 / 14 / 3 gün kaldı

    // 🔴 DOC-05 / NTF-07: Belgeye girilen geçerlilik tarihi hiçbir iş tarafından okunmuyordu;
    // DocumentExpiring (8) yalnız KLASÖR düzeyindeki eski tarihi izler.
    DocumentFileExpiry          = 42, // Belgenin geçerliliğine 30 / 7 gün kaldı ya da doldu

    // 🔴 LIF-11: Karar bildiriliyordu, itirazın sonucu bildirilmiyordu.
    GrantAppealResolved         = 43, // İtiraz sonuçlandı (firmaya gider)

    // PRJ-08: göstergenin hedef tarihi geçti, hedefe ulaşılmadı.
    ProjectIndicatorBehind      = 44, // Gösterge geride (proje liderlerine gider)

    // H-03: başvuru sihirbazının mesajı ve sıra devri karşı tarafa ulaşmıyordu.
    GrantMessageReceived        = 45, // Başvuruda yeni mesaj (karşı tarafa gider)
    GrantHandedOver             = 46, // Başvurunun sırası size geçti

    // N-03: görevin muhatabına giden ama hiç üretilmeyen değişiklikler.
    CommentReplied              = 47, // Yorumunuza yanıt verildi
    TaskUnassigned              = 48, // Görev sizden alındı (eski sorumluya)
    TaskDueDateChanged          = 49, // Görevinizin son tarihi değişti
    TaskPriorityRaised          = 50, // Görevinizin önceliği Kritik'e çıktı
    ProjectMemberRemoved        = 51, // Proje ekibinden çıkarıldınız
    ProjectMemberRoleChanged    = 52, // Proje ekibindeki rolünüz değişti

    // N-05: aday formu gönderiyordu ama host ancak listeyi açınca görüyordu.
    RegistrationRequestReceived = 53, // Yeni kayıt talebi (HOST'a, Kayıt Talepleri yetkisiyle)

    // N-06: hibe evrakı ve danışman ataması muhatabına ulaşmıyordu.
    GrantDocumentUploaded       = 54, // Evrakın yeni sürümü yüklendi (karşı tarafa)
    GrantDocumentApproved       = 55, // Danışman evrakı onayladı (firmaya)
    GrantApplicationAssigned    = 56, // Başvurunun sorumlu danışmanı oldunuz
    GrantInterestAssigned       = 57, // İlgi talebi size atandı

    // N-07: geri bildirim yalnız gönderene "alındı" diyordu; ekip ancak paneli açınca görüyordu.
    FeedbackSubmitted           = 58, // Yeni geri bildirim (HOST'a, panel yetkisiyle)
    FeedbackAssigned            = 59, // Geri bildirim size atandı

    // N-09: belgeden görev çıkarma sonucu yalnız açık sayfaya gidiyordu.
    AiDraftsReady               = 60, // Görev taslakları hazır, onay bekliyor (başlatana)
    AiDraftsFailed              = 61, // Görev taslağı çıkarılamadı (başlatana)

    // B-13: geciken görev proje sorumlusuna hiç ulaşmıyordu.
    TaskOverdueEscalated        = 62, // Projenizdeki görev 3+ gündür gecikmede (proje sorumlularına)

    // B-16: fatura listesi "gecikmiş" diyordu ama vade sessizce geçiyordu.
    InvoiceOverdue              = 63, // Faturanın vadesi geçti, ödenmedi (kesen + proje sorumluları)

    // Hiyerarşik bildirim Faz 3: yönetici ekibinde neyin beklediğini hiçbir yerde toplu görmüyordu.
    GrantManagerDigest          = 64, // Ekibinizde bekleyen hibe işleri (iş günü 08:00, firma + host yöneticisine)

    // Veri zenginleştirme 7. adım: süresi dolan kurum bilgisi eşleştirmede "bilinmiyor" sayılıyordu
    // ama kurum bunu ancak ekrana girince görüyordu.
    FirmDataStale               = 65, // Kurum bilgisinin geçerlilik süresi doldu (kurum yöneticilerine)

    // Ücretsiz hesap Faz 1: süreli deneme bitti, hesap salt okunur.
    TrialEnded                  = 66, // Deneme süresi doldu; hesap salt okunur (kurum yöneticilerine)

    // Hibe tam otomasyon 5. adım: günlük kaynak taraması sessiz çalışıyordu; ekip ancak konsolu açınca görüyordu.
    GrantScrapeDigest           = 67, // Günlük hibe taraması özeti (HOST'a, Grants.ManageCatalog izniyle)

    // Kurum kararını artık firma da giriyor; danışman ancak dosyayı açarsa görürdü.
    GrantDecisionRecorded       = 68, // Firma kurum kararını kaydetti, onayınız bekleniyor (danışmana)
    GrantProjectPlanApproved    = 69, // Firma sözleşme planını onayladı, proje kuruldu (danışmana)
    GrantInterestMessageReceived = 70 // Süreç açılmadan hibe dosyasına mesaj yazıldı (karşı tarafa)
}
