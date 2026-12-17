namespace Apya.Platform.Grants;

/// <summary>
/// 6d · Hibe sürecinde bildirim üreten olaylar.
///
/// <para>Her tetikleyicinin karşılığında gerçekten ateşlenen bir kod noktası vardır;
/// karşılığı olmayan tetikleyici tanımlanmaz — host şablonunu düzenler ama hiçbir
/// şey göndermez, bu da ekranı yanıltıcı yapar.</para>
///
/// <para>Tasarımdaki "haftalık hibe bülteni" tetikleyicisi BURADA YOK: bülten
/// aboneliği kamu yüzeyiyle (1g / 5b) geliyor, o yüzey henüz kurulmadı.</para>
/// </summary>
public enum GrantNotificationTrigger
{
    /// <summary>Host bir çağrıyı firmalara önerdi.</summary>
    RecommendationSent = 0,

    /// <summary>Son başvuru tarihine 7 / 3 / 1 gün kaldı ve zorunlu evrak eksik.</summary>
    DocumentDeadlineNear = 1,

    /// <summary>Danışman bir evrakta revizyon istedi.</summary>
    DocumentRevisionRequested = 2,

    /// <summary>Başvuru bir sonraki aşamaya geçti.</summary>
    ApplicationStageChanged = 3,

    /// <summary>Kurum kararı girildi. Red ise gövde itiraz süresini taşır.</summary>
    DecisionIssued = 4,

    /// <summary>Rapor teslimine 30 / 14 / 3 gün kaldı.</summary>
    ReportDeadlineNear = 5,

    /// <summary>Yeni çağrı yayına alındı; uygunluk eşiğini geçen firmalara gider.</summary>
    CallPublished = 6,

    /// <summary>
    /// Host, kiracının ilgi talebini karara bağladı. Başvuru süreci başlatıldıysa
    /// gövde bunu duyurur; uygun bulunmadıysa gerekçeyi taşır.
    /// </summary>
    InterestAnswered = 7,

    /// <summary>
    /// Kiracı bir çağrıya ilgi bildirdi. 🔴 Tek HOST'A giden tetikleyici: alıcı
    /// firma değil danışman ekibidir, kutuyu kimsenin açmasını beklemeyelim diye.
    /// </summary>
    InterestReceived = 8,

    /// <summary>
    /// 18b · Host çağrıyı kapattı. Talebi yanıtlanmamış ya da başvurusu gönderilmemiş firmalara
    /// gider; gövde profile uyan açık çağrıları taşır.
    /// </summary>
    CallClosed = 9,

    /// <summary>18e · Firma ön görüşme için üç saat önerdi. HOST'a gider.</summary>
    MeetingProposed = 10,

    /// <summary>18e · Danışman saatlerden birini onayladı ya da başka saat istedi. Firmaya gider.</summary>
    MeetingAnswered = 11,

    /// <summary>20b · Danışman havuzdaki fikri yeni bir çağrıyla ilişkilendirdi. Fikrin sahibi firmaya gider.</summary>
    IdeaLinked = 12,

    /// <summary>
    /// 19b · Danışman firmayı proje fikrini paylaşmaya davet etti (elle gönderim). Yanıtlamayan firmaya aynı şablon
    /// bir kez hatırlatma olarak gider.
    /// </summary>
    IdeaInvited = 13,

    /// <summary>
    /// 2d · Firma başvuruyu kuruma gönderdi. 🔴 HOST'a gider: huninin en kritik anıydı
    /// ve hiçbir bildirim üretmiyordu, danışman ancak listeyi elle açarsa görüyordu.
    /// </summary>
    ApplicationSubmitted = 14,

    /// <summary>
    /// 2e · Başvuru projeye dönüştürüldü. Firmaya gider — sürecin en sevindirici
    /// geçişi ("hibeniz projeye döndü") tamamen sessizdi.
    /// </summary>
    ConvertedToProject = 15,

    /// <summary>
    /// 🔴 NTF-02: Karar ONAYLI ama başvuru hâlâ projeye dönüştürülmedi. HOST'a gider:
    /// dönüşüm danışman eylemidir. Para bağlanmış başvuru süresiz askıda kalabiliyordu.
    /// </summary>
    ConversionPending = 16,

    /// <summary>
    /// 🔴 NTF-04: Son başvuru tarihi yaklaşıyor ve başvuru HÂLÂ GÖNDERİLMEDİ.
    /// <see cref="DocumentDeadlineNear"/> yalnız zorunlu evrakı EKSİK olanlara
    /// gidiyordu; evrakları tamam ama gönderilmemiş başvuru hiç uyarılmıyordu.
    /// Sırası kimdeyse ona gider (firma ya da danışman).
    /// </summary>
    SubmissionDeadlineNear = 17,

    /// <summary>
    /// 19a · Firma çağrı beklemeden proje fikrini havuza bıraktı. HOST'a gider: çağrıya ilgi
    /// (<see cref="InterestReceived"/>) duyuruluyordu ama havuz fikri sessizdi, danışman ancak
    /// Fikir Havuzu'nu elle açarsa görüyordu.
    /// </summary>
    IdeaShared = 18,

    /// <summary>
    /// 🔴 LIF-11 · Kurum itiraza yanıt verdi, danışman sonucu kaydetti. Firmaya gider: karar
    /// (<see cref="DecisionIssued"/>) bildiriliyordu ama itirazın SONUCU bildirilmiyordu — firma
    /// itirazını gönderdikten sonra ne olduğunu ancak ekranı açıp bakarsa öğreniyordu.
    /// </summary>
    AppealResolved = 19,

    /// <summary>
    /// H-03 · Başvuru sihirbazında karşı taraf mesaj yazdı. Firma yazdıysa atanan danışmana (yoksa
    /// host ekibine), danışman yazdıysa firmaya gider. Mesajlar karşı tarafa hiç ulaşmıyordu.
    /// </summary>
    MessageReceived = 20,

    /// <summary>H-03 · Sıra karşı tarafa devredildi ("Danışmana devret" / "Firmaya geri ver"). Devralana gider.</summary>
    HandedOver = 21,

    /// <summary>
    /// N-06 · Evrakın yeni sürümü yüklendi. Karşı tarafa gider: firma yüklediyse atanan danışmana (yoksa
    /// host ekibine), danışman yüklediyse firmaya. İnceleme bekleyen evrak sessizce bekliyordu.
    /// </summary>
    DocumentUploaded = 22,

    /// <summary>N-06 · Danışman evrakı onayladı. Firmaya gider (revizyon isteği gidiyordu, onay sessizdi).</summary>
    DocumentApproved = 23,

    /// <summary>
    /// Faz 3 · Yönetici özeti: her iş günü 08:00'de ekipte bekleyen işler. Firma yöneticisine kendi firmasının,
    /// host yöneticisine danışman tarafının işleri gider. Bekleyen iş yoksa gönderilmez.
    /// </summary>
    ManagerDigest = 24,

    /// <summary>
    /// Firma kurum kararını kaydetti ya da onay istedi. Atanan danışmana (yoksa host ekibine) gider;
    /// aşama onayı beklemez, danışman kararı sonradan onaylar ya da düzeltir.
    /// </summary>
    DecisionRecorded = 25,

    /// <summary>Firma sözleşmeden hazırlanan planı onayladı ve proje kuruldu. Atanan danışmana (yoksa host ekibine) gider.</summary>
    ProjectPlanApproved = 26,

    /// <summary>
    /// Süreç açılmadan hibe dosyasına mesaj yazıldı. Alıcı kuralı <see cref="MessageReceived"/> ile aynıdır;
    /// ayrı tetikleyicidir çünkü ortada başvuru yoktur: bağlantı da metin de ilgi kaydına aittir.
    /// </summary>
    InterestMessageReceived = 27
}
