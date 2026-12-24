# APYA Platform — Mevcut Sistem Denetimi

> **Belge:** B (bkz. [README.md](README.md) §1) · **Durum:** değerlendirmeye sunulan taslak · **Tarih:** 2026-12-24
> **Kaynak:** eski depo dal ucu `3897b144`. On alan denetimi ve bir rakip taraması tek belgede birleştirildi.
> **Sınır:** derleme, test ve SQL çalıştırılmadı. Canlı veriye, canlı sunucuya ve canlı yapılandırmaya bakılmadı.

Bu belge bugünkü sistemin kanıtlı durumunu anlatır. Öneri ve tasarım diğer belgelerdedir. Burada yalnız "ne var, ne kırık, ne bilinmiyor" yazılır.

---

## 0. Yöntem ve sınırlar

### 0.1 Ne okundu

| No | Denetim alanı | Kapsam |
|---|---|---|
| 01 | Hibe | `D/Grants`, `A/Grants`, `P/Grants`, `P/Hibeler`, `P/CompanyProfile` |
| 02 | Proje, görev, takvim | `D/Projects`, `D/Tasks`, `A/Projects`, `A/Tasks`, `A/Calendars`, `JS/task-detail` |
| 03 | Finans | Gider, gelir, fatura, ödeme, bütçe kalemi, tahsilat dilimi, kur |
| 04 | Belge, form, aktarım | `A/Documents`, `A/DynamicAssets`, `W/Transfer`, `W/Import`, `W/Export`, dosya deposu |
| 05 | Kimlik, kiracı, yetki, abonelik | ABP kimlik tabloları, paketler, kayıt talebi, protokol, faturalama |
| 06 | Yapay zekâ | `AI/` ağacı ve çekirdekteki dokunma noktaları |
| 07 | Veritabanı | 227 tablo, iki sağlayıcının model anlık görüntüsü, migration dosyaları, tohumlar |
| 08 | Kabuk ve ön yüz | Menü, kabuk betikleri, React adaları, başlangıç ekranları |
| 09 | Performans | İstek hattı, ağır uçlar, önbellek, işçiler (statik okuma) |
| 10 | Bildirim ve işletim | Bildirim motoru, işçiler, test, CI, dağıtım belgeleri |
| 11 | Rakipler | Herkese açık kaynaklar; erişim 2026-12-24 |

Yeni depo (`apya-platform-next`) bu belge takımını başlatan oturumda yalnız okundu. O okumadan gelen bilgiler §1.2'de "başlatan oturum" notuyla verilir.

### 0.2 Ne yapılmadı

| Yapılmayan | Sonucu |
|---|---|
| Derleme, test, SQL çalıştırma | Hata şüpheleri **ŞÜPHE** olarak kalır; hiçbiri çalıştırılarak doğrulanmadı |
| Canlı veriye bakma | Satır sayıları, yetim kayıt sayıları, yinelenen kullanıcı adları bilinmiyor |
| Canlı sunucuya ve yapılandırmaya bakma | Kurulu sürüm, saat dilimi, harmanlama, şifreleme parolası, SMTP durumu bilinmiyor |
| Ölçüm | Bütün performans sayıları **TAHMİN** ya da **ŞÜPHE**'dir |
| Rakip ürünlerde hesap açma | Rakip bilgisi yalnız sayfa beyanına dayanır |

Dağıtım ortamı bilgisi depodaki `docs/deployment/` belgelerinden gelir. Bunlar **eski kayıttır**; canlının bugünkü hali değildir.

### 0.3 Bu birleştirmede salt okuma ile yeniden bakılanlar

Raporlar çeliştiğinde ya da kanıt satırı kritik olduğunda eski depoda dar bir salt okuma yapıldı. Sır değerleri yazdırılmadı; yalnız biçimleri ölçüldü.

| Konu | Sonuç | Kanıt |
|---|---|---|
| İçe/dışa aktarma kurum oturumunda çalışır mı | Hayır; koşul `CurrentTenant.Id == null` | `W/Transfer/TransferAccess.cs:36` |
| Hazır rol adları | "Proje Sorumlusu", "Muhasebe", "Gözlemci" | `A/Tenants/TenantRoleTemplates.cs:24-26` |
| Görev alt tablolarında kiracı kimliği | `TaskAttachment` ve `TaskFormLink` kiracılı; `TaskChecklistItem`, `TaskDependency`, `TaskDocument` kiracısız | `D/Tasks/TaskAttachment.cs:7`, `TaskFormLink.cs:18`, `TaskChecklistItem.cs:17`, `TaskDependency.cs:6`, `TaskDocument.cs:19` |
| Denetim günlüğü saklama işi | 24 saat dönem, varsayılan 90 gün, yerel saatle eşik, partili kalıcı silme | `D/Telemetry/TelemetryRetentionWorker.cs:37, 54-56, 64-66, 80-101` |
| DbMigrator hangi servisi çağırır | `ApyaPlatformDbMigrationService`: şema + parametresiz tohum; kiracı döngüsü ve yinelenen ad temizliği yok | `DbM/DbMigratorHostedService.cs:39`, `DbM/ApyaPlatformDbMigrationService.cs:29-43` |
| Barındırma modeli (depo) | `OutOfProcess`; dosyadaki yorum `InProcess`'i isteğe bağlı sonraki adım sayar | `W/web.config:13, 25, 32` |
| Host kaydından kurum verisine kademeli silme | Program → çağrı ve çağrı → başvuru `Cascade` | `DbC:920, 1159` |
| Webhook imza sırrı | Şifreleme çağrısı olmadan yazılıp okunuyor; modelde değer dönüştürücü yok | `A/DynamicAssets/Webhooks/WebhookSubscriptionAppService.cs:48, 72-73, 173-174`, `WebhookSenderJob.cs:99` |
| Depodaki `OpenAI:ApiKey` | Yer tutucu biçiminde: 29 karakter, yer tutucu sözcüğü içeriyor | `W/appsettings.json:69` |
| Depodaki bağlantı dizeleri | Parola alanı dolu iki dize de yerel sunucuyu gösteriyor | `W/appsettings.json` (`ConnectionStrings`) |
| `StringEncryption:DefaultPassPhrase` | Depoda boş | `W/appsettings.json:37` |
| Dashboard canlı köprüsü | Kapalı (`enabled={false}`) | `JS/dashboard.jsx:46` |
| `P/Reports` | İki sayfa var; ikisi de yönlendirme | `P/Reports/Index.cshtml`, `P/Reports/ProjectBudget.cshtml` |

### 0.4 Sözlük kullanımı

Etiketler, öncelikler ve yol kısaltmaları [README.md](README.md) §2'deki tabloya uyar. README'de karşılığı olmayan yollar için şu ek kısaltmalar kullanıldı:

| Kısaltma | Karşılığı |
|---|---|
| `DbC` | `EF/EntityFrameworkCore/PlatformDbContext.cs` |
| `SnapMS` | `src/Apya.Platform.EntityFrameworkCore.SqlServer/Migrations/PlatformDbContextModelSnapshot.cs` |
| `DbM/` | `src/Apya.Platform.DbMigrator/` |
| `AI/Domain/`, `AI/Application/` | `src/Apya.Platform.Ai.Domain/`, `src/Apya.Platform.Ai.Application/` |
| `PBA` | `A/ProjectBudgets/ProjectBudgetAppService.cs` |
| PG / MS | PostgreSQL / SQL Server migration kümesi |
| S0–S12 | Canlı veriyi ölçecek salt okunur sorgular (EK-C) |

- **Host** = PARGETTO tarafındaki kiracısız oturum (danışman, işletim). **Kurum** = kiracı (müşteri).
- README'de `K-nn` hem ekran hem karar kimliğidir. Bu belgede kararlar her zaman **KARAR K-nn**, ekranlar **ekran K-nn** diye yazılır.
- Bir bulgunun kodu **KANIT**, canlıdaki etkisi **DOĞRULANMADI** olabilir. İkisi ayrı yazılır.

---

## 1. Sistem kimliği

### 1.1 Eski depo (bugünkü sistem)

| Konu | Durum | Kanıt / etiket |
|---|---|---|
| Çerçeve | ABP Framework 10 / .NET 10; katmanlı DDD; çok kiracılı | KANIT |
| Çekirdek katmanlar | Domain.Shared, Domain, Application.Contracts, Application, EntityFrameworkCore (+ ayrı SQL Server migration derlemesi), HttpApi, HttpApi.Client, Web, DbMigrator | `src/` altında 16 proje |
| İkinci modül ağacı | Yapay zekâ: `Apya.Platform.Ai.*` (Domain.Shared, Domain, Application.Contracts, Application, EntityFrameworkCore, HttpApi). Çekirdek bu ağaca bağımlı değildir | KANIT |
| Ön yüz | Razor Pages (LeptonX Lite) + jQuery + React adaları. 286 `cshtml` (201 sayfa, 76 modal), 92 sayfa betiği (22.587 satır), 16 Vite girişi, yaklaşık 38 bin satır React, TypeScript yok | 08 |
| Veritabanı bağlamı | Tek `PlatformDbContext`; yapay zekâ tabloları aynı bağlamda | `DbC:55-74, 383-393` |
| Tablo sayısı | 227: kendi 192 (`App*` 178 + `Ai*` 14) + ABP/OpenIddict 35 | 07 |
| Çift sağlayıcı | `Database:Provider` seçer; boşsa PostgreSQL. Depodaki ayar `SqlServer` | `EF/EntityFrameworkCore/DatabaseProviderResolver.cs:22-45` |
| Canlı sağlayıcı | SQL Server. Yapılandırmadan çıkarımdır; sunucuda ölçülmedi | DOĞRULANMADI |
| Migration | PG 164 (ilk `20260512221818_Initial_Postgres`), MS 128 (ilk `20260811121647_Initial_SqlServer`); son `…_Hibe_ProgramGecmisi` (PG `20261219130939`, MS `20261219131025`). İki modelin özellik, uzunluk ve boş geçilebilirlik farkı 0 | 07 |
| Kimlik | ABP Identity + OpenIddict; giriş çerez tabanlı; oturum 90 gün kayan | `W/PlatformWebModule.cs:445-446` |
| Arka plan | 24 dönemsel işçi, hepsi Web sürecinde; ABP iş kuyruğu veritabanında, her saniye yoklanır | `D/PlatformDomainModule.cs:51, 100-117` |
| Gerçek zamanlı | SignalR: `/notification-hub`, `/task-hub`, `/ai-hub`, `/grant-application-hub`; arka düzlem yok | `W/PlatformWebModule.cs:924-927` |
| Önbellek | Süreç içi; Redis yok | 09 |
| Dosya deposu | Yerel disk, `App_Data/uploads`, tek düz klasör | `A/Storage/IUploadedFileRootFolderProvider.cs:37` |
| Test | Domain 86 dosya / 617, Application 63 / 417, EntityFrameworkCore 220 / 1205, Web 281 / 1454, ön yüz 186 / yaklaşık 1885. Uçtan uca test yok | 10 |
| CI | Yok (`.github/` dizini yok) | 10 |

**Yayın ortamı (eski kayıt, `docs/deployment/`):** Windows Server 2019, IIS 10, Plesk. Paket self-contained win-x64. SQL Server sürümü belgede yok. Dosyalar elle yüklenir, `App_offline.htm` kullanılır. Son dağıtım belgesi `deploy-delta-2026-12-07.md`; hedefi `552409ce`. Canlıda hangi sürümün ve hangi migration'ın kurulu olduğu **DOĞRULANMADI**. `docker-compose.yml` (PostgreSQL 17 + Caddy) depoda duruyor, denenmemiş görünüyor.

### 1.2 Yeni depo (başlatan oturumun okuması; KANIT)

| Konu | Durum |
|---|---|
| Dal uçları | `origin/main` = `9ec52ed`; en ileri dal `claude/faz4-kapanis` = `17a9f4f` |
| Aşama | Faz 0–4 bitti. Sıradaki Faz 5: canlı verinin kopyasıyla prova, DbMigrator, geri dönüş planı |
| ADR-0001 | Kopyalama sözleşmesi: alan kodu eski depoda yazılır, yeniye kopyalanır; tek dönüşüm `Volo.Abp` → `Apya.Framework`. "Şema farkı yok" |
| Çerçeve | `Apya.Framework.*` içinde yeniden yazıldı. OpenIddict sunucusu taşınmadı (tabloları duruyor). Nesne eşleme Mapperly |
| Eşitleme noktası | Eski deponun `37d91e99` commit'i. Sonrası (beş `GrantHistory*` varlığı ve sonraki PR'lar) yeni depoda yok |
| Tablo adları | ABP adları aynen kullanılıyor (`AbpUsers`, `AbpRoles`, `AbpTenants`, `AbpPermissionGrants`, `AbpSettings`, `AbpFeatureValues`, `AbpBackgroundJobs`, `AbpAuditLogs`, `AbpEntityChanges`, `OpenIddict*`) |
| Şifreleme | Yeni `StringEncryptionService` AES-256-GCM, değerler `v1.` önekli. Sınıfın kendi yorumu: eski sistemin şifrelediği değerler okunamaz |
| Saat | Yeni `Clock.Now` bilerek yerel saat döndürür |
| Şema uyum testi | Modeli **PostgreSQL** anlık görüntüsüyle karşılaştırır; sağlayıcıya özgü sütun türü ve indeks süzgeci karşılaştırılmaz. Canlı şemayla karşılaştırma yapılmadı |
| Eksikler | Gerçek veritabanı sağlayıcısı bağlı değil (yalnız SQLite testleri), migration yok, DbMigrator yok, Web için gerçek giriş noktası yok (önizleme barındırıcısı var) |
| CI | Var: derleme, test, paket güvenlik denetimi |

**Sonuç:** "Aynı veritabanı, yeni çalışma zamanı" yapısal olarak mümkündür, çünkü tablo adları aynıdır. Bugün ise çalıştırılabilir değildir: sağlayıcı, migration ve giriş noktası eksiktir, şema uyumu canlı SQL Server şemasına karşı sınanmamıştır (B-003, B-004).

---

## 2. İş alanları envanteri

Olgunluk: **çalışıyor** · **kısmi** · **görünüşte var** · **yok**.

| # | Alan | Depoda | Nerede | Olgunluk | En önemli bulgu |
|---|---|---|---|---|---|
| 1 | Kurum ve kiracı yönetimi | Var | `D/Tenants`, `A/Tenants`, `P/TenantManagement`, `P/CompanyProfile`, `P/Admin/RegistrationRequests` | Kısmi | Kurum bilgisi dört yerde; askıya alma yok; silme yumuşak ve temizliksiz (B-022, B-107) |
| 2 | Kullanıcı, personel, rol ve yetkilendirme | Var; "personel" ayrı varlık olarak **yok** | ABP ekranları `/Identity/Users`, `/Identity/Roles`; `A/Tenants/TenantRoleTemplates.cs`; `C/Permissions/PlatformPermissions.cs` | Kısmi | Proje bazlı yetki yok; davet akışı yok. Personel yalnız kullanıcı, proje üyesi ve gider kategorisi olarak geçer (B-052, B-080) |
| 3 | Hibe çağrıları ve keşfi | Var | `D/Grants`, `A/Grants`, `P/Grants`, `P/Hibeler` | Çalışıyor | Katalog host verisidir. Kaynak taraması koşul sağlanınca insan onayı olmadan yayınlar (B-086) |
| 4 | Hibe uygunluk ve eşleştirme | Var | `D/Grants/GrantMatchManager.cs`, `A/Grants/GrantRecommendationAppService.cs`, `P/CompanyProfile` | Çalışıyor | Puan kural tabanlıdır, yapay zekâ değildir. Temel pakette Hibe kapalıdır (KARAR K-19) |
| 5 | Proje başvuruları | Var | `D/Grants/GrantApplication.cs`, `A/Grants/GrantApplicationWizardAppService.cs`, `P/Grants` | Kısmi | Aşama dört eksende tutulur; başvuruyu yalnız danışman başlatır (B-042, B-048) |
| 6 | Proje yönetimi | Var | `D/Projects`, `A/Projects`, `P/Projects` | Kısmi | Beş kurma yolu; kapalı proje kilidi kısmi (B-054) |
| 7 | Görev ve iş takibi | Var | `D/Tasks`, `A/Tasks`, `P/Tasks`, `JS/task-detail` | Çalışıyor | Geçiş kuralı yok; üç düzenleme uygulaması; geçmiş denetim günlüğünde durur (B-001, B-053) |
| 8 | Proje takvimi ve etkinlikler | Var | `A/Calendars`, `P/Calendars` | Kısmi | Takvim öğesi kayda değil listeye götürür; dış takvim belirteçleri eski şifrelemeyle saklı (B-005, B-117) |
| 9 | Proje belgeleri | Var | `D/Documents`, `A/Documents`, `P/Documents` | Kısmi | Yedi ayrı ek modeli; dosyalar özetsiz düz klasörde (B-008, B-072) |
| 10 | Proje bütçesi | Var | `D/ProjectBudgets`, `A/ProjectBudgets`, `P/Finance` sekmeleri | Kısmi | Gerçekleşme en az sekiz yerde hesaplanır; kalemde para birimi sütunu yok (B-028, B-062) |
| 11 | Finans merkezi | Var | `P/Finance` (8 sekme), `P/Invoices`, `P/Expenses`, `P/Incomes` | Kısmi | Farklı para birimleri çevrilmeden toplanır; ödeme penceresi fatura toplamını önerir (B-028, B-031) |
| 12 | Kasa ve banka | **Yok** (modül kaldırıldı) | Kalıntı tablolar `AppCashAccounts` (`DbC:492`), `AppCashMovements` (`DbC:659`) | Yok | Tablolar ve sütunlar duruyor; satır sayısı DOĞRULANMADI (B-066, KARAR K-07) |
| 13 | Döviz kurları | Var | `P/ExchangeRates`, `D/ProjectBudgets/FxRateResolver.cs`, TCMB işçisi | Kısmi | Kur yoksa defter tutarı 0 yazılır; çapraz kur yok (B-029, B-030) |
| 14 | Finansman kaynakları | Ayrı alan olarak **yok** | `FundingTranche` (`DbC:612-626`), hibe dilimi, gelir kaydı, projedeki finans alanları (`D/Projects/Project.cs:70-103`) | Görünüşte var | Aynı tahsilat üç ayrı kayıtta (B-026, KARAR K-09) |
| 15 | Raporlama ve analiz | Var, dağınık | `P/Dashboard`, `A/Dashboard`; rapor şablonu, teslim paketi, zamanlanmış rapor (`A/Documents`, `W/Documents`); hibe raporu (`A/Grants/GrantImplementationAppService.cs`). `P/Reports` yalnız yönlendirme | Kısmi | İstatistik bandı ayrıntıya inmez; hibe rapor kuralı rapor üretmez (B-045, B-103) |
| 16 | Bildirim ve hatırlatmalar | Var | `D/Notifications`, `DS/Notifications`, `P/Notifications` | Kısmi | 70 tür var; teslim günlüğü yok; günlük işçiler hiç koşmuyor olabilir (B-092, B-094) |
| 17 | İçe/dışa aktarma | Var | `W/Transfer`, `W/Import`, `W/Export`, `P/DataTransfer` | Kısmi (yalnız host) | Taşıma aracı değildir; kurum kendi verisini dışarı alamaz (B-007) |
| 18 | Yapay zekâ destekli işlemler ve asistan | Var | `AI/`, `A/Assistant`, `A/Grants/FirmDataExtractionAppService.cs`, `P/AiCenter` (22 sayfa) | Kısmi | Asistan kural tabanlıdır; yedi gerçek dış kullanım var; bazı "AI" etiketli parçalar yapay zekâ değildir (B-091) |

Not: CLAUDE.md alan listesinde "Accounting", kasa, cari ve kur değerleme hâlâ geçer. Depoda muhasebe/yevmiye varlığı ya da tablosu yoktur (03).

---

## 3. Alan alan mevcut durum

Her alt bölüm beş başlıkla yazıldı: (a) model ve akış, (b) iyi çalışan, (c) kanıtlı kırıklar, (d) tekrar eden ya da çelişen bilgi, (e) ölü kod ve kalıntı. Kırıkların kanıt satırları §12'deki sicil kimliğinde durur.

### 3.1 Hibe

**(a) Model ve akış.** Katalog host verisidir (`TenantId = null`): program, fon veren kurum, çağrı, kaynak, program geçmişi (beş `GrantHistory*` varlığı), rapor kuralı, aşama şablonu, eşleşme ağırlığı, bildirim şablonu. Kurumun dosyası tek zincirdir: ilgi (`GrantInterest`) → başvuru (`GrantApplication`) → karar (1:1) → sözleşme (1:1, `PlanJson`) → belge, bütçe kalemi, dilim, kilometre taşı, hedef, rapor. Dosyanın ayrı bir kapanış işlemi yoktur; kapanış projenin `Closed` olmasıdır. 51 sayfa vardır (`P/Grants` 45, `P/Hibeler` 3, `P/CompanyProfile` 3); hepsi Razor + jQuery.

**(b) İyi çalışan.** Aşamanın olgulardan hesaplanması (`A/Grants/GrantFilePhaseResolver.cs:14-84`). Onaylı sözleşmenin projeden önce yazılması çift projeyi önler (`A/Grants/GrantContractAppService.cs:134-138`). Onaylı rapor olmadan dilim ödenemez (`D/Grants/GrantTrancheManager.cs:30-45`). Çağrı kapatma zinciri, kaynak taraması ve Excel gidiş-dönüşü çalışır. Çağrı tarafında para birimi doğru gösterilir. Hibe "Bugün" ekranı en çok üç öne çıkan iş ve "iş şu an kimde" bilgisini verir.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Aşama dört eksende tutulur; iki eksen arasındaki kayma biliniyor (onarım tohumu var); geçişler kapısızdır ve geri gidebilir; `Odeme` aşamasına hiçbir şey otomatik geçirmez | B-042, B-049 |
| "Sıradaki iş" iki ayrı kuralla hesaplanır; Bugün ekranı ile dosya başlığı çelişir | B-043 |
| Hibeden proje kuran iki yol farklı proje üretir; yeni yol tahsilat dilimi ve kaynak bağı kurmaz; ikisi de rapor takvimi kurmaz | B-027, B-044 |
| `GrantReportRule` hiçbir yerde rapor üretmez; raporun dosya alanı yoktur | B-045 |
| Rapor ve dilim yazımı yalnız danışmandadır; danışman her durumdan her duruma geçirir; kapalı dosya düzenlenebilir | B-046 |
| Aşama şeridi takılır: bitiş tarihi boşsa sonsuza dek "Uygulama"; kapanmış proje "Uygulamada" görünür ve iş üretir | B-047 |
| Dosya tarafındaki tutarlar para birimsizdir; ekranlar ₺ simgesini sabit yazar | B-023, B-024 |
| Başvuruyu yalnız danışman başlatır; itirazda kurum tek başına ilerleyemez | B-048 |
| Kiracı süzgeci yaklaşık 40 dosyada elle kapatılır; host kaydı silinirse kurum başvuruları kademeli silinir | B-010, B-012 |

**(d) Tekrar eden ya da çelişen bilgi.** Dilim iki yerde durur (`GrantDisbursementTranche` ↔ `FundingTranche`); eşitleme yalnız gösterir ve yalnız eski yolda çalışır (`A/Grants/GrantImplementationAppService.cs:444-476`). Bütçe kalemi ve onaylanan tutar birden çok kayıtta, tarihler hem sözleşmede hem projede tutulur (01). Karar onayı bir alan değildir; etkinlik kaydından türetilir (`A/Grants/GrantAppealAppService.cs:200-208`). Aynı başvuru bilgisi Başvurularım, Yolculuk ve Bugün'de üç kez gösterilir. "Kurum" sözcüğü menüde müşteriyi, `GrantPartyRole.Kurum`'da fon vereni anlatır.

**(e) Ölü kod ve kalıntı.** Convert sayfası (sayfa yetim, servisi canlı), Journey (`P/Grants/_MyGrantTabs.cshtml:3-7`), Pipeline (hep yönlendirir, `P/Grants/Pipeline.cshtml.cs:18-20`), Interests, CreateModal/EditModal (`W/wwwroot/js/apya-shell-actions.js:86-89`), `GrantApplicationAppService.GetMyDashboardAsync` (çağıran bulunamadı). Gizli `AdvanceBtn` düğmesindeki "K21" kod notu eski bir iç karar numarasıdır; README'deki KARAR K-21 ile ilgisi yoktur.

### 3.2 Proje, görev, takvim

**(a) Model ve akış.** Proje (`D/Projects/Project.cs`, `DbC:701-745`) dört durumludur: Planned, Active, OnHold, Closed. Her durumdan her duruma geçilir; `Closed`'dan çıkış gerekçe ister (`:306-317`). Görev (`D/Tasks/TaskItem.cs`, `DbC:1556-1647`) beş durumludur: Cancelled, Todo, InProgress, InReview, Done. Yetki kurum genelidir. Görevi değiştirme kuralı: uç izni VE (oluşturan YA DA atanan YA DA `Projects.ManageTeam`) VE proje açık (`A/Tasks/TaskAppService.cs:397-408`). Görev geçmişi ABP denetim günlüğünden okunur (`:1296`). Proje beş yoldan kurulur: form, hibe dönüştürme, sözleşme onayı, Excel, demo tohumu. Takvim görev ve proje tarihlerini, dış takvimleri (Google, Outlook) ve iCal aboneliğini birleştirir.

**(b) İyi çalışan.** Kapalı projeye yazmayı engelleyen tek kapı (`D/Projects/Project.cs:321`). Özel görev bürünülmüş oturuma hiç görünmez. Sözleşmeden kurulan proje en zengin yoldur (iş adımları ve görevler plandan gelir). Hafif sorgu örnekleri: `GetPointsAsync`, `GetProjectsLookupAsync`, `GetPortfolioAsync`. Gerekçeli kapsayan indeksler (`DbC:1596-1640, 1936-1967`).

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Proje bazlı yetki yok; üyelik rolleri (Lead, Member, Observer) hiçbir yetki vermez | B-052 |
| Görev durumunda geçiş kuralı yok; "InReview" onay değildir, ekran "Testte" der | B-053 |
| Kapalı proje kilidi kısmi: proje güncelleme, ek, iş adımı, gösterge, risk, sütun, ekip, kontrol listesi, görev dosyası, süre kaydı ve bütçe kapsam dışı | B-054 |
| Görevin projesini değiştirmenin iki yolu farklı davranır; alt görevler ve bütçe kalemi bağı eski projede kalır | B-055 |
| Kopyalanan ekler aynı dosyayı paylaşır; ek silinince dosya kalır | B-056 |
| Güncelleme bütün kaydı değiştirir; eşzamanlılık damgası yok, son yazan kazanır | B-057 |
| Proje kodu düzenlemede tekillik denetimi yok | B-058 |
| "Harcanan" iki tanımlıdır; "Aktif proje" sayısı beklemede ve kapalı projeleri de sayar | B-059 |
| `SimulateAuth` sayfası üründe sahte takvim bağlantısı kaydı oluşturabilir | B-060 |
| Kurum kullanıcısının iCal bağlantısı 404 dönüyor olabilir | B-061 (ŞÜPHE) |
| İptal görev takvimde ve ekip yükünde sayılır; eski atananın dış etkinliği silinmez; taslaktan göreve geçişte tahmini saat düşer (`A/Tasks/DraftApprovedEventHandler.cs:45-58`) | B-117 |

**(d) Tekrar eden ya da çelişen bilgi.** Üç görev düzenleme uygulaması vardır: jQuery `P/Tasks/EditModal` (1023 satır; ada yüklenemezse yedek), `TaskDetailRoot`, `TaskDetailRootV3`. İki PDF → görev hattı ve iki pano ekranı (`/Tasks`, proje ayrıntısı) vardır. Projeden "Belgeler" beş ayrı sayfaya gider; projedeki "Belgeler" sekmesi ise görev belgelerini gösterir (aynı ad, iki anlam).

**(e) Ölü kod ve kalıntı.** `XProjectCode.cs`, `XApyaPlatformDbContext.cs`, EF `Configuration/ProjectConfiguration.cs`, `DS/Projects/TaskState.cs`, `D/Projects/Rules/ProjectBusinessRules.cs`, `P/Projects/AiTaskGeneratorModal` (yetim; `ParseExistingDocumentAsync` hep hata fırlatır), `JS/quick-task/` (yalnız bir test), `P/Board` (yönlendirme, `P/Board/Index.cshtml.cs:20`).

### 3.3 Finans

**(a) Model ve akış.** Varlıklar: gider (`DbC:529-561`), gelir (`563-585`), fatura ve kalemi (`1848-1893`), ödeme (`1903-1917`), bütçe kalemi (`587-610`), tahsilat dilimi (`612-626`), kesinti, bütçe revizyonu (`638`), kur (`689`). Gider ve gelir kayıt anında ₺ karşılığıyla damgalanır (`BookAmount`, `BookRate`). Menüde tek öğe `/Finance`'tir (8 sekme); `/Invoices`, `/Expenses`, `/Incomes`, `/ExchangeRates` menüde yoktur. Muhasebe/yevmiye varlığı yoktur. Kasa, cari ve kur değerleme modülleri kaldırılmış, tabloları durmaktadır.

**(b) İyi çalışan.** Kesinti → "Bütçeye işle" → revizyon akışı (03'e göre en iyi tasarlanmış akış). Fatura iptali ve ödeme geri alma (`D/Invoices/InvoiceManager.cs:223-257`). `ExpenseAppService.GetProjectGroupedAsync` para birimine göre gruplar. Defterin ₺ toplamı (`P/Finance/_PanelLedger.cshtml:25-26`). TCMB işçisi var olan kura dokunmaz.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Farklı para birimindeki tutarlar en az sekiz sınıfta çevrilmeden toplanır | B-028 |
| Kur defteri: migration koşulsuz `BookRate = 1` yazdı; kur bulunamazsa işaretsiz 0 yazılır | B-029 |
| Kur çözümü: sözleşme kuru kayıt para birimine bakılmadan uygulanır; çapraz kur yok | B-030 |
| Ödeme penceresi kalanı değil fatura toplamını önerir; fazla ödeme kabul edilir | B-031 |
| Tahsil edilmiş dilim korumasız silinir; kalem silme fatura ve göreve bakmaz | B-032 |
| Proje silinince gider, gelir, fatura, kalem ve dilimler yaşar | B-033 |
| Gerçekleşme en az sekiz yerde farklı paydayla hesaplanır; fatura ve ödeme hiç sayılmaz | B-062 |
| Fatura durumları yanıltıcı: "Sent" kısmi ödeme demektir; `Overdue` hiç saklanmaz | B-063 |
| Alış faturası ile gider arasında saklı bağ yok; eşleşme sezgiseldir | B-064 |
| Defter, bütçe kalemini 100 satır içinde bellekte süzer | B-065 |

**(d) Tekrar eden ya da çelişen bilgi.** Aynı tahsilat üç kez girilir: hibe dilimi "Ödendi", proje tahsilatı, gelir kaydı (B-026). İki gecikme tanımı vardır (`A/Invoices/InvoiceAppService.cs:299` ↔ `D/Invoices/InvoiceOverdueNotifier.cs`). `docs/denetim/fin-02-bookamount-karar.md` 24 toplama noktası saymış, "`BookAmount` topla" çözümünü çürütmüştür; durumu "karar bekliyor". İki onarım tohumu (`GrantSourceLinkBackfillDataSeedContributor`, `FundingTrancheIncomeLinkRepairDataSeedContributor`) bağların düzenli koptuğunu gösterir.

**(e) Ölü kod ve kalıntı.** Tablolar: `AppCustomers` (`DbC:463`; fatura, proje adı, takvim ve belge eşleştirme tarafından hâlâ **okunur**), `AppCustomerLedgerEntries` (479), `AppCashAccounts` (492; IBAN düz metin), `AppCashMovements` (659), `AppFxRevaluationSnapshots` ve satırları (508, 517). Sütunlar `CashAccountId`, `CustomerId`. Hata kodları (`DS/PlatformDomainErrorCodes.cs:44-65`), denetim seçicileri (`W/PlatformWebModule.cs:258-271`), eski menü kimliği `Apya.Finance.CashAccounts` (`D/Settings/PlatformSettings.cs:95, 602, 656`). Var olmayan `PaymentCashConverter` atfı (`D/ProjectBudgets/FxLedgerCalculator.cs:9`). `TransferLimitPercent` saklanır, kuralı yoktur. `/Reports` ve `/Reports/ProjectBudget` yalnız yönlendirir.

### 3.4 Belge, form, aktarım

**(a) Model ve akış.** Klasör `Document` (`AppDocuments`), dosya `DocumentFile`, sürüm `DocumentAttachment`'tır. Dosya durumu: Draft, Final, Matched, Expired. Formlar `AppDocuments_Dynamic` tablosundadır (ad çakışması); yanıtlar `AppResponses`'ta, blok GUID'iyle anahtarlı JSON olarak durur. Yanında teslim paketi (Draft → Generated → Sent), rapor şablonu, zamanlanmış rapor, dış paylaşım bağlantısı, uyum paketi ve webhook aboneliği vardır. Dosyalar `App_Data/uploads` altında tek düz klasörde GUID adıyla saklanır; tavan 25 MB'tır. Excel içe/dışa aktarma yalnız host oturumunda çalışır.

**(b) İyi çalışan.** Belge listesi depodaki iyi örnektir: sayfalı, izdüşümlü, toplu ad çözümlü. `/uploads` adresi her zaman 404 döner; dosyaya doğrudan erişim kapalıdır. İçe aktarma "ya hep ya hiç"tir (`W/Import/ExcelImportPageModel.cs:82-109`). Herkese açık adresler kararlıdır: `/f/{slug}`, `/Share/{token}`, `/Paylasim/{token}`.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Uygulamanın dışa/içe aktarması taşıma aracı değildir; kurum kendi verisini dışarı alamaz | B-007 |
| Dosyalar özetsiz düz klasörde; 2026-08-31 dağıtımında `uploads` kaybedildi (kod yorumu) | B-008 |
| Form şeması sürümlenmez; yanıt blok GUID'ine bağlıdır | B-021 |
| KVKK rıza kaydı yanıta bağlı değildir; bozuk yayın ayarı zorunluluğu sessizce düşürür | B-036 |
| "Dosya Yükleme" alanı dosya yüklemez; "İmza" düz metin kutusudur | B-069 (KARAR K-26) |
| Sistem belge türleri kurum oturumunda "—" görünüyor, tür alanları kaydedilmiyor olabilir | B-070 (ŞÜPHE) |
| Aynı klasörde aynı ad sessizce yeni sürüm olur; çöp kutusundan geri alma eski sürümleri diriltir | B-071 |
| Teslim paketini "Sent"e geçiren yok; dış alıcı üretim anındaki değil güncel sürümü indirir; tek belge paylaşım bağlantısı açılmaz | B-073 |
| Zamanlanmış rapor işçisi rol bilgisi olmadan çalışır, yalnız PDF üretir, e-posta hatasını yutar | B-074 |
| Fiziksel dosya hiç silinmez; saklama süresi dolan belge imha edilmez | B-075 |
| Webhook imza sırrı düz metindir; teslim günlüğü sınırsız ve kiracısızdır | B-076 |

**(d) Tekrar eden ya da çelişen bilgi.** En az yedi ayrı ek modeli vardır; sürümleme yalnız ikisindedir; belge ile hibe dosyası ya da görev arasında doğrudan bağ yoktur (B-072). `ExternalShareLink` ↔ `TaskShareLink`, iki süre dolumu işçisi, `ImportModal` + `FullImportModal` aynı işi iki kez yapar. Kurum rollerine `DataTransfer.*` izni verilir (`A/Tenants/TenantRoleTemplates.cs:49-51, 68, 90`) ama aktarım kurum oturumunda hiç çalışmaz.

**(e) Ölü kod ve kalıntı.** `template-builder.jsx` (yalnız `vite.config.js:17`), `P/Documents/EditModal` (açan yok), `P/Documents/Admin` (yetim görünüyor), `DocumentRuleTrigger` Upload/Scheduled, `DocumentIntegration` (eşitleme yok), `Lock/Unlock`, `MarkSent`, `OcrText`, `IsSystemFolder`, `RespondentMetaJson`, `RetentionUntil`, `EntityLinkAppService`, blok türleri TableGrid ve RichText. `Expired` durumu hiçbir zaman otomatik atanmaz.

### 3.5 Kimlik, kiracı, yetki, abonelik

**(a) Model ve akış.** Kimlik 35 ABP + OpenIddict tablosunda durur. Kullanıcı adı ve e-posta host ve bütün kurumlar genelinde tekildir, ama yalnız uygulama kodunda (`D/PlatformDomainModule.cs:80-90`). Giriş kurum seçtirmez; iki tarafta da arar (`D/Accounts/LoginTenantFinder.cs:49-93`). Yeni kurum yolu: kayıt talebi → protokol → onay → giriş. İlk giriş `/Makro`'ya ve tur slaytlarına düşer; kurulum listesi yoktur. Abonelik Active → InGrace → Expired ilerler; süresi dolan kurum salt okunur olur (`W/Middleware/ReadOnlyTenantMiddleware.cs`). Rol ve paket ayrıntısı §5'tedir.

**(b) İyi çalışan.** Dört katmanlı izin zinciri. Hazır roller modül adıyla tanımlıdır; modüle eklenen yeni izin role kendiliğinden girer. Protokol, üretilen HTML'i ve özetini saklar. Bürünmede gerçek kişi güvenlik günlüğüne yazılır. Kiracı başına hız sınırı vardır.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Yinelenen kullanıcı adı temizleyicisi çağrılmayan koddadır; veritabanında genel tekil indeks yok | B-002 |
| Parolanın baş ve son boşluğunu kırpan özel kural; yeni sistemde aynısı olmazsa giriş kırılır | B-020 |
| Kurum silme yumuşaktır, ekran "kalıcı" der; hiçbir temizlik yapılmaz | B-022 |
| Abonelik satırı yoksa sınırsız; paketin izin listesi boşsa tavan yok; paket özellikleri iki yerde | B-078, B-079 |
| Kullanıcı davet akışı yok: parolayı yönetici belirler | B-080 |
| Bürünme: gerekçe ve süre sınırı yok; "root"/"admin" adında pasiflik denetimi atlanır | B-081 |
| Danışman kurumda rol değildir, host kullanıcısıdır; kendi müşterileriyle sınırlandığı görülmedi | B-082 |
| Oturum 90 gün; iki adımlı doğrulama yok; koruma anahtarları diskte şifresiz | B-083 |
| Askıya alma yok; sözleşme feshi hiç çağrılmaz; paket yükseltme çıkmaza girebilir | B-119 |

**(d) Tekrar eden ya da çelişen bilgi.** Kurum bilgisi dört yerdedir: `AbpTenants`, `AppTenantProfiles`, `AppFirmProfiles`, `AppRegistrationRequests` (B-107). Paket kotası kodda ve sözleşme planında farklıdır (`DS/Tenants/SalesPlanCatalog.cs`). İki ayrı yapay zekâ ayar izni (`Platform.TenantSettings.ManageAi` ↔ `Ai.TenantSettings`) ve iki "erişim yok" sayfası vardır. Dağıtım belgesi yinelenen ad temizliğinin DbMigrator'da koştuğunu söyler (`docs/deployment/deploy-delta-2026-12-07.md:17-21, 58-59`); kod bunu doğrulamaz.

**(e) Ölü kod ve kalıntı.** `D/Data/PlatformDbMigrationService.cs` (çağıran yok), `Account/Register` (yetim), "Bağlantı Dizeleri" düğmesi (penceresi projede yok; muhtemelen ölü), sözleşmede `Terminate` ve `MarkExpired`, hiç sorulmayan yapay zekâ izinleri (B-130). ABP paket ekranları (`/Identity/Users`, `/Identity/Roles`, `/SettingManagement`, özellik ve izin pencereleri, profil, parola değiştirme) yeni depoda yeniden yazılmak zorundadır.

### 3.6 Yapay zekâ

**(a) Model ve akış.** Dış yapay zekâyla serbest sohbet yoktur. "Apya Asistan" kural tabanlıdır ve dış modele gitmez. Dış çağrıların tek çıkış kapısı `AiGateway`'dir; iki istisna sağlayıcı bağlantı testi ve çalışmayan `AiAssistantAppService`'tir. Kurum kendi anahtarını kullanamaz. 14 tablo vardır (`Ai` öneki).

| # | Dış yapay zekâ kullanımı | İnsan onayı |
|---|---|---|
| 1 | Proje ayrıntısında PDF → taslak görev (arka planda) | Var: inceleme penceresi |
| 2 | Takvimde toplantı notu → görev (eşzamanlı) | Var |
| 3 | Belgeden doldur (`A/Grants/FirmDataExtractionAppService.cs`) | Var: öneri başına kabul, düzelt, reddet; sayfa, alıntı ve güven gösterilir |
| 4 | Sözleşme → proje planı (`A/Grants/GrantContractAppService.cs:187, 209`) | Var; en iyi örnek |
| 5 | Hibe kaynağı taraması (`D/Grants/GrantSourceScrapeWorker.cs`) | **Koşullar sağlanınca yok** (B-086) |
| 6 | Form yanıtı değerlendirmesi | Yok; yalnız AI Merkezi'nde görünür |
| 7 | Geri bildirim ön analizi (host) | Yok; host içi kullanım |

**(b) İyi çalışan.** Sözleşmeden plan ve Belgeden doldur, kaynağı gösterip satır satır onay ister. Tek çıkış kapısı izin, maske, kota ve izi tek yerde toplar. Kotanın ay dönüşü doğrudur (`AI/Domain/Tenants/TenantAiSettings.cs:70-84`). İz metni 90 gün sonra boşaltılır.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Yurt dışına aktarım izni host bağlamında sorulmaz; izin metni sürümü denetlenmez | B-035 |
| Kaynak taraması koşul sağlanınca insan onayı olmadan yayınlar | B-086 (KARAR K-22) |
| Ayar satırı yoksa kota sınırsızdır; sağlayıcı ve model kaydedilmediği için maliyet hesaplanamaz | B-087 |
| AI Merkezi'ne girilen OpenAI anahtarı kullanılmaz; anahtar yalnız yapılandırmadan okunur | B-088 |
| Maskeleme dört türle sınırlıdır; görev çıkarımında istem enjeksiyonu temizliği yoktur | B-089 |
| Çalışmayan asistan ucu yayındadır; etkinleştirilirse bütün denetimleri atlar | B-090 |
| "AI" adını taşıyan birçok parça yapay zekâ değildir | B-091 |

**(d) Tekrar eden ya da çelişen bilgi.** `Platform.AiAssist` özelliği ilk iki pakette kapalı, Premium ve Enterprise'da açıktır (`C/Tenants/PackageDefinitions.cs:37, 52, 67, 82`). Depodaki `ileride-dis-yapay-zeka.md` kota konusunda eskidir. İz saklama kuralı değerlendirme ham çıktısını, özetini, plan önerisini ve öneri alıntılarını kapsamaz. Depodaki `OpenAI:ApiKey` için 06 "yer tutucu", 10 "gerçek mi DOĞRULANMADI" der; bu birleştirmede değer yazdırılmadan ölçüldü ve yer tutucu biçiminde bulundu (§0.3).

**(e) Ölü kod ve kalıntı.** `AiDraftBatches` tablosu (üretim kodunda oluşturan yok), `AiAssistantAppService` ve `Microsoft.SemanticKernel` paketi, yetim `P/Projects/AiTaskGeneratorModal`, iş akışı eylemleri Approve/Tag/Webhook (yalnız günlüğe yazar, `AI/Application/Workflows/AiWorkflowTriggerHandler.cs:94-99`), görev ayrıntısındaki gizli "ai" özelliği (`JS/task-detail/v3/featureCatalogV3.js:54-68`).

### 3.7 Bildirim ve arka plan işleri

**(a) Model ve akış.** `Notification` (`DbC:1933`) içindeki `GroupKey` "bu uyarı verildi" hafızasıdır. Tercihlerde dört kanal vardır: uygulama içi, e-posta, günlük özet, anlık bildirim. Kayıt defterinde 70 tür ve 8 kategori bulunur (`DS/Notifications/NotificationTypeRegistry.cs`); tek zorunlu tür hibe kararıdır. Hibe tarafında 28 tetikleyici vardır (`DS/Grants/GrantNotificationTriggerRegistry.cs:16-45`). Motor: `D/Notifications/NotificationManager.cs:46` (yayınla), `:137` (bir kez yayınla). Anlık e-posta yalnız Kritik türlerde ve e-postası açık hibe şablonlarında gider.

| Dönem | İşçiler (toplam 24, hepsi Web sürecinde) |
|---|---|
| 1 saat (14) | Görev son tarihi, proje bitiş hatırlatması, geride kalan gösterge, belge dosyası süresi, bildirim özeti, hatadan görev açma, çağrı duyurusu, hibe yükseltme, yönetici özeti, kaynak taraması, geciken fatura, TCMB kuru, zamanlanmış rapor, abonelik süresi (açılışta da koşar) |
| 6 saat (1) | Eskiyen firma verisi |
| 24 saat (9) | Belge süresi, **denetim günlüğü saklama**, bildirim temizliği, makro kullanım temizliği, hibe son tarih hatırlatması (çağrıyı otomatik kapatır), fikir daveti hatırlatması, yapay zekâ izi saklama, geri bildirim eki saklama, bütçe riski |

**(b) İyi çalışan.** "Bir kez yayınla" + `GroupKey` yinelenen uyarıyı önler. Tür kaydı tek yerdedir. `InternalLinks_Tests` ve `NotificationSignalRContract_Tests` sözleşmeyi korur. `/Admin/SystemHealth` iyi bir temeldir. Saklama işi partiler halinde siler.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Denetim günlüğü saklama işi alan geçmişini kalıcı siler | B-001 |
| "Gönderildi" hafızası kayıtların içindedir; taşınmazsa herkese yeniden bildirim gider | B-014 |
| İş kuyruğundaki işler ABP tür adlarına bağlıdır; taşınamaz, boşaltılmalıdır | B-017 |
| Dokuz günlük işçi hiç koşmuyor olabilir | B-092 (ŞÜPHE) |
| Son koşu kaydı ve süreçler arası kilit yok; DbMigrator da işçileri yükler | B-093 |
| Teslim günlüğü yok; e-postada kayda bağlantı yok; canlıda e-posta gidiyor mu bilinmiyor | B-094 |
| Hibe önerisi kurumun bütün etkin kullanıcılarına izin süzgeci olmadan gider | B-095 |
| 365 günden eski bildirim kalıcı silinir; "bir kez" hafızası da silinir | B-096 |

**(d) Tekrar eden ya da çelişen bilgi.** Tasarım belgeleri (`docs/design/bildirim-sistemi/`) 27 tür, 7 kategori, 2 tercih der; kod 70, 8, 4'tür. Üç ayrı alıcı çözücü vardır. Derin bağlantı saklanmaz; her gösterimde tür ve kayıt kimliğinden kurulur. Servis çalışanında bildirim tıklamasının varsayılanı hâlâ `/Dashboard`'dır (`W/wwwroot/sw.js:224, 245`).

**(e) Ölü kod ve kalıntı.** Mobil anlık bildirim ve SMS yoktur. Web anlık bildirim kodu vardır; `WebPush:PublicKey` depoda boştur, canlıdaki durumu DOĞRULANMADI. Dashboard canlı köprüsü kapalıdır ve sunucunun hiç göndermediği olayları dinler (`TaskAssigned`, `ApprovalCreated`, `JournalEntryPosted`).

### 3.8 Kabuk, gezinme, ön yüz

**(a) Model ve akış.** Kabuk ayrı bir uygulama değildir: LeptonX Lite'ın HTML'i yüklendikten sonra betiklerle yeniden düzenlenir. Her gezinme tam sayfa yüklemesidir. Menü sunucuda kurulur (`W/Menus/PlatformNavigationResolver.cs:605-943`) ve tek çağrıyla zenginleşir (`GET /api/app/shell/state`). Üç ön yüz dünyası yan yana yaşar: Razor + jQuery + DataTables, kendi sorgu istemcisini taşıyan React adaları, genel değişkenli kabuk betikleri. API'ye en az yedi ayrı yoldan gidilir.

| Menü grubu | İçerik |
|---|---|
| Kök | Hızlı İşlemler `/Makro`, Genel Bakış `/Dashboard`, Takvim |
| İşler · Hibe · Finans · İçerik | Finans tek öğedir |
| AI Merkezi | 10 öğe |
| Platform | 9 öğe |

AI Merkezi ve Platform birlikte 19 öğe eder; müşterinin çekirdek işi 7–8 öğedir.

**(b) İyi çalışan.** `JS/styles/tokens.css`, `httpClient`, sorgu istemcisi varsayılanları, `optimisticList`, `useDirtyGuard`, `storageScope`, `apya.confirm` kuralı (`W/wwwroot/js/apya-confirm.js`), `apya.busy`, `apya-modal-a11y`, `loadState`, `mountIsland` hata sınırı. En güçlü başlangıç modeli Hibe Bugün ekranıdır.

**(c) Kanıtlı kırıklar.**

| Kırık | Sicil |
|---|---|
| Üç başlangıç ekranı örtüşür; açılış `/Makro`'dur | B-101 (KARAR K-21) |
| Her gezinme tam sayfa yükleme; yedi API yolu; üç ön yüz dünyası | B-102 (KARAR K-23) |
| Yanıltıcı göstergeler: sabit "Sistemler çalışıyor", kişisel olmayan "Bende bekleyen kararlar", hep boş iki kart | B-103 |
| Kurum rozeti her sayfada bütün kurumları okur, ilk 50'yi gösterir | B-104 |
| Kayıtlı menü düzeni kodu ezer; varsayılan iğnelerden biri host menüsüdür | B-122 |
| Arama dardır; kırıntıda kayıt adı yoktur; "+ Yeni" hibe, belge, form ve takvim içermez | B-123 |
| Servis çalışanı HTML sayfalarını kullanıcıya bağlamadan önbelleğe alır | B-039 (ŞÜPHE) |

**(d) Tekrar eden ya da çelişen bilgi.** `docs/design/redesign/HANDOFF.md` "React / Node / SPA EKLEME" der; depoda 16 React girişi vardır. `DESIGN-SYSTEM.md` 5 genel betik sayar; gerçekte yaklaşık 35'tir (08: 34 dosya; 09: 40'tan fazla). Tasarım notu "Giriş sayfası Genel Bakış kalır" der (`docs/design/makro-ekran/uygulama-notlari.md`); kod `/Makro`'yu açar. "Bugün" hem sekme hem sayfa adıdır. On beş arayüz kalıbının her biri 2–15 çeşitle yaşar (sekme 15, pencere 4, onay 4).

**(e) Ölü kod ve kalıntı.** `template-builder` girişi; kullanılmayan `AdaptiveShell`, `DateRangePicker`, `HoldButton`, `SuggestionCard`, `ConfidenceMeter` ve birçok grafik; veri kaynağı olmayan "AI önerileri" ve "Proje fazları" kartları. Ürün turu altı durağan görseldir (`W/Tour/TourSlideCatalog.cs`). 25 dil dosyasından yalnız `tr` ve `en` doludur; 42 sayfa başlığı koda gömülüdür.

---

## 4. Çapraz bulgular

### 4.1 Aynı sorunun birden çok cevabı

| Soru | Bugünkü cevaplar | Kanıt | Sicil |
|---|---|---|---|
| Hibe dosyası hangi aşamada? | Dört eksen: hesaplanan evre (6 evre, 15 ayrıntı), `Stage` (4 değer), `CurrentStepId` (şablon adımı), `CurrentStep` (sihirbaz 1–4); ayrıca elle `PendingParty` | `A/Grants/GrantFilePhaseResolver.cs:14-84`; `D/Grants/GrantApplication.cs:64-176` | B-042 |
| Sıradaki iş ne? | Eski `Resolve` (Bugün, Başvurularım, Yolculuk) ve yeni `ResolveAll` (dosya başlığı, liste). Kabulden sonra Bugün susar, başlık "Proje planını hazırlayın" der | `A/Grants/GrantNextActionResolver.cs`; `A/Grants/GrantTodayAppService.cs:189-260, 413-440` | B-043 |
| Bütçenin ne kadarı gerçekleşti? | En az sekiz yer, farklı paydalar: bütçe özeti, kalem listesi, matris, portföy, risk değerlendirici, proje servisi, hibe uygulama servisi, iki pano sınıfı, zaman çizelgesi | `PBA`; `A/ProjectBudgets/BudgetRiskEvaluator.cs:345-347`; `A/Projects/ProjectAppService.cs:789-835`; `A/Grants/GrantImplementationAppService.cs:502-511` | B-062 |
| Giriş yapınca nereden başlarım? | `/Makro` (açılış), `/Dashboard`, `/Grants/Today`. Hibe iş sayacı ve taslak faturalar iki ekranda yinelenir | `W/Pages/Index.cshtml.cs`; `P/Macros/Panels.js:291-303` | B-101 |
| Hibeden proje nasıl kurulur? | Eski "dönüştür" (yalnız host, bütçe kalemlerinden, TRY) ve yeni "sözleşme onayı" (kurum ya da danışman, plandan, sözleşme para birimiyle) | `A/Grants/GrantApplicationConversionAppService.cs:136-335`; `A/Grants/GrantContractAppService.cs:122-159` | B-027, B-044 |
| Görevi nerede düzenlerim? | jQuery penceresi, `TaskDetailRoot`, `TaskDetailRootV3` (08 iki React arayüzü sayar; 02 jQuery yedeğiyle üç der) | `P/Tasks/index.js:12`; `JS/task-detail/` | B-115 |
| Bu tahsilat kayıtlı mı? | Hibe dilimi "Ödendi", proje tahsilatı, gelir kaydı | `A/Grants/GrantApplicationConversionAppService.cs:293-309`; `D/ProjectBudgets/GrantLedgerSync.cs` | B-026 |
| Kurumun kimlik bilgisi nerede? | Dört tablo | `D/Tenants/TenantProfile.cs:9-41`; `D/Grants/FirmProfile.cs:12-57`; `D/RegistrationRequests/RegistrationRequest.cs:28-113` | B-107 |

### 4.2 Para birimi

| Sorun | Kanıt | Sicil |
|---|---|---|
| Hibe tutarları birimsiz: çağrı bütçesi, onaylanan tutar, dilim, başvuru bütçe kalemi, tahmini bütçe | `DbC:907, 1155, 1177, 1465, 1372` | B-023 |
| Hibe dosyası ekranları ₺ simgesini sabit yazar; etkinlik kaydına kalıcı metin olarak da girer | `P/Grants/Implementation.js:37, 230-232`; `A/Grants/GrantActivityRecorder.cs:38` | B-024 |
| Dönüştürme yolu ve proje formu projeyi TRY ile açar | `A/Grants/GrantApplicationConversionAppService.cs:205-219`; `P/Projects/CreateModal.cshtml:235` | B-025 |
| Ham tutarlar çevrilmeden toplanır; pano toplamı "en çok kullanılan para birimi" etiketiyle gösterir | `A/Dashboard/DashboardAppService.cs:741-752, 812-825` | B-028 |
| Bütçe kaleminde, ödemede ve abonelik faturasında para birimi sütunu yok | `DbC:587-610, 1903-1917, 2999-3040` | B-028, B-068 |

Çağrı tarafı doğrudur; dosya ve proje tarafı yanlıştır. Eski tutarların birimi için KARAR K-10, eski defter tutarları için KARAR K-08 beklenir.

### 4.3 Kiracı süzgecinin elle kapatılması

`Disable<IMultiTenant>` 34 yerde, alan üzerinden kapatma 45'ten fazla yerde, `CurrentTenant.Change` 155 yerde geçer (07). Hibe alanında yaklaşık 40 dosya süzgeci kapatır (01). `TenantId == null` koşulu Domain ve Application'da 227 satırdadır ve iki ayrı anlam taşır: "host'un kendi verisi" ve "herkese açık katalog" (B-105). Zayıf noktalar: koşulu eksik üç sorgu (`A/Grants/GrantApplicationWizardAppService.cs:358-361, 390-394, 560-567`), koşulsuz kapatma (`A/Grants/GrantAppealAppService.cs:486-502`; bugün çağıranın danışman denetimi korur), bütün kurumların kullanıcılarını yükleyen sorgu (`A/Grants/GrantMyApplicationsAppService.cs:102`). Sızıntı olduğu **kanıtlanmadı**; yapı bir satır unutulduğunda sızıntıya açıktır (B-012). Taşıma aracı bu yüzden süzgeçlere güvenmeden ham SQL ile okumalıdır.

### 4.4 Yabancı anahtarsız bağlar

Modelde 134 yabancı anahtar vardır; 116'sı kendi tablolarımızdadır. Hiç CHECK kısıtı yoktur. `CreatorId`, `LastModifierId`, `DeleterId` ve `TenantId` için hiçbir yerde yabancı anahtar yoktur. Bağı zorunlu ama anahtarsız olanlar: `AppPayments.InvoiceId`, `AppInvoices.ProjectId`, `AppTasks.ProjectId`, gider ve gelirin proje bağı, `AppFundingTranches.IncomeEntryId` ve `SourceGrantTrancheId`, `AppGrantApplications.ProjectId`, `CurrentStepId`, `AssignedUserId`, `AppDocumentAttachments`'ın bütün bağları. Çok biçimli bağlar (`AppEntityLinks`, `AppNotifications.EntityType`, `AbpEntityChanges.EntityTypeFullName`) sınıf adını metin olarak tutar. Yetim kayıt sayısı DOĞRULANMADI; S3, S4 ve S5 sorguları ölçer (B-009).

### 4.5 Saat tabanının karışıklığı

`AbpClockOptions` ayarlanmamıştır; `Clock.Now` sunucunun yerel saatidir (`A/Calendars/CalendarTimes.cs:9-11`). Kodda `Clock.Now` 358, `DateTime.UtcNow` 24, `DateTime.Now` 19, `DateTime.Today` 9 kez geçer. Aynı veritabanında işaretsiz UTC tutan sütunlar vardır: bildirimin son oluşma ve okunma zamanı (`D/Notifications/Notification.cs:96, 104, 121`), formun yayın zamanı (`D/DynamicAssets/AppDocument.cs:224`), takvim belirteci bitişi, yapay zekâ kota dönemi, tohumlanan çağrı son tarihleri (23:59, UTC işaretli). Toptan "+3 saat" çevrimi son tarihleri ertesi güne kaydırır. 01 ve 02 "İstanbul varsay, UTC'ye çevir" önerir; 07 ve 10 "sütun sütun, yalnız gün tutan alanlara asla" der. Sunucunun saat dilimi DOĞRULANMADI (B-013, KARAR K-25).

### 4.6 Danışmana bağımlılık ve ürün yönü

Ürün yönü: müşteri danışmana asgari ihtiyaç duyar, akış neredeyse tam otomatiktir, ürün yalındır ve 1000'den fazla müşteriye ölçeklenir. Bugünkü kod bu yönle şu noktalarda çelişir:

| İş | Bugün kim yapabilir | Kanıt |
|---|---|---|
| Başvuruyu başlatmak | Yalnız danışman | `A/Grants/GrantInterestHostAppService.cs:177` |
| Rapor eklemek, rapor durumunu değiştirmek, dilim yazmak | Yalnız danışman | `A/Grants/GrantImplementationAppService.cs:101-193, 217-224, 321-323` |
| İtiraz kalemleri ve görüşler | Danışman; kurum tek başına gönderemez | `A/Grants/GrantAppealAppService.cs:347-353` |
| Veriyi içe ya da dışa aktarmak | Yalnız host | `W/Transfer/TransferAccess.cs:36` |
| Kullanıcı eklemek | Yönetici parolayı kendisi belirler; davet yok | `W/wwwroot/js/apya-shell-actions.js:148-166` |
| Paket yükseltmek | E-posta, telefon ya da dış bağlantı | `P/Subscription/Index.cshtml:202-231` |
| Rapor takvimini kurmak | Kimse otomatik kurmaz; danışman elle ekler | `A/Grants/GrantImplementationAppService.cs:117` |

Ölçek tarafı (hepsi TAHMİN ya da ŞÜPHE): host aday listesi kurum başına sorgu atar (1000 kurumda yaklaşık 11.000 sorgu), kurum rozeti her sayfada bütün kurumları okur, giriş her seferinde bütün kurumları belleğe alır, yapay zekâ ayar ekranı ilk 100 kurumla sınırlıdır (B-104, B-112). Karar: KARAR K-18.

### 4.7 Yapay zekâ gibi görünen ama olmayan parçalar

| Parça | Gerçekte | Kanıt |
|---|---|---|
| Apya Asistan | Hazır sorulu, kural tabanlı; dış modele gitmez | 06 |
| Hibe eşleşme puanı ve "öğrenme" | Kural ve ağırlık; olay kaydı | `D/Grants/GrantMatchManager.cs:12-16`; `D/Grants/GrantLearningRecorder.cs` |
| Projedeki "AI risk puanı" | Sabit formül | `A/Projects/ProjectMetricsCalculator.cs:15-65` |
| Görev çıkarımında güven ve süre | Sabit: güven 95, süre 30 gün, bitiş = saat / 8 | `AI/Application/AiTaskGeneratorAppService.cs:56, 57, 66` |
| Panodaki "AI önerileri" kartı | Veri kaynağı yok; hep boş | `JS/dashboard/cards/AiSuggestionsCard.jsx` |
| Masraf yakalamada fiş okuma | OCR yok | `JS/expense/ExpenseCaptureFlow.jsx:16-18` |
| İş akışı eylemleri (onayla, etiketle, webhook) | Yalnız günlüğe yazar | `AI/Application/Workflows/AiWorkflowTriggerHandler.cs:94-99` |

---

## 5. Rol ve yetki modeli (mevcut)

**İzin zinciri.** Bir işlem dört kapıdan geçer:

| Sıra | Kapı | Not |
|---|---|---|
| 1 | Verilmiş izin (`AbpPermissionGrants`) | Rol için anahtar rolün **adıdır**; ad değişirse yetki kopar (B-084) |
| 2 | İzin tanımı ve gerektirdiği özellik | Özellik değerleri paketten `AbpFeatureValues`'a kopyalanır (`A/Tenants/TenantPackageManager.cs:68`) |
| 3 | Paket tavanı (`A/Tenants/PackagePermissionStateChecker.cs`) | Host muaftır; profili olmayan kurum Temel sayılır; izin listesi boş paket tavansızdır |
| 4 | Salt okunur kurum kapısı (`W/Middleware/ReadOnlyTenantMiddleware.cs`) | Bürünen host muaftır |

**İzin sayısı.** Platform 91 (22 kök + 69 alt; yaklaşık 27'si yalnız host) + yapay zekâ 30 = 121, artı ABP modüllerinin izinleri.

**Hazır roller** (`A/Tenants/TenantRoleTemplates.cs`):

| Rol | Tam yetkili modüller | Yalnız görüntüleme | Akışta eksik kalan |
|---|---|---|---|
| Kurum yöneticisi (`admin`) | Kimlik tohumlayıcısının statik rolü; şablonda yok (`:13`) | — | — |
| Proje Sorumlusu (`:57-77`) | Proje, görev, belge, form, takvim, bildirim, aktarım | Hibe (+ başvuru yönetimi), gider, gelir, fatura | Aktarım izni kurum oturumunda işlemez |
| Muhasebe (`:80-100`) | Gider, gelir, fatura, kur, takvim, bildirim, aktarım | Proje, bütçe (+ kalem düzenleme), gösterge, görev, belge | Hibe izni yok: dilimleri göremez. Belge üst verisi izni yok: gider ↔ belge eşleştiremez (B-050) |
| Gözlemci (`:34-52, 103-106`) | — | Bütün modüller + dışa aktarma | — |
| Danışman | Kurumda rol değildir; host kullanıcısıdır | — | Kendi müşterileriyle sınırlandığı görülmedi (B-082) |

04 raporu "Proje Yöneticisi" adını kullanır; koddaki ad "Proje Sorumlusu"dur (§0.3).

**Paketler** (kod varsayılanı, `C/Tenants/PackageDefinitions.cs`; veritabanındaki değerler farklı olabilir):

| Paket | Kapsam | Kullanıcı / proje |
|---|---|---|
| Temel (Basic) | Finans. **Hibe kapalı** | 3 / 5 |
| Standart | + Hibe, Belge, Takvim, Çoklu para birimi, Hızlı görev | 10 / 25 |
| Premium | Hepsi (yapay zekâ dahil) | 50 / 200 |
| Kurumsal (Enterprise) | Hepsi | 100000 |

Sözleşme planları farklı kota yazar: 2/2 ve 10/5 (`DS/Tenants/SalesPlanCatalog.cs`). Abonelik satırı olmayan kurum sınırsızdır (B-078). "Paketim" sayfası hiçbir hazır rolde bulunmayan `TenantSettings.Default` iznini ister.

**Proje bazlı yetki yoktur.** İzinler kurum genelidir (`C/Permissions/PlatformPermissions.cs:46-90`). Projeyi gören herkes bütün projeleri görür. Tek istisna özel görevdir. Karar: KARAR K-16.

**Bürünme.** Host, kurum kullanıcısına bürünebilir. Tek iz `AbpSecurityLogs`'tadır (`W/Controllers/ImpersonationController.cs:86-96`). Gerekçe sorulmaz, süre sınırı yoktur. Hedef "root" ya da "admin" adıyla bulunursa pasiflik denetimi atlanır (`D/Tenants/ImpersonationTargetFinder.cs:54`). Bürünülmüş oturumda aktarım uçları kapalıdır ve özel görevler görünmez.

**Açılış ekranı** rol ayırmaz; herkes `/Makro`'ya düşer.

---

## 6. Performans durumu

Hiçbir şey ölçülmedi. Bu bölümdeki her satır **ŞÜPHE** ya da **TAHMİN**'dir. Ölçüm planı ve bütçeler [PERFORMANCE_OPTIMIZATION.md](PERFORMANCE_OPTIMIZATION.md) belgesindedir.

| Konu | Bulgu | Kanıt |
|---|---|---|
| İstek hattı | Brotli + Gzip var. Çıktı önbelleği yok. Isınma bloğu yorum satırında. Her GET'te sahtecilik belirteci üretilir | `W/PlatformWebModule.cs:336-360, 758-939` |
| Hız sınırı | Kurum başına dakikada 1000 istek; bütün host kullanıcıları tek kovadadır | `W/PlatformWebModule.cs:368-411` |
| Sayfa başına sabit maliyet | Kurum yaklaşık 7–8 sorgu, host yaklaşık 13; en az 3 HTTP isteği; menü için yaklaşık 35 izin denetimi (08: yaklaşık 30) | `A/Shell/ShellAppService.cs:409-499` |
| Kurum başına sorgu | Host aday listesi yaklaşık 10 + 11 × kurum sayısı sorgu atar | `A/Grants/GrantHostDispatchAppService.cs`; `D/Grants/FirmSignalsBuilder.cs:93-182` |
| Ağır uçlar | Proje listesi (sayfadaki projelerin bütün görevleri), proje ayrıntısı (yaklaşık 30 sorgu), Finans genel sekmesi (yaklaşık 25–35 sorgu; her sekmede 1000 proje), görev ayrıntısı (4 `Include`, kartezyen çarpım), hibe Bugün (host) | `A/Projects/ProjectAppService.cs:280-355, 525-616`; `P/Finance/Index.cshtml.cs:277-354, 508-514`; `A/Tasks/TaskAppService.cs:123-290` |
| Liste tavanı | Azami sayfa boyu ayarlanmamış (çerçeve varsayılanı 1000). Kanban ve Gantt 1000 tam görev kaydı ister | `W/wwwroot/js/apya-kanban.js:1992`; `W/wwwroot/js/apya-gantt.js:564` |
| EF ayarları | Yeniden deneme, komut zaman aşımı ve bölünmüş sorgu yok; izleme varsayılan açık; 179 parametresiz `GetListAsync()` | 09 |
| Önbellek | Süreç içi. Pano istatistik bandı soğukken yaklaşık 35–37 sıralı sorgu, 180 sn önbellek. Makro ayar önbelleği kiracıdan bağımsız işaretli değil | `A/Dashboard/DashboardStatisticsProvider.cs:288-340`; `A/Macros/MacroSettingsProvider.cs:53, 103, 127-134` |
| İşçiler | 24 işçi Web sürecinde; 14 saatlik işçi birlikte başlar; iş kuyruğu her saniye yoklanır | `D/PlatformDomainModule.cs:51, 100-117` |
| İlk yük | Kabuk betiği yaklaşık 476 KB (34 dosya), `apya-shell.css` 369 KB, köprü stili 109 KB, `tr.json` 554 KB (tamamı istemciye gidiyor mu DOĞRULANMADI) | `W/PlatformWebModule.cs:554-623` |
| Ölçüm yeteneği | 1000 ms üstü istek ve 500 ms üstü SQL kaydedilir. Hızlı GET'ler kaydedilmediği için **p95 hesaplanamaz** | `EF/EntityFrameworkCore/SlowQueryInterceptor.cs`; `W/Middleware/SlowGetRequestAuditSelector.cs`; `A/Telemetry/SystemHealthAppService.cs:108-112, 399-426` |

Korunacak iyi örnekler §10'dadır.

---

## 7. Veri sağlığı durumu

Canlı veri ölçülmedi. Aşağıdaki sayılar modelden gelir. Taşıma planı [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md), tablo hükümleri EK-B, sorgular EK-C belgesindedir.

| Ölçü | Değer |
|---|---|
| Tablo | 227: kendi 192, ABP/OpenIddict 35 |
| Kendi tablolarda kiracı | `IMultiTenant` 155 · yalnız `TenantId` sütunu 5 · kiracısız 32 |
| Yumuşak silme / eşzamanlılık damgası | 119 / 136 (227'nin 148'i); `rowversion` yok |
| Taşıma hükmü (07) | TAŞI 154 · ARŞİVLE 15 · DÖNÜŞTÜR 19 · BIRAK 4 |
| Yabancı anahtar | Modelde 134; kendi tablolarda 116 (Cascade 91, Restrict 14, SetNull 10, belirtilmemiş 1: `AppProjects.GrantId`, `DbC:711`); CHECK 0 |
| İndeks | 402 (kendi 355); tekil 93; süzgeçli tekil MS 56 / PG 43 |
| Sayı türü | `decimal(18,2)` 57 sütun; PG'de 5 sınırsız `numeric` sütun |
| Tarih | 531 `datetime2`, 2 `datetimeoffset`, 1 `time` |
| Metin | 207 `nvarchar(max)` sütun; JSON her yerde metin |
| Tohum | 38 tohumlayıcı, hepsi host bağlamında; 7'si her koşuda çalışan onarım tohumu |
| Veri değiştiren migration | 15 |

**Bilinen bozulma belirtileri (KANIT; büyüklüğü DOĞRULANMADI).**

| Belirti | Kanıt | Sicil |
|---|---|---|
| Her DbMigrator koşusunda çalışan yedi onarım tohumu: adım onarımı, fon veren doldurma, il etiketi, dilim–gelir bağı, kaynak bağı, silinmiş üst görevin alt görevleri, silinmiş projenin görevleri | 07 | B-110 |
| Tekillik host satırlarında iki sağlayıcıda da korunmaz; görev numarası indeksi silinmişleri kapsar | `DbC:1413-1424, 1637-1646` | B-106 |
| Numara üretimi oku-artır-yaz; protokol ve abonelik faturası numarası yılın sayısından türetilir | `D/Tasks/TaskManager.cs:337`; `D/Agreements/ServiceAgreementManager.cs:76-88` | B-019, B-108 |
| Geri alınamaz migration'lar: `Fix_TaskNumberUnique` eski görev kodlarını kaybeder; `A1_DocumentsCore` silinmiş belgeleri diriltmiş olabilir; `RenameDemoRequestsToRegistrationRequests` yedi sütunu düşürdü | Migration dosyaları | B-016 |
| Sürüm notu yayın tohumu yalnız tablo boşken koşar; tablo taşınmazsa bütün notlar onaylı sayılır | `DbC:3042-3055` | B-015 |
| "Bir kez koştu" bayrakları ayar tablosundadır (`Platform.Backfills.*`) | `D/Settings/PlatformSettings.cs:414-458` | B-014 |

**En riskli on tablo kümesi (07):** 1) gider ve gelir; 2) proje ve hibe tahsilat dilimleri; 3) fatura, kalem, ödeme; 4) kullanıcılar ve verilmiş izinler; 5) hibe başvurusu ve on iki alt tablosu; 6) belge dosyaları, ekleri ve disk; 7) görevler; 8) bildirimler ve "gönderildi" izleri; 9) şifreli alan taşıyan üç tablo; 10) protokol, rıza ve abonelik faturası.

**Raporlar arası hüküm farkı.** 06 `AiDraftBatches` ve `AiDecisionTraces` için "taşıma", kurumun sağlayıcı ayarı için "sil" der; 07 sırasıyla TAŞI, ARŞİVLE, DÖNÜŞTÜR der. Denetim tabloları için 05 "salt okunur arşiv", 07 alan geçmişi için DÖNÜŞTÜR der. Kesin hüküm EK-B'de verilmelidir.

**Ölçüm sorguları:** S0 satır sayısı ve boyut · S1 şema sürümü · S2 veritabanı ayarları · S3 yetim kayıt · S4 silinmiş üstün yaşayan altı · S5 kiracı uyuşmazlığı · S6 kur defteri ve para mutabakatı · S7 yinelenen kullanıcı · S8 saat tabanı · S9 kurum kimliği çelişkisi · S10 metin uzunlukları · S11 kaldırılan modüller ve şifreli satırlar · S12 alan geçmişinin derinliği.

---

## 8. İşletim durumu

| Konu | Bugün | Etiket |
|---|---|---|
| Dağıtım | Elle: paket üretilir, dosyalar Plesk'e yüklenir, `App_offline.htm` ile durdurulur, DbMigrator proje dizininden koşturulur | Eski kayıt |
| Barındırma modeli | Depo `OutOfProcess` der (`W/web.config:32`); dağıtım belgesi `InProcess` der | Çelişki; canlı DOĞRULANMADI (B-100) |
| Kurulu sürüm | Son paket hedefi `552409ce`; sonraki migration'lar canlıda olmayabilir | DOĞRULANMADI |
| Yedek ve geri dönüş | Ağustos–eylül belgelerinde yazılı; ana kılavuzda ve 11-07 sonrası belgelerde yok. Hiçbir belgede geri yükleme provası yok | KANIT (belge); B-034 |
| Sunucuda korunacaklar | `appsettings.secrets.json`, `openiddict.pfx`, `App_Data/uploads`, `App_Data/feedback-uploads`, `App_Data/DataProtection-Keys`, `Logs`. Kılavuzdaki liste `feedback-uploads`'ı atlar | KANIT |
| CI | Yok. Tek kapı `scripts/publish-release.ps1:97-101` içindeki `dotnet test`; `-SkipTests` ile atlanır; ön yüz testlerini koşmaz | KANIT (B-097) |
| Test | Bellek içi SQLite + `CreateTables()`: migration'lar testte hiç koşmaz. Yetki her zaman açık sayılır. İki gerçek sağlayıcı da sınanmaz. Uçtan uca test yok | KANIT (B-098) |
| Gözlem | Günlük dosyası dönmez (`W/Program.cs:44`). Elasticsearch isteğe bağlı. Dış izleme ve alarm belgede yok | KANIT (B-099) |
| Sağlık uçları | `/health/live` ve `/health/ready` hiçbir denetim yapmadan 200 döner; veritabanı kapalıyken de | `W/PlatformWebModule.cs:914-922` |
| İşçiler | 24 işçi Web sürecinde; son koşu kaydı yok; süreçler arası kilit yok; DbMigrator da yükler | KANIT (B-093) |
| İş kuyruğu | Veritabanında; işler: değerlendirme, PDF'ten görev, sözleşme okuma, webhook, anlık bildirim, e-posta | KANIT (B-017) |
| E-posta | Yayın derlemesinde SMTP; hata ayıklamada boş gönderici (`D/PlatformDomainModule.cs:94`). Canlıda gidiyor mu bilinmiyor | DOĞRULANMADI |
| Dış servisler | TCMB, Google ve Microsoft takvim, dört yapay zekâ sağlayıcısı ve kendi model ucu, müşteri webhook'ları, hibe kaynak siteleri, SMTP | KANIT |

**Yapılandırma anahtarları (yalnız adlar).** `App:SelfUrl` · `Database:Provider` · `ConnectionStrings:{Default,PostgreSql,SqlServer}` · `OpenIddict:Applications:*` · `OpenIddict:CertificatePassword` · `StringEncryption:DefaultPassPhrase` · `Settings:Abp.Mailing.*` · `WebPush:{PublicKey,Subject,PrivateKey}` · `Calendars:{Google,Outlook}:{ClientId,ClientSecret}` · `OpenAI:{ApiKey,Model}` · `Platform:Performance:TenantRateLimitPerMinute` · `Serilog:Elasticsearch:Uri`. `appsettings.secrets.json` ortam değişkenlerini de ezer (`W/Program.cs`).

**Kesimde yaşaması gereken adresler.** `/ical/u/{token}.ics`, `/Share/{token}`, `/Paylasim/{token}`, `/f/{slug}`, `/Account/Protokol`, `/Account/ResetPassword`, `/Hibeler`, `/Hibeler/{id}`, `/Hibeler/Randevu`, `/Calendars/Callback`, `/aydinlatma-metni`, `/gizlilik-politikasi`, `/sw.js` ve uygulama bildirimi. Randevu bağlantıları `App_Data` altındaki koruma anahtarlarına bağlıdır (`P/Hibeler/GrantMeetingLink.cs:11`).

---

## 9. Güvenlik ve gizlilik şüpheleri

Hiçbiri çalıştırılarak sınanmadı. Etiket sütunu neyin okunduğunu, neyin bilinmediğini ayırır.

| # | Konu | Kanıt | Etiket | Sicil |
|---|---|---|---|---|
| 1 | Kurum listesi adres, yetkili adı ve telefonu HTML kaçışı yapmadan basıyor olabilir. Bu alanları kurum yöneticisi düzenler; host oturumunda kalıcı betik riski doğar. Tablo yardımcısının kaçış yapıp yapmadığı bilinmiyor | `P/TenantManagement/Tenants/Index.js:191, 196-210`; `A/Tenants/TenantProfileUpdater.cs:68-70` | ŞÜPHE | B-038 |
| 2 | Servis çalışanı her başarılı HTML sayfasını kullanıcıya bağlı olmayan anahtarla saklar. Ortak bilgisayarda önceki kullanıcının sayfası çevrimdışı görünebilir | `W/wwwroot/sw.js:139-142` | ŞÜPHE | B-039 |
| 3 | `StringEncryption:DefaultPassPhrase` depoda boş. Canlıda da boşsa çerçevenin herkesçe bilinen varsayılanı geçerli olabilir | `W/appsettings.json:37` | DOĞRULANMADI | B-006 |
| 4 | Depoya işlenmiş yapılandırmada dolu sır alanları: yapay zekâ anahtarı (yer tutucu biçiminde), iki bağlantı dizesinde parola (yerel sunucu). Canlıdaki değerler bilinmiyor | `W/appsettings.json` | KANIT (depo) · DOĞRULANMADI (canlı) | B-037 |
| 5 | `openiddict.pfx` proje klasöründeyse derlemeye gömülür; istemci sırrı için tohumlayıcıda sabit varsayılan var | `W/Apya.Platform.Web.csproj:57-61`; `OpenIddictDataSeedContributor` | KANIT | B-037 |
| 6 | Boş veritabanında host yöneticisi parametresiz tohumlanır; çerçevenin varsayılan parolası geçerli olur. Canlıda değiştirildiği bilinmiyor | `DbM/ApyaPlatformDbMigrationService.cs:41` | ŞÜPHE | B-040 |
| 7 | Yapay zekâya aktarım izni host bağlamında sorulmaz: geri bildirim ön analizi kurum kullanıcısının metnini o kurumun izni olmadan gönderir | `AI/Domain/Security/AiOutboundGuard.cs:37-42` | KANIT | B-035 |
| 8 | Yapay zekâ iz tablosu maskelenmemiş özgün metni tutar ve kiracısızdır; maskeleme yalnız e-posta, telefon, TCKN, TR IBAN'ı kapsar; Belgeden doldur muaftır | `AI/Domain/Security/AiOutboundGuard.cs:44, 49-50` | KANIT | B-089 |
| 9 | Çalışmayan asistan ucu yayında; etkinleştirilirse izin, maske, kota ve iz atlanır | `A/Agentic/AiAssistantAppService.cs`; `W/PlatformWebModule.cs:710-712` | KANIT | B-090 |
| 10 | `client_id = ai_agent` talebi yapay zekâ kullanım iznini koşulsuz verir; "Finance" talebi bütçe görüntülemeyi verir. Bu talebi üreten istemci bulunamadı | `A/Permissions/AiAttributePermissionValueProvider.cs` | KANIT (kod) · DOĞRULANMADI (istemci) | B-085 |
| 11 | KVKK açık rıza kaydı yanıta bağlı değil: kaynak alanı adres parçasıdır, IP ve tarayıcı bilgisi yoktur, adres sonradan değişebilir | `A/DynamicAssets/ResponseAppService.cs:163-175`; `A/Consents/ConsentAppService.cs:28-49` | KANIT | B-036 |
| 12 | Düz metin saklananlar: webhook imza sırrı, anlık bildirim cihaz anahtarları, iCal abonelik adresi, kalıntı tablodaki IBAN. Koruma anahtarları diskte şifresiz | `D/DynamicAssets/Webhooks/WebhookSubscription.cs:30`; `W/PlatformWebModule.cs:420-429` | KANIT (07 webhook için ŞÜPHE demişti; §0.3'te okundu) | B-076, B-083 |
| 13 | `GrantLead` kiracısızdır; IP ve tarayıcı bilgisi tutar. Paylaşım erişim günlüğü IP'yi tuzsuz SHA-256 ile özetler | 01; 04 | KANIT | B-051, B-076 |
| 14 | Bürünme gerekçesiz ve süresizdir; salt okunur kapısından muaftır | `D/Tenants/ImpersonationTargetFinder.cs:54` | KANIT | B-081 |
| 15 | Gemini anahtarı adres sorgusunda taşınır | `AI/Application/Providers/GeminiProvider.cs:39` | KANIT | B-088 |
| 16 | `SimulateAuth` sayfası üründe sahte takvim bağlantısı oluşturabilir; dış CDN yükler | `A/Calendars/CalendarAppService.cs:439-447, 488`; `P/Calendars/SimulateAuth.cshtml:10, 37` | KANIT | B-060 |
| 17 | Eski kayıtlarda takvim belirteci düz metin olabilir; çözme hatası yutulur | `D/Calendars/CalendarTokenProtector.cs:39-52` | ŞÜPHE | B-005 |
| 18 | Saklama süresi dolan belge imha edilmez; anonim form yanıtları ve rıza kayıtları için saklama kuralı yok | 04 | KANIT | B-075 (KARAR K-13, KARAR K-27) |

Kiracı süzgecinin elle kapatılması §4.3'tedir. Kurumlar arası sızıntı **kanıtlanmadı**; S5 sorgusu ölçer.

---

## 10. Korunmaya değer olanlar

| Alan | Korunacak | Kanıt |
|---|---|---|
| Hibe | Aşamanın olgulardan hesaplanması | `A/Grants/GrantFilePhaseResolver.cs:14-84` |
| Hibe | Onaylı sözleşmenin projeden önce yazılması (çift proje önlenir); onaylı rapor olmadan dilim ödenmemesi | `A/Grants/GrantContractAppService.cs:134-138`; `D/Grants/GrantTrancheManager.cs:30-45` |
| Hibe | Bugün ekranı: en çok üç iş, "iş şu an kimde"; çağrı kapatma zinciri; kaynak taraması; Excel gidiş-dönüşü | 01, 08 |
| Yapay zekâ | Sözleşmeden plan ve Belgeden doldur: kaynak sayfa, alıntı, güven, satır satır onay | `A/Grants/GrantContractAppService.cs:187, 209`; `A/Grants/FirmDataExtractionAppService.cs` |
| Yapay zekâ | Tek çıkış kapısı (izin, maske, kota, iz tek yerde); doğru ay dönüşü | `AI/Application/Providers/AiGateway.cs`; `AI/Domain/Tenants/TenantAiSettings.cs:70-84` |
| Finans | Kesinti → "Bütçeye işle" → revizyon akışı; fatura iptali ve ödeme geri alma; para birimine göre gruplayan gider sorgusu | `D/Invoices/InvoiceManager.cs:223-257`; `A/Expenses/ExpenseAppService.cs` |
| Proje | Kapalı projeye yazmayı kesen tek kapı; özel görevin bürünmeye kapalı olması | `D/Projects/Project.cs:321` |
| Belge | Belge listesi: sayfalı, izdüşümlü, toplu ad çözümlü | 04, 09 |
| Bildirim | "Bir kez yayınla" + `GroupKey`; tek tür kaydı; partili saklama silmesi | `D/Notifications/NotificationManager.cs:137` |
| Yetki | Modül adıyla tanımlı hazır roller; paket tavanı denetçisi | `A/Tenants/TenantRoleTemplates.cs`; `A/Tenants/PackagePermissionStateChecker.cs` |
| Ön yüz | `tokens.css`, `httpClient`, `optimisticList`, `useDirtyGuard`, `storageScope`, `apya.confirm`, `apya.busy`, `apya-modal-a11y`, `mountIsland` | `JS/styles/tokens.css`; `W/wwwroot/js/apya-confirm.js` |
| Veri | İki sağlayıcının modeli özdeş; gerekçeli kapsayan indeksler; kiracı başına hız sınırı | `DbC:1596-1640, 1936-1967` |
| Test | Demo dünyası tohumu (30 kurum, 150 proje); finans ve hibe kural testleri; iç bağlantı ve SignalR sözleşme testleri | `DbM/DemoWorld/DemoWorldSeeder*.cs` |
| İşletim | `/Admin/SystemHealth`; yavaş istek ve yavaş SQL kaydı | `EF/EntityFrameworkCore/SlowQueryInterceptor.cs` |
| Adresler | Herkese açık adresler ve belirteçler (form, paylaşım, iCal, katalog, randevu) | §8 |

---

## 11. Rakip görünümü

Erişim tarihi 2026-12-24. Yalnız herkese açık sayfalar okundu; hiçbir ürün denenmedi. **"Görülmedi"** incelenen sayfada geçmediğini anlatır; üründe **yok** demek değildir. Ayrıntı ve kaynak bağlantıları rakip taraması raporundadır.

| Ürün | Kime | Öne çıkan | Hibe sonrası yürütme | Danışman–müşteri modeli | Türkçe / TR fonu | Fiyat (kamuya açık) |
|---|---|---|---|---|---|---|
| Instrumentl | ABD STK'ları, danışmanlar | Eşleştirme, takvim, görev, alıntılı taslak; sözleşme mektubundan rapor görevi | Bütçe–gerçekleşen yalnız en üst pakette | Müşteri başına ayrı proje | Görülmedi | Aylık $299 / $499 / $999 (yıllık peşin) |
| Grantable | Hibe yazan kurum ve ajanslar | Kütüphane, taslak, kontrol listesi | Görülmedi | Agency Hub eklentisi ($300/ay) | Görülmedi | Ücretsiz / $50 / $150 ay |
| OpenGrants | ABD ağırlıklı arayanlar | Uygunluk puanı ve **eksik bayrağı**, Kanban | Yalnız kazanılan tutar | Hibe yazarı pazaryeri | Görülmedi | Aylık $9'dan |
| Fluxx Grantseeker | STK | Görev, bütçe (verilen–harcanan–kalan), rapor takvimi | Var | Çok müşterili kullanım görülmedi | Görülmedi | Güncelliği DOĞRULANMADI |
| Submittable | Fon verenler | Başvuru portalı, inceleme | Fon veren tarafı | Fon veren merkezli | DOĞRULANMADI | DOĞRULANMADI (sayfa 403 döndü) |
| EMDESK | AB konsorsiyumları | İş paketi ve ortak bütçesi, planlanan–gerçekleşen | Var; keşif sunmaz | Konsorsiyum yapısı | Görülmedi | Kullanıcı başına aylık €15 |
| AB Funding & Tenders Portal | Bütün AB başvurucuları | Resmî arama, başvuru, rapor | Var (resmî) | Rol yetkisi | DOĞRULANMADI | Ücretsiz. API ile başvuru ve rapor **gönderilemez** (üçüncü taraf kaynak) |
| KAYS · KOSGEB KBS · TÜBİTAK PBS/PRODİS | Türkiye başvurucuları | Resmî başvuru ve izleme | Ekran akışları DOĞRULANMADI | Yetkili ve rol tanımları | Evet | Ücretsiz |
| Proje Sihirbazı | KOBİ, üniversite, STK, danışmanlık | Bölüm bölüm taslak; "hakem modu"; eksik bilgiyi tahmin etmez, sorar | Görülmedi | Çok müşterili yapı görülmedi | Evet | Sayfada yok |
| Hibe Sepeti / Hibe Zekâ | İşletme, mali müşavir, oda | Uygunluk soruları, ön değerlendirme raporu, randevu | Görülmedi | Danışman modülü var | Evet | Sayfada yüklenmedi |
| TeşvikApp | İhracatçı, e-ticaret | Evrak toplama, durum panosu, atanmış uzman | Görülmedi | Atanmış uzman | Evet | 41.500 ₺ / 76.500 ₺ / 108.000 ₺ (3 / 6 / 12 ay) |
| HibeAI · Hibeal · Girişim Desteği · HibeAvcısı | Şirket, KOBİ, girişimci | Profil → puanlı eşleşme | Görülmedi | Partner programı (Hibeal) | Evet | Çoğunda belirtilmemiş |

GrantHub'ın 31.01.2026'da kapatıldığı duyurulmuş (yalnız arama özeti). ClickUp, monday.com ve Asana hibe şablonu sunan genel araçlardır.

**Bulunamadı:** Türkiye'de dernek ve vakıf odaklı, keşiften kapanışa (harcama uygunluğu ve dönem raporu dahil) giden özel sektör platformu. Arama sınırlıdır; bundan "yoktur" sonucu çıkarılamaz.

**Ortak iyi yapılanlar:** profile göre eşleştirme · son tarih takibi ve bildirim · aşamalı başvuru hattı · kendi belgelerinden taslak (en iyilerinde kaynak alıntısı) · merkezî belge deposu.

| Rakiplerde görülen ortak boşluk | APYA Platform'un bugünkü durumu |
|---|---|
| Keşiften kapanışa zincir kopuk ya da pahalı | Zincir tek üründe var; ama iki proje kurma yolu, üç tahsilat kaydı ve üretilmeyen rapor takvimiyle kırık (§4.1) |
| Kalem bazında harcama uygunluğu görülmedi | APYA Platform'da da yok |
| Danışman ile kurumun aynı dosyada çalışması zayıf | Var; ama yazma işlerinin çoğu yalnız danışmanda (§4.6) |
| Önceliklendirilmiş "bugün ne yapmalıyım" ekranı görülmedi | Hibe Bugün var; üç başlangıç ekranından biri (B-101) |
| Yapay zekâ çıktısında açık onay adımı nadir | Sözleşmeden plan ve Belgeden doldur satır satır onay ister; kaynak taraması istemez (B-086) |
| Türkçe + yerel kural + STK birleşimi eksik | Ürünün hedef kitlesi; kanıtı pazarda değil, üründe aranmalı |

Rakip bilgisi sayfa beyanıdır; kesinleştirmek için deneme hesabı ya da kullanıcı görüşmesi gerekir.

---

## 12. Bulgu sicili

Sıra: önce P0 (B-001 – B-041), sonra P1 (B-042 – B-113), P2 (B-114 – B-129), P3 (B-130 – B-133). Öncelik README tanımına göredir. Güvenlik ve veri kaybı bulgularında doğrudan sızıntı, kayıp ya da taşıma engeli doğuranlar P0, sıkılaştırma düzeyinde kalanlar P1 sayıldı. Durum sütunu kodun okunma durumunu verir; canlıdaki büyüklük ayrıca belirtilir.

| Kimlik | Alan | Bulgu | Kanıt | Etki | Öncelik | Durum |
|---|---|---|---|---|---|---|
| B-001 | Veri | Denetim günlüğü saklama işi eski `AbpAuditLogs` satırlarını her gün kalıcı siler. Alan geçmişi tabloları veritabanı düzeyinde kademeli silinir. Görev geçmişi ekranı bu tablolardan okur | `D/Telemetry/TelemetryRetentionWorker.cs:37, 54-56, 64-66, 80-101`; `SnapMS:17024-17045`; `A/Tasks/TaskAppService.cs:1296`; `P/Admin/Feedback/Settings.cshtml:106-109` | Taşınacak geçmiş her gün azalır. Süre host ekranından kod değişmeden uzatılabilir | P0 | KANIT (kod). 09 ve 10 alt satır silinmesini DOĞRULANMADI saymıştı. İşin canlıda fiilen koştuğu DOĞRULANMADI (B-092) |
| B-002 | Kimlik | Yinelenen kullanıcı adı temizleyicisi yalnız hiçbir yerden çağrılmayan servistedir. Ad ve e-posta tekilliği yalnız uygulama kodundadır; genel tekil indeks yok | `D/Data/PlatformDbMigrationService.cs:91-96`; `DbM/DbMigratorHostedService.cs:39`; `D/PlatformDomainModule.cs:80-90` | Canlıda yinelenen ad olabilir; yeni sistemde tekil indeks kurulamaz, giriş karışır | P0 | KANIT (kod) · sayı DOĞRULANMADI (S7) |
| B-003 | Yeni depo | Gerçek veritabanı sağlayıcısı, migration, DbMigrator ve Web giriş noktası yok. Şema uyum testi yalnız PostgreSQL anlık görüntüsüne bakar; canlı SQL Server'dır | Başlatan oturumun yeni depo okuması (`9ec52ed`, `17a9f4f`) | "Aynı veritabanı, yeni çalışma zamanı" bugün çalıştırılamaz | P0 | KANIT |
| B-004 | Yeni depo | Eşitleme noktası `37d91e99`. Sonraki işler (beş `GrantHistory*` varlığı ve sonrası) yeni depoda yok | Başlatan oturum; son migration `…_Hibe_ProgramGecmisi` | Eski şemada olup yeni modelde olmayan tablolar var | P0 | KANIT |
| B-005 | Şifre | Eski şifreli alanlar yeni şifreleme servisiyle okunamaz: yapay zekâ sağlayıcı anahtarı, takvim belirteçleri, takvim akışı belirteci, olası SMTP parolası. Çözme hatası bugün de yutulur | Yeni depodaki sınıf yorumu; `AI/Application/Providers/AiProviderCredentialStore.cs:28-50`; `D/Calendars/CalendarTokenProtector.cs:39-52`; `A/Calendars/IcalFeedAppService.cs:64-84` | Çevrilmezse takvim bağlantıları ve akışlar kopar | P0 | KANIT · KARAR K-05 |
| B-006 | Şifre | `StringEncryption:DefaultPassPhrase` depoda boş; canlıdaki değer bilinmiyor | `W/appsettings.json:37`; `docs/deployment/plesk-windows.md` | Parola elde değilse şifreli satırlar çevrilemez; boşsa şifreleme zayıftır | P0 | DOĞRULANMADI |
| B-007 | Aktarım | Uygulamanın dışa/içe aktarması taşıma aracı değildir: yalnız host, 1.000 / 10.000 satır tavanı, kimlik korunmaz; belge dosyası, sürüm, form yanıtı, rıza aktarılmaz. Form içe aktarma yeni blok kimliği üretir | `W/Transfer/TransferAccess.cs:36`; `W/Import/ExcelImport.cs:104, 236-238`; `W/Export/ExcelTable.cs:26`; `P/DynamicAssets/Index.cshtml.cs:47-102` | Taşıma için ayrı araç gerekir; kurum kendi verisini alamaz | P0 | KANIT |
| B-008 | Dosya | Dosyalar tek düz klasörde GUID adıyla; özet yalnız bir tabloda ve boş geçilebilir. 2026-08-31 dağıtımında `uploads` kalıcı kaybedildi (kod yorumu). En az 15 varlık dosya adı taşır | `A/Storage/IUploadedFileRootFolderProvider.cs:37`; `W/Services/LocalDiskUploadedFileStorage.cs`; `W/Billing/BillingFileStorage.cs` | Dosyasız satır beklenir; bütünlük doğrulanamaz | P0 | KANIT · eksik dosya sayısı DOĞRULANMADI |
| B-009 | Veri | Zorunlu bağlarda yabancı anahtar yok (ödeme → fatura, fatura → proje, görev → proje, dilim → gelir); CHECK kısıtı 0 | `DbC:1848-1893, 1903-1917`; 07 §3.2 | Yetim kayıt; yeni şemada anahtar kurulamaz | P0 | KANIT · yetim sayısı DOĞRULANMADI (S3, S4) |
| B-010 | Kiracı | Host kaydından kurum verisine kademeli silme: program → çağrı → başvuru ve ilgi | `DbC:920, 1159, 1372` | Katalog fiziksel silinirse bütün kurumların başvuruları silinir; "boşalt-yeniden yükle" adımı bunu tetikler | P0 | KANIT |
| B-011 | Kiracı | 32 tablo kiracı kimliği taşımaz (kontrol listesi, bağımlılık, görev belgesi, takvim eşlemesi vb.). Host oturumu kurum projesine kiracısız sütun ve üye satırı yazar | `D/Tasks/TaskChecklistItem.cs:17`; `D/Tasks/TaskDependency.cs:6`; `A/Projects/BoardColumnAppService.cs:230`; `A/Projects/ProjectMemberAppService.cs:191, 257` | Kiracı sınırı üst kayda bakılarak türetilmek zorunda | P0 | KANIT · satır sayısı DOĞRULANMADI (S5). 02 ve 04'ün iki tablo iddiası §0.3'te düzeltildi |
| B-012 | Kiracı | Kiracı süzgeci elle kapatılır: 34 + 45'ten fazla yer; koşulu eksik sorgular var | `A/Grants/GrantApplicationWizardAppService.cs:358-361, 390-394, 560-567`; `A/Grants/GrantAppealAppService.cs:486-502`; `A/Grants/GrantMyApplicationsAppService.cs:102` | Tek satır unutulursa kurumlar arası sızıntı | P0 | KANIT (yapı) · sızıntı ŞÜPHE |
| B-013 | Zaman | Saat tabanı karışık: çoğu sütun yerel saat, bazıları işaretsiz UTC | `A/Calendars/CalendarTimes.cs:9-11`; `D/Notifications/Notification.cs:96, 104, 121`; `D/DynamicAssets/AppDocument.cs:224` | Toptan çevrim son tarihleri kaydırır | P0 | KANIT · sunucu saat dilimi DOĞRULANMADI · KARAR K-25 |
| B-014 | Taşıma | "Gönderildi" hafızası kayıtların içindedir: `GroupKey` (silinmiş bildirimler dahil), görev ve belge uyarı bayrakları, hibe bildirim günlüğü, ayar tablosundaki özet ve `Backfills.*` kayıtları, abonelik uyarı alanları | `D/Notifications/NotificationManager.cs:137`; `D/Settings/PlatformSettings.cs:414-458`; `W/Tenants/SubscriptionExpiryWorker.cs:32` | Taşınmazsa herkese yeniden bildirim gider; açılışta koşan işçi paketi yanlış düşürebilir | P0 | KANIT |
| B-015 | Taşıma | Sürüm notu yayın tohumu yalnız tablo boşken koşar | `DbC:3042-3055`; 07 §9 | Tablo taşınmazsa bütün sürüm notları onaylı sayılıp yayınlanır | P0 | KANIT |
| B-016 | Taşıma | Geri alınamaz, veri değiştiren migration'lar var; canlıya hangilerinin uygulandığı bilinmiyor | `20261211114429_Fix_TaskNumberUnique`; `20260817125419_A1_DocumentsCore`; `20260905205359_RenameDemoRequestsToRegistrationRequests` | Şema yükseltmesinden önce kanıtlanmış yedek şart | P0 | KANIT · canlı sürüm DOĞRULANMADI (S1) |
| B-017 | Taşıma | İş kuyruğundaki satırlar ABP ve .NET tür adlarına bağlıdır | `D/PlatformDomainModule.cs:51`; 10 §3.2 | Taşınamaz; kesimden önce boşaltılmalı | P0 | KANIT |
| B-018 | Taşıma | DbMigrator tek veritabanını yükseltir. `AbpTenantConnectionStrings` doluysa o kurumun verisi başka yerdedir | `DbM/ApyaPlatformDbMigrationService.cs:29-43` | Bir kurum taşımanın dışında kalabilir | P0 | DOĞRULANMADI (S11) |
| B-019 | Numara | Protokol ve abonelik faturası numarası "yılın sayısı + 1" ile üretilir. Protokol özeti bayt bayt aynı HTML'e bağlıdır | `D/Agreements/ServiceAgreementManager.cs:76-88`; `D/Billing/SubscriptionInvoiceManager.cs:68-76`; `A/Agreements/ProtocolRenderer.cs:104-115` | Yinelenen numara olabilir; HTML üretimi değişirse özet doğrulaması düşer | P0 | KANIT · yinelenme ŞÜPHE |
| B-020 | Kimlik | Parolanın baş ve son boşluğunu kırpan özel kural | `D/Identity/ApyaIdentityUserManager.cs:81-137` | Yeni sistem aynı kuralı uygulamazsa bazı kullanıcılar giremez | P0 | KANIT |
| B-021 | Form | Form şeması sürümlenmez; yanıtlar blok GUID'iyle anahtarlıdır | `A/DynamicAssets/FormAppService.cs:136-139, 346-361`; `JS/form-builder.jsx:724` | Blok kimliği değişirse eski yanıtlar okunamaz | P0 | KANIT |
| B-022 | Kiracı | Kurum silme yumuşaktır; ekran "kalıcı olarak silinecek" der. Temizlik yoktur: kullanıcılar, profil, abonelik, iş verisi ve dosyalar sahipsiz kalır. Aynı e-postayla yeni talep açılamaz | `P/TenantManagement/Tenants/Index.js:101-116`; `D/RegistrationRequests/RegistrationRequestManager.cs:141-148` | Silinmiş kurumların verisi veritabanında durur | P0 | KANIT · KARAR K-06 |
| B-023 | Para | Hibe tutarları para birimsizdir | `DbC:907, 1155, 1177, 1465, 1372` | Tutarın birimi bilinemez | P0 | KANIT · KARAR K-10 |
| B-024 | Para | Hibe dosyası ekranları ₺ simgesini sabit yazar; etkinlik kaydına kalıcı metin olarak da girer | `P/Grants/Implementation.js:37, 230-232`; `P/Grants/DetailHost.js:131, 160, 243`; `P/Grants/Appeal.js:260`; `P/Grants/_GrantFileSummary.cshtml:33`; `A/Grants/GrantActivityRecorder.cs:38` | Avro ya da dolar hibesi ₺ görünür | P0 | KANIT |
| B-025 | Para | Eski dönüştürme yolu para birimini geçirmez; proje TRY açılır. Proje formu da hep TRY'dir | `A/Grants/GrantApplicationConversionAppService.cs:205-219` (03: `:205-223`); `D/Projects/ProjectManager.cs:27`; `P/Projects/CreateModal.cshtml:235` | Dövizli hibenin projesi ₺ ile yürür | P0 | KANIT |
| B-026 | Para | Aynı tahsilat üç ayrı kayıttadır: hibe dilimi, proje tahsilatı, gelir kaydı. Eşitleme yalnız raporlar | `A/Grants/GrantApplicationConversionAppService.cs:293-309`; `D/ProjectBudgets/GrantLedgerSync.cs`; `A/Grants/GrantImplementationAppService.cs:444-476` | Çift sayım ve uyuşmayan toplam | P0 | KANIT · KARAR K-09 |
| B-027 | Para | Sözleşme onayıyla proje kuran yeni yol tahsilat dilimi, kaynak kalem bağı, gösterge ve üye üretmez | `A/Grants/GrantContractAppService.cs:122-159`; `D/Grants/GrantContractProjectWriter.cs:44-99` | Yeni projelerde hibe–proje para bağı kurulmaz; her gün onarılacak veri birikir | P0 | KANIT |
| B-028 | Para | Farklı para birimindeki ham tutarlar çevrilmeden toplanır (en az sekiz sınıf; denetim belgesi 24 nokta saydı) | `PBA:97, 124, 126-127`; `A/ProjectBudgets/BudgetRiskEvaluator.cs:345-347`; `A/Projects/ProjectAppService.cs:791-795, 813-823`; `A/Dashboard/DashboardAppService.cs:121, 476, 741-752`; `P/Finance/Index.cshtml.cs:950`; `docs/denetim/fin-02-bookamount-karar.md` | Yanlış toplam ve yanlış gerçekleşme | P0 | KANIT |
| B-029 | Para | Kur defteri: migration koşulsuz `BookAmount = Amount, BookRate = 1` yazdı. Kur bulunamazsa 0 yazılır ve işaret konmaz | PG `20260901111056_AddFxLedgerFields:103-104`, MS `20260901111114_AddFxLedgerFields`; `D/ProjectBudgets/FxLedgerStamper.cs:44-47`; `P/Finance/Index.cshtml.cs:1161` | TRY dışı eski kayıtlarda ₺ karşılığı yanlış | P0 | KANIT · satır sayısı DOĞRULANMADI (S6) · KARAR K-08 |
| B-030 | Para | Kur çözümü: sözleşme kuru kayıt para birimine bakılmadan uygulanır; çapraz kur yok; host yeniden hesaplarken bütün kurumların kurları görünür | `D/ProjectBudgets/FxRateResolver.cs:50-54, 92-122`; `A/ProjectBudgets/ProjectFxAppService.cs:134` | Yanlış kurla damgalama | P0 | KANIT (kod) · etkisi ŞÜPHE |
| B-031 | Para | Ödeme penceresi kalanı değil fatura toplamını önerir; servis fazla ödemeyi kabul eder; aynı referanslı ikinci ödeme sessizce yok sayılır, ekran "kaydedildi" der | `P/Invoices/PaymentModal.cshtml.cs:63`; `D/Invoices/InvoiceManager.cs:163` | Fazla ya da kayıp ödeme kaydı | P0 | KANIT |
| B-032 | Para | Tahsil edilmiş dilim korumasız silinir. Kalem silme faturaya ve göreve bakmaz; kalem tutarı revizyon kaydı olmadan değişir | `PBA:636`; `P/Finance/_PanelTranches.cshtml:173`; `D/ProjectBudgets/ProjectBudgetManager.cs:113-128` | Tahsilat ve bütçe geçmişi kaybolur | P0 | KANIT |
| B-033 | Para | Proje silinince gider, gelir, fatura, kalem ve dilimler yaşar | `A/Projects/ProjectAppService.cs:359-372`; `A/Invoices/InvoiceAppService.cs:287` | Sahipsiz finans kaydı; toplamlara girer | P0 | KANIT |
| B-034 | İşletim | Yedek ve geri dönüş adımları yalnız eski belgelerde; hiçbir belgede geri yükleme provası yok. Korunacaklar listesi `feedback-uploads`'ı atlar | `docs/deployment/` | Yedeğin geri yüklenebildiği kanıtlı değil | P0 | KANIT (belge) · canlı uygulama DOĞRULANMADI |
| B-035 | Gizlilik | Yapay zekâya aktarım izni host bağlamında sorulmaz; izin metni sürümü denetlenmez | `AI/Domain/Security/AiOutboundGuard.cs:37-42`; `D/Consents/AiTransferConsentChecker.cs:37` | Kurum kullanıcısının metni izinsiz yurt dışına gidebilir | P0 | KANIT · KARAR K-27 |
| B-036 | Gizlilik | Açık rıza kaydı yanıta bağlı değil. Bozuk yayın ayarı sessizce "kısıt yok" olur; KVKK zorunluluğu düşer | `A/DynamicAssets/ResponseAppService.cs:163-175`; `A/Consents/ConsentAppService.cs:28-49`; `A/DynamicAssets/FormPublishSettings.cs:35-39` | Rızanın hangi yanıta ait olduğu kanıtlanamaz | P0 | KANIT |
| B-037 | Güvenlik | İşlenmiş yapılandırmada dolu sır alanları; `openiddict.pfx` derlemeye gömülebilir; istemci sırrı için sabit varsayılan | `W/appsettings.json`; `W/Apya.Platform.Web.csproj:57-61` | Sır sızıntısı riski; canlı değerler döndürülmeli | P0 | KANIT (depo; değerler yer tutucu ve yerel) · canlı DOĞRULANMADI |
| B-038 | Güvenlik | Kurum listesinde kaçışsız basılan alanlar | `P/TenantManagement/Tenants/Index.js:191, 196-210`; `A/Tenants/TenantProfileUpdater.cs:68-70` | Host oturumunda kalıcı betik çalışabilir | P0 | ŞÜPHE |
| B-039 | Güvenlik | Servis çalışanı HTML sayfalarını kullanıcıya bağlamadan saklar | `W/wwwroot/sw.js:139-142` | Ortak bilgisayarda başkasının sayfası görünebilir | P0 | ŞÜPHE |
| B-040 | Güvenlik | Boş veritabanında host yöneticisi çerçevenin varsayılan parolasıyla tohumlanır | `DbM/ApyaPlatformDbMigrationService.cs:41` (05'in gösterdiği `D/Data/PlatformDbMigrationService.cs:119-122` çağrılmayan servistedir) | Parola değiştirilmediyse yönetici hesabı açık | P0 | ŞÜPHE · canlı DOĞRULANMADI |
| B-041 | Veri | Çevrimdışı masraf kuyruğu tarayıcıda tutulur | `JS/expense/hooks/offlineQueue.js` | Alan adı değişirse gönderilmemiş masraflar kaybolur (kapsamı dar) | P0 | KANIT |
| B-042 | Hibe | Aşama dört eksende tutulur; iki eksen arasındaki kayma biliniyor (onarım tohumu ve hizalayıcı var). Geçişler kapısızdır ve geri gidebilir | `A/Grants/GrantFilePhaseResolver.cs:14-84`; `D/Grants/GrantApplication.cs:64-176`; `D/Grants/GrantApplicationStepRepairDataSeedContributor.cs:127`; `D/Grants/GrantApplicationStepAligner.cs:80` | Ekranlar farklı aşama gösterir | P1 | KANIT |
| B-043 | Hibe | "Sıradaki iş" iki kuralla hesaplanır | `A/Grants/GrantNextActionResolver.cs`; `A/Grants/GrantTodayAppService.cs:189-260, 413-440` | Bugün ile dosya başlığı çelişir | P1 | KANIT |
| B-044 | Hibe | Hibeden proje kuran iki yol farklı proje üretir; hiçbiri rapor takvimi kurmaz | `A/Grants/GrantApplicationConversionAppService.cs:136-335`; `A/Grants/GrantContractAppService.cs:122-159` | Projenin içeriği kurulduğu yola bağlıdır | P1 | KANIT |
| B-045 | Hibe | `GrantReportRule` rapor üretmez; tek rapor oluşturma danışmanın elle eklemesidir. Raporun dosya alanı yok | `A/Grants/GrantImplementationAppService.cs:117` | Rapor yükümlülüğü kendiliğinden doğmaz | P1 | KANIT |
| B-046 | Hibe | Rapor ve dilim yazımı yalnız danışmandadır; danışman her durumdan her duruma geçirir; kapalı dosya düzenlenebilir | `A/Grants/GrantImplementationAppService.cs:101-193, 128-141, 206-213, 321-323`; `P/Grants/Implementation.js:57-59, 78-84, 234` | Kurum rapor gönderemez | P1 | KANIT |
| B-047 | Hibe | Aşama şeridi takılır; kapanmış proje "Uygulamada" görünür ve iş üretir | `A/Grants/GrantFilePhaseResolver.cs:46-55`; `DS/Localization/Platform/tr.json:2252`; `A/Grants/GrantTodayAppService.cs:232` | Kapanış dosyaya yansımaz | P1 | KANIT |
| B-048 | Hibe | Başvuruyu yalnız danışman başlatır. İtirazda kurum tek başına ilerleyemez. Karar onayı alan değildir | `A/Grants/GrantInterestHostAppService.cs:177`; `A/Grants/GrantAppealAppService.cs:200-208, 347-353` | Danışman darboğazı | P1 | KANIT · KARAR K-18 |
| B-049 | Hibe | `AdvanceStageAsync` ucu açık ve kapısızdır; düğmesi gizlidir | `A/Grants/GrantApplicationHostAppService.cs:87` | Aşama arayüz dışından ilerletilebilir | P1 | KANIT |
| B-050 | Yetki | Hazır roller akışla uyuşmaz: Muhasebe hibe dilimini göremez ve gider ↔ belge eşleştiremez; kurum rollerindeki aktarım izni işlemez; "Paketim" hiçbir hazır rolde olmayan izni ister | `A/Tenants/TenantRoleTemplates.cs:49-51, 68, 80-100` | Rol tanımı işi yapmaya yetmez | P1 | KANIT |
| B-051 | Gizlilik | `GrantLead` kiracısızdır; IP ve tarayıcı bilgisi tutar | 01 | Saklama kuralı gerekir | P1 | KANIT |
| B-052 | Proje | Proje bazlı yetki yok; üyelik rolleri yetki vermez | `C/Permissions/PlatformPermissions.cs:46-90`; `A/Tasks/TaskAppService.cs:397-408` | Projeyi gören bütün projeleri görür | P1 | KANIT · KARAR K-16 |
| B-053 | Görev | Durum geçiş kuralı yok; "InReview" onay değildir, ekran "Testte" der | `D/Tasks/TaskItem.cs:219-231`; `P/Tasks/CreateModal.cshtml.cs` | Her durumdan her duruma geçilir | P1 | KANIT · KARAR K-17 |
| B-054 | Proje | Kapalı proje kilidi kısmidir | `A/Tasks/TaskAppService.cs:1530-1537, 1997, 2504`; `PBA`; `A/ProjectBudgets/ProjectFxAppService.cs` | Kapalı projede veri değişir | P1 | KANIT |
| B-055 | Görev | Görevin projesini değiştirmenin iki yolu farklı davranır; alt görevler eski projede kalır; bütçe kalemi bağı eski projeyi gösterir; kur damgası yenilenmez | `A/Tasks/TaskAppService.cs:1117-1125`; `D/Tasks/TaskManager.cs:385-392, 413-455`; `D/Tasks/TaskItem.cs:118-125` | Projeler arası yanlış bağ | P1 | KANIT |
| B-056 | Dosya | Kopyalanan görev ekleri aynı fiziksel dosyayı paylaşır; ek silinince dosya kalır | `D/Tasks/TaskManager.cs:519-526`; `A/Tasks/TaskAppService.cs:1590-1606` | Bir kaydın silinmesi diğerini etkileyebilir; artık dosya birikir | P1 | KANIT |
| B-057 | Görev | Güncelleme bütün kaydı değiştirir; istekte eşzamanlılık damgası yok | `JS/task-detail/taskUpdateDto.js` | Son yazan kazanır | P1 | KANIT |
| B-058 | Proje | Proje kodu düzenlemede tekillik denetimi yok | `A/Projects/ProjectAppService.cs:243-276` | Yinelenen proje kodu | P1 | KANIT |
| B-059 | Proje | "Harcanan" iki tanımlıdır; "Aktif proje" sayısı beklemede ve kapalı projeleri sayar | `A/Projects/ProjectAppService.cs:573, 789-835, 964` | Aynı ekranda çelişen sayı | P1 | KANIT |
| B-060 | Takvim | `SimulateAuth` sayfası üründe sahte bağlantı kaydı oluşturabilir | `A/Calendars/CalendarAppService.cs:439-447, 488` | Sınama sayfası yayında | P1 | KANIT |
| B-061 | Takvim | iCal akışı anonim istekte belirteci kiracı süzgeci açıkken arıyor | `A/Calendars/IcalFeedAppService.cs` (`RenderAsync`) | Kurum kullanıcısının takvim bağlantısı 404 dönebilir | P1 | ŞÜPHE |
| B-062 | Finans | Gerçekleşme en az sekiz yerde farklı paydayla hesaplanır; fatura ve ödeme hiç sayılmaz | `PBA`; `A/ProjectBudgets/BudgetRiskEvaluator.cs:345-347`; `A/Grants/GrantImplementationAppService.cs:502-511`; `A/Documents/ProjectTimelineAppService.cs:98, 122-139` | Ekrana göre değişen yüzde | P1 | KANIT · KARAR K-20 |
| B-063 | Finans | Fatura durumları yanıltıcı: "Sent" kısmi ödemedir; `Overdue` saklanmaz; iki gecikme tanımı; iptal gerekçesi nota eklenir | `D/Invoices/Invoice.cs:157, 166`; `A/Invoices/InvoiceAppService.cs:299` | Durum adı gerçeği anlatmaz | P1 | KANIT |
| B-064 | Finans | Alış faturası ile gider arasında saklı bağ yok; eşleşme proje + tutar + 30 günle sezilir | `A/Invoices/FinanceCrossCheck.cs:11-24` | Yanlış ya da kaçan eşleşme | P1 | KANIT |
| B-065 | Finans | Defter, bütçe kalemini 100 satır içinde bellekte süzer | `P/Finance/Index.cshtml.cs:477-483` | Süzülmüş liste eksik çıkar | P1 | KANIT |
| B-066 | Finans | Kaldırılan kasa, cari ve kur değerleme modüllerinin tabloları, sütunları, hata kodları ve menü kimliği durur; `AppCustomers` hâlâ okunur | `DbC:463, 479, 492, 508, 517, 659`; `DS/PlatformDomainErrorCodes.cs:44-65`; `D/Settings/PlatformSettings.cs:95, 602, 656` | Tablolar doğrudan düşürülemez | P1 | KANIT · satır sayısı DOĞRULANMADI (S11) · KARAR K-07 |
| B-067 | Finans | Kiracısız fatura ve kur satırı oluşabilir; kur indeksi tekil değildir; aynı TCMB kuru kurum başına kopyalanır | `DbC:689, 1867` | Kurun sahibi belirsiz | P1 | KANIT · KARAR K-11 |
| B-068 | Abonelik | Abonelik faturasında para birimi sütunu yok; KDV ve toplam saklanmaz; onaylanmış ödeme silinebilir | `DbC:2999-3040`; `D/Billing/SubscriptionInvoice.cs:107-125`; `P/Admin/Billing/Index.cshtml:360-430` | Kural değişirse eski fatura tutarı değişir | P1 | KANIT |
| B-069 | Form | "Dosya Yükleme" alanı yalnız dosya adını yazar; "İmza" düz metin kutusudur; önizleme gerçekmiş gibi gösterir | `JS/public-form.jsx:125-127`; `JS/form-builder.jsx:201, 213` | Kullanıcı dosyanın yüklendiğini sanır | P1 | KANIT · KARAR K-26 |
| B-070 | Belge | Sistem belge türleri host satırıdır; liste ve ayrıntı süzgeç açıkken okur | `A/Documents/DocumentFileAppService.cs:711-723, 812-815, 907-911, 1013-1015, 1130-1137`; `D/Documents/DocumentTypeDataSeedContributor.cs:14, 42` | Tür adı "—" görünür, tür alanları kaydedilmez | P1 | ŞÜPHE (yüksek güven; ekranda DOĞRULANMADI) |
| B-071 | Belge | Aynı klasörde aynı ad sessizce yeni sürüm olur. Çöp kutusundan geri alma eski silinmiş sürümleri diriltir | `A/Documents/DocumentAppService.cs:82-84`; `A/Documents/DocumentFileAppService.cs:150-196` | Yanlış "son sürüm" | P1 | KANIT |
| B-072 | Belge | En az yedi ek modeli; sürümleme ikisinde; belge ↔ hibe dosyası ve belge ↔ görev bağı yok; `DocumentAttachment`'ta hiç yabancı anahtar yok | 04 | Aynı dosya birden çok yerde, bağsız | P1 | KANIT |
| B-073 | Belge | Teslim paketini "Sent"e geçiren yok; dış alıcı güncel sürümü indirir; tek belge paylaşım bağlantısı açılmaz | `A/Documents/ExternalShareAppService.cs:243` | Teslim edilenin ne olduğu kanıtlanamaz | P1 | KANIT |
| B-074 | Belge | Zamanlanmış rapor işçisi rol bilgisi olmadan çalışır, yalnız PDF üretir, e-postada bağlantı yoktur, hata yutulur | `W/Documents/ScheduledReportWorker.cs:186` | Abone raporu almadığını bilmez | P1 | KANIT |
| B-075 | Belge | Fiziksel dosya hiç silinmez; saklama süresi dolan belge imha edilmez; form yanıtında yumuşak silme yok | 04 | Saklama ve imha kuralı uygulanmıyor | P1 | KANIT · KARAR K-13 |
| B-076 | Güvenlik | Webhook imza sırrı düz metin; teslim günlüğü tam yanıtı sınırsız ve kiracısız tutar; paylaşım günlüğünde tuzsuz IP özeti | `D/DynamicAssets/Webhooks/WebhookSubscription.cs:30`; `A/DynamicAssets/Webhooks/WebhookSubscriptionAppService.cs:48, 72-73` | Veritabanı okuyan sırrı ve yanıtları görür | P1 | KANIT |
| B-077 | Form | Gönderim sayacı artışındaki çakışma yakalanmaz | `A/DynamicAssets/ResponseAppService.cs:178-180` | Eşzamanlı iki gönderimden biri yanıtıyla düşebilir | P1 | ŞÜPHE |
| B-078 | Paket | Abonelik satırı yoksa sınırsız; paketin izin listesi boşsa tavan yok | `DbC:417-428, 431-460`; `A/Tenants/PackagePermissionStateChecker.cs` | Eksik kayıt en geniş yetkiyi verir | P1 | KANIT |
| B-079 | Paket | Paket özellikleri kuruma kopyalanır; paket sonradan değişirse kurum değeri eski kalır. Sözleşme planı kotası farklıdır | `A/Tenants/TenantPackageManager.cs:68`; `DS/Tenants/SalesPlanCatalog.cs` | İki doğru | P1 | KANIT |
| B-080 | Kimlik | Kullanıcı davet akışı yok; parolayı yönetici belirler | `W/wwwroot/js/apya-shell-actions.js:148-166` | Parola ikinci bir kişice bilinir | P1 | KANIT |
| B-081 | Kimlik | Bürünme gerekçesiz ve süresizdir; iki özel adda pasiflik denetimi atlanır; salt okunur kapısından muaftır | `D/Tenants/ImpersonationTargetFinder.cs:54`; `W/Controllers/ImpersonationController.cs:86-96` | Zayıf iz | P1 | KANIT |
| B-082 | Kimlik | Danışman host kullanıcısıdır; kendi müşterileriyle sınırlandığı görülmedi | 05 | Her danışman her kurumu görebilir | P1 | KANIT ("görülmedi") |
| B-083 | Kimlik | Oturum 90 gün kayan; iki adımlı doğrulama ve dış sağlayıcı yok; koruma anahtarları diskte şifresiz | `W/PlatformWebModule.cs:420-429, 445-446` | Uzun ömürlü oturum | P1 | KANIT · KARAR K-15 |
| B-084 | Veri | Ada bağlı bağlar: izin kaydı rol adını, alan izni rol adını, finans belgeleri "Finans" klasör adını kullanır | `A/Documents/FinanceDocumentAppService.cs:154-166`; 05 | Ad değişirse bağ kopar | P1 | KANIT |
| B-085 | Yetki | `ai_agent` ve "Finance" talepleri izin verir; üreten istemci bulunamadı | `A/Permissions/AiAttributePermissionValueProvider.cs` | Gizli yetki yolu | P1 | KANIT · istemci DOĞRULANMADI |
| B-086 | Yapay zekâ | Kaynak taraması koşullar sağlanınca insan onayı olmadan yayınlar | `D/Grants/GrantAutoPublishGate.cs`; `D/Grants/GrantSourceScrapeManager.cs:336` | Kuruma onaysız ulaşan tek yapay zekâ çıktısı | P1 | KANIT · KARAR K-22 |
| B-087 | Yapay zekâ | Ayar satırı yoksa kota sınırsız, kapatma anahtarı yok; tarama bütçesi kod sabiti; sağlayıcı ve model kaydedilmez | `AI/Domain/Cost/TenantQuotaCostPolicyEngine.cs:32-56`; `AI/Domain/Grants/GrantScrapeAi.cs:34`; `AI/Application/Providers/AiGateway.cs:25` | Maliyet hesaplanamaz ve sınırlanamaz | P1 | KANIT |
| B-088 | Yapay zekâ | OpenAI anahtarı yalnız yapılandırmadan okunur; ekrana girilen kullanılmaz; kurumun girdiği anahtar hiç kullanılmaz ama saklanır; Gemini anahtarı adres sorgusundadır | `AI/Application/PlatformAiApplicationModule.cs:36`; `AI/Application/Providers/AiProviderCredentialStore.cs:28-50`; `AI/Application/Providers/GeminiProvider.cs:39` | Ekran yanıltır | P1 | KANIT |
| B-089 | Gizlilik | Maskeleme dört türle sınırlı; Belgeden doldur muaf; görev çıkarımında istem enjeksiyonu temizliği yok; iz tablosu özgün metni tutar | `AI/Domain/Security/AiOutboundGuard.cs:44, 49-50`; `AI/Domain/TaskAiAgentManager.cs` | Kişisel veri dışarı gidebilir | P1 | KANIT |
| B-090 | Yapay zekâ | Çalışmayan asistan ucu yayındadır | `A/Agentic/AiAssistantAppService.cs`; `A/Apya.Platform.Application.csproj:28`; `W/PlatformWebModule.cs:710-712` | Etkinleşirse bütün denetimler atlanır | P1 | KANIT |
| B-091 | Yapay zekâ | Yapay zekâ gibi görünen ama olmayan parçalar | §4.7 | Kullanıcı sabit değeri tahmin sanır | P1 | KANIT |
| B-092 | İşçi | Dokuz günlük işçi hiç koşmayabilir: zamanlayıcı ilk kez bir dönem sonra ateşler; havuz her gün yenilenirse sayaç dolmaz. Hibe son tarih işçisi tam gün eşleşmesi arar | 10 §3.1; `W/Tenants/SubscriptionExpiryWorker.cs` yorumu | Son tarih hatırlatması, çağrı kapatma, bütçe uyarısı, saklama | P1 | ŞÜPHE · havuz ayarı DOĞRULANMADI |
| B-093 | İşçi | 24 işçi Web sürecinde; son koşu kaydı yok; süreçler arası kilit yok; DbMigrator da işçileri yükler | `D/PlatformDomainModule.cs:100-117`; `docs/deployment/deploy-delta-2026-11-19.md:83` | Duran işçi fark edilmez; iki süreç aynı işi iki kez yapar | P1 | KANIT |
| B-094 | Bildirim | Teslim günlüğü yok; e-postada kayda bağlantı yok; bazı gönderim hataları yutulur | `D/PlatformDomainModule.cs:94`; `docs/deployment/deploy-delta-2026-09-17.md:162` | Bildirimin ulaştığı bilinmez | P1 | KANIT · canlıda e-posta DOĞRULANMADI |
| B-095 | Bildirim | Üç ayrı alıcı çözücü; hibe önerisi bütün etkin kullanıcılara izin süzgeci olmadan gider | `A/Grants/GrantHostDispatchAppService.cs:312` | Yetkisi olmayan bildirim alır | P1 | KANIT |
| B-096 | Bildirim | 365 günden eski okunmuş ya da silinmiş bildirim kalıcı silinir | `DS/Notifications/NotificationConsts.cs:16` | "Bir kez" hafızası da gider | P1 | KANIT |
| B-097 | İşletim | Otomatik CI yok | `scripts/publish-release.ps1:97-101` | Kırık kod pakete girebilir | P1 | KANIT |
| B-098 | Test | Migration'lar testte koşmaz; yetki hep açık; gerçek sağlayıcı sınanmaz; uçtan uca test yok | 10 §4; 07 §1 | Şema ve yetki hataları testte görünmez | P1 | KANIT |
| B-099 | İşletim | Sağlık uçları denetimsiz 200 döner; dış izleme yok; günlük dönmez; p95 hesaplanamaz | `W/PlatformWebModule.cs:914-922`; `W/Program.cs:44`; `W/Middleware/SlowGetRequestAuditSelector.cs` | Arıza dışarıdan görülmez | P1 | KANIT |
| B-100 | İşletim | Barındırma modeli depoda `OutOfProcess`, belgede `InProcess` | `W/web.config:32`; `docs/deployment/plesk-windows.md` | Canlı ayar bilinmiyor | P1 | KANIT (çelişki) · canlı DOĞRULANMADI |
| B-101 | Kabuk | Üç başlangıç ekranı örtüşür; açılış ekranı üç kez değişti | `W/Pages/Index.cshtml.cs`; `P/Macros/Panels.js:291-303`; `docs/design/makro-ekran/uygulama-notlari.md` | "Nereden başlarım" belirsiz | P1 | KANIT · KARAR K-21 |
| B-102 | Kabuk | Kabuk ayrı uygulama değil; her gezinme tam sayfa; en az yedi API yolu; üç ön yüz dünyası | 08 | Her değişiklik üç yerde yapılır | P1 | KANIT · KARAR K-23 |
| B-103 | Kabuk | Yanıltıcı göstergeler: sabit "Sistemler çalışıyor"; "Bende bekleyen kararlar" bütün taslak faturalardır; "Okunmamış bildirim" kurum genelidir; iki kart hep boştur; istatistik bandı ayrıntıya inmez | `A/Shell/ShellAppService.cs:521`; `A/Dashboard/DashboardAppService.cs:113-126, 298-324`; `JS/dashboard/DashboardRoot.jsx:544` | Kullanıcı yanlış bilgiye güvenir | P1 | KANIT |
| B-104 | Ölçek | Bütün kurumları okuyan yollar: kurum rozeti (her sayfa, ilk 50), giriş, faturalama listesi (1000 kurum) | `W/Pages/Shared/Components/TenantBadge/TenantBadgeViewComponent.cs:69-81`; `D/Accounts/LoginTenantFinder.cs:80`; `P/Admin/Billing/Index.cshtml.cs:292` | 1000 kurumda yavaşlar; 50'den sonrası aranamaz | P1 | KANIT (kod) · süre TAHMİN |
| B-105 | Veri | `TenantId = NULL` iki anlam taşır: host'un kendi verisi ve herkese açık katalog | 07 §6 | Yeni modelde ayrılmalı | P1 | KANIT |
| B-106 | Veri | Tekillik host satırlarında korunmaz; görev numarası indeksi silinmişleri kapsar; program dosyası indeksi silinmişleri sayar | `DbC:843, 1413-1424, 1637-1646` | Yinelenen şablon; yeniden kullanılamayan numara | P1 | KANIT |
| B-107 | Veri | Kurum bilgisi dört tabloda | `D/Tenants/TenantProfile.cs:9-41`; `D/Grants/FirmProfile.cs:12-57`; `D/RegistrationRequests/RegistrationRequest.cs:28-113` | Çelişen vergi numarası ve ad | P1 | KANIT · çelişki sayısı DOĞRULANMADI (S9) |
| B-108 | Veri | Numara üretimi oku-artır-yaz; yeniden deneme ve yalıtım ayarı yok; iyimser kilit fiilen yalnız hibe sözleşmesinde | `D/Tasks/TaskManager.cs:337`; `A/Grants/GrantProjectLinker.cs:43-61`; `D/ProjectBudgets/ProjectBudgetManager.cs:293, 389, 411`; `A/Grants/GrantContractAppService.cs:103, 133, 172, 196, 213` | Eşzamanlılıkta yinelenen numara | P1 | KANIT · toplu yüklemedeki kilitlenmenin kök nedeni DOĞRULANMADI |
| B-109 | Veri | İki sağlayıcı farkı: PG'de 5 sınırsız sayı sütunu; süzgeçli tekil indeks 56 / 43; geri bildirim numara dizisi modelde yok; eski zaman damgası davranışı açık | `EF/Feedbacks/FeedbackNumberGenerator.cs:19, 37-50`; 07 | Motor değişirse dönüşüm işi doğar | P1 | KANIT · KARAR K-02 |
| B-110 | Veri | Her DbMigrator koşusunda çalışan yedi onarım tohumu | 07 §9 | Kaynak veride düzenli bozulma var | P1 | KANIT |
| B-111 | Performans | Sayfa başına sabit maliyet: kurum 7–8 sorgu, host 13; menü için yaklaşık 35 izin denetimi | `A/Shell/ShellAppService.cs:409-499` | Her sayfa yavaş başlar | P1 | TAHMİN |
| B-112 | Performans | Host listeleri kurum başına sorgu atar | `A/Grants/GrantHostDispatchAppService.cs`; `D/Grants/FirmSignalsBuilder.cs:93-182`; `A/Grants/GrantApplicationHostAppService.cs:62-85, 271-314` | 1000 kurumda yaklaşık 11.000 sorgu | P1 | TAHMİN |
| B-113 | Performans | Liste tavanı yok; Kanban, Gantt ve Finans 1000 tam kayıt yükler | `W/wwwroot/js/apya-kanban.js:1992`; `W/wwwroot/js/apya-gantt.js:564`; `P/Finance/Index.cshtml.cs:43, 508-514` | Büyük kurumda ekran açılmaz | P1 | ŞÜPHE |
| B-114 | Proje | Okuma uçları veritabanına yazar: pano sütunları, paket okuma | `A/Projects/BoardColumnAppService.cs:36-46, 213-234`; `A/Tenants/PackageAppService.cs:58, 98` | Okuma yan etkilidir | P2 | KANIT |
| B-115 | Görev | Üç görev düzenleme uygulaması, iki PDF → görev hattı, iki pano ekranı | `P/Tasks/index.js:12`; `P/Projects/ProjectDetails.js:3-13` | Aynı düzeltme üç yerde | P2 | KANIT |
| B-116 | Proje | Proje ayrıntısı yaklaşık sekiz servisi sırayla çağırır, görevleri iki kez yükler, küçük değişiklikte tam sayfa yenilenir | `P/Projects/ProjectDetails.cshtml.cs:115-194`; `P/Projects/ProjectDetails.js:1009-1044, 1294` | Yavaş ve sıçrayan ekran | P2 | KANIT (kod) · süre ŞÜPHE |
| B-117 | Takvim | Takvim öğesi kayda değil listeye götürür; iptal görev sayılır; eski atananın dış etkinliği silinmez; görev her yazıldığında eşzamanlı dış istek yapılır | `A/Calendars/CalendarFeedProvider.cs:266`; `A/Calendars/CalendarTaskEventHandler.cs` | Takvim güvenilmez | P2 | KANIT · dış istek etkisi ŞÜPHE |
| B-118 | Finans | Finans tek menü öğesidir; dört liste menüde yoktur; defterde düzenle ve sil yoktur; proje bağlamından fatura açılamaz; masraf yakalama panoya döner | `W/Menus/PlatformNavigationResolver.cs:769`; `P/Finance/_PanelInvoices.cshtml:26`; `JS/expense/ExpenseCaptureFlow.jsx:135` | Dolambaçlı yol | P2 | KANIT |
| B-119 | Kimlik | Yaşam döngüsü boşlukları: askıya alma yok; sözleşme feshi çağrılmaz; kayıt talebi durumu kuralsız; paket yükseltme yalnız e-posta ya da telefon | `A/Tenants/TenantProfileAppService.cs:102`; `D/Agreements/ServiceAgreement.cs:151, 158`; `D/RegistrationRequests/RegistrationRequest.cs:181-184`; `P/Subscription/Index.cshtml:202-231` | Elle iş | P2 | KANIT |
| B-120 | Yapay zekâ | AI Merkezi 22 sayfadır; kurumun günlük işi için ayrı ekran gerekmez. Yeniden deneme bütün hataları kapsar; tek ortak devre kesici; açık zaman aşımı yok | `P/AiCenter`; `AI/Application/PlatformAiApplicationModule.cs:52-65` | Menü kalabalığı; dayanıklılık zayıf | P2 | KANIT · dayanıklılık ŞÜPHE |
| B-121 | Bildirim | Derin bağlantı saklanmaz; servis çalışanı varsayılanı `/Dashboard`; tasarım belgeleri eski | `DS/Notifications/NotificationTypeRegistry.cs:125-225`; `W/wwwroot/sw.js:224, 245` | Adres değişirse eski bildirim yanlış yere gider | P2 | KANIT |
| B-122 | Kabuk | Menüde 19 yönetim öğesi; kayıtlı menü düzeni kodu ezer; varsayılan iğnelerden biri host menüsüdür; iğne kaydetme hatası yutulur | `W/Menus/MenuLayout.cs`; `D/Settings/PlatformSettings.cs:606`; `W/wwwroot/js/apya-sidebar-shell.js:200` | Menü değişikliği kullanıcıya ulaşmaz | P2 | KANIT · KARAR K-14 |
| B-123 | Kabuk | Arama dört kayıt türüyle sınırlı, tür başına 5; kırıntıda kayıt adı yok; "+ Yeni" hibe, belge, form ve takvim içermez; pano menüsü herkese açık ama servis proje izni ister | `A/Search/RecordSearchAppService.cs:60-140`; `W/wwwroot/js/apya-topbar-shell.js:25-56`; `A/Dashboard/DashboardAppService.cs:28` | Kayıt bulmak zor | P2 | KANIT |
| B-124 | Ön yüz | İlk yük ağır | `W/PlatformWebModule.cs:554-623` | Yavaş ilk açılış | P2 | TAHMİN |
| B-125 | Ön yüz | Tarayıcıda tutulan durum alan adı değişince ölür: sütun ve görünüm tercihleri, proje taslakları | 02 (`apya.project.columns`, `apya.project.views`, `apya.projects.draft:*`) | Kesimde kişisel düzen kaybolur | P2 | KANIT |
| B-126 | Performans | EF ayarları eksik; iş kuyruğu her saniye yoklanır; dosya indirme belleğe kopyalar | `D/PlatformDomainModule.cs:51`; `src/Apya.Platform.HttpApi/Controllers/FileController.cs` | Yük altında kırılganlık | P2 | ŞÜPHE |
| B-127 | Performans | Makro ayar önbelleği kiracıdan bağımsız işaretli değil | `A/Macros/MacroSettingsProvider.cs:53, 103, 127-134` | Kurumlar bayat ayar görebilir | P2 | ŞÜPHE |
| B-128 | Veri | 207 sınırsız metin sütunu; harmanlama ayarı yok, kod büyük-küçük harf duyarsızlığına güvenir | 07 | Motor değişiminde davranış değişir | P2 | KANIT · canlı harmanlama DOĞRULANMADI (S2) |
| B-129 | Hibe | 51 hibe sayfası; yetim ve ölü sayfalar var | §3.1 (e) | Yaklaşık 20 sayfaya inebilir (01 önerisi) | P2 | KANIT |
| B-130 | Yetki | Hiç sorulmayan yapay zekâ izinleri ve çift izin. 05 sekiz izin sayar ve `Ai.Reports`'u listeler; 06'nın listesinde `Ai.Reports` yoktur | 05 §8; 06 | İzin ekranı kalabalık | P3 | KANIT (liste çelişkili) |
| B-131 | Ön yüz | On beş kalıbın 2–15 çeşidi; ölü Vite girişi; kullanılmayan React parçaları; gömülü sayfa başlıkları; dış CDN | 08; `P/Invoices/Print.cshtml:20` | Tutarsız arayüz | P3 | KANIT |
| B-132 | Genel | Ölü kod ve kalıntılar | §3'teki (e) başlıkları | Taşınmamalı | P3 | KANIT |
| B-133 | Belge | Belge ile kod uyuşmuyor: tasarım belgeleri, bildirim tasarımı, dağıtım belgesindeki temizlik iddiası, CLAUDE.md'deki "Accounting" | §3.5 (d), §3.7 (d), §3.8 (d) | Belgeye güvenen yanılır | P3 | KANIT |

**Özet:** 133 bulgu. P0 41 · P1 72 · P2 16 · P3 4.

---

## 13. Erişilemeyen bilgiler

Aşağıdakilerin hiçbiri koddan öğrenilemez. Her biri canlı sistemde ya da yedek kopyada ölçülmelidir. Hamle 0'ın işi bu listedir.

| # | Bilinmeyen | Nasıl öğrenilir | İlgili |
|---|---|---|---|
| 1 | Canlıda kurulu sürüm ve son uygulanan migration | S1 | B-016 |
| 2 | SQL Server sürümü, harmanlama, anlık görüntü yalıtımı | S2 | B-128, KARAR K-02 |
| 3 | Web sunucusunun ve veritabanı sunucusunun saat dilimi | Sunucuda elle + S2, S8 | B-013, KARAR K-25 |
| 4 | Tablo satır sayıları ve boyutları | S0 | — |
| 5 | Yetim kayıtlar ve silinmiş üstün yaşayan altları | S3, S4 | B-009, B-033 |
| 6 | Kiracı uyuşmazlığı olan satırlar | S5 | B-011, B-012 |
| 7 | TRY dışı gider ve gelirlerde yanlış defter tutarı sayısı; fazla ödenen faturalar; tahsilatı uyuşmayan dilimler | S6 | B-026, B-029, B-031 |
| 8 | Yinelenen kullanıcı adı ve e-posta sayısı; yinelenen görev numarası | S7 | B-002 |
| 9 | Kurum kimliği çelişen kurum sayısı | S9 | B-107 |
| 10 | Sınırsız metin sütunlarının gerçek azami uzunluğu | S10 | B-128 |
| 11 | Kasa, cari ve kur değerleme tablolarındaki satır sayısı; `CustomerId` dolu kayıtlar | S11 | B-066, KARAR K-07 |
| 12 | Şifreli satır sayısı (yapay zekâ sağlayıcı ayarı, takvim hesabı, takvim akışı belirteci) | S11 | B-005 |
| 13 | Kuruma özel ayrı veritabanı var mı | S11 (`AbpTenantConnectionStrings`) | B-018 |
| 14 | Bekleyen ve terk edilmiş iş kuyruğu satırları | S11 | B-017 |
| 15 | Alan geçmişi ne kadar geriye gidiyor; saklama süresi ayarı kaç gün | S12 ve `AbpSettings` içindeki `Platform.Telemetry.RetentionDays` (satır yoksa 90) | B-001 |
| 16 | Şifreleme parolası canlıda dolu mu ve elimizde mi | Ürün sahibi; sunucudaki gizli ayar dosyası | B-006, KARAR K-05 |
| 17 | Canlıdaki sır değerleri depodakilerden farklı mı; host yönetici parolası değiştirildi mi | Sunucuda elle | B-037, B-040 |
| 18 | E-posta gerçekten gidiyor mu | Sınama gönderimi ve SMTP günlüğü | B-094 |
| 19 | Günlük işçiler koşuyor mu; uygulama havuzunun yenilenme ayarı | Günlükte işçilerin son izi; IIS ayarı | B-092 |
| 20 | Barındırma modeli (`InProcess` / `OutOfProcess`) | Sunucudaki `web.config` | B-100 |
| 21 | `App_Data` boyutu; veritabanındaki dosya adlarıyla diskteki dosyaların farkı | Disk dökümü ile tablo karşılaştırması | B-008 |
| 22 | Yedek alınıyor mu, en son ne zaman geri yüklendi | İşletim kaydı; geri yükleme provası | B-034 |
| 23 | Web anlık bildirim anahtarı canlıda tanımlı mı | Sunucu yapılandırması | §3.7 |
| 24 | Kurum listesindeki kaçışsız alan gerçekten betik çalıştırıyor mu | Sınama ortamında deneme | B-038 |
| 25 | Servis çalışanı başka kullanıcının sayfasını gösteriyor mu | Sınama ortamında iki kullanıcıyla deneme | B-039 |
| 26 | Sistem belge türleri kurum oturumunda görünüyor mu | Ekranda deneme | B-070 |
| 27 | iCal bağlantısı kurum kullanıcısında çalışıyor mu | Bir bağlantıyı açarak | B-061 |
| 28 | `ai_agent` talebini üreten bir istemci var mı | `OpenIddictApplications` tablosu | B-085 |
| 29 | Toplu yüklemedeki kilitlenmenin kök nedeni | SQL Server kilitlenme grafiği | B-108 |
| 30 | Gerçek yanıt süreleri (p50, p95), sorgu sayıları, ilk yük boyutu | Ölçüm; bugün p95 hesaplanamıyor | §6 |
| 31 | Kasa, cari ve kur değerleme kayıtları için yasal saklama süresi | Mali müşavir | KARAR K-07 |
| 32 | Yapay zekâ izin metni, saklama ve imha, yurt dışına aktarım için hukuk görüşü | Hukuk danışmanı | KARAR K-13, KARAR K-27 |
| 33 | Rakip ürünlerin gerçek ekran akışları; KAYS, KBS ve PRODİS'in güncel izleme ekranları | Deneme hesabı, kullanıcı görüşmesi | §11 |
| 34 | 02 raporunun açık bıraktıkları: iş adımını oluşturan ekran, "bana ata" eylemi, host'un kurum projesinde gördüğü boş tablo | Ekranda deneme | §3.2 |

Bu liste kapanmadan canlı veriyle ilgili hiçbir sayı kesin sayılmamalıdır.

