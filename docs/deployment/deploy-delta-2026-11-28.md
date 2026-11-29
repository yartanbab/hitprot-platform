# Deploy delta — 2026-11-28 (`a7d76ad2` → `2a02a618`)

Canlı 2026‑11‑28'de ölçüldü: **`a7d76ad2`** (18 Kasım paketi, `deploy-delta-2026-11-18.md`). 19 Kasım paketi
(`ebe03e4b`, `deploy-delta-2026-11-19.md`) **hiç yüklenmedi**; bu paket onun içeriğini de taşır, `ebe03e4b`
yüklenmez (eski klasöre `ESKI-YUKLEME.txt` kondu).

Paket: `Apya-Yayin-2a02a618.zip` (118.415.763 bayt, 4.641 girdi) ve `Apya-DbMigrator-2a02a618.zip`
(58.562.096 bayt, 456 girdi), Masaüstü `Apya-Yayin-2026-11-28\`. Sıra klasördeki `OKU-BENI.txt`'te.
Korunacak dosyalar ve Plesk tarifleri için önceki belgeler geçerli. `appsettings*.json` ve `web.config`
değişikliği yok.

#980 (hibe eksik parametreleri + görsel adresi, 15 sütun) bu pakette **yok**; bir sonraki pakete kalır.

---

## 🔴 Şema değişikliği VAR → DbMigrator ŞART

| SQL Server | PostgreSQL | Ne |
|---|---|---|
| `20261120105726_Add_GrantApplicantTypes` | `20261120105759_…` | `AppGrants.EligibleApplicantTypes`, `ClosedToPlatformApplicants` (#958) |
| `20261121072831_Add_GrantPriorityGroupWeight` | `20261121072842_…` | `AppGrantMatchWeights.PriorityGroupMultiplier` (#961) |
| `20261121144011_Add_GrantRecommendationEvents` | `20261121143958_…` | `AppGrantRecommendationEvents` tablosu (#966) |

Toplam: SQL Server **106**, PostgreSQL **142**. DbMigrator atlanırsa `AppGrants`'taki yeni sütunlar olmadığı için
hibe programını okuyan her ekran hata verir.

Tohumlar (DbMigrator'da):
- **Kamu borcu şartı** (`has_public_debt`) Türkiye kamu programlarına (#963). Boş veritabanında 97 program.
- **İzin** `Platform.DataTransfer.FullParameters` (#967).
- **Kullanıcı adı tekilleştirme** (`DuplicateUserNameRenamer`, #954): aynı adı taşıyanlardan host hesabı (yoksa en
  eskisi) korunur, ötekiler `ad.<kiracı-slug>` olur. Silinmiş kullanıcılar ve silinmiş kiracılar sayılmaz.
  🔴 Kurulumdan **önce** canlıda `ayar-dogrula.bat` 8. bölüm ile ölçülür; 0 değilse kişilere haber verilir.

`ayar-dogrula.ps1` bu pakete göre güncellendi: 5. bölüm 18 Kasım'ın 5 + bu paketin 3 migration'ı, toplam 106;
yeni 8. bölüm sütunlar, olay tablosu, kamu borcu ölçütü olan program sayısı, tam parametreli Excel izni ve
kullanıcı adı çakışması.

---

## Bu pakette yeni (#945–#979)

19 Kasım paketinin içeriği (#945–#951) için `deploy-delta-2026-11-19.md`. Onun üzerine:

| PR | Ne |
|---|---|
| #953 | fix(giriş): silinmiş kiracıların kullanıcıları giriş adayı sayılmaz |
| #954 | feat(kimlik): kullanıcı adı sistem genelinde tekil, yönetici adı e-postadan (tohum) |
| #956 | fix(izinler): yeni özelliklerin kiracı/kullanıcı izin eksikleri kapatıldı |
| #952 | fix(hibe): sihirbaz kapanmış çağrıyı gönderimden önce söyler |
| #958 | feat(hibe): kurum türüne açık olmayan programlar önerilmez (**şema**) |
| #960 | feat(hibe): proje deneyimi şirket profilinde de girilir |
| #961 | feat(hibe): kadın/genç girişimci beyanı uyum puanına girer (**şema**) |
| #962 | refactor(fatura): liste sıralaması açık eşlemeyle |
| #963 | feat(hibe): Türkiye kamu programlarına kamu borcu şartı (tohum) |
| #966 | feat(hibe): İlgilenmiyorum gerekçesi ve değişmez öneri olayları (**şema**) |
| #967 | feat(aktarım): hibe programları tüm parametreleriyle Excel'den (izin tohumu) |
| #968 | feat(aktarım): proje ve görevler tüm parametreleriyle Excel'den |
| #969 | feat(hibe): İlgilenmiyorum ekranları, Kapattıklarım ve Geri al |
| #970 | feat(aktarım): gider, gelir ve fatura tüm parametreleriyle Excel'den |
| #971 | fix(hibe): sihirbazda adım tiki yalnız dolu adıma konur |
| #972 | refactor(bütçe): beş eşleme AutoMapper'dan Mapperly'ye |
| #973 | fix(aktarım): gider ve gelirde aynı dosya iki kez işlenmez |
| #975 | feat(paket): süreli deneme altyapısı (Faz 1 · PR-1; ekranda kapı yok) |
| #976 | fix(hibe): ön değerlendirme talebinden açılan müşteri giriş yapabilir |
| #977 | feat(hibe): çağrı aktarımında tüm program parametreleri sütun olarak |
| #978 | test(giriş): kiracı bulucu testleri tekil kullanıcı adı kuralıyla uyumlu |
| #979 | fix(hibe): çağrı içe aktarma penceresinin açıklaması |
| #957 #959 #964 #965 | sürüm notu maddeleri |
| #955 #974 | belge |

Sürüm notu: **2026.11.15** artık **26 madde** (canlıda 13), host onayı bekler.

---

## Deploy sonrası

1. `kurulum-dogrulama.txt`: 5. bölüm 5/5 ve 3/3, toplam 106, son `20261121144011_Add_GrantRecommendationEvents`;
   1. bölüm `Apya.Platform.EntityFrameworkCore.SqlServer.dll` 14.874.112 bayt, `1.0.0+2a02a618`; 8. bölüm sütunlar
   ve tablo VAR, kamu borcu ölçütü 97 civarı, izin > 0, çakışma 0.
2. `app_offline.htm` kaldırıldıktan sonra `/health/ready` 200, `/Account/Login` 200.
3. `/Admin/ReleaseNotes`: **2026.11.15** onayı (ve hâlâ bekliyorsa 2026.11.06, 2026.11.11).
4. Host ayarları (Hibeler > Parametre tanımları; tohum mevcut tanıma dokunmaz): Proje deneyimi > Kimler için =
   Herkes; isteğe bağlı Kadın/Genç girişimci = Skor, Vadesi geçmiş kamu borcu = Eleme.
5. Davranış: beyansız kurumda Türkiye kamu çağrılarının çoğu "Koşullu" görünür (canlıda 72–92 bekleniyor).
6. 18 Kasım'dan kalan: yapay zekâyla görev oluşturma ve geri bildirim AI ön analizini bir kez deneyin.

## Doğrulama (paket üretimi)
- **Testler:** test DLL'leri `6d1b44c8` damgalı; `2a02a618` farkı iki yerelleştirme satırı (#979) ve #978'in test
  düzeltmesi (koşuda uygulanmıştı). RAM bekçisiyle sınıf sınıf, TRX ile sayıldı: Domain **508**, Application
  **326**, EF **1.073**, Web **1.249**; düşen 0. 🔑 Web'de üç sınıf (MenuLayoutPage, RegistrationRequestPages,
  Smoke) 2 GB yığın sınırında uygulama başlarken `OutOfMemoryException` verdi (1 ms'de düşüş); tek tek ve
  3 GB sınırla hepsi geçti. Takılmaya karşı `--Blame:CollectHangDump;TestTimeout=10m` eklendi.
- **Release:** önce bekçide `-m:1` ile Web + DbMigrator ön yayını (tepe %94, ilk deneme %95'te kesildi), sonra
  `RunAnalyzers=false`, `MSBUILDDISABLENODEREUSE=1` ortam değişkenleriyle `publish-release.ps1 -SkipTests`
  (tepe %90).
- **ZIP:** ters eğik çizgi 0, `web.config` / `migrate.bat` kökte; DbMigrator 443 dosya (kökte 412 DLL). İki
  pakette runtime; `pfx` ve secrets yok (eşleşen tek ad `Microsoft.Extensions.Configuration.UserSecrets.dll`);
  `web.config` XML ile `OutOfProcess`, `processPath` `.\Apya.Platform.Web.exe` (betiğin InProcess uyarısı
  bilinen yanlış alarm).
- **İçerik:** sürüm damgası iki pakette `1.0.0+2a02a618`. Migration'lar iki pakette SQL Server **106**,
  PostgreSQL **142**, son `20261121144011_Add_GrantRecommendationEvents`. 2026.11.15 notu ve yeni maddeleri
  `Application.Contracts.dll`'de. Depoda izlenen 251 statik dosya (`Pages/**/*.js|css` + `wwwroot`, libs ve
  dynamic-assets hariç) pakettekiyle bayt bayt aynı.
- **DbMigrator uçtan uca:** ZIP'ten açılıp boş geçici yerel SQL Server veritabanına çalıştırıldı: 106 migration +
  tohumlar, çıkış 0, `Successfully completed all database migrations.` (137 sn; yalnız ilk saniyedeki
  `AbpFeatureGroups`/`AbpPermissionGroups`/`AbpSettingDefinitions` hataları, tablolar kurulmadan sorgulanan
  dinamik depolar). Sunucu klasör düzeni taklit edilerek `ayar-dogrula.ps1`: bağlantı, 5/5, 3/3, toplam 106;
  8. bölüm sütunlar, çarpan ve olay tablosu VAR, kamu borcu ölçütü **97** program, tam parametreli Excel izni 1,
  kullanıcı adı çakışması 0.
- **Uygulama:** Web ZIP'i açılıp Production kipinde (geçici pfx) aynı veritabanıyla açıldı: `/health/ready` 200,
  `/Account/Login` 200. Tohum yöneticisiyle girişte 33 adres 200: Makro, Projeler, Görevler, Faturalar,
  Giderler, Gelirler, Belgeler, Takvim, Kurlar, İçe/Dışa Aktarma, Kurum Profili, Kurumsal Veriler ve içe
  aktarması, Hibeler (Katalog, Detay, DetailHost, Parametreler, Eşleşme ağırlıkları, ParameterCriteria,
  FirmParameters, Talepler, Başvurular, Huni, Bugün, Akış, Kaynaklar, Leads), Geri bildirim, sürüm notları
  (2026.11.15 görünüyor) ve `api/app/project|invoice|expense`. Log'da `ERR`/`FTL` 0. Geçici veritabanı ve
  sertifika silindi; paylaşılan yerel veritabanı kullanılmadı.
- **Denenmedi:** kurumlu veride "Koşullu" çağrı sayısı, gerçek Excel içe aktarma, telefon görünümü.
