# C · Kullanıcı yolculuk haritası

> Sözlük, etiketler, yol kısaltmaları ve ekran kimlikleri: [README.md](README.md). Hedef yolculuklar [NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) belgesine (aşağıda "D belgesi") dayanır.
> Bu belge APYA Platform'un bugünkü ve hedef kullanıcı yolculuklarını yan yana koyar. Tasarım sorusu şudur: "Kullanıcı hangi işlemi yapmak istiyor, şu anda hangi aşamada ve bundan sonra hangi işlemi yapması en muhtemel?"

---

## 0. Nasıl okunur

| Konu | Kural |
|---|---|
| "Bugün" sütunları | Kanıtlıdır. Her satır bir denetim raporuna (rapor NN §x), bir dosya ve satıra ya da iç QA turuna dayanır. |
| "Hedef" sütunları | Tasarımdır (HEDEF). D belgesindeki ekran kimliklerini (K-, G-, O-) kullanır; yeni ekran içermez. |
| Adım ve tıklama sayısı | Yalnız raporda sayılmışsa yazılır. Sayılmamışsa DOĞRULANMADI yazar. |
| Eylem kodları | `nesne.fiil` üslubundadır (`plan.onayla` gibi). D belgesinde geçmeyen kodlar **önerilen** kodlardır; kesin liste E belgesinde (NAVIGATION_AND_ACTION_MAP.md) verilir. |
| "Kurum" sözcüğü | Müşteri kuruluştur (sistemde kiracı). Hibeyi veren taraf için her yerde **fon veren kurum** yazılır. Koddaki `GrantPartyRole.Kurum` fon veren kurumdur (rapor 01 §8). |
| "Danışman" | PARGETTO çalışanıdır (sistemde host kullanıcısı). |
| İç QA | 2026-12-21 tarihli uçtan uca kullanım turu. Yerel kopyada, tek örnek dosyayla (Erasmus+ KA210, 60.000 €) ve kurum tarafında yönetici hesabıyla yapıldı. Belgede "İç QA" diye anılır; etiketi KANIT (iç QA, yerel) sayılır. |
| K- kimlikleri | README'de hem ekran kimliği (K-01…K-24) hem karar kimliği (K-08…K-28) "K-" ile başlar. Bu belgede ekran kimliği ekran adıyla ya da eylemle birlikte geçer ("K-05 Raporlar"); karar kimliği tek başına ya da "KARAR" sözüyle geçer ("K-18: hazırlık kurumda"). |
| Yol kısaltmaları | README'deki gibidir: `A/` Application · `D/` Domain · `C/` Application.Contracts · `DS/` Domain.Shared · `W/` Web · `P/` Web/Pages · `JS/` dynamic-assets/src. |

Verilmiş kararlar bu belgede değişmez sayılır: finans yalnız proje finansıdır; hibe dosyası tek sekmeli kayıttır (Özet · Başvuru ve karar · Belgeler · Proje planı · Raporlar); asistan dış yapay zekâ kullanmaz.

---

## 1. Dürüstlük notu

Depoda gerçek kullanıcı davranışı verisi **yoktur**. Tıklama, ekranda geçen süre, terk noktası ve huni verisi hiçbir tabloda tutulmuyor.

| Ne var | Ne işe yarar | Sınırı | Kanıt |
|---|---|---|---|
| Yavaş istek ve yavaş SQL günlüğü | Hız sorununu bulur | Davranış ölçmez | rapor 09 §8 |
| Denetim kaydı | Yazma isteklerini, hataları ve yavaş GET'leri tutar | Hızlı ve başarılı GET kaydedilmez; sayfa görüntüleme sayılamaz | rapor 09 §8 (`SlowGetRequestAuditSelector.cs`) |
| Makro kullanım sayacı (`MacroUsageDaily`) | Hızlı işlem kartlarının günlük kullanımını sayar | Yalnız `/Makro` kartları; yolculuk değil | rapor 10 (işçi tablosu) |
| İstemci hata kaydı (`ClientError`) | Tarayıcı hatalarını toplar | Başarılı akışı göstermez | rapor 09 §8 |

Bu yüzden bugünkü yolculuklar üç kaynaktan çıkarıldı: kod okuması (denetim raporları 01–11), iç QA turu (2026-12-21) ve D belgesi. İç QA'nın sınırları açıktır: tek dosya, tek kurum, yönetici hesabı, yerel ortam. E-posta, itiraz, ret yolu, süre uzatımı ve çok kullanıcılı ekip **denenmedi**. Tekrarlayan kayıtların çoğu sayfanın kendi servisleriyle girildi; bu nedenle tıklama sayısı çıkarılamaz.

Eklenmesi gereken ölçümler (ayrıntı §10):

| Ölçüm | Neden gerekli | Öncelik |
|---|---|---|
| Sayfa ve sekme görüntüleme (rota şablonuyla) | Hangi ekranın kullanıldığını bilmeden kaldırma kararı verilemez (D §1 ilke 10) | P1 |
| Eylem kodu olayı (`eylem.gosterildi`, `eylem.tamamlandi`) | Adım sayısı, tamamlama süresi ve terk noktası buradan türer | P1 |
| "Sıra kimde" bekleme süresi | El değiştirmelerin gerçek maliyetini gösterir (§7) | P1 |
| Arama sorgusu ve sonuçsuz arama | Gezinmenin nerede yetmediğini gösterir | P2 |
| Tarayıcıda LCP, INP, TTFB | Sürtünmenin hızdan mı akıştan mı geldiğini ayırır | P2 |

Ölçüm kişisel veri toplamadan yapılmalıdır: olay, kullanıcı kimliği yerine rol ve kurum büyüklüğü dilimiyle saklanır (HEDEF; KARAR gerektirir).

---

## 2. Kişiler

"Tipik gün" sütunu rolün yetkilerinden ve ekranlarından çıkarılmıştır; gözlem değildir (TAHMİN).

| Kişi | Hedefi | Tipik günü (TAHMİN) | Bugünkü en büyük sürtünme (kanıt) | Hedefteki rol karşılığı (D §6.2) |
|---|---|---|---|---|
| Kurum yöneticisi | Kuruma kaynak bulmak; riski ve onayları tek yerden görmek | Onay verir, ekibi kurar, dosya açmaya karar verir | "Bugün ne yapmalıyım?" için üç ekrana bakar: `/Makro`, `/Dashboard`, `/Grants/Today` (rapor 08 §2). Menüde 26 bağlantı var; projeyi bitirmeye 6'sı yetti (İç QA). | **Yönetici** (kurum rolü; var) |
| Proje yöneticisi | Projeyi süresinde ve bütçesinde bitirmek | Plan yapar, görev atar, rapor hazırlar | Harcamayı kendisi giremez; gider, gelir ve faturayı yalnız görür (`A/Tenants/TenantRoleTemplates.cs:71-77`; rapor 03 §5). Proje belgeleri beş ayrı sayfadadır (rapor 02 §4.3). | **Proje Sorumlusu** (kurum rolü; var) |
| Proje koordinatörü | Atandığı projelerin işlerini yürütmek | Görevleri izler, takvimi takip eder | Proje bazlı yetki yoktur; proje üyeliği izin vermez (D §6.1; rapor 02). Koordinatör ya her projeyi görür ya hiçbirini. | Projede **Koordinatör** üyeliği (proje düzeyi; bugün yok; K-16) |
| Proje personeli | Kendisine verilen işi bitirmek, belgesini yüklemek | Görevini günceller, masraf fişini çeker | Yazabilen hafif bir rol yoktur; "Gözlemci" salt okunurdur (D §6.2). Görev "İncelemede"ye alınınca kimin onaylayacağı belirsizdir (rapor 02 §5). | **Üye** (yeni rol; D-07) |
| Finans sorumlusu | Harcamayı belgeli ve bütçeye uygun tutmak; tahsilatı izlemek | Gider kaydeder, belge eşler, dilimi izler | Muhasebe rolünde hibe izni yoktur; tahsilat dilimlerini hibe dosyasında göremez (rapor 01 §2). Aynı tahsilat üç kez girilir (rapor 03 §1.5). `ManageMeta` izni olmadığı için gider ile belgeyi eşleyemez (rapor 04 §5). | **Finans Sorumlusu** (bugünkü Muhasebe; görünen ad değişir) |
| Sistem yöneticisi | Hesapları, paketi ve ayarları yönetmek | Kullanıcı ekler, paketi izler | Davet akışı yoktur; yönetici parolayı kendisi belirler ve başka kanaldan iletir (rapor 05 §4; `W/wwwroot/js/apya-shell-actions.js:148-166`). | İki ayrı kişi: kurumun **Yönetici**si (Ayarlar) ve PARGETTO **işletmeni** (işletim kabuğu) |
| Danışman | Çok sayıda kurumun dosyasını geciktirmeden ilerletmek | İnceler, onaylar, yönlendirir | "Bugün" 34 iş gösterdi; yeni firma talebi listenin 23. sırası civarındaydı (İç QA). Kurum dosyası için ayrı sayfa kullanır (`/Grants/DetailHost`, `/Grants/Wizard`; D §4). Bürünme oturumu iki denemede yaklaşık 30 dakikada uyarısız kapandı (İç QA). | **Danışman** (PARGETTO çalışanı; kuruma atanır; Masa O-01) |
| Konuk | Hesap açmadan tek bir işi bitirmek | Bağlantıyı açar, belgeyi indirir ya da formu doldurur | Formdaki "Dosya Yükleme" alanı dosyayı yüklemez, yalnız adını yazar; "İmza" düz metindir (`JS/public-form.jsx:125-127`). Tek belge bağlantısı oluşturulur ama açılmaz (`A/Documents/ExternalShareAppService.cs:243`). | **Konuk** (hesapsız; G-01, G-02, G-03) |

---

## 3. Ana yolculuk: hibeden kapanışa

Bugünkü akış rapor 01 §4.1'de 9 adım, iç QA'da iki rol için 22 adım olarak sayıldı (11 akıcı, 6 takıldı, 5 kırık). 22 adımın 17'si kurumun ya da iki tarafın adımıdır; iç QA'nın hedefi kurumun 9 adım görmesidir. Aşağıdaki 16 satır bu belgenin iskeletidir; adım başına tıklama sayısı ölçülmediği için DOĞRULANMADI'dır.

| # | Adım | Kim yapar (bugün) | Bugün nasıl (kanıt) | Sürtünme ya da kırık (kanıt, etiket) | Hedefte kim yapar | Hedefte nasıl (ekran + birincil eylem) | Yeniden girilen bilgi |
|---|---|---|---|---|---|---|---|
| 1 | Keşif | Kurum (hibe izni olan) | Hibe › Çağrılar ve Fırsatlar (`P/Grants/Catalog`, `Index`). Profil dolunca öneri 73'ten 39'a indi (İç QA). | Temel pakette Hibe kapalıdır (rapor 05 §1.4). "%100 uyum" tek ölçüte dayanıyor (İç QA). Kurumsal Veriler menüde yok; yalnız "Tamamla" uyarısından açılıyor (İç QA). KANIT | Yönetici, Proje Sorumlusu | K-02 Hibe Keşfet. Birincil: `cagri.ac`. Keşif her pakette açık (KARAR K-19). | Kurum profili: K-18'den okunur, yeniden sorulmaz. |
| 2 | Çağrı ayrıntısı ve uygunluk | Kurum | Çağrı sayfası (`P/Grants/Detail`). | Tarayıcı görülmüş adresi yeniden okumadığı için süre uzatımı kaçabilir (iç çalışma notu 2026-12-21; yerel ölçüm, canlı ölçülmedi). ŞÜPHE. Dernek incelemesinde "Ciro" ve "Ar-Ge personeli" soruluyor (İç QA). | Yönetici, Proje Sorumlusu | K-03 Hibe Çağrısı. Uygunluk gerekçesi ve eksik listesi görünür. Birincil: `ilgi.bildir`. | Yok. |
| 3 | İlgi bildirme ve dosya açma | Kurum bildirir; dosyayı **danışman** açar | "İlgileniyorum › Proje fikriniz" (`P/Grants/Detail`, `Idea`). Başvuru kaydı yalnız danışmanın işlemiyle doğar (`A/Grants/GrantInterestHostAppService.cs:177`). | Formda proje adı yok; dosya sonuna kadar program adıyla anılıyor (İç QA). Çağrı kapanırsa ilgi kendiliğinden "Kaçırıldı" olur (`D/Grants/GrantCallClosingManager.cs:84-110`). KANIT | Yönetici, Proje Sorumlusu | K-03 → K-05 Özet. Dosya ilgi bildirildiği anda doğar (README §4). Birincil: `ilgi.bildir` (fikre ad verilir). Dosya açma pakete bağlıdır (KARAR K-19). | Proje adı ve özeti bir kez yazılır; proje buradan okur. |
| 4 | Ön görüşme | Kurum önerir, danışman onaylar | Kurum üç saat önerdi, danışman birini onayladı (`GrantMeetingProposal`; rapor 01 §4.1; İç QA). | Saat takvime düşmüyor; çevrim içi görüşme bağlantısı yok (İç QA). KANIT | Kurum ve danışman | K-05 Özet. Birincil: `gorusme.oner` (kurum), `gorusme.onayla` (danışman). Onaylanan saat K-10'da görünür. | Yok. |
| 5 | Başvuruyu hazırlama (form, bütçe, belgeler) | İki taraf; belge onayı danışmanda | Başvuru Sihirbazı ve Belgeler (`P/Grants/Wizard`, `Documents`). Devir iki yönde elle yapılır (`PendingParty`; rapor 01 §4.2). | Sihirbaza dosyadan bağlantı yok. Bütçe kalıbı Ar-Ge kalemleri ve ₺ ile geldi. Profil doluyken firma adımı %11 başladı (İç QA). `PendingParty` olgulara bağlı değildir, bayat kalabilir (rapor 01 §4.2). KANIT | Kurum hazırlar; danışman inceler | K-05 Başvuru ve karar + Belgeler. Birincil: sıradaki eksik (`belge.yukle`, `basvuru.tamamla`). İnceleme: `belge.onayla`, `belge.revizyonIste` (danışman). | Kurum kimliği K-18'den; bütçe para birimi çağrıdan gelir. |
| 6 | Gönderme | Kurum | Başvuru paketi tek ZIP olarak iner (akıcı; İç QA). Sonra "Kuruma gönderdim" beyanı verilir. | İki gönderim yolu var: sihirbazdaki "Gönder" ve "Kuruma gönderdim" (rapor 01 §5). Beyan tarihinde mantık denetimi yok (İç QA). KANIT | Kurum | K-05 Başvuru ve karar. Birincil: `basvuru.gonderildiIsaretle` (tek yol; tarih denetimli; gönderim kanıtı eklenir). | Yok. |
| 7 | Değerlendirmeyi bekleme | Fon veren kurum | Dosya "Değerlendirme" aşamasında bekler. | "Bugün" gönderilen başvuruya "kurumu bekliyor" derken dosya başlığı "Kararı kaydedin → Firma" ister (rapor 01 §4.4). KANIT | Sıra fon veren kurumda | K-05. Birincil eylem yoktur; "Fon veren kurumda bekliyor · N gündür" bilgisi görünür. İkincil: `karar.kaydet`. | Yok. |
| 8 | Karar (kabul, ret, itiraz) | Kurum kaydeder; danışman onaylar | Karar penceresi (`P/Grants/Appeal`, `DetailHost`). | Etiket "Onaylanan tutar (₺)"; 60.000 € lira göründü. Karar yazısı bu pencereden eklenemiyor (İç QA; **kırık**). Aşama onayı beklemediği için danışman onayı fiilen etkisiz (rapor 01 §5). KANIT | Kurum kaydeder | K-05 Başvuru ve karar. Birincil: `karar.kaydet` (tutar + para birimi + karar yazısı). Ret ise birincil `itiraz.hazirla` olur (§4). | Onaylanan tutar bir kez girilir; sözleşme ve proje bundan okur. |
| 9 | Sözleşme | Kurum (danışman haberdar) | Dosya › Proje planı. Sözleşme yüklenir; sistem bütçe kalemi ve görev önerir (`A/Grants/GrantContractAppService.cs:187,209`). | "Bugün" kabulden sonra susuyor; sözleşme için hatırlatma yok (`A/Grants/GrantTodayAppService.cs:413-440`). KANIT | Kurum | K-05 Proje planı. Birincil: `sozlesme.yukle`. Öneriler satır satır onaylanır. | Sözleşmedeki tutar ve tarihler belgeden önerilir. |
| 10 | Proje planının onayı ve projenin doğması | Kurum ya da danışman | "Onayla ve projeyi kur" tek onayla proje, 5 bütçe kalemi, 5 iş adımı ve 10 görev üretti; iç QA'ya göre akışın en güçlü anıdır. | Rapor tarihi, ödeme dilimi ve hedef sorulmuyor; dilim, rapor takvimi ve ekip oluşmuyor (`D/Grants/GrantContractProjectWriter.cs:44-99`). Bildirim yine de "tahsilat planı ve kilometre taşları aktarıldı" diyor (İç QA). KANIT | Kurum hazırlar; onay kapısı K-18'e göre | K-05 Proje planı. Birincil: `plan.onayla` ("Planı onayla ve projeyi aç"). Sonra K-07 açılır. | Bütçe, hedef, rapor tarihi ve dilim plandan projeye taşınır; yeniden girilmez. |
| 11 | Ekip ve görevler | Yönetici, Proje Sorumlusu | Görevler ve proje sayfası. Görev oluşturma penceresi 16 alanlıdır (rapor 02 §3). | Kullanıcı daveti yok (rapor 05 §4). Sözleşmeden doğan projede ekip üyesi oluşmaz (rapor 01 §1.8). KANIT | Proje Sorumlusu | K-07 İşler ve K-09 Görev. Birincil: `gorev.ata`. Ekip: K-19 `uye.davetEt`. | Ekip bir kez kurulur. |
| 12 | Bütçe | Proje yetkilisi | `/Finance?projectId=…` (proje kabuğundan çıkılır; rapor 02 §4.3). | Kalem tutarını düzenlemek revizyon kaydı olmadan onaylı tutarı değiştirir (rapor 03 §1.6). Farklı para birimindeki tutarlar çevrilmeden toplanır (`A/ProjectBudgets/ProjectBudgetAppService.cs:127, 442`). KANIT | Proje Sorumlusu görür; Finans Sorumlusu yönetir | K-07 Finans. Onaylı bütçe yalnız revizyonla değişir: `revizyon.onayaGonder`. | Bütçe kalemleri plandan gelir. |
| 13 | Harcama ve belge | Muhasebe (ya da Yönetici) | `/Finance` → proje seç → Gelir-Gider → "Gider ekle" → sayfa yenilenir (rapor 03 §4). Mobilde `/Expenses/Capture`. | İlk gider lira açıldı ve bütçeyi %192 gösterdi (İç QA; **kırık**). Faturası ekli gidere rağmen "Belgelenen tutar 0,00 EUR" (İç QA). Proje Sorumlusu gider giremez (rapor 03 §5). Toplu yüklemede dosyalar düştü (`JS/documents-upload/UploadRoot.jsx:21`; İç QA; **kırık**). KANIT | Üye yakalar; Finans Sorumlusu kesinleştirir | K-12 Para hareketi ve masraf yakalama. Birincil: `masraf.yakala` (Üye), `hareket.kaydet` (Finans Sorumlusu). Eksikler K-11 Belge bekleyenler'de. | Proje, kalem ve para birimi bağlamdan gelir. |
| 14 | Dilim talebi ve tahsilat | Danışman "Ödendi" der; kurum tahsilatı ve geliri ayrıca girer | Aynı para üç kayıt olur: hibe dilimi, proje tahsilatı, gelir kaydı (rapor 03 §1.5, §4). | Eşitleme yok. Dosya "0 ₺ tahsil edildi" demeye devam etti (İç QA; **kırık**). Sözleşmeden açılan projeye dilim yazılmaz (`A/Grants/GrantImplementationAppService.cs:464-467`). KANIT · K-09 | Finans Sorumlusu | K-07 Finans ve K-11 Tahsilatlar. Birincil: `dilim.talepEt`, sonra `tahsilat.kaydet`. Tek dilim, tek tahsilat hareketi; gelir bundan türer (D §10). | Tahsilat bir kez girilir. |
| 15 | Ara ve nihai rapor | Yalnız danışman | `P/Grants/Implementation`. Rapor kaydını danışman elle ekler (`A/Grants/GrantImplementationAppService.cs:117`); yalnız ad sorulur (İç QA). | Kurumun düğmesi yok; oysa sıradaki iş "Raporu gönder → Firma" diyor (rapor 01 §4.3; İç QA; **kırık**). Rapor kuralı takvime dönüşmüyor (rapor 01 §1.8). Derleyicide 46 şablon; KA210'da varsayılan KOSGEB (İç QA). KANIT · K-18 | Kurum hazırlar ve gönderir; danışman inceler | K-05 Raporlar. Birincil: `rapor.hazirla`, sonra `rapor.gonder`. Rapor takvimi plan onayında doğar. | Dönem harcaması, belgeler ve göstergeler projeden gelir. |
| 16 | Kapanış | Proje yetkilisi (Projeler ekranında) | Proje "Kapandı" yapılır; dosya hesapla "Kapandı" olur (rapor 01 §4.1). | Dosyada kapatma düğmesi yok; sıradaki iş "Dosyayı kapatın" der (rapor 01 §5). Kapanan proje "Bugün"de yürüyor görünür (`A/Grants/GrantTodayAppService.cs:232`; İç QA; **kırık**). Bitiş tarihi boşsa şerit süresiz "Uygulama"da kalır (`A/Grants/GrantFilePhaseResolver.cs:46-55`). KANIT | Yönetici ya da Proje Sorumlusu | K-05 Özet. Birincil: `dosya.kapat` (proje ile birlikte). Kapalı kayıt yazmaya kilitlenir (D §8.7). | Yok. |

Özet: bugün 16 adımın 4'ü yalnız danışmanın elindedir (3, 5'in onayı, 14'ün işareti, 15). Hedefte hazırlık kurumdadır; danışman onay ve kalite kapısında durur (KARAR K-18).

---

## 4. Akış doğrusal değildir: yan yollar

D §1 ilke 5: akış yol gösterir, zorlamaz. Aşama şeridi nerede olunduğunu söyler; kullanıcı sekmelerde serbest gezer. Aşağıdaki sekiz yol ana tablonun dışında kalır.

| Yan yol | Bugün (kanıt) | Sürtünme | Hedef (ekran + eylem) |
|---|---|---|---|
| Hibesiz proje | Proje formundan açılır: ekip yok, hibe bağı yok, para birimi hep TRY (`P/Projects/CreateModal.cshtml:235`; rapor 02 §4.1). Beş ayrı oluşturma yolu vardır. | Aynı proje, kapısına göre çok farklı zenginlikte doğar (rapor 02 §4.1). KANIT | K-06 → `+ Yeni` → "Nereden başlıyoruz?" (hibe sözleşmesi · onaylanan başvuru · şablon · boş). Birincil: `proje.olustur`. Hibe dosyası ile proje ayrı kayıtlardır (D §9). |
| Reddedilen başvurunun itirazı | İtiraz maddelerini danışman yazar; iki taraf gönderebilir; sonucu danışman işler (`A/Grants/GrantAppealAppService.cs:309-431`). Gönderim en az bir "İtiraz" duruşlu madde ister (`:347-353`). | Danışmansız kurum çıkmazdadır (`P/Grants/Appeal.js:188, 275-276`). İç QA bu yolu denemedi. KANIT · K-18 | K-05 Başvuru ve karar. Kurum: `itiraz.hazirla`, `itiraz.gonder`, `itiraz.sonucKaydet`. Danışman inceler. |
| Geri çekme | Kurum ilgiyi geri çekebilir (`D/Grants/GrantInterest.cs:203-272`). Başvuru açıldıktan sonra geri çekme adımı DOĞRULANMADI. | Geri çekilen dosyanın listede nasıl göründüğü DOĞRULANMADI. | K-05 Özet. İkincil ve onay isteyen eylem: `dosya.geriCek` (gerekçeli). Uç durum D §8.7'de tanımlı değildir (§12). |
| Son günü kaçırma | Çağrı kapanınca ilgi otomatik "Kaçırıldı" olur (`D/Grants/GrantCallClosingManager.cs:84-110`). Hatırlatma işçisi tam gün eşleşmesiyle çalışır; o gün koşmazsa eşik kaçar (rapor 10 §3.1). | Hatırlatma hiç gitmeyebilir. ŞÜPHE | K-01 "Yaklaşan tarihler" ve "Risk altında". Kaçan dosya K-04'te "Kaçırıldı" olarak kalır; `cagri.benzeriniGoster` ikincil eylemdir. |
| Revizyon istenen belge ve rapor | Belge: Bekleniyor → İncelemede → Onaylandı ya da Revizyon (yalnız danışman; `A/Grants/GrantApplicationDocumentAppService.cs:126-172`). Rapor: danışman her durumdan her duruma geçirir (`A/Grants/GrantImplementationAppService.cs:128-141`). | "Bugün" düzeltme isteğini öne çıkarmıyor (İç QA). Rapor kaydında dosya alanı yok (rapor 01 §4.4). KANIT | K-05 Belgeler ya da Raporlar; ayrıca K-13 İstenenler. Kurumda birincil: `belge.yenidenYukle` ya da `rapor.duzelt`. K-01 "Bende" sekmesinde görünür. |
| Bütçe revizyonu | Kesinti → "Bütçeye işle" → revizyon penceresi; raporlara göre en iyi kurgulanmış akış (rapor 03 §4). | Kalem doğrudan düzenlenirse revizyon kaydı oluşmaz (rapor 03 §1.6). KANIT | K-07 Finans. `revizyon.olustur` → `revizyon.onayaGonder` → `revizyon.onayla`. Durumlar: Taslak · Onay bekliyor · Onaylandı · Reddedildi (D §8.7). Onaylayan rol tanımlı değildir (§12). |
| Süre uzatımı | Sözleşme tarihi ile proje tarihi ayrı tutulur; uzatmada ayrışır. Aşama hesabı projeyi, Raporlar sekmesi sözleşmeyi okur (rapor 01 §1.8). | İki ekran farklı bitiş gösterebilir. İç QA bu yolu denemedi. KANIT | K-05 Proje planı. `sure.uzat` (yeni bitiş + dayanak belge). Sözleşme onayından sonra tek kaynak projedir (D §10). Rapor ve dilim takviminin kayması tanımlı değildir (§12). |
| Kapatılan projenin yeniden açılması | "Kapandı"dan çıkış gerekçe ister (`D/Projects/Project.cs:306-317`). | Kapalı projede düğmeler etkin projeyle aynıdır; sunucu reddeder (`P/Projects/ProjectDetails.cshtml:156-158`). Kapalı proje kilidi kısmidir (rapor 02 §2.3). KANIT | K-07 Özet. Kapalı projede tek birincil: `proje.yenidenAc` (gerekçeli; Yönetici). Diğer eylemler gönderilmez (D §8). |

---

## 5. Role göre "bir gün"

Bugünkü ekran sayıları raporlarda sayılanlarla sınırlıdır. Bir günde kaç ekran dolaşıldığı ölçülmemiştir: DOĞRULANMADI.

### 5.1 Yönetici

| Konu | Bugün (kanıt) | Hedef |
|---|---|---|
| Sabah ilk bakılan yer | Giriş sonrası `/Makro` açılır (`W/Pages/Index.cshtml.cs`). Durum için `/Dashboard`, hibe işi için `/Grants/Today` ayrıca açılır (rapor 08 §2). | K-01 Ana Sayfa: "Sıradaki işin" (en çok 3 kart). |
| Onay vermek | "Bende bekleyen kararlar" bütün taslak faturalardır; kişiye özel değildir (`A/Dashboard/DashboardAppService.cs:298-324`). | K-01 Bekleyenler › "Bende": yalnız gerçek kararlar. |
| Dosya açmaya karar vermek | Fırsatlar → çağrı → "İlgileniyorum". | K-02 → K-03 `ilgi.bildir`. |
| Ekibi kurmak | Üst çubuk "Kullanıcı Ekle"; parolayı yönetici belirler (rapor 05 §4). | K-19 `uye.davetEt`; parola görülmez (D-07). |
| Paketi izlemek | Paketim'de "Süremi uzat" yoktur; "Ödedim" vardır (`W/Pages/Subscription/Index.cshtml:391-424`). | K-20 `paket.yenile`. |
| Dolaşılan ekran | En az 3 başlangıç ekranı (rapor 08 §2). Menüde 26 bağlantı (İç QA). Günlük toplam DOĞRULANMADI. | 1 başlangıç ekranı; menüde 8 öğe (D §2.2). |

### 5.2 Proje Sorumlusu

| Konu | Bugün (kanıt) | Hedef |
|---|---|---|
| Sabah ilk bakılan yer | `/Makro`; proje için proje sayfası. | K-01: kendi projelerinin sıradaki adımı, geciken işler, yaklaşan rapor. |
| Görev atamak | Görev penceresi 16 alanlıdır (rapor 02 §3). Görev ayrıntısının üç ayrı uygulaması vardır (rapor 02 §4.4). | K-07 İşler → K-09 `gorev.ata`. |
| Bütçeye bakmak | Proje kabuğundan çıkıp `/Finance?projectId=…` açılır (rapor 02 §4.3). | K-07 Finans sekmesi (salt okunur; D §6.3). |
| Proje belgeleri | Beş ayrı sayfa: Timeline, Matching, ReportBuilder, Deliveries, Scope. "Belgeler" sekmesi ise görev belgeleridir (rapor 02 §4.3). | K-07 Belgeler: tek sekme. |
| Rapor hazırlamak | Hibe raporunda kurumun düğmesi yoktur (rapor 01 §4.3). | K-05 Raporlar `rapor.hazirla`. |
| Dolaşılan ekran | Proje 12 sekme ve görünüşe sahiptir (rapor 02 §4.2). Günlük toplam DOĞRULANMADI. | Proje 5 sekme (D-05). |

### 5.3 Üye

| Konu | Bugün (kanıt) | Hedef |
|---|---|---|
| Sabah ilk bakılan yer | `/Makro` (herkes için aynı açılış; rapor 05). | K-01 "Benim işlerim" ya da K-08 Benim işlerim. |
| Görevi bitirmek | Görev değiştirme: uç izni ve (oluşturan ya da sorumlu ya da ekip yöneticisi) ve açık proje (`A/Tasks/TaskAppService.cs:397-408`). Yazabilen hafif rol yoktur (D §6.2). | K-09 `gorev.bitir`; inceleme açıksa `gorev.incelemeyeGonder` (KARAR K-17). |
| İstenen belgeyi yüklemek | Dokümanlar'da önce klasör seçilir; seçilmeden "Yükle" kapalıdır (rapor 04 §4.1). | K-13 İstenenler `belge.yukle`. |
| Masraf yakalamak | `/Expenses/Capture`; form boş açılır, okuma yoktur (`JS/expense/ExpenseCaptureFlow.jsx:16-19`). Kapatınca `/Dashboard`'a döner (`:135`). | Mobil `+` → K-12 `masraf.yakala`; kapanınca geldiği yere döner. |
| Dolaşılan ekran | DOĞRULANMADI. | Ana Sayfa, Görevler, Takvim, üye olduğu projeler (D §6.3). |

### 5.4 Finans Sorumlusu

| Konu | Bugün (kanıt) | Hedef |
|---|---|---|
| Sabah ilk bakılan yer | `/Makro`; sonra `/Finance` (menüde Finans'ın tek öğesi; `W/Menus/PlatformNavigationResolver.cs:769`). | K-01: belgesi eksik giderler, beklenen tahsilatlar, bütçe aşımı riski. |
| Gider kaydetmek | `/Finance` → proje seç → Gelir-Gider → "Gider ekle". Proje seçili değilse düğme çıplak `/Expenses`'e götürür (`P/Finance/_PanelLedger.cshtml:172-177`). | K-11 Hareketler ya da K-07 Finans → K-12 `hareket.kaydet`. |
| Gideri düzeltmek | Defter satırı kaydı açmaz; `/Expenses` listesine götürür (rapor 03 §4). Listede proje ve kalem kolonu yoktur (rapor 03 §0). | K-12 panelinde `hareket.duzelt`. |
| Alış faturası işlemek | Fatura girilir, sonra "Gider kaydı oluştur" ile gider ayrıca açılır; saklanan bağ yoktur (rapor 03 §4). | Tek hareket; fatura gideri doğurur (D §9). |
| Tahsilat işlemek | Üç giriş: hibe "Ödendi", proje tahsilatı, gelir kaydı (rapor 03 §1.5). | K-11 Tahsilatlar `tahsilat.kaydet`: tek kayıt. |
| Belge eşlemek | `ManageMeta` izni olmadığı için eşleyemez (rapor 04 §5). | K-11 Belge bekleyenler `belge.esle`. |
| Dolaşılan ekran | `/Invoices`, `/Expenses`, `/Incomes`, `/ExchangeRates` menüde yoktur (rapor 03 §3). Günlük toplam DOĞRULANMADI. | Finans tek ekran, 4 sekme (K-11). |

### 5.5 Danışman

| Konu | Bugün (kanıt) | Hedef |
|---|---|---|
| Sabah ilk bakılan yer | Hibe › Bugün: Bende · Firmada · Kurumda (rapor 08 §2). 34 iş; çoğu yayın bekleyen taslak çağrı (İç QA). | O-01 Masa: kurumlar arası "bende bekleyen". Katalog işleri O-04 ve O-05'te ayrıdır. |
| Yeni talebi karşılamak | Talepler rozeti 4, listede 1 kayıt; yeni firma talebi 23. sıra civarında (İç QA). | O-01'de ayrı satır; O-02 kurum kartı. Birincil: `talep.incele`. |
| Dosya incelemek | Ayrı sayfalar: `/Grants/DetailHost`, `/Grants/Wizard`. 11 adımlık şerit 4. adımda kaldı; üstteki 6 aşamalı şerit 6'yı gösterdi (İç QA). | Kurumun gördüğü K-05'in aynısı + "Danışman olarak görüntülüyorsunuz" şeridi (D §4). |
| Belge ve rapor onaylamak | Belge onayı sayfada; rapor durumunu elle değiştirir. "Kimin raporu gecikti" ekranı yoktur (İç QA). | O-03 Dosyalar: tek liste, süzgeçli. Birincil: `belge.onayla`, `rapor.onayla`. |
| Kurum değiştirmek | Kiracı rozeti ilk 50 kurumu gösterir (`TenantBadgeViewComponent.cs`). Bürünmede gerekçe sorulmaz (rapor 05 §4). | Kurum arama ile bulunur; okuma gerekçeli ve kayıtlıdır (README §4). |
| Dolaşılan ekran | DOĞRULANMADI. | İşletim kabuğu, 7 öğe (D §2.2). |

---

## 6. İkincil yolculuklar

### 6.1 İlk on dakika

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Kayıt talebi | Giriş › Kayıt talebi; menüsüz sihirbaz (rapor 05 §4). | Plan iki kez geçer: adayın seçtiği ve danışmanın onayladığı ayrı alandır. KANIT | K-24. Birincil: `talep.gonder`. Plan tek alandır. |
| Onay ve davet | İşletmen "Onayla ve davet et" der. E-posta gitmezse bağlantı ekranda görünür; elle iletilir (rapor 10 §2). Davet 30 gün geçerlidir. | E-posta hatası yutulur; teslim günlüğü yoktur. KANIT | O-02 `talep.onayla`. Teslim durumu görünür. |
| Protokol | Aday protokolü onaylar ve parola belirler (`A/Agreements/ProtocolApprovalAppService.cs:99,143-173`). | Olası çıkmaz. ŞÜPHE | K-24 `protokol.onayla`. |
| İlk giriş | `ProtokolTamam` → Giriş sayfası → az önce belirlenen parola yeniden yazılır. | Çift giriş. KANIT | Protokol onayı oturumu açar (rapor 05 §9). |
| İlk ekran | `/Makro` → 6 durağan slaytlık tur → boş hızlı işlemler (`W/Tour/TourSlideCatalog.cs`). | Kuruluma götüren görev listesi yoktur. KANIT | K-01'de üç adım: kurum bilgisini tamamla · ekibini davet et · sana uygun hibeyi gör. |
| Kurum profili ve ilk eşleşme | Profil Ayarlar'dadır; Kurumsal Veriler menüde yoktur (İç QA). Profil dolunca uyum %85'ten %100'e çıktı (İç QA). | Kimlik alanları dört kayıtta tekrar eder (D §9). KANIT | K-18 `profil.tamamla` → K-02. Kayıt talebindeki bilgiler hazır gelir. |

### 6.2 Ekip daveti

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Kullanıcı eklemek | Üst çubuk "Kullanıcı Ekle" → hazır pencere (`W/wwwroot/js/apya-shell-actions.js:148-166`). | Davet yoktur; yönetici parolayı belirler ve başka kanaldan iletir. KANIT | K-19 `uye.davetEt` (e-posta + rol). |
| Rol seçmek | Roller listelenir. | Rol açıklaması yoktur; yazabilen hafif rol yoktur. KANIT | Rol başına bir cümlelik açıklama; Üye rolü (D-07). |
| İlk giriş | Yöneticinin verdiği parola ile. | Yönetici parolayı bilir. KANIT | Davet bağlantısı → parola belirleme → K-01. Yönetici parolayı görmez. |
| Kota | Paket kullanıcı kotası uygulanır (rapor 05 §1.4). | Kilitli özellik `/Subscription`'a götürür; yönetici dışındaki roller erişim reddi alır (rapor 05 §5). KANIT | Kota dolunca K-19'da neden yazar; `paket.yukselt` K-20'ye götürür. |

### 6.3 Mobilde masraf: yakalama → belge → bütçe kalemi

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Ekrana ulaşmak | `/Expenses` içindeki bağlantı (`P/Expenses/Index.cshtml:41`) ve makro kartı (`C/Macros/MacroCatalog.cs:32`). `+ Yeni` listesinde de bulunduğu rapor 08 §1'de yazıyor. | `/Expenses` menüde yoktur (rapor 03 §3). Ulaşım adım sayısı DOĞRULANMADI. | Mobil alt çubuk `+` → K-12 `masraf.yakala`. |
| Fotoğraf | Kamera → form. | Okuma yoktur; form boş açılır (`JS/expense/ExpenseCaptureFlow.jsx:16-19`). KANIT | Fotoğraf belge olarak saklanır. Alan önerme P2'dir (D §11). |
| Form | Proje, kalem, tutar elle. | İç QA'da ilk gider lira açıldı. KANIT | Proje, kalem ve para birimi bağlamdan gelir. |
| Çevrimdışı | Kuyruk cihazda `localStorage`'dadır. Fotoğraf kuyruğa girmez; kayıt belgesiz oluşur (`JS/expense/hooks/offlineQueue.js:5-10`). | Belge sonradan eşleştirme ekranından bağlanır. KANIT | Çevrimdışı kayıt "belge bekliyor" olarak K-11 Belge bekleyenler'e düşer. Fotoğrafın çevrimdışı saklanması KARAR gerektirir. |
| Kapanış | Kapatınca `/Dashboard` açılır (`JS/expense/ExpenseCaptureFlow.jsx:135`). | Geldiği yere dönmez. KANIT | Geldiği ekrana döner; `sonraki`: "Bir masraf daha". |
| Kesinleşme | Gider doğrudan kayıt olur. | Üye için ayrı durum yoktur. | Üye yakalar, Finans Sorumlusu `hareket.kaydet` ile kesinleştirir (durum makinesi D §8.7'de yok; §12). |

### 6.4 Görev: oluştur → ata → bitir → incele

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Oluşturmak | `+ Yeni` → görev penceresi, 16 alan (rapor 02 §3). | Uzun form. Taslaktan doğan görev sorumlusuz ve bitişsizdir (`A/Tasks/DraftApprovedEventHandler.cs:45-58`). KANIT | K-09: başlık yeter; proje bağlamdan gelir. `gorev.olustur`. |
| Atamak | Sorumlu alanı. `TaskAssigned` bildirimi gider (rapor 10). | "Bana ata" DOĞRULANMADI. | `gorev.ata`; bildirim K-09'a ve eyleme götürür. |
| Bitirmek | Durum serbestçe değişir; geçiş matrisi yoktur (`D/Tasks/TaskItem.cs:219-231`). | Eşzamanlılık damgası yoktur; son yazan kazanır (rapor 02 §4.4). KANIT | `gorev.bitir`; basit geçiş matrisi (KARAR K-17). |
| İncelemek | "İncelemede" (ekranda "Testte") onay değildir; kimse onaylamaz (rapor 02). | Kime gittiği belirsizdir; "Onayla / Geri çevir" yoktur. KANIT | İnceleme isteğe bağlıdır (KARAR K-17): `gorev.onayla`, `gorev.geriCevir`. |

### 6.5 İstenen belge: istek → yükleme → onay ya da revizyon

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| İstek | Hibe evrakı ve uygunluk kalemi iki ayrı kavramdır (rapor 04 §9). | Başvuruda yüklenen beş evrak Belgeler'de ve rapor eklerinde görünmedi (İç QA). KANIT | Tek kavram: "İstenen belge". K-13 İstenenler ve K-05 Belgeler aynı kaydı gösterir. |
| Yükleme | Yükleme belgeyi "İncelemede"ye alır; danışmana bildirim gider (rapor 01 §4.2). | İmzasız belgede uyarı var, önizleme yok (İç QA). Aynı adlı farklı belge sessizce yeni sürüm olur (`A/Documents/DocumentAppService.cs:82-84`). KANIT | `belge.yukle`; aynı içerik "zaten var" der (SHA-256). |
| Onay ya da revizyon | Yalnız danışman (`A/Grants/GrantApplicationDocumentAppService.cs:126-172`). İki yönde bildirim vardır. | Danışman yanıt vermezse kurum bekler; bekleme süresi ölçülmüyor. KANIT · K-18 | `belge.onayla`, `belge.revizyonIste`; "Danışmanda bekliyor · N gündür". |

### 6.6 Abonelik yenileme ve paket yükseltme

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Uyarı | `SubscriptionExpiring` yöneticilere gider (rapor 10). | E-postada kayda giden bağlantı yoktur (rapor 10 §2). KANIT | Gelen Kutusu → K-20, eylem vurgulu. |
| Yükseltme | Paketim yalnız e-posta, telefon ya da dış bağlantı gösterir (`W/Pages/Subscription/Index.cshtml:202-231`). | İletişim kanalı tanımlı değilse çıkmaz. İşletmen paketi elle değiştirir, faturayı ayrıca açar. KANIT | K-20 `paket.yukselt` (talep kayıtlı; durum görünür). O-06'da tek işlem. |
| Ödeme | Kurum yalnız "Ödedim" bildirir (rapor 05 §1.7). | "Süremi uzat" yoktur. KANIT | K-20 `paket.yenile`, `odeme.bildir`. |
| Süre dolması | Active → InGrace → Expired; sonra salt okunur (rapor 05 §1.7). | Yönetici dışındakiler `/Subscription`'da erişim reddi görür (rapor 05 §5). KANIT | Salt okunur durumda her ekranda neden ve yöneticinin adı yazar. |

### 6.7 Konuk: paylaşım bağlantısı ve form

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Teslim paketi | Belgeler → Uygunluk → Derle → Teslim: dört adımlı şerit, üç ayrı sayfa (`JS/components/documents/flow.js:13-18`). | Üretilen paket düzenlenemez; "gönderildi" işaretlenemez (rapor 04 §4.2). İlk paket ekleri boş açıldı (İç QA). KANIT | K-13 → tek ekranda teslim; `paket.gonderildiIsaretle`. |
| Alıcı | `/Share/{token}` → gör → indir. | Alıcı paketin üretildiği andaki değil, güncel son sürümü indirir (rapor 04 §4.3). KANIT | G-02: paket anındaki sürüm; son geçerlilik görünür. |
| Form | Formlar → Kur → Yayınla → bağlantıyı elle gönder → Yanıtlar (rapor 04 §4.4). | Dosya alanı yüklemez; imza düz metindir (`JS/public-form.jsx:125-127`). Yanıt kayıt üretmez; veri yeniden girilir. KANIT · K-26 | G-03. Gerçek yapılana kadar iki alan paletten kalkar (KARAR K-26). Yanıt ilgili kayda bağlanır. |
| Görev paylaşımı | `/Paylasim/{token}`: yorum, dosya, form (rapor 04 §5). | İki ayrı konuk kapısı vardır. KANIT | G-02 tek konuk kapısı; adresler aynen kalır. |

### 6.8 Bildirimden kayda

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Uygulama içi | Zil ve `/Notifications`; bağlantı her gösterimde üretilir (rapor 10 §1.7). | Hibe bildirimi sekmeye değil sayfaya götürür; `AiDraftsFailed` bağlantısızdır. KANIT | K-16 Gelen Kutusu → kayıt + vurgulanmış eylem (D §8.4). |
| E-posta | Yalnız başlık ve gövde (rapor 10 §2). | Kayda giden bağlantı yoktur. SMTP'nin canlıda çalıştığı DOĞRULANMADI. | E-postada tek düğme; aynı eylem kodu. |
| Anlık bildirim | Tıklama varsayılanı `/Dashboard`'dır (`W/wwwroot/sw.js:224, :245`). | Kayda götürmez. KANIT | Kayda götürür. |
| Gürültü | `GrantRecommended` kurumun bütün etkin kullanıcılarına gider; izin süzgeci yoktur (`A/Grants/GrantHostDispatchAppService.cs:312`). Girişte dört bildirim balonu çıktı (İç QA). | Hibe izni olmayan da bildirim alır. KANIT | Üç seviye: "Benden iş bekliyor" · "Bilgi" · "Özet" (rapor 10 §10.1). |

### 6.9 Kurumdan ayrılma ve verisini alma

| Adım | Bugün (kanıt) | Sürtünme | Hedef |
|---|---|---|---|
| Veriyi almak | İçe ve dışa aktarma yalnız işletmendedir (`W/Transfer/TransferAccess.cs:36`). | Kurum kendi verisini dosyalarıyla birlikte alamaz (rapor 04 §9.9). KANIT | K-22 `veri.indir` (ZIP; hazır olunca bildirim). |
| Aboneliği bitirmek | Self-servis yol yoktur; iletişimle yapılır (rapor 05 §4). | Askıya alma yoktur. KANIT | K-20 `abonelik.sonlandir` (onay ister). Kurum durumu: Kapatıldı (D §8.7). |
| Silme | Yumuşak silme; ekran metni "kalıcı olarak silinecek" der (`W/Pages/TenantManagement/Tenants/Index.js:104`). Silinmeyi dinleyen temizlik kodu yoktur. | Silinen kurumun e-postasıyla yeni talep açılamaz (`D/RegistrationRequests/RegistrationRequestManager.cs:141-148`). KANIT · K-27 | O-02: kapatma + saklama süresi; süre hukuk görüşüne bağlıdır (KARAR K-27). |
| Kullanıcının ayrılması | DOĞRULANMADI. | Üzerindeki görev ve dosyaların devri tanımsızdır. | K-19 `uye.cikar`: açık işler yeniden atanmadan tamamlanmaz (D belgesinde yok; §12). |

---

## 7. El değiştirme haritası

Dört taraf vardır: kurum, danışman, fon veren kurum ve sistem. Fon veren kurum APYA Platform'u kullanmaz; onun adımını kurum ya da danışman kayda geçirir.

| # | El değiştirme | Bugün ne oluyor (kanıt) | Sıra kimde, nereden anlaşılır | Hedefteki kural |
|---|---|---|---|---|
| 1 | Kurum → danışman: ilgi | Danışmana bildirim gider (`InterestReceived`). Çağrı kapanırsa ilgi "Kaçırıldı" olur (rapor 01 §4.2). | Kurum: Başvurularım'daki durumdan. Bekleme süresi görünmez. | Dosya hemen doğar. K-05'te "Danışmanda bekliyor · N gündür" yazar. |
| 2 | Kurum ↔ danışman: görüşme saati | Öneri ve yanıt bildirimi var (`MeetingProposed`, `MeetingAnswered`). | Takvimde görünmez (İç QA). | Onaylanan saat K-10'a düşer. |
| 3 | Danışman → kurum: başvurunun başlatılması | Yalnız danışman başlatır (`A/Grants/GrantInterestHostAppService.cs:177`). | Kurum beklemek dışında bir şey yapamaz. | Kurum başlatır (KARAR K-18). Danışman haberdar edilir. |
| 4 | Kurum ↔ danışman: sihirbaz devri | `PendingParty` elle çevrilir; olgulara bağlı değildir, bayat kalabilir (rapor 01 §4.2). | Dosya başlığındaki "Sıradaki iş" düz metindir, düğme değildir (`P/Grants/GrantFileHeader.js`). | Sahip, eylem çözücüden gelir (`sahibi` alanı); elle çevrilmez. |
| 5 | Kurum → danışman → kurum: belge | İki yönde bildirim var. Onay ve revizyon yalnız danışmanda. | Belge satırındaki durumdan. | K-13 İstenenler ve K-01 "Başkasında" sekmesi. |
| 6 | Kurum → fon veren kurum: gönderim | "Kuruma gönderdim" beyanı. Sistem dışı adımdır. | Aşama şeridi "Değerlendirme". | Beyan tek yerdedir; gönderim kanıtı eklenir. Sahip: "Fon veren kurum". |
| 7 | Fon veren kurum → kurum: karar | Kurum kararı elle kaydeder. | "Bugün" ile dosya başlığı çelişir (rapor 01 §4.4). | Tek kaynak: eylem çözücü. `karar.kaydet` kurumdadır. |
| 8 | Kurum → danışman: karar onayı | Onay hareket kaydından türetilir (`A/Grants/GrantAppealAppService.cs:200-208`); aşama onayı beklemez. | Onayın etkisi görünmez. | Onay ya gerçek kapıdır ya da kalkar (KARAR K-18). |
| 9 | Danışman → kurum: itiraz | Maddeleri danışman yazar; kurum tek başına ilerleyemez. | Kurum itiraz ekranında yalnız bekler (`P/Grants/Appeal.js:188`). | Kurum yazar; danışman inceler. |
| 10 | Kurum → sistem: sözleşmeden plan | Sistem bütçe kalemi ve görev önerir; kullanıcı satır satır karar verir. | Öneri sayısı ekranda. | Aynı kalır; öneri kaynağı sayfa alıntısıyla gösterilir. |
| 11 | Kurum → (danışman): plan onayı | Danışman onayı aranmaz; proje aynı işlemde doğar (`A/Grants/GrantContractAppService.cs:122-159`). | Bildirim metni gerçekte olmayan aktarımı söyler (İç QA). | `plan.onayla` engelliyse nedeni yazar (D §8.2). |
| 12 | Kurum → danışman → fon veren kurum: rapor | Rapor kaydını ve durumunu yalnız danışman işler (`EnsureConsultant`; rapor 01 §4.3). | "Raporu gönder → Firma" yazar, düğme yoktur. | `rapor.hazirla` ve `rapor.gonder` kurumdadır. |
| 13 | Fon veren kurum → kurum: dilim ödemesi | Danışman "Ödendi" der; kurum iki kayıt daha girer (rapor 03 §4). | Üç ekranda üç farklı tutar (İç QA). | `tahsilat.kaydet` tek kayıt; Finans Sorumlusu. |
| 14 | Kurum → sistem: kapanış | Sahip "Ortak" yazar; dosyada kapatma düğmesi yoktur. Bildirim DOĞRULANMADI. | "Bugün" yürüyor demeye devam eder. | `dosya.kapat` tek eylem; bütün ekranlar aynı durumdan okur. |
| 15 | Sistem → kurum: hatırlatma | Günlük işçilerin hiç koşmayabileceği şüphesi var (rapor 10 §3.1). Teslim günlüğü yoktur. | Anlaşılamaz. ŞÜPHE | İş kuyruğu okuma modeli; kaçan gün telafi edilir (D §8.5). |

### 7.1 Kurumun danışmansız ilerleyemediği noktalar (KARAR K-18)

| Nokta | Kanıt | Hedef (K-18: hazırlık kurumda, onay danışmanda) |
|---|---|---|
| Başvuruyu başlatmak | `A/Grants/GrantInterestHostAppService.cs:177` (tek oluşturma noktası) | Kurum başlatır. |
| Belgenin onayı ya da revizyonu | `A/Grants/GrantApplicationDocumentAppService.cs:126-172` | Onay danışmanda kalır. Yanıtsız kalırsa ne olacağı tanımsızdır (§12). |
| İtiraz maddelerini yazmak ve sonucu işlemek | `A/Grants/GrantAppealAppService.cs:309-431` | Kurum yazar ve sonucu kaydeder. |
| Rapor kaydı açmak ve durumunu değiştirmek | `A/Grants/GrantImplementationAppService.cs:101-193` | Kurum hazırlar ve gönderir. |
| Dilimi "Ödendi" işaretlemek | `A/Grants/GrantImplementationAppService.cs:217-224` | Finans Sorumlusu tahsilatı kaydeder. |
| Paketi yükseltmek ya da yenilemek | `W/Pages/Subscription/Index.cshtml:202-231` | K-20'den talep; durum görünür. |
| Verisini almak | `W/Transfer/TransferAccess.cs:36` | K-22 `veri.indir`. |

---

## 8. Tekrar girilen bilgi haritası

"Kaç kez" sütunu raporda sayılan kayıt ya da ekran sayısıdır; kullanıcının gerçekte kaç kez yazdığı ölçülmemiştir.

| Bilgi | Bugün kaç yerde (kanıt) | Hedefte nereden gelir |
|---|---|---|
| Kurum kimliği (unvan, vergi no) | 4 kayıt: kayıt talebi, kurum profili, firma profili, protokol (D §9). Profil doluyken sihirbazın firma adımı %11 başladı (İç QA). | K-18 Kurum profili. Protokol ve fatura donmuş kopya tutar (D §10). |
| Paket seçimi | 2 alan: adayın seçtiği ve onaylanan (rapor 05 §4). | Tek alan; onayda değişirse aday görür. |
| Parola | 2 kez: protokolde belirlenir, girişte yeniden yazılır (rapor 05 §4). | Protokol onayı oturumu açar. |
| Proje adı ve özeti | İlgi cevapları → başvuru özeti → proje amacı; bir kez kopyalanır, sonra ayrışır (rapor 01 §1.8). İlgi formunda ad alanı yok (İç QA). | Dosyada bir kez; proje dosyadan okur. |
| Bütçe kalemleri | 3 tablo: başvuru bütçesi, sözleşme planı, proje bütçe kalemi (rapor 01 §1.8). Başvuru bütçesi projeye taşınmadı, yeniden girildi (İç QA). | Başvuru → plan → proje tek zincir; onayda taşınır. |
| Hedefler ve göstergeler | Başvuruda yazılan üç hedef projeye gelmedi, yeniden girildi (İç QA). | Plan onayında gösterge olarak taşınır. |
| Onaylanan tutar | 3 alan: karar tutarı, sözleşme, proje toplam bütçesi (rapor 01 §1.8). Aynı 60.000 altı ekranda farklı göründü (İç QA). | Sözleşme onayına kadar dosya, sonra proje (D §10). |
| Para birimi | Dosya tarafında alan yoktur; ₺ sabittir (rapor 01 §4.3). Proje formu hep TRY açar. Gider formu lira açtı (İç QA). | Tutar her yerde para birimiyle saklanır (README §4; K-10). |
| Tarihler (başlangıç, bitiş) | 2 kayıt: sözleşme ve proje; uzatmada ayrışır (rapor 01 §1.8). | Sözleşme onayından sonra proje. |
| Rapor takvimi | Künyedeki rapor kuralı takvime dönüşmez; danışman her raporu elle ekler ve yalnız ad girer (İç QA; rapor 01 §1.8). | Plan onayında kuraldan üretilir. |
| Ödeme dilimi | 2 tablo: hibe dilimi ve proje fon dilimi; yeni yolda proje dilimi hiç oluşmaz (rapor 01 §4.3). | Tek dilim tablosu. |
| Tahsilat | 3 giriş: "Ödendi", proje tahsilatı, gelir kaydı (rapor 03 §1.5). | Tek tahsilat hareketi; gelir türetilir (KARAR K-09). |
| Alış faturası ve gider | 2 giriş; saklanan bağ yok (rapor 03 §4). | Tek hareket. |
| Belge | En az 7 ek modeli, en az 15 tablo (rapor 04 §1.3; D §10). Başvuru evrakı Belgeler'de görünmez (İç QA). | Tek dosya nesnesi; aynı içerik bir kez saklanır. |
| Belge alanları (tür, tarih, tutar) | Her yüklemede elle (rapor 04 §4.1). | Bağlamdan ve istenen belge tanımından gelir. |
| Form yanıtı | Yanıt kayıt üretmez; veri yeniden girilir (rapor 04 §4.4). | Yanıt ilgili kayda bağlanır. |
| Görev ayrıntısı | Taslaktan göreve geçişte tahmini süre düşer, bitiş boş kalır (`A/Tasks/DraftApprovedEventHandler.cs:45-58`). | Öneri bütün alanlarıyla taşınır. |

---

## 9. Sürtünme sicili

Öncelikler README §3'teki gibidir. "Etkilenen" sütunu hedef rol adlarını kullanır.

| Kimlik | Yolculuk adımı | Sorun | Kanıt | Etkilenen | Hedef çözüm (ekran) | Öncelik |
|---|---|---|---|---|---|---|
| Y-01 | Karar, tahsilat, liste | Dosya tarafında para birimi alanı yok; tutarlar sabit ₺ ile gösteriliyor. | rapor 01 §4.3 (`P/Grants/Implementation.js:37, 230-232`; `DetailHost.js:131,160,243`); İç QA | Yönetici, Finans Sorumlusu, Danışman | K-05: tutar + para birimi (KARAR K-10) | P0 |
| Y-02 | Harcama | Farklı para birimindeki gider çevrilmeden toplanıyor; bütçe %192 göründü. | `A/ProjectBudgets/ProjectBudgetAppService.cs:127, 442`; İç QA | Finans Sorumlusu, Proje Sorumlusu | K-07 Finans, K-12 | P0 |
| Y-03 | Tahsilat | Aynı tahsilat üç kayıt; eşitleme yok. | rapor 03 §1.5, §4 | Finans Sorumlusu, Danışman | K-11 Tahsilatlar (KARAR K-09) | P0 |
| Y-04 | Belge yükleme | Toplu yüklemede dosyalar düşüyor (5 dosyada en az 2). | `JS/documents-upload/UploadRoot.jsx:21`; İç QA | Herkes | K-13, K-14 | P0 |
| Y-05 | Bütçe | Kalem düzenleme, revizyon kaydı olmadan onaylı tutarı değiştiriyor. | rapor 03 §1.6 | Finans Sorumlusu, Yönetici | K-07 Finans (revizyon) | P0 |
| Y-06 | Tahsilat | Tahsil edilmiş dilimde "Sil" çalışıyor; koruma yok. | rapor 03 §1.6, §5 | Finans Sorumlusu | K-11 Tahsilatlar | P0 |
| Y-07 | Genel durum | Para birimleri ayrılmadan toplanıyor (60.000 € ile 200.000 ₺). | `A/Dashboard/DashboardAppService.cs:812-825`; İç QA | Yönetici | K-01 Genel durum | P0 |
| Y-08 | Rapor | Kurumun rapor gönderme düğmesi yok; sıradaki iş kurumu gösteriyor. | rapor 01 §4.3; İç QA | Yönetici, Proje Sorumlusu | K-05 Raporlar (KARAR K-18) | P1 |
| Y-09 | Dosya açma | Başvuruyu yalnız danışman başlatabiliyor. | `A/Grants/GrantInterestHostAppService.cs:177` | Yönetici | K-03 → K-05 (KARAR K-18) | P1 |
| Y-10 | İtiraz | Kurum itirazı tek başına hazırlayamıyor ve sonucu giremiyor. | `A/Grants/GrantAppealAppService.cs:309-431`; `P/Grants/Appeal.js:188` | Yönetici | K-05 Başvuru ve karar | P1 |
| Y-11 | Plan onayı | Sözleşmeden doğan projede dilim, rapor takvimi, hedef ve ekip oluşmuyor. | `D/Grants/GrantContractProjectWriter.cs:44-99` | Proje Sorumlusu, Finans Sorumlusu | K-05 Proje planı → K-07 | P1 |
| Y-12 | Plan onayı | Bildirim, yapılmayan aktarımı yapılmış gibi söylüyor. | İç QA | Yönetici | K-16 | P1 |
| Y-13 | Kapanış | Kapanan proje "Bugün"de ve panoda yürüyor görünüyor. | `A/Grants/GrantTodayAppService.cs:232`; `A/Dashboard/DashboardAppService.cs:216` | Yönetici, Danışman | K-01, K-05 | P1 |
| Y-14 | Kapanış | Dosyada kapatma düğmesi yok; sıradaki iş "Dosyayı kapatın". | rapor 01 §5 | Yönetici | K-05 Özet | P1 |
| Y-15 | Aşama | Aşama dört eksende tutuluyor; şerit takılıyor (bitiş boşsa süresiz "Uygulama"). | `A/Grants/GrantFilePhaseResolver.cs:46-55`; rapor 01 §1.6 | Herkes | K-05 (tek aşama alanı) | P1 |
| Y-16 | Sıradaki iş | İki kural çelişiyor; "Bugün" ile dosya başlığı farklı şey söylüyor. | rapor 01 §4.4; D §8.6 | Herkes | Eylem çözücü (D-01) | P1 |
| Y-17 | Sıradaki iş | Dosya başlığındaki "Sıradaki iş" düğme değil, düz metin. | `P/Grants/GrantFileHeader.js`; rapor 01 §5 | Herkes | K-05 (birincil eylem) | P1 |
| Y-18 | Başlangıç | "Ne yapmalıyım?" için üç ekran var. | rapor 08 §2 | Herkes | K-01 (D-02; K-21) | P1 |
| Y-19 | Gezinme | Kurum menüsünde 26 bağlantı; projeyi bitirmeye 6'sı yetti. | İç QA; D §0 | Herkes | Kurum kabuğu, 8 öğe (D-03) | P1 |
| Y-20 | Ekip | Davet yok; yönetici parolayı belirliyor. | rapor 05 §4 | Yönetici, Üye | K-19 (D-07) | P1 |
| Y-21 | İlk giriş | Protokolden sonra parola yeniden yazılıyor. | rapor 05 §4 | Yönetici | K-24 | P1 |
| Y-22 | İlk on dakika | Kuruluma götüren liste yok; tur 6 durağan slayt. | rapor 05 §4; `W/Tour/TourSlideCatalog.cs` | Yönetici | K-24, K-01 | P1 |
| Y-23 | Harcama | Proje Sorumlusu gider giremiyor; yazabilen hafif rol yok. | `A/Tenants/TenantRoleTemplates.cs:71-77` | Proje Sorumlusu, Üye | K-12 (masraf yakalama) | P1 |
| Y-24 | Harcama | Gideri düzeltmek çıkmaz: defter satırı kaydı açmıyor. | rapor 03 §4 | Finans Sorumlusu | K-12 | P1 |
| Y-25 | Tahsilat | Finans Sorumlusu hibe dilimlerini göremiyor. | rapor 01 §2 | Finans Sorumlusu | K-11 Tahsilatlar | P1 |
| Y-26 | Belge | Başvuru evrakı ile Belgeler iki ayrı dünya. | rapor 04 §1.3; İç QA | Herkes | K-13, K-05 Belgeler | P1 |
| Y-27 | Bildirim | E-postalarda kayda giden bağlantı yok. | rapor 10 §2 | Herkes | K-16 | P1 |
| Y-28 | Hatırlatma | Günlük işçiler koşmayabilir; eşik kaçar. | rapor 10 §3.1 (ŞÜPHE) | Yönetici | İş kuyruğu (D §8.5) | P1 |
| Y-29 | Paket | Yükseltme ve yenileme self-servis değil; kanal yoksa çıkmaz. | `W/Pages/Subscription/Index.cshtml:202-231` | Yönetici | K-20 | P1 |
| Y-30 | Danışman | "Bugün" 34 iş; yeni talep 23. sıra civarında. | İç QA | Danışman | O-01 Masa | P1 |
| Y-31 | Danışman | Kurum dosyası için ayrı sayfa; kurum ile aynı ekrana bakmıyor. | D §4 | Danışman, Yönetici | K-05 + danışman şeridi | P1 |
| Y-32 | Ön görüşme | Onaylanan saat takvime düşmüyor; görüşme bağlantısı yok. | İç QA | Yönetici, Danışman | K-05 Özet, K-10 | P2 |
| Y-33 | İlgi | Fikre ad verilemiyor; dosya program adıyla anılıyor. | İç QA | Yönetici | K-03 | P2 |
| Y-34 | Gönderme | İki gönderim yolu; beyan tarihinde denetim yok. | rapor 01 §5; İç QA | Yönetici | K-05 Başvuru ve karar | P2 |
| Y-35 | Karar | Karar yazısı karar penceresinden eklenemiyor. | İç QA | Yönetici | K-05 Başvuru ve karar | P2 |
| Y-36 | Karar | Danışman onayı aşamayı etkilemiyor. | rapor 01 §5 | Danışman | K-05 (KARAR K-18) | P2 |
| Y-37 | Görev | Görev penceresi 16 alan. | rapor 02 §3 | Proje Sorumlusu, Üye | K-09 | P2 |
| Y-38 | Görev | "İncelemede" onay değil; kimin onaylayacağı belirsiz. | rapor 02 §5 | Üye, Proje Sorumlusu | K-09 (KARAR K-17) | P2 |
| Y-39 | Görev | Eşzamanlılık damgası yok; son yazan kazanır. | rapor 02 §4.4 | Herkes | K-09 | P2 |
| Y-40 | Proje | Kapalı projede düğmeler açık; kilit kısmi. | `P/Projects/ProjectDetails.cshtml:156-158`; rapor 02 §2.3 | Proje Sorumlusu | K-07 | P2 |
| Y-41 | Proje | Belgeler beş sayfada; bütçe proje kabuğunun dışında. | rapor 02 §4.3 | Proje Sorumlusu | K-07 (5 sekme) | P2 |
| Y-42 | Masraf | Fotoğraf okunmuyor; form boş açılıyor. | `JS/expense/ExpenseCaptureFlow.jsx:16-19` | Üye | K-12 (D §11; P2) | P2 |
| Y-43 | Masraf | Çevrimdışı fişin fotoğrafı saklanmıyor; kayıt belgesiz oluşuyor. | `JS/expense/hooks/offlineQueue.js:5-10` | Üye, Finans Sorumlusu | K-12, K-11 Belge bekleyenler | P2 |
| Y-44 | Masraf | Kapatınca `/Dashboard` açılıyor. | `JS/expense/ExpenseCaptureFlow.jsx:135` | Üye | K-12 | P2 |
| Y-45 | Belge | Belge eklendiği hâlde "Belgelenen tutar 0,00". | İç QA | Finans Sorumlusu | K-11 Belge bekleyenler | P2 |
| Y-46 | Belge | Aynı adlı farklı belge sessizce yeni sürüm oluyor. | `A/Documents/DocumentAppService.cs:82-84` | Herkes | K-14 | P2 |
| Y-47 | Teslim | Teslim üç sayfada; paket "gönderildi" işaretlenemiyor. | rapor 04 §4.2, §1.5 | Proje Sorumlusu | K-13 | P2 |
| Y-48 | Konuk | Formda dosya alanı yüklemiyor; imza düz metin. | `JS/public-form.jsx:125-127` | Konuk | G-03 (KARAR K-26) | P2 |
| Y-49 | Konuk | Alıcı paket anındaki değil güncel sürümü indiriyor. | rapor 04 §4.3 | Konuk | G-02 | P2 |
| Y-50 | Bildirim | Öneri bildirimi izin süzgeci olmadan herkese gidiyor. | `A/Grants/GrantHostDispatchAppService.cs:312` | Herkes | K-16, K-21 | P2 |
| Y-51 | Arama | Arama yalnız 4 kayıt türünü buluyor; "tümünü gör" yok. | `A/Search/RecordSearchAppService.cs:60-140` | Herkes | K-17 (D-06) | P2 |
| Y-52 | Rapor | Rapor kuralı takvime dönüşmüyor; derleyicide yanlış varsayılan şablon. | rapor 01 §1.8; İç QA | Proje Sorumlusu, Danışman | K-05 Raporlar | P2 |
| Y-53 | Süre uzatımı | Sözleşme ve proje tarihi ayrışıyor. | rapor 01 §1.8 | Proje Sorumlusu | K-05 Proje planı | P2 |
| Y-54 | Danışman | Bürünme oturumu uyarısız kapanıyor; gerekçe sorulmuyor. | İç QA; rapor 05 §4 | Danışman | İşletim kabuğu | P2 |
| Y-55 | Ayrılma | Kurum kendi verisini alamıyor. | `W/Transfer/TransferAccess.cs:36` | Yönetici | K-22 | P2 |
| Y-56 | Sözlük | Dernekten "Ciro" ve "Ar-Ge personeli" isteniyor; danışmana "başvurunuz" deniyor. | İç QA | Yönetici, Danışman | K-18, K-05 | P3 |
| Y-57 | Keşif | Süre uzatımı kaçabilir; "son doğrulama" tarihi yazılmıyor. | iç çalışma notu 2026-12-21 (yerel ölçüm) | Yönetici | K-03, O-05 | P3 |

---

## 10. Ölçülecek yolculuk ölçütleri

Bugünkü değerlerin çoğu ölçülmemiştir. Hedef değerler tasarım hedefidir (HEDEF); ilk üç aylık ölçümden sonra yeniden ayarlanmalıdır.

| # | Ölçüt | Bugünkü değer | Hedef değer (HEDEF) | Nasıl ölçülür |
|---|---|---|---|---|
| 1 | Kurumun hibeden kapanışa gördüğü adım sayısı | 17 (İç QA: 22 adımın kurum ve ortak adımları; tek örnek) | 9 (İç QA'nın hedef akışı) | Dosya başına tamamlanan birincil eylem kodlarının sayısı |
| 2 | Kırık ya da takılan adım oranı | 22 adımda 5 kırık, 6 takıldı (İç QA) | 0 kırık; en çok 2 takılan | Her sürümde aynı senaryonun yinelenmesi |
| 3 | Başlangıç ekranı sayısı | 3 (rapor 08 §2) | 1 (+ danışmanda Masa) | Yapısal; D §2.2 |
| 4 | Menü öğesi sayısı | 36'ya kadar (D §0); iç QA'da kurumda 26 | Kurum 8 · İşletim 7 | Yapısal |
| 5 | Kayıt talebinden ilk girişe süre | DOĞRULANMADI | Onaydan sonra aynı gün (ortanca) | Kurum durumu geçiş zamanları (Talep → Etkin) |
| 6 | İlk girişten ilk eşleşmeye süre | DOĞRULANMADI | 10 dakika (ortanca) | `profil.tamamla` ve ilk `cagri.ac` olayları |
| 7 | İlk on dakikada terk | DOĞRULANMADI | %20'nin altı | İlk oturumda hiçbir eylem tamamlamayan kurum oranı |
| 8 | İlgiden dosyanın hazırlığa geçmesine süre | DOĞRULANMADI | Bekleme yok (dosya anında doğar) | İş kuyruğu: doğuş ve kapanış zamanı |
| 9 | "Danışmanda bekliyor" süresi (belge, rapor, plan) | DOĞRULANMADI | 2 iş günü (ortanca); 5 iş gününü aşan %5'in altı | İş kuyruğu, `sahibi = danisman` |
| 10 | "Kurumda bekliyor" süresi | DOĞRULANMADI | Son tarihten en az 3 gün önce kapanan iş oranı %90 | İş kuyruğu, `sahibi = kurum` |
| 11 | Başvuru hazırlamada terk noktası | DOĞRULANMADI | Sekme bazında görünür olması (sayı hedefi ilk ölçümden sonra) | K-05 sekme görüntüleme ve son eylem |
| 12 | Son günü kaçıran dosya oranı | DOĞRULANMADI | %5'in altı | "Kaçırıldı" durumuna geçen dosya / açılan dosya |
| 13 | Masraf yakalama süresi (fotoğraftan kayda) | DOĞRULANMADI | 30 saniye (ortanca) | `masraf.yakala` başlangıç ve bitiş olayı |
| 14 | Belgesi eksik gider oranı | DOĞRULANMADI | Dönem sonunda %0; ay içinde %10'un altı | K-11 Belge bekleyenler sayısı / hareket sayısı |
| 15 | Tahsilat başına giriş sayısı | 3 (rapor 03 §1.5) | 1 | Yapısal |
| 16 | Bir bilginin yeniden girilme sayısı (§8) | Satır başına 2–4 (§8) | 1 | Yapısal; §8 tablosu her sürümde yeniden sayılır |
| 17 | Görev oluşturma alan sayısı | 16 (rapor 02 §3) | Zorunlu 1 (başlık); gerisi isteğe bağlı | Yapısal |
| 18 | Bildirimden eyleme dönüş oranı | DOĞRULANMADI | "Benden iş bekliyor" türünde %60 | Bildirim açılışı ve ardından gelen eylem kodu |
| 19 | Rapor hazırlama süresi (ilk tıklamadan gönderime) | DOĞRULANMADI | DOĞRULANMADI (ilk ölçümden sonra belirlenir) | `rapor.hazirla` ve `rapor.gonder` olayları |
| 20 | Danışman başına etkin dosya | DOĞRULANMADI | Ürün yönü 1000+ kurumdur; sayı KARAR gerektirir | O-03 Dosyalar, sorumlu danışmana göre |
| 21 | Kurumun danışmana ihtiyaç duyduğu adım sayısı | 16 adımın 4'ü yalnız danışmanda (§3) | Yalnız onay kapıları (KARAR K-18) | Dosya başına `sahibi = danisman` eylem sayısı |
| 22 | Sonuçsuz arama oranı | DOĞRULANMADI | %10'un altı | K-17 arama olayı |

---

## 11. Rakiplerden ayrışan yolculuk anları

Kaynak: rapor 11. O rapordaki okuma kuralı burada da geçerlidir: "görülmedi" incelenen sayfada geçmediği anlamına gelir; üründe **yok** demek değildir. Canlı arayüzler denenmedi. Türkiye'de dernek ve vakıf odaklı, keşiften kapanışa giden bir özel sektör platformu aramada **bulunamadı**; arama sınırlı olduğu için "yoktur" sonucu çıkarılmamalıdır.

| Yolculuk anı | Rakiplerde durum (rapor 11) | APYA Platform'da hedef | Bugünkü durum |
|---|---|---|---|
| "Bugün ne yapmalıyım?" | Tek ekranlı karşılığı incelenen ürünlerde görülmedi. | K-01: en çok 3 iş; neden, son tarih, sorumlu, tek düğme. | Üç ayrı ekran (rapor 08 §2). |
| Tek dosya, sabit aşama şeridi | Keşif ile kapanış zinciri kopuk ya da üst pakette (Instrumentl'da bütçe ve gerçekleşen üst pakettedir). | K-05: 6 aşama, 5 sekme. | Aşama dört eksende (rapor 01 §1.6). |
| Sözleşmeden plan | Instrumentl sözleşme mektubundan rapor görevleri çıkarıyor. | K-05 Proje planı: bütçe kalemi, görev, rapor takvimi ve dilim; satır satır onay. | Bütçe kalemi ve görev var; rapor takvimi ve dilim yok (Y-11). |
| Danışman ile kurum aynı dosyada | En yakın örnek Grantable'ın çok müşterili panosudur; ortak dosya çalışması zayıf görünüyor. | K-05 iki rol için aynı sayfa; O-01 Masa. | İki ayrı sayfa (D §4). |
| Uygunluk gerekçesi | Candid eşleşme gerekçesi, OpenGrants uygunluk eksiği bayrağı gösteriyor. | K-03: gerekçe ve eksik listesi. | "%100 uyum" tek ölçüte dayanabiliyor (İç QA). |
| Harcama girerken uygunluk | İncelenen ürünlerde görülmedi. | K-12: kalem ve dönem denetimi kayıt anında. | Yok; ayrıca para birimi sorunu var (Y-02). |
| Portala aktarım paketi | Proje Sihirbazı alan alan kopyalama sunuyor. Resmî portallar parçalıdır; AB portalına API ile başvuru yapılamadığı üçüncü taraf rehberde yazıyor. | K-05 Başvuru ve karar: portal alan sırasıyla kopyalama + "gönderdim" kanıtı. | Tek ZIP paket (akıcı; İç QA). |
| Güven damgası | "Son doğrulama tarihi" incelenen ürünlerde görülmedi. | K-03: resmî kaynak, son kontrol tarihi, süre uzatımı bildirimi. | Tarayıcı son doğrulama tarihini yazmıyor (iç çalışma notu; yerel). |
| Rapor kendiliğinden birikir | Yürütme araçlarında (EMDESK) var; keşif yok. | K-05 Raporlar: dönem verisi projeden gelir. Taslak metin üretimi P2'dir (D §11). | Kurumun rapor düğmesi yok (Y-08). |
| Yalınlık | Karmaşıklık şikâyeti arama özetlerinde geçiyor. | 8 menü öğesi; role göre sadeleşen tek ürün. | 26 bağlantı (İç QA). |

---

## 12. D belgesiyle açık noktalar

Bu belgede "§12" diye anılan yerler aşağıdadır. Hiçbiri burada karara bağlanmamıştır; hedef sütunlarındaki ilgili eylemler **öneridir**.

| # | Açık nokta | Neden önemli | İlgili yer |
|---|---|---|---|
| 1 | Hibeli projede rapor ve istenen belge için tek kapı hangisi? K-05 (Raporlar, Belgeler), K-07 (Rapor, Belgeler) ve K-13 (İstenenler) aynı işi gösteriyor. | D §13 kural 6 "tek kapı" der. | §3 adım 15; §6.5 |
| 2 | Para hareketinin durum makinesi yok (taslak · belge bekliyor · kesin). Üye "masraf yakalar", Proje Sorumlusu'nun Finans sekmesi salt okunurdur; Proje Sorumlusu masraf yakalayabilir mi? | Y-23 çözümü buna bağlı. | §3 adım 13; §6.3 |
| 3 | Ön görüşme oturumlu kurum için hangi sekmede ve K-10'a nasıl düşer? G-01 yalnız hesapsız randevuyu tarif ediyor. | Y-32 | §3 adım 4 |
| 4 | Dosyanın uç durumları (geri çekildi, kaçırıldı, uygun değil, itirazsız ret) ve kapatma ile yeniden açma eylemi D §8.7'de yok. | §4 yan yolları | §4 |
| 5 | Süre uzatımının eylemi ve etkisi (rapor ve dilim takvimi) tanımlı değil. Bütçe revizyonunu kimin onayladığı yazılı değil. | Y-05, Y-53 | §4 |
| 6 | K-18 kapılarının niteliği: hangi onay zorunlu, danışman yanıt vermezse kurum ilerler mi, danışmanı atanmamış kurumda ne olur? Rapor 01 §9.2 "isteğe bağlı inceleme" derken D §6.3 "onay ve kalite kapıları danışmanda" diyor. | 1000+ kurum hedefi | §7.1 |
| 7 | K-24 ilk kurulum adımları ve K-01'in ilk gün hâli tarif edilmemiş. Kurumdan ayrılma, veri indirme ve kullanıcının çıkarılması eylemleri yok. | §6.1, §6.9 | §6 |
| 8 | Sözlükte "kurum" (müşteri) ile "fon veren kurum" ayrımı yok. "Gözlemci → İzleyici" adı D §6.2 tablosunda geçmiyor. | D §13 kural 10 | §0 |
| 9 | `dilim.talepEt` K-05 Raporlar'da mı, K-07 Finans'ta mı? Dilim rapor onayına bağlıdır; Finans Sorumlusu'nun menüsünde Hibeler yoktur. | Y-25 | §3 adım 14 |

