# G. Performans ve Optimizasyon Önerileri

> **Durum:** değerlendirmeye sunulan taslak · **Tarih:** 2026-12-24 · **Belge:** G (README §1, sıra 8)
> **Kapsam:** yalnız analiz ve tasarım. Bu belge için hiçbir şey derlenmedi, çalıştırılmadı ya da yük altında denenmedi; canlı sisteme bakılmadı.
> **Sözlük:** etiketler, öncelikler, ekran kimlikleri, hamleler ve yol kısaltmaları [README.md](README.md) ile aynıdır.

Brifingin bu belge için koyduğu kural şudur:

> "Mevcut mimariyi incelemeden herhangi bir performans iyileşmesi iddia etme. Ölçülemeyen kazanımları tahmin olarak işaretle."

Bu belgede ölçülmüş tek bir süre yoktur. Bu yüzden belgenin ilk işi ölçüm planıdır (§2). Öneriler ne kadar kazanılacağını söylemez; neyin ölçüleceğini ve hangi sonucun kabul sayılacağını söyler.

---

## 0. Kural ve etiketler

| Etiket | Bu belgedeki kullanımı |
|---|---|
| **KANIT** | Bu belge için koddan yeniden okundu ya da sayıldı; dosya ve satır verildi |
| **KANIT†** | Alan denetiminin sayımı ya da okuması; bu belge için yeniden okunmadı |
| **ŞÜPHE** | Alan denetiminin şüphesi olduğu gibi aktarıldı; çalıştırılarak doğrulanmadı |
| **DOĞRULANMADI** | Koddan kanıtlanamıyor ya da canlı ölçüm gerektiriyor |
| **TAHMİN** | Ölçülmemiş sayı ya da kazanım. Bütün "≈ N sorgu" değerleri böyledir: koddaki veritabanı çağrıları sayılarak bulundu, çalıştırılmadı |
| **HEDEF** | Tasarım hedefi; bugünkü durum değil |

Dört kural:

1. **Yapı ile maliyet ayrı etiketlenir.** "Kod şunu yapıyor" KANIT olabilir; "bu yüzden yavaş" ölçülene kadar ŞÜPHE ya da TAHMİN'dir.
2. **Kazanım yüzdesi yazılmaz.** Kazanım geçen her cümle TAHMİN etiketi taşır ya da yerine ölçülecek metrik yazılır.
3. **Olmayan şey anlatılmaz.** Bugünkü depoda bulunmayan uç, tablo ya da ayar varmış gibi geçmez; hedefler HEDEF diye işaretlidir.
4. **Sır yazılmaz.** Yalnız ayar anahtarlarının adı geçer.

Kısaltmalar: **K** kurum (kiracı) sayısı · **P** proje · **G** görev · **N** açık çağrı sayısı · **Dnn** alan denetimi (D01 Hibe · D02 Proje, görev, takvim · D03 Finans · D04 Belge, form, aktarım · D05 Kimlik, kiracı, yetki · D06 Yapay zekâ · D07 Veritabanı · D08 Kabuk ve ön yüz · D09 Performans · D10 Bildirim ve işletim; derlenmiş hali için bkz. [CURRENT_SYSTEM_AUDIT.md](CURRENT_SYSTEM_AUDIT.md)). Boyutlarda 1 KB = 1024 bayttır; denetimler 1000'lik birim kullandığı için aynı dosyada ≈ %2 fark görülür.

---

## 1. Bugünkü durum (kanıtlı)

### 1.1 İstek hattı ve sayfa başına sabit maliyet

| # | Konu | Bugün | Kanıt | Etiket |
|---|---|---|---|---|
| 1 | Sıkıştırma | Brotli ve Gzip, düzey `Fastest`, HTTPS'te açık | `W/PlatformWebModule.cs:332-353, 758` | KANIT |
| 2 | Önbellek başlıkları | C# kaynağında `Cache-Control`, `ETag`, `OutputCache`, `ResponseCache`, `StaticFileOptions` yok (0 eşleşme). Statik dosyalar çerçeve varsayılanıyla sunulur | `W/PlatformWebModule.cs:830` | KANIT (yokluk) · üretilen başlık DOĞRULANMADI |
| 3 | HTML paylaşılan önbelleğe giremez | Her HTML GET'inde antiforgery çerezi yeniden yazılır | `W/PlatformWebModule.cs:863-896` | KANIT |
| 4 | Hız sınırı | Kurum başına dakikada 1000 istek, kuyruk yok, 429 ve `Retry-After`. Bütün host kullanıcıları tek kovada; anonim istek IP başına; statik dosya sayılmaz | `W/PlatformWebModule.cs:355-407`; `DS/PlatformPerformanceOptions.cs` | KANIT |
| 5 | Barındırma kipi ve ısınma | Paket `OutOfProcess` çıkar; `applicationInitialization` yorum satırıdır. Dosyadaki not, kipin dağıtımdan sonra sunucuda elle değiştirildiğini söyler | `W/web.config` | KANIT · canlıdaki değer DOĞRULANMADI |
| 6 | Menü çözümü | Her sayfada ≈ 30–40 izin denetimi (üç kaynak üç ayrı sayı verir, §12). Tekil denetim başına 2 önbellek okuması yapılır ve yeni bir küme kurulur; toplu denetim yolu ayrıca var | `A/Tenants/PackagePermissionStateChecker.cs`, `A/Tenants/PackageCeilingStore.cs` | Yapı KANIT · sayı TAHMİN |
| 7 | Kabuk durumu | Her sayfa yüklemesinde `/api/app/shell/state` çağrılır; istemcide önbellek yok. Sayaçlar eşzamanlı çalışır (`.Count()`, `.ToList()`) ve iş parçacığını bekletir | `A/Shell/ShellAppService.cs:85-99, 395-507` | Yapı KANIT · kurumda ≈ 4, host'ta ≈ 7 sorgu TAHMİN |
| 8 | Host kurum rozeti | Her sayfada: sayım + bütün kiracılar + bütün kiracılar bir kez daha + profiller. İlk 50 gösterilir | `P/Shared/Components/TenantBadge/TenantBadgeViewComponent.cs:55-85`; `D/Tenants/TenantDisplayNameResolver.cs` | Yapı KANIT · 4 sorgu TAHMİN |
| 9 | Bildirim zili | Sayfa çizilirken 1 sayım; hub bağlanınca 1 sayım daha | D09 §2 | ŞÜPHE |
| 10 | Sayfa başına taban | Sayfanın kendi verisi hariç, ılık önbellekte: kurumda ≈ 7–8, host'ta ≈ 13 sorgu; en az 3 HTTP isteği (HTML, kabuk durumu, zil) | D09 §2 | TAHMİN |
| 11 | Gerçek zaman | 4 hub, arka düzlem yok. Her tam sayfa yüklemesi bildirim hub'ına yeniden bağlanır | `W/PlatformWebModule.cs:924-927` | Hub listesi KANIT · yeniden bağlanma ŞÜPHE (D08 §6) |

### 1.2 En ağır uçlar

| # | Uç ya da sayfa | Bugünkü yapı | Sorgu (TAHMİN) | Neyle büyür | Kanıt | Etiket |
|---|---|---|---|---|---|---|
| 1 | Proje listesi | Sayfadaki projelerin bütün görevleri `Assignee` ile yüklenir, hepsi `TaskDto`'ya çevrilir, ölçüler bellekte hesaplanır. Host'ta bütün kiracılar da okunur | 6–8 | P × G | `A/Projects/ProjectAppService.cs:280-355` | Yapı KANIT |
| 2 | Finans Merkezi `/Finance` | Proje seçicisini doldurmak için aynı ağır liste `MaxProjects = 1000` ile çağrılır; sayfa yalnız kimlik, ad, kategori ve kiracıyı kullanır | genel sekme ≈ 25–35 | P × G | `P/Finance/Index.cshtml.cs:43, 508-530` | Yapı KANIT |
| 3 | Aynı ağır liste, yalnız açılır liste için | Gider ve gelir pencereleri, fatura içe aktarma, rapor kurucu | — | P × G | D09 §3.2 | ŞÜPHE |
| 4 | Proje ayrıntısı | Sunucuda ardışık ≈ 8 servis; görevler iki kez okunur; Finans ve Göstergeler hiç açılmasa da hesaplanır | ≈ 30 | G | D09 §3.3; D02 §4.2 | ŞÜPHE |
| 5 | Bütçe genel bakışı | Bütün gider ve gelir satırları varlık olarak yüklenir, toplam bellekte alınır, aynı veri ikinci kez okunur | ≈ 12–15 | satır sayısı | D09 §3.1; D03 §6 | ŞÜPHE |
| 6 | Görev ayrıntısı | Dört `Include` (alt görev × yorum × ek); açılışta ≈ 7 paralel istek | ≈ 15–20 | yorum × ek | D09 §3.1; D02 §4.4 | ŞÜPHE |
| 7 | Görev düzenleme penceresi | Görev + 500 kullanıcı + 1000 etiket + projenin 1000 görevi (tam DTO) + 500 gider + 500 gelir | — | G | D09 §3.3 | ŞÜPHE |
| 8 | Pano, Gantt, takvim, galeri | İstemci 1000 tam `TaskDto` ister; bölümlü panoda proje başına ayrıca sütun isteği | ≈ 10–11 / istek | G | D09 §6; D02 §6 | ŞÜPHE |
| 9 | Genel Bakış | 9 veri ucu ve bir düzen ucu. Yalnız istatistik bandı önbellekli (gösterge başına 180 sn, yalnız süreyle) | bant soğukken ≈ 35–37 | — | `JS/dashboard/hooks/useDashboard.js:33-105`; `A/Dashboard/DashboardStatisticsProvider.cs:219-242` | Yapı KANIT |
| 10 | Hibe "Bugün" (host) | Bütün kurumların başvuru, belge, bütçe, rapor ve iletileri sınırsız yüklenir; süzme bellekte | ≈ 16 | K × başvuru | D09 §3.1; D01 §6 | ŞÜPHE |
| 11 | İşletim başvuru listesi | Kurum başına bir sorgu, başvuru başına DTO kurma; sayfalama yok | 3 + K | K | `A/Grants/GrantApplicationHostAppService.cs:62-85` | Yapı KANIT |
| 12 | Tek kaydın kurumunu bulma | Her taksit, kilometre taşı ve aşama eyleminde kurumlar sırayla gezilir | 1 + K'ya kadar | K | D01 §6; D09 §3.1 | ŞÜPHE |
| 13 | Öneri aday listesi (işletim) | Her kurum için firma sinyali yeniden kurulur | ≈ 10 + 11 × K; K = 1000'de ≈ 11.000 | K | `A/Grants/GrantHostDispatchAppService.cs:137-143` | Döngü KANIT |
| 14 | Kurumun öneri akışı | Açık kataloğun tamamı okunur; eşleştirme her istekte yeniden yapılır | ≈ 25 | N | D09 §3.1; D01 §6 | ŞÜPHE |
| 15 | Herkese açık katalog `/Hibeler` | Her anonim GET'te 2 sorgu + açık çağrı başına 2 sorguya kadar; süzme, sıralama ve ilk 60 seçimi bellekte; önbellek yok | 2 + 2 × N | N | `A/Grants/GrantPublicAppService.cs:92-133, 597-657`; `P/Hibeler/Index.cshtml.cs:51-63` | Yapı KANIT (bu belge için ek okuma) · N DOĞRULANMADI |
| 16 | Arama (Ctrl K) | Görev araması tam liste servisini çalıştırır; başvuru araması bütün katalog adlarını yükler | ≈ 16–18 | N, G | D09 §3.1; D08 §1 | ŞÜPHE |
| 17 | Belgeler sayfası | Açılışta en az 8 istek; öneriler her açılışta yeniden hesaplanır | — | — | D04 §6 | ŞÜPHE |
| 18 | Giriş | Her girişte bütün kiracılar belleğe alınır; 25 kiracıya kadar ardışık parola doğrulaması | — | K | D05 §6 | ŞÜPHE |

Korunacak iyi örnekler (KANIT†, D09 §9): belge listesi (sayfalı, izdüşümlü, izlemesiz) · `GetPointsAsync` ve `GetProjectsLookupAsync` (yalın izdüşüm) · `GetPortfolioAsync` (gruplama SQL'de) · sıcak yollardaki kapsayıcı indeksler · kurum başına hız sınırı · partili denetim temizliği.

### 1.3 Önbellek, veri erişimi ve liste tavanları

| Konu | Bugün | Kanıt | Etiket |
|---|---|---|---|
| Önbellek kullanan yerler | Yalnız 7 yer: pano istatistiği (180 sn), paket tavanı, makro ayarları, sürüm notu yayını, iCal aboneliği, takvim bağlantı durumu (10 dk), dinamik kimlik talebi. `IMemoryCache` kullanılmıyor | `A/Dashboard/DashboardStatisticsProvider.cs`, `A/Tenants/PackageCeilingStore.cs`, `A/Macros/MacroSettingsProvider.cs`, `A/ReleaseNotes/ReleaseNotePublicationAppService.cs`, `A/Calendars/IcalSubscriptionFetcher.cs`, `A/Calendars/CalendarAppService.cs`, `D/Identity/ApyaIdentityUserManager.cs` | KANIT |
| Önbellek altyapısı | Dağıtık sağlayıcı (Redis) ve dağıtık kilit sağlayıcısı yok; kayıtlar süreç belleğinde durur, uygulama yeniden başlayınca soğur | D09 §4 | KANIT† |
| Kiracıdan bağımsız kayıtlar | Yalnız üç kayıt türü `[IgnoreMultiTenancy]` taşır. Makro ayarı kaydı taşımaz; host kaydedince yalnız host kopyası silinir | `A/Macros/MacroSettingsProvider.cs:53, 103, 129-134` | Yapı KANIT · "kurum eski ayarı görür" ŞÜPHE |
| Sağlayıcı ayarları | Yeniden deneme, komut zaman aşımı, bölünmüş sorgu, izleme varsayılanı ve yalıtım düzeyi için kodda ayar yok (0 eşleşme) | `EF/EntityFrameworkCore/PlatformEntityFrameworkCoreModule.cs:142-158` | KANIT |
| İzlemesiz okuma | `AsNoTracking` 94 kez, 22 dosyada; 86'sı belge alanında. `GetQueryableAsync` 366 kez, 94 dosyada | sayım (`src/`, C#) | KANIT · etkisi DOĞRULANMADI |
| Sınırsız okuma | Parametresiz `GetListAsync()` 179 satırda (tohumlayıcılar dahil); en riskli 15'i hibe ve kiracı servislerinde | D09 §5 | KANIT† · risk ŞÜPHE |
| Liste tavanı | Sunucuda açık tavan ayarı yok; `List<T>` dönen uçlar sınırsız. İstemciler 1000'lik sayfa ister (pano, Gantt, takvim, klasör ağacı, seçiciler) | D09 §6 | ŞÜPHE |
| Finans defteri | Kaynak başına 100 satır alınır (`MaxPerSource`); kalem süzgeci o 100 satırın içinde çalışır. Sayfa, kesildiğini bir bayrakla bildirir | `P/Finance/Index.cshtml.cs:39, 197`; D03 §6 | Sabit KANIT · süzgeç davranışı ŞÜPHE (doğruluk riski) |
| Döviz kuru | Önbellek yok. Ekran yardımcısı 1000 satır ister; kuru bulunmayan tutar toplamdan sessizce düşer. Çözümleyici her kayıt için o güne kadarki bütün kurları yükler. Aynı TCMB kuru her kuruma ayrı satır yazılır | `P/Shared/CurrencyConversionHelper.cs:20-32`; `D/ProjectBudgets/FxRateResolver.cs:92-122`; `A/ExchangeRates/TcmbDailySync.cs` | KANIT |
| Dosya indirme | `GET /file/get/{ad}` dosyayı önce belleğe kopyalar. Görev eki ve galerisi ile proje ve hibe afişi ekranları bu yolu kullanır (9 dosyada 18 eşleşme, testler dahil). Belge indirme ise `PhysicalFile` ile akıtılır | `src/Apya.Platform.HttpApi/Controllers/FileController.cs:47-71`; `P/Documents/Index.cshtml.cs:369` | KANIT |
| İndeksler | 402 indeks; 80'i `TenantId` ile başlar; yoğun tablolarda kapsayıcı indeks var. Sıralı kimlik düzeltmesi kodda; tek seferlik bakım betiği depoda | D07 §4; `EF/EntityFrameworkCore/PlatformEntityFrameworkCoreModule.cs:66-81`; `scripts/index-maintenance.sql` | KANIT† ve KANIT · betiğin canlıda çalıştığı DOĞRULANMADI |

### 1.4 Arka plan işleri

| Konu | Bugün | Kanıt | Etiket |
|---|---|---|---|
| İşçilerin yeri | 24 dönemsel işçi, hepsi web sürecinde (Domain 18, Application 1, AI 1, Web 4) | `AddBackgroundWorkerAsync<` sayımı; `D/PlatformDomainModule.cs:100-117`, `W/PlatformWebModule.cs:743-746` | KANIT |
| Dönemler | 14 iş saatlik, 1 iş 6 saatlik, 9 iş 24 saatlik. Saatlik işler aynı başlangıç anından sayar | D09 §7; D10 §3 | KANIT† · yığılma etkisi ŞÜPHE |
| 24 saatlik işler | İlk tetik bir dönem sonra gelir. Uygulama havuzu her gün yeniden başlıyorsa dokuz iş hiç çalışmayabilir | D10 §3.1 | ŞÜPHE · havuz ayarı DOĞRULANMADI |
| Son çalışma kaydı | Üç iş dışında tutulmuyor | D10 §3.1 | ŞÜPHE |
| Kuyruk yoklaması | Saniyede bir (günde 86.400 yoklama). Bilinçli seçim: çerçeve varsayılanı 5 sn idi, anlık bildirim gecikiyordu | `D/PlatformDomainModule.cs:49-51` | KANIT |
| Kurum gezen işler | Hatırlatma işleri saat başı bütün kurumların uygun kayıtlarını belleğe alır; bütçe riski taraması bütün kalem ve giderleri yükler, her gider yazımında da çalışır | D02 §6; D03 §6 | ŞÜPHE |
| İstek içinde dış çağrı | Her görev yazımında dış takvime eşzamanlı HTTP; takvim akışı dış hesapları istek içinde sırayla çeker; üç yapay zekâ yolu yanıtı istek içinde bekler, açık zaman aşımı yok | D02 §6; D06 §6 | ŞÜPHE |
| İkinci örnek | Süreçler arası kilit yok; önbellek, hız sınırı, hub grupları ve varlık bilgisi süreç belleğinde | D07 §10; D10 §1.6, §3.1 | ŞÜPHE |

### 1.5 Ön yüz yükü

| Konu | Bugün | Kanıt | Etiket |
|---|---|---|---|
| Sayfa modeli | Her gezinme tam sayfa yüklemesidir; kabuk her seferinde yeniden kurulur. 286 cshtml, 201 `@page`, 92 sayfa betiği, 16 Vite girişi; TypeScript yok | D08 §5; `W/wwwroot/dynamic-assets/vite.config.js` | KANIT† · giriş sayısı KANIT |
| Kabuk betikleri | Genel pakete 36 betik ve 7 stil `AddFiles` çağrısı girer; betiklerin kaynak boyutu ≈ 476 KB (D08) | `W/PlatformWebModule.cs:531-539, 554-623` | Çağrı sayısı KANIT · boyut KANIT† |
| Kabuk stilleri | `apya-shell.css` 361 KB, `apya-theme-bridge.css` 106 KB (diskte) | `W/wwwroot/css/` | KANIT · aktarılan boyut DOĞRULANMADI |
| React parçaları | `task-detail.js` 337 KB · `ui-vendor` 228 KB · `react-vendor` 203 KB · `calendar.js` 138 KB · `grid-vendor` 124 KB · `dashboard.js` 111 KB · `signalr-vendor` 78 KB · `style.css` 73 KB · `query-vendor` 65 KB (diskte) | `W/wwwroot/js/` | KANIT · aktarılan boyut DOĞRULANMADI |
| Küçültme | Derlenmiş parçalarda adlar kısaltılmış, boşluklar duruyor: `dashboard.js` 2.355 satır, `react-vendor` 5.750 satır | aynı klasör | KANIT · sıkıştırma sonrası etkisi DOĞRULANMADI |
| İstemci önbelleği | Tazelik 30 sn; oturum deposunda 1 saat, kullanıcı ve kurum damgalı. Kalıcılık, her gezinme belleği sildiği için eklenmiş. Her ada kendi sorgu istemcisini kurar | `JS/lib/api/queryClient.js`, `JS/lib/api/queryPersister.js`; D08 §5 | KANIT · son cümle KANIT† |
| Erişim yolu | En az 7 farklı API erişim yolu: dinamik vekil (120 kullanım), form ve pencere yöneticisi (70), DataTables (16), `$.ajax`, `fetch`, `abp.ajax`, React `httpClient` | D08 §5 | KANIT† |
| Tam yenileme | 26 betik ve 4 sayfada `location.reload`; proje ayrıntısında gider, gösterge ya da ekip değişince sayfa baştan yüklenir | D08 §5; D02 §4.2 | KANIT† |
| Service worker | Betik ve stil: bayatken yenile. `/api/`: yalnız ağ. Gezinme: önce ağ; başarılı her HTML sayfası çalışma önbelleğine yazılır, anahtar kullanıcıya bağlı değil | `W/wwwroot/sw.js:138-143` | Yapı KANIT · "önceki kullanıcının sayfası görünür" ŞÜPHE (güvenlik) |
| Çeviri dosyaları | `tr.json` 554 KB, `en.json` 472 KB (kaynak) | D08 §6 | KANIT† · istemciye inen boyut DOĞRULANMADI |
| Gerçek zaman istemcisi | Pano köprüsü kapalı (`enabled={false}`); `dashboard.js` 78 KB'lik SignalR parçasını yine de içe aktarır. İstemci kitaplığı iki kopya | `JS/dashboard.jsx:46`; `W/wwwroot/js/dashboard.js`; D08 §5 | KANIT · iki kopya KANIT† |
| Dış kaynak | İki sayfa dış CDN'den dosya çeker | D08 §8 | KANIT† |

### 1.6 Ölçüm altyapısı

| Araç | Ne ölçer | Sınırı | Kanıt | Etiket |
|---|---|---|---|---|
| Yavaş istek günlüğü | 1000 ms ve üstü süren istek: yöntem, ham yol, durum, süre, kurum, kullanıcı | Sorgu sayısı yok. Yol rota şablonu değil, kimlik içerir. Kimlik doğrulama ve kiracı çözümü ölçüme girmez. Statik dosya ve hub atlanır | `W/Middleware/SlowRequestLoggingMiddleware.cs`; `W/PlatformWebModule.cs:842` | KANIT |
| Yavaş sorgu günlüğü | 500 ms ve üstü süren komut; metin 600 karakterde kesilir; parametre değeri yazılmaz | İstekle bağ yok; N+1 görünmez | `EF/EntityFrameworkCore/SlowQueryInterceptor.cs` | KANIT |
| Denetim kaydı | Yazma istekleri, hatalar ve 1000 ms üstü GET'ler | Hızlı ve başarılı GET kaydedilmez: **GET için p95 hesaplanamaz**, ortalama yapısal olarak şişer. Yazma uçlarında ham süreden yüzdelik çıkarılabilir | `W/Middleware/SlowGetRequestAuditSelector.cs`; `DS/Telemetry/TelemetryConsts.cs` | KANIT |
| Sistem Sağlığı ekranı | Uç başına ortalama, en yüksek süre, yavaş istek sayısı | Yüzdelik yok; "en yavaş uçlar" listesi yanlı | D09 §8 | ŞÜPHE |
| Sağlık uçları | `/health/live`, `/health/ready` | Hiçbir denetim kayıtlı değil; veritabanı kapalıyken de sağlıklı döner | `W/PlatformWebModule.cs:321-325, 917-922`; D10 §8 | KANIT |
| Günlük dosyası | `Logs/logs.txt`, döndürme yok | Dosya sınırına gelince yazma durur (çerçeve bilgisi) | `W/Program.cs:44` | KANIT |
| Eşik ayarları | Depodaki `appsettings` dosyalarında `Platform:Performance` bölümü yok; koddaki varsayılanlar geçerli | Canlıdaki değer DOĞRULANMADI | `DS/PlatformPerformanceOptions.cs` | KANIT |
| Ölçülmeyenler | İstek başına sorgu sayısı ve veritabanı süresi, yanıt boyutu, önbellek isabet oranı, bağlantı havuzu, işçi süreleri, kuyruk gecikmesi, tarayıcı hızı | — | D09 §8 | KANIT† |
| Testler | Bellek içi SQLite kullanır; iki gerçek sağlayıcının hiçbiri sınanmaz. Sürekli tümleştirme yok | Sorgu planı ve kilit davranışı testte görünmez | D07 §1; D10 §5 | KANIT† |

---

## 2. Ölçüm planı

### 2.1 Ne ölçülecek

| # | Ölçü | Birim ve kırılım |
|---|---|---|
| 1 | Uç başına süre | p50, p95, p99 (ms); rota şablonuna göre |
| 2 | İstek başına sorgu sayısı ve veritabanı süresi | adet, ms; rota şablonuna göre |
| 3 | Yanıt boyutu | sıkıştırma sonrası KB; p50 ve p95 |
| 4 | İlk anlamlı boyama ve etkileşime hazır olma | LCP, TTFB, INP (ms); ekran kimliğine göre; soğuk ve ılık |
| 5 | JS ve CSS boyutu | aktarılan KB; kabuk ve rota parçası ayrı |
| 6 | Sayfa başına API çağrısı ve yinelenen istek | adet; aynı gezinmede aynı adrese ikinci çağrı |
| 7 | Sunucu CPU ve belleği | süreç başına; saat başındaki işçi dalgası ayrıca |
| 8 | Veritabanı bekleme süreleri | bekleme türü, en pahalı sorgular, kilitlenme sayısı, havuz beklemesi |
| 9 | Önbellek isabet oranı | §7'deki tür başına |
| 10 | İşçi ve kuyruk | iş süresi, işlenen satır, son başarı, kuyruk gecikmesi |

### 2.2 Nerede

- **Canlıya yük bindirilmez.** Ölçüm, geri yüklenmiş canlı kopyasında yapılır. Hamle 0'ın yedek kanıtı bu kopyayı zaten üretir.
- **İki veri hacmi.** (a) Bugünkü gerçek hacim. (b) 1000 kuruma ölçeklenmiş sentetik hacim. Depodaki demo tohumlayıcı 30 kurum ve 150 proje üretir (KANIT†, D10); bu ölçek için yetmez, çarpan gerekir.
- **Kopya kişisel veri içerir.** Kimin erişeceği ölçümden önce yazılı karara bağlanır.
- **Tarayıcı ölçümü** aynı makinede, aynı ağ profiliyle, soğuk ve ılık önbellekle ayrı ayrı yapılır.

### 2.3 Nasıl

Önce depoda hazır olanlar kullanılır:

| Araç | Bugün verebildiği | Sınırı |
|---|---|---|
| Yavaş istek ve yavaş sorgu günlüğü | Ölçüm ortamında `Platform:Performance:SlowRequestThresholdMs` ve `SlowQueryThresholdMs` 1'e çekilirse her istek ve her komut süresiyle günlüğe düşer; kod değişmez (0 değeri özelliği kapatır, KANIT) | Yol ham gelir; kimlikler sonradan yer tutucuya çevrilir. Komut ile istek arasında bağ yoktur: sorgu sayısı tek kullanıcılı, sıralı senaryoda zaman penceresinden çıkarılır. İşçiler aynı günlüğe yazar; eşiğin altındaki komut görünmez |
| Denetim kaydı | Yazma uçlarında ham süreden p50 ve p95 | GET yok |
| Motorun kendi istatistiği | SQL Server'da Query Store ve DMV'ler; PostgreSQL'de `pg_stat_statements`: sorgu başına çağrı sayısı, toplam süre, okunan satır | Açık olup olmadığı DOĞRULANMADI |
| [EK-C](EK-C_OLCUM_SORGULARI.md) sorguları | Satır sayısı, tablo boyutu, veritabanı ayarları | Salt okunur |
| Tarayıcı geliştirici araçları | İstek sayısı, aktarılan boyut, LCP | Elle; üç tekrar |

Yeni sistemde baştan kurulacak asgari ölçüm (D09 §8):

1. Rota şablonuna göre süre histogramı (OpenTelemetry: web, veri erişimi, çalışma zamanı).
2. İstek başına sorgu sayısı ve toplam veritabanı süresi: geliştirmede yanıt başlığı, canlıda histogram.
3. Yanıt boyutu ve hata oranı. Kurum etiketi yalnız örneklemede tutulur.
4. Sorgu bütçesi testleri: "bu uç en çok N sorgu çalıştırır".
5. Motor istatistiği açık tutulur.
6. İşçi süresi, işlenen satır, son başarı, kuyruk gecikmesi.
7. Tarayıcıdan LCP, INP, TTFB; rota ve sürüm etiketiyle.
8. 1000 kurum ölçeğinde sentetik tohum.

### 2.4 Ne zaman

| Hamle | Ölçüm | Ne işe yarar |
|---|---|---|
| **0** | **T0:** bugünkü sistem, geri yüklenmiş kopyada, iki veri hacmiyle | §2.5 tablosu dolar; §1'deki TAHMİN'ler sayıya döner; eski depodaki aday düzeltmelerin sırası belli olur |
| **1** | **T1:** taşınmış sistem; aynı şema, aynı veri, aynı senaryolar | Çerçeve değişiminin etkisi sorgu biçiminden ayrılır. Öneri: T1, T0'dan belirgin kötüyse kesim yapılmaz (eşik T0'dan sonra yazılır) |
| **2** | **T2:** altyapı değişince aynı senaryolar | Barındırma ve motor etkisi ayrışır. Motor değişirse sorgu planları ve §6.2 yeniden ölçülür |
| **3** | **T3.x:** her dilimde eski ekran ile yeni ekran | §3 bütçeleri dilimin kabul ölçütü olur |

### 2.5 Taban tablosu (boş şablon)

Her satır iki veri hacmi için ayrı doldurulur. Boş hücre "ölçülmedi" demektir; tahminle doldurulmaz.

| Senaryo (bugünkü ekran → hedef) | p50 ms | p95 ms | Sorgu / istek | Yanıt KB | İstek / sayfa | LCP ms | JS KB | Tarih · sürüm |
|---|---|---|---|---|---|---|---|---|
| Açılış: `/Makro`, `/Dashboard` → K-01 | | | | | | | | |
| Proje listesi → K-06 | | | | | | | | |
| Proje ayrıntısı (ilk açılış) → K-07 | | | | | | | | |
| Görev listesi → K-08 | | | | | | | | |
| Görev ayrıntısı penceresi → K-09 | | | | | | | | |
| Pano (1000 görevli proje) → K-07 › İşler | | | | | | | | |
| Finans Merkezi `/Finance` (genel sekme) → K-11, K-07 › Finans | | | | | | | | |
| Belgeler → K-13 | | | | | | | | |
| Kurumun hibe öneri akışı → K-02 | | | | | | | | |
| Hibe dosyası → K-05 | | | | | | | | |
| Hibe "Bugün" `/Grants/Today` (host) → O-01 | | | | | | | | |
| İşletim başvuru listesi → O-03 | | | | | | | | |
| Herkese açık katalog `/Hibeler` → G-01 | | | | | | | | |
| Arama (Ctrl K) → K-17 | | | | | | | | |
| Kaydetme: görev güncelle, gider ekle → K-09, K-12 | | | | | | | | |
| Giriş → K-24 | | | | | | | | |
| Boşta sunucu, 60 dk (istek yok): sorgu / dk ve CPU | | | | | | | | |

---

## 3. Bütçeler

Aşağıdaki sayıların tamamı **HEDEF**'tir; ölçümden türetilmedi. Koşul: ılık önbellek, tek web örneği, 1000 kurum ölçekli veri. Süre sunucuda ölçülür (ağ hariç). LCP ve INP sınırları Web Vitals'ın "iyi" eşikleridir.

| Ekran türü | Örnek | Sunucu p95 | Sorgu / istek | Yanıt (sıkıştırılmış) | Açılışta istek | Tarayıcı | Not |
|---|---|---|---|---|---|---|---|
| Liste | K-04, K-06, K-08, K-13, O-03 | ≤ 300 ms | ≤ 6; K, P ve G'den bağımsız | ≤ 50 KB / sayfa | 1 | LCP ≤ 2,5 sn | Taban ölçülünce yeniden ayarlanır |
| Ayrıntı (üst bölüm) | K-05, K-07, K-09, K-14 | ≤ 250 ms | ≤ 8 | ≤ 10 KB | 1; açılan sekme başına +1 | LCP ≤ 2,5 sn | Taban ölçülünce yeniden ayarlanır |
| Ana Sayfa | K-01, O-01 | ≤ 200 ms | ≤ 4; okuma modelinden | ≤ 30 KB | 1 | LCP ≤ 2,5 sn | Taban ölçülünce yeniden ayarlanır |
| Arama | K-17 | ≤ 150 ms | ≤ 3 | ≤ 10 KB | bekletmeli tek istek | INP ≤ 200 ms | Taban ölçülünce yeniden ayarlanır |
| Kaydetme | K-09, K-12, formlar | ≤ 400 ms | ≤ 10; dış çağrı 0 | ≤ 5 KB | 1; ardından liste isteği yok | INP ≤ 200 ms | Taban ölçülünce yeniden ayarlanır |
| Herkese açık | G-01 | ≤ 200 ms | ≤ 3; N'den bağımsız | ≤ 60 KB | 1 | LCP ≤ 2,5 sn | Taban ölçülünce yeniden ayarlanır |

Ortak bütçeler (HEDEF; taban ölçülünce yeniden ayarlanır):

- Kabuk JS'i ilk yüklemede ≤ 200 KB, rota parçası ≤ 80 KB (aktarılan). Rotalar arası geçişte kabuk yeniden inmez.
- Hiçbir uç kurum sayısıyla artan sayıda sorgu çalıştırmaz. Sınama: K = 10 ve K = 1000 veride aynı sorgu sayısı.
- Boşta sunucunun dakikadaki sorgu sayısı T0'da ölçülür; hedef o sayının altıdır.
- Bütçeyi aşan değişiklik yayına çıkmaz: sorgu bütçesi testi ve paket boyutu denetimi her değişiklikte çalışır.

---

## 4. Ön yüz

| # | Bugünkü sorun | Etiket | Öneri (HEDEF) | Ölçüt |
|---|---|---|---|---|
| 1 | Kabuk her sayfada yeniden kurulur; her gezinme tam yüklemedir | KANIT† (D08 §1) | Tek React + TypeScript kabuk, istemci yönlendirmesi; kabuk bir kez yüklenir (KARAR K-23) | Gezinme başına istek sayısı ve aktarılan KB |
| 2 | Yedi ayrı API erişim yolu; hata, yeniden deneme ve önbellek davranışı yola göre değişir | KANIT† (D08 §5) | Sunucu şemasından üretilen tek tipli istemci; başka erişim yolu mimari testle engellenir | Erişim yolu sayısı = 1 |
| 3 | Ada başına ayrı sorgu istemcisi; oturum deposunda 1 saatlik kalıcılık | KANIT | Tek sorgu önbelleği. Tam sayfa yükleme kalkınca kalıcılığın gerekçesi de kalkar: kaldırılır ya da kişisel veri içermeyen anahtarlarla sınırlanır | Gezinme başına yinelenen istek |
| 4 | Büyük ve boşlukları küçültülmemiş parçalar; yalnız bazı sayfaların kullandığı betikler her sayfada (finans penceresi, hızlı görev, para girişi, kayıtlı görünümler, yapay zekâ hub istemcisi) | Boyut KANIT · gereksizlik ŞÜPHE (D08 §6) | Rota bazlı kod bölme; üretim derlemesinde tam küçültme; paket bütçesi (§3) her değişiklikte denetlenir | Rota başına aktarılan KB |
| 5 | Statik dosya başlıkları kodda tanımlı değil; ada girişlerinin adında özet yok (`?v=` ile sürümlenir) | KANIT · başlık DOĞRULANMADI | Adında içerik özeti olan dosyalar uzun süreli ve değişmez (`immutable`) önbellekle, HTML `no-cache` ile sunulur | Ilık yüklemede aktarılan KB |
| 6 | Service worker HTML'i kullanıcıdan bağımsız anahtarla saklar; iki ayrı yerden kaydedilir | Yapı KANIT · risk ŞÜPHE | HTML ve API yanıtı service worker önbelleğine girmez; yalnız sürümlü statik dosya girer; çıkışta önbellek silinir (PRF-02) | Çıkış sonrası saklı HTML = 0 |
| 7 | Çeviri kaynakları büyük (554 KB ve 472 KB); 25 dil dosyasından yalnız ikisi dolu | KANIT† · inen boyut DOĞRULANMADI | Dil ve alan başına parça; yalnız etkin dil; rota parçasıyla birlikte yüklenir | Rota başına çeviri KB |
| 8 | Görseller bellek kopyalı indirme yolundan gelir; önbellek başlığı tanımlı değil. Küçük boyutlu kopya üretilip üretilmediği DOĞRULANMADI | KANIT (yol) | Nesne deposundan imzalı adres ya da ters vekil; boyutlandırılmış kopya; tembel yükleme. Adres içerik özetini taşıdığı için değişmez önbellek | Görsel başına sunucu belleği ve aktarılan KB |
| 9 | Uzun listeler: istemci 1000 satır ister ve hepsini çizer | ŞÜPHE (D09 §6) | Sunucu sayfalaması ve sanallaştırma: yalnız görünen satırlar çizilir; pano sütun başına sayfalı | INP; DOM düğümü sayısı |
| 10 | Kaydetmeden sonra tam yenileme | KANIT† (D08 §5) | İyimser güncelleme ve hedefli geçersiz kılma. Yanıt değişen kaydı ve `eylemler`i taşır; çakışmada sürüm damgasıyla geri alınır | Kaydetme sonrası istek sayısı |
| 11 | Aynı veri iki anahtarla iki kez istenir (kullanıcı listesi; yorumlar hem ayrıntıda hem ayrı uçta) | ŞÜPHE (D02 §4.4) | İstek tekilleştirme: tek anahtar sözlüğü; eşzamanlı aynı istek birleştirilir | Yinelenen istek = 0 |
| 12 | SignalR istemcisi iki kopya; kapalı köprünün parçası hâlâ yükleniyor | KANIT · iki kopya KANIT† | Kabukta tek kalıcı bağlantı, tek kopya; kullanılmayan kod silinir | Sekme başına bağlantı sayısı |

Korunacak sağlam parçalar (KANIT†, D08 §5): `httpClient`, sorgu istemcisi varsayılanları, `optimisticList`, `useDirtyGuard`, `storageScope`, ada hata sınırı.

---

## 5. API

| # | Bugünkü sorun | Etiket | Öneri (HEDEF) | Ölçüt |
|---|---|---|---|---|
| 1 | Fazla veri: seçici için tam proje DTO'su ve bütün görevler; pano için 1000 tam `TaskDto` | KANIT (seçici) · ŞÜPHE (pano) | Ekrana özel yalın izdüşüm; seçiciler aranabilir ve en çok 20 satır döner | Yanıt KB |
| 2 | N+1: kurum başına, açık çağrı başına, teslim paketi başına, satır başına sorgu | KANIT (§1.2 satır 11, 13, 15) · diğerleri ŞÜPHE | Toplu yükleme; her uca sorgu bütçesi testi | Sorgu / istek; K ve N'den bağımsız |
| 3 | Sayfalama: `List<T>` dönen sınırsız uçlar; 1000'lik sayfalar; süzgeç yalnız yüklenen sayfada | ŞÜPHE (D09 §6; D03 §6) | Her liste imleçli sayfalı, sunucuda sıralı ve süzülü, zorunlu üst sınırlı; sayaçlar ayrı özet alanında (PRF-05) | Yanıt KB p95 |
| 4 | Ekran başına çok istek: pano 9 + 1, belgeler en az 8, görev ayrıntısı ≈ 7, proje ayrıntısı ardışık ≈ 8 servis | KANIT (pano) · ŞÜPHE | Ekran sorgusu: üst bölüm tek istekte, sekmeler açılınca. Parça başına süre bütçesi; yavaş parça bütünü bekletmez (kısmi yanıt) | Ekran açılışında istek sayısı |
| 5 | `eylemler` hesabı satır başına ek sorgu doğurabilir | Hedef modelin riski | Liste satırında `eylemler` yalnız satırla birlikte yüklenen alanlardan hesaplanır; satır başına sorgu bütçe testiyle yasaklanır | Liste sorgu sayısı satır sayısından bağımsız |
| 6 | Toplu işlem yok: toplu görev işlemi görev başına ayrı istek gönderir | ŞÜPHE (D02 §6) | Toplu uç: tek istek, tek işlem, satır bazlı sonuç listesi | Toplu işlem başına istek |
| 7 | Yazma yanıtı bütün DTO'yu yeniden kurar; başlık ayrıca yeniden istenir | ŞÜPHE (D01 §6) | Yazma yanıtı değişen kaydı ve `eylemler`i taşır; ayrı izin ya da başlık isteği olmaz | Yazma başına sorgu ve istek |
| 8 | Koşullu istek yok | KANIT (yokluk) | `ETag` ve `If-None-Match`. Yanıt kullanıcıya özel `eylemler` taşıdığı için doğrulayıcı, kayıt sürümü ile kullanıcının izin sürümünden üretilir; yanıt `private` işaretlenir. Yalnız ucuz sürüm damgası olan kaynaklarda kullanılır | 304 oranı; 304 başına sorgu ≤ 1 |
| 9 | Sıkıştırma dinamik ve en hızlı düzeyde | KANIT | Dinamik yanıtta hızlı düzey kalır; statik dosyalar derlemede en yüksek düzeyde önceden sıkıştırılır | Aktarılan KB; sunucu CPU |
| 10 | Hız sınırı tek kova: kurum başına 1000; bütün host kullanıcıları ortak; anonim IP başına 1000 | KANIT | Uç sınıfına göre ayrı sınır: anonim katalog, giriş, yazma, dışa aktarma, yapay zekâ. Host'ta kullanıcı başına | 429 oranı; anonim uçta sorgu / dk |
| 11 | Okurken yazan uçlar: belge ayrıntısı erişim kaydı yazar; herkese açık form sayaç artırır | ŞÜPHE (D04 §6) | Okuma uçları yazmaz; erişim kaydı outbox'a bırakılır | GET başına yazma = 0 |
| 12 | Dış çağrı istek içinde (takvim, yapay zekâ) | ŞÜPHE | Kuyruk, zaman aşımı ve kullanıcıya görünen durum ("eşitleniyor") (PRF-15) | Kaydetme p95; istek içinde dış çağrı = 0 |

---

## 6. Veritabanı

### 6.1 Sorunlar ve öneriler

| # | Konu | Bugün | Etiket | Öneri (HEDEF) | Ölçüt |
|---|---|---|---|---|---|
| 1 | Sorgu sayısı | §1.2'deki uçlar; sayıların hepsi sayım | TAHMİN | Uç başına sorgu bütçesi ve testi | Sorgu / istek |
| 2 | Bellekte süzme ve toplama | Yüklenen listeler bellekte süzülür, toplanır, sıralanır: bütçe toplamları, "Bugün", öneri akışı, kur seçimi, açık katalog | KANIT (kur, açık katalog) · diğerleri ŞÜPHE | Süzme, gruplama ve toplam SQL'de (iyi örnek: `GetPortfolioAsync`) | İstek başına okunan satır |
| 3 | Kiracı süzgeci ve indeks öneki | 402 indeksin 80'i `TenantId` ile başlar | KANIT† | Kural: kurum **listesi** sorgusu olan her tabloda `(TenantId, <liste sıralaması>)`; alt tablolarda yalnız üst kayıt kimliği | Planda arama (seek) var, sıralama adımı yok |
| 4 | Süzgecin elle kapatılması | `Disable<IMultiTenant>` 34 yerde, alan üzerinden 45'ten fazla yerde; `CurrentTenant.Change` 155 yerde | KANIT† (D07 §6) | Üç açık okuma yolu (README §4.7); kurumlar arası okuma tek kapıdan (PRF-03) | K = 10 ve K = 1000'de aynı sorgu sayısı |
| 5 | Toplu işlem | Bildirim temizliği satırları belleğe alıp siler; "tümünü okundu yap" satır satır günceller; TCMB eşitlemesi kurum × para birimi başına sorgu çalıştırır | ŞÜPHE · TCMB KANIT | Küme tabanlı güncelleme ve silme; büyük işlerde 5000'lik partiler (denetim temizliğindeki desen) | İş başına sorgu ve süre |
| 6 | Kilitlenme | "Toplu yüklemede kilitlenme" başka bir denetimden aktarılan bilgidir; kök neden kodda kanıtlanmadı | DOĞRULANMADI | Önce ölç: kilitlenme kayıtları, yalıtım ayarı (SQL Server'da `is_read_committed_snapshot_on`), en uzun işlemler. Çözüm ölçümden sonra yazılır | Günlük kilitlenme sayısı |
| 7 | Bağlantı havuzu | Kodda ayar yok; canlı bağlantı dizesi görülmedi | DOĞRULANMADI | Web ve işçi süreçleri için ayrı havuz sınırı; havuz beklemesi ölçülür | Havuz beklemesi p95 |
| 8 | Yeniden deneme ve zaman aşımı | Hiç ayar yok; geçici hata doğrudan kullanıcıya gider | KANIT | Okumada bilinçli yeniden deneme; elle işlem açan yollar ayrı ele alınır; komut zaman aşımı açık yazılır (PRF-14) | Geçici hata oranı |
| 9 | İzleme | Okumaların çoğu izlemeli varsayılanla çalışır | KANIT (sayım) | Okuma yolunda izlemesiz varsayılan; izleme yalnız yazma yolunda | İstek başına ayrılan bellek |
| 10 | Çoklu koleksiyon yükleme | Görev ayrıntısında dört `Include` | ŞÜPHE | Bölünmüş sorgu ya da sekme açılınca yükleme; yorumlar sayfalı | Okunan satır |
| 11 | Numara üretimi | Oku-artır-yaz; bazılarında tekil indeks yok | ŞÜPHE (D07 §10; D03 §6) | Tekil indeks ve yeniden deneme. Performans değil doğruluk konusudur; finans ve veri bütünlüğü başlığında ele alınır | — |
| 12 | Okuma modeli tabloları | Yok; her ekran ham tablolardan hesaplar | KANIT† | `iş kuyruğu`, `proje özeti`, `bütçe gerçekleşmesi`: olayla güncellenen türetilmiş tablolar. Her satırda hesaplanma zamanı; gecelik mutabakat. Hamle 3 boyunca yeniden kurulmamış dilimler olay üretmediği için zamanlanmış yeniden hesaplama da gerekir | Okuma sorgusu ≤ 2; mutabakat sapması = 0 |
| 13 | Parçalanma | Sıralı kimlik düzeltmesinden önce doğan kimlikler dağınık (kod yorumundaki ölçüm notu) | KANIT · canlıdaki durum DOĞRULANMADI | Taşımada kümelenmiş anahtar sırasıyla yüklenir, indeksler sonda kurulur (D07 §4) | Sayfa doluluğu |

### 6.2 İndeks şüpheleri

Aşağıdakilerin tamamı **ŞÜPHE**'dir (D07 §4). Canlı kopyada sorgu planı ve kullanım istatistiği görülmeden indeks eklenmez ve silinmez. Motor kararı (KARAR K-02) kesinleşmeden de verilmez: iki motorun kapsayıcı ve süzgeçli indeks davranışı farklıdır.

| Tablo | Gözlem | Etkilenen iş | Tutum |
|---|---|---|---|
| `AppTasks` | `BoardColumnId` üzerinde indeks görülmedi | Pano sütunu silme ve taşıma | Önce ölç |
| `AppProjectMembers` | `(ProjectId, UserId)` var; `UserId` ile başlayan yok | "Benim projelerim" | Önce ölç |
| `AppTaskTagAssignments` | `TagId` ile başlayan yok | Etikete göre süzme | Önce ölç |
| `AppTaskFavorites` | `TaskId` ile başlayan yok | Görev bazlı okuma | Önce ölç |
| `AppCalendarSyncMappings` | `TenantId` kolonu hiç yok | Kiracı kapsamı | Modelde ele alınır |
| 14 tablo: `AppDocuments`, `AppGrants`, `AppGrantCalls`, `AppGrantSources`, `AppDocumentAttachments`, `AppProjectBudgetLines`, `AppFundingTranches`, `AppRegistrationRequests`, `AiRequests`, `AiEvaluations`, `AppTaskTimeLogs`, `AppTaskShareLinks`, `AppIcalSubscriptions`, `AppWebhookSubscriptions` | `TenantId` ile başlayan indeks yok. Çoğunda üst kayıt kimliği indeksi yeterince seçici olabilir | Kurum listeleri | Önce ölç |
| `AbpAuditLogs` | Görünen indeks `(TenantId, ExecutionTime)`; temizlik yalnız `ExecutionTime` ile süzer | Denetim temizliği | Önek uyumu ölçülür |
| `AppIncomeEntries` | `CashAccountId` üzerinde indeks yok | Kasa kaldırılıyor | **Eklenmez** |

---

## 7. Önbellek

Beş kural:

1. Süreç içi bellek ve veritabanı kullanılır; dağıtık önbellek eklenmez (§11).
2. Her anahtar kurum kimliğini taşır. Kurumdan bağımsız kayıt türleri açıkça işaretlenir; bir mimari test bu türleri tek listede tutar. Makro ayarı örneği (§1.3) bu kuralın gerekçesidir.
3. İşçi süreci web sürecinin belleğini silemez. Geçersiz kılma, veritabanındaki küçük bir **sürüm damgası** tablosundan yürür; web süreci damgaları kısa aralıkla tek sorguyla okur (başlangıç HEDEF'i 5 sn). Motor PostgreSQL olursa bildirim kanalı değerlendirilir (KARAR K-02).
4. Yalnız süreyle geçersiz kılınan her veri, ekranda hesaplanma zamanını gösterir.
5. Önbellek yetki denetiminin önüne geçmez: önce izin, sonra önbellek. Bugünkü pano bandındaki sıra böyledir (KANIT) ve korunur.

| Tür | Bugün nasıl okunuyor (kanıt) | Önerilen strateji | Geçersiz kılma tetikleyicisi | Bayatlama riski | Kiracı sızıntısı riski ve önlemi | Ölçüt |
|---|---|---|---|---|---|---|
| **Hibe katalogları** | Önbellek yok. Kurumun öneri akışı açık kataloğun tamamını her istekte okur ve puanlar (≈ 25 sorgu TAHMİN; ŞÜPHE). Herkese açık sayfa 2 + 2 × N sorgu çalıştırır (yapı KANIT, §1.2 satır 15) | Açık katalog (çağrı, program, belge listesi, adım sayısı) süreç içinde kurumdan bağımsız tek kopya. G-01 için ayrıca kısa süreli çıktı önbelleği. Kuruma özel puan önbellekte değil okuma modelinde durur | Katalogda yayınlama, güncelleme, kapatma; tarama onayı; gün dönümü. Damga: `katalog` | Kapanan çağrının açık görünmesi. Son tarih okuma anında yeniden denetlenir | Katalog herkese açık veridir; risk düşük. Önlem: kopyada kuruma özel alan (puan, ilgi, not) bulunmaz; iki ayrı kayıt türü | G-01 isteği ≤ 3 sorgu ve N'den bağımsız; isabet oranı |
| **Kurum ayarları** | Ayar ve özellik okumaları çerçevenin süreç içi önbelleğinden gelir (çerçeve bilgisi). Kurum adı ve profili sayfa başına 1–2 sorgu (KANIT, `D/Tenants/TenantDisplayNameResolver.cs`). Paket özellikleri kuruma kopyalanır; "yeniden uygula" denene kadar bayat kalır (ŞÜPHE, D05 §1.4) | Kurum başına tek "kurum bağlamı" kaydı: ad, paket, özellikler, salt okunur durumu, para birimi. Oturum ucuyla döner | Profil kaydı, paket değişimi, abonelik durumu değişimi. Damga: `kurum:{id}` | Salt okunur kipe geçişin gecikmesi. Yazma yolunda damga her istekte doğrulanır | Anahtar kurum kimliğiyle başlar; host bağlamındaki okuma ayrı kayıt türüdür | Ilık durumda sayfa başına kurum bağlamı sorgusu = 0 |
| **Kullanıcı izinleri** | İzin verileri çerçeve önbelleğinden gelir. Paket tavanı her tekil denetimde 2 önbellek okuması yapar ve yeni küme kurar (KANIT). Menü çizimi ≈ 30–40 denetim (TAHMİN) | "Etkin izin kümesi" (rol ∩ paket) kullanıcı ve kurum başına tek kayıt; denetim küme üyeliğidir; yanıtlar `eylemler` taşır | Rol ataması, rol izni, paket tavanı, kullanıcının pasifleşmesi. Damga: `izin:{kurum}` ve `izin:{kullanıcı}` | **Geri alınan iznin geçerli kalması: güvenlik riski.** Kısa üst süre + damga karşılaştırması; yazma ve dışa aktarma yolunda taze doğrulama | Anahtar kullanıcı ve kurum kimliğini birlikte taşır; "danışman olarak" okuma yolunun kümesi ayrıdır | Ilık durumda istek başına izin sorgusu = 0; izin geri alındıktan sonra etkisizleşme süresi ≤ 5 sn (HEDEF) |
| **Dashboard özetleri** | İstatistik bandı gösterge başına 180 sn, yalnız süreyle; izin denetimi önbellekten önce (KANIT). Diğer sekiz uç sunucuda önbelleksiz; istemcide 60 sn, finansta 30 sn tazelik (KANIT) | Önbellek değil okuma modeli: `iş kuyruğu`, `proje özeti`, `bütçe gerçekleşmesi`. Ana Sayfa bu tablolardan okur; istemcide kısa tazelik kalır | İş olayları (outbox): görev, belge, rapor, para hareketi, başvuru aşaması | Kaçan olay kalıcı sapma üretir. Gecelik mutabakat ve satırda hesaplanma zamanı | Tablolar kiracı kolonludur ve süzgeç açıktır; ayrıca önbellek anahtarı yok | Ana Sayfa ≤ 4 sorgu; mutabakat sapması = 0 |
| **Referans verileri** | Özel önbellek yok. Görev penceresi 500 kullanıcı ve 1000 etiket ister; her kayıtta kurumun bütün etiketleri okunur; belge türleri ve klasörler her açılışta gelir (ŞÜPHE; D09 §3.3, D02 §6, D04 §6) | İki sınıf. Platform sabitleri (numaralandırma etiketleri, para birimleri, belge türü kataloğu) derlemeyle ya da sürümlü tek kopyayla gelir. Kurum sözlükleri (etiket, kategori, klasör, üye) kurum anahtarlıdır: istemcide sorgu önbelleği, sunucuda `ETag`. Büyük sözlük aranabilir seçici olur | Sözlük kaydının değişmesi. Damga: `sozluk:{kurum}:{tür}` | Yeni etiketin seçicide geç görünmesi (düşük etki) | Kurum sözlüğü kurum anahtarlıdır; platform sabitleri kiracısız ayrı türdür | Ilık durumda ekran açılışında sözlük isteği = 0; yanıt KB |
| **Döviz kurları** | Önbellek yok. Ekran yardımcısı 1000 satır ister; çözümleyici kayıt başına o güne kadarki bütün kurları yükler; aynı TCMB kuru kurum sayısı kadar yazılır (KANIT, §1.3) | TCMB kurları tek ortak tablo (KARAR K-11); kuruma özel kur ayrı. Süreç içinde `(gün, para birimi çifti)` anahtarlı kopya; geçmiş günün kaydı değişmez sayılır. Toplu hesapta kurlar bir kez yüklenir | Günlük eşitleme yeni gün yazınca; kurum özel kur girince. Damga: `kur` ve `kur:{kurum}` | Günün kuru gelmeden hesap yapılması. Yanıt kur tarihini taşır; eksik kur sessizce sıfır sayılmaz | Ortak kur kiracısızdır; kuruma özel kur kurum anahtarlıdır ve ortak kopyaya karışmaz | Toplu hesapta kur sorgusu ≤ 1; eşitleme sorgusu K'dan bağımsız |

---

## 8. Akıllı veri yükleme

| Ekran | İlk istekte gelen (ekran sorgusu) | Sonradan (sekme açılınca, kaydırınca) | Önceden (üzerine gelince, boşta) | Hiç çekilmeyen |
|---|---|---|---|---|
| **K-01** Ana Sayfa | En çok 3 öne çıkan iş, iş kuyruğunun ilk sayfası, sayaçlar; hepsi okuma modelinden | Kuyruğun devamı (imleç); ikincil kartlar | Öne çıkan işin hedef ekranının sorgusu | Bugünkü dokuz ayrı pano ucu; kaynağı olmayan kartlar; bütün görev listesi |
| **K-04** Hibe Dosyalarım | Dosya satırları (aşama, sıradaki eylem, son tarih), ilk sayfa | Sonraki sayfa; süzgeç sayıları | Üzerine gelinen satırın K-05 üst bölümü | Dosya içi belge, bütçe ve ileti ayrıntıları |
| **K-05** Hibe Dosyası | Başlık, aşama şeridi, `eylemler`, Özet sekmesi | Başvuru ve karar · Belgeler · Proje planı · Raporlar: açılınca. Etkinlik akışı sayfalı (bugün hepsi çekilip 30'u gösteriliyor, ŞÜPHE) | Aşamaya göre en olası sonraki sekme | Kurumlar arası istatistiğin her açılışta hesabı (bugün karar sekmesinde, ŞÜPHE) |
| **K-07** Proje | Başlık, özet sayıları (`proje özeti`), `eylemler`, Özet sekmesi | İşler · Finans · Belgeler · Rapor: açılınca; pano sütunları sayfalı | En sık açılan sekme (kullanım sayacı ölçülene dek hangisi olduğu TAHMİN) | Bütün görevlerin tam DTO'su; hiç açılmayan Finans ve Gösterge verisi; zaman kayıtları |
| **K-08** Görevler | Süzülmüş ilk sayfa (yalın satır), toplam ve durum sayıları | Sonraki sayfa; pano ya da takvim görünümü seçilince kendi izdüşümü | Üzerine gelinen görevin K-09 üst bölümü | 1000'lik tam liste; açıklama, yorum ve ek alanları |
| **K-09** Görev (yan panel) | Görev alanları, `eylemler`, alt görev sayıları | Yorumlar (sayfalı), ekler, bağımlılıklar, gider ve gelir: sekme açılınca | — | 500 kullanıcı, 1000 etiket, projenin 1000 görevi (yerine aranabilir seçici) |
| **K-11** Finans | Projeler arası toplamlar (`bütçe gerçekleşmesi`), dönem süzgeci | Proje kırılımı; hareket listesi sayfalı | — | 1000 projelik tam liste ve görevleri; teslim paketi ön denetimleri (bugün paket başına, ŞÜPHE) |
| **K-13** Belgeler | Klasör ağacının ilk düzeyi, belge listesinin ilk sayfası, sayaçlar: tek istek (bugün en az 8, ŞÜPHE) | Alt klasörler açılınca; öneriler ve uyum paneli açılınca | — | 1000 klasörün tamamı; erişim günlüğü; dosya içeriği |
| **K-17** Arama | Palet açılınca son gidilenler (istemciden; istek yok) | Yazarken bekletmeli tek istek; tür başına en çok 5 sonuç | — | Bütün katalog adları; tam görev listesi servisi |
| **O-01** Masa | Bekleyen işler (kurumlar arası `iş kuyruğu`), öncelik sırasıyla ilk sayfa | Sonraki sayfa; kurum kartı | — | Bütün kurumların başvuru, belge, bütçe, rapor ve iletileri; bütün kurumların kullanıcıları (bugün hepsi, ŞÜPHE) |
| **O-03** Dosyalar | Bütün kurumların dosya satırları: sayfalı, sunucuda süzülü, tek sorgu, izdüşümde `TenantId` | Sonraki sayfa | — | Kurum başına ayrı sorgu; atama, belge ve rapor ayrıntıları |
| **G-01** Açık katalog | Sayfa ve ilk kartlar (sunucuda sayfalı) | Sonraki sayfa | — | Kart başına belge listesi; kişiye özel hiçbir veri |

Ön yükleme kuralları (HEDEF):

1. Yalnız GET ve yalnız ekran sorgusu ön yüklenir; fare 150 ms üzerinde durunca başlar, iptal edilebilir.
2. Dokunmatik cihazda ve veri tasarrufu açıkken ön yükleme kapalıdır; ön yükleme hız sınırına sayılır.
3. Sekme verisi bir kez yüklenir; tazelik süresi içinde sekmeler arası geçiş istek üretmez.
4. Sayfa görünür değilken arka planda yenileme yapılmaz.

---

## 9. Arka plan işleri ve gerçek zaman

| # | Konu | Bugün | Etiket | Öneri (HEDEF) | Ölçüt |
|---|---|---|---|---|---|
| 1 | İşçilerin yeri | 24 işçi web sürecinde | KANIT | Ayrı işçi süreci; kalıcı zamanlama tablosu, son çalışma kaydı, tek lider kilidi (PRF-09) | Web p95'in saat başındaki sıçraması |
| 2 | Zamanlama | 14 saatlik iş aynı anda başlar; 24 saatlik işler hiç çalışmayabilir | ŞÜPHE | Duvar saatine bağlı zamanlama; işler dakikalara yayılır; kaçan çalıştırma açılışta telafi edilir | İş başına son başarı zamanı |
| 3 | Kuyruk yoklaması | Saniyede bir; günde 86.400 yoklama | KANIT | Olayla uyandırma ve seyrek güvenlik yoklaması. Anlık bildirim gecikmesi bugünkünden kötü olamaz: 1 sn'lik seçim bunun için yapılmıştı | Boşta sorgu / dk; bildirim gecikmesi p95 |
| 4 | Kurum gezen işler | Saat başı bütün kurumların kayıtları belleğe alınır | ŞÜPHE | Küme tabanlı tek sorgu ve partiler; "vadesi gelen" kayıt indeksli seçilir | İş süresinin K ile büyümesi |
| 5 | İstek içindeki dış çağrı | Takvim eşitleme ve yapay zekâ yanıtı istek içinde | ŞÜPHE | Outbox üzerinden işçiye; çağrı türü başına zaman aşımı ve devre kesici (PRF-15) | Kaydetme p95 |
| 6 | SignalR | 4 hub; her sayfada yeniden bağlantı; iki istemci kopyası; varlık bilgisi süreç belleğinde | KANIT · KANIT† | Kabukta tek kalıcı bağlantı ve konu abonelikleri; arka düzlem yok (tek web örneği). İşçiden gelen olay web sürecine outbox üzerinden ulaşır | Kullanıcı başına bağlantı; saatlik yeniden bağlanma |
| 7 | Bildirim yayılımı | "Hibe önerildi" kurumun bütün etkin kullanıcılarına gider, izin süzgeci yok; "tümünü okundu yap" satır satır günceller | ŞÜPHE (D10 §1.4; D09 §3.1) | Alıcı kümesi izinle süzülür; yayılım işçide ve partili; toplu okundu tek güncelleme | Bildirim başına alıcı; yayılım süresi |
| 8 | Pano canlı yenileme | Köprü kapalı; sunucu bu olayları göndermiyor | KANIT | Ana Sayfa canlı yenilemeyi okuma modeli olaylarından alır; olay yoksa kısa tazelik yeter | Olaydan ekrana gecikme |
| 9 | İkinci örnek | Süreçler arası kilit yok; süreç içi durum bölünür | ŞÜPHE | Tek web örneği ve tek işçi. İkinci örnek §11'deki ölçümle açılır (PRF-16) | — |

---

## 10. Öncelikli öneri listesi

Sıra README'deki öncelik tanımlarına göredir. Kaynak sütunundaki "D09 #n", performans denetiminin on beş önerisinden n numaralısıdır.

| Kod | Öncelik | Öneri | Kaynak | Hamle | Eski depoda aday mı |
|---|---|---|---|---|---|
| PRF-01 | P0 | Ölçüm temeli | D09 #5 | 0 · 1 · 2 | Evet: yalnız ölçüm ortamı ayarı |
| PRF-02 | P0 | Service worker HTML önbelleği | D08 §6 | 0 · 3 | Evet: önce test |
| PRF-03 | P1 | Kiracılar arası okuma kapısı | D09 #3; D01 §6 | 3 | Hayır |
| PRF-04 | P1 | Uygunluk puanı okuma modeli | D09 #2 | 3 | Hayır |
| PRF-05 | P1 | Liste sözleşmesi | D09 #4 | 3 | Hayır |
| PRF-06 | P1 | Proje listesi ve seçici | D09 #1; D03 §6 | 0 · 3 | Evet: seçiciler hafif uca |
| PRF-07 | P1 | Kalıcı kabuk, tek oturum ucu, etkin izin kümesi | D09 #6, #7, #8 | 3 | Kısmen: host kurum rozeti |
| PRF-08 | P1 | Ana Sayfa: iş kuyruğu okuma modeli, tek ekran sorgusu | D09 #9, #13 | 3 | Hayır |
| PRF-09 | P1 | İşçi süreci ve kuyruk | D09 #14; D10 §3.1 | 2 | Hayır: yalnız ölçüm |
| PRF-10 | P1 | Hibe kataloğu: tek kopya ve herkese açık sayfa | D09 §4; D01 §6; ek okuma | 0 · 3 | Evet: toplu yükleme |
| PRF-11 | P2 | Bütçe gerçekleşmesi | D09 #10; D03 §6 | 3 | Hayır |
| PRF-12 | P2 | Döviz kuru | D03 §6, §7.2 | 3 | Hayır |
| PRF-13 | P2 | Görev ekranları: yalın izdüşüm, bölünmüş ayrıntı | D09 #11, #12; D02 §6 | 3 | Hayır |
| PRF-14 | P2 | Veri erişim varsayılanları ve günlük | D09 #15 | 2 | Evet: günlük döndürme |
| PRF-15 | P2 | İstek içindeki dış çağrılar ve dosya indirme | D02 §6; D04 §6; D06 §6 | 2 | Evet: indirme akışı |
| PRF-16 | P3 | İkinci web örneğine hazırlık | D09 §4; D07 §10 | 3'ten sonra | Hayır |

**Eski depodaki adaylar.** Hepsi şemasızdır ve küçüktür; her biri ayrı değişiklik ve test ister; ürün sahibinin onayı olmadan yapılmaz. Sırayı T0 ölçümü belirler. Eski depoda bunların dışında iyileştirme önerilmez: hedef yeni depodur.

#### P0 — PRF-01 ve PRF-02

| Alan | PRF-01 · Ölçüm temeli | PRF-02 · Service worker HTML önbelleği |
|---|---|---|
| Mevcut sorun | GET uçları için p95 hesaplanamıyor; istek başına sorgu sayısı, yanıt boyutu ve tarayıcı hızı hiç ölçülmüyor (§1.6, KANIT). Bu belgedeki bütün sorgu sayıları TAHMİN'dir | Başarılı her HTML gezinmesi çalışma önbelleğine yazılıyor; anahtar kullanıcıya bağlı değil (yapı KANIT). Ortak bilgisayarda, çevrimdışıyken önceki kullanıcının sayfası görünebilir (ŞÜPHE; denenmedi) |
| Önerilen çözüm | Hamle 0'da kopya ortamında §2.5 tablosu doldurulur. Yeni depoda §2.3'teki sekiz madde baştan kurulur; sorgu bütçesi testleri her uca yazılır | Önce test. Doğrulanırsa oturum gerektiren HTML önbelleğe yazılmaz ve çıkışta çalışma önbelleği silinir. Yeni kabukta service worker yalnız sürümlü statik dosya tutar |
| Kullanıcıya faydası | Doğrudan yok. Sonraki her iyileştirmenin işe yaradığı görülür; gerileme yayından önce yakalanır | Başka birinin verisini görme riski kalkar |
| Teknik faydası | Öncelik sırası kanıta dayanır; hamleler birbiriyle karşılaştırılabilir | Tarayıcı önbelleği kullanıcı ve kurum sınırına uyar; çevrimdışı davranış tanımlı olur |
| Maliyet ve karmaşıklık | Düşük–orta. Eski depoda kod değişmez (ayar). Yeni depoda ölçüm kitaplığı ve toplayıcı | Düşük: birkaç satır ve önbellek sürümünün artırılması |
| Risk | Etiket sayısının patlaması; kurum ya da kişi kimliğinin ölçüm verisine girmesi. Önlem: rota şablonu; kurum etiketi yalnız örneklemede | Çevrimdışı açılış zayıflar; eski service worker tarayıcılarda kalır. Önlem: sürüm yükseltme, etkinleşirken eski önbelleğin silinmesi |
| Bağımlılıklar | Geri yüklenmiş canlı kopyası; sentetik tohum; gözlem altyapısı (Hamle 2) | Eski depodaki düzeltme ürün sahibinin onayına bağlıdır; yeni kabuk KARAR K-23 |
| Kabul ölçütü | §2.5'in her satırı T0 ve T1 için dolu; her yeni uçta sorgu bütçesi testi var | A çıkış yaptıktan sonra B, ağ kapalıyken A'nın hiçbir sayfasını açamaz |
| Ölçülecek metrik | §2.1'deki on ölçü | Çıkıştan sonra çalışma önbelleğindeki HTML kaydı sayısı (0 olmalı) |
| Doğrulama yöntemi | Her senaryo üç kez koşulur; sapma yazılır; tablo tarih ve sürüm taşır | İki kullanıcılı, ağı kapatan tarayıcı testi |
| Hamle | 0 (T0) · 1 (T1 ve ölçüm kitaplığı) · 2 (kalıcı gözlem) | 0 (test; onaylanırsa düzeltme) · 3 (yeni kabuk kuralı) |

#### P1 — PRF-03 ve PRF-04

| Alan | PRF-03 · Kiracılar arası okuma kapısı | PRF-04 · Uygunluk puanı okuma modeli |
|---|---|---|
| Mevcut sorun | İşletim uçları kurumları tek tek gezer. Başvuru listesi 3 + K sorgu çalıştırır ve sayfalamaz (yapı KANIT, §1.2 satır 11). Tek kaydın kurumunu bulmak K'ya kadar sorgu ister; "Bugün" bütün kurumların verisini belleğe alır (ŞÜPHE) | Aday listesi her kurum için firma sinyalini yeniden kurar (döngü KANIT; ≈ 11 okuma / kurum, K = 1000'de ≈ 11.000 sorgu TAHMİN). Kurumun öneri akışı her istekte açık kataloğun tamamını yeniden puanlar (≈ 25 sorgu TAHMİN) |
| Önerilen çözüm | Tek bir "kurumlar arası okuma" katmanı: süzgeç yalnız orada kapanır, tek sorgu çalışır, izdüşüm `TenantId` taşır, sonuç sayfalıdır. Kayıt kimliğinden kurum tek sorguyla bulunur | İki türetilmiş tablo: firma sinyali (kurum başına) ve uygunluk puanı (kurum × açık çağrı). Profil, proje ya da çağrı değişince işçi günceller; ekranlar sayfalı okur |
| Kullanıcıya faydası | O-01 ve O-03 kurum sayısı arttıkça yavaşlamaz (TAHMİN; K = 1000 veride ölçülecek) | Öneri ve aday ekranları hesap beklemez; puanın ne zaman hesaplandığı görünür |
| Teknik faydası | Sorgu sayısı K'dan bağımsız olur. Süzgecin kapatıldığı yer sayısı (bugün 34 + 45'ten fazla, KANIT† D07 §6) tek kapıya iner | Okuma maliyeti K ve N'den bağımsızlaşır; puanlama yükü web sürecinden çıkar |
| Maliyet ve karmaşıklık | Orta–yüksek: hibe alanının bütün işletim servisleri | Yüksek: yeni tablolar, olaylar, yeniden hesaplama işi |
| Risk | Yalıtım hatası: bir kurumun verisi başkasına görünür. Önlem: tek yetkili kapı, gerekçeli ve kayıtlı erişim, mimari test | Bayat puan; kaçan olayda kalıcı sapma. Önlem: hesaplanma zamanı, gecelik mutabakat, "yeniden hesapla" eylemi |
| Bağımlılıklar | Hedef mimarinin üç okuma yolu (README §4.7); PRF-05; PRF-01 | PRF-09 (işçi), outbox, PRF-10. Türetilmiş veri taşınmaz, yeniden üretilir (README §4.8) |
| Kabul ölçütü | K = 10 ve K = 1000 veride aynı sorgu sayısı; yalıtım testleri geçer | Aday listesi bütçe içinde ve K'dan bağımsız; örneklemde eski ve yeni puan birebir aynı |
| Ölçülecek metrik | Sorgu / istek, p95, okunan satır | Ekran başına sorgu; K = 1000'de süre; olaydan tabloya gecikme |
| Doğrulama yöntemi | İki ölçekte sorgu bütçesi testi; kurumlar arası sızıntı testi | Eski hesaplayıcı ile yeni tablo aynı veride karşılaştırılır; fark listesi boş olmalı |
| Hamle | 3 (hibe dosyası dilimi). Kurum sayısı daha önce hızla artarsa öne alınır; eşik T0 ile yazılır | 3 |

#### P1 — PRF-05 ve PRF-06

| Alan | PRF-05 · Liste sözleşmesi | PRF-06 · Proje listesi ve seçici |
|---|---|---|
| Mevcut sorun | `List<T>` dönen uçlarda sınır yok; istemciler 1000'lik sayfa ister; süzgeç ve arama yüklenen sayfanın içinde kalır (fatura süzgeci, finans defteri). Hepsi ŞÜPHE; finans defterindeki bir doğruluk riskidir | Proje listesi, sayfadaki projelerin bütün görevlerini yükleyip ölçüleri bellekte hesaplar. Finans Merkezi bu ucu yalnız seçici doldurmak için 1000'lik sayfayla çağırır (KANIT, §1.2 satır 1–2); dört yerde daha aynı kullanım var (ŞÜPHE) |
| Önerilen çözüm | Sözleşme kuralı: her liste imleçli sayfalı, sunucuda sıralı ve süzülü, zorunlu üst sınırlı; sayaçlar ayrı özet alanında. Sınırsız liste dönen ucu mimari test reddeder | Seçiciler depodaki hafif uca geçer (görev konsolu zaten kullanıyor, KANIT† D09 §3.2). Liste ölçüleri SQL'de proje başına gruplanır; hedefte `proje özeti` okuma modeli |
| Kullanıcıya faydası | Büyük kurumda liste açılır kalır; süzgeç bütün veride çalışır | Finans ekranı ile gider ve gelir pencereleri daha az bekletir (TAHMİN; ölçülecek) |
| Teknik faydası | Yanıt boyutu ve bellek öngörülebilir olur | Okunan satır ve ayrılan bellek P × G'den bağımsızlaşır |
| Maliyet ve karmaşıklık | Orta: bütün liste ekranları; sıralama seçenekleri ve kayıtlı görünümler imlece uyarlanır | Düşük (seçici) – orta (liste ölçüleri) |
| Risk | Sayfa numarasına atlama ve toplam sayfa bilgisi kalkar; dışa aktarma ayrı yol ister. Önlem: dışa aktarma işçide, akışla | Risk puanı bugün görev düzeyinde hesaplanıyor; SQL'e taşınınca sonuç değişebilir. Önlem: eşitlik testi |
| Bağımlılıklar | Tipli istemci; kayıtlı görünümlerin geçişi (KARAR K-14) | Eski depoda yapılacaksa ürün sahibinin onayı; T0 ölçümü |
| Kabul ölçütü | Mimari test geçer; hiçbir liste yanıtı üst sınırı aşmaz | `/Finance` açılışında görev tablosuna sorgu yok; liste ölçüleri eski hesapla birebir aynı |
| Ölçülecek metrik | Yanıt KB p95; istek başına okunan satır | `/Finance` ve proje listesinde p95, sorgu, okunan satır, ayrılan bellek |
| Doğrulama yöntemi | Sözleşme testi; 1000 kurumluk veride liste senaryoları | Aynı veride eski ve yeni liste yanıtı karşılaştırılır |
| Hamle | 3 (her dilimde). Finans defterindeki doğruluk riski finans diliminde P0 adayıdır | 0 (aday; onaya bağlı) · 3 (K-06, K-11) |

#### P1 — PRF-07 ve PRF-08

| Alan | PRF-07 · Kalıcı kabuk, tek oturum ucu, etkin izin kümesi | PRF-08 · Ana Sayfa: iş kuyruğu okuma modeli, tek ekran sorgusu |
|---|---|---|
| Mevcut sorun | Her gezinmede kabuk yeniden kurulur: ≈ 30–40 izin denetimi, kabuk durumu sorguları, zil sayımı iki kez; host'ta bütün kiracılar iki kez okunur (yapı KANIT, sayılar TAHMİN; §1.1) | Açılış ekranları çok uçlu ve hesaplamalıdır: Genel Bakış 9 veri ucu ve bir düzen ucu çağırır (KANIT); bant soğukken ≈ 35–37 sorgu (TAHMİN); hibe "Bugün" her şeyi bellekte hesaplar (ŞÜPHE) |
| Önerilen çözüm | Kabuk bir kez yüklenir. Tek `oturum` ucu kullanıcıyı, kurum bağlamını, etkin izin kümesini (rol ∩ paket), menüyü ve sayaçları döner; sayaçlar olayla yenilenir. Host kurum seçicisi açılınca yüklenir, aranabilir, 20 satır döner | `iş kuyruğu` tablosu iş olaylarıyla beslenir. K-01 ve O-01 tek ekran sorgusuyla okur; parça başına süre bütçesi ve kısmi yanıt vardır |
| Kullanıcıya faydası | Sayfa geçişinde kabuk yeniden çizilmez; menü ve sayaçlar yerinde kalır | "Şimdi ne yapmalıyım?" sorusunun yanıtı tek istekte gelir |
| Teknik faydası | Gezinme başına sabit maliyet kalkar (ölçülecek); izin denetimi küme üyeliğine iner | Açılış maliyeti veri hacminden bağımsızlaşır; süreli pano önbelleğine gerek kalmaz |
| Maliyet ve karmaşıklık | Yüksek (yeni kabuk). Host rozeti düzeltmesi tek başına düşük | Yüksek: olay kaynakları, tablo, mutabakat işi |
| Risk | Geri alınan iznin geç yansıması (güvenlik). Önlem: sürüm damgası, yazma yolunda taze doğrulama, güvenlik testi | Kuyruk ile gerçek kayıtların ayrışması. Hamle 3 boyunca yeniden kurulmamış dilimler olay üretmez. Önlem: zamanlanmış yeniden hesaplama, gecelik mutabakat, satırda hesaplanma zamanı |
| Bağımlılıklar | KARAR K-23; §7'nin kurum ayarları ve kullanıcı izinleri satırları; PRF-01 | Outbox ve işçi (PRF-09); eylem modeli (README §4.1); KARAR K-21 |
| Kabul ölçütü | Gezinme başına 1 istek; izin geri alındıktan sonra etkisizleşme süresi hedefin içinde | K-01 sorgu sayısı bütçe içinde; mutabakat sapması 0; öne çıkan iş en çok 3 |
| Ölçülecek metrik | Gezinme başına istek ve sorgu; kabuk JS KB; izin değişikliğinin yayılma süresi | Açılışta istek ve sorgu; LCP; olaydan kuyruğa gecikme |
| Doğrulama yöntemi | Ağ kaydı; izin geri alma senaryosunun otomatik testi | Mutabakat raporu; aynı kurumda eski ekranlarla iş listesi karşılaştırması |
| Hamle | 3 (ilk dilim). Host rozeti Hamle 0'da aday | 3 (ilk dilim) |

#### P1 — PRF-09 ve PRF-10

| Alan | PRF-09 · İşçi süreci ve kuyruk | PRF-10 · Hibe kataloğu: tek kopya ve herkese açık sayfa |
|---|---|---|
| Mevcut sorun | 24 işçi web sürecinde çalışır; kuyruk saniyede bir yoklanır (KANIT). 14 saatlik iş aynı anda başlar; dokuz 24 saatlik iş hiç çalışmıyor olabilir; son çalışma kaydı yok (ŞÜPHE) | `/Hibeler` her anonim GET'te 2 + 2 × N sorguya kadar çalıştırır; süzme ve sıralama bellekte; önbellek yok (yapı KANIT, §1.2 satır 15). Tek koruma IP başına dakikada 1000 istektir. N DOĞRULANMADI |
| Önerilen çözüm | Ayrı işçi süreci: kalıcı zamanlama tablosu, son çalışma kaydı, tek lider kilidi. İşler duvar saatine bağlanır ve dakikalara yayılır; kaçan çalıştırma açılışta telafi edilir. Kuyruk olayla uyanır | Belge ve adım sayıları toplu sorguyla gelir. Açık katalog süreç içinde kurumdan bağımsız tek kopya olur. Anonim sayfaya kısa süreli çıktı önbelleği ve daha dar bir hız sınırı konur |
| Kullanıcıya faydası | Saat başlarında yavaşlama olmaz (TAHMİN); hatırlatma ve temizlik işleri gerçekten çalışır | Herkese açık katalog yoğun anda da açılır |
| Teknik faydası | Web süreci yalnız isteğe hizmet eder; işlerin başarısızlığı görünür olur | Anonim trafiğin veritabanı yükü N'den ve istek sayısından bağımsızlaşır |
| Maliyet ve karmaşıklık | Orta; barındırmada ikinci süreç gerekir | Düşük (toplu yükleme) – orta (kopya ve geçersiz kılma) |
| Risk | İşçi, web belleğindeki önbelleği silemez ve hub'a doğrudan yazamaz. Önlem: sürüm damgası ve outbox (§7, §9). Bugünkü barındırmada ikinci sürecin açılabildiği DOĞRULANMADI | Kapanan çağrının açık görünmesi. Önlem: son tarih okuma anında denetlenir; yayınlama ve kapatma damgayı artırır |
| Bağımlılıklar | KARAR K-03; outbox; PRF-01 | §7'nin hibe katalogları satırı. Herkese açık adresler aynen kalır (README §5) |
| Kabul ölçütü | Her işin son başarı zamanı görünür; hiçbir iş iki kez çalışmaz; anlık bildirim gecikmesi bugünkünden kötü değil | `/Hibeler` isteği en çok 3 sorgu, N'den bağımsız; kapatılan çağrı hedef süre içinde listeden düşer |
| Ölçülecek metrik | Saat başında web p95 ve CPU; boşta sorgu / dk; iş süresi; kuyruk gecikmesi | Sorgu / istek; p95; isabet oranı; anonim uçta sorgu / dk |
| Doğrulama yöntemi | 24 saatlik gözlem; iki işçi örneğiyle çift çalıştırma testi | N = 10 ve N = 500 ile sorgu bütçesi testi; kapatma senaryosu |
| Hamle | 2. Hamle 0'da yalnız ölçüm: işler en son ne zaman çalıştı? Dokuz iş çalışmıyorsa konu P0 olur | 0 (toplu yükleme adayı; onaya bağlı) · 3 (katalog dilimi) |

#### P2 — PRF-11 ve PRF-12

| Alan | PRF-11 · Bütçe gerçekleşmesi | PRF-12 · Döviz kuru |
|---|---|---|
| Mevcut sorun | Genel bakış bütün gider ve gelir satırlarını yükler, toplamı bellekte alır, aynı veriyi ikinci kez okur (ŞÜPHE; ≈ 12–15 sorgu TAHMİN). Bütçe riski taraması her gider yazımında da çalışır (ŞÜPHE) | Çözümleyici her kayıt için o güne kadarki bütün kurları yükler; ekran yardımcısı 1000 satır ister; aynı TCMB kuru her kuruma ayrı yazılır; önbellek yok (KANIT, §1.3) |
| Önerilen çözüm | Toplamlar SQL'de alınır. Hedefte `bütçe gerçekleşmesi` okuma modeli (proje × kalem × para birimi); gerçekleşme tek yerde hesaplanır | TCMB kurları tek ortak tablo; kuruma özel kur ayrı. `(gün, para birimi çifti)` için tek satırlık sorgu; toplu hesapta kurlar bir kez yüklenir; süreç içi gün anahtarlı kopya |
| Kullanıcıya faydası | Finans sekmesi büyük projede de açılır; aynı sayı her ekranda aynıdır | Dövizli projede finans ekranı ve yeniden hesaplama beklemez (TAHMİN) |
| Teknik faydası | Okunan satır proje büyüklüğünden bağımsızlaşır; çift hesap kalkar | Kur sorgusu kayıt sayısından, eşitleme kurum sayısından bağımsızlaşır |
| Maliyet ve karmaşıklık | Orta–yüksek | Orta: şema değişir, satırlar birleştirilir |
| Risk | **Para toplamı.** Yuvarlama ve kur farkı sapması. Önlem: eski ve yeni toplam karşılaştırılır; fark 0 olmadan çevrilmez | **Para.** Kurumun elle girdiği kur ortak kurla karışırsa tutar değişir. Önlem: kuruma özel kurun önceliği açık kuraldır; taşımada satır satır eşleme |
| Bağımlılıklar | KARAR K-20; PRF-12; finans dilimi | KARAR K-11 ve K-08; finans dilimi |
| Kabul ölçütü | Bütün projelerde eski ve yeni toplam kuruşu kuruşuna eşit; sorgu sayısı bütçe içinde | Yeniden hesaplamada kur sorgusu ≤ 1; her kaydın defter tutarı öncesi ve sonrası aynı |
| Ölçülecek metrik | İstek başına sorgu ve okunan satır; p95 | İşlem başına kur sorgusu; eşitleme süresi ve sorgu sayısı |
| Doğrulama yöntemi | Proje × kalem mutabakat raporu; G3.x "doğrula" adımı | Eski ve yeni çözümleyici aynı kayıt kümesinde karşılaştırılır |
| Hamle | 3 (finans dilimi) | 3 (finans dilimi) |

#### P2 — PRF-13 ve PRF-14

| Alan | PRF-13 · Görev ekranları: yalın izdüşüm, bölünmüş ayrıntı | PRF-14 · Veri erişim varsayılanları ve günlük |
|---|---|---|
| Mevcut sorun | Pano, Gantt, takvim ve galeri 1000 tam `TaskDto` ister; her sürüklemeden sonra tam yeniden yükleme olur. Görev ayrıntısı dört `Include` kullanır ve açılışta ≈ 7 istek atar; düzenleme penceresi 500 kullanıcı, 1000 etiket ve 1000 görev yükler (hepsi ŞÜPHE) | Yeniden deneme, komut zaman aşımı, bölünmüş sorgu ve izleme varsayılanı için ayar yok; günlük dosyası döndürülmüyor (KANIT). Makro ayarı önbelleği kurum kopyalarını silmiyor olabilir (ŞÜPHE) |
| Önerilen çözüm | Ekrana özel yalın izdüşüm (iyi örnek: `GetPointsAsync`). Pano sütun başına sayfalı. Görevin üst bölümü tek istek; yorum, ek ve bağımlılık sekme açılınca. Aranabilir seçiciler; sürüklemede iyimser güncelleme | Okuma yolunda izlemesiz varsayılan; açık komut zaman aşımı; bilinçli yeniden deneme; günlük döndürme; kurumdan bağımsız önbellek türleri için kural ve test |
| Kullanıcıya faydası | Büyük projede pano açılır; sürükleme anında yansır | Geçici veritabanı hatası doğrudan hata ekranı olmaz; eski ayarı görme sorunu kalkar |
| Teknik faydası | Yanıt boyutu ve ayrıştırma süresi düşer (ölçülecek) | İstek başına ayrılan bellek azalır (ölçülecek); günlüğün durması riski kalkar |
| Maliyet ve karmaşıklık | Orta–yüksek: sütun içi sıralama ve sürükle-bırak yeniden tasarlanır | Düşük |
| Risk | Sütun içi sıranın bozulması; iki kullanıcının üst üste yazması (bugün sürüm damgası gönderilmiyor, ŞÜPHE D02 §4.4). Önlem: sürüm damgası | Yeniden deneme, elle açılan işlemlerle çakışır (8 yerde açık işlem, KANIT† D07 §10). İzlemesiz varsayılan okuyup yazan yolları bozar. Önlem: yazma yolları açıkça izlemeli |
| Bağımlılıklar | PRF-05; KARAR K-17 | Yeni depodaki veri erişim katmanı; KARAR K-02 |
| Kabul ölçütü | Panonun ilk yanıtı bütçe içinde; sürüklemeden sonra tam yeniden yükleme yok | Ayarlar kodda açık yazılı; geçici hata testi geçer; günlük sınırlı boyutta döner |
| Ölçülecek metrik | Yanıt KB; ayrıştırma süresi; INP; sorgu / istek | Geçici hata oranı; istek başına ayrılan bellek; günlük boyutu |
| Doğrulama yöntemi | 1000 görevli projede tarayıcı ölçümü | Hata enjeksiyonu testi; önbellek türleri mimari testi |
| Hamle | 3 (proje ve görev dilimi) | 2. Hamle 1'de varsayılanlar bugünküyle aynı tutulur ki T1 karşılaştırması bozulmasın. Günlük döndürme Hamle 0'da aday |

#### P2 ve P3 — PRF-15 ve PRF-16

| Alan | PRF-15 · İstek içindeki dış çağrılar ve dosya indirme (P2) | PRF-16 · İkinci web örneğine hazırlık (P3) |
|---|---|---|
| Mevcut sorun | Her görev yazımında dış takvime eşzamanlı HTTP gider; üç yapay zekâ yolu yanıtı istek içinde bekler (ŞÜPHE). `GET /file/get/{ad}` dosyayı önce belleğe kopyalar (KANIT); dosya sınırı 25 MB (KANIT† D04) | Önbellek, hız sınırı, hub grupları ve varlık bilgisi süreç belleğindedir; süreçler arası kilit yok (ŞÜPHE). Bugün ikinci örnek açılırsa bunlar bölünür |
| Önerilen çözüm | Dış çağrılar outbox üzerinden işçiye geçer; çağrı türü başına zaman aşımı ve devre kesici. Dosyalar nesne deposundan imzalı adresle ya da ters vekille iner; uygulama süreci bayt taşımaz | Şimdi yalnız kapı açık tutulur: önbellek sürüm damgalıdır, oturum durumu süreçte tutulmaz, gerçek zaman tek soyutlamanın arkasındadır. Altyapı eklenmez |
| Kullanıcıya faydası | Kaydetme dış servisin hızına bağlı kalmaz; büyük dosya inerken sistem yavaşlamaz | Şimdilik yok |
| Teknik faydası | İstek süresi ve bellek öngörülebilir olur | Ölçek kararı geldiğinde yeniden yazım gerekmez |
| Maliyet ve karmaşıklık | Orta | Düşük: üç kural ve bir mimari test |
| Risk | Eşitleme gecikmesi kullanıcıya görünmelidir. İmzalı adres sızarsa süresi dolana dek erişim verir. Önlem: kısa ömür, erişim kaydı | Erken soyutlama. Önlem: kural üçle sınırlı; yeni bileşen yok |
| Bağımlılıklar | PRF-09; dosya deposu (Hamle 2); tek dosya modeli (README §4.6) | §11'deki açma ölçütleri |
| Kabul ölçütü | Kaydetme yolunda dış HTTP yok; indirme sırasında süreç belleği dosya boyutu kadar artmaz | Mimari test: süreç içi durum yalnız önbellek katmanında bulunur |
| Ölçülecek metrik | Kaydetme p95; indirme başına bellek; dış çağrı hata oranı | Tek örneğin CPU ve bellek doygunluğu |
| Doğrulama yöntemi | Dış servis kapalıyken kaydetme testi; eşzamanlı 25 MB indirme testi | İki örnekli prova (yalnız ölçüt aşılınca) |
| Hamle | 2. `FileController`'ın akışa çevrilmesi Hamle 0'da aday | 3'ten sonra |

---

## 11. Yapmayacaklarımız

README §7.4: yalnız tasarım uğruna teknoloji eklenmez. Aşağıdakiler bugün gerekli görünmüyor; sağ sütundaki ölçüm gelirse yeniden açılır.

| Şimdi eklenmeyen | Neden şimdi değil | Hangi ölçüm gündeme getirir |
|---|---|---|
| Dağıtık önbellek (Redis) | Tek web örneği var; süreç içi bellek ve veritabanı yeter. Ortak önbellek kiracı sızıntısı yüzeyini büyütür | İkinci web örneği gerektiğinde; ya da yeniden başlatma sonrası soğuk p95 bütçeyi aşarsa |
| İleti aracısı | Outbox veritabanında durur; olay hacmi ölçülmedi | Kuyruk gecikmesi p95 bütçeyi aşarsa; ya da outbox tablosu veritabanı beklemelerinde öne çıkarsa |
| Mikroservis | Tek ekip, tek veritabanı; dağıtık işlem maliyeti getirir | Bağımsız ölçeklenmesi gereken tek bir alan ölçümle gösterilirse |
| Okuma kopyası | Okuma yükü ölçülmedi; okuma modelleri aynı işi görür | Birincil sunucuda CPU doygunluğu ve okuma ağırlıklı bekleme kanıtlanırsa |
| Arama motoru | Arama tür başına 5 sonuç döner; veritabanının metin araması henüz denenmedi | Arama p95 bütçeyi aşarsa; ya da yazım hatasına dayanıklı arama ürün kararı olursa |
| CDN | Kullanıcılar tek ülkede; adında özet olan dosya ve uzun önbellek yeter. Tek istisna G-01 içindir: süreç içi çıktı önbelleği | Statik dosya aktarımı bant genişliğinde belirgin pay alırsa; ya da yurt dışı kullanım başlarsa |
| GraphQL ya da ayrı bir ara katman | Ekran sorgusu aynı ihtiyacı tek tipli istemciyle karşılar | Ekran sorgularının sayısı yönetilemez hale gelirse |
| Uygulama kabuğu için sunucuda çizim | Oturumlu uygulama; herkese açık sayfalar zaten sunucuda çiziliyor | LCP bütçesi istemci çizimiyle tutturulamazsa |
| Veritabanını kurum başına bölme | Satır sayıları bilinmiyor | En büyük tablolar ölçülür ve indeksle çözülemeyen tarama kanıtlanırsa |
| Ölçümsüz indeks ekleme ya da silme | §6.2'nin tamamı ŞÜPHE | Canlı kopyada sorgu planı ve kullanım istatistiği |
| Eski depoda büyük yeniden yazım | Hedef yeni depo; aynı iş iki kez yapılır | — |

---

## 12. Bilinmeyenler

Ölçülmeden karar verilemeyenler:

| # | Bilinmeyen | Neyi belirler | Nasıl öğrenilir |
|---|---|---|---|
| 1 | Canlı satır sayıları ve tablo boyutları | Bütün bütçeler; indeks kararları | EK-C |
| 2 | Kurum, kullanıcı ve eşzamanlı oturum sayısı; en büyük kurumun hacmi | Ölçek varsayımı; sentetik tohumun çarpanı | EK-C; oturum kayıtları |
| 3 | Açık çağrı sayısı (N) | PRF-10; §7 hibe katalogları | EK-C |
| 4 | Canlı veritabanının sürümü, sürüm türü, yalıtım ayarı, harmanlaması | Kilitlenme; çevrimiçi indeks bakımı; KARAR K-02 | EK-C |
| 5 | Bağlantı dizesindeki havuz ayarları | §6.1 satır 7 | Sunucu yapılandırması (değer belgeye yazılmaz) |
| 6 | Canlıdaki barındırma kipi, havuzun yeniden başlama düzeni, ısınma ayarı | 24 saatlik işler; soğuk açılış | Sunucu ayarı |
| 7 | Üretilen statik önbellek başlıkları; tarayıcı ile sunucu arasındaki HTTP sürümü | §4 satır 5 | Tarayıcı ağ kaydı |
| 8 | Çeviri dosyalarının ve yapılandırma betiğinin istemciye inen boyutu | §4 satır 7 | Tarayıcı ağ kaydı |
| 9 | Gerçek sayfa ve uç süreleri (hiçbiri ölçülmedi) | Bu belgedeki her öncelik | §2 |
| 10 | Üretilen SQL ve planlar; büyük `IN` listelerinin çevirisi | §6 | Motor istatistiği |
| 11 | "Toplu yüklemede kilitlenme"nin kök nedeni | §6.1 satır 6 | Kilitlenme kayıtları |
| 12 | İşlerin son çalışma zamanı; 24 saatlik işlerin gerçekten çalışıp çalışmadığı | PRF-09'un önceliği | Tablolardaki izler; günlük |
| 13 | Service worker şüphesinin gerçekliği | PRF-02 | Tarayıcı testi |
| 14 | Bugünkü barındırmada ikinci sürecin açılıp açılamayacağı | PRF-09; KARAR K-03 | Barındırma sağlayıcısı |
| 15 | Hangi ekran ve sekmenin ne sıklıkla açıldığı | §8 ön yükleme; KARAR K-21 | Kullanım sayacı |
| 16 | Tek web örneğinin taşıyabildiği eşzamanlı kullanıcı | §11'deki açma ölçütleri | Yük testi (yalnız kopya ortamında) |
| 17 | İndeks bakım betiğinin canlıda çalıştırılıp çalıştırılmadığı | Parçalanma | Bakım kaydı; EK-C |

Kaynaklar arasında görülen farklar:

| Konu | Kaynaklar ne diyor | Bu belgedeki tutum |
|---|---|---|
| Menüdeki izin denetimi sayısı | D09 ≈ 35 · D08 ≈ 30 · kod yorumu ≈ 40 | "≈ 30–40", TAHMİN |
| İstatistik bandının soğuk sorgu sayısı | D09 ≈ 37 · D08 ≈ 35 | "≈ 35–37", TAHMİN |
| Kabuk durumu sorguları | D09: kurumda ≈ 4, host'ta ≈ 7 · D08: ≈ 2 ve ≈ 5 sayım, artı proje sorguları | Aynı şey farklı sayılmış; D09'un sayısı alındı |
| Genel paket | D09: 40'tan fazla betik, 8 stil · D08: 34 dosya | Sayım: 36 betik ve 7 stil çağrısı (KANIT) |
| Barındırma kipi | Kod `OutOfProcess` · dağıtım belgesi `InProcess` (D10 §6) | Paket varsayılanı ile sunucudaki elle ayar farklıdır; canlıdaki değer DOĞRULANMADI |
| Pano canlı yenileme | D09: köprü, sunucunun göndermediği olayları dinliyor · D08: köprü kapalı | İkisi de doğru: köprü kapalı, olaylar da gönderilmiyor (KANIT) |
| Denetim temizliğinde alt kayıtlar | D09, D10: basamaklı silme DOĞRULANMADI · D07: model anlık görüntüsünde kanıtlı | D07 esas alınır; canlı şema EK-C ile doğrulanır |
| Service worker'da `/api/` | Dosya başındaki yorum "önce ağ" · kod "yalnız ağ" | Kod esas alındı (KANIT) |
| Kilitlenme | Başka bir denetimden aktarılan söz · kodda kök neden yok (D07 §10) | DOĞRULANMADI; kanıt gibi kullanılmadı |

Hedef mimariyle birlikte çözülmesi gereken açık noktalar:

| Açık nokta | Neden önemli | Bu belgedeki öneri |
|---|---|---|
| İşçi süreci web belleğindeki önbelleği ve açık bağlantıları göremez | Geçersiz kılma ve canlı bildirim yolu tanımsız kalır | Sürüm damgası; outbox'ı web süreci de okur (§7, §9) |
| Okuma modelleri olayla beslenir; Hamle 3 boyunca yeniden kurulmamış dilimler eski yoldan yazar | Olay kaçar, model sapar | Geçiş boyunca zamanlanmış yeniden hesaplama ve mutabakat (§6.1 satır 12) |
| `ETag` ile kullanıcıya özel `eylemler` aynı yanıtta | Ortak doğrulayıcı yanlış 304 üretir | Doğrulayıcıya izin sürümü girer; yanıt `private` (§5 satır 8) |
| Hamle 2'de motor değişirse T0 ve T1'deki planlar geçerliliğini yitirir | İndeks kararı iki kez verilir | §6.2 kararları motor kesinleştikten sonra; testler gerçek motorda |
| İmleçli sayfalama, sayfa numarası ve toplam bekleyen bugünkü tabloları ve kayıtlı görünümleri etkiler | Davranış değişir | KARAR K-14 ile birlikte ele alınır (PRF-05) |
| "CDN yok" kuralı ile anonim G-01 trafiği | Tek korumasız yüzey | Süreç içi çıktı önbelleği ve ayrı hız sınırı (PRF-10) |
