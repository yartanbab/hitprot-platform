# APYA Platform — yeni depo için ürün ve sistem tasarımı

> **Durum:** değerlendirmeye sunulan taslak · **Tarih:** 2026-12-24
> **Kapsam:** yalnız analiz ve tasarım. Bu klasör dışında hiçbir kod, şema, dosya ya da ayar değiştirilmedi.
> **Hedef:** `apya-platform-next` (yeni depo). Sistem sonunda oraya taşınacağı için altyapı dahil her şey değiştirilebilir kabul edildi.
> **Birinci öncelik:** kayıtlı verinin yeni sisteme eksiksiz ve doğrulanmış biçimde geçmesi.

Bu belge takımının sözlüğü, kimlik listesi ve karar sicilidir. Diğer belgeler buradaki adları ve kimlikleri kullanır.

---

## 1. Belgeler ve okuma sırası

| Sıra | Belge | Brifingdeki karşılığı | Tek cümleyle |
|---|---|---|---|
| 1 | [EXECUTIVE_SUMMARY.md](EXECUTIVE_SUMMARY.md) | A | Ne öneriyoruz, neden, hangi sırayla |
| 2 | [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) | (ek istek) | Verinin sağlıklı geçişi: envanter, dört veri olayı, mutabakat, prova, geri dönüş |
| 3 | [CURRENT_SYSTEM_AUDIT.md](CURRENT_SYSTEM_AUDIT.md) | B | Bugünkü sistemin kanıtlı durumu |
| 4 | [USER_JOURNEY_MAP.md](USER_JOURNEY_MAP.md) | C | Bugünkü ve hedef kullanıcı yolculukları |
| 5 | [NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) | D | Yeni menü, kabuklar, roller, Ana Sayfa; mevcutla karşılaştırma |
| 6 | [NAVIGATION_AND_ACTION_MAP.md](NAVIGATION_AND_ACTION_MAP.md) | E | Sayfa geçişleri ve duruma göre gösterilecek düğmeler |
| 7 | [SCREEN_DESIGN_SPEC.md](SCREEN_DESIGN_SPEC.md) | F | Ekran ekran 12 maddelik tasarım tanımı |
| 8 | [PERFORMANCE_OPTIMIZATION.md](PERFORMANCE_OPTIMIZATION.md) | G | Ölçüm planı, bütçeler, öncelikli iyileştirmeler |
| 9 | [TARGET_ARCHITECTURE.md](TARGET_ARCHITECTURE.md) | H | Yeni depodaki hedef mimari |
| 10 | [IMPLEMENTATION_ROADMAP.md](IMPLEMENTATION_ROADMAP.md) | I | Fazlar, bağımlılıklar, testler, kabul ölçütleri |
| 11 | [CRITICAL_REVIEW.md](CRITICAL_REVIEW.md) | J | Brifinge ve kendi önerilerimize itirazlar |
| 12 | [ON_BES_SORU.md](ON_BES_SORU.md) | §13 | On beş sorunun kısa yanıtları |
| Ek | [EK-A_SAYFA_ENVANTERI.md](EK-A_SAYFA_ENVANTERI.md) | — | Bugünkü her sayfanın kaderi ve yönlendirmesi |
| Ek | [EK-B_TABLO_ENVANTERI.md](EK-B_TABLO_ENVANTERI.md) | — | 227 tablonun taşıma hükmü |
| Ek | [EK-C_OLCUM_SORGULARI.md](EK-C_OLCUM_SORGULARI.md) | — | Canlı veri sağlığını ölçecek salt okunur sorgular |
| Ek | [HAMLE_0_KONTROL_LISTESI.md](HAMLE_0_KONTROL_LISTESI.md) | — | İlk hamlenin adım adım yapılacakları (kim, nerede, kanıt) |
| Ek | [ADR-0002_TASLAK.md](ADR-0002_TASLAK.md) | — | Yeni depoya alınacak karar kaydının taslağı |

---

## 2. Kaynak ve yöntem

| Konu | Değer |
|---|---|
| Eski depo (bugünkü sistem) | dal ucu `3897b144` (2026-12-24). ABP Framework 10 / .NET 10, Razor Pages + jQuery + React adaları |
| Yeni depo | `origin/main` = `9ec52ed`, en ileri dal `claude/faz4-kapanis` = `17a9f4f`. Faz 0–4 bitti, sıradaki Faz 5 (geçiş). Yalnız okundu, hiçbir şey yazılmadı |
| İnceleme | Kod, iki sağlayıcının model anlık görüntüsü, migration dosyaları ve proje kayıtları okundu. On alan denetimi ve bir rakip taraması yapıldı |
| Yapılmayan | Derleme, test ve SQL **çalıştırılmadı**. Canlı veriye, canlı sunucuya ve canlı yapılandırmaya **bakılmadı** |

Canlı sistemle ilgili her sayı ve her "var/yok" bilgisi bu yüzden ya eski kayıtlardan gelir ya da bilinmiyor olarak işaretlenmiştir.

### Etiketler

| Etiket | Anlamı |
|---|---|
| **KANIT** | Kod ya da belge okundu; dosya ve satır verildi |
| **ŞÜPHE** | Kod eksik ya da hatalı görünüyor; çalıştırılarak doğrulanmadı |
| **DOĞRULANMADI** | Koddan kanıtlanamadı ya da canlı ölçüm gerektiriyor |
| **TAHMİN** | Ölçülmemiş sayı ya da kazanım |
| **HEDEF** | Tasarım hedefi; bugünkü durum değil |
| **KARAR K-nn** | Ürün sahibinin kararını bekliyor (bkz. §6) |

### Öncelikler

| Kod | Anlamı |
|---|---|
| **P0** | Kritik: veri kaybı, yanlış para, güvenlik ya da taşımanın önkoşulu |
| **P1** | Yüksek: ana akışı kıran ya da her kullanıcıyı etkileyen |
| **P2** | Orta: belirgin kazanım, ertelenebilir |
| **P3** | İleri: şimdi yapılmamalı, kapısı açık bırakılmalı |

Her öneri sekiz alanla yazılır: mevcut sorun · önerilen çözüm · kullanıcıya faydası · teknik faydası · maliyet ve karmaşıklık · risk · bağımlılıklar · kabul ölçütü.

### Yol kısaltmaları (eski depo, hepsi `src/` altında)

| Kısaltma | Klasör |
|---|---|
| `DS/` | `Apya.Platform.Domain.Shared/` |
| `D/` ya da `DOM/` | `Apya.Platform.Domain/` |
| `C/` | `Apya.Platform.Application.Contracts/` |
| `A/` ya da `APP/` | `Apya.Platform.Application/` |
| `EF/` | `Apya.Platform.EntityFrameworkCore/` |
| `W/` | `Apya.Platform.Web/` |
| `P/` | `Apya.Platform.Web/Pages/` |
| `JS/` | `Apya.Platform.Web/wwwroot/dynamic-assets/src/` |
| `AI/` | `Apya.Platform.Ai.*` |

Ek kısaltmalar (`DbC`, `SnapMS`, `DbM/` ve diğerleri): [CURRENT_SYSTEM_AUDIT.md](CURRENT_SYSTEM_AUDIT.md) §0.4. Performans belgesindeki **KANIT†** etiketi "alt denetimin sayımı, o belge için yeniden okunmadı" demektir.

**Kimlik yazımı:** karar kimlikleri her zaman "KARAR K-nn" biçiminde yazılır. Yalın "K-nn" bir **ekran** kimliğidir (§5).

---

## 3. Dört hamle ve veri olayları

Tasarımın omurgası "her adımda tek değişken" kuralıdır.

| Hamle | Ad | Ne değişir | Veri olayı |
|---|---|---|---|
| **0** | **Güvenceye al** | Hiçbir şey. Yedek kanıtlanır, canlı veri ölçülür, geçmiş silinmesi durdurulur | **G0:** canlı şema son sürüme yükseltilir, kaynak dondurulur |
| **1** | **Taşın** | Yalnız çalışma zamanı: ABP'siz yeni kod, **aynı şema, aynı veritabanı** | **G1:** veri yerinden oynamaz; şifreli alanlar yeni biçime çevrilir |
| **2** | **Sağlamlaştır** | Yalnız altyapı: barındırma, veritabanı motoru, dosya deposu, işçi süreci, gözlem | **G2:** veritabanı ve dosyalar fiziksel olarak kopyalanır |
| **3** | **Yeniden kur** | Ürün: yeni bilgi mimarisi, yeni model, dikey dilimler | **G3.x:** dilim başına "genişlet → doldur → doğrula → çevir → daralt" |

Alternatif ("önce yeniden kur, sonra tek seferde taşın") ve neden önerilmediği: [TARGET_ARCHITECTURE.md](TARGET_ARCHITECTURE.md) §3 ve [CRITICAL_REVIEW.md](CRITICAL_REVIEW.md). Sıralama **KARAR K-01**'dir.

---

## 4. Hedef modelin özeti

**Tek soru:** "Kullanıcı hangi işi yapmak istiyor, şu an hangi aşamada, sıradaki en olası işi ne?"

1. **Eylemleri sunucu söyler.** Her kayıt yanıtı, o kullanıcı için o anda geçerli eylemleri taşır: `eylemler: [{ kod, etiket, tur, etkin, engelNedeni, sahibi, sonTarih, hedef }]`, en çok bir tanesi `birincil`. Düğmeler, Ana Sayfa'daki iş kuyruğu, bildirimler ve asistan aynı kaynaktan beslenir.
2. **Tek Ana Sayfa.** `/Makro`, `/Dashboard` ve `/Grants/Today` yerine "Şimdi ne yapmalıyım?" sorusuna yanıt veren tek ekran; en çok üç öne çıkan iş.
3. **İki kabuk.** Kurum kabuğu (müşteri) ve işletim kabuğu (PARGETTO). Günlük işle sistem işletimi aynı menüde durmaz.
4. **Tek hibe dosyası → tek proje zinciri.** Dosya ilgi bildirildiği anda doğar, kapanışa kadar aynı kayıttır. Aşama tek yerde hesaplanır ve saklanır. Para her yerde tutar + para birimi çiftidir. Tahsilat tek defterdedir.
5. **Finans projenin içindedir.** Menüdeki Finans, projeler arası bakıştır.
6. **Dosya tek modeldir.** Her yüklenen dosya özetiyle (SHA-256) kayıtlı tek bir nesnedir; belgeler, ekler, sözleşmeler ona bağlanır.
7. **Kiracı sınırı açık yazılır.** Üç okuma yolu vardır: katalog, kendi kurumum, danışman olarak (gerekçeli ve kayıtlı). Süzgeci elle kapatmak yasaktır ve mimari testle denetlenir.
8. **Türetilmiş veri taşınmaz, yeniden üretilir.** Sayaçlar, özetler, iş kuyruğu, öneri puanları.
9. **Kimlikler değişmez.** Bütün GUID'ler, görev/fatura/protokol numaraları, form adresleri, paylaşım belirteçleri ve numaralandırma değerleri korunur.

### Kurum kabuğu (müşteri)

`Ana Sayfa · Hibeler · Projeler · Görevler · Takvim · Finans · Belgeler` + altta `Ayarlar`. Üst çubuk: arama (Ctrl K), `+ Yeni`, gelen kutusu, asistan, profil.

### İşletim kabuğu (yalnız PARGETTO)

`Masa · Kurumlar · Dosyalar · Hibe Kataloğu · Faturalama · Yayınlar · Sistem`.

---

## 5. Hedef ekran kimlikleri

Bütün belgeler ekranlara bu kimliklerle başvurur.

| Kimlik | Ekran | Yol (HEDEF) | Kabuk |
|---|---|---|---|
| K-01 | Ana Sayfa | `/` | Kurum |
| K-02 | Hibe Keşfet | `/hibe/kesfet` | Kurum |
| K-03 | Hibe Çağrısı | `/hibe/cagri/{id}` | Kurum |
| K-04 | Hibe Dosyalarım | `/hibe/dosyalar` | Kurum |
| K-05 | Hibe Dosyası (Özet · Başvuru ve karar · Belgeler · Proje planı · Raporlar) | `/hibe/dosyalar/{id}` | Kurum + danışman |
| K-06 | Projeler | `/projeler` | Kurum |
| K-07 | Proje (Özet · İşler · Finans · Belgeler · Rapor) | `/projeler/{id}` | Kurum |
| K-08 | Görevler | `/gorevler` | Kurum |
| K-09 | Görev (yan panel) | `/gorevler/{id}` | Kurum |
| K-10 | Takvim | `/takvim` | Kurum |
| K-11 | Finans (projeler arası) | `/finans` | Kurum |
| K-12 | Para hareketi ve masraf yakalama (panel) | `/finans/hareket/{id}` | Kurum |
| K-13 | Belgeler | `/belgeler` | Kurum |
| K-14 | Belge (yan panel) | `/belgeler/{id}` | Kurum |
| K-15 | Formlar | `/belgeler/formlar` | Kurum |
| K-16 | Gelen Kutusu | `/gelen-kutusu` | Kurum |
| K-17 | Arama (palet ve sonuç sayfası) | `/ara` | İkisi |
| K-18 | Ayarlar › Kurum profili | `/ayarlar/kurum` | Kurum |
| K-19 | Ayarlar › Ekip ve roller | `/ayarlar/ekip` | Kurum |
| K-20 | Ayarlar › Paket ve faturalar | `/ayarlar/paket` | Kurum |
| K-21 | Ayarlar › Bildirim tercihleri | `/ayarlar/bildirimler` | Kurum |
| K-22 | Ayarlar › Bağlantılar ve veri | `/ayarlar/baglantilar` | Kurum |
| K-23 | Ayarlar › Yapay zekâ | `/ayarlar/yapay-zeka` | Kurum |
| K-24 | Giriş, kayıt talebi, protokol, ilk kurulum | `/Account/*` | Herkese açık |
| G-01 | Herkese açık hibe kataloğu, çağrı, randevu | `/Hibeler`, `/Hibeler/{id}`, `/Hibeler/Randevu` | Herkese açık |
| G-02 | Paylaşım bağlantısı | `/Share/{token}`, `/Paylasim/{token}` | Herkese açık |
| G-03 | Herkese açık form | `/f/{slug}` | Herkese açık |
| O-01 | Masa | `/isletim` | İşletim |
| O-02 | Kurumlar ve kurum kartı | `/isletim/kurumlar` | İşletim |
| O-03 | Dosyalar (bütün kurumların hibe dosyaları) | `/isletim/dosyalar` | İşletim |
| O-04 | Hibe Kataloğu (program, çağrı, künye) | `/isletim/katalog` | İşletim |
| O-05 | Kaynaklar ve tarama kuyruğu | `/isletim/katalog/kaynaklar` | İşletim |
| O-06 | Faturalama ve paketler | `/isletim/faturalama` | İşletim |
| O-07 | Yayınlar (sürüm notu, duyuru) | `/isletim/yayinlar` | İşletim |
| O-08 | Sistem (sağlık, işler, denetim, geri bildirim, veri aktarımı) | `/isletim/sistem` | İşletim |
| O-09 | Yapay zekâ yönetimi | `/isletim/yapay-zeka` | İşletim |

Herkese açık adresler bugünkü halleriyle **aynen** kalır; dışarıdaki bağlantılar onlara bağlıdır.

---

## 6. Karar sicili

Öneri sütunu bu belge takımının görüşüdür; karar ürün sahibinindir. Ayrıntı ilgili belgede.

| No | Karar | Öneri | Belge |
|---|---|---|---|
| KARAR K-01 | Sıralama: önce taşın mı, önce yeniden kur mu | ✅ **ONAYLANDI 2026-12-24:** Taşın → Sağlamlaştır → Yeniden kur | H §3 |
| KARAR K-02 | Veritabanı motoru | Hamle 2'de PostgreSQL; ölçümden sonra kesinleşir | H §4, Taşıma §7 |
| KARAR K-03 | Barındırma ve verinin bulunduğu ülke | Türkiye'de kendi sunucumuz (VPS); hukuk görüşüyle | H §4 |
| KARAR K-04 | Kopyalama sözleşmesinin bitişi, eski deponun dondurulma günü | Kesim günü; yeni ADR ile | H §3 |
| KARAR K-05 | Şifreli alanlar çevrilsin mi, yeniden mi girilsin | Çevir; çözülemeyeni listele, sahibine "yeniden bağla" de | Taşıma §6 |
| KARAR K-06 | Silinmiş kurumların verisi | Taşı ve kilitle; imha tarihi hukuk görüşüyle | Taşıma §10 |
| KARAR K-07 | Kasa, cari, kur değerleme kalıntı tabloları | Veritabanında `arsiv` şemasına al, salt okunur tut | Taşıma §9 |
| KARAR K-08 | TRY dışı eski gider ve gelirlerde defter tutarı | Otomatik düzeltme yok; satır listesi insan onayından geçer | Taşıma §10 |
| KARAR K-09 | Aynı tahsilatın üç kaydı nasıl birleşir | Bağı olanlar otomatik, kalanı insan onayıyla | Taşıma §10 |
| KARAR K-10 | Para birimi yazılmamış eski hibe tutarları | Programın para birimi önerilir, kurum onaylar | Taşıma §10 |
| KARAR K-11 | Kiracısız (host) fatura ve kur satırları | Kurlar platform verisi olur; faturalar işletim kaydı | Taşıma §10 |
| KARAR K-12 | Çöp kutusundaki kayıtlar | Hepsi taşınır | Taşıma §1 |
| KARAR K-13 | Saklama süreleri (denetim günlüğü, webhook günlüğü, anonim yanıt ve talepler, yapay zekâ izleri) | Hukuk görüşü; o güne kadar hiçbir şey silinmez | Taşıma §15 |
| KARAR K-14 | Menü düzeni, iğne ve kayıtlı görünümlerin geçişi | İğne ve görünüm eşlenir; menü düzeni sıfırlanır ve bildirilir | D §9 |
| KARAR K-15 | Kesimde oturumlar | Herkes yeniden giriş yapar; önceden duyurulur | Taşıma §6 |
| KARAR K-16 | Proje bazlı görünürlük | Kurum ayarı; varsayılan kapalı (bugünkü davranış) | D §6 |
| KARAR K-17 | Görev geçiş kuralı ve "İncelemede" adımı | Basit matris; inceleme isteğe bağlı | E |
| KARAR K-18 | Kurum danışmansız ilerleyebilir mi | Evet: başlatma, belge, rapor taslağı kurumda; onay danışmanda | D §5 |
| KARAR K-19 | Temel pakette Hibe modülü | Keşif açık, dosya açma paketle | D §6 |
| KARAR K-20 | Gerçekleşme esası: ödeme mi, tahakkuk mu | Proje ayarı; varsayılan ödeme | H §7 |
| KARAR K-21 | Açılış ekranı: `/Makro` kararı değişsin mi | Tek Ana Sayfa; önce kullanım sayacı ölçülür | D §3 |
| KARAR K-22 | AI Merkezi kurum menüsünden kalksın mı; otomatik yayın | Kalksın; müşteriye giden her çıktı insan onayından geçsin | D §8, H §14 |
| KARAR K-23 | Ön yüz: tek React kabuk mu | Evet, alan alan | H §10 |
| KARAR K-24 | Tek kimlik ve çok kurumlu üyelik | Model şimdi, özellik sonra (P3) | H §11 |
| KARAR K-25 | Saatlerin UTC'ye çevrilmesi | Sunucu saat dilimi ölçülmeden yapılmaz | Taşıma §10 |
| KARAR K-26 | Formlarda dosya yükleme ve imza alanı | Gerçek yapılana kadar paletten kaldır | B, F |
| KARAR K-27 | Hukuk görüşü bekleyenler (yapay zekâ izin metni, saklama ve imha, yurt dışına aktarım) | Görüş gelmeden ilgili özellik yayınlanmaz | J |
| KARAR K-28 | Kesim tarihi ve müşteri duyurusu | İki başarılı provadan sonra belirlenir | Taşıma §13 |
| KARAR K-29 | Masrafı kim girer, kim kesinleştirir | Herkes taslak yakalar; Finans Sorumlusu kesinleştirir | D §16, F §5 |
| KARAR K-30 | Plan onayı ve bütçe revizyonu onayı kimde | Kurum yöneticisi onaylar; danışman inceler. Revizyona onay adımı yeni alan ister | D §16, E §10.3 |
| KARAR K-31 | Raporların farklı hüküm verdiği tablolar (alan geçmişi, pano düzeni, yapay zekâ taslak ve iz tabloları, kural motoru, makro, öneri ve günlük sayaç tabloları) | G1 ve G2'de hepsi yerinde kalır; hüküm ilgili G3 diliminde verilir | EK-B §14 |
| KARAR K-32 | Danışman süresinde yanıt vermezse ya da kuruma danışman atanmamışsa onay kapıları | Süre dolunca kurum ilerler, kayıt düşülür | C §12 |

---

## 7. Değişmez kurallar

1. Çok kiracılı veri yalıtımı, yetkilendirme, mevcut kayıtların korunması ve geriye dönük uyumluluk temel gereksinimdir.
2. Bugünkü depoda olmayan bir özellik, uç ya da altyapı varmış gibi anlatılmaz.
3. Ölçülmemiş kazanım iddia edilmez; **TAHMİN** olarak işaretlenir.
4. Yalnız tasarım uğruna teknoloji eklenmez.
5. Kullanıcıya görünen bütün metinler Türkçedir. Ürün adı **APYA Platform**'dur.
6. Sır değerleri (parola, anahtar, bağlantı dizesi) hiçbir belgeye yazılmaz; yalnız anahtar adları geçer.

Bu belgeler onaylandığında yeni depoya yeni bir mimari karar kaydıyla birlikte kopyalanmalıdır. Yeni depoya bu oturumdan yazılmamıştır.
