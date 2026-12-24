# D · Yeni bilgi mimarisi

> Sözlük, etiketler ve ekran kimlikleri: [README.md](README.md). Bu belge **HEDEF** tasarımdır; bugünkü durumu anlatan her satırın kanıtı verilmiştir.

## 0. Özet

- Bugün menü ağacında izne ve pakete göre 36'ya kadar öğe görünebiliyor; günlük işle sistem işletimi aynı ağaçta duruyor (`W/Menus/PlatformNavigationResolver.cs:605-943`). Öneri: **iki kabuk**. Kurum kabuğunda 7 ana öğe ve Ayarlar, işletim kabuğunda 7 öğe.
- Bugün "ne yapmalıyım?" sorusunun üç ayrı ekranı var: `/Makro`, `/Dashboard`, `/Grants/Today`. Öneri: **tek Ana Sayfa**; en çok üç öne çıkan iş.
- Düğmeleri sayfa değil **sunucu** belirler: her kayıt, o kullanıcı için o anda geçerli eylemleri söyler. Aynı liste Ana Sayfa'yı, bildirimleri ve asistanı besler.
- Alt menü yok. Derinlik kayıt sayfasındaki sabit sekmelerle verilir.
- Kullanıcı türüne göre ayrı uygulama yok; aynı APYA, role göre sadeleşir.

---

## 1. İlkeler

| # | İlke | Sonucu |
|---|---|---|
| 1 | Menü **nesneleri** gösterir, işleri değil | "Hibeler, Projeler, Görevler…"; "Hızlı İşlemler", "Genel Bakış" gibi araç adları menüde yer almaz |
| 2 | İş, kaydın üzerinde yapılır | Bir işi yapmanın tek kapısı vardır; aynı form üç yerde açılmaz |
| 3 | Sıradaki adım her zaman görünür | Her kayıt başlığında en çok bir birincil düğme ve "sıra kimde" bilgisi |
| 4 | Ayrıntı istenince açılır | Varsayılan görünüm az alan gösterir; "Daha fazla" ile genişler. Sihirbaz yalnız gerçekten sıralı işlerde kullanılır |
| 5 | Akış yol gösterir, zorlamaz | Aşama şeridi nerede olduğunu söyler; kullanıcı sekmeler arasında serbest gezer |
| 6 | Her sayı kendi listesine götürür | Göstergeye tıklayınca onu üreten liste aynı süzgeçle açılır |
| 7 | Aynı bilgi tek yerde tutulur | Başka ekranlar onu okur, kopyalamaz |
| 8 | Her adres paylaşılabilir | Yan panel ve sekme dahil her durumun adresi vardır |
| 9 | Günlük iş ile işletim ayrıdır | PARGETTO'nun işletim araçları kurum menüsüne sızmaz |
| 10 | Kaldırmadan önce ölç | Bir ekranı kaldırma kararı kullanım sayımıyla verilir |

---

## 2. Bugünkü menü ile önerilen menü

### 2.1 Karşılaştırma

| Bugün (grup › öğe) | Kanıt | Öneri | Gerekçe |
|---|---|---|---|
| Hızlı İşlemler `/Makro` (giriş sonrası açılış) | `PlatformNavigationResolver.cs:614`, `P/Index.cshtml.cs` | **Kalkar.** Oluşturma eylemleri `+ Yeni` ve Ctrl K'ya, "bekleyen işler" Ana Sayfa'ya | Kartların bir bölümü menünün kopyası (`C/Macros/MacroCatalog.cs:26-55`). **KARAR K-21** |
| Genel Bakış `/Dashboard` | `:617` | Ana Sayfa'nın "Genel durum" bölümü; ayrıntı Proje › Rapor ve Finans › Özet | 11 kart türünün çoğu karar değiştirmiyor; bazı kartlar para birimlerini karıştırıyor |
| Takvim `/Calendars` | `:694` | **Takvim** (aynen) | Bütün tarihlerin tek merceği |
| İşler › Projeler | `:627` | **Projeler** | Grup başlığı gereksiz |
| İşler › Panolar `/Tasks` | `:653` | **Görevler** | "Pano" bir görünümdür, nesne değil |
| Hibe › Bugün `/Grants/Today` | `:709` | Ana Sayfa (kurgusu modeldir) | "En çok üç iş" ve "sıra kimde" bütün ürüne yayılır |
| Hibe › Çağrılar / Fırsatlar | `:709` | **Hibeler › Keşfet** (K-02) | |
| Hibe › Başvurularım (kurum) | `:709` | **Hibeler › Dosyalarım** (K-04) | "Başvuru" dosyanın yalnız bir aşaması |
| Hibe › Talepler, Başvurular, Raporlar (host) | `:709` | **İşletim › Dosyalar** (O-03), aşama süzgeciyle tek liste | Üç liste aynı kaydın üç anı |
| Finans › Finans Merkezi | `:741` | **Finans** (düz bağlantı) + Proje › Finans | Tek öğeli grup |
| İçerik › Dokümanlar | `:777` | **Belgeler** | |
| İçerik › Formlar | `:777` | Belgeler içinde sekme (K-15) | Günlük değil; menüde yer tutmasın |
| AI Merkezi (10 öğe) | `:790` | Kurumda **kalkar** → Ayarlar › Yapay zekâ (K-23). İşletimde Sistem › Yapay zekâ yönetimi (O-09) | Kurumun günlük işi değil. **KARAR K-22** |
| Platform (9 öğe) | `:868` | İşletim kabuğuna dağılır (aşağıda) | Kurum görmemeli |
| Kilitli özellikler → `/Subscription` | dip | Ayarlar › Paket ve faturalar (K-20) | Menüde kilit sergilenmez |
| Yenilikler | dip | Gelen Kutusu'nda "Duyuru" türü + profil menüsü | |
| Ayarlar | dip | **Ayarlar** | |

"Platform" grubunun dağılımı: Kayıt Talepleri → Kurumlar (O-02) · Faturalama → Faturalama (O-06) · Sürüm Notu → Yayınlar (O-07) · Bildirim şablonları → Hibe Kataloğu ve Yayınlar · Sistem Sağlığı, Onaylar, Veri aktarımı → Sistem (O-08) · Webhook'lar → kurumun kendi Ayarlar › Bağlantılar ve veri sayfası (K-22) · Makro yönetimi → kalkar.

### 2.2 Sayılar

| | Bugün | Öneri |
|---|---|---|
| Menüde görünebilecek en çok öğe | 36 (izin ve pakete bağlı) | Kurum 8 · İşletim 7 |
| Alt menü düzeyi | 2 | 1 (alt menü yok) |
| Başlangıç ekranı | 3 | 1 (+ işletimde Masa) |
| "Ne yapmalıyım?" sorusunun yanıtlandığı yer | 3 ekran + menü rozetleri | Ana Sayfa + her kaydın başlığı |

Sayfa düzeyindeki karşılaştırma: [EK-A_SAYFA_ENVANTERI.md](EK-A_SAYFA_ENVANTERI.md).

---

## 3. Kurum kabuğu

| # | Menü | Neden ana menüde | Kim görür | İçindeki sekmeler (alt menü değil) | Birleşen eski ekranlar |
|---|---|---|---|---|---|
| 1 | **Ana Sayfa** (K-01) | Her oturumun başladığı yer | Herkes; içerik role göre | — | `/Makro`, `/Dashboard`, `/Grants/Today` |
| 2 | **Hibeler** | Ürünün giriş kapısı ve ana değeri | Hibe izni olan | Keşfet (K-02) · Dosyalarım (K-04) | Çağrılar, Fırsatlar, Başvurularım, ilgi listesi |
| 3 | **Projeler** (K-06) | Yürütmenin merkezi | Proje izni olan | Kayıt içinde: Özet · İşler · Finans · Belgeler · Rapor | Proje ayrıntısındaki 12 görünüm |
| 4 | **Görevler** (K-08) | Günlük en sık açılan ekran | Herkes | Benim işlerim · Pano · Liste | Panolar, proje dışı görev listeleri |
| 5 | **Takvim** (K-10) | Bütün son tarihler tek yerde | Herkes | Ay · Hafta · Ajanda | Takvim, hibe son tarihleri, rapor tarihleri |
| 6 | **Finans** (K-11) | Projeler arası para görünümü | Finans izni olan | Özet · Hareketler · Belge bekleyenler · Tahsilatlar | Finans Merkezi, Faturalar, Giderler, Gelirler |
| 7 | **Belgeler** (K-13) | Kurumun kalıcı belge kasası | Belge izni olan | Belgeler · İstenenler · Formlar | Dokümanlar, Formlar, teslimler |
| alt | **Ayarlar** | Seyrek | Yönetici; kişisel bölüm herkese | Kurum · Ekip · Paket · Bildirimler · Bağlantılar ve veri · Yapay zekâ | Ayarlar, Paketim, abonelik, AI Merkezi ayarları |

**Üst çubuk:** arama (Ctrl K) · `+ Yeni` · Gelen Kutusu (K-16) · Asistan · profil.

**Tartışmaya açık iki öğe.** Takvim ve Belgeler ana menüde kalmalı mı? Takvim, Görevler'in bir görünümüne; Belgeler, proje ve dosya sekmelerine indirilebilir ve menü 5 öğeye düşer. Bugün karar verecek kullanım verisi yok. Öneri: ikisi de kalsın, ilk üç ayın sayfa görüntüleme sayımıyla yeniden bakılsın.

**Mobil.** Alt gezinme çubuğu yalnız dar ekranda: Ana Sayfa · Görevler · `+` · Hibeler · Daha fazla. Mobilin asıl işi masraf yakalama ve görev güncellemedir; diğer ekranlar okunabilir olmalı ama mobil için ayrıca tasarlanmaz.

---

## 4. İşletim kabuğu (yalnız PARGETTO)

| # | Menü | Soru | Birleşen eski ekranlar |
|---|---|---|---|
| 1 | **Masa** (O-01) | "Hangi kurum benden ne bekliyor?" | Hibe Bugün'ün host kurgusu |
| 2 | **Kurumlar** (O-02) | "Müşterilerimin durumu ne?" | Kiracı listesi, kayıt talepleri, protokoller, abonelik durumu, bürünme |
| 3 | **Dosyalar** (O-03) | "Bütün hibe dosyaları hangi aşamada?" | Talepler, Başvurular, Raporlar, huni |
| 4 | **Hibe Kataloğu** (O-04, O-05) | "Hangi çağrı yayında, künyesi tam mı?" | Program, çağrı, kaynak, tarama, künye, geçmiş, bildirim şablonu |
| 5 | **Faturalama** (O-06) | "Kim ne ödedi, ne bekliyor?" | Abonelik faturaları, ödemeler, paketler |
| 6 | **Yayınlar** (O-07) | "Müşteriye ne duyurduk?" | Sürüm notu, duyurular |
| 7 | **Sistem** (O-08, O-09) | "Sistem sağlıklı mı?" | Sağlık, arka plan işleri, denetim, geri bildirim, hata kayıtları, veri aktarımı, yapay zekâ yönetimi |

Danışman bir kurumun dosyasını açtığında **kurumun gördüğü sayfanın aynısını** görür (K-05); üstte "Danışman olarak görüntülüyorsunuz: {kurum}" şeridi ve yalnız danışmana ait eylemler eklenir. Ayrı bir "host ayrıntı sayfası" tutulmaz. Bugün iki ayrı sayfa var (`/Grants/DetailHost`, `/Grants/Wizard`); rapor 01 bunların tek sayfada birleşmesini öneriyor.

Bugün her sayfada bütün kurumlar okunup ilk 50'si gösteriliyor (`W/Pages/Shared/Components/TenantBadge/TenantBadgeViewComponent.cs`). İşletim kabuğunda kurum değiştirme arama ile yapılır; liste önceden yüklenmez.

---

## 5. Gezinme araçları: hangisi, neden

Brifingin saydığı on iki araç tek tek değerlendirildi. Ölçüt: kullanıcının bir işi daha az adımda bitirmesine katkısı ve bakım maliyeti.

| Araç | Karar | Gerekçe | Bugünkü durum |
|---|---|---|---|
| Sol ana menü | **Var** — düz, 7 + 1 öğe | Nesneleri gösterir; ezberlenir | 8 grup, 36'ya kadar öğe |
| Alt gezinme | **Yalnız mobilde** | Masaüstünde ikinci menü kafa karıştırır | Mobil sekmeler menüden türetiliyor (`W/wwwroot/js/sidebar-toggle.js:367-395`) |
| Breadcrumb | **Sınırlı** — yalnız iki düzeyden derin sayfada, kayıt adıyla | Düz menüde üst düzeyde gereksiz | Yalnız "bölüm › sayfa"; kayıt adı yok, tıklanmıyor (`apya-topbar-shell.js:211-213`) |
| Sekmeler | **Var** — kayıt içinde, sabit sırada | Derinliği menüye taşımadan verir | Kullanıcı sırayı ve görünürlüğü değiştirebiliyor; ortak bileşen yok |
| Sayfa içi bağlantılar | **Var, kurallı** | Her alan değeri kendi kaydına götürür; serbest bağlantı çoğaltılmaz | Tutarsız |
| İlgili kayıt bağlantıları | **Var** — başlıkta en çok 4 etiket | Dosya ↔ Proje ↔ Sözleşme zinciri tek tıkla | Dosyadan projeye var; projeden dosyaya zayıf |
| Hızlı işlemler sayfası | **Yok** | `+ Yeni` ve arama aynı işi yerinde yapar | `/Makro` açılış ekranı |
| Son görüntülenenler | **Var** — sunucuda, kullanıcı başına son 10 kayıt | Arama kutusunun boş hali ve Ana Sayfa kenarı | Gerçek anlamda yok |
| Genel arama | **Var, ana gezinme aracı** | Kayıt adını bilen kullanıcı menüye girmez | Yalnız 4 kayıt türü (`A/Search/RecordSearchAppService.cs:60-140`) |
| Evrensel oluşturma düğmesi | **Var, bağlama duyarlı** | Proje sayfasındayken "Yeni görev" o projeye açılır | Var; hibe ilgisi, belge, form, takvim kaydı yok |
| Bildirimden kayda geçiş | **Var** — her bildirim kayda ve eyleme götürür | Bildirim bir iş çağrısıdır | Var; bağlantı tür ve kimlikten her gösterimde üretiliyor |
| Çalışma geçmişi | **Kayıt düzeyinde var, genel sayfa yok** | "Bu kayıtta kim neyi değiştirdi" değerlidir; "ben ne yaptım" sayfası şimdilik değil (P3) | Görev geçmişi çerçeve tablosundan okunuyor |

Ek iki araç:

| Araç | Karar | Gerekçe |
|---|---|---|
| Kayıt sabitleme | **Var** — en çok 5 kayıt, menünün altında | Bugün yalnız menü öğesi iğnelenebiliyor, kayıt iğnelenemiyor |
| Kayıtlı görünüm | **Var** — kişisel, listelerde | Süzgeç adresin kendisidir; bugünkü fikir doğru |

**Menü özelleştirme küçülür.** Bugün kullanıcı grup kurup öğe taşıyabiliyor ve kayıtlı düzen koddaki değişikliği eziyor (`W/Menus/MenuLayout.cs`, `W/Pages/Settings/Menu.cshtml.cs:165`). Öneri: yalnız gizleme ve sabitleme. Böylece bilgi mimarisindeki bir iyileştirme herkese aynı anda ulaşır. Kaç kullanıcının düzeni özelleştirdiği **DOĞRULANMADI**; karar öncesi sayılmalı (**KARAR K-14**).

---

## 6. Roller ve çalışma alanları

### 6.1 Bugünkü model (kanıt)

- İzinler kurum genelindedir; proje bazlı yetki yoktur. Proje üyeliği ve üyelik rolü hiçbir izin vermez (rapor 02).
- Etkin izin zinciri: rol izinleri → özellik koşulu → paket tavanı (`PackagePermissionStateChecker`) → salt okunur kurum süzgeci (`ReadOnlyTenantMiddleware`).
- Hazır kurum rolleri: yönetici, Proje Sorumlusu, Muhasebe, Gözlemci (`A/Tenants/TenantRoleTemplates.cs`).
- 121 izin tanımı var (çekirdek 91, yapay zekâ 30); yapay zekâ izinlerinin 8'i hiçbir yerde denetlenmiyor (rapor 05).
- Kullanıcı daveti yok; yönetici parolayı kendisi belirliyor.

### 6.2 Brifingdeki kullanıcı türleri ve hedef karşılıkları

Brifing altı tür sayıyor ve bunların mevcut rollerle aynı varsayılmamasını istiyor. Eşleme:

| Brifingdeki tür | Hedef karşılığı | Düzey | Bugün var mı |
|---|---|---|---|
| Kurum yöneticisi | **Yönetici** rolü | Kurum | Var |
| Proje yöneticisi | **Proje Sorumlusu** rolü | Kurum | Var |
| Proje koordinatörü | Projede **Koordinatör** üyeliği | Proje | Yok; proje düzeyi yetki gerektirir (**KARAR K-16**) |
| Proje personeli | **Üye** rolü (yeni) | Kurum | **Yok.** Bugün "Gözlemci" salt okunur; iş yapan ama yönetmeyen kişi için şablon yok |
| Finans sorumlusu | **Finans Sorumlusu** (bugünkü Muhasebe) | Kurum | Var; görünen ad değişir |
| Sistem yöneticisi | İki ayrı kişi: kurumun kendi yöneticisi (Ayarlar) ve PARGETTO **işletmeni** (işletim kabuğu) | — | Var, ama aynı menüde karışık |
| (ek) Danışman | PARGETTO çalışanı; kuruma **atanır** | İşletim | Var (host kullanıcısı) |
| (ek) Konuk | Hesapsız; paylaşım bağlantısı, form, randevu | — | Var |

Rol adı bugün izin kayıtlarında anahtar olarak tutuluyor (`AbpPermissionGrants.ProviderKey` rol **adıdır**, rapor 05). Bu yüzden "Muhasebe → Finans Sorumlusu" yalnız görünen adı değiştirir; iç ad taşımada korunur.

### 6.3 Aynı APYA, sade çalışma alanları

Ayrı uygulamalar ya da ayrı ana sayfalar yapılmaz. Tek Ana Sayfa, kullanıcının **üzerinde eylem yapabildiği** kayıtlardan beslendiği için kendiliğinden role göre şekillenir.

| Rol | Ana Sayfa'da öne çıkan | Görünen menü | Birincil işleri |
|---|---|---|---|
| Yönetici | Onay bekleyenler, risk altındakiler, kurum geneli durum, paket bitişi | Hepsi + Ayarlar'ın tamamı | Onaylamak, ekip kurmak, dosya açmaya karar vermek |
| Proje Sorumlusu | Kendi projelerinin sıradaki adımı, geciken işler, yaklaşan rapor | Finans dışında hepsi; projede Finans sekmesi salt okunur | Planlamak, atamak, rapor hazırlamak |
| Koordinatör (projede) | Atandığı projelerin işleri | Görevler, Takvim, atandığı projeler | İşleri yürütmek, belge toplamak |
| Üye | "Benim işlerim": atanan görev, istenen belge | Ana Sayfa, Görevler, Takvim, üye olduğu projeler | Görevi bitirmek, belge yüklemek, masraf yakalamak |
| Finans Sorumlusu | Belgesi eksik giderler, beklenen tahsilatlar, bütçe aşımı riski, rapor dönemi | Ana Sayfa, Finans, Projeler (Finans sekmesi), Belgeler | Kaydetmek, eşleştirmek, mutabakat |
| İzleyici | Genel durum, yaklaşan tarihler | Salt okunur | İzlemek |
| Danışman | Masa: kurumlar arası "bende bekleyen" | İşletim kabuğu | İncelemek, onaylamak, yönlendirmek |

**Kurum danışmansız ilerleyebilmeli.** Bugün başvuruyu başlatma (`GrantInterestHostAppService.cs:177`), itiraz maddeleri, rapor yazma ve dilim işaretleme yalnız danışmanda (rapor 01). Bu, "müşteri danışmana asgari ihtiyaç duyar" ürün yönüyle çelişiyor ve danışmanı 1000 müşteride darboğaz yapar. Öneri: hazırlık işleri kurumda, **onay ve kalite kapıları** danışmanda (**KARAR K-18**).

**Paket.** Temel pakette Hibe modülü bugün kapalı (rapor 05). Ürünün giriş kapısı keşif olduğu için öneri: keşif her pakette açık, dosya açma pakete bağlı (**KARAR K-19**).

---

## 7. Ana Sayfa (K-01)

Ana Sayfa modüllerin küçük kopyası değildir. Beş soruya yanıt verir.

| Bölüm | Yanıtladığı soru | Kaynak veri | Yenilenme | Götürdüğü yer | Sorgu maliyeti (**HEDEF**) |
|---|---|---|---|---|---|
| **Sıradaki işin** (en çok 3 kart) | "Şimdi ne yapmalıyım?" | İş kuyruğu okuma modeli: sahibi ben ya da rolüm olan birincil eylemler | Olayla; sayfa açılışında okunur | Kayıt, eylem vurgulanmış | Tek indeksli sorgu: kurum, sahip, son tarih |
| **Bekleyenler** (katlı liste) | "Başka ne var; neyi kim bekletiyor?" | Aynı model; iki sekme: "Bende" ve "Başkasında" | Aynı | Kayıt | Aynı sorgunun devamı (sayfalı) |
| **Yaklaşan tarihler** (14 gün, en çok 7 satır) | "Hangi tarih kaçmak üzere?" | Tarih taşıyan kayıtların birleşik görünümü: çağrı son günü, rapor, dilim, görev, belge geçerliliği | Günde bir + olayla | Takvim, aynı aralık | Tek sorgu; tarih indeksleri |
| **Risk altında** (en çok 5 satır) | "Neye şimdi bakmazsam sorun olur?" | Kurallar: bütçe aşımı eşiği, geciken gösterge, son güne yakın eksik belge, süresi dolan kurum belgesi, paket bitişi | Gecelik hesap + olayla | İlgili kayıt | Önceden hesaplanmış satırlar |
| **Genel durum** (en çok 4 sayı; yalnız yönetici ve sorumlu roller) | "Kurumun genel hali ne?" | Proje özeti ve dosya aşaması sayımları | Olayla | Sayıyı üreten liste, aynı süzgeç | Özet tablosundan okuma |

Genel durumdaki dört sayı: aşamaya göre açık hibe dosyası · etkin proje · bu ayın harcaması (**para birimi başına ayrı satır**; toplanmaz) · açık ve geciken görev.

**Kurallar**

1. Kaynağı olmayan kart yayınlanmaz. Bugünkü boş "yapay zekâ önerileri" kartı gibi yer tutucular olmaz (rapor 06).
2. Para birimleri hiçbir kartta toplanmaz. Bugün en az sekiz sınıf ham tutarı topluyor (rapor 03).
3. "Bekleyen karar" gerçek karar demektir. Bugün bu sayı bütün taslak faturalardır (rapor 08).
4. Pano düzeni kişiselleştirilmez (`AppDashboardLayouts` kalkar); içerik role göre zaten farklıdır.
5. Grafik yalnız bir kararı değiştiriyorsa konur.

Ana Sayfa'nın bugünkü en yakın karşılığı Hibe Bugün'dür: "en fazla üç iş, gerisi katlı" ve "iş şu an kimde" (`P/Grants/Today.cshtml.cs`). Model oradan alınır, bütün alanlara genişletilir.

---

## 8. Sıradaki adım modeli

Brifingin §3.3'ünde istenen "çok daha kapsamlı model" budur.

### 8.1 Kararı belirleyen girdiler

| Girdi | Nereden gelir |
|---|---|
| Kullanıcının rolü ve yetkisi | Etkin izin kümesi; danışman mı, kurum mu |
| Kaydın durumu | Durum makinesi (dosya aşaması, proje durumu, görev durumu, rapor durumu…) |
| İş akışı aşaması | Saklanan türetilmiş aşama alanı |
| Tamamlanan ve eksik işlemler | Tamlık denetimleri: zorunlu belge, zorunlu alan, onay |
| Kullanıcının nereden geldiği | Geçiş bağlamı: hangi liste, hangi süzgeç, kuyruktaki sıra |
| Sıradaki olası ihtiyaç | Akıştaki bir sonraki adım; ileride tıklama verisiyle sıralama |

### 8.2 Eylem sözleşmesi

Her kayıt yanıtı şu listeyi taşır:

```json
"eylemler": [
  { "kod": "plan.onayla", "etiket": "Planı onayla ve projeyi aç", "tur": "birincil",
    "etkin": false, "engelNedeni": "Sözleşmede 2 bütçe kalemi karar bekliyor",
    "sahibi": "danisman", "sonTarih": "2027-01-15", "hedef": "/hibe/dosyalar/{id}?sekme=plan" },
  { "kod": "sozlesme.yukle", "etiket": "Yeni sözleşme sürümü yükle", "tur": "ikincil", "etkin": true }
]
```

| Kural | Açıklama |
|---|---|
| En çok bir birincil | Kullanıcı karar vermek zorunda kalmaz |
| Yetkisi olmayan eylem **gönderilmez** | İstemci yetki hesaplamaz; gizleme sunucudadır |
| Sırası başkasında olan iş bilgi olarak gelir | "Danışmanda bekliyor · 3 gündür" |
| Engelli eylem görünür ama pasiftir, nedeni yazar | Neden, eksiğin bulunduğu yere bağlantıdır |
| Tehlikeli eylem onay ister ve geri alınabilirliği söyler | "Bu işlem geri alınamaz" yalnız gerçekten öyleyse |
| Eylem kodu sabittir | Bildirim, e-posta bağlantısı ve asistan aynı kodu kullanır |

Kabul edilmiş bir başvuruda "Başvuru gönder" bu kural gereği hiç gelmez; "Projeye dönüştür" birincil olur.

### 8.3 Birincil eylemin seçimi

Sıra: (1) başkalarını bekleten engeli kaldıran eylem → (2) son tarihi en yakın olan → (3) akıştaki bir sonraki adım → (4) eksik tamamlama. Eşitlikte en eski bekleyen öne geçer.

### 8.4 Geliş bağlamı ve "sonraki"

- Listeden açılan kayıt geri dönüş bağlamını taşır: "‹ Geciken görevler (3 / 12)" ve "Sonraki ›". Kullanıcı listeyi kayıt kayıt gezer, listeye dönüp yeniden tıklamaz.
- Bir eylem tamamlandığında yanıt `sonraki` alanını taşır: aynı kuyruğun bir sonraki işi ya da akışın bir sonraki adımı. Ekran "Tamamlandı. Sıradaki: …" satırını yerinde gösterir.
- Bildirimden gelen kullanıcı kaydı ilgili eylem vurgulanmış olarak görür.

### 8.5 İş kuyruğu

Ana Sayfa'nın kaynağı ayrı bir okuma modelidir: kurum · sahip (kullanıcı, rol ya da taraf) · kayıt türü ve kimliği · eylem kodu · son tarih · önem · doğuş zamanı. Kayıt değişince olayla güncellenir. Her gece baştan üretilip mevcutla karşılaştırılır; fark bir hatadır ve kaydedilir. Türetilmiş veridir: **taşınmaz, yeniden üretilir.**

### 8.6 Bugünkü karşılığı

`APP/GrantNextActionResolver.cs` ve `APP/GrantFilePhaseResolver.cs:14-84` bu fikrin hibe alanındaki ilk halidir. Bugün iki ayrı kural var (`Resolve` ve `ResolveAll`) ve Bugün ekranı ile dosya başlığı farklı yanıt veriyor (rapor 01 §4.3). Hedef: tek çözücü, bütün alanlar.

### 8.7 Durum makineleri (özet)

| Kayıt | Durumlar (bugünkü değerler korunur) | Not |
|---|---|---|
| Hibe dosyası | 6 aşama: Başvuru · Değerlendirme · Sözleşme · Uygulama · Raporlama · Kapanış; 15 ayrıntı | Bugün her istekte hesaplanıyor; hedefte saklanan türetilmiş alan |
| Proje | Planlandı · Etkin · Beklemede · Kapalı | Kapalı proje yazmaya kilitlenir; bugün kilit kısmi |
| Görev | İptal · Yapılacak · Sürüyor · İncelemede · Bitti (bugünkü ekran adları: "Testte" ve "Tamamlandı"; sayısal değerler aynen kalır) | Geçiş kuralı bugün yok (**KARAR K-17**) |
| İstenen belge | Bekleniyor · İncelemede · Onaylandı · Revizyon istendi | |
| Rapor | Planlandı · Hazırlanıyor · Gönderildi · Onaylandı · Revizyon istendi | Bugün her durumdan her duruma geçilebiliyor |
| Dilim | Planlandı · Talep edildi · Ödendi | |
| Bütçe revizyonu | Taslak · Onay bekliyor · Onaylandı · Reddedildi | **Yeni.** Bugün revizyonun durum alanı yok, tek adımda uygulanıyor; onay adımı yeni alan ve karar gerektirir (**KARAR K-30**) |
| Kurum (müşteri) | Talep · Protokol bekliyor · Etkin · Yenileme bekliyor · Salt okunur · Askıda · Kapatıldı | Bugün açık bir yaşam döngüsü yok; silme yumuşak ve hiçbir şeyi temizlemiyor (rapor 05) |

Geçiş tabloları ve düğme eşlemeleri: [NAVIGATION_AND_ACTION_MAP.md](NAVIGATION_AND_ACTION_MAP.md).

---

## 9. Birleşen, ayrı kalan, kalkan

### 9.1 Birleşecekler

| Bugün | Hedef | Neden |
|---|---|---|
| Üç başlangıç ekranı | Ana Sayfa | Aynı bilgi üç yerde; kullanıcı üç yere bakıyor |
| İlgi, başvuru sihirbazı, karar ve itiraz, sözleşme, uygulama, rapor ekranları (51 sayfa) | Hibe Dosyası (yaklaşık 20 sayfa) | Aynı kaydın anları; aşama dört ayrı eksende tutuluyor |
| Finans Merkezi, Faturalar, Giderler, Gelirler | Finans (tek hareket defteri) ve Proje › Finans | Aynı para üç kez giriliyor |
| Belge yükleme, kapsam, zaman çizelgesi, eşleştirme, rapor oluşturucu, teslimler | Belgeler · Proje › Belgeler · Proje › Rapor | Aynı dosya kümesinin farklı yüzleri |
| Kurum profili, firma profili, kayıt talebindeki kimlik alanları | Ayarlar › Kurum profili | Unvan ve vergi numarası dört yerde |
| Görev düzenlemenin üç ayrı uygulaması | Tek görev paneli (K-09) | Davranış farkları hata üretiyor |
| İçe/dışa aktarma pencereleri | Tek aktarım akışı | |
| AI Merkezi (22 sayfa) | Kurumda bir ayar sayfası, işletimde yaklaşık 3 sayfa | Kurum bu ekranlara ihtiyaç duymuyor |
| Bildirimler, yenilikler | Gelen Kutusu | |

### 9.2 Ayrı kalacaklar

| İki şey | Neden ayrı |
|---|---|
| Kurum kabuğu ↔ işletim kabuğu | Farklı kişi, farklı iş, farklı risk |
| Hibe kataloğu ↔ hibe dosyası | Biri platformun ortak verisi, diğeri kurumun kendi verisi; bugün ikisi de "kiracısız satır" olarak karışıyor |
| Hibe dosyası ↔ proje | Hibesiz proje de vardır; bir dosya bir projeye bağlanır ama ikisi ayrı kayıttır |
| Görevler ↔ Proje › İşler | Aynı veri, iki bakış: kişinin günü ve projenin planı. Tek uygulama, iki görünüm |
| Proje finansı ↔ abonelik faturaları | Biri kurumun parası, diğeri PARGETTO'nun kuruma kestiği fatura |
| Oturumlu uygulama ↔ herkese açık yüzey | Katalog, form ve paylaşım sayfaları hesapsız çalışır; adresleri değişmez |

### 9.3 Kalkacaklar

| Ne | Dayanak | Verisi |
|---|---|---|
| Cari, mizan, kasa, yıl sonu kur değerleme | 2026-12-04 kararı | Arşive (**KARAR K-07**) |
| `/Makro` sayfası ve makro yönetimi | Bu belge (**KARAR K-21**) | Tanımlar arşive; sayaç taşınmaz |
| Menüde grup kurma ve öğe taşıma | Bu belge (**KARAR K-14**) | Kısayollar sabitlemeye çevrilir |
| Kişiselleştirilebilir pano düzeni | Bu belge | Taşınmaz |
| Belge kural motoru, entegrasyon sekmesi, şablon oluşturucu | Rapor 04 | Arşive |
| Ölü uçlar ve sayfalar (ör. eski dönüştürme sayfası, `Pipeline`, yolculuk, takvim deneme sayfası, eski görev düzenleme penceresi, kullanılmayan asistan ucu) | Rapor 01, 02, 06 | Yok |
| Görünüşte yapay zekâ olan sabit formüller ("risk puanı") | Rapor 02, 06 | Yok; adı düzeltilir ya da kaldırılır |

Hiçbir ekran kullanım ölçülmeden kaldırılmaz; liste öneridir.

---

## 10. Tekrar eden bilgi ve tek kaynak

| Bilgi | Bugün kaç yerde | Tek kaynak | Diğerleri ne yapar |
|---|---|---|---|
| Hibe dosyasının aşaması | 4 eksen + elle "sıra kimde" | Olgu değişince yazılan aşama alanı | Okur |
| "Sıradaki iş" | 2 kural | Eylem çözücü | Okur |
| Bütçe gerçekleşmesi | En az 8 hesap | Gerçekleşme okuma modeli | Okur |
| Hibe tutarı, dilim, tarih | Dosyada ve projede kopya, eşitleme yok | Sözleşme onayına kadar dosya; sonrasında proje | Dosya, projeden okur |
| Aynı tahsilat | Hibe dilimi + proje dilimi + gelir kaydı | Tek dilim ve tek tahsilat hareketi | Gelir bundan türer |
| Kurum kimliği | 4 kayıt | Kurum profili | Protokol ve fatura o andaki değeri **dondurarak** kopyalar (hukuki kanıt) |
| Geciken görev, taslak fatura sayıları | Makro + Genel Bakış + menü rozeti | İş kuyruğu | Okur |
| Döviz kuru | Kurum başına kopya | Platform kur tablosu | Hareket, kullandığı kuru kendi üzerine damgalar |
| Karşı taraf adı | Cari tablosu + serbest metin | Hareket üzerindeki karşı taraf alanı | |
| Proje listesi | Menü alt listesi, seçiciler (1000 kayıtlık istek) | Hafif seçici ucu | |
| Dosya | En az 15 ayrı tabloda dosya adı sütunu | Tek dosya nesnesi | Bağ ile başvurur |

"Dondurarak kopyalama" bir tekrar değildir: protokol, fatura ve sözleşme imzalandığı andaki bilgiyi taşımak zorundadır.

---

## 11. Yapay zekânın yeri

Yapay zekâ bir menü değil, yerinde yardımdır. Ölçüt: kullanıcı sonucu **denetleyebiliyor mu** ve yanlışın bedeli ne?

| Kullanım | Bugün | Hedef | Onay |
|---|---|---|---|
| Sözleşmeden bütçe kalemi ve görev önerisi | Var; en iyi örnek (sayfa alıntılı, satır satır karar) | Model alınır | Satır satır |
| Belgeden kurum verisini doldurma | Var; kaynak sayfa ve güven puanıyla | Korunur | Öneri başına |
| Toplantı metninden ve PDF'ten görev taslağı | Var | Korunur; öneri kutusuna düşer | Toplu |
| Çağrı metninden künye ve uygunluk koşulu çıkarma (işletim) | Var; koşullar tutunca **insan onayı olmadan yayınlıyor** (rapor 06) | Yayın her zaman insan onayından geçer (**KARAR K-22**) | Zorunlu |
| Form yanıtı değerlendirme | Var; onaysız | Yalnız öneri; karar insanda | Öneri |
| Masraf belgesinden alan önerme | Yok (yakalama ekranında okuma yok) | P2 | Alan başına |
| Dönem verisinden rapor taslağı | Yok | P2; yalnız sistemdeki kayıtlardan, kaynağı göstererek | Paragraf başına |
| Serbest sohbet | Yok | **Yok** | — |

**Yönetişim (hepsi için ortak):** tek öneri kaydı (hedef alan, önerilen değer, alıntı, sayfa, güven, karar, karar veren) · müşteriye giden çıktıda zorunlu insan onayı · izin ve sürüm denetimi · kişisel veri maskeleme · kota (ayar satırı yoksa bugün **sınırsız**, rapor 06) · gerçek sağlayıcı ve model kaydı (bugün sabit metin yazılıyor) · işlem geçmişi.

**Kurumun gördüğü:** Ayarlar › Yapay zekâ: izin durumu, aylık kullanım, bekleyen öneriler. Başka sayfa yok.

**Asistan** kural tabanlı kalır (dış yapay zekâ kullanmama kararı korunur) ve eylem motorundan beslenir: "Şimdi ne yapmalıyım?", "Bu dosyada eksik ne?".

---

## 12. Kullanıcının kendi düzeninin geçişi

| Veri | Bugün nerede | Yeni yapıda | Karar |
|---|---|---|---|
| Menü iğneleri (`Shell.Pins`) | Kullanıcı ayarı | Menü kimliği eşleme tablosuyla sabitlemeye çevrilir | KARAR K-14 |
| Menü düzeni (`Shell.MenuLayout`) | Kullanıcı ayarı | Birebir taşınamaz; kullanıcının kendi kısayolları sabitlemeye çevrilir, kalanı arşivlenir, kullanıcı bilgilendirilir | KARAR K-14 |
| Kayıtlı görünümler (`Shell.SavedViews`) | Kullanıcı ayarı | Eski sorgu parametreleri yeniye çevrilir; çevrilemeyen listelenir | KARAR K-14 |
| Sekme ve pano düzeni (`Shell.BoardTabs`, `Shell.KanbanView`) | Kullanıcı ayarı | Proje kimlikleri korunduğu için taşınır; sekme sırası sabitlenir | |
| Pano düzeni (`AppDashboardLayouts`) | Tablo | Taşınmaz | |
| Tur, sürüm notu, çerez onayı bayrakları | Kullanıcı ayarı | **Taşınır**; yoksa herkese yeniden açılır | |
| Tema, yoğunluk, çubuk modu | Tarayıcı | Alan adı aynı kalırsa durur; sunucuya alınması önerilir | |
| Çevrimdışı masraf kuyruğu | Tarayıcı | Sunucudan görülmez; ayrıntı [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) §10 | |
| Eski adresler | Bildirim, e-posta, takvim, yer imi | Kalıcı yönlendirme tablosu; kayıt kimlikleri aynı | |

---

## 13. Kaybolmayı engelleyen kurallar

1. **Neredeyim:** her kayıt sayfasının başlığı kayıt adını, türünü ve durumunu söyler.
2. **Sırada ne var:** her kayıtta en çok bir birincil düğme ve "sıra kimde".
3. **Ne kadar yol kaldı:** hibe dosyasında altı aşamalı sabit şerit, projede dört durum.
4. **Nereden geldim:** listeden gelen, listeye aynı süzgeç ve aynı satırla döner.
5. **Aradığımı bulurum:** arama her yerden açılır; boş halinde son açılanlar durur.
6. **Tek kapı:** bir işi yapmanın tek yolu vardır.
7. **Pencere içinde pencere yok:** kayıt ya yan panelde ya tam sayfada açılır; her durumun adresi vardır.
8. **Boş ekran yol gösterir:** ne olduğunu, neden boş olduğunu ve tek düğmeyle ne yapılacağını söyler.
9. **Geri alınabilir:** silme geri alınabilir; yarım kalan form taslak olarak durur.
10. **Tek sözlük:** "Hibe dosyası", "Çağrı", "Dilim", "Hareket" her yerde aynı anlamda kullanılır.

---

## 14. Öneriler

| Kimlik · Öncelik | Mevcut sorun | Önerilen çözüm | Kullanıcıya faydası | Teknik faydası | Maliyet ve karmaşıklık | Risk | Bağımlılık | Kabul ölçütü |
|---|---|---|---|---|---|---|---|---|
| **D-01 · P1** Eylem sözleşmesi | Düğmeler her sayfada ayrı kurallarla çiziliyor; hibe alanında iki kural çelişiyor | Durum makineleri + tek eylem çözücü; yanıtta `eylemler` | Yanlış düğme görmez; sırasını bilir | Yetki ve durum kuralı tek yerde; test edilebilir | Orta: her kayıt türü için makine yazılır | Kuralların eksik yazılması; bugünkü davranışla fark | Hamle 1 bitmiş olmalı | Seçilen 20 kayıt × 5 rol için beklenen eylem tablosu testle doğrulanır |
| **D-02 · P1** Tek Ana Sayfa ve iş kuyruğu | Üç başlangıç ekranı; sayılar tutarsız | K-01 + iş kuyruğu okuma modeli | Tek yere bakar | Pano sorguları tek indeksli okumaya iner | Orta | Kuyruğun olaylarla sapması | D-01 | Gecelik yeniden üretimle fark sıfır; ilk boyama için API çağrısı ≤ 2 |
| **D-03 · P1** İki kabuk | İşletim araçları kurum menüsünde | Kurum ve işletim kabukları | 8 öğelik menü | Yetki yüzeyi ayrışır | Orta: yönlendirme ve izin ayrımı | Danışmanın iki kabuk arasında gidip gelmesi | Ön yüz kabuğu | Kurum kullanıcısına işletim yolu hiçbir koşulda dönmez (test) |
| **D-04 · P1** Tek hibe dosyası sayfası | 51 sayfa, 4 aşama ekseni, iki proje kurma yolu | K-05; aşama tek alan; proje tek kapıdan doğar | Dosyanın her anı tek yerde | Çift veri biter | Yüksek: veri dönüşümü içerir | Eski dosyalarda aşama uyuşmazlığı | Taşıma G3 hibe dilimi | Eski ve yeni aşama dağılımı kurum başına eşit |
| **D-05 · P1** Proje beş sekme, finans içeride | 12 görünüm; proje ayrıntısı yaklaşık 8 servisi sırayla çağırıyor | K-07 | Bütçe ile işi aynı yerde görür | Ekran sorgusu teke iner | Orta | Sekme başına yük | D-01 | Üst bölüm tek istekle gelir |
| **D-06 · P2** Arama ana gezinme | 4 kayıt türü; son açılanlar yok | Bütün kayıt türleri, "tümünü gör", son açılanlar, kayıt sabitleme | Menüye girmeden kayda ulaşır | Tek arama ucu | Orta | Arama indeksinin kiracı sızıntısı | Kiracı kapsamı kuralı | Başka kurumun kaydı hiçbir aramada dönmez (test) |
| **D-07 · P2** Üye rolü ve davet | İş yapan ama yönetmeyen kişi için rol yok; parolayı yönetici belirliyor | Üye şablonu; e-posta daveti | Ekip dakikalar içinde kurulur | Parola yöneticinin elinden çıkar | Düşük-orta | E-posta teslimi | E-posta altyapısının doğrulanması | Davet → ilk giriş, yönetici parola görmeden tamamlanır |
| **D-08 · P2** Menü özelleştirmeyi küçült | Kayıtlı düzen kodu eziyor | Yalnız gizle ve sabitle | Yeni düzen herkese ulaşır | Menü kodu sadeleşir | Düşük | Düzenini özelleştirmiş kullanıcının tepkisi | Canlı sayım | Geçişte her kullanıcının kısayolu sabitlemede durur |
| **D-09 · P3** Proje bazlı görünürlük | Kurum içinde herkes her projeyi görür | Kurum ayarı; açıkken yalnız üyeler | Büyük kurumda gizlilik | Yetki modeli netleşir | Yüksek: her sorguya üyelik koşulu | Performans ve unutulan sorgu | D-01, üyelik modeli | Üye olmayan kullanıcı hiçbir uçtan proje verisi alamaz (test) |

---

## 15. Bu belgenin bıraktığı açık kararlar

KARAR K-14 (düzen geçişi) · KARAR K-16 (proje bazlı görünürlük) · KARAR K-17 (görev geçiş kuralı) · KARAR K-18 (kurumun danışmansız ilerlemesi) · KARAR K-19 (temel pakette hibe) · KARAR K-21 (açılış ekranı) · KARAR K-22 (AI Merkezi ve otomatik yayın). Tam liste: [README.md](README.md) §6.

## 16. Diğer belgelerin bu belgede bulduğu eksikler

Bu belge ilk yazıldı; ondan türeyen belgeler aşağıdaki boşlukları saptadı. Çözüm önerileri ilgili belgededir; burada yalnız yön verilir.

| Eksik | Yön | Ayrıntı |
|---|---|---|
| Masrafı kim girer, kim kesinleştirir (§6'da Proje Sorumlusu "salt okunur", Üye "masraf yakalar" çelişkisi) | Herkes taslak yakalar; Finans Sorumlusu kesinleştirir (**KARAR K-29**) | F §5 |
| `plan.onayla` kimde; bütçe revizyonunu kim onaylar | Kurum yöneticisi onaylar, danışman inceler (**KARAR K-30**) | E §10.3 |
| Fatura ve ödeme, para hareketi, abonelik, kayıt talebi durum kümeleri; proje dilimindeki "kısmi tahsil" ve "itirazlı" | Durum matrisleri E belgesindedir ve geçerlidir | E §4 |
| Dosyanın uç durumları (geri çekildi, kaçırıldı, uygun değil), kapatma ve yeniden açma, süre uzatımı | E belgesindeki matris geçerlidir | E §4, C §12 |
| `eylemler` sözleşmesinde onay ve geri alınabilirlik alanı; `sahibi` alanının değerleri | Sözleşmeye `onayGerekli` ve `geriAlinabilir` eklenir; `sahibi` dört değer alır | E §3 |
| Menüde yeri yazılmamış kavramlar: çağrısız proje fikri, yer imleri, hesapsız talepler, çağrıyı kurumlara gönderme, dış takvim ve iCal, kuruma özel kur, görev şablonları, proje kategorileri, kurum parametre tanımları | Fikir ve yer imleri → Hibeler › Dosyalarım; hesapsız talepler ve çağrı gönderme → işletim Dosyalar ve Katalog; takvim bağlantıları → Ayarlar › Bağlantılar; kur, şablon, kategori, parametre → Ayarlar › Kurum | F §5 |
| O-09'un adresi (kendi adresi mi, Sistem'in altı mı) | README §5 geçerlidir: kendi adresi | — |
| `Funnel` sayfası §4'te birleşiyor, §9.3'te ölü sayılıyordu | Ölü olan `Pipeline`'dır; `Funnel` O-03'e birleşir (düzeltildi) | EK-A §6.1 |
| "Kurum" sözcüğü hem müşteri hem fon veren için kullanılıyor | Müşteri = **kurum**; fon veren = **fon sağlayıcı** | C §12 |
