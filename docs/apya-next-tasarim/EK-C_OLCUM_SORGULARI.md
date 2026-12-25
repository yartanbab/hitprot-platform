# EK-C · Canlı veri sağlığı ölçüm paketi

> **Durum:** taslak · **Tarih:** 2026-12-24 · Sözlük ve karar sicili: [README.md](README.md)
> **Kaynak:** 07 veritabanı denetimi §11.5–§11.6 (S0–S12), 02 proje-görev denetimi §7 (S13–S17), 01–06, 08 ve 10 denetimlerinin ölçüm önerileri (S18–S44 ve yazılacaklar).

## 0. Okumadan önce

| Kural | Açıklama |
|---|---|
| **Yalnız kuru deneme yapıldı** | 2026-12-25'te SQL Server metinlerinin 17 bloğu **yerel geliştirme veritabanında** (SQL Server 2025, 128 migration) koşturuldu; amaç yalnız söz dizimi ve ad doğrulamasıydı. Tek hata çıktı ve düzeltildi (aşağıdaki "`ai` şeması" satırı). Sonuçlar yerel deneme verisidir, **canlıyı göstermez** ve bu belgeye yazılmadı. PostgreSQL metinleri (S0, S1, S3) **denenmedi**. Canlı kopyada hiçbir sorgu koşulmadı |
| **`ai` şeması** | 14 `Ai*` tablosu varsayılan şemada değil, **`ai`** şemasındadır (`AiPlatformConsts.DbSchema`; yerelde ölçüldü: `dbo` 214, `ai` 14 tablo). Sorgularda `ai.AiRequests` biçiminde yazılır; şemasız ad "Invalid object name" verir. S3'ün bağ listesine `Ai*` tablosu eklenecekse üretici `QUOTENAME` ile yalnız tablo adını sardığı için şema ayrı ele alınmalıdır |
| **Canlıda koşulmaz** | Sorgular canlı veritabanında değil, **geri yüklenmiş yedek kopyada** koşulur (Hamle 0, veri olayı G0) |
| **Hepsi salt okunur** | Yalnız `SELECT`. S3 dinamik SQL üretir ama yalnız `SELECT` çalıştırır. Hiçbir sorgu veri ya da şema değiştirmez |
| **Kişisel veri** | Sonuçlar kullanıcı adı, e-posta, vergi numarası, IP adresi içerebilir. KVKK gereği kopya **şifreli diskte** tutulur, sonuç dosyaları **üçüncü tarafa yüklenmez**, iş bitince kopya imha edilir |
| **Sır yok** | Sorgular şifreli sütunların değerini okumaz; yalnız satır sayar. Yapılandırma için yalnız anahtarın **varlığına** bakılır |
| **Kaynak sürüm** | S1 beklenen migration sayısına ulaşmadıysa (SQL Server 128) önce kopya son sürüme yükseltilir, sonra diğer sorgular koşulur. Aralık migration'larına bağlı sütunlar eski şemada yoktur |
| **Kimlik karışmasın** | Bu belgede `K-05` gibi çıplak kimlik **ekran** demektir; karar her zaman **KARAR K-nn** diye yazılır |
| **PostgreSQL** | S0, S1, S3 için ayrı PG metni vardır. Diğerlerinde kural: adlar çift tırnağa alınır, `IsDeleted = 0` yerine `= false`, `LEN` yerine `length`, `ISNULL` yerine `COALESCE`, köşeli parantez yerine çift tırnak. Canlı kaynak SQL Server olduğu için (07 §1; sunucuda ölçülmedi) asıl koşu SQL Server metniyle yapılır |

Bölümler: §1 denetimden aynen alınan sorgular (S0–S17) · §2 doğrulanmış basit sayımlar (S18–S44) · §3 yazılacak sorgular · §4 veritabanı dışı ölçümler · §5 sonuç tablosu şablonu.

---

## 1. Denetim raporlarından aynen alınan sorgular

S0–S12'nin SQL metni 07 §11.5'ten **karakter karakter** kopyalanmıştır; S13–S17 02 §7'den. Amaç, beklenen sonuç ve karar sütunları bu ekin yorumudur.

### S0 · Satır sayısı ve boyut

- **Amaç:** 227 tablonun gerçek satır sayısı ve boyutu. Bütün kararların ölçeğini bu belirler; prova süresi tahmininin girdisidir.

```sql
-- SQL Server
SELECT t.name AS tablo,
       SUM(CASE WHEN p.index_id IN (0,1) THEN p.row_count ELSE 0 END) AS satir,
       CAST(SUM(p.reserved_page_count) * 8 / 1024.0 AS decimal(18,1)) AS mb
FROM sys.dm_db_partition_stats p JOIN sys.tables t ON t.object_id = p.object_id
GROUP BY t.name ORDER BY satir DESC;
EXEC sp_spaceused;
```

```sql
-- PostgreSQL (kesin sayım)
SELECT table_name AS tablo,
       (xpath('/row/n/text()', query_to_xml(format('SELECT count(*) AS n FROM %I.%I', table_schema, table_name), false, true, '')))[1]::text::bigint AS satir,
       pg_size_pretty(pg_total_relation_size(format('%I.%I', table_schema, table_name)::regclass)) AS boyut
FROM information_schema.tables
WHERE table_schema = 'public' AND table_type = 'BASE TABLE' ORDER BY 2 DESC;
SELECT pg_size_pretty(pg_database_size(current_database()));
```

- **Beklenen sonuç:** beklenti yok, ölçümdür. Okuma listesi §2 S41'de.
- **Yönlendirdiği karar:** KARAR K-02 (motor), KARAR K-28 (kesim süresi), KARAR K-07 (kalıntı tabloları boş mu).
- **Sıfır değilse / sürpriz varsa:** "ölü" ya da "kalkacak" denen tabloda satır varsa [EK-B](EK-B_TABLO_ENVANTERI.md) hükmü yeniden değerlendirilir.

### S1 · Şema sürümü, dizi

- **Amaç:** canlı şema hangi migration'da; geri bildirim numara dizisi nerede.

```sql
-- SQL Server
SELECT COUNT(*) AS adet, MAX(MigrationId) AS son FROM __EFMigrationsHistory; -- beklenen: 128
SELECT name, current_value FROM sys.sequences;
SELECT MAX(FeedbackNumber) FROM AppFeedbacks;
```

```sql
-- PostgreSQL
SELECT count(*), max("MigrationId") FROM "__EFMigrationsHistory"; -- beklenen: 164
SELECT last_value, is_called FROM "AppFeedbackNumberSeq";
```

- **Beklenen sonuç:** SQL Server 128, son kayıt `20261219131025_Hibe_ProgramGecmisi`. Dizi değeri ≥ `MAX(FeedbackNumber)`.
- **Yönlendirdiği karar:** G0'ın önkoşulu; KARAR K-04 (dondurma günü).
- **Eksikse:** kopya son migration'a yükseltilir. `20261211114429_Fix_TaskNumberUnique` henüz koşmadıysa **önce** eski `(TaskId, Number)` çiftleri dökülür (07 §8.2). Dizi geride ise yeni sistemde başlangıç değeri `MAX + 1` alınır.

### S2 · Veritabanı ayarları (SQL Server)

- **Amaç:** collation, RCSI, uyumluluk düzeyi, kurtarma modeli, veritabanı sunucusunun saati ve sürümü.

```sql
SELECT name, collation_name, is_read_committed_snapshot_on, compatibility_level, recovery_model_desc
FROM sys.databases WHERE name = DB_NAME();
SELECT SYSDATETIMEOFFSET() AS db_sunucu_saati, SERVERPROPERTY('ProductVersion') AS surum;
-- Web sunucusunun saat dilimi ayrıca elle doğrulanmalı.
```

- **Beklenen sonuç:** beklenti yok, ölçümdür. Collation Türkçe ve büyük/küçük harf duyarsız mı, RCSI açık mı not edilir.
- **Yönlendirdiği karar:** KARAR K-02, KARAR K-25.
- **Not:** web sunucusunun saat dilimi buradan çıkmaz; §4'te elle ölçülür.

### S3 · Yetim kayıtlar (genel üretici)

- **Amaç:** yabancı anahtarı olmayan 80 mantıksal bağda, işaret ettiği satır hiç bulunmayan kayıt sayısı.

```sql
-- SQL Server 2017+
DECLARE @bag TABLE (c sysname, k sysname, p sysname);
INSERT INTO @bag VALUES
('AppPayments','InvoiceId','AppInvoices'),
('AppInvoices','ProjectId','AppProjects'),
('AppInvoices','BudgetLineId','AppProjectBudgetLines'),
('AppInvoices','CustomerId','AppCustomers'),
('AppInvoices','TaskId','AppTasks'),
('AppExpenses','ProjectId','AppProjects'),
('AppExpenses','BudgetLineId','AppProjectBudgetLines'),
('AppExpenses','CustomerId','AppCustomers'),
('AppExpenses','TaskId','AppTasks'),
('AppIncomeEntries','ProjectId','AppProjects'),
('AppIncomeEntries','BudgetLineId','AppProjectBudgetLines'),
('AppIncomeEntries','CustomerId','AppCustomers'),
('AppIncomeEntries','TaskId','AppTasks'),
('AppFundingTranches','IncomeEntryId','AppIncomeEntries'),
('AppFundingTranches','SourceGrantTrancheId','AppGrantDisbursementTranches'),
('AppTrancheDeductions','BudgetRevisionId','AppBudgetRevisions'),
('AppBudgetRevisionLines','BudgetLineId','AppProjectBudgetLines'),
('AppProjectBudgetLines','ParentId','AppProjectBudgetLines'),
('AppProjectBudgetLines','SourceGrantLineId','AppGrantApplicationBudgetLines'),
('AppTasks','ProjectId','AppProjects'),
('AppTasks','BoardColumnId','AppBoardColumns'),
('AppTasks','WorkStepId','AppProjectWorkSteps'),
('AppTasks','BudgetLineId','AppProjectBudgetLines'),
('AppBoardColumns','ProjectId','AppProjects'),
('AppTaskChecklistItems','TaskId','AppTasks'),
('AppTaskComments','ParentCommentId','AppTaskComments'),
('AppTaskDependencies','TaskId','AppTasks'),
('AppTaskDependencies','PredecessorTaskId','AppTasks'),
('AppTaskDocuments','TaskId','AppTasks'),
('AppTaskFavorites','TaskId','AppTasks'),
('AppTaskFavorites','UserId','AbpUsers'),
('AppTaskWatchers','TaskId','AppTasks'),
('AppTaskWatchers','UserId','AbpUsers'),
('AppTaskTimeLogs','TaskId','AppTasks'),
('AppTaskTimeLogs','UserId','AbpUsers'),
('AppTaskFormLinks','TaskId','AppTasks'),
('AppTaskFormLinks','DocumentId','AppDocuments_Dynamic'),
('AppTaskShareLinks','TaskId','AppTasks'),
('AppTaskTagAssignments','TaskId','AppTasks'),
('AppTaskTagAssignments','TagId','AppTags'),
('AppProjectMembers','ProjectId','AppProjects'),
('AppProjectMembers','UserId','AbpUsers'),
('AppProjectAttachments','ProjectId','AppProjects'),
('AppProjectRisks','WorkStepId','AppProjectWorkSteps'),
('AppProjectIndicators','WorkStepId','AppProjectWorkSteps'),
('AppDocumentAttachments','DocumentFileId','AppDocumentFiles'),
('AppDocumentAttachments','DocumentId','AppDocuments'),
('AppDocumentFiles','LatestAttachmentId','AppDocumentAttachments'),
('AppDocumentExpenseMatches','DocumentFileId','AppDocumentFiles'),
('AppDocumentExpenseMatches','ExpenseId','AppExpenses'),
('AppDocumentIncomeLinks','DocumentFileId','AppDocumentFiles'),
('AppDocumentIncomeLinks','IncomeEntryId','AppIncomeEntries'),
('AppDocumentInvoiceLinks','DocumentFileId','AppDocumentFiles'),
('AppDocumentInvoiceLinks','InvoiceId','AppInvoices'),
('AppDeliveryPackageItems','DocumentFileId','AppDocumentFiles'),
('AppComplianceAssignments','PackageId','AppCompliancePackages'),
('AppComplianceItemStates','RequirementId','AppComplianceRequirements'),
('AppComplianceItemStates','DocumentFileId','AppDocumentFiles'),
('AppReportRuns','ProjectId','AppProjects'),
('AppGrantApplications','ProjectId','AppProjects'),
('AppGrantApplications','CurrentStepId','AppGrantStageTemplateSteps'),
('AppGrantApplications','AssignedUserId','AbpUsers'),
('AppGrantApplicationDocuments','RequirementId','AppGrantDocumentRequirements'),
('AppGrantInterests','GrantApplicationId','AppGrantApplications'),
('AppGrantReports','TrancheId','AppGrantDisbursementTranches'),
('AppGrantSourceItems','GrantCallId','AppGrantCalls'),
('AppFirmDataExtractions','DocumentFileId','AppDocumentFiles'),
('AppFirmParameterValues','SourceDocumentFileId','AppDocumentFiles'),
('AppResponses','DocumentId','AppDocuments_Dynamic'),
('AppResponses','TaskId','AppTasks'),
('AppWebhookSubscriptions','DocumentId','AppDocuments_Dynamic'),
('AppNotifications','UserId','AbpUsers'),
('AppNotificationPreferences','UserId','AbpUsers'),
('AppCalendarSyncMappings','TaskId','AppTasks'),
('AppCalendarSyncMappings','ExternalCalendarAccountId','AppExternalCalendarAccounts'),
('AppServiceAgreements','RegistrationRequestId','AppRegistrationRequests'),
('AppServiceAgreements','TenantId','AbpTenants'),
('AppSubscriptionInvoices','AgreementId','AppServiceAgreements'),
('AppTenantProfiles','TenantId','AbpTenants'),
('AppProjects','TenantId','AbpTenants'),
('AppTasks','TenantId','AbpTenants'),
('AbpUsers','TenantId','AbpTenants');
DECLARE @s nvarchar(max);
SELECT @s = STRING_AGG(CAST(
  'SELECT ''' + c + '.' + k + ' -> ' + p + ''' AS bag, COUNT(*) AS yetim FROM ' + QUOTENAME(c) +
  ' x WHERE x.' + QUOTENAME(k) + ' IS NOT NULL AND NOT EXISTS (SELECT 1 FROM ' + QUOTENAME(p) +
  ' y WHERE y.Id = x.' + QUOTENAME(k) + ')' AS nvarchar(max)), ' UNION ALL ')
FROM @bag;
SET @s = 'SELECT * FROM (' + @s + ') q WHERE yetim > 0 ORDER BY yetim DESC';
EXEC sp_executesql @s;
```

```sql
-- PostgreSQL: aynı listeyi VALUES içine koy
WITH bag(c, k, p) AS (VALUES
  ('AppPayments','InvoiceId','AppInvoices'),
  ('AppTasks','ProjectId','AppProjects')  -- ... yukarıdaki listenin tamamı
)
SELECT * FROM (
  SELECT c, k, p, (xpath('/row/n/text()', query_to_xml(format(
    'SELECT count(*) AS n FROM %I x WHERE x.%I IS NOT NULL AND NOT EXISTS (SELECT 1 FROM %I y WHERE y."Id" = x.%I)',
    c, k, p, k), false, true, '')))[1]::text::bigint AS yetim
  FROM bag) q
WHERE yetim > 0 ORDER BY yetim DESC;
```

- **Beklenen sonuç:** 0 satır.
- **Yönlendirdiği karar:** karar sicilinde doğrudan karşılığı yok; yeni modelde hangi bağın FK olacağını belirler. KARAR K-12 ile ilişkilidir (çöp kutusu taşınırsa yetim azalır).
- **Sıfır değilse:** bağ başına liste çıkarılır; satır düzeyinde karar alınır (bağı boşalt, ebeveyni geri getir ya da "bilerek atıldı" diye kaydet). Sessiz atlama yok.

### S4 · Silinmiş ebeveynin yaşayan çocuğu

- **Amaç:** ebeveyni çöp kutusunda, kendisi canlı kayıtlar.

```sql
SELECT 'gorev-proje' AS bag, COUNT(*) AS adet FROM AppTasks t JOIN AppProjects p ON p.Id = t.ProjectId WHERE t.IsDeleted = 0 AND p.IsDeleted = 1
UNION ALL SELECT 'altgorev-ust', COUNT(*) FROM AppTasks t JOIN AppTasks u ON u.Id = t.ParentTaskId WHERE t.IsDeleted = 0 AND u.IsDeleted = 1
UNION ALL SELECT 'gider-proje', COUNT(*) FROM AppExpenses e JOIN AppProjects p ON p.Id = e.ProjectId WHERE e.IsDeleted = 0 AND p.IsDeleted = 1
UNION ALL SELECT 'gelir-proje', COUNT(*) FROM AppIncomeEntries e JOIN AppProjects p ON p.Id = e.ProjectId WHERE e.IsDeleted = 0 AND p.IsDeleted = 1
UNION ALL SELECT 'fatura-proje', COUNT(*) FROM AppInvoices i JOIN AppProjects p ON p.Id = i.ProjectId WHERE i.IsDeleted = 0 AND p.IsDeleted = 1
UNION ALL SELECT 'odeme-fatura', COUNT(*) FROM AppPayments o JOIN AppInvoices i ON i.Id = o.InvoiceId WHERE o.IsDeleted = 0 AND i.IsDeleted = 1
UNION ALL SELECT 'dilim-gelir', COUNT(*) FROM AppFundingTranches f JOIN AppIncomeEntries g ON g.Id = f.IncomeEntryId WHERE f.IsDeleted = 0 AND g.IsDeleted = 1
UNION ALL SELECT 'basvuru-cagri', COUNT(*) FROM AppGrantApplications a JOIN AppGrantCalls c ON c.Id = a.GrantCallId WHERE a.IsDeleted = 0 AND c.IsDeleted = 1;
```

- **Beklenen sonuç:** hepsi 0 (onarım tohumları bir kez koştuktan sonra).
- **Yönlendirdiği karar:** KARAR K-12, KARAR K-06.
- **Sıfır değilse:** satır listesi ürün sahibine gider; çocuk ya ebeveynle birlikte silinmiş sayılır ya da ebeveyn geri alınır.

### S5 · Kiracı uyuşmazlığı (0 olmalı; varsa veri sızıntısı adayı)

- **Amaç:** çocuk satırın kiracısı ebeveyninkinden farklı mı.

```sql
SELECT 'gorev-proje' AS bag, COUNT(*) AS adet FROM AppTasks x JOIN AppProjects y ON y.Id = x.ProjectId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL)
UNION ALL SELECT 'gider-proje', COUNT(*) FROM AppExpenses x JOIN AppProjects y ON y.Id = x.ProjectId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL)
UNION ALL SELECT 'fatura-proje', COUNT(*) FROM AppInvoices x JOIN AppProjects y ON y.Id = x.ProjectId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL)
UNION ALL SELECT 'odeme-fatura', COUNT(*) FROM AppPayments x JOIN AppInvoices y ON y.Id = x.InvoiceId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL)
UNION ALL SELECT 'basvuru-proje', COUNT(*) FROM AppGrantApplications x JOIN AppProjects y ON y.Id = x.ProjectId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL)
UNION ALL SELECT 'ek-belge', COUNT(*) FROM AppDocumentAttachments x JOIN AppDocumentFiles y ON y.Id = x.DocumentFileId
WHERE x.TenantId <> y.TenantId OR (x.TenantId IS NULL AND y.TenantId IS NOT NULL) OR (x.TenantId IS NOT NULL AND y.TenantId IS NULL);
-- PG'de her koşul kısalır: x."TenantId" IS DISTINCT FROM y."TenantId"
```

- **Beklenen sonuç:** hepsi 0.
- **Yönlendirdiği karar:** karar sicilinde yok; **P0 güvenlik bulgusu** olarak ele alınır.
- **Sıfır değilse:** taşıma durur. Her satır incelenir, olay kaydı açılır, hangi kurumun neyi gördüğü belirlenir.

### S6 · Kur defteri ve para mutabakatı

- **Amaç:** TRY dışı kayıtlarda defter tutarının güvenilirliği; aynı tahsilatın üç kaydı arasındaki tutarsızlık; fazla ödenen fatura.

```sql
SELECT 'gider' AS tur, Currency,
       SUM(CASE WHEN BookRate = 1 AND BookAmount = Amount THEN 1 ELSE 0 END) AS migration_artigi,
       SUM(CASE WHEN BookRate = 0 THEN 1 ELSE 0 END) AS kur_bulunamadi,
       SUM(CASE WHEN BookRate = 1 AND BookAmount = 0 THEN 1 ELSE 0 END) AS damgalanmadi,
       COUNT(*) AS toplam, SUM(Amount) AS tutar
FROM AppExpenses WHERE IsDeleted = 0 GROUP BY Currency
UNION ALL
SELECT 'gelir', Currency,
       SUM(CASE WHEN BookRate = 1 AND BookAmount = Amount THEN 1 ELSE 0 END),
       SUM(CASE WHEN BookRate = 0 THEN 1 ELSE 0 END),
       SUM(CASE WHEN BookRate = 1 AND BookAmount = 0 THEN 1 ELSE 0 END),
       COUNT(*), SUM(Amount)
FROM AppIncomeEntries WHERE IsDeleted = 0 GROUP BY Currency;
-- TRY satırlarında BookRate = 1 doğrudur; bakılacak olan TRY DIŞI satırlardır.

-- Bir gelir kaydına birden çok dilim bağlı mı
SELECT IncomeEntryId, COUNT(*) AS dilim FROM AppFundingTranches
WHERE IsDeleted = 0 AND IncomeEntryId IS NOT NULL GROUP BY IncomeEntryId HAVING COUNT(*) > 1;

-- Tahsilat tutarı bağlı gelir kaydından farklı mı
SELECT f.Id, f.ProjectId, f.ReceivedAmount, g.Amount, g.Currency
FROM AppFundingTranches f JOIN AppIncomeEntries g ON g.Id = f.IncomeEntryId
WHERE f.IsDeleted = 0 AND g.IsDeleted = 0 AND f.ReceivedAmount <> g.Amount;

-- Hibe tarafında ödendi (2), proje tarafında tahsilat yok
SELECT d.Id, d.GrantApplicationId, d.Amount FROM AppGrantDisbursementTranches d
LEFT JOIN AppFundingTranches f ON f.SourceGrantTrancheId = d.Id AND f.IsDeleted = 0
WHERE d.IsDeleted = 0 AND d.Status = 2 AND (f.Id IS NULL OR f.ReceivedAmount = 0);

-- Fazla ödenen fatura
SELECT i.Id, i.TotalAmount, SUM(p.Amount) AS odenen
FROM AppInvoices i JOIN AppPayments p ON p.InvoiceId = i.Id AND p.IsDeleted = 0
WHERE i.IsDeleted = 0 GROUP BY i.Id, i.TotalAmount HAVING SUM(p.Amount) > i.TotalAmount;
```

- **Beklenen sonuç:** TRY dışı satırlarda `migration_artigi`, `kur_bulunamadi`, `damgalanmadi` = 0; diğer dört sorgu 0 satır.
- **Yönlendirdiği karar:** KARAR K-08, KARAR K-09; ilişkili KARAR K-10.
- **Sıfır değilse:** otomatik düzeltme yapılmaz. Satır listesi insan onayından geçer (KARAR K-08 önerisi); çift tahsilat adayları için birleştirme listesi hazırlanır (KARAR K-09).

### S7 · Yinelenen kullanıcı ve host satırları

- **Amaç:** kiracılar arası yinelenen kullanıcı adı ve e-posta; yinelenen görev numarası.

```sql
SELECT NormalizedUserName, COUNT(*) AS adet FROM AbpUsers WHERE IsDeleted = 0 GROUP BY NormalizedUserName HAVING COUNT(*) > 1;
SELECT NormalizedEmail, COUNT(*) AS adet FROM AbpUsers WHERE IsDeleted = 0 GROUP BY NormalizedEmail HAVING COUNT(*) > 1;
SELECT TenantId, Number, COUNT(*) AS adet FROM AppTasks GROUP BY TenantId, Number HAVING COUNT(*) > 1;
```

- **Beklenen sonuç:** üçü de 0 satır.
- **Yönlendirdiği karar:** KARAR K-24 (tek kimlik); giriş güvenliği.
- **Sıfır değilse:** yinelenen hesaplar kesimden önce sahipleriyle konuşularak ayrıştırılır. Görev numarası yineleniyorsa `Fix_TaskNumberUnique` koşmamıştır (S1).

### S8 · Saat tabanı (SQL Server)

- **Amaç:** bildirimlerde yerel ve UTC yazılmış satırların oranı; hibe son başvuru saatlerinin dağılımı.

```sql
-- 0 dk = yerel yazılmış, 180 dk = UTC yazılmış (sunucu TR saatindeyse)
SELECT DATEDIFF(minute, LastOccurredAt, CreationTime) AS fark_dk, COUNT(*) AS adet
FROM AppNotifications WHERE OccurrenceCount = 1
GROUP BY DATEDIFF(minute, LastOccurredAt, CreationTime) ORDER BY adet DESC;

SELECT CONVERT(varchar(5), Deadline, 108) AS saat, COUNT(*) AS adet
FROM AppGrantCalls WHERE Deadline IS NOT NULL GROUP BY CONVERT(varchar(5), Deadline, 108) ORDER BY adet DESC;
```

- **Beklenen sonuç:** beklenti yok, ölçümdür. İki küme (0 dk ve 180 dk) beklenir.
- **Yönlendirdiği karar:** KARAR K-25.
- **Sonuca göre:** fark kümeleri sunucu saat dilimiyle (§4) birlikte okunur; ölçülmeden hiçbir saat sütunu kaydırılmaz. `Deadline` için gün + kural dönüşümü uygulanır, toplu "+3 saat" uygulanmaz.

### S9 · Kurum kimliği çelişkisi

- **Amaç:** profili olmayan, vergi numarası boş ya da iki kayıtta farklı olan kurumlar.

```sql
SELECT t.Id, t.Name, tp.LegalName, tp.TaxNumber AS profil_vergi, fp.TaxNumber AS firma_vergi
FROM AbpTenants t
LEFT JOIN AppTenantProfiles tp ON tp.TenantId = t.Id
LEFT JOIN AppFirmProfiles fp ON fp.TenantId = t.Id AND fp.IsDeleted = 0
WHERE t.IsDeleted = 0 AND (tp.TenantId IS NULL OR tp.TaxNumber = '' OR (fp.TaxNumber IS NOT NULL AND fp.TaxNumber <> tp.TaxNumber));
```

- **Beklenen sonuç:** 0 satır.
- **Yönlendirdiği karar:** karar sicilinde doğrudan karşılığı yok (tek kurum kaydına birleştirme, 07 §11.2).
- **Sıfır değilse:** farklı değerler otomatik ezilmez; liste kuruma ya da danışmana onaylatılır.

### S10 · Sınırsız metinlerin gerçek uzunluğu (SQL Server; PG'de `LEN` yerine `length`)

- **Amaç:** yeni modelde sınır konacak metin sütunlarının azami gerçek uzunluğu.

```sql
SELECT 'Tasks.Title' AS alan, MAX(LEN(Title)) AS azami FROM AppTasks
UNION ALL SELECT 'Invoices.InvoiceNumber', MAX(LEN(InvoiceNumber)) FROM AppInvoices
UNION ALL SELECT 'Invoices.Currency', MAX(LEN(Currency)) FROM AppInvoices
UNION ALL SELECT 'Projects.Currency', MAX(LEN(Currency)) FROM AppProjects
UNION ALL SELECT 'Payments.ReferenceNumber', MAX(LEN(ReferenceNumber)) FROM AppPayments
UNION ALL SELECT 'DocumentAttachments.FileName', MAX(LEN(FileName)) FROM AppDocumentAttachments
UNION ALL SELECT 'TaskAttachments.FileName', MAX(LEN(FileName)) FROM AppTaskAttachments;
```

- **Beklenen sonuç:** beklenti yok, ölçümdür.
- **Yönlendirdiği karar:** KARAR K-02 (yeni şema sınırları).
- **Sonuca göre:** yeni sınır ölçülen azamiden küçük seçilmez; yoksa yükleme kırpar ya da düşer.

### S11 · Kaldırılan modüller ve şifreli satırlar

- **Amaç:** kasa, cari ve kur değerleme tablolarında satır var mı; şifreli satır kaç tane; kiracıya özel veritabanı var mı; kuyrukta iş bekliyor mu.

```sql
SELECT 'Customers' AS tablo, COUNT(*) AS satir FROM AppCustomers
UNION ALL SELECT 'CustomerLedgerEntries', COUNT(*) FROM AppCustomerLedgerEntries
UNION ALL SELECT 'CashAccounts', COUNT(*) FROM AppCashAccounts
UNION ALL SELECT 'CashMovements', COUNT(*) FROM AppCashMovements
UNION ALL SELECT 'FxRevaluationSnapshots', COUNT(*) FROM AppFxRevaluationSnapshots
UNION ALL SELECT 'CustomerId dolu fatura', COUNT(*) FROM AppInvoices WHERE CustomerId IS NOT NULL
UNION ALL SELECT 'CustomerId dolu gider', COUNT(*) FROM AppExpenses WHERE CustomerId IS NOT NULL
UNION ALL SELECT 'CustomerId dolu gelir', COUNT(*) FROM AppIncomeEntries WHERE CustomerId IS NOT NULL
UNION ALL SELECT 'CustomerId dolu proje', COUNT(*) FROM AppProjects WHERE CustomerId IS NOT NULL
UNION ALL SELECT 'AiProviderConfigs', COUNT(*) FROM ai.AiProviderConfigs
UNION ALL SELECT 'ExternalCalendarAccounts', COUNT(*) FROM AppExternalCalendarAccounts
UNION ALL SELECT 'CalendarFeedTokens', COUNT(*) FROM AppCalendarFeedTokens
UNION ALL SELECT 'AbpTenantConnectionStrings', COUNT(*) FROM AbpTenantConnectionStrings
UNION ALL SELECT 'Bekleyen kuyruk', COUNT(*) FROM AbpBackgroundJobs WHERE IsAbandoned = 0;
```

- **Beklenen sonuç:** `AbpTenantConnectionStrings` = 0; kesim anında `Bekleyen kuyruk` = 0. Diğerleri ölçümdür.
- **Yönlendirdiği karar:** KARAR K-07, KARAR K-05, KARAR K-02.
- **Sıfır değilse:** bağlantı dizesi satırı varsa ayrı kiracı veritabanı vardır ve taşıma planı değişir. Kalıntı tablolarda satır varsa arşiv kapsamı ve yasal saklama (mali müşavir) netleşir. Kuyruk boşalmadan kaynak dondurulmaz.

### S12 · Alan geçmişi ne kadar geriye gidiyor, hangi sınıf adları var

- **Amaç:** değişiklik geçmişinin en eski tarihi ve içindeki sınıf adları; varlık bağlarındaki ad kümeleri.

```sql
SELECT EntityTypeFullName, COUNT(*) AS adet, MIN(ChangeTime) AS ilk, MAX(ChangeTime) AS son
FROM AbpEntityChanges GROUP BY EntityTypeFullName ORDER BY adet DESC;
SELECT SourceEntityName, TargetEntityName, RelationType, COUNT(*) AS adet
FROM AppEntityLinks GROUP BY SourceEntityName, TargetEntityName, RelationType;
```

- **Beklenen sonuç:** beklenti yok, ölçümdür. `ilk` tarihi saklama süresinden (varsayılan 90 gün) eski değilse geçmiş silinmektedir.
- **Yönlendirdiği karar:** KARAR K-13.
- **Sonuca göre:** silinme sürüyorsa taşıma beklenmeden saklama süresi yükseltilir (S32). Sınıf adları eşleme sözlüğünün girdisidir.

### S13–S17 · Proje ve görev bütünlüğü (02 §7'den aynen)

Raporun notu: "SQL Server; adlar EF yapılandırmasından, çalıştırılmadı". Yorum satırlarındaki V-numaraları 02 raporunun risk kimlikleridir.

| Kimlik | Rapor kimliği | Amaç | Beklenen | Karar | Sıfır değilse |
|---|---|---|---|---|---|
| S13 | V1 | Projesi olmayan ya da projesi silinmiş canlı görev | 0 | KARAR K-12 | Görev listesi çıkarılır; projeye bağlanır ya da projesiz bırakılır |
| S14 | V3 | Pano kolonu ile projesi arasında kiracı uyuşmazlığı (aynısı `AppProjectMembers` için de koşulur) | 0 | yok; P0 güvenlik | S5 ile aynı işlem |
| S15 | V4 | Üst ve alt görev farklı projede | 0 | yok | Alt görevin projesi üstünkine çekilir ya da bağ koparılır; insan onayı |
| S16 | V6 | Birden çok görev ekinin paylaştığı fiziksel dosya | ölçüm | yok (tek dosya modeli) | Dosya bir kez kopyalanır, her ek aynı dosya nesnesine bağlanır; birinin silinmesi diğerini silmemeli |
| S17 | V15 | Aynı projede aynı durum için çift sistem kolonu | 0 | yok | Fazla kolon birleştirilir; kartların kolonu korunur |

```sql
-- V1 projesi olmayan / silinmiş canlı görev
SELECT COUNT(*) FROM AppTasks t LEFT JOIN AppProjects p ON p.Id=t.ProjectId
WHERE t.IsDeleted=0 AND t.ProjectId IS NOT NULL AND (p.Id IS NULL OR p.IsDeleted=1);
-- V3 kolon ve üyede kiracı uyuşmazlığı (AppProjectMembers için aynısı)
SELECT COUNT(*) FROM AppBoardColumns c JOIN AppProjects p ON p.Id=c.ProjectId
WHERE ISNULL(c.TenantId,0x0)<>ISNULL(p.TenantId,0x0);
-- V4 üst/alt farklı projede
SELECT COUNT(*) FROM AppTasks a JOIN AppTasks u ON u.Id=a.ParentTaskId
WHERE a.IsDeleted=0 AND ISNULL(a.ProjectId,0x0)<>ISNULL(u.ProjectId,0x0);
-- V6 paylaşılan dosya
SELECT StoredFileName, COUNT(*) FROM AppTaskAttachments GROUP BY StoredFileName HAVING COUNT(*)>1;
-- V15 çift sistem kolonu
SELECT ProjectId, StatusValue, COUNT(*) FROM AppBoardColumns
WHERE IsSystem=1 AND IsDeleted=0 GROUP BY ProjectId, StatusValue HAVING COUNT(*)>1;
```

> **ŞÜPHE:** S14 ve S15'teki `ISNULL(x, 0x0)` karşılaştırması `uniqueidentifier` ile ikili sabit arasında tür dönüşümü ister; ilk koşuda hata verirse S5'teki açık `IS NULL` kalıbı kullanılır. Metin rapordaki haliyle bırakılmıştır.

---

## 2. Doğrulanmış basit sayımlar (S18–S44)

Bu sorgular raporlarda SQL olarak **verilmemiştir**; raporların "ölçülmeli" dediği maddeler için bu ekte yazılmıştır. Hepsi tek tablo üzerinde `COUNT` / `GROUP BY` sorgusudur. Tablo ve sütun adları SQL Server model anlık görüntüsünden (`src/Apya.Platform.EntityFrameworkCore.SqlServer/Migrations/PlatformDbContextModelSnapshot.cs`) doğrulanmıştır. Sayısal enum anlamları ilgili raporun enum tablosundan alınmıştır.

### 2.1 Finans

| Kimlik | Amaç (kaynak) | Beklenen | Karar | Sıfır değilse |
|---|---|---|---|---|
| S18 | TRY dışı olup defter kuru 1 kalan gider ve gelirler, kurum ve para birimi başına (03 §7; 07 §8.2 #8) | 0 satır | KARAR K-08 | Satır listesi çıkarılır, insan onayına gider; otomatik kur yazılmaz |
| S19 | Kasa ve kur değerleme kalıntısı: değerleme satırı ve `CashAccountId` dolu kayıt sayısı (03 §8.1) | ölçüm | KARAR K-07 | Arşiv kapsamına alınır; sütun yeni modele taşınmaz |
| S20 | Fatura durum dağılımı; `4` (Overdue) saklanıyor mu (03 §1.2) | `4` için 0 | yok | `4` varsa hangi kodun yazdığı bulunur; yeni modelde gecikme hesaplanan bayraktır |
| S21 | Kiracısız (host) fatura, ödeme, gider, gelir ve kur satırları (03 §7) | ölçüm | KARAR K-11 | Kurlar platform verisine, faturalar işletim kaydına ayrılır |
| S22 | Kur kaynağı dağılımı (`0` elle, `1` TCMB) ve aynı gün için yinelenen kur (03 §1.1) | yinelenen 0 | KARAR K-11 | TCMB kopyaları tek platform satırına indirilir; elle girilenler korunur |
| S23 | Yalnız serviste zorlanan tekillikler: kalem kodu, dilim sırası, revizyon numarası (03 §7) | 0 satır | yok | Yeni modelde tekil indeks konmadan önce yinelenenler düzeltilir |

```sql
-- S18
SELECT TenantId, Currency, COUNT(*) AS adet, SUM(Amount) AS tutar
FROM AppExpenses WHERE IsDeleted = 0 AND Currency <> 'TRY' AND BookRate = 1 GROUP BY TenantId, Currency;
SELECT TenantId, Currency, COUNT(*) AS adet, SUM(Amount) AS tutar
FROM AppIncomeEntries WHERE IsDeleted = 0 AND Currency <> 'TRY' AND BookRate = 1 GROUP BY TenantId, Currency;

-- S19
SELECT COUNT(*) AS degerleme_satiri FROM AppFxRevaluationLines;
SELECT COUNT(*) AS kasali_gider FROM AppExpenses WHERE CashAccountId IS NOT NULL;
SELECT COUNT(*) AS kasali_gelir FROM AppIncomeEntries WHERE CashAccountId IS NOT NULL;
SELECT COUNT(*) AS kasali_odeme FROM AppPayments WHERE CashAccountId IS NOT NULL;

-- S20
SELECT Status, Direction, IsDeleted, COUNT(*) AS adet FROM AppInvoices GROUP BY Status, Direction, IsDeleted;

-- S21
SELECT COUNT(*) AS host_fatura FROM AppInvoices WHERE TenantId IS NULL;
SELECT COUNT(*) AS host_odeme FROM AppPayments WHERE TenantId IS NULL;
SELECT COUNT(*) AS host_gider FROM AppExpenses WHERE TenantId IS NULL;
SELECT COUNT(*) AS host_gelir FROM AppIncomeEntries WHERE TenantId IS NULL;
SELECT COUNT(*) AS host_kur FROM AppExchangeRates WHERE TenantId IS NULL;

-- S22
SELECT Source, IsDeleted, COUNT(*) AS adet FROM AppExchangeRates GROUP BY Source, IsDeleted;
SELECT TenantId, FromCurrency, ToCurrency, RateDate, COUNT(*) AS adet
FROM AppExchangeRates WHERE IsDeleted = 0
GROUP BY TenantId, FromCurrency, ToCurrency, RateDate HAVING COUNT(*) > 1;

-- S23
SELECT ProjectId, Code, COUNT(*) AS adet FROM AppProjectBudgetLines
WHERE IsDeleted = 0 GROUP BY ProjectId, Code HAVING COUNT(*) > 1;
SELECT ProjectId, SequenceNo, COUNT(*) AS adet FROM AppFundingTranches
WHERE IsDeleted = 0 GROUP BY ProjectId, SequenceNo HAVING COUNT(*) > 1;
SELECT ProjectId, RevisionNo, COUNT(*) AS adet FROM AppBudgetRevisions
WHERE IsDeleted = 0 GROUP BY ProjectId, RevisionNo HAVING COUNT(*) > 1;
```

### 2.2 Proje, görev, belge, dosya

| Kimlik | Amaç (kaynak) | Beklenen | Karar | Sıfır değilse |
|---|---|---|---|---|
| S24 | Serbest metin alanlarındaki gerçek değer kümeleri: görev türü, sprint, kolon rengi, gösterge birimi, sekme kodu, proje para birimi (02 §1) | ölçüm | KARAR K-10 (para birimi), yok (diğerleri) | Değerler yeni sözlüklere eşlenir; eşlenmeyen değer listelenir |
| S25 | Yinelenen etiket adı (indeks tekil değil, 02 §1.2) | 0 satır | yok | Etiketler birleştirilir, atamalar korunur |
| S26 | Aynı sürüm grubunda birden çok "son sürüm" işareti (04 §7) | 0 satır | yok | `IsLatest` en yüksek sürüm numarasına göre yeniden hesaplanır |
| S27 | Dosyaya işaret eden satır sayıları, tablo başına (04 §0 #2; 07 §5.7). §4'teki disk sayımının karşı tarafı | ölçüm | KARAR K-28 (prova süresi) | Fark §4'teki iki yönlü karşılaştırmayla açıklanır |
| S28 | Özeti (`ContentHash`) boş belge sürümü sayısı (07 §5.7) | ölçüm | yok | Kopyalama sırasında özet hesaplanıp yazılır |

```sql
-- S24
SELECT TaskType, COUNT(*) AS adet FROM AppTasks GROUP BY TaskType ORDER BY adet DESC;
SELECT Sprint, COUNT(*) AS adet FROM AppTasks GROUP BY Sprint ORDER BY adet DESC;
SELECT ColorClass, COUNT(*) AS adet FROM AppBoardColumns GROUP BY ColorClass ORDER BY adet DESC;
SELECT Unit, COUNT(*) AS adet FROM AppProjectIndicators GROUP BY Unit ORDER BY adet DESC;
SELECT FeatureCode, COUNT(*) AS adet FROM AppTaskFeatureAssignments GROUP BY FeatureCode ORDER BY adet DESC;
SELECT Currency, DonorCurrency, COUNT(*) AS adet FROM AppProjects GROUP BY Currency, DonorCurrency ORDER BY adet DESC;

-- S25
SELECT TenantId, Name, COUNT(*) AS adet FROM AppTags WHERE IsDeleted = 0 GROUP BY TenantId, Name HAVING COUNT(*) > 1;

-- S26
SELECT VersionGroupId, COUNT(*) AS son_surum FROM AppDocumentAttachments
WHERE IsLatest = 1 AND IsDeleted = 0 GROUP BY VersionGroupId HAVING COUNT(*) > 1;

-- S27
SELECT 'DocumentAttachments' AS tablo, COUNT(*) AS satir FROM AppDocumentAttachments WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'TaskAttachments', COUNT(*) FROM AppTaskAttachments WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'ProjectAttachments', COUNT(*) FROM AppProjectAttachments WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'GrantApplicationDocumentVersions', COUNT(*) FROM AppGrantApplicationDocumentVersions WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'GrantContractFiles', COUNT(*) FROM AppGrantContractFiles WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'GrantProgramFiles', COUNT(*) FROM AppGrantProgramFiles WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'DeliveryPackages', COUNT(*) FROM AppDeliveryPackages WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'ReportRuns', COUNT(*) FROM AppReportRuns WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'SubscriptionInvoices', COUNT(*) FROM AppSubscriptionInvoices WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'SubscriptionPayments', COUNT(*) FROM AppSubscriptionPayments WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'FeedbackAttachments', COUNT(*) FROM AppFeedbackAttachments WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'FeedbackUploads', COUNT(*) FROM AppFeedbackUploads WHERE StoredFileName IS NOT NULL
UNION ALL SELECT 'GrantApplications.Package', COUNT(*) FROM AppGrantApplications WHERE PackageStoredFileName IS NOT NULL
UNION ALL SELECT 'Grants.Poster', COUNT(*) FROM AppGrants WHERE PosterFileName IS NOT NULL
UNION ALL SELECT 'Projects.Cover', COUNT(*) FROM AppProjects WHERE CoverImageFileName IS NOT NULL
UNION ALL SELECT 'Feedbacks.Screenshot', COUNT(*) FROM AppFeedbacks WHERE ScreenshotFileName IS NOT NULL;

-- S28
SELECT IsDeleted, COUNT(*) AS toplam, SUM(CASE WHEN ContentHash IS NULL THEN 1 ELSE 0 END) AS ozetsiz
FROM AppDocumentAttachments GROUP BY IsDeleted;
```

### 2.3 Kimlik, kiracı, yetki, ayar

| Kimlik | Amaç (kaynak) | Beklenen | Karar | Sıfır değilse |
|---|---|---|---|---|
| S29 | Silinmiş ve canlı kurum sayısı (05 §7) | ölçüm | KARAR K-06 | Silinmiş kurumların verisi taşınır ve kilitlenir (öneri) |
| S30 | Çerçeve tablolarında satır var mı: harici giriş, belirteç, talep, birim, bağlı hesap, vekâlet (05 §1.1 "boş beklenir, DOĞRULANMADI"; 07 §2.4 ÖLÇ) | hepsi 0 beklenir | KARAR K-24; EK-B ÖLÇ hükümleri | Satır varsa tablo BIRAK değil TAŞI olur ve kullanımı araştırılır |
| S31 | Parola özetinin biçimi: ilk iki karaktere göre dağılım (05 §7) | tek küme | KARAR K-15 | Birden çok biçim varsa yeni doğrulayıcı hepsini tanımalı; yoksa o kullanıcılar parola sıfırlar. Kümenin hangi Identity sürümüne karşılık geldiği **TAHMİN**dir, kodla doğrulanır |
| S32 | Denetim günlüğünün en eski tarihi ve yürürlükteki saklama süresi (07 §11.6; 10 §10.2). İkinci sorgu 07'den aynen | ölçüm; ayar satırı yoksa 90 gün | KARAR K-13 | Süre yükseltilir (üst sınır 3650 gün); hukuk görüşüne kadar silme durdurulur |
| S33 | Ayar satırlarının ad ve kapsam dağılımı; menü düzenini özelleştiren kullanıcı sayısı (08 açık kalanlar; 05 §1.6) | ölçüm | KARAR K-14 | Menü düzeni sıfırlanacaksa etkilenen kullanıcı sayısı duyuru metnine girer |
| S34 | "Bir kez koştu" bayrakları (07 §9.3) | 8 ad beklenir | yok | Eksik bayrak varsa ilgili tohum yeni depoya alınmaz ya da bayrak taşınır |
| S35 | İzin ve özellik değerlerinin sağlayıcı dağılımı (05 §1.1) | ölçüm | KARAR K-16, KARAR K-19 | Eşlenmeyen izin adı raporlanır |
| S36 | Abonelik durum dağılımı; protokol ve abonelik faturası sayısı ve en büyük numara (05 §7; 07 §3.3) | ölçüm | KARAR K-28 | Yıl içi sayımdan numara üretildiği için bir satır bile eksik taşınmaz; sayaç tablosu `MAX` değerinden başlatılır |
| S37 | Bekleyen ve terk edilmiş arka plan işleri, iş adına göre (10 §10.2) | kesimde bekleyen 0 | KARAR K-28 | Kuyruk boşalmadan dondurma yapılmaz; terk edilmiş işler listelenir |
| S38 | Açılış ekranı kullanım sayacı: makro başına toplam ve tarih aralığı (08; README) | ölçüm | KARAR K-21 | Kullanılan makrolar yeni Ana Sayfa eylemlerine eşlenir |

```sql
-- S29
SELECT IsDeleted, COUNT(*) AS adet FROM AbpTenants GROUP BY IsDeleted;

-- S30
SELECT 'AbpUserLogins' AS tablo, COUNT(*) AS satir FROM AbpUserLogins
UNION ALL SELECT 'AbpUserTokens', COUNT(*) FROM AbpUserTokens
UNION ALL SELECT 'AbpUserClaims', COUNT(*) FROM AbpUserClaims
UNION ALL SELECT 'AbpRoleClaims', COUNT(*) FROM AbpRoleClaims
UNION ALL SELECT 'AbpClaimTypes', COUNT(*) FROM AbpClaimTypes
UNION ALL SELECT 'AbpOrganizationUnits', COUNT(*) FROM AbpOrganizationUnits
UNION ALL SELECT 'AbpUserOrganizationUnits', COUNT(*) FROM AbpUserOrganizationUnits
UNION ALL SELECT 'AbpOrganizationUnitRoles', COUNT(*) FROM AbpOrganizationUnitRoles
UNION ALL SELECT 'AbpLinkUsers', COUNT(*) FROM AbpLinkUsers
UNION ALL SELECT 'AbpUserDelegations', COUNT(*) FROM AbpUserDelegations;

-- S31
SELECT LEFT(PasswordHash, 2) AS onek, COUNT(*) AS adet FROM AbpUsers GROUP BY LEFT(PasswordHash, 2);

-- S32
SELECT MIN(ExecutionTime) AS en_eski, MAX(ExecutionTime) AS en_yeni, COUNT(*) AS adet FROM AbpAuditLogs;
SELECT Value FROM AbpSettings WHERE Name = 'Platform.Telemetry.RetentionDays'

-- S33
SELECT Name, ProviderName, COUNT(*) AS adet FROM AbpSettings GROUP BY Name, ProviderName ORDER BY Name;
SELECT COUNT(*) AS ozel_menu FROM AbpSettings WHERE Name = 'Platform.Shell.MenuLayout' AND Value <> '';

-- S34
SELECT Name, ProviderName, COUNT(*) AS adet FROM AbpSettings
WHERE Name LIKE 'Platform.Backfills.%' GROUP BY Name, ProviderName;

-- S35
SELECT ProviderName, COUNT(*) AS adet FROM AbpPermissionGrants GROUP BY ProviderName;
SELECT ProviderName, Name, COUNT(*) AS adet FROM AbpFeatureValues GROUP BY ProviderName, Name;

-- S36
SELECT Status, IsDeleted, COUNT(*) AS adet FROM AppTenantSubscriptions GROUP BY Status, IsDeleted;
SELECT COUNT(*) AS protokol, MAX(Number) AS son_no FROM AppServiceAgreements;
SELECT COUNT(*) AS fatura, MAX(Number) AS son_no FROM AppSubscriptionInvoices;

-- S37
SELECT JobName, IsAbandoned, COUNT(*) AS adet, MAX(TryCount) AS azami_deneme
FROM AbpBackgroundJobs GROUP BY JobName, IsAbandoned;

-- S38
SELECT MacroKey, SUM([Count]) AS toplam, MIN([Day]) AS ilk, MAX([Day]) AS son
FROM AppMacroUsageDaily GROUP BY MacroKey ORDER BY toplam DESC;
```

> S32'nin ikinci satırı 07 §11.6'daki haliyle (noktalı virgülsüz) bırakılmıştır. `Platform.Shell.MenuLayout` ayarının varsayılanı boş metindir (`DOM/Settings/PlatformSettings.cs`); satırın hiç olmaması "özelleştirilmemiş" demektir.

### 2.4 Hibe, yapay zekâ, bildirim, kişisel veri

| Kimlik | Amaç (kaynak) | Beklenen | Karar | Sıfır değilse |
|---|---|---|---|---|
| S39 | Host bildirim şablonlarında yinelenen satır (tekillik host satırında zorlanmıyor; 01 §7, 07 §3.4) | 0 satır | yok | En son düzenlenen korunur; karar insanla verilir |
| S40 | Yapay zekâ sağlayıcı kayıtları: host ve kiracı ayrımı (06 §7.1 "kiracı kayıtları taşınmaz") | kiracı satırı 0 beklenir | KARAR K-05 | Kiracı satırları listelenir; taşınmaz (06) ya da yeniden girilir |
| S41 | "Ölü", "kalkacak" ya da kullanımı belirsiz tablolarda satır var mı (06 §1.1; 04 §9.10; 01 §8; 03 §8.1). S0'ın okuma listesi | çoğu 0 beklenir | KARAR K-07, KARAR K-21, KARAR K-22 | Satır varsa EK-B'deki çelişkili hüküm ürün sahibine götürülür |
| S42 | Onaylanmamış taslak görevler ve istem başına birden çok yayımlı sürüm (06 §7.1, §7.3). Sürüm durumu `1` = Published | ikinci sorgu 0 satır | KARAR K-22 | `ActiveVersionId` hangi sürümü gösteriyorsa o korunur, diğeri arşivlenir |
| S43 | Saklama süresi kararının ölçeği: webhook günlüğü, anonim talep, form yanıtı, rıza kaydı, yapay zekâ izi (04 §7; 01 §7 #16; 06 §7.1) | ölçüm | KARAR K-13, KARAR K-27 | Hukuk görüşüne kadar hiçbiri silinmez |
| S44 | "Gönderildi" hafızasının ve okunmamış bildirimlerin taban sayıları (10 §9.1; 07 §11.1) | ölçüm | KARAR K-28 | Kesimden sonra aynı sayılar yeni sistemde eşit çıkmalı; eksikse işçiler gönderim kapalı kalır |

```sql
-- S39
SELECT [Trigger], Audience, IsEscalation, COUNT(*) AS adet FROM AppGrantNotificationTemplates
WHERE TenantId IS NULL AND IsDeleted = 0 GROUP BY [Trigger], Audience, IsEscalation HAVING COUNT(*) > 1;
SELECT Type, Variant, COUNT(*) AS adet FROM AppNotificationTemplates
WHERE TenantId IS NULL AND IsDeleted = 0 GROUP BY Type, Variant HAVING COUNT(*) > 1;

-- S40
SELECT CASE WHEN TenantId IS NULL THEN 'host' ELSE 'kiraci' END AS kapsam, IsDeleted, IsEnabled, COUNT(*) AS adet
FROM ai.AiProviderConfigs GROUP BY CASE WHEN TenantId IS NULL THEN 'host' ELSE 'kiraci' END, IsDeleted, IsEnabled;

-- S41
SELECT 'AiDraftBatches' AS tablo, COUNT(*) AS satir FROM ai.AiDraftBatches
UNION ALL SELECT 'AppDocumentRules', COUNT(*) FROM AppDocumentRules
UNION ALL SELECT 'AppDocumentRuleConditions', COUNT(*) FROM AppDocumentRuleConditions
UNION ALL SELECT 'AppDocumentRuleActions', COUNT(*) FROM AppDocumentRuleActions
UNION ALL SELECT 'AppDocumentRuleRuns', COUNT(*) FROM AppDocumentRuleRuns
UNION ALL SELECT 'AppDocumentIntegrations', COUNT(*) FROM AppDocumentIntegrations
UNION ALL SELECT 'AppEntityLinks', COUNT(*) FROM AppEntityLinks
UNION ALL SELECT 'AppDataTransferTemplates', COUNT(*) FROM AppDataTransferTemplates
UNION ALL SELECT 'AppDashboardLayouts', COUNT(*) FROM AppDashboardLayouts
UNION ALL SELECT 'AppMacroSettings', COUNT(*) FROM AppMacroSettings
UNION ALL SELECT 'AppGrantReportRules', COUNT(*) FROM AppGrantReportRules
UNION ALL SELECT 'AppGrantStageTemplates', COUNT(*) FROM AppGrantStageTemplates
UNION ALL SELECT 'AppGrantLearningEvents', COUNT(*) FROM AppGrantLearningEvents
UNION ALL SELECT 'AppIcalSubscriptions', COUNT(*) FROM AppIcalSubscriptions;

-- S42
SELECT IsApproved, IsDeleted, COUNT(*) AS adet FROM ai.AiDraftTasks GROUP BY IsApproved, IsDeleted;
SELECT PromptId, COUNT(*) AS yayimli FROM ai.AiPromptVersions WHERE Status = 1 GROUP BY PromptId HAVING COUNT(*) > 1;

-- S43
SELECT COUNT(*) AS webhook_gunlugu FROM AppWebhookDeliveryLogs;
SELECT Status, IsDeleted, COUNT(*) AS adet FROM AppGrantLeads GROUP BY Status, IsDeleted;
SELECT Status, COUNT(*) AS adet FROM AppResponses GROUP BY Status;
SELECT Type, SubjectKind, Granted, COUNT(*) AS adet FROM AppConsentRecords GROUP BY Type, SubjectKind, Granted;
SELECT COUNT(*) AS iz, MIN(PromptedAt) AS en_eski FROM ai.AiDecisionTraces;
SELECT IsActive, COUNT(*) AS cihaz FROM AppNotificationDevices GROUP BY IsActive;

-- S44
SELECT [Trigger], COUNT(*) AS adet, MAX(SentAt) AS son FROM AppGrantNotificationLogs GROUP BY [Trigger];
SELECT IsDeadlineWarningSent, COUNT(*) AS adet FROM AppTasks WHERE IsDeleted = 0 GROUP BY IsDeadlineWarningSent;
SELECT IsExpiryWarningSent, COUNT(*) AS adet FROM AppDocuments WHERE IsDeleted = 0 GROUP BY IsExpiryWarningSent;
SELECT UserId, COUNT(*) AS okunmamis FROM AppNotifications WHERE IsRead = 0 AND IsDeleted = 0 GROUP BY UserId;
```

---

## 3. Yazılacak sorgular (SQL'i raporlarda yok; uydurulmadı)

Bu maddeler raporlarda "ölçülmeli" diye geçer ama birden çok tablo birleştirmesi ya da doğrulanmamış sütun gerektirir. SQL'i yazılmamıştır; yazılırken sütun adları model anlık görüntüsünden doğrulanmalıdır.

| No | Ölçülecek | Bakılacak tablo ve sütunlar | Kaynak | Karar |
|---|---|---|---|---|
| Y1 | Para birimi hibe programından farklı proje | `AppProjects.GrantId` → `AppGrants.Currency` ile `AppProjects.Currency` | 03 §7 | KARAR K-10 |
| Y2 | Programı TRY dışı olup tutarı birimsiz yazılmış başvuru, dilim, bütçe kalemi | `AppGrantApplications.ApprovedAmount`, `AppGrantDisbursementTranches.Amount`, `AppGrantInterests.EstimatedBudget`, `AppGrantCalls.Budget` ← `AppGrantCalls.GrantId` → `AppGrants.Currency`; sözleşmesi olanlarda `AppGrantContracts.Currency` | 01 §7 #1 | KARAR K-10 |
| Y3 | `Project.TotalBudget` ile kalemlerin toplamı arasındaki fark | `AppProjects.TotalBudget` ↔ `AppProjectBudgetLines.PlannedAmount` / `ApprovedAmount` (ağaçta yalnız yaprak ya da yalnız kök toplanmalı; kural koddan teyit edilmeli) | 03 §7 | yok |
| Y4 | Saklanan türetilmiş alanların tutarlılığı | `AppInvoices.TotalAmount` ↔ `AppInvoiceItems`; `AppBudgetRevisions.TotalApprovedAmount` ↔ `AppBudgetRevisionLines`; `AppDocumentFiles.VersionCount` ve `LatestAttachmentId` ↔ `AppDocumentAttachments` | 03 §7; 04 §1.1 | yok |
| Y5 | Üç kayıtlı tahsilat adayları (bağı olmayanlar) | `AppGrantDisbursementTranches` ↔ `AppFundingTranches.SourceGrantTrancheId` ↔ `AppIncomeEntries` (`IncomeEntryId`); bağsız olanlarda tutar ve tarih yakınlığı | 01 §7 #2; 03 §7 | KARAR K-09 |
| Y6 | Alış faturası ile gider arasında tek adaylı eşleşmeler | `AppInvoices` (Direction = 1) ↔ `AppExpenses`: tutar ve ±30 gün (`A/Invoices/FinanceCrossCheck.cs:11-24` kuralı) | 07 §11.2 | KARAR K-20 |
| Y7 | Aşama eksenlerinin tutarsızlığı | `AppGrantApplications.Stage`, `CurrentStepId` → `AppGrantStageTemplateSteps`, `AppGrantDecisions.Outcome`, `AppGrantContracts.Status`, `AppProjects.Status` | 01 §1.6, §7 #5 | yok |
| Y8 | Aynı çağrıda aynı kurumun hem ilgisi hem başvurusu olup bağı kurulmamış kayıtlar | `AppGrantInterests.GrantApplicationId` boş + aynı `TenantId`, `GrantCallId` ile `AppGrantApplications` | 01 §9.1 | yok (dosya kimliği kuralı) |
| Y9 | Eski dönüştürme yolundan doğmuş projeler | `AppGrantApplications.ProjectId` dolu ama `AppGrantContracts` satırı yok ya da `Status = 0` | 01 §1.8, §7 #6 | KARAR K-10 |
| Y10 | Silinmiş kurumların kullanıcı ve veri hacmi | `AbpTenants.IsDeleted = 1` → `AbpUsers.TenantId` ve her kiracılı tabloda `TenantId` (üretici sorgu, S3 kalıbında) | 05 §7 | KARAR K-06 |
| Y11 | Abonelik ya da profil satırı olmayan kurum | `AbpTenants` ↔ `AppTenantSubscriptions.TenantId`, `AppTenantProfiles.TenantId` | 05 §7 | KARAR K-19 |
| Y12 | Paket ile kurumun özellik değerleri arasındaki sapma | `AbpFeatureValues` (ProviderName, ProviderKey) ↔ `AppPlatformPackageFeatures` ↔ `AppTenantProfiles.PackageCode` | 05 §7 | KARAR K-19 |
| Y13 | Bitiş tarihi geçtiği halde "yürürlükte" kalan protokoller | `AppServiceAgreements.Status`, `EndDate` (durum enum değeri koddan teyit edilmeli) | 05 §7 | yok |
| Y14 | Protokol özetinin yeniden hesaplanması | `AppServiceAgreements.RenderedHtml` → SQL dışı araçla özet → `ContentHash` (algoritma koddan alınmalı). **Hepsi** doğrulanır, örneklem değil | 05 §7; 07 §11.1 | KARAR K-27 |
| Y15 | Boş olmayan `ExtraProperties` sayımı, tablo başına | `ExtraProperties` taşıyan 136 kendi tablosu + 20 çerçeve tablosu (üretici sorgu) | 05 §7 | yok |
| Y16 | İki yönlü dosya karşılaştırması için ad dökümü | S27'deki 16 sütunun değerleri tek listeye; §4'teki disk dökümüyle karşılaştırılır | 04 §7 #1; 07 §5.7 | KARAR K-28 |
| Y17 | Zorunlu alanı boş kalmış sistem türündeki belgeler | `AppDocumentFiles.DocumentTypeId` → `AppDocumentTypeFields.IsRequired` ↔ `AppDocumentFieldValues` | 04 §0 #4, §7 | yok |
| Y18 | `A1_DocumentsCore` ile canlanmış olabilecek silinmiş belgeler | `AppDocumentFiles.Id = AppDocumentAttachments.VersionGroupId` olup bütün sürümleri silinmiş (`IsDeleted = 1`) canlı belge | 07 §8.2 #4 | KARAR K-12 |
| Y19 | Rıza kaydı ile form yanıtı arasında aday eşleşme | `AppConsentRecords.SourceRef` (= slug) ↔ `AppDocuments_Dynamic.Slug` ↔ `AppResponses` (zaman yakınlığı). Yalnız aday üretir, kesin bağ değildir | 04 §0 #6, §7 | KARAR K-27 |
| Y20 | Silinmiş soruya verilmiş yanıt anahtarları | `AppResponses.Answers` (JSON anahtarları blok kimliği) ↔ `AppBlocks.Id`; JSON ayrıştırma gerekir | 04 §0 #5 | yok |
| Y21 | Sahte (deneme) takvim hesapları ve çözülemeyen belirteçler | `AppExternalCalendarAccounts` (sağlayıcı ve belirteç alanları); çözme denemesi SQL dışıdır | 02 §1.3; 07 §5.6 | KARAR K-05 |
| Y22 | Rol adı değişmiş alan izinleri | `AppDocumentFieldPermissions.RoleName` ↔ `AbpRoles.Name` (kiracı başına) | 04 §7 #24 | yok |
| Y23 | Kural, eylem ve ayar metinlerine gömülü kimlikler | `AppDocumentRuleConditions.CompareValue`, `AppDocumentRuleActions.Payload`, `AiWorkflowRules.ActionPayload`, `AppDocumentIntegrations.SettingsJson` içinde GUID arama | 04 §7 #8; 06 §1.1 | yok |
| Y24 | Kayıtlı düzenlerde kaldırılan menü adı | `AbpSettings.Value` içinde `Apya.Finance.CashAccounts` (ad `Platform.Shell.MenuLayout`, `Platform.Shell.Pins`) | 03 §8.1 | KARAR K-14 |
| Y25 | Kaynak bazında taranmış bağlantı sayısı (mutabakat tabanı) | `AppGrantSourceItems` `GROUP BY SourceId, State` | 06 §7.3 | yok |
| Y26 | Kurum başına mutabakat tabanları | Her kiracılı tabloda `TenantId, IsDeleted` kırılımıyla sayım (üretici sorgu); görevde durum dağılımı ve `MAX(Number)`; gider ve gelirde `TenantId, ProjectId, Currency` ve ay kırılımıyla `SUM(Amount)`; başvuruda `TenantId × Stage`; `AppTaskTimeLogs.SecondsSpent` toplamı | 07 §11.1; 02 §7; 03 §7 | KARAR K-28 |
| Y27 | PostgreSQL'e geçişte tekillik çakışması adayları | 07 §3.4'teki tablolarda host satırı (`TenantId IS NULL`) yinelenmeleri: AiPromptCategories, AiPrompts, AiTenantSettings, AppClientErrors, AppFirmParameterValues, AppGrantBookmarks, AppMacroUsageDaily, AppGrantApplications, AppGrantRecommendations, AppFirmProfiles | 07 §3.4 | KARAR K-02 |

---

## 4. Veritabanı dışı ölçümler

Sunucuda ya da tarayıcıda, elle yapılır. Hiçbiri bir ayarı değiştirmez. Sır değerleri kaydedilmez; yalnız "var / yok".

### 4.1 Dosya envanteri

| No | Ölçüm | Nasıl | Beklenen | Karar |
|---|---|---|---|---|
| D1 | `App_Data/uploads`: dosya sayısı ve toplam boyut | Klasör özeti (alt klasör beklenmez: tek düz klasör) | S27 toplamına yakın | KARAR K-28, KARAR K-03 |
| D2 | `App_Data/feedback-uploads`: dosya sayısı ve toplam boyut | Aynı | `AppFeedbackAttachments` + `AppFeedbackUploads` satırlarına yakın | KARAR K-13 |
| D3 | SHA-256 dökümü (ad, boyut, özet) | İki klasördeki her dosya için; döküm şifreli diskte saklanır | Kopyadan sonra aynı döküm yeniden alınır ve **bire bir eşit** çıkar | KARAR K-28 |
| D4 | Satır → dosya: satırı olup dosyası olmayanlar | Y16 dökümü − D3 dökümü | 0 beklenmez: 2026-08-31'de bir yüklemede `uploads` kaybedildi (04 §1.4) | KARAR K-12 |
| D5 | Dosya → satır: dosyası olup satırı olmayanlar | D3 dökümü − Y16 dökümü | ölçüm | KARAR K-13 |
| D6 | Özeti kayıtlı satırlarda özet eşitliği | `AppDocumentAttachments.ContentHash`, `AppGrantProgramFiles.ContentHash` ↔ D3 | hepsi eşit | yok |
| D7 | Eski konumda dosya kalmış mı | `wwwroot/uploads` klasörü var mı, içinde ne var | boş beklenir | yok |
| D8 | `App_Data/DataProtection-Keys` yedekte mi | Klasörün varlığı ve dosya sayısı (içerik okunmaz) | var | KARAR K-05 |

D4 sıfır değilse: satır atılmaz; "dosya eksik" işaretiyle taşınır ve sahibine bildirilir (04 §7 #1). D5 sıfır değilse: dosyalar silinmez; sahipsiz listesi saklama kararını bekler.

### 4.2 Sunucu ve yapılandırma

| No | Ölçüm | Nasıl | Karar |
|---|---|---|---|
| D9 | Web sunucusunun saat dilimi | İşletim sistemi ayarı. Türkiye saati değilse 07 §5.2'deki bütün "yerel" kuralları değişir | KARAR K-25 |
| D10 | Uygulama havuzu geri dönüşüm ayarı | IIS: boşta kalma süresi, düzenli geri dönüşüm, başlangıç kipi (10 §6: önerilen ayarın uygulandığı DOĞRULANMADI) | KARAR K-03 |
| D11 | Barındırma kipi | Yayınlanan `web.config` içindeki `hostingModel` (10 §6: belgeler çelişiyor) | KARAR K-03 |
| D12 | Canlıda kurulu sürüm | Uygulamanın sürüm bilgisi ve S1; proje kayıtlarındaki hedef `552409ce` DOĞRULANMADI | KARAR K-04 |
| D13 | SQL Server sürümü ve collation | S2 | KARAR K-02 |
| D14 | En eski denetim günlüğü tarihi | S32, S12 | KARAR K-13 |
| D15 | Dönemsel işçilerin günlükteki son izi | `Logs/logs.txt` (dönmüyor; boyutu da not edilir). 24 saatlik işçiler gerçekten koşuyor mu | KARAR K-03 |
| D16 | E-posta gerçekten gidiyor mu | Deneme alıcısına tek ileti; SMTP ayarının varlığı | KARAR K-28 |
| D17 | Sağlık uçları | `/health/live`, `/health/ready` yanıtı (10 §6: her koşulda 200 dönüyor) | yok |
| D18 | Yedekten geri yükleme kanıtı | Son yedek ayrı sunucuya yüklenir, S0 koşulur; süre ölçülür | KARAR K-28 |
| D19 | Toplu yüklemedeki kilitlenmenin kök nedeni | SQL Server deadlock grafiği (07 §11.6: DOĞRULANMADI) | yok |

**Yapılandırma anahtarlarının varlığı** (değer yazılmaz; her biri için "var / boş / yok"):

| Anahtar | Neden bakılır |
|---|---|
| `Database:Provider`, `ConnectionStrings:Default`, `ConnectionStrings:SqlServer`, `ConnectionStrings:PostgreSql` | Canlı kaynağın hangi motor olduğu sunucuda teyit edilir |
| `StringEncryption:DefaultPassPhrase` | Şifreli sütunlar bununla çözülür. Elimizde değilse şifreli satırlar yeniden girilir (KARAR K-05) |
| `App:SelfUrl` | Bildirim ve e-posta bağlantılarının kökü |
| `OpenIddict:Applications:*`, `OpenIddict:CertificatePassword`; dosya `openiddict.pfx` | Yeniden üretilecek; yalnız varlığı |
| `Settings:Abp.Mailing.*` | SMTP; yeni sistemde ortam değişkenine alınır |
| `WebPush:PublicKey`, `WebPush:Subject`, `WebPush:PrivateKey` | Anahtar çifti değişirse kayıtlı cihazların hepsi düşer |
| `Calendars:Google:ClientId`, `Calendars:Google:ClientSecret`, `Calendars:Outlook:ClientId`, `Calendars:Outlook:ClientSecret` | Geri dönüş adresi `/Calendars/Callback` sağlayıcıda kayıtlı |
| `OpenAI:ApiKey`, `OpenAI:Model` | Yapay zekâ çağrıları |
| `Platform:Performance:TenantRateLimitPerMinute` | Hız sınırı |
| `Serilog:Elasticsearch:Uri` | Günlük hedefi |
| Dosyalar: `appsettings.secrets.json`, `App_Data/uploads`, `App_Data/feedback-uploads`, `App_Data/DataProtection-Keys`, `Logs` | Yedek kapsamında mı |

### 4.3 Tarayıcı ve istemci

| No | Ölçüm | Nasıl | Karar |
|---|---|---|---|
| D20 | Çevrimdışı masraf kuyruğu | Sunucudan **görülemez**: kuyruk tarayıcının yerel deposundadır (`JS/` altında `offlineQueue.js`; 03 §7). Kesimden önce kullanıcılara "bekleyen masrafını gönder" duyurusu yapılır; kesimden sonra eski kuyruk yeni sisteme gönderilemez | KARAR K-28 |
| D21 | Eski service worker ve manifest | `/sw.js` ve manifest adresi bugün ne dönüyor; önbelleğin başka kullanıcıya görünmesi (08: DOĞRULANMADI) | KARAR K-23 |
| D22 | Gerçek sayfa yükleme süreleri | Ana ekranlar için tarayıcı ölçümü (08: ölçülmedi) | yok (PERFORMANCE_OPTIMIZATION taban çizgisi) |
| D23 | Çeviri dosyasının istemciye tam inip inmediği | Ağ sekmesinde boyut (08: DOĞRULANMADI) | yok |
| D24 | iCal bağlantısı kiracı kullanıcısında çalışıyor mu | `/ical/u/{token}.ics` denemesi (10 §9.3: olası hata, DOĞRULANMADI) | yok |
| D25 | Kayıtlı taslaklar | Proje oluşturma penceresi taslağı tarayıcının yerel deposundadır (02); taşınmaz, duyurulur | KARAR K-28 |

---

## 5. Sonuç tablosu şablonu

Her ölçüm için bir satır doldurulur. "Kopya" sütununa yedeğin alındığı tarih ve geri yüklendiği sunucu yazılır; canlıda koşulan sorgu olmamalıdır. Sonuç sütununa kişisel veri yazılmaz: sayı, "0 satır" ya da ek dosyanın adı yazılır.

| Kimlik | Tarih | Kopya | Sonuç | Karar |
|---|---|---|---|---|
| S0 | | | | |
| S1 | | | | |
| S2 | | | | |
| S3 | | | | |
| S4 | | | | |
| S5 | | | | |
| S6 | | | | |
| S7 | | | | |
| S8 | | | | |
| S9 | | | | |
| S10 | | | | |
| S11 | | | | |
| S12 | | | | |
| S13 | | | | |
| S14 | | | | |
| S15 | | | | |
| S16 | | | | |
| S17 | | | | |
| S18 | | | | |
| S19 | | | | |
| S20 | | | | |
| S21 | | | | |
| S22 | | | | |
| S23 | | | | |
| S24 | | | | |
| S25 | | | | |
| S26 | | | | |
| S27 | | | | |
| S28 | | | | |
| S29 | | | | |
| S30 | | | | |
| S31 | | | | |
| S32 | | | | |
| S33 | | | | |
| S34 | | | | |
| S35 | | | | |
| S36 | | | | |
| S37 | | | | |
| S38 | | | | |
| S39 | | | | |
| S40 | | | | |
| S41 | | | | |
| S42 | | | | |
| S43 | | | | |
| S44 | | | | |
| Y1–Y27 | | | | |
| D1–D25 | | | | |

**Kapanış ölçütü:** S3, S4, S5, S7, S13–S15, S17 için sonuç 0 ya da her satır için yazılı karar; S6 ve S18 için insan onaylı satır listesi; D3 dökümü kopyadan sonra bire bir eşit. Bunlar olmadan G0 kapanmış sayılmaz.
