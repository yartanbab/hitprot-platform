# Deploy delta — 2026-12-07 (`a7d76ad2` → `552409ce`)

Canlı 2026‑12‑07'de ölçüldü: **`a7d76ad2`** (18 Kasım paketi, `deploy-delta-2026-11-18.md`). 28 Kasım paketi
(`2a02a618`, `deploy-delta-2026-11-28.md`) **hiç yüklenmedi**; bu paket onun içeriğini de taşır. 28 Kasım ve 5 Aralık
klasörlerine `ESKI-YUKLEME.txt` kondu, onlar yüklenmez.

Paket: `Apya-Yayin-552409ce.zip` (119.391.505 bayt) ve `Apya-DbMigrator-552409ce.zip` (59.410.538 bayt), Masaüstü
`Apya-Yayin-2026-12-07\`. Sıra klasördeki `OKU-BENI.txt`'te. Korunacak dosyalar ve Plesk tarifleri için önceki
belgeler geçerli. `appsettings*.json` ve `web.config` değişikliği yok.

---

## 🔴 Kurulumdan ÖNCE ölçülecek iki çakışma

`ayar-dogrula.bat` canlıda çalıştırılır, iki satır okunur:

1. **8. bölüm — yeniden adlandırılacak kullanıcı** (#954, 28 Kasım paketinden). Kullanıcı adı artık sistem genelinde
   tekil; DbMigrator sonunda aynı adı taşıyan hesaplardan host hesabı (yoksa en eskisi) korunur, ötekiler
   `ad.<kiracı-slug>` olur ve oturumları kapanır. 0 değilse kişilere önceden haber verilir.
2. **9. bölüm — e-posta çakışması** (#1021). E-posta artık bütün kiracılarda tekil. Mevcut çakışmalara **dokunulmaz**,
   hesaplar çalışmaya devam eder; yalnız bu adreslerle yeni hesap açılamaz. DbMigrator çakışmaları maskeli olarak
   log'a yazar. Hangi hesabın adresinin değişeceğine insan karar verir. Ayrıntılı liste SQL'i #1021'in gövdesinde.

## 🔴 Yayın günü duyurulacak

- **Yapay zekâ kurum izniyle çalışır** (#1024). Mevcut kurumların hepsinde yapay zekâ özellikleri yayından sonra
  **kapalı** başlar; her kurumun yöneticisi izni bir kez verir. Duyuru yayından önce gider. İzin metni hukuk
  görüşündedir.

---

## 🔴 Şema değişikliği VAR → DbMigrator ŞART

28 Kasım paketinin üç migration'ı (`deploy-delta-2026-11-28.md`) ve bu paketin on dördü, toplam **17**:

| SQL Server | PostgreSQL | Ne |
|---|---|---|
| `20261120105726_Add_GrantApplicantTypes` | `20261120105759_…` | #958 (28 Kasım) |
| `20261121072831_Add_GrantPriorityGroupWeight` | `20261121072842_…` | #961 (28 Kasım) |
| `20261121144011_Add_GrantRecommendationEvents` | `20261121143958_…` | #966 (28 Kasım) |
| `20261128101109_Add_GrantParticipationVerificationAndImages` | `20261128101422_…` | `AppGrants` / `AppGrantCalls` 15 sütun (#980) |
| `20261129225514_Add_FirmParameterHelp` | `20261129225542_…` | parametre yardımı: `Guidance`, `Example`, `Placeholder` (#985) |
| `20261129235206_Add_FirmParameterRecords` | `20261129235215_…` | `AppFirmParameterRecords` tablosu (#986) |
| `20261130004433_Retire_FirmLongTextLists` | `20261130004441_…` | eski uzun metin listeleri (veri, #986) |
| `20261130020736_Add_FirmParameterOptionsSource` | `20261130020744_…` | `OptionsSource` (#987) |
| `20261130025405_Add_GrantPreferenceWeights` | `20261130025423_…` | tercih çarpanları (#988) |
| `20261130142042_Add_GrantLearningData` | `20261130142114_…` | `AppFirmProfileSnapshots`, `AppGrantLearningEvents` (#989) |
| `20261130162818_Add_AiProviderEndpoint` | `20261130162828_…` | `AiProviderConfigs.Endpoint` (#991) |
| `20261130171544_Allow_DocumentRecordLists` | `20261130171602_…` | belgeden liste satırı (veri, #992) |
| `20261202125519_Add_GrantSourceItems` | `20261202125449_…` | `AppGrantSourceItems`, `ListFingerprint` (#1004) |
| `20261203140030_Add_GrantSourceProfile` | `20261203140000_…` | kaynak türü, güvenilirlik, sıklık (#1006) |
| `20261204180030_Add_ProjectStatus` | `20261204180000_…` | `AppProjects.Status`, `StatusReason`; `IsApproved` kalkar (#1020) |
| `20261206112812_Add_Grant_UnspecifiedFlags` | `20261206112756_…` | `AppGrants.SupportRateUnspecified`, `ProjectDurationUnspecified` (#1039) |
| `20261206120030_Fix_FirmParameterMatchClaims` | `20261206120000_…` | kurum parametresi eşleşme düzeltmesi (veri, #1040) |

Toplam: SQL Server **120**, PostgreSQL **156**. Mevcut projeler göçte **Devam ediyor** olur.

Tohumlar (DbMigrator'da): 28 Kasım'ınkiler (kamu borcu şartı, tam parametreli Excel izni, kullanıcı adı
tekilleştirme) + **132 hibe kaynağı** (#1006; 21'i pasif) + **e-posta çakışma raporu** (#1021, yalnız log).
#1014 ile DbMigrator hata alınca artık sıfır olmayan çıkış koduyla çıkar; başarı yine log'daki
`Successfully completed all database migrations.` satırından okunur.

---

## 🔴 Yayından sonra kendiliğinden başlayan işler

- **Hibe kaynağı taraması** (#1004, #1006): her gün 08:00'den sonra, host'un yapay zekâ anahtarıyla, günlük
  200.000 token tavanıyla. Kota dolunca koşu durur.
- **Otomatik yayın** (#1007): taranan çağrı resmi kaynaktan, geçerli adresle, ileri son tarihle ve yüksek güvenle
  gelirse Açık yayınlanır; saatlik duyuru işi uygun kurumlara bildirim gönderir. Kapatma anahtarı: kaynağın
  güvenilirliğini Resmi'den düşürmek. Otomatik kapatma YOK.
- **Günlük özet** (#1008): host'ta hibe düzenleme izni olan kullanıcılara günde bir bildirim.
- Masaüstündeki `apya-hibe-gunluk-tarama` zamanlanmış görevi uygulama içi tarama canlıda doğrulandıktan sonra
  kapatılır (aynı işi iki kez yapmasın).

---

## Bu pakette yeni

28 Kasım paketinin içeriği (#945–#979) için `deploy-delta-2026-11-28.md`. Onun üzerine:

| PR | Ne |
|---|---|
| #980 | feat(hibe): katılım, kapsam, çağrı doğrulama ve görsel adresi parametreleri |
| #981 | docs(yayın): deploy delta 2026-11-28 — paket 2a02a618 (#945–#979, 3 migration) |
| #982 | fix(hibe): Çağrılar ekranı iskelette kalıyordu — Index.js bozulmuştu |
| #983 | fix(etkinlik): dışa aktarma ekranı 10 sn "Yükleniyor…" ile kilitliyordu |
| #984 | fix(kurum verisi): belgeden okumada alıntı değeri gösteren metni alsın |
| #985 | feat(kurum): Kurumsal Veriler'de alan yardımı — ⓘ kartı, kutu içi örnek, Örnek göster (ŞEMA) |
| #986 | feat(kurum): kayıt listeleri ve eşleştirmeye giren hesaplanan sinyaller — Faz 1–4 (ŞEMA) |
| #987 | feat(kurum): tercihler katalogdan gelen çoklu seçim — Faz 3b PR1 (ŞEMA) |
| #988 | feat(hibe): kurum tercihleri eşleştirmeye girer — Faz 3b PR2 (ŞEMA) |
| #989 | feat(kurum): yapay zekâ geliştirme izni + öneri modeli verisi — Faz 6a (ŞEMA) |
| #990 | feat(hibe): öneri modeli verisinin anonim dışa aktarımı + veri sözlüğü — Faz 6b |
| #991 | feat(ai): "Kendi modelimiz" — OpenAI uyumlu uç sağlayıcısı — Faz 7 (ŞEMA) |
| #992 | feat(kurum): belgeden okumada ortaklık ve dış proje satırları — Faz 5a |
| #993 | feat(kurum): Kurumsal Veriler tüm parametreli Excel — Faz 5b |
| #994 | docs(sürüm notu): 2026.12.01 — Kurumsal Verilerde listeler, hibe tercihleri ve belgeden liste satırı |
| #995 | fix(hibe): otomatik öneri hiç çıkmıyordu — konu sözlüğü köprüsü ve bölge elemesi |
| #997 | feat(hibe): kartta uyum yüzdesi ve "Neden?" penceresi; detayda aynı gerekçe |
| #996 | fix(ai): yapay zekâ ile görev oluşturma — kiracı/proje bağlamı ve merkezi anahtar |
| #998 | feat(hibe): Profili Düzenle Kurumsal Veriler'e götürür |
| #999 | feat(hibe): kurumun tepkisi benzer programların skorunu oynatır |
| #1000 | feat(hibe): host öneri karnesi; danışmanın açtığı takip ilgi sayılmaz |
| #1001 | feat(hibe): az ölçüte dayanan uyum yüzdesi "N ölçüte göre" notuyla gösterilir |
| #1002 | fix(hibe): uyum boyutu "Sektör (NACE)" yerine "Sektör ve konu" |
| #1003 | feat(hibe): fırsat kartının alt kısmı kompakt düzende |
| #1004 | feat(hibe): kaynak sayfalarını yapay zekâ ile tarayıp taslak çağrı üret (+ Claude yanıt düzeltmesi) |
| #1005 | fix(hibe): kartta uzun gerekçe noktayı yalnız bırakmaz |
| #1006 | feat(hibe): kaynak kataloğu, sıklığa göre tarama ve kota durdurması |
| #1007 | feat(hibe): taranan çağrı kurallara uyarsa otomatik yayınlanır |
| #1008 | feat(hibe): günlük tarama özeti host'un hibe ekibine bildirilir |
| #1009 | fix(finans): gelir/gider oluşturma düğmeleri ve pencereleri Create iznine bağlandı |
| #1010 | feat(paket): salt okunur hesapta yazma tek kapıdan kesilir (ücretsiz hesap Faz 1 · PR-2) |
| #1011 | fix(kiracı): Kiracı Yönetimi'nde "Seçenekler (Features)" penceresi açılır |
| #1012 | docs(hibe): katalog programları için kurum türü, proje deneyimi ve kamu borcu önerileri |
| #1013 | docs(hibe): katalog öneri dokümanlarında durum güncellendi |
| #1014 | fix(dbmigrator): hata alınca sıfır olmayan çıkış koduyla çık (S12) |
| #1015 | fix(paket): boş izin listesi kaydedilemez — paket tüm izinlere açılmasın (S11) |
| #1016 | fix(kayıt): reddedilen/kapatılan talebin davet bağlantısı çalışmaz (S10) |
| #1017 | fix(görev): düzenleme formundan durum değişikliği ChangeStatus izni ister (S08) |
| #1018 | fix(fatura): tahsilat tarihi formdan girilir, kasa hareketi o güne yazılır (S03) |
| #1019 | feat(fatura): fatura iptali ve ödeme geri alma (Faz 2) |
| #1020 | feat(proje): proje durumu ve görev durum matrisi (Faz 3) |
| #1021 | feat(kimlik): e-posta adresi bütün kiracılarda tekil (Faz 4) |
| #1023 | fix(kabuk): üst çubuk ve proje şeridi uzun adla taşmıyor |
| #1024 | feat(ai): yapay zekâ aktarım rızası, kişisel veri maskeleme ve 90 gün iz saklama (Faz 5) |
| #1028 | fix(proje): host kurum projesinde görev oluşturamaz, içe aktarma açık nedenle reddeder |
| #1029 | feat(finans): bütçe raporu Finans Merkezi'ne taşındı, Mizan ve yıl sonu değerleme kaldırıldı (Faz 6a-1) |
| #1022 | docs(sürüm notu): 2026.12.05 — proje durumu, fatura iptali, hibe uyum gerekçesi |
| #1025 | fix(proje): özet şeridi iki satır, tek satıra yalnız sığınca iner |
| #1026 | fix(kabuk): şeritli sayfalarda ana kart iki yana yaslı, üst boşluk az |
| #1027 | feat(içe-aktarma): eşleşmeyen değere "bunu mu demek istediniz?" önerisi |
| #1037 | fix(görev): görev kodu (GRV-N) kurum içinde tekil, silinen numara yeniden verilmez |
| #1030 | fix(hibe): az ölçüt notu eksiğin programda mı kurumda mı olduğunu söylüyor |
| #1031 | docs(sürüm notu): 2026.12.05'e #1023–#1029 maddeleri |
| #1034 | feat(görev): Finans her görevde sabit sekme (Genel → Alt Görevler → Dosyalar → Finans) |
| #1039 | feat(hibe): destek oranı ve proje süresi için "Duyuruda belirtilmemiş" işareti |
| #1041 | feat(hibe): "Size uygun" sekmesinde kartlar 3 sütun |
| #1038 | fix(görev): kolon gizlenince boşluk Başlık'a gider; proje görev listesi son tarihe göre sıralı |
| #1042 | fix(bildirim): okunmuş bildirimler 90 yerine 365 gün saklanır |
| #1032 | test(fatura): InvoiceManager_Tests ProjectManager'ı kaydeder |
| #1040 | fix(kurum verileri): kaydedilmemiş profil uyarısı, konsorsiyum Evet/Hayır, iki yanıltıcı açıklama |
| #1035 | fix(görev): tamamlanmış ya da iptal görevde "N gün gecikti" uyarısı çıkmıyor |
| #1036 | feat(görev): görev detayı 15" ekranda kaydırmadan sığar — Açıklama | Yorumlar iki sütun |
| #1043 | feat(bildirim): okunmuş bildirimler zilde ve sayfada görünür kalır |
| #1044 | feat(bildirim): açılışta okunmamışlar sağ üstte alt alta kart olarak |
| #1045 | feat(hibe): son 7 günde yayına giren çağrı kartında "Yeni" rozeti |
| #1033 | fix(görev): tarih alanlarında başlangıç solda, son tarih sağda |
| #1046 | feat(kurum verileri): 8 kart yerine 3 bölüm, tek Kaydet |
| #1047 | feat(hibe): akış başlığı sadeleşti, araç çubuğu tek hizada |
| #1048 | fix(projeler): kartta bütçe yüzdesi ile İlerleme etiketi ayrıştı |
| #1049 | feat(bildirim): sayfada filtre çubuğu ve kategori menüsü gizlendi |
| #1050 | docs(sürüm notu): 2026.12.05 → 2026.12.07, #1030–#1048 maddeleri |
| #1051 | fix(projeler): kartta etiketler Bütçe satırının üstüne taşmıyor |
| #1052 | fix(web): testlerin yakaladığı 3 eksik — bildirim kartı ikonu/saati, hibe "Türkiye'den katılım" gerekçesi, 3 alan adı |

Sürüm notu: **2026.12.07** (21 madde, #1050) ve **2026.12.01** (7 madde) yeni; **2026.11.15** 26 madde (canlıda 13).
Hepsi host onayı bekler. 🔴 2026.12.01'in "APYA yapay zekâsını geliştirme izni" maddesi hukuk görüşü gelene kadar
onaylanmaz.

Açık kalan: `/Grants/TrainingData` iki dışa aktarma ucu aktarım kataloğunda değil (#990'dan beri; sayfa kendi izniyle
korunur, kataloğa almak karar bekliyor). #1037 sonrası mevcut GRV kodu tekrarlarının onarımı/indeksi karar bekliyor.

---

## Deploy sonrası

1. `kurulum-dogrulama.txt`: 5. bölüm 5/5 ve 17/17, toplam 120, son `20261206120030_Fix_FirmParameterMatchClaims`;
   1. bölüm `Apya.Platform.EntityFrameworkCore.SqlServer.dll` 17.174.016 bayt, `1.0.0+552409ce`; 8. ve 9. bölüm
   sütun ve tablolar VAR, `IsApproved` YOK, hibe kaynağı ≥ 132, kullanıcı adı çakışması 0.
2. `app_offline.htm` kaldırıldıktan sonra `/health/ready` 200, `/Account/Login` 200.
3. `/Admin/ReleaseNotes`: **2026.12.07**, **2026.12.01** ve **2026.11.15** onayları.
4. Host ayarları (28 Kasım'dan): Proje deneyimi > Kimler için = Herkes; isteğe bağlı Kadın/Genç girişimci = Skor,
   Vadesi geçmiş kamu borcu = Eleme.
5. Ertesi sabah: Hibeler > Kaynaklar'da tarama koşusu ve günlük özet bildirimi; ardından masaüstü görevi kapatılır.
6. Bir kez denenecek: kurum yöneticisiyle yapay zekâ iznini verme, yapay zekâyla görev oluşturma, belgeden doldurma
   (canlıda `OpenAI:ApiKey` var mı), bir faturada ödeme geri alma, bir projeyi Kapandı yapıp görev eklemeyi deneme.

## Doğrulama (paket üretimi)

- Testler: Domain 787, Application 432, EF 1.293 (`b3bb204d` + sürüm notu) — hepsi geçti. Web 1.531 test
  (`552409ce` derlemesi; 2 GB yığında bellek yetmezliğiyle düşen sınıflar 3 GB'da tek tek yeniden koşuldu): 1.530 geçti,
  açık kalan `TransferCatalog_Tests.Aktarim_ucu_gibi_gorunen_her_handler_katalogda` (TrainingData, yukarıda).
  Tam koşunun yakaladığı dört gerçek eksik #1052 ile kapandı. #1049/#1051/#1052'nin dokunduğu 11 Web sınıfı `552409ce`'de geçti.
- ZIP: ters eğik çizgili girdi 0; `web.config` kökte, XML'de `hostingModel=OutOfProcess`; pfx/secrets yok; iki pakette runtime.
- Sürüm damgası `1.0.0+552409ce`; migration SQL Server 120 / PostgreSQL 156; `a7d76ad2`'dan beri değişen 15 statik dosya bayt bayt aynı.
- DbMigrator ZIP'ten boş geçici SQL Server veritabanına: 65 sn, çıkış 0, başarı satırı var; `ayar-dogrula` 5/5, 17/17, 120,
  9. bölüm VAR/YOK beklendiği gibi, hibe kaynağı 132 (21 pasif). (Betikte `AiProviderConfigs` → `ai.AiProviderConfigs` düzeltildi.)
- Web ZIP'i Production kipinde: `/health/ready` 200, `/Account/Login` 200; tohum yöneticisiyle 40 ekran 200, log'da hata 0.
  Geçici veritabanı ve sertifika silindi.
