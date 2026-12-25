# EK-B · 227 tablonun taşıma hükmü

> **Durum:** taslak · **Tarih:** 2026-12-24 · Sözlük ve karar sicili: [README.md](README.md)
> **Kaynak:** 07 veritabanı denetimi (§2.2, §2.4, §3, §5.6–§5.7, §8.2, §9, §11) ve 01–06, 08, 10 denetimlerinin veri taşıma riskleri. Ölçüm sorguları: [EK-C](EK-C_OLCUM_SORGULARI.md).

## 1. Giriş

### 1.1 Toplamlar

| Küme | Tablo |
|---|---|
| Kendi `App*` | 178 |
| Kendi `Ai*` | 14 |
| **Kendi toplam** | **192** |
| ABP + OpenIddict | 35 |
| **Genel toplam** | **227** |

Sayılar SQL Server model anlık görüntüsünden bu ek için yeniden sayıldı ve 07 ile aynı çıktı (178 + 14 + 31 + 4). `__EFMigrationsHistory` modele dahil değildir. Canlıdaki satır sayıları **ölçülmedi** (EK-C S0).

### 1.2 Hüküm tanımları

| Hüküm | Anlamı |
|---|---|
| **TAŞI** | Satırlar ve kimlikler aynen geçer. Yalnız motorun gerektirdiği tür dönüşümü yapılır |
| **DÖNÜŞTÜR** | Satırlar geçer ama biçim ya da model değişir (şifre, saat, birleştirme, ad eşlemesi). Kural yazılıdır |
| **ARŞİVLE** | Canlı modele girmez; salt okunur arşivde tutulur. Satır sayısı ve toplamlar arşivde doğrulanır |
| **YENİDEN ÜRET** | Taşınmaz; koddan ya da yapılandırmadan yeniden yazılır |
| **BIRAK** | Taşınmaz ve arşivlenmez (geçici veri) |
| **ÖLÇ** | Hüküm satır sayısına bağlı; önce ölçülür (EK-C S30, S11) |

### 1.3 Hüküm dağılımı

| Küme | TAŞI | DÖNÜŞTÜR | ARŞİVLE | BIRAK | YENİDEN ÜRET | ÖLÇ | ÖLÇ → BIRAK | Toplam |
|---|---|---|---|---|---|---|---|---|
| Kendi tabloları (07 §2.2) | 154 | 19 | 15 | 4 | — | — | — | 192 |
| ABP + OpenIddict (07 §2.4) | 6 | 6 | 3 | 5 | 7 | 4 | 4 | 35 |

Bu ekin kendi sayımı §13'tedir.

### 1.4 Sütunlar ve kurallar

- **MT:** `✓` = `IMultiTenant` (küresel süzgeç çalışır) · `sütun` = `TenantId` var ama süzülmez (§3) · `hayır` = `TenantId` yok.
- **SD:** `✓` = yumuşak silme (`IsDeleted`); `—` = kalıcı silme. KARAR K-12 önerisi: çöp kutusundaki satırlar da taşınır.
- **Tablo, Varlık, MT, SD, Hüküm** sütunları 07 §2.2'den **aynen** alınmıştır. Alan raporu farklı bir şey söylüyorsa hüküm değiştirilmemiş, not sütununda **ÇELİŞKİ** diye işaretlenmiştir (toplu liste §14).
- **Dönüşüm kuralı ya da not** ve **Doğrulama ölçütü** alan raporlarından derlenmiştir. `S`, `Y`, `D` ile başlayan kimlikler EK-C'deki ölçümlerdir.
- Çıplak `K-05` gibi kimlikler bu belgede kullanılmaz; kararlar **KARAR K-nn** diye yazılır.
- Ortak kurallar her satırda yinelenmez: bütün GUID'ler aynen korunur; enum'lar sayı olarak saklanır ve sayılar korunur; `CreatorId`, `LastModifierId`, `DeleterId`, `TenantId` için hiçbir tabloda FK yoktur; olay anı sütunları (`CreationTime` vb.) sunucunun yerel saatidir ve KARAR K-25 ölçülmeden kaydırılmaz; takvim günü sütunlarına saat dilimi dönüşümü **uygulanmaz**.

### 1.5 "Veri olayı" sütunu nasıl türetildi

Bu ek, [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) ile aynı anda yazıldı. Sütun README §3'teki dört hamleden **türetilmiştir (HEDEF)**; ayrışma olursa plandaki atama (§8.2, §9) geçerlidir.

| Yazım | Anlamı |
|---|---|
| (hepsi) | G0'da ölçülür; G1'de yerinde kalır (aynı şema, aynı veritabanı) |
| `G0 ölçüm` / `G0 döküm` | Hükmü ya da kuralı G0'daki ölçüme bağlı; ya da kaynakta önce döküm alınmalı |
| `G1 şifre` | G1'de şifreli sütun yeni biçime çevrilir (README: "şifreli alanlar yeni biçime çevrilir") |
| `G2` | G2'de fiziksel kopyalanır |
| `G2 saat` | Kopyada saat sınıfı kuralı uygulanır (PostgreSQL'e geçilirse; KARAR K-02, KARAR K-25) |
| `G2 dosya` | Satırla birlikte işaret ettiği dosya da kopyalanır ve özeti doğrulanır |
| `G2 (+arşiv)` | Kopyalanır ve arşive ayrılır. Arşive alma anı (G2 mi, G3 daraltması mı) raporlarda yazılı değildir: **DOĞRULANMADI**, plan belirler |
| `G3 · <dilim>` | Modeli Hamle 3'te o dilimde değişir. Dilim **adı** yazılmıştır; `G3.x` numarasını plan verir |
| `kopyalanmaz` | BIRAK: yeni veritabanına alınmaz |
| `→ karar` | Akıbeti açık karara bağlı |

---

## 2. Kendi tabloları (192)

Sıra 07 §2.2'deki alan sırasıdır.

### 2.1 Protokoller (Agreements)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppServiceAgreements | ServiceAgreement | sütun | — | **TAŞI** | Host'un kurum hakkındaki kaydı: `TenantId` süzülmez (§3). Hukuki kanıt: `RenderedHtml` ve `ContentHash` bayt bayt aynen; **hepsi** doğrulanır. `Number` tekil ve yıl içi sayımdan üretilir: tek satır eksik kalırsa sonraki numara çakışır → sayaç tablosu. `RegistrationRequestId` FK'siz. Bitişi geçen sözleşme `Active` kalıyor (05). | `ContentHash` yeniden hesaplanıp karşılaştırılır; sayı ve `MAX(Number)` (S36) | G2 |

### 2.2 Yapay zekâ (Ai)

> **Şema:** Bu 14 tablo varsayılan şemada değil, **`ai`** şemasındadır (`AiPlatformConsts.DbSchema`; yerel SQL Server'da ölçüldü 2026-12-25). Kopyalama, sayım ve mutabakat araçları tabloyu **şema + ad** ile tanımalıdır; yalnız ada bakan araç bu 14 tabloyu ya bulamaz ya da atlar.

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AiDecisionTraces | AiDecisionTrace | hayır | — | **ARŞİVLE** | **ÇELİŞKİ:** 07 ARŞİVLE · 06 §7.1 "metinler taşınmaz" · KARAR K-13 hukuk görüşüne kadar silinmez. `SystemPrompt`, `UserMessage`, `Response` kişisel veri içerebilir; `AiTraceRetention` işçisi metni boşaltır (`Platform.Ai.TraceRetentionDays`, varsayılan 90). `TenantId` yok (AiRequests üzerinden). Saatler `datetimeoffset`. | Sayı ve en eski tarih (S43) | G2 (+arşiv) |
| AiRequests | AiRequest | ✓ | ✓ | **ARŞİVLE** | 06: özeti isteğe bağlı salt okunur arşiv. `CorrelationId` FK'siz. Aylık kota sayacı burada değil, AiTenantSettings'te. | Kurum başına sayı ve `TokensUsed` toplamı | G2 (+arşiv) |
| AiFormBindings | AiFormBinding | ✓ | ✓ | **TAŞI** | `DocumentId` (form), `PromptId`, `PinnedVersionId` FK'siz. 06: bağlama form ayarına birleşir. | Form başına bağ sayısı | G2 → G3 · Form |
| AiDraftBatches | DraftBatch | ✓ | ✓ | **TAŞI** | **ÇELİŞKİ:** 07 TAŞI · 06 §7.1 "taşıma (ölü tablo)": üretim kodunda yazan yer yok. Satır sayısı 0 çıkarsa BIRAK önerilir; karar ürün sahibinde. | S41: 0 satır beklenir | G0 ölçüm → G2 |
| AiDraftTasks | DraftTaskItem | ✓ | ✓ | **TAŞI** | Gerçek grup anahtarı `ImportBatchId`; `DraftBatchId` hep boş. `ProjectId` FK'siz. `EstimatedHours` float. 06: onaysız taslaklar isteğe bağlı taşınır. | Onay durumuna göre sayı (S42) | G2 |
| AiEvaluationResults | AiEvaluationResult | hayır | — | **TAŞI** | `TenantId` yok (üst kayıttan). `RawJson` ayrıştırılabilir olmalı. | Değerlendirme başına 1 sonuç; JSON ayrıştırma hatası 0 | G2 |
| AiEvaluations | AiEvaluation | ✓ | ✓ | **TAŞI** | `DocumentId`, `ResponseId`, `PromptId`, `PromptVersionId`, `AiRequestId` FK'siz. Puanlar gerekirse yeniden üretilebilir (06). | Form başına sayı ve durum dağılımı | G2 |
| AiPromptCategories | PromptCategory | ✓ | ✓ | **TAŞI** | `ParentId` FK'siz. Host satırında (kiracı, kod) tekilliği korunmaz. 06: kategori ekranı kalkar. | Sayı; host'ta yinelenen kod 0 (Y27) | G2 → G3 · Yapay zekâ |
| AiPrompts | Prompt | ✓ | ✓ | **TAŞI** | `ActiveVersionId`, `CategoryId` FK'siz. Host satırında tekillik korunmaz. | İstem başına en çok bir yayımlı sürüm ve `ActiveVersionId` onu gösterir (S42) | G2 |
| AiPromptVersions | PromptVersion | hayır | — | **TAŞI** | `TenantId` yok. (PromptId, VersionNo) tekil. Durum: 0 taslak, 1 yayımlı, 2 arşiv. | İstem başına sürüm sayısı | G2 |
| AiProviderConfigs | AiProviderConfig | ✓ | ✓ | **DÖNÜŞTÜR** | **Şifreli:** `ApiKey` çift yönlü (KARAR K-05). **ÇELİŞKİ:** 07 DÖNÜŞTÜR (öneri: yeniden girilsin) · 06 §7.1 kiracı kayıtları "taşıma, sil" (çalışma yalnız host kaydını okur). | Deneme çağrısı başarılı; host/kiracı sayısı (S40) | G1 şifre → G2 |
| AiTenantSettings | TenantAiSettings | ✓ | ✓ | **DÖNÜŞTÜR** | `QuotaPeriodStart` **UTC** yazılır: etiketle, kaydırma. `TenantId` tekil; host satırında korunmaz. Aylık sayaç kesim anındaki değeriyle taşınır. | Kurum başına 1 satır; kota ve kullanılan eşit | G2 saat |
| AiWorkflowRules | AiWorkflowRule | hayır | — | **TAŞI** | `TenantId` yok. `ActionPayload` içinde kullanıcı kimliği ya da web adresi gömülü (çok biçimli; Y23). | Akış başına kural sayısı | G2 → G3 · Form |
| AiWorkflows | AiWorkflow | ✓ | ✓ | **TAŞI** | `DocumentId`, `PromptId` FK'siz. 06: form ayarına birleşir. | Satır sayısı | G2 → G3 · Form |

### 2.3 Varlık bağları (AssetRelations)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppEntityLinks | EntityLink | ✓ | — | **DÖNÜŞTÜR** | Çok biçimli bağ: `SourceEntityName`, `TargetEntityName` metin sınıf adı → eşleme sözlüğü. **ÇELİŞKİ:** 07 DÖNÜŞTÜR · 04: Web katmanında çağıran bulunamadı. Satır yoksa dönüşüm işi düşer. | Ad kümeleri ve sayı (S12, S41) | G0 ölçüm → G3 · Belge |

### 2.4 Abonelik faturalama (Billing)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppSubscriptionInvoices | SubscriptionInvoice | sütun | — | **TAŞI** | Host kaydı: `TenantId` süzülmez (§3). `Number` tekil, yıl içi sayımdan. `StoredFileName` dosya. `AgreementId` FK'siz. KDV ve toplam saklanmıyor: taşımada dondurulmalı (05). | Sayı, `NetAmount` toplamı, `MAX(Number)`; dosya var | G2 dosya |
| AppSubscriptionPayments | SubscriptionPayment | hayır | ✓ | **TAŞI** | `TenantId` yok (fatura üzerinden). `StoredFileName` (dekont). `ConfirmedBy` FK'siz. | Fatura başına ödeme toplamı; dosya var | G2 dosya |

### 2.5 Takvim (Calendars)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppCalendarFeedTokens | CalendarFeedToken | ✓ | — | **DÖNÜŞTÜR** | **Şifreli:** `TokenProtected` çift yönlü; `TokenHash` tek yönlü ve aynen. Özet taşınırsa mevcut abonelik çalışır; `/ical/u/{token}.ics` adresi değişmez. `UserId` FK'siz. | Örnek iCal adresi aynı içeriği döner | G1 şifre → G2 |
| AppCalendarSyncLogEntries | CalendarSyncLogEntry | ✓ | — | **BIRAK** | Geçici günlük; `ExternalCalendarAccountId` FK'siz. | — | kopyalanmaz |
| AppCalendarSyncMappings | CalendarSyncMapping | hayır | ✓ | **TAŞI** | `TenantId` **yok**; `TaskId`, `ExternalCalendarAccountId` FK'siz. Taşınmazsa dış takvimde çift etkinlik oluşur. `ExternalEventId` sınırsız metin. | Eşitleme dış takvimde çift etkinlik üretmez | G2 |
| AppExternalCalendarAccounts | ExternalCalendarAccount | ✓ | ✓ | **DÖNÜŞTÜR** | **Şifreli:** `AccessToken`, `RefreshToken` (eski kayıt düz metin olabilir; çözme hatası yutuluyor). Belirteç bitişi **UTC**. `SyncProjectIds` CSV GUID, `SyncSources` CSV sayı. Çözülemeyen hesap için "takvimi yeniden bağla" (KARAR K-05). Deneme hesapları Y21. | Çözülen hesap sayısı + listelenen = satır sayısı | G1 şifre → G2 saat |
| AppIcalSubscriptions | IcalSubscription | ✓ | ✓ | **TAŞI** | `Url` düz metin; gizli iCal adresi içerebilir. `UserId` FK'siz. | Kullanıcı başına sayı | G2 |

### 2.6 Kasa (CashAccounts) — kaldırılan modül

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppCashAccounts | CashAccount | ✓ | ✓ | **ARŞİVLE** | Kaldırılan modül (KARAR K-07: `arsiv` şeması, salt okunur). `Iban` düz metin. Canlıda satır var mı DOĞRULANMADI. | Satır sayısı ve açılış bakiyesi toplamı arşivde (S11) | G2 (+arşiv) |

### 2.7 Kasa hareketleri (CashMovements) — kaldırılan modül

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppCashMovements | CashMovement | ✓ | ✓ | **ARŞİVLE** | Kaldırılan modül. `ReferenceId` çok biçimli ve FK'siz. `CalendarSourceType.CashMovement = 6` değeri yeniden kullanılmaz. | Satır sayısı ve tutar toplamı arşivde (S11) | G2 (+arşiv) |

### 2.8 Rıza kayıtları (Consents)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppConsentRecords | ConsentRecord | ✓ | — | **TAŞI** | Hukuki kanıt; yalnız eklenir, bire bir taşınır. `SubjectId` metin (çok biçimli); `SourceRef` = form slug'ı, yanıta bağ yok (Y19 yalnız aday üretir). `IpAddress`, `UserAgent` kişisel veri. | Tür × özne × onay dağılımı eşit (S43); son `AiTransfer` ve `AiTraining` kaydı eşit | G2 |

### 2.9 Cari defter (CustomerLedger) — kaldırılan modül

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppCustomerLedgerEntries | CustomerLedgerEntry | ✓ | ✓ | **ARŞİVLE** | Kaldırılan modül. `ReferenceId` çok biçimli; `ProjectId` FK'siz. | Satır sayısı ve toplam arşivde (S11) | G2 (+arşiv) |

### 2.10 Cariler (Customers)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppCustomers | Customer | ✓ | ✓ | **DÖNÜŞTÜR** | **ÇELİŞKİ (söz farkı):** 07 DÖNÜŞTÜR · 03 §8.1 "TAŞI (sadeleştirilmiş)". Ekranı kalktı, adı hâlâ okunuyor. Önce fatura, gider, gelir ve projeye "karşı taraf adı + vergi no" metni yazılır, sonra tablo arşivlenir. | `CustomerId` dolu kayıt sayısı (S11) = karşı taraf metni yazılan kayıt sayısı | G2 → G3 · Finans |

### 2.11 Pano düzeni (Dashboard)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppDashboardLayouts | DashboardLayout | ✓ | — | **TAŞI** | **ÇELİŞKİ:** 07 TAŞI · 08 "kalan kartlar için taşı" · NEW_INFORMATION_ARCHITECTURE §7 ve §12 "taşınmaz, kalkar". `CardsJson`; `UserId` FK'siz. | Satır sayısı (S41); karardan sonra | G2 → karar |

### 2.12 Veri aktarımı (DataTransfers)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppDataTransferRuns | DataTransferRun | ✓ | — | **ARŞİVLE** | Yalnız iz. `TemplateId` FK'siz. | Satır sayısı | G2 (+arşiv) |
| AppDataTransferTemplates | DataTransferTemplate | ✓ | ✓ | **TAŞI** | `DefinitionJson`. Sistem şablonu host satırıdır. Kullanımı ölçülmeden karar verilmemeli (04). | Şablon sayısı (S41); JSON ayrıştırılır | G2 |
| AppDataTransferTemplateVersions | DataTransferTemplateVersion | ✓ | — | **TAŞI** | `DefinitionJson`. | Şablon başına sürüm sayısı | G2 |

### 2.13 Belgeler (Documents)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppComplianceAssignments | ComplianceAssignment | ✓ | ✓ | **TAŞI** | `PackageId` FK'siz. `PeriodCode` boş olabilen tekil anahtar parçası (PG'de fark). | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppComplianceItemStates | ComplianceItemState | ✓ | ✓ | **TAŞI** | `DocumentFileId`, `RequirementId`, `WorkStepId` FK'siz; boş olabilen anahtar parçaları. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppCompliancePackages | CompliancePackage | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): sabit kimlikli sistem paketleri host satırı. Süzgeçli tekil; PG'de NULL farkı. | Paket sayısı; sistem kimlikleri aynı | G2 |
| AppComplianceRequirements | ComplianceRequirement | ✓ | ✓ | **TAŞI** | `SourceEntityId` çok biçimli (görev) ve FK'siz; `DocumentTypeId` SetNull. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDeliveryPackageItems | DeliveryPackageItem | ✓ | ✓ | **TAŞI** | `DocumentFileId` FK'siz; `AnnexNumber` "EK-n" metni aynen. | Paket başına kalem sayısı | G2 |
| AppDeliveryPackages | DeliveryPackage | ✓ | ✓ | **TAŞI** | `StoredFileName` dosya (üretilmiş paket; fiziksel dosya hiç silinmez). `Formats` bayrak (1/2/4). `ReportTemplateId` FK'siz. `Sent` durumuna geçiren çağrı yok. | Sayı; dosya var | G2 dosya |
| AppDocumentAccessLogs | DocumentAccessLog | ✓ | — | **ARŞİVLE** | KVKK erişim izi. `AttachmentId`, `DocumentFileId`, `DocumentId` FK'siz. Saklama KARAR K-13. | Sayı | G2 (+arşiv) |
| AppDocumentAttachments | DocumentAttachment | ✓ | ✓ | **TAŞI** | **Dosya:** `StoredFileName`; `ContentHash` boş olabilir (S28). Hiç FK yok (`DocumentFileId`, `DocumentId`, `VersionGroupId`). Geri yükleme eski sürümleri canlandırır, `IsLatest` yeniden hesaplanmaz (S26). `FileName` sınırsız (S10). Dosyası olmayan satır atılmaz, "dosya eksik" işaretiyle taşınır. | Satır = dosya; SHA-256 eşit; S5 `ek-belge` = 0 | G2 dosya → G3 · Dosya |
| AppDocumentExpenseMatches | DocumentExpenseMatch | ✓ | ✓ | **TAŞI** | `DocumentFileId`, `ExpenseId` FK'siz; süzgeçli tekil. 07 §11.2: üç bağ tablosu tek tabloya indirilebilir (zorunlu değil). | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentFieldPermissions | DocumentFieldPermission | ✓ | ✓ | **TAŞI** | `RoleName` **metin**: rol adı değişirse kopar (Y22). `FieldId` FK'siz ve boş olabilen anahtar parçası. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentFieldValues | DocumentFieldValue | ✓ | ✓ | **TAŞI** | `ValueNumber` birimsiz (para birimi yok). Sistem türlerinde alanlar hiç kaydedilmemiş olabilir (04 §0 #4; Y17). | Belge başına değer sayısı | G2 |
| AppDocumentFiles | DocumentFile | ✓ | ✓ | **TAŞI** | `Id` = `VersionGroupId` (migration `A1_DocumentsCore`; silinmiş belge canlanmış olabilir, Y18). `LatestAttachmentId`, `FinalizedByUserId` FK'siz; `VersionCount` türetilmiş. `Amount` + `Currency`. `ExpiryDate` ve `RetentionUntil` iki ayrı süre alanı. `Expired` durumu otomatik verilmiyor. | Kurum başına sayı; durum dağılımı; `VersionCount` = sürüm satırı | G2 → G3 · Dosya |
| AppDocumentFileTags | DocumentFileTag | hayır | ✓ | **TAŞI** | `TenantId` **yok**; yumuşak silme var. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentIncomeLinks | DocumentIncomeLink | ✓ | — | **TAŞI** | FK'siz; sert silme. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentIntegrations | DocumentIntegration | ✓ | ✓ | **TAŞI** | **ÇELİŞKİ:** 07 TAŞI · 04 §9.10 ve mimari belge §9.3: kaldırma adayı (çalışan eşitleme yok), arşive. `SettingsJson`. | Satır sayısı (S41) | G0 ölçüm → G2 |
| AppDocumentInvoiceLinks | DocumentInvoiceLink | ✓ | — | **TAŞI** | FK'siz; sert silme. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentRuleActions | DocumentRuleAction | ✓ | ✓ | **TAŞI** | Kural motoru (bkz. AppDocumentRules). `Payload` metninde GUID, enum sayısı ve tarih gömülü (Y23). | Satır sayısı (S41) | G0 ölçüm → G2 |
| AppDocumentRuleConditions | DocumentRuleCondition | ✓ | ✓ | **TAŞI** | Kural motoru. `CompareValue` metninde gömülü kimlik (Y23). | Satır sayısı (S41) | G0 ölçüm → G2 |
| AppDocumentRuleRuns | DocumentRuleRun | ✓ | — | **ARŞİVLE** | Çalışma günlüğü. `RuleId` FK'siz. | Sayı | G2 (+arşiv) |
| AppDocumentRules | DocumentRule | ✓ | ✓ | **TAŞI** | **ÇELİŞKİ:** 07 TAŞI · 04 §9.10 ve mimari belge §9.3: kural motoru kalkar, tanımlar arşive. Karar satır sayısı ölçülünce verilir. | Satır sayısı (S41) | G0 ölçüm → G2 |
| AppDocuments | Document | ✓ | ✓ | **TAŞI** | Adı yanıltıcı: **klasör**. `ParentDocumentId` kendine Restrict; `ProjectId` SetNull. `Content` wiki kalıntısı. `IsExpiryWarningSent` "gönderildi" hafızası (§9). Yeni ad önerisi `Folders`. | Kurum başına klasör sayısı; ağaç bütün (üstü olmayan 0) | G2 → G3 · Belge |
| AppDocumentSuggestionDismissals | DocumentSuggestionDismissal | ✓ | — | **TAŞI** | Anahtar metin; belgeyle Cascade. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentTags | DocumentTag | ✓ | ✓ | **TAŞI** | Süzgeçli tekil; PG'de NULL farkı. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppDocumentTypeFields | DocumentTypeField | ✓ | ✓ | **TAŞI** | Host satırı. `OptionsJson`; (tür, anahtar) tekil. | Tür başına alan sayısı | G2 |
| AppDocumentTypes | DocumentType | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): sistem türleri sabit GUID `a1000000-…`, host satırı. Kiracıda tür adı "—" görünüyor ve alanlar kaydedilmiyor (04 §0 #4). (TenantId, Code) tekil; PG'de NULL farkı. Saklama süresi (ay) burada. | Tür sayısı; sistem türü kimlikleri aynı | G2 |
| AppExternalShareAccessLogs | ExternalShareAccessLog | ✓ | — | **ARŞİVLE** | `IpHash` tuzsuz SHA-256 (geri çözülebilir; kişisel veri). Saklama KARAR K-13. | Sayı | G2 (+arşiv) |
| AppExternalShareLinks | ExternalShareLink | ✓ | ✓ | **TAŞI** | **Özet:** `TokenHash` SHA-256; aynen ve aynı algoritma. Çok biçimli hedef: `TargetType` 1 teslim paketi, 2 rapor, 3 belge + `TargetId`. `/Share/{token}` adresi değişmez. | Örnek bağlantı açılır; etkin, iptal ve süresi dolmuş sayıları eşit | G2 |
| AppReportRuns | ReportRun | ✓ | ✓ | **TAŞI** | `StoredFileName` dosya. Hiç FK yok (`DeliveryPackageId`, `ProjectId`, `ReportTemplateId`). | Sayı; dosya var | G2 dosya |
| AppReportSchedules | ReportSchedule | ✓ | ✓ | **TAŞI** | `NextRunAt`, `LastRunAt` "gönderildi" hafızası (§9): taşınmazsa zamanlı raporlar yeniden gider. Saat sınıfı: olay anı (yerel). | Etkin zamanlama sayısı; sonraki koşu eşit | G2 saat |
| AppReportSections | ReportSection | ✓ | ✓ | **TAŞI** | (şablon, bölüm anahtarı) tekil. | Kurum başına satır sayısı (silinmişler ayrı) | G2 |
| AppReportSubscribers | ReportSubscriber | ✓ | ✓ | **TAŞI** | E-posta kişisel veri. `UserId` FK'siz. | Zamanlama başına abone sayısı | G2 |
| AppReportTemplates | ReportTemplate | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): sabit kimlik. | Şablon sayısı; kimlikler aynı | G2 |

### 2.14 Formlar ve webhook (DynamicAssets)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppBlocks | AppBlock | hayır | — | **TAŞI** | `TenantId` yok. `Id` **aynen**: yanıt JSON'u blok kimliğiyle anahtarlı. `Content`, `Settings`, `AgentContext` JSON metin. Fiziksel silinir. KARAR K-26: dosya ve imza alan türleri gerçek değil. | Form başına blok sayısı; kimlik kümesi eşit | G2 |
| AppDocuments_Dynamic | AppDocument | ✓ | ✓ | **DÖNÜŞTÜR** | Form. `Slug` **değişmez** (`/f/{slug}`); kiracıda tekil, host için ayrı indeks. `PublishedAt` **UTC**. `PublishSettingsJson`, `ThemeJson`. `ResponseCount` türetilmiş. `CategoryId`, `ParentTemplateId` FK'siz. Yeni ad önerisi `Forms`. | Örneklem form aynı yanıtı gösterir; genel bağlantı açılır; slug kümesi eşit | G2 saat → G3 · Form |
| AppFormCategories | FormCategory | ✓ | ✓ | **TAŞI** | Ad tekil değil. | Satır sayısı | G2 |
| AppResponseComments | ResponseComment | hayır | — | **TAŞI** | `TenantId` yok. | Yanıt başına yorum sayısı | G2 |
| AppResponses | AppResponse | ✓ | — | **TAŞI** | Yumuşak silme yok. `Answers` JSON (anahtar = blok GUID'i), `TagsJson`, `RespondentMetaJson`. `DocumentId`, `RespondentId`, `TaskId`, `TaskShareLinkId` FK'siz. Dosya alanında yalnız dosya adı var, dosya yok. Anonim yanıtların saklanması KARAR K-13. | Form başına yanıt sayısı = `ResponseCount`; JSON ayrıştırılır | G2 |
| AppWebhookDeliveryLogs | WebhookDeliveryLog | hayır | — | **BIRAK** | **ÇELİŞKİ:** 07 BIRAK · 04: yalnız sonuç tutulsun, gövde için kullanıcı kararı · KARAR K-13: hukuk görüşüne kadar hiçbir şey silinmez. `Payload` yanıtın tam kopyası (süresiz kişisel veri); `TenantId` yok; `SubscriptionId` FK'siz. | Satır sayısı (S43) | kopyalanmaz (KARAR K-13'e bağlı) |
| AppWebhookSubscriptions | WebhookSubscription | ✓ | ✓ | **DÖNÜŞTÜR** | `Secret` **ŞÜPHE: düz metin** → taşırken şifrele. `DocumentId` FK'siz. Ekranı Ayarlar › Bağlantılar'a gider. | Etkin abonelik sayısı; deneme gönderimi | G1 şifre → G2 |

### 2.15 Kurlar (ExchangeRates)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppExchangeRates | ExchangeRate | ✓ | ✓ | **TAŞI** | Aynı TCMB verisi her kiracıya kopyalanmış (`Source` 0 elle, 1 TCMB). KARAR K-11: kurlar platform verisi olur. (kiracı, çift, gün) indeksi tekil **değil** (S22). `RateDate` takvim günü. | Para birimi çifti × gün başına tek kur; elle girilenler korunur | G2 → G3 · Finans |

### 2.16 Giderler (Expenses)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppExpenses | Expense | ✓ | ✓ | **DÖNÜŞTÜR** | 🔴 Migration `AddFxLedgerFields` bütün satırlara `BookAmount = Amount`, `BookRate = 1` yazdı; TRY dışı satır yanlış (KARAR K-08; S6, S18). `BookRate = 0` = kur bulunamadı. `ProjectId`, `BudgetLineId`, `CustomerId`, `TaskId` FK'siz; `CashAccountId` kalıntı (taşınmaz). Karşı taraf metni eklenir. `ExpenseDate` takvim günü. | Proje × para birimi × ay toplamı kuruşu kuruşuna | G2 → G3 · Finans |

### 2.17 Geri bildirim (Feedbacks)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppFeedbackActivities | FeedbackActivity | ✓ | — | **TAŞI** | Üst kayıtla taşınır. | Satır sayısı | G2 |
| AppFeedbackAttachments | FeedbackAttachment | ✓ | — | **TAŞI** | `StoredFileName` → `App_Data/feedback-uploads`. `FeedbackAttachmentRetention` işçisi dosya siler. | Satır = dosya | G2 dosya |
| AppFeedbackComments | FeedbackComment | ✓ | ✓ | **TAŞI** | Üst kayıtla taşınır. | Satır sayısı | G2 |
| AppFeedbacks | Feedback | ✓ | ✓ | **TAŞI** | `FeedbackNumber` `AppFeedbackNumberSeq` dizisinden (EF modelinde yok, yalnız migration'da; S1). `ScreenshotFileName` dosya. Çok biçimli `RelatedEntityType` + `RelatedEntityId`. `AssignedUserId`, `LastClientErrorId` FK'siz. | Sayı; `MAX(FeedbackNumber)` ≤ dizi değeri | G2 dosya |
| AppFeedbackUploads | FeedbackUpload | ✓ | — | **BIRAK** | Sahipsiz geçici yüklemeler (`ClaimedByFeedbackId` boş). Sahiplenilenler ek tablosundadır. | — | kopyalanmaz |

### 2.18 Kur değerleme (FxRevaluations) — kaldırılan modül

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppFxRevaluationLines | FxRevaluationLine | hayır | — | **ARŞİVLE** | Kaldırılan modül. `TenantId` yok; `CashAccountId` FK'siz; `Rate` (18,6). | Satır sayısı arşivde (S19) | G2 (+arşiv) |
| AppFxRevaluationSnapshots | FxRevaluationSnapshot | ✓ | ✓ | **ARŞİVLE** | Kaldırılan modül (KARAR K-07). Yasal saklama için mali müşavir görüşü. | Satır sayısı ve toplamlar arşivde (S11) | G2 (+arşiv) |

### 2.19 Hibe (Grants)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppFirmDataExtractions | FirmDataExtraction | ✓ | — | **TAŞI** | KVKK izi: `ConsentedAt`, `ConsentedByUserId`; belgeye bilerek FK yok (`DocumentAttachmentId`, `DocumentFileId`). | Sayı; onay alanları dolu | G2 |
| AppFirmDataSuggestions | FirmDataSuggestion | hayır | — | **TAŞI** | `TenantId` yok (üstten). `DecidedByUserId` FK'siz; tanım Restrict. | Okuma başına öneri sayısı | G2 |
| AppFirmParameterDefinitions | FirmParameterDefinition | hayır | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): host tanımı, `Code` tekil, `OptionsJson`, `ColumnsJson`. Migration'larda metin ve bayrak güncellemeleri yapıldı. | Tanım sayısı; kodlar aynı | G2 |
| AppFirmParameterRecords | FirmParameterRecord | ✓ | — | **TAŞI** | `CellsJson`; `SourceDocumentFileId` FK'siz. | Kurum başına satır sayısı | G2 |
| AppFirmParameterValues | FirmParameterValue | ✓ | — | **TAŞI** | Değer dört kolondan birinde; kalıcı silinir. Host satırında tekillik korunmaz; `SourceDocumentFileId` FK'siz. | Kurum başına değer sayısı | G2 |
| AppFirmProfiles | FirmProfile | ✓ | ✓ | **DÖNÜŞTÜR** | Kurum kimliği dört yerde tutuluyor (07 §11.2): tek kurum kaydına birleşir; öncelik TenantProfile → FirmProfile → talep; farklı değer otomatik ezilmez. Kiracı başına tek canlı profil. | S9 = 0 ya da onaylı liste | G2 → G3 · Kurum |
| AppFirmProfileSnapshots | FirmProfileSnapshot | ✓ | — | **TAŞI** | `PayloadJson` sınırsız, `ContentHash`. Öğrenme olayları silinmeden silinemez. 01 #16: "saklama süresi geçmişi taşıma"; KARAR K-13. | Kurum başına satır sayısı | G2 |
| AppFirmProfileTags | FirmProfileTag | ✓ | ✓ | **TAŞI** | İl etiketleri `ProvinceTagNormalization` tohumuyla düzeltiliyor (kaynakta bir kez koşturulur). | Kurum başına satır sayısı | G2 |
| AppGrantAppealItems | GrantAppealItem | ✓ | ✓ | **TAŞI** | Karar zinciriyle taşınır. | Kurum başına satır sayısı | G2 |
| AppGrantApplicationActivities | GrantApplicationActivity | ✓ | — | **TAŞI** | `Context` içinde biçimlenmiş metin ve gömülü ₺: aynen bırakılır. Karar onayı yalnız bu günlükten okunuyor → `ConfirmedAt/By` alanına çıkarılır. `ActorUserId` FK'siz; kalıcı silinir. | Başvuru başına sayı | G2 → G3 · Hibe |
| AppGrantApplicationBudgetLines | GrantApplicationBudgetLine | ✓ | ✓ | **TAŞI** | Tutar **birimsiz** (KARAR K-10). Proje kalemine `SourceGrantLineId` ile kopyalanır. | Başvuru başına kalem toplamı | G2 → G3 · Hibe |
| AppGrantApplicationDocuments | GrantApplicationDocument | ✓ | ✓ | **TAŞI** | `RequirementId` FK'siz, ad kopya; `LatestVersionNo` türetilmiş. Belgeler modülüne bağlı değil → tek dosya modeli. | Başvuru başına belge sayısı ve durum | G2 → G3 · Dosya |
| AppGrantApplicationDocumentVersions | GrantApplicationDocumentVersion | ✓ | — | **TAŞI** | `StoredFileName` dosya; özet yok. `UploaderUserId` FK'siz. İmza/kaşe bayrağı migration #14'te ada göre tahminle doldu. | Satır = dosya | G2 dosya → G3 · Dosya |
| AppGrantApplicationFieldLocks | GrantApplicationFieldLock | ✓ | — | **BIRAK** | Geçici eş zamanlı düzenleme kilidi. | — | kopyalanmaz |
| AppGrantApplicationMessages | GrantApplicationMessage | ✓ | — | **TAŞI** | `GrantInterestId`, `SenderUserId` FK'siz; kalıcı silinir. | Başvuru başına ileti sayısı | G2 |
| AppGrantApplications | GrantApplication | ✓ | ✓ | **TAŞI** | 🔴 Host çağrısına **Cascade**: katalog boşaltılırsa silinir; yeni modelde Restrict. Aşama üç alanda (`Stage`, `CurrentStepId`, `CurrentStep`) + `PendingParty` → tek aşama yeniden hesaplanır, eski değerler arşiv alanında kalır. `ApprovedAmount` birimsiz (KARAR K-10; PG'de sınırsız numeric). `ProjectId`, `CurrentStepId`, `AssignedUserId` FK'siz. `PackageStoredFileName` dosya. Dosya kimliği = `Id` (01 §9.1). Host satırında tekillik korunmaz. | Aşama × kurum matrisi; adım şablonda var; S4 `basvuru-cagri` = 0 | G2 dosya → G3 · Hibe |
| AppGrantApplicationTargets | GrantApplicationTarget | ✓ | ✓ | **TAŞI** | Hedef `decimal(18,4)`. | Kurum başına satır sayısı | G2 |
| AppGrantBookmarks | GrantBookmark | ✓ | — | **TAŞI** | Kalıcı silme; (kiracı, çağrı) tekil, host satırında korunmaz. `MarkedByUserId` FK'siz. | Kurum başına satır sayısı | G2 |
| AppGrantCallDailyStats | GrantCallDailyStat | hayır | — | **TAŞI** | `TenantId` yok; `GrantCallId` FK'siz. **Söz farkı:** 07 TAŞI · README §4 madde 8 "sayaçlar yeniden üretilir" (ham görüntüleme verisi yeniden üretilemez). | Çağrı başına toplam | G2 |
| AppGrantCalls | GrantCall | ✓ | ✓ | **DÖNÜŞTÜR** | `Deadline`: tohumdan 23:59 `Kind=Utc`, ekrandan duvar saati → **gün + kural**; toplu +3 saat son günü kaydırır (S8, KARAR K-25). `Budget` birimsiz (PG'de sınırsız numeric). `AnnouncementImageUrl` adres. `SourceId` SetNull. Çocuklara Cascade. | Çağrı başına son gün eşitliği; durum dağılımı | G2 saat → G3 · Hibe |
| AppGrantConsultingLogs | GrantConsultingLog | ✓ | — | **TAŞI** | `Hours` (5,2); `UserId` FK'siz; kalıcı silinir. | Başvuru başına saat toplamı | G2 |
| AppGrantContractFiles | GrantContractFile | ✓ | — | **TAŞI** | `StoredFileName` dosya; `ProposalJson` (yapay zekâ önerisi). `ReadRequestedByUserId` FK'siz. | Satır = dosya | G2 dosya → G3 · Dosya |
| AppGrantContracts | GrantContract | ✓ | ✓ | **TAŞI** | `Currency` var: birimsiz tutarların ilk kaynağı (KARAR K-10). `PlanJson` sınırsız: onaylanmış plan **dondurulmuş belgedir**, aynen. `ApprovedByUserId` FK'siz. Başvuruyla 1-1. | Başvuru başına en çok 1; `GrantAmount` toplamı para birimi başına | G2 |
| AppGrantCriteriaTags | GrantCriteriaTag | ✓ | ✓ | **TAŞI** | Katalog; programla taşınır. | Program başına sayı | G2 |
| AppGrantDecisions | GrantDecision | ✓ | ✓ | **TAŞI** | `DecidedOn`, `AppealDeadline` takvim günü → `date`. Başvuruyla 1-1. | Sonuç dağılımı | G2 |
| AppGrantDisbursementTranches | GrantDisbursementTranche | ✓ | ✓ | **DÖNÜŞTÜR** | `Amount` birimsiz (PG'de sınırsız numeric). Aynı para üç kayıtta: bu tablo ↔ AppFundingTranches ↔ AppIncomeEntries → tek dilim + tek tahsilat (KARAR K-09). `DueDate` takvim günü. | Başvuru başına toplam; çift tahsilat raporu insan onayından geçer (S6) | G2 → G3 · Finans |
| AppGrantDocumentRequirements | GrantDocumentRequirement | ✓ | ✓ | **TAŞI** | Evrak şablonu; başvuru belgesindeki ad bunun kopyasıdır. | Program başına sayı | G2 |
| AppGrantDraftFields | GrantDraftField | ✓ | ✓ | **TAŞI** | Tarama taslağı; `RawValue` metin; tekil indeks yok. | Çağrı başına sayı | G2 |
| AppGrantEligibleCostItems | GrantEligibleCostItem | ✓ | ✓ | **TAŞI** | Katalog; programla taşınır. | Program başına sayı | G2 |
| AppGrantHistoryImports | GrantHistoryImport | ✓ | — | **TAŞI** | `ContentHash`, `FileName`; kaynak anahtarı tekil. | Satır sayısı | G2 |
| AppGrantHistoryLinks | GrantHistoryLink | ✓ | — | **TAŞI** | `GrantId` tekil Cascade; `HistoryProgramId` Restrict. | Satır sayısı | G2 |
| AppGrantHistoryPeriods | GrantHistoryPeriod | ✓ | — | **TAŞI** | Geçmiş kazanan verisi; `SourceUrl`. | Satır sayısı | G2 |
| AppGrantHistoryPrograms | GrantHistoryProgram | ✓ | — | **TAŞI** | Geçmiş kazanan verisi; `SourceUrl`. | Satır sayısı | G2 |
| AppGrantHistoryTypeCounts | GrantHistoryTypeCount | ✓ | — | **TAŞI** | Başvuran türü bit maskesi. | Dönem başına toplam | G2 |
| AppGrantIdeaInvitationRecipients | GrantIdeaInvitationRecipient | hayır | — | **TAŞI** | `TenantId` yok; `FirmTenantId` FK'siz. | Davet başına alıcı sayısı | G2 |
| AppGrantIdeaInvitations | GrantIdeaInvitation | ✓ | ✓ | **TAŞI** | `GrantCallId` FK'siz. Gönderilmiş davet bağlantıları yaşamalı (EK-A yönlendirme). | Kurum başına satır sayısı | G2 |
| AppGrantInterests | GrantInterest | ✓ | ✓ | **TAŞI** | Çağrıya **Cascade**. `GrantApplicationId` FK'siz (S3). Çağrısı boş kayıt = havuz fikri. `EstimatedBudget` birimsiz. Başvurusu olmayan ilgide dosya kimliği = ilgi `Id`'si; ikisi de varsa eski ilgi kimliği yönlendirme tablosuna (01 §9.1). | Durum × kurum dağılımı | G2 → G3 · Hibe |
| AppGrantIssuers | GrantIssuer | ✓ | ✓ | **TAŞI** | `NormalizedName` tr-TR kuralıyla hesaplı: aynen ya da aynı algoritma. `GrantIssuerBackfill` tohumu. | Ad kümesi eşit; yinelenen 0 | G2 |
| AppGrantIssuerSystems | GrantIssuerSystem | ✓ | ✓ | **TAŞI** | `Url`. | Kurum başına satır sayısı | G2 |
| AppGrantLeads | GrantLead | hayır | ✓ | **TAŞI** | `TenantId` yok. Anonim talep: `IpAddress`, `UserAgent`, e-posta (**KVKK**). `ConvertedTenantId`, `GrantCallId` FK'siz. 07 TAŞI; saklama süresi KARAR K-13. | Durum dağılımı (S43) | G2 |
| AppGrantLearningEvents | GrantLearningEvent | ✓ | — | **TAŞI** | Kendi modelin eğitim satırı; `GrantId` FK'siz. 01 #16, KARAR K-13 ve KARAR K-27: saklama süresi geçmişi taşınmayabilir; hüküm 07'ye göre TAŞI. | Satır sayısı (S41) | G2 |
| AppGrantMatchWeights | GrantMatchWeight | ✓ | ✓ | **TAŞI** | `GrantId` boş = genel ağırlık; `−1` = belirtilmemiş → null. float. | Program başına satır | G2 |
| AppGrantMeetingProposals | GrantMeetingProposal | ✓ | ✓ | **TAŞI** | `GrantCallId` kopya ve FK'siz; kullanıcı kimlikleri FK'siz. Randevu bağlantıları `App_Data/DataProtection-Keys` ile imzalı. | Durum dağılımı | G2 |
| AppGrantMilestones | GrantMilestone | ✓ | ✓ | **TAŞI** | Tutar birimsiz. | Başvuru başına sayı | G2 |
| AppGrantNotificationLogs | GrantNotificationLog | ✓ | — | **TAŞI** | **"Gönderildi" hafızası (§9):** (tetikleyici, kayıt, gün) tekil; taşınmazsa geçmiş hatırlatmalar yeniden gider. `EntityId` anlamı tetikleyiciye göre değişir (çok biçimli). | Tetikleyici başına sayı ve son gönderim eşit (S44) | G2 |
| AppGrantNotificationTemplates | GrantNotificationTemplate | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): host metni düzenler. Host satırında tekillik zorlanmıyor (S39). Ortak bildirim şablonlarıyla birleşir (01, 10). | S39 = 0; şablon sayısı | G2 → G3 · Bildirim |
| AppGrantParameterCriteria | GrantParameterCriterion | ✓ | ✓ | **TAŞI** | Tanım Restrict. | Program başına sayı | G2 |
| AppGrantProgramFiles | GrantProgramFile | ✓ | ✓ | **TAŞI** | `StoredFileName` + `ContentHash`. (program, seri, sürüm) tekil ve **silinmişi sayar**. `SeriesId` FK'siz. | Satır = dosya; özet eşit | G2 dosya → G3 · Dosya |
| AppGrantProgramSystems | GrantProgramSystem | ✓ | ✓ | **TAŞI** | `Url`. | Kurum başına satır sayısı | G2 |
| AppGrantRecommendationEvents | GrantRecommendationEvent | ✓ | — | **TAŞI** | `GrantId` FK'siz. | Kurum başına satır sayısı | G2 |
| AppGrantRecommendations | GrantRecommendation | ✓ | ✓ | **TAŞI** | **Söz farkı:** 07 TAŞI · README §4 madde 8 ve 06: öneri puanı türetilmiştir, yeniden üretilir. Kullanıcı tepkisi (takip, atama) yeniden üretilemez. Host satırında tekillik korunmaz; `AssignedUserId` FK'siz. | Kurum başına sayı | G2 |
| AppGrantReportRules | GrantReportRule | ✓ | ✓ | **TAŞI** | Veri giriliyor ama tüketen kod yok (01 §8). `TemplateFileSeriesId` FK'siz. | Satır sayısı (S41) | G2 |
| AppGrantReports | GrantReport | ✓ | ✓ | **TAŞI** | Dosya alanı **yok**. `TrancheId` FK'siz. Danışman her durumdan her duruma geçirebiliyor. `DueDate` takvim günü. | Başvuru başına rapor sayısı ve durum | G2 |
| AppGrantReportSections | GrantReportSection | ✓ | ✓ | **TAŞI** | Raporla taşınır. | Rapor başına bölüm sayısı | G2 |
| AppGrants | Grant | ✓ | ✓ | **TAŞI** | Program künyesi (host). `Issuer` metin + `IssuerId`. `MaxAmount = 0` = sınır yok → null (PG'de sınırsız numeric). `Currency` varsayılan TRY. `PosterFileName` dosya, `LogoUrl` adres. Çocuklara Cascade. | Program sayısı; para birimi dağılımı | G2 dosya |
| AppGrantScrapeRuns | GrantScrapeRun | ✓ | ✓ | **ARŞİVLE** | **ÇELİŞKİ (söz farkı):** 07 ARŞİVLE · 10 §9.1 bunu "gönderildi" hafızası sayar. Kaynak başına son koşu taşınmalı. | Kaynak başına son koşu eşit | G2 (+arşiv) |
| AppGrantSourceItems | GrantSourceItem | ✓ | — | **TAŞI** | `UrlHash` (kaynak + özet tekil); `GrantCallId` FK'siz. Taşınmazsa aynı bağlantılar yeniden taranır. | Kaynak × durum sayısı eşit (Y25) | G2 |
| AppGrantSources | GrantSource | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10); `GrantSourceLinkBackfill` tohumu. | Kaynak sayısı | G2 |
| AppGrantStageTemplates | GrantStageTemplate | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10). 01: altı sabit aşama karşısında şablonun işi karar ister. | Şablon sayısı (S41) | G2 |
| AppGrantStageTemplateSteps | GrantStageTemplateStep | ✓ | ✓ | **TAŞI** | Başvurudaki `CurrentStepId` buraya FK'siz bakar. | Şablon başına adım sayısı | G2 |

### 2.20 Gelirler (Incomes)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppIncomeEntries | IncomeEntry | ✓ | ✓ | **DÖNÜŞTÜR** | Giderle aynı kur riski (KARAR K-08). Tahsilatın üçüncü kaydı (KARAR K-09). Bütün bağlar FK'siz: `ProjectId`, `BudgetLineId`, `CashAccountId` (kalıntı), `CustomerId`, `TaskId`. `IncomeDate` takvim günü. | Proje × para birimi × ay toplamı kuruşu kuruşuna | G2 → G3 · Finans |

### 2.21 Faturalar (Invoices)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppInvoiceItems | InvoiceItem | ✓ | — | **TAŞI** | Yumuşak silme yok; düzenlemede satırlar silinip yeniden yazılır (kimlik değişir). | Fatura başına kalem toplamı | G2 |
| AppInvoices | Invoice | ✓ | ✓ | **DÖNÜŞTÜR** | `ProjectId` zorunlu ama FK'siz; `CustomerId` → karşı taraf metni. (kiracı, numara) tekil, silinen numara dolu kalır. `TotalAmount` ve `Status` türetilmiş ama saklı; `Overdue (4)` canlıda olmamalı (S20). İptal gerekçesi ve `ref#<ödeme kimliği>` `Notes` içinde. ₺ karşılığı yok. `InvoiceNumber`, `Currency` sınırsız (S10). Host satırları KARAR K-11. | Fatura toplamı, ödenen, kalan, durum | G2 → G3 · Finans |
| AppPayments | Payment | ✓ | ✓ | **TAŞI** | `InvoiceId` zorunlu ama FK'siz. Para birimi yok (faturadan). Ters kayıtta `ReferenceNumber` sonuna `#`+Id eklenir: aynen taşı, gösterme. `PaymentMethod` serbest metin. `CashAccountId` kalıntı. | Fatura başına ödeme toplamı; S4 `odeme-fatura` = 0 | G2 → G3 · Finans |

### 2.22 Sorun görevleri (IssueTasks)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppIssueTaskLinks | IssueTaskLink | hayır | — | **TAŞI** | Host. Çok biçimli `SourceType` + `SourceKey` + `SourceId`; `SourceTenantId`, `TaskId` FK'siz. | Satır sayısı | G2 |

### 2.23 Makrolar (Macros)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppMacroSettings | MacroSetting | hayır | — | **TAŞI** | **ÇELİŞKİ:** 07 TAŞI · 08 ve mimari belge §9.3: `/Makro` ve makro yönetimi kalkar, tanımlar arşive (KARAR K-21). | Satır sayısı (S41) | G2 → karar |
| AppMacroUsageDaily | MacroUsageDaily | ✓ | — | **ARŞİVLE** | Mimari belge: sayaç taşınmaz. KARAR K-21 ise önce bu sayacın ölçülmesini ister (S38). `MacroUsageCleanup` işçisi siler; host satırında tekillik korunmaz. | S38 dökümü saklanır | G0 ölçüm → G2 (+arşiv) |

### 2.24 Bildirimler (Notifications)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppNotificationDevices | NotificationDevice | ✓ | ✓ | **TAŞI** | `Auth`, `P256dh` düz metin (push anahtarları); `EndpointHash`. `WebPush` anahtar çifti değişirse cihazlar düşer. `UserId` FK'siz. | Etkin cihaz sayısı (S43) | G2 |
| AppNotificationPreferences | NotificationPreference | ✓ | ✓ | **TAŞI** | `UserId` FK'siz. Sessiz saatler ayarlardadır. | Kullanıcı başına tercih sayısı | G2 |
| AppNotifications | Notification | ✓ | ✓ | **DÖNÜŞTÜR** | **Saat karışık:** `LastOccurredAt`, `ReadAt` UTC; `CreationTime` yerel; eski satırlarda `LastOccurredAt` yerel (S8, KARAR K-25). `GroupKey` "gönderildi" hafızası (silinmişler dahil). Çok biçimli `EntityType` + `EntityId`; bağlantı saklanmaz, türden üretilir. `NotificationCleanup` 365 günde kalıcı siler. | Okunmamış sayısı kullanıcı başına eşit (S44) | G2 saat → G3 · Bildirim |
| AppNotificationTemplates | NotificationTemplate | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10); host satırında tekillik zorlanmıyor (S39). | S39 = 0; şablon sayısı | G2 |

### 2.25 Proje bütçesi (ProjectBudgets)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppBudgetRevisionLines | BudgetRevisionLine | ✓ | — | **TAŞI** | `BudgetLineId` FK'siz (silinen kalem ekranda "(silinmiş kalem)"). | Revizyon başına satır toplamı | G2 |
| AppBudgetRevisions | BudgetRevision | ✓ | ✓ | **TAŞI** | `TotalApprovedAmount` türetilmiş ama saklı; `RevisionNo` veritabanında tekil değil (S23). `EffectiveDate` takvim günü. | Proje başına onaylanan toplam | G2 |
| AppFundingTranches | FundingTranche | ✓ | ✓ | **DÖNÜŞTÜR** | Tahsilatın ikinci kaydı (KARAR K-09). `ReceivedAmount` **kümülatif**, tek `ReceivedDate` (ara tahsilat tarihleri yok). `IncomeEntryId`, `SourceGrantTrancheId` FK'siz (`FundingTrancheIncomeLinkRepair` tohumu). Para birimi kolonu yok. `SequenceNo` tekil değil. | Proje başına planlanan ve tahsil edilen toplam (S6) | G2 → G3 · Finans |
| AppProjectBudgetLines | ProjectBudgetLine | ✓ | ✓ | **TAŞI** | Para birimi kolonu yok (projeden varsayılır). `ParentId` ağaç (en çok 4 düzey), `SourceGrantLineId` FK'siz. `Code` tekilliği yalnız serviste (S23). | Proje başına planlanan ve onaylanan toplam | G2 |
| AppTrancheDeductions | TrancheDeduction | ✓ | ✓ | **TAŞI** | `BudgetRevisionId` FK'siz; "kararı geri al" yarım (kalem tutarları geri gelmez). | Dilim başına kesinti toplamı | G2 |

### 2.26 Projeler (Projects)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppBoardColumns | BoardColumn | ✓ | ✓ | **TAŞI** | `ProjectId` FK'siz; tekillik yok (S17). `ColorClass` Bootstrap sınıf adı → yeni renk sözlüğü (S24). | Proje başına kolon sayısı; S14 = 0 | G2 |
| AppProjectAttachments | ProjectAttachment | ✓ | — | **TAŞI** | `StoredFileName` dosya; kalıcı silme; `ProjectId` FK'siz. | Satır = dosya | G2 dosya → G3 · Dosya |
| AppProjectCategories | ProjectCategoryDefinition | ✓ | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): üç sistem kategorisi enum'dan üretildi (kısmen kayıplı). `TenantId` null = ortak. | Kategori sayısı; sistem kimlikleri aynı | G2 |
| AppProjectIndicatorEntries | ProjectIndicatorEntry | ✓ | ✓ | **TAŞI** | `DocumentFileId` FK'siz; değer (18,4). | Gösterge başına giriş sayısı | G2 |
| AppProjectIndicators | ProjectIndicator | ✓ | ✓ | **TAŞI** | `Unit` serbest metin (S24); `WorkStepId` FK'siz. | Proje başına çocuk sayısı | G2 |
| AppProjectMembers | ProjectMember | ✓ | ✓ | **TAŞI** | (proje, kullanıcı) tekil **silinenler dahil**; ikisi de FK'siz. Rol 1 sorumlu, 2 üye, 3 izleyici. Üyelik bugün yetki doğurmaz (KARAR K-16). | Proje başına üye sayısı; S14 | G2 |
| AppProjectRisks | ProjectRisk | ✓ | ✓ | **TAŞI** | `OwnerId`, `WorkStepId` FK'siz. | Proje başına çocuk sayısı | G2 |
| AppProjects | Project | ✓ | ✓ | **DÖNÜŞTÜR** | `Currency` serbest metin (form TRY'ye sabit; eski dönüştürme yolundan doğan proje TRY, Y9). `Code` kiracıda tekil. `TotalBudget` saklı. `GrantId` FK davranışı belirtilmemiş; `CustomerId` → karşı taraf metni. `CoverImageFileName` dosya. Durum 0–3. Tarihler takvim günü. | Proje başına çocuk sayıları; durum dağılımı; S5 | G2 dosya → G3 · Proje |
| AppProjectWorkSteps | ProjectWorkStep | ✓ | ✓ | **TAŞI** | Elle girilen `ProgressPercent` + görevlerden türetilen ilerleme (iki kaynak). | Proje başına çocuk sayısı | G2 |

### 2.27 Kayıt talepleri (RegistrationRequests)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppRegistrationRequests | RegistrationRequest | sütun | — | **DÖNÜŞTÜR** | `TenantId` süzülmez (§3). `InviteTokenHash` tek yönlü, aynen (`/Account/Protokol`). Migration #9'da 7 sütun düştü (geri gelmez). `IpAddress`, `UserAgent` kişisel veri. Kurum kimliğinin dördüncü kopyası. | Durum dağılımı; bekleyen davet bağlantısı açılır | G2 → G3 · Kurum |

### 2.28 Sürüm notları (ReleaseNotes)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppReleaseNotePublications | ReleaseNotePublication | hayır | — | **TAŞI** | 🔴 Tohum yalnız tablo boşken çalışır: taşınmazsa bütün sürüm notları onaylı sayılıp yayınlanır. 05: içerik veritabanına alınmalı. | Sürüm × madde onay durumu eşit | G2 |

### 2.29 Görevler (Tasks)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppTags | Tag | ✓ | ✓ | **TAŞI** | (kiracı, ad) indeksi tekil değil (S25). | Kurum başına etiket sayısı | G2 |
| AppTaskAttachments | TaskAttachment | ✓ | — | **TAŞI** | `StoredFileName` dosya; aynı dosyayı birden çok ek paylaşabilir (S16). Kalıcı silme. `TenantId` **var** (anlık görüntüde doğrulandı; 04 "yok" der). `FileName` sınırsız (S10). | Satır sayısı; dosya var | G2 dosya → G3 · Dosya |
| AppTaskChecklistItems | TaskChecklistItem | hayır | — | **TAŞI** | `TenantId` yok; `TaskId` **ya da** `ProjectId`. | Görev başına çocuk sayısı | G2 |
| AppTaskComments | TaskComment | ✓ | ✓ | **TAŞI** | Ek işareti metnin içinde gömülü; `ParentCommentId`, `ShareLinkId` FK'siz (misafir yorumu). | Görev başına çocuk sayısı | G2 |
| AppTaskDependencies | TaskDependency | hayır | — | **TAŞI** | `TenantId` yok; (görev, öncül) tekil. | Görev başına çocuk sayısı | G2 |
| AppTaskDocuments | TaskDocument | hayır | ✓ | **TAŞI** | `TenantId` yok; `Content` sınırsız HTML. Yumuşak silme **var** (anlık görüntüde `IsDeleted`; 02 DOĞRULANMADI demişti). | Görev başına çocuk sayısı | G2 |
| AppTaskFavorites | TaskFavorite | hayır | — | **TAŞI** | `TenantId` yok; `TaskId`, `UserId` FK'siz. | Kullanıcı başına sayı | G2 |
| AppTaskFeatureAssignments | TaskFeatureAssignment | hayır | — | **TAŞI** | `TenantId` yok; `FeatureCode` serbest metin sekme kodu (S24). | Görev başına çocuk sayısı | G2 |
| AppTaskFormLinks | TaskFormLink | ✓ | — | **TAŞI** | (görev, form) tekil. `TenantId` **var** (anlık görüntü; 02 "yok" der). | Görev başına çocuk sayısı | G2 |
| AppTasks | TaskItem | ✓ | ✓ | **TAŞI** | (kiracı, numara) tekil, **silinenler dahil**: silinenler taşınmazsa numara yeniden verilir. 🔴 `Fix_TaskNumberUnique` eski GRV kodlarını geri alınamaz biçimde değiştirir: koşmadan önce (TaskId, Number) dökümü. `ProjectId`, `BoardColumnId`, `BudgetLineId`, `WorkStepId` FK'siz. Durum `Cancelled = 0`, `Todo = 1`. `TaskType`, `Sprint` serbest metin. `PlannedAmount` birimsiz. `StartDate` saatli ve saatsiz karışık. `IsDeadlineWarningSent` (§9). `Title` sınırsız (S10). Geçmişi `AbpEntityChanges`'ten okunur. | Kurum başına adet, azami numara, durum dağılımı; S7, S13, S15 | G0 döküm → G2 → G3 · Görev |
| AppTaskShareAccessLogs | TaskShareAccessLog | ✓ | — | **ARŞİVLE** | `IpHash`. Saklama KARAR K-13. | Sayı | G2 (+arşiv) |
| AppTaskShareLinks | TaskShareLink | ✓ | ✓ | **TAŞI** | `TokenHash` tek yönlü, ham belirteç saklanmaz; aynen ve aynı algoritma (`/Paylasim/{token}`). `RecipientEmail` kişisel veri. | Örnek bağlantı açılır; etkin bağlantı sayısı eşit | G2 |
| AppTaskTagAssignments | TaskTagAssignment | hayır | — | **TAŞI** | `TenantId` yok. | Görev başına çocuk sayısı | G2 |
| AppTaskTemplateFeatures | TaskTemplateFeature | hayır | — | **TAŞI** | `TenantId` yok (şablon üzerinden). | Şablon başına sayı | G2 |
| AppTaskTemplateItems | TaskTemplateItem | hayır | — | **TAŞI** | `TenantId` yok (şablon üzerinden). | Şablon başına sayı | G2 |
| AppTaskTemplates | TaskTemplate | ✓ | ✓ | **TAŞI** | `EstimatedHours` PG'de sınırsız numeric. | Kurum başına şablon sayısı | G2 |
| AppTaskTemplateTags | TaskTemplateTag | hayır | — | **TAŞI** | `TenantId` yok (şablon üzerinden). | Şablon başına sayı | G2 |
| AppTaskTimeLogs | TaskTimeLog | ✓ | ✓ | **TAŞI** | `StartTime`, `EndTime` olay anı (yerel). | Kayıtlı saniye toplamı kurum başına eşit | G2 saat |
| AppTaskWatchers | TaskWatcher | hayır | — | **TAŞI** | `TenantId` yok; `TaskId`, `UserId` FK'siz. | Görev başına çocuk sayısı | G2 |

### 2.30 Telemetri (Telemetry)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppClientErrors | ClientError | ✓ | — | **ARŞİVLE** | `TelemetryRetention` işçisi siler. `LastUserId` FK'siz; host satırında tekillik korunmaz. | Sayı | G2 (+arşiv) |

### 2.31 Kurum ve paket (Tenants)

| Tablo | Varlık | MT | SD | Hüküm | Dönüşüm kuralı ya da not | Doğrulama ölçütü | Veri olayı (türetilmiş) |
|---|---|---|---|---|---|---|---|
| AppPlatformPackageFeatures | PlatformPackageFeature | hayır | — | **TAŞI** | `TenantId` yok. Paket tavanları yönetilir (§10). | Paket başına sayı | G2 |
| AppPlatformPackagePermissions | PlatformPackagePermission | hayır | — | **TAŞI** | `TenantId` yok. Boş izin listesi = sınırsız (05). | Paket başına sayı | G2 |
| AppPlatformPackages | PlatformPackage | hayır | ✓ | **TAŞI** | Tohumlu ama taşınır (§10): fiyat ve limitler host tarafından elle yönetilir. | Paket sayısı; kodlar aynı | G2 |
| AppTenantProfiles | TenantProfile | sütun | ✓ | **DÖNÜŞTÜR** | `TenantId` süzülmez (§3). Kurum kimliğinin asıl kaynağı (birleştirmede 1. öncelik). Yasal kimlik migration #10'da tahminle doldu. Adres ve iletişim sınırsız metin. `SubscriptionExpiry` işçisi yazar. | Kurum başına 1 satır; S9 | G2 → G3 · Kurum |
| AppTenantSubscriptions | TenantSubscription | sütun | ✓ | **TAŞI** | `TenantId` süzülmez (§3). Satırı olmayan kurum = süresiz (05; Y11). `LastWarningDaysBefore`, `GraceEndsAt` "gönderildi" hafızası (§9). | Durum dağılımı (S36); kurum başına etkin abonelik | G2 |

---

## 3. (a) `TenantId` taşıyıp süzülmeyen tablolar

| Tablo | Kanıt (07 §2.3) |
|---|---|
| AppRegistrationRequests | `DOM/RegistrationRequests/RegistrationRequest.cs:24` |
| AppServiceAgreements | `DOM/Agreements/ServiceAgreement.cs:25` |
| AppSubscriptionInvoices | `DOM/Billing/SubscriptionInvoice.cs:31` |
| AppTenantProfiles | `DOM/Tenants/TenantProfile.cs:7` |
| AppTenantSubscriptions | `DOM/Tenants/TenantSubscription.cs:20` |

Yeni sistemde bunlar "host'un kurum hakkındaki kaydı" olarak açıkça ayrı modellenir. Otomatik süzgece eklenirse işletim ekranları boşalır; eklenmezse her sorgu elle süzülmelidir.

**`TenantId` hiç taşımayan 32 tablo** (yalnız ebeveyn üzerinden güvenli): AiDecisionTraces, AiEvaluationResults, AiPromptVersions, AiWorkflowRules, AppSubscriptionPayments, AppCalendarSyncMappings, AppDocumentFileTags, AppBlocks, AppResponseComments, AppWebhookDeliveryLogs, AppFxRevaluationLines, AppFirmDataSuggestions, AppFirmParameterDefinitions, AppGrantCallDailyStats, AppGrantIdeaInvitationRecipients, AppGrantLeads, AppIssueTaskLinks, AppMacroSettings, AppReleaseNotePublications, AppTaskChecklistItems, AppTaskDependencies, AppTaskDocuments, AppTaskFavorites, AppTaskFeatureAssignments, AppTaskTagAssignments, AppTaskTemplateFeatures, AppTaskTemplateItems, AppTaskTemplateTags, AppTaskWatchers, AppPlatformPackageFeatures, AppPlatformPackagePermissions, AppPlatformPackages. 07 önerisi: yeni modelde kiracı kimliği çocuklara da yazılır.

`TenantId = NULL` bugün iki ayrı anlam taşır: "host'un kendi verisi" ve "herkese açık katalog". Yeni modelde katalog tabloları kiracısız olur; NULL'a anlam yüklenmez (07 §6).

---

## 4. (b) FK'si olmayan mantıksal bağların tam listesi

Kaynak 07 §3.2. `?` = boş olabilir. Modelde 134 FK vardır (kendi tablolarında 116: Cascade 91, Restrict 14, SetNull 10, belirtilmemiş 1); CHECK kısıtı **yoktur**. Yetimler EK-C S3 ile sayılır.

### 4.1 Yüksek önem (para, iş akışı; yetim olursa ekran bozulur)

| Tablo | FK'siz bağlar |
|---|---|
| AppPayments | **InvoiceId (zorunlu)**, CashAccountId? |
| AppTasks | **ProjectId?**, BoardColumnId?, BudgetLineId?, WorkStepId? |
| AppInvoices | **ProjectId (zorunlu)**, CustomerId?, BudgetLineId?, TaskId? |
| AppExpenses | ProjectId?, BudgetLineId?, CustomerId?, TaskId? |
| AppIncomeEntries | ProjectId?, BudgetLineId?, CashAccountId?, CustomerId?, TaskId? |
| AppFundingTranches | IncomeEntryId?, SourceGrantTrancheId? |
| AppTrancheDeductions / AppBudgetRevisionLines | BudgetRevisionId? / BudgetLineId |
| AppProjectBudgetLines | ParentId?, SourceGrantLineId? |
| AppGrantApplications | ProjectId?, CurrentStepId?, AssignedUserId? |
| AppGrantReports / AppGrantReportRules | TrancheId? / TemplateFileSeriesId? |
| AppGrantInterests | GrantApplicationId?, AssignedUserId?, RequestedByUserId?, ReviewedByUserId? |
| AppProjectMembers / AppProjectAttachments / AppBoardColumns | ProjectId, UserId / ProjectId / ProjectId |
| AppDocumentAttachments | DocumentFileId, DocumentId, VersionGroupId |
| AppDocumentFiles | LatestAttachmentId?, FinalizedByUserId? |
| AppServiceAgreements / AppSubscriptionInvoices | RegistrationRequestId / AgreementId? |

### 4.2 Diğer bağlar

| Alan | Bağlar |
|---|---|
| AI | DraftBatches: AiRequestId?, ProjectId? · DraftTasks: ImportBatchId, ProjectId? · Evaluations: AiRequestId?, DocumentId, PromptId, PromptVersionId, ResponseId · FormBindings: DocumentId, PinnedVersionId?, PromptId · PromptCategories: ParentId? · Prompts: ActiveVersionId?, CategoryId? · Requests: CorrelationId? · Workflows: DocumentId?, PromptId? |
| Takvim | CalendarFeedTokens: UserId · SyncLogEntries: ExternalCalendarAccountId · SyncMappings: ExternalCalendarAccountId, TaskId · ExternalCalendarAccounts: UserId · IcalSubscriptions: UserId |
| Belge | DocumentAccessLogs: AttachmentId?, DocumentFileId?, DocumentId · ExpenseMatches: DocumentFileId, ExpenseId · IncomeLinks: DocumentFileId, IncomeEntryId · InvoiceLinks: DocumentFileId, InvoiceId · FieldPermissions: FieldId? · RuleRuns: RuleId · DeliveryPackageItems: DocumentFileId · DeliveryPackages: ReportTemplateId? · ComplianceAssignments: PackageId · ComplianceItemStates: DocumentFileId?, RequirementId, WorkStepId? · ComplianceRequirements: SourceEntityId? · ReportRuns: DeliveryPackageId?, ProjectId, ReportTemplateId? · ReportSubscribers: UserId? |
| Form | Documents_Dynamic: CategoryId?, ParentTemplateId? · Responses: DocumentId, RespondentId?, TaskId?, TaskShareLinkId? · WebhookSubscriptions: DocumentId · WebhookDeliveryLogs: SubscriptionId |
| Hibe | ApplicationActivities: ActorUserId · ApplicationDocuments: RequirementId? · DocumentVersions: UploaderUserId · FieldLocks: OwnerUserId, TakeoverRequestedByUserId? · Messages: GrantInterestId?, SenderUserId · Bookmarks: MarkedByUserId? · CallDailyStats: GrantCallId · ConsultingLogs: UserId · ContractFiles: ReadRequestedByUserId? · Contracts: ApprovedByUserId? · IdeaInvitations: GrantCallId? · IdeaInvitationRecipients: FirmTenantId · Leads: ConvertedTenantId?, GrantCallId · LearningEvents: GrantId · MeetingProposals: AnsweredByUserId?, GrantCallId, ProposedByUserId? · NotificationLogs: EntityId · ProgramFiles: SeriesId · RecommendationEvents: GrantId · Recommendations: AssignedUserId? · SourceItems: GrantCallId? |
| Firma | DataExtractions: ConsentedByUserId, DocumentAttachmentId, DocumentFileId · DataSuggestions: DecidedByUserId? · ParameterRecords ve ParameterValues: SourceDocumentFileId? |
| Görev | Attachments: ShareLinkId? · ChecklistItems: ProjectId?, TaskId? · Comments: ParentCommentId?, ShareLinkId? · Dependencies: PredecessorTaskId, TaskId · TaskDocuments, ShareLinks, FeatureAssignments: TaskId · Favorites, Watchers, TimeLogs: TaskId, UserId · FormLinks: DocumentId, TaskId · ShareAccessLogs: TaskId? · TagAssignments: TagId, TaskId |
| Proje | IndicatorEntries: DocumentFileId? · Indicators: WorkStepId? · Risks: OwnerId?, WorkStepId? |
| Finans (kaldırılan modüller) | CashMovements: ReferenceId? · CustomerLedgerEntries: ProjectId?, ReferenceId? · FxRevaluationLines: CashAccountId |
| Bildirim / geri bildirim / diğer | Notifications: ActorUserId?, EntityId?, UserId · NotificationDevices, NotificationPreferences, MacroUsageDaily, DashboardLayouts: UserId · FeedbackUploads: ClaimedByFeedbackId?, UserId · Feedbacks: AssignedUserId?, LastClientErrorId?, RelatedEntityId? · ClientErrors: LastUserId? · IssueTaskLinks: SourceId?, SourceTenantId?, TaskId · SubscriptionPayments: ConfirmedBy? · DataTransferRuns: TemplateId? |

### 4.3 Var olan FK'lerde taşımayı etkileyenler

| Konu | Ayrıntı |
|---|---|
| 🔴 Host kaydından kiracı verisine basamak | `AppGrants → AppGrantCalls → AppGrantApplications` (ve 12 çocuğu), `AppGrantInterests` **Cascade**. Taşıma betiğinde "kataloğu boşalt, yeniden yükle" adımı bütün kurumların başvurularını siler. Yeni modelde Restrict |
| Davranışı belirtilmemiş tek FK | `AppProjects.GrantId → AppGrants` |
| Yükleme sırası (07 §11.4) | kiracı → kullanıcı/rol → kataloglar → proje → iş adımı/bütçe kalemi → görev (önce ebeveyn) → belge/dosya → hibe başvurusu ve çocukları → gelir/gider/fatura/ödeme → dilimler → form/yanıt → bildirim/ayar |
| FK'lerin açılması | Yükleme sonunda doğrulayarak açılır; yetimler o anda ortaya çıkar |
| Okuma yolu | Taşıma aracı ham SQL ile okur: ORM ile okunursa silinenler ve başka kiracılar sessizce eksik gelir |

---

## 5. (c) Çok biçimli bağlar

Hedef tablo satırın içinde yazılıdır; sınıf ya da tür adı değişirse **eşleme sözlüğü** gerekir.

| Tablo.sütun | Biçim | Kaynak |
|---|---|---|
| AppEntityLinks.SourceEntityName / TargetEntityName + kimlikler | Metin sınıf adı | 07 §3.2 |
| AppExternalShareLinks.TargetType + TargetId | 1 teslim paketi, 2 rapor, 3 belge | 07 §3.2 |
| AppNotifications.EntityType + EntityId | Tür adı; bağlantı adresi bundan üretilir | 07 §3.2; 10 §1.7 |
| AppFeedbacks.RelatedEntityType + RelatedEntityId | Tür adı | 07 §3.2 |
| AbpEntityChanges.EntityTypeFullName + EntityId | **Tam** sınıf adı (`typeof(TaskItem).FullName`) | 07 §3.2 |
| AppCashMovements.ReferenceId, AppCustomerLedgerEntries.ReferenceId | Kaynağa göre değişen kimlik | 03 §7 |
| AppConsentRecords.SubjectKind + SubjectId; SourceRef | Özne türü + metin kimlik; kaynak = form slug'ı | 04; 06 §1.3 |
| AppGrantNotificationLogs.EntityId | Anlamı tetikleyiciye göre değişir | 01 §1.3 |
| AbpPermissionGrants.ProviderName + ProviderKey | Rolde rol **adı**, kullanıcıda GUID metni | 05 §1.1 |
| AbpSettings / AbpFeatureValues ProviderName + ProviderKey | Kapsam (genel, kiracı, kullanıcı; pakette paket kodu) | 05 §1.6 |
| AppIssueTaskLinks.SourceType + SourceKey + SourceId | Kaynak türü | 02 §1.2 |
| AppComplianceRequirements.Source + SourceEntityId | Görev olabilir | 04 §1.2 |
| AiWorkflowRules.ActionPayload | Eyleme göre kullanıcı kimliği ya da web adresi | 06 §1.1 |
| AppDocumentRuleConditions.CompareValue, AppDocumentRuleActions.Payload | Metne gömülü kimlik, enum sayısı, tarih | 04 §7 |
| AppDocumentFieldPermissions.RoleName | Rol **adı** | 04 §1.1 |
| AppResponses.Answers | JSON anahtarı = blok kimliği | 04 §0 #5 |
| AppExternalCalendarAccounts.SyncProjectIds | Virgülle ayrılmış proje kimlikleri | 02 §1.3 |

---

## 6. (d) Tekil indeks kuralları ve taşımaya etkisi

Modelde 93 tekil indeks; süzgeçli indeks SQL Server'da 56, PostgreSQL'de 43.

| Kural | Davranış | Taşımaya etkisi |
|---|---|---|
| AppTasks (TenantId, Number), `Number > 0` | Silinenler **dahil** | Silinen görevler taşınmazsa numara yeniden verilir |
| AppInvoices (TenantId, InvoiceNumber) | Silinen numara dolu kalır; host için eşlikçi indeks | Silineni atlayarak taşımak kuralı gevşetir |
| AppPayments (TenantId, InvoiceId, ReferenceNumber), `<> ''` | Ters kayıtta numaraya `#`+Id eklenir | Ek aynen taşınır, kullanıcıya gösterilmez |
| AppProjects.Code | Kiracı içinde; host eşlikçisi | — |
| AppDocuments_Dynamic.Slug | Kiracıda tekil; host eşlikçisi | Dış bağlantılar bu değere bağlı: **değiştirme** |
| AppProjectMembers (ProjectId, UserId) | Silinenler dahil | Silinen üyelik de taşınır |
| AppGrantProgramFiles (GrantId, SeriesId, VersionNo) | Silinmişi saymaya devam eder | Silinen sürüm de taşınır |
| Protokol ve abonelik faturası `Number` | Tekil; sıra o yılın kayıt **sayısından** üretilir | 🔴 Yıl içindeki tek satır bile taşınmazsa sonraki numara çakışır. Sayaç tablosuna geçilir |
| AppGrantNotificationLogs (Trigger, EntityId, DayMark) | "Bugün gönderildi" kilidi | Taşınmazsa aynı gün yeniden gönderim |
| AppGrantSourceItems (kaynak, UrlHash) | Aynı bağlantı bir kez | Taşınmazsa yeniden tarama |
| Yalnız serviste zorlananlar | Kalem kodu, dilim sırası, revizyon numarası, günlük kur, etiket adı | Yeni tekil indeks konmadan önce S22, S23, S25 |

**İki motor arasındaki fark (07 §3.4):**

- SQL Server süzgeci `TenantId IS NOT NULL`; PostgreSQL'de NULL'lar ayrı sayılır. **Host satırlarında tekillik iki motorda da korunmaz:** AiPromptCategories, AiPrompts, AiTenantSettings, AppClientErrors, AppFirmParameterValues, AppGrantBookmarks, AppMacroUsageDaily, AppGrantApplications, AppGrantRecommendations, AppFirmProfiles, **AppGrantNotificationTemplates**, **AppNotificationTemplates** (S39, Y27).
- Süzgeci yalnız `IsDeleted = 0` olanlarda (AppCompliancePackages, AppDocumentTags, AppDocumentTypes, AppProjectCategories) ve AppTasks'ta SQL Server NULL'ı tek değer sayıp korur, PostgreSQL korumaz.
- Boş olabilen anahtar parçaları aynı farkı taşır: ComplianceAssignments.PeriodCode; ComplianceItemStates.WorkStepId/PeriodCode; DocumentFieldPermissions.FieldId.
- PostgreSQL hedeflenirse: `NULLS NOT DISTINCT` (PG 15+) ya da host için ayrı süzgeçli indeks. SQL Server → PostgreSQL yüklemesi tekil indekste çakışmaz; tersi çakışabilir.
- PostgreSQL'de 5 sütun sınırsız `numeric`: AppGrantApplications.ApprovedAmount, AppGrantCalls.Budget, AppGrantDisbursementTranches.Amount, AppGrants.MaxAmount, AppTaskTemplates.EstimatedHours.

---

## 7. (e) Şifreli ve özetlenmiş sütunlar

Sır değerleri bu belgede yoktur. Parola cümlesi yapılandırmada `StringEncryption:DefaultPassPhrase` anahtarındadır; değişirse veri okunamaz.

| Sütun | Tür | Taşıma |
|---|---|---|
| AiProviderConfigs.ApiKey | Çift yönlü (çerçevenin metin şifreleme servisi) | Eski parolayla çöz → yeni yöntemle şifrele; ya da yeniden girilsin (07 önerisi). KARAR K-05 |
| AppExternalCalendarAccounts.AccessToken, RefreshToken | Çift yönlü; eski kayıt düz metin olabilir | Çöz ve yeniden şifrele ya da "takvimi yeniden bağla". `CalendarTokenProtector.cs:41-48` çözme hatasını **yutar**: yanlış parolayla taşıma sessizce bağlantısız takvim üretir |
| AppCalendarFeedTokens.TokenProtected | Çift yönlü | Çözülemezse adres gösterilemez; `TokenHash` taşındıysa mevcut abonelik çalışır |
| AbpSettings içindeki gizli ayarlar (ör. SMTP) | Olası çift yönlü (**DOĞRULANMADI**) | Ortam değişkenine alınır |
| AppTaskShareLinks.TokenHash, AppExternalShareLinks.TokenHash, AppCalendarFeedTokens.TokenHash, AppRegistrationRequests.InviteTokenHash | Tek yönlü özet | Aynen; yeni sistem **aynı özet algoritmasını** kullanmalı |
| AbpUsers.PasswordHash | Tek yönlü (ASP.NET Identity) | Aynen; yeni sistem aynı biçimi doğrulayabilmeli, yoksa herkes parola sıfırlar (S31). Parola kırpma kuralı korunmalı (`ApyaIdentityUserManager.cs:81-137`) |
| AppWebhookSubscriptions.Secret | **ŞÜPHE:** düz metin görünüyor | Taşırken şifrele |
| AppNotificationDevices.Auth, P256dh | Düz metin (push abonelik anahtarları; 10 §7.1) | Aynen; `WebPush` anahtar çifti korunmazsa cihazlar düşer |
| AppIcalSubscriptions.Url | Düz metin; gizli adres içerebilir | Yeni modelde şifrelenmesi önerilir |
| AppCashAccounts.Iban | Düz metin (kaldırılan modül) | Arşivde erişim kısıtlanır |
| AppExternalShareAccessLogs.IpHash, AppTaskShareAccessLogs.IpHash | Tuzsuz SHA-256 (geri çözülebilir) | Kişisel veri sayılır; saklama KARAR K-13 |
| OpenIddictApplications.ClientSecret | Çerçeve özeti | Taşınmaz; yapılandırmadan yeniden üretilir |
| `App_Data/DataProtection-Keys` (dosya, sütun değil) | Anahtar halkası | Konuk görüşme (`/Hibeler/Randevu`) bağlantılarını imzalar; taşınmazsa gönderilmiş bağlantılar ölür |

İçerik özeti tutan sütunlar (doğrulama için kullanılır, gizli değildir): AppDocumentAttachments.ContentHash, AppGrantProgramFiles.ContentHash, AppServiceAgreements.ContentHash, AppFirmProfileSnapshots.ContentHash, AppGrantHistoryImports.ContentHash, AppGrantSourceItems.UrlHash, AppNotificationDevices.EndpointHash.

---

## 8. (f) Dosyaya işaret eden sütunlar

Kök `App_Data/uploads` (tek düz klasör, ad = GUID + uzantı); geri bildirim `App_Data/feedback-uploads`. Kiracı, tür ve sahip bilgisi yalnız veritabanındadır: **veritabanı ve disk aynı kesitten taşınır.**

| Tablo | Sütun | Özet var mı | Not |
|---|---|---|---|
| AppDocumentAttachments | StoredFileName | ContentHash (boş olabilir) | Fiziksel dosya hiç silinmez |
| AppTaskAttachments | StoredFileName | yok | Aynı dosyayı birden çok ek paylaşabilir (S16) |
| AppProjectAttachments | StoredFileName | yok | Kalıcı silme |
| AppGrantApplicationDocumentVersions | StoredFileName | yok | |
| AppGrantContractFiles | StoredFileName | yok | |
| AppGrantProgramFiles | StoredFileName | ContentHash | |
| AppDeliveryPackages | StoredFileName | yok | Üretilmiş paket; boyut sınırı yok |
| AppReportRuns | StoredFileName | yok | Üretilmiş her sürüm |
| AppSubscriptionInvoices | StoredFileName | yok | Fatura dosyası |
| AppSubscriptionPayments | StoredFileName | yok | Dekont |
| AppFeedbackAttachments | StoredFileName | yok | `feedback-uploads`; saklama işçisi dosya siler |
| AppFeedbackUploads | StoredFileName | yok | BIRAK (sahipsiz yükleme) |
| AppGrantApplications | PackageStoredFileName | yok | Başvuru paketi |
| AppGrants | PosterFileName | yok | Afiş |
| AppProjects | CoverImageFileName | yok | Kapak görseli |
| AppFeedbacks | ScreenshotFileName | yok | Ekran görüntüsü |
| AppGrants / AppGrantCalls | LogoUrl / AnnouncementImageUrl | — | Adres tutar; dış adres olabilir |

- 04 §1.4: kurum belgesi okuma kaydının da dosya adı yazdığı belirtilir; model anlık görüntüsünde `AppFirmDataExtractions` içinde `StoredFileName` **yoktur** (`FileName`, `DocumentFileId`, `DocumentAttachmentId` vardır). İki kaynak arasındaki bu fark §14'te işaretlidir.
- Formdaki "dosya yükleme" alanı dosya yüklemez; yanıtta yalnız dosya adı durur. Taşınacak dosya yoktur (KARAR K-26).
- Özet yalnız iki tabloda olduğu için bozuk kopya fark edilemez → taşımadan önce diskte SHA-256 dökümü (EK-C D3) ve iki yönlü karşılaştırma (D4, D5).
- 2026-08-31'de bir yüklemede `uploads` kaybedilmiştir (04 §1.4): **dosyasız satır beklenmelidir**; bu satırlar atılmaz, "dosya eksik" işaretiyle taşınır.
- Hedef: her dosya özetiyle kayıtlı tek nesne (README §4 madde 6); düz klasörden `kiracı/yıl/kimlik` düzenine eşleme tablosu tutulur.

---

## 9. (g) "Gönderildi" hafızası taşıyan sütun ve tablolar

Kaynak 10 §9.1 ve 07 §10. Bunlar taşınmazsa yeni sistem ilk koşuda bütün müşterilere **geçmiş hatırlatmaları yeniden gönderir**. Kesim kuralı: önce kaynakta işçiler durur, kuyruk boşalır; yeni sistemde işçiler gönderim kapalı başlar.

| Yer | Ne hatırlar | Taşınmazsa |
|---|---|---|
| AppNotifications.GroupKey (silinmişler dahil) | Aynı olay için tek bildirim | Yinelenen bildirim |
| AppTasks.IsDeadlineWarningSent | Son tarih uyarısı gitti | Bütün geciken görevler için yeniden uyarı |
| AppDocuments.IsExpiryWarningSent | Süre dolum uyarısı gitti | Yeniden uyarı |
| AppGrantNotificationLogs | Tetikleyici × kayıt × gün | Hibe hatırlatma ve yükseltmeleri yeniden gider |
| AbpSettings `Platform.Notifications.LastDigestAt`, `Platform.Notifications.LastManagerDigestDate` | Son özet gönderimi | Özet e-postası yeniden gider |
| AbpSettings `Platform.Backfills.*` (8 bayrak) | Tohum bir kez koştu | Kurumun bilerek kaldırdığı izin ve roller geri gelir |
| AppReportSchedules (`NextRunAt`, `LastRunAt`) | Zamanlı rapor koşusu | Raporlar yeniden üretilip gönderilir |
| AppTenantSubscriptions (`LastWarningDaysBefore`, `GraceEndsAt`) | Abonelik bitiş uyarısı, ek süre | Uyarı yeniden gider; ek süre sıfırlanır |
| AppGrantScrapeRuns | Kaynağın son taraması | Kaynaklar sırasız yeniden taranır |
| AppGrantSourceItems | Taranmış bağlantı | Aynı duyuru yeniden taslak olur |
| AppReleaseNotePublications | Onaylanmış sürüm notları | Tohum bütün notları onaylı sayıp yayınlar |
| AbpSettings `Platform.ReleaseNotes.LastSeenVersion`, `Platform.Tour.Completed`, `Platform.CookieNotice.Acknowledged` | Kullanıcı gördü | Tur, çerez bandı ve sürüm notu herkese yeniden açılır |
| AbpBackgroundJobs | Bekleyen gönderimler | BIRAK: kesimden önce kuyruk boşaltılır (S37) |

---

## 10. (h) Tohumlu ama taşınması gereken tablolar

38 tohumlayıcı vardır; hepsi host bağlamında çalışır. Aşağıdakiler koddan **yeniden üretilemez**.

| Tablo | Tohum | Neden taşınır |
|---|---|---|
| AppDocumentTypes (+ AppDocumentTypeFields) | DocumentType | Sabit kimlikli; host düzenleyebilir; kurum satırları bu kimliklere bağlı |
| AppReportTemplates (+ AppReportSections) | ReportTemplate | Aynı |
| AppFirmParameterDefinitions | FirmParameterDefinition | Aynı |
| AppProjectCategories | ProjectCategorySystem | Aynı |
| AppCompliancePackages (+ AppComplianceRequirements) | CompliancePackage | Aynı |
| AppGrants, AppGrantCalls ve katalog çocukları | ErasmusYouthCatalog, GrantAnnouncementCatalog | Üstüne danışmanın elle girdiği katalog verisi eklenmiş |
| AppGrantSources | GrantSourceCatalog | Aynı |
| AppGrantStageTemplates (+ Steps) | GrantStageTemplate | Aynı |
| AppGrantNotificationTemplates, AppNotificationTemplates | GrantNotificationTemplate, NotificationTemplate | Host metin düzenler ve kapatır |
| AppPlatformPackages (+ Features, Permissions) | PackageData | Paket fiyat, limit ve izin tavanları yönetilir |
| AppReleaseNotePublications | ReleaseNotePublication | 🔴 Yalnız tablo **boşken** çalışır: taşınmazsa bütün sürüm notları onaylanmış sayılıp yayınlanır |
| AbpUsers (admin) | Çerçevenin kimlik tohumu | Mevcut admin taşınır; yeni sistem ikinci admin yaratmamalı |
| AbpPermissionGrants | 14 izin geri doldurma tohumu | Kod tarihseldir; **sonucu** bu tablodadır ve o taşınır |

**Yeniden üretilebilir:** OpenIddict istemcileri; izin, özellik ve ayar **tanımları**; deneme verisi tohumları (`App:SeedDemoData`, üretimde kapalı).

**Her koşuda veri onaran tohumlar** (kaynak veride düzenli bozulma kanıtı): GrantApplicationStepRepair (yetim `CurrentStepId`), GrantIssuerBackfill, ProvinceTagNormalization, FundingTrancheIncomeLinkRepair, GrantSourceLinkBackfill, DeletedParentSubtasksCleanup, DeletedProjectTasksCleanup. Son kaynak sürümde **bir kez** koşturulur, sonuç sayılır; nedenleri yeni modelde FK ile kapatılır.

---

## 11. (i) Veri değiştirmiş migration'lar ve kalıcı izleri

Adet: PostgreSQL 164, SQL Server 128. Son: `20261219130939_Hibe_ProgramGecmisi` (PG), `20261219131025_Hibe_ProgramGecmisi` (MS). Adlar SQL Server'a göredir.

| # | Migration | Ne yaptı | Kalıcı iz | Etkilenen tablo |
|---|---|---|---|---|
| 1 | PG `20260731084853_ExtendFeedbackManagement` | Geri bildirim numarası | — | AppFeedbacks |
| 2 | `20260812131556_Add_TaskCodeWatcherPlanning` | Görevleri kiracı içinde numaraladı | — | AppTasks |
| 3 | `20260814141704_Add_Notification_Hierarchy` | Kategori, önem, grup türetti; `LastOccurredAt = CreationTime` | Saat tabanı karışık kaldı (S8) | AppNotifications |
| 4 | `20260817125419_A1_DocumentsCore` | Son ekten `AppDocumentFiles` üretti (`Id = VersionGroupId`); kaynakta silinmişlik süzülmedi | Silinmiş belgeler canlanmış olabilir (Y18) | AppDocumentFiles |
| 5 | `20260817135225_B1_Compliance` | `AccessLogs.DocumentFileId` | — | AppDocumentAccessLogs |
| 6 | `20260824162308_ProjectCoverAndAttachments` | `ProjectAttachments.TenantId` | — | AppProjectAttachments |
| 7 | `20260826103956_ProjectCategoryDefinitions` | Enum → 3 sistem kategorisi | Kısmen kayıplı | AppProjectCategories, AppProjects |
| 8 | 🔴 `20260901111114_AddFxLedgerFields` | **Bütün** gider ve gelirlerde `BookAmount = Amount`, `BookRate = 1` | TRY dışı satır varsa yanlış ve sessiz (S6, S18; KARAR K-08) | AppExpenses, AppIncomeEntries |
| 9 | `20260905205359_RenameDemoRequestsToRegistrationRequests` | Tablo adı; 7 sütun düştü | Düşen veri **geri gelmez** | AppRegistrationRequests |
| 10 | `20260914085403_AddTenantProfileLegalIdentity` | Yasal kimliği taleplerden ve kiracı adından doldurdu | Tahminî değer olabilir (S9) | AppTenantProfiles |
| 11 | `20261010072319_Precision_ProjectCode_DigestFlag` | Hassasiyet, tekil proje kodu, `Digest = Email` | — | AppProjects (kod); diğerleri 07'de adıyla yazılı değil |
| 12 | `20261010110543_Add_TenantId_To_ChildEntities` | 5 çocuk tabloda `TenantId` | — | 07'de adıyla yazılı değil (5 çocuk tablo) |
| 13 | `20261029101451_AddGrantNotificationEscalation` | `StatusChangedAt` | Yaklaşık değer | 07'de adıyla yazılı değil (hibe) |
| 14 | `20261031121829_AddGrantDocumentSignatureChecks` | İmza/kaşe bayrağı, ada göre `LIKE` | Tahminî | AppGrantApplicationDocumentVersions |
| 15 | 🔴 `20261211114429_Fix_TaskNumberUnique` | Yinelenen ve ≤ 0 görev numaralarını yeniden verdi | **Geri alınamaz**; eski GRV kodu kaybolur | AppTasks |

- #8 için 03 raporu PostgreSQL kimliğini (`20260901111056_…`) anar; aynı migration'ın iki sağlayıcıdaki adıdır, çelişki değildir.
- "Etkilenen tablo" sütunu bu ekin çıkarımıdır. #5, #11, #12 ve #13'te tablo adları 07'de tek tek yazılı değildir: **DOĞRULANMADI**, migration dosyasından teyit edilmelidir.
- Ayrıca `AppFirmParameterDefinitions` üzerinde birkaç metin ve bayrak güncellemesi; yapısal düşüşler: `20260815180807_Drop_ProjectAnalyses`, `20260826130238_DropProjectDuration`, `20261204180030_Add_ProjectStatus` (IsApproved düştü). `Down` yöntemlerinin tamamı okunmadı: DOĞRULANMADI.
- `AppFeedbackNumberSeq` dizisi EF modelinde yoktur, yalnız migration'da yaratılır (MS `20260811121727_Add_FeedbackNumberSequence`). Modelden şema üreten araç bunu kaçırır.
- **Kesimden önce canlı şema son migration'da olmalı** (G0). Proje notlarına göre Aralık migration'larının çoğu canlıda değildir; #15 dahil (EK-C S1). #15 koşmadan önce eski `(TaskId, Number)` çiftleri dökülür; yazışmalarda geçen eski kodlar yalnız böyle çözülür.

---

## 12. ABP ve OpenIddict tabloları (35)

07 §2.4 ile 05 §1.1 ayrı ayrı hüküm vermiştir. İkisi de yazılmıştır; **ÇELİŞKİ** sütunu farkın niteliğini söyler ("söz" = aynı niyet, farklı sözcük; "öz" = sonucu değiştiren fark).

| Tablo | 07 hükmü | 05 hükmü | Çelişki | Not | Doğrulama ölçütü | Veri olayı |
|---|---|---|---|---|---|---|
| AbpTenants | DÖNÜŞTÜR | TAŞI, Id aynı; silinmişler dahil | söz | Kimlik aynen; adlar kurum profiliyle birleşir. Silme yumuşaktır ve temizlik yapmaz (KARAR K-06) | Canlı ve silinmiş sayısı (S29); S9 | G2 → G3 · Kurum |
| AbpTenantConnectionStrings | ÖLÇ → BIRAK | SAY | yok | Satır varsa ayrı kiracı veritabanı vardır ve plan değişir | S11 = 0 | G0 ölçüm |
| AbpUsers | DÖNÜŞTÜR | TAŞI, Id aynı kalsın | söz | `PasswordHash`, `SecurityStamp` aynen; normalleştirilmiş adlar doğrulanır. Kiracılar arası yinelenen ad ve e-posta olabilir (temizleyici canlıda hiç koşmamış görünüyor). KARAR K-24 | Kurum başına kullanıcı sayısı; her rolden bir hesapla giriş; yinelenen ad 0 (S7) | G2 → G3 · Kimlik |
| AbpRoles | TAŞI | TAŞI | yok | Belge alan izinleri rol **adına** bağlı | Kurum başına rol sayısı | G2 |
| AbpUserRoles | TAŞI | TAŞI | yok | | Kullanıcı başına rol kümesi eşit | G2 |
| AbpRoleClaims | TAŞI | Satır sayısına bak; boş beklenir (DOĞRULANMADI) | söz | | S30 | G0 ölçüm → G2 |
| AbpUserClaims | TAŞI | Satır sayısına bak; boş beklenir (DOĞRULANMADI) | söz | | S30 | G0 ölçüm → G2 |
| AbpUserLogins | TAŞI | Satır sayısına bak; boş beklenir (DOĞRULANMADI) | söz | Harici giriş bağı | S30 | G0 ölçüm → G2 |
| AbpUserTokens | ÖLÇ | Satır sayısına bak; boş beklenir (DOĞRULANMADI) | yok | 2FA ve oturum belirteçleri; kullanım DOĞRULANMADI | S30 | G0 ölçüm |
| AbpOrganizationUnits | ÖLÇ (satır yoksa BIRAK) | Satır sayısına bak | yok | Uygulamada kullanım DOĞRULANMADI | S30 | G0 ölçüm |
| AbpUserOrganizationUnits | ÖLÇ (satır yoksa BIRAK) | Satır sayısına bak | yok | | S30 | G0 ölçüm |
| AbpOrganizationUnitRoles | ÖLÇ (satır yoksa BIRAK) | Satır sayısına bak | yok | | S30 | G0 ölçüm |
| AbpClaimTypes | ÖLÇ → BIRAK | Satır sayısına bak; boş beklenir (DOĞRULANMADI) | yok | | S30 | G0 ölçüm |
| AbpLinkUsers | ÖLÇ → BIRAK | Satır sayısına bak | yok | | S30 | G0 ölçüm |
| AbpUserDelegations | ÖLÇ → BIRAK | Satır sayısına bak | yok | | S30 | G0 ölçüm |
| AbpPermissionGrants | DÖNÜŞTÜR | TAŞI ve çevir | söz | Yeni izin adlarına eşleme tablosu şart; eşlenmeyen satır raporlanır. `ProviderKey` rolde rol **adı**, kullanıcıda GUID metni. İzin geri doldurma tohumlarının sonucu buradadır | Kullanıcı × izin etkin kümesi eski/yeni farkı 0 | G2 → G3 · Kimlik |
| AbpPermissions | YENİDEN ÜRET | TAŞIMA | söz | Koddan yazılır | Uygulama açılışı | kopyalanmaz |
| AbpPermissionGroups | YENİDEN ÜRET | TAŞIMA | söz | | Uygulama açılışı | kopyalanmaz |
| AbpSettings | DÖNÜŞTÜR | SEÇEREK TAŞI | söz | Kullanıcı ve kurum tercihleri + "bir kez koştu" bayrakları + son özet zamanı (§9). Gizli ayarlar ortam değişkenine. Menü düzeni, iğne, kayıtlı görünüm: KARAR K-14 | Ad × kapsam dağılımı (S33); 8 bayrak (S34) | G2 → G3 · Kabuk |
| AbpSettingDefinitions | YENİDEN ÜRET | TAŞIMA | söz | | Uygulama açılışı | kopyalanmaz |
| AbpFeatures | YENİDEN ÜRET | TAŞIMA | söz | | Uygulama açılışı | kopyalanmaz |
| AbpFeatureGroups | YENİDEN ÜRET | TAŞIMA | söz | | Uygulama açılışı | kopyalanmaz |
| AbpFeatureValues | TAŞI | TAŞI ama paketle karşılaştır | söz | Kurum ve paket değerleri; paketle sapma olabilir (Y12) | Kapsam × ad dağılımı (S35) | G2 |
| AbpAuditLogs | ARŞİVLE | SALT OKUNUR ARŞİV | yok | 🔴 `TelemetryRetentionWorker` süreden eski bütün satırları siler (`Platform.Telemetry.RetentionDays`: varsayılan 90, en az 7, en çok 3650 gün). Taşımayı beklemeden süre yükseltilir (KARAR K-13) | Sayı ve en eski tarih (S32) | G0 önlem → G2 (+arşiv) |
| AbpAuditLogActions | ARŞİVLE | SALT OKUNUR ARŞİV | yok | Üst kayıtla silinir | Sayı | G2 (+arşiv) |
| AbpAuditLogExcelFiles | BIRAK | TAŞIMA | yok | | — | kopyalanmaz |
| AbpEntityChanges | DÖNÜŞTÜR | SALT OKUNUR ARŞİV | **öz** | Görev geçmişi ekranı **buradan okur** (`A/Tasks/TaskAppService.cs:1297-1302`); 02 de görev geçmişine dönüştürmeyi önerir. Denetim günlüğüne **Cascade** bağlıdır: 90 günde alan geçmişi yok olur (07'de kodla kanıtlı; 09 ve 10 "alt satır silinmesi DOĞRULANMADI" der). `EntityTypeFullName` tam sınıf adı → eşleme sözlüğü | Sınıf adı başına sayı, ilk ve son tarih (S12) | G0 önlem → G2 → G3 · Görev |
| AbpEntityPropertyChanges | DÖNÜŞTÜR | SALT OKUNUR ARŞİV | **öz** | Yukarıdakiyle birlikte: alan, eski değer, yeni değer | Değişiklik başına alan sayısı | G0 önlem → G2 → G3 · Görev |
| AbpSecurityLogs | ARŞİVLE | ARŞİV | yok | Giriş denemeleri; kişisel veri | Sayı | G2 (+arşiv) |
| AbpSessions | BIRAK | TAŞIMA | yok | Kullanıcılar yeniden giriş yapar (KARAR K-15) | — | G1'de bırakılır |
| AbpBackgroundJobs | BIRAK | TAŞIMA | yok | Önce kuyruk boşaltılır | Kesimde bekleyen 0 (S11, S37) | G1'de bırakılır |
| OpenIddictApplications | YENİDEN ÜRET | TAŞIMA, yeniden üret | yok | Yapılandırmadan (`OpenIddict:Applications:*`) | Uygulama açılışı | kopyalanmaz |
| OpenIddictScopes | YENİDEN ÜRET | TAŞIMA, yeniden üret | yok | | Uygulama açılışı | kopyalanmaz |
| OpenIddictAuthorizations | BIRAK | TAŞIMA, yeniden üret | söz | Oturum verisi; yeniden üretilecek içerik yoktur | — | G1'de bırakılır |
| OpenIddictTokens | BIRAK | TAŞIMA, yeniden üret | söz | | — | G1'de bırakılır |

05'in ek uyarıları: boş olmayan `ExtraProperties` sayılmalı (Y15); parola özetinin biçimi ilk bayttan denetlenmeli (S31); eski e-posta ve ad çakışmaları kesimden önce çözülmeli (S7).

---

## 13. Sayım ve 07 ile karşılaştırma

Aşağıdaki sayılar bu ekin §2 tablolarındaki satırlardan betikle sayılmıştır.

| Hüküm | Bu ek (§2) | 07'nin verdiği | Fark |
|---|---|---|---|
| TAŞI | 154 | 154 | 0 |
| DÖNÜŞTÜR | 19 | 19 | 0 |
| ARŞİVLE | 15 | 15 | 0 |
| BIRAK | 4 | 4 | 0 |
| **Toplam** | **192** | **192** | **0** |

| Özellik | Bu ek | 07 |
|---|---|---|
| MT ✓ (`IMultiTenant`) | 155 | 155 |
| MT sütun | 5 | 5 |
| MT hayır | 32 | 32 |
| Yumuşak silme ✓ | 119 | 119 |

**Alan başına satır:** Agreements 1 · Ai 14 · AssetRelations 1 · Billing 2 · Calendars 5 · CashAccounts 1 · CashMovements 1 · Consents 1 · CustomerLedger 1 · Customers 1 · Dashboard 1 · DataTransfers 3 · Documents 32 · DynamicAssets 7 · ExchangeRates 1 · Expenses 1 · Feedbacks 5 · FxRevaluations 2 · Grants 60 · Incomes 1 · Invoices 3 · IssueTasks 1 · Macros 2 · Notifications 4 · ProjectBudgets 5 · Projects 9 · RegistrationRequests 1 · ReleaseNotes 1 · Tasks 19 · Telemetry 1 · Tenants 5 = 192.

**ABP ve OpenIddict (§12):** 35 satır · DÖNÜŞTÜR 6 · ÖLÇ → BIRAK 4 · TAŞI 6 · ÖLÇ 4 · YENİDEN ÜRET 7 · ARŞİVLE 3 · BIRAK 5. 07 §2.4'teki dağılımla (DÖNÜŞTÜR 6 · TAŞI 6 · ÖLÇ 4 · ÖLÇ → BIRAK 4 · YENİDEN ÜRET 7 · ARŞİVLE 3 · BIRAK 5 = 35) karşılaştırıldı.

**Genel toplam:** 192 + 35 = 227.

**Sonuç:** fark yok. Hüküm başına satır sayıları 07'nin dağılımıyla bire bir aynıdır.

---

## 14. Raporlar arası çelişkiler ve açık hükümler

| # | Tablo | Kaynaklar ne diyor | Durum |
|---|---|---|---|
| 1 | AiDraftBatches | 07 TAŞI · 06 "taşıma (ölü tablo)" | S41 ile ölçülür; 0 satırsa BIRAK önerilir |
| 2 | AiDecisionTraces | 07 ARŞİVLE · 06 "metinler taşınmaz" · KARAR K-13 "hiçbir şey silinmez" | Hukuk görüşü (KARAR K-13, KARAR K-27) |
| 3 | AiProviderConfigs | 07 DÖNÜŞTÜR · 06 kiracı kayıtları "taşıma, sil" | S40; KARAR K-05 |
| 4 | AppCustomers | 07 DÖNÜŞTÜR · 03 "TAŞI (sadeleştirilmiş)" | Söz farkı; kural aynı |
| 5 | AppGrantScrapeRuns | 07 ARŞİVLE · 10 "gönderildi" hafızası | Son koşu kaynak başına taşınmalı |
| 6 | AppWebhookDeliveryLogs | 07 BIRAK · 04 "yalnız sonuç; gövde kullanıcı kararı" · KARAR K-13 | Hukuk görüşü |
| 7 | AppMacroSettings, AppMacroUsageDaily | 07 TAŞI / ARŞİVLE · 08 ve mimari belge "tanım arşive, sayaç taşınmaz" · KARAR K-21 önce sayaç ölçülsün | S38; KARAR K-21 |
| 8 | AppDashboardLayouts | 07 TAŞI · 08 "kalan kartlar için taşı" · mimari belge "taşınmaz, kalkar" | Ürün sahibi kararı |
| 9 | AppDocumentRules, RuleConditions, RuleActions, RuleRuns, AppDocumentIntegrations | 07 TAŞI (RuleRuns ARŞİVLE) · 04 §9.10 ve mimari belge "kalkar, arşive" | S41 |
| 10 | AppEntityLinks | 07 DÖNÜŞTÜR · 04 "çağıran bulunamadı" | S12, S41 |
| 11 | AppGrantReportRules | 07 TAŞI · 01 "veri giriliyor, tüketen yok" | Taşınır; kullanımı Hamle 3'te karar |
| 12 | AppGrantLeads, AppGrantLearningEvents, AppFirmProfileSnapshots | 07 TAŞI · 01 #16 "saklama süresi geçmişi taşıma" · KARAR K-13 | Hukuk görüşü |
| 13 | AppGrantRecommendations, AppGrantCallDailyStats | 07 TAŞI · README §4 madde 8 ve 06 "türetilmiş veri yeniden üretilir" | Söz farkı: ham olay ve kullanıcı tepkisi taşınır, puan yeniden hesaplanır |
| 14 | AppGrantStageTemplates (+ Steps) | 07 TAŞI · 01 şablon sayfası BELİRSİZ | Veri taşınır; ekran kararı EK-A |
| 15 | AbpEntityChanges, AbpEntityPropertyChanges | 07 DÖNÜŞTÜR · 05 SALT OKUNUR ARŞİV · 02 görev geçmişine dönüştür | **Öz farkı**; ürün sahibi kararı |
| 16 | AbpUsers, AbpTenants, AbpPermissionGrants, AbpSettings, AbpUserLogins, AbpUserClaims, AbpRoleClaims, OpenIddictAuthorizations, OpenIddictTokens ve tanım tabloları | 07 ile 05 farklı sözcük kullanır | Söz farkı (§12) |
| 17 | AppTaskAttachments | 04 "`TenantId` yok" · 07 ve model anlık görüntüsü "var" | Anlık görüntü 07'yi doğrular |
| 18 | AppTaskFormLinks | 02 "`TenantId` yok" · 07 ve anlık görüntü "var" | Anlık görüntü 07'yi doğrular |
| 19 | AppTaskDocuments | 02 yumuşak silme DOĞRULANMADI · 07 ve anlık görüntü `IsDeleted` var | Kapandı |
| 20 | AppFirmDataExtractions | 04 "dosya adı yazar" · anlık görüntüde `StoredFileName` yok | §8; dosya belgeler modülünde durur (DOĞRULANMADI) |
| 21 | Denetim günlüğü basamaklı silme | 07 kodla kanıtlı (SnapMS:17031-17035) · 09 ve 10 DOĞRULANMADI | 07 geçerli |
| 22 | Kur migration'ının kimliği | 03 `20260901111056` (PG) · 07 `20260901111114` (MS) | Çelişki değil |

**Hüküm verilemeyen kendi tablosu yoktur:** 192 satırın hepsinde 07 hükmü vardır. Çerçeve tablolarında 8 satır ölçüme bağlıdır (ÖLÇ 4, ÖLÇ → BIRAK 4). Canlıda bu tabloların hiçbirinin satır sayısı ölçülmemiştir.
