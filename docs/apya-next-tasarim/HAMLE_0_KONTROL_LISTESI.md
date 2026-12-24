# Hamle 0 · Güvenceye al — kontrol listesi

> Bu hamlede **hiçbir şey değişmez**: kod yok, şema yok, dağıtım yok. Amaç üç şeyi kanıtlamak: yedekten dönülebiliyor, geçmiş silinmiyor, canlı verinin durumu biliniyor.
> Ayrıntı ve gerekçe: [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) §3, §5, §12.2.

## A. Yalnız sizin yapabilecekleriniz

Canlı sunucuya yalnız barındırma paneli üzerinden erişilebildiği için bu adımlar sizdedir. Sırayla yapın; her birinin yanına sonucu yazın.

| # | Adım | Nerede | Sonuç (siz doldurun) |
|---|---|---|---|
| A1 | **Saklama süresini 3650 gün yapın.** İşletim (host) hesabıyla girin → `/Admin/Feedback/Settings` → "Saklama süresi (gün)" → 3650 → Kaydet | Canlı uygulama | ☐ Yapıldı · tarih: |
| A2 | **Veritabanının tam yedeğini alın** (`.bak` ya da panelin "dışa aktar" dökümü) | Barındırma paneli › Veritabanları | ☐ Dosya adı ve boyutu: |
| A3 | **`App_Data` klasörünü indirin** (içinde `uploads`, `feedback-uploads`, `DataProtection-Keys`) | Panel › Dosya Yöneticisi | ☐ Dosya sayısı ve toplam boyut: |
| A4 | **Yapılandırma dosyalarını kopyalayın:** `appsettings.secrets.json`, `web.config`, `openiddict.pfx` | Panel › Dosya Yöneticisi | ☐ Alındı |
| A5 | **Sunucunun saat dilimini öğrenin.** Barındırma firmasına sorun ya da panelin sunucu bilgisi sayfasına bakın | Panel ya da destek | ☐ Saat dilimi: |
| A6 | **Şifreleme parolası tanımlı mı?** `appsettings.secrets.json` içinde `StringEncryption` › `DefaultPassPhrase` anahtarı **var mı ve dolu mu** — yalnız "var / yok / boş" yazın, **değeri hiçbir yere yazmayın** | A4'teki dosya | ☐ var · ☐ yok · ☐ boş |
| A7 | **Canlıda hangi sürüm kurulu?** Uygulamanın alt bilgisindeki ya da "Hakkında" ekranındaki sürüm | Canlı uygulama | ☐ Sürüm: |
| A8 | **Düzenli yedek var mı?** Panelde zamanlanmış yedek tanımlı mı, en son ne zaman çalışmış | Panel › Yedekleme | ☐ var, son tarih: · ☐ yok |

**Güvenlik:** A2–A4'teki dosyalar gerçek kişisel veri ve sır içerir. Şifreli bir diskte tutun; e-posta, sohbet ya da bulut paylaşımıyla göndermeyin; bu sohbete **yapıştırmayın**. Bana yalnız yerel klasörün yolunu söylemeniz yeter.

## B. Dosyalar yerel makinede olunca benim yapacaklarım

Hepsi yerelde, canlıya dokunmadan. Her biri sizin onayınızla başlar.

| # | Adım | Çıktı |
|---|---|---|
| B1 | Yedeği **ayrı adlı** yerel bir veritabanına geri yüklemek (ortak geliştirme veritabanına değil) | Geri yükleme kanıtı |
| B2 | **Kopyayı dış dünyaya kapatmak:** webhook aboneliklerini kapatmak, bildirim cihaz kayıtlarını ve takvim belirteçlerini boşaltmak, bekleyen kuyruğu durdurmak. Uygulama bu adımdan **önce** kopyayla açılmaz | Kapatma raporu |
| B3 | [EK-C_OLCUM_SORGULARI.md](EK-C_OLCUM_SORGULARI.md) içindeki salt okunur sorguları koşmak (sayımlar B2'den önce alınır) | Doldurulmuş sonuç tablosu |
| B4 | Dosya envanteri: her dosyanın özeti; satırı olup dosyası olmayanlar ve dosyası olup satırı olmayanlar | Üç liste |
| B5 | Uygulamayı kopyayla açıp bir giriş ve bir belge indirme denemek | "Yedekten dönülebiliyor" kanıtı |
| B6 | Sıfır dışı her ölçüm sonucu için karar önerisi yazmak | Karar listesi |
| B7 | İş bitince kopyayı ve indirilen dosyaları silmek; silindiğini kaydetmek | Silme kaydı |

## C. Bu hamlenin bitiş ölçütleri

- ☐ Saklama süresi 3650 gün; en eski alan geçmişi kaydının tarihi biliniyor.
- ☐ Yedek başka bir makinede geri yüklendi ve uygulama onunla açıldı.
- ☐ Ölçüm tablosu dolu; sıfır dışı her sonucun kararı yazılı.
- ☐ Dosya envanteri çıkarıldı.
- ☐ Sunucu saat dilimi, şifreleme parolasının durumu ve canlı sürüm yazılı.
- ☐ Düzenli yedek kurulu ve bir sonraki geri yükleme denemesi takvimde.

## D. Bu hamlede verilecek kararlar

| Karar | Neye bağlı |
|---|---|
| KARAR K-04 Dondurma günü | Canlı sürüm (A7) ve bekleyen paketler |
| KARAR K-05 Şifreli alanlar | A6 ve şifreli satır sayısı (B3) |
| KARAR K-02 Veritabanı motoru | Veritabanı boyutu (B3) ve sunucu maliyeti |
| KARAR K-25 Zaman dönüşümü | A5 |
| KARAR K-06, K-08, K-09, K-10 | B3'teki satır listeleri |

## E. Bilinen belirsizlik

Saklama işi kodda her gün çalışıp 90 günden eski geçmişi siliyor görünüyor; ancak günlük işlerin canlıda hiç çalışmıyor olabileceği yönünde doğrulanmamış bir şüphe de var. B3'teki "en eski alan geçmişi" sorgusu hangisinin doğru olduğunu gösterir. A1 her iki durumda da yapılmalıdır.
