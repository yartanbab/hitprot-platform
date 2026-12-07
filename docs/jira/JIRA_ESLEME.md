# Jira Eşlemesi (APL)

- Jira projesi: [APYA Platform — APL](https://apyapargettoyakup.atlassian.net/jira/software/projects/APL/boards)
- Aktarım tarihi: 2026-12-07
- Kapsam: GitHub'da birleşmiş 1029 PR (#1–#1052). Kapatılıp birleşmeyen 16 PR aktarılmadı.
- PR → Jira anahtarı tablosu: [pr-apl-esleme.csv](pr-apl-esleme.csv)

Geçmişteki her birleşmiş PR Jira'da bir kayıttır. Özet `[#PR] Başlık` biçimindedir; açıklamada PR bağlantısı,
birleştirme tarihi, commit, dal, sürüm ve değişen katmanlar yer alır. Çalışma akışı için kök `CLAUDE.md` §6'ya bakın.

## Aktarım kuralları

- **Hiyerarşi:** Epik (ürün alanı) → Hikaye / Görev / Hata → Alt görev.
- **Tür:** `feat` / `redesign` → Hikaye; `fix` → Hata; `docs`, `chore`, `refactor`, `test`, `perf` → Görev.
  Önekli olmayan PR başlığı onarım anlatıyorsa Hata, yoksa Hikaye.
- **Çok PR'lı işler:** Birden fazla PR ile teslim edilen iş bir Hikaye'dir. Her PR o hikâyenin Alt görevidir
  (ör. kurum verisi ve kendi LLM işinin 7 fazı). Her sürümün sürüm notu ve yayın paketi PR'ları da o sürümün
  "Sürüm …" hikâyesinde toplanır.
- **Tarihler:** Jira oluşturma/çözülme tarihini geriye çekmeye izin vermez. PR'ın açılış günü **Başlangıç tarihi**,
  birleştirme günü **Bitiş tarihi**dir (Türkiye saati). Zaman çizelgesi bu iki alana göre çizilir.
- **Sürüm (Düzeltme sürümü):** Her kayıt, birleştiği günden sonraki ilk sürüm notuna bağlanır.
  Sürümler `ReleaseNoteCatalog.cs` ile aynıdır; canlıdaki son pakete (2026.11.15) kadarkiler "Yayınlandı" durumundadır.
- **Etiketler:**
  - `gecmis`: bu aktarımla gelen geçmiş kayıt.
  - `sema`: migration içerir; canlıya alırken DbMigrator gerekir.
  - `kritik`: başlığında 🔴 olan PR.
  - Denetim kimlikleri küçük harfle (`prj-08`, `fin-02`, `x-05` …).
  - `eski-apya-NNN`: PR #1–#28'deki eski `APYA-NNN` kayıt numarası. Proje anahtarı bu yüzden `APYA` değil `APL`dir.
  - `karar-2026-12-04`: 12-04 karar fazlarının PR'ları.
  - `urun-alani`: epikler.
  - `karar-bekliyor`: ürün sahibinin kararını bekleyen backlog kaydı (Jira'da bayraklı).
- **İlişkiler:** PR başlığında başka bir PR numarası geçiyorsa iki kayıt "Relates" ile bağlıdır.
- **Bileşen yok:** Proje ekip tarafından yönetilen (team-managed) türdedir; bileşen alanı yoktur.
  Değişen katmanlar kayıt açıklamasında yazılıdır.
- **Öncelik:** Yalnız Hikaye ve Görev'de vardır. Geçmiş kayıtlarda boş, backlog'da doludur.

## Epikler

| Kod | Jira | Epik | Geçmiş PR | Hikâye | İlk – son birleştirme |
| --- | --- | --- | ---: | ---: | --- |
| E01 | [APL-5](https://apyapargettoyakup.atlassian.net/browse/APL-5) | Altyapı ve Mimari | 65 | 4 | 2026-05-21 – 2026-12-06 |
| E02 | [APL-6](https://apyapargettoyakup.atlassian.net/browse/APL-6) | Güvenlik ve KVKK | 39 | 4 | 2026-05-26 – 2026-11-06 |
| E03 | [APL-7](https://apyapargettoyakup.atlassian.net/browse/APL-7) | Finans ve Bütçe | 76 | 10 | 2026-05-04 – 2026-12-05 |
| E04 | [APL-8](https://apyapargettoyakup.atlassian.net/browse/APL-8) | Fatura ve Tahsilat | 14 | 1 | 2026-05-18 – 2026-12-04 |
| E05 | [APL-9](https://apyapargettoyakup.atlassian.net/browse/APL-9) | Projeler | 60 | 6 | 2026-08-13 – 2026-12-07 |
| E06 | [APL-10](https://apyapargettoyakup.atlassian.net/browse/APL-10) | Görevler | 87 | 6 | 2026-08-05 – 2026-12-06 |
| E07 | [APL-11](https://apyapargettoyakup.atlassian.net/browse/APL-11) | Panolar ve Takvim | 30 | 5 | 2026-05-26 – 2026-11-11 |
| E08 | [APL-12](https://apyapargettoyakup.atlassian.net/browse/APL-12) | Hibe Kataloğu ve Çağrılar | 43 | 1 | 2026-08-24 – 2026-12-06 |
| E09 | [APL-13](https://apyapargettoyakup.atlassian.net/browse/APL-13) | Hibe Eşleştirme ve Öneriler | 49 | 3 | 2026-08-31 – 2026-12-06 |
| E10 | [APL-14](https://apyapargettoyakup.atlassian.net/browse/APL-14) | Hibe Başvuru ve Evrak Süreci | 76 | 5 | 2026-09-01 – 2026-11-27 |
| E11 | [APL-15](https://apyapargettoyakup.atlassian.net/browse/APL-15) | Kurum Profili ve Kurumsal Veriler | 24 | 3 | 2026-09-14 – 2026-12-06 |
| E12 | [APL-16](https://apyapargettoyakup.atlassian.net/browse/APL-16) | Yapay Zekâ | 13 | 2 | 2026-05-17 – 2026-12-05 |
| E13 | [APL-17](https://apyapargettoyakup.atlassian.net/browse/APL-17) | Bildirimler | 46 | 3 | 2026-08-14 – 2026-12-07 |
| E14 | [APL-18](https://apyapargettoyakup.atlassian.net/browse/APL-18) | Belgeler ve Formlar | 33 | 3 | 2026-06-08 – 2026-10-19 |
| E15 | [APL-19](https://apyapargettoyakup.atlassian.net/browse/APL-19) | İçe / Dışa Aktarma | 35 | 5 | 2026-11-05 – 2026-12-05 |
| E16 | [APL-20](https://apyapargettoyakup.atlassian.net/browse/APL-20) | Kiracı, Hesap ve Paketler | 46 | 5 | 2026-07-21 – 2026-12-05 |
| E17 | [APL-21](https://apyapargettoyakup.atlassian.net/browse/APL-21) | Arayüz Kabuğu ve Tasarım Sistemi | 106 | 12 | 2026-05-21 – 2026-12-05 |
| E18 | [APL-22](https://apyapargettoyakup.atlassian.net/browse/APL-22) | Genel Bakış, Raporlar ve Hızlı İşlemler | 35 | 3 | 2026-08-13 – 2026-11-10 |
| E19 | [APL-23](https://apyapargettoyakup.atlassian.net/browse/APL-23) | Sistem Sağlığı ve Geri Bildirim | 16 | 2 | 2026-08-01 – 2026-11-10 |
| E20 | [APL-24](https://apyapargettoyakup.atlassian.net/browse/APL-24) | Kalite, Denetim ve QA | 24 | 2 | 2026-09-18 – 2026-10-18 |
| E21 | [APL-25](https://apyapargettoyakup.atlassian.net/browse/APL-25) | Yayın ve Sürüm Yönetimi | 108 | 18 | 2026-08-01 – 2026-12-07 |
| E22 | [APL-26](https://apyapargettoyakup.atlassian.net/browse/APL-26) | Dokümantasyon ve Sunumlar | 2 | 0 | 2026-08-24 – 2026-09-19 |
| E23 | [APL-27](https://apyapargettoyakup.atlassian.net/browse/APL-27) | Entegrasyonlar | 2 | 1 | 2026-06-09 – 2026-07-18 |

## Sürümler

| Sürüm | Tarih | Durum | Kayıt |
| --- | --- | --- | ---: |
| 2026.08.16 | 2026-08-16 | Yayınlandı | 174 |
| 2026.08.20 | 2026-08-20 | Yayınlandı | 23 |
| 2026.08.25 | 2026-08-25 | Yayınlandı | 36 |
| 2026.08.27 | 2026-08-27 | Yayınlandı | 35 |
| 2026.09.06 | 2026-09-06 | Yayınlandı | 70 |
| 2026.09.07 | 2026-09-07 | Yayınlandı | 8 |
| 2026.09.10 | 2026-09-10 | Yayınlandı | 9 |
| 2026.09.11 | 2026-09-11 | Yayınlandı | 8 |
| 2026.09.14 | 2026-09-14 | Yayınlandı | 24 |
| 2026.09.15 | 2026-09-15 | Yayınlandı | 11 |
| 2026.09.17 | 2026-09-17 | Yayınlandı | 7 |
| 2026.09.21 | 2026-09-21 | Yayınlandı | 50 |
| 2026.09.27 | 2026-09-27 | Yayınlandı | 6 |
| 2026.10.04 | 2026-10-04 | Yayınlandı | 8 |
| 2026.10.05 | 2026-10-05 | Yayınlandı | 12 |
| 2026.10.06 | 2026-10-06 | Yayınlandı | 0 |
| 2026.10.14 | 2026-10-14 | Yayınlandı | 186 |
| 2026.10.19 | 2026-10-19 | Yayınlandı | 102 |
| 2026.10.22 | 2026-10-22 | Yayınlandı | 11 |
| 2026.10.26 | 2026-10-26 | Yayınlandı | 13 |
| 2026.11.06 | 2026-11-06 | Yayınlandı | 54 |
| 2026.11.11 | 2026-11-11 | Yayınlandı | 39 |
| 2026.11.15 | 2026-11-15 | Yayınlandı | 25 |
| 2026.12.01 | 2026-12-01 | Canlıda değil | 64 |
| 2026.12.07 | 2026-12-07 | Canlıda değil | 54 |

## Çok PR'lı hikâyeler

**E01 Altyapı ve Mimari (APL-5):**
- APL-34 Mimari kalite denetimi ve yol haritası (ARCH-001…054) — #37–#45, #47, #58–#66, #68, #77, #79
- APL-201 Çok kiracılı performans altyapısı (dalga 0–4) — #171, #175–#176
- APL-371 Veritabanı indeks iyileştirmeleri — #353, #359, #361–#362, #421
- APL-1018 AutoMapper’dan Mapperly’ye geçiş — #942, #972

**E02 Güvenlik ve KVKK (APL-6):**
- APL-86 Bağımlılık CVE yamaları (2026-05) — #75–#76, #78, #83
- APL-202 Uçtan uca denetim 08-15: güvenlik bulguları ve KVKK Dalga 1 — #178–#180
- APL-586 Gizli görev kapsamının bütün yollarda korunması — #553–#557, #576
- APL-900 CVE yamaları (2026-10) — #829, #831–#832

**E03 Finans ve Bütçe (APL-7):**
- APL-29 Cari temeli: müşteri kartı ve proje bağlantısı (APYA-131/132) — #4–#5, #7
- APL-30 Kasa, döviz kuru, gider ve tahsilat hareketleri (APYA-133…137) — #8–#12
- APL-31 Cari defter ve tahakkuk (APYA-142a–e) — #14–#18
- APL-32 Maliyet boyutu: gider/gelir görev bağı ve bütçe–gerçekleşen (APYA-143a/b) — #19–#20
- APL-33 Yönetim özeti mizanı (APYA-139a/b) — #24–#25
- APL-316 Finans tek çatı (/Finance) yeniden kurulumu — #298, #302–#303, #311, #315
- APL-687 Faturaya bütçe kalemi ve alış faturası–gider uyarısı (FIN-05) — #637–#638
- APL-795 TCMB döviz kuru (F-06) — #755, #761
- APL-903 Bütçe kalem ağacı ve eş finansman — #841, #847
- APL-963 Finans kayıtlarına belge ekleme — #902, #906–#907

**E04 Fatura ve Tahsilat (APL-8):**
- APL-906 Fatura turu: düzeltme, KDV dahil fiyat, KDV istisna belgesi — #865, #867, #882

**E05 Projeler (APL-9):**
- APL-143 Proje Detay operasyon konsolu (10 adım) — #138–#141, #173
- APL-200 Projeler ekranı konsol tasarımı — #169, #174, #265
- APL-261 Proje kategorisi kiracı tanımlı — #256, #277
- APL-584 Risk kütüğü (PRJ-09) — #526, #659, #672
- APL-688 Proje göstergeleri (PRJ-08) — #639–#642, #645–#646, #662
- APL-904 Proje kartı yerleşim düzeltmeleri — #855, #861, #898, #1048, #1051

**E06 Görevler (APL-10):**
- APL-142 Görev detay penceresi (Faz 1–10, V3) — #116, #119–#124, #132–#135, #137, #185
- APL-144 Görev listesinde alt görev hiyerarşisi — #142, #177
- APL-146 Görevler ekranı konsol tasarımı ve Gantt — #146–#147, #150, #153
- APL-369 Görev detayından finans kayıtları (gider, gelir, fatura, evrak) — #334–#336
- APL-1128 Görev detayı değerlendirmesi (12-06) — #1033–#1036
- APL-1129 Görev listesi değerlendirmesi (12-06) — #1037–#1038

**E07 Panolar ve Takvim (APL-11):**
- APL-205 Takvim modülü yeniden kurulumu (Faz 1–9) — #194, #196, #198, #202–#203, #210, #245
- APL-257 Kanban yeniden tasarımı (7 faz) — #226, #228, #253, #255
- APL-370 Takvim ile Panolar ayrımı ve pano sekmeleri — #341, #344, #346
- APL-425 Kart Panosu v2 — #378, #381–#382
- APL-961 Takvime .ics aktarımı — #893–#894

**E08 Hibe Kataloğu ve Çağrılar (APL-12):**
- APL-1076 Hibe tam otomasyon: AI kaynak tarama, kaynak kataloğu, otomatik yayın, günlük özet — #1004, #1006–#1008

**E09 Hibe Eşleştirme ve Öneriler (APL-13):**
- APL-1020 İlgilenmiyorum gerekçesi ve Kapattıklarım — #966, #969
- APL-1074 Otomatik hibe önerisi: skor düzeltmesi, uyum gerekçesi, öğrenme, karne — #995, #997, #999–#1002, #1030
- APL-1075 Fırsat kartı kompakt düzen — #1003, #1005

**E10 Hibe Başvuru ve Evrak Süreci (APL-14):**
- APL-317 Hibe modülü yeniden kurulumu (9 + 13 ekran) — #299, #305
- APL-689 Başvuruya ölçülebilir hedefler — #643–#644
- APL-690 Hibe ekranlarında salt-okur kullanıcı — #652–#653, #657
- APL-901 Hibe kapanış ve ara rapor şablonları — #836–#838, #840
- APL-902 Islak imza / kaşe şartı ve yükleme ön kontrolü — #839, #864

**E11 Kurum Profili ve Kurumsal Veriler (APL-15):**
- APL-966 Veri zenginleştirme: kurum parametreleri ve belgeden doldurma (1–6. adım) — #916, #920, #922, #924, #927, #931, #938, #940, #949
- APL-1073 Kurum verisi yapılandırması ve kendi LLM (7 faz) — #985–#993
- APL-1130 Kurumsal Veriler ekran tasarımı (3 bölüm, tek Kaydet) — #1040, #1046

**E12 Yapay Zekâ (APL-16):**
- APL-28 AI altyapısı Faz 1–3: AI istek kaydı, kota, kiracı AI ayarları ve testler (APYA-124…129) — #2–#3, #6
- APL-87 AI Değerlendirme Merkezi (S1–S5, G0–G2) — #81–#82, #84–#85

**E13 Bildirimler (APL-17):**
- APL-479 Çok kanallı bildirim: masaüstü ve web push (NTF-08) — #428, #647–#649, #651
- APL-849 Hiyerarşik bildirim (Faz 1–4) — #822–#825, #827–#828, #834
- APL-1131 Bildirim saklama ve açılış kartları (12-06) — #1042–#1044, #1049

**E14 Belgeler ve Formlar (APL-18):**
- APL-90 Dokümanlar: klasör/dosya yöneticisi, sürüm ve erişim kaydı — #95, #105
- APL-203 Dokümanlar modülü yeniden kurulumu (Faz A–F, yükleme kuyruğu, rapor derleyici) — #187, #189–#190, #195, #197, #199–#201, #205
- APL-427 Form sistemi turları 15–17: veri kaynakları, zincirli ve koşullu alanlar — #401–#403, #422, #424

**E15 İçe / Dışa Aktarma (APL-19):**
- APL-905 Listeleri Excel’e dışa aktarma — #863, #866, #879, #883–#884, #887
- APL-960 Excel’den içe aktarma (gider, gelir, görev, bütçe kalemi, kur) — #888–#892
- APL-962 Tanımların JSON olarak dışa/içe aktarımı — #899–#901, #903–#905, #908
- APL-965 İçe / Dışa Aktarma Çalışma Alanı — #915, #917, #919, #921, #923, #925–#926, #928–#929, #933, #947
- APL-1021 Tam parametreli Excel aktarımı (sistem yöneticisi) — #967–#968, #970, #973

**E16 Kiracı, Hesap ve Paketler (APL-20):**
- APL-145 Giriş ekranı yeniden tasarımı — #143, #145, #148, #158
- APL-199 Paket izin tavanı ve izin ağacı — #162–#164, #167
- APL-262 Paket süresi, Paketim ekranı ve yükseltme yönlendirmesi — #258, #263, #288–#289
- APL-1019 Sistem genelinde tekil kullanıcı adı — #953–#954
- APL-1072 Ücretsiz hesap, süreli deneme ve salt okunur kip — #975, #1010

**E17 Arayüz Kabuğu ve Tasarım Sistemi (APL-21):**
- APL-35 Ön yüz teknik borç turu (ARCH-W / TD-W) — #46, #48–#57
- APL-89 Kapsamlı arayüz yeniden tasarımı ve tasarım sistemi (2026-07) — #91, #98, #101–#102, #104, #106, #108–#111
- APL-147 Uygulama kabuğu yeniden kurulumu (sol menü + üst bar) — #154–#155, #157, #161, #165
- APL-258 Menü düzeni düzenleyicisi ve özel menü öğeleri — #232, #234, #236, #238, #241
- APL-259 Ayarlar sayfası sekmeli düzen — #233, #235
- APL-260 Kişi avatarı tek kural — #251, #270
- APL-368 Tutar alanlarında binlik/ondalık giriş maskesi — #318, #321, #324
- APL-424 Birleşik sekme sistemi (PR-1…PR-3b) — #371–#375
- APL-743 Yanlış vaat eden düğme ve metinlerin temizliği (X-05) — #695–#699
- APL-794 Ctrl K komut paleti ve arama — #738, #767, #772
- APL-848 APYA marka kimliği — #811–#815, #819, #852
- APL-959 Yabancı terimlerin Türkçeleştirilmesi — #875–#876

**E18 Genel Bakış, Raporlar ve Hızlı İşlemler (APL-22):**
- APL-148 Genel Bakış (Dashboard) yeniden tasarımı ve gerçek veri — #159–#160, #168, #172, #186
- APL-533 Proje dönem raporu bölümleri (S4) — #495, #498, #500
- APL-691 Hızlı İşlemler (Makro Ekran) — #668, #670–#671, #673–#674, #676–#678, #682, #684, #686, #691, #726, #853, #877

**E19 Sistem Sağlığı ve Geri Bildirim (APL-23):**
- APL-313 Sistem Sağlığı derinleştirme — #267, #271, #274, #283
- APL-908 Geri bildirimden geliştirme prompt’u — #870, #872, #881

**E20 Kalite, Denetim ve QA (APL-24):**
- APL-480 09-21 sistem check-up raporu ve durum işaretleri — #452, #560, #566, #580, #586, #592, #598, #609, #611, #619, #621, #650, #660, #669, #675
- APL-532 UX/QA denetimi 09-28 düzeltmeleri (Faz 1–5) — #483–#488

**E21 Yayın ve Sürüm Yönetimi (APL-25):**
- APL-91 Sürüm 2026.08.16: sürüm notu, yayın paketi ve delta belgeleri — #107, #126, #128, #181–#184
- APL-204 Sürüm 2026.08.20: sürüm notu, yayın paketi ve delta belgeleri — #191, #206–#207
- APL-206 Sürüm 2026.08.25: sürüm notu, yayın paketi ve delta belgeleri — #208–#209, #214, #217, #223
- APL-314 Sürüm 2026.08.27: sürüm notu, yayın paketi ve delta belgeleri — #272, #275–#276, #278
- APL-315 Sürüm 2026.09.06: sürüm notu, yayın paketi ve delta belgeleri — #297, #300–#301, #308, #322, #325, #328, #331–#332, #338, #343, #345, #347, #349, #351, #358
- APL-372 Sürüm 2026.09.10: sürüm notu, yayın paketi ve delta belgeleri — #367, #369, #376
- APL-423 Sürüm 2026.09.11: sürüm notu, yayın paketi ve delta belgeleri — #370, #377, #379
- APL-426 Sürüm 2026.09.14: sürüm notu, yayın paketi ve delta belgeleri — #384, #393, #395, #397, #406–#407
- APL-478 Sürüm 2026.09.21: sürüm notu, yayın paketi ve delta belgeleri — #423, #433, #440–#441, #444, #446, #454, #459, #464, #469–#470, #475
- APL-531 Sürüm 2026.09.27: sürüm notu, yayın paketi ve delta belgeleri — #476, #482
- APL-585 Sürüm 2026.10.14: sürüm notu, yayın paketi ve delta belgeleri — #527, #543, #680–#681, #683, #685, #687
- APL-742 Sürüm 2026.10.19: sürüm notu, yayın paketi ve delta belgeleri — #690, #700, #707, #712, #727, #758, #769, #776, #778, #782, #787, #791
- APL-846 Sürüm 2026.10.22: sürüm notu, yayın paketi ve delta belgeleri — #792, #801
- APL-847 Sürüm 2026.10.26: sürüm notu, yayın paketi ve delta belgeleri — #803, #809–#810
- APL-907 Sürüm 2026.11.11: sürüm notu, yayın paketi ve delta belgeleri — #869, #874
- APL-964 Sürüm 2026.11.15: sürüm notu, yayın paketi ve delta belgeleri — #909, #911, #934
- APL-1017 Sürüm 2026.12.01: sürüm notu, yayın paketi ve delta belgeleri — #937, #946, #948, #950–#951, #955, #957, #959, #964–#965, #981, #994
- APL-1077 Sürüm 2026.12.07: sürüm notu, yayın paketi ve delta belgeleri — #1022, #1031, #1050

**E23 Entegrasyonlar (APL-27):**
- APL-88 Webhook abonelik yönetimi ve kart tasarımı — #87, #92

## İleriye dönük backlog

Kaynak: ürün sahibinin 2026-12-07 itibarıyla açık işleri, karar bekleyen konuları, canlıya alınmamış paketler ve
denetimlerin uygulanmamış bulguları. İlk sprint "APL Sprint 1" (2026-12-07 – 2026-12-21); Hata türünde öncelik alanı yoktur (—).

| Jira | Epik | Tür | Öncelik | Özet | Sprint 1 |
| --- | --- | --- | --- | --- | :---: |
| [APL-1163](https://apyapargettoyakup.atlassian.net/browse/APL-1163) | E21 | Görev | Highest | Yayın paketi 552409ce'yi canlıya kur (#945–#1052, 17 migration) | ✓ |
| [APL-1164](https://apyapargettoyakup.atlassian.net/browse/APL-1164) | E02 | Görev | Highest | Gecikmiş sır rotasyonu: OpenIddict ClientSecret ve şifreleme parolası | ✓ |
| [APL-1161](https://apyapargettoyakup.atlassian.net/browse/APL-1161) | E21 | Görev | High | [#1053] Deploy delta 2026-12-07 — paket 552409ce (İncelemede) | ✓ |
| [APL-1165](https://apyapargettoyakup.atlassian.net/browse/APL-1165) | E21 | Görev | High | Bekleyen sürüm notlarını host Yayın Onayı ekranında onayla ve daralt | ✓ |
| [APL-1166](https://apyapargettoyakup.atlassian.net/browse/APL-1166) | E21 | Görev | High | Yayın sonrası duman testi: sürüm, DbMigrator log'u, kritik ekranlar ve giriş süresi | ✓ |
| [APL-1167](https://apyapargettoyakup.atlassian.net/browse/APL-1167) | E02 | Görev | High | Sunucudaki wwwroot/uploads klasörünü sil ve erişimi doğrula | ✓ |
| [APL-1170](https://apyapargettoyakup.atlassian.net/browse/APL-1170) | E03 | Görev | High | Finans sadeleştirme Faz 6a-2: Cari ve Cari Ekstre ekranlarını kaldır | ✓ |
| [APL-1174](https://apyapargettoyakup.atlassian.net/browse/APL-1174) | E12 | Görev | High | Canlıda host AI anahtarını gir ve AI özelliklerini uçtan uca dene | ✓ |
| [APL-1176](https://apyapargettoyakup.atlassian.net/browse/APL-1176) | E16 | Görev | High | Canlı SMTP ayarını yap ve posta gönderimini uçtan uca dene | ✓ |
| [APL-1162](https://apyapargettoyakup.atlassian.net/browse/APL-1162) | E22 | Görev | Medium | Jira kurulumu: geçmiş PR aktarımı, eşleme belgesi ve APL çalışma akışı (bu PR) | ✓ |
| [APL-1169](https://apyapargettoyakup.atlassian.net/browse/APL-1169) | E02 | Hata | — | Halka açık randevu sayfasında kayıt kimliğinin yetki sayılmasını kapat | ✓ |
| [APL-1168](https://apyapargettoyakup.atlassian.net/browse/APL-1168) | E02 | Görev | High | Yapay zekâ rıza ve aydınlatma metinleri için hukuk görüşü al |  |
| [APL-1171](https://apyapargettoyakup.atlassian.net/browse/APL-1171) | E03 | Görev | High | Finans sadeleştirme Faz 6a-3: Kasa ekranlarını ve kasa yazımını kaldır |  |
| [APL-1172](https://apyapargettoyakup.atlassian.net/browse/APL-1172) | E06 | Görev | High | Görev kodu (GRV) çakışmalarının onarımı ve benzersiz indeks kararı |  |
| [APL-1173](https://apyapargettoyakup.atlassian.net/browse/APL-1173) | E08 | Görev | High | Hibe otomasyonu canlıda çalışınca masaüstü günlük taramayı kapat |  |
| [APL-1175](https://apyapargettoyakup.atlassian.net/browse/APL-1175) | E15 | Görev | High | Eğitim verisi uçlarının aktarım kataloğuna alınması kararı (kırmızı test) |  |
| [APL-1177](https://apyapargettoyakup.atlassian.net/browse/APL-1177) | E02 | Görev | Medium | Git geçmişindeki sır ve kullanıcı dosyaları için temizleme (purge) kararı |  |
| [APL-1178](https://apyapargettoyakup.atlassian.net/browse/APL-1178) | E02 | Hata | — | Geri bildirim eklerinde dosya adını istemciden alma, sunucu bileti kullan |  |
| [APL-1179](https://apyapargettoyakup.atlassian.net/browse/APL-1179) | E01 | Görev | Medium | Canlı veritabanında indeks bakımını çalıştır ve indeks kullanımını ölç |  |
| [APL-1180](https://apyapargettoyakup.atlassian.net/browse/APL-1180) | E01 | Görev | Medium | Ağır sorgu desenlerini düzelt: portföy, Genel Bakış ve sınırsız okumalar |  |
| [APL-1181](https://apyapargettoyakup.atlassian.net/browse/APL-1181) | E01 | Hata | — | Denetim kaydı yazımı takılınca giriş isteği 500 veriyor |  |
| [APL-1182](https://apyapargettoyakup.atlassian.net/browse/APL-1182) | E03 | Görev | Medium | Finans sadeleştirme Faz 6a-4: kalıntı izin, menü ve kur sayfası temizliği |  |
| [APL-1183](https://apyapargettoyakup.atlassian.net/browse/APL-1183) | E03 | Görev | Medium | Finans sadeleştirme Faz 6b: cari/kasa tabloları ve CustomerId kolonlarını düşür |  |
| [APL-1184](https://apyapargettoyakup.atlassian.net/browse/APL-1184) | E03 | Görev | Medium | FIN-02 kararı: bütçe toplamlarında döviz tutarları nasıl sayılacak |  |
| [APL-1185](https://apyapargettoyakup.atlassian.net/browse/APL-1185) | E03 | Görev | Medium | CNV-01 kararı: hibe dilimi mi proje tahsilatı mı tek doğru kaynak |  |
| [APL-1186](https://apyapargettoyakup.atlassian.net/browse/APL-1186) | E04 | Görev | Medium | Fatura iptali, ödeme geri alma ve bütçe dışa aktarımını tarayıcıda doğrula |  |
| [APL-1187](https://apyapargettoyakup.atlassian.net/browse/APL-1187) | E05 | Görev | Medium | Proje ve görev ekranlarındaki son değişiklikleri tarayıcıda doğrula |  |
| [APL-1188](https://apyapargettoyakup.atlassian.net/browse/APL-1188) | E05 | Hata | — | Kapalı projede yorum kilidi ve alt görev geri açma tutarsızlığı |  |
| [APL-1189](https://apyapargettoyakup.atlassian.net/browse/APL-1189) | E06 | Hikaye | Medium | Görev listesine sıralanabilir Kod kolonu ekle |  |
| [APL-1190](https://apyapargettoyakup.atlassian.net/browse/APL-1190) | E06 | Hata | — | Tamamlanmış görevde ilerleme %0 görünüyor |  |
| [APL-1191](https://apyapargettoyakup.atlassian.net/browse/APL-1191) | E06 | Görev | Medium | Görev ve hibe ekranlarında yanıtsız yetki ve davranış kararları (QA 10-22) |  |
| [APL-1192](https://apyapargettoyakup.atlassian.net/browse/APL-1192) | E08 | Hikaye | Medium | Mevcut hibe çağrılarını otomatik doğrula, farkları host onayına öner |  |
| [APL-1193](https://apyapargettoyakup.atlassian.net/browse/APL-1193) | E08 | Hikaye | Medium | Hibe tam otomasyonu 4. adım: web aramasıyla yeni kaynak keşfi |  |
| [APL-1194](https://apyapargettoyakup.atlassian.net/browse/APL-1194) | E08 | Görev | Medium | Canlı hibe kataloğunda elle yapılacak veri ve parametre ayarları |  |
| [APL-1195](https://apyapargettoyakup.atlassian.net/browse/APL-1195) | E08 | Görev | Medium | Günlük hibe tarama çıktısını kimlik eşlemesiyle canlıya aktar |  |
| [APL-1196](https://apyapargettoyakup.atlassian.net/browse/APL-1196) | E08 | Görev | Medium | Hibe alanında bekleyen ürün kararları (çağrı durumu, silme, tohum, parametreler) |  |
| [APL-1197](https://apyapargettoyakup.atlassian.net/browse/APL-1197) | E09 | Hikaye | Medium | Hibe skoru v2 (Faz 7): LLM ölçüt kararları gölge modda, Öneri Karnesi'nde kıyas |  |
| [APL-1198](https://apyapargettoyakup.atlassian.net/browse/APL-1198) | E09 | Görev | Medium | Skor v2'ye geçiş kararı: taban puan, asgari ölçüt sayısı ve profil alanları |  |
| [APL-1199](https://apyapargettoyakup.atlassian.net/browse/APL-1199) | E09 | Görev | Medium | Hibe akışı ve öneri kartlarını kiracı hesabıyla tarayıcıda doğrula |  |
| [APL-1200](https://apyapargettoyakup.atlassian.net/browse/APL-1200) | E10 | Görev | Medium | Hibe → proje → finans → rapor akışını tek ‘Hibe Dosyası’ ile sadeleştirme kararı |  |
| [APL-1201](https://apyapargettoyakup.atlassian.net/browse/APL-1201) | E12 | Görev | Medium | Kendi model (OpenAI uyumlu uç) ve eğitim verisi dışa aktarımını gerçek ortamda doğrula |  |
| [APL-1202](https://apyapargettoyakup.atlassian.net/browse/APL-1202) | E13 | Görev | Medium | Web push bildirim kanalını canlıda aç (VAPID) ve elle QA yap |  |
| [APL-1203](https://apyapargettoyakup.atlassian.net/browse/APL-1203) | E16 | Görev | Medium | Ücretsiz hesap ve deneme için kod dışı girdiler (koşullar, KVKK, bedeller) |  |
| [APL-1204](https://apyapargettoyakup.atlassian.net/browse/APL-1204) | E16 | Hikaye | Medium | Ücretsiz hesap Faz 2: paket talebi ve oturum içinde yerinde yükseltme |  |
| [APL-1205](https://apyapargettoyakup.atlassian.net/browse/APL-1205) | E16 | Hata | — | Host ‘Bağlantı Dizeleri’ menüsü 404 veriyor |  |
| [APL-1206](https://apyapargettoyakup.atlassian.net/browse/APL-1206) | E16 | Görev | Medium | Paket kotaları ile hizmet protokolündeki kullanıcı/proje sayıları çelişiyor |  |
| [APL-1207](https://apyapargettoyakup.atlassian.net/browse/APL-1207) | E16 | Hikaye | Medium | Kayıt ve hesap açılışı zincirinde kalan iyileştirmeler (K-03, K-01, K-12) |  |
| [APL-1208](https://apyapargettoyakup.atlassian.net/browse/APL-1208) | E16 | Hata | — | Geç eklenen izin telafisi host'un kaldırdığı izni her yayında geri getiriyor |  |
| [APL-1209](https://apyapargettoyakup.atlassian.net/browse/APL-1209) | E17 | Hikaye | Medium | UX Faz 5 Dalga 2–3: kirli form, ortak pencere ve onay kalıplarını ekranlara yay |  |
| [APL-1210](https://apyapargettoyakup.atlassian.net/browse/APL-1210) | E17 | Hata | — | Denetimden ayrılan iki arayüz hatası: Genel Bakış izin kırığı, Yayın onayı bağlantısı |  |
| [APL-1211](https://apyapargettoyakup.atlassian.net/browse/APL-1211) | E19 | Hikaye | Medium | Gece sağlık triyajı PR2: gece toplayıcı ve kural süzgeci (yeni tablolar) |  |
| [APL-1212](https://apyapargettoyakup.atlassian.net/browse/APL-1212) | E19 | Hikaye | Medium | Gece sağlık triyajı PR3–PR4: AI sınıflandırması, rapor sayfası ve taslak görev |  |
| [APL-1213](https://apyapargettoyakup.atlassian.net/browse/APL-1213) | E20 | Görev | Medium | Eski denetim raporlarının açık bulgularını yeniden ölç ve backlog'a dök |  |
| [APL-1214](https://apyapargettoyakup.atlassian.net/browse/APL-1214) | E22 | Görev | Medium | ‘Belgeden doldur’ müşteri yönergesini yeni sürüme göre güncelle |  |
| [APL-1229](https://apyapargettoyakup.atlassian.net/browse/APL-1229) | E20 | Hata | — | Tarih bağımlı ve kararsız testleri onar |  |
| [APL-1215](https://apyapargettoyakup.atlassian.net/browse/APL-1215) | E02 | Görev | Low | Yetki yüzeyi kararları: yedek yetki ilkesi, itiraz istatistiği, ölü izinler |  |
| [APL-1216](https://apyapargettoyakup.atlassian.net/browse/APL-1216) | E01 | Görev | Low | nvarchar(MAX) kolon daraltması: canlı ölçüm ve iki uzunluk onayı |  |
| [APL-1217](https://apyapargettoyakup.atlassian.net/browse/APL-1217) | E03 | Görev | Low | Finans ekranlarında bekleyen küçük ürün kararları (PRJ-11, FUX-07, F-15) |  |
| [APL-1218](https://apyapargettoyakup.atlassian.net/browse/APL-1218) | E05 | Hikaye | Low | Proje şablonları kataloğu ve seçenekli proje kopyalama |  |
| [APL-1219](https://apyapargettoyakup.atlassian.net/browse/APL-1219) | E09 | Görev | Low | Öneri kartı ve öğrenme döngüsü kararları: ‘N ölçüte göre’ yeri, kalibrasyon |  |
| [APL-1220](https://apyapargettoyakup.atlassian.net/browse/APL-1220) | E10 | Görev | Low | Islak imza/kaşe tespiti Aşama 2 (görüntü AI) için KVKK kararı |  |
| [APL-1221](https://apyapargettoyakup.atlassian.net/browse/APL-1221) | E10 | Görev | Low | İtiraz akışında kalan bulgular: ara durum, çift kayıt ve karar tarihi |  |
| [APL-1222](https://apyapargettoyakup.atlassian.net/browse/APL-1222) | E12 | Görev | Low | Kurumlara görünen AI Merkezi › Sağlayıcılar sayfasının akıbeti |  |
| [APL-1223](https://apyapargettoyakup.atlassian.net/browse/APL-1223) | E12 | Hikaye | Low | Uygulama içi yapay zekâ asistanı (yardım, veri sorgulama, eylem) |  |
| [APL-1224](https://apyapargettoyakup.atlassian.net/browse/APL-1224) | E13 | Görev | Low | Bildirim sisteminde yanıtsız kapsam ve yedek alıcı kararları |  |
| [APL-1225](https://apyapargettoyakup.atlassian.net/browse/APL-1225) | E13 | Hikaye | Low | Uygulama içi kanal tabanlı ekip sohbeti (Slack tarzı) |  |
| [APL-1226](https://apyapargettoyakup.atlassian.net/browse/APL-1226) | E16 | Hikaye | Low | Ücretsiz hesap Faz 3–6: Free paket, vitrin, kendi kendine kayıt, danışmanlık |  |
| [APL-1227](https://apyapargettoyakup.atlassian.net/browse/APL-1227) | E18 | Hikaye | Low | Kural tabanlı otomasyonlar (tetikleyici → eylem) |  |
| [APL-1228](https://apyapargettoyakup.atlassian.net/browse/APL-1228) | E20 | Görev | Low | Denetim ve tarama raporlarında yanıtsız kalan ürün ve şema kararları |  |
| [APL-1230](https://apyapargettoyakup.atlassian.net/browse/APL-1230) | E23 | Hikaye | Low | Logo ERP ve e-fatura entegrasyonu |  |

## Karar bekleyen kayıtlar (`karar-bekliyor`)

| Kayıt | Konu |
| --- | --- |
| APL-1168 | Yapay zekâ rıza ve aydınlatma metinleri için hukuk görüşü al |
| APL-1172 | Görev kodu (GRV) çakışmalarının onarımı ve benzersiz indeks kararı |
| APL-1175 | Eğitim verisi uçlarının aktarım kataloğuna alınması kararı (kırmızı test) |
| APL-1177 | Git geçmişindeki sır ve kullanıcı dosyaları için temizleme (purge) kararı |
| APL-1184 | FIN-02 kararı: bütçe toplamlarında döviz tutarları nasıl sayılacak |
| APL-1185 | CNV-01 kararı: hibe dilimi mi proje tahsilatı mı tek doğru kaynak |
| APL-1191 | Görev ve hibe ekranlarında yanıtsız yetki ve davranış kararları (QA 10-22) |
| APL-1196 | Hibe alanında bekleyen ürün kararları (çağrı durumu, silme, tohum, parametreler) |
| APL-1198 | Skor v2'ye geçiş kararı: taban puan, asgari ölçüt sayısı ve profil alanları |
| APL-1200 | Hibe → proje → finans → rapor akışını tek ‘Hibe Dosyası’ ile sadeleştirme kararı |
| APL-1203 | Ücretsiz hesap ve deneme için kod dışı girdiler (koşullar, KVKK, bedeller) |
| APL-1205 | Host ‘Bağlantı Dizeleri’ menüsü 404 veriyor |
| APL-1206 | Paket kotaları ile hizmet protokolündeki kullanıcı/proje sayıları çelişiyor |
| APL-1215 | Yetki yüzeyi kararları: yedek yetki ilkesi, itiraz istatistiği, ölü izinler |
| APL-1216 | nvarchar(MAX) kolon daraltması: canlı ölçüm ve iki uzunluk onayı |
| APL-1217 | Finans ekranlarında bekleyen küçük ürün kararları (PRJ-11, FUX-07, F-15) |
| APL-1219 | Öneri kartı ve öğrenme döngüsü kararları: ‘N ölçüte göre’ yeri, kalibrasyon |
| APL-1220 | Islak imza/kaşe tespiti Aşama 2 (görüntü AI) için KVKK kararı |
| APL-1221 | İtiraz akışında kalan bulgular: ara durum, çift kayıt ve karar tarihi |
| APL-1222 | Kurumlara görünen AI Merkezi › Sağlayıcılar sayfasının akıbeti |
| APL-1224 | Bildirim sisteminde yanıtsız kapsam ve yedek alıcı kararları |
| APL-1228 | Denetim ve tarama raporlarında yanıtsız kalan ürün ve şema kararları |
