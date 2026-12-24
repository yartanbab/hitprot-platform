# F · Ekran tasarım spesifikasyonu

> Sözlük, etiketler, öncelikler, yol kısaltmaları ve ekran kimlikleri: [README.md](README.md). Menü, roller, Ana Sayfa bölümleri ve sıradaki adım modeli: [NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) (aşağıda **D**). Bu belge **HEDEF** tasarımdır; bugünkü durumu anlatan her satırın kanıtı yanında verilmiştir.

## 0. Nasıl okunur

- **Kapsam.** APYA Platform'un yeniden kurulacak ön yüzündeki 36 ekran: 24'ü tam (12 maddelik), 12'si kısa tanımla. Ekran adresleri README'deki tabloyla aynıdır; herkese açık adresler bugünkü haliyle korunur.
- **Ekran kimliği ile karar kimliği karışmasın.** `K-05` bir **ekrandır** (Hibe Dosyası). README'deki karar sicili de `K-nn` kullanır; bu belgede kararlar her zaman **"KARAR K-nn"** diye yazılır. `O-nn` işletim (danışman) ekranı, `G-nn` hesapsız (herkese açık) ekrandır.
- **12 madde.** 1 amaç · 2 birincil kullanıcı · 3 geliş nedeni · 4 temel bilgi (en çok 7–9 öğe) · 5 ikincil ve gelişmiş bilgi · 6 birincil aksiyon · 7 ikincil aksiyonlar · 8 bağlamsal bağlantılar · 9 boş durum · 10 yüklenme ve hata · 11 yetki ve kayıt durumuna göre davranış · 12 performans ve veri yükleme.
- **Her tam ekranın altında iki paragraf vardır.** *Bugünkü karşılığı ve fark* yalnız denetim raporlarında ya da kaynakta kanıtı olanı söyler. *Sorgulananlar* o ekranda kaldırılan pencere, sekme, alan ve tekrarları sayar.
- **Kanıt gösterimi.** `rapor 03 §4` = denetim raporu ve bölümü (01 hibe · 02 proje/görev/takvim · 03 finans · 04 belge/form/aktarım · 05 kimlik/kiracı/yetki · 06 yapay zekâ · 08 kabuk/ön yüz · 09 performans · 10 bildirim/işletim · 11 rakipler). `P/Grants/Wizard.js:448` = dosya ve satır; kısaltmalar README'dekiyle aynıdır (`P/` = `W/Pages/`, `JS/` = `W/wwwroot/dynamic-assets/src/`, `A/`, `D/`, `DS/`, `W/`).
- **"bugün yok"** = hedefte önerilen, bugünkü depoda bulunmayan özellik. **HEDEF** = ulaşılmak istenen, ölçülmemiş sayı. **ŞÜPHE / TAHMİN / DOĞRULANMADI** README'deki anlamlarıyla kullanılır. Kaynak yalnız statik okundu; hiçbir şey çalıştırılıp ölçülmedi.
- **Değişmeyen ürün kararları.** Finans yalnız proje finansıdır (cari, mizan, kasa, yıl sonu kur değerleme yok). Hibe dosyası beş sekmelidir ve program künyesi kartı taşır. Asistan dış yapay zekâ kullanmaz. Tema seçimi kullanıcınındır (açık, koyu, sistem); tek temaya zorlama önerilmez. Alt görev derinliği en çok 10'dur (`DS/Tasks/TaskConsts.cs:18`). LGBT/trans desteği içeren çağrı ve kuruluşlar kataloğa alınmaz (O-04, O-05).

---

## 1. Ortak standartlar

### 1.1 Sayfa türleri

Her ekran aşağıdaki beş türden birine uyar. Tür, yerleşimi ve yasakları belirler; ekran tanımları yalnız türden sapmayı yazar.

| Tür | Yerleşim | Zorunlu öğeler | Yasaklar |
|---|---|---|---|
| **Liste** | Başlık · süzgeç çubuğu · tablo (ya da pano/takvim görünümü) · satıra tıklayınca yan panel ya da kayıt sayfası | Sonuç sayısı; etkin süzgeçlerin çip olarak görünmesi; sütun başlığından sıralama; boş durum; `+ Yeni` (yetki varsa) | İstemcide süzme ya da sayfalama; tavansız liste; tıklanınca hiçbir yere gitmeyen sayı kartı; satır başına 2'den çok görünür düğme |
| **Ayrıntı (kayıt)** | Başlık bölgesi (§1.3) · sabit sıralı sekmeler · sekme içeriği · sağda kayıt geçmişi (açılır) | Kayıt adı, türü, durumu; en çok bir birincil düğme; "sıra kimde"; sekme adreste (`?sekme=`) | Sekme içinde sekme; kullanıcının sekme sırasını ya da görünürlüğünü değiştirmesi; işlem sonrası tam sayfa yenileme; aynı kaydın ikinci ayrıntı sayfası |
| **Oluşturma** | Bağlamda açılan kısa form (yan panel); en çok 5 zorunlu alan; "Daha fazla" ile kalanlar | Bağlamdan ön doldurma (proje, para birimi, kurum); kayıt doğunca ayrıntıya geçiş; taslak | Aynı işi yapan ikinci form; zorunlu olmayan alanı ilk ekranda göstermek; sıralı olmayan işte sihirbaz |
| **Düzenleme** | Ayrı sayfa yok: alan yerinde düzenlenir ya da kaydın yan paneli açılır | Alan bazlı kaydetme; sürüm damgası; çakışmada fark gösterimi; geri al | Ayrı "Düzenle" sayfası ya da penceresi; bütün kaydı geri gönderen kaydetme; oluşturmada verilip sonradan değiştirilemeyen alan (gerekçesi yazılmadıkça) |
| **Rapor** | Dönem ve kapsam seçici (adreste) · özet sayılar · döküm tablosu · dışa aktarma | Her sayı kendi listesine iner; para birimi başına ayrı toplam; "şu anda hesaplandı: …" zamanı | Kaynağı olmayan kart; karışık para birimini tek toplamda göstermek; karar değiştirmeyen grafik |

**Bugünkü durum (kanıt).** 201 `@page` ve adında "Modal" geçen 76 dosya vardır; her geçiş tam sayfa yüklenir; `location.reload` 26 betikte ve 4 cshtml'de geçer (rapor 08 §5). Proje düzenleme ayrı sayfadır ve para birimi, müşteri, hibe bağı orada değiştirilemez (rapor 02 §3). Proje ayrıntısında gider, gösterge ya da ekip değişince sayfa baştan yüklenir (`P/Projects/ProjectDetails.js:1009-1044, 1294`).

### 1.2 Yan panel, tam sayfa, pencere

| Yüzey | Ne zaman | Kurallar |
|---|---|---|
| **Yan panel** | Listeden ayrılmadan bakılan ve düzenlenen kısa kayıt: görev (K-09), belge (K-14), para hareketi (K-12); kısa oluşturma formları | Kendi adresi vardır (`/gorevler/{id}`); doğrudan açılınca aynı içerik tam sayfa genişliğinde çizilir; `Esc` kapatır ve liste konumu korunur; dar ekranda tam ekrandır |
| **Tam sayfa** | Kendi sekmeleri ve yaşam döngüsü olan kayıt: hibe dosyası, proje, çağrı, kurum kartı, program künyesi | Başlık bölgesi (§1.3) zorunludur; sekme adresin parçasıdır |
| **Pencere (modal)** | Yalnız: geri alınamaz eylem onayı, gerekçe isteyen durum değişikliği (en çok 3 alan), dosya önizleme | Pencere içinde pencere **yoktur**; panelden ikinci panel açılmaz (içerik aynı panelde değişir, "‹ geri" ile dönülür); pencerede sekme yoktur |

Uzun form hiçbir zaman pencerede açılmaz. Bugün dört ayrı pencere uygulaması vardır: `<abp-modal>` 57, Bootstrap `.modal` 18, Radix Dialog, SweetAlert (rapor 08 §7); görev oluşturma penceresi 16 alan taşır (rapor 02 §3).

### 1.3 Başlık bölgesi

Ayrıntı sayfalarının ve yan panellerin başlığı tek bileşendir (bugün üç ayrı başlık uygulaması var: `apya-page-head` 17 kullanım, üst çubuk başlığı, `data-page-description`; rapor 08 §7).

| Öğe | Kural |
|---|---|
| Ekmek kırıntısı | Yalnız iki düzeyden derin sayfada; kayıt adıyla (bugün yalnız "bölüm › sayfa", kayıt adı yok: `W/wwwroot/js/apya-topbar-shell.js:211-213`) |
| Kayıt adı ve türü | Ad büyük, tür küçük etiket ("Hibe dosyası", "Proje", "Görev GRV-128") |
| Durum | Tek rozet; rengin yanında her zaman metin |
| Aşama şeridi | Hibe dosyasında 6 sabit aşama, projede 4 durum; geçmiş aşamalara bakılabilir, bakmak aşamayı değiştirmez (bugün de böyle: `P/Grants/_GrantFileHeader.cshtml:30-42`) |
| Birincil düğme | En çok bir tane; sunucunun gönderdiği `eylemler` içindeki `birincil` kayıt; yoksa düğme çizilmez |
| "Sıra kimde" | "Sıra: Danışmanda · 3 gündür" ya da "Sıra: Sizde · son gün 12.01"; engel varsa nedeni |
| İlgili kayıt etiketleri | En çok 4 (çağrı, proje, hibe dosyası, kurum); tıklanır |
| `⋯` menüsü | İkincil eylemler; tehlikeli olan en altta ve ayrık |
| Liste bağlamı | Listeden gelindiyse "‹ Geciken görevler (3 / 12) · Sonraki ›" |
| Danışman şeridi | Danışman bir kurumun kaydına bakıyorsa: "Danışman olarak görüntülüyorsunuz: {kurum}" |

Bugün hibe dosyası başlığındaki "Sıradaki iş" düğme değil düz metindir (`P/Grants/GrantFileHeader.js`, `nextRow`; rapor 01 §1.6); hedefte aynı satır birincil düğmedir.

### 1.4 Tablo kuralları

| Konu | Kural | Bugün (kanıt) |
|---|---|---|
| Sütun | Varsayılan en çok 7; ilk sütun kayıt adı; fazlası "Sütunlar" menüsünden | Üç tablo uygulaması: DataTables 13 betik, düz `<table>` 47 cshtml, React `DataTable` (rapor 08 §7) |
| Sıralama | Sunucuda; tek sütun; adreste | Fatura süzgeci yalnız yüklenen sayfada çalışır (`P/Invoices/index.js:70-82`) |
| Süzgeç | Adresin parçası; paylaşılan bağlantı aynı sonucu verir | `[data-filter]` yalnız 6 cshtml'de (rapor 08 §1) |
| Kayıtlı görünüm | Kişisel; ad satır içinde yazılır | Ad `window.prompt` ile sorulur (`W/wwwroot/js/apya-saved-views.js:82`) |
| Sayfalama | İmleçli, 50 satır; "Daha fazla yükle" ya da kaydırma | Kanban ve Gantt 1000 tam kayıt çeker; proje listesi 500'e kadar kendiliğinden yükler (rapor 09 §6) |
| Toplu işlem | Seçim çubuğu; tek istek; sonuç "7 kayıt güncellendi · Geri al" | Toplu işlem kayıt başına istek atar (rapor 02 §7) |
| Dışa aktarma | Etkin süzgecin sonucu; büyükse arka planda hazırlanır, Gelen Kutusu'na düşer | Dışa aktarma 10.000 satır tavanlı ve yalnız danışmanda (rapor 04 §3) |
| Satır eylemi | Satıra tıklamak kaydı açar; satır sonunda en çok bir görünür eylem ve `⋯` | Kurum listesinde her satırda aynı 9 eylem (rapor 05 §3) |
| Sayılar | Sağa hizalı, tutar para birimiyle; boş değer "—" | `/Incomes` tutarı para birimsiz (`P/Incomes/Index.js:52`) |

### 1.5 Form kuralları

- **Alan sayısı.** İlk görünümde en çok 7 alan, en çok 5'i zorunlu. Gerisi "Daha fazla" altında.
- **Aşamalı açıklama.** Alan, yalnız önceki yanıt onu anlamlı kılıyorsa görünür (örnek: fatura no yalnız "belge türü: fatura" seçilince).
- **Doğrulama anı.** Alan terk edilince alan hatası; gönderimde kayıt düzeyi hata. Hata metni ne yapılacağını söyler. Sunucu hatası alanına bağlanır.
- **Taslak.** Uzun formlar sunucuda kendiliğinden taslak olur ve başka cihazda sürer (bugün proje taslağı yalnız tarayıcıda: `localStorage`, rapor 02 §3). Kaydedilmemiş değişiklikle çıkışta uyarı (bugünkü `useDirtyGuard` davranışı korunur).
- **Zorunlu alan.** Etikette "zorunlu" işareti; isteğe bağlı alan işaretlenmez. Zorunlu alan sayısı formun başında söylenmez, form kısa tutulur.
- **Yeniden girişi önleme.** Bilinen değer önceden dolu gelir: bağlamdaki proje, projenin para birimi, kurum profilindeki unvan ve vergi numarası, son kullanılan kategori. Kullanıcıya iki kez sorulan her alan hata sayılır (bugünkü örnekler §4).
- **Seçiciler.** Kişi, proje, kurum seçicileri yazdıkça arar; liste önceden yüklenmez. Kimlik (GUID) hiçbir zaman elle yazılmaz.
- **Para ve tarih girişi.** Tek para alanı (tutar + birim birlikte); tek tarih alanı. Bugün iki ayrı para girişi vardır (`apya-money-input`, React `MoneyInput`; rapor 08 §7).

### 1.6 Durumlar

| Durum | Davranış |
|---|---|
| **Boş (ilk kullanım)** | Ne işe yaradığını bir cümleyle söyler ve tek birincil eylem sunar. Yetkisi olmayana eylem yerine "kimden isteyebilirsiniz" yazar. |
| **Boş (süzgeç sonucu)** | "Bu süzgeçle kayıt yok" ve "Süzgeçleri temizle". İlk kullanım metni gösterilmez. |
| **Yüklenme** | İskelet; üst bölüm tek istekte gelir, sekmeler kendi iskeletini gösterir. Dönen çark yalnız düğme içinde. |
| **Hata** | Bölüm bazlı: bir bölüm düşerse diğerleri çalışır. "Yeniden dene" ve destek için hata kimliği. Sessiz hata yoktur (bugün iğne, rozet ve arama hataları kullanıcıya söylenmiyor; rapor 08 §8). |
| **Çevrimdışı** | Üst bant; önbellekteki sayfalar salt okunur açılır; yazma eylemleri pasif. Tek istisna masraf yakalama kuyruğudur (K-12). Önbellek kullanıcıya ve kuruma bağlıdır (bugün HTML önbelleği kullanıcıya bağlı değil: `W/wwwroot/sw.js:139-142`, ŞÜPHE). |
| **Yetkisiz** | Sayfa düzeyinde: neden göremediği ve kimin yetki verebileceği. Eylem düzeyinde: yetkisiz eylem sunucudan hiç gelmez, çizilmez. |
| **Engelli eylem** | Yetki var ama koşul yok: düğme görünür ve pasiftir; `engelNedeni` altında yazar ("Plan onayı bekleniyor"). |
| **Salt okunur kurum** | Paketi biten kurumda üst bant: "Paketiniz {tarih} tarihinde bitti; kayıtlarınız salt okunur." Okuma, arama, dışa aktarma açık; yazma eylemleri pasif ve nedeni yazılı; banttaki tek düğme "Paketi yenile" (K-20). Bugün ayrı sayfadır (`P/Subscription/ReadOnly`, `ReadOnlyTenantMiddleware`; rapor 05 §2). |
| **Kapalı kayıt** | Kapalı proje ve kapalı hibe dosyası yazmaya kilitlidir; tek eylem "Yeniden aç" (gerekçeli). Bugün kilit kısmidir (rapor 02 §2.3; `A/Grants/GrantImplementationAppService.cs:206-213, 321`). |

### 1.7 Para ve tarih gösterimi

- Tutar **her zaman** para birimiyle yazılır: `12.500,00 EUR`. Sabit "₺" simgesi yoktur. Bugün hibe dosyası tarafında birçok yerde sabit ₺ basılır (`P/Grants/Implementation.js:37, 230-232`; `DetailHost.js:131,160,243`; `Wizard.js:448-452`; `_GrantFileSummary.cshtml:33`; rapor 01 §4.3).
- **Karışık para birimi toplanmaz.** Toplam, para birimi başına ayrı satırdır. Kur çevirisiyle tek toplam gösteriliyorsa kur ve kur tarihi yanında yazar. Bugün pano birimleri toplayıp baskın birimle etiketler (`A/Dashboard/DashboardAppService.cs:812-825`; rapor 08 §3).
- Kur yoksa tutar **"hesaplanamadı"** olarak gösterilir, sıfır olarak değil (bugün `BookAmount = 0`, ayrı işaret yok; rapor 03 §1.3).
- **Son tarihler** tarih ve kalan günle birlikte: "12.01.2027 · 19 gün kaldı", geçtiyse "3 gün gecikti". Kapanmış ya da iptal kayıt "gecikmiş" sayılmaz (bugün takvimde iptal görevler gecikmiş görünür; rapor 02 H10).
- **Gün alanları** (son başvuru, rapor günü, gider tarihi) saat dilimsiz gündür; kayar değildir. **An alanları** (toplantı, yorum, hareket zamanı) kullanıcının saat diliminde gösterilir, sunucuda UTC tutulur (KARAR K-25).
- Göreli zaman ("2 saat önce") yalnız son 7 gün için; üzerine gelince tam tarih.

### 1.8 Geri bildirim

- **Kaydedildi.** Alanın yanında kısa "Kaydedildi" işareti; ayrı bildirim balonu yok. Bugün `abp.notify` 166 yerde çağrılır (rapor 08 §7).
- **Geri al.** Silme, durum değiştirme ve toplu işlemden sonra 10 saniye "Geri al". Geri alınamayan eylem önceden yazılı onay ister (bugünkü `apya.confirm` yazılı onay kuralı korunur: `W/wwwroot/js/apya-confirm.js`).
- **Tamamlandı → sıradaki.** Birincil eylem bitince yanıt `sonraki` alanını taşır: "Tamamlandı. Sıradaki: Sözleşmeyi yükle" ve tek düğme. Sıradaki iş başkasındaysa: "Sıra danışmanda; size haber vereceğiz."
- **Uzun işler.** 3 saniyeyi aşan iş (dışa aktarma, belge okuma, paket hazırlama) arka plana alınır; ilerleme başlıkta küçük gösterge, sonuç Gelen Kutusu'nda.
- **Çakışma.** Kayıt başkası tarafından değiştiyse kaydetme reddedilir ve fark gösterilir: "Sizinki / Güncel"; alan alan seçilir. Bugün görev kaydı sürüm damgasız tam nesne gönderir, son yazan kazanır (`JS/task-detail/taskUpdateDto.js`; rapor 02 §4.4).

### 1.9 Erişilebilirlik, klavye, yoğunluk, mobil

- **Erişilebilirlik.** WCAG 2.2 AA (HEDEF). Renk tek başına anlam taşımaz; odak görünür; panel ve pencere odağı tutar ve kapanınca geri verir (bugünkü `apya-modal-a11y` davranışı taşınır); canlı bölgeler durum değişimini okur.
- **Klavye.** `Ctrl K` arama; `N` bağlama duyarlı yeni; `Esc` panel kapat; listede ok tuşları ve `Enter`; `J/K` sonraki/önceki kayıt; `?` kısayol listesi.
- **Yoğunluk ve tema.** Rahat ve sıkı yoğunluk; açık, koyu, sistem teması. Tercih sunucuda saklanır (bugün bir kısmı cihazda, bir kısmı sunucuda; rapor 08 §8 #11). Belirteçler bugünkü `JS/styles/tokens.css` dosyasından taşınır.
- **Mobil.** Alt çubuk: Ana Sayfa · Görevler · `+` · Hibeler · Daha fazla (D §3). Tablolar kart listesine döner (ad, durum, tarih, tutar); yan panel tam ekran; sekmeler yatay kayar. Mobilin öncelikli iki işi masraf yakalama ve görev güncellemedir; tasarım bu ikisinde tek elle kullanım hedefler.
- **Dil.** Metinler koda gömülmez (bugün 42 sayfa başlığı gömülü; rapor 08 §8 #10). İlk sürüm Türkçe ve İngilizce.

### 1.10 Yapay zekâ önerisi kalıbı

Yapay zekânın ürettiği her şey **öneri kaydıdır**; kullanıcı kabul edene kadar veri değildir. Tek bileşen her yerde aynı görünür.

| Öğe | Kural |
|---|---|
| Hedef alan ve önerilen değer | "Bütçe kalemi · Personel · 240.000,00 TRY" |
| Kaynak alıntısı | Belgeden birebir kısa alıntı; alıntısız öneri gösterilmez |
| Sayfa | "s. 14"; tıklayınca belge o sayfada açılır |
| Güven | Üç düzey (yüksek · orta · düşük) ve nedeni; sabit yüzde yazılmaz (bugün görev taslağında güven sabit 95; rapor 02 H13, rapor 06 §5) |
| Karar | Satır satır **Kabul · Düzelt · Reddet**; "Tümünü kabul et" yalnız para, tarih ve taahhüt içermeyen satırlarda |
| İz | Kabul edilen alanda "öneriden dolduruldu" işareti; kim, ne zaman kabul etti |
| Eksik okuma | Belge kesildiyse uyarı: "Belgenin ilk N sayfası okundu" (bugün uzun metin sessizce kesilir; rapor 06 §5) |
| İzin | Kurum izni yoksa öneri üretilmez; kart yerine "Yapay zekâ izni kapalı · Ayarlar" (K-23) |

Bugünkü iki iyi örnek bu kalıbın temelidir: belgeden kurum verisi (sayfa, alıntı, güven; öneri başına kabul/düzelt/ret; `A/Grants/FirmDataExtractionAppService.cs`) ve sözleşmeden plan önerisi (`A/Grants/GrantContractAppService.cs:187,209`; rapor 06 §4). Kullanılmayan `SuggestionCard` ve `ConfidenceMeter` parçaları depoda hazırdır (`JS/components/ai/`).

---

## 2. Ortak bileşen seti

Sol sütun rapor 08 §7'deki bugünkü desenlerdir; sağ sütun hedefteki tek karşılıktır.

| Desen | Bugün (kanıt: rapor 08 §7) | Hedef bileşen | Not |
|---|---|---|---|
| Sayfa başlığı | 3 uygulama (`apya-page-head` 17 kullanım, üst çubuk başlığı, `data-page-description`) | `KayitBasligi` / `SayfaBasligi` | §1.3 |
| Tablo | 3 uygulama (DataTables 13 betik, düz tablo 47 cshtml, React `DataTable`) | Sunucu taraflı tek `Tablo` | §1.4 |
| Süzgeç | 3+ uygulama (`[data-filter]` 6 cshtml, sayfaya özel formlar, React) | Adrese yazan `SuzgecCubugu` + kayıtlı görünüm | |
| Sekme | 15 uygulama (`nav-tabs` 6 dosya, en az 14 `apya-*-tabs`) | Tek `Sekmeler`; durum adreste; sıra sabit | Kullanıcı sırası saklanmaz |
| Pencere | 4 uygulama (`<abp-modal>` 57, `.modal` 18, Radix, SweetAlert) | Tek `Pencere`; yalnız §1.2'deki üç durumda | |
| Yan panel | 3 uygulama (Radix `Sheet`, görev paneli, jQuery panelleri) | Tek `KayitPaneli` | Adresli |
| Onay | 4 yol (`abp.message.confirm` 31, `Swal.fire` 19, `apya.confirm` 2, React `confirmAsync`) | `apya.confirm` kuralı tek yol | Yazılı onay kuralı aynen |
| Bildirim balonu | 2 yol (`abp.notify` 166 çağrı + 33 cshtml, React `Toast`) | Tek `Bildirim`; "Geri al" taşıyabilir | §1.8 |
| Boş ve hata | 3 uygulama (`_EmptyState` 27, `apya.loadState`, React `EmptyState`); görsel dil ortak | Tek `BosDurum` / `HataDurumu` | Görsel dil taşınır |
| Metrik kartı | 3+ uygulama (`_KpiCard` 9 ve diğerleri) | Tek `SayiKarti`; bir listeye inmesi zorunlu | Tıklanamayan kart yayınlanmaz |
| Grafik | 2 yol (chart.js 7 cshtml, React SVG) | Tek SVG grafik seti; yalnız kullanılanlar | Kullanılmayan 10 grafik türü taşınmaz |
| İçe aktarma | 1 taban (`_ExcelImportModal`, 15 pencere) | Tek `AktarimAkisi`: şablon → eşleme → önizleme → hata satırları → yazma | En iyi durumdaki desen |
| Pano | 1 (`_KanbanBoard` + `apya-kanban`) | `Pano`; sütun başına sayfalı | Davranış korunur |
| Para girişi | 2 (`apya-money-input`, React `MoneyInput`) | Tek `ParaAlani` | §1.5 |
| Kirli form koruması | 2 (`apya-dirty-guard`, `useDirtyGuard`) | Tek kanca | |

**Hedefte eklenen, bugün ortak bileşen olarak bulunmayanlar (bugün yok):** `AsamaSeridi` (hibe dosyasında sayfaya özel hali var), `EylemCubugu` (sunucudan gelen `eylemler` listesini çizer), `OneriKarti` (§1.10), `DosyaBirakmaAlani` (parçalı, yeniden denenebilir yükleme), `IlgiliKayitEtiketi`, `DurumBandi` (salt okunur, çevrimdışı, danışman), `KisiSecici` / `KayitSecici` (yazdıkça arayan), `KomutPaleti` (arama ve eylem).

**Aynen taşınmaya değer olanlar (rapor 08 §5):** tasarım belirteçleri (`JS/styles/tokens.css`: açık/koyu tema ve yoğunluk) · `apya.confirm` ve yazılı onay kuralı · `httpClient` hata ve yeniden deneme davranışı · sorgu önbelleği varsayılanları · `optimisticList` · `useDirtyGuard` · `storageScope` (kullanıcı ve kuruma bağlı yerel depolama) · `mountIsland` hata sınırı · `loadState` üç durumu · `apya-modal-a11y` odak yönetimi · tek içe aktarma tabanı · belge listesinin sayfalı ve yalın sorgu kalıbı (rapor 09 §3.2) · hafif proje seçici ucu (`P/Tasks/index.js:661-664`).

**Taşınmayacaklar:** kullanıcının sekme sırası ve görünürlüğünü saklayan sekme sistemi; kişiselleştirilebilir pano düzeni; menüde grup kurma; kullanılmayan `AdaptiveShell`, `DateRangePicker`, `HoldButton` (rapor 08 §7).

---

## 3. Ekran tanımları

Ortak olan her şey §1'dedir; tablolar yalnız ekrana özgü olanı yazar. "Ekran sorgusu" = üst bölüm için gereken her şeyi tek istekte getiren uçtur; `eylemler` listesi her kayıt yanıtının içindedir, istemci ayrıca yetki sormaz. Sayılar HEDEF'tir.

### 3.1 Kurum kabuğu · tam tanımlar

### K-01 · Ana Sayfa (`/`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | "Bugün benden ne bekleniyor?" sorusunu tek ekranda yanıtlamak ve kullanıcıyı işin yapılacağı kayda götürmek. |
| 2 | Birincil kullanıcı | Kurumun her rolü; içerik role göre değişir (D §6). Danışmanın karşılığı O-01'dir. |
| 3 | Geliş nedeni | Oturum açılışı; logo; bir işi bitirdikten sonra "başka ne var?". |
| 4 | Temel bilgi | **Sıradaki işin** (en çok 3 kart: kayıt adı, eylem, son gün) · **Bekleyenler** ("Bende" / "Başkasında", katlı) · **Yaklaşan tarihler** (14 gün, en çok 7 satır) · **Risk altında** (en çok 5 satır) · **Genel durum** (en çok 4 sayı; yalnız yönetici ve sorumlu roller). |
| 5 | İkincil bilgi | Son görüntülenen 10 kayıt (kenarda); ilk kurulum adımları (tamamlanana kadar); paket bitiş uyarısı (30 gün kala). |
| 6 | Birincil aksiyon | İlk "Sıradaki işin" kartındaki eylem düğmesi (örnek: "Sözleşmeyi yükle"). Sayfanın kendine ait ayrı bir düğmesi yoktur. |
| 7 | İkincil aksiyonlar | Kartı ertele (yarın, haftaya); "Tümünü gör" → Görevler › Benim işlerim; `+ Yeni` üst çubukta. |
| 8 | Bağlamsal bağlantılar | Her kart ve her sayı kendi kaydına ya da süzülmüş listesine gider; Yaklaşan tarihler → Takvim (aynı aralık); Risk → ilgili kaydın ilgili sekmesi. |
| 9 | Boş durum | Yeni kurum: üç adım (kurum bilgisini tamamla · ekibini davet et · sana uygun hibeyi gör). İşi biten kullanıcı: "Bekleyen işin yok" ve yaklaşan tarihler. |
| 10 | Yüklenme ve hata | Beş bölüm ayrı iskelet; bölüm düşerse yalnız o bölüm "Yeniden dene" gösterir (kısmi yanıt). |
| 11 | Yetki ve durum | İzleyici: eylemsiz kartlar. Finans Sorumlusu: belgesi eksik giderler, beklenen tahsilatlar, bütçe aşımı riski. Üye: yalnız kendi işleri; Genel durum yok. Salt okunur kurum: yalnız "Paketi yenile" eylemi. |
| 12 | Performans ve veri | Tek ekran sorgusu iş kuyruğu okuma modelinden; ilk boyama için en çok 2 API çağrısı (HEDEF, D-02). Sayılar önceden hesaplı; "şu saatte hesaplandı" görünür. Canlı güncelleme olayla; sayfa yoklamaz. |

**Bugünkü karşılığı ve fark.** Üç ayrı başlangıç ekranı vardır: `/Makro` (herkesin açılışı; haber şeridi, makro kartları), `/Dashboard` (4 görünüm sekmesi, 11 kart türü) ve `/Grants/Today` (en çok 3 öne çıkan iş, gerisi katlı) (rapor 08 §2). Hedefin iskeleti `/Grants/Today` kurgusudur; kapsamı hibeden bütün işlere genişler. Farklar: pano kişiselleştirmesi kalkar; kaynağı olmayan "AI önerileri" ve "Proje fazları" kartları yayınlanmaz (`JS/dashboard/cards/AiSuggestionsCard.jsx`; rapor 08 §3); "bekleyen karar" artık taslak fatura sayısı değildir (`A/Dashboard/DashboardAppService.cs:298-324`); kabulden sonra susan Bugün ekranı (`A/Grants/GrantTodayAppService.cs:413-440`) iş kuyruğuyla beslenir. İlk kurulum adımları **bugün yok** (rapor 05 §4).

**Sorgulananlar.** Üç başlangıç ekranı → bir. Kalkanlar: 4 pano sekmesi; 20 göstergelik istatistik bandı (hiçbiri ayrıntıya inmez; soğukta ≈ 37 sorgu, rapor 09 §3.1, ŞÜPHE); 6 slaytlık tanıtım turu (`W/Tour/TourSlideCatalog.cs`); hızlı işlemler ve makro kartları; pano düzenleme. Tekrar: "bekleyen işler" üç ekranda ayrı hesaplanıyordu.

### K-02 · Hibe Keşfet (`/hibe/kesfet`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kuruma uygun açık çağrıları göstermek ve neden uygun olduğunu açıklamak. |
| 2 | Birincil kullanıcı | Yönetici ve Proje Sorumlusu. |
| 3 | Geliş nedeni | Menü › Hibeler; "yeni çağrı" bildirimi; ilk kurulumun üçüncü adımı; danışmanın gönderdiği çağrı. |
| 4 | Temel bilgi | Satır başına: çağrı adı ve fon kurumu · son başvuru ve kalan gün · destek tutarı aralığı (para birimiyle) · destek oranı · uygunluk özeti ("3 ölçüt tamam, 1 eksik") · durum (açık, yakında, kapandı) · kurumun bu çağrıdaki durumu (yer imi, ilgi iletildi, dosya açık). |
| 5 | İkincil bilgi | Uygunluk gerekçesinin dökümü; kaynak ve son kontrol tarihi; geçmiş dönem kazanan sayısı; puanın hesaplandığı zaman. |
| 6 | Birincil aksiyon | Satıra tıklayıp çağrıyı açmak (K-03). Listede ayrı birincil düğme yok. |
| 7 | İkincil aksiyonlar | Yer imi; "Bana uygun değil" (neden seçilir; öneriyi eğitir); süzgeç (sektör, tutar, son gün, fon kurumu); kayıtlı görünüm; "Fikrim var, çağrı arıyorum". |
| 8 | Bağlamsal bağlantılar | K-03; Dosyalarım sekmesi (K-04); kurum profili eksikse "Profili tamamla → daha doğru eşleşme" (K-18). |
| 9 | Boş durum | Profil eksik: "Size uygun çağrıları gösterebilmemiz için 4 bilgi eksik" + K-18 bağlantısı. Uygun çağrı yok: bütün açık çağrılar ve "yeni çağrıda haber ver". |
| 10 | Yüklenme ve hata | Satır iskeleti. Puan hesaplanamadıysa çağrılar yine listelenir, uygunluk sütunu "hesaplanıyor" der. |
| 11 | Yetki ve durum | Temel pakette keşif açık, dosya açma paketle (KARAR K-19); İzleyici ilgi iletemez; Finans Sorumlusu görür (bugün Muhasebe rolünde hibe izni yok; rapor 01 §6). |
| 12 | Performans ve veri | İmleçli 50; uygunluk puanı önceden hesaplı okuma modelinden (gecelik ve profil değişince); liste açılırken puanlama yapılmaz. |

**Bugünkü karşılığı ve fark.** `Grants/Index` (tek dosyada iki ayrı ekran) ve `Grants/Catalog` (rapor 01 §2). Uyum skoru kural tabanlıdır, dış yapay zekâ değildir (`D/Grants/GrantMatchManager.cs:12-16`; rapor 06 §4). Her listelemede bütün açık çağrılar yeniden puanlanır (`A/Grants/GrantRecommendationAppService.cs:531-601`; ŞÜPHE). Yer imi (`GrantBookmark`) ve "ilgilenmiyorum" tepkisi bugün vardır. Tek puan yerine ölçüt dökümü ve kaynak/son kontrol damgası **bugün yok** (rapor 11'deki ayrışma fikri).

**Sorgulananlar.** `Index` ile `Catalog` tek listede birleşir (fark yalnız süzgeçtir). Çağrısız fikir sayfası (`Grants/Idea`) ayrı sayfa olmaktan çıkar, kısa form paneli olur. Yetim `Journey` sayfası (`P/Grants/_MyGrantTabs.cshtml:3-7`) taşınmaz.

### K-03 · Hibe Çağrısı (`/hibe/cagri/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir çağrıya başvurup başvurmamaya karar verdirmek. |
| 2 | Birincil kullanıcı | Yönetici ve Proje Sorumlusu; danışman aynı sayfayı görür. |
| 3 | Geliş nedeni | K-02 satırı; bildirim; danışmanın gönderdiği çağrı; herkese açık katalogdan oturum açarak (G-01). |
| 4 | Temel bilgi | Çağrı adı, fon kurumu, dönem · son başvuru ve kalan gün · destek tutarı aralığı ve para birimi · destek oranı · proje süresi · kimler başvurabilir (kısa) · uygunluk sonucu ve eksikler · kurumun bu çağrıdaki durumu. |
| 5 | İkincil bilgi | **Program künyesi** (genel, başvuru sistemleri ve adresleri, program dosyaları, istenen evrak ve uygun maliyet kalemleri, rapor kuralları) · "Kimler kazandı?" (geçmiş dönem) · kaynak bağlantısı ve son kontrol tarihi · çağrı afişi. |
| 6 | Birincil aksiyon | Duruma göre tek düğme: **Başvuruya başla** (dosya açar, K-05'e geçer) · dosya varsa **Dosyayı aç**. |
| 7 | İkincil aksiyonlar | Yer imi; "Danışmana sor" (dosya açmadan soru); paylaş; program dosyasını indir; takvime ekle. |
| 8 | Bağlamsal bağlantılar | Fon kurumunun diğer açık çağrıları; aynı programın önceki dönemleri; kurum profili (eksik ölçüt varsa ilgili alana). |
| 9 | Boş durum | Künyede girilmemiş alan "Duyuruda belirtilmemiş" ya da "Henüz girilmedi" ayrımıyla yazar (bugün de bu ayrım var: `P/Grants/_GrantFileSummary.cshtml:12-13`). |
| 10 | Yüklenme ve hata | Üst bölüm tek istek; künye ve geçmiş bölümleri açılınca yüklenir. Çağrı kapandıysa sayfa açılır, birincil düğme yerine "Kapandı · benzer çağrılar". |
| 11 | Yetki ve durum | Temel pakette birincil düğme "Paket gerekli" nedeniyle pasif (KARAR K-19). İzleyici: eylem yok. Danışman: "Kurumlara gönder" (O-04'e götürür). |
| 12 | Performans ve veri | Çağrı metni ve künye uzun süre önbelleklenir; uygunluk okuma modelinden; program dosyaları imzalı adresle iner. |

**Bugünkü karşılığı ve fark.** `Grants/Detail` (çağrı, uygunluk, "İlgileniyorum", yer imi: `P/Grants/Detail.cshtml:41-46`) ve `Grants/Program` (künye; sekmeleri `general, systems, files, tasks, documents`: `P/Grants/Program.cshtml.cs:29`; kurum aynı sayfayı salt okunur görür, `:23-24`). "Kimler kazandı?" kartı vardır (`tr.json:4291`; commit `3875a351`). Bugün kurum yalnız **ilgi iletir**; başvuruyu yalnız danışman başlatır (`A/Grants/GrantInterestHostAppService.cs:177`). Hedefte kurum dosyayı kendisi açar (KARAR K-18).

**Sorgulananlar.** İki adımlı ilgi penceresi (`InterestModal`: onay + 8 soruluk proje fikri; `P/Grants/Detail.cshtml:334-401`) kalkar; sorular dosyanın Özet sekmesinde, dosya açıldıktan sonra ve isteğe bağlı sorulur. Çağrı sayfası ile künye sayfası tek sayfada birleşir (künye "ikincil bilgi" bölümüdür). Tekrar: destek oranı, tutar, süre hem çağrıda hem künyede hem dosya özetinde ayrı yazılıyordu; hedefte tek kaynak künyedir.

### K-04 · Hibe Dosyalarım (`/hibe/dosyalar`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kurumun bütün hibe dosyalarını aşamasıyla ve sıradaki adımıyla göstermek. |
| 2 | Birincil kullanıcı | Yönetici ve Proje Sorumlusu. |
| 3 | Geliş nedeni | Menü › Hibeler › Dosyalarım; Ana Sayfa'daki "açık hibe dosyası" sayısı. |
| 4 | Temel bilgi | Satır başına: dosya adı (çağrı) · aşama (6'dan biri) ve ayrıntı durumu · sıradaki adım · sıra kimde · en yakın son gün · talep ya da onaylanan tutar (para birimiyle) · bağlı proje. |
| 5 | İkincil bilgi | Karar sonucu; danışman; son hareket zamanı; kapalı dosyalar (süzgeçle). |
| 6 | Birincil aksiyon | Satırı açmak (K-05). Satır sonunda sıradaki adım düğmesi (kullanıcıya aitse). |
| 7 | İkincil aksiyonlar | Aşama, "sıra bende", yıl süzgeci; kayıtlı görünüm; dışa aktarma. |
| 8 | Bağlamsal bağlantılar | Bağlı proje (K-07); çağrı (K-03); Keşfet sekmesi. |
| 9 | Boş durum | "Henüz hibe dosyanız yok. Size uygun çağrılara bakın" → K-02. |
| 10 | Yüklenme ve hata | Liste standardı (§1.1). |
| 11 | Yetki ve durum | İzleyici salt okur. Proje bazlı görünürlük açıksa (KARAR K-16) yalnız yetkili olunan dosyalar. Danışman bu listeyi kurum bağlamında değil O-03'te görür. |
| 12 | Performans ve veri | İmleçli 50; aşama saklanan alandan okunur (bugün her istekte hesaplanır: `A/Grants/GrantFilePhaseResolver.cs:14-84`); sıradaki adım iş kuyruğundan. |

**Bugünkü karşılığı ve fark.** `Grants/MyApplications` ve `Grants/Today`'in liste bölümü; yetim `Journey` (rapor 01 §2). Liste tavansızdır (`A/Grants/GrantFileAppService.cs:91-180`; ŞÜPHE) ve tutarlar sabit ₺ ile yazılır (`P/Grants/MyApplications.js:19-20`). Kapanan proje listede "yürütülüyor" görünür (`tr.json:2252`; rapor 01 §4.3). Hedefte para birimi kayıttan gelir; kapanış aşaması dosyaya yansır.

**Sorgulananlar.** Başvurularım, Yolculuk ve Bugün'ün listesi → tek liste. Ayrı "ilgilerim" görünümü yok: ilgi, Başvuru aşamasındaki dosyadır.

### K-05 · Hibe Dosyası (`/hibe/dosyalar/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir hibenin ilk ilgiden kapanışa kadar bütün işini tek kayıtta yürütmek; kurum ve danışmanın **aynı** sayfada çalışması. |
| 2 | Birincil kullanıcı | Kurumda Yönetici ve Proje Sorumlusu; PARGETTO'da Danışman (danışman şeridiyle). |
| 3 | Geliş nedeni | K-04 satırı; Ana Sayfa kartı; bildirim (eylem vurgulu açılır); O-03 satırı; bağlı projeden etiket. |
| 4 | Temel bilgi (başlık) | Dosya adı ve çağrı · 6 aşamalı şerit (Başvuru · Değerlendirme · Sözleşme · Uygulama · Raporlama · Kapanış) · ayrıntı durumu · birincil eylem · sıra kimde ve kaç gündür · en yakın son gün · etiketler: çağrı, proje, kurum (danışmanda). |
| 5 | İkincil bilgi | Kayıt geçmişi (kim, ne zaman, ne yaptı); dosya yazışması; aşama rehberi ("bu aşamada ne olur"). |
| 6 | Birincil aksiyon | Sunucunun seçtiği tek eylem (D §8.3 sırası): engel kaldıran → son günü en yakın → akıştaki sonraki. Sekmeden bağımsız başlıkta durur; tıklanınca ilgili sekmeye ve alana götürür. |
| 7 | İkincil aksiyonlar | Mesaj yaz; danışmanla görüşme saati öner; dosyayı PDF indir; geri çek (gerekçeli); **Dosyayı kapat** (Kapanış aşamasında; bağlı projeyi aynı işlemde kapatır). |
| 8 | Bağlamsal bağlantılar | Çağrı ve künye (K-03); bağlı proje (K-07); kurum profili (eksik alan); dilim → Proje › Finans. |
| 9 | Boş durum | Yeni açılan dosyada Özet: "İlk adım: proje fikrinizi 3 cümleyle yazın" ve istenen evrak listesi. Etkin olmayan sekme boş değil salt okunurdur ve "Bu bölüm {olay} gerçekleşince açılır" der. |
| 10 | Yüklenme ve hata | Başlık + Özet tek ekran sorgusu; diğer sekmeler açılınca. Küçük yazma yalnız değişen bölümü yeniler. Çakışmada fark (§1.8). |
| 11 | Yetki ve durum | Kilitli sekme yok: hepsi okunur; müdahale geri dönmeyen olgulara bağlı açılır (bugünkü kural korunur: `A/Grants/GrantFileSectionResolver.cs:6-10`). Kapalı dosya yazmaya kilitli. İzleyici salt okur. Danışmana özgü eylemler yalnız danışmana gönderilir. |
| 12 | Performans ve veri | Aşama saklanan alan; başlık yanıtı < 10 KB (HEDEF); hareket akışı sayfalı (ilk 30); canlı güncelleme olayla; dosyalar imzalı adresle. |

**Sekmeler** (sıra sabit; adres `?sekme=ozet|basvuru|belgeler|plan|raporlar`):

| Sekme | Temel bilgi | Birincil eylem | Açılma koşulu |
|---|---|---|---|
| **Özet** | Yapılacaklar (bu dosyada bana ve karşı tarafa düşenler) · **program künyesi kartı** (destek oranı, üst tutar ve para birimi, süre, başvuru sistemi adresi, "künyeyi aç") · açık tarihler · son hareketler ve yazışma · proje fikri ve görüşme (Başvuru aşamasında) | İlk yapılacak işin eylemi | Dosya açılınca |
| **Başvuru ve karar** | Tek akan sayfa, üç bölüm: (1) başvuru kaydı: proje özeti, bütçe özeti, tamamlanma yüzdesi · (2) gönderim: fon kurumu sistemine gönderildi beyanı, tarih, başvuru no, kanıt dosyası · (3) karar: sonuç, tarih, onaylanan tutar, itiraz son günü, itiraz | Aşamaya göre: "Başvuruyu tamamla" → "Fon kurumuna gönderdim" → "Kararı gir" → (ret ise) "İtiraz hazırla" | Dosya açılınca |
| **Belgeler** | İstenen evrak listesi: ne, kimden, son gün, durum (Bekleniyor · İncelemede · Onaylandı · Revizyon istendi) · sürüm · program dosyaları (şablonlar) | Eksik ilk evrakta "Yükle"; danışmanda "Onayla / Revizyon iste" | Dosya açılınca |
| **Proje planı** | Sözleşme (no, tarihler, toplam bütçe, hibe tutarı, para birimi, destek oranı) · sözleşmeden çıkan öneriler: bütçe kalemleri ve görevler (§1.10 kalıbı) · plan durumu | "Sözleşmeyi yükle" → "Önerileri gözden geçir" → "Planı onayla ve projeyi başlat" | Kabul kararı |
| **Raporlar** | Rapor takvimi (ad, son gün, durum; künyedeki rapor kuralından üretilir) · her raporun dosyası ve bölümleri · dilimler (planlanan, talep edilen, ödenen; para birimiyle) · kapanış denetim listesi | Sıradaki raporda "Raporu hazırla" / "Gönderdim"; dilimde "Tahsil edildi" | Proje başlayınca |

**Bugünkü karşılığı ve fark.** Beş sekme ve altı aşamalı şerit bugün vardır (`P/Grants/_GrantFileTabs.cshtml:13, 26-33`; `_GrantFileHeader.cshtml:30-42`; commit `667fb0fe`), fakat dosya **yedi ayrı sayfaya** yayılır: `File`, `DetailHost`, `Appeal`, `Documents`, `Implementation`, `Wizard`, `Convert` (rapor 01 §2). Farklar: (a) "Başvuru ve karar" bugün üç alt sekme taşır (`_GrantFileTabs.cshtml:42-50`) → tek akan sayfa; (b) iki gönderim yolu (sihirbazdaki "Gönder" ve "Kuruma gönderdim" beyanı; rapor 01 §5) → tek; (c) Raporlar'da kurumun hiçbir düğmesi yoktur (`P/Grants/Implementation.js:57-59, 78-84, 234`) ve rapor kaydında dosya alanı yoktur → kurum raporu yükler ve gönderir, onay danışmanda (KARAR K-18); (d) `GrantReportRule` rapor üretmez (tek `new GrantReport(` `A/Grants/GrantImplementationAppService.cs:117`) → takvim kuraldan doğar; (e) dilim iki ayrı kayıttır (`GrantDisbursementTranche` ↔ `FundingTranche`) → tek kayıt, iki yerden görünür; (f) dosyada kapatma düğmesi yoktur ve şerit takılı kalır (`A/Grants/GrantFilePhaseResolver.cs:46-55`) → "Dosyayı kapat"; (g) onaylanan tutar sabit ₺ (`_GrantFileSummary.cshtml:33`) → kayıt birimi (KARAR K-10). Künye kartının Özet'te durması bugünkü kararla uyumludur; kurumun dosyayı kendisinin açması ve itirazı danışmansız hazırlayabilmesi **bugün yok** (`A/Grants/GrantAppealAppService.cs:347-353`).

**Sorgulananlar.** Kalkan sayfalar: `DetailHost` (Özet'in ikinci kopyası), ayrı `Wizard` (sekmelerin dışında kalan ikinci başvuru yüzeyi), yetim `Convert`. Kalkan pencereler: karar penceresi (`_GrantDecisionModal`), görüşme penceresi (`_GrantMeetingModal`), çağrı penceresi (`_CallModal`) → sekme içi satır formları. Kalkan sekme: üç alt sekme. Kalkan tekrar: firma bilgileri sihirbazın 1. adımında yeniden gösteriliyor ve profil için başka sayfaya gönderiyordu (`P/Grants/Wizard.cshtml:63-73`) → eksik alan yerinde tamamlanır. Dört ayrı "aşama" ekseni (rapor 01 §1.6) kullanıcıya tek şerit olarak görünür.

### K-06 · Projeler (`/projeler`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kurumun projelerini durumuyla göstermek; ilgi isteyeni öne çıkarmak. |
| 2 | Birincil kullanıcı | Yönetici, Proje Sorumlusu. |
| 3 | Geliş nedeni | Menü; Ana Sayfa'daki "etkin proje" sayısı; arama. |
| 4 | Temel bilgi | Satır başına: proje adı ve kodu · durum (Planlandı · Etkin · Beklemede · Kapalı) · sorumlu · bitiş tarihi ve kalan gün · iş ilerlemesi (biten / toplam) · bütçe gerçekleşmesi (harcanan / onaylı, para birimiyle) · risk işareti ve nedeni. |
| 5 | İkincil bilgi | Kategori; bağlı hibe dosyası; ekip sayısı; son hareket. |
| 6 | Birincil aksiyon | `+ Yeni proje`: "Nereden başlıyoruz?" → Hibe sözleşmesinden · Şablondan · Boş. Asgari alan: ad ve tarih aralığı. |
| 7 | İkincil aksiyonlar | Durum, sorumlu, kategori süzgeci; kayıtlı görünüm; dışa aktarma; içe aktarma (tek aktarım akışı). |
| 8 | Bağlamsal bağlantılar | Satır → K-07; hibe etiketi → K-05; risk işareti → projenin ilgili sekmesi. |
| 9 | Boş durum | "İlk projenizi oluşturun" ya da (açık hibe dosyası varsa) "Projeler, onaylanan hibe planından kendiliğinden doğar." |
| 10 | Yüklenme ve hata | Liste standardı. |
| 11 | Yetki ve durum | Proje bazlı görünürlük açıksa yalnız üyesi olunan projeler (KARAR K-16). Varsayılan süzgeç kapalı projeleri gizler. Danışman kendi kurumu bağlamında boş tablo görmez; kurum seçmesi istenir (bugün boş tablo; rapor 02 §5). |
| 12 | Performans ve veri | İmleçli 50; ilerleme ve bütçe proje özeti okuma modelinden (liste açılırken görev satırları okunmaz). |

**Bugünkü karşılığı ve fark.** `Projects/Index` (liste, KPI şeridi, çekmece) (rapor 02 §3). Liste, sayfadaki projelerin bütün görevlerini okur (`A/Projects/ProjectAppService.cs:280-355`; ŞÜPHE) ve 500 kayda kadar kendiliğinden yükler (`P/Projects/Index.js:39-43, 937-950`). "Aktif proje" sayısı Beklemede ve Kapalı olanları da sayar (`:964`; rapor 02 H9). "Risk puanı" yapay zekâ diye sunulan sabit formüldür (`A/Projects/ProjectMetricsCalculator.cs:15-65`; H12) → hedefte adlandırılmış kural ve nedeni. Oluşturma penceresinde para birimi TRY sabittir (`P/Projects/CreateModal.cshtml:235`).

**Sorgulananlar.** Kalkan pencereler: `CreateModal` (→ kısa panel), `ChangeStatusModal` (→ başlıkta eylem + gerekçe), `BudgetSummaryModal` (salt okur; Finans sekmesi var), `ImportModal` ve `FullImportModal` (→ tek akış), yetim `AiTaskGeneratorModal`. Kalkan tekrar: proje oluştururken girilip sözleşmeden yeniden gelen ad, tarih, bütçe.

### K-07 · Proje (`/projeler/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir projenin işini, parasını, belgesini ve raporunu tek kayıtta yürütmek. |
| 2 | Birincil kullanıcı | Proje Sorumlusu; Üye (İşler); Finans Sorumlusu (Finans). |
| 3 | Geliş nedeni | K-06 satırı; Ana Sayfa kartı; görev ya da hareketteki proje etiketi; hibe dosyasından. |
| 4 | Temel bilgi (başlık) | Proje adı, kodu · durum şeridi (4 durum) · birincil eylem · sıra kimde · bitiş tarihi ve kalan gün · etiketler: hibe dosyası, sorumlu. |
| 5 | İkincil bilgi | Ekip (yan panel: üye, proje rolü); proje ayarları (yan panel: tarih, kategori, finans ayarları); kayıt geçmişi. |
| 6 | Birincil aksiyon | Duruma göre: Planlandı → **Başlat** · Etkin → sıradaki iş (yaklaşan rapor, ödeme talebi, geciken iş) · bitişi geçmiş → **Kapat** ya da **Süre uzat** · Kapalı → **Yeniden aç** (gerekçeli). |
| 7 | İkincil aksiyonlar | Beklemeye al; ekip üyesi ekle; proje bilgilerini düzenle (yerinde); dışa aktar; arşivle. |
| 8 | Bağlamsal bağlantılar | Hibe dosyası (K-05); görev paneli (K-09); hareket paneli (K-12); belge paneli (K-14). |
| 9 | Boş durum | Yeni proje Özet'i: "Üç adım: ekibi ekle · ilk işleri oluştur ya da şablondan al · bütçeyi gir." |
| 10 | Yüklenme ve hata | Başlık + Özet tek ekran sorgusu; sekmeler açılınca; değişiklikte yalnız ilgili bölüm yenilenir. |
| 11 | Yetki ve durum | Kapalı projede bütün yazma eylemleri pasif (neden: "Proje kapalı"). Proje Sorumlusu Finans sekmesini okur ve masraf yakalar; kesinleştirme Finans Sorumlusu'ndadır (§5 karar 4). İzleyici salt okur. Koordinatör yalnız kendi projesinde yetkilidir (KARAR K-16; bugün yok). |
| 12 | Performans ve veri | Proje özeti ve bütçe gerçekleşmesi okuma modelinden; başlık yanıtı < 10 KB (HEDEF); İşler sütun/sayfa başına imleçli. |

**Sekmeler** (sıra sabit; `?sekme=ozet|isler|finans|belgeler|rapor`):

| Sekme | Temel bilgi | Birincil eylem | Not |
|---|---|---|---|
| **Özet** | Sıradaki iş · gecikenler (sayı → süzülmüş İşler) · bütçe gerçekleşmesi (para birimi başına) · ilerleme · yaklaşan tarihler (hibe rapor ve dilim takvimi dahil) · risk satırları | Sıradaki işin eylemi | Grafik yalnız bütçe/zaman karşılaştırması |
| **İşler** | Görevler; görünüm geçişi: **Liste · Pano · Zaman çizelgesi** (görünüm adreste); iş adımına göre gruplama; süzgeç: sorumlu, durum, etiket | `+ Görev` (proje ön dolu) | K-08 ile aynı uygulama, proje süzgeci sabit |
| **Finans** | Tek sayfa, dört bölüm (çapa bağlantılı): **Özet** (onaylı, harcanan, kalan) · **Bütçe** (kalem ağacı: planlanan, onaylı, gerçekleşen) · **Hareketler** (bu projenin defteri) · **Fonlama** (dilimler, kesintiler, bütçe revizyonu) | `+ Hareket` (K-12 paneli); Finans Sorumlusu'nda "Belgesi eksik N hareket" | Kur, destek oranı, KDV istisnası tek "Finans ayarları" panelinde |
| **Belgeler** | Tek liste: proje belgeleri + görev ekleri + hareket belgeleri; **İstenenler** bölümü (ne, kimden, son gün, durum) | `Yükle` (proje ön dolu) | Tür ve klasör kullanıcıya sorulmaz |
| **Rapor** | Göstergeler (hedef, gerçekleşen, son giriş) · risk kütüğü · dönem raporu taslağı · teslim paketi (hazır olma yüzdesi, eksikler) | "Paketi hazırla" ya da "Gösterge gir" | Rapor dönemi seçici adreste |

**Bugünkü karşılığı ve fark.** `Projects/ProjectDetails`: 12 görünüş (Liste, Kart Panosu, Finans, Göstergeler, Gantt, Takvim, Gösterge panosu, Galeri, Belgeler, Formlar, Kontrol listesi, Bağımlılıklar); düzen kullanıcı ve proje başına saklanır (rapor 02 §4.2). Sunucuda sırayla yaklaşık 8 servis çağrılır, görevler iki kez okunur (`P/Projects/ProjectDetails.cshtml.cs:115-194`; ≈ 30 sorgu, rapor 09 §3.1, ŞÜPHE). Projenin belgeleri **beş ayrı sayfadadır** (`/Documents/Timeline`, `Matching`, `ReportBuilder`, `Deliveries`, `Scope`) ve "Belgeler" sekmesi yalnız görev belgelerini gösterir (rapor 02 §4.3). Kapalı projede etkin projeyle aynı düğmeler görünür (`P/Projects/ProjectDetails.cshtml:156-158`). "Harcanan" iki ayrı tanımla hesaplanır (`A/Projects/ProjectAppService.cs:573` ↔ `789-835`; H7) ve para birimine bakmadan toplanır (H8). Duruma göre birincil eylem ("Başlat", "Kapat", "Süre uzat", "Yeniden aç") **bugün yok**; hazır olma yüzdesi **bugün yok**.

**Sorgulananlar.** 12 görünüş → 5 sekme: Gantt, Takvim ve Kart Panosu İşler'in görünümleri olur; Galeri, Bağımlılıklar, Kontrol listesi ve Formlar görev panelinin içine ya da İşler süzgecine iner; Gösterge panosu Rapor'a girer. Ayrı `Projects/Edit` sayfası (3 sekme) kalkar. Kalkan pencereler: `IndicatorModal` (kaydedince tam sayfa yeniliyordu), `IndicatorEntriesModal`, finans tarafında `BudgetLineModal`, `TrancheModal`, `CollectionModal`, `DeductionModal`, `RevisionModal`, `SupportRateModal`, `VatExemptionModal`, `FxPolicyModal` (rapor 03 §2) → satır içi düzenleme ve tek ayar paneli. Tekrar: bütçe özeti dört yerde, "Belgeler" adı iki ayrı anlamda kullanılıyordu.

### K-08 · Görevler (`/gorevler`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Projeler arası bütün işleri kişiye göre göstermek ve hızlıca güncelletmek. |
| 2 | Birincil kullanıcı | Üye ve Proje Sorumlusu. |
| 3 | Geliş nedeni | Menü; mobil alt çubuk; Ana Sayfa "Tümünü gör"; "geciken görev" sayısı. |
| 4 | Temel bilgi | Sekmeler: **Benim işlerim · Pano · Liste**. Satır/kart: görev no ve adı · durum · sorumlu · son gün ve kalan gün · proje · öncelik · alt görev ilerlemesi (3/5). |
| 5 | İkincil bilgi | Etiket, iş adımı, tahmini saat, izleyenler; "Benim işlerim"de gruplama: bugün, bu hafta, sonra, gecikmiş. |
| 6 | Birincil aksiyon | `+ Görev`: tek satırda ad; `Enter` kaydeder, sorumlu = ben, proje = bağlam. Ayrıntı panelde. |
| 7 | İkincil aksiyonlar | Sürükleyerek durum değiştir; toplu işlem (sorumlu, son gün, durum); süzgeç ve kayıtlı görünüm; öneri kutusu (toplantı metni ya da PDF'ten çıkan görev taslakları; §1.10). |
| 8 | Bağlamsal bağlantılar | Satır → K-09 paneli; proje etiketi → K-07 › İşler. |
| 9 | Boş durum | Benim işlerim: "Sana atanmış iş yok." Pano: "İlk görevi oluştur ya da şablondan al." |
| 10 | Yüklenme ve hata | Sütun bazlı iskelet; sürükleme iyimser uygulanır, hata olursa kart yerine döner ve nedeni yazar. |
| 11 | Yetki ve durum | Görevi değiştirme: oluşturan, sorumlu ya da ekip yöneticisi ve proje açık (bugünkü kural: `A/Tasks/TaskAppService.cs:397-408`). Kapalı projenin görevleri salt okunur. Özel görev yalnız sahibine görünür. |
| 12 | Performans ve veri | Pano sütun başına imleçli 50; liste imleçli 50; kart için yalın görev özeti (tam kayıt değil); canlı güncelleme olayla. |

**Bugünkü karşılığı ve fark.** `Tasks/Index` ("Panolar") ve `/Tasks` panelleri (rapor 02 §3). Pano ve Gantt 1000 tam görev kaydı çeker, proje başına ayrıca sütun isteği atar (`W/wwwroot/js/apya-kanban.js:1907-1922, 1992`; ŞÜPHE). Görev durumları Cancelled/Todo/InProgress/InReview/Done'dır; geçiş matrisi yoktur; "InReview" ekranda "Testte" adıyla görünür ve bir onay değildir (rapor 02 §2). Hedefte basit geçiş matrisi ve isteğe bağlı inceleme (KARAR K-17). "Benim işlerim" sekmesi ayrı bir görünüm olarak **bugün yok** (en yakını `/Makro`'daki "Bana ait kayıtlar").

**Sorgulananlar.** 16 alanlı `Tasks/CreateModal` → tek satır + panel. `Tasks/ImportModal`, `FullImportModal`, `Drafts/ImportModal`, `Drafts/ReviewModal` → tek aktarım akışı ve öneri kutusu. Serbest metin "Sprint" ve "Görev türü" alanları ilk görünümden çıkar. "Panolar" ile Proje › Kart Panosu iki ayrı uygulama değildir.

### K-09 · Görev paneli (`/gorevler/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir görevi listeden ayrılmadan okumak, güncellemek, bitirmek. |
| 2 | Birincil kullanıcı | Görevin sorumlusu. |
| 3 | Geliş nedeni | Liste, pano ya da takvim satırı; bildirim; paylaşılan adres (doğrudan açılınca tam genişlikte). |
| 4 | Temel bilgi | Görev no ve adı · durum · sorumlu · son gün ve kalan gün · proje ve üst görev · açıklama · alt görevler ve kontrol listesi · ekler. |
| 5 | İkincil bilgi | "Daha fazla": öncelik, etiket, iş adımı, başlangıç tarihi, tahmini saat, bağımlılıklar, izleyenler, bağlı form, zaman kayıtları. Altta: yorumlar ve geçmiş (tek akış). |
| 6 | Birincil aksiyon | Duruma göre tek düğme: **Başla** → **Bitir** (inceleme açıksa **İncelemeye gönder** → inceleyende **Onayla / Geri çevir**). |
| 7 | İkincil aksiyonlar | Bana ata; alt görev ekle (derinlik en çok 10); yorum yaz; dosya ekle; masraf yakala (görev ve proje ön dolu); paylaşım bağlantısı; iptal et (gerekçeli); çoğalt. |
| 8 | Bağlamsal bağlantılar | Proje; üst görev; bağlı hibe dosyası; ekli belge → K-14 (aynı panelde değişir, "‹ geri"). |
| 9 | Boş durum | Açıklama yoksa "Açıklama ekle" satırı; yorum yoksa giriş kutusu. Boş bölüm başlığı çizilmez. |
| 10 | Yüklenme ve hata | Üst bölüm tek istek; yorumlar ve geçmiş kaydırınca sayfalı. Alan bazlı kaydetme; çakışmada fark. |
| 11 | Yetki ve durum | Değiştirme kuralı K-08 #11. Kapalı projede bütün alanlar salt okunur (bugün hepsi açık: `JS/task-detail/taskPermissions.js`; rapor 02 §5). Konuk (paylaşım bağlantısı) yalnız yorum ve dosya ekler (G-02). |
| 12 | Performans ve veri | Açılışta 1 istek (HEDEF; bugün ≈ 7 paralel istek ve ≈ 15–20 sorgu, rapor 02 §4.4 ve 09 §3.1, ŞÜPHE); alan bazlı yama ve sürüm damgası; tek sorgu önbelleği. |

**Bugünkü karşılığı ve fark.** Görev ayrıntısının üç uygulaması vardır: React paneli v1/v2/v3 (iki kod tabanı) ve jQuery `Tasks/EditModal` (1023 satır; açılışta 500 kullanıcı, 1000 etiket, 1000 görev, 500 gider, 500 gelir yükler: `P/Tasks/EditModal.cshtml.cs:145-255`) (rapor 02 §4.4, 09 §3.1). Ayrıca kalıcı adresli tam sayfa `Tasks/Detail` vardır; hedefte aynı adres hem paneli hem tam sayfayı karşılar. Her panel yeni bir sorgu önbelleği kurar; kayıt tam nesne gönderir, sürüm damgası yoktur. Alt görev derinliği sınırı vardır ve korunur (`DS/Tasks/TaskConsts.cs:18`; yalnız oluşturmada zorlanır). "Bana ata" düğmesinin bugünkü varlığı DOĞRULANMADI.

**Sorgulananlar.** Üç uygulama → bir. Katalogda gizli duran sekmeler (risks, dashboard, comments, emails, custom-fields, approvals, ai, automations: `JS/task-detail/v3/featureCatalogV3.js`) taşınmaz; panelde sekme yoktur, tek akan sayfa vardır. Görev belgesi (HTML) ayrı kavram olmaktan çıkar, açıklama ve ek yeterlidir (§5 karar 9). Birimsiz "planlanan tutar" alanı kalkar; para bilgisi hareketten gelir.

### K-10 · Takvim (`/takvim`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bütün tarihli yükümlülükleri (görev, rapor, son başvuru, dilim, toplantı, belge geçerliliği) tek zaman ekseninde göstermek. |
| 2 | Birincil kullanıcı | Proje Sorumlusu ve Yönetici. |
| 3 | Geliş nedeni | Menü; Ana Sayfa › Yaklaşan tarihler (aynı aralıkla açılır). |
| 4 | Temel bilgi | Görünüm: **Ay · Hafta · Ajanda**. Öğe: ad · tür (renk + simge + metin) · tarih/saat · bağlı kayıt · durum (gecikmiş, tamamlandı). Süzgeç: tür, proje, "yalnız benim". |
| 5 | İkincil bilgi | Dış takvim etkinlikleri (bağlıysa; salt okunur); katmanları aç/kapat. |
| 6 | Birincil aksiyon | Öğeye tıklamak **kaydın kendisini** açar (görev → K-09 paneli; rapor → K-05 › Raporlar). |
| 7 | İkincil aksiyonlar | Boş güne tıklayıp görev ya da toplantı ekle; görevi sürükleyerek ertele; toplantı notundan görev taslağı çıkar (§1.10); takvim aboneliği (K-22). |
| 8 | Bağlamsal bağlantılar | Kayıt panelleri; K-22 (dış takvim bağlantıları). |
| 9 | Boş durum | "Bu aralıkta tarihli iş yok" + bir sonraki dolu aralığa git. |
| 10 | Yüklenme ve hata | Aralık değişince yalnız yeni aralık yüklenir. Dış takvim düşerse iç öğeler görünür, üstte "Dış takvim alınamadı". |
| 11 | Yetki ve durum | Kullanıcı yalnız görebildiği kayıtların tarihlerini görür. İptal ve kapalı kayıtlar "gecikmiş" sayılmaz. |
| 12 | Performans ve veri | Aralık sorgusu tek istek; dış takvimler arka planda eşitlenir, sayfa isteği sırasında dış servise gidilmez (bugün eşzamanlı; rapor 02 §7, ŞÜPHE). |

**Bugünkü karşılığı ve fark.** `Calendars/Index` (React; tüm tarihler, .ics indirme, "öğeye git / ertele"), dış hesaplar (Google, Outlook), iCal abonelikleri (rapor 02 §3, §6). Öğe kaydın kendisine değil listesine götürür (`A/Calendars/CalendarFeedProvider.cs:266`); iptal görevler gecikmiş görünür (`:220`; H10); kaynak başına 500 öğe, aralık en çok 366 gün. Ay · Hafta · Ajanda görünümlerinin bugünkü karşılığı raporlarda **kanıtlanmadı** (DOĞRULANMADI).

**Sorgulananlar.** `Calendars/SimulateAuth` kalkar. Proje içindeki ayrı "Takvim" görünüşü bu ekranın proje süzgecidir. Takvimin ana menüde kalması D'de tartışmaya açıktır (§5 karar 12).

### K-11 · Finans (`/finans`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Projeler arası para durumunu göstermek ve eksikleri (belgesiz gider, beklenen tahsilat, bütçe aşımı) kapattırmak. Yalnız proje finansı; genel muhasebe değildir. |
| 2 | Birincil kullanıcı | Finans Sorumlusu; Yönetici (okur). |
| 3 | Geliş nedeni | Menü; Ana Sayfa'daki harcama sayısı ya da "belgesi eksik" kartı; rapor dönemi yaklaşırken. |
| 4 | Temel bilgi | Sekmeler: **Özet · Hareketler · Belge bekleyenler · Tahsilatlar**. Özet: proje başına onaylı bütçe, harcanan, kalan (para birimi başına) · aşım riski olan kalemler · bu dönemin toplamı. Hareket satırı: tarih · açıklama · proje ve kalem · tür (gider, gelir, tahsilat) · tutar ve para birimi · belge durumu · durum (taslak, kesin). |
| 5 | İkincil bilgi | Karşı taraf adı; kur ve kur tarihi; uygunluk işareti (uygun, şartlı, uygun değil); kategori; ilgili görev. |
| 6 | Birincil aksiyon | `+ Hareket` (K-12 paneli). "Belge bekleyenler" sekmesinde satır başına **Belge ekle**. |
| 7 | İkincil aksiyonlar | Süzgeç (proje, kalem, dönem, tür, belge durumu); toplu kalem atama; dışa aktarma; içe aktarma; kur ekle (yan panel). |
| 8 | Bağlamsal bağlantılar | Satır → K-12; proje → K-07 › Finans; belge → K-14; tahsilat → hibe dosyasının dilimi (K-05 › Raporlar). |
| 9 | Boş durum | "Henüz hareket yok. İlk masrafınızı telefonla fotoğraflayarak ekleyebilirsiniz." |
| 10 | Yüklenme ve hata | Özet tek sorgu; sekmeler açılınca. Kur eksikse ilgili toplam "hesaplanamadı · kur ekle". |
| 11 | Yetki ve durum | Finans Sorumlusu tam; Proje Sorumlusu ve Üye yalnız kendi yakaladığı taslak hareketleri görür ve düzeltir (§5 karar 4); İzleyici ve Danışman eksiksiz salt okur (bugün danışman defter, fatura ve belgede çıkmazda; rapor 03 §4). Kapalı proje hareketleri kilitli. |
| 12 | Performans ve veri | Özet bütçe gerçekleşmesi okuma modelinden; Hareketler imleçli 50, süzgeç ve sıralama sunucuda; proje seçici yazdıkça arar. |

**Bugünkü karşılığı ve fark.** Menüde tek öğe `/Finance`: 8 sekmeli finans merkezi; `/Invoices`, `/Expenses`, `/Incomes`, `/ExchangeRates` menüde yoktur (`W/Menus/PlatformNavigationResolver.cs:769`; rapor 03 §2). Her sekmede 1000 proje ağır servisle yüklenir (`P/Finance/Index.cshtml.cs:508-515`); defter kaynak başına 100 kayıt alır ve kalem süzgeci bellekte çalıştığı için sonuç eksik kalabilir (`:477-483`) (ŞÜPHE). Ham tutarı para birimine bakmadan toplayan en az 8 sınıf vardır (rapor 03 §1.3). "Onay bekleyen" sayısı taslak faturalardır, onay akışı yoktur (`A/Dashboard/DashboardAppService.cs:113-126`). `/Expenses` ve `/Incomes` listelerinde proje ve kalem sütunu yoktur. Uygunluk işareti ve taslak/kesin ayrımı **bugün yok**.

**Sorgulananlar.** 8 sekme → 4. Fatura, gider, gelir üç ayrı liste → tek hareket defteri. Kur listesi ayrı sayfa değil, panel. Kalkan tekrar: alış faturası ve gideri iki kez girilir (aralarında saklanan bağ yok, eşleştirme sezgiseldir: tutar ±0,005, ±30 gün); hibe tahsilatı üç ayrı yere girilir (KARAR K-09). Cari, kasa, mizan ve kur değerleme ekranları ürün kararıyla yoktur (KARAR K-07).

### K-12 · Para hareketi ve masraf yakalama (`/finans/hareket/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir para hareketini en az yazıyla kaydetmek: fotoğraf çek, tutarı doğrula, bitti. Sonradan düzeltmek ve belgesini tamamlamak. |
| 2 | Birincil kullanıcı | Masrafı yapan herkes (çoğunlukla telefonda); kesinleştiren Finans Sorumlusu. |
| 3 | Geliş nedeni | `+ Yeni › Masraf`; mobil alt çubuktaki `+`; görev panelinden; defter satırından; "belgesi eksik" bildirimi. |
| 4 | Temel bilgi | Tutar ve para birimi · tarih · proje (bağlamdan dolu) · bütçe kalemi · açıklama · belge (fotoğraf ya da dosya) · tür (gider varsayılan). |
| 5 | İkincil bilgi | "Daha fazla": karşı taraf, belge türü ve numarası, KDV, ilgili görev, ödeme yöntemi, kur (yabancı para ise; kaynak ve tarihiyle). Uygunluk sonucu ve dayandığı künye maddesi. |
| 6 | Birincil aksiyon | **Kaydet** (yakalayan için taslak olarak) · Finans Sorumlusu'nda **Kesinleştir**. |
| 7 | İkincil aksiyonlar | Belge ekle/değiştir; kalemi değiştir; böl (iki kaleme); sil (geri alınabilir); "Danışmana sor". |
| 8 | Bağlamsal bağlantılar | Proje › Finans; bütçe kalemi; belge → K-14; görev → K-09. |
| 9 | Boş durum | Yeni hareket: kamera/dosya alanı önde, alanlar altında. Belgesiz kaydedilebilir; "belgesi eksik" işaretlenir. |
| 10 | Yüklenme ve hata | Çevrimdışıyken hareket **fotoğrafıyla birlikte** cihaz kuyruğuna girer ve bağlantı gelince gönderilir; kuyruk görünür ("2 masraf gönderilmeyi bekliyor"). Gönderim başarısızsa kayıt kaybolmaz. |
| 11 | Yetki ve durum | Yakalayan kendi taslağını düzenler; kesinleşmiş hareketi yalnız Finans Sorumlusu değiştirir. Kapalı projeye hareket eklenmez. Tahsil edilmiş dilim silinemez; bütçe kalemi onaylıysa tutarı yalnız revizyonla değişir. |
| 12 | Performans ve veri | Panel 1 istekle açılır; proje ve kalem seçici yazdıkça arar (1000 projelik liste yüklenmez); belge parçalı ve yeniden denenebilir yüklenir; kaydetme yanıtı `sonraki` taşır ("Bir masraf daha"). |

**Bugünkü karşılığı ve fark.** `Expenses/Capture` (React; çevrimdışı kuyruk) yalnız `/Expenses` içindeki bağlantıdan açılır, yani menüden iki tık gizlidir; kapanınca `/Dashboard`'a döner (`JS/expense/ExpenseCaptureFlow.jsx:135`); çevrimdışı fişin fotoğrafı saklanmaz, kayıt belgesiz oluşur (`JS/expense/hooks/offlineQueue.js`; rapor 08 §8 #12); fişten alan okuma yoktur (`ExpenseCaptureFlow.jsx:16-18`). Gider, gelir ve fatura için ayrı Create/Edit pencereleri vardır (rapor 03 §2); her pencere 1000 projelik listeyi yükler (`P/Expenses/ExpenseLookups.cs:23`). Gideri düzeltme çıkmazdır: defter satırı kaydı açmaz, proje sütunu olmayan `/Expenses` listesine götürür (rapor 03 §4). Proje Sorumlusu bugün harcama giremez (`A/Tenants/TenantRoleTemplates.cs:71-77`). Belgeden alan önerme, anlık uygunluk ve taslak/kesin ayrımı **bugün yok** (alan önerme P2).

**Sorgulananlar.** Kalkan pencereler: `Expenses` Create/Edit, `Incomes` Create/Edit, `Invoices` Create/Edit/Payment/Cancel, `IncomeDocumentModal`, `ContextWizardModal` → tek panel. Kalkan açılır liste: 1000 projelik seçici. Kalkan alan: serbest metin ödeme yöntemi ilk görünümden çıkar. Ödeme penceresinin kalan yerine faturanın tamamını önermesi (`P/Invoices/PaymentModal.cshtml.cs:63`) gibi hatalar tek formda kalmaz. Kesilen faturanın ve yazdırma sayfasının yeri açıktır (§5 karar 3).

### K-13 · Belgeler (`/belgeler`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kurumun bütün belgelerini bulmak; istenen belgeleri tamamlatmak. |
| 2 | Birincil kullanıcı | Proje Sorumlusu, Finans Sorumlusu. |
| 3 | Geliş nedeni | Menü; "son güne yakın eksik belge" riski; arama; belge isteği bildirimi. |
| 4 | Temel bilgi | Sekmeler: **Belgeler · İstenenler · Formlar**. Belge satırı: ad · tür · bağlı kayıt (proje, hibe dosyası, hareket) · tarih · sürüm · durum · yükleyen. İstenen satırı: ne · hangi kayıt için · kimden · son gün ve kalan gün · durum. |
| 5 | İkincil bilgi | Tutar ve dönem (mali belgede); geçerlilik bitişi; etiketler; saklama süresi. |
| 6 | Birincil aksiyon | Belgeler: **Yükle** (bırak; bağ sonradan da kurulabilir). İstenenler: satırda **Yükle**. |
| 7 | İkincil aksiyonlar | Süzgeç (kayıt, tür, dönem, durum); toplu indir (arka planda paketlenir); toplu etiket; kurum belgelerini görüntüle (K-18 ile aynı kayıtlar). |
| 8 | Bağlamsal bağlantılar | Satır → K-14 paneli; bağlı kayıt etiketi; paket → Proje › Rapor. |
| 9 | Boş durum | "Belgelerinizi buraya bırakın" + istenen belge varsa önce onlar. |
| 10 | Yüklenme ve hata | Yükleme kuyruğu görünür; dosya başına ilerleme ve yeniden deneme. Aynı içerik yeniden yüklenirse "Bu belge zaten var"; aynı ad farklı içerikse "Yeni sürüm mü, ayrı belge mi?" sorulur. |
| 11 | Yetki ve durum | Kullanıcı yalnız görebildiği kaydın belgesini görür. Kilitli (teslim edilmiş) belge değişmez. Salt okunur kurumda indirme açık. |
| 12 | Performans ve veri | İmleçli 50; liste yalın alanlarla (bugünkü iyi kalıp); önizleme imzalı adresle; yükleme parçalı. |

**Bugünkü karşılığı ve fark.** `Documents/Index` (React; klasör ağacı, dosyalar, uygunluk, etkinlik), `Documents/Upload`, `Scope`, `Timeline`, `Matching`, `ReportBuilder`, `Deliveries` (rapor 04 §2). "Yükle" klasör seçilmeden kapalıdır; aynı ad sessizce yeni sürüm olur (`DocumentAppService` :82-84; rapor 04 §3); açılışta en az 8 istek atılır (`JS/documents/DocumentsRoot.jsx:249-281, 340-367, 426-442`; ŞÜPHE); belge listesi sayfalıdır ve iyi örnektir (rapor 09 §3.2). Belge ile hibe dosyası ve belge ile görev arasında bağ **bugün yok**; en az 7 ayrı ek modeli vardır (rapor 04 §1). Sistem belge türleri kurumda "—" görünür, tür alanları kaydedilmez (`A/Documents/DocumentFileAppService.cs:711-723`). "İstenenler" tek kavramı **bugün yok** (uygunluk kalemi ve hibe evrakı ayrı).

**Sorgulananlar.** Klasör zorunluluğu kalkar (klasör bir görünümdür). Dört adımlı teslim şeridi üç ayrı sayfada (`JS/components/documents/flow.js:13-18`) → Proje › Rapor'da tek "Paketi hazırla". Kalkan pencereler: `CreateModal` (yeni klasör), yetim `EditModal`, `TemplateModal`. Kalkanlar: belge kural motoru, entegrasyon sekmesi, şablon oluşturucu, yetim `Documents/Admin` (rapor 04 §9).

### K-14 · Belge paneli (`/belgeler/{id}`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bir belgeyi görmek, doğru kayda bağlamak, sürümünü yönetmek. |
| 2 | Birincil kullanıcı | Belgeyi yükleyen ya da inceleyen. |
| 3 | Geliş nedeni | Belge listesi; kayıt sekmesindeki satır; görev ya da hareket eki; arama. |
| 4 | Temel bilgi | Önizleme · ad · tür · bağlı kayıtlar · sürüm (kaçıncı, kim, ne zaman) · durum · belge tarihi. |
| 5 | İkincil bilgi | Tutar ve para birimi, dönem, dış referans, geçerlilik bitişi, etiketler; sürüm geçmişi; erişim izi; inceleme notu. |
| 6 | Birincil aksiyon | Duruma göre: istenen belgede inceleyene **Onayla / Revizyon iste**; diğerlerinde **İndir**. |
| 7 | İkincil aksiyonlar | Yeni sürüm yükle; kayda bağla/bağı kaldır; yeniden adlandır; paylaşım bağlantısı (süreli); belgeden öneri çıkar (§1.10); sil (geri alınabilir). |
| 8 | Bağlamsal bağlantılar | Bağlı kayıt; aynı kaydın diğer belgeleri. |
| 9 | Boş durum | Önizlenemeyen türde simge ve "İndir". |
| 10 | Yüklenme ve hata | Bilgiler hemen, önizleme ardından; önizleme düşerse indirme çalışır. |
| 11 | Yetki ve durum | Kilitli belge: yalnız indirme ve paylaşma. Bağlı kaydı göremeyen belgeyi göremez. |
| 12 | Performans ve veri | 1 istek + imzalı adres; büyük dosyada sayfa sayfa önizleme. Görüntüleme izi yazma isteğini bekletmez. |

**Bugünkü karşılığı ve fark.** Belge ayrıntısı `Documents/Index` içindeki çekmecedir; açılış `Viewed` izi yazar; alanlar: ad, tür, tutar ve para birimi, belge tarihi, dönem, durum (Draft/Final/Matched/Expired; Expired kendiliğinden verilmez), geçerlilik, saklama, dış referans, kilit, sürüm sayısı, etiketler (rapor 04 §1). `Lock()` hiçbir yerden çağrılmaz; paket "gönderildi" işaretlenemez; dış alıcı güncel son sürümü indirir; tek belge için paylaşım bağlantısı açılmaz (`A/Documents/ExternalShareAppService.cs:243`). İçerik özeti (hash) yalnız bir ek modelinde vardır; "bu belge zaten var" denetimi **bugün yok**.

**Sorgulananlar.** Tür önerisinin ayrı onay adımı kalkar (öneri alanın içinde görünür). Muhasebe rolünün eşleştirme yapamaması (`ManageMeta` izni yok; rapor 04 §6) hedefte Finans Sorumlusu yetkisiyle çözülür. Ayrı "eşleştirme" sayfası yoktur: belge panelden harekete bağlanır.

### K-16 · Gelen Kutusu (`/gelen-kutusu`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kullanıcıya gelen her haberi tek yerde toplamak ve işe dönüştürmek. |
| 2 | Birincil kullanıcı | Herkes. |
| 3 | Geliş nedeni | Üst çubuktaki gelen kutusu simgesi (açılır özet → "Tümünü gör"); e-postadaki bağlantı. |
| 4 | Temel bilgi | Üç düzey: **Benden iş bekliyor · Bilgi · Yenilikler**. Satır: ne oldu (bir cümle) · hangi kayıt · kim · ne zaman · eylem düğmesi (varsa). Aynı kaydın art arda haberleri tek satırda toplanır ("5 yeni yorum"). |
| 5 | İkincil bilgi | Arka plan işlerinin sonucu (dışa aktarma hazır, belge okundu); sürüm notları ve duyurular. |
| 6 | Birincil aksiyon | Satırdaki eylem (kayda ve eyleme götürür; kayıt eylem vurgulu açılır). |
| 7 | İkincil aksiyonlar | Okundu işaretle; tümünü okundu yap; ertele; bu türü sustur (K-21'e götürmeden satırdan). |
| 8 | Bağlamsal bağlantılar | Kayıt; K-21 bildirim tercihleri. |
| 9 | Boş durum | "Hepsi tamam." |
| 10 | Yüklenme ve hata | Üst çubuk rozetinin sayısı ayrı hafif uçtan; liste açılınca yüklenir. |
| 11 | Yetki ve durum | Kullanıcı artık göremediği kaydın bildirimini açamaz; satır "Bu kayda erişiminiz kalmadı" der. Sayaç kullanıcıya aittir (bugün "okunmamış" sayısı bütün kuruma ait; rapor 08 §3). |
| 12 | Performans ve veri | İmleçli 50; canlı güncelleme olayla; rozet sayısı oturum yanıtının parçası (ayrı istek değil). |

**Bugünkü karşılığı ve fark.** `/Notifications` (geçmiş ve tercihler aynı sayfada), zil açılır kutusu, `/ReleaseNotes`, haber şeridi (rapor 10 §2; rapor 05 §2). 70 bildirim türü, 8 kategori; gruplama alanları vardır (`GroupKey`, `OccurrenceCount`); derin bağlantı her gösterimde üretilir (`NotificationTypeRegistry.BuildDeepLink`); `AiDraftsFailed` bağlantısızdır; e-postalarda kayda giden bağlantı yoktur (rapor 10 §3). Üç düzeyli ayrım ve satırdan eylem **bugün yok**.

**Sorgulananlar.** Bildirimler ve Yenilikler iki sayfa → tek kutu. Tercihler bu sayfadan çıkar (K-21). Yenilik penceresi (açılışta çıkan) kalkar; yenilik bir satırdır.

### K-17 · Arama (`/ara`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Adını bildiği kayda en kısa yoldan ulaştırmak; ana gezinme aracı olmak. |
| 2 | Birincil kullanıcı | Herkes; danışmanda kurum değiştirmenin de yolu. |
| 3 | Geliş nedeni | `Ctrl K`; üst çubuktaki kutu. |
| 4 | Temel bilgi | Palet: türe göre gruplu sonuç (hibe dosyası, çağrı, proje, görev, belge, hareket, kişi; danışmanda kurum) · her sonuçta ad, tür, durum, bağlı kayıt. Boş palet: son görüntülenen 10 kayıt ve sık eylemler. |
| 5 | İkincil bilgi | Sonuç sayfası (`/ara?q=`): tür süzgeci, tarih, proje; eşleşen metin vurgulu. |
| 6 | Birincil aksiyon | `Enter` ilk sonucu açar. |
| 7 | İkincil aksiyonlar | Paletten eylem çalıştır ("yeni görev", "masraf ekle"); "Tümünü gör" → sonuç sayfası; sonucu yeni sekmede aç. |
| 8 | Bağlamsal bağlantılar | Sonuç → kayıt (panel ya da sayfa). |
| 9 | Boş durum | "Sonuç yok" + yazım önerisi + "bu adla yeni görev oluştur". |
| 10 | Yüklenme ve hata | Yazarken gecikmeli sorgu; hata kullanıcıya söylenir (bugün söylenmiyor; rapor 08 §8 #8). |
| 11 | Yetki ve durum | Başka kurumun kaydı hiçbir aramada dönmez (D-06). Danışmanın kurum araması ayrı gruptur ve kurum bağlamını değiştirir. |
| 12 | Performans ve veri | Palet yanıtı 300 ms altında (HEDEF); tek arama ucu, tür başına 5 sonuç; sonuç sayfası imleçli; son görüntülenenler sunucuda. |

**Bugünkü karşılığı ve fark.** Genel arama yalnız görev, proje, hibe başvurusu ve fatura numarasını arar; tür başına 5 sonuç, en az 2 karakter, "Tümünü gör" yok (`A/Search/RecordSearchAppService.cs:60-140`; ≈ 16–18 sorgu, rapor 09 §3.1, ŞÜPHE). Çağrı, belge, form, gider/gelir, takvim, bildirim ve kurum aranmaz (rapor 08 §1). Son görüntülenenler gerçek anlamda yoktur (palet son 5'i cihazda tutar). Asistan palete ikinci kapıdır (kural tabanlı; `W/wwwroot/js/apya-assistant.js`). Sonuç sayfası **bugün yok**.

**Sorgulananlar.** Kiracı rozetindeki ilk 50 kurumluk açılır liste (`P/Shared/Components/TenantBadge/TenantBadgeViewComponent.cs`; rapor 08 §8 #9) → kurum araması. Asistan ile palet tek giriş kutusunu paylaşır; asistan dış yapay zekâ kullanmaz, eylem motorundan beslenir.

### K-18 · Kurum profili (`/ayarlar/kurum`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kurum kimliğinin ve hibe uygunluğunu belirleyen verilerin tek kaynağı olmak; her formda yeniden sorulmasını önlemek. |
| 2 | Birincil kullanıcı | Yönetici. |
| 3 | Geliş nedeni | İlk kurulumun birinci adımı; K-02 ve K-05'teki "eksik bilgi" bağlantısı (ilgili alana odaklanır); Ayarlar. |
| 4 | Temel bilgi | Unvan · vergi numarası · kurum türü ve sektör · adres ve il · yetkili temsilci · kuruluş yılı · çalışan sayısı · yıllık ciro aralığı · **tamamlanma durumu** ("uygunluk için 4 alan eksik"). |
| 5 | İkincil bilgi | Hibe parametreleri (programların sorduğu ek veriler, gruplanmış); kurum belgeleri (faaliyet belgesi, imza sirküleri vb.; geçerlilik bitişiyle); logo; bekleyen öneriler (belgeden çıkan değerler). |
| 6 | Birincil aksiyon | Eksik varsa **Eksikleri tamamla** (yalnız eksik alanları sırayla gösterir). Yoksa düğme yok; alanlar yerinde düzenlenir. |
| 7 | İkincil aksiyonlar | **Belgeden doldur** (belge yükle → öneriler, §1.10); kurum belgesi yükle; değişiklik geçmişi. |
| 8 | Bağlamsal bağlantılar | K-23 (yapay zekâ izni); K-02 (profil değişince "uygunluk yeniden hesaplandı"); K-20 (fatura bilgisi buradan dondurularak kopyalanır). |
| 9 | Boş durum | Kayıt talebinde verilen bilgiler önceden doludur; boş sayfa hiç görünmez. |
| 10 | Yüklenme ve hata | Alan bazlı kaydetme; vergi numarası biçim denetimi alan terk edilince. |
| 11 | Yetki ve durum | Yalnız Yönetici düzenler; diğer roller okur. Danışman, kurum adına düzenleyebilir (danışman şeridi ve iz kaydıyla). Protokolde ve faturada dondurulmuş kopyalar bu değişiklikten etkilenmez. |
| 12 | Performans ve veri | Tek ekran sorgusu; parametre grupları açılınca; profil değişimi uygunluk okuma modelini arka planda yeniden hesaplatır. |

**Bugünkü karşılığı ve fark.** `CompanyProfile/Index`, `CompanyProfile/Data` (kurum verileri, yapay zekâ izinleri), `CompanyProfile/DataImport` (belgeden doldur sihirbazı), `Grants/FirmParameters` ve `Edit`; ayrıca `TenantProfile` (paket, vergi no, unvan, adres, temsilci) (rapor 01 §2, rapor 05 §1). Kurum kimliği dört ayrı kayıtta tutulur (D §10). Belgeden doldur bugün vardır ve sayfa, alıntı, güven gösterir (rapor 06 §4). Tamamlanma durumu ve "yalnız eksikleri sor" akışı **bugün yok**.

**Sorgulananlar.** Üç profil sayfası ve kayıt talebindeki kimlik alanları → tek sayfa. Belgeden doldur ayrı sihirbaz sayfası olmaktan çıkar, aynı sayfadaki öneri kartlarıdır. Tekrar: unvan ve vergi numarası kayıt talebi, protokol, kurum profili ve firma profilinde ayrı ayrı soruluyordu.

### K-19 · Ekip ve roller (`/ayarlar/ekip`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kuruma kişi eklemek ve kimin ne yapabileceğini anlaşılır biçimde belirlemek. |
| 2 | Birincil kullanıcı | Yönetici. |
| 3 | Geliş nedeni | İlk kurulumun ikinci adımı; Ayarlar; görev atarken "kişi yok → davet et". |
| 4 | Temel bilgi | Satır: ad · e-posta · rol · durum (etkin, davet bekliyor, pasif) · son giriş · üyesi olduğu proje sayısı. Üstte: paket kullanıcı sınırı ("7 / 10"). |
| 5 | İkincil bilgi | Rol açıklamaları (her rol için "ne yapar, ne yapamaz" üç satır); proje bazlı görünürlük ayarı (KARAR K-16); bekleyen davetler. |
| 6 | Birincil aksiyon | **Davet et**: e-posta ve rol; kişi parolasını kendisi belirler. |
| 7 | İkincil aksiyonlar | Rol değiştir; pasifleştir (işleri devret adımıyla); daveti yeniden gönder ya da iptal et. |
| 8 | Bağlamsal bağlantılar | Kişinin işleri (K-08, sorumlu süzgeciyle); K-20 (sınır dolduysa). |
| 9 | Boş durum | "Tek başınasınız. Ekibinizi davet edin." |
| 10 | Yüklenme ve hata | Sınır doluysa "Davet et" pasif, neden ve "Paketi yükselt" bağlantısı. |
| 11 | Yetki ve durum | Yalnız Yönetici. Son yönetici pasifleştirilemez. Danışman rolü buradan verilmez (PARGETTO atar). |
| 12 | Performans ve veri | İmleçli 50; rol tanımları oturum yanıtıyla gelir. |

**Bugünkü karşılığı ve fark.** Çerçevenin hazır ekranları `/Identity/Users` ve `/Identity/Roles`, izin penceresi (121 izin: 91+30) (rapor 05 §2, §5). Kullanıcı ekleme üst çubuktaki "Kullanıcı Ekle" ile hazır pencereyi açar (`W/wwwroot/js/apya-shell-actions.js:148-166`); davet yoktur, parolayı yönetici belirler, rol açıklaması yoktur. Hazır roller: Proje Sorumlusu, Muhasebe, Gözlemci (`A/Tenants/TenantRoleTemplates.cs:33-108`). E-posta daveti, Üye ve Koordinatör rolleri **bugün yok** (D-07).

**Sorgulananlar.** 121 izinlik onay kutusu penceresi kuruma gösterilmez; kurum hazır rollerden seçer. `SetPasswordModal` kalkar. Kullanıcı ve rol iki ayrı sayfa değildir.

### K-20 · Paket ve faturalar (`/ayarlar/paket`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Kurumun paketini, bitiş tarihini ve abonelik faturalarını göstermek; yenilemeyi ve yükseltmeyi danışman aramadan yaptırmak. |
| 2 | Birincil kullanıcı | Yönetici. |
| 3 | Geliş nedeni | Paket bitiş uyarısı; salt okunur bandı; sınır aşımı ("proje sınırına ulaştınız"). |
| 4 | Temel bilgi | Paket adı · bitiş tarihi ve kalan gün · durum (Etkin, Yenileme bekliyor, Salt okunur) · kullanım (kullanıcı ve proje: kullanılan / sınır) · açık fatura (tutar, para birimi, son ödeme) · hizmet protokolü (no, tarih aralığı). |
| 5 | İkincil bilgi | Geçmiş faturalar; protokol metni (dondurulmuş kopya); paketlerin karşılaştırması. |
| 6 | Birincil aksiyon | Duruma göre: **Paketi yenile** / **Yükseltme iste** / açık fatura varsa **Ödeme bildir**. |
| 7 | İkincil aksiyonlar | Faturayı indir; fatura bilgisini güncelle; protokolü indir. |
| 8 | Bağlamsal bağlantılar | K-18 (fatura kimliği); K-19 (kullanıcı sınırı). |
| 9 | Boş durum | Fatura yoksa "Henüz fatura yok." |
| 10 | Yüklenme ve hata | Ödeme bildirimi sonrası durum "Onay bekliyor" olur; kullanıcı ne beklediğini görür. |
| 11 | Yetki ve durum | Yönetici ve Finans Sorumlusu görür; yalnız Yönetici eylem yapar. Salt okunur kurumda bu sayfa tam çalışır. |
| 12 | Performans ve veri | Tek ekran sorgusu; fatura dosyası imzalı adresle. |

**Bugünkü karşılığı ve fark.** `Subscription/Index` (Paketim, sözleşme, faturalar; "Yükseltme iste / Ödedim") ve `Subscription/ReadOnly` (rapor 05 §2). Yükseltme yalnız e-posta, telefon ya da dış bağlantıdır; kanal tanımlı değilse çıkmazdır (`P/Subscription/Index.cshtml:202-231`). "Süremi uzat" yoktur. Sayfa `TenantSettings.Default` izni ister; hazır rollerde olmadığı için yönetici dışındakiler erişim reddi alır. Kurum yalnız "ödedim" bildirir (DeclarePayment); çevrimiçi ödeme yoktur ve bu belge de önermez. Paket kartlarında bedel gösterilmez (bugünkü karar korunur). Kendi kendine yenileme isteği **bugün yok**.

**Sorgulananlar.** `Subscription/ReadOnly` ayrı sayfa → kabuk bandı. Plan seçimi kayıt talebinde ve protokolde iki kez gösteriliyordu → bir kez. Proje finansı ile abonelik faturaları ayrı kalır (D §9).

### K-24 · Giriş, kayıt talebi, protokol, ilk kurulum (`/Account/*`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Yeni kurumu ilk temastan ilk işe en az adımla getirmek; mevcut kullanıcıyı hızla içeri almak. |
| 2 | Birincil kullanıcı | Hesabı olmayan kurum yetkilisi; dönen kullanıcı. |
| 3 | Geliş nedeni | Tanıtım sitesi; herkese açık katalog (G-01); davet ya da protokol e-postası; oturumun bitmesi. |
| 4 | Temel bilgi | **Giriş:** e-posta, parola. **Kayıt talebi:** kurum unvanı, vergi no, yetkili adı, e-posta, telefon, paket tercihi. **Protokol:** dondurulmuş protokol metni, onay, parola belirleme. **İlk kurulum:** üç adım ve ilerleme. |
| 5 | İkincil bilgi | Şifremi unuttum; aydınlatma metni ve gizlilik politikası bağlantıları; talep durumu ("inceleniyor"). |
| 6 | Birincil aksiyon | Giriş: **Giriş yap**. Kayıt talebi: **Talebi gönder**. Protokol: **Onayla ve başla** (oturumu açar, Ana Sayfa'ya götürür). |
| 7 | İkincil aksiyonlar | Parola sıfırlama; talebi düzelt; kurulum adımını atla. |
| 8 | Bağlamsal bağlantılar | G-01 (çağrıdan gelindiyse giriş sonrası o çağrıya döner); K-18, K-19, K-02 (kurulum adımları). |
| 9 | Boş durum | Yok (form sayfaları). |
| 10 | Yüklenme ve hata | Hatalı girişte hangi alanın yanlış olduğu söylenmez; kilitlenmede bekleme süresi yazar. Süresi dolmuş protokol bağlantısı "yenisini iste" sunar. |
| 11 | Yetki ve durum | Giriş, kayıt talebi ve protokol hesapsız açılır; ilk kurulum oturum ister (adres ailesi aynı, erişim farklı; §5 karar 14). Birden çok kuruma üye kimlik girişten sonra kurum seçer (KARAR K-24; model şimdi, özellik sonra). |
| 12 | Performans ve veri | Giriş sayfası kabuk paketini yüklemez (ayrı küçük giriş); giriş yanıtı oturum bilgisini taşır, ek kabuk isteği gerekmez (HEDEF). |

**Bugünkü karşılığı ve fark.** `Account/Login`, `ForgotPassword`, `PasswordResetLinkSent`, `ResetPassword`, `RegistrationRequest` (sihirbaz), `RegistrationRequestSent`, `Protokol` (jetonlu; onay + parola), `ProtokolTamam`, yetim `Register` (rapor 05 §2). Protokol onayından sonra kullanıcı giriş sayfasına gönderilir ve az önce belirlediği parolayı **yeniden** yazar; paket iki kez seçilir (rapor 05 §4). İlk giriş `/Makro`'ya düşer, tur slaytları açılır; kurulum görev listesi yoktur. `/Account/Protokol` ve `/Account/ResetPassword` adresleri e-postalarda yaşadığı için aynen korunur (rapor 10 §8). Üç adımlı ilk kurulum **bugün yok**; iki adımlı doğrulama yoktur (danışman hesapları için önerilir, §5 karar 16).

**Sorgulananlar.** `PasswordResetLinkSent`, `RegistrationRequestSent`, `ProtokolTamam` ayrı sayfa olmaktan çıkar (aynı sayfada sonuç durumu). Çift parola girişi ve çift paket seçimi kalkar. Tur slaytları yerine Ana Sayfa'daki üç adım.

### 3.2 İşletim kabuğu · tam tanımlar

### O-01 · Masa (`/isletim`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Danışmana "hangi kurum benden ne bekliyor?" sorusunun yanıtını vermek. |
| 2 | Birincil kullanıcı | Danışman; PARGETTO yöneticisi (ekip görünümü). |
| 3 | Geliş nedeni | Danışmanın açılış ekranı; bir dosyayı bitirdikten sonra. |
| 4 | Temel bilgi | **Bende** (bana düşen işler: kurum, dosya, eylem, son gün) · **Kurumda** (kurumu beklediğim işler ve kaç gündür) · **Fon kurumunda** (karar ve onay bekleyenler) · bu hafta biten tarihler · yeni kayıt talebi ve yeni dosya sayıları. |
| 5 | İkincil bilgi | Ekip görünümü (danışman başına yük); 7 günden uzun bekleyenler; paketi bitmek üzere olan kurumlar. |
| 6 | Birincil aksiyon | İlk "Bende" satırındaki eylem; kurumun dosyasını (K-05) danışman şeridiyle açar. |
| 7 | İkincil aksiyonlar | Kuruma hatırlat (hazır mesaj); işi başka danışmana devret; ertele; "yalnız benim / ekip" geçişi. |
| 8 | Bağlamsal bağlantılar | K-05; O-02 kurum kartı; O-03 (aynı süzgeçle). |
| 9 | Boş durum | "Bende bekleyen iş yok" + kurumda en uzun bekleyenler. |
| 10 | Yüklenme ve hata | Üç bölüm ayrı iskelet; kısmi yanıt. |
| 11 | Yetki ve durum | Danışman yalnız atandığı kurumları görür; PARGETTO yöneticisi hepsini. Her kurum kaydı açılışı iz bırakır. |
| 12 | Performans ve veri | İş kuyruğu okuma modelinden tek sorgu; kurum sayısından bağımsız (1000+ kurumda sabit; HEDEF). Bölüm başına ilk 20 satır, "Tümünü gör" → O-03. |

**Bugünkü karşılığı ve fark.** `/Grants/Today`'in danışman kurgusu: "Bende / Firmada / Kurumda" ve bana atanan / ekip (rapor 08 §2). Bugünkü servis danışmanda ≈ 16 sorgu yapar ve tavansızdır (`A/Grants/GrantTodayAppService.cs:341-375`; rapor 09 §3.1, ŞÜPHE). Bugünkü sözlükte "Kurum" hem müşteriyi hem hibeyi veren kurumu anlatır (`GrantPartyRole.Kurum`; rapor 01 §8); hedefte hibeyi veren her yerde **fon kurumu**dur. Yalnız hibe işlerini kapsar; kayıt talebi, paket bitişi ve devretme **bugün yok**.

**Sorgulananlar.** Danışmanın bugünkü açılışı da `/Makro`'dur; Masa onun yerini alır. Ayrı `Interests` yönlendirici sayfası ve ölü `Pipeline` sayfası (`P/Grants/Pipeline.cshtml.cs:18-20`) taşınmaz.

### O-02 · Kurumlar ve kurum kartı (`/isletim/kurumlar`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Müşteri kurumları yaşam döngüsüyle yönetmek: talep, protokol, etkin, yenileme, salt okunur. |
| 2 | Birincil kullanıcı | PARGETTO yöneticisi; danışman (kendi kurumları). |
| 3 | Geliş nedeni | Menü; yeni kayıt talebi bildirimi; kurum araması; Masa'daki kurum adı. |
| 4 | Temel bilgi | Liste: kurum adı · durum (Talep · Protokol bekliyor · Etkin · Yenileme bekliyor · Salt okunur · Askıda · Kapatıldı) · paket ve bitiş · danışman · açık dosya sayısı · son etkinlik. Kart başlığı: aynı alanlar + birincil eylem. |
| 5 | İkincil bilgi | Kart sekmeleri: **Özet** (kimlik, kullanım, açık dosyalar) · **Abonelik** (protokoller, faturalar) · **Kişiler** · **Geçmiş** (durum değişiklikleri, danışman erişimleri). |
| 6 | Birincil aksiyon | Duruma göre: Talep → **Onayla ve davet et** / **Reddet** · Protokol bekliyor → **Hatırlat** · Etkin → **Kurum olarak görüntüle** · Yenileme bekliyor → **Yenile**. |
| 7 | İkincil aksiyonlar | Danışman ata; paket değiştir; askıya al (gerekçeli); yapay zekâ iznini ve kotasını ayarla; kurumu kapat (yazılı onay). |
| 8 | Bağlamsal bağlantılar | Kurumun dosyaları (O-03, kurum süzgeciyle); faturaları (O-06); kurum kabuğu (danışman şeridiyle). |
| 9 | Boş durum | Süzgeç boşu standardı. |
| 10 | Yüklenme ve hata | Liste standardı; kurum adları ve serbest metin alanları her zaman kaçışlı basılır. |
| 11 | Yetki ve durum | "Kurum olarak görüntüle" gerekçe ister, süreyle sınırlıdır ve kurumun Geçmiş'inde görünür. Satır eylemleri duruma göre gelir (hepsi her satırda değil). |
| 12 | Performans ve veri | İmleçli 50; salt okunur durumu saklanan alandan (satır başına hesap yok); kurum kartı tek ekran sorgusu. |

**Bugünkü karşılığı ve fark.** `TenantManagement/Tenants/Index` (her satırda aynı 9 eylem; durum rozeti hep "Aktif": `Index.js:121-129`; "Sil" metni yanlış biçimde "kalıcı" der), `CreateModal` (3 sekme), `EditModal`, `Admin/RegistrationRequests`, `TenantManagement/AiSettings` (kurum listesi ilk 100: `Index.cshtml.cs:119`) (rapor 05 §2–3, rapor 06 §2). Bürünme gerekçesiz ve süresizdir (`D/Tenants/ImpersonationTargetFinder.cs:54`). Liste alanlarının kaçışsız basıldığı şüphesi vardır (`Index.js:191,196-210`; ŞÜPHE). Askıya alma, kurum kartı ve durumların tek yaşam döngüsü **bugün yok**.

**Sorgulananlar.** Kayıt talepleri ayrı sayfa değil, listenin "Talep" süzgecidir. Kalkan pencereler: `CreateModal`, `EditModal`, `SetPasswordModal`, özellik yönetimi penceresi. Kurum başına yapay zekâ ayarı ayrı sayfa değil, karttaki eylemdir.

### O-03 · Dosyalar (`/isletim/dosyalar`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Bütün kurumların hibe dosyalarını aşamaya göre tek listede izlemek. |
| 2 | Birincil kullanıcı | Danışman. |
| 3 | Geliş nedeni | Menü; Masa'daki "Tümünü gör"; huni sayısına tıklama. |
| 4 | Temel bilgi | Satır: kurum · dosya (çağrı) · aşama ve ayrıntı durumu · sıra kimde ve kaç gündür · en yakın son gün · danışman · tutar (para birimiyle). Üstte aşama sayıları (her biri süzgeçtir). |
| 5 | İkincil bilgi | Karar sonucu; son hareket; bağlı proje durumu; dönüşüm oranları (huni, ayrı rapor görünümü). |
| 6 | Birincil aksiyon | Satırı açmak (K-05, danışman şeridiyle). Satır sonunda danışmana ait sıradaki eylem. |
| 7 | İkincil aksiyonlar | Süzgeç (aşama, kurum, çağrı, danışman, "sıra bende"); kayıtlı görünüm; toplu danışman atama; dışa aktarma; hesapsız gelen talepleri gör ("Talepler" süzgeci). |
| 8 | Bağlamsal bağlantılar | K-05; O-02 kurum kartı; O-04 çağrı. |
| 9 | Boş durum | Süzgeç boşu standardı. |
| 10 | Yüklenme ve hata | Liste standardı. |
| 11 | Yetki ve durum | Danışman atandığı kurumların dosyalarını görür; yönetici hepsini. Aşamayı elle ilerletme yoktur; aşama olgulardan doğar. |
| 12 | Performans ve veri | İmleçli 50; kurumlar arası tek sorgu (kurum başına sorgu yok); aşama sayıları okuma modelinden. |

**Bugünkü karşılığı ve fark.** `Grants/Applications` (dilim, taş, tutar penceresiyle), `Requests`, `Interests`, `InterestReview`, `Leads` (hesapsız talep), `Funnel` (rapor 01 §2). Liste kurum başına ayrı sorgu atar ve sayfalamaz (`A/Grants/GrantApplicationHostAppService.cs:62-85`); tek kaydı açmak için bütün kurumlar taranır (`:271-314`) (ŞÜPHE). Danışman eylemleri dosyada değil ayrı inceleme sayfasındadır (`P/Grants/InterestReview.js:98-100, 174-182`). "İlerlet" düğmesi gizlidir ama ucu açıktır (`GrantApplicationHostAppService.cs:87`). Tutar sabit ₺ (`P/Grants/Applications.js:19`).

**Sorgulananlar.** Talepler, Başvurular, İlgiler, İlgi inceleme → aşama süzgeçli tek liste; ayrıntı her zaman K-05. Başvurular sayfasındaki dilim/taş/tutar penceresi kalkar (dosyanın Raporlar sekmesi). Hesapsız talepler (`Leads`) bir kuruma bağlı olmadığı için bu listede ayrı süzgeçtir; kalıcı yeri açık karardır (§5 karar 8).

### O-04 · Hibe Kataloğu (`/isletim/katalog`)

| # | Madde | İçerik |
|---|---|---|
| 1 | Amaç | Programları, çağrıları ve künyelerini doğru ve güncel tutmak; kurumlara doğru çağrıyı göstermenin kaynağı olmak. |
| 2 | Birincil kullanıcı | Katalog sorumlusu danışman. |
| 3 | Geliş nedeni | Menü; tarama kuyruğundan gelen taslak (O-05); "künye eksik" uyarısı; süresi dolan çağrı. |
| 4 | Temel bilgi | Liste: program adı · fon kurumu · açık çağrı ve son başvuru · künye tamlığı ("11 / 14 alan") · yayın durumu (Taslak · Yayında · Kapandı) · kaynak ve son kontrol tarihi · açık dosya sayısı. |
| 5 | İkincil bilgi | Program sayfası sekmeleri: **Genel** (tutar, oran, süre, uygunluk) · **Başvuru sistemleri** (adresler) · **Dosyalar** (sürümlü) · **Yapılacaklar ve raporlar** (aşama işleri, rapor kuralları) · **Evrak ve bütçe** (istenen evrak, uygun maliyet kalemleri) · **Geçmiş** (dönemler, kazananlar). Künye eksikleri listesi; fon kurumları; eşleşme ağırlıkları. |
| 6 | Birincil aksiyon | Listede **Çağrı ekle** (duyuru metni ya da bağlantısından; alanlar öneri olarak gelir, §1.10). Program sayfasında taslak için **Yayınla**. |
| 7 | İkincil aksiyonlar | Çağrıyı kurumlara gönder (uygun kurum adayları ve gerekçesiyle); süreyi uzat; fon kurumlarını birleştir; içe aktar; afiş yükle; kapat. |
| 8 | Bağlamsal bağlantılar | K-03 (kurumun gördüğü hali: "önizle"); O-05; O-03 (bu çağrının dosyaları). |
| 9 | Boş durum | "İlk programı duyuru metninden ekleyin." |
| 10 | Yüklenme ve hata | Yayınlamada eksik zorunlu alanlar listelenir; yayın engellenir, nedeni yazar. |
| 11 | Yetki ve durum | Künyeyi yalnız katalog yetkisi olan düzenler; diğer danışmanlar ve kurum salt okur (bugünkü kural: `P/Grants/Program.cshtml.cs:23-24`). **Katalog kuralı:** LGBT/trans desteği içeren çağrı ve kuruluşlar kataloğa alınmaz; yayın denetim listesinde ayrı madde olarak sorulur. Yayın her zaman insan onayıyladır (KARAR K-22). |
| 12 | Performans ve veri | İmleçli 50; program sayfası tek ekran sorgusu, sekmeler açılınca; aday kurum listesi önceden hesaplı uygunluk okuma modelinden (kurum başına sorgu yok). |

**Bugünkü karşılığı ve fark.** `Grants/Programs`, `Program` (künye; sekmeler `general, systems, files, tasks, documents`: `P/Grants/Program.cshtml.cs:29`; parçalar `_GrantProgramTasks`, `_GrantReportRules`, `_GrantProgramDocuments`, `_GrantProgramFiles`, `_GrantProgramGaps`, `_GrantProgramHistory`, `_GrantSystems`), `Parameters` (730 satırlık form), `ParameterCriteria`, `MatchWeights`, `Issuer`, `History`, `Import` (duyuru metninden çağrı; asıl oluşturma yolu), `Dispatch`, `StageTemplates`, `NotificationTemplates`, `BannerSettings` (rapor 01 §2). Aday kurum listesi ≈ 10 + 11×K sorgu yapar (K = kurum sayısı; `A/Grants/GrantHostDispatchAppService.cs`; rapor 09 §3.1, ŞÜPHE). Tarama sonucu koşullar tutarsa **onaysız yayımlanır** (`D/Grants/GrantAutoPublishGate.cs`; rapor 06 §4) → hedefte her zaman onay. Künye tamlık sayacı liste sütunu olarak **bugün yok** (eksikler künye içinde gösterilir).

**Sorgulananlar.** Yetim `CreateModal` / `EditModal`, `CallImportModal`, `ProgramImportModal`, `FirmDataImportModal` → tek aktarım akışı. 730 satırlık `Parameters` formu künye sekmelerine dağılır. Çağrıyı gönderme sihirbazı (`Dispatch`) ayrı sayfa değil, çağrıdaki eylemin paneli. Hibe bildirim şablonları burada kalır, genel şablonlar O-07'de (§5 karar 11).

### 3.3 Kısa tanımlar

### K-15 · Formlar (`/belgeler/formlar`)

| Madde | İçerik |
|---|---|
| Amaç | Kurumun dışarıdan bilgi topladığı formları hazırlamak ve yanıtlarını işe dönüştürmek. |
| Kullanıcı | Proje Sorumlusu. |
| Temel bilgi | Form adı · durum (taslak, yayında, kapalı) · yanıt sayısı · son yanıt · bağlı proje · herkese açık adres. Form sayfası sekmeleri: Tasarım · Yanıtlar · Paylaşım. |
| Birincil aksiyon | Listede **Yeni form**; form sayfasında **Yayınla**; yanıtta **Göreve/kayda dönüştür** (bugün yok). |
| Durumlar | Yayındaki form değişince yeni sürüm doğar, eski yanıtlar kendi sürümüyle okunur (sürümleme bugün yok; rapor 04 §0). Dosya yükleme ve imza alanı gerçek yapılana kadar paletten kalkar (KARAR K-26; bugün dosya yüklenmez, imza düz metindir: `JS/public-form.jsx:125-127`). |
| Veri yükleme | Liste imleçli 50; yanıtlar imleçli; istatistik okuma modelinden; yapay zekâ değerlendirmesi yanıtın yanında öneri olarak. |

Bugün: `DynamicAssets/Index`, `Builder`, `Responses` üç ayrı sayfa (rapor 04 §2) → liste + tek form sayfası. Form yanıtı bugün proje, dosya ya da belge üretmez (yeniden giriş).

### K-21 · Bildirim tercihleri (`/ayarlar/bildirimler`)

| Madde | İçerik |
|---|---|
| Amaç | Kullanıcının hangi haberi hangi kanaldan alacağını seçmesi. |
| Kullanıcı | Herkes (kişisel). |
| Temel bilgi | Üç düzey × kanal tablosu: "Benden iş bekliyor", "Bilgi", "Özet" × uygulama içi, e-posta, anlık bildirim · sessiz saatler · günlük özet saati. "Ayrıntılı" altında kategori bazlı ince ayar. |
| Birincil aksiyon | Yok; her anahtar anında kaydedilir. |
| Durumlar | Kapatılamayan türler kilitli ve nedeni yazılı görünür (bugün tek zorunlu tür: hibe kararı bildirimi; rapor 10 §3). |
| Veri yükleme | Tek küçük sorgu; alan bazlı kaydetme. |

Bugün: tercihler `/Notifications` sayfasının içinde; 8 kategori × 4 kanal (InApp, Email, Digest, Push) (rapor 10 §2–3). Üç düzeyli sade görünüm **bugün yok**.

### K-22 · Bağlantılar ve veri (`/ayarlar/baglantilar`)

| Madde | İçerik |
|---|---|
| Amaç | Dış bağlantıları ve kurumun kendi verisini alma hakkını tek yerde toplamak. |
| Kullanıcı | Yönetici (kurum bağlantıları); her kullanıcı (kendi takvim bağlantısı). |
| Temel bilgi | Dış takvim hesapları (durum, son eşitleme) · takvim abonelik adresi · web kancaları (adres, olaylar, son teslim sonucu) · veri aktarımı (içe aktarma geçmişi) · **Verimi indir** (kurumun bütün verisi ve dosyaları). |
| Birincil aksiyon | Bölüm başına: **Bağla** / **Kanca ekle** / **Veri paketini hazırla**. |
| Durumlar | Bağlantı koptuysa satırda neden ve "Yeniden bağla"; veri paketi arka planda hazırlanır, Gelen Kutusu'na düşer. Abonelik adresi yenilenince eskisi geçersiz olur (uyarıyla). |
| Veri yükleme | Tek ekran sorgusu; teslim günlüğü açılınca sayfalı. Sır değerleri bir kez gösterilir, sonra maskelenir. |

Bugün: `Webhooks/Index` ve iki penceresi (rapor 04 §2), takvimde dış hesaplar ve iCal abonelikleri (rapor 02 §6); `/ical/u/{token}.ics` ve `/Calendars/Callback` adresleri korunur (rapor 10 §8). İçe/dışa aktarma yalnız danışmandadır (`W/Transfer/TransferAccess.cs:36`). Kurumun kendi verisini indirmesi **bugün yok**; kanca teslim günlüğü **bugün yok** (rapor 10 §3).

### K-23 · Yapay zekâ (`/ayarlar/yapay-zeka`)

| Madde | İçerik |
|---|---|
| Amaç | Kurumun yapay zekâ kullanımına izin vermesi ve ne kullanıldığını görmesi. |
| Kullanıcı | Yönetici. |
| Temel bilgi | İzin durumu (belge işleme izni; kim, ne zaman verdi) · bu ayki kullanım ve kota · bekleyen öneriler (kayıt, sayı; her biri kendi kaydına götürür) · hangi işlerde kullanıldığının listesi. |
| Birincil aksiyon | **İzin ver** / **İzni geri al**. |
| Durumlar | Paket kapsamıyorsa "Bu özellik paketinizde yok" (bugün yalnız Premium ve Enterprise; rapor 06 §6). Kota dolduysa öneri üretimi durur, nedeni yazar. |
| Veri yükleme | Tek sorgu; kullanım sayıları okuma modelinden. |

Bugün: izinler `CompanyProfile/Data` içinde (rıza türleri `AiTransfer`, `AiTraining`); kurumun kullanımını gördüğü sade bir ekran yok; AI Merkezi 22 sayfadır ve hiçbiri kurumun günlük işi için ayrı ekran gerektirmez (rapor 06 §2). Kota satırı yoksa kullanım sınırsızdır (`TenantQuotaCostPolicyEngine.cs:38-42`). Serbest sohbet yoktur ve önerilmez.

### G-01 · Herkese açık katalog (`/Hibeler`, `/Hibeler/{id}`, `/Hibeler/Randevu`)

| Madde | İçerik |
|---|---|
| Amaç | Hesabı olmayan ziyaretçiye açık çağrıları göstermek ve kayıt talebine ya da görüşmeye yönlendirmek. |
| Kullanıcı | Konuk. |
| Temel bilgi | Çağrı adı · fon kurumu · son başvuru ve kalan gün · destek tutarı (para birimiyle) · kısa uygunluk testi · kaynak ve son kontrol tarihi. |
| Birincil aksiyon | **Uygun muyum?** (kısa test) → sonuçta **Talep bırak** ya da **Kayıt ol** (K-24). |
| Durumlar | Kapanan çağrı sayfası açılır, "kapandı · benzer açık çağrılar" gösterir. Talep formu açık rıza metni ister ve rızayı kayda bağlar. |
| Veri yükleme | Sunucuda çizilir ve önbelleklenir (arama motoru ve hız için); kabuk paketi yüklenmez. Katalog kuralı burada da geçerlidir. |

Bugün: `Hibeler/Index`, `Hibeler/Detay` (uygunluk testi, talep formu), `Hibeler/Randevu` (belirteçli) (rapor 01 §2). Tutar sabit ₺ (`P/Hibeler/Detay.js:20`). Adresler aynen korunur.

### G-02 · Paylaşım bağlantısı (`/Share/{token}`, `/Paylasim/{token}`)

| Madde | İçerik |
|---|---|
| Amaç | Hesabı olmayan kişiye tek bir kaydı (belge paketi ya da görev) sınırlı yetkiyle açmak. |
| Kullanıcı | Konuk (dış paydaş, fon kurumu görevlisi, tedarikçi). |
| Temel bilgi | Paylaşan kurum · kaydın adı · geçerlilik bitişi · içerik (dosyalar ya da görev özeti) · izin verilen eylem. |
| Birincil aksiyon | Belge paketinde **İndir**; görevde **Yorum yaz / dosya ekle**. |
| Durumlar | Süresi dolmuş ya da iptal edilmiş bağlantı açık bir mesajla kapanır. Paket paylaşımı **o andaki değişmez kopyayı** verir (bugün güncel son sürümü indirir; rapor 04 §3). |
| Veri yükleme | Tek sorgu; dosyalar kısa ömürlü imzalı adresle; her erişim iz bırakır. |

Bugün: `Share/Index` ve `Paylasim/Index` iki ayrı sayfa (rapor 04 §2) → tek konuk kapısı, iki adres de yaşar.

### G-03 · Herkese açık form (`/f/{slug}`)

| Madde | İçerik |
|---|---|
| Amaç | Dış kişiden yapılandırılmış bilgi toplamak. |
| Kullanıcı | Konuk. |
| Temel bilgi | Form başlığı ve açıklaması · alanlar · rıza metni · gönderim sonucu. |
| Birincil aksiyon | **Gönder**. |
| Durumlar | Kapalı form "yanıt almıyor" der. Uzun formda yanıt cihazda taslak kalır. Gönderimden sonra özet ve (izin verildiyse) yanıtın kopyası. |
| Veri yükleme | Sunucuda çizilir, kabuk paketi yüklenmez; şema sürümüyle birlikte gelir; kötüye kullanım sınırı uygulanır. |

Bugün: `F/Index` (yerleşimsiz) (rapor 04 §2). Rıza yanıta bağlı değildir; "Dosya Yükleme" alanı dosyayı yüklemez (rapor 04 §0; KARAR K-26).

### O-05 · Kaynaklar ve tarama kuyruğu (`/isletim/katalog/kaynaklar`)

| Madde | İçerik |
|---|---|
| Amaç | Çağrıların toplandığı kaynakları izlemek ve taramadan çıkan taslakları onaylayıp kataloğa almak. |
| Kullanıcı | Katalog sorumlusu danışman. |
| Temel bilgi | Kaynak: ad, adres, son tarama, sonuç, bulunan öğe sayısı. Kuyruk: taslak çağrı · kaynak · alan başına öneri (alıntı ve güvenle, §1.10) · olası kopya uyarısı. |
| Birincil aksiyon | Kuyruk satırında **Gözden geçir ve yayınla** (O-04'e taslak olarak geçer) ya da **Reddet** (neden seçilir). |
| Durumlar | Tarama düşerse kaynak satırında neden ve son başarılı tarih. **Katalog kuralı:** LGBT/trans desteği içeren çağrı ve kuruluşlar reddedilir; ret nedeni listesinde ayrı seçenektir ve aynı kaynak öğesi yeniden kuyruğa düşmez. Kendiliğinden yayın yoktur (KARAR K-22). |
| Veri yükleme | Kuyruk imleçli 50; tarama arka plan işi, sonucu olayla gelir; günlük tarama kotası görünür. |

Bugün: `Grants/Sources` ve tarama varlıkları (`GrantSource`, `GrantSourceItem`, `GrantScrapeRun`, `GrantDraftField`) (rapor 01 §1–2). Koşullar tutarsa taslak onaysız yayımlanır (`D/Grants/GrantSourceScrapeManager.cs:336`). Ret nedeninde katalog kuralı seçeneği **bugün yok** (kural bugün süreçle uygulanır).

### O-06 · Faturalama ve paketler (`/isletim/faturalama`)

| Madde | İçerik |
|---|---|
| Amaç | Abonelik faturalarını, ödeme bildirimlerini ve paket tanımlarını yönetmek. |
| Kullanıcı | PARGETTO yöneticisi. |
| Temel bilgi | Fatura: kurum · no · tutar ve para birimi · son ödeme · durum (Kesildi · Kısmen ödendi · Ödendi · İptal) · ödeme bildirimi var mı. Sekmeler: Faturalar · Ödeme bildirimleri · Paketler. |
| Birincil aksiyon | Bildirim satırında **Ödemeyi onayla**; listede **Fatura kes**. |
| Durumlar | Onay kurumun paket durumunu aynı işlemde günceller (salt okunur → etkin). Paket değişikliği mevcut kurumları etkiliyorsa etkilenen sayıyı gösterir ve yazılı onay ister. |
| Veri yükleme | İmleçli 50; kurum durumu saklanan alandan. |

Bugün: `Admin/Billing`, `PackageManagement/Index` (rapor 05 §2). Liste 1000 kurumu yükler ve satır başına salt okunur denetimi yapar (`P/Admin/Billing/Index.cshtml.cs:292`; ŞÜPHE).

### O-07 · Yayınlar (`/isletim/yayinlar`)

| Madde | İçerik |
|---|---|
| Amaç | Kurumlara giden sürüm notlarını, duyuruları ve genel bildirim şablonlarını yönetmek. |
| Kullanıcı | PARGETTO yöneticisi. |
| Temel bilgi | Yayın: başlık · tür (sürüm notu, duyuru) · durum (taslak, yayında) · yayın tarihi · hedef (herkes, paket, rol) · okunma sayısı. Şablonlar: tür, kanal, son değişiklik. |
| Birincil aksiyon | **Yeni yayın** → önizle → **Yayınla** (onay adımıyla). |
| Durumlar | Yayın onayı olmadan kurumlara görünmez (bugünkü yayın kapısı korunur). Şablonda eksik değişken varsa kaydetme engellenir. |
| Veri yükleme | İmleçli 50; önizleme kurumun göreceği bileşenle çizilir. |

Bugün: `Admin/ReleaseNotes`, `/Notifications/Templates`, haber şeridi ve `Grants/BannerSettings` (rapor 05 §2, rapor 10 §2). Serbest "duyuru" varlığı için kanıt yalnız haber şeridi ve afiş ayarıdır; hedefli duyuru ve okunma sayısı **bugün yok**. `Admin/LoginScreen` taşınmaz.

### O-08 · Sistem (`/isletim/sistem`)

| Madde | İçerik |
|---|---|
| Amaç | Platformun çalıştığını görmek, sorunu kullanıcıdan önce fark etmek. |
| Kullanıcı | PARGETTO teknik sorumlusu. |
| Temel bilgi | Sekmeler: **Sağlık** (bileşen durumu, son hata oranı, kanal durumu) · **İşler** (arka plan işleri: son koşu, sonuç, bekleyen) · **Denetim** (kim, ne zaman, hangi kurumda ne yaptı) · **Geri bildirim** (kullanıcı bildirimleri ve hata kayıtları) · **Veri aktarımı**. |
| Birincil aksiyon | Sekmeye göre: işi yeniden çalıştır · geri bildirimi işe dönüştür · aktarımı başlat. |
| Durumlar | Sağlık göstergesi gerçek denetimden gelir; ölçülemiyorsa "bilinmiyor" yazar. Eşik aşımında dışarıya uyarı gider. |
| Veri yükleme | Sağlık kısa aralıklı tek sorgu; diğer sekmeler imleçli; denetim süzgeci sunucuda. |

Bugün: `Admin/SystemHealth` (hatalar, bekleyen/terk edilmiş işler, kanal durumu; iki hata penceresi), `Admin/Feedback` ve alt sayfaları, `DataTransfer/Index`, `Admin/Consent` (rapor 05 §2, rapor 10 §5). Kabuktaki "Sistemler çalışıyor" sabit `true` döner (`A/Shell/ShellAppService.cs:521`); sağlık uçları hiçbir denetim çalıştırmaz; işçilerin son koşu kaydı ve dışarı uyarı **bugün yok** (rapor 09 §7, rapor 10 §5). Ayrı bir denetim günlüğü ekranı için raporlarda **kanıt bulunamadı**. `Admin/Macros` taşınmaz.

### O-09 · Yapay zekâ yönetimi (`/isletim/yapay-zeka`)

| Madde | İçerik |
|---|---|
| Amaç | Yapay zekâ sağlayıcılarını, istem sürümlerini, kurum bazında kullanım ve maliyeti yönetmek. |
| Kullanıcı | PARGETTO teknik sorumlusu. |
| Temel bilgi | Sekmeler: **Sağlayıcılar** (model, durum; anahtar adı, değeri değil) · **İstemler** (iş türü, etkin sürüm, geçmiş) · **Kullanım** (kurum × iş türü: çağrı, maliyet, kota, hata oranı, öneri kabul oranı). |
| Birincil aksiyon | İstem sürümünü **Etkinleştir** (önce örnek belgeyle dene). |
| Durumlar | Kotası tanımsız kurum listede işaretlenir (sınırsız kalmaz). Sağlayıcı düşerse öneri işleri kuyrukta bekler ve Sağlık'ta görünür. |
| Veri yükleme | Kullanım okuma modelinden; imleçli; kayıt gerçek sağlayıcı ve model adını taşır. |

Bugün: AI Merkezi 22 sayfa (Dashboard, Reports, UsageLogs, Providers, Prompts, PromptCategories, Bindings, Evaluations, Workflows, Rules ve pencereleri) (rapor 06 §2). Sağlayıcı/model kaydı sabit `"ai-gateway"` yazar (`A/Providers/AiGateway.cs:25`); iş akışı kurallarında alıcıya kullanıcı kimliği elle yazılır (rapor 06 §5). Öneri kabul oranı **bugün yok**.


---

## 4. Ekran sorgulama özeti

Brifteki on sorunun toplu yanıtı. Sol sütun bugünkü sistemde kanıtı olan durumdur; sağ sütun hedefteki karşılığıdır.

### 4.1 Bu ekran gerçekten gerekli mi?

| Bugün | Kanıt | Hedef |
|---|---|---|
| Üç başlangıç ekranı (`/Makro`, `/Dashboard`, `/Grants/Today`) | rapor 08 §2 | K-01 (kurum), O-01 (danışman) |
| Hibe için 51 sayfa | rapor 01 §2 | Yaklaşık 20; kurum için 4 ekran (K-02…K-05) |
| Hibe dosyasının 7 sayfası (`File`, `DetailHost`, `Appeal`, `Documents`, `Implementation`, `Wizard`, `Convert`) | rapor 01 §2 | K-05, beş sekme |
| Finans Merkezi + Faturalar + Giderler + Gelirler + Kurlar | rapor 03 §2 | K-11 ve K-07 › Finans; kayıt K-12 |
| Belge için 7 sayfa (`Index`, `Upload`, `Scope`, `Timeline`, `Matching`, `ReportBuilder`, `Deliveries`) | rapor 04 §2 | K-13, K-14, K-07 › Belgeler ve Rapor |
| Görev ayrıntısının 3 uygulaması + tam sayfa | rapor 02 §4.4 | K-09 |
| 3 kurum profili sayfası + firma parametreleri | rapor 01 §2 | K-18 |
| AI Merkezi 22 sayfa | rapor 06 §2 | K-23 (kurum), O-09 (3 sekme) |
| Danışmanın ayrı dosya sayfaları (`Applications`, `Requests`, `Interests`, `InterestReview`) | rapor 01 §2 | O-03 listesi + K-05 |
| Bildirimler + Yenilikler + haber şeridi | rapor 10 §2, rapor 05 §2 | K-16 |
| Ara sayfalar: `PasswordResetLinkSent`, `RegistrationRequestSent`, `ProtokolTamam`, `Subscription/ReadOnly` | rapor 05 §2 | Aynı sayfada sonuç durumu; kabuk bandı |
| Yetim ya da ölü sayfalar: `Grants/Journey`, `Convert`, `Pipeline`, `CreateModal`/`EditModal`, `Account/Register`, `Documents/Admin`, `Documents/EditModal`, `AiTaskGeneratorModal`, `Calendars/SimulateAuth` | rapor 01 §2, 02 §3, 04 §2, 05 §2 | Taşınmaz |
| `/Makro`, `Admin/Macros`, `Admin/LoginScreen`, `Settings/Menu` (menüde grup kurma) | rapor 05 §2, rapor 08 §1 | Kalkar; menüde yalnız gizleme ve sabitleme |

### 4.2 Gereksiz pencereler

| Bugün | Kanıt | Hedef |
|---|---|---|
| Adında "Modal" geçen 76 dosya; 4 pencere uygulaması | rapor 08 §5, §7 | Tek `Pencere`; yalnız onay, gerekçe, önizleme |
| Görev oluşturma penceresi (16 alan); görev düzenleme penceresi (1023 satır) | rapor 02 §3; `P/Tasks/EditModal.cshtml.cs:145-255` | Tek satır + K-09 paneli |
| Proje: Create, ChangeStatus, BudgetSummary, Indicator, IndicatorEntries, Import, FullImport | rapor 02 §3 | Kısa panel; başlıkta eylem; satır içi düzenleme |
| Finans: BudgetLine, BudgetLineImport, ContextWizard, Tranche, Collection, Deduction, Revision, SupportRate, VatExemption, FxPolicy, IncomeDocument | rapor 03 §2 | Satır içi düzenleme + tek "Finans ayarları" paneli |
| Fatura, gider, gelir, kur: Create/Edit/Payment/Cancel/Import pencereleri | rapor 03 §2 | K-12 paneli |
| Hibe: iki adımlı ilgi penceresi, karar penceresi, görüşme penceresi, çağrı penceresi | `P/Grants/Detail.cshtml:334-401`; `_GrantDecisionModal`, `_GrantMeetingModal`, `_CallModal` | Sekme içi satır formu |
| Kurum yönetimi: Create (3 sekmeli pencere), Edit, SetPassword, özellik yönetimi, izin penceresi | rapor 05 §2 | O-02 kurum kartı; K-19 daveti |
| 15 ayrı içe aktarma penceresi | rapor 08 §4b | Tek `AktarimAkisi` |
| Webhook Create/Edit, klasör Create, şablon penceresi | rapor 04 §2 | Satır içi ya da panel |

### 4.3 Gereksiz açılır listeler ve seçiciler

| Bugün | Kanıt | Hedef |
|---|---|---|
| Her gider/gelir penceresinde 1000 projelik liste | `P/Expenses/ExpenseLookups.cs:23` | Yazdıkça arayan seçici; bağlamdan ön dolu |
| Görev düzenlemede 500 kullanıcı + 1000 etiket + 1000 görev + 500 gider + 500 gelir | `P/Tasks/EditModal.cshtml.cs:145-255` | Alan açılınca arama |
| Kurum değiştiricide ilk 50 kurum | rapor 08 §8 #9 | Kurum araması (K-17) |
| Yapay zekâ ayarında ilk 100 kurum; faturalamada 1000 kurum | rapor 06 §2; `P/Admin/Billing/Index.cshtml.cs:292` | İmleçli liste + arama |
| İş akışı kuralında alıcı kimliğinin elle yazılması | rapor 06 §5 | `KisiSecici` |
| Serbest metin ödeme yöntemi, görev türü, sprint | rapor 03 §1, rapor 02 §1 | İlk görünümden çıkar |
| Belge yüklerken zorunlu klasör seçimi | rapor 04 §3 | Bağ kayıttan gelir; klasör görünümdür |
| Oluşturmada sabit TRY para birimi | `P/Projects/CreateModal.cshtml:235` | Kurum varsayılanı ön dolu, değiştirilebilir |

### 4.4 Gereksiz sekmeler

| Bugün | Kanıt | Hedef |
|---|---|---|
| Proje ayrıntısında 12 görünüş; düzen kullanıcı ve proje başına | rapor 02 §4.2 | 5 sabit sekme |
| Finans Merkezi 8 sekme | rapor 03 §2 | 4 sekme |
| Pano 4 görünüm sekmesi, 11 kart türü | rapor 08 §2 | Sekmesiz Ana Sayfa, 5 bölüm |
| Hibe dosyasında "Başvuru ve karar" altında 3 alt sekme | `P/Grants/_GrantFileTabs.cshtml:42-50` | Tek akan sayfa |
| Görev panelinde katalogda gizli 8 sekme | `JS/task-detail/v3/featureCatalogV3.js` | Sekmesiz panel |
| Proje düzenleme sayfasında 3 sekme | rapor 02 §3 | Yerinde düzenleme |
| 15 ayrı sekme uygulaması; kullanıcının sırayı ve görünürlüğü değiştirmesi | rapor 08 §1, §7 | Tek `Sekmeler`, sabit sıra |

### 4.5 Gereksiz açılır pencereler ve kesintiler

| Bugün | Kanıt | Hedef |
|---|---|---|
| İlk girişte 6 slaytlık tanıtım turu | `W/Tour/TourSlideCatalog.cs` | Ana Sayfa'da üç kurulum adımı |
| Açılışta yenilik penceresi | rapor 05 §2 | Gelen Kutusu satırı |
| `abp.notify` 166 çağrı; SweetAlert 19; `abp.message.confirm` 31 | rapor 08 §7 | Satır içi "Kaydedildi"; tek onay yolu |
| Kayıtlı görünüm adı için `window.prompt` | `W/wwwroot/js/apya-saved-views.js:82` | Satır içi ad alanı |
| İşlem sonrası tam sayfa yenileme (26 betik, 4 cshtml) | rapor 08 §5 | Bölüm bazlı yenileme |
| Masraf yakalama kapanınca panoya atma | `JS/expense/ExpenseCaptureFlow.jsx:135` | Gelinen yere dönüş + "Bir masraf daha" |

### 4.6 Tekrar eden alanlar ve bilgiler

| Tekrar | Kanıt | Hedefteki tek kaynak |
|---|---|---|
| Unvan ve vergi numarası dört kayıtta | D §10; rapor 05 §1 | K-18; protokol ve fatura dondurarak kopyalar |
| Parola iki kez (protokol, sonra giriş); paket iki kez | rapor 05 §4 | Protokol onayı oturumu açar |
| Hibe tahsilatı üç girişle; dilim iki kayıtta | rapor 03 §4; rapor 01 §4.3 | Tek dilim kaydı (KARAR K-09) |
| Alış faturası ve gideri ayrı ayrı girilir | rapor 03 §4 | Tek hareket; belge türü alanı |
| Onaylanan tutar, destek oranı, süre: çağrı, künye, dosya özeti, sözleşme | rapor 01 §1; `P/Grants/_GrantFileSummary.cshtml:18-33` | Künye (program) ve sözleşme (dosya) |
| Bütçe özeti dört yerde; "harcanan" iki tanımla | rapor 02 H7; rapor 03 §1.3 | Bütçe gerçekleşmesi okuma modeli |
| Gider ve gelir üç ayrı listede | rapor 03 §4 | Hareket defteri |
| İki gönderim yolu (sihirbaz "Gönder", "Kuruma gönderdim") | rapor 01 §5 | Tek gönderim beyanı |
| Firma bilgileri başvuru sihirbazında yeniden | `P/Grants/Wizard.cshtml:63-73` | Kurum profilinden; eksik yerinde tamamlanır |
| Form yanıtının elle yeniden girilmesi | rapor 04 §3 | Yanıttan kayda dönüştürme (bugün yok) |
| Aynı ad, iki anlam: "Belgeler" (proje sekmesi ↔ belge modülü), "Kurum" (müşteri ↔ fon kurumu), "Bugün" | rapor 02 §4.3; rapor 01 §8 | Tek sözlük (D §12) |
| "Bekleyen iş" üç ekranda üç ayrı hesap | rapor 08 §2–3 | İş kuyruğu |

### 4.7 Geliş ve gidiş yolları, sıradaki adım, sonuç

- **Geliş.** Her ekranın 3. maddesi geliş yollarını sayar. Ortak kural: bildirim ve Ana Sayfa kartı kullanıcıyı listeye değil **kayda ve eyleme** götürür. Bugün takvim öğesi listeye götürür (rapor 02 §4.3), defter satırı kaydı açmaz (rapor 03 §4), e-postalarda kayıt bağlantısı yoktur (rapor 10 §3).
- **Gidiş.** Her ekranın 8. maddesi bağlantıları sayar. Ortak kural: görünen her kayıt adı ve her sayı tıklanır. Bugün özet şeridi, istatistik bandı, fatura ayrıntısındaki proje adı ve "3 kayıt" çipi tıklanmaz (rapor 08 §3; `P/Invoices/index.js:175, 203-204`; `P/Finance/_PanelBudgetLines.cshtml:208-211`).
- **Sıradaki adım.** Başlıkta en çok bir birincil düğme ve "sıra kimde". Bugün hibe dosyasında düz metindir; projede duruma göre eylem yoktur (rapor 02 §5).
- **Sonuç.** "Tamamlandı. Sıradaki: …" (§1.8). Bugün işlem sonu çoğunlukla balon ve sayfa yenilemedir.
- **Bilgi yoğunluğu.** Temel bilgi en çok 7–9 öğe; gerisi "Daha fazla" ya da sekme. En yoğun bugünkü yüzeyler: 730 satırlık parametre formu, 16 alanlı görev penceresi, 20 göstergeli istatistik bandı, her satırda 9 eylemli kurum listesi.

---

## 5. Açık tasarım kararları

Aşağıdakiler bu belgede bir varsayımla yazıldı; karar değişirse ilgili ekran tanımı güncellenir. README'deki karar sicilinde karşılığı olanlar ayrıca belirtilmiştir.

| # | Soru | Bu belgedeki varsayım | Etkilenen ekran |
|---|---|---|---|
| 1 | Yan panel adresi ile tam sayfa adresi aynı mı? | Evet: `/gorevler/{id}` listeden panel, doğrudan açılınca tam genişlik. Bugünkü kalıcı görev sayfası ve PDF çıktısı bu adreste yaşar. | K-09, K-12, K-14 |
| 2 | Yeni hareketin adresi ne? | README yalnız `/finans/hareket/{id}` verir; oluşturma için `/finans/hareket/yeni?proje=` önerilir. | K-12 |
| 3 | Kesilen (satış) faturanın ve yazdırma sayfasının yeri | Hareket defterinde "belge türü: fatura" satırı; fatura kalemleri ve yazdırma hareket panelinin "Daha fazla" bölümünde. Kurumlar fatura kesmek için başka yazılım kullanıyorsa kalemler tümüyle kalkabilir; kullanım ölçülmeden karar verilmez (D ilke 10). | K-11, K-12 |
| 4 | Hareketi kim girer? | Herkes taslak yakalar; Finans Sorumlusu kesinleştirir. D'de Proje Sorumlusu için Finans "salt okunur", Üye için "masraf yakalar" yazıyor; ikisi bu ayrımla bağdaşır. Yeni karar gerekir. | K-07, K-11, K-12 |
| 5 | Proje › Finans'ın iç bölümleri | Sekme içinde sekme yasak olduğundan tek sayfada dört çapa bölüm (Özet · Bütçe · Hareketler · Fonlama). Bölüm ağırlaşırsa Bütçe ayrı sekme olabilir (altıncı sekme). | K-07 |
| 6 | Program künyesi nerede görünür? | Kurumda: K-03'ün ikincil bölümü ve K-05 › Özet'teki kart. Danışmanda: O-04 program sayfası. D künyeyi yalnız O-04'te anar. | K-03, K-05, O-04 |
| 7 | Çağrısız proje fikri ve yer imleri | Fikir K-02'den açılan kısa panel; çağrısız dosya "Başvuru" aşamasında çağrı etiketi boş olarak yaşar. Yer imi K-02'de süzgeçtir. D ikisini de yerleştirmiyor. | K-02, K-04 |
| 8 | Hesapsız talepler (`Leads`) nerede durur? | O-03'te "Talepler" süzgeci. Kuruma bağlı olmadıkları için O-02'nin "Talep" durumuna taşınmaları da savunulabilir. | O-02, O-03 |
| 9 | Görev belgesi (görev içi HTML belge) kalksın mı? | Kalkar; açıklama ve ek yeter. Kullanım ölçülmeden kaldırılmaz (D ilke 10). | K-09 |
| 10 | Dış takvim hesapları ve abonelik adresi | K-22'de; Takvim'den bağlantıyla. D yer belirtmiyor. | K-10, K-22 |
| 11 | O-09 ve bildirim şablonlarının yeri | O-09 README'de kendi adresinde, D'de Sistem'in altında: kendi menü öğesi değil, Sistem'den bağlantı varsayıldı. Şablonlar ikiye bölünür: hibe şablonları O-04, genel şablonlar O-07. Tek yerde toplanması daha sade olur. | O-04, O-07, O-08, O-09 |
| 12 | Takvim ve Belgeler ana menüde kalsın mı? | Kalır (D'de "tartışmaya açık"). Ölçüm sonrası Takvim Ana Sayfa'dan, Belgeler aramadan erişilen ikincil sayfa olabilir. | K-10, K-13 |
| 13 | Kurum düzeyi tanımlar (görev şablonları, proje kategorileri, bütçe kalemi şablonu, kurum özel kuru) | Ayrı ayar sayfası açılmadı: şablon ve kategori oluşturma anında "şablon olarak kaydet" ile yönetilir; kur K-11'deki panelde. D'de yeri yok. | K-06, K-08, K-11 |
| 14 | K-24 "herkese açık" ama ilk kurulum oturumlu | İlk kurulum ayrı sayfa değil, K-01'in boş durumu sayıldı. | K-01, K-24 |
| 15 | Kurum danışmansız ne kadar ilerler? | KARAR K-18 varsayıldı: dosya açma, belge, rapor taslağı ve itiraz hazırlığı kurumda; onay danışmanda. Tahsilatı işaretleme kurumda mı danışmanda mı açık. | K-03, K-05 |
| 16 | Danışman hesaplarında iki adımlı doğrulama ve süreli, gerekçeli kurum görüntüleme | Önerildi (bugün yok). Kurum hesaplarında isteğe bağlı. | K-24, O-02 |
| 17 | Görevde inceleme adımı | KARAR K-17 varsayıldı: proje ayarıyla açılır; kapalıyken "Bitir" doğrudan bitirir. Bugünkü "Testte" adı "İncelemede" olur. | K-08, K-09 |
| 18 | Harcamada anlık uygunluk işareti | Künyedeki uygun maliyet kalemlerinden kural tabanlı türetilir; künye eksikse işaret gösterilmez. P2; hukuki sorumluluk metni gerekir (KARAR K-27 kapsamına alınmalı). | K-11, K-12 |
| 19 | Ana Sayfa'da "Genel durum" sayıları hangi rollerde? | Yönetici ve Proje Sorumlusu (D §7). Finans Sorumlusu'na harcama sayısı ayrıca gösterilsin mi açık. | K-01 |
| 20 | Kurumun dışa aktarması | Her listede süzgeçli sonucu dışa aktarma kuruma açık varsayıldı (bugün aktarım yalnız danışmanda). Satır tavanı ve paket bağı kararı gerekir. | Bütün listeler, K-22 |

