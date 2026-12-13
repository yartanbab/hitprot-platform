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
        ("PackageUpgrade", "paket yükseltme|üyeliğimi yenilemek istiyorum|aboneliği büyüt|paketi nasıl değiştiririm|üst pakete yükselt|paketimizi yenilemek|abonelik yükselt")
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
        "fatura nasıl silinir|proje iptal etme|görev excel indir|gideri sil|belge yazdır|hibe pdf indir|"
        + "projeyi kaldırmak istiyorum|takvimi yazdır|gelir kaydını silmek|faturayı iptal et|"
        + "maaş bordrosu nasıl yapılır|hava nasıl|personel izni girmek|şifremi unuttum|telefon numaranız nedir|"
        + "logo nasıl değişir|merhaba|teşekkürler|sözleşme imzalama|döviz kuru kaç|stok takibi|"
        + "kimsin sen|asdfgh|vergi dairesi|toplantı notu|kullanıcı davet et|müşteri listesi|"
        + "rapor al|dil ingilizce olsun|sunucu hatası|belgeyi sil|proje yazdır|faturanın çıktısını indir|"
        + "görevi kaldır|hibeyi iptal et|yemek kartı|kargo nerede|araç kiralama|iyi günler|kartvizit bastırmak|"
        + "internet çok yavaş|banka hesabı|qwerty|avukat lazım|mesai saatleri"
    ).Split('|');

    private static List<(string, string)> Split(IEnumerable<(string Key, string Texts)> groups)
        => groups.SelectMany(g => g.Texts.Split('|').Select(t => (g.Key, t))).ToList();
}
