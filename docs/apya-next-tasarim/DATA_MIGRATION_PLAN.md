# Veri taşıma planı

> Sözlük ve etiketler: [README.md](README.md). Tablo bazında hüküm: [EK-B_TABLO_ENVANTERI.md](EK-B_TABLO_ENVANTERI.md). Ölçüm sorguları: [EK-C_OLCUM_SORGULARI.md](EK-C_OLCUM_SORGULARI.md).
> Bu plan koddan ve belgelerden çıkarıldı. **Canlı veriye bakılmadı, hiçbir sorgu çalıştırılmadı.** "Kaç satır bozuk" sorusunun yanıtı bu belgede yoktur; onu §3'teki ölçüm verecek.

## 0. Özet

1. Veri **dört ayrı olayda** geçer. Hiçbir olayda birden fazla şey değişmez.
2. İlk olayda (çalışma zamanının değişmesi) veri **yerinden oynamaz**. Yeni kod aynı veritabanına bağlanır. En güvenli taşıma, yapılmayan taşımadır.
3. Her olay canlıya çıkmadan önce canlı verinin kopyasında **en az iki kez** baştan sona prova edilir ve mutabakat **sıfır açıklanmamış farkla** biter.
4. Hiçbir satır otomatik "düzeltilmez". Belirsiz satırlar (yetim, yinelenen, para birimi belirsiz) listelenir ve insan kararından geçer.
5. Hiçbir şey silinmez. Yeni modele alınmayan veri arşivde kalır.

**Kesimi beklemeden yapılması gereken üç iş**

| # | İş | Neden bekleyemez |
|---|---|---|
| 1 | Geri yüklenebilir yedeğin kanıtlanması | Dağıtım belgelerinde yedek adımı ve geri yükleme provası yok (rapor 10). Bugün bir bozulmadan dönülebildiği **DOĞRULANMADI** |
| 2 | Denetim günlüğü saklama süresinin uzatılması | Her gün 90 günden eski denetim kaydı ve ona bağlı alan geçmişi kalıcı siliniyor (§5.2). Görev geçmişi ekranı bu veriden okuyor |
| 3 | Canlı kopyada veri sağlık ölçümü | Planın geri kalanı bu sayılara dayanıyor |

---

## 1. Taşıma anayasası

| # | Kural | Açıklama |
|---|---|---|
| 1 | **Kimlikler değişmez** | Bütün GUID'ler, görev, fatura, protokol ve geri bildirim numaraları, form adresleri, paylaşım belirteci özetleri ve numaralandırma sayısal değerleri aynen kalır |
| 2 | **Her olayda tek değişken** | Çalışma zamanı, altyapı ve veri modeli aynı anda değişmez |
| 3 | **Kaynak tek sürümde sabitlenir** | Taşıma aracı tek bir kaynak şema sürümünü tanır; canlı önce o sürüme yükseltilir |
| 4 | **Okunan = yazılan + bilerek bırakılan** | Her tablo için üç sayı tutulur; bırakılan her satırın nedeni yazılıdır |
| 5 | **Para kuruşu kuruşuna** | Para toplamlarında tolerans yoktur |
| 6 | **Otomatik düzeltme yok** | Belirsiz satır insan kararına gider; karar bir tabloda saklanır ve araç onu her koşuda uygular |
| 7 | **Hiçbir şey silinmez** | Çöp kutusundaki kayıtlar ve host satırları dahil her şey taşınır ya da arşive girer (**KARAR K-12**) |
| 8 | **Ham okuma** | Taşıma aracı veriyi uygulama katmanından değil doğrudan veritabanından okur; yoksa silinmişler ve başka kurumların satırları sessizce eksik gelir |
| 9 | **Prova edilmemiş adım canlıda koşmaz** | En az iki tam prova, süre ölçümlü |
| 10 | **Prova kopyası dış dünyaya kapalıdır** | Kopyadan gerçek müşteriye e-posta, bildirim, webhook ya da takvim etkinliği gidemez (§12.2) |
| 11 | **Sessiz açılış** | Yeni sistem önce gönderim kapalı açılır; işçiler tek tek devreye alınır |
| 12 | **Dönüşü olmayan nokta saatle yazılır** | Geri dönüş eşiği kesimden önce belirlenir, kesim günü tartışılmaz |

---

## 2. Kayıtlı veri nerede duruyor

Taşınacak olan yalnız veritabanı değildir. Sekiz ayrı yer var; unutulan her biri ayrı bir kayıp üretir.

| # | Yer | İçerik | Unutulursa |
|---|---|---|---|
| 1 | **Veritabanı** (canlı: SQL Server) | 227 tablo: 192 uygulama (178 `App*`, 14 `Ai*`) + 35 çerçeve (`Abp*`, `OpenIddict*`); ayrıca geçmiş tablosu ve modelde bulunmayan `AppFeedbackNumberSeq` dizisi (rapor 07 §2, §8.1) | — |
| 2 | **Sunucu diski: dosyalar** | `App_Data/uploads` (tek düz klasör, GUID adlı dosyalar; 16 ayrı sütundan başvuruluyor) ve `App_Data/feedback-uploads` (rapor 04, 07 §5.7) | Belgeler, sözleşmeler, ekler açılmaz |
| 3 | **Sunucu diski: anahtarlar** | `App_Data/DataProtection-Keys` (konuk görüşme bağlantılarını ve çerezleri imzalar), `openiddict.pfx` | Gönderilmiş randevu bağlantıları ölür |
| 4 | **Sunucu yapılandırması** | `appsettings.secrets.json`: bağlantı dizeleri, `StringEncryption:DefaultPassPhrase`, `Settings:Abp.Mailing.*`, `WebPush:*`, `Calendars:*`, `OpenAI:*`; `web.config`; zamanlanmış görevler | Şifreli alanlar okunamaz; web push abonelikleri geçersiz kalır; e-posta gitmez |
| 5 | **Tarayıcılar** | Çevrimdışı masraf kuyruğu (yalnız tarayıcıda durur), tema ve düzen tercihleri, service worker önbelleği, 90 günlük oturum çerezi, web push aboneliği | Gönderilmemiş masraflar kaybolur; eski kabuk önbellekten gelir |
| 6 | **Dış sistemler** | Google ve Outlook takvimlerine yazılmış etkinlikler; müşterilerin takvim uygulamalarındaki iCal abonelikleri; müşterilerin webhook alıcıları; gönderilmiş e-postalardaki bağlantılar; arama motorlarındaki katalog sayfaları; OAuth dönüş adresleri; alan adının e-posta kayıtları | Çift etkinlik, ölü bağlantı, reddedilen e-posta |
| 7 | **İnsanların elindeki kimlikler** | Yazışmalarda geçen görev, fatura ve protokol numaraları; yer imleri | Eski yazışma çözülemez |
| 8 | **Hukuki kanıt** | İmzalanmış protokolün HTML'i ve özeti, onay kayıtları, abonelik faturaları | Kanıt değeri düşer |

---

## 3. Bugün bilmediklerimiz

### 3.1 Liste

| Bilinmeyen | Neden önemli | Nasıl öğrenilir |
|---|---|---|
| Geri yüklenebilir yedek var mı | Her şeyin önkoşulu | Yedek alınır, başka makinede geri yüklenir |
| Canlı sürüm ve şema sürümü | Kaynak hangi migration'da | EK-C S1 |
| Satır sayıları, veritabanı boyutu | Süre ve araç seçimi | EK-C S0 |
| SQL Server sürümü, collation, anlık görüntü yalıtımı | Motor kararı, Türkçe harf davranışı, kilitlenme | EK-C S2 |
| **Sunucunun saat dilimi** | Kayıtlı saatlerin anlamı buna bağlı (§10.2) | Sunucuda yerinde okunur |
| Yetim, yinelenen, kiracısı uyuşmayan satırlar | İnsan kararı gerektirir | EK-C S3–S5, S7 |
| TRY dışı gider ve gelirler, çift tahsilatlar | Para mutabakatı | EK-C S6 |
| Şifreleme parolası dolu mu ve elimizde mi | Şifreli alanların kaderi (**KARAR K-05**) | Yapılandırmada anahtarın **varlığına** bakılır |
| Şifreli satır sayısı, ayrı kurum veritabanı, bekleyen kuyruk | Kesim kapsamı | EK-C S11 |
| Dosya sayısı, toplam boyut, satırı olup dosyası olmayanlar | Dosya taşıması | Dosya envanteri (§10.4) |
| Alan geçmişi ne kadar geriye gidiyor | Ne kadarının zaten kaybolduğu | EK-C S12 |
| E-posta ve web push canlıda çalışıyor mu | Kesim sonrası sessizlik mi, arıza mı | Canlıda gözlem |
| Kaç kullanıcı menü düzenini özelleştirdi | **KARAR K-14** | Kullanıcı ayarı sayımı |
| Kiracılar arası yinelenen kullanıcı adı ve e-posta | Yanlış kişinin girişi (§10.3) | EK-C S7 |

### 3.2 Nasıl ölçülür

Canlı sunucuya doğrudan veritabanı bağlantısı ve uzak masaüstü yok; işler barındırma panelinin dosya yöneticisi ve zamanlanmış görevleriyle yapılıyor (proje kayıtları; **DOĞRULANMADI**, eski bilgi). Bu yüzden:

1. Barındırma panelinden **veritabanı dökümü** alınır ve yerelde ayrı adlı bir veritabanına geri yüklenir. Bütün sorgular bu kopyada koşar; canlıya yük ve risk bindirilmez.
2. `App_Data` klasörü indirilir ya da sunucuda dosya adı, boyut ve SHA-256 dökümü üretilir.
3. Yerinde okunması gereken yalnız iki bilgi kalır: sunucunun saat dilimi ve yapılandırma anahtarlarının **varlığı** (değerleri değil).

Bu üç adım barındırma paneline erişimi olan kişinin, yani ürün sahibinin elindedir.

**Kişisel veri:** kopya gerçek kişisel veri içerir. Şifreli diskte tutulur, üçüncü taraf hizmetlere yüklenmez, iş bitince silinir, silindiği kaydedilir.

---

## 4. Dört veri olayı

| Olay | Ne değişir | Ne **değişmez** | Veri hareketi | Geri dönüş | Dönüşü olmayan nokta |
|---|---|---|---|---|---|
| **G0** Kaynağı sabitle | Canlı şema son sürüme çıkar | Çalışma zamanı, sunucu | Yerinde migration | Yedekten | Geri alınamayan migration'ın koşması (§5.3) |
| **G1** Çalışma zamanı | ABP'li kod → yeni kod | Şema, veri, sunucu, veritabanı motoru, adresler, ekranlar | **Yok**; yalnız şifreli alanlar yeni biçime çevrilir | Eski paket yeniden kurulur, şifreli alanlar yedekten döner | Yeni depoda ilk şema değişikliğinin canlıya çıkması |
| **G2** Altyapı | Sunucu, veritabanı motoru, dosya deposu | Şema anlamı, uygulama sürümü, ekranlar | Veritabanı ve dosyalar fiziksel kopyalanır | Alan adı eski sunucuya çevrilir | Yeni sunucuda ilk gerçek yazma |
| **G3.x** Model dönüşümleri | Dilim başına bir küme tablo | Diğer her şey | Yerinde: genişlet → doldur → doğrula → çevir → daralt | "Daralt" adımına kadar eski sütunlar durur | Dilimin "daralt" adımı |

G1 ile G2'nin sırası değiştirilebilir ama **birleştirilmemelidir**. Önce G1 önerilir: eski sistemi yeni sunucuya taşımak, emekliye ayrılacak bir çalışma zamanına yatırım olur.

---

## 5. G0 — Kaynağı sabitle

### 5.1 Yedek kanıtı (P0)

| Adım | Kabul ölçütü |
|---|---|
| Veritabanının tam yedeği alınır | Dosya özeti kaydedilir |
| `App_Data` (dosyalar ve anahtarlar) ve yapılandırma dosyaları kopyalanır | Dosya sayısı ve toplam boyut kaynakla eşit |
| Yedek **başka bir makinede** geri yüklenir | Uygulama geri yüklenen kopyayla açılır, bir kullanıcı giriş yapar, bir belge indirilir |
| İki ayrı yerde saklanır | Biri sunucunun dışında |
| Düzenli yedek kurulur ve geri yükleme üç ayda bir denenir | Takvimde kayıtlı |

Geri yüklemesi denenmemiş yedek, yedek sayılmaz.

### 5.2 Alan geçmişinin silinmesini durdur (P0)

**KANIT:** `D/Telemetry/TelemetryRetentionWorker.cs:54-101` her gün saklama süresinden eski `AbpAuditLogs` satırlarını kalıcı siler. Varsayılan süre 90 gündür; izin verilen aralık 7–3650 gündür (`DS/Telemetry/TelemetryConsts.cs:9-10`). `AbpEntityChanges` ve `AbpEntityPropertyChanges` bu satırlara veritabanı düzeyinde basamaklı bağlıdır (SQL Server model anlık görüntüsü `:17024-17045`); denetim kaydı silinince alan geçmişi de silinir. Görev geçmişi ekranı bu tablolardan okur (rapor 07 §2.4).

**Yapılacak:** işletim ekranındaki "Saklama süresi (gün)" alanı 3650 yapılır (`P/Admin/Feedback/Settings.cshtml:106-109`). Kod ya da dağıtım gerekmez. Kalıcı süre **KARAR K-13**'tür; o karar gelene kadar hiçbir geçmiş silinmemelidir.

Diğer silen işler ve öneri:

| İş | Ne siler | Öneri |
|---|---|---|
| `NotificationCleanupWorker` | 365 günden eski bildirimler | Çalışsın |
| `AiTraceRetention` | Yapay zekâ izlerinin metni (gizlilik kararı) | Çalışsın |
| `FeedbackAttachmentRetention` | 180 günden eski geri bildirim ekleri (dosya) | Çalışsın; dosya envanterinde hesaba katılır |
| `MacroUsageCleanup` | Kullanım sayaçları | Çalışsın |

### 5.3 Geri alınamayan onarımdan önce döküm

`Fix_TaskNumberUnique` migration'ı yinelenen ve sıfır altı görev numaralarını yeniden verir; geri alınamaz (rapor 07 §8.2). Canlıda henüz koşmadıysa (**DOĞRULANMADI**; EK-C S1 söyler), koşmadan önce bütün görevlerin kimlik, kurum ve numara üçlüsü dökülür ve arşive konur. Yazışmalarda geçen eski kodlar yalnız bu dökümle çözülür.

### 5.4 Canlıyı son şemaya getir, kaynağı dondur

1. **Dondurma noktası** seçilir: eski depoda bir commit (bugün itibarıyla dal ucu `3897b144`; SQL Server için 128 migration).
2. Canlı, o noktadan üretilen paketle güncellenir. Başarı günlükteki "Successfully completed all database migrations." satırıyla doğrulanır.
3. Veri onaran tohumlar bir kez koşar ve **ne onardıkları sayılır** (rapor 07 §9.4: yetim başvuru adımı, eksik kurum bağı, il etiketi, dilim–gelir bağı, kaynak bağı, silinmiş üst görevin alt görevleri, silinmiş projenin görevleri). Bunlar kaynak veride düzenli bozulma olduğunun kanıtıdır; sayıları G3'teki bütünlük diliminin kapsamını belirler.
4. Eski depo bu noktadan sonra **donar**: yalnız P0 düzeltme girer ve her düzeltme yeni depoya da işlenir (**KARAR K-04**).
5. Yeni depo dondurma noktasına eşitlenir. Bugün eşitleme `37d91e99`'da; program geçmişinin beş varlığı ve sonrası eksik.

### 5.5 G0 kabul ölçütleri

- Yedek başka makinede geri yüklendi ve uygulama açıldı.
- Saklama süresi uzatıldı; EK-C S12 en eski alan geçmişi tarihini verdi.
- Canlıdaki migration sayısı dondurma noktasındaki sayıya eşit.
- EK-C'nin tamamı kopyada koştu; sonuç tablosu dolduruldu; sıfır olmayan her sonuç için karar yazıldı.
- Dosya envanteri çıkarıldı (§10.4).

---

## 6. G1 — Çalışma zamanının değişmesi (aynı veritabanı)

### 6.1 Neden mümkün

Yeni deponun çerçevesi ABP'nin tablo adlarını aynen kullanıyor: `AbpUsers`, `AbpRoles`, `AbpTenants`, `AbpPermissionGrants`, `AbpSettings`, `AbpFeatureValues`, `AbpBackgroundJobs`, `AbpAuditLogs`, `AbpEntityChanges`, `OpenIddict*` (yeni depo: `src/Apya.Framework.EntityFrameworkCore/Identity/IdentityEntityFrameworkCore.cs`, `…/Modules/ModuleModelBuilderExtensions.cs`). Uygulama tabloları eski önekleriyle duruyor. Yeni deponun kararı da "şema farkı yok"tur (ADR-0001).

### 6.2 Önkoşullar

| # | Önkoşul | Bugünkü durum | Nasıl doğrulanır |
|---|---|---|---|
| a | Yeni depoda SQL Server sağlayıcısı | **Yok.** Yalnız SQLite testleri var; gerçek sağlayıcı, migration, DbMigrator ve Web giriş noktası Faz 5'e bırakılmış (KANIT: yeni depoda `UseSqlServer` ya da `UseNpgsql` çağrısı bulunmuyor) | Yeni depo işi |
| b | **Şema eşliği: canlı ↔ yeni model** | **Ölçülmedi.** Yeni depodaki şema testi modeli PostgreSQL anlık görüntüsüyle karşılaştırıyor; sütun tipleri ve indeks süzgeçleri karşılaştırılmıyor (yeni depo: `SemaUyumu_Tests.cs`, `beklenen-sema.json`). **Şema adı da karşılaştırılmıyor** (2026-12-25 ölçümü: beklenen şema dosyasında yalnız tablo adı var): 14 `Ai*` tablosu `ai` şemasındadır ve yeni kod bugün aynı şemayı kullanıyor, ama bu ad değişirse test yakalamaz, uygulama aynı veritabanında bu tabloları bulamaz | Şema farkı aracı (§18): sütun tipi, uzunluk, hassasiyet, boş geçilebilirlik, indeks, süzgeç, kapsanan sütunlar, yabancı anahtar ve silme davranışı, dizi, collation. Fark **boş** ya da tek tek açıklanmış olmalı |
| c | Migration geçmişi | Yeni deponun geçmişi yok | Öneri: modelden üretilen tek başlangıç migration'ı; canlıda "uygulanmış" olarak işaretlenir, eski geçmiş tablosu kanıt olarak saklanır. Önkoşulu (b)'nin boş çıkmasıdır |
| d | Parola doğrulama | Aynı kitaplık kullanılıyor (yeni depo: `IdentityUserManager.cs:31`) | Kopyada her rolden bir hesapla giriş |
| e | Parolada boşluk kırpma kuralı | Kural kopyalanan sınıfta (`D/Identity/ApyaIdentityUserManager.cs:81-137`) | Başında boşluk olan parolayla giriş testi |
| f | **Şifreli alanların çevrilmesi** | Yeni şifreleme eski değerleri **okuyamaz**: AES-256-GCM, `v1.` önekli; sınıfın yorumu bunu açıkça yazıyor (yeni depo: `src/Apya.Framework/Security/Encryption/StringEncryptionService.cs`) | §6.3 |
| g | Ayarlarda şifreli tutulan değerler (e-posta parolası gibi) | **DOĞRULANMADI** | `AbpSettings` taranır; bulunursa ortam yapılandırmasına alınır |
| h | Arka plan iş kuyruğu | Satırlar eski çalışma zamanının tür adlarına bağlı (rapor 10) | Ya kuyruk boşaltılır ya da provada her iş türünden bir bekleyen satırın yeni kodla işlendiği kanıtlanır |
| i | Dönemsel işçiler | 24 işçi; biri açılışta hemen çalışıyor (abonelik bitişi) | Sessiz açılış (§13) |
| j | Tohumlar | 38 tohum; bazıları "tablo boşsa" çalışıyor | Aynı veritabanında tablo dolu olduğu için tetiklenmez; provada günlükten doğrulanır. `Platform.Backfills.*` bayrakları yerinde kalır |
| k | Oturumlar | Çerez 90 gün kayan süreli | Herkes yeniden giriş yapar; duyurulur (**KARAR K-15**) |
| l | Veri koruma anahtarları | Diskte | Aynen kalır; randevu bağlantısı kopyada açılır |
| m | Service worker | Eski sürüm sayfa HTML'ini önbelleğe alıyor (rapor 08; ŞÜPHE) | Yeni `/sw.js` eski önbelleği temizler; kopyada eski sürümden yeniye geçiş denenir |
| n | Web push | Abonelik sunucu anahtarına bağlı | Anahtarlar aynen taşınır |
| o | Kimlik sunucusu (OpenIddict) | Yeni depoya alınmadı; tabloları duruyor | Canlıda bu uçları kullanan dış istemci var mı ölçülür (belirteç tablolarında yakın tarihli satır) |
| p | Alan geçmişinin yazımı | Görev geçmişi ekranı varlık türünü tam sınıf adıyla arıyor (`Apya.Platform.Tasks.TaskItem`) | Yeni kodun aynı tablolara aynı adla yazdığı provada doğrulanır (**DOĞRULANMADI**) |
| q | Sıralı kimlik üretimi | Eski kod SQL Server için sona-sıralı GUID üretiyor (`EF/…/PlatformEntityFrameworkCoreModule.cs:66-81`) | Yeni çerçevenin aynı düzeni kullandığı doğrulanır; yoksa indeks parçalanır (**DOĞRULANMADI**) |
| r | Uygulama saat dilimi | Yeni `Clock.Now` bilinçli olarak sunucunun yerel saatini döndürüyor | G1'de sunucu aynı olduğu için sorun yok; G2'den önce açık yapılandırmaya bağlanmalı (§10.2) |

### 6.3 Şifreli alanların çevrilmesi

| Sütun | Çözülemezse sonuç |
|---|---|
| `AiProviderConfigs.ApiKey` | Sağlayıcı anahtarı yeniden girilir |
| `AppExternalCalendarAccounts` erişim ve yenileme belirteçleri | Kullanıcı takvimini yeniden bağlar |
| `AppCalendarFeedTokens.TokenProtected` | Adres ekranda gösterilemez; özet taşındığı için mevcut abonelik çalışmaya devam eder |
| Ayarlardaki şifreli değerler | Ortam yapılandırmasına alınır |

**Yöntem:** kesim penceresinde, eski sistem durduktan sonra tek seferlik araç çalışır: değeri eski parolayla çözer, yeni biçimde şifreler, eski şifreli değeri ayrı bir yedek tablosunda saklar (geri dönüş için). `v1.` ile başlayan değeri atlar; yeniden çalıştırılabilir. Çözülemeyen her satırı **listeler**; bugünkü kod çözme hatasını yutuyor (`CalendarTokenProtector.cs:41-48`, rapor 07) ve yanlış parola sessizce "bağlantısız takvim" üretir.

**Güvenlik notu:** depodaki yapılandırma dosyasında parola alanı boş (rapor 06, 10). Canlıda da boşsa ABP'nin herkesçe bilinen varsayılanı geçerlidir; bu durumda şifreli alanlar veritabanını gören herkesçe çözülebilir. Canlı değer **DOĞRULANMADI**. Çeviri yeni ve gizli bir parolaya yapılır; parola değeri hiçbir belgeye yazılmaz.

Karar: **KARAR K-05**. Öneri çevirmektir; şifreli satır sayısı çok azsa (EK-C S11) "yeniden girilsin" daha basittir.

### 6.4 G1 mutabakatı

Veri yerinden oynamadığı için mutabakat bir **öncesi–sonrası eşitliğidir**:

- Eski sistem durdurulduktan hemen sonra ve yeni sistem sessiz açıldıktan hemen sonra EK-C sayım ve toplam sorguları koşar. Şifreli sütunlar dışında bütün sonuçlar **aynı** olmalıdır.
- Şifreli sütunlarda satır sayısı aynı, çözülebilen oran yüzde yüz ya da listelenmiş.
- **Altın ekranlar:** seçilen kurumlar için eski ve yeni sistemin aynı kopyada ürettiği sayılar karşılaştırılır: proje listesi, bir projenin bütçe özeti, görev sayıları, hibe dosyası aşamaları, okunmamış bildirim sayısı, bir kullanıcının etkin izin kümesi.

### 6.5 G1 kabul ölçütleri

- Şema farkı boş ya da açıklanmış.
- İki tam prova; ikincisi yazılı adımlarla ve süre ölçümüyle.
- Her rolden giriş, bir belge indirme, bir görev güncelleme, bir gider kaydı, bir bildirim, bir paylaşım bağlantısı, bir randevu bağlantısı ve iCal adresi kopyada çalıştı.
- Sessiz açılışta işçilerin "ne yapardım" sayıları beklenenle uyumlu.
- Geri dönüş provada bir kez **gerçekten** denendi.

---

## 7. G2 — Barındırma ve veritabanı motoru

### 7.1 Karar (KARAR K-02, KARAR K-03)

| | A · SQL Server'da kal | B · PostgreSQL'e geç |
|---|---|---|
| Veri riski | En düşük: yedek ve geri yükleme birebir kopyadır | Orta: tek seferlik tür dönüşümü |
| Maliyet ve sınır | Ücretsiz sürümün veritabanı boyutu ve bellek sınırı var; ücretli sürüm ya da yönetilen hizmet gerekir (tutar **DOĞRULANMADI**) | Lisans yok |
| Geliştirme ve test | Testlerin gerçek motorla koşması ağır bir kapsayıcı ister | Hafif kapsayıcı; sürekli tümleştirmede kolay |
| Türkçe harf (İ/ı) | Kod bugün SQL Server'ın büyük-küçük harf duyarsızlığına yaslanıyor (rapor 07 §5.5); sorun çıkmaz | Yaklaşık 9 arama duyarlı hale gelir; arama sütunu ya da uygun collation gerekir |
| Tekil indeks ve boş değer | Bugünkü davranış | Fark var: boş değerler ayrı sayılır; `NULLS NOT DISTINCT` gerekir (rapor 07 §3.4) |
| Yeni deponun bugünkü eğilimi | — | Şema testi PostgreSQL anlık görüntüsüne göre yazılmış |

**Öneri:** 1000+ kurum hedefi ve tek sağlayıcılı sade bir kod tabanı için **B**; ama yalnız G2'de, tek başına ve §7.2 kurallarıyla. Kesinleşmeden önce iki ölçüm gerekir: veritabanı boyutu (EK-C S0) ve hedef sunucu maliyeti. Ürün sahibi en düşük veri riskini seçerse **A** de savunulabilir bir karardır; o durumda yeni depoda PostgreSQL desteği hiç yazılmaz.

Hangisi seçilirse seçilsin yeni depoda **tek sağlayıcı** kalmalıdır. Bugünkü çift sağlayıcı iki ayrı migration kümesi ve iki ayrı davranış demektir; testler ikisini de sınamıyor (rapor 07 §1).

**Verinin bulunduğu ülke.** Kişisel veri içeren bir sistemin yurt dışındaki sunucuya taşınması ayrı hukuki yükümlülük doğurur. Öneri Türkiye'deki bir sunucudur; kesin karar hukuk görüşüyle verilir (**KARAR K-03, KARAR K-27**).

### 7.2 PostgreSQL seçilirse dönüşüm kuralları

**En önemli bulgu (KANIT):** bugünkü iki sağlayıcı tarihleri **farklı anlamda** saklıyor. SQL Server modeli tarihleri dilimsiz `datetime2` olarak tutuyor; PostgreSQL modeli aynı sütunları `timestamp with time zone` olarak tanımlıyor (PostgreSQL model anlık görüntüsünde 570 geçiş, dilimsiz tür hiç yok) ve eski zaman davranışı anahtarı açık (`EF/…/PlatformEntityFrameworkCoreModule.cs:53`). Bu düzende PostgreSQL'e yazılan yerel saat, çalışan sürecin saat dilimine göre bir **ana** çevrilir. Yani bugünkü PostgreSQL şemasına "olduğu gibi" kopyalama, her tarih sütununda bir dilim yorumu yapmak zorundadır; yanlış yorum 3 saatlik sessiz kaymadır.

**Kural:** yeni deponun PostgreSQL başlangıç şemasında tarih sütunları **dilimsiz** (`timestamp without time zone`) tanımlanır. Böylece değerler SQL Server'daki anlamıyla, hiç çevrilmeden kopyalanır. Saatlerin doğru türe ayrıştırılması ayrı bir dilimdir (G3.8).

| SQL Server | PostgreSQL | Not |
|---|---|---|
| `uniqueidentifier` | `uuid` | Değer aynen |
| `bit` | `boolean` | |
| `datetime2` | `timestamp without time zone` | **Çevirme yok** |
| `datetimeoffset` | `timestamp with time zone` | 2 sütun |
| `decimal(p,s)` | `numeric(p,s)` | Bugünkü PostgreSQL modelinde hassasiyeti yazılmamış 5 sütun var (rapor 07 §5.1); önce açık hassasiyet verilir |
| `nvarchar(n)`, `nvarchar(max)` | `varchar(n)`, `text` | Boş metin ile boş değer ayrımı korunur |
| `tinyint`, `int`, `bigint` | `smallint`, `integer`, `bigint` | Numaralandırma değerleri aynen |
| Süzgeçli tekil indeks | Karşılığı + gerektiğinde `NULLS NOT DISTINCT` | Kurallar EK-B'de |
| Dizi (`AppFeedbackNumberSeq`) | Dizi | Geçerli değer taşınır; dizi modelde yok, elle ele alınır |
| JSON metni | `text` | `jsonb`'ye geçiş ayrı karar |

### 7.3 Kopyalama

1. Hedefte boş şema, yeni deponun başlangıç migration'ıyla kurulur.
2. Tablolar ebeveynden çocuğa sırayla, **kümelenmiş anahtar sırasında** okunur ve toplu yazılır. Canlıda eski kimliklerin kötü sıralı üretildiği biliniyor (rapor 07 §4); sıra ve sonunda indekslerin yeniden kurulması bunun içindir.
3. Yabancı anahtarlar yükleme sonunda **doğrulanarak** açılır; yetim varsa o anda görünür.
4. "Katalogu boşalt ve yeniden yükle" **yapılmaz**: host'un çağrı kaydından kurumların başvurularına basamaklı silme vardır (`EF/…/PlatformDbContext.cs:920, 1159`; rapor 07 §3.1).

### 7.4 Dosyalar

- Dosyalar değişmez ve fiziksel olarak hiç silinmiyor (rapor 04). Bu yüzden günler önceden kopyalanır; kesim penceresinde yalnız fark taşınır.
- Her dosyanın SHA-256 özeti kaynakta ve hedefte hesaplanır; eşit olmalıdır.
- G2'de **yalnız yer** değişir; dosya adları aynen kalır. Yeni anahtar düzeni ve tek dosya modeli G3.2'dir.

### 7.5 Çevredeki ayarlar

Alan adı kaydının süresi günler önce kısaltılır · giden e-postanın gönderen adresi ve imza kayıtları yeni sunucu için güncellenir · takvim sağlayıcılarındaki dönüş adresi alan adı aynı kaldığı için değişmez · sertifika hazırlanır · **uygulama saat dilimi açıkça yapılandırılır** (§10.2).

### 7.6 G2 mutabakatı

Tablo başına: satır sayısı · her sayısal sütunun toplamı · her tarih sütununun en küçük ve en büyük değeri · boş değer sayısı · sıralı birincil anahtarların özeti. Para tablolarında satır satır karşılaştırma yüzde yüz; diğerlerinde örneklem. Dosyalarda özet eşitliği yüzde yüz.

---

## 8. G3 — Model dönüşümleri

### 8.1 Yöntem

Her dilim beş adımdır ve her adım ayrı yayınlanır:

| Adım | Ne olur | Geri dönüş |
|---|---|---|
| **Genişlet** | Yeni tablo ve sütunlar eklenir; eski yapı durur | Yeni yapı kaldırılır |
| **Doldur** | Eski veriden yeni yapı doldurulur; yeniden çalıştırılabilir; belirsiz satırlar karar tablosuna düşer | Yeni yapı boşaltılır |
| **Doğrula** | Mutabakat sorgusu koşar; kod **iki yapıya birden** yazar; okumalar gölge karşılaştırma yapar | Çift yazma kapatılır |
| **Çevir** | Okumalar yeni yapıya geçer; eski yapı yazılmaya devam eder | Okuma geri çevrilir |
| **Daralt** | Eski yapı `arsiv` şemasına alınır | **Yok.** En az bir sürüm sonra yapılır |

### 8.2 Dilimler ve sıraları

| Sıra | Dilim | Amaç | Ana kurallar | İnsan kararı |
|---|---|---|---|---|
| G3.1 | **Bütünlük** | Yabancı anahtarsız bağları ve kurum kimliği taşımayan çocuk tabloları kapatmak | Rapor 07 §3.2'deki bağlara yabancı anahtar; çocuk tablolara kurum kimliği; kurum + kimlik bileşik anahtar; host→kurum basamaklı silmeler kısıtlamaya çevrilir | Yetim ve kiracısı uyuşmayan satırlar |
| G3.2 | **Dosya** | Tek dosya nesnesi ve bağ modeli | 16 sütundan tek tabloya; özet hesaplanır; eksik dosya işaretlenir; eski ad → yeni anahtar eşlemesi tutulur | Dosyası kayıp satırlar |
| G3.3 | **Para** | Tutar + para birimi çifti; tek hareket defteri | §10.1 | TRY dışı eski satırlar; para birimi belirsiz hibe tutarları |
| G3.4 | **Hibe dosyası ve dilim** | Tek dosya kaydı, saklanan aşama, tek tahsilat defteri | Başvurusu olan dosyanın kimliği başvuru kimliği; yalnız ilgisi olanın kimliği ilgi kimliği; aşama bugünkü hesapla doldurulur | Aynı tahsilatın bağsız üçlüleri |
| G3.5 | **Değişiklik geçmişi** | Çerçeve tablolarından kendi tablosuna | Sabit varlık kodu + kimlik + alan + eski ve yeni değer; sınıf adı sözlüğü | — |
| G3.6 | **Kurum ve kimlik** | Tek kurum kaydı, üyelik, açık yaşam döngüsü | §10.3 | Çelişen kurum kimlikleri; yinelenen adlar; silinmiş kurumlar |
| G3.7 | **Bildirim ve gönderim hafızası** | Giden kutusu, teslim durumu, "bir kez" hafızası | §10.6; tür + kayıt kimliği korunur | — |
| G3.8 | **Zaman** | Olay anı, takvim günü ve son tarihin ayrı türlere ayrılması | §10.2 | Son tarihlerin kuralı |
| G3.9 | **Kalıntı arşivi** | Kaldırılan modüllerin tabloları | §10.13 | Saklama süresi |
| G3.10 | **Ad temizliği** (P3) | `Abp*` ve `App*` adlarının modül şemalarına taşınması | Yalnız üstveri değişir; modül yeniden yazılırken yapılır | — |

G3.1 önce gelir, çünkü sonraki her dilim sağlam bağlara dayanır. G3.2 ve G3.3 birbirinden bağımsızdır. G3.4, G3.3'e bağlıdır.

### 8.3 Şema değişikliği güvenlik kuralları

1. Her migration önce canlı kopyasında koşar; süresi ve kilit etkisi ölçülür.
2. Veri silen ya da daraltan migration, arşiv adımı olmadan yazılmaz.
3. Veri değiştiren her migration için aynı değişikliğin mutabakat sorgusu depoya test olarak girer.
4. Geçmişte veri değiştiren 15 migration'ın bıraktığı izler (rapor 07 §8.2) EK-B'de listelidir; aynı hata tekrarlanmaz: "bütün kayıtlar TRY" varsayımıyla toplu güncelleme gibi.

---

## 9. Tablo kümeleri için hüküm

192 uygulama tablosu için rapor 07'nin hükmü: **154 taşı · 19 dönüştür · 15 arşivle · 4 bırak.** Satır satır liste EK-B'dedir.

| Küme | Hüküm | Mutabakat |
|---|---|---|
| Kurum, kullanıcı, rol | Dönüştür; kimlik aynen | Kurum başına kullanıcı sayısı; her rolden giriş; yinelenen ad sıfır |
| İzin atamaları | Taşı; izin adları **değiştirilmez** | Kullanıcı × etkin izin kümesi farkı sıfır |
| Proje, iş adımı, üye, risk, gösterge | Taşı | Proje başına çocuk sayıları |
| Görev ve ekleri | Taşı; silinenlerle birlikte | Kurum başına adet, en büyük numara, durum dağılımı |
| Bütçe kalemi, revizyon | Taşı | Proje başına planlanan ve onaylanan toplam |
| Gider, gelir | Dönüştür | Proje × para birimi × ay toplamı kuruşu kuruşuna |
| Fatura, kalem, ödeme | Dönüştür | Toplam, ödenen, kalan, durum |
| Hibe dilimi ve proje dilimi | Dönüştür; tek kaynağa iner | Başvuru başına toplam; çift tahsilat listesi insan onaylı |
| Hibe kataloğu | Taşı; son tarih dönüştürülür | Çağrı başına son **gün** eşit |
| Başvuru ve süreci | Taşı → G3.4'te dönüştür | Aşama × kurum matrisi |
| Belge ve sürümler | Taşı + dosyalar | Satır = dosya; özet eşit |
| Form, blok, yanıt, webhook | Taşı; kimlik ve adres aynen | Örnek form eski ve yenide aynı yanıtı gösterir; genel adres açılır |
| Bildirim | Dönüştür (saat) | Kullanıcı başına okunmamış sayısı eşit |
| Takvim | Dönüştür (şifre); eşleme tablosu taşınır | Dış takvimde çift etkinlik oluşmaz |
| Yapay zekâ yapılandırması ve yönergeler | Taşı; anahtar dönüştürülür | Deneme çağrısı |
| Onay, protokol, abonelik | Taşı; **tek bayt değişmez** | Özet yeniden hesaplanır ve eşit çıkar |
| Kaldırılan modüller (kasa, kasa hareketi, cari hareket, kur değerleme) | Arşivle | Satır sayısı ve toplamlar arşivde |
| Cari (müşteri) | Dönüştür | §10.13 |
| Erişim ve çalışma günlükleri | Arşivle | Sayı |
| Alan kilidi, eşitleme günlüğü, webhook gönderim günlüğü, sahipsiz yükleme | Bırak (arşivde durur) | — |
| Tanım tabloları, kimlik sunucusu istemcileri | Yeniden üret | Uygulama açılışı |
| Türetilmiş veri (sayaç, özet, öneri puanı, iş kuyruğu) | **Taşıma, yeniden üret** | Eski ekranla karşılaştırma |

Çerçeve tablolarında iki rapor (05 ve 07) bazı satırlarda farklı hüküm veriyor; EK-B ikisini de gösterir. Bu planın tercihi: G1 ve G2'de bütün tablolar yerinde kalır; raporların ayrıştığı tabloların hükmü ilgili G3 diliminde verilir (**KARAR K-31**; çelişki listesi EK-B §14).

---

## 10. Özel riskli veri

### 10.1 Para

| Sorun | Kanıt | Kural |
|---|---|---|
| Geçmişte bütün gider ve gelirlere "defter tutarı = tutar, kur = 1" yazıldı | Migration `AddFxLedgerFields`; `docs/denetim/fin-02-bookamount-karar.md` | TRY satırlarında doğru. TRY dışı satırlar listelenir; yeniden damgalama **KARAR K-08** |
| Kur bulunamayınca defter tutarı sıfır yazılıyor | `FxLedgerStamper.cs:44-47` | "Damgalanamadı" ayrı bir durumdur; sıfır tutar sayılmaz |
| Hibe tarafındaki tutarlar birimsiz (onaylanan tutar, dilim, başvuru bütçesi, çağrı bütçesi) | Rapor 01 | Programın para birimi önerilir; kurum onaylayana kadar "varsayım" işareti taşır (**KARAR K-10**) |
| Aynı tahsilat üç kayıtta | Rapor 03; bağlar yabancı anahtarsız | Bağı olanlar otomatik birleşir; bağsızlar listelenir (**KARAR K-09**) |
| Faturada TL karşılığı yok; ödemede para birimi yok | Rapor 03 | Ödeme faturanın para birimini alır; TL karşılığı kur varsa hesaplanır, yoksa boş kalır |
| İptal edilen ödemenin referansına `#` ve kimlik ekleniyor | Rapor 07 §3.3 | Aynen taşınır; ekranda gizlenir |
| Fatura ve ödeme numaralarında silinen satır numarayı tutuyor | Rapor 07 §3.3 | Silinenler de taşınır |
| Karışık para birimli toplamlar | En az 8 sınıf (rapor 03) | Veri sorunu değil, hesap sorunu; mutabakat **para birimi başına** yapılır |

### 10.2 Zaman

**Durum (KANIT):** yaklaşık 530 tarih sütunu dilimsiz saklanıyor; saat `Clock.Now` ile sunucunun yerel saatinden geliyor (rapor 07 §5.2). Aynı veritabanında, işaretsiz biçimde UTC tutan sütunlar da var: bildirimin son oluşma ve okunma anı, formun yayın anı, takvim belirtecinin bitişi, yapay zekâ kota dönemi başlangıcı. Tohumdan gelen çağrı son tarihleri UTC etiketiyle 23:59 yazılmış ama kodda yerel saat gibi karşılaştırılıyor.

| Sınıf | Örnek | G1 ve G2'de | G3.8'de |
|---|---|---|---|
| Olay anı, yerel | Oluşturma, onay, gönderim | Aynen | Türkiye saatinden UTC ana |
| Olay anı, zaten UTC | Yukarıdaki sütunlar | Aynen | UTC olarak etiketlenir; **kaydırılmaz** |
| Takvim günü | Gider tarihi, fatura tarihi, vade, başlangıç, bitiş | Aynen | `date`; **asla dilim dönüşümü yapılmaz** |
| Son tarih | Çağrının son günü | Aynen | Gün + kural (gün sonu ve hangi saat dilimi) |

**Kurallar**

1. G1 ve G2'de hiçbir saat çevrilmez.
2. **G2'den önce** uygulama saat dilimi açık yapılandırmaya bağlanır. Bugün yeni `Clock.Now` işletim sisteminin saatini okuyor; yeni sunucunun saat dilimi farklıysa (birçok sunucu UTC'dir) yeni satırlar eskilerle 3 saat ayrışır ve bunu hiçbir sayım yakalamaz.
3. G3.8'den önce canlı sunucunun saat dilimi ölçülür. Türkiye 2016'dan beri sabit UTC+3 kullandığı ve veri 2026'da başladığı için dönüşüm sabit bir kaydırmadır; ama yalnız sunucu gerçekten Türkiye saatindeyse (**KARAR K-25**).
4. Toplu "UTC'dir, 3 saat ekle" dönüşümü son başvuru tarihlerini ertesi güne kaydırır (rapor 07 §5.2). Sütun sınıfı olmadan dönüşüm yapılmaz.

### 10.3 Kimlik ve yetki

| Sorun | Kanıt | Kural |
|---|---|---|
| Kiracılar arası yinelenen kullanıcı adı ve e-posta olabilir | Temizleyici yalnız hiçbir yerden çağrılmayan `D/Data/PlatformDbMigrationService.cs` içinde; DbMigrator başka servis kullanıyor (`Apya.Platform.DbMigrator/DbMigratorHostedService.cs:39`). Giriş kurum seçimsiz | EK-C S7. Yinelenen varsa kullanıcıyla konuşularak çözülür; araç kendiliğinden yeniden adlandırmaz |
| Kullanıcı adı ve e-posta tekilliği yalnız kodda | Rapor 05 | Temizlikten sonra tekil indeks (G3.6) |
| İzin kayıtlarında rol **adı** anahtar | Rapor 05 | Rolün iç adı değişmez; görünen ad ayrı tutulur |
| Paket özellikleri kuruma kopyalanıyor ve sapabiliyor | Rapor 05 | G1'de aynen; G3.6'da etkin izin çalışma anında hesaplanır; sapmalar önce listelenir |
| Abonelik satırı yoksa kurum **sınırsız**; paket izin listesi boşsa **tavan yok** | Rapor 05 | Bu iki örtük anlam yeni modelde açık alan olur. Dönüşüm öncesi ve sonrası her kullanıcının etkin izin kümesi karşılaştırılır |
| Kurum silme yumuşak ve hiçbir şeyi temizlemiyor; silinen kurumun e-postası yeni talebi engelliyor | Rapor 05 | **KARAR K-06** |
| Bir kez koşan izin tohumlarının bayrakları ayarlarda | Rapor 07 §9.3 | Bayraklar taşınır; öneri: bu tohumlar yeni depoya hiç alınmaz, yoksa kurumun bilerek kaldırdığı izinler geri gelir |

### 10.4 Dosyalar

- Dosya sütunu taşıyan tablolar ve sütunlar EK-B'dedir (16 sütun, ayrıca 2 adres sütunu).
- Özet yalnız iki tabloda var; çoğu dosyada bozuk kopya fark edilemez. İlk iş kaynakta **SHA-256 dökümü** almaktır.
- Envanter iki yönlüdür: **satırı olup dosyası olmayan** ve **dosyası olup satırı olmayan.** Kodda, yükleme klasörünün 2026-08-31'de bir kez kalıcı kaybolduğunu söyleyen bir not var (rapor 04); dosyasız satır beklenmelidir.
- Kopyalanan görev eklerinin aynı dosya adını paylaştığı biliniyor (rapor 02); tek dosya modelinde bu doğal bir "bir dosya, çok bağ" olur.
- Sunucudaki eski `wwwroot/uploads` klasörü ayrı bir konudur (proje kayıtları): hiçbir satırın oraya işaret etmediği envanterle doğrulanır.

### 10.5 Hukuki kanıt

| Veri | Kural | Kanıt |
|---|---|---|
| Hizmet protokolü | İşlenmiş HTML **bayt bayt** kopyalanır; özet yeniden hesaplanıp karşılaştırılır | `ProtocolRenderer.cs:104-115` (rapor 05) |
| Onay kayıtları | Aynen; ilişkili kişi alanı çok biçimli metindir, çevrilmez | Rapor 05 |
| Abonelik faturaları | Aynen; KDV ve toplam bugün hesaplanıyor, saklanmıyor. Yeni modelde saklanan değer bugünkü hesapla doldurulur ve eşitliği doğrulanır | Rapor 05 |
| Kayıt talepleri | Aynen; IP ve tarayıcı bilgisi kişisel veridir, saklama süresi KARAR K-13 | Rapor 05 |

### 10.6 "Gönderildi" hafızası

Yeni sistem bu hafıza olmadan açılırsa ilk koşuda bütün müşterilere geçmiş hatırlatmalar yeniden gider.

| Hafıza | Nerede |
|---|---|
| Bildirim grup anahtarı (silinen satırlar dahil) | `AppNotifications.GroupKey` |
| Görevin son tarih uyarısı gönderildi | `AppTasks.IsDeadlineWarningSent` |
| Belgenin süre uyarısı gönderildi | Belge üzerindeki bayrak |
| Hibe bildirim günlüğü | `AppGrantNotificationLogs` |
| Son özet zamanları, bir kez koşan tohum bayrakları | `AbpSettings` |
| Zamanlanmış raporun son ve sonraki koşusu | `AppReportSchedules` |
| Abonelik uyarı ve ek süre alanları | `AppTenantSubscriptions` (işçi açılışta çalışır; yanlış taşınırsa kurumu düşürür) |
| Tarama koşuları ve taranmış bağlantılar | `AppGrantScrapeRuns`, `AppGrantSourceItems` |
| Sürüm notu yayın kayıtları | Tablo **boşsa** tohum bütün notları yayınlanmış sayar (rapor 07 §9.2) |

G1'de veritabanı aynı olduğu için hepsi yerindedir. Risk G2'de (eksik kopya) ve G3.7'de (dönüşüm) doğar; mutabakatta bu sütunların **dağılımı** karşılaştırılır.

### 10.7 Şifreli ve özetlenmiş alanlar

Şifreli olanlar: §6.3. Tek yönlü özetler (görev paylaşımı, dış paylaşım, takvim akışı ve davet belirteçleri, parola) **aynen** taşınır; yeni sistem aynı özet yöntemini kullanmak zorundadır, yoksa dışarıdaki bütün bağlantılar ölür. Webhook gizli anahtarı düz metin duruyor (KANIT: kodda şifreleme çağrısı yok; B belgesi) ve bildirim cihaz anahtarları da öyle görünüyor (rapor 10; ŞÜPHE): aynen taşınır, G3'te şifrelenir.

### 10.8 Kullanıcı tercihleri

Kullanıcı, kurum ve genel kapsamlı ayarlar tek tabloda (`AbpSettings`): iğneler, kayıtlı görünümler, menü düzeni, sekme düzeni, tur ve çerez bayrakları, sessiz saatler, gizlenen proje kategorileri, fiyatlandırma. G1'de yerinde kalır. Yeni bilgi mimarisine geçişte eşleme kuralları: [NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) §12. Ayarların içine gömülü proje kimlikleri, kimlikler korunduğu için geçerliliğini sürdürür.

### 10.9 Tarayıcıdaki veri

| Veri | Risk | Önlem |
|---|---|---|
| Çevrimdışı masraf kuyruğu | Sunucudan görülmez; hiçbir sunucu taşımasıyla gelmez | Kesimden önce kullanıcılara "bekleyen masraflarınızı gönderin" duyurusu. Ön yüz yeniden yazılırken (Hamle 3) yeni kod eski kuyruk biçimini okuyup gönderir |
| Service worker önbelleği | Eski kabuk ve sayfalar önbellekten gelebilir | Aynı adreste yeni service worker eski önbelleği siler |
| Tema, yoğunluk, çubuk modu | Alan adı değişmezse durur | Sunucuya alınması önerilir |
| Oturum çerezi | Geçersiz kalır | Duyuru |

### 10.10 Dış sistemler

| Sistem | Risk | Önlem |
|---|---|---|
| Google ve Outlook takvimi | Eşleme tablosu kaybolursa aynı etkinlik yeniden yazılır | Eşleme tablosu taşınır (bugün kurum kimliği sütunu yok; rapor 07 §4); provada dış takvime **yazılmaz** |
| iCal abonelikleri | Adres ya da özet değişirse müşterinin takvimi sessizce boşalır | Adres ve özet yöntemi aynen. Not: kurum kullanıcıları için akışın bugün 404 dönüyor olabileceği şüphesi var (rapor 10; DOĞRULANMADI) |
| Müşteri webhook'ları | Gizli anahtar değişirse imza doğrulaması düşer | Aynen |
| Kur kaynağı (TCMB) | Durum taşımaz | — |
| E-posta | Yeni sunucudan giden ileti reddedilebilir | Alan adı kayıtları G2'den önce güncellenir |

### 10.11 Adresler

Hiç değişmeyecek adresler: `/ical/u/{token}.ics` · `/Share/{token}` · `/Paylasim/{token}` · `/f/{slug}` · `/Account/Protokol` · `/Account/ResetPassword` · `/Hibeler` · `/Hibeler/{id}` · `/Hibeler/Randevu` · `/Calendars/Callback` · yasal metin sayfaları · `/sw.js` ve uygulama bildirimi.

Uygulama içi eski adresler (`/Tasks/Detail/{id}`, `/Grants/Wizard?id=`, `/Projects/ProjectDetails/{id}` …) G1 ve G2'de değişmez. Hamle 3'te her biri kalıcı yönlendirme tablosuna girer; tablo EK-A'dadır. Bildirimlerin bağlantısı saklanmıyor, tür ve kayıt kimliğinden her gösterimde üretiliyor (rapor 10); bu yüzden eski bildirimler yeni adreslere kendiliğinden uyar.

### 10.12 Silinmiş kurumlar ve çöp kutusu

- Çöp kutusundaki kayıtlar taşınır: numara tekilliği silinenlere de bağlıdır (görev numarası, fatura numarası, üyelik).
- Silinmiş kurumların verisi veritabanında duruyor; ekrandaki "kalıcı" sözü doğru değil (rapor 05). Öneri: taşı, kilitle, imha tarihini hukuk görüşüyle belirle (**KARAR K-06**).

### 10.13 Kaldırılan modüllerin kalıntısı

| Tablo | Durum | Kural |
|---|---|---|
| Cari (`AppCustomers`) | Ekranı kalktı ama adı hâlâ **okunuyor** ve fatura ile projede kimliği hâlâ kabul ediliyor (rapor 07 §11.1) | Önce fatura, gider, gelir ve projeye "karşı taraf adı ve vergi numarası" yazılır; eşitlik doğrulanır; sonra tablo arşive |
| Cari hareket, kasa, kasa hareketi, kur değerleme anlık görüntüsü ve satırları | Kullanılmıyor | `arsiv` şemasına alınır; satır sayısı ve toplamlar kaydedilir. Kasa tablosunda IBAN düz metindir |
| Gider, gelir ve ödemedeki kasa ve cari kimliği sütunları | Kalıntı | Arşiv tablosuna eşleme olarak yazılır, sonra daraltılır |

Saklama süresi mali müşavir görüşü ister (**KARAR K-07**).

### 10.14 Sayaçlar ve numaralar

| Numara | Bugün nasıl üretiliyor | Risk | Kural |
|---|---|---|---|
| Görev (GRV) | Oku, artır, yaz; silinenler dahil | Silinen taşınmazsa numara yeniden verilir | Silinenler taşınır; sayaç tablosu en büyük numarayla başlar |
| Protokol, abonelik faturası | O yılın kayıt **sayısından** | Yıl içinden tek satır eksilirse sonraki numara çakışır ve onay düşer (rapor 07 §3.3) | Sayaç tablosu; başlangıç değeri en büyük numaradan |
| Geri bildirim | Veritabanı dizisi; modelde yok | Modelden şema üreten araç diziyi kaçırır | Dizi elle taşınır; değer en büyük numarayla karşılaştırılır |
| Bütçe kalem kodu, dilim sırası, revizyon numarası | Oku, artır, yaz; tekillik zorlanmıyor | Yinelenen olabilir | Ölç; G3.1'de tekil indeks |

### 10.15 Sınıf adına bağlı veri

Alan geçmişi varlığı **tam sınıf adıyla** tutar; varlık bağları, bildirimler ve geri bildirimler tür adını metin olarak tutar (rapor 07 §3.2). G1'de sınıf adları değişmez. Hamle 3'te sınıf yeniden adlandırılırsa eşleme sözlüğü gerekir; kalıcı çözüm sabit varlık kodudur (G3.5).

### 10.16 JSON içindeki kimlikler

Form yanıtları blok kimliklerine JSON içinden başvurur; sözleşme planı, sözleşme önerisi, kurum profili anlık görüntüsü, pano düzeni ve aktarım şablonları da JSON metnidir (rapor 07 §5.4). Kural: bütün kimlikler aynen kaldığı için içerik dokunulmadan taşınır. Form şeması bugün sürümsüzdür; G3'te her forma "sürüm 1" anlık görüntüsü yazılır.

---

## 11. Mutabakat

**Geçme kuralı:** açıklanmamış fark sıfır. Açıklanan her fark karar tablosunda bir satırdır.

| Küme | Ölçüt |
|---|---|
| Hepsi | Tablo başına okunan = yazılan + bilerek bırakılan |
| Para | Kurum × proje × para birimi × ay: adet ve toplam, kuruşu kuruşuna |
| Bütçe | Proje başına planlanan, onaylanan, gerçekleşen |
| Hibe | Kurum × aşama dağılımı; başvuru başına dilim toplamı |
| Görev | Kurum başına adet, en büyük numara, durum dağılımı |
| Kimlik | Kurum başına kullanıcı; kullanıcı × etkin izin kümesi |
| Dosya | Satır sayısı = dosya sayısı; özet eşitliği |
| Bildirim | Kullanıcı başına okunmamış; gönderim bayraklarının dağılımı |
| Hukuki | Protokol özeti yeniden hesaplanır ve eşit çıkar |
| Ekran | Altın ekranlar eski ve yenide aynı sayıları gösterir |

Rapor kurum başına üretilir ve saklanır. Kesim kararını ürün sahibi bu rapora bakarak verir.

---

## 12. Prova

### 12.1 Düzen

| Prova | Amaç | Çıkış ölçütü |
|---|---|---|
| 1 · Keşif | Adımları bulmak, sürprizleri görmek | Adım listesi ve sorun listesi yazıldı |
| 2 · Süreli | Yazılı adımlarla, saat tutarak, baştan sona; geri dönüş dahil | Mutabakat sıfır fark; süre kesim penceresine sığıyor |
| 3 · Gerekirse | İkinci provada adım değiştiyse | Aynı |

İlk prova yerelde yapılabilir. İkincisi canlıya en yakın ortamda yapılmalıdır: aynı barındırmada ayrı bir alt alan adı ve ayrı bir veritabanı mümkünse orada (**DOĞRULANMADI**).

### 12.2 Prova kopyasını dış dünyaya kapatma (P0)

Geri yüklenen kopya gerçek e-posta adresleri, takvim belirteçleri, webhook adresleri ve bildirim abonelikleri içerir. Uygulama bu kopyayla açıldığı anda işçiler gerçek müşterilere ileti gönderebilir, gerçek takvimlere yazabilir, müşterilerin sistemlerini çağırabilir. Geri yüklemenin **ilk** adımı, yalnız kopyada çalışan bir kapatma betiğidir:

- E-posta, web push ve takvim yapılandırması bu ortamda **hiç verilmez**.
- Webhook abonelikleri devre dışı bırakılır; bildirim cihaz satırları silinir; takvim hesaplarının belirteçleri boşaltılır; bekleyen kuyruk işleri terk edilmiş işaretlenir.
- İstenirse e-posta adresleri ulaşılamaz bir alan adına çevrilir.
- Ortam ağdan kısıtlanır.

Kapatma betiği mutabakat sayılarını değiştirdiği için sayımlar betikten **önce** alınır.

### 12.3 Yerel makine

Prova veritabanı ortak geliştirme veritabanından **ayrı adla** kurulur. Bellek sınırı nedeniyle eski ve yeni uygulama aynı anda değil sırayla çalıştırılır.

---

## 13. Kesim günü (G1)

| Zaman | Adım |
|---|---|
| G−14 | Müşterilere duyuru: bakım saati, yeniden giriş gerekeceği, bekleyen masrafların gönderilmesi (**KARAR K-28**) |
| G−7 | İkinci prova tamam; mutabakat raporu imzalı |
| G−1 | Son yedek denemesi; bekleyen kuyruk sayısı; dönüşü olmayan noktanın saati yazılı |
| S+0:00 | Bakım sayfası açılır; eski uygulama durur |
| S+0:05 | Kuyruk kontrolü; kalan işler listelenir |
| S+0:10 | **Son yedek:** veritabanı, dosyalar, anahtarlar, yapılandırma. Özetler kaydedilir |
| S+0:25 | "Öncesi" sayımları (EK-C) |
| S+0:30 | Şifreli alanlar çevrilir; çözülemeyenler listelenir |
| S+0:40 | Yeni paket kurulur; başlangıç migration'ı işaretlenir |
| S+0:50 | Yeni sistem **sessiz** açılır: işçiler, e-posta, push, webhook kapalı; yalnız işletim hesabı girebilir |
| S+1:00 | "Sonrası" sayımları; altın ekranlar; duman testi (§6.5) |
| S+1:20 | **Karar:** devam ya da geri dönüş |
| S+1:30 | Bakım sayfası kalkar; kullanıcılar girer |
| S+2:00 → G+2 | İşçiler tek tek açılır; her biri için önce "ne yapardım" sayısı okunur |
| G+7 | Soğuma süresi biter; yeni depoda ilk şema değişikliğine izin verilir |

Süreler **TAHMİN**'dir; ikinci prova gerçek süreleri verir. Eski ve yeni uygulama aynı veritabanına **hiçbir anda birlikte** bağlanmaz.

---

## 14. Geri dönüş

| Olay | Nasıl | Koşul | Veri kaybı |
|---|---|---|---|
| G0 | Yedekten geri yükleme | — | Yedekten sonrası |
| G1, karar anında | Yeni uygulama durur; şifreli alanlar yedek tablosundan döner; eski paket kurulur | Şema değişmemiş olmalı | Yok |
| G1, soğuma süresinde | Aynı | Yeni kodun yazdığı verinin eski kodla okunabildiği provada denenmiş olmalı | Yok |
| G1, ilk şema değişikliğinden sonra | Yedekten | — | Aradaki her şey |
| G2 | Alan adı eski sunucuya çevrilir | Yeni sunucuda gerçek yazma başlamamış olmalı | Başladıysa aradaki her şey |
| G3.x | Dilimin adımı geri alınır | "Daralt" yapılmamış olmalı | Yok |

Eski sunucu ve eski paket, G2'den sonra en az 30 gün kurulabilir halde bekler.

---

## 15. Arşiv ve saklama

| Ne | Nerede | Biçim |
|---|---|---|
| Kesim anındaki tam kaynak (veritabanı yedeği, dosyalar, anahtarlar, yapılandırma) | İki ayrı yerde, şifreli | Özetleriyle |
| Yeni modele alınmayan tablolar | Veritabanında `arsiv` şeması, salt okunur | Olduğu gibi; satır sayısı ve toplamlar kayıtlı |
| Görev numarası dökümü, eski migration geçmişi | Arşiv | Metin |
| Mutabakat raporları ve karar tablosu | Depo dışında, kalıcı | — |

**Hukuk ve mali müşavir görüşü gerektirenler (KARAR K-13, KARAR K-27):** denetim günlüğü ve alan geçmişinin süresi · kasa, cari ve kur değerleme kayıtlarının süresi · silinmiş kurumların verisi · anonim form yanıtları ve anonim hibe talepleri (IP adresi içerir) · webhook gönderim günlüğü (yanıtın tam kopyasını tutar, sınırsız büyür) · yapay zekâ izleri · verinin yurt dışına aktarımı. Görüş gelene kadar kural: **silme yok.**

---

## 16. Sorumluluklar

| Kim | Ne |
|---|---|
| Ürün sahibi | Barındırma panelindeki her iş (yedek, döküm, paket kurma, ayar); kararlar; müşteri duyurusu; kesim günü "devam ya da dön" kararı |
| Yeni depo geliştirmesi | Sağlayıcı, başlangıç migration'ı, DbMigrator, şema farkı aracı, şifre çevirme aracı, sessiz açılış |
| Bu çalışmanın devamı | Ölçüm paketinin koşulması, mutabakat aracı, prova yürütme, raporlar |
| Hukuk danışmanı | Saklama süreleri, imha, yurt dışı aktarım, yapay zekâ izin metni |
| Mali müşavir | Finans kayıtlarının saklanması; TRY dışı eski kayıtların yeniden damgalanması |

---

## 17. Risk sicili

| # | Risk | Olasılık | Etki | Önlem | Nasıl fark edilir |
|---|---|---|---|---|---|
| R1 | Yedek yok ya da geri yüklenemiyor | DOĞRULANMADI | Kritik | §5.1 | Geri yükleme denemesi |
| R2 | Alan geçmişi her gün siliniyor | Yüksek | Yüksek | §5.2 | EK-C S12 |
| R3 | Canlı şema yeni modelden farklı | Orta | Kritik | Şema farkı aracı | Araç çıktısı |
| R4 | Şifreli alan okunamıyor, hata yutuluyor | Yüksek | Orta | §6.3 | Çözülemeyenler listesi |
| R5 | Prova kopyasından gerçek müşteriye ileti | Yüksek (önlem alınmazsa) | Yüksek | §12.2 | Kapatma betiğinin çıktısı |
| R6 | Sunucu saat dilimi değişir, saatler sessizce kayar | Orta | Yüksek | §10.2 kural 2 | Yeni ve eski satırın saat karşılaştırması |
| R7 | Para toplamları tutmaz | Orta | Kritik | §10.1, §11 | Mutabakat |
| R8 | Yinelenen kullanıcı adı; yanlış kişi girer | DOĞRULANMADI | Kritik | §10.3 | EK-C S7 |
| R9 | Katalog yeniden yüklenirken kurum verisi basamaklı silinir | Düşük | Kritik | §7.3 madde 4; G3.1 | Satır sayımı |
| R10 | Dosyası olmayan satırlar | Yüksek | Orta | §10.4 | Envanter |
| R11 | Protokol ya da fatura numarası çakışır | Orta | Yüksek | §10.14 | En büyük numara karşılaştırması |
| R12 | Geçmiş hatırlatmalar yeniden gider | Orta | Yüksek | §10.6; sessiz açılış | "Ne yapardım" sayıları |
| R13 | Sürüm notları topluca yayınlanır | Düşük | Orta | §10.6 | Tablo sayımı |
| R14 | Eski kabuk önbellekten gelir; bekleyen masraflar kaybolur | Orta | Orta | §10.9 | Kesim sonrası sürüm kontrolü |
| R15 | Eski ve yeni sistem aynı veritabanına birlikte yazar | Düşük | Kritik | §13 | Bağlantı kaydı |
| R16 | Eski depo taşıma sürerken değişmeye devam eder | Yüksek | Yüksek | §5.4 dondurma | Commit farkı |
| R17 | Dış takvimde çift etkinlik | Orta | Orta | §10.10 | Eşleme tablosu sayımı |
| R18 | Paket anlamı kaybolur; kurum yanlış kısıtlanır ya da serbest kalır | Orta | Yüksek | §10.3 | Etkin izin kümesi farkı |

Olasılık sütunu yargıdır; ölçüme dayanmaz.

---

## 18. Taşıma araç takımı

Yeni depoda, ürün kodundan ayrı bir klasörde durur. Hiçbiri canlı ürünün parçası değildir.

| Araç | İşi | Girdi → çıktı |
|---|---|---|
| **Ölçüm** | EK-C sorgularını koşar | Veritabanı → sonuç dosyası; iki koşu karşılaştırılabilir |
| **Dosya envanteri** | Klasörü gezer, özet hesaplar, veritabanındaki başvurularla iki yönlü karşılaştırır | Klasör + veritabanı → üç liste |
| **Şema farkı** | Canlı şemayı yeni modelin beklediği şemayla karşılaştırır | Veritabanı + model → fark listesi |
| **Şifre çevirme** | Eski biçimi çözer, yeni biçimde şifreler, yedekler | Veritabanı → çevrilen ve çözülemeyen listesi |
| **Kapatma betiği** | Prova kopyasını dış dünyaya kapatır | Kopya → kapatma raporu |
| **Kopyalayıcı** (yalnız motor değişirse) | Tabloları modelden okuyup hedefe yazar | Kaynak → hedef + tablo başına sayım |
| **Mutabakat** | §11 ölçütlerini iki taraf için hesaplar | İki veritabanı ya da iki an → rapor |
| **Karar tablosu** | İnsan kararlarını saklar; araçlar her koşuda uygular | — |

Her araç yeniden çalıştırılabilir olmalı ve canlıda değil kopyada geliştirilmelidir.

---

## 19. Öneriler

| Kimlik · Öncelik | Mevcut sorun | Önerilen çözüm | Kullanıcıya faydası | Teknik faydası | Maliyet ve karmaşıklık | Risk | Bağımlılık | Kabul ölçütü |
|---|---|---|---|---|---|---|---|---|
| **T-01 · P0** Yedek kanıtı | Geri yükleme hiç denenmemiş görünüyor | §5.1 | Verisi güvende | Her sonraki adımın sigortası | Düşük | Yok | Barındırma erişimi | Başka makinede açılan kopya |
| **T-02 · P0** Saklama süresi | Alan geçmişi her gün siliniyor | Ayar 3650 gün | Görev geçmişi kaybolmaz | Taşınacak geçmiş korunur | Çok düşük: tek ayar | Tablo büyür | Yok | Ertesi gün işçi günlüğünde yeni süre |
| **T-03 · P0** Veri sağlık ölçümü | Canlı verinin durumu bilinmiyor | EK-C + dosya envanteri kopyada | — | Planın sayıları | Orta | Kişisel veri içeren kopya | T-01 | Sonuç tablosu dolu, her sıfır dışı sonuç kararlı |
| **T-04 · P0** Prova kopyasını kapatma | Kopya gerçek müşteriye ileti gönderebilir | §12.2 | Yanlış e-posta almaz | Güvenli prova | Düşük | Unutulması | T-01 | Kopyadan dışarı tek istek çıkmadığı kayıtla gösterilir |
| **T-05 · P0** Kaynağı dondur | Eski depo değişmeye devam ediyor | §5.4 | — | Hareketsiz hedef | Düşük; disiplin ister | Acil iş baskısı | KARAR K-04 | Dondurma sonrası yalnız P0 commit'i |
| **T-06 · P0** Şema eşliği kapısı | Canlı ile yeni model hiç karşılaştırılmadı | Şema farkı aracı | — | Kesimde sürpriz olmaz | Orta | Sağlayıcıya özgü ayrıntılar | Yeni depoda SQL Server sağlayıcısı | Fark boş ya da açıklanmış |
| **T-07 · P0** Şifre çevirme | Yeni kod eski şifreyi okuyamıyor | §6.3 | Takvimi ve anahtarları çalışmaya devam eder | Sessiz hata biter | Orta | Eski parola elde yoksa | KARAR K-05; parola | Çözülen yüzde yüz ya da liste |
| **T-08 · P1** Açık saat dilimi | Saat, sunucunun ayarına bağlı | Yapılandırmadan okunan dilim | Saatler kaymaz | Sunucu bağımsızlığı | Düşük | Yanlış dilim değeri | Sunucu saat dilimi ölçümü | Farklı dilimli makinede aynı saat yazılır (test) |
| **T-09 · P1** Mutabakat ve altın ekranlar | Taşımanın doğruluğu ölçülemiyor | §11, §6.4 | — | Kanıtlı kesim | Orta | Ölçütlerin eksik seçilmesi | T-03 | Rapor kurum başına üretilir |
| **T-10 · P1** Sessiz açılış | İşçiler açılışta hemen çalışıyor | Gönderim anahtarları ve "ne yapardım" kipi | Yinelenen bildirim almaz | Denetimli devreye alma | Orta | İşçi başına iş | Yeni depo işçi düzeni | Her işçi için sayı okunup onaylanır |
| **T-11 · P1** Bütünlük dilimi | Kritik bağlarda yabancı anahtar yok | G3.1 | Bozuk kayıt görmez | Onarım tohumları emekli olur | Yüksek | Yetimlerin kararı | T-03 | Onarım tohumları sıfır satır onarır |
| **T-12 · P2** Kurum verisinin dışa aktarımı | Kurum kendi verisini topluca alamıyor | Kurum başına paket: kayıtlar ve dosyalar | Verisinin sahibi olur | Bağımsız doğrulama aracı | Orta | Yetki ve boyut | G3.2 | Paketteki sayılar ekrandakilerle eşit |

---

## 20. Açık kararlar

KARAR K-02 motor · KARAR K-03 barındırma ve ülke · KARAR K-04 dondurma günü · KARAR K-05 şifreli alanlar · KARAR K-06 silinmiş kurumlar · KARAR K-07 kalıntı tabloları · KARAR K-08 TRY dışı eski kayıtlar · KARAR K-09 üçlü tahsilat · KARAR K-10 birimsiz hibe tutarları · KARAR K-11 host satırları · KARAR K-12 çöp kutusu · KARAR K-13 saklama süreleri · KARAR K-15 oturumlar · KARAR K-25 zaman · KARAR K-28 kesim tarihi. Öneriler: [README.md](README.md) §6.
