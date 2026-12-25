# Claude Design uygulama planı · APYA yeniden tasarımı

> **Durum:** taslak · **Tarih:** 2026-12-25 · Kaynak belgeler: [SCREEN_DESIGN_SPEC.md](../SCREEN_DESIGN_SPEC.md) (F), [NEW_INFORMATION_ARCHITECTURE.md](../NEW_INFORMATION_ARCHITECTURE.md) (D), [NAVIGATION_AND_ACTION_MAP.md](../NAVIGATION_AND_ACTION_MAP.md) (E), [USER_JOURNEY_MAP.md](../USER_JOURNEY_MAP.md) (C).
> Bu klasör, 36 ekranlık hedef tasarımın Claude Design'da çizilmesi için sırayla yapıştırılacak istemleri içerir. Hiçbir istem denenmedi; ilk koşu bir denemedir.

## 1. Dosyalar

| Dosya | İçerik | Ne zaman |
|---|---|---|
| `0-kullanim-ve-plan.md` | Bu dosya: sıra, ekler, denetim, açık kararlar | Önce okuyun |
| [1-ana-istem.md](1-ana-istem.md) | Kalıcı bağlam: ürün, marka, belirteçler, kabuklar, roller, ortak kurallar, örnek veri | Projeyi açınca **ilk** yapıştırılır |
| [2-adim-istemleri.md](2-adim-istemleri.md) | T0–T7 adım istemleri | Her adım ayrı yapıştırılır |
| [3-adim-istemleri-devam.md](3-adim-istemleri-devam.md) | T8–T13 adım istemleri, D1–D3 denetim istemleri, H1 teslim istemi | Her adım ayrı yapıştırılır |

## 2. Projeye eklenecek dosyalar

Ana istemden önce Claude Design projesine ekleyin. Ek okunamazsa istemler yine çalışır; bağlayıcı içerik istemlerin içine özetlendi.

| # | Dosya (eski depodaki yolu) | Neden |
|---|---|---|
| 1 | `docs/apya-next-tasarim/SCREEN_DESIGN_SPEC.md` | 36 ekranın 12 maddelik tanımı; istemlerdeki "F §…" göndermelerinin kaynağı |
| 2 | `docs/apya-next-tasarim/NEW_INFORMATION_ARCHITECTURE.md` | Menü, roller, Ana Sayfa bölümleri, sıradaki adım modeli |
| 3 | `docs/apya-next-tasarim/NAVIGATION_AND_ACTION_MAP.md` | Durum–eylem matrisleri (§4), "sıra kimde" kuralları (§6) |
| 4 | `docs/apya-next-tasarim/USER_JOURNEY_MAP.md` | Uçtan uca akışlar (T12 prototipleri için) |
| 5 | `src/Apya.Platform.Web/wwwroot/dynamic-assets/src/styles/tokens.css` | Bugünkü tasarım belirteçleri (boşluk, köşe, yoğunluk, yazı ölçeği, durum renkleri, açık/koyu yüzeyler) |
| 6 | `docs/design/brand/kaynak/README.md` | Marka işareti geometrisi, kilitler, asistan durum sözlüğü |
| 7 | `docs/design/brand/kaynak/assets/apya-isaret.svg`, `apya-mikro.svg`, `apya-yatay.svg` | İşaret ve yatay kilit |
| 8 | `docs/design/brand/kaynak/src/apya.css` | Marka renkleri ve hareket eğrileri |

Eklemeyin: yapılandırma dosyaları, veritabanı dökümü, gerçek kurum ya da kişi verisi, ekran görüntüsünde gerçek müşteri adı. Örnek veri ana istemde uydurma olarak tanımlıdır.

## 3. Sıra ve bağımlılık

Her adım bir öncekinin bileşenlerini kullanır; sırayı bozmayın. Bir adım kabul ölçütlerini geçmeden sonrakine geçmeyin.

| Adım | Kapsam | Ekranlar | Bağlı olduğu |
|---|---|---|---|
| T0 | Tasarım sistemi: belirteçler, yazı, renk, 23 ortak bileşen | — | Ana istem |
| T1 | İki kabuk, üst çubuk, mobil alt çubuk, durum bantları | Kabuk | T0 |
| T2 | Ana Sayfa (beş rol görünümü) ve ilk kurulum | K-01 | T1 |
| T3 | Hibe: keşif, çağrı, dosya listesi | K-02, K-03, K-04 | T1 |
| T4 | Hibe Dosyası (5 sekme, 6 aşama, kurum ve danışman görünümü) | K-05 | T3 |
| T5 | Projeler ve Proje (5 sekme) | K-06, K-07 | T1 |
| T6 | Görevler ve görev paneli | K-08, K-09 | T5 |
| T7 | Finans ve masraf yakalama (masaüstü + telefon) | K-11, K-12 | T5 |
| T8 | Belgeler, belge paneli, formlar | K-13, K-14, K-15 | T1 |
| T9 | Takvim, Gelen Kutusu, Arama ve komut paleti | K-10, K-16, K-17 | T1 |
| T10 | Ayarlar | K-18 … K-23 | T1 |
| T11 | Giriş, kayıt talebi, protokol; hesapsız ekranlar | K-24, G-01, G-02, G-03 | T0 |
| T12 | İşletim kabuğu ekranları | O-01 … O-09 | T4 |
| T13 | Uçtan uca tıklanabilir akışlar | 6 akış | T2 – T12 |
| D1–D3 | Denetim istemleri (tutarlılık, durum kapsamı, erişilebilirlik) | Hepsi | Her 3–4 adımda bir |
| H1 | Claude Code'a teslim paketi | Hepsi | T13 + D1–D3 |

## 4. Her adımdan sonra sizin bakacaklarınız

1. **Birincil düğme sayısı.** Her ekranda en çok bir birincil düğme var mı?
2. **Para.** Her tutarın yanında para birimi yazıyor mu; farklı birimler tek toplamda birleşmiş mi (birleşmemeli)?
3. **Sıra kimde.** Kayıt başlıklarında "Sıra: …" satırı var mı?
4. **Durum çizimleri.** Boş, yüklenme, hata, yetkisiz, salt okunur ve kapalı kayıt durumları çizilmiş mi?
5. **Ad.** Hiçbir yerde "Hitprot" ya da "PLATFORM" yazmıyor; ürün adı "APYA".
6. **Renk.** Birincil renk `#123B63`; mavi, çivit ve mor yok; durum renkleri yanında her zaman metin ya da simge var.
7. **Uydurma içerik.** Kaynağı olmayan kart, grafik ya da sayı eklenmiş mi (eklenmemeli)?

Sorun varsa adımı yeniden istemek yerine yorumla düzelttirin: "K-05 başlığında iki birincil düğme var; yalnız `Sözleşmeyi yükle` birincil kalsın."

## 5. Tasarımın dayandığı, henüz verilmemiş kararlar

Aşağıdakiler belgelerde varsayımla yazıldı. Tasarım bu varsayımlarla çizilir; karar değişirse etkilenen ekranlar yeniden çizilir. İşaretli olanlar için istemler **iki seçenek** çizdirir, siz seçersiniz.

| Karar | Tasarımdaki varsayım | Etkilenen | İki seçenek çizilir mi |
|---|---|---|---|
| KARAR K-21 | Tek Ana Sayfa; `/Makro` açılışı kalkar. Daha önce verilmiş "açılış `/Makro`" kararıyla çelişir, onayınız yok | K-01 | Hayır; karar sizde |
| KARAR K-18 | Kurum dosyayı kendisi açar, rapor ve itirazı hazırlar; onay danışmanda | K-03, K-05 | Hayır |
| KARAR K-19 | Keşif her pakette açık, dosya açma pakete bağlı | K-02, K-03 | Hayır |
| KARAR K-16 | Proje bazlı görünürlük ve Koordinatör üyeliği | K-06, K-07, K-19 | Hayır |
| KARAR K-17 | Görevde inceleme adımı proje ayarıyla açılır | K-08, K-09 | Evet (T6: incelemeli ve incelemesiz) |
| KARAR K-29 (F §5 #4) | Herkes taslak masraf yakalar, Finans Sorumlusu kesinleştirir | K-07, K-11, K-12 | Hayır |
| F §5 #5 | Proje › Finans tek sayfada dört çapa bölüm | K-07 | Evet (T5: dört bölüm ya da ayrı Bütçe sekmesi) |
| F §5 #12 | Takvim ve Belgeler ana menüde kalır | Kabuk | Evet (T1: 7 öğeli ve 5 öğeli menü) |
| Nötr renkler | Bugünkü belirteçler soğuk gri, marka paketi sıcak gri kullanıyor; hangisi olacağı yazılı değil | Hepsi | Evet (T0) |

## 6. Sınırlar

- **Yalnız tasarım.** Bu istemler kod, şema ya da yapılandırma değiştirmez. Yeni depoda yeniden tasarım kodu, Hamle 1 bitmeden başlamaz (yeni depo, ADR-0002). H1'in çıktısı o güne kadar teslim paketi olarak bekler.
- **Ölçülmemiş hedefler.** Belgelerdeki süre ve boyut sayıları hedeftir; tasarımda "hızlı" izlenimi veren sahte ölçüm gösterilmez.
- **Bugün olmayan özellikler.** Belgelerde "bugün yok" diye işaretli özellikler (ilk kurulum adımları, öneri kalıbının her yerde kullanımı, kurumun dosyayı kendisinin açması gibi) hedef tasarımın parçasıdır ve çizilir.
- **Katalog kuralı.** Örnek çağrı ve kuruluşlarda LGBT/trans desteği içeren içerik kullanılmaz; O-04 ve O-05'te bu kural yayın denetim listesinde ve ret nedenlerinde ayrı madde olarak görünür.
