using System.Collections.Generic;

namespace Apya.Platform.ReleaseNotes;

/// <summary>
/// Sürüm notları — kod içinde tutulur (her yayın kod ile birlikte gelir).
/// YENİ SÜRÜM EKLERKEN: listenin BAŞINA yeni bir <see cref="ReleaseNote"/> ekle
/// (en yeni ilk). <see cref="Latest"/> otomatik ilk öğedir; kullanıcı bunu
/// görmediyse ilk açılışta "Yenilikler" penceresi açılır.
///
/// MADDELER MÜŞTERİ ODAKLIDIR. Yalnız host yöneticisini ilgilendiren maddeler
/// (Sistem Sağlığı, kiracı yönetimi, paket süresi tanımlama, hibe çağrısı yönetimi)
/// BURAYA YAZILMAZ: kiracı müşterisi ya erişemediği bir özelliği arar ya da kendisini
/// ilgilendirmeyen işletim ayrıntısını okur. Ölçü tek soru: "bunu kiracıdaki bir
/// kullanıcı kendi ekranında görebilir/yapabilir mi?" Hayırsa madde girmez.
/// Kiracı yöneticisinin yaptığı işler (Ayarlar, menü düzeni, "Paketim") girer.
///
/// <para>🔴 KATALOGA MADDE EKLEMEK YAYINLAMAK DEĞİLDİR. Buradaki hiçbir madde host
/// /Admin/ReleaseNotes ekranından onaylamadan kullanıcıya gitmez; onaysız madde yalnız
/// host'a, "Onay bekliyor" rozetiyle görünür. Onay kararı maddenin BAŞLIĞINDAN türeyen
/// anahtara bağlıdır (<see cref="ReleaseNoteItem.Key"/>) — yayınlanmış bir maddenin
/// başlığını değiştirirsen onayı düşer.</para>
/// </summary>
public static class ReleaseNoteCatalog
{
    public static IReadOnlyList<ReleaseNote> All { get; } = new List<ReleaseNote>
    {
        new ReleaseNote(
            version: "2026.12.24",
            date: "24 Aralık 2026",
            title: "Sözleşmenizden bütçe kalemi ve görev önerileri",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Sözleşmenizi yükleyin, bütçe kalemleri ve görevler önerilsin",
                "Hibe dosyasının Proje planı sekmesine imzalı sözleşmenizi, bütçe ekinizi ya da iş planınızı yüklediğinizde yapay " +
                "zekâ belgeyi okur ve bulduklarını size önerir. Önce bütçe kalemlerini, sonra iş adımlarını ve görevleri " +
                "onaylarsınız; istemediklerinizin işaretini kaldırırsınız. Her önerinin yanında belgede geçtiği sayfa ve metin " +
                "yazar. Seçtikleriniz taslağa eklenir, planın tamamını onaylayana kadar projeye hiçbir şey yazılmaz. Belge PDF " +
                "ya da Word olmalıdır; taranmış (resim hâlindeki) belgeler okunamaz. Özellik, paketinizde yapay zekâ varsa ve " +
                "kurum yöneticiniz yapay zekâ aktarım iznini verdiyse çalışır.")
        ),

        new ReleaseNote(
            version: "2026.12.13",
            date: "13 Aralık 2026",
            title: "Apya Asistan, görev listesinde No kolonu, sadeleşen finans ekranları ve kalkan Excel aktarımı",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Apya Asistan: sorun, cevaplasın",
                "Üst çubuktaki \"Asistana sor\" düğmesine tıklayıp ne yapmak istediğinizi kendi cümlenizle yazarsınız. Asistan görev, " +
                "proje, hibe, gider, fatura ve belge işlerinin nasıl yapılacağını adım adım söyler ve ilgili ekranı açar. Harf " +
                "hatası yaparsanız sorunuzu yine anlar ya da \"Bunu mu demek istediniz?\" diye sorar. Hazır cevabı olmayan soruyu " +
                "\"Cevabı hazırlanınca haber ver\" ile ekibimize iletirsiniz. Asistan dışarıdaki bir yapay zekâ hizmetine bağlanmaz; " +
                "sorularınız, siz iletmedikçe saklanmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Asistan güncel rakamları söyler",
                "\"Geciken görevim var mı?\", \"Bu hafta ne bitmeli?\", \"Kaç projem riskte?\", \"Bana uygun açık hibe var mı?\" ve " +
                "\"Başvurularım ne durumda?\" gibi soruların cevabını asistan doğrudan rakamla verir. Rakamın alındığı saat altında " +
                "yazar, düğmesi ilgili ekranı açar. Yalnız görme yetkiniz olan kayıtlar sayılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Asistandan sıralı liste isteyin",
                "\"En uygun 3 hibe\", \"en acil işim hangisi\", \"bütçesi en yüksek proje\" ya da \"son 5 fatura\" yazdığınızda asistan " +
                "kayıtları sıralayıp gösterir; satıra tıklayınca o kaydın kendisi açılır. Ardından \"başka var mı\", \"hangisi en " +
                "kolay\" ya da \"ikincisinin bütçesi\" diye sormaya devam edebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Asistana bir kaydı adıyla sorun",
                "Proje, görev, fatura ya da başvurunun adını veya numarasını yazmanız yeterli: \"Kapadokya projesi ne durumda\", " +
                "\"GRV-12 kimde\", \"fatura ödendi mi\" gibi. Ardından \"peki bütçesi\" yazarsanız asistan aynı kayıttan devam eder. " +
                "Yalnız görme yetkiniz olan kayıtlar hakkında bilgi verir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bir işi neden yapamadığınızı asistan açıklar",
                "\"Neden proje açamıyorum\" ya da \"görevi silemiyorum\" yazdığınızda asistan yetkinize ve paketinize bakar, varsa engeli " +
                "ve kime başvuracağınızı söyler. \"Eş finansman ne demek\", \"TRL nedir\" gibi terimleri de kısaca açıklar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görev listesinde No kolonu ve ayarlanabilir kolonlar",
                "Görevler ekranında ve proje detayındaki görev listesinde ilk kolon görev numarasıdır (GRV-17 gibi); başlığına " +
                "tıklayınca numaraya göre sıralanır. Kolon başlığının sağ kenarını sürükleyerek genişliği değiştirirsiniz, çift " +
                "tıklayınca varsayılan genişliklere döner. Seçtiğiniz genişlikler kullandığınız tarayıcıda saklanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Tekrar eden görev numaraları düzeltildi",
                "Geçmişte aynı GRV numarasını almış görevlerden ilk açılan numarasını korur, diğerleri yeni bir numara alır. Bu " +
                "yüzden bazı eski görevlerinizin numarası değişmiş olabilir; yazışma ya da belgelerinizde GRV numarası " +
                "kullandıysanız kontrol etmenizi öneririz. Görevlerin içeriği değişmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Excel'e aktarma ve içe aktarma kurum hesaplarından kalktı",
                "Listelerdeki \"Excel'e aktar\" ve \"Excel'den içe aktar\" düğmeleri ile menüdeki İçe / Dışa Aktarma ekranı artık kurum " +
                "hesaplarında yer almaz. Proje bütçe raporunun Excel ve PDF olarak indirilmesi de buna dahildir. Kayıtlarınız " +
                "silinmedi; ekranlarda görmeye, eklemeye ve düzenlemeye devam edersiniz. Fatura ve görevi PDF olarak indirmek ile " +
                "takvim dosyası almak eskisi gibi çalışır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Finans ekranlarından kasa ve cari kalktı",
                "Gelir, gider ve fatura ödemesi girerken artık kasa sorulmaz. Finans Merkezi'ndeki kasa sekmesi ile Genel Bakış ve " +
                "takvimdeki kasa ve cari bilgileri de kalktı; fatura listesinde müşteri yerine proje adı görünür. Daha önce " +
                "girdiğiniz kayıtlar silinmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Danışmanınızın eklediği bütçe kalemleri bütçenizde",
                "Danışmanınızın projenize eklediği bütçe kalemi, ödeme dilimi ve bütçe revizyonu sizin bütçenizde görünmüyordu. " +
                "Bundan sonra eklenenler proje bütçenizde yer alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yapay zekâ kullanım hakkı ay başında yenilenir",
                "Aylık yapay zekâ kullanım hakkı dolan kurumlarda özellikler yeni ayda da kapalı kalabiliyordu. Artık hakkınız ay " +
                "başında kendiliğinden yenilenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Başvurularım özeti doğru söylüyor",
                "Başvurularım sayfasının üstündeki cümle, eksik form alanlarını ve bekleyen evrakları başvuru sayısı gibi " +
                "gösteriyordu. Artık \"Sizden beklenen 10 iş var\" biçiminde yazar.")
        ),

        new ReleaseNote(
            version: "2026.12.07",
            date: "7 Aralık 2026",
            title: "Yapay zekâ için kurum izni, proje durumu, fatura iptali, yeni görev detayı ve hibe önerilerinde uyum gerekçesi",

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Yapay zekâ özellikleri kurum izniyle çalışır",
                "Yapay zekâ ile görev oluşturma, belgeden doldurma ve değerlendirme artık kurumunuzun açık iznine bağlıdır. " +
                "Kurum yöneticisi Kurumsal Veriler ekranındaki \"Yapay zekâ aktarım izni\" kartından \"İzin ver\" diyene kadar " +
                "bu özellikler kurumunuzda çalışmaz. İzin verildiğinde e-posta, telefon, T.C. kimlik numarası ve IBAN yapay " +
                "zekâ hizmetine gizlenerek gönderilir, sonuçta size özgün hâliyle gösterilir. Yapay zekâya gönderilen ve " +
                "ondan gelen metinler 90 gün sonra silinir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görev detayı tek ekranda",
                "Görev penceresi dizüstü ekranda kaydırmadan sığar: üstteki bilgi satırı tek sıradadır, Genel sekmesinde " +
                "Açıklama solda, Yorumlar sağdadır ve her sütun kendi içinde kayar. Durumu başlıktaki durum çipinden " +
                "değiştirirsiniz. Finans sekmesi her görevde aynı yerdedir (Genel, Alt Görevler, Dosyalar, Finans). Tarih " +
                "alanlarında başlangıç solda, son tarih sağdadır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kurumsal Veriler üç bölümde, tek Kaydet",
                "Kurumsal Veriler sekiz ayrı kart yerine üç bölümde toplandı: Kurum kimliği, Ne yapmak istiyorsunuz? ve " +
                "Kapasite ve deneyim. Her bölümün başlığında kaç bilginin girildiği görünür. Sayfanın altındaki tek " +
                "\"Kaydet\" bütün değişiklikleri kaydeder; kaydetmeden sayfadan çıkmak isterseniz uyarılırsınız. Hiçbir soru " +
                "kaldırılmadı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Okunmuş bildirimler kaybolmaz",
                "Zildeki panelde \"Okunmamış\" ile \"Tümü\" arasında geçiş yaparsınız; okunmuş bildirimler soluk görünür ve " +
                "tıklayınca kayda gider. Bildirimler sayfası varsayılan olarak tümünü gösterir. Okunmuş bildirimler bir yıl " +
                "saklanır. Oturum açtığınızda en önemli üç okunmamış bildirim sağ üstte kart olarak çıkar; kartı kapatmak " +
                "bildirimi okundu yapmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe akışında \"Yeni\" rozeti ve Önerilenler sekmesi",
                "Son yedi günde yayına giren çağrıların kartında \"Yeni\" rozeti görünür. \"Size uygun\" sekmesinin adı " +
                "\"Önerilenler\" oldu ve bu sekmede de kartlar geniş ekranda üç sütundur. Başlık önerilen açık çağrı sayısını " +
                "söyler."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev kodları tekrar etmiyor",
                "Excel'den içe aktarılan görevlerin hepsi aynı GRV numarasını alabiliyordu; yapay zekâyla ya da hibe " +
                "başvurusundan açılan görevlere numara verilmiyordu. Artık her yeni görev kurumunuzda tekil bir numara alır " +
                "ve silinen görevin numarası yeniden verilmez. Daha önce verilmiş numaralar değiştirilmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev listesinde düzen ve gecikme uyarısı",
                "Görev listesinde bir kolonu gizlediğinizde açılan yer Başlık kolonuna gider. Proje sayfasındaki görev " +
                "listesi son tarihe göre sıralanır. Tamamlanmış ya da iptal edilmiş görevde \"N gün gecikti\" uyarısı artık " +
                "çıkmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje bütçe raporu Finans Merkezi'nde",
                "Projenin bütçe raporunu Excel ya da PDF olarak Finans Merkezi'nden indirirsiniz: proje seçiliyken üstteki " +
                "çubukta iki düğme çıkar. Proje detayındaki bütçe menüsü ve bütçe bildirimleri de Finans Merkezi'ne götürür. " +
                "Kullanılmayan Mizan raporu ve yıl sonu kur değerlemesi ekranları kaldırıldı; daha önce kaydedilen veriler " +
                "silinmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "İçe aktarmada \"Bunu mu demek istediniz?\"",
                "Excel'den içe aktarırken bir proje, kişi, durum ya da kategori adı listedekiyle birebir tutmazsa önizlemede " +
                "en benzer kayıtlar önerilir. Seçtiğiniz öneri aynı değerin geçtiği bütün satırlara uygulanır; Excel " +
                "dosyanızı düzeltip yeniden yüklemeniz gerekmez. Hiçbir değer siz seçmeden değiştirilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Uzun adlı projelerde daha düzenli üst kısım",
                "Üst çubuk ve proje şeridi uzun proje adlarında taşmaz: arama kutusu tek satırda kalır, proje düğmeleri adın " +
                "yanına çıkar, şerit iki satırda toplanır ve yalnız her şey sığınca tek satıra iner. Proje detayı, Görevler " +
                "ve Finans Merkezi'nde ana alan ekranın iki kenarına yaslanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projelerin durumu: Planlandı, Devam ediyor, Beklemede, Kapandı",
                "Proje detayının ⋯ menüsündeki \"Durumu değiştir\" ile projenin durumunu seçersiniz. Kapalı projeye görev ya da gelir-gider kaydı eklenemez ve bu kayıtlar değiştirilemez; kayıtları " +
                "okumaya ve raporlamaya devam edersiniz. Kapalı projeyi yeniden açarken gerekçe yazmanız istenir. Projeler " +
                "listesinde kapalı projeler varsayılan olarak gizlidir, \"Kapalı\" çipinde görünür. Mevcut projeleriniz " +
                "\"Devam ediyor\" durumundadır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Fatura iptali ve ödeme geri alma",
                "Faturanın menüsündeki \"İptal Et\" ile faturayı gerekçesini yazarak iptal edersiniz. Gerekçe, tarihiyle " +
                "birlikte fatura notlarına eklenir ve fatura artık değiştirilemez. Ödemesi olan fatura iptal edilemez; önce " +
                "ödemeleri geri almanız gerekir. Faturanın Ödemeler bölümündeki \"Geri al\", yanlış girilen ödemeyi kasa " +
                "hareketiyle birlikte kaldırır ve faturanın durumu kalan ödemelere göre yeniden hesaplanır. Düzeltilmiş " +
                "ödemeyi aynı dekont numarasıyla yeniden girebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe kartında uyum yüzdesi ve gerekçesi",
                "Fırsatlar ekranındaki her kartta uyum yüzdesi görünür. Yüzdeye tıklayınca açılan pencere, uyumun hangi " +
                "ölçütlerden geldiğini, karşıladığınız, karşılamadığınız ve bilgisi eksik şartları gösterir; çağrı " +
                "ayrıntısının sağ panelinde de aynı gerekçe yer alır. Yüzde yalnız bir iki ölçüte dayanıyorsa kartta " +
                "\"N ölçüte göre\" notu çıkar; pencere, eksiğin sizin Kurumsal Verilerinizde mi yoksa programın az ölçüt " +
                "tanımlamasından mı kaynaklandığını söyler. Uyum skoru başvurunun kabul edilme olasılığı değildir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Tepkileriniz benzer çağrıların uyumunu değiştirir",
                "İlgi bildirdiğiniz, takibe aldığınız ya da başvurduğunuz bir programa konu bakımından benzeyen çağrıların " +
                "uyumu yükselir. \"Alan dışı\" gerekçesiyle kapattığınız bir programa benzeyen çağrıların uyumu düşer; bu " +
                "çağrılar gizlenmez. \"Neden?\" penceresi hangi programa benzediğini adıyla söyler. Son 180 gündeki " +
                "tepkileriniz sayılır; \"Geri al\" ile etkisi kalkar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Daha sade hibe kartı",
                "Fırsatlar ekranındaki kartlarda tutar ile uyum aynı satırda, uygunluk durumu ile gerekçesi tek satırda " +
                "yer alır. \"İlgilenmiyorum\" ve \"İncele\" düğmeleri kartın altında yan yanadır. Tutar belirtilmemiş " +
                "çağrılarda bu açıkça yazar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Profili Düzenle Kurumsal Veriler'e götürür",
                "Hibeler ekranındaki \"Profili Düzenle\" artık Kurumsal Veriler sayfasının başındaki kurum profili " +
                "bölümünü açar; kurum türü, iller ve tematik alan, ciro ve ortaklık bilgilerinizle aynı sayfadadır. " +
                "\"Kaydet ve hibelere dön\" ile kaydedip güncel önerilerinize dönersiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Tahsilat tarihini siz girersiniz",
                "Faturaya ödeme girerken ödeme tarihini formda seçersiniz; kasa hareketi ve kur o güne göre yazılır. " +
                "Geçmiş tarihli bir tahsilat artık girildiği güne düşmez. İleri bir tarih kabul edilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev iptali her yerden gerekçeyle",
                "Görevi panoda İptal sütununa bırakırken, listede ya da panoda toplu iptal ederken ve görev ayrıntısından " +
                "iptal ederken neden yazmanız istenir. Görev formunun durum seçicisinde artık \"İptal\" yoktur. İptal " +
                "edilmiş görevin durumunu değiştirmek için önce iptali geri alırsınız; görev önceki durumuna döner."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Bir e-posta adresi tek hesapta kullanılır",
                "Kullanıcı eklerken ya da profilinizi düzenlerken başka bir hesapta kayıtlı e-posta adresini girerseniz " +
                "\"Bu e-posta adresi kullanılamaz.\" uyarısı çıkar. Mevcut hesaplarınız olduğu gibi çalışmaya devam eder."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Otomatik hibe önerileri geliyor",
                "Bazı kurumlarda \"Size uygun\" sekmesine kendiliğinden hiçbir program önerilmiyordu: kurumunuzun tematik " +
                "alanları çağrıların konularıyla eşleşmiyor, Türkçe harfler karşılaştırmayı bozuyordu. Artık kurum " +
                "verilerinize uyan programlar önerilir. Programın bölgesi dışındaysanız çağrı önerilmez, \"Tümü\" " +
                "sekmesinde gerekçesiyle durur."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Gelir ve gider düğmeleri yetkinize göre",
                "Gelir ya da gider girme yetkiniz yoksa \"Yeni Gelir\", \"Yeni Gider\" ve \"Masraf Yakala\" düğmeleri " +
                "görünmez. Eskiden form doldurulduktan sonra kaydederken hata alınıyordu.")
        ),

        new ReleaseNote(
            version: "2026.12.01",
            date: "1 Aralık 2026",
            title: "Kurumsal Verilerde satır satır listeler, hibe tercihleri ve belgeden liste satırı",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Ortaklıklar ve projeler satır satır",
                "Kurumsal Veriler'de ortaklıklarınızı, APYA dışında yürüttüğünüz projeleri, planladığınız projeleri ve " +
                "stratejik hedeflerinizi artık tek metin kutusuna değil, \"Satır ekle\" ile satır satır girersiniz; kurum, " +
                "ülke, yıl, bütçe gibi bilgiler ayrı alanlardadır. Daha önce yazdığınız metin \"Önceki kaydınız\" altında " +
                "durur, yeni satırlara aktarmanız yeterlidir. Yurt dışı ortak sayısı ve tamamlanmış proje sayısı gibi " +
                "bilgiler satırlarınızdan kendiliğinden hesaplanır; bunları şart koşan programlarda uygunluğunuz buna göre " +
                "değerlendirilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe tercihleriniz önerileri yönlendirir",
                "Kurumsal Veriler'in Tercihler bölümünde öncelikli konularınızı, başvurmak istediğiniz programları, " +
                "ilgilenmediğiniz konuları ve destek türlerini (örneğin geri ödemeli destek) listeden seçebilirsiniz. " +
                "Başvurmak istediğiniz programın çağrısı \"İstediğiniz program\" rozetiyle grubunun en üstünde görünür ve " +
                "yeni çağrısı yayınlandığında bildirim alırsınız. Öncelikli konunuza uyan çağrıların uyum puanı yükselir. " +
                "İlgilenmediğinizi söylediğiniz alandaki çağrılar gizlenmez; puanı düşer ve \"Alan dışı dediniz\" notuyla " +
                "görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Her alan için yardım ve örnek",
                "Kurumsal Veriler'de alanın yanındaki ⓘ işareti, bilginin ne için sorulduğunu ve nasıl doldurulacağını " +
                "anlatır. Kutuların içinde örnek bir yanıt görünür; \"Örnek göster\" ile örneğin tamamını açabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Belgeden ortaklık ve proje satırları",
                "Belgeden doldurduğunuzda yapay zekâ belgedeki ortaklıklarınızı ve APYA dışında yürüttüğünüz projeleri de " +
                "satır satır önerir; her satır belgedeki alıntısıyla ayrı bir öneri olarak gelir. \"Listeye ekle\" ile " +
                "onayladığınız satır listenizin sonuna eklenir. Elle girdiğiniz satırlar değişmez; listede aynı ad ve yılla " +
                "zaten bulunan bir kayıt ikinci kez eklenmez. Premium ve Enterprise paketlerde."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "APYA yapay zekâsını geliştirme izni",
                "Kurum yöneticisi, Kurumsal Veriler'in altındaki kartta APYA'nın kendi öneri modelini geliştirmesine izin " +
                "verebilir. İzin verirseniz kurum bilgileriniz ve hibe önerilerine verdiğiniz tepkiler anonim olarak " +
                "kullanılır; kurumunuzun adı, notlarınız ve yazdığınız metinler kullanılmaz, ciro ve bütçe gibi sayılar " +
                "aralığa çevrilir. İzin varsayılan olarak kapalıdır; kapattığınızda bu amaçla tutulan kayıtlarınız silinir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Belgeden doldurmada daha isabetli alıntılar",
                "Belgeden gelen önerinin yanındaki alıntı artık değerin yazdığı cümleyi ya da tablo satırını gösterir; " +
                "öneriyi belgeyle karşılaştırmak kolaylaşır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Excel'e aktarırken ekran kilitlenmiyor",
                "Fırsatlar gibi bazı ekranlarda Excel'e aktarınca ekran 10 saniye kadar \"Yükleniyor…\" ile örtülüyor, bu " +
                "sürede istenen CSV dosyası inmiyordu. Artık dosya inerken ekran açık kalır.")
        ),

        new ReleaseNote(
            version: "2026.11.15",
            date: "15 Kasım 2026",
            title: "İçe ve dışa aktarma tek ekranda; Kurumsal Veriler, eş finansman uygunluğu ve kasasız gider",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütün aktarımlar tek ekranda",
                "Menüde Platform › İçe / Dışa Aktarma ekranı var. Dışa aktar sekmesinde erişebildiğiniz bütün " +
                "listeleri Excel ya da CSV olarak indirirsiniz; İçe aktar sekmesinden modülün içe aktarma " +
                "penceresini açarsınız. Geçmiş sekmesi kurumunuzda kimin ne zaman hangi dosyayı aktardığını, kaç " +
                "satırın kaydedildiğini ve reddedilen dosyaları gösterir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "CSV olarak indirin ve yükleyin",
                "Ekranlardaki \"Excel'e aktar\" düğmesinin yanındaki oktan aynı listeyi, aynı süzgeç ve sıralamayla " +
                "CSV olarak indirebilirsiniz. İçe aktarma pencereleri Excel'in yanında CSV dosyasını da kabul eder; " +
                "\"CSV şablonu\" bağlantısıyla boş şablonu da CSV indirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Aktarım şablonları",
                "İçe / Dışa Aktarma › Şablonlar sekmesinde bir liste için hangi sütunların, hangi sırayla ve hangi " +
                "başlıkla ineceğini kaydedebilirsiniz. İçe aktarma şablonunda dosyanızdaki başlığı alana " +
                "bağlarsınız: örneğin bankanızın dosyasındaki \"İşlem Günü\" sütununu Tarih olarak tanıtıp dosyayı " +
                "olduğu gibi yükleyebilirsiniz. Her değişiklik yeni sürüm olarak saklanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projeleri ve faturaları Excel'den içe aktarın",
                "Projeler ve Faturalar ekranlarında \"Excel'den içe aktar\" var. Proje kodunu boş bırakırsanız " +
                "sıradaki kod verilir. Faturada aynı fatura numarası taşıyan satırlar tek faturanın kalemleri olur; " +
                "faturalar ödenmemiş olarak açılır, tahsilatı ekrandan girersiniz. Hatalı satır varsa hiçbir satır " +
                "kaydedilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kurumsal Veriler",
                "Kurum Profili'nden açılan Kurumsal Veriler ekranında kurumunuzun hedeflerini, kapasitesini, eş " +
                "finansman imkânını ve ortaklıklarını girebilirsiniz. Bilmediğiniz alanı boş bırakmanız yeterli; boş " +
                "alan sıfır sayılmaz. Bir bilginin geçerlilik süresi dolduğunda size bildirim gelir; bilgi " +
                "değişmediyse \"Hâlâ güncel\" demeniz yeterli."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hangi bilgiyi girmeliyim?",
                "Hibe ekranı, kurumunuz hakkında eksik kalan bilgilerden en çok çağrıyı değerlendirilebilir yapacak " +
                "olanları öne çıkarır ve sizi doğrudan ilgili alana götürür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kurumsal Verileri belgeden doldurun",
                "Kurumsal Veriler ekranındaki \"Belgeden doldur\" ile faaliyet raporu gibi bir PDF ya da Word belgesi " +
                "yükleyin; yapay zekâ belgeden bulduğu bilgileri öneri olarak getirir. Her önerinin yanında " +
                "belgedeki alıntı, sayfası ve şu anki değeriniz görünür; öneriyi onaylar, düzelterek onaylar ya da " +
                "reddedersiniz. Onaylamadığınız hiçbir bilgi kaydedilmez. Premium ve Enterprise paketlerde."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "İndirdiğiniz dosyayı geri yükleyebilirsiniz",
                "Gider ve gelir dosyasında artık proje ve bütçe kalemi, görev dosyasında açıklama da var; Kurlar " +
                "ekranından ve proje bütçe kalemlerinden de Excel'e indirebilirsiniz. Bu dosyalar aynı ekranın içe " +
                "aktarmasına doğrudan yüklenebilir; örneğin bir projenin bütçe kalemlerini başka bir projeye " +
                "taşıyabilirsiniz. Aynı adı taşıyan projeler dosyada proje koduyla yazılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje sayfasından görevleri aktarın",
                "Proje sayfasının ⋯ menüsündeki Görevler bölümünden projenin bütün görevlerini Excel ya da CSV " +
                "olarak indirebilir, Excel'den görev içe aktarabilirsiniz. Buradan yüklediğiniz dosyada Proje " +
                "sütunu boş olan satırlar bu projeye eklenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Eş finansman ve kurum bilgileri uygunluğa giriyor",
                "Eş finansman isteyen çağrılarda kurumunuzun eş finansman kapasitesi girilmemişse çağrı \"Koşullu\" " +
                "görünür ve nedeni çağrı sayfasında açıklanır; kapasitenizi Kurumsal Veriler'e girdiğinizde " +
                "değerlendirme güncellenir. Programın kurum bilgilerinize koyduğu şartlar çağrı sayfasındaki " +
                "uygunluk tablosunda gösterilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Profil doluluğu açık çağrılara göre",
                "Hibe ekranındaki profil doluluk yüzdesi ve eksik alan sayısı artık yalnız açık çağrıların gerçekten " +
                "sorduğu bilgileri sayar. Faaliyet iliniz gibi birçok programın şart koştuğu bilgiler öne çıkar; " +
                "hiçbir programın sormadığı bilgiler yüzdenizi düşürmez. Çağrılar açılıp kapandıkça yüzde de " +
                "güncellenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe önerileri kurum türünüze göre",
                "Hibe ekranı kurum türünüzün başvuramayacağı programları artık önermez: örneğin bir derneğe yalnız " +
                "şirketlerin başvurabildiği KOSGEB destekleri, hiçbir kuruma da yalnız bireylerin, okulların, " +
                "üniversitelerin ya da kamu kurumlarının başvurabildiği programlar önerilmez. Programın hangi kurum " +
                "türlerine açık olduğu çağrı sayfasındaki uygunluk tablosunda \"Kurum türü\" satırında görünür. Kurum " +
                "türünüz bilinmiyorsa program elenmez, \"Koşullu\" görünür; türünüzü Hibe ekranındaki kurum profilinize " +
                "kaydettiğinizde değerlendirme güncellenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Kadın ve genç girişimci önceliği uyum puanında",
                "Kurumsal Veriler'de kadın ya da genç girişimci olduğunuzu işaretlerseniz, bu gruplara öncelik veren ve " +
                "çalışma alanınıza uyan programlarda uyum puanınız yükselir. İşaretlemezseniz ya da \"hayır\" derseniz " +
                "puanınız düşmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Kamu borcu şartı uygunluğa giriyor",
                "Türkiye'deki kamu destek programlarında vadesi geçmiş vergi ya da SGK borcu olmaması şartı artık " +
                "değerlendiriliyor. Bu bilgiyi girmediyseniz ilgili çağrılar \"Koşullu\" görünür; Kurumsal Veriler'deki " +
                "\"Vadesi geçmiş kamu borcu\" sorusunu bir kez yanıtladığınızda hepsi birden güncellenir. Borcunuz varsa " +
                "bu çağrılar \"Şartları karşılamıyor\" görünür; borcu ödediğinizde ya da yapılandırdığınızda yanıtınızı " +
                "değiştirebilirsiniz. Yanıtınız üç ayda bir teyit istenir. Kesin şart için çağrı metnine bakın."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "İlgilenmediğiniz hibe çağrılarını kapatın",
                "Hibe ekranındaki kartlarda ve çağrı sayfasında \"İlgilenmiyorum\" diyerek çağrıyı önerilerinizden " +
                "çıkarabilirsiniz. Kısa bir gerekçe seçersiniz, isterseniz not eklersiniz. Kapattığınız çağrılar " +
                "\"Kapattıklarım\" sekmesinde durur ve \"Geri al\" ile döner. Seçtiğiniz gerekçe danışmanınıza " +
                "görünür, notunuz görünmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Kullanıcı adları artık tekil",
                "Bir kullanıcı adı artık bütün platformda tek kişiye ait. Aynı adı başka bir kurumdaki biri de " +
                "kullanıyorsa hesabınızın adı güncellenmiş olabilir ve bir kez yeniden giriş yapmanız gerekebilir. " +
                "E-posta adresiniz ve şifreniz değişmez; onlarla girmeye devam edebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Başarısız belge okumasını yeniden deneyin",
                "Belgeden doldururken okuma başarısız olursa belgeyi yeniden yüklemeniz gerekmez: okumanın " +
                "sayfasındaki \"Yeniden dene\" aynı belgeyi tekrar okutur ve öneriler aynı sayfada çıkar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Gider kaydında kasa isteğe bağlı",
                "Gider girerken kasa seçmek zorunlu değil. Kasa seçmezseniz gider projenin bütçesine ve raporlara yine " +
                "işlenir ama hiçbir kasanın bakiyesini düşürmez; kasayı sonradan seçebilirsiniz. Gider penceresi " +
                "artık ilk kasayı kendiliğinden seçmez. Excel'den içe aktarmada ve telefondaki Masraf Yakala'da da " +
                "kasa isteğe bağlı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yenilenen giriş ekranı",
                "Giriş ekranında alanlar ve düğmeler daha büyük, renkler APYA lacivertinde. Telefonda form ekranın " +
                "tamamını kullanır; kayıt talebi bağlantısı giriş düğmesinin altında, Aydınlatma Metni ve Gizlilik " +
                "Politikası bağlantıları sayfanın altında."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Projeler ve Görevler'de daha sade araç çubuğu",
                "Projeler ekranında görünüm (Liste / Kart), yoğunluk ve Excel düğmeleri \"Yeni Proje Ekle\"nin " +
                "yanındaki ⋯ menüsünde toplandı. Görevler'deki \"+ Filtre\" menüsünde ikinci bir seçim açan satırlar " +
                "okla gösterilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hazır roller aktarım izinleriyle gelir",
                "Yeni kurulan kurumlarda Gözlemci rolü erişebildiği listeleri dışa aktarabilir; Proje Sorumlusu ve " +
                "Muhasebe rolleri içe de aktarabilir, Muhasebe aktarım şablonlarını da düzenler. Daha önce " +
                "oluşturulmuş rollerinize bu izinleri Ayarlar › Roller ekranından verebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Aktarım geçmişinde yalnız erişebildikleriniz",
                "İçe / Dışa Aktarma › Geçmiş sekmesi artık yalnız erişim izniniz olan listelerin aktarımlarını " +
                "gösterir; örneğin finans ekranlarına erişimi olmayan bir kullanıcı gider aktarımlarını görmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kapanan çağrıda başvuru ekranı durumu baştan söyler",
                "Gönderilmemiş bir başvurunun çağrısı kapandıysa Gönder düğmesi kapalı olur ve nedeni ekranda yazar; " +
                "yazdıklarınız saklanmaya devam eder. Son başvuru tarihi geçmiş çağrıda eksi gün sayısı yerine " +
                "çağrının kapandığı görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Belgeler'deki yönetim işlemleri açıldı",
                "Belgeler modülünün açık olduğu paketlerde toplu belge işlemleri, kurum uygunluğu, rapor ve teslim " +
                "paketi üretme, süreli dış paylaşım bağlantısı ve belge kuralları kurum yöneticisine açılmıyordu. " +
                "Artık yönetici rolünde açık; diğer rollere Ayarlar › Roller ekranından verebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yapay zekâyla görev oluşturma düzeldi",
                "Yapay zekâyla görev oluşturma ve PDF'ten görev çıkarma hata verip sonuç döndürmeyebiliyordu. " +
                "İkisi de düzeldi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yapay zekâ değerlendirmeleri düzeldi",
                "Yapay Zekâ Değerlendirme Merkezi'nde başlatılan değerlendirmeler hata verip sonuç " +
                "döndürmeyebiliyordu. Düzeldi.")
        ),

        new ReleaseNote(
            version: "2026.11.11",
            date: "11 Kasım 2026",
            title: "Excel'den toplu içe aktarın, kayıtlara belge ekleyin; fatura PDF'i ve takvim dosyaları",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Excel'den toplu içe aktarın",
                "Giderler, Gelirler, Görevler ve Kurlar ekranlarında, proje sayfasındaki bütçe kalemlerinde " +
                "\"Excel'den içe aktar\" düğmesi var. Şablonu indirip doldurun, önizleyin; hata yoksa tek tıkla " +
                "kaydedin. Hatalı satır varsa hiçbir satır kaydedilmez. Bütçe kalemlerinde alt kalemleri aynı " +
                "dosyada üst kalemin koduyla bağlayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gidere, gelire ve faturaya belge ekleyin",
                "Gider, gelir ve fatura pencerelerinde \"Belge ekle\" alanı var: faturayı, fişi ya da dekontu kaydı " +
                "girerken seçin. Tahsilat girerken banka dekontunu da ekleyebilirsiniz. Telefonda Masraf Yakala ile " +
                "çektiğiniz fiş masrafla birlikte kaydedilir. Belgeler, Belgeler ekranına kaydedilir ve kayda " +
                "bağlanır. Belgeler paketi olan hesaplarda geçerlidir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Faturayı ve başvuru özetini PDF olarak indirin",
                "Faturalarınızı tek tıkla PDF olarak indirip e-postaya ekleyebilirsiniz; bu dosya e-fatura yerine " +
                "geçmez. Hibe başvurunuzun özetini (proje, hedefler, bütçe) başvuru ekranından PDF olarak " +
                "indirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Tarihleri kendi takviminize ekleyin",
                "Hibe detayındaki \"Takvime ekle\" ile son başvuru tarihini Google, Outlook ya da Apple takviminize " +
                "eklersiniz. Takvim ekranında gördüğünüz aralığı da tek dosyayla kendi takviminize aktarabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "KDV istisna belgesiyle KDV'siz fatura",
                "Projenizin KDV istisna belgesini (belge no ve geçerlilik tarihi) proje sayfasındaki Bütçe panelinden " +
                "kaydedin. Belge geçerliyken o projeye keseceğiniz faturalarda belge no kendiliğinden gelir ve fatura " +
                "KDV'siz hazırlanır; belge no fatura çıktısında da yer alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe ve belge listeleri de Excel'e",
                "Hibe fırsatlarını, başvurularınızı ve Belgeler listesini ekranda gördüğünüz süzgeç ve klasörle " +
                "Excel'e indirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Formları ve rapor şablonlarını dosyayla taşıyın",
                "Formlarınızı ve rapor şablonlarınızı JSON dosyası olarak indirip başka bir hesaba yükleyebilirsiniz. " +
                "İçe aktarılan form taslak olarak, rapor şablonu yeni şablon olarak açılır; var olanların üzerine " +
                "yazılmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Makro Ekran artık Hızlı İşlemler",
                "Makro Ekran'ın adı Hızlı İşlemler oldu. Menünün en üstünde yer alır, girişten sonra ilk bu ekran " +
                "açılır; telefonda ilk sekmedir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe uygunluğunda il eşleşmesi",
                "Hibe programlarının bölgesi artık il listesinden geliyor. Kurumunuzun ili programın bölgesinde " +
                "değilse uygunluk ön değerlendirmesinde bunu açıkça görürsünüz. İl adındaki yazım farkları " +
                "(istanbul / İstanbul) eşleşmeyi bozmuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Ekranlar tamamen Türkçe",
                "Menü ve ekranlarda İngilizce kalan terimler Türkçeleşti (Yapay Zekâ, İstem, Belge, Kilometre taşı…); " +
                "tüm metinler size \"siz\" diye hitap ediyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Telefonda sayfa geçişinde \"Yükleniyor\" işareti",
                "Listede bir satıra ya da karta dokunduğunuzda, süzgeç değiştirdiğinizde veya geri döndüğünüzde sayfa " +
                "gelene kadar ekranda APYA işareti ve \"Yükleniyor…\" yazısı görünür; dokunuşunuzun alındığını " +
                "bilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Fatura çıktısı, proje kartları ve kurum adı düzeldi",
                "Fatura çıktısında örnek IBAN ve vergi numarası artık görünmüyor; genel toplam ve ödeme durumu doğru " +
                "basılıyor. Proje listesinde kapak görseli olan kartlar diğer kartlarla aynı boyda görünüyor. Üst " +
                "çubukta kurumunuzun adı resmî unvanıyla görünür.")
        ),

        new ReleaseNote(
            version: "2026.11.06",
            date: "6 Kasım 2026",
            title: "Listeleri Excel'e aktarın, APYA'yı telefonunuza ekleyin; faturalar düzenlenebilir, yeni APYA görünümü",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Listeleri Excel'e aktarın",
                "Görevler, Projeler, Giderler, Gelirler ve Faturalar listesini ekranda gördüğünüz süzgeç, arama ve " +
                "sıralamayla Excel'e indirebilirsiniz. Kasa & Banka'da bir hesap seçip o hesabın tüm hareketlerini " +
                "tek dosyada alabilir, proje sayfasındaki Bütçe menüsünden bütçe raporunu Excel ya da PDF olarak " +
                "indirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "APYA'yı telefonunuzun ana ekranına ekleyin",
                "Avatar menüsündeki \"Uygulamayı yükle\" ile APYA ana ekranınıza tek dokunuşla açılan bir uygulama " +
                "olarak eklenir; iPhone'da adımlar ekranda gösterilir. Ana ekrandan açtığınızda bildirimleri açabilir, " +
                "görev ve proje gelişmelerini kilit ekranınızda görebilirsiniz. Okunmamış bildirim sayısı uygulama " +
                "simgesinde görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Faturaları düzenleyin",
                "Fatura detayındaki \"Düzenle\" ile kalemleri, tutarı, KDV oranını, tarihleri ve bütçe kalemini " +
                "değiştirebilirsiniz. Ödeme girilmiş faturada da tutar, kalem ve KDV düzeltilebilir; ödeme durumu yeni " +
                "tutara göre kendiliğinden güncellenir. Ödeme kayıtlarını korumak için ödenmiş faturanın karşı tarafı " +
                "ve yönü değiştirilemez. Karşılığı gider kaydı olmayan alış faturasından tek tıkla " +
                "gider kaydı oluşturabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "KDV dahil fiyatla fatura girin",
                "Fatura girerken \"Fiyatlar KDV dahil\" kutusunu işaretlerseniz yazdığınız fiyatlar KDV'den arındırılarak " +
                "kaydedilir; fatura toplamı girdiğiniz tutarla aynı çıkar. Kalemlerin altında ara toplam, KDV ve genel " +
                "toplam siz yazdıkça güncellenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütçe kalemlerinde hibe ve kurum payı, alt kalemler",
                "Projenize destek oranı girerek her bütçe kaleminin hibeden ve kurumunuzdan karşılanan tutarını " +
                "görebilir, gerekirse kalem bazında hibe payını elle girebilirsiniz. Kalemleri \"Personel → 1.1, 1.2\" " +
                "gibi üst ve alt kalem olarak düzenleyebilir, listeyi arayıp süzebilir ve her sütuna göre " +
                "sıralayabilirsiniz. Liste kod sırasıyla (1, 2, 2.1, 2.2 …) gelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kapanış ve ara raporlar için hazır şablonlar",
                "Rapor oluşturucuda TÜBİTAK, KOSGEB, kalkınma ajansları, Avrupa Birliği programları, vakıflar ve " +
                "uluslararası fonlar için kapanış ve ara rapor şablonları var. Bölümler kurumun resmî formundaki " +
                "sırayla gelir, projenizi seçtiğinizde rapor kendi verinizden dolar. Şablonlar kuruma göre gruplu; " +
                "arama kutusuna kurum ya da şablon adını yazarak aradığınızı hemen bulursunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe evraklarında imza ve kaşe kontrolü",
                "Islak imza ya da kaşe gereken belgeler evrak listesinde etiketle gösterilir. Belge yüklediğinizde " +
                "e-imza, belgenin taranmış olup olmadığı ve doldurulmamış alanlar kontrol edilir; eksik görülürse siz " +
                "ve danışmanınız uyarılırsınız."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe evrakı proje sayfasında",
                "Hibe başvurusundan oluşturulan projelerde, başvuruda yüklediğiniz evrakı proje sayfasının Belgeler " +
                "sekmesinde durumu ve sürümüyle birlikte görebilirsiniz. Evrakı açmak ya da yenisini yüklemek için " +
                "listedeki bağlantı sizi başvurunun evrak ekranına götürür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Fırsatlar ekranında gelişmiş filtre",
                "Açık hibe çağrılarını kuruma, sektöre, bölgeye, son başvuru tarihine, destek tutarı ve oranına, geri " +
                "ödeme ve konsorsiyum durumuna göre süzebilirsiniz. Seçtiğiniz filtreler ekranın üstünde görünür, " +
                "tek tıkla kaldırılır. Erasmus+ İşbirliği Ortaklıkları da okul, mesleki, yetişkin ve yükseköğretim " +
                "alanlarıyla katalogda; 2027 çağrısı açıldığında Fırsatlar ekranınızda görünecek."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe işlerinde hatırlatma ve yönetici özeti",
                "Hibe başvurunuzda sizden beklenen bir iş birkaç gün içinde yapılmazsa hatırlatma bildirimi alırsınız. " +
                "Firma yöneticileri her iş günü sabah bekleyen hibe işlerinin kısa bir özetini alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yeni APYA görünümü",
                "Logo, sekme ve ana ekran simgeleri yeni APYA işaretine geçti; arayüz yazı tipi yenilendi. Yükleniyor " +
                "göstergeleri APYA işaretiyle gösterilir; yavaş açılan sayfalarda ekranda \"Yükleniyor…\" yazar. Yapay " +
                "zekâ önerileri APYA işaretiyle ayırt edilir. Uygulama telefonda ve bilgisayarda varsayılan olarak " +
                "açık temayla açılır; koyu temayı seçtiyseniz tercihiniz korunur."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Telefonda görev listesi sadeleşti",
                "Her görev tek bakışta ne olduğunu, kimde olduğunu ve ne zaman bittiğini gösterir; geciken işler \"3 gün " +
                "gecikti\" diye yazar. Soldaki halkaya dokunarak görevi tamamlayabilir, \"Geri al\" ile geri " +
                "dönebilirsiniz. Birden çok görev seçmek için karta basılı tutun. Kart Panosu'nda kartlar ekranı " +
                "dolduruyor, kolonlar kaydırınca yerine oturuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje kartları ve proje sayfası daha derli toplu",
                "Proje kartları daha az yer kaplıyor, proje görseli büyüdü; bütçe ve ilerleme yan yana, gecikmiş " +
                "görevler kartın alt satırında. Telefonda proje sayfasının üstü tek satırda toplandı, göstergeler iki " +
                "sütunda diziliyor ve açılan menüler artık kesilmiyor. Sayfaların üstündeki boşluk küçüldü, içerik " +
                "ekranın üstünden başlıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Oturumunuz 90 gün açık kalır",
                "\"Beni hatırla\" ile giriş yaptığınızda oturumunuz kullandıkça 90 gün açık kalır; ana ekrana " +
                "eklediğiniz APYA uygulaması sık sık yeniden giriş istemez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Alt görevlerde en fazla 10 düzey",
                "Alt görevler ana görevin altında en fazla 10 düzey iç içe açılabilir. Var olan görevleriniz " +
                "etkilenmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görevden fatura ve gider ekleme düzeldi",
                "Görevden açılan fatura ve gider pencerelerinde metin alanlarına yazılamıyordu; kasa yetkisi olmayan " +
                "kullanıcılarda gider penceresi hiç açılmıyordu. İkisi de düzeldi, bütçe kalemi de görevin kaleminden " +
                "kendiliğinden gelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Ekran düzeltmeleri",
                "Görevler ekranında Takvim, Finans, Gösterge Paneli, Kontrol Listesi ve Bağımlılıklar görünümleri " +
                "artık aşağı kaydırılabiliyor. Finans sayfasında hesap bakiyeleri kartın dışına taşmıyor. Telefonda " +
                "sayfa geçişinde üst çubuğun bir an karışık görünmesi ve Hızlı İşlemler haber başlıklarının yarım " +
                "kesilmesi giderildi.")
        ),

        new ReleaseNote(
            version: "2026.10.26",
            date: "26 Ekim 2026",
            title: "Hibe programları ayrıntılı: amaç, öncelikler, belgeler ve kendi para biriminde destek tutarı",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe programlarında amaç, öncelikler ve başvuru şartları",
                "Hibe detayında programın amacı, öncelikleri ve kimlerin başvurabileceği resmî çağrı metninden " +
                "madde madde gösterilir. Destek oranı, proje süresi, uygun harcama kalemleri ve başvuruda istenen " +
                "belgelerin listesi de çoğu programda dolu; başvuruya başlamadan neye ihtiyacınız olduğunu görürsünüz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Yeni açık hibe çağrıları",
                "Kalkınma ajansları, KOSGEB, TÜBİTAK, bakanlıklar, Avrupa Birliği programları ve vakıflardan " +
                "yeni açık çağrılar eklendi. Size uygun olanlar öneri listenizde ve hibe kataloğunda görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yabancı fonlarda destek tutarı kendi para biriminde",
                "Avro, dolar ya da sterlin cinsinden destek veren programların tutarı artık \"tavan yok\" yerine " +
                "kendi para birimiyle gösterilir (ör. 50.000 €). Bu tutarlar Türk lirası bütçenizle kıyaslanmaz; " +
                "uyum puanı ve bütçe hesabı yalnız Türk lirası tavanlı programlarda tavanı dikkate alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yeni açılan çağrılar size bildirim olarak gelir",
                "Size uygun yeni bir hibe çağrısı açıldığında, çağrı nasıl eklenmiş olursa olsun bildirim alırsınız.")
        ),

        new ReleaseNote(
            version: "2026.10.22",
            date: "22 Ekim 2026",
            title: "Görevlerde ve hibe ekranlarında yetkiler her yerde aynı: yalnız yapabileceğiniz işlemler görünüyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev kopyalarken gizli alt görevler korunuyor",
                "Bir görevi alt görevleriyle kopyaladığınızda yalnız sizin görebildiğiniz alt görevler kopyalanır; " +
                "başkasının gizli alt görevi kopyada görünür hâle gelmez. Göremediğiniz gizli bir üst görevin adı " +
                "da alt görevin ekranında artık görünmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Başkasının görevindeki dosya ve belgeler korunuyor",
                "Bir görevin oluşturanı, sorumlusu ya da ekip yöneticisi değilseniz o görevin dosyalarını silemez; " +
                "belgelerini, bağlı formlarını ve sekmelerini değiştiremezsiniz. İlgili düğmeler size görünmez, " +
                "belgeler salt okunur açılır. Kendi yüklediğiniz dosyayı her zaman kaldırabilirsiniz; görevi okumaya, " +
                "yorum yazmaya ve dosya eklemeye devam edersiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev atama izni her yerde aynı",
                "Görev atama izniniz yoksa yeni görev oluştururken, görevi düzenlerken ya da şablondan görev açarken " +
                "sorumlu olarak yalnız kendinizi seçebilirsiniz. Başkasına görev atamak için atama izni gerekir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Panoda ve proje listesinde hata veren düğmeler kalktı",
                "Panodaki kart menüsünde \"Sil\" yalnız görev silme izniniz varsa; proje ekranının görev listesindeki " +
                "satır üstü \"Tamamla\" yalnız o görevi değiştirebiliyorsanız görünür. Tıklayınca \"yetkiniz yok\" " +
                "diyen düğmeler artık çıkmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Önerilen hibeyi kapatmak başvuru yönetme izni istiyor",
                "Önerilen bir hibeyi kapatmak, takibe almak ya da takip notu yazmak firmanızın tamamı için geçerli " +
                "olduğundan artık yalnız başvuru yönetme izni olan kullanıcılara açık. Yalnız görüntüleme izni olan " +
                "kullanıcılar öneriyi görür ama kapatamaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe uygulama ekranında bütçe gerçekleşmesi bütçe izniyle görünüyor",
                "Uygulama ve Tahsilat ekranındaki bütçe gerçekleşmesi (kalem bazlı harcama ve kaleme bağlanmamış " +
                "giderler) artık proje bütçesini görme izniniz varsa gösterilir. İzniniz yoksa bölüm boş kalmaz, " +
                "\"görme izniniz yok\" diye yazar.")
        ),

        new ReleaseNote(
            version: "2026.10.19",
            date: "19 Ekim 2026",
            title: "Bildirimler anında ve her cihazda; görev yorumunda kişiden bahsetme, Ctrl K ile kayıt arama, " +
                   "işlem sürerken ekranda gösterge",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bildirimler anında, her sayfada",
                "Zil sayacı ve bildirim balonu artık hangi sayfada olursanız olun anında güncellenir; yeni " +
                "bildirimi görmek için sayfayı yenilemeniz gerekmez. Balon bildirimin içeriğini gösterir, " +
                "tıklayınca ilgili kayda gider. Bağlantı koparsa sessizce yeniden bağlanılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Telefon ve masaüstü bildirimleri daha güvenilir",
                "Bildirim izni verdiyseniz, uygulama açık ama başka bir pencerenin arkasındayken de masaüstü " +
                "bildirimi alırsınız (eskiden yalnız sekme kapalıyken geliyordu). Önemli bildirimler siz " +
                "kapatana kadar ekranda kalır ve telefonda titreşir; aynı göreve gelen ikinci yorum da sizi " +
                "yeniden uyarır. Bildirime tıklayınca açık olan uygulama penceresi ilgili kayda gider."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Sessiz saatler",
                "Bildirim tercihlerinde sessiz saatleri açarsanız (ör. 22:00–08:00) bu saatlerde normal önemdeki " +
                "telefon ve masaüstü bildirimleri pencere bitince gelir; Yüksek ve Kritik bildirimler her zaman " +
                "anında gelir. Arada uygulamada okuduğunuz bildirim sonradan gelmez. Uygulama içi bildirimler " +
                "etkilenmez. Varsayılan olarak kapalıdır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kilit ekranında ne görüneceğini seçebiliyorsunuz",
                "Telefon ve masaüstü bildirimleri varsayılan olarak yalnız başlığı gösterir (ör. \"Yeni görev " +
                "atandı\"); görev adı, yorum ve tutar uygulamada kalır. İsterseniz bildirim tercihlerinden " +
                "\"Kilit ekranında yalnız başlık\"ı kapatarak başlığın altında kısa bir özet görebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bildirim tercihleri telefonda tam görünüyor",
                "Telefonda bildirim tercihleri penceresindeki kanal tablosu ekrana sığıyor; sağdaki sütunlar artık " +
                "dışarıda kalmıyor. Penceredeki açıklamalar koyu temada daha okunur."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevinizdeki değişikliklerden haberiniz oluyor",
                "Yorumunuza yanıt verildiğinde, görev sizden alındığında, görevinizin son tarihi değiştiğinde ya " +
                "da önceliği Kritik yapıldığında bildirim alırsınız. Panoda kart taşınarak ya da formdan " +
                "yapılan durum değişiklikleri de bildirilir. Proje ekibinden çıkarıldığınızda ya da rolünüz " +
                "değiştiğinde de haberiniz olur."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görev yorumunda kişiden bahsedebiliyorsunuz",
                "Yorum kutusundaki \"@\" düğmesi kişi listesini açar; seçtiğiniz kişi yoruma \"@Ad Soyad\" " +
                "olarak girer ve yorumu gönderdiğinizde \"Sizden bahsedildi\" bildirimi alır. Yazarken " +
                "metinden sildiğiniz bahsetme bildirim üretmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Yoruma dosya ekleyebiliyorsunuz",
                "Yorum kutusundaki ataç düğmesiyle seçtiğiniz dosya görevin Dosyalar sekmesine yüklenir ve yoruma " +
                "\"📎 dosya adı\" satırı olarak eklenir; yorumu okuyan kişi bu satıra tıklayarak dosyayı açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yanıtlarda da kişiden bahsedebiliyorsunuz",
                "Bir yoruma yanıt yazarken \"@Ad Soyad\" yazdığınız kişi de \"Sizden bahsedildi\" bildirimi alır " +
                "(yalnız görevi görebilen kişiler)."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevde kim neyi değiştirdi görünüyor",
                "Görevin Geçmiş sekmesi artık değişiklikleri tek tek listeler: kim, ne zaman, hangi alanı neyden " +
                "neye değiştirdi (ör. \"Durum: Yapılacak → Sürüyor\", sorumlu, son tarih, öncelik). Kaydettiğiniz " +
                "değişiklik sayfayı yenilemeden listeye düşer. Geçmiş sekmesini görev ekranındaki \"Özellik ekle\" " +
                "menüsünden açabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev menüsünden \"Arşivle\" kaldırıldı",
                "\"Arşivle\" görevi Tamamlandı yapıyor ve proje ilerlemesini olduğundan yüksek gösteriyordu. " +
                "Görevi tamamlamak için durum seçicisini, vazgeçilen görev için menüdeki \"Görevi iptal et\"i " +
                "kullanın."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Takip ettiğiniz görevlerden haber alıyorsunuz",
                "Görev menüsündeki \"Takip et\" artık işe yarıyor: takip ettiğiniz görevin yorumları, durum " +
                "değişiklikleri ve son tarih uyarıları size de bildirim olarak gelir. Görev başkasına " +
                "devredildiğinde önceki sorumlu görevi takip etmeye devam eder; istemezse takibi bırakır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Ctrl K ile görev, proje, başvuru ve fatura bulabiliyorsunuz",
                "Ctrl K ile açılan arama artık yalnız menü sayfalarını değil kayıtları da bulur: görevi adıyla, " +
                "projeyi adı ya da koduyla, hibe başvurusunu program adıyla, faturayı numarasıyla. Yalnız " +
                "görmeye yetkili olduğunuz kayıtlar listelenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe başvurusunda mesaj, sıra devri ve evrak anında bildiriliyor",
                "Başvuru sihirbazında danışmanınıza yazdığınız mesaj ya da başvurunun sırasını ona " +
                "devretmeniz artık karşı tarafa anında bildirim ve e-posta olarak gider; danışmanınızın " +
                "mesajları ve size devrettiği başvurular da size aynı şekilde ulaşır. Danışmanınız bir evrakı " +
                "onayladığında ya da size bir evrak yüklediğinde de bildirim alırsınız. Son mesaj karşı " +
                "taraftan geldiyse \"Bugün\" ekranınızda \"yanıt bekleyen mesaj\" olarak görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Başvuruyu göndermeden önce özet görüyorsunuz",
                "\"Gönder\" düğmesi önce bir özet penceresi açar: başvurunun tamamlanma oranı, tüm adımlarda " +
                "boş kalan alanlar ve eksik zorunlu belgeler listelenir. Eksik olsa da göndermeye karar " +
                "verebilirsiniz; gönderim geri alınamaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Yapay zekâ görev taslakları hazır olunca haber veriyor",
                "Bir belgeden yapay zekâyla görev çıkardığınızda iş bitince \"Görev taslakları hazır\" " +
                "bildirimi alırsınız; bildirime tıklayınca taslakları inceleme penceresi açılır. Sayfadan " +
                "ayrılsanız ya da iş uzun sürse de taslaklar kaybolmaz. Belgeden görev çıkarılamazsa bu da " +
                "bildirilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Geciken görevler proje sorumlusuna da bildiriliyor",
                "Bir görev son tarihini 3 gün geçip hâlâ açıksa projenin sorumlusu (rolü \"Sorumlu\" olan ekip " +
                "üyeleri) bir kez \"Projenizde geciken görev\" bildirimi alır. Görevin sorumlusu ve izleyenleri " +
                "gecikmeyi zaten ilk gün öğreniyordu; artık projeyi yöneten kişi de panoya bakmadan haberdar " +
                "olur. Gizli görevler bildirilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Vadesi geçen faturalar bildiriliyor",
                "Bir faturanın vadesi geçtiği hâlde fatura kapanmadıysa faturayı kesen kişi ve projenin " +
                "sorumluları bir kez bildirim alır: satış faturası için \"Tahsilatı geciken fatura\", alış " +
                "faturası için \"Ödemesi geciken fatura\". Bildirime tıklayınca fatura listede seçili açılır. " +
                "Yalnız faturaları görmeye yetkili kişilere gider."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Dövizli projelerde TCMB kurları her iş günü kendiliğinden ekleniyor",
                "Projenizin ya da donörünüzün para birimi TL dışındaysa Merkez Bankası döviz alış kurları (USD, " +
                "EUR, GBP ve projelerinizdeki döviz) her iş günü kendiliğinden kaydedilir; bütçe ve donör " +
                "hesapları için kuru elle girmeniz gerekmez. Elle girdiğiniz bir kur değiştirilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "İşlem sürerken ekranda gösterge var",
                "Bir sayfadan diğerine geçerken ya da bir düğmeye bastığınızda işlem sürüyorsa sayfanın " +
                "tepesinde ince bir çubuk, bastığınız düğmede dönen bir simge görünür. İşlem sürerken aynı " +
                "düğmeye yeniden basmak işi ikinci kez yapmaz (iki kayıt, iki e-posta oluşmaz)."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevler listesinde toplu iptal, erteleme, öncelik ve atama",
                "Görevler listesinde birden çok görev seçtiğinizde çıkan çubuk artık proje sayfasındaki ve panodaki gibi iptal " +
                "(isteğe bağlı nedenle), son tarihi 1 gün / 3 gün / 1 hafta erteleme, öncelik değiştirme ve " +
                "kişiye atama sunar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Projeye eklendiğinizde haberiniz oluyor",
                "Bir projenin ekibine eklendiğinizde \"Projeye eklendiniz\" bildirimi alırsınız; bildirim " +
                "projenin sayfasını açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev sayfası dizüstü ekranlarda daha geniş",
                "Görev sayfasında açıklama ve yorumlar, dizüstü ekranlarda yan paneldeki Detaylar yüzünden " +
                "çok dar bir sütuna sıkışıyordu. Artık yer yetmediğinde Detaylar alta geçer, açıklama ve " +
                "yorumlar sayfanın tam genişliğini kullanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe duyuruları ilgili çalışanlara gidiyor",
                "Hibe başvurunuzla ilgili duyurular (aşama, karar, mesaj, evrak) artık şirketinizde hibe " +
                "ekranlarını görebilen çalışanlara gider; hibe ekranına erişimi olmayan çalışanların zili " +
                "bu bildirimlerle dolmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "TCMB kurları alış kuruyla ve bültenin tarihiyle kaydediliyor",
                "Kurlar sayfasındaki \"TCMB'den Güncelle\" artık Merkez Bankası'nın döviz alış kurunu kaydeder " +
                "ve kaydı bültenin kendi tarihiyle yazar (hafta sonu ya da pazartesi sabahı çalıştırıldığında " +
                "Cuma kuru doğru tarihle gelir). Geçmiş bir gün seçerek o günün kurunu da getirebilirsiniz; " +
                "hafta sonu ve resmî tatiller için kur yayımlanmadığı bildirilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe bildirimleri e-postayla da geliyor",
                "Hibe başvurunuzla ilgili mesaj, sıra devri, kurum kararı ve son tarih hatırlatmaları artık " +
                "uygulama içi bildirimin yanında e-postayla da gelir. İstemezseniz Bildirim Tercihleri'nden " +
                "Hibe satırındaki e-postayı kapatabilirsiniz; diğer konuların e-postası eskisi gibi kapalı gelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Başvurularım'da yanıt bekleyen mesaj görünüyor",
                "Danışmanınızın son mesajı yanıt bekliyorsa Başvurularım listesinde ilgili başvurunun yanında " +
                "uyarı görünür; tıklayınca mesajlar açılır. Yanıt verdiğinizde uyarı kalkar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Ctrl K son açtığınız kayıtları gösteriyor",
                "Arama kutusu boşken Ctrl K penceresinin en üstünde aramadan açtığınız son beş kayıt " +
                "(görev, proje, hibe başvurusu, fatura) listelenir; aynı kayda yeniden aramadan dönebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev detayından iptal ederken neden sorulur; Genel Bakış'tan tüm gecikmişlere gidilir",
                "Görev sayfasındaki \"Görevi iptal et\" artık listedeki ve panodaki gibi isteğe bağlı bir iptal " +
                "nedeni sorar ve neden görevin geçmişine yazılır. Genel Bakış'taki teslim kartı en yeni " +
                "gecikmişleri gösterir; daha fazlası varsa \"Tüm gecikmişler\" bağlantısı Görevler listesini " +
                "gecikmiş süzgeciyle açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevi kimin izlediği görünüyor",
                "Görev sayfasının Detaylar kartında \"İzleyenler\" satırı var: görevin yorum, durum ve son tarih " +
                "bildirimlerini sorumlu ve açan dışında kimlerin aldığını buradan görürsünüz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevler listesi son tarihe göre açılıyor",
                "Görevler listesi artık başlık sırası yerine son tarihe göre açılır: yaklaşan işler üstte, son " +
                "tarihi olmayan görevler en altta. Başka bir sütuna tıklayarak sırayı değiştirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "iPhone ve iPad'de bildirim için yönlendirme",
                "iPhone ve iPad'de bildirimler yalnız ana ekrana eklenen uygulamada çalışır. Bildirim " +
                "Tercihleri sayfası Safari'de açıldığında artık \"desteklenmiyor\" yerine Paylaş → Ana Ekrana " +
                "Ekle adımını anlatır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev paylaşım bağlantısı e-postasız da oluşturuluyor",
                "Görevi ekip dışıyla paylaşırken e-posta alanı \"isteğe bağlı\" yazıyordu ama boş " +
                "bırakıldığında bağlantı oluşturulamıyordu. Artık yalnız alıcının adıyla bağlantı " +
                "oluşturabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Genel Bakış'ta bu ayın teslimleri görünüyor",
                "\"Bu ay teslim edilecekler\" kartını çok sayıda eski gecikmiş iş dolduruyor, bu ayın işleri " +
                "görünmüyordu. Artık gecikmiş işler kartın başında ayrı bir \"Gecikmiş\" başlığında, en yeni " +
                "gecikmeler önce görünür; bu ayın teslimleri ise her zaman listelenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Projeler sayfasındaki sayılar seçtiğiniz kapsamı izliyor",
                "\"Yalnız bana atananlar\" seçiliyken üstteki kutucuklar (aktif proje, bütçe, riskli proje, " +
                "geciken ve yaklaşan görev, ortalama ilerleme) hâlâ tüm projelerin toplamını gösteriyordu. " +
                "Artık listede gördüğünüz projelerden hesaplanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kişiler her yerde ad soyadıyla görünüyor",
                "Görevlerin zaman kayıtlarında, dosyaları yükleyende, görev belgelerinde, Dokümanlar'da " +
                "(yükleyen, işlem geçmişi, teslim paketi) ve bildirim metinlerinde kişiler kullanıcı adıyla " +
                "görünüyordu. Artık her yerde ad soyadıyla görünür. Görevi başka projeye taşırken aynı adlı " +
                "projeler kodlarıyla ayrılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev bağımlılığında döngü kurulamıyor",
                "Bir görev kendisinin ya da kendisinden sonra gelen bir görevin öncülü yapılamaz; böyle bir bağ " +
                "kaydedilmek istendiğinde anlaşılır bir uyarı çıkar. Döngü, Zaman Çizelgesi ve kritik yol " +
                "hesabını bozuyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yalnız etiket değiştiğinde de \"Son kayıt\" saati güncelleniyor",
                "Görev sayfasında yalnız etiket değiştirip kaydettiğinizde alttaki \"Son kayıt\" saati eski " +
                "kalıyordu; kaydın gerçekleştiği anlaşılmıyordu. Artık her kayıtta güncellenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "İlerleme yüzdeleri her yerde aynı şekilde yuvarlanıyor",
                "Görev ilerlemesi ile gösterge ilerlemesi farklı yuvarlanıyordu: 2/3 göstergede %66, 200 görevden " +
                "199'u bitince proje %100 görünüyordu. Artık ikisi de en yakın tama yuvarlanır (2/3 → %67); iş " +
                "bitmeden %100, iş başlamışken %0 gösterilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev ekranları ekip üyelerinin iletişim bilgilerini indirmiyor",
                "Görev sayfalarındaki kişi seçicileri için ekipteki herkesin e-posta ve telefon bilgisi de " +
                "tarayıcıya gönderiliyordu. Artık yalnız ad ve soyad gönderilir.")
        ),

        new ReleaseNote(
            version: "2026.10.14",
            date: "14 Ekim 2026",
            title: "Projelerinize ölçülebilir göstergeler, hibe başvurusuna hedefler, hazır roller ve yeni " +
                   "Makro Ekran; Finans Merkezi tek girişte toplandı",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projelerinize ölçülebilir göstergeler ekleyebiliyorsunuz",
                "Proje sayfasında yeni bir \"Göstergeler\" sekmesi var. Her gösterge için bir ad, birim, " +
                "başlangıç değeri, hedef ve isterseniz hedef tarihi girersiniz (örneğin \"Yeni istihdam · " +
                "kişi · 0 → 10 · 31 Aralık\"). Ölçüm girdikçe gösterge ilerleme yüzdesini ve durumunu " +
                "(Yolunda, Geride, Tamamlandı) gösterir; ölçüme kanıt belgesi bağlayabilirsiniz. " +
                "Teslim raporunda da yeni bir \"Göstergeler\" bölümü var. Hedef tarihi geçtiği hâlde " +
                "hedefine ulaşmamış göstergeler proje liderlerine bildirim olarak gelir. " +
                "Yetkiler: \"Göstergeleri Görme\" ve \"Göstergeleri Yönetme\". Projeyi görebilen roller " +
                "görme, projeyi düzenleyebilen roller yönetme yetkisini kendiliğinden aldı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe başvurusuna ölçülebilir hedefler yazılabiliyor",
                "Başvuru sihirbazının ikinci adımında artık hedefler tablosu var: projenin varmayı " +
                "hedeflediği sonuçları (ad, birim, başlangıç, hedef, hedef tarihi) başvuru aşamasında " +
                "yazabilirsiniz. Hedefler isteğe bağlıdır, başvurunun tamamlanma oranını etkilemez. " +
                "Başvuru onaylanıp projeye dönüştürülürken hedefler projenin göstergelerine aktarılır; " +
                "aynı bilgiyi yeniden girmeniz gerekmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevleri iş adımına bağlayabiliyorsunuz",
                "Görev düzenleme penceresinde yeni bir \"İş adımı\" seçimi var. Bir iş adımına görev bağladığınızda " +
                "adımın ilerlemesi artık bağlı görevlerden hesaplanır: tamamlanan görev arttıkça adımın " +
                "yüzdesi kendiliğinden yükselir. Adıma hiç görev bağlı değilse eskisi gibi elle girdiğiniz " +
                "yüzde geçerlidir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hazır roller: Proje Sorumlusu, Muhasebe, Gözlemci",
                "Firmanız artık yalnız \"Yönetici\" rolüyle başlamıyor; üç hazır rol geliyor. " +
                "Proje Sorumlusu proje, görev, belge, form ve takvimi yönetir, finansı yalnız görür. " +
                "Muhasebe gider, gelir, fatura, cari, kasa ve kurları yönetir, projeleri görür ve bütçe " +
                "kalemlerini düzenleyebilir. Gözlemci her şeyi görür ama hiçbir şeyi değiştiremez. " +
                "Roller, rol yönetimi ekranında durur; izinlerini dilediğiniz gibi değiştirebilir, " +
                "kullanmadığınız rolü silebilirsiniz. Aynı adda bir rolünüz zaten varsa ona dokunulmadı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Makro Ekran: sık yaptığınız işler tek yerde",
                "Sol menüde yeni bir \"Makro Ekran\" var. Sık yaptığınız işleri (yeni görev, gider, " +
                "proje gibi) ve sık açtığınız sayfaları tek tıkla başlatır; yalnız yetkiniz olan işler " +
                "görünür. İşler son 30 günde ne kadar kullandığınıza göre sıralanır; ekranı ilk " +
                "açtığınızda bir başlangıç seti görürsünüz. \"Düzenle\" ile istediğiniz işi sabitleyip " +
                "başa alabilirsiniz. Bir işle ilgili okumadığınız bildirim varsa kartın köşesinde " +
                "sayısı görünür; bildirimi okuyunca kaybolur. Yanında okunmamış bildirimleriniz, size " +
                "ait kayıtlar (projeleriniz, ilgilendiğiniz çağrılar, hibe başvurularınız) ve bekleyen " +
                "işleriniz (geciken görevler, yaklaşan son tarihler, onay bekleyen faturalar) toplanır. " +
                "Üstteki haber şeridinde açık hibe çağrıları, yenilikler ve başvuru sonuçlarınız görünür; " +
                "hepsi \"Tüm haberler\" sayfasında. Telefonda işler kaydırılabilir sayfalarda durur, bir " +
                "işi sabitlemek için üzerine uzun basarsınız; bildirimler, kayıtlar ve bekleyen işler " +
                "sekmelere ayrılır. \"+ Yeni\" menüsü ve komut paleti (Ctrl K) de aynı iş listesinden beslenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Danışman önerisini \"İlgilenmiyorum\" ile kapatabiliyorsunuz",
                "\"Bugün\" sayfasındaki fırsat kartında, danışmanınızın önerdiği bir hibe çağrısı sizin için " +
                "uygun değilse artık \"İlgilenmiyorum\" düğmesiyle kapatabilirsiniz. Kapatılan öneri " +
                "kartınızdan ve \"danışman önerdi\" rozetinden düşer; sıradaki öneri varsa kart onunla " +
                "dolar. Çağrı katalogda görünmeye devam eder. Kapatma geri alınamaz; danışmanınız aynı " +
                "çağrıyı yeniden önerebilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gelir kaydına belge bağlayabiliyorsunuz",
                "Finans Merkezi'nin Gelir-Gider tablosunda gelir satırlarında artık \"Belge bağla\" düğmesi " +
                "var: tahsilatın dekontunu ya da faturasını Dokümanlar'dan seçip gelire bağlarsınız. " +
                "Belge bağlamak zorunlu değildir; belgesi bağlanmamış tahsilat sayısı tablonun üstünde " +
                "hatırlatma olarak yazar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Faturaya bütçe kalemi; alış faturası ile gider arasında çift kayıt uyarısı",
                "Fatura oluştururken artık isteğe bağlı olarak projenin bütçe kalemini seçebilirsiniz. " +
                "Aynı alım bazen hem alış faturası hem gider olarak iki kez giriliyordu. Artık alış " +
                "faturası kaydettiğinizde program aynı proje, para birimi ve tutarda, yakın tarihli bir " +
                "gider arar; bulamazsa \"gider de girmek ister misiniz?\" diye sorar ve gider penceresini " +
                "faturanın bilgileriyle dolu açar. Gider girerken de karşılık gelen alış faturası varsa " +
                "uyarır. Uyarı yalnız bilgi verir, kaydı engellemez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Fon dilimini \"itiraz sürecinde\" olarak işaretleyebiliyorsunuz",
                "Finans Merkezi > Dilimler & kesintiler sekmesinde her dilim satırında yeni bir itiraz " +
                "düğmesi var. Bekleyen ya da kısmen tahsil edilmiş bir dilimi \"itiraz sürecinde\" olarak " +
                "işaretleyebilir, itiraz sonuçlanınca işareti kaldırabilirsiniz. Bu durum daha önce " +
                "yalnız rozet olarak görünüyor, ekrandan ayarlanamıyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Yeni yetki: \"Bütçe Düzenleme\"",
                "Bütçe kalemi, fon dilimi, tahsilat, kesinti ve revizyon girmek için şimdiye kadar " +
                "\"Proje Düzenleme\" yetkisi gerekiyordu; finans ekibine projeyi düzenleme hakkı vermeden " +
                "bütçe kurdurmak mümkün değildi. Artık ayrı bir \"Bütçe Düzenleme\" yetkisi var. " +
                "Kimsenin yetkisi daralmadı: proje düzenleme yetkisi olan herkes bütçe girmeye devam eder. " +
                "Bütçeyi görebilmek için \"Bütçe Görüntüleme\" yetkisi de gerekir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gelir-Gider tablosunda dönem seçimi",
                "Finans Merkezi'nin Gelir-Gider sekmesinde artık dönem seçebiliyorsunuz: bu ay, geçen ay, " +
                "bu çeyrek, bu yıl, proje dönemi ya da özel bir tarih aralığı. Tablo ve dip toplam seçilen " +
                "döneme göre hesaplanıyor; dönem seçilmediğinde dip satır \"Toplam\" diyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Danışmanınızın notu ve \"İlgilenmiyorum\" çağrı sayfasında",
                "Danışmanınız bir çağrıyı size önerirken not yazdıysa, not artık Fırsatlar kartında ve " +
                "çağrının sayfasında görünüyor. Çağrı sayfasından \"İlgilenmiyorum\" diyerek öneriyi " +
                "kapatabilirsiniz. Danışmanınız önerinin görüldüğünü, kapatıldığını ya da ilgi " +
                "bildirdiğinizi kendi ekranında görüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gelir-Gider tablosu Excel'e aktarılabiliyor",
                "Finans Merkezi'nin Gelir-Gider sekmesinde yeni bir \"Excel\" düğmesi var. Dosya, ekranda " +
                "seçtiğiniz tür, kalem, kasa ve dönemle aynı kayıtları; tarih, kategori, bütçe kalemi, kasa, " +
                "tutar ve ₺ karşılığıyla birlikte içeriyor. Dosyanın sonunda toplam gelir, gider ve net yer " +
                "alıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Proje listesinde toplu atama, öncelik, erteleme ve iş adımı",
                "Proje sayfasının liste görünümünde birden fazla görev seçtiğinizde artık panodaki gibi " +
                "toplu işlem yapabiliyorsunuz: görevleri bir kişiye atayın, önceliğini değiştirin, son " +
                "tarihini 1 gün, 3 gün ya da 1 hafta öteleyin, bir iş adımına bağlayın ya da nedenini " +
                "yazarak iptal edin. Daha önce listede yalnız durum değiştirme ve silme vardı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Finans Merkezi tek giriş oldu; kayıtlara doğrudan gidiliyor",
                "Kasa & Banka, Kurlar ve Proje Bütçesi sol menüden kalktı; içerikleri zaten Finans " +
                "Merkezi'nin sekmelerinde. Finans Merkezi'nin Genel sekmesindeki \"Son İşlemler\" " +
                "satırları artık kaydın kendisine götürür: gelir ya da gider satırı Gelir-Gider tablosunda " +
                "o satırı vurgulu açar, fatura satırı o faturayı seçili açar. Gider satırından eşleştirilmiş " +
                "belgesine tek tıkla gidilir. Hibe ve etkinlik projelerinde de artık Faturalar sekmesi var."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibeden doğan projede bütçe kaleminin gerekçesi korunuyor",
                "Hibe başvurusunda her bütçe satırı için yazdığınız gerekçe, başvuru projeye dönüştürülürken " +
                "kayboluyordu. Artık projenin bütçe kalemine aktarılıyor ve Finans Merkezi'nin Kalemler " +
                "tablosunda kalem adının altında görünüyor. Daha önce dönüştürülmüş projelerde bu alan boş kalır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje sayfasında açık risk sayısı",
                "Projede kapanmamış risk varsa proje sayfasının üst şeridinde \"N açık risk\" rozeti " +
                "görünür; rozete basınca zaman çizelgesindeki risk kütüğü kartı açılır. Riskler daha önce " +
                "yalnız zaman çizelgesi sayfasının en altındaydı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe çağrısı sayfası görselli bir afişle açılıyor",
                "Hibe çağrısının ayrıntı sayfasının üstünde artık programın afiş görseli, kurum adı, " +
                "özet ve \"İlgileniyorum\" düğmesi bir arada duruyor. Uzun özet dört satırda kesilir, " +
                "\"Devamını göster\" ile açılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "İlgi formundaki cevaplar başvuru özetine aktarılıyor",
                "Bir hibe çağrısına ilgi bildirirken yazdığınız proje fikri, çözülen sorun, hedef kitle ve " +
                "planlanan faaliyetler, başvurunuz açıldığında proje özetine ön yazı olarak gelir. " +
                "Özeti sihirbazda dilediğiniz gibi düzenleyebilirsiniz; aynı metni yeniden yazmanız gerekmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yalnız görme yetkisi olan kullanıcılar hibe ekranlarında değiştirme düğmesi görmüyor",
                "Hibe başvurusunu yönetme yetkisi olmayan kullanıcılar (örneğin Gözlemci rolü) başvuru " +
                "sihirbazında, belgelerde, itirazda, çağrı ayrıntısında, hibe yolculuğunda ve firma " +
                "profilinde artık kaydet, ekle, gönder gibi düğmeleri görmüyor; ekranları okuyabiliyorlar. " +
                "Daha önce düğmeler görünüyor, basınca \"yetkiniz yok\" hatası çıkıyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Dil seçiminde yalnız Türkçe ve İngilizce",
                "Giriş ekranındaki dil listesinde çevirisi bulunmayan 16 dil vardı; birini seçince " +
                "ekranların neredeyse tamamı Türkçe kalıyordu. Artık yalnız çevirisi olan Türkçe ve " +
                "İngilizce sunuluyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Fırsatlar ekranında başvurularınız bir tıkla açılıyor",
                "Fırsatlar ekranının altındaki \"Başvurularım\" kartlarında başvurunun adına basınca " +
                "başvuru açılıyor; \"Tümünü gör\" bağlantısı Başvurularım ekranına götürüyor. Sekme başlığı " +
                "da menüdeki gibi \"Fırsatlar\". Başvuru sihirbazındaki \"Firma profilini düzenle\" " +
                "bağlantısı profil formunu açık getiriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yeni kullanıcı ilk girişte iki tanıtım penceresiyle karşılaşmıyor",
                "Tanıtım turunu ilk kez bitiren kullanıcıya hemen ardından o sürümün \"Yenilikler\" " +
                "penceresi açılıyordu. Artık turu bitiren yeni kullanıcı için o anki notlar okunmuş " +
                "sayılıyor; sonraki sürümlerin notları her zamanki gibi açılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Faturalardaki \"Gecikmiş\" süzgeci çalışıyor",
                "Faturalar ekranındaki \"Gecikmiş\" süzgeci hiçbir faturayı göstermiyordu. Artık vadesi " +
                "geçmiş, ödenmemiş ve iptal edilmemiş faturaları listeliyor; bu faturalarda \"Gecikmiş\" " +
                "rozeti görünüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Proje listesindeki bütçe rakamı proje sayfasıyla aynı",
                "Proje listesi \"harcanan bütçe\" olarak çalışma saatlerinin maliyetini gösteriyordu; " +
                "proje sayfası ise girilen giderlerin toplamını. Aynı proje listede ₺0, proje sayfasında " +
                "bir milyonun üzerinde görünebiliyordu. Artık ikisi de giderlerin toplamını ve bütçe " +
                "kalemlerinin toplamını gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kuru girilmemiş dövizli kayıt \"0,00 ₺\" yerine \"kur yok\" görünüyor",
                "Kayıt anında kuru bulunamayan dövizli gelir ya da gider, Finans Merkezi'nin Gelir-Gider " +
                "tablosunda \"0,00 ₺\" olarak görünüyor ve gerçekten sıfır tutarlı bir kayıtla " +
                "karışıyordu. Artık \"kur yok\" yazıyor ve toplamın altında kaç kaydın ₺ toplamına " +
                "girmediği belirtiliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Son başvuru tarihi geçmiş çağrılar artık önerilmiyor",
                "Son başvuru tarihi geçtiği hâlde durumu güncellenmemiş hibe çağrıları katalogda, " +
                "\"bir daha denemek için\" önerisinde ve form çağrı listesinde çıkabiliyor; bu çağrılara " +
                "ilgi bildirilebiliyordu. Artık tarihi geçmiş çağrı listelenmiyor ve ilgi kabul etmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bildirim zili ve günlük özet e-postası",
                "Zil rozeti büyük sayılarda kesiliyordu; artık sayıyı tam gösteriyor ve zilin köşesine " +
                "oturuyor. Günlük bildirim özeti e-postası geçici bir e-posta sunucusu hatasında o gün hiç " +
                "gitmiyordu; artık sıraya alınıp yeniden deneniyor ve sistem yeniden başlatıldığında " +
                "özetin saati kaymıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "İçinde dosya olan klasör yanlışlıkla silinmiyor",
                "Dokümanlar'da içi dolu bir klasör silinebiliyor ve içindeki belgelere ulaşılamıyordu; " +
                "bir klasör kendi alt klasörünün içine de taşınabiliyordu. Artık içi dolu klasör " +
                "silinmeden önce boşaltılması istenir, klasör kendi içine taşınamaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Masraf Yakala uydurma tutar ve tedarikçi önermiyor",
                "Masraf Yakala fişi okuyormuş gibi tutarı, tarihi ve tedarikçiyi kendisi dolduruyordu; bu " +
                "değerler fotoğraftan değil, hazır bir örnek listeden geliyordu. Artık form boş açılır ve " +
                "fotoğraf formun üstünde durur; tutarı, tarihi ve tedarikçiyi fotoğrafa bakarak siz " +
                "girersiniz. Hiçbir yere kaydedilmeyen KDV alanı da formdan kalktı. Fotoğraf kayda " +
                "eklenmez; belgeyi Dokümanlar'dan gidere bağlayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Henüz çalışmayan düğmeler kaldırıldı",
                "Fatura ayrıntısındaki \"Gönder\" düğmesi ile görev menüsündeki \"Şablon olarak kaydet\" ve " +
                "\"Alt göreve dönüştür\" maddeleri basınca yalnız \"yakında\" uyarısı veriyordu; " +
                "kaldırıldılar. Faturayı yazdırma yerinde. Görev yorumundaki \"Dosya ekle\", \"Görsel ekle\" " +
                "ve \"Bahset\" düğmeleri ile açıklama alanındaki \"Görsel ekle\" ve \"Kişi bahset\" yalnız metne " +
                "yer tutucu yazıyordu, yorum beğenileri de kaydedilmiyordu; bunlar da kaldırıldı. Dosya ve " +
                "görselleri görevin Dosyalar sekmesinden ekleyebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Takvimdeki hibe tarihleri doğru ekrana götürüyor",
                "Takvimdeki hibe maddelerine basınca \"yetkiniz yok\" hatası çıkıyordu. Artık kilometre taşı " +
                "ve son başvuru maddeleri başvurunuzu, rapor teslimi ve dilim vadesi maddeleri Uygulama & " +
                "Tahsilat ekranını açıyor. Rapor teslim tarihleri ve dilim vadeleri takvime eklendi; " +
                "\"Ara rapor\" etiketi \"Kilometre taşı\" oldu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Projenin eski faturaları da listede görünüyor",
                "Finans Merkezi'nin Faturalar sekmesi ve Genel sekmesindeki \"Son İşlemler\", projenin " +
                "faturalarını yalnız en son kesilen faturalar arasından buluyordu; faturası çok olan " +
                "hesaplarda projenin eski faturaları görünmüyordu. Artık projenin bütün faturaları geliyor. " +
                "Faturalar ekranı da uzun listede \"Daha fazla yükle\" ile devam ediyor ve her satırda " +
                "faturanın alış mı satış mı olduğu yazıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevler arasında bağımlılık kurabiliyorsunuz",
                "Görev detayının Bağımlılıklar sekmesinde artık \"Öncül ekle\" var: aynı projedeki bir görevi, " +
                "bu görev başlamadan bitmesi gereken iş olarak seçersiniz. Sekme, bu göreve bağlı ardıl " +
                "görevleri de listeler. Zaman Çizelgesi'ndeki bağ okları ve kritik yol bu bağlardan çizilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevi görev detayından iptal edebiliyorsunuz",
                "Görev detayının ⋯ menüsünde \"Görevi iptal et\" var; eskiden iptal yalnız listeden ve " +
                "panodan yapılabiliyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje sayfasındaki sayılar anında güncelleniyor",
                "Proje sayfasının üstündeki İlerleme, Gecikmiş ve 7 Gün İçinde değerleri bir görevi " +
                "eklediğinizde, tamamladığınızda ya da iptal ettiğinizde sayfayı yenilemeden güncellenir. " +
                "Finans sekmesindeki \"Görev ilerlemesi\" her projede %0 görünüyordu; artık gerçek değeri " +
                "gösterir. Projeler listesindeki sayaçlar da kartlardaki sayılarla aynıdır: \"Yaklaşan görev\" " +
                "yerine proje sayfasıyla aynı \"7 gün içinde\" sayacı ve süzgeci geldi. Yeni proje " +
                "oluştururken \"Oluştur ve görev ekle\" doğrudan Yeni Görev penceresini açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bugün biten görev \"gecikmiş\" sayılmıyor",
                "Son tarihi bugün olan görev, gün daha bitmeden proje kartında, raporda ve görev satırındaki " +
                "kırmızı tarihte \"gecikmiş\" görünüyordu; proje sayfası ise saymıyordu. Artık her ekranda " +
                "görev ancak son günü geçince gecikmiş sayılır. İptal ettiğiniz görevler de projenin risk " +
                "değerlendirmesini artık artırmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Silinen görevin alt görevleri de siliniyor",
                "Görev silinirken \"tüm alt görevleri de silinecek\" deniyordu ama alt görevler kalıyordu; " +
                "listede görünmüyor, proje ilerlemesini ise düşürüyordu. Artık alt görevler de silinir; " +
                "önceden böyle kalmış alt görevler bu güncellemeyle temizlenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev sayfası düzeltmeleri",
                "Görev sayfasında Kaydet çubuğu artık ekranın altında hep görünür; değiştirdiğiniz durumun ya da " +
                "önceliğin kaydedilmeyi beklediğini gözden kaçırmazsınız. \"Çoğalt\" kopyanın kendi sayfasını " +
                "açar, sekme başlığı görevin güncel adını gösterir ve sayfa telefonda yana taşmaz. Atanan " +
                "seçicilerinde ve yorumlarda kişiler ad soyadıyla görünür; Zaman Çizelgesi'nde iptal edilen " +
                "görevler tamamlananlardan ayrı renkte çizilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Gizli görevler her ekranda gizli kalıyor",
                "Gizli olarak işaretlenen görevler görev listesinde gizleniyordu ama proje sayfası, Genel " +
                "Bakış, proje bütçesi, belge kapsamı, takvim, pano sütunları, görev şablonları, yapay zekâ " +
                "asistanı ve dış paylaşım bağlantıları gibi yollardan görülebiliyordu. Artık gizli görev ve " +
                "ekleri yalnız görmeye yetkili kişilere görünür; göremediğiniz bir görevin altına alt görev " +
                "de açılamaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Yetkiler her işlemde sunucuda da denetleniyor",
                "Bazı işlemler yalnız ekranda gizleniyor, doğrudan istekle yapılabiliyordu. Artık sunucu da " +
                "denetliyor: bütçe rakamları ve gider satırları bütçe görme yetkisi olmadan okunamıyor; " +
                "proje, cari ve görev adları görme yetkisi olmayana verilmiyor; belge ve formda değişiklik, " +
                "görev oluşturma ve ek silme ilgili yetkiyi istiyor; hibe başvurusunda değişiklik \"Hibe " +
                "Başvurusu Yönetme\" yetkisini istiyor. Rollerinizi bu yetkilere göre kurduysanız sizin için " +
                "bir şey değişmez; bir kullanıcı daha önce yapabildiği bir işi artık yapamıyorsa rolüne " +
                "ilgili yetkiyi ekleyin.")
        ),

        new ReleaseNote(
            version: "2026.10.06",
            date: "6 Ekim 2026",
            title: "Projenizin bitişi yaklaşınca artık haber alıyorsunuz; harcamadan belgesine tek " +
                   "tıkla gidiliyor; yeni proje formunda bütçe alanı yalnız bütçe yetkisi olanlara görünüyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Yeni proje açarken bütçeyi yalnız bütçe yetkisi olan kullanıcı girebiliyor",
                "Proje düzenleme ekranında bütçe alanı zaten yalnız bütçe yetkisi olan kullanıcıya " +
                "gösteriliyordu. Yeni proje formunda ise herkese açıktı: bütçe yetkisi olmayan bir " +
                "kullanıcı projeyi açarken bütçe yazabiliyor, sonra yazdığı rakamı ne görebiliyor " +
                "ne değiştirebiliyordu. " +
                "Artık iki ekran aynı kurala bağlı. Bütçe yetkiniz yoksa yeni proje formunda bütçe " +
                "alanı çıkmaz ve proje bütçesiz açılır; bütçeyi sonradan yetkili bir kullanıcı girer. " +
                "Bütçe yetkiniz varsa sizin için hiçbir şey değişmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projenizin bitişi yaklaşınca bildirim geliyor",
                "Projenin bitiş tarihi ekranlarda yazıyordu ama program onu takip etmiyordu: " +
                "kapanışa bir hafta kalmış proje için kimseye haber gitmiyordu. " +
                "Artık bitişe 30 gün, 14 gün ve 3 gün kala bildirim geliyor. " +
                "Bildirimde projenin bitiş tarihi ve hâlâ açık duran görev sayısı yazıyor; " +
                "üstüne bastığınızda proje açılıyor. " +
                "Bildirim proje liderlerine ve projeyi açan kişiye gidiyor. " +
                "Her eşik için bir kez gelir, tekrar etmez; projenin bitiş tarihini ertelerseniz " +
                "hatırlatmalar yeni tarihe göre yeniden başlar. " +
                "Bu bildirimleri almak istemiyorsanız bildirim ayarlarınızdan 'Projeler' " +
                "kategorisini kapatabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje harcamasından belgesine tek tıkla gidiliyor",
                "Projenin Finans sekmesindeki harcama tablosunda, belgesi bağlı satırlarda yeşil " +
                "bir onay işareti duruyordu ama işarete basılamıyordu: belgenin var olduğunu " +
                "görüyor, belgeyi görmek için Dokümanlar'a gidip aramanız gerekiyordu. " +
                "Artık işarete bastığınızda belge iner. " +
                "Bir harcamaya birden çok belge bağlıysa (örneğin fatura ve banka dekontu) işaretin " +
                "yanında sayı yazar; hepsi satırın sağındaki üç nokta menüsünde adıyla listelenir. " +
                "Dokümanlar bölümünü görme yetkiniz yoksa işaret eskisi gibi yalnız bilgi verir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Finans Merkezi, onu açabilen herkesin menüsünde görünüyor",
                "Yalnız 'Bütçe Görüntüleme' yetkisi olan kullanıcılar (örneğin proje yöneticileri) " +
                "Finans Merkezi'ni açabiliyor ve bütçe sekmelerini görebiliyordu, ama sol menüde " +
                "sayfanın kendisi çıkmıyordu; sayfaya ancak bir projenin içindeki bağlantıdan " +
                "ulaşabiliyorlardı. Aynı durum yalnız kasa yetkisi olan kullanıcılar için de geçerliydi. " +
                "Artık Finans Merkezi'ni açma yetkisi olan herkes onu 'Finans & Bütçe' menüsünde görüyor. " +
                "Hangi sekmeleri göreceğiniz değişmedi; yetkiniz olmayan sekmeler yine görünmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Aynı dosya iki kez yüklenince eşleştirme ekranı artık uyarıyor",
                "'Harcama ↔ belge eşleştirme' ekranında, bir dosyanın birebir aynısı başka bir belgede " +
                "de varsa 'Aynı dosya başka bir belgede de var' uyarısı çıkması gerekiyordu; çıkmıyordu. " +
                "Aynı fatura farklı bir adla ikinci kez yüklendiğinde program bunu fark etmiyor, iki " +
                "belge de ayrı ayrı harcamalara bağlanabiliyordu. " +
                "Artık dosyanın içeriği yüklenirken kaydediliyor ve aynı içerik ikinci kez geldiğinde " +
                "uyarı görünüyor; dosyanın adı farklı olsa da. " +
                "Uyarı bundan sonra yüklenen dosyalar için çalışır; daha önce yüklenmiş dosyalar " +
                "kendi aralarında karşılaştırılmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Finans Merkezi'nde 'Son İşlemler' artık projeden çıkarmıyor",
                "Finans Merkezi'nde bir proje seçiliyken 'Son İşlemler' listesindeki bir gelire ya da gidere " +
                "bastığınızda, program sizi bütün gelirlerin ya da bütün giderlerin listesine götürüyordu: " +
                "proje seçiminiz kayboluyor, aradığınız kaydı öbür projelerin kayıtları arasında yeniden " +
                "bulmanız gerekiyordu. " +
                "Artık satıra bastığınızda aynı projenin 'Gelir-Gider' sekmesi açılıyor; gelire bastıysanız " +
                "gelirler, gidere bastıysanız giderler süzülmüş geliyor. Fatura satırı da, projenin Faturalar " +
                "sekmesi varsa oraya gidiyor. " +
                "Proje seçili değilken ('Tüm hesaplar') davranış değişmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Belgenize girdiğiniz geçerlilik tarihi yaklaşınca haber alıyorsunuz",
                "Dokümanlar'da bir belgenin ayrıntısına geçerlilik tarihi girebiliyordunuz ve ekran 'kaç gün " +
                "kaldı' diye gösteriyordu; ama program o tarihi takip etmiyordu. Sözleşmenizin bitişini " +
                "belgeye yazsanız bile gün geldiğinde kimseye haber gitmiyordu. " +
                "Artık geçerliliğin dolmasına 30 gün ve 7 gün kala, bir de dolduğu gün bildirim geliyor. " +
                "Bildirimde belgenin adı ve tarihi yazıyor; üstüne bastığınızda belgenin bulunduğu klasör açılıyor. " +
                "Bildirim belgeyi yükleyen kişiye, belge bir projeye bağlıysa o projenin liderlerine de gidiyor. " +
                "Her aşama için bir kez gelir; tarihi uzatırsanız hatırlatmalar yeni tarihe göre yeniden başlar. " +
                "Süresi bir haftadan daha önce dolmuş belgeler için geriye dönük bildirim gelmez. " +
                "Bu bildirimleri almak istemiyorsanız bildirim ayarlarınızdan 'Belgeler' kategorisini kapatabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje düzenleme ekranı, bütçenin kalemlerden hesaplandığını artık söylüyor",
                "Bir projeye bütçe kalemi tanımladığınız andan itibaren Finans Merkezi ve projedeki bütçe çubuğu " +
                "bütçeyi kalemlerin toplamından hesaplar; proje düzenleme ekranındaki 'Bütçesi' rakamı kullanılmaz. " +
                "Ekran bunu söylemiyordu: rakamı değiştirip kaydediyor, hiçbir yerde bir şeyin değişmediğini " +
                "görüyordunuz. " +
                "Artık kalemi olan projede 'Bütçesi' alanının altında, geçerli olan kalem toplamı ve onu " +
                "değiştireceğiniz yere giden bağlantı yazıyor. Kalemi olmayan projede hiçbir şey değişmedi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Finans Merkezi'nde gelir ve gider eklerken proje artık seçili geliyor",
                "Finans Merkezi'nde bir proje seçip 'Gelir-Gider' sekmesinden 'Gelir ekle' ya da 'Gider ekle'ye " +
                "bastığınızda program sizi bütün gelirlerin ya da giderlerin sayfasına götürüyordu. Seçtiğiniz " +
                "proje kayboluyor, kayıt penceresinde projeyi yeniden seçmeniz gerekiyordu; seçmeyi unutursanız " +
                "kayıt projesiz ya da yanlış projeye giriliyordu. " +
                "Artık bu düğmeler kayıt penceresini bulunduğunuz ekranda açıyor ve proje önceden seçili geliyor. " +
                "Kaydettiğinizde aynı projenin Gelir-Gider sekmesinde kalırsınız. " +
                "Proje seçili değilken ('Tüm hesaplar') düğmeler eskisi gibi çalışır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe itirazınız sonuçlanınca haber alıyorsunuz",
                "Bir hibe başvurunuz reddedildiğinde karar size bildiriliyordu; ama itiraz ettikten sonra " +
                "itirazın sonucu bildirilmiyordu. Ne olduğunu öğrenmek için itiraz ekranını açıp bakmanız gerekiyordu. " +
                "Artık danışmanınız itirazın sonucunu kaydettiğinde — kabul ya da ret — bildirim geliyor; " +
                "üstüne bastığınızda itiraz ekranı açılıyor. " +
                "Ayrıca 'Başvurularım' listesinde, itirazını gönderdiğiniz başvuru artık 'kapanmış' görünmüyor: " +
                "kurum yanıt verene kadar açık başvurularınız arasında kalıyor ve satırında " +
                "'İtiraz kurumda · yanıt bekleniyor' yazıyor. " +
                "'Bugün' ve 'Hibe Yolculuğum' ekranları da aynı şekilde düzeldi; Hibe Yolculuğum bu " +
                "başvurular için yanlışlıkla 'itiraz süresi doldu' diyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Risk kütüğüne kayıt artık tek pencereden",
                "Bir projenin zaman çizelgesi sayfasında 'Risk ekle'ye bastığınızda tarayıcı art arda dört küçük " +
                "kutu açıyordu: başlık, olasılık, etki, önlem. Birinde vazgeçerseniz öncekiler de gidiyor, " +
                "olasılık ve etkiye sayı yerine başka bir şey yazarsanız program bunu sessizce 3 sayıyordu. " +
                "Artık dört alan tek pencerede duruyor. Olasılık ve etkiyi 1-5 arasından seçiyorsunuz, " +
                "risk puanını kaydetmeden önce görüyorsunuz; kayıt başarısız olursa yazdıklarınız yerinde kalıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Paylaşım bağlantısı tek pencerede kuruluyor; bağlantı ekranda kalıyor",
                "Teslimler sayfasında bir paket için 'Paylaşım bağlantısı oluştur' dediğinizde tarayıcı art arda " +
                "üç kutu açıyordu: kaç gün geçerli olacağı, indirmeye izin verilip verilmeyeceği ve filigran metni. " +
                "İlk kutudan sonra vazgeçemiyordunuz: 'İptal'e basmak 'yalnız görüntüleme' ya da 'filigransız' " +
                "sayılıyor, bağlantı yine de oluşuyordu. Oluşan bağlantı da bir tarayıcı kutusunda gösteriliyordu; " +
                "kutu kapanınca bağlantıyı bir daha göremiyordunuz. Artık üç seçenek tek pencerede duruyor ve " +
                "'Vazgeç' gerçekten vazgeçiyor. Bağlantı aynı pencerede 'Kopyala' düğmesiyle birlikte gösteriliyor " +
                "ve siz 'Kapat' diyene kadar ekranda kalıyor. İndirme izni, siz işaretlemedikçe kapalı gelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Genel Bakış'taki 'AI Merkezi' bağlantısı artık açılıyor",
                "Genel Bakış'taki 'AI önerileri' kartında duran 'AI Merkezi →' bağlantısı var olmayan bir adrese " +
                "gidiyordu; bastığınızda 'sayfa bulunamadı' çıkıyordu. Bağlantı artık AI Merkezi'nin kendisini açıyor. " +
                "AI Merkezi'ni açma yetkiniz yoksa ya da paketinizde AI özelliği yoksa bağlantı kartta gösterilmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev penceresinde giderin evrakı artık görülüyor ve bağlanabiliyor",
                "Görev penceresinin Finans sekmesinde her gider satırında bir \"Evrak\" düğmesi olması gerekiyordu: " +
                "gidere bağlı belgeleri gösterir, Belgeler'e yüklediğiniz bir evrakı o gidere bağlamanızı sağlar. " +
                "Bu düğme bir hata yüzünden hiçbir kullanıcıda çıkmıyordu. " +
                "Artık Belgeler'i görme yetkiniz varsa gider satırında \"Evrak\" düğmesini görürsünüz; bağlı evrak " +
                "varsa sayısı düğmenin üzerinde yazar. Evrak bağlamak ve bağı kaldırmak için belge bilgilerini " +
                "düzenleme yetkisi gerekir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kaydı olan cari artık silinemiyor; pasife alınıyor",
                "Bir cariyi sildiğinizde faturaları, cari hareketleri, giderleri, gelirleri ve projeleri yerinde " +
                "kalıyor ama carisiz görünüyordu. Mizandaki alacak ve borç tutarı da duruyor, o tutarın kime ait " +
                "olduğu ise hiçbir ekrandan okunamıyordu. " +
                "Artık bağlı kaydı olan bir cariyi silmek istediğinizde işlem durur ve nedeni söylenir. Böyle bir " +
                "cariyle çalışmayı bıraktıysanız düzenleme penceresinde \"Aktif\" işaretini kaldırın: cari listede " +
                "\"Pasif\" olarak kalır, geçmiş kayıtları ve bakiyesi olduğu gibi durur. " +
                "Hiç kaydı olmayan (örneğin yanlışlıkla açılmış) bir cari eskisi gibi silinir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Sistem rapor şablonlarının bölümleri artık kendi kopyanızda değiştiriliyor",
                "Rapor Derleyici'deki sistem şablonları (\"KOSGEB\", \"Banka / finans\" gibi) bütün firmalarca ortak " +
                "kullanılır. Bu şablonlarda bir bölümü kapatmak ya da sırasını değiştirmek, aynı şablonu kullanan " +
                "öbür firmaların raporunu da etkiliyordu. " +
                "Artık sistem şablonlarının bölümleri değiştirilemez; bölüm kutuları ve sıralama düğmeleri kapalı " +
                "görünür. Bir sistem şablonunu kendinize uyarlamak için \"Kopyala\"ya basın: kopya yalnız sizin " +
                "firmanıza aittir, bölümlerini dilediğiniz gibi açıp kapatabilir ve sıralayabilirsiniz. " +
                "Ayrıca bölüm açıp kapattığınızda ekran artık yaptığınız değişikliği hemen gösteriyor; daha önce " +
                "değişiklik sayfa yenilenene kadar geri alınmış gibi görünüyordu.")
        ),

        new ReleaseNote(
            version: "2026.10.05",
            date: "5 Ekim 2026",
            title: "Hibeden doğan projede hibe evrakına tek tıkla gidin; rapor artık bütçeyi, " +
                   "görevleri, zaman çizelgesini, riskleri ve ekibi tek dosyada veriyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibeden doğan projede hibe başvurusuna ve evrakına tek tıkla gidin",
                "Onaylanan hibe başvurunuz projeye dönüştüğünde evraklarınız başvurunun üzerinde kalır — " +
                "projeye kopyalanmazlar, böylece tek bir doğru kopya olur. " +
                "Ama o evraka gitmek için şimdiye kadar hibe ekranlarına dönüp başvuruyu yeniden " +
                "bulmanız gerekiyordu. " +
                "Artık proje ekranının üst şeridinde projenin doğduğu hibe programı yazıyor: " +
                "üstüne bastığınızda başvurunun uygulama ve tahsilat ekranı, yanındaki " +
                "'Hibe evrakı' bağlantısında da evrak listesi açılıyor. " +
                "Hibeden doğmamış projelerde bu şerit hiç görünmüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Raporun dört bölümü artık gerçekten basılıyor",
                "Rapor derleyicide şablonun bölümlerini seçiyorsunuz. Zaman çizelgesi, " +
                "gider–belge eşleşmesi, risk kütüğü ve ekip katkısı bölümleri seçilebiliyordu " +
                "ama çıktıya hiç girmiyordu: hazır şablonların bir kısmı (örneğin KOSGEB ara raporu) " +
                "bu bölümleri açık getirdiği için kuruma eksik rapor gidiyordu. " +
                "Artık dördü de hem önizleme PDF'inde hem üretilen raporda basılıyor. " +
                "Zaman çizelgesi iş adımlarının tarihlerini ve ilerlemesini, gider–belge eşleşmesi " +
                "belgesiz gider tutarını, risk kütüğü skorları ve önlemleri, ekip katkısı da " +
                "kişi başına kaydedilen saati ve payı gösteriyor. " +
                "Bölümün verisi yoksa bölüm 'veri yok' satırıyla basılıyor; " +
                "böylece raporun eksik mi, verinin mi eksik olduğu belli oluyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Proje bütçesini yalnız bütçe yetkisi olan kullanıcı değiştirebiliyor",
                "Proje düzenleme ekranında bütçe alanı zaten yalnız bütçe yetkisi olan kullanıcıya " +
                "gösteriliyordu. Ama ekranı kullanmadan, doğrudan programın arayüzü (API) üzerinden " +
                "gelen bir güncelleme bütçeyi yine de değiştirebiliyordu. " +
                "Artık kural ekranda değil programın kendisinde: bütçe yetkisi olmayan bir kullanıcı " +
                "projeyi hangi yoldan güncellerse güncellesin bütçe, saatlik ücret ve para birimi " +
                "olduğu gibi kalıyor. " +
                "Aynı düzeltme projenin hibe ve cari bağlantısını da koruyor: bir güncelleme bu " +
                "alanları göndermediğinde bağlantı artık kopmuyor. " +
                "Proje düzenleme ekranını kullananlar için görünen bir değişiklik yok."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Rapora kilometre taşları bölümü eklenebiliyor",
                "Rapor derleyicide 'Kilometre taşları' bölümü şimdiye kadar 'veri henüz yok' diye " +
                "kilitliydi. Artık açılabiliyor. " +
                "Projeniz onaylanan bir hibe başvurusundan doğduysa, başvurudaki kilometre taşları " +
                "raporda tarih sırasıyla listeleniyor; her birinin yanında durumu yazıyor: " +
                "tamamlandı, bekliyor ya da gecikti. " +
                "Kilometre taşları projeye kopyalanmıyor, hibe başvurusundan okunuyor — başvuruda " +
                "yapılan değişiklik bir sonraki raporda kendiliğinden görünüyor. " +
                "Hibeden doğmamış projelerde bölüm 'tanımlı kilometre taşı yok' satırıyla basılıyor. " +
                "Bölümü kullanmak için rapor derleyicide şablonunuzun bölümlerinden açmanız yeterli."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe tahsilatı ile proje gelir planı uyuşmadığında ekran bunu söylüyor",
                "Onaylanan hibe başvurunuz projeye dönüştüğünde tahsilat dilimleri projenin gelir " +
                "planına kopyalanır ve iki kayıt ayrı tutulur. " +
                "Hibe tarafında bir dilim 'Ödendi' işaretlendiğinde projedeki karşılığı 'Bekliyor' " +
                "kalabiliyordu: iki ekran farklı şey gösteriyor ama hiçbiri bunu söylemiyordu. " +
                "Artık Uygulama & Tahsilat ekranında böyle bir dilimin yanında " +
                "'Proje gelir planıyla uyuşmuyor' uyarısı çıkıyor. " +
                "Aynı ekranda, başvurudaki tutarı projeye dönüştükten sonra değişen bütçe kaleminin " +
                "yanında başvurudaki güncel tutar da yazıyor. " +
                "Ekran yalnız farkı gösterir; hiçbir kaydı kendiliğinden değiştirmez. " +
                "Uyarılar bu sürümden sonra dönüştürülen projelerde ve eşleşmesi kesin olan eski " +
                "projelerde görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Rapora bütçe özeti ve görev ilerlemesi bölümleri eklenebiliyor",
                "Kuruma ya da müşterinize tek dosyalık bir dönem raporu vermek için şimdiye kadar " +
                "iki ayrı çıktıyı elle birleştirmeniz gerekiyordu: teslim raporu belgeleri ve " +
                "uygunluğu anlatıyor, bütçe ve görevler ise başka ekranlarda duruyordu. " +
                "Rapor derleyiciye iki yeni bölüm eklendi. " +
                "'Bütçe özeti' onaylanan, harcanan ve kalan tutarı kalem kalem gösteriyor; " +
                "rakamlar proje ekranındaki ve Finans'taki bütçe özetiyle aynı kaynaktan geliyor. " +
                "'Görev ilerlemesi' tamamlanma oranını, devam eden ve yapılacak görev sayısını ve " +
                "geciken görevleri gösteriyor; oran proje listesinde gördüğünüz oranla aynı. " +
                "Mevcut şablonlarınızda bu iki bölüm kapalı gelir — raporunuz kendiliğinden " +
                "değişmez; rapor derleyicide şablonunuzun bölümlerinden açabilirsiniz. " +
                "Yeni oluşturduğunuz şablonlarda açık gelir. " +
                "Bütçe görme yetkisi olmayan bir kullanıcının ürettiği raporda bütçe özeti boş kalır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Fon dilimi tahsilatına bağlı gelir kaydı artık yanlışlıkla kopmuyor",
                "Bir fon diliminin tahsilatını kaydederken onu bir gelir kaydına bağlayabiliyorsunuz. " +
                "Bu bağda üç sorun vardı. " +
                "Aynı gelir kaydı iki ayrı dilime bağlanabiliyordu; o zaman aynı para iki dilimin " +
                "tahsilatı gibi görünüyordu. Artık bağlanamıyor: başka bir dilime bağlı gelir, " +
                "tahsilat penceresindeki listede hiç çıkmıyor. " +
                "Bağlı gelir kaydı silindiğinde dilim 'tahsil edildi' görünmeye devam ediyor ama " +
                "arkasındaki gelir kaydı artık bulunmuyordu. Artık böyle bir geliri silmeye " +
                "çalıştığınızda program hangi dilime bağlı olduğunu söylüyor; önce tahsilattaki " +
                "gelir seçimini kaldırıp sonra silebilirsiniz. " +
                "Bağlı gelir kaydı başka bir projeye de taşınamıyor; başlığını, tutarını ve tarihini " +
                "düzeltmek serbest. " +
                "Daha önce silinmiş bir gelire bağlı kalmış dilimlerde bağ temizlenir; tahsil edilen " +
                "tutar olduğu gibi kalır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Aşama bildirimi aşamanın adını düzgün yazıyor",
                "Hibe başvurunuz bir sonraki aşamaya geçtiğinde size bildirim geliyor. " +
                "Danışmanınız aşamayı başvuru listesinden ya da panodan değiştirdiğinde bildirimde " +
                "aşamanın adı teknik hâliyle, Türkçe karaktersiz yazıyordu: 'Odeme aşamasına geçti', " +
                "'Degerlendirme aşamasına geçti' gibi. " +
                "Artık bildirimde ve başvurunun süreç akışında aşamanın adı ekranlarda gördüğünüz " +
                "gibi yazıyor: Ödeme, Değerlendirme. " +
                "Daha önce gelmiş bildirimlerin metni değişmez; düzeltme bundan sonraki bildirimler için.")
        ),

        new ReleaseNote(
            version: "2026.10.04",
            date: "4 Ekim 2026",
            title: "Başvurunuzun ilerlemesi artık her ekranda aynı görünüyor; hibe menüsü üç başlığa " +
                   "indi; yeni proje formu varsayılan olarak hibe projesi açmıyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Başvurunuzun ilerlemesi her ekranda aynı görünüyor",
                "Danışmanınız başvurunuzu panoda bir sonraki aşamaya taşıdığında ya da kurum kararını " +
                "girdiğinde, bu ilerleme artık Hibe Yolculuğum ve Başvurularım ekranlarına da yansıyor. " +
                "Daha önce başvuru panoda son aşamaya gelse bile bu iki ekran olduğu yerde kalıyordu: " +
                "yolculuk adımları tamamlanmış görünmüyor, başvuru listesindeki satır kapanmıyordu. " +
                "Onaylanan başvurular da artık doğru aşamada görünüyor; kurum kararı girildiği anda " +
                "başvurunuz 'onay' aşamasına geçiyor. " +
                "Daha önce girilmiş başvurularınızın aşaması, danışmanınız başvuruyu bir sonraki adıma " +
                "taşıdığında kendiliğinden düzelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yeni proje formu artık varsayılan olarak hibe projesi açmıyor",
                "Yeni proje oluşturma formu açıldığında proje türü olarak 'Hibe Projesi' seçili geliyordu; " +
                "türü değiştirmeyi atlayan herkes sıradan projesini hibe projesi olarak kaydediyordu. " +
                "Form artık 'Diğer' ile açılıyor, hibe projesini istediğinizde kendiniz seçiyorsunuz. " +
                "Proje türü, projenin finans ekranında hangi sekmelerin (donör, kur köprüsü) çıktığını ve " +
                "hangi hibe alanlarının sorulduğunu belirlediği için bu seçim önemliydi. " +
                "Onaylanan hibe başvurunuz projeye dönüştürüldüğünde proje zaten doğru türle açılıyor; " +
                "o akış bu değişiklikten etkilenmiyor. " +
                "Daha önce yanlış türle açtığınız projelerin türünü proje ayarlarından düzeltebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe menüsü üç başlığa indi",
                "Hibe menüsünde dört başlık vardı: Bugün, Çağrılar, Başvurularım ve Hibe Yolculuğum. " +
                "Artık üç başlık var: Bugün, Fırsatlar ve Başvurularım. " +
                "'Çağrılar' başlığının adı 'Fırsatlar' oldu — size açık olan hibeleri gördüğünüz yer. " +
                "Hibe Yolculuğum kaybolmadı: Başvurularım ekranının içinde bir sekme olarak duruyor, " +
                "çünkü ikisi aynı şeyin iki görünümü: biri başvurularınızın listesi, " +
                "diğeri her birinin hangi aşamada olduğu. " +
                "Menü sırasını daha önce kendiniz düzenlediyseniz düzeniniz korunuyor: " +
                "Hibe Yolculuğum satırı listeden kalkar, yerine yeni bir satır eklenmez.")
        ),

        new ReleaseNote(
            version: "2026.09.27",
            date: "27 Eylül 2026",
            title: "Görev yetkileri her ekranda aynı; kaydetmek başka bilgileri silmiyor; ekranlar " +
                   "değişiklikleri hemen gösteriyor; fatura, gider ve cari ekranları yeniden çalışıyor; " +
                   "tutarlar yazdığınız gibi kaydediliyor; hata ve yetki durumları açıkça anlatılıyor; " +
                   "bildirim zamanları doğru görünüyor; kaydetmeden çıkarken soruluyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevleri yalnız sorumluları değiştirebiliyor",
                "Bir görevin durumunu, önceliğini, tarihlerini, sorumlusunu ve kontrol listesini artık görevi " +
                "oluşturan, göreve atanan kişi ya da 'Ekip Yönetimi' izni olan kullanıcılar değiştirebiliyor. " +
                "Önceki sürümde ekranlar bu kuralı farklı uyguluyordu: panoda başkasının kartı " +
                "sürüklenebiliyor, takvimden başkasının görevi tamamlanabiliyor, görev detayında ise değişiklik " +
                "yapılıp kaydederken hata alınıyordu. Başkasının görevini açtığınızda başlıkta 'Salt okunur' " +
                "etiketi görünüyor; panoda bu kartlar kilitli, takvimde 'Tamamla' ve 'Ertele' yalnız kendi " +
                "görevlerinizde çıkıyor. Aynı kural alt görev panelinde ve görevin Bağımlılıklar ve Finans " +
                "sekmelerinde de geçerli. Görebildiğiniz her göreve yorum yazmaya devam edebilirsiniz. Ekip " +
                "arkadaşlarının görevlerini düzenlemesi gereken kişilere, rol izinlerinde Projeler altındaki " +
                "'Ekip Yönetimi' iznini verebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Paketim ekranı kullanabildiğiniz modülleri doğru gösteriyor",
                "Paketim ekranı Hibe, Doküman, Form ve Takvim gibi bazı modülleri paketinizde açık " +
                "gösteriyor, ama bu modüller menüde yer almıyor ve açılmıyordu. Ekran artık yalnız gerçekten " +
                "kullanabildiğiniz modülleri açık gösteriyor; diğerleri kilitli görünüyor ve hangi paketle " +
                "açıldıkları yükseltme kartlarında yazıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Görev açıklamaları güvenli biçimde gösteriliyor",
                "Görev açıklamasına yapıştırılan içerik artık güvenli biçimde gösteriliyor: kalın, italik, " +
                "liste, tablo, bağlantı ve görseller korunuyor; betik, gömülü sayfa ve form gibi öğeler " +
                "çalıştırılmıyor ve gösterilmiyor. Kasa hareketlerinin açıklamaları da düz metin olarak " +
                "görünüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Ortak kullanılan cihazda taslaklar ve bekleyen kayıtlar kişiye özel",
                "Aynı tarayıcıda farklı kullanıcılar oturum açtığında, yarım kalan yeni proje taslağı ve " +
                "internet yokken kaydedilip gönderilmeyi bekleyen masraf ve takvim değişiklikleri bir sonraki " +
                "kullanıcıya geçebiliyordu. Bunlar artık yalnız onları oluşturan kullanıcıya ait. Bekleyen " +
                "kayıtlardan biri reddedilirse sıradakiler gönderilmeye devam ediyor. Bu güncellemeden önce " +
                "kalmış proje taslakları ve henüz gönderilmemiş çevrimdışı kayıtlar geri getirilmiyor; " +
                "bunları yeniden girmeniz gerekebilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yönetici menüsündeki açılmayan bağlantılar kaldırıldı",
                "Yönetici menüsünde görünen 'Sistem Sağlığı' ve 'Geri Bildirimler' yönetim bağlantıları hata " +
                "sayfası açıyordu. Bu ekranlar platform yönetimine ait olduğu için menünüzden kaldırıldı. " +
                "Geri bildirim göndermeye üst çubuktaki 'Geri Bildirim' düğmesinden devam edebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Zaman çizelgesinde tarih değiştirmek bağımlılıkları silmiyor",
                "Zaman çizelgesinde bir görevin tarihini değiştirip kaydetmek, görevin öncül bağımlılıklarını " +
                "ve bütçe bağını siliyordu; aynı nedenle bağımlılık okları ve kritik yol çizilmiyordu. Artık " +
                "yalnız tarihler kaydediliyor, oklar ve kritik yol görünüyor. Görev detayında bir öncülü " +
                "kaldırmak ya da alt görevin durumunu, önceliğini veya açıklamasını değiştirmek de artık bütçe " +
                "bağını silmiyor. Alt görevin durumunu değiştirdiğinizde, diğer ekranlarda olduğu gibi göreve " +
                "atanan kişiye bildirim gidiyor. Daha önce zaman çizelgesinden tarihini değiştirdiğiniz " +
                "görevlerin bağımlılıklarını kontrol etmenizi öneririz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Toplu künye belgenin diğer bilgilerini silmiyor",
                "Belge yükleme ekranında 'Yüklenenlere uygula' ile tür ya da dönem atadığınızda belgenin proje " +
                "bağı, tutarı, tarihleri, etiketleri ve görünen adı siliniyor, durumu Taslak'a düşüyordu. Artık " +
                "yalnız seçtiğiniz tür ve dönem yazılıyor; kilitli belgeler atlanıp sayısı bildiriliyor. Sistem " +
                "türlerinde saklama bitişi de artık doğru hesaplanıyor. Daha önce toplu künye uyguladığınız " +
                "belgelerin bilgilerini kontrol etmenizi öneririz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayı her açılışta güncel bilgiyle açılıyor",
                "Görev detayı kısa süre önce açtığınız hâliyle, panoda ya da listede yaptığınız son " +
                "değişiklikler olmadan açılabiliyordu; bu durumda 'Kaydet' başka yerde yaptığınız değişikliği, " +
                "örneğin panoda taşıdığınız durumu, geri alıyordu. Detay artık her açılışta güncel bilgiyle " +
                "açılıyor ve kontrol listesi işaretleri doğru görünüyor. Arşivle ya da başka projeye taşı " +
                "sonrasında form kaydedilmemiş değişiklik göstermiyor, zaman takibinde 'Sayacı durdur' sonrası " +
                "sayaç duruyor. Görevi yalnız açıp kapattığınızda pano yeniden yüklenmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Pano, takvim ve proje panelleri görev değişikliklerini hemen gösteriyor",
                "Listede, panoda, zaman çizelgesinde ya da takvimde bir görevi değiştirdiğinizde Genel Bakış, " +
                "takvim ve proje sayfasındaki paneller (Belgeler, Formlar, Kontrol listesi, Bağımlılıklar) eski " +
                "bilgiyi bir dakikaya kadar göstermeye devam ediyordu. Değişiklik artık aynı sayfada hemen, " +
                "diğer sayfalarda açtığınızda yansıyor. Takvimden oluşturduğunuz yeni görev takvime hemen " +
                "ekleniyor. Görevler listesinde toplu durum değiştirme ve silme ilk hatada durmuyor: seçili " +
                "görevlerin hepsi deneniyor, işlenemeyenler tek bildirimde listeleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Arama ve filtrelerde her zaman son sonucunuz görünüyor",
                "Hızlı arama yaptığınızda ya da filtre değiştirdiğinizde geç dönen eski sonuç yenisinin üstüne " +
                "yazılabiliyordu (Görevler, Bildirimler, pano, Dokümanlar, Teslimler, Formlarım). Artık yalnız " +
                "son isteğin sonucu gösteriliyor. Klasör bağlantısıyla açılan Dokümanlar doğrudan o klasörün " +
                "belgelerini listeliyor. Faturalar ekranında yükleniyor ve hata durumu var; liste yüklenemezse " +
                "'Tekrar dene' çıkıyor, filtre dışında kalan faturanın detayı açık kalmıyor. Genel formda üst " +
                "seçimi değiştirdiğinizde bağlı listedeki eski seçenekler seçilemiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Form oluşturucu başka yerde yapılmış değişiklikleri silmiyor",
                "Form oluşturucu, form yüklenemediğinde boş açılıyordu; bu hâlde ya da aynı formu başka bir " +
                "sekmede açık tutarken 'Kaydet'e basmak formun sorularını silebiliyordu. Artık yüklenemeyen " +
                "formda 'Form yüklenemedi' ve 'Tekrar dene' görünüyor; form siz düzenlerken başka yerde " +
                "değiştiyse hiçbir şey kaydedilmiyor ve bunu söyleyen bir uyarı çıkıyor. Yanıt almış bir " +
                "formdan soru silerken onay isteniyor. Yeni bir soruya aynı kayıtta kurduğunuz koşul ilk " +
                "kayıtta doğru bağlanıyor; bağlı olduğu soru silinmiş koşullu sorular gizli kalıp gönderimi " +
                "kilitlemiyor. 'Yayınla' penceresi mevcut KVKK, bot koruması, yayın tarihleri ve bağlantıyla " +
                "açılıyor; yeniden yayınlamak bu ayarları sıfırlamıyor, bağlantı adresini değiştirmeden önce " +
                "onay isteniyor. Pencere küçük ekranda da tamamen görünüyor ve Esc ile kapanıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Kasa & Banka işlemlerden sonra sayfayı yenilemiyor",
                "Hareket ekleme, düzenleme ve transfer sonrasında sayfa yenileniyor, seçili hesap ve başarı " +
                "mesajı kayboluyordu; hareket silindiğinde ise bakiye ve toplam güncellenmiyordu. Artık her " +
                "işlemden sonra hesap kartları, toplam ve hareket listesi sayfa yenilenmeden güncelleniyor, " +
                "seçili hesap korunuyor ve adres çubuğundaki bağlantıyla da açılıyor. Hesap değiştirirken " +
                "önceki hesabın hareketleri görünmüyor; liste yüklenemezse 'Tekrar dene' çıkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kurum profiliniz yüklenmeden kaydedilemiyor",
                "Hibe ekranındaki kurum profili formu yüklenemediğinde boş açılıyordu; bu hâlde kaydetmek profil " +
                "bilgilerini ve etiketleri (NACE, sektör, bölge, anahtar kelime, tematik alan) siliyordu. Artık " +
                "form yüklenene kadar kilitli, yüklenemezse 'Tekrar dene' çıkıyor. Hibe çağrıları geç gelse ya " +
                "da yüklenemese de profilinizi hemen düzenleyebiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bağlantı ve sunucu hataları doğru açıklanıyor",
                "Bağlantı koptuğunda ya da sunucu hata verdiğinde ekran 'İşlem doğrulanamadı… Ctrl+Shift+R' " +
                "diyordu; aynı hata hem pencerede hem ayrı bir bildirimde görünüyor, görev yorumları " +
                "yüklenemediğinde pencere üç kez açılıyordu. Artık her hata kendi nedenini söylüyor (bağlantı " +
                "kurulamadı, sunucu geçici olarak kullanılamıyor, kayıt bulunamadı) ve yalnız bir kez " +
                "gösteriliyor. Görev penceresi açıkken çıkan uyarılar fareyle ve klavyeyle kullanılabiliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Oturumunuz kapandığında yazdıklarınız kaybolmuyor",
                "Oturum süresi dolduğunda sayfa kendiliğinden yenileniyor ya da giriş sayfasına gidiyor, formda " +
                "yazdıklarınız kayboluyordu. Artık 'Yeni sekmede giriş yap' ile başka bir sekmede giriş yapıp " +
                "bu sekmeye dönebilir ve kaydı tekrar deneyebilirsiniz; 'Giriş sayfasına git' girişten sonra " +
                "sizi aynı sayfaya geri getiriyor. Oturumunuz düştüğünde sayfa kendiliğinden yenilenmiyor. " +
                "Pencereyi kapatırsanız arka planda yapılan yenilemeler onu yeniden açmıyor, açık formunuz da " +
                "ekranda kalıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yüklenemeyen ekranlar 'Tekrar dene' seçeneğiyle gösteriliyor",
                "Bir liste ya da ekran yüklenemediğinde 'İşleniyor…' sonsuza dek dönüyor ya da ekran 'Henüz " +
                "kayıt yok' deyip oluşturma düğmesi gösteriyordu; sayaçlar 0, Genel Bakış '20.724 gün önce' " +
                "yazabiliyordu. Artık Görevler (liste, pano, takvim, zaman çizelgesi, galeri), Projeler, " +
                "Bildirimler, Faturalar, Kasa & Banka, Dokümanlar, Formlar ve Yanıtlar, Takvim, Genel Bakış ve " +
                "hibe başvuru ekranları 'yüklenemedi' deyip 'Tekrar dene' sunuyor; sayaçlar yüklenirken ve " +
                "hatada '—' gösteriyor. Ekrandaki veriler görünürken yenileme başarısız olursa veriler yerinde " +
                "kalıyor ve ince bir uyarı çıkıyor. Hibe başvuru ekranlarında bilgiler gelmeden 'Evrak ekle', " +
                "'Hatırlat' ve 'Devret' gibi işlemler kapalı. 'Daha fazla göster' başarısız olursa bir sonraki " +
                "denemede kayıt atlanmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Boş ekranlar tek görünümde ve eylem düğmeli",
                "Boş liste ve bölümler artık her ekranda aynı görünümde; izniniz varsa ilgili eylem düğmesi " +
                "boş durumun içinde yer alıyor (örneğin Kasa & Banka'da 'Yeni Kasa Ekle'). 'Tekrar dene' " +
                "düğmesi bütün ekranlarda aynı görünüyor ve klavyeyle kullanıldığında odak kaybolmuyor. Görev " +
                "penceresinde ilk yorumu yazdığınızda 'Henüz yorum yapılmamış' uyarısı kalkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bir ekran bölümü hata verdiğinde sayfa bembeyaz kalmıyor",
                "Bir ekran bölümü beklenmedik bir hatayla karşılaştığında artık bembeyaz kalmıyor: yerinde " +
                "'Tekrar dene' ve 'Sayfayı yenile' seçenekli bir uyarı çıkıyor, sayfanın geri kalanı çalışmaya " +
                "devam ediyor. Takvim böyle bir hatadan sonra sayfayı yenileyince düzeliyor; sekmeyi kapatmanız " +
                "gerekmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Erişiminiz olmayan sayfada nedeni yazıyor",
                "Yetkiniz olmayan bir sayfayı açtığınızda hesap sayfalarının düzeninde genel bir 'Erişim " +
                "reddedildi' ekranı çıkıyor, 'Girişe dön' oturumunuz açıkken sizi yeniden giriş formuna " +
                "götürüyordu. Artık sayfa uygulamanın içinde açılıyor ve nedeni söylüyor: ekran platform " +
                "yönetimine ait, modül paketinizde yer almıyor (izniniz varsa 'Paketimi görüntüle' bağlantısıyla) " +
                "ya da hesabınıza gereken yetki tanımlı değil (yetkinin adıyla). Genel Bakış'a dönebilir ya da " +
                "geri gidebilirsiniz. Hata sayfaları (bulunamadı, sunucu hatası ve benzeri) ne olduğunu ve ne " +
                "yapabileceğinizi Türkçe anlatıyor. Oturumunuz açıkken giriş sayfası bunu söylüyor ve başka " +
                "hesapla girmek için çıkış seçeneği sunuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Silinmiş ya da olmayan kayıtlar 'bulunamadı' diyor",
                "Silinmiş ya da olmayan bir projenin adresini açmak sunucu hatası veriyordu; artık aynı adreste " +
                "'Aradığınız kayıt bulunamadı' sayfası çıkıyor. Silinmiş bir göreve giden bağlantı sizi sessizce " +
                "görev listesine atıyordu; artık 'Bu görev bulunamadı' ve 'Görevlere dön' görünüyor. Proje " +
                "düzenlemede bütçe gibi bir kural ihlalinde hata ilgili alanın altında görünüyor ve yazdığınız " +
                "değerler korunuyor; dosya yükleme hatası formdaki diğer bilgileri boşaltmıyor. 'Yeni klasör' " +
                "penceresi yalnız klasöre uygun alanları soruyor. Yayında olmayan hibe çağrısı ve form " +
                "bağlantıları anlaşılır bir 'yayında değil' ya da 'bulunamadı' mesajı gösteriyor; eksik ya da " +
                "geçersiz şifre sıfırlama bağlantısı 'bağlantı geçersiz' deyip 'Şifremi unuttum'a yönlendiriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yetkiniz olmayan finans bilgileri kilitli görünüyor",
                "Finans Merkezi hiçbir finans yetkisi olmayan kullanıcılara da açılıyor, göremediğiniz paneller " +
                "'Henüz kayıt yok' diyordu; Genel Bakış'taki Gelir/Gider kartı yalnız bir tarafı " +
                "görebildiğinizde net tutarı eksik veriden hesaplıyordu. Artık Finans Merkezi en az bir finans " +
                "yetkisi istiyor; göremediğiniz paneller ve kartlar 'Bu bilgiyi görme yetkiniz yok' diyor ve " +
                "gereken yetkiyi adıyla gösteriyor. Gelir/Gider kartı ve 'Dönem net' yalnız gelir ve gider " +
                "yetkilerinin ikisine de sahip kullanıcılara açık. Donör & raporlama sekmesindeki uygunluk " +
                "denetimi, denetleyemediği başlığı artık uygun saymıyor: belgelere erişiminiz yoksa (örneğin " +
                "paketinizde Dokümanlar modülü yoksa) 'Belge denetimi yapılamadı', projenin başlangıç ve bitiş " +
                "tarihi tanımlı değilse 'Tarih denetimi yapılamadı', projede 100'den fazla gelir ya da gider " +
                "kaydı varsa 'Tarih denetimi eksik' satırı görünüyor; bu durumlarda olumlu özet çıkmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bildirim zamanları doğru gösteriliyor",
                "Zil menüsünde yeni gelen bir bildirim, birkaç saniye önce gelmiş olsa bile '3 saat önce' " +
                "görünüyordu. Bildirim zamanları artık doğru gösteriliyor. Daha önce gelmiş bildirimleriniz " +
                "de kendiliğinden düzeldi, sizin bir şey yapmanız gerekmiyor. " +
                "Aynı hata günlük e-posta özetini de etkiliyordu: profil menüsündeki bildirim " +
                "tercihlerinizden e-postayı açtığınız konular için gelen özet, her gün yalnız son 21 saate " +
                "bakıyor ve aradaki okunmamış bildirimler hiçbir e-postaya girmiyordu. Özet artık son 24 " +
                "saatin tamamını kapsıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yeni fatura yeniden kaydedilebiliyor",
                "Yeni Fatura penceresinde bilgiler eksiksiz girilse bile fatura kaydedilmiyor, 'Fatura " +
                "numarası boş bırakılamaz' uyarısı çıkıyordu. Fatura artık girdiğiniz bilgilerle " +
                "kaydediliyor. 'Yeni Kalem Ekle' ile eklediğiniz satırlar da faturaya giriyor; aradan bir " +
                "kalemi sildiğinizde kalan kalemler ve fatura toplamı doğru hesaplanıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Cari Yönetimi ekranı yeniden açılıyor",
                "Cari Yönetimi bilgisayarda boş bir sayfa olarak açılıyor, telefonda bir cariye dokununca " +
                "ekran boşalıyordu. Cari listesi, seçtiğiniz carinin bakiyesi, yaşlandırması ve son " +
                "hareketleri yeniden görünüyor; yeni cari ekleme ve ekstre de bu ekrandan yine açılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Gider, gelir ve kur kayıtları yeniden eklenebiliyor",
                "Yeni Gider, Yeni Gelir ve Yeni Kur pencerelerinde para birimi seçili olduğu hâlde 'Para " +
                "birimi en az 3 karakter olmalıdır' uyarısı çıkıyor ve kayıt yapılamıyordu. Var olan bir " +
                "kaydı düzenlemek de aynı nedenle mümkün değildi. Bu kayıtlar artık sorunsuz ekleniyor ve " +
                "düzenleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Tutar alanları 1.000 ve üstü tutarları kabul ediyor",
                "Finans Merkezi'nde bütçe bağlamını kurarken ve bütçe revizyonunda 1.000 ve üstü ya da " +
                "kuruşlu tutarlar 'Lütfen 0 değerine eşit ya da daha büyük bir değer giriniz' uyarısıyla " +
                "reddediliyordu. Tutarları alışık olduğunuz biçimde, örneğin 7.500,25 olarak girebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kasalar arası hızlı transferde tutar doğru aktarılıyor",
                "Hızlı Transfer'de '1.500,00' yazdığınızda kasalar arasında 1,50 aktarılıyordu. Tutar alanı " +
                "artık diğer tutar alanları gibi çalışıyor ve yazdığınız tutarı aktarıyor. Daha önce hızlı " +
                "transferle yaptığınız aktarımları kasa hareketlerinden kontrol etmenizi öneririz; yanlış " +
                "tutarla yapılmış bir transferi ters yönde yeni bir transferle düzeltebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Proje düzenlemede bütçe yazdığınız gibi kaydediliyor",
                "Proje düzenleme ekranında bütçeyi noktalı ondalıkla (örneğin 1500.75) yazdığınızda değer " +
                "150.075 ₺ olarak kaydediliyordu. Bütçe alanı artık yazarken binlik ayraçlarını gösteriyor, " +
                "böylece tutarı kaydetmeden önce görürsünüz; kuruşu virgülle girin (1.500,75). Daha önce " +
                "düzenlediğiniz projelerin bütçesini bir kez kontrol etmenizi öneririz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Masraf Yakala ile masraf yeniden kaydedilebiliyor",
                "Masraf Yakala ekranı kayıt oluşturamıyordu: telefonda Gönder düğmesi ekranın dışında " +
                "kalıyor, bilgisayarda 'Kayıt başarısız' uyarısı çıkıyordu. Form artık kayıyor ve masraf " +
                "kaydediliyor. Kategoriler Giderler ekranındakilerle aynı. Kayıt reddedilirse uyarı hangi " +
                "alanın düzeltilmesi gerektiğini söylüyor. Formda önerilen tutar ve tedarikçiyi göndermeden " +
                "önce fişinizle karşılaştırın."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görevler ekranından açılan yeni görev seçtiğiniz projeye bağlanıyor",
                "Görevler ekranındaki Yeni Görev penceresinde proje seçseniz de görev projesiz " +
                "kaydediliyordu. Görev artık seçtiğiniz projeye bağlanıyor ve o projenin panosunda ve " +
                "raporlarında görünüyor. Bu yolla projesiz kalmış görevlerinizi görev detayındaki ⋯ " +
                "menüsünden 'Taşı (başka proje)' ile projeye bağlayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Başvuru sihirbazı yazdıklarınızı koruyor",
                "Hibe başvuru sihirbazında yazıp hemen başka bir alana geçtiğinizde ya da bağlantı kısa " +
                "süreliğine koptuğunda yazdığınız metin silinebiliyordu. Kaydedilemeyen değişiklikler artık " +
                "sayfada kalıyor, üstteki rozet 'kaydedilemedi' uyarısına dönüyor ve kayıt kendiliğinden " +
                "yeniden deneniyor. Kaydedilmemiş değişiklik varken sayfadan çıkmak istediğinizde uyarı " +
                "alıyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "AI Merkezi pencereleri girdiğiniz değerleri kaydediyor",
                "AI Merkezi'nde prompt kategorisi, yapay zekâ sağlayıcısı ve form bağlama ekleme ve " +
                "düzenleme pencerelerinde girdiğiniz değerler kaydedilmiyor, kayıt boş ya da eski " +
                "değerlerle yapılıyordu. Bu pencereler artık girdiğiniz değerleri kaydediyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Tablette ve küçük ekranlı bilgisayarda sol menü içeriği örtmüyor",
                "Tablet ve küçük ekranlı dizüstü genişliğindeki pencerelerde sol menü sayfa içeriğinin bir " +
                "kısmını örtüyordu. Bu genişlikte menü artık ince bir simge şeridi olarak duruyor ve " +
                "üzerine gelince açılıyor. Dokunmatik tabletlerde menü açık kalıyor ve içerik onun yanına " +
                "kayıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bildirimler açık pencerenin düğmelerini örtmüyor ve pencereyi kapatmıyor",
                "Bir pencere ya da panel açıkken çıkan bildirim (örneğin 'Kaydedilemedi') pencerenin sağ " +
                "altındaki Kaydet ve Gönder düğmelerinin üstüne geliyordu: o sırada düğmeye basılamıyor, " +
                "bildirime ya da çarpısına basınca pencere kapanıyordu. Görev detayı bu yüzden beklenmedik " +
                "biçimde kapanıyor, Masraf Yakala'da forma yazdıklarınız siliniyordu. Bildirimler artık " +
                "pencere açıkken ekranın üst ortasında çıkıyor; bildirime ya da çarpısına basmak pencereyi " +
                "kapatmıyor, yazdıklarınız yerinde kalıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayında ve Dokümanlar'da kaydetmeden çıkarken soruluyor",
                "Görev detayında değişiklik yaptıktan sonra Vazgeç'e, çarpıya ya da Esc'e bastığınızda hiçbir " +
                "şey olmuyor, pencere açık kalıyordu. Artık 'Kaydedilmemiş değişiklikleriniz var' penceresi " +
                "çıkıyor: düzenlemeye devam edebilir, değişiklikleri atabilir ya da kaydedip çıkabilirsiniz. " +
                "Kayıt hata verirse pencerede kilitli kalmıyorsunuz; değişiklikleri atıp çıkabiliyorsunuz. " +
                "Zorunlu bir alan eksikse hata ilgili alanın altında yazıyor. Dokümanlar'da bir belgenin " +
                "bilgilerini değiştirip kaydetmeden başka belgeye ya da sekmeye geçtiğinizde de aynı pencere " +
                "çıkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Pencereler bir şey yazmadığınızda 'kaydedilmemiş değişiklik' diye sormuyor",
                "Yeni Gider, Yeni Gelir ve Yeni Kur gibi tutar alanı olan pencereler, hiçbir şey yazmadan " +
                "Esc'e ya da Vazgeç'e bastığınızda da 'Kaydedilmemiş değişiklikler var' diye soruyordu. Artık " +
                "yalnız gerçekten bir şey değiştirdiyseniz soruluyor; soru penceresinde Enter 'Düzenlemeye " +
                "devam et'i seçtiği için yazdıklarınız yanlışlıkla silinmiyor. Pencerede yazı varken sayfayı " +
                "yenilemeye ya da geri gitmeye çalıştığınızda tarayıcı uyarıyor. Pencere kapandığında klavye " +
                "odağı pencereyi açtığınız düğmeye dönüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Takvim aboneliğinde geçersiz adres anlaşılır biçimde bildiriliyor",
                "Takvim eşitleme panelinde iCal adresi yerine geçersiz bir metin yazıldığında 'Bağlantıyı " +
                "dene' İngilizce teknik bir hata gösteriyordu. Artık adresin http:// ya da https:// ile " +
                "başlaması gerektiği alanın altında yazıyor, geçersiz adreste 'Takvimi ekle' kapalı kalıyor ve " +
                "hata Türkçe gösteriliyor. Toplu ertelemede taşınamayan görevin nedeni de açıkça yazıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Proje kategorisini düzenlemek durumunu ve sırasını değiştirmiyor",
                "Ayarlar'da pasif bir proje kategorisinin adını ya da rengini değiştirdiğinizde kategori " +
                "kendiliğinden etkinleşiyor ve listenin sonuna taşınıyordu. Artık yalnız değiştirdiğiniz bilgi " +
                "kaydediliyor. Proje ekibinde bir üyenin rolünü değiştirme isteği reddedilirse seçim eski " +
                "role dönüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Hibe başvurusunda aşama değişmeden 'aşama değişikliği' bildirimi gelmiyor",
                "Danışmanınız hibe başvurunuzda yalnız onaylanan tutarı güncellediğinde de 'başvurunuzun " +
                "aşaması değişti' bildirimi ve e-postası geliyordu. Bildirim artık yalnız aşama gerçekten " +
                "değiştiğinde gönderiliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Dosya ekleyerek yeni proje oluşturulabiliyor",
                "Yeni Proje penceresinde dosya ekleyip kaydettiğinizde 'kayıt bulunamadı' hatası çıkıyor ve " +
                "proje oluşturulmuyordu. Dosyalı proje artık tek adımda oluşuyor; dosya eklenemezse proje de " +
                "kaydedilmiyor, yarım kayıt kalmıyor.")
        ),

        new ReleaseNote(
            version: "2026.09.21",
            date: "21 Eylül 2026",
            title: "Dosyalarınıza yalnız kurumunuz erişiyor; fatura kesme ve tahsilat ayrı yetki istiyor; " +
                   "geciken görevler ve projeye dönüşen hibeler artık bildiriliyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Yüklediğiniz dosyalara yalnız kurumunuz erişiyor",
                "Proje kapak görselleri, proje ekleri ve görev ekleri gibi yüklenen dosyalar artık yalnız " +
                "dosyanın ait olduğu kurumun kullanıcılarına açılıyor. Dosya adresini bir şekilde elde etmiş " +
                "başka bir kurumun kullanıcısı dosyayı açamaz. " +
                "Daha önce kopyalanıp paylaşılmış doğrudan dosya bağlantıları artık çalışmayabilir; dosyaya " +
                "her zaman ilgili proje ya da görev ekranından ulaşabilirsiniz. " +
                "Misafir paylaşım bağlantıları, dış paylaşım linkleri ve belge modülündeki indirmeler bu " +
                "değişiklikten etkilenmedi, eskisi gibi çalışıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Fatura kesme ve tahsilat kaydetme ayrı yetki istiyor",
                "Faturaları görüntüleme yetkisi bundan sonra yalnız görüntülemeyi kapsıyor. Yeni fatura " +
                "oluşturmak için 'oluşturma', tahsilat kaydetmek için 'düzenleme' yetkisi gerekiyor — " +
                "gider, gelir ve kasa işlemlerinde zaten geçerli olan ayrımın aynısı. " +
                "Tahsilat kaydı kasa ve cari hesaba da yazıldığı için bu işlem artık salt görüntüleme " +
                "yetkisiyle yapılamıyor. " +
                "Ekibinizde yalnız görüntüleme yetkisi olduğu hâlde fatura giren bir kullanıcı varsa, kurum " +
                "yöneticiniz o kullanıcının rolüne ilgili fatura yetkisini eklediğinde işlem kaldığı yerden " +
                "devam eder."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bitiş tarihi geçen görevler artık bildiriliyor",
                "Şimdiye kadar yalnız 'bitiş tarihi yaklaşıyor' uyarısı vardı; tarih geçtiğinde hiçbir " +
                "bildirim çıkmıyordu. Bundan sonra bitiş tarihi geçmiş ve hâlâ kapanmamış bir görev için " +
                "hem göreve atanan kişiye hem de görevi açan kişiye bildirim gidiyor. " +
                "Böylece henüz kimseye atanmamış bir görev de sessiz kalmıyor — aynı kural 'bitiş tarihi " +
                "yaklaşıyor' uyarısı için de geçerli. " +
                "Bildirim görev ve tarih başına bir kez gönderilir; aynı gecikme için tekrar tekrar " +
                "hatırlatma almazsınız. " +
                "Görev bildirimlerini istemiyorsanız profil menüsündeki bildirim tercihlerinizden " +
                "kapatabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bitiş tarihi ertelenen görev yeniden hatırlatılıyor",
                "Bir görevin bitiş tarihi yaklaştığında uyarı alıyor, sonra tarihi ileri attığınızda yeni " +
                "tarih için hiçbir hatırlatma gelmiyordu — uyarı ömürde bir kez gönderiliyordu. " +
                "Artık bitiş tarihini değiştirdiğinizde hatırlatma yeniden devreye giriyor ve yeni tarih " +
                "yaklaştığında uyarıyı tekrar alıyorsunuz. " +
                "Görevin yalnız başlığını ya da başka bir alanını düzenlemek hatırlatmayı tekrarlatmaz; " +
                "yalnız bitiş tarihi değiştiğinde sıfırlanır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibeniz projeye dönüştüğünde bildirim alıyorsunuz",
                "Onaylanan hibe başvurunuz danışmanınız tarafından projeye dönüştürüldüğünde artık bildirim " +
                "gönderiliyor; bildirimden doğrudan yeni projenizin ekranına geçebiliyorsunuz. " +
                "Bütçe kalemleri, tahsilat planı ve kilometre taşları zaten projeye aktarılıyordu, ancak " +
                "bunun gerçekleştiğini ekranı kendiniz açmadan öğrenemiyordunuz. " +
                "Dönüşüm ayrıca başvurunun süreç akışına da işleniyor; hibe başvurunuzun zaman çizelgesinde " +
                "projeye dönüştüğü anı görebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Son başvuru tarihi geçen çağrılar kendiliğinden kapanıyor",
                "Bir hibe çağrısının son başvuru tarihi geçtiğinde çağrı artık ertesi gün otomatik olarak " +
                "kapanıyor. Daha önce çağrının kapatılması tamamen elle yapılıyordu; unutulduğunda tarihi " +
                "geçmiş çağrı 'Açık' görünmeye devam ediyor, bıraktığınız ilgi talebi süresiz beklemede " +
                "kalıyor ve size hiçbir cevap gelmiyordu. " +
                "Çağrı kapandığında yanıtlanmamış ilgi talepleriniz kapatılıyor ve size profilinize uyan " +
                "açık çağrıları içeren bir bilgilendirme gönderiliyor — yazdıklarınız kayıtlı kalıyor. " +
                "Kapanan çağrıya başvuru gönderimi de artık kapalı; hazırladığınız başvuru silinmez, " +
                "danışmanınızla görüşerek devam edebilirsiniz. " +
                "Son başvuru tarihi girilmemiş süresiz çağrılar bu değişiklikten etkilenmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Başvurunuz hazır ama gönderilmemişse de hatırlatma alıyorsunuz",
                "Son başvuru tarihi hatırlatmaları şimdiye kadar yalnız eksik zorunlu evrakı olan " +
                "başvurulara gidiyordu. Evraklarını tamamlamış ama başvurusunu henüz göndermemiş " +
                "firmalar hiçbir uyarı almıyordu — yani en hazır olan en az hatırlatılıyordu. " +
                "Bundan sonra son başvuru tarihine 7, 3 ve 1 gün kala, gönderilmemiş başvurular için de " +
                "hatırlatma gönderiliyor. Bildirim sırası kimdeyse ona gidiyor: başvuru sizde bekliyorsa " +
                "size, danışmanınızdaysa danışman ekibine. " +
                "Bildirimden doğrudan başvuru sihirbazının gönderim adımına geçebilirsiniz.")
        ),

        new ReleaseNote(
            version: "2026.09.17",
            date: "17 Eylül 2026",
            title: "Bütçe uyarıları ve masaüstü bildirimleri; formlarda hazır listeler ve koşullu sorular; " +
                   "Genel Bakış'ta ince üst şerit; hibe tahsilat dilimlerinde durum düzeltmesi",

            // ── Finans / bütçe bildirimleri ───────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütçe hareketleri artık bildirim olarak geliyor",
                "Projenizin bütçesinde önemli bir şey olduğunda zilde bildirim görüyorsunuz: bütçe revizyonu " +
                "yürürlüğe girdiğinde, bir fonlama dilimi tahsil edildiğinde, dilimden kesinti yapıldığında ve " +
                "bir dilim itiraz sürecine alındığında. Her bildirimde hangi proje, hangi dilim ya da hangi " +
                "kalem olduğu ve tutarlar yazar; bildirime tıkladığınızda projenin bütçe ekranı açılır. " +
                "Bildirimler projenin sorumlusuna gider; bütçeyi görme yetkisi olmayan kullanıcılara tutar " +
                "içeren bildirim gönderilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütçe kaleminiz tükenmeden uyarı alıyorsunuz",
                "Bir bütçe kaleminin harcaması onaylanan tutarın %50, %75 ve %90'ına ulaştığında uyarı gelir; " +
                "uyarıda onaylanan tutar, harcanan tutar, kullanım yüzdesi ve kalan tutar birlikte durur. " +
                "Kalem tamamen tükendiğinde ya da tutar aşıldığında ayrıca kritik bir uyarı gider ve aşan " +
                "tutar ayrıca yazılır. Aynı durum için tek uyarı alırsınız — harcama arttıkça aynı eşik " +
                "tekrar tekrar bildirilmez. Bütçeyi revize ederseniz uyarılar yeni tutara göre yeniden kurulur."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Geciken fonlama dilimleri hatırlatılıyor",
                "Planlanan tarihi geçtiği hâlde tahsil edilmemiş bir fonlama diliminiz varsa uyarı alırsınız; " +
                "uyarıda dilimin beklendiği tarih, kaç gündür geciktiği ve beklenen tutar yazar. Dilim tahsil " +
                "edildiğinde hatırlatma kesilir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Bildirim tercihlerinize Finans eklendi",
                "Bildirimler ekranındaki tercih penceresinde artık Finans satırı da var: bütçe bildirimlerini " +
                "uygulama içinde açık tutup kapatabilir, isterseniz e-posta ile de almayı seçebilirsiniz. " +
                "Bildirim merkezinde Finans kendi sekmesi olarak listelenir."),

            // ── Bildirimler ───────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Apya arka plandayken bildirimler masaüstünüze geliyor",
                "Apya bir tarayıcı sekmesinde açıkken başka bir sekmeye ya da programa geçtiğinizde, yeni " +
                "bildirimler artık bilgisayarınızın bildirim alanında da görünüyor; bildirime tıkladığınızda Apya " +
                "öne gelir ve ilgili sayfa açılır. Açmak için zil panelinde çıkan şeritte \"Aç\"a basıp tarayıcının " +
                "sorduğu izni vermeniz yeterli. Bildirimler ekranındaki tercih penceresinin \"Bu cihaz\" bölümünden " +
                "özelliği açıp kapatabilir, \"Bu cihazda dene\" ile çalıştığını görebilirsiniz; bu ayar her cihaz ve " +
                "tarayıcı için ayrı tutulur. Apya ekranda önünüzdeyken masaüstü bildirimi çıkmaz, zil ve anlık uyarı " +
                "yeterlidir. Birden fazla sekme açıksa aynı bildirim bir kez gelir; kritik bildirimler siz kapatana " +
                "kadar ekranda kalır. Tarayıcı iznini daha önce reddettiyseniz aynı bölümdeki \"Nasıl açarım?\" " +
                "açıklaması izni nereden açacağınızı gösterir. Tarayıcı tamamen kapalıyken bildirim gelmez."),

            // ── Formlar ───────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Form sorularında hazır listeler ve birbirine bağlı sorular",
                "Açılır liste sorularında seçenekleri tek tek yazmak zorunda değilsiniz: hazır bir liste " +
                "seçebiliyorsunuz — açık hibe çağrıları, projeleriniz ya da proje görevleriniz. Liste kendini " +
                "güncel tutar; yeni bir proje açtığınızda formu düzenlemeniz gerekmez. İki soruyu birbirine de " +
                "bağlayabilirsiniz: formu dolduran önce projeyi seçer, ikinci soruda yalnız o projenin görevleri " +
                "listelenir. Bağlanacak soru formda daha yukarıda olmalı — düzenleyicide uygun bir üst soru " +
                "yoksa uyarı görürsünüz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Cevaba göre görünen sorular",
                "Bir soruyu yalnız belirli durumlarda gösterebilirsiniz: üstteki soru cevaplandığında, belirli " +
                "bir cevap verildiğinde ya da verilmediğinde. Seçilen kaydın özelliğine de bakabilir; örneğin " +
                "yalnız ortaklık şartı olan bir çağrı seçildiğinde ortak bilgilerini sorabilirsiniz. Gizlenen " +
                "sorular zorunlu sayılmaz ve cevapları kaydedilmez: formu dolduran kişi cevabını koşulu bozacak " +
                "şekilde değiştirirse o soru formdan çıkar, daha önce yazdığı cevap da kayda geçmez. İlerleme " +
                "göstergesi yalnız görünen soruları sayar."),

            // ── Genel Bakış ───────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Genel Bakış ekranı kartlara daha çok yer ayırıyor",
                "Genel Bakış'ın üst şeridi iki satırdan tek satıra indi: ekran adı, görünüm sekmeleri " +
                "(Proje Yönetimi, Finans, Bugün, Hibe takibi) ve sağdaki denetimler artık aynı hizada duruyor. " +
                "Sekmenin hemen üstünde aynı görünüm adını tekrarlayan etiket kaldırıldı — hangi görünümde " +
                "olduğunuz zaten koyu renkli sekmeden okunuyor. Kazanılan yer kartlara gitti: kartlar ekranda " +
                "daha yukarıdan başlıyor, ilk bakışta daha fazlasını görüyor ve daha az aşağı kaydırıyorsunuz. " +
                "Görünümler, zaman aralığı, yazdırma ve düzenleme aynı yerde ve aynı şekilde çalışmaya devam " +
                "ediyor; telefonda bir değişiklik yok."),

            // ── Görevler ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Silinen projenin görevleri artık panolarda kalmıyor",
                "Bir projeyi sildiğinizde görevleri silinmiyordu: Panolar ekranındaki liste, kanban, takvim ve " +
                "Gantt görünümlerinde görünmeye devam ediyor, Genel Bakış'taki görev sayılarını da etkiliyordu. " +
                "Artık proje silindiğinde görevleri ve alt görevleri de birlikte siliniyor; bu görevler Takvim " +
                "sayfasında da çıkmıyor, son tarih bildirimi de göndermiyor. Daha önce silinmiş projelerden kalan " +
                "görevler de bu güncellemeyle temizlendi. Başka bir projedeki görev, silinen projedeki bir göreve " +
                "bağlıysa bu bağ kalkar; o görevin kendisi yerinde kalır."),

            // ── Belgeler ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Belgeler listesinde belge adları yeniden görünüyor",
                "Belgeler ekranında soldaki klasör ağacı ve sağdaki detay paneli açıkken liste daralıyor, belge " +
                "adı sütunu tamamen kayboluyordu: \"Belge\" ile \"İş adımı\" başlıkları üst üste biniyor, satırlarda " +
                "yalnız dosya simgesi kalıyor ve Durum sütunu sağdan kesiliyordu. Artık belge adları her ekran " +
                "genişliğinde okunuyor. Liste daraldığında önce İş adımı, ardından Tür sütunu gizleniyor; ikisi de " +
                "belgeye tıkladığınızda açılan detay panelinde yer alıyor. Telefonda liste yana kaydırılabiliyor."),

            // ── Giriş ve şifre ────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Şifrenin başında ya da sonunda kalan boşluk artık girişi engellemiyor",
                "Şifrenizi bir yerden kopyalayıp yapıştırdığınızda başına ya da sonuna fark edilmeyen bir boşluk " +
                "eklenebiliyor, doğru şifre bu yüzden \"geçersiz\" sayılıyordu. Artık şifrenin başındaki ve sonundaki " +
                "boşluklar dikkate alınmıyor; bu giriş ekranında, kayıtta, şifre değiştirmede ve şifre sıfırlamada " +
                "aynı şekilde geçerli. Şifrenin ortasındaki boşluklar ise şifrenin parçası olmaya devam ediyor. " +
                "Şifrenizi daha önce bilerek başında ya da sonunda boşluk bırakarak belirlediyseniz ve artık giriş " +
                "yapamıyorsanız şifrenizi yenilemeniz yeterli."),

            // ── Hibe ──────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Ödenen hibe dilimi artık \"Ödendi\" olarak görünüyor",
                "Uygulama ve Tahsilat ekranında, kurumun ödemesini yaptığı tahsilat dilimi satırda yanlışlıkla " +
                "\"İptal\" olarak yazıyordu. Artık dilimin durumu doğru görünüyor (Planlandı · Talep edildi · " +
                "Ödendi) ve ödemesi tamamlanan dilimler listede ayırt ediliyor. Bütçe ve tahsilat toplamları " +
                "bu durumdan etkilenmiyordu; yanlış olan yalnızca satırdaki durum etiketiydi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bugün ekranından hibe projenize geçiş düzeldi",
                "Hibe › Bugün ekranındaki \"Başvurularınız nerede\" listesinde, projeye dönüşmüş bir başvuruya " +
                "tıkladığınızda \"sayfa bulunamadı\" hatası alıyordunuz. Artık satır doğrudan projenin detay " +
                "sayfasını açıyor. Henüz projeye dönüşmemiş başvurular eskisi gibi Başvurularım ekranına gidiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe kurumunun kararı ve itiraz süreniz artık sistemde",
                "Danışmanınız hibe kurumunun kararını sisteme işlediğinde bildirim alırsınız. Bu bildirim, hibe " +
                "bildirimlerini kapatmış olsanız bile gelir — kaçırılması itiraz hakkınızı kaybettirebilir; e-posta " +
                "tercihiniz açıksa ayrıca tek bir e-posta gönderilir. Red kararında Red ve İtiraz ekranında itiraz " +
                "için son günü, kurumun gerekçelerini ve danışmanınızın her gerekçe için görüşünü görürsünüz; kurum " +
                "itirazınızı sonuçlandırdığında sonuç da aynı ekranda yer alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Çağrı detayındaki bütçe hesaplayıcısı başvurudaki destek tutarıyla aynı sonucu veriyor",
                "Bir hibe çağrısının detayında kalem kalem tutar girerek hesapladığınız destek, bazı durumlarda " +
                "başvuru ekranında gördüğünüz tutardan yüksek çıkıyordu: \"toplam bütçenin %40'ını geçemez\" gibi " +
                "kalem sınırları yanlış tutar üzerinden uygulanıyordu. Artık iki ekran aynı hesabı kullanıyor — " +
                "kalem sınırı toplam proje bütçesine göre uygulanır, programın üst limiti aşılırsa kalem destekleri " +
                "de orantılı olarak düşer ve satırların toplamı gösterilen toplamı tutar. Girdiğiniz tutarlar yine " +
                "hiçbir yere kaydedilmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe bütçe gerçekleşmesi kaleme bağlanmamış giderleri de söylüyor",
                "Uygulama ve Tahsilat ekranındaki bütçe gerçekleşmesi yalnız bir bütçe kalemine bağlanmış giderleri " +
                "sayıyordu; kalemsiz giderler hiçbir uyarı olmadan dışarıda kalıyor, kullanım oranları olduğundan " +
                "düşük görünüyordu. Artık tablonun altında kaç giderin, toplam ne tutarın bir kaleme bağlanmadığı " +
                "yazıyor. Bu giderleri projenin bütçesinde kalemlere bağladığınızda oranlara dahil olurlar.")),

        new ReleaseNote(
            version: "2026.09.15",
            date: "15 Eylül 2026",
            title: "Proje fikrinizi çağrı beklemeden paylaşın; hibe detayında program amacı ve destek aralığı",

            // ── Hibe ──────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Proje fikrinizi uygun çağrıyı beklemeden paylaşın",
                "Aklınızda bir proje var ama henüz ona uygun bir çağrı yoksa, fikrinizi şimdiden paylaşabilirsiniz. " +
                "Hibeler ekranındaki \"Aklınızda bir proje mi var?\" kartından ya da Hibe Yolculuğum ekranının " +
                "üstündeki Proje fikrimi paylaş düğmesinden açılan form, çağrılara ilgi bildirirken doldurduğunuz " +
                "soruların aynısıdır; tek fark çağrı seçmenizin gerekmemesidir. Fikriniz Hibe Yolculuğum'da " +
                "\"fikir havuzunda\" olarak görünür ve oradan istediğiniz zaman geri çekebilirsiniz. Birden fazla " +
                "fikir paylaşabilirsiniz. Danışmanınız sizinle konuştuğu bir fikri sizin adınıza da ekleyebilir; " +
                "o fikir de yolculuğunuzda yer alır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Fikrinize uygun bir çağrı açıldığında haberiniz oluyor",
                "Paylaştığınız bir fikre uyan yeni bir çağrı açıldığında danışmanınız fikrinizi o çağrıyla " +
                "ilişkilendirir ve size \"Fikrinize uygun bir çağrı açıldı\" bildirimi gelir. Bildirimde fikrinizin " +
                "çağrıyla ne kadar örtüştüğü ve son başvuru tarihi yazar; bildirime tıklayınca çağrının detayı açılır. " +
                "Fikriniz bu çağrı için danışman incelemesine alınmış olur ve çağrı takip listenize eklenir. Hibe " +
                "Yolculuğum ekranından ön görüşme için saat önerebilir ya da ilgilenmiyorsanız talebinizi geri " +
                "çekebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Danışmanınızdan proje fikri daveti",
                "Danışmanınız sizi proje fikrinizi paylaşmaya davet edebilir. Davet bildirim olarak gelir, isteğe " +
                "bağlı olarak e-postanıza da düşer. Bildirime tıkladığınızda danışmanınızın mesajı formun üstünde " +
                "görünür; davet belirli bir çağrı içinse doğrudan o çağrının sayfası açılır ve ilginizi oradan " +
                "bildirirsiniz. Davete yanıt vermediyseniz, danışmanınızın belirlediği süre sonunda bir kez " +
                "hatırlatma alırsınız; fikrinizi paylaştıysanız ya da çağrıya ilginizi bildirdiyseniz hatırlatma gelmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe detayında programın amacı, öncelikleri ve kimlerin başvurabileceği",
                "Hibeler ekranında bir çağrının detayını açtığınızda, resmî duyurudaki programın amacı, " +
                "öncelikleri ve uygun başvuru sahipleri artık Program hakkında bölümünde bir arada duruyor; " +
                "öncelikler ve başvuru sahipleri madde madde listeleniyor. Destek tutarında da yalnız üst " +
                "sınır değil, varsa alt sınır görünüyor (ör. 5.000.000 – 20.000.000 ₺); böylece projenizin " +
                "bütçesinin programa uyup uymadığını baştan görebilirsiniz. Bu bilgiler henüz girilmemiş " +
                "programlarda bölüm görünmez.")),

        new ReleaseNote(
            version: "2026.09.14",
            date: "14 Eylül 2026",
            title: "Kurum Profili, Hibe Yolculuğum ve görüşme saati önerme; formlarda düzeltmeler",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kurumunuzun bilgileri artık Kurum Profili ekranında",
                "Sağ üstteki profil menünüzde kurumunuzun adına tıkladığınızda Kurum Profili açılır. " +
                "Burada resmî unvanınız, kurum türünüz, vergi/kütük numaranız ve vergi daireniz, " +
                "çalışan sayınız, tebligat adresiniz, kurumsal e-postanız ile yetkili ve operasyonel " +
                "iletişim kişileriniz bir arada durur; yanında paketiniz ve bitiş tarihi, hizmet " +
                "protokolünüzün numarası, kullanıcı sayınız ve üyelik başlangıcınız görünür. Bilgiler " +
                "kayıt başvurunuzda verdiğiniz değerlerle dolu gelir. Kurum yöneticileri Düzenle ile " +
                "değiştirebilir; ekrana Ayarlar sayfasındaki Kurum Profili kartından da ulaşılır. " +
                "Onayladığınız hizmet protokolünün metni, onay anındaki bilgilerle saklanmaya devam eder."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe kurum profiliniz kurum bilgilerinizle önceden doluyor",
                "Hibeler ekranındaki kurum profilinizi henüz hiç kaydetmediyseniz, profili açtığınızda " +
                "kurum türünüz, vergi bilgileriniz ve çalışan sayınıza göre ölçeğiniz Kurum " +
                "Profili'nizdeki bilgilerle önceden doldurulmuş gelir. Değerleri kontrol edip " +
                "kaydedin: kaydedene kadar size uygun çağrıların hesabında kullanılmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Fatura ve pano çıktılarında kurumunuzun kendi unvanı",
                "Yazdırdığınız faturanın başlığında artık kurumunuzun resmî unvanı, adresi, vergi " +
                "dairesi ve vergi numarası yer alıyor. Genel Bakış panosunun çıktısı ve hibe " +
                "bildirimleri de kurumunuzu kısa hesap adıyla değil, resmî unvanıyla anıyor."),

            // ── Hibe ──────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe Yolculuğum: bütün hibe süreçleriniz tek zaman çizgisinde",
                "Hibe Yönetimi menüsünde yeni Hibe Yolculuğum ekranı var. Bildirdiğiniz her ilgi, " +
                "açtığınız her başvuru ve projeye dönüşen her destek, çağrı başına tek satırda duruyor. " +
                "Satır durumu cümleyle anlatıyor: talebinizi hangi danışmanın incelediği, başvurunuzun " +
                "hangi aşamada olduğu ve sırada ne olduğu, son tarihe kaç gün kaldığı, reddedilen " +
                "başvuruda itiraz için kalan süre, onaylanan destek ve sıradaki tahsilat dilimi. " +
                "Ekranın başında kaç sürecinizin sürdüğü ve bugüne kadar onaylanan toplam destek " +
                "yazıyor. Her satırın yanında o işe götüren düğme var: çağrıyı görmek, başvuruya devam " +
                "etmek, itiraz etmek ya da ilginizi geri çekmek."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Danışmanınıza ön görüşme için saat önerebiliyorsunuz",
                "Hibe Yolculuğum'da yanıt bekleyen bir ilgi talebinizin yanında Görüşme saati öner " +
                "düğmesi var. Size uyan üç saati seçip gönderiyorsunuz; danışmanınız bunlardan birini " +
                "onaylıyor ya da uymuyorsa size bir not bırakıp başka saat istiyor. Sonuç size bildirim " +
                "olarak geliyor ve talebin satırında da yazıyor. Başka saat istendiyse yeniden üç saat " +
                "önerebilirsiniz. Ön görüşme 30 dakika sürer ve çevrim içi yapılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Çağrı kapanınca yanıtsız talebiniz belirsiz kalmıyor, size uygun çağrılar öneriliyor",
                "Bir çağrı, ilgi talebiniz yanıtlanmadan kapanırsa talebiniz artık beklemede kalmıyor: " +
                "durumu Çağrı kapandı olarak değişiyor ve nedeni talebin yanında yazıyor. O çağrıda " +
                "yanıtsız bir talebiniz ya da gönderilmemiş bir başvurunuz varsa tek bir bildirim " +
                "alıyorsunuz; bildirim, profilinize en uygun iki açık çağrıyı uyum oranıyla birlikte " +
                "öneriyor. Başvuruya yazdıklarınız ve yüklediğiniz evraklar saklı kalır; kapanan çağrı " +
                "Hibe Yolculuğum'da da görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe kartlarında program afişi",
                "Hibeler ekranındaki çağrı kartlarının üst kısmında artık programın afişi görünüyor; " +
                "afişin üzerinde kurum, dönem ve program adı yazıyor. Afişi olmayan programlarda kart, " +
                "kurumun adına göre her zaman aynı renkte bir zeminle çiziliyor, böylece aynı kurumun " +
                "çağrılarını bir bakışta ayırt edebilirsiniz. Afişe tıklamak çağrının detayını açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "İlgi bildirirken proje fikrinizi dokuz soruyla anlatıyorsunuz",
                "Bir çağrıya Evet, ilgileniyorum dediğinizde açılan proje fikri formu artık danışmanınızın " +
                "ön değerlendirme için ihtiyaç duyduğu soruların tamamını soruyor: proje fikriniz, çözmeyi " +
                "hedeflediğiniz problem ya da ihtiyaç, hedef kitle, planladığınız faaliyetler, tahmini süre ve " +
                "iş birliği yapmak istediğiniz kurumlar, en çok destek beklediğiniz konu, önceki proje " +
                "deneyiminiz, ekibinizin yapısı ve birlikte çalışacağınız paydaşlar. Yalnız ilk iki soru " +
                "zorunlu; diğerlerini bildiğiniz kadarıyla doldurabilirsiniz. Tahmini bütçe, hedeflenen " +
                "başlangıç ve ortak sorusu yerinde duruyor. Yanıtlarınız danışmanınıza soru soru iletilir."),

            // ── Formlar ───────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Formunuzun herkese açık bağlantısı artık dışarıdan açılıyor",
                "Şablonlar & Formlar'da yayınladığınız bir formun bağlantısı, platformda oturumu olmayan " +
                "kişilere gönderildiğinde açılmıyordu. Sorun giderildi: formu yayınladığınızda pencerede " +
                "çıkan bağlantı ve form listesindeki aç bağlantısı artık herkes için çalışıyor. Daha önce " +
                "paylaştığınız bağlantılar eski biçimde olduğu için açılmaz; lütfen bağlantıyı yeniden " +
                "kopyalayıp paylaşın."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yayındaki formu düzenlemek gelen yanıtları sorularından koparmıyor",
                "Yayındaki bir formun sorularını düzenleyip kaydettiğinizde, daha önce gelmiş yanıtlar " +
                "yanıt ekranında soru adı yerine \"Soru\" olarak görünüyor, Excel dışa aktarımında ilgili " +
                "sütunlar boş kalıyordu. Artık bir sorunun metnini, türünü ya da sırasını değiştirmek " +
                "gelen yanıtları etkilemiyor. Bu düzeltmeden önce yapılmış düzenlemelerde kopan " +
                "eşleşmeler geri getirilemiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Form yanıtları webhook adreslerinize yeniden gönderiliyor",
                "Webhook'lar ekranında formlarınız için tanımladığınız adreslere, yeni yanıt geldiğinde " +
                "gönderim yapılmıyordu. Sorun giderildi: yanıtlar tanımladığınız adrese iletiliyor ve her " +
                "gönderim, aboneliğin teslim geçmişinde görünüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Formlarda açılır liste yayındaki hibe çağrılarına bağlanabiliyor",
                "Form düzenleyicide bir açılır liste sorusunu seçtiğinizde Seçenek kaynağı altında " +
                "Yayındaki hibeler seçeneği var. Bu durumda seçenekleri elle yazmıyorsunuz: liste, form " +
                "her açıldığında başvuruya açık çağrılardan geliyor ve kapanan çağrı kendiliğinden " +
                "düşüyor. Bağlantıdaki çağrıyı ön seç açıksa bir çağrıya özel form bağlantısı " +
                "kopyalayabilirsiniz; formu bu bağlantıyla açan kişi o çağrıyı seçili bulur. Yanıtlarda " +
                "seçilen çağrının adı görünür.")),

        new ReleaseNote(
            version: "2026.09.11",
            date: "11 Eylül 2026",
            title: "Yenilenen Kart Panosu, hibede Bugün ekranı, dokümanlarda süreç şeridi",

            // ── Görevler ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Belge, form, kontrol listesi ve bağımlılık panoları Görevler ekranında da var",
                "Proje detayından tanıdığınız Belgeler, Formlar, Kontrol Listesi ve Bağımlılıklar " +
                "panelleri artık Görevler ekranının ＋ menüsünde de var. Buradaki fark kapsam: tek " +
                "proje değil, bütün projeleriniz — kayıtlar proje proje, her projenin içinde görev " +
                "görev gruplanmış gelir. Bir projeye bağlı olmayan görevlerin kayıtları da " +
                "kaybolmaz, \"Projesiz görevler\" başlığı altında listelenir. Paneller yalnız " +
                "okumak için değil: belgeyi burada açıp düzenleyebilir, kontrol listesi maddesini " +
                "işaretleyebilir ya da yeni madde ekleyebilirsiniz — değişiklik doğrudan ilgili " +
                "görevin kaydına işlenir. Bağımlılıklar panosunda ayrıca farklı projelere yayılan " +
                "görev bağlantılarını yalnız bu ekranda görürsünüz; termini geçmiş bir öncül hangi " +
                "görevi bekletiyorsa satırında ⚠ ile işaretlidir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kart Panosu yenilendi: dört yoğunluk ve tek Görünüm menüsü",
                "Görevler ekranında ve proje detayındaki Kart Panosu'nda kartları dört yoğunlukta " +
                "görebiliyorsunuz: Kart, Kompakt, Liste ve Başlık. Kartta hangi bilgilerin görüneceğini " +
                "(kod, öncelik, atanan, son tarih, yorum ve ekler, etiketler) araç çubuğundaki Görünüm " +
                "menüsünden seçiyorsunuz; tercihiniz hesabınızda saklanır, başka cihazda da aynı gelir. " +
                "Kartın üzerindeki Düzenle ve Sil düğmeleri kalktı: taşıma, atama, erteleme, öncelik, " +
                "düzenleme ve silme artık kartın ⋯ menüsünde. Boş kolonlar ince bir şeride daralır, " +
                "tıklayınca açılır; Görünüm menüsünden tamamlanan görevleri de gizleyebilirsiniz. Kolon " +
                "başlığı o kolondaki gecikmiş görev sayısını gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevler filtre çubuğunda yalnız kullandığınız filtreler görünüyor",
                "Görevler ekranının filtre çubuğu sadeleşti: seçilmemiş filtreler artık yer kaplamıyor, " +
                "yalnız etkin olanlar \"Durum: Sürüyor\" gibi bir etiketle duruyor ve yanındaki ✕ ile tek " +
                "tıkta kalkıyor. Yeni bir filtre eklemek için ＋ Filtre'ye basıp Durum, Atanan, Proje, " +
                "Öncelik ya da Son tarih'i seçin. Gecikmiş görevlerin sayısı çubukta ayrı bir etiket " +
                "olarak görünür; tıklayınca liste de pano da yalnız gecikenleri gösterir. Kart " +
                "Panosu'nun Grupla, Kolonlar ve Görünüm araçları çubuğun sağına taşındı ve yalnız pano " +
                "görünümündeyken çıkıyor. Kayıtlı görünümleriniz pano tercihlerinizi de hatırlıyor."),

            // ── Hibe ──────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Bir hibeye ilgi bildirirken ne olacağını baştan görüyorsunuz",
                "Hibe kartlarında artık tek düğme var: İncele. İlginizi çağrının detay sayfasından " +
                "bildiriyorsunuz ve önce sizi neyin beklediğini anlatan bir onay adımı geliyor: " +
                "danışmanınız önerinizi 1 iş günü içinde inceleyip sizi arar, görüşmeden önce hiçbir " +
                "yükümlülük doğmaz. Ardından proje fikrinizi birkaç cümleyle yazıyor, isterseniz " +
                "tahmini bütçeyi ve başlangıç çeyreğini ekliyorsunuz; ortaklık şartı olan çağrılarda " +
                "ortağınızın olup olmadığı da soruluyor. Gönderince talebinizin hangi adımda olduğu " +
                "sayfada görünür, çağrı Takip ettiklerim listenize eklenir. Karar verilmeden fikriniz " +
                "değişirse ilginizi geri çekip daha sonra yeniden bildirebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibelerde yeni Bugün ekranı: sıradaki işleriniz tek listede",
                "Hibeler menüsünün ilk girişi artık Bugün. Ekran üstte kaç işiniz olduğunu söylüyor ve " +
                "en önemli üç işi sıralıyor: eksik evrak, doldurulmamış form alanı, süresi işleyen bir " +
                "itiraz ya da yaklaşan bir rapor. Sıra, işin riskine ve tutarına göre belirlenir; her " +
                "işin yanında kalan gün ve tek bir eylem düğmesi var, geri kalan işler katlanmış olarak " +
                "altta durur. Danışmanınızın sizin için önerdiği bir çağrı varsa fırsat kartı olarak " +
                "görünür, danışmanınızın üstlendiği işleri de bilgi olarak görürsünüz. Başvurularınızın " +
                "hangi aşamada olduğu aynı ekranda cümleyle yazılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe kartları sadeleşti, takip ettiğiniz çağrılara not ekleyebiliyorsunuz",
                "Hibeler ekranının başında dört gösterge kartı ve takvim şeridi yerine artık tek bir " +
                "cümle var: size uygun kaç açık çağrı olduğu ve en yakın son tarihin hangi çağrıda " +
                "olduğu. Çağrılar Size uygun, Tüm açık hibeler ve Takip ettiklerim sekmelerinde kart " +
                "olarak listelenir; her kart neden uygun olduğunu tek cümleyle söyler, eksik bilgi " +
                "varsa ikinci satırda belirtir. Uygun olmadığınız çağrılar gizlenmez, soluk görünür. " +
                "Takip ettiğiniz bir çağrıya kısa bir not yazabilirsiniz; danışmanınız sizin için bir " +
                "çağrı işaretlediyse kart Takip ettiklerim'de \"sizin için işaretledi\" satırıyla çıkar. " +
                "Başvurularım ekranında da gösterge kartları yerine durumu anlatan cümleler var: her " +
                "başvurunun aşaması, sıranın sizde mi yoksa danışmanınızda ya da kurumda mı olduğunu " +
                "söyleyen bir cümleyle yazılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe tabloları telefonda okunur hâle geldi",
                "Hibe kataloğu, Başvurularım, hibe detayındaki bütçe ve uygunluk tabloları, evrak " +
                "listeleri ve başvuru sihirbazındaki satırlar dar ekranda artık harf harf alt alta " +
                "sarılmıyor: telefonda ve dar pencerelerde her satır, sayı ve tarih alanlarının başlığını " +
                "da taşıyan bir karta dönüşüyor. Geniş ekrandaki tablo görünümü değişmedi."),

            // ── Dokümanlar ────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Dokümanlarda belgeden teslime süreç şeridi",
                "Dokümanlar, Yükleme kuyruğu, Proje kapsamı, Zaman çizelgesi & bütçe, Harcama & belge " +
                "eşleştirme, Rapor derleyici ve Teslimler & arşiv ekranlarının başlığı altında artık " +
                "dört adımlı bir şerit var: Belgeler, Uygunluk, Derle, Teslim. Hangi adımda olduğunuz " +
                "vurgulanır; bir adıma tıklayınca seçili projeyi kaybetmeden o ekrana geçersiniz. " +
                "Şeridin sağındaki \"Sırada\" ipucu projenin kontrol listesine bakıp bir sonraki işi " +
                "söyler: hangi eksik belgeyi yüklerseniz uygunluğun yüzde kaça çıkacağını ya da " +
                "teslimi kaç kalemin beklettiğini."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Doküman ekranlarında tek ana düğme, diğer eylemler ⋯ menüsünde",
                "Doküman ekranlarının başlığında artık yalnız o ekranın ana işi için bir düğme var; " +
                "öteki eylemler yanındaki ⋯ menüsüne taşındı. Eski yerinde bulamadıklarınız orada: " +
                "Dokümanlar'da Yeni klasör, Toplu yükleme ve Belge yakala; Proje kapsamında Hepsini " +
                "aç; Rapor derleyicide Yeni şablon; Teslimler & arşiv'de Yeni paket. Seçili paketin " +
                "ana düğmesi taslakta Paketi üret, üretilmiş pakette Çıktıyı indir; paylaşım " +
                "bağlantısı, yeniden üretme ve silme paketin kendi ⋯ menüsünde. Telefonda Belge " +
                "yakala eskisi gibi sağ alt köşedeki düğmede. Henüz içeriği olmayan ekranlar da tek " +
                "bir başlangıç düğmesi ve yanında ikinci bir yol gösteriyor; örneğin hiç klasör " +
                "yokken Şemayı kur ya da boş klasörle başla."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Rapor derleyicide taslak kaydedin, tek tıkla teslime geçin",
                "Rapor derleyicide sekmelerin altında üç düğme var: Taslak kaydet, Önizle ve Üret ve " +
                "teslime geç. Taslak kaydet, seçtiğiniz şablonla o proje için bir taslak teslim " +
                "paketi açar; aynı şablonla yeniden bastığınızda ikinci paket açılmaz, mevcut taslak " +
                "kullanılır. Üret ve teslime geç sizi Teslimler & arşiv ekranına götürür ve paketi " +
                "açık getirir; ekleri tamamlayıp üretim öncesi kontrolden geçtikten sonra paketi " +
                "orada üretirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Dokümanlarda uygunluk kartı, Belge yakala düğmesi ve paket bağlantısı düzeldi",
                "Dokümanlar'daki Uygunluk ve Eksik belge kartları artık bir proje klasörü seçer " +
                "seçmez doluyor; Uygunluk sekmesini açmanız gerekmiyor. Telefonda Belge yakala " +
                "düğmesi sayfanın en sonunda kalmak yerine ekranın sağ alt köşesinde sabit duruyor. " +
                "Belge detayındaki İlişkili kayıtlar bölümünden bir teslim paketine tıklayınca paket " +
                "doğrudan açılıyor; daha önce proje seçme uyarısında kalıyordu. Rapor derleyicide de " +
                "hangi sekmede olduğunuz yeniden işaretleniyor."),

            // ── Genel ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Geri bildirim gönderirken çıkan hata giderildi",
                "Sağ üstteki Geri Bildirim bağlantısından yapılan gönderim hata verebiliyor ve iletiniz " +
                "kaydedilmiyordu. Sorun giderildi. Bu sürede bize ulaştıramadığınız bir öneri ya da " +
                "sorun olduysa lütfen yeniden gönderin.")),

        new ReleaseNote(
            version: "2026.09.10",
            date: "10 Eylül 2026",
            title: "Görevler, projeler ve finans tek sekme düzeninde buluştu",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Sekmeler artık her ekranda aynı şekilde çalışıyor",
                "Görevler ekranı, proje detayı ve görev penceresi bugüne kadar sekmeleri üç ayrı " +
                "biçimde yönetiyordu; hepsini tek düzende birleştirdik. Her ekranda sabit " +
                "sekmelerin yanına ＋ düğmesiyle istediğiniz panoyu ekliyor, kullanmadıklarınızı " +
                "üzerindeki ✕ ile kapatıyorsunuz. Düzeniniz hesabınızda saklanıyor: ekranı hangi " +
                "sekmelerle bıraktıysanız — başka bir bilgisayardan girseniz bile — öyle " +
                "buluyorsunuz. Kapattığınız bir pano kaybolmaz, ＋ menüsünden geri gelir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Proje detayına yeni panolar: takvim, gösterge, galeri, belgeler ve fazlası",
                "Bugüne kadar yalnız Görevler ekranında bulunan Takvim, Gösterge Paneli ve Galeri " +
                "panoları artık proje detayında da var — yalnız o projenin görevlerini gösterirler. " +
                "Yanlarına dört yeni panel daha geldi: Belgeler, Formlar, Kontrol Listesi ve " +
                "Bağımlılıklar. Projenin bütün görevlerine dağılmış belgeleri, bağlı formları, " +
                "yapılacak maddelerini ve birbirini bekleyen görevlerini tek panelde, görev görev " +
                "gruplanmış hâlde görüyorsunuz; bir satıra tıklayınca ilgili görev açılıyor. " +
                "Hepsi ＋ menüsünden eklenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kontrol listesine proje maddeleri ekleyebiliyorsunuz",
                "Bir yapılacak maddesi her zaman tek bir göreve ait olmak zorunda değil. Proje " +
                "detayındaki Kontrol Listesi panelinde artık \"Proje maddeleri\" bölümü var: " +
                "doğrudan projeye bağlı maddeler burada tutuluyor, görevlerin kendi maddeleri de " +
                "görev görev listelenmeye devam ediyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Proje finansında görev harcamaları tablosu",
                "Proje detayının Finans panosuna \"Görev harcamaları\" bölümü eklendi. Projenin " +
                "her gider kaydını tek tabloda görüyorsunuz: hangi görevden geldiği, kategorisi, " +
                "belgesinin olup olmadığı, tarihi ve tutarı. Üstteki özet çipleri görevlerden gelen " +
                "toplamı ve belgesi eksik kayıtları anında gösteriyor; kategori, görev ve " +
                "\"yalnız belgesizler\" süzgeçleriyle listeyi daraltıp görünen toplamı takip " +
                "edebiliyorsunuz. \"Harcama ekle\" düğmesi yeni gideri proje seçili olarak açar."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevler ekranına Finans sekmesi: tüm projelerin giderleri tek yerde",
                "Görevler ekranına yeni bir Finans sekmesi geldi. Bütün projelerinizin giderlerini " +
                "proje proje gruplanmış görüyorsunuz; her grubun ara toplamı ve en altta genel " +
                "toplam hazır hesaplanmış geliyor. Farklı para birimlerindeki kayıtlar birbirine " +
                "karıştırılmaz — her para biriminin toplamı ayrı yazılır. Hiçbir projeye bağlı " +
                "olmayan kayıtlar \"Genel gider\" başlığı altında ayrıca toplanır ve hiçbir proje " +
                "bütçesine sayılmaz; böylece kargo, aidat gibi ortak masraflar bütçelerinizi " +
                "şişirmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gider kaydının bağlantısını sonradan değiştirebiliyorsunuz",
                "Bir gideri yanlış yere mi işlediniz? Satırın yanındaki menüden \"İlişkiyi " +
                "değiştir…\" seçin: kaydı bir göreve bağlayabilir, yalnız projede bırakabilir ya da " +
                "tamamen bağımsız (genel gider) yapabilirsiniz. Kayıt hangi projeye taşınırsa " +
                "bütçe toplamları da onunla birlikte güncellenir. Bir görevi başka projeye " +
                "taşıdığınızda da görevin gider ve gelir kayıtları artık otomatik olarak yeni " +
                "projeyi izler."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görev penceresinde özellik eklemek tek menüye indi",
                "Görev penceresinde yeni bir özellik (kontrol listesi, bütçe, belge…) eklemek için " +
                "açılan büyük seçim penceresini kaldırdık; ＋ düğmesi artık sade bir liste açıyor " +
                "ve seçtiğiniz özellik anında ekleniyor. Sekmelerin sırası da hesabınızda " +
                "saklanıyor: sıralamanız her cihazda aynı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Telefonda sekme şeridi rahatladı",
                "Dar ekranlarda sekme şeridi artık parmakla kaydırılıyor ve ＋ düğmesi her zaman " +
                "görünür kalıyor; pano eklemek için ekranı büyütmeniz gerekmiyor.")),

        new ReleaseNote(
            version: "2026.09.07",
            date: "7 Eylül 2026",
            title: "Muhasebe ekranları yenileniyor, kaydetme hataları artık bildiriliyor",

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Cari, mizan ve ekstre ekranları yenilenmek üzere geçici olarak kaldırıldı",
                "Cari kartı, cari ekstre, mizan ve yıl sonu kur değerlemesi ekranlarını menüden " +
                "kaldırdık. Bu ekranlar muhasebe tarafını gerçekten karşılamıyordu; olduğu gibi " +
                "bırakmak yerine baştan tasarlıyoruz ve hazır olduklarında geri getireceğiz. " +
                "Girdiğiniz hiçbir kayıt silinmedi, bilgileriniz olduğu gibi duruyor — ekranlar " +
                "geri geldiğinde her şeyi bıraktığınız yerde bulacaksınız. Günlük kullandığınız " +
                "Kasalar, Finans Merkezi, Kurlar ve Proje Bütçesi ekranlarında bir değişiklik yok."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje formu sadeleşti, cari seçimi kaldırıldı",
                "Yeni proje açarken ve proje düzenlerken sorulan \"Cari (Müşteri)\" alanı kalktı; " +
                "proje listesindeki \"Müşteri\" sütunu da öyle. Cari ekranlarıyla birlikte bu alan " +
                "da yenileniyor. Daha önce projelerinize bağladığınız cariler kayıtlarınızda " +
                "duruyor, kaybolmadı. Proje arama kutusu artık proje adı ve kodu üzerinde çalışıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Özet Raporlar kalktı, efor bilgisi Genel Bakış'a taşındı",
                "\"Özet Raporlar\" ekranı Genel Bakış ile büyük ölçüde aynı işi yapıyordu: aktif " +
                "proje sayısı, bütçe kullanımı ve proje bazlı bütçe karşılaştırması iki ekranda da " +
                "vardı. İkinci ekranı kaldırdık. Genel Bakış'ta karşılığı olmayan tek bilgi kimin " +
                "ne kadar süre kaydettiğiydi; onun için \"Efor dağılımı\" adında yeni bir kart " +
                "ekledik: kişi kişi harcanan saat ve görev sayısı. Kart Proje Yönetimi " +
                "görünümünde hazır geliyor — Genel Bakış'ı daha önce kendinize göre " +
                "düzenlediyseniz düzeniniz korunur, kartı \"+ Kart ekle\" ile eklersiniz. " +
                "Ayrıca İstatistikler bandındaki \"İş & teslim\" sekmesine \"Kaydedilen efor\" " +
                "kutucuğu geldi. Eski \"Özet Raporlar\" bağlantınız ya da kısayolunuz sizi " +
                "doğrudan Genel Bakış'a getirir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Faturalarda müşteri seçimi eskisi gibi çalışıyor",
                "Fatura keserken müşteri seçmeye devam ediyorsunuz — fatura ekranında hiçbir şey " +
                "değişmedi. Yukarıdaki düzenleme yalnız menüdeki muhasebe raporlarını ve proje " +
                "formunu kapsıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kaydedilemeyen değişiklikler artık size bildiriliyor",
                "Bir ekranı uzun süre açık bıraktığınızda oturumunuz zaman aşımına uğrayabiliyor. " +
                "Bundan sonra yaptığınız kaydetme işlemi sunucuya ulaşamıyor, ama ekranda hiçbir " +
                "uyarı çıkmadığı için değişikliğinizin kaydedildiğini sanıyordunuz — pano düzeninde " +
                "ve takvim senkron kurallarında bu böyleydi. Artık kaydetme başarısız olduğunda " +
                "ekranda bir uyarı görüyorsunuz; oturumunuz sona ermişse bunu açıkça söyleyip " +
                "sayfayı yenilemenizi istiyor. Pano düzeninde düzenleme modu da açık kalıyor, " +
                "böylece taslak yerleşiminiz kaybolmadan tekrar deneyebiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hata mesajları teknik kod yerine anlaşılır metin gösteriyor",
                "Bazı durumlarda ekranda hata açıklaması yerine \"HTTP 401\" gibi teknik bir kod " +
                "çıkıyordu. Bu mesajlar sadeleştirildi: oturumun sona erdiği, yetkinin bulunmadığı " +
                "ya da kaydın bulunamadığı durumlar artık ne yapmanız gerektiğini söyleyen " +
                "Türkçe bir cümleyle anlatılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Profil menünüz yenilendi: tema, yoğunluk ve dil aynı yerde",
                "Sağ üstteki avatarınıza tıkladığınızda açılan menüyü baştan düzenledik. En üstte " +
                "adınız, e-postanız ve avatarınız duruyor; altında iki sekme var. \"Profil\" " +
                "sekmesinden bildirim tercihlerinize ve klavye kısayolları listesine geçiyorsunuz. " +
                "\"Görünüm\" sekmesinde ise arayüz dilini, açık/koyu temayı ve satır yoğunluğunu " +
                "menüden çıkmadan değiştiriyorsunuz — seçtiğiniz anda uygulanıyor, ayrı bir ayar " +
                "sayfasına gitmeniz gerekmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Sildiğiniz bir kaydın adını yeniden kullanabiliyorsunuz",
                "Bir proje kategorisini, bildirim tercihini ya da hibe başvurusu bütçe kalemini " +
                "sildikten sonra aynı adla yenisini oluşturmak istediğinizde \"bu kayıt zaten var\" " +
                "hatası alıyordunuz — oysa eski kayıt ekranlarınızda görünmüyordu bile. Silinen " +
                "kayıtlar artık adın üzerinde yer tutmuyor; sildiğiniz bir adı veya kodu doğrudan " +
                "yeniden kullanabiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Hibe ekranlarında evrak, itiraz ve rapor ekleyebiliyorsunuz",
                "Hibe başvurunuzun ekranlarında ekleme düğmeleri işlemiyordu: küçük pencere " +
                "açılıyor, adı yazıp Tamam'a bastığınızda hiçbir şey olmuyordu — ekranda bir " +
                "hata da çıkmadığı için kaydedildiğini sanıyordunuz. Başvuru Sihirbazı'ndan " +
                "açtığınız \"Evrak Takibi\" ekranında evrak ekleme ve revizyon isteme, " +
                "Başvurularım'dan açtığınız \"Red ve İtiraz\" ekranında gerekçe maddesi ve " +
                "görüş girme, \"Uygulama ve Tahsilat\" ekranında rapor ve bölüm ekleme " +
                "düğmelerinin hepsi artık çalışıyor. Durum seçtiğiniz yerler de düzeldi: " +
                "eskiden karşınıza boş bir yazı kutusu çıkıyordu, şimdi seçeneklerin listesi " +
                "açılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Davet bağlantısıyla hesap açarken onay kutuları artık takılmıyor",
                "Davet bağlantısıyla açılan hizmet protokolü sayfasında protokolü ve KVKK " +
                "taahhütlerini onaylayan iki kutuyu işaretleseniz bile form gönderilmiyor, " +
                "kutuların altında \"kabul etmeden devam edilemez\" uyarısı kalıyordu. Bu yüzden " +
                "davetle gelen müşteriler hesaplarını açamıyordu. Onay kutuları artık doğru " +
                "çalışıyor; işaretleyip devam ettiğinizde hesabınız açılıyor. Şifreniz kurallara " +
                "uymadığı için sayfa geri dönerse işaretleriniz korunuyor, belgeyi baştan sonuna " +
                "yeniden okumanız gerekmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Aynı e-posta adresiyle ikinci hesap açılamıyor",
                "Daha önce kullanılmış bir e-posta adresiyle yeniden başvurulduğunda hiçbir uyarı " +
                "çıkmadan ikinci bir hesap açılabiliyordu; aynı adrese bağlı iki hesap, giriş " +
                "yaparken hangisine düştüğünüzü belirsiz bırakıyordu. Artık başvuru formunda " +
                "adresiniz zaten bir hesaba bağlıysa ya da aynı adresle işlemdeki bir başvurunuz " +
                "varsa bunu hemen görüyorsunuz; hesabınız varsa oradan giriş yapabilir ya da " +
                "şifrenizi sıfırlayabilirsiniz. Sonuçsuz kapanan ya da reddedilen bir başvurunun " +
                "ardından aynı adresle yeniden başvurabiliyorsunuz. Açılmış hesaplarınız bu " +
                "değişiklikten etkilenmiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Bildirimler, görev listesi, belgeler ve finans toplamları daha hızlı geliyor",
                "Kayıt sayısı arttıkça bazı ekranların açılması yavaşlıyordu. Bildirim zili ve " +
                "bildirim listesi, görev konsolu (size atananlar ve yaklaşan teslim tarihleri), " +
                "proje belge listesi ve finans ekranındaki gelir, gider, fatura ve kasa toplamları " +
                "belirgin biçimde hızlandı. Ekranların görünümünde bir değişiklik yok; yalnızca " +
                "bekleme süresi kısaldı.")
        ),

        new ReleaseNote(
            version: "2026.09.06",
            date: "6 Eylül 2026",
            title: "Proje finansı tek ekranda, hibe süreci baştan sona, görevler ekip dışına açık",

            // ── Finans ───────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Finansa dair her şey menüde tek başlık altında",
                "Kasa, kur ve finans ekranları \"Finans\" başlığındaydı; proje bütçesi, cari ekstre, " +
                "mizan ve yıl sonu değerleme ise ayrı bir \"Raporlar & Analiz\" başlığında duruyordu — " +
                "bir rakamı ararken iki ayrı yere bakmanız gerekiyordu. Hepsi artık \"Finans & Bütçe\" " +
                "başlığı altında: günlük ekranlar üstte, dört rapor da içindeki \"Raporlar\" grubunda. " +
                "Efor, personel ve müşteri kârlılığını gösteren \"Özet Raporlar\" ise içeriğine uygun " +
                "olarak \"İş Yönetimi\" başlığına taşındı. Menüyü kendinize göre düzenlediyseniz " +
                "düzeniniz korunuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projenin bütün finansı tek ekranda toplandı",
                "Bütçe, gelir-gider ve faturalar ayrı ayrı ekranlarda duruyordu; hangi rakamın hangi " +
                "projeye ait olduğunu her seferinde yeniden süzmeniz gerekiyordu. Finans ekranında " +
                "artık önce projeyi seçiyorsunuz, sekmeler o projenin bütçesini, kayıtlarını ve " +
                "faturalarını gösteriyor. Sekmeler projenin türüne göre değişiyor: hibe projesinde " +
                "fonlama dilimleri, kurumsal projede kâr-zarar öne çıkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütçenizi kalemlere ayırıp gerçekleşmeyi kalem kalem izliyorsunuz",
                "Projeye \"Personel\", \"Hizmet alımı\", \"Ekipman\" gibi bütçe kalemleri tanımlıyor, " +
                "her gider ve geliri bir kaleme yazıyorsunuz. Kalemin ne kadarının harcandığını, ne " +
                "kadarının kaldığını ve yüzde kaçının kullanıldığını tek tabloda görüyorsunuz. Kalem " +
                "tanımlı bir projede kayıt açarken kalem seçimi zorunlu oluyor, böylece hiçbir harcama " +
                "sınıflandırılmadan kalmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Fonlama dilimleri, kesintiler ve bütçe revizyonları kayıt altında",
                "Destek ödemesini dilim dilim planlıyor, geldiğinde tahsilatı işliyorsunuz; hangi " +
                "dilimin ne kadarının geldiğini ve ne kadarının beklendiğini ekranda görüyorsunuz. " +
                "Fon veren bir kesinti uyguladığında kesintiyi gerekçesiyle kaydediyor, kesintiyi ister " +
                "bütçeye işliyor ister \"finanse edilmeyen\" olarak kapatıyorsunuz. Bütçe kalemlerinin " +
                "tutarını değiştirdiğinizde önceki ve yeni tutar gerekçesiyle birlikte revizyon " +
                "geçmişine yazılıyor — \"bu kalem neden değişti\" sorusunun cevabı kaybolmuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevlere bütçe ayırıp harcamayı görev bazında karşılaştırıyorsunuz",
                "Bir görevi bütçe kalemine bağlayıp o göreve ayırdığınız tutarı yazabiliyorsunuz. " +
                "Aynı kalemdeki görev bütçelerinin toplamı kalemi aşarsa kayıt kabul edilmiyor, " +
                "böylece aynı para iki işe birden ayrılmıyor. Proje ekranına eklenen \"Finans\" " +
                "sekmesinde hangi göreve ne kadar ayrıldığını ve o görevde ne kadar harcandığını " +
                "yan yana görüyorsunuz; görev detayının Finans sekmesinde de görevin kendi bütçesi, " +
                "gerçekleşeni ve kalanı çıkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Döviz bütçeli projede üç rakamı birden görüyorsunuz",
                "Hibe bütçeniz euro, harcamanız TL olduğunda hangi kurun geçerli olacağı hep tartışma " +
                "konusuydu. Artık projede kur politikasını siz belirliyorsunuz: harcama günündeki kur, " +
                "dilimin geldiği gündeki kur, ay başındaki kur ya da sözleşmedeki sabit kur. Her kayıt " +
                "işlem para biriminde, TL karşılığıyla ve donör para birimiyle birlikte saklanıyor; " +
                "hangi kurun kullanıldığı kayıtta yazıyor. Kur bulunamazsa uydurma bir rakam " +
                "gösterilmiyor, \"kur yok\" uyarısı çıkıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Bütçe rakamı artık her ekranda aynı",
                "Projenin bütçesi baktığınız ekrana göre değişebiliyordu: proje ekranındaki \"Bütçe " +
                "Durumu\" penceresi ve Proje Bütçesi raporu projeye girdiğiniz toplam tutarı " +
                "gösterirken, Finans ekranı bütçe kalemlerinin güncel toplamını gösteriyordu. Kalem " +
                "tanımladığınız ya da bütçe revizyonu yaptığınız anda aynı proje için iki farklı " +
                "rakam görüyordunuz. Artık hepsi tek hesaptan besleniyor: yürürlükteki onaylanan " +
                "bütçe, harcanan, gelen para ve kalan tutar nereye bakarsanız bakın aynı. \"Bütçe " +
                "Durumu\" penceresi de Finans ekranıyla aynı altı rakamı gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Projeden bütçe, finans ve belge ekranlarına tek tıkla geçiyorsunuz",
                "Bir projenin parasal ekranlarına ulaşmak için farklı yerleri hatırlamanız " +
                "gerekiyordu. Artık hem proje listesindeki her projenin yanındaki menüden hem de " +
                "proje ekranındaki Bütçe kutucuğundan o projenin bütçe kalemlerine, Finans " +
                "ekranına ve belgelerine doğrudan gidiyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Gider veya geliri düzenlediğinizde görev bağı artık silinmiyor",
                "Bir göreve bağlı gider ya da gelir kaydını açıp herhangi bir alanını değiştirip " +
                "kaydettiğinizde görev bağı sessizce siliniyordu; kayıt görevin Finans sekmesinden " +
                "kayboluyor, görev bazlı raporlar eksik çıkıyordu. Düzenleme ekranı artık görev " +
                "bilgisini koruyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Belge açığını finans ekranından görüyorsunuz",
                "Finans ekranına \"Belgeler\" sekmesi eklendi. Kaç harcamanın belgesi eksik, bu " +
                "harcamaların hangi bütçe kalemlerine yazıldığı ve kaç belgenin henüz bir harcamaya " +
                "bağlanmadığı tek bakışta görünüyor. Aynı sekmede kurumun istediği belge listesinin " +
                "yüzde kaçının tamamlandığı ve teslim paketinizin dışa aktarılmaya hazır olup " +
                "olmadığı da yazıyor — teslimi bloke eden bir eksik varsa orada uyarı çıkıyor. " +
                "Belgeleriniz yine Dokümanlar modülünde duruyor; bu sekme onları finans gözüyle " +
                "özetliyor ve tek tıkla ilgili ekrana götürüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Belge eşleştirirken hangi kalemin belgeleneceğini görüyorsunuz",
                "Harcama-belge eşleştirme ekranında bir aday belgeyi bağlamadan önce \"bağlanınca " +
                "hangi bütçe kalemi belgeli olur\" bilgisi kartın üzerinde yazıyor. Harcamalar " +
                "listesinde de her satırın kalemi görünüyor, böylece hangi kalemin açığını " +
                "kapattığınızı kaybetmiyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Tüm projelerinizin finansını tek tabloda karşılaştırıyorsunuz",
                "Finans ekranında proje seçicideki \"Tüm projeler\" seçeneği artık boş bir sayfa değil: " +
                "bütün projelerinizin onaylanan bütçesi, harcaması ve gelen parası üstte tek şeritte " +
                "toplanıyor, altında proje başına bir satır açılıyor. Satırlar riske göre sıralı — nakit " +
                "riski taşıyan proje en üstte, sonra bütçesini aşan, sonra kesinti itirazı olan. Farklı " +
                "para birimindeki projeler tek rakama zorlanmıyor; şerit \"karışık para birimi\" diyor. " +
                "Bütçesi ve kaydı olmayan projeler tabloyu şişirmiyor, sayısı ekranda yazıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bütçe kalemlerini görev kırılımıyla okuyorsunuz",
                "\"Bütçe kalemleri\" sekmesine üç görünümlü bir anahtar eklendi: kalem listesi, kalem → " +
                "görev ve görev → kalem. Hangi kalemin ne kadarının hangi göreve planlandığını, ne " +
                "kadarının henüz dağıtılmadığını ve o görevde ne kadar harcandığını aynı tabloda " +
                "görüyorsunuz. Göreve bağlanmamış harcamalar hata sayılmıyor — bordro, kira gibi giderler " +
                "kendi satırında duruyor. Görünüm adresle taşınıyor; bağlantıyı paylaştığınızda karşı " +
                "taraf aynı kırılımı açıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projenin finans kurulumunu sihirbazla yapıyorsunuz",
                "\"Bütçe kalemleri\" sekmesindeki \"Bağlamı kur\" düğmesi projenin finans şablonunu, " +
                "açılacak sekmeleri ve şablonun önerdiği kalem listesini tek ekranda gösteriyor. Önerilen " +
                "kalemler adıyla gelir, tutarları sıfırdır — rakamı siz yazarsınız, sistem uydurmaz. Kalem " +
                "kodlarından biri projede zaten varsa ya da listede iki kez geçiyorsa hiçbir kalem " +
                "eklenmez ve hepsi tek mesajda söylenir; yarım kurulum kalmaz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kesintiyi kalemlere dağıtıp yeni bütçe revizyonu üretiyorsunuz",
                "Fon verenin uyguladığı kesintiyi kaydettikten sonra iki seçenek çıkıyor: \"Bütçeyi " +
                "revize et\" ya da \"Açık bırak\". Revize ederken her kalemden ne kadar düşüleceğini " +
                "yazıyorsunuz, yeni tutar ve \"dağıtılmayan kalan\" sayacı anında hesaplanıyor; tamamını " +
                "dağıtmak zorunlu değil, kalan kısım bütçede açık olarak durur. Bir kalemin aktarım payı " +
                "sınırı aşılırsa uyarı çıkar, kayıt engellenmez. Sonuç yeni bir revizyon olarak geçmişe " +
                "yazılır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe projelerinde Donör ve raporlama sekmesi açıldı",
                "Hibe şablonlu projelerde Finans ekranına \"Donör\" sekmesi geldi. Donör para biriminde " +
                "gelir, gider ve net tutar üstte; kur bilgisi eksik olduğu için donör karşılığı " +
                "hesaplanamayan kayıt sayısı yanında. Kalem tablosunda her kalemin aktarım payı yüzdesi ve " +
                "tutar karşılığı yazıyor. Uygunluk denetimi üç sayılabilir bulgu veriyor: belgesiz " +
                "harcama, donör kuru hesaplanamayan kayıt ve proje tarih aralığı dışındaki kayıt. Rapor " +
                "dönemleri de paket, dönem, ek sayısı ve durumuyla listeleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "\"Masraf Yakala\" ekranı artık gerçekten kaydediyor",
                "Giderler ekranındaki \"Masraf Yakala\" düğmesiyle açılan saha girişi \"Masraf " +
                "kaydedildi\" diyor ama hiçbir kayıt oluşturmuyordu. Artık gerçek gider kaydı açıyor; " +
                "forma proje, bütçe kalemi ve kasa seçimi eklendi. Bağlantı yokken girdiğiniz kayıt " +
                "cihazda bekler, bağlantı gelince kendiliğinden gönderilir; başlıkta \"Çevrimdışı\" " +
                "rozeti ve kaç kaydın beklediği görünür. Bekleyen kayıt \"kaydedildi\" sayılmaz, " +
                "gönderilene kadar listede kalır. Fişin fotoğrafı çevrimdışı kuyruğa alınmaz; belgeyi " +
                "sonra eşleştirme ekranından bağlarsınız."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Fatura kalemlerinde ondalıklı miktar ve birim fiyat artık doğru hesaplanıyor",
                "Fatura kalemine ondalıklı bir miktar ya da birim fiyat girildiğinde (örneğin 2,5 adet × " +
                "1.234,56 ₺) tutar bin kat büyüyor, 3.703,68 yerine 3.703.680 yazıyordu; hata sessizdi, " +
                "uyarı çıkmıyordu. Düzeltildi. Daha önce ondalıklı kalemle kaydettiğiniz bir fatura varsa " +
                "tutarını bir kez kontrol etmenizi öneririz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kur değerleme detayında satırlar görünüyor",
                "Kur değerlemesini çalıştıran kişi satırları görüyordu; kaydı daha sonra açan ise boş bir " +
                "tablo ve altında dolu bir toplam buluyordu. Detay artık her açılışta hesap hesap " +
                "satırları gösteriyor, toplam satırlarla tutuyor. Değerleme sonucunda hangi hesabın ne " +
                "kadar fark ürettiğini yeniden görebiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kur, girdiğiniz hane sayısıyla görünüyor",
                "Kurlar altı ondalık haneye kadar saklanıyor ama kur listesinde, kur köprüsünde ve " +
                "değerleme detayında dört haneye yuvarlanarak gösteriliyordu: 34,215678 olarak " +
                "girdiğiniz kur ekranda 34,2157 çıkıyor, kaydınızı olduğu gibi bulamıyordunuz. " +
                "Kayıt her zaman doğruydu, kırpan yalnızca gösterimdi. Artık kur girdiğiniz hâliyle " +
                "görünüyor; gereksiz sıfır da eklenmiyor, 34,5 kuru 34,5000 diye yazılmıyor."),

            // ── Hibe: çağrılar ve uygunluk ────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Açık hibe çağrılarının tamamını görüyorsunuz",
                "Hibeler ekranında şimdiye kadar yalnız firma profilinize yeterince uyan çağrılar " +
                "listeleniyordu; uyum puanı tutmayan bir çağrı hiç görünmediği için varlığından " +
                "haberiniz olmuyordu. Artık yayına alınan bütün açık çağrılar \"Diğer Açık Çağrılar\" " +
                "başlığı altında listeleniyor ve hepsine doğrudan başvurabiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Size uygun çağrılar aynı sayfada ayrı duruyor",
                "Firma profiliniz ve proje geçmişinizle yüksek uyum gösteren çağrılar sayfanın üstünde " +
                "\"Size Önerilen Çağrılar\" başlığında ayrı kalmaya devam ediyor; size özel gönderilen " +
                "çağrılar da burada çıkıyor. Her kartta o çağrı için uyum puanınızı görüyorsunuz, " +
                "böylece listenin tamamına bakarken önceliğinizi kaybetmiyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Erasmus+ gençlik programları hibe listenizde",
                "Erasmus+ gençlik alanının beş programı katalogda tanımlandı: Gençlik Değişimleri " +
                "(KA152), Gençlik Çalışanlarının Hareketliliği (KA153), Gençlik Katılımı (KA154), " +
                "Küçük Ölçekli Ortaklıklar (KA210) ve İşbirliği Ortaklıkları (KA220). Her programın " +
                "açıklamasında hedef kitlesi, kimlerin başvurabileceği ve götürü hibe kademeleri yazıyor. " +
                "KA152, KA153 ve KA154 için 1 Ekim 2026 başvuru dönemi açık ve şimdiden listenizde " +
                "görünüyor; KA210 ile KA220 ise 2027 başvuru takvimi açıklandığında listenize düşecek."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Dernek, vakıf ve kulüpler kendi profil formunu dolduruyor",
                "Hibe ekranındaki kurum profili yalnız şirketlere göre kurulmuştu: dernek ya da " +
                "vakıfsanız firma ölçeği, ciro ve teknoloji hazırlık seviyesi gibi sizde karşılığı " +
                "olmayan alanlarla karşılaşıyordunuz. Profilin başında artık kurum türünüzü " +
                "seçiyorsunuz — şirket, dernek, kulüp, vakıf ya da federasyon — ve form ona göre " +
                "değişiyor. Sivil toplum kuruluşlarına kayıt (DERBİS) veya vakıf sicil numarası, " +
                "vergi kimlik numarası ve vergi dairesi soruluyor; profesyonel ekibinizin ve bugüne " +
                "dek yürüttüğünüz projelerin sayısını tek tek yazmak yerine aralık seçerek " +
                "belirtiyorsunuz. Çalışma alanınızı ise eğitimden çevreye, insan haklarından afet " +
                "yönetimine 14 tematik başlıktan işaretliyorsunuz ve çağrı eşleştirmesi bu " +
                "başlıklar üzerinden yapılıyor. Kurum türünü değiştirdiğinizde diğer türe ait " +
                "alanlar profilinizden kalkıyor; profil doluluk oranınız da kurum türünüze uygun " +
                "alanlar üzerinden hesaplanıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bir hibeye uygun olup olmadığınızı şart şart görüyorsunuz",
                "Hibe detayında programın uygunluk şartları tek tek listeleniyor ve her şartın " +
                "yanında sizin durumunuz yazıyor: sağlıyorsunuz, sağlamıyorsunuz ya da bilgi eksik. " +
                "Eksik bilgi artık \"uygun değilsiniz\" demek değil — firma profilinizi " +
                "tamamladığınızda o şart ölçülebilir hâle geliyor. Uyum puanınızın hangi başlıktan " +
                "kaç puan aldığı da aynı ekranda kırılımıyla duruyor, böylece puanı yükseltmek için " +
                "neye bakmanız gerektiğini görüyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Alacağınız desteği başvuru dosyası hazırlamadan hesaplıyorsunuz",
                "Hibe detayındaki bütçe hesaplayıcıya kalem kalem bütçenizi giriyorsunuz; program " +
                "her kalem için tanımladığı destek oranını uygulayıp tahmini destek tutarını ve " +
                "sizin payınıza düşeni gösteriyor. Program üst limiti devreye girdiğinde bunu " +
                "ayrıca belirtiyor. Aynı sayfada başvurunun süreç adımlarını ve istenen evrak " +
                "listesini de görüyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Açık hibeler listesinde giderebileceğiniz eksikleri ayırıyorsunuz",
                "Tüm açık hibeler listesinde her satırda uygunluk durumunuz, uyum puanınız, destek " +
                "üst limiti ve son başvuruya kalan gün yan yana duruyor. \"Sadece giderilebilir " +
                "eksikleri göster\" süzgeciyle şu an şartını karşılamadığınız ama tamamlayabileceğiniz " +
                "çağrıları ayırıyor, ilgilendiğiniz çağrıları takibe alıp listenizde tutuyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Uygun çağrı çıkmadığında ekranın altı boşuna \"yükleniyor\" görünmüyor",
                "Hibeler ekranında size uygun açık çağrı bulunmadığında sayfanın alt kısmı gri " +
                "yükleniyor kutularını göstermeye devam ediyor, \"Şu an size uygun açık çağrı yok\" " +
                "açıklaması bu kutuların arasında kayboluyordu. Liste boş döndüğünde artık yükleme " +
                "görüntüsü kapanıyor ve doğrudan açıklamayı görüyorsunuz. Aynı durum hibe " +
                "modülündeki bütün listelerde giderildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "\"Yaklaşan son tarihler\" şeridinde çağrı adları üst üste binmiyor",
                "Son başvuru tarihi birbirine yakın olan ya da aynı güne düşen çağrıların adları " +
                "zaman şeridinde iç içe geçip okunamaz hâle geliyordu. Başlıklar artık birbirine " +
                "değmeyecek şekilde aralanıyor, tarayıcı penceresini daralttığınızda da yeniden " +
                "yerleşiyor."),

            // ── Hibe: başvuru süreci ──────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibeye \"İlgileniyorum\" diyorsunuz, süreci birlikte başlatıyoruz",
                "Hibe detayındaki \"Başvuru Aç\" düğmesi yerini \"İlgileniyorum\"a bıraktı. Talebinizi " +
                "kısa bir notla bırakıyorsunuz; danışmanlarımız değerlendirip sizinle irtibata geçiyor ve " +
                "uygun görülürse başvuru sürecini birlikte başlatıyoruz — başvurunuz o an açılıyor ve " +
                "\"Başvurularım\" ekranınızda beliriyor. Uygun bulunmayan talepte gerekçesini yazılı " +
                "olarak alıyorsunuz; gerekçe hem bildirim olarak geliyor hem de çağrı sayfasında " +
                "duruyor. Durumunuzu değişirse aynı çağrıya yeniden ilgi bildirebiliyorsunuz. " +
                "Bıraktığınız talepleri \"Başvurularım\" ekranındaki \"İlgi Taleplerim\" listesinden " +
                "izliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Başvuru formunu danışmanınızla aynı anda dolduruyorsunuz",
                "Hibe başvurusu artık adım adım ilerleyen bir formda hazırlanıyor: firma bilgileri, proje " +
                "özeti, bütçe ve gönderim. Danışmanınız aynı anda aynı formda çalışabiliyor; kimin hangi " +
                "alanda olduğunu görüyorsunuz. Aynı alanı ikiniz birden yazamıyorsunuz — girdiğiniz alan " +
                "size ayrılıyor, iki dakika dokunmazsanız serbest kalıyor. Yazdıklarınız kendiliğinden " +
                "kaydediliyor. Bütçe adımında girdiğiniz tutarlara destek oranı ve üst limitler " +
                "anında uygulanıyor; alacağınız desteği ve kendi payınızı yazarken görüyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Evrak listesi çağrıdan otomatik oluşuyor, kim ne yükleyecek belli",
                "Başvurduğunuz çağrının istediği belgeler kontrol listesine kendiliğinden geliyor. Her " +
                "satırda belgenin zorunlu mu koşullu mu olduğu, kimin yükleyeceği ve son durumu yazıyor. " +
                "Yüklediğiniz her dosya yeni bir sürüm olarak saklanıyor — eski sürümler silinmiyor, " +
                "kimin ne zaman yüklediği listede duruyor. Danışmanınız belgeyi onaylıyor ya da gerekçesini " +
                "yazarak revizyon istiyor; düzeltilmiş dosyayı yüklediğinizde eski gerekçe ekrandan " +
                "kalkıyor. Onaylanan belgeler tek tuşla, kurumun beklediği sırayla adlandırılmış tek bir " +
                "zip dosyasında toplanıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "\"Başvurularım\" ekranı sıradaki işin kimde olduğunu söylüyor",
                "Tüm hibe başvurularınız tek listede: hangi aşamada, ne kadar tutarında, son başvuruya kaç " +
                "gün kaldı. En önemlisi her satırda sıradaki işin kimde olduğu yazıyor — sizde bekleyen " +
                "işler ayrıca vurgulanıyor ve doğrudan yapılacak yere götürüyor. Üstteki özet açık " +
                "başvurularınızı, onaylananları, sizden bekleneni, bugüne kadar tahsil edilen tutarı ve " +
                "en yakın son başvuru tarihini gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Red kararında gerekçeleri madde madde ve danışman görüşüyle görüyorsunuz",
                "Başvurunuz reddedildiğinde kurumun karar yazısındaki her gerekçe ayrı bir madde olarak " +
                "listeleniyor; kurumun kendi ifadesi alıntı olarak duruyor. Danışmanınız her maddeye " +
                "görüşünü yazıyor: bu maddeye itiraz edilebilir mi, yoksa kurum haklı mı. İtiraz " +
                "süresinin ne kadar kaldığını ekranın üstünde gün gün görüyorsunuz. İtiraza konu edilen " +
                "maddeler itiraz dosyasını oluşturuyor; hiçbir madde itiraza konu değilse dosya boş " +
                "gönderilmiyor. Reddedilen başvuru, itiraz süresi dolana kadar açık başvurularınız " +
                "arasında kalıyor. Aynı programın açık bir sonraki çağrısı varsa \"bir daha denemek " +
                "için\" bölümünden doğrudan ulaşabiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Onaylanan hibede raporları ve tahsilatı tek zincirde izliyorsunuz",
                "Desteğiniz onaylandıktan sonra rapor takvimi ve ödeme dilimleri aynı ekranda, birbirine " +
                "bağlı halkalar hâlinde duruyor: hangi raporun hangi ödemeyi açtığı görünüyor ve raporu " +
                "onaylanmamış bir dilim tahsil edilmiş gösterilemiyor. Raporun alt bölümleri (teknik, " +
                "mali, çizelge, mali müşavir onayı) ayrı ayrı işaretleniyor. Proje bütçeniz kalem kalem " +
                "onaylı / harcanan / kalan olarak izleniyor; bir kalem sınıra yaklaştığında uyarı " +
                "çıkıyor. Yaklaşan rapor teslimleri ve beklenen tahsilatlar tarih sırasıyla listeleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Onaylanan hibeniz projeye bağlanıyor",
                "Sözleşme imzalandıktan sonra hibe, projelerinizin arasında yerini alıyor: bütçe " +
                "kalemleriniz proje bütçesine, planladığınız aşamalar göreve, ödeme dilimleri projenin " +
                "gelir planına işleniyor. Başvurunuz kapanmıyor — projeyle bağlı kalıyor, evraklarınız " +
                "ve yazışmalarınız yerinde duruyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hibe sürecindeki her adım size bildiriliyor",
                "Danışmanınız bir evrakta revizyon istediğinde, başvurunuz yeni bir aşamaya " +
                "geçtiğinde ve kurum kararını girdiğinde bildirim alıyorsunuz. Tarihe bağlı iki " +
                "hatırlatma da otomatik: zorunlu evrak eksikken son başvuruya 7, 3 ve 1 gün kala, " +
                "rapor teslimine ise 30, 14 ve 3 gün kala. Programınıza uygun yeni bir çağrı " +
                "yayına alındığında da haberiniz oluyor. Bildirim tercihlerinizi kapatabilirsiniz — " +
                "tek istisna kurum kararı ve onunla gelen itiraz süresi: kaçırılması doğrudan " +
                "itiraz hakkınızı kaybettirdiği için o bildirim kapatılamıyor."),

            // ── Görev paylaşımı ───────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Bir görevi ekibinizde olmayan kişiye açabiliyorsunuz",
                "Taşeron, tasarımcı, danışman ya da müşteriniz — göreve dahil etmek istediğiniz kişinin " +
                "artık hesap açmasına ya da ekibinize katılmasına gerek yok. Görev detayındaki " +
                "\"Dış Paylaşım\" bölümünden kişiye özel bir bağlantı üretiyorsunuz; o kişi bağlantıyla " +
                "görevi ve alt görevlerini görüyor, yorum yazıyor, dosya yükleyip indirebiliyor. " +
                "Yorumları ve dosyaları görevin içine düşüyor, ekibiniz bildirim alıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Paylaşımda neyi açacağınıza siz karar veriyorsunuz",
                "Bağlantıyı üretirken yorum yazma, dosya yükleme ve dosya indirme yetkilerini tek tek " +
                "açıp kapatabiliyor, kaç gün geçerli olacağını belirliyorsunuz. Süresi dolan bağlantı " +
                "kendiliğinden kapanır; dilediğiniz an elle de iptal edebilirsiniz. Her erişim " +
                "kaydedilir, kaç kez bakıldığını ve kaç dosya yüklendiğini listede görürsünüz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Ekip içi yazışmanız dışarı çıkmaz",
                "Paylaşım bağlantısını açan kişi yalnız kendisiyle kurulan yazışmayı görür — ekibinizin " +
                "görev üzerinde kendi arasında yazdıkları ona gösterilmez. Dosyalarda da aynı kural " +
                "geçerli: bir dosya, siz \"dış paylaşımda görünsün\" demedikçe dışarıdan erişilemez."),

            // ── Mobil ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Projeler telefonda çok daha az kaydırma istiyor",
                "Proje listesi ekranında üstteki başlık bloğu ekranın yarısını kaplıyordu; aynı bilgiyi " +
                "iki kez gösteren satırlar kaldırıldı ve sıralama kutusu filtre şeridinin yanına alındı. " +
                "İlk proje kartı artık ekranın çok daha yukarısında başlıyor, araç çubuğu tek satıra indi. " +
                "Bilgisayarda görünüm aynı kaldı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevler ekranı telefonda tek satıra indi, ekleme düğmesi parmağın altına geldi",
                "Görevler ekranında üstteki blok telefonda üç satır kaplıyor, arama kutusunu ve " +
                "sayaçları aşağı itiyordu. Başlık, arama ve \"⋯\" menüsü artık tek satırda duruyor; " +
                "\"Yeni Görev\" düğmesi sağ alt köşedeki yuvarlak + düğmesine taşındı, yani tek elle " +
                "kullanırken parmağınızın zaten olduğu yere. Kanban'daki \"Grupla\" seçimi de " +
                "\"Filtreler\" düğmesinin içine girdi. Görev listesi bu sayede ekranın belirgin " +
                "biçimde yukarısından başlıyor. Bilgisayarda görünüm aynı kaldı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Mobilde giriş sırasında çıkan hata giderildi",
                "Telefondan giriş yaparken zaman zaman \"Hata! Sayfa işlenirken sunucu tarafında " +
                "beklenmedik bir hata oluştu\" ekranı çıkıyordu. Giriş sayfası artık çevrimdışı " +
                "önbelleğe alınmıyor; giriş her seferinde doğrudan sunucudan geliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Sekmeler ve sürüklenebilir öğeler tek tıklamayla açılıyor",
                "Görev detayındaki sekmeler (Genel · Alt Görevler · Dosyalar), takvimdeki etkinlik " +
                "çubukları, belge satırları ve form oluşturucudaki soru kartları bazen ilk tıklamada " +
                "tepki vermiyordu — fare azıcık kaydığında tıklama sürüklemeye dönüşüyordu. Hepsi " +
                "artık ilk tıklamada çalışıyor. Form oluşturucuda kartlar yalnız soldaki tutamaçtan " +
                "sürükleniyor, böylece kart içindeki metni fareyle seçebiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Genel Bakış telefonda ekranın tepesinden başlıyor",
                "Genel Bakış'ta üst barda zaten yazan sayfa adı bir kez daha başlık olarak " +
                "tekrarlanıyor, altındaki boş şeritle birlikte ekranın üst üçte birini kaplıyordu — " +
                "kartları görmek için kaydırmanız gerekiyordu. Telefonda bu başlık kaldırıldı; özet " +
                "kartları üst barın hemen altından başlıyor. Görünüm ve dönem seçicileri kartların " +
                "hemen altında, yan yana duruyor. Bilgisayarda görünüm aynı kaldı."),

            // ── Paket ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Paketinizde kapalı olan özellikleri menüden görebiliyorsunuz",
                "Menünün altında \"Kilitli özellikler\" kısayolu çıkıyor; oradan paketinizde kapalı olan " +
                "yeteneklerin listesine ulaşıyorsunuz. Daha önce kapalı bir modül menüde hiç görünmediği " +
                "için neyi kaçırdığınızı fark etmiyordunuz. Kısayol yalnız gerçekten kapalı bir özelliğiniz " +
                "varsa çıkar — her şeyi kapsayan pakette hiç görünmez."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Hizmet protokolünüz artık \"Paketim\" ekranında duruyor",
                "Kurumunuzun onayladığı hizmet protokolüne ulaşmak için elinizdeki dosyayı ya da " +
                "e-postayı aramanız gerekiyordu. Protokolün tam metni artık \"Paketim\" ekranında: " +
                "hangi paketi, hangi bedelle ve hangi tarihler arasında kapsadığını, protokolü kimin " +
                "hangi tarihte onayladığını ve belgenin doğrulama kodunu tek yerden görüyorsunuz. " +
                "Metni yazdırabilir veya PDF olarak kaydedebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Faturalarınızı görüyor, ödemenizi dekontuyla bildiriyorsunuz",
                "Size kesilen faturaların tutarını, vadesini ve kalan bakiyesini öğrenmek için bizimle " +
                "yazışmanız gerekiyordu. \"Paketim\" ekranındaki \"Faturalarım\" bölümünde hepsi " +
                "listeleniyor, fatura belgesini oradan indiriyorsunuz. Ödemenizi yaptığınızda tarihini, " +
                "tutarını ve dekontunuzu aynı ekrandan bildirebiliyorsunuz; bildiriminiz ekibimiz " +
                "tarafından kontrol edildikten sonra faturaya işleniyor. Vadesi geçen faturalar ayrıca " +
                "işaretleniyor, böylece gözden kaçmıyor."),

            // ── Takvim ────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Google ve Outlook takvim bağlantısı gerçekten çalışıyor",
                "\"Google bağla\" / \"Outlook bağla\" düğmeleri sizi sağlayıcının kendi izin ekranına " +
                "değil bir deneme sayfasına götürüyordu: hesap bağlı görünüyor, ama bağlı takvimden " +
                "hiçbir etkinlik gelmiyordu. Düğmeler artık gerçek izin ekranını açıyor. Ayrıca " +
                "gönderilen etkinlikler dış takvime saat farkı kadar kaymış işleniyordu (Türkiye'de " +
                "üç saat); saatler artık her iki yönde de doğru taşınıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Takvim sol menüde kendi başına duruyor",
                "Takvim, görev görünüşlerini toplayan \"Panolar\" grubunun içindeydi: kendi ekranı, " +
                "kendi hatırlatmaları ve Google/Outlook bağlantısı olmasına rağmen açmak için önce " +
                "o grubu açmanız gerekiyordu. Artık sol menüde doğrudan kendi satırında — tek tıkla " +
                "geliyor. Takvimi eskiden Panolar'ın altında arıyorsanız artık menüde kendi " +
                "başlığıyla duruyor. Ekranın içinde hiçbir şey değişmedi."),

            // ── Genel ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Genel Bakış'ı olduğu gibi kağıda dökebiliyorsunuz",
                "Ekranı yazdırmayı denediğinizde kart düzeni kağıda sığmıyor, kartların ekrana " +
                "sığsın diye kısalttığı listeler de kısalmış hâliyle çıkıyordu; toplantıya " +
                "götürdüğünüz çıktıda satırların bir kısmı eksik oluyordu. Artık üstteki " +
                "\"Yazdır\" düğmesi A4 yatay, üç bölümlük bir rapor üretiyor: sayısal özet ve " +
                "istatistikler, teslimler-proje sağlığı-tıkanan işler, onaylar-gelir/gider-teslim " +
                "yoğunluğu. Listeler kırpılmıyor ve ekranda tek sekmede gördüğünüz " +
                "istatistiklerin beş grubu da basılıyor. Her sayfanın üstünde kurum adı, seçili " +
                "görünüm, dönemin tarih aralığı, yazdıran kişi ve saat yazıyor — tek yaprak " +
                "elden ele dolaşsa da neye ait olduğu belli oluyor. Yetkiniz olmayan kutucuklar " +
                "kağıda da rakam yazmıyor. Telefondan da yazdırabiliyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe ekranları açılırken içerik zıplamıyor",
                "Liste ve sayaç içeren hibe ekranlarında veri gelene kadar boş bir alan duruyor, " +
                "veri gelince de sayfa yerinden oynuyordu. Artık yükleme sırasında satırların ve " +
                "sayıların yerini tutan gri bloklar görünüyor; içerik geldiğinde aynı yere " +
                "yerleşiyor, tıklamak üzere olduğunuz düğme kaymıyor. Sayaçlar da veri gelmeden " +
                "önce \"0\" yazmıyor — boş bir rakam gerçek bir değer sanılabiliyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Başvuru formunda bağlantı koptuğunda ne olduğunu görüyorsunuz",
                "Danışmanınızla birlikte doldurduğunuz formda canlı bağlantı koptuğunda ekranda " +
                "yalnız \"canlı\" işareti kayboluyordu ve neyin çalışmaya devam ettiği belirsizdi. " +
                "Artık açıkça yazıyor: yazdıklarınız kaydedilmeye devam ediyor, üzerinde " +
                "çalıştığınız alanlar size ayrılmış kalıyor; yansımayan tek şey karşı tarafın o " +
                "anki değişiklikleri. Bağlantı gelince ekran kendiliğinden tazeleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev açıklaması kayıtlı olduğu hâlde boş görünmüyor",
                "Bir görevin detayını ikinci kez açtığınızda açıklama alanı boş geliyor, kayıt yerinde " +
                "olduğu hâlde \"kaydedilmemiş\" izlenimi veriyordu. Ayrıca alt görev panelinden \"tam " +
                "ekran aç\" ya da \"görevi çoğalt\" ile başka göreve geçildiğinde önceki görevin metni " +
                "ekranda kalıyor, üzerine yazılıp kaydedilirse yeni görevin açıklamasını eziyordu. İkisi " +
                "de düzeltildi; açıklama her açılışta kayıtlı hâliyle geliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Proje ve hibe ekranlarında tarih alanları kaydedilebiliyor",
                "Proje düzenleme ekranında tarihe hiç dokunmasanız bile kayıt \"«24.07.2025», " +
                "Başlangıç tarihi için geçerli bir değer değil\" hatasıyla düşüyordu — hiçbir " +
                "değişikliği kaydedemiyordunuz. Aynı kusur hibe tarafında da vardı: çağrının açılış " +
                "ve son başvuru tarihi, dilim ve kilometre taşı vadesi, projeye dönüştürmede " +
                "başlangıç-bitiş, kurum profilinde kuruluş tarihi. Hepsi düzeltildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Açıklama alanları tek satırlık kutu olmaktan çıktı",
                "Proje düzenleme, hibe ekleme-düzenleme ve görev düzenleme formlarındaki Açıklama " +
                "alanı çok satırlı olması gerekirken sıradan tek satırlık metin kutusu olarak " +
                "çiziliyordu; uzun bir metni yazarken göremiyordunuz. Bu alanlar artık birkaç satır " +
                "yüksekliğinde açılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Cari yetkisi olmayan kullanıcı da proje açıp düzenleyebiliyor",
                "\"Yeni Proje Ekle\" düğmesi görünüyor ama tıklayınca pencere hiç açılmıyordu; proje " +
                "düzenleme ekranı da aynı şekilde açılmıyordu. Sebebi, formdaki cari listesinin cari " +
                "yetkisi olmayan kullanıcıda pencerenin tamamını düşürmesiydi. Artık yetkiniz yoksa " +
                "cari alanı hiç çizilmiyor ve form normal açılıyor. Ayrıca proje düzenlemede kayıt " +
                "sırasında mevcut cari bağlantısının sessizce silinmesi de giderildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hibe ekranlarında yazılar ve düğmeler okunaklı boyuta geldi",
                "Hibe ekranları yoğun kullanım için sıkışık çizilmişti: yardımcı metinler ve tablo " +
                "hücreleri küçük ve açık gri, düğmeler dardı. Yirmi hibe ekranında gövde yazısı, " +
                "etiketler ve rozet metinleri büyütüldü, ikincil metnin rengi koyulaştırıldı, giriş " +
                "kutuları ve düğmeler dokunmaya elverişli yüksekliğe çıkarıldı, kart içi boşluklar " +
                "açıldı. İçerik ve akış değişmedi; yalnız okunması kolaylaştı."),

            // ── Görev görünümleri ─────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevin içine belge yazıyorsunuz",
                "Göreve şimdiye kadar yalnız dosya ekleyebiliyordunuz; toplantı notunu, teknik " +
                "şartnameyi ya da teslim tutanağını ya ayrı bir dosyada tutuyor ya da açıklama " +
                "alanına sıkıştırıyordunuz. Artık görevin Belge sekmesinde istediğiniz kadar belge " +
                "açıp içine doğrudan yazıyorsunuz — başlık veriyor, biçimlendiriyor, kaydediyorsunuz. " +
                "Listede her belgenin son düzenleyeni ve tarihi görünüyor; sildiğiniz belge geri " +
                "getirilebilir şekilde saklanıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Alt görevlerinizi tablo, kanban ve takvim olarak görüyorsunuz",
                "Bir görevin alt görevleri yalnız kart listesi hâlinde duruyordu; hangisinin terminin " +
                "yaklaştığını ya da kaçının hangi durumda olduğunu görmek için tek tek bakmak " +
                "gerekiyordu. Görev detayına üç yeni sekme geldi: Tablo, alt görevleri kolonlara " +
                "dizip başlığa tıklayarak sıralamanızı sağlıyor (tarihi girilmemiş satırlar hep " +
                "sonda kalıyor); Kanban, alt görevleri duruma göre sütunlara ayırıyor ve kartı başka " +
                "sütuna sürüklediğinizde durum anında kaydediliyor; Takvim, görevin ve alt " +
                "görevlerinin başlangıç ve termin tarihlerini aylık ızgarada gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevler ekranına takvim, gösterge paneli ve dosya galerisi eklendi",
                "Görevler konsolunda Liste, Kanban ve Zaman Çizelgesi vardı; üçü de tek tek görevlere " +
                "bakmak içindi. Üç görünüm daha geldi ve hepsi o an seçili filtreyi izliyor: Takvim, " +
                "görevleri başlangıç ve termin tarihlerine göre aylık olarak yerleştiriyor; Gösterge " +
                "Paneli, seçtiğiniz kapsamın durum, öncelik ve kişi dağılımını grafiklerle ve " +
                "toplam / tamamlanan / gecikmiş sayaçlarıyla özetliyor; Dosya Galerisi ise " +
                "görevlere eklenmiş görselleri tek ızgarada topluyor. Filtreyi değiştirdiğinizde " +
                "üçü de yeni kapsama göre yenileniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Özellik kataloğunda artık yalnız çalışan modüller var",
                "Göreve özellik eklerken çıkan listede, eklediğinizde \"yapım aşamasında\" boş " +
                "ekranıyla karşılaştığınız modüller de duruyordu — Riskler, Onaylar, Otomasyonlar, " +
                "Özel Alanlar, E-postalar, Yapay Zeka ve Gösterge Paneli gibi. Katalog artık yalnız " +
                "gerçekten iş gören modülleri listeliyor. Aynı turda Kontrol Listesi, Geçmiş ve " +
                "Dosya Galerisi sekmeleri kullanıma açıldı. Görev yorumları ayrı bir sekme olmaktan " +
                "çıktı; zaten Genel sekmesinde durdukları yerde duruyorlar. Daha önce bir göreve " +
                "eklediğiniz özellikler silinmedi, yalnız görünmüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Panolar tek ekranda toplandı, hangi sekmelerin duracağına siz karar veriyorsunuz",
                "Kanban'ın menüde ayrı bir sayfası vardı ve Görevler ekranındaki sekmeyle aynı " +
                "panoyu gösteriyordu; ama ikisi filtre çubuğunu paylaşmadığı için birinde " +
                "daralttığınız kapsam diğerine geçmiyor, aynı işi iki yerde yapıyordunuz. " +
                "Menüde artık tek bir \"Panolar\" girişi var; bütün panolar orada, ortak bir " +
                "sekme şeridinde. Görevler, Kart Panosu, Takvim ve Zaman Çizelgesi açık geliyor; " +
                "Gösterge Paneli ile Dosya Galerisi \"＋\" içinde bekliyor. Kullanmadığınız sekmeyi " +
                "✕ ile kapatıyor, \"＋\" ile geri açıyorsunuz. \"＋\" ayrıca kayıtlı görünümlerinizi " +
                "ve tek tek proje panolarını sekme olarak eklemenizi sağlıyor — birkaç projenin " +
                "panosu aynı anda açık durabiliyor. Sekme düzeniniz hesabınızda saklandığı için " +
                "başka bir cihazda açtığınızda aynı düzenle geliyor. \"Kanban\" adı \"Kart Panosu\" " +
                "oldu; kanbanı eski ayrı adresinden açmaya çalışırsanız sizi doğru sekmeye " +
                "yönlendiriyor, kaydettiğiniz bağlantılar boşa düşmüyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Tutar yazarken binlik ve ondalık ayracı kendiliğinden çıkıyor",
                "Gider, gelir, kasa hareketi, fatura, bütçe kalemi, tahsilat, fonlama dilimi ve görev " +
                "bütçesi gibi tutar alanlarında ayraçları elle koymanız gerekmiyor: 1234567 " +
                "yazdığınızda alan yazarken 1.234.567 hâline geliyor, ondalık için virgül " +
                "kullanıyorsunuz. Uzun tutarlarda basamak saymak ya da fazladan yazılmış bir sıfırı " +
                "gözden kaçırmak yok. Kur alanları altı, oran ve miktar alanları iki ondalık hane " +
                "kabul ediyor."),

            // ── Görev finansı ─────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gideri, geliri ve faturayı görevin içinden kesiyorsunuz",
                "Görev detayındaki Finans sekmesi yalnız okunuyordu: göreve ait bir gider ya da " +
                "gelir kaydetmek için Finans modülüne gidip kaydı görevle elle eşleştirmeniz " +
                "gerekiyordu. Sekmenin başlığında artık \"Gider ekle\", \"Gelir ekle\" ve " +
                "\"Fatura ekle\" düğmeleri var; alışık olduğunuz formlar açılıyor ve görevin " +
                "projesi önden seçili geliyor. Kayıt kapanınca sekme kendiliğinden tazeleniyor. " +
                "Her düğme kendi yetkisine bağlı — gider yetkiniz yoksa yalnız o düğme çıkmıyor. " +
                "Faturalar ayrı bir kartta duruyor: tutarları KDV dâhil olduğu için gider ve " +
                "gelir toplamlarına karıştırılmadı, yoksa fatura ödendiğinde aynı para iki kez " +
                "sayılırdı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Görevi bütçe kalemine görevin kendi ekranından bağlıyorsunuz",
                "\"Bütçe bağı\" kartı artık düzenlenebilir: görevin hangi bütçe kalemine ait " +
                "olduğunu ve o görev için ayırdığınız tutarı buradan seçiyorsunuz. Bu iki alan " +
                "daha önce yalnız eski görev penceresinden ayarlanabiliyordu, o pencere de artık " +
                "açılmıyordu; yani kart pratikte hiç dolmuyordu. Kalem listesi finans " +
                "formlarındakiyle aynı. Bütçe görme yetkiniz varsa görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Gidere evrakını bağlayabiliyorsunuz",
                "Finans sekmesindeki gider satırlarında \"Evrak\" düğmesi çıktı; bir gideri, " +
                "Belgeler modülünde duran fatura ya da fişiyle eşleştiriyorsunuz. Kaç evrak bağlı " +
                "olduğu satırda yazıyor. Yükleme buradan yapılmıyor — belge Belgeler modülünde " +
                "yaşamaya devam ediyor, bu ekran yalnız bağı kuruyor; proje ekranındaki " +
                "eşleştirme tezgâhıyla aynı bağ."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görevi kaydetmek bütçe bağını artık silmiyor",
                "Görev detayından yaptığınız her kayıt, görevin bütçe kalemi bağını ve planlanan " +
                "tutarını sessizce siliyordu — ilgisiz bir alanı düzeltip Kaydet'e bassanız bile. " +
                "Hiçbir uyarı çıkmadığı için kaybın fark edilmesi ancak bütçe raporuna " +
                "bakıldığında mümkündü. Düzeltildi. Bütçe kalemine bağladığınız görevler varsa " +
                "bağlarının yerinde olduğunu bir kez kontrol etmenizde fayda var; artık " +
                "görevin kendi Finans sekmesinden yeniden kurabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Göreve özellik eklerken bütün seçenekler tek ekranda görünüyor",
                "Özellik ekleme penceresinde kartlar \"GÖREV & PLANLAMA\", \"GEÇMİŞ & FİNANS\" " +
                "gibi gruplara ayrılmıştı ve aradığınızı bulmak için pencereyi kaydırmanız " +
                "gerekiyordu. Grup başlıkları kalktı, katalog tek liste oldu ve üst şerit " +
                "inceltildi: on iki seçeneğin hepsi hem bilgisayarda hem telefonda kaydırmadan " +
                "sığıyor. Telefonda kart açıklamaları gizleniyor, ekli olan özellikler kartın " +
                "kenarlığından anlaşılıyor. Arama kutusu yerinde duruyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevin dosyaları ve görselleri sekmeyi açar açmaz görünüyor",
                "Görev detayındaki Dosyalar ve Görseller sekmelerinde \"buraya sürükleyin\" kutusu " +
                "en üstte duruyordu; yüklü dosyalar ve görseller onun altında kaldığı için sekmeyi " +
                "açtığınızda ekranda hiçbiri görünmüyor, listeye ulaşmak için her seferinde aşağı " +
                "kaydırmanız gerekiyordu. Kutu listenin altına alındı: sekme açılır açılmaz dosyalar " +
                "ve görseller karşınıza çıkıyor, yükleme yine aynı yerde, sadece listeden sonra.")
        ),

        new ReleaseNote(
            version: "2026.08.27",
            date: "27 Ağustos 2026",
            title: "Kanban, kişiselleştirilebilir menü ve mobil deneyim",

            // ── Kanban & görev akışı ──────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kanban panosu yenilendi",
                "Kolonları tek tek açıp kapatabiliyorsunuz; kapattığınız kolon ince bir şeride dönüşüp " +
                "yer açıyor. Kolon araçları kartların üzerinden alınıp üstteki eylem çubuğuna taşındı, " +
                "böylece pano kalabalıkken de kartlar okunaklı kalıyor."),

            // ── Projeler ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kendi proje kategorilerinizi tanımlayın",
                "Proje kategorileri artık sabit bir listeden gelmiyor. Ayarlar > Projeler altından " +
                "kendi kategorilerinizi ekleyebilir; adını, simgesini, rengini ve sırasını " +
                "belirleyebilirsiniz. Kullanmadığınız hazır kategorileri de gizleyebilirsiniz. " +
                "Bir kategori projelerde kullanılıyorsa silinmez — önce projeleri taşımanız gerekir."),

            // ── Menü & Ayarlar ────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Sol menüyü kendinize göre düzenleyin",
                "Menü öğelerinin sırasını sürükleyerek değiştirebilir, kullanmadıklarınızı gizleyebilir, " +
                "kendi kategorinizi ve kısayolunuzu ekleyebilirsiniz. Bir öğeyi kenar çubuğu ile Ayarlar " +
                "arasında taşıyabilir, kenar çubuğunun genişliğini tutamağından ayarlayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Ayarlar sayfası sekmeli düzene geçti",
                "Tek uzun sayfa yerine sekmeler var; Yönetim ve Menü sekmeleri en başta duruyor. " +
                "Aradığınız ayarı bulmak için artık sayfayı baştan sona kaydırmanız gerekmiyor."),

            // ── Paket & abonelik ──────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "\"Paketim\" ekranı",
                "Hangi pakette olduğunuzu, paketinizin neleri kapsadığını ve kullanım kotanızın ne kadarını " +
                "doldurduğunuzu tek ekranda görüyorsunuz. Bir kotaya takıldığınızda çıkan uyarı sizi doğrudan " +
                "bu ekrana ve üst pakete yönlendiriyor."),

            // ── Mobil ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Telefonu yan çevirdiğinizde de mobil düzen kullanılıyor",
                "Yatay tutulan telefonda uygulama masaüstü düzenine geçiyor ve menü sığmıyordu; artık bu " +
                "durumda da hamburger menü ve mobil yerleşim devrede. Yatay ekranda görev listesinin " +
                "sıkışıp görünmez olduğu sorun da giderildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Görevlerde mobil filtre düğmesi",
                "Telefonda ekranın yarısını kaplayan filtre satırı tek bir düğmenin altına katlandı; " +
                "görev kimliği ve başlığı tek satırda duruyor. Liste için daha çok yer kalıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Takvim mobilde toparlandı",
                "Araç çubuğu dar ekranda taşmıyor; \"Yeni görev\" düğmesi sağ alttaki yüzen düğmeye taşındı."),

            // ── Hız ───────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Sayfalar daha az istekle açılıyor",
                "Açılışta yapılan tekrar eden sunucu istekleri ayıklandı, dosyalar tarayıcıya daha erken " +
                "bildiriliyor ve sık kullandığınız listeler oturum boyunca önbellekte tutuluyor. " +
                "Sayfalar arasında geçiş belirgin biçimde hızlandı."),

            // ── Genel ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Hata mesajları Türkçeleşti",
                "Form doğrulama uyarıları ve sistem hata metinleri sistem genelinde Türkçeye çevrildi; " +
                "\"The field X is required\" gibi İngilizce kalıntılar kalmadı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Kişi baş harfleri ve renkleri her yerde aynı",
                "Aynı kişi; görev listesinde, takvimde, profil rozetinde ve görev detayında artık aynı baş " +
                "harfleri ve aynı rengi taşıyor. Baş harfler ad ve soyadın ilk harfinden üretiliyor, koyu " +
                "temada okunabilirlik de düzeltildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Proje düzenlemede kullanılmayan \"Süresi\" alanı kaldırıldı",
                "Hiçbir yerde işlenmeyen serbest metin alanı formdan çıkarıldı; proje süresi başlangıç ve " +
                "bitiş tarihlerinden okunuyor."),

            // ── Düzeltmeler ───────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Çerez bildirimi bir daha sorulmuyor",
                "\"Anladım\" dedikten sonra şerit her yeni sayfada tekrar çıkıyordu; onayınız artık kalıcı."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayında açılır pencereler iPhone'da kapanmıyor",
                "iPhone ve iPad'de atama, etiket ve tarih seçicileri dokunur dokunmaz kapanıyordu. " +
                "Aynı pencerelerdeki arama kutuları da artık odak alıp yazı kabul ediyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayındaki \"⋯\" menüsü tam görünüyor",
                "Yorum ve açıklama satırlarındaki üç nokta menüsü pencere kenarında kırpılıyor, seçenekler " +
                "okunamıyordu. Menü artık pencere içinde kendine yer buluyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Açıklama ve yorumlara bağlantı eklenebiliyor",
                "Zengin metin araç çubuğundaki bağlantı düğmesi çalışmıyordu; düzeltildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayı penceresi dar ve yatay ekranlarda kırpılmıyor",
                "Küçük telefonlarda ve yatay tutuşta pencerenin başlığı ve alt kısmı kesiliyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Mobil menüde grup satırına basınca boş ekran açılıyordu",
                "Alt öğeleri olan bir menü başlığına dokunduğunuzda boş bir sayfaya düşülüyordu; başlık " +
                "artık yalnızca grubu açıp kapatıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Menü düzenini kaydettiğinizde sonucu görüyorsunuz",
                "Kaydet düğmesi sessiz kalıyor, işlem olmuş mu olmamış mı anlaşılmıyordu. Artık başarı " +
                "bildirimi veriliyor, bir sorun varsa hata mesajı ekrana basılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Uzun proje ve menü adları kesilmiyor",
                "Kenar çubuğunda sabit genişlik yüzünden kırpılan adlar yer olduğu kadar uzuyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Dokümanlarda detay paneli tam boy açılıyor",
                "Panel yarım görünüyor, alt kısmına ulaşılamıyordu. Dar ekranda eylem düğmelerinin taşması " +
                "da giderildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Panodaki kartlar üst üste binmiyor",
                "Ana sayfada özet şeridi alttaki kartların üzerine taşıyordu; kart aralıkları ve sayfa " +
                "kenar boşlukları da düzenlendi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Projeler ekranı tüm projelerle açılıyor",
                "Konsol, siz bir filtre seçmeden yalnız bir bölümü gösteriyordu; artık varsayılan olarak " +
                "bütün projeler listeleniyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yeni Görev'de tarih kutusu kendiliğinden açılmıyor",
                "Form açıldığında takvim kutusu açık geliyor ve kapanmıyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Dokunmatik ekranda sürükleme",
                "Telefon ve tablette kart sürüklerken sayfanın da kayması engellendi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Kullanıcı adındaki fazladan boşluk girişi engellemiyor",
                "Kopyala-yapıştır sırasında araya karışan boşluk yüzünden doğru şifreyle bile giriş " +
                "yapılamıyordu; baştaki ve sondaki boşluklar artık temizleniyor.")
        ),

        new ReleaseNote(
            version: "2026.08.25",
            date: "25 Ağustos 2026",
            title: "Proje ve görev ekranlarında yenilenme",

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Proje düzenleme ekranı",
                "Projeleri artık kendi düzenleme sayfasında güncelleyebilirsiniz; proje kartındaki " +
                "düzenle düğmesi sizi bu ekrana götürür. Silme işlemi güvenlik için menüden kaldırıldı — " +
                "bir projeyi silmek için düzenleme ekranında proje kodunu yazarak onaylamanız gerekiyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Projelere kapak görseli ve dosya ekleme",
                "Projelere kapak görseli yükleyebilir; sözleşme, teklif gibi dosyaları doğrudan projenin " +
                "kendisine ekleyebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Yeni Görev ekranı ve hızlı giriş satırı",
                "Görev oluşturma ekranı yenilendi. Hızlı giriş satırına yazarken @kişi ile atama, " +
                "#etiket, !öncelik ve >tarih kısayollarını kullanabilirsiniz. Bu ekstralar paketinize " +
                "ve yetkinize bağlıdır; kapalı olsa da görev oluşturma çalışmaya devam eder."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Yeni Proje formu yenilendi",
                "Yeni proje oluşturma penceresi tek ekranda toplandı. Kategori seçtiğinizde o kategoriye " +
                "uygun hazır bir görev takvimi öneriliyor ve isterseniz projeyle birlikte oluşturuluyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Aynı proje kodu artık iki kez kullanılamıyor",
                "Daha önce aynı proje kodu farkında olmadan ikinci bir projeye verilebiliyordu. " +
                "Kod artık kaydedilirken sunucu tarafında kontrol ediliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Panodaki proje bağlantısı düzeltildi",
                "Ana sayfadaki \"Proje Sağlığı\" kartında bir projeye tıklandığında açılmayan bağlantı düzeltildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Projeye tıklayınca doğrudan proje sayfası açılıyor",
                "Projeler ekranında bir projeye tıkladığınızda artık sağdan açılan görev paneli yerine " +
                "doğrudan proje detay sayfası açılıyor. Hızlı paneli tercih ediyorsanız Genel Ayarlar'dan " +
                "\"Proje görev paneli\"ni açabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Sayfalar daha akıcı açılıyor",
                "Sayfa açılırken içerik blokları yumuşak bir geçişle beliriyor. Cihazınızda \"hareketi azalt\" " +
                "tercihi açıksa bu efekt otomatik devre dışı kalır."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Takvim ilk kurulum penceresi kısa ekranlarda düzgün görünüyor",
                "Takvim ilk kurulum sihirbazının alt bilgi çubuğu kısa masaüstü ekranlarında kırpılıyordu; düzeltildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Girişte artık kiracı adı sormuyoruz",
                "Kullanıcı adınız (veya e-postanız) ve şifrenizle giriş yapmanız yeterli; hesabınızın bağlı " +
                "olduğu firma otomatik bulunuyor.")
        ),

        new ReleaseNote(
            version: "2026.08.20",
            date: "20 Ağustos 2026",
            title: "Takvim ve Dokümanlar baştan tasarlandı",

            // ── Takvim ────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Takvim baştan tasarlandı",
                "Ay, Hafta, Gün ve Ajanda görünümleri geldi. Projeler, görevler, faturalar, hibe son tarihleri, " +
                "toplantılar ve dış takvimler artık tek takvimde toplanıyor; soldaki kaynak rayından hangilerini " +
                "göreceğinizi seçiyorsunuz. Öğeleri sürükleyip başka güne taşıyabilir, yanlışlıkla yaptığınız " +
                "değişikliği geri alabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Takvimi dışarıyla paylaşın, dışarıdaki takvimi içeri alın",
                "Kendi takviminiz için salt-okunur bir bağlantı üretip Google, Outlook veya Apple takviminize " +
                "ekleyebilirsiniz. Tersi de mümkün: elinizdeki .ics adresini abonelik olarak tanımlarsanız o " +
                "takvimin etkinlikleri Apya takviminde görünür."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Senkron kuralları ve senkron günlüğü",
                "Hangi kaynakların dış takviminize aktarılacağını, hangi projelerin dahil olacağını ve çakışma " +
                "durumunda hangi tarafın kazanacağını tek panelden ayarlıyorsunuz. Her senkronun sonucu günlüğe " +
                "yazılıyor; bir şey aktarılmadıysa sebebini görebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Kapasite görünümü ve akıllı toplu erteleme",
                "Takvim, kişilerin günlük doluluğunu çubukla gösteriyor. Aşırı yüklenmiş bir günü toplu " +
                "ertelediğinizde sistem işleri boş günlere dengeli dağıtıyor; dağılımı uygulamadan önce görüyorsunuz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Toplantıdan görev üretme ve ekip katmanı",
                "Takvimdeki bir toplantıdan doğrudan görev açabilirsiniz. Ekip katmanı ile ekip arkadaşlarınızın " +
                "takvimini kendi takviminizin üzerine bindirip ortak boş saat bulabilirsiniz."),

            // ── Dokümanlar ────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Dokümanlar modülü baştan kuruldu",
                "Belgeler artık proje ve iş adımı ağacında duruyor. Belge türü başına özel künye alanları " +
                "tanımlanabiliyor, silinen belge çöp kutusuna gidiyor ve geri alınabiliyor. Kurum uygunluk " +
                "kontrol listeleriyle hangi belgenin eksik olduğunu takip edebilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Rapor derleyici, teslim paketi ve zamanlanmış raporlar",
                "Seçtiğiniz bölümlerden rapor derleyip önizleyebilir, tek paket hâlinde dış paydaşla " +
                "paylaşabilirsiniz. Raporu haftalık ya da aylık zamanlayıp abonelere otomatik gönderilmesini " +
                "sağlayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Toplu belge yükleme kuyruğu",
                "Birden çok dosyayı aynı anda sürükleyip bırakabilirsiniz; her dosyanın sırası ve durumu " +
                "görünür, künye bilgilerini hepsine tek seferde uygulayabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Belgeler için sınıflandırma önerileri",
                "Sistem, yüklediğiniz belgenin hangi türe ve hangi iş adımına ait olabileceğini öneriyor. " +
                "Öneriyi tek tıkla uygulayabilir, işinize yaramıyorsa kaldırabilirsiniz."),

            // ── Genel ─────────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "İlk girişte tanıtım turu",
                "Yeni kullanıcı ilk girişinde platformu adım adım tanıtan bir tur açılıyor. Kullanıcı " +
                "menüsündeki \"Tanıtım turu\" bağlantısıyla istediğiniz zaman yeniden açabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Takvimde klavye, erişilebilirlik ve A4 baskı",
                "Takvimde ok tuşlarıyla gezinme ve kısayollar çalışıyor, ekran okuyucu desteği eklendi. " +
                "Takvimi A4 sayfaya sığacak biçimde yazdırabilirsiniz."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Bağlantı koptuğunda yaptıklarınız kaybolmuyor",
                "Takvimde internet kesildiğinde yaptığınız taşıma ve tamamlama işlemleri kuyruğa alınıyor, " +
                "bağlantı geri geldiğinde otomatik gönderiliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Ana sayfa masaüstü ve mobilde elden geçirildi",
                "Kart yerleşimi ve ekran kırılım noktaları tasarıma göre düzeltildi; dar ekranda taşan " +
                "bölümler giderildi."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "İsimler artık ad ve soyadıyla görünüyor",
                "Görev sorumlusu, \"Atanan\" filtresi ve proje kartlarındaki baş harfler yalnız adı değil " +
                "ad ve soyadı birlikte gösteriyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Aynı klasöre eşzamanlı yüklemedeki çakışma giderildi",
                "İki kişi aynı anda aynı klasöre dosya yüklediğinde oluşan hata giderildi. Yükleme " +
                "başarısız olursa geride yarım kalmış dosya bırakılmıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Yükleme hataları artık anlaşılır dille yazıyor",
                "Dosya yüklenemediğinde teknik hata kodu yerine sebebi açıkça anlatan bir mesaj gösteriliyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Görev detayında fare tekerleğiyle kaydırma",
                "Üst üste açılan pencerelerde fare tekerleği çalışmıyordu; düzeltildi."),

            // ── Güvenlik ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Fatura numarası ve form adresi kiracı bazına çekildi",
                "Fatura numarası ve genel form adresi tekilliği artık her firma için ayrı değerlendiriliyor. " +
                "Böylece bir firmanın kullandığı numara diğerini engellemiyor ve veriler birbirinden daha " +
                "kesin ayrılıyor."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Teslim paketi ve dış paylaşımda yetki kontrolü",
                "Teslim paketi üretimi ve dışarıya açılan paylaşım bağlantıları artık gerçek yetki " +
                "kontrolünden geçiyor.")
        ),

        new ReleaseNote(
            version: "2026.08.16",
            date: "16 Ağustos 2026",
            title: "Güvenlik, gizlilik ve kararlılık güncellemesi",

            // ── Güvenlik ──────────────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Fatura, proje ve görev verilerine erişim yetkileri sıkılaştırıldı",
                "Bu ekranların verilerine artık yalnızca ilgili yetkiye sahip kullanıcılar erişebilir. " +
                "Önceden bazı isteklerin yetki kontrolünü atlaması mümkündü; bu kapatıldı. Yetkili kullanıcılar " +
                "için hiçbir değişiklik yok."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Takvim entegrasyonu artık şifreli",
                "Google/Outlook takvim bağlantı bilgileriniz veritabanında artık şifreli saklanıyor. " +
                "Bu güncelleme nedeniyle mevcut takvim bağlantılarını bir kez yeniden bağlamanız gerekir " +
                "(Takvim ekranından). Sonraki bağlantılar otomatik şifrelenir."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Yapay zekâ özellikleri yetkilendirmeye bağlandı",
                "Yapay zekâ (belge → görev üretimi, AI asistan) artık yalnızca yapay zekâ iznine sahip kullanıcılar " +
                "ve paketinde yapay zekâ bulunan kiracılar için çalışır. Bu, kota/maliyet israfını ve izinsiz kullanımı önler."),

            new ReleaseNoteItem(ReleaseNoteCategory.Security,
                "Webhook ve genel form korumaları",
                "Webhook adreslerinin iç/özel sunuculara erişimi engellendi. Genel (herkese açık) form gönderimleri " +
                "artık forma göre doğrulanıyor ve basit bot koruması var — böylece çöp/spam kayıt oluşmaz."),

            // ── KVKK / Gizlilik ───────────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Aydınlatma metni, gizlilik politikası ve çerez bilgilendirmesi",
                "KVKK kapsamında aydınlatma metni ve gizlilik politikası sayfaları eklendi, alt bilgiden erişilebilir. " +
                "İlk ziyarette çerez bilgilendirme şeridi çıkar. (Yasal metinler taslaktır; hukuki inceleme sürüyor.)"),

            new ReleaseNoteItem(ReleaseNoteCategory.Feature,
                "Genel formlarda KVKK onayı ve yayın penceresi",
                "Formlarınıza zorunlu KVKK onay kutusu ekleyebilir, formu yalnız belirli tarih aralığında açık " +
                "tutabilirsiniz. Onaylar kayıt altına alınır; yönetim tarafında rıza analiz paneli bunları gösterir."),

            // ── İyileştirme / Düzeltme ────────────────────────────────────────
            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Proje Detay'daki \"Atanan\" filtresi düzeltildi",
                "Proje detayında görevleri atanan kişiye göre süzen filtre artık isimleri doğru gösteriyor " +
                "(önceden boş kalıyordu)."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Tarih/saat tutarlılığı düzeltildi",
                "Bazı ekranlar sunucu yerel saatini kullanıyordu; artık hepsi tek bir zaman kaynağını kullanıyor. " +
                "Özellikle hibe son tarihleri ve \"bugün\" sınırındaki hesaplamalar daha isabetli."),

            new ReleaseNoteItem(ReleaseNoteCategory.Fix,
                "Ödeme kaydında hatalı tutar engellendi",
                "Faturaya sıfır veya negatif tutarlı ödeme kaydedilmesi engellendi; bu tür kayıtlar fatura durumunu " +
                "yanlış gösterebiliyordu."),

            new ReleaseNoteItem(ReleaseNoteCategory.Improvement,
                "Liste ekranlarında hız iyileştirmeleri",
                "Görev ve fatura listeleri gibi sık kullanılan ekranlar için veritabanı indeksleri eklendi; " +
                "büyük verilerde açılış daha akıcı.")
        )
    };

    /// <summary>En yeni sürüm (listenin ilk öğesi). Görülme takibi bununla yapılır.</summary>
    public static ReleaseNote Latest => All[0];
}
