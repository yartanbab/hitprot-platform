# EK-A · Bugünkü her sayfanın kaderi ve yönlendirmesi

> **Durum:** taslak · **Tarih:** 2026-12-24 · Sözlük, ekran kimlikleri ve karar sicili: [README.md](README.md)
> **Kaynak:** denetim raporlarının sayfa envanterleri (01 §3, 02 §3, 03 §3, 04 §3, 05 §3, 06 §3, 08 §4, 10 §1.8 ve §9.3) ve `P/` klasörünün salt okunur dosya listesi. Sayfa içerikleri bu ek için **taranmadı**.

## 1. Giriş

### 1.1 Sayım

`P/` altında 286 `.cshtml` dosyası vardır:

| Tür | Adet | Bu ekte |
|---|---|---|
| Adresi olan sayfa ve pencere | **201** | §2, alan başına tablo (her sayfa tam bir kez) |
| Parça, yerleşim ve bileşen dosyası | 84 | §3 |
| `_ViewImports.cshtml` | 1 | Sayfa değildir |

201 sayısı 08 raporunun "201 `@page`" sayımıyla aynıdır. 201 sayfanın **hepsine** en az bir rapor kader vermiştir; "raporlarda yok" durumu yalnız §3'teki 51 parça dosyasında görülür.

| Alan | Bugünkü sayfa | KALIR | BİRLEŞİR | KALKAR | KARAR BEKLİYOR | İŞLETİME TAŞINIR işareti | Hedef ekran (farklı kimlik) |
|---|---|---|---|---|---|---|---|
| Kabuk ve başlangıç | 9 | 4 | 3 | 1 | 1 | 0 | 11 |
| Hibe (kurum) | 16 | 9 | 6 | 1 | 0 | 0 | 9 |
| Hibe (danışman/host) | 28 | 13 | 8 | 5 | 2 | 19 | 6 |
| Herkese açık | 8 | 7 | 1 | 0 | 0 | 0 | 3 |
| Proje | 9 | 3 | 4 | 2 | 0 | 0 | 2 |
| Görev | 7 | 4 | 1 | 2 | 0 | 0 | 2 |
| Takvim | 3 | 2 | 0 | 1 | 0 | 0 | 1 |
| Finans | 29 | 14 | 13 | 2 | 0 | 1 | 4 |
| Belge | 10 | 1 | 8 | 1 | 0 | 0 | 5 |
| Form | 6 | 2 | 4 | 0 | 0 | 0 | 2 |
| Aktarım | 17 | 0 | 15 | 1 | 1 | 1 | 2 |
| Kimlik ve hesap | 11 | 6 | 4 | 1 | 0 | 0 | 1 |
| Kiracı ve abonelik | 9 | 6 | 2 | 1 | 0 | 6 | 3 |
| Yapay zekâ | 23 | 3 | 16 | 4 | 0 | 10 | 4 |
| Bildirim | 3 | 1 | 2 | 0 | 0 | 2 | 4 |
| Yönetim ve sistem | 13 | 5 | 5 | 1 | 2 | 10 | 2 |
| **Toplam** | **201** | **80** | **92** | **23** | **6** | **49** | — |

"Hedef ekran" sütunundaki sayı o alanın sayfalarının gittiği **farklı** ekran kimliklerini sayar; aynı ekran birden çok alanda sayılır. Hedef yapının tamamı 36 ekrandır (README §5: 24 kurum, 3 herkese açık, 9 işletim; K-17 Arama'nın bugünkü sayfa karşılığı yoktur, komut paleti bileşenidir).

### 1.2 Kader tanımları

| Kader | Anlamı |
|---|---|
| **KALIR** | Sayfa ayrı bir ekran ya da pencere olarak yaşar (yeniden yazılır, adresi değişebilir) |
| **BİRLEŞİR** | İşlevi başka bir ekranın parçası olur; ok (→) raporun gösterdiği yeri verir |
| **KALKAR** | İşlev sunulmaz. Eski adres için yönlendirme gerekip gerekmediği ayrıca yazılıdır |
| **İŞLETİME TAŞINIR** | Ek işaret: sayfa bugün kurum menüsüyle aynı kabukta, hedefte ise yalnız PARGETTO'nun gördüğü işletim kabuğundadır (O-xx). Raporun verdiği kaderin **yanına** yazılır, onun yerine geçmez |
| **KARAR BEKLİYOR** | Rapor "BELİRSİZ" demiştir ya da raporlar çelişir; nedeni not sütunundadır |
| **raporlarda yok** | Hiçbir raporun sayfa tablosunda geçmez; kader uydurulmamıştır |

### 1.3 Kurallar

- **Kader raporundur.** Sütunda raporun sözü ve parantez içinde rapor numarası vardır. İki rapor aynı sayfaya farklı kader verdiyse ikisi de yazılmış ve **ÇELİŞKİ** diye işaretlenmiştir (toplu liste §6).
- **Hedef ekran ve yönlendirme bu ekin türetmesidir (HEDEF).** README §5 ve NEW_INFORMATION_ARCHITECTURE.md §2–§4'ten çıkarılmıştır. README'de karşılığı olmayan yerde "kimlik yok" yazılmış, kimlik uydurulmamıştır.
- **Kimlik karışmasın.** Çıplak `K-05`, `O-03`, `G-01` **ekran** kimliğidir. Kararlar her zaman **KARAR K-nn** diye yazılır.
- **Eski adresler.** Raporda açıkça geçmeyen adresler Razor'un varsayılan kuralıyla (`/{klasör yolu}`, `Index` düşer) yazılmıştır: **DOĞRULANMADI**, kesimden önce rota tablosundan teyit edilir. Raporların açıkça verdiği özel adresler: `/Makro`, `/f/{slug}`, `/Share/{token}`, `/Paylasim/{token}`, `/Hibeler/{id}`, `/Invoices/Print/{id}`, `/aydinlatma-metni`, `/gizlilik-politikasi`, `/Tasks/Detail/{id}`, `/Projects/ProjectDetails/{id}`.
- **Sekme adresi.** Mimari belge sekmeyi `?sekme=` parametresiyle gösterir; yalnız bir değer örneklenmiştir. Bu ekte sekmeler adıyla yazılmış, parametre değeri uydurulmamıştır.
- **Pencereler.** `…Modal` dosyaları başka sayfanın içinden açılır; kullanıcının yer imi ya da bildirim bağlantısı bunlara gitmez. Yönlendirme gerekmez.
- Yollar `P/` (= `src/Apya.Platform.Web/Pages/`) altına görelidir.

---

## 2. Alan başına sayfa tabloları

### 2.1 Kabuk ve başlangıç (9)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Index.cshtml` | Açılış sayfası | KALIR (08) | K-01 | `/` → `/` | 08: hedef yeni Ana Sayfa |
| `Macros/Index.cshtml` | Açılış ekranı: makro kartları (`/Makro`) | BİRLEŞİR → Ana Sayfa (08) | K-01 | `/Makro` → `/` | KARAR K-21: önce kullanım sayacı ölçülür (EK-C S38). Mimari belge "kalkar" der; sonuç aynı. Makro tanımları EK-B §14 #7 |
| `Macros/News.cshtml` | Yenilikler | BİRLEŞİR → Bildirimler/Yenilikler (08) | K-16 | `/Macros/News` → `/gelen-kutusu` ("Duyuru" süzgeci) | `Platform.ReleaseNotes.LastSeenVersion` taşınır |
| `Dashboard/Index.cshtml` | Genel durum panosu | BİRLEŞİR → Raporlar/Genel Durum; "Bugün" ve "Hibe takibi" sekmeleri Ana Sayfa'ya (08) | K-01; K-07 (Rapor); K-11 | `/Dashboard` → `/` | **ÇELİŞKİ:** README §5'te "Raporlar/Genel Durum" ekranı yok; mimari belge §2.1 hedefi Ana Sayfa "Genel durum" + Proje › Rapor + Finans › Özet diye böler. Kişisel pano düzeni (AppDashboardLayouts) EK-B §14 #8 |
| `DesignSystem/Index.cshtml` | Tasarım sistemi vitrini | KALKAR (08) | — | `/DesignSystem` → yönlendirme yok | Kullanıcı verisi yok |
| `Settings/Index.cshtml` | Ayarlar | KALIR; kişisel, kurum ve host ayrılmalı (05); ikiye ayrılır: "Tercihlerim" / "Yönetim" (08) | K-18 … K-23; host ayarları O-08 | `/Settings` → `/ayarlar/kurum` | Ayar satırları AbpSettings'te (EK-B §12) |
| `Settings/Menu.cshtml` | Menü düzeni | **KARAR BEKLİYOR** | — | `/Settings/Menu` → `/ayarlar/kurum` (karara bağlı) | **ÇELİŞKİ:** 05 BELİRSİZ ("yalın menüde gereği azalır") · 08 KALIR (ikiye ayrılır). KARAR K-14 önerisi: menü düzeni sıfırlanır ve bildirilir. Veri: `Platform.Shell.MenuLayout` (EK-C S33) |
| `Feedback/Index.cshtml` | Kullanıcının kendi geri bildirimleri | KALIR (05) | README §5'te ayrı kimlik yok (HEDEF: profil menüsü) | `/Feedback` → hedef adres tanımsız | Bildirim bağlantısı `/Feedback` kullanır (10 §1.7) |
| `ReleaseNotes/Index.cshtml` | Sürüm notları (kullanıcı görünümü) | KALIR (05) | K-16 ("Duyuru") + profil menüsü (HEDEF) | `/ReleaseNotes` → `/gelen-kutusu` | AppReleaseNotePublications taşınmazsa bütün notlar yayınlanır (EK-B) |

### 2.2 Hibe (kurum) (16)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Grants/File.cshtml` | Hibe dosyası: özet, fikir, başvuru kaydı, plan; iki taraf da kullanır | KALIR: tek dosya sayfası (01) | K-05 | `/Grants/File?id={id}` → `/hibe/dosyalar/{id}`; `?interestId={x}` → eşleme tablosundan dosya kimliği; `&section=` → sekme | Dosya kimliği = başvuru kimliği; başvurusu olmayan ilgide ilgi kimliği (01 §9.1) |
| `Grants/Appeal.cshtml` | Karar ve itiraz | BİRLEŞİR → File (01) | K-05 (Başvuru ve karar) | `/Grants/Appeal?id={id}` → `/hibe/dosyalar/{id}`, Başvuru ve karar sekmesi | Bildirim bağlantısı (10 §1.7) |
| `Grants/Documents.cshtml` | Evrak ve başvuru paketi | BİRLEŞİR → File (01) | K-05 (Belgeler) | `/Grants/Documents?id={id}` → `/hibe/dosyalar/{id}`, Belgeler sekmesi | Dosyalar: AppGrantApplicationDocumentVersions |
| `Grants/Implementation.cshtml` | Uygulama: rapor, tahsilat, bütçe | BİRLEŞİR → File (01) | K-05 (Raporlar) | `/Grants/Implementation?id={id}` → `/hibe/dosyalar/{id}`, Raporlar sekmesi | Çift tahsilat riski (KARAR K-09) |
| `Grants/Wizard.cshtml` | Başvuru sihirbazı: bütçe, özet, hedef, mesaj | BİRLEŞİR → File (01) | K-05 (Başvuru ve karar) | `/Grants/Wizard?id={id}` → `/hibe/dosyalar/{id}`, Başvuru ve karar sekmesi | Sihirbaz adımı (`CurrentStep`) eski aşama alanı olarak arşivlenir |
| `Grants/Today.cshtml` | Hibe Bugün: iki tarafın iş listesi | KALIR; `ResolveAll` ile beslenmeli (01) — **ÇELİŞKİ:** 08 BİRLEŞİR → Ana Sayfa | K-01 (kurum); O-01 (danışman) | `/Grants/Today` → `/` (danışman: `/isletim`) | README §4 madde 2 ve KARAR K-21, 08 ile aynı yöndedir. İş kuyruğu türetilmiştir, taşınmaz |
| `Grants/Index.cshtml` | Host için çağrı panosu, kurum için öneri akışı | KALIR; bölünmeli (01) | K-02 (kurum); O-04 (host) | `/Grants` → `/hibe/kesfet` (host: `/isletim/katalog`) | Öneri puanı yeniden üretilir; takip ve yer imi taşınır |
| `Grants/Catalog.cshtml` | Bütün açık çağrılar | BİRLEŞİR → Index (süzgeç) (01) | K-02 | `/Grants/Catalog` → `/hibe/kesfet` | — |
| `Grants/Detail.cshtml` | Çağrı ayrıntısı, uygunluk, ilgi bildirme | KALIR (01) | K-03 | `/Grants/Detail?id={id}` → `/hibe/cagri/{id}` | Çağrı kimliği aynen |
| `Grants/MyApplications.cshtml` | Kurumun dosyaları | KALIR; host listesiyle ortak bileşen (01) | K-04 | `/Grants/MyApplications` → `/hibe/dosyalar` | — |
| `Grants/Journey.cshtml` | Süreç özeti (yetim) | KALKAR (01) | — | `/Grants/Journey` → `/hibe/dosyalar` | Menüden erişilmiyor |
| `Grants/Idea.cshtml` | Çağrısız fikir bildirme | KALIR (pencere olabilir) (01) | README §5'te ayrı kimlik yok (HEDEF: K-04 içinde pencere) | `/Grants/Idea` → `/hibe/dosyalar` | Çağrısı boş ilgi kaydı = havuz fikri |
| `Grants/Invitation.cshtml` | Davet bağlantısı yönlendiricisi | KALIR; eski bağlantılar için yönlendirme (01) | README §5'te ayrı kimlik yok (HEDEF: K-05'e yönlendirir) | `/Grants/Invitation?id={id}` → adres yaşar, dosyaya yönlendirir | E-postalarda gönderilmiş bağlantılar var |
| `CompanyProfile/Index.cshtml` | Kurum profili | KALIR (01) | K-18 | `/CompanyProfile` → `/ayarlar/kurum` | Kurum kimliği dört tabloda (EK-C S9) |
| `CompanyProfile/Data.cshtml` | Kurum verileri ve yapay zekâ izinleri | BİRLEŞİR → Index (01) — **ÇELİŞKİ:** 06 KALIR | K-18; izinler K-23 | `/CompanyProfile/Data` → `/ayarlar/kurum` | Bildirim bağlantısı. Rıza kayıtları bire bir taşınır |
| `CompanyProfile/DataImport.cshtml` | Belgeden doldur | KALIR (01) | K-18 | `/CompanyProfile/DataImport` → `/ayarlar/kurum` | KVKK onay izi: AppFirmDataExtractions |

### 2.3 Hibe (danışman/host) (28)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Grants/DetailHost.cshtml` | Danışman özeti | BİRLEŞİR → File (01) | K-05 | `/Grants/DetailHost?id={id}` → `/hibe/dosyalar/{id}` | Mimari belge §4: danışman kurumun dosya sayfasının aynısını görür |
| `Grants/Convert.cshtml` | Eski "projeye dönüştür" sayfası (host; yetim) | KALKAR; önce eksikler yeni yola taşınmalı (01) | — | `/Grants/Convert?id={id}` → `/hibe/dosyalar/{id}` | Bu yoldan doğan projeler TRY (EK-C Y9) |
| `Grants/Applications.cshtml` | Bütün dosyalar: dilim, taş, tutar | KALIR; pencereler dosyaya (01) · **İŞLETİME TAŞINIR** | O-03 | `/Grants/Applications` → `/isletim/dosyalar` | — |
| `Grants/Pipeline.cshtml` | Ölü sayfa: açılışta listeye yönlendirir | KALKAR (01) | — | `/Grants/Pipeline` → `/isletim/dosyalar` | — |
| `Grants/Requests.cshtml` | Bekleyen talepler | KALIR (01) · **İŞLETİME TAŞINIR** | O-03 (aşama süzgeci) | `/Grants/Requests` → `/isletim/dosyalar` | Bildirim bağlantısı; varsayılan iğne `Apya.Grants.Requests` |
| `Grants/Interests.cshtml` | Requests'e yönlendirici | KALKAR; yönlendirme kuralı kalır (01) | — | `/Grants/Interests` → `/isletim/dosyalar` | — |
| `Grants/InterestReview.cshtml` | İlgi inceleme | BİRLEŞİR → File (01) | K-05 | `/Grants/InterestReview?id={ilgi}` → eşleme tablosundan `/hibe/dosyalar/{id}` | Parametre adı DOĞRULANMADI |
| `Grants/Leads.cshtml` | Anonim talepler; firmaya dönüştürme | BİRLEŞİR → Requests (01) · **İŞLETİME TAŞINIR** | O-03 (HEDEF) | `/Grants/Leads` → `/isletim/dosyalar` | KVKK: IP ve tarayıcı bilgisi (KARAR K-13) |
| `Grants/Ideas.cshtml` | Fikir havuzu | BİRLEŞİR → Requests (01) · **İŞLETİME TAŞINIR** | O-03 | `/Grants/Ideas?open={id}` → `/isletim/dosyalar` | Bildirim bağlantısı |
| `Grants/Dispatch.cshtml` | Çağrıyı firmalara gönderme | KALIR (01) · **İŞLETİME TAŞINIR** | README §5'te ayrı kimlik yok (HEDEF: O-04 içinde eylem) | `/Grants/Dispatch` → `/isletim/katalog` | — |
| `Grants/Programs.cshtml` | Program listesi | KALIR (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/Programs` → `/isletim/katalog` | — |
| `Grants/Program.cshtml` | Program künyesi | KALIR (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/Program?id={id}` → `/isletim/katalog` (program ayrıntısı; alt adres tanımsız) | Program dosyaları ve afiş diskte |
| `Grants/Parameters.cshtml` | Program düzenleme | KALIR; künyenin düzenleme hali (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/Parameters` → `/isletim/katalog` | — |
| `Grants/ParameterCriteria.cshtml` | Parametre ölçütleri | BİRLEŞİR → Parameters (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/ParameterCriteria` → `/isletim/katalog` | — |
| `Grants/MatchWeights.cshtml` | Eşleşme ağırlıkları | BİRLEŞİR → Parameters / ayar (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/MatchWeights` → `/isletim/katalog` | `−1` = belirtilmemiş → null |
| `Grants/Issuer.cshtml` | Hibe veren kurum | KALIR (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/Issuer` → `/isletim/katalog` | `NormalizedName` aynı algoritmayla |
| `Grants/History.cshtml` | Program geçmişi (kimler kazandı) | KALIR (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/History` → `/isletim/katalog` | — |
| `Grants/Import.cshtml` | Duyuru metninden çağrı oluşturma | KALIR; asıl oluşturma yolu (01) · **İŞLETİME TAŞINIR** | O-04 | `/Grants/Import` → `/isletim/katalog` | — |
| `Grants/Sources.cshtml` | Kaynak taraması | KALIR (01) · **İŞLETİME TAŞINIR** | O-05 | `/Grants/Sources` → `/isletim/katalog/kaynaklar` | Bildirim bağlantısı. Taranmış bağlantılar taşınmazsa yeniden taranır |
| `Grants/CreateModal.cshtml` | Çağrı oluşturma penceresi (yetim) | KALKAR (01) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `Grants/EditModal.cshtml` | Çağrı düzenleme penceresi (yetim) | KALKAR (01) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `Grants/StageTemplates.cshtml` | Aşama şablonları | **KARAR BEKLİYOR** | — | `/Grants/StageTemplates` → karara bağlı | 01 BELİRSİZ: altı sabit aşama karşısında şablonun işi karar ister. Veri taşınır (EK-B) |
| `Grants/BannerSettings.cshtml` | Çağrı ayrıntısındaki bant ayarı | BİRLEŞİR → ayarlar (01) · **İŞLETİME TAŞINIR** | README §5'te hedef tanımsız (HEDEF: O-04 ya da O-08) | `/Grants/BannerSettings` → `/isletim/katalog` | `Platform.Grants.DetailBannerVariant` ayarı |
| `Grants/FirmParameters.cshtml` | Firma parametre tanımları | KALIR; tek sayfa olabilir (01) · **İŞLETİME TAŞINIR** | README §5'te ayrı kimlik yok (HEDEF: O-04) | `/Grants/FirmParameters` → `/isletim/katalog` | Tanımlar tohumlu ama taşınır |
| `Grants/FirmParameterEdit.cshtml` | Firma parametresi düzenleme | KALIR; tek sayfa olabilir (01) · **İŞLETİME TAŞINIR** | README §5'te ayrı kimlik yok (HEDEF: O-04) | `/Grants/FirmParameterEdit` → `/isletim/katalog` | — |
| `Grants/TrainingData.cshtml` | Eğitim verisi | **KARAR BEKLİYOR** | — (olumlu karar: O-09) | `/Grants/TrainingData` → karara bağlı | 01 BELİRSİZ: hukuk ve KVKK kararı (KARAR K-27, K-13) |
| `Grants/Funnel.cshtml` | Dönüşüm hunisi (menüde "Raporlar") | KALIR (01) · **İŞLETİME TAŞINIR** | O-03 | `/Grants/Funnel` → `/isletim/dosyalar` | **ÇELİŞKİ:** mimari belge §9.3 "huni"yi ölü sayfalar arasında sayar, §4 ise O-03'e birleştirir. 01'e göre ölü olan `Pipeline`'dır |
| `Grants/LearningBoard.cshtml` | Öğrenme karnesi | BİRLEŞİR → Funnel (01) · **İŞLETİME TAŞINIR** | O-03 (HEDEF; yönetimi O-09) | `/Grants/LearningBoard` → `/isletim/dosyalar` | — |

### 2.4 Herkese açık (8)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Hibeler/Index.cshtml` | Herkese açık hibe kataloğu | KALIR (01) | G-01 | `/Hibeler` → **değişmez** | — |
| `Hibeler/Detay.cshtml` | Çağrı sayfası: uygunluk testi, talep formu | KALIR (01) | G-01 | `/Hibeler/{id}` → **değişmez** | Anonim talep: KVKK |
| `Hibeler/Randevu.cshtml` | Konuk görüşme randevusu | KALIR; belirteç anahtarı korunmalı (01) | G-01 | `/Hibeler/Randevu` → **değişmez** | `App_Data/DataProtection-Keys` taşınmazsa gönderilmiş bağlantılar ölür |
| `F/Index.cshtml` | Herkese açık form | KALIR; adres biçimi korunmalı (04) | G-03 | `/f/{slug}` (04: `?tenantId=` ile) → **değişmez** | Slug değişmez. Dosya ve imza alanı gerçek değil (KARAR K-26) |
| `Share/Index.cshtml` | Belge, rapor ve teslim paketi paylaşımı | KALIR (04) | G-02 | `/Share/{token}` → **değişmez** | Belirteç özeti aynı algoritmayla |
| `Paylasim/Index.cshtml` | Görev paylaşımı (misafir) | BİRLEŞİR → tek misafir kapısı; "eski adres yönlendirilmeli" (04) | G-02 | `/Paylasim/{token}` → **değişmez** (README §5) | **ÇELİŞKİ:** 04 sayfa tablosu yönlendirme ister; 04 §7, 10 §9.3 ve README adresin aynen yaşamasını ister. Birleşme iç yapıdadır, adres kalır |
| `Legal/Aydinlatma.cshtml` | Aydınlatma metni | KALIR; adres değişmesin (05) | README §5'te kimlik yok (herkese açık) | `/aydinlatma-metni` → **değişmez** | Protokol ve e-postalarda geçer |
| `Legal/Gizlilik.cshtml` | Gizlilik politikası | KALIR; adres değişmesin (05) | README §5'te kimlik yok (herkese açık) | `/gizlilik-politikasi` → **değişmez** | — |

### 2.5 Proje (9)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Projects/Index.cshtml` | Proje listesi | KALIR (02) | K-06 | `/Projects` → `/projeler` | `Platform.Projects.DefaultView`, `Platform.Projects.HiddenCategories` ayarları |
| `Projects/ProjectDetails.cshtml` | Proje ayrıntısı (12 görünüş) | KALIR, yeniden kurulur (02) | K-07 | `/Projects/ProjectDetails/{id}` → `/projeler/{id}` | Bildirim bağlantısı. Proje kimliği aynen |
| `Projects/Edit.cshtml` | Proje düzenleme sayfası | BİRLEŞİR → detayda yan panel (02) | K-07 | `/Projects/Edit` (parametre DOĞRULANMADI) → `/projeler/{id}` | — |
| `Projects/CreateModal.cshtml` | Proje oluşturma | KALIR, sadeleşir (02) | K-06 (`+ Yeni`) | yok (pencere; kendi adresi kullanılmaz) | Taslak tarayıcının yerel deposunda: taşınmaz (EK-C D25). Form para birimini TRY'ye sabitler |
| `Projects/ChangeStatusModal.cshtml` | Durum değiştirme | BİRLEŞİR → durum rozetinde (02) | K-07 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/BudgetSummaryModal.cshtml` | Bütçe özeti penceresi | KALKAR (02) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/IndicatorModal.cshtml` | Gösterge tanımı | BİRLEŞİR → satır içi (02) | K-07 (Rapor) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/IndicatorEntriesModal.cshtml` | Gösterge girişleri | BİRLEŞİR → satır açılımı (02) | K-07 (Rapor) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/AiTaskGeneratorModal.cshtml` | Yapay zekâ ile görev üretme (yetim) | KALKAR (02; 06 da KALKAR) | — | yok (pencere; kendi adresi kullanılmaz) | — |

### 2.6 Görev (7)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Tasks/Index.cshtml` | Görevler ve panolar | KALIR (02) | K-08 | `/Tasks` → `/gorevler`; `?view=kanban` ve `?drafts=` parametreleri karşılanır | `Platform.Shell.BoardTabs`, `Platform.Shell.KanbanView`, `Platform.Shell.SavedViews` (KARAR K-14) |
| `Tasks/Detail.cshtml` | Görev ayrıntısı | KALIR: kalıcı adres (02) | K-09 | `/Tasks/Detail/{id}` → `/gorevler/{id}` | Bildirim bağlantısı. GRV numarası ve kimlik aynen |
| `Tasks/CreateModal.cshtml` | Görev oluşturma | KALIR, sadeleşir (02) | K-08 (`+ Yeni`) | yok (pencere; kendi adresi kullanılmaz) | `Platform.TaskCreate.ShowInfoBanner` |
| `Tasks/EditModal.cshtml` | Eski görev düzenleme penceresi | KALKAR (02) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `Tasks/Drafts/ImportModal.cshtml` | Belgeden taslak görev çıkarma | KALIR, tek yapay zekâ girişi (02; 06 KALIR) | K-08 | yok (pencere; kendi adresi kullanılmaz) | Onaysız taslaklar: AiDraftTasks |
| `Tasks/Drafts/ReviewModal.cshtml` | Taslak görev inceleme | BİRLEŞİR → içe aktarma akışının 2. adımı (02) — **ÇELİŞKİ:** 06 KALIR, tek akış olur | K-08 | yok (pencere; kendi adresi kullanılmaz) | İki rapor aynı sonucu farklı sözcükle söyler |
| `Board/Index.cshtml` | Eski pano adresi | KALKAR; yönlendirme kuralı kalsın (02) | — | `/Board` → `/gorevler?view=kanban` (bugün `/Tasks?view=kanban`) | — |

### 2.7 Takvim (3)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Calendars/Index.cshtml` | Takvim | KALIR (02) | K-10 | `/Calendars` → `/takvim` | `Platform.Calendar.*` ayarları; dış takvim hesapları şifreli |
| `Calendars/Callback.cshtml` | Dış takvim yetkilendirme dönüş adresi | KALIR: adres sağlayıcıda kayıtlı (02) | README §5'te kimlik yok | `/Calendars/Callback` → **değişmez** | Google ve Outlook uygulama kaydında yazılı |
| `Calendars/SimulateAuth.cshtml` | Deneme yetkilendirme sayfası | KALKAR (02) | — | `/Calendars/SimulateAuth` → yönlendirme yok | Deneme hesapları ölçülür (EK-C Y21) |

### 2.8 Finans (29)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Finance/Index.cshtml` | Finans Merkezi (proje seçimli sekmeler) | BİRLEŞİR → Proje/Finans + Portföy (03) | K-07 (Finans); K-11 | `/Finance?projectId={id}` → `/projeler/{id}`, Finans sekmesi; parametresiz → `/finans`; `?tab=` değeri sekmeye eşlenir | Bildirim bağlantısı; varsayılan iğne `Apya.Finance.Hub` |
| `Finance/BudgetLineModal.cshtml` | Bütçe kalemi | KALIR (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/ContextWizardModal.cshtml` | Finans kurulum sihirbazı | BİRLEŞİR → proje kurulumu (03) | K-07 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/TrancheModal.cshtml` | Fon dilimi | KALIR (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | KARAR K-09 |
| `Finance/CollectionModal.cshtml` | Tahsilat | BİRLEŞİR → "Para geldi" (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | Kümülatif tutar, tek tarih |
| `Finance/DeductionModal.cshtml` | Kesinti | KALIR (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/RevisionModal.cshtml` | Bütçe revizyonu | KALIR (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/SupportRateModal.cshtml` | Destek oranı | BİRLEŞİR → proje finans ayarları (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/VatExemptionModal.cshtml` | KDV istisnası | BİRLEŞİR → proje finans ayarları (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/FxPolicyModal.cshtml` | Kur politikası | BİRLEŞİR → proje finans ayarları (03) | K-07 (Finans) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/IncomeDocumentModal.cshtml` | Gelir belgesi | BİRLEŞİR → gelir detayı (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Invoices/Index.cshtml` | Faturalar | BİRLEŞİR → Finans/Faturalar (03) | K-11 | `/Invoices` → `/finans` (fatura görünümü); `?invoiceId={id}` → `/finans/hareket/{id}` | Bildirim bağlantısı |
| `Invoices/CreateModal.cshtml` | Fatura oluşturma | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | Form para birimini TRY'ye sabitler |
| `Invoices/EditModal.cshtml` | Fatura düzenleme | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | Kalem kimlikleri her düzenlemede değişir |
| `Invoices/PaymentModal.cshtml` | Ödeme | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | Ödemede para birimi ve kur yok |
| `Invoices/CancelModal.cshtml` | Fatura iptali | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | Gerekçe `Notes` içine yazılır |
| `Invoices/Print.cshtml` | Fatura yazdırma | KALIR (03) | README §5'te ayrı kimlik yok (HEDEF: K-12 içinde) | `/Invoices/Print/{id}` → hedef adres tanımsız | — |
| `Expenses/Index.cshtml` | Giderler | BİRLEŞİR → Finans/Gelir-Gider (03) | K-11 | `/Expenses` → `/finans` | Listede proje ve kalem kolonu yok |
| `Expenses/Capture.cshtml` | Masraf yakalama (çevrimdışı kuyruklu) | KALIR (03) | K-12 | `/Expenses/Capture` → hedef adres tanımsız (HEDEF: `+ Yeni`) | Çevrimdışı kuyruk tarayıcıda: sunucudan görülmez (EK-C D20). Ana ekrana eklenmiş kısayollar bu adresi kullanır |
| `Expenses/CreateModal.cshtml` | Gider oluşturma | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Expenses/EditModal.cshtml` | Gider düzenleme | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Incomes/Index.cshtml` | Gelirler | BİRLEŞİR → Finans/Gelir-Gider (03) | K-11 | `/Incomes` → `/finans` | — |
| `Incomes/CreateModal.cshtml` | Gelir oluşturma | BİRLEŞİR → "Para geldi" (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Incomes/EditModal.cshtml` | Gelir düzenleme | KALIR (03) | K-12 | yok (pencere; kendi adresi kullanılmaz) | — |
| `ExchangeRates/Index.cshtml` | Kurlar | BİRLEŞİR → ayarlar; TCMB kuru platform verisi (03) · **İŞLETİME TAŞINIR** | README §5'te hedef tanımsız (HEDEF: O-08; KARAR K-11) | `/ExchangeRates` → hedef adres tanımsız | Aynı kur her kuruma kopyalanmış |
| `ExchangeRates/CreateModal.cshtml` | Kur girişi | KALIR (03) | HEDEF: O-08 | yok (pencere; kendi adresi kullanılmaz) | Elle girilen kurlar korunur |
| `ExchangeRates/EditModal.cshtml` | Kur düzenleme | BİRLEŞİR → CreateModal (03) | HEDEF: O-08 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Reports/Index.cshtml` | Eski raporlar sayfası (yetim; `/Dashboard`'a kalıcı yönlendirir) | KALKAR (03) | — | `/Reports` → `/` | — |
| `Reports/ProjectBudget.cshtml` | Eski proje bütçe raporu (`/Finance?tab=kalemler`'e yönlendirir) | KALKAR (03) | — | `/Reports/ProjectBudget` → `/projeler/{id}`, Finans sekmesi (proje parametresi varsa); yoksa `/finans` | Saklı bildirim bağlantıları için adres eşlemesi gerekir (03) |

### 2.9 Belge (10)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Documents/Index.cshtml` | Dokümanlar | KALIR (04) | K-13 | `/Documents` → `/belgeler`; `?folder={id}` klasör süzgeci olarak taşınır | Bildirim bağlantısı. `Platform.Documents.SetupCompleted`, `Platform.Documents.SetupSchema` |
| `Documents/Upload.cshtml` | Belge yükleme | BİRLEŞİR → Documents (04) | K-13 | `/Documents/Upload` → `/belgeler` | — |
| `Documents/Scope.cshtml` | Proje belge kapsamı | BİRLEŞİR → Proje "Belgeler" sekmesi (04) | K-07 (Belgeler) | `/Documents/Scope` → `/projeler/{id}`, Belgeler sekmesi (proje parametresi DOĞRULANMADI) | — |
| `Documents/Timeline.cshtml` | Zaman çizelgesi ve riskler | BİRLEŞİR → Proje (04) | K-07 | `/Documents/Timeline` → `/projeler/{id}` | — |
| `Documents/Matching.cshtml` | Belge–gider eşleştirme | BİRLEŞİR → Gider ekranı (04) | K-11; K-12 | `/Documents/Matching` → `/finans` | — |
| `Documents/ReportBuilder.cshtml` | Rapor oluşturucu | BİRLEŞİR → Rapor/teslim akışı (04) | K-07 (Rapor) | `/Documents/ReportBuilder` → `/projeler/{id}`, Rapor sekmesi | — |
| `Documents/Deliveries.cshtml` | Teslim paketleri | BİRLEŞİR → Rapor/teslim akışı (04) | K-07 (Rapor) | `/Documents/Deliveries` → `/projeler/{id}`, Rapor sekmesi | Üretilmiş paket dosyaları diskte |
| `Documents/Admin.cshtml` | Belge yönetimi (yetim görünüyor) | BİRLEŞİR → Ayarlar; tür şeması ve alan izni kalır, kural ve entegrasyon kalkar (04) | README §5'te hedef tanımsız (HEDEF: K-22) | `/Documents/Admin` → `/ayarlar/baglantilar` | Kural motoru ve entegrasyon tabloları EK-B §14 #9 |
| `Documents/CreateModal.cshtml` | Klasör oluşturma | BİRLEŞİR → satır içi klasör adı (04) | K-13 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Documents/EditModal.cshtml` | Klasör düzenleme (yetim) | KALKAR (04) | — | yok (pencere; kendi adresi kullanılmaz) | — |

### 2.10 Form (6)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `DynamicAssets/Index.cshtml` | Formlar | KALIR (04) | K-15 | `/DynamicAssets` → `/belgeler/formlar` | — |
| `DynamicAssets/Builder.cshtml` | Form tasarımcısı | KALIR (04) | K-15 | `/DynamicAssets/Builder` (parametre DOĞRULANMADI) → `/belgeler/formlar` | Blok kimlikleri aynen. Yapay zekâ bağlama ve akış ayarları buraya birleşir (06) |
| `DynamicAssets/Responses.cshtml` | Form yanıtları | BİRLEŞİR → form detayının sekmesi (04) | K-15 | `/DynamicAssets/Responses` → `/belgeler/formlar` | Değerlendirme sonuçları buraya birleşir (06) |
| `DynamicAssets/Webhooks/Index.cshtml` | Webhook abonelikleri | BİRLEŞİR → Ayarlar › Entegrasyonlar (04) | K-22 | `/DynamicAssets/Webhooks` → `/ayarlar/baglantilar` | `Secret` düz metin şüphesi |
| `DynamicAssets/Webhooks/CreateModal.cshtml` | Webhook oluşturma | BİRLEŞİR → aynı yer (04) | K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `DynamicAssets/Webhooks/EditModal.cshtml` | Webhook düzenleme | BİRLEŞİR → aynı yer (04) | K-22 | yok (pencere; kendi adresi kullanılmaz) | — |

### 2.11 Aktarım (17)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Grants/CallImportModal.cshtml` | Çağrı içe aktarma | BİRLEŞİR → İçe/Dışa Aktarma (01) | HEDEF: O-08 (veri aktarımı) | yok (pencere; kendi adresi kullanılmaz) | — |
| `Grants/ProgramImportModal.cshtml` | Program içe aktarma | BİRLEŞİR → İçe/Dışa Aktarma (01) | HEDEF: O-08 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Grants/FirmDataImportModal.cshtml` | Firma verisi içe aktarma | BİRLEŞİR → İçe/Dışa Aktarma (01) | HEDEF: O-08 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/ImportModal.cshtml` | Proje içe aktarma | BİRLEŞİR → aktarım merkezi (02) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Projects/FullImportModal.cshtml` | Proje tam parametreli aktarma | BİRLEŞİR → aktarım merkezi (02) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Tasks/ImportModal.cshtml` | Görev içe aktarma | BİRLEŞİR → aktarım merkezi (02) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Tasks/FullImportModal.cshtml` | Görev tam parametreli aktarma | BİRLEŞİR → aktarım merkezi (02) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Finance/BudgetLineImportModal.cshtml` | Bütçe kalemi içe aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Invoices/ImportModal.cshtml` | Fatura içe aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | Herhangi üç harfli para birimini kabul eder |
| `Invoices/FullImportModal.cshtml` | Fatura tam parametreli aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Expenses/ImportModal.cshtml` | Gider içe aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Expenses/FullImportModal.cshtml` | Gider tam parametreli aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Incomes/ImportModal.cshtml` | Gelir içe aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Incomes/FullImportModal.cshtml` | Gelir tam parametreli aktarma | BİRLEŞİR → ortak aktarım (03) | HEDEF: K-22 | yok (pencere; kendi adresi kullanılmaz) | — |
| `ExchangeRates/ImportModal.cshtml` | Kur içe aktarma | KALKAR (03) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `DataTransfer/Index.cshtml` | Veri aktarım merkezi | BİRLEŞİR → Ayarlar (host) (04) · **İŞLETİME TAŞINIR** | O-08 | `/DataTransfer` → `/isletim/sistem` | Uygulamanın dışa/içe aktarması veri taşıma aracı **değildir** (04 §0 #1). `Platform.DataTransfer.EnforcePermissions` |
| `DataTransfer/TemplateModal.cshtml` | Aktarım şablonu | **KARAR BEKLİYOR** | — | yok (pencere; kendi adresi kullanılmaz) | 04 BELİRSİZ: AppDataTransferTemplates kullanımı ölçülmeden karar verilmemeli (EK-C S41) |

### 2.12 Kimlik ve hesap (11)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Account/Login.cshtml` | Giriş | KALIR (05) | K-24 | `/Account/Login` → **değişmez** | Parola özeti ve kırpma kuralı korunur; kesimde herkes yeniden girer (KARAR K-15) |
| `Account/ForgotPassword.cshtml` | Şifremi unuttum | KALIR (05) | K-24 | `/Account/ForgotPassword` → **değişmez** | — |
| `Account/PasswordResetLinkSent.cshtml` | Sıfırlama bağlantısı gönderildi | BİRLEŞİR → ForgotPassword (05) | K-24 | `/Account/PasswordResetLinkSent` → `/Account/ForgotPassword` | — |
| `Account/ResetPassword.cshtml` | Parola sıfırlama | KALIR (05) | K-24 | `/Account/ResetPassword` → **değişmez** | E-postayla gönderilmiş bağlantılar; belirteç biçimi korunmazsa bekleyen bağlantılar ölür |
| `Account/Register.cshtml` | Kayıt (yetim) | KALKAR (05) | — | `/Account/Register` → `/Account/RegistrationRequest` | Yönlendirme hedefi bu ekin önerisidir (HEDEF) |
| `Account/RegistrationRequest.cshtml` | Kayıt talebi | KALIR (05) | K-24 | `/Account/RegistrationRequest` → **değişmez** | IP ve tarayıcı bilgisi saklanır |
| `Account/RegistrationRequestSent.cshtml` | Talep alındı | BİRLEŞİR → RegistrationRequest (05) | K-24 | `/Account/RegistrationRequestSent` → `/Account/RegistrationRequest` | — |
| `Account/Protokol.cshtml` | Hizmet protokolü onayı | KALIR (05) | K-24 | `/Account/Protokol` → **değişmez** | Davet belirteci özeti aynen; protokol metni bayt bayt korunur |
| `Account/ProtokolTamam.cshtml` | Protokol tamamlandı | BİRLEŞİR → Protokol (05) | K-24 | `/Account/ProtokolTamam` → `/Account/Protokol` | — |
| `Account/AccessDenied.cshtml` | Erişim reddedildi (hesap) | BİRLEŞİR → `AccessDenied/Index` (05) | K-24 | `/Account/AccessDenied` → `/AccessDenied` | — |
| `AccessDenied/Index.cshtml` | Erişim reddedildi | KALIR (05) | README §5'te ayrı kimlik yok (HEDEF: kabuk) | `/AccessDenied` → hedef adres tanımsız | — |

### 2.13 Kiracı ve abonelik (9)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `TenantManagement/Tenants/Index.cshtml` | Kurum (kiracı) listesi | KALIR; müşteri detay sayfası gerekir (05) · **İŞLETİME TAŞINIR** | O-02 | `/TenantManagement/Tenants` → `/isletim/kurumlar` | Silinmiş kurumlar: KARAR K-06 |
| `TenantManagement/Tenants/CreateModal.cshtml` | Kurum oluşturma | KALIR (05) · **İŞLETİME TAŞINIR** | O-02 | yok (pencere; kendi adresi kullanılmaz) | — |
| `TenantManagement/Tenants/EditModal.cshtml` | Kurum düzenleme | BİRLEŞİR → müşteri detayı (05) · **İŞLETİME TAŞINIR** | O-02 | yok (pencere; kendi adresi kullanılmaz) | — |
| `TenantManagement/Tenants/SetPasswordModal.cshtml` | Kurum yöneticisine parola atama | KALKAR; yerine sıfırlama bağlantısı (05) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `PackageManagement/Index.cshtml` | Paket yönetimi | KALIR; ayrı izin (05) · **İŞLETİME TAŞINIR** | O-06 | `/PackageManagement` → `/isletim/faturalama` | Paket verisi tohumlu ama taşınır |
| `Subscription/Index.cshtml` | Abonelik ve kilitli özellikler | KALIR (05) | K-20 | `/Subscription` → `/ayarlar/paket` | Bildirim bağlantısı |
| `Subscription/ReadOnly.cshtml` | Salt okunur kip bilgisi | BİRLEŞİR → kabuk bandı / pencere (05) | K-20 (HEDEF: kabuk bandı) | `/Subscription/ReadOnly` → `/ayarlar/paket` | — |
| `Admin/RegistrationRequests/Index.cshtml` | Kayıt talepleri | KALIR (05) · **İŞLETİME TAŞINIR** | O-02 | `/Admin/RegistrationRequests` → `/isletim/kurumlar`; `?Status=New` süzgeci karşılanır | Bildirim bağlantısı |
| `Admin/Billing/Index.cshtml` | Abonelik faturaları ve ödemeler | KALIR (05) · **İŞLETİME TAŞINIR** | O-06 | `/Admin/Billing` → `/isletim/faturalama` | Numara yıl içi sayımdan; fatura ve dekont dosyaları diskte |

### 2.14 Yapay zekâ (23)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `AiCenter/Dashboard/Index.cshtml` | AI Merkezi özeti | BİRLEŞİR → tek "AI Yönetimi" ekranı (06) · **İŞLETİME TAŞINIR** | O-09 | `/AiCenter/Dashboard` → `/isletim/yapay-zeka` | KARAR K-22: AI Merkezi kurum menüsünden kalkar |
| `AiCenter/Reports/Index.cshtml` | AI raporları | KALKAR (06) | — | `/AiCenter/Reports` → `/isletim/yapay-zeka` | — |
| `AiCenter/UsageLogs/Index.cshtml` | Kullanım günlüğü | BİRLEŞİR → AI Yönetimi / Kullanım (06) · **İŞLETİME TAŞINIR** | O-09 | `/AiCenter/UsageLogs` → `/isletim/yapay-zeka` | İz metinleri: KARAR K-13 |
| `AiCenter/Providers/Index.cshtml` | Sağlayıcılar | KALIR, yalnız host (06) · **İŞLETİME TAŞINIR** | O-09 | `/AiCenter/Providers` → `/isletim/yapay-zeka` | Anahtar şifreli (KARAR K-05); kiracı kaydı çalışmada kullanılmıyor |
| `AiCenter/Providers/CreateModal.cshtml` | Sağlayıcı ekleme | BİRLEŞİR → tek düzenleme penceresi (06) · **İŞLETİME TAŞINIR** | O-09 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Providers/EditModal.cshtml` | Sağlayıcı düzenleme | BİRLEŞİR → tek düzenleme penceresi (06) · **İŞLETİME TAŞINIR** | O-09 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Prompts/Index.cshtml` | İstemler | KALIR, yalnız host (06) · **İŞLETİME TAŞINIR** | O-09 | `/AiCenter/Prompts` → `/isletim/yapay-zeka` | — |
| `AiCenter/Prompts/CreateModal.cshtml` | İstem ekleme | BİRLEŞİR → istem detayı (06) · **İŞLETİME TAŞINIR** | O-09 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Prompts/EditModal.cshtml` | İstem düzenleme | BİRLEŞİR → istem detayı (06) · **İŞLETİME TAŞINIR** | O-09 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Prompts/Versions.cshtml` | İstem sürümleri | KALIR (istem detayı olur) (06) · **İŞLETİME TAŞINIR** | O-09 | `/AiCenter/Prompts/Versions` → `/isletim/yapay-zeka` | İstem başına tek yayımlı sürüm (EK-C S42) |
| `AiCenter/PromptCategories/Index.cshtml` | İstem kategorileri | KALKAR (06) | — | `/AiCenter/PromptCategories` → `/isletim/yapay-zeka` | Kategori verisi EK-B'de TAŞI |
| `AiCenter/PromptCategories/CreateModal.cshtml` | Kategori ekleme | KALKAR (06) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/PromptCategories/EditModal.cshtml` | Kategori düzenleme | KALKAR (06) | — | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Bindings/Index.cshtml` | Form bağlamaları | BİRLEŞİR → form tasarımcısı (06) | K-15 | `/AiCenter/Bindings` → `/belgeler/formlar` | — |
| `AiCenter/Bindings/CreateModal.cshtml` | Bağlama ekleme | BİRLEŞİR → form ayarı (06) | K-15 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Bindings/EditModal.cshtml` | Bağlama düzenleme | BİRLEŞİR → form ayarı (06) | K-15 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Evaluations/Index.cshtml` | Değerlendirmeler | BİRLEŞİR → form yanıtları (06) | K-15 | `/AiCenter/Evaluations` → `/belgeler/formlar` | Bildirim bağlantısı |
| `AiCenter/Evaluations/DetailModal.cshtml` | Değerlendirme ayrıntısı | BİRLEŞİR → yanıt detayı (06) | K-15 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Workflows/Index.cshtml` | İş akışları | BİRLEŞİR → form ayarı (06) | K-15 | `/AiCenter/Workflows` → `/belgeler/formlar` | — |
| `AiCenter/Workflows/CreateModal.cshtml` | Akış ekleme | BİRLEŞİR (06) | K-15 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Workflows/EditModal.cshtml` | Akış düzenleme | BİRLEŞİR (06) | K-15 | yok (pencere; kendi adresi kullanılmaz) | — |
| `AiCenter/Workflows/Rules.cshtml` | Akış kuralları | BİRLEŞİR (06) | K-15 | `/AiCenter/Workflows/Rules` → `/belgeler/formlar` | Eylem verisinde gömülü kullanıcı kimliği ve adres |
| `TenantManagement/AiSettings/Index.cshtml` | Kurum yapay zekâ ayarları ve kotası | BİRLEŞİR → Ayarlar (05) / kurum detayında "Yapay zekâ" sekmesi (06) · **İŞLETİME TAŞINIR** | O-02 (kurum kartı); kurum tarafı K-23 | `/TenantManagement/AiSettings` → `/isletim/kurumlar` | **ÇELİŞKİ (hedef):** iki rapor aynı kaderi farklı hedefle verir. Kota sayacı kesim anındaki değeriyle taşınır |

### 2.15 Bildirim (3)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Notifications/Index.cshtml` | Bildirimler ve tercihler | KALIR — rapordaki söz: "Koru, böl": gelen kutusu burada, tercihler kullanıcı ayarlarında (10) | K-16; tercihler K-21 | `/Notifications` → `/gelen-kutusu` | Okunmamış sayısı kullanıcı başına eşit kalmalı; saat tabanı karışık |
| `Notifications/Templates.cshtml` | Bildirim şablonları | BİRLEŞİR — rapordaki söz: "Birleştir" (10) · **İŞLETİME TAŞINIR** | O-04 ve O-07 (mimari belge §2.1) | `/Notifications/Templates` → `/isletim/yayinlar` | Host şablonlarında yinelenen olabilir (EK-C S39) |
| `Grants/NotificationTemplates.cshtml` | Hibe bildirim şablonları | BİRLEŞİR → tek Bildirim şablonları, Hibe bir sekme (10; 01 de BİRLEŞİR) · **İŞLETİME TAŞINIR** | O-04 ve O-07 (mimari belge §2.1) | `/Grants/NotificationTemplates` → `/isletim/katalog` | Yönlendirme hedefi bu ekin seçimidir (HEDEF) |

### 2.16 Yönetim ve sistem (13)

| Bugünkü sayfa (yol) | Bugünkü işlev | Kader | Hedef ekran | Eski adres → yeni adres | Not |
|---|---|---|---|---|---|
| `Admin/Consent/Index.cshtml` | Rıza kayıtları | **KARAR BEKLİYOR** | — (HEDEF: O-08) | `/Admin/Consent` → karara bağlı | 05 BELİRSİZ. Rıza verisi her durumda bire bir taşınır |
| `Admin/Feedback/Index.cshtml` | Geri bildirim yönetimi | KALIR (05) · **İŞLETİME TAŞINIR** | O-08 | `/Admin/Feedback` → `/isletim/sistem`; `?open={id}` karşılanır | Bildirim bağlantısı |
| `Admin/Feedback/Analytics.cshtml` | Geri bildirim analizi | BİRLEŞİR → Feedback listesi (05) · **İŞLETİME TAŞINIR** | O-08 | `/Admin/Feedback/Analytics` → `/isletim/sistem` | — |
| `Admin/Feedback/Settings.cshtml` | Geri bildirim ayarları | BİRLEŞİR → host ayarları (05) · **İŞLETİME TAŞINIR** | O-08 | `/Admin/Feedback/Settings` → `/isletim/sistem` | `Platform.Feedback.*` |
| `Admin/Feedback/DetailModal.cshtml` | Geri bildirim ayrıntısı | KALIR (05) · **İŞLETİME TAŞINIR** | O-08 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Admin/Feedback/BulkPromptModal.cshtml` | Toplu istem üretme | **KARAR BEKLİYOR** | — | yok (pencere; kendi adresi kullanılmaz) | 05 BELİRSİZ: geliştirici aracı |
| `Admin/IssueTasks/CreateTaskModal.cshtml` | Sorundan görev açma | KALIR (05) · **İŞLETİME TAŞINIR** | O-08 | yok (pencere; kendi adresi kullanılmaz) | `Platform.IssueTasks.*` |
| `Admin/LoginScreen/Index.cshtml` | Giriş ekranı ayarı | KALKAR (05) | — | `/Admin/LoginScreen` → yönlendirme yok | `Platform.Account.*` ayarlarının akıbeti DOĞRULANMADI |
| `Admin/Macros/Index.cshtml` | Makro yönetimi | BİRLEŞİR → host ayarları (05) · **İŞLETİME TAŞINIR** | O-08 (05'e göre) | `/Admin/Macros` → `/isletim/sistem` | **ÇELİŞKİ:** mimari belge "makro yönetimi kalkar" der (KARAR K-21) |
| `Admin/ReleaseNotes/Index.cshtml` | Sürüm notu yayınlama | KALIR; içerik veritabanına alınmalı (05) · **İŞLETİME TAŞINIR** | O-07 | `/Admin/ReleaseNotes` → `/isletim/yayinlar` | Onay durumu taşınmazsa bütün notlar yayınlanır |
| `Admin/SystemHealth/Index.cshtml` | Sistem sağlığı | KALIR (05) · **İŞLETİME TAŞINIR** | O-08 | `/Admin/SystemHealth` → `/isletim/sistem` | — |
| `Admin/SystemHealth/ClientErrorDetailModal.cshtml` | İstemci hatası ayrıntısı | BİRLEŞİR → ortak hata detayı (05) · **İŞLETİME TAŞINIR** | O-08 | yok (pencere; kendi adresi kullanılmaz) | — |
| `Admin/SystemHealth/ServerErrorDetailModal.cshtml` | Sunucu hatası ayrıntısı | BİRLEŞİR → ortak hata detayı (05) · **İŞLETİME TAŞINIR** | O-08 | yok (pencere; kendi adresi kullanılmaz) | — |

---

## 3. Sayfa olmayan dosyalar (84)

### 3.1 Raporların kader verdiği parçalar (18)

| Dosya | Bugünkü işlev | Kader (rapor) | Hedef |
|---|---|---|---|
| `Projects/_ProjectFinancePanel.cshtml` | Proje finans paneli | BİRLEŞİR → Finans'ın proje süzgeçli görünümü (02) | K-07 (Finans) |
| `Projects/_ProjectIndicatorsPanel.cshtml` | Proje gösterge paneli | BİRLEŞİR → proje "Rapor" sekmesi (02) | K-07 (Rapor) |
| `Grants/_GrantPlan.cshtml` | Sözleşmeden plan önerisi | KALIR; "en iyi örnek" (06) | K-05 (Proje planı) |
| `Shared/_ApyaIcons.cshtml` | Simge kümesi | KALIR (kabuk) (08) | kabuk |
| `Shared/_ApyaLockup.cshtml` | Logo | KALIR → React (08) | kabuk |
| `Shared/_ApyaThemeBootstrap.cshtml` | Tema önyükleme | KALKAR (08) | — |
| `Shared/_EmptyState.cshtml` | Boş durum | BİRLEŞİR → React EmptyState (08) | ortak bileşen |
| `Shared/_KpiCard.cshtml` | Gösterge kartı | BİRLEŞİR → StatCard (08) | ortak bileşen |
| `Shared/_ExcelImportModal.cshtml` | Excel içe aktarma | BİRLEŞİR → tek içe aktarma sihirbazı (08) | K-22 / O-08 (HEDEF) |
| `Shared/_FeedbackLink.cshtml` | Geri bildirim bağlantısı | KALKAR (08) | — |
| `Shared/_FinanceDocumentField.cshtml` | Finans belge alanı | BİRLEŞİR → ortak dosya alanı (08) | ortak bileşen |
| `Shared/_IssueTaskLinkBadge.cshtml` | Sorun–görev rozeti | KALIR (host) (08) | O-08 |
| `Shared/_KanbanBoard.cshtml` | Pano | BİRLEŞİR → tek Board (08) | K-08 |
| `Shared/_KanbanColumnTools.cshtml` | Pano kolon araçları | BİRLEŞİR → tek Board (08) | K-08 |
| `Shared/_ProjectBudgetKpis.cshtml` | Proje bütçe göstergeleri | BİRLEŞİR → StatCard (08) | K-07 (Finans) |
| `Shared/_ProjectMoneyLinks.cshtml` | Proje para bağlantıları | **KARAR BEKLİYOR** (08 BELİRSİZ) | — |
| `Shared/_TaskDetailIsland.cshtml` | Görev ayrıntısı adası | KALKAR (08) | — |
| `Shared/_TaskShortcutsModal.cshtml` | Görev kısayolları | BİRLEŞİR (08) | K-08 |

### 3.2 Kabuk bileşenleri (15 dosya, 14 bileşen)

08 bunlara tek tek kader sözcüğü vermez; topluca "hepsi kabuğun yeniden yazımında React'e taşınır" der. Kader sütunu bu yüzden yoktur.

| Bileşen (`Shared/Components/…`) | Taşınacak kullanıcı verisi |
|---|---|
| `ApyaThemeHead/Default` | — |
| `AssistantToggle/Default` | — |
| `CommandPaletteToggle/Default` | — (hedefte K-17 Arama) |
| `CookieNotice/Default` | `Platform.CookieNotice.Acknowledged`; rıza kaydı |
| `DensityToggle/Default` | Tarayıcı tercihi (DOĞRULANMADI) |
| `FeedbackWidget/Default`, `FeedbackWidget/Empty` | — |
| `ImpersonationAlert/Default` | — |
| `NotificationBell/Default` | 10: "Koru" (zil kutusu); hedefte K-16 |
| `ProductTour/Default` | `Platform.Tour.Completed` |
| `ReadOnlyBanner/Default` | — (`Subscription/ReadOnly` buraya birleşir) |
| `ReleaseNotes/Default` | `Platform.ReleaseNotes.LastSeenVersion` |
| `SidebarMode/Default` | Tarayıcı tercihi (DOĞRULANMADI) |
| `TenantBadge/Default` | — |
| `ThemeToggle/Default` | Tarayıcı tercihi (DOĞRULANMADI) |

### 3.3 Raporlarda yok (51 parça ve yerleşim dosyası)

Bunlar bir sayfanın içinde çizilen parçalardır; kaderleri **ait oldukları sayfanınkidir** ama hiçbir rapor adlarıyla anmamıştır. Kader uydurulmadı.

| Klasör | Adet | Dosyalar | Ait olduğu sayfa (§2) |
|---|---|---|---|
| `Account/` | 3 | `_ApyaAccountLayout`, `_RevealIcon`, `_SocialProviderIcon` | Kimlik ve hesap sayfaları |
| `Admin/SystemHealth/` | 3 | `_IssueDetail`, `_IssueList`, `_NotificationChannels` | `Admin/SystemHealth/Index` |
| `CompanyProfile/` | 1 | `_GrantProfileEditor` | `CompanyProfile/Index` |
| `Finance/` | 11 | `_PanelBudgetLines`, `_PanelDocuments`, `_PanelDonor`, `_PanelFxBridge`, `_PanelInvoices`, `_PanelLedger`, `_PanelMatrix`, `_PanelOverview`, `_PanelPortfolio`, `_PanelTranches`, `_TabStrip` | `Finance/Index` |
| `Grants/` | 28 | `_ApplicationTabs`, `_CallModal`, `_CallTabs`, `_GrantContract`, `_GrantDecisionModal`, `_GrantFileHeader`, `_GrantFileIdea`, `_GrantFileList`, `_GrantFileMeeting`, `_GrantFileRecord`, `_GrantFileSummary`, `_GrantFileTabs`, `_GrantIssuerForm`, `_GrantMeetingModal`, `_GrantProgramDocuments`, `_GrantProgramFiles`, `_GrantProgramGaps`, `_GrantProgramHistory`, `_GrantProgramTable`, `_GrantProgramTasks`, `_GrantReportRules`, `_GrantSystems`, `_IdeaQuestions`, `_MyGrantTabs`, `_ProvinceList`, `_ReportTabs`, `_RequestTabs`, `_StatusMap` | Hibe sayfaları (01 §8 yalnız `_ApplicationTabs` için "ölü" der; sayfa tablosunda yoktur) |
| `Hibeler/` | 1 | `_PublicLayout` | Herkese açık hibe sayfaları |
| `Legal/` | 1 | `_LegalLayout` | Yasal metin sayfaları |
| `Macros/` | 1 | `_MacroCard` | `Macros/Index` |
| `Paylasim/` | 1 | `_Node` | `Paylasim/Index` |
| `Settings/` | 1 | `_SettingsAdminLink` | `Settings/Index` |

### 3.4 Çerçeve paketinden gelen ekranlar (depoda dosyası yok)

Bu ekranlar ABP paketlerinin içindedir; `P/` altında dosyaları olmadığı için 201 sayısına dahil değildir. 05 bunlara kader sözcüğü vermez, "yeniden yazılması gereken" der: **KARAR BEKLİYOR değil, zorunlu yeniden yazım.**

| Ekran | Hedef (HEDEF) |
|---|---|
| Kullanıcılar (`/Identity/Users`) ve pencereleri | K-19 |
| Roller (`/Identity/Roles`) ve izin penceresi | K-19 |
| Ayar yönetimi (`/SettingManagement`) | K-18 … K-23; host için O-08 |
| Özellik yönetimi penceresi (paket ve kurum özellikleri) | O-02, O-06 |
| Profil ve parola değiştirme | Profil menüsü (README §5'te kimlik yok) |
| Çıkış | K-24 |

Adresler çerçevenin varsayılanıdır: **DOĞRULANMADI**.

---

## 4. Kalıcı yönlendirme tablosu

Eski adres kalıbı → yeni adres kalıbı. Bildirimlerde, e-postalarda, yer imlerinde ve ana ekrana eklenmiş kısayollarda yaşayan adresler içindir. Bildirim bağlantıları saklanmaz, tür ve kayıt kimliğinden üretilir (10 §1.7); bu yüzden eski bildirimler yeni üreticiyle kendiliğinden yeni adrese gider, ama **gönderilmiş e-postalardaki** ve anlık bildirimlerdeki (yaşam süresi 1–3 gün) adresler yönlendirme ister.

**Kimlik kuralı:** bütün GUID'ler korunduğu için (README §4 madde 9) kimlik parametresi **aynen** taşınır. Tek istisna hibe dosyasıdır: dosya kimliği başvuru kimliğidir; başvurusu olmayan ilgide ilgi kimliğidir; ikisi de varsa eski ilgi kimliği eşleme tablosundan dosya kimliğine çevrilir (01 §9.1).

| # | Eski adres kalıbı | Yeni adres kalıbı | Kimlik nasıl taşınır |
|---|---|---|---|
| 1 | `/Makro` | `/` | — |
| 2 | `/Dashboard` | `/` | — |
| 3 | `/Grants/Today` | `/` (danışman: `/isletim`) | — |
| 4 | `/Reports` | `/` | — |
| 5 | `/Macros/News`, `/ReleaseNotes`, `/Notifications` | `/gelen-kutusu` | — |
| 6 | `/Grants`, `/Grants/Catalog` | `/hibe/kesfet` | — |
| 7 | `/Grants/Detail?id={id}` | `/hibe/cagri/{id}` | Çağrı kimliği aynen; sorgu parametresinden yola |
| 8 | `/Grants/MyApplications`, `/Grants/Journey`, `/Grants/Idea` | `/hibe/dosyalar` | — |
| 9 | `/Grants/File?id={id}` | `/hibe/dosyalar/{id}` | Başvuru kimliği aynen |
| 10 | `/Grants/File?id={id}&section={x}` | `/hibe/dosyalar/{id}` + sekme | `section` değeri sekmeye eşlenir (eşleme tablosu yazılacak) |
| 11 | `/Grants/File?interestId={x}` | `/hibe/dosyalar/{id}` | İlgi kimliği → eşleme tablosu → dosya kimliği |
| 12 | `/Grants/{Documents, Wizard, Appeal, Implementation}?id={id}` | `/hibe/dosyalar/{id}` + ilgili sekme (Belgeler · Başvuru ve karar · Başvuru ve karar · Raporlar) | Başvuru kimliği aynen |
| 13 | `/Grants/DetailHost?id={id}`, `/Grants/Convert?id={id}` | `/hibe/dosyalar/{id}` | Başvuru kimliği aynen |
| 14 | `/Grants/InterestReview?id={x}` | `/hibe/dosyalar/{id}` | İlgi kimliği → eşleme tablosu (parametre adı DOĞRULANMADI) |
| 15 | `/Grants/Invitation?id={id}` | Adres yaşar; dosyaya ya da çağrıya yönlendirir | Davet kimliği aynen |
| 16 | `/Grants/{Applications, Requests, Interests, Pipeline, Leads, Funnel, LearningBoard}` | `/isletim/dosyalar` | — |
| 17 | `/Grants/Ideas?open={id}` | `/isletim/dosyalar` (ilgili dosya açık) | İlgi kimliği → dosya kimliği |
| 18 | `/Grants/{Programs, Program, Parameters, ParameterCriteria, MatchWeights, Issuer, History, Import, Dispatch, FirmParameters, FirmParameterEdit, BannerSettings, NotificationTemplates}` | `/isletim/katalog` | Program kimliği aynen (alt adres tanımsız) |
| 19 | `/Grants/Sources` | `/isletim/katalog/kaynaklar` | — |
| 20 | `/CompanyProfile`, `/CompanyProfile/Data`, `/CompanyProfile/DataImport` | `/ayarlar/kurum` | — |
| 21 | `/Projects` | `/projeler` | — |
| 22 | `/Projects/ProjectDetails/{id}` | `/projeler/{id}` | Proje kimliği aynen |
| 23 | `/Tasks` (`?view=kanban`, `?drafts=`) | `/gorevler` | Parametreler karşılanır |
| 24 | `/Tasks/Detail/{id}` | `/gorevler/{id}` | Görev kimliği aynen |
| 25 | `/Board` | `/gorevler?view=kanban` | — |
| 26 | `/Calendars` | `/takvim` | — |
| 27 | `/Finance?projectId={id}` | `/projeler/{id}` + Finans sekmesi | Proje kimliği aynen |
| 28 | `/Finance`, `/Finance?tab=kalemler`, `/Reports/ProjectBudget` | `/finans` (proje parametresi varsa #27) | `tab` değeri sekmeye eşlenir |
| 29 | `/Invoices?invoiceId={id}` | `/finans/hareket/{id}` | Fatura kimliği aynen |
| 30 | `/Invoices`, `/Expenses`, `/Incomes` | `/finans` | — |
| 31 | `/Documents?folder={id}` | `/belgeler` (klasör süzgeci) | Klasör kimliği aynen |
| 32 | `/Documents/{Scope, Timeline, ReportBuilder, Deliveries}` | `/projeler/{id}` + ilgili sekme | Proje parametresi DOĞRULANMADI |
| 33 | `/Documents/Upload`, `/Documents/Matching` | `/belgeler`, `/finans` | — |
| 34 | `/DynamicAssets`, `/DynamicAssets/Responses`, `/AiCenter/{Bindings, Evaluations, Workflows}` | `/belgeler/formlar` | Form kimliği parametresi DOĞRULANMADI |
| 35 | `/DynamicAssets/Webhooks`, `/Documents/Admin` | `/ayarlar/baglantilar` | — |
| 36 | `/Settings`, `/Settings/Menu` | `/ayarlar/kurum` | — |
| 37 | `/Subscription`, `/Subscription/ReadOnly` | `/ayarlar/paket` | — |
| 38 | `/AiCenter/{Dashboard, Reports, UsageLogs, Providers, Prompts, PromptCategories}` | `/isletim/yapay-zeka` | — |
| 39 | `/TenantManagement/Tenants`, `/TenantManagement/AiSettings`, `/Admin/RegistrationRequests?Status=New` | `/isletim/kurumlar` | Süzgeç karşılanır |
| 40 | `/PackageManagement`, `/Admin/Billing` | `/isletim/faturalama` | — |
| 41 | `/Admin/ReleaseNotes`, `/Notifications/Templates` | `/isletim/yayinlar` | — |
| 42 | `/Admin/Feedback?open={id}`, `/Admin/SystemHealth`, `/Admin/Macros`, `/DataTransfer` | `/isletim/sistem` | Geri bildirim kimliği aynen |
| 43 | `/Account/Register`, `/Account/RegistrationRequestSent` | `/Account/RegistrationRequest` | — |
| 44 | `/Account/PasswordResetLinkSent`, `/Account/ProtokolTamam`, `/Account/AccessDenied` | `/Account/ForgotPassword`, `/Account/Protokol`, `/AccessDenied` | — |

**Hedefi tanımsız kalanlar** (README §5'te adres yok; yönlendirme yazılamadı): `/Feedback`, `/Invoices/Print/{id}`, `/Expenses/Capture`, `/ExchangeRates`, `/AccessDenied`, `/Grants/StageTemplates`, `/Grants/TrainingData`, `/Admin/Consent`. **Yönlendirme istemeyenler:** `/DesignSystem`, `/Calendars/SimulateAuth`, `/Admin/LoginScreen`.

**Kullanıcı düzenindeki adresler:** kayıtlı iğneler (`Platform.Shell.Pins`; varsayılan `Apya.Finance.Hub`, `Apya.Grants.Requests`), kayıtlı görünümler ve menü düzeni adres değil **menü öğesi adı** saklar; bu tablo onlara uygulanmaz, ayrı bir ad eşlemesi gerekir (KARAR K-14). Kaldırılan `Apya.Finance.CashAccounts` adı eski düzenlerde kalmış olabilir (EK-C Y24).

---

## 5. Hiç değişmemesi gereken adresler

Bunlar dışarıda yaşar: gönderilmiş e-postalarda, kurumların sitelerinde, takvim uygulamalarında, sağlayıcı kayıtlarında, basılı protokollerde. Yönlendirme yetmez; **aynı adres aynı işi görmelidir** (10 §9.3; README §5).

| Adres | Ne | Neye bağlı | Kaynak |
|---|---|---|---|
| `/ical/u/{token}.ics` | Kişisel takvim akışı (`W/Controllers/IcalController.cs`) | Belirteç özeti (`AppCalendarFeedTokens.TokenHash`) aynı algoritmayla. 🟡 Kiracı kullanıcısında 404 döndüğü şüphesi var: DOĞRULANMADI (EK-C D24) | 10 §9.3 |
| `/Share/{token}` | Belge, rapor, teslim paketi paylaşımı | `AppExternalShareLinks.TokenHash` | 04; 10 §9.3 |
| `/Paylasim/{token}` | Görev paylaşımı | `AppTaskShareLinks.TokenHash` | 04 §7; 10 §9.3 |
| `/f/{slug}` (04: `?tenantId=` ile) | Herkese açık form | `AppDocuments_Dynamic.Slug`; blok kimlikleri | 04; 10 §9.3 |
| `/Account/Protokol` | Protokol onay bağlantısı | `AppRegistrationRequests.InviteTokenHash` | 05; 10 §9.3 |
| `/Account/ResetPassword` | Parola sıfırlama bağlantısı | Belirteç biçimi; bekleyen bağlantılar | 05; 10 §9.3 |
| `/Account/Login`, `/Account/ForgotPassword`, `/Account/RegistrationRequest` | Giriş ve kayıt talebi | README §5: K-24 yolu `/Account/*` | README §5 |
| `/Hibeler` | Herkese açık katalog | — | 01; 10 §9.3 |
| `/Hibeler/{id}` | Herkese açık çağrı | Çağrı kimliği | 01; 10 §9.3 |
| `/Hibeler/Randevu` | Konuk görüşme randevusu | `App_Data/DataProtection-Keys` anahtar halkası | 01; 07 §5.6 |
| `/Calendars/Callback` | Dış takvim yetkilendirme dönüşü | Google ve Outlook uygulama kaydındaki adres | 02; 10 §9.3 |
| `/aydinlatma-metni` | Aydınlatma metni | Protokol ve rıza kayıtlarındaki sürüm | 05 |
| `/gizlilik-politikasi` | Gizlilik politikası | Aynı | 05 |
| `/sw.js` ve manifest | Service worker ve uygulama bildirimi | Yeni sistem eski service worker'ı **bilerek** devralmalı; yoksa eski önbellek kullanıcıda kalır | 10 §9.3; 08 |

Ek olarak `/health/live` ve `/health/ready` izleme tarafından kullanılıyorsa korunur (10 §6: bugün her koşulda 200 döner; kullanım DOĞRULANMADI).

---

## 6. Raporlar arası çelişkiler ve kader verilemeyenler

### 6.1 Çelişkiler

| # | Sayfa | Kaynaklar ne diyor | Bu ekteki yazım |
|---|---|---|---|
| 1 | `Grants/Today` | 01 KALIR · 08 BİRLEŞİR → Ana Sayfa | İkisi de yazıldı; README ve KARAR K-21 08 yönünde |
| 2 | `Settings/Menu` | 05 BELİRSİZ · 08 KALIR (ikiye ayrılır) · KARAR K-14 menü düzeni sıfırlanır | KARAR BEKLİYOR |
| 3 | `TenantManagement/AiSettings/Index` | 05 BİRLEŞİR → Ayarlar · 06 BİRLEŞİR → kurum detayında "Yapay zekâ" sekmesi | Kader aynı, hedef farklı; ikisi de yazıldı |
| 4 | `CompanyProfile/Data` | 01 BİRLEŞİR → Index · 06 KALIR | İkisi de yazıldı |
| 5 | `Tasks/Drafts/ReviewModal` | 02 BİRLEŞİR (akışın 2. adımı) · 06 KALIR (tek akış olur) | İkisi de yazıldı; söz farkı |
| 6 | `Paylasim/Index` | 04 sayfa tablosu "eski adres yönlendirilmeli" · 04 §7, 10 §9.3, README "adres aynen kalır" | Adres değişmez (§5) |
| 7 | `Dashboard/Index` | 08 BİRLEŞİR → "Raporlar/Genel Durum" · README'de böyle ekran yok · mimari belge üç yere böler | Hedef üç ekran olarak yazıldı |
| 8 | `Grants/Funnel` | 01 KALIR · mimari belge §9.3 "huni" ölü sayfalar arasında, §4 ise O-03'e birleşir | 01'e göre KALIR; mimari belgenin kendi içinde düzeltilmesi gerekir (bu ek o belgeye dokunmadı) |
| 9 | `Macros/Index`, `Admin/Macros/Index` | 08 ve 05 BİRLEŞİR · mimari belge "kalkar" | Raporun kaderi yazıldı; KARAR K-21 |
| 10 | Bildirim sayfaları | 10 "Koru, böl" / "Birleştir" sözcüklerini kullanır | KALIR / BİRLEŞİR'e çevrildi, özgün söz alıntılandı |

### 6.2 Kader verilemeyenler

| Kayıt | Neden |
|---|---|
| `Grants/StageTemplates` | 01 BELİRSİZ: altı sabit aşama karşısında şablonun işi karar ister |
| `Grants/TrainingData` | 01 BELİRSİZ: hukuk ve KVKK kararı (KARAR K-27, K-13) |
| `DataTransfer/TemplateModal` | 04 BELİRSİZ: şablon kullanımı ölçülmeden karar verilmemeli (EK-C S41) |
| `Settings/Menu` | 05 BELİRSİZ; 08 ile çelişir |
| `Admin/Consent/Index` | 05 BELİRSİZ |
| `Admin/Feedback/BulkPromptModal` | 05 BELİRSİZ: geliştirici aracı |
| `Shared/_ProjectMoneyLinks` (parça) | 08 BELİRSİZ |
| 51 parça ve yerleşim dosyası (§3.3) | Raporlarda adlarıyla geçmez |
| 15 kabuk bileşeni dosyası (§3.2) | 08 topluca "React'e taşınır" der; kader sözcüğü yok |
| Çerçeve paketi ekranları (§3.4) | 05 kader sözcüğü vermez |

### 6.3 Hedef ekranı README'de tanımsız olanlar

Raporun kaderi vardır ama README §5'te karşılık gelen ekran kimliği ya da adres yoktur; hedef sütununa "kimlik yok" ya da "HEDEF" yazılmıştır: `Feedback/Index`, `ReleaseNotes/Index`, `Grants/Idea`, `Grants/Invitation`, `Grants/Dispatch`, `Grants/BannerSettings`, `Grants/FirmParameters`, `Grants/FirmParameterEdit`, `Invoices/Print`, `Expenses/Capture`, `ExchangeRates/*`, `Documents/Admin`, `AccessDenied/Index`, `Legal/*`, `Calendars/Callback`, içe aktarma pencereleri (aktarım merkezinin kurum ve işletim tarafındaki yeri) ve profil menüsü öğeleri. Bunlar NAVIGATION_AND_ACTION_MAP.md ve SCREEN_DESIGN_SPEC.md yazılırken kapatılmalıdır.
