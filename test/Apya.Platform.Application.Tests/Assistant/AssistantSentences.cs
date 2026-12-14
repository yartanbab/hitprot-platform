using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>
/// Eşleştiricinin ölçüldüğü cümleler (docs/design/apya-asistan/altyapi-kurgusu.md §2). Katalogdaki yazılışların
/// aynısı DEĞİLDİR. Gerçek kullanıcıdan gelen yeni söyleyişler buraya eklenir.
/// </summary>
internal static class AssistantSentences
{
    /// <summary>Düzgün yazılmış cümleler → beklenen soru.</summary>
    public static IReadOnlyList<(string Key, string Text)> Clean { get; } = Split(new[]
    {
        ("TaskCreate", "yeni bir görev açmak istiyorum|görev oluşturma nerede|iş ekle|nasıl görev girerim|gorev eklicem nasil|ekibime yeni iş tanımlamak için görev nasıl açılıyor|görev kaydet"),
        ("TaskAssign", "görevi arkadaşa nasıl veririm atama|işi başkasına devretmek istiyorum|görev sorumlusunu nasıl seçerim|gorev atama|birine iş ata|görevi ahmete atamak|sorumlu kişiyi değiştirmek görevde"),
        ("Calendar", "takvim nerede|takvime nasıl bakarım|ajandamı göster|takvimimi bulamıyorum|takvm|takvim görünümü nerede|etkinlik takvimi"),
        ("OverdueTasks", "gecikmiş işlerim neler|hangi görevler gecikti|günü geçmiş görev var mı|geciken işler|gecikenler|kaçırdığım görevler|geç kalan işler var mı gecikme"),
        ("WeekTasks", "bu hafta bitecek görevler|bugün ne yapmam lazım görev|haftalık işlerim|bu haftaki görevler|hafta sonuna kadar neler bitmeli|bu haftanın işleri|bugünkü görevler"),
        ("MyTasks", "üstümde kaç iş var|bana atanan görevler|benim işlerim neler|kaç görevim var|üzerimdeki görevler|bana verilen işler|toplam görev sayım"),
        ("ProjectCreate", "proje eklemek istiyorum|yeni proje|nasıl proje açılır|proje olusturma|projeyi nereden eklerim|proje başlatmak için yeni kayıt|projemi sisteme nasıl girerim"),
        ("ProjectBudget", "projenin bütçesi nerede|bütçeyi nasıl görürüm|bütçe durumu|butceye bakmak istiyorum|proje bütçesi|bütçe ekranı nerde|projenin bütçe bilgisi"),
        ("ProjectsAtRisk", "riskte olan projeler|hangi projem tehlikede|projelerin durumu ne|riskli proje var mı|kaç proje risk altında|sıkıntılı riskli projelerim|proje risk"),
        ("GrantsFind", "hibeleri nereden bulurum|destek çağrılarını göster|teşvikler nerede|hibe listesi nerde|çağrıları görmek istiyorum|açık hibe çağrılarını nasıl bulurum|hibeler nerede listeleniyor"),
        ("GrantInterest", "bu hibeyle ilgileniyorum ne yapmalıyım|hibeye ilgi göstermek|ilgi bildirimi nasıl yapılır hibe|hibeye nasıl başvururum|desteğe başvurmak istiyorum|hibe ilgi bildir|bu destekle ilgileniyoruz"),
        ("GrantScore", "uyum skoru nedir|hibedeki puan ne demek|uyum yüzdesi ne anlama geliyor|puan nasıl hesaplanıyor|uyum ne demek|yüzde uyum nedir|hibe skoru ne anlama gelir"),
        ("GrantsSuitable", "bize uygun destek var mı|uygun teşvik|firmama uygun hibe|yeni çağrı var mı|uygun hibeler|bizim için uygun hibe|uygun destekler neler"),
        ("MyApplications", "başvurum ne oldu|başvurunun sonucu çıktı mı|başvuru hangi aşamada|basvurularim|başvurularımı göster|başvurumun durumunu öğrenmek istiyorum|başvuru takibi"),
        ("GrantDeadlines", "son başvuru günü|yakında biten hibeler|başvuru bitiş tarihi ne zaman|hibelerin son tarihi|başvuru için son gün|başvurunun son günü ne zaman|hibe deadline"),
        ("CompanyData", "şirket bilgilerini nereye gireceğim|kurum bilgisi doldurma|firma bilgilerimi güncellemek|kurumsal veriler nerede|kurum verisi ekle|firma verilerini doldur|şirket profilini güncellemek istiyorum"),
        ("CompanyGaps", "eksik bilgilerim neler|eksiğim ne|kurumda eksik ne var|neler eksik|eksik veriler|tamamlamam gereken eksikler|eksik bilgi var mı"),
        ("ExpenseCreate", "harcama girmek istiyorum|masrafı nereden giriyorum|gider kaydı oluştur|masraf ekleme|gider nasıl girilir|yaptığım harcamayı kaydetmek|gider ekleyeceğim"),
        ("ExpenseCapture", "fişin fotoğrafını çekip yüklemek|makbuz fotoğrafı|fiş ekle|foto ile fiş|makbuzu nasıl girerim|fişi taratıp yüklemek|fotoğraftan fiş okutma"),
        ("InvoiceCreate", "fatura girmek istiyorum|faturayı nereden eklerim|fatura oluştur|yeni fatura girişi|fatura kaydı|kesilen faturayı sisteme girmek|fatura ekleme ekranı"),
        ("IncomeCreate", "tahsilat nasıl girilir|gelir kaydı ekle|gelir girişi yeni|geliri nereden ekliyorum|gelir oluştur|gelir yazmak istiyorum ekle|tahsilatı kaydet"),
        ("DocumentUpload", "dosya yüklemek istiyorum|evrak ekle|doküman nasıl yüklenir|belge yükleme nerede|belge ekleyemiyorum|dosya nasıl eklenir|evrakları nereye yüklüyorum"),
        ("NotificationPreferences", "bildirimleri nasıl kapatırım|bildirim ayarları|uyarıları kapat|bildirim tercihi|çok bildirim geliyor değiştir|bildirimleri düzenle|bildirim gelmesin kapat"),
        ("PackageUpgrade", "paket yükseltme|üyeliğimi yenilemek istiyorum|aboneliği büyüt|paketi nasıl değiştiririm|üst pakete yükselt|paketimizi yenilemek|abonelik yükselt"),

        // Öteki istekler (APL-1267)
        ("TaskEdit", "görevin tarihini değiştirmek istiyorum|görevi güncellemek|görev bilgisini düzenleme|görevdeki tarihi güncelle"),
        ("TaskComplete", "görevi nasıl tamamlarım|işi bitirdim nasıl tamamlanır|görev tamamlama|görevi tamamladım nereye basacağım"),
        ("TaskDelete", "görevi kaldır|yanlış görev açtım silmek istiyorum|görev silme|işi iptal etmek istiyorum|görevi nasıl silerim"),
        ("TaskComment", "göreve yorum eklemek istiyorum|yorum nasıl yazılır|görevde yorum|yorum yazmak"),
        ("SubtaskAdd", "göreve alt görev eklemek|alt görev nasıl açılır|alt görev oluştur|bir görevin altına alt görev girmek"),
        ("TaskCopy", "görevi başka projeye taşımak istiyorum|görev kopyalama|aynı görevi çoğaltmak|görevi nasıl taşırım"),
        ("TaskShare", "görevi müşteriyle paylaşmak istiyorum|görev linki nasıl alınır|görev paylaşma|görevi dışarıya paylaş"),
        ("TaskPrint", "görevi yazdırmak istiyorum|görevin çıktısı|görev pdf al|görevi pdf olarak indir"),
        ("TaskSearch", "görev arama nasıl yapılır|görevleri filtrelemek|görevleri nasıl filtrelerim|bir görevi aramak"),
        ("BoardKanban", "kanban nerede|kanban görünümü|kart panosu nasıl açılır|pano görünümü"),
        ("ProjectEdit", "projenin adını değiştirmek istiyorum|proje güncelleme|projemi nasıl düzenlerim|proje bilgilerini güncellemek"),
        ("ProjectStatus", "projeyi nasıl kapatırım|proje bitti kapatmak istiyorum|projeyi arşivlemek|proje durumu değiştirme"),
        ("ProjectDelete", "proje iptal etme|projeyi kaldırmak istiyorum|proje nasıl silinir|projemi silmek istiyorum"),
        ("ProjectMember", "projeye yeni kişi ekip üyesi eklemek|takıma üye ekle|ekip üyesi nasıl eklenir|proje ekibini düzenlemek"),
        ("BudgetLine", "bütçeye kalem eklemek istiyorum|bütçeyi nasıl düzenlerim|bütçe güncelleme|bütçe kalemini silmek"),
        ("ExpenseEdit", "gideri nasıl düzeltirim değiştirmek|masraf güncelleme|yanlış girdiğim gideri düzenlemek|harcama kaydını değiştir"),
        ("ExpenseDelete", "masrafı silmek istiyorum|gider nasıl silinir|yanlış harcama girdim sil|gider kaydını kaldır"),
        ("IncomeEdit", "gelir kaydını düzenlemek|tahsilatı değiştir|geliri nasıl güncellerim|gelir düzenleme"),
        ("IncomeDelete", "gelir kaydını silmek|tahsilatı nasıl silerim|geliri kaldır|yanlış gelir girdim sil"),
        ("InvoiceEdit", "faturada yanlışlık var düzenlemek|fatura güncelleme|faturayı nasıl değiştiririm|fatura düzenle"),
        ("InvoiceCancel", "fatura nasıl silinir|faturayı silmek istiyorum|yanlış faturayı iptal etmek|fatura iptali"),
        ("InvoicePayment", "faturanın ödemesini girmek|fatura ödendi nasıl işaretlerim|faturaya ödeme kaydet|fatura ödeme ekleme"),
        ("InvoicePrint", "faturanın çıktısını indir|faturayı yazdırmak|faturayı pdf almak istiyorum|fatura nasıl indirilir"),
        ("ExchangeRates", "döviz kuru nerede|döviz kuru kaç|kurları güncellemek istiyorum|yeni kur ekleme"),
        ("DocumentEdit", "belge bilgisini değiştirmek|dosyayı düzenlemek istiyorum|evrak güncelleme|belge nasıl düzenlenir"),
        ("DocumentDelete", "belgeyi sil|dosya nasıl silinir|yüklediğim evrakı kaldırmak|belge silme"),
        ("UndoDelete", "sildiğim belgeyi geri getirmek istiyorum|yanlışlıkla sildim geri alabilir miyim|çöp kutusu nerede|silinen dosyayı geri yükle"),
        ("DocumentMove", "dosyayı başka klasöre taşımak|belge taşıma nasıl yapılır|evrakı taşımak istiyorum|belgeyi nasıl taşırım"),
        ("DocumentDownload", "dosyayı indirmek istiyorum|belge yazdır|belgeyi nasıl indiririm|evrak indirme"),
        ("DocumentShare", "belgeyi dışarıya paylaşmak|dosya linki oluştur|teslim paketi nasıl hazırlanır|evrak paylaşma"),
        ("ReportCreate", "rapor al|rapor nasıl oluşturulur|proje için rapor hazırlamak|raporu indirmek istiyorum"),
        ("ExportExcel", "görev excel indir|giderleri excele aktarmak istiyorum|faturaları excel olarak indir|csv alabilir miyim|projeleri dışa aktar"),
        ("ImportExcel", "excelden görev içe aktar|toplu excel yükleme|giderleri içe aktarmak|excel dosyası yüklemek istiyorum"),
        ("CalendarEvent", "takvime etkinlik eklemek istiyorum|takvime nasıl eklerim|takvimde yeni etkinlik ekle|ajandaya ekleme"),
        ("CalendarSync", "google takvimimi bağlamak istiyorum|outlook takvimi ile senkron|google takvim nasıl bağlanır bağla|takvim senkronizasyonu"),
        ("CalendarPrint", "takvimi yazdır|takvimin çıktısı|takvimi pdf almak|takvimi nasıl yazdırırım"),
        ("GrantFile", "hibe dosyası nedir|hibe dosyam nerede|hibe dosyası ne işe yarar|hibe dosyaları"),
        ("GrantEvidence", "hibe evrakını yüklemek istiyorum|başvuru belgelerini nereye yüklerim|hibe belgesi nasıl yüklenir|başvuruya evrak eklemek"),
        ("GrantSubmit", "başvuruyu nasıl gönderirim|başvurumu göndermek istiyorum|başvuru gönderme|başvuruyu kuruma gönderdim"),
        ("GrantDecision", "hibe kararını girmek istiyorum|karar nasıl girilir|başvurunun kararı|kurum kararı ekle"),
        ("GrantAppeal", "karara itiraz etmek istiyorum|itiraz nasıl yapılır|başvuruya itiraz|reddedildi itiraz etmek"),
        ("ConsultantMessage", "danışmanıma nasıl yazarım|danışmanla görüşmek istiyorum|danışmana mesaj göndermek|mesaj gönder"),
        ("GrantWithdraw", "hibeyi iptal et|başvurumu geri çekmek istiyorum|başvurudan vazgeçtim|ilgimi nasıl geri çekerim"),
        ("GrantDismiss", "bu hibeyle ilgilenmiyorum|bu çağrıyla ilgilenmiyoruz|hibeyi gizlemek|ilgilenmiyorum nasıl derim"),
        ("GrantFollow", "hibeyi takip etmek istiyorum|çağrıyı takip et|hibeyi nasıl takip ederim|takip ettiğim hibeler"),
        ("GrantIdea", "bir proje fikrim var|fikrimi nasıl paylaşırım|fikir göndermek istiyorum|proje fikri ekle"),
        ("CompanyAddress", "kurum adresini değiştirmek|şirket unvanı değişti|adresimizi güncellemek|firma adresi nerede"),
        ("CompanyFromDocument", "belgeden bilgi doldurmak|kurum bilgisini belgeden doldur|belgeden otomatik doldurma|şirket verilerini belgeden doldurmak"),
        ("LogoPhoto", "logo nasıl değişir|logomuzu eklemek istiyorum|profil fotoğrafımı değiştirmek|firma logosu"),
        ("UserCreate", "kullanıcı davet et|yeni bir kullanıcı açmak|kullanıcı nasıl eklenir|sisteme kullanıcı eklemek istiyorum"),
        ("UserRole", "kullanıcının yetkisini değiştirmek|birine yetki vermek rol ata|kullanıcı yetkileri düzenle|kullanıcıya rol vermek"),
        ("UserDeactivate", "kullanıcıyı silmek istiyorum|ayrılan kullanıcıyı kapatmak|kullanıcı nasıl silinir|kullanıcı kaldırma"),
        ("UserLimit", "kaç kullanıcı hakkım var|en fazla kaç kullanıcı eklenir|kullanıcı limiti|paketimin limiti ne"),
        ("SubscriptionInvoices", "abonelik faturası nerede|paket faturamı görmek|üyelik ödemesi|paket ödemesi nasıl yapılır"),
        ("RoleCreate", "yeni rol eklemek|rol nasıl oluşturulur|yeni bir rol açmak|rol ekle"),
        ("PasswordChange", "şifre değiştirme|parolamı değiştirmek istiyorum|şifremi güncellemek|şifremi nasıl yenilerim"),
        ("PasswordForgot", "şifremi unuttum|parolamı unuttum|şifremi unuttum ne yapmalıyım|unuttum şifreyi"),
        ("AccountEdit", "e-posta adresimi değiştirmek|profilimi düzenlemek istiyorum|hesabım nerede|mailimi değiştir"),
        ("Logout", "nasıl çıkış yaparım|çıkış nerede|oturumu nasıl kapatırım|çıkış yapmak istiyorum"),
        ("Appearance", "dil ingilizce olsun|karanlık tema|temayı değiştirmek istiyorum|dili nasıl değiştiririm|türkçe yapmak istiyorum"),
        ("MenuCustomize", "menüyü düzenlemek istiyorum|menüyü nasıl değiştiririm|menüden gizlemek|menü ayarları"),
        ("Shortcuts", "kısayollar neler|klavye kısayolu|kısayol tuşları|klavye ile nasıl kullanılır"),
        ("GlobalSearch", "arama nasıl yapılır|arama kutusu nerede|aramak istiyorum|nasıl ararım"),
        ("QuickActions", "hızlı işlem|hızlı işlemler nerede|hızlı işlem ekranı|hızlı işlemler ne"),
        ("ProductTour", "yardım lazım|yardım|tanıtım turunu göster|yardım sayfası"),
        ("ReleaseNotes", "yeni neler var yenilikler|son yenilikler|sürüm notu|yenilikleri göster"),
        ("NotificationRead", "bildirimleri silmek istiyorum|tüm bildirimleri okundu yapmak|bildirim silme|bildirimler okundu olsun"),
        ("NotificationPush", "tarayıcı bildirimi|telefona bildirim gelsin|masaüstü bildirimlerini aç|telefonuma bildirim almak istiyorum"),
        ("FeedbackSend", "geri bildirim nasıl yapılır|sorun bildirmek istiyorum|şikayetim var|hata bildirmek"),
        ("FeedbackReplies", "geri bildirimime cevap geldi mi|geri bildirim cevapları|geri bildirimimin durumu|geri bildirime yanıt"),
        ("Privacy", "kişisel verilerim|kvkk metni|gizlilik politikası|hesabımı silmek istiyorum"),
        ("FormCreate", "form oluşturmak istiyorum|anket açmak|yeni form ekle|anket nasıl hazırlanır oluştur"),
        ("FormPublish", "formu yayınlamak istiyorum|anketi paylaş|form linki|formu nasıl paylaşırım"),
        ("FormResponses", "anket cevapları|formun yanıtlarını görmek|form cevapları nerede|anketin sonuçları"),
        ("FormEdit", "formu değiştirmek istiyorum|anketi düzenle|formu nasıl güncellerim|form düzenleme"),
        ("FormDelete", "formu silmek istiyorum|anket silme|form nasıl silinir|formu kaldır"),
        ("AiTasks", "yapay zekayla görev oluşturmak|yapay zeka ile görev açma|belgeden görev oluşturmak|yapay zeka görev üretsin"),
        ("AiPermission", "yapay zeka çalışmıyor|yapay zekayı açmak istiyorum|yapay zeka izni|yapay zeka nasıl açılır")
    });

    /// <summary>Her kelimesi hatalı yazılmış cümleler.</summary>
    public static IReadOnlyList<(string Key, string Text)> Misspelled { get; } = Split(new[]
    {
        ("InvoiceCreate", "fatra nasl eklrim"),
        ("ExpenseCreate", "masrf nerden grilir|gidr ekliycem"),
        ("ExpenseCapture", "fs fotgrafi yuklme"),
        ("TaskCreate", "yni grev olustrma"),
        ("TaskAssign", "grevi birne atma"),
        ("Calendar", "tkvim nrde"),
        ("OverdueTasks", "gecken gorvlerim"),
        ("WeekTasks", "bu hfta bitmli gorevlr"),
        ("MyTasks", "bna ait gorvler kac"),
        ("ProjectCreate", "yeni prje acmk"),
        ("ProjectBudget", "prjenin butcsi"),
        ("ProjectsAtRisk", "rsikli projler"),
        ("GrantsFind", "hbe cagrlari nerde"),
        ("GrantInterest", "hibye ilgi bildrmek"),
        ("GrantScore", "uym puni ne demk"),
        ("GrantsSuitable", "bze uygn hibe"),
        ("MyApplications", "basvrum ne drumda"),
        ("GrantDeadlines", "son bsvuru tarhi"),
        ("CompanyData", "krum bilgleri doldrma"),
        ("CompanyGaps", "eksk bilgilrim"),
        ("DocumentUpload", "dosya yklemek istyorm"),
        ("NotificationPreferences", "bilidrimleri kaptma"),
        ("PackageUpgrade", "pakt yukseltm")
    });

    /// <summary>Hazır cevabı olmayan sorular: kesin cevap VERİLMEMELİ.</summary>
    public static IReadOnlyList<string> WithoutAnswer { get; } =
    (
        "hibe pdf indir|proje yazdır|gideri kopyala|projeyi paylaş|takvimi sil|raporu taşı|geliri çoğalt|"
        + "maaş bordrosu nasıl yapılır|hava nasıl|personel izni girmek|telefon numaranız nedir|"
        + "merhaba|teşekkürler|sözleşme imzalama|stok takibi|kimsin sen|asdfgh|vergi dairesi|toplantı notu|"
        + "müşteri listesi|sunucu hatası|yemek kartı|kargo nerede|araç kiralama|iyi günler|kartvizit bastırmak|"
        + "internet çok yavaş|banka hesabı|qwerty|avukat lazım|mesai saatleri|kurs programı|uyku düzeni|"
        + "telefonum bozuldu|otel rezervasyonu|yol tarifi|pazar günü açık mı|ne yapmalıyım|silmek istiyorum"
    ).Split('|');

    private static List<(string, string)> Split(IEnumerable<(string Key, string Texts)> groups)
        => groups.SelectMany(g => g.Texts.Split('|').Select(t => (g.Key, t))).ToList();
}
