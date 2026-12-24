# H · Hedef mimari

> Sözlük: [README.md](README.md). Bu belge yeni depo (`apya-platform-next`) için **HEDEF**'tir. Yeni depoya bu çalışmada hiçbir şey yazılmadı.

## 1. İlkeler

1. Her adımda tek değişken: çalışma zamanı, altyapı ve ürün modeli ayrı ayrı değişir.
2. Modüler tek uygulama. Mikroservis, ileti aracısı, dağıtık önbellek ölçümle gerekliliği kanıtlanana kadar eklenmez.
3. Kiracı sınırı kodda açık yazılır ve testle denetlenir.
4. Eylemleri sunucu söyler; istemci yetki ve durum kuralı hesaplamaz.
5. Türetilmiş veri yeniden üretilebilir olmalıdır.
6. Tek veritabanı sağlayıcısı, tek ön yüz kabuğu, tek API erişim yolu.
7. Her şema değişikliği "genişlet → doldur → doğrula → çevir → daralt" ile yapılır.
8. Ölçülmeyen şey iyileştirilmiş sayılmaz.

## 2. Yeni deponun bugünkü durumu (KANIT)

| Konu | Durum |
|---|---|
| Faz | 0–4 bitti; sıradaki Faz 5 "Geçiş". `origin/main` = `9ec52ed` |
| Çerçeve | ABP yerine `Apya.Framework.*`; alan kodu eski depodan kopyalanıyor, tek dönüşüm `Volo.Abp` → `Apya.Framework` (ADR-0001) |
| Şema | "Şema farkı yok" kararı; çerçeve ABP tablo adlarını aynen kullanıyor |
| Eksikler | Gerçek veritabanı sağlayıcısı, migration, DbMigrator, Web giriş noktası yok; program geçmişinin 5 varlığı henüz eşitlenmedi |
| Uyumsuzluk | Yeni şifreleme eski şifreli değerleri okuyamıyor |
| Şema testi | PostgreSQL anlık görüntüsüne göre; canlı SQL Server ile karşılaştırma yok |
| Sürekli tümleştirme | Var (derleme, test, paket güvenlik denetimi) |

## 3. Sıralama kararı (KARAR K-01, KARAR K-04)

Ürün sahibinin yönergesi: "yeni depoda altyapıda her şeyi değiştirebiliriz." Yeni deponun yürürlükteki kararı (ADR-0001): "mimari korunur, şema farkı boş." Bu ikisi **çelişir** ve çelişki yeni bir karar kaydıyla çözülmelidir.

| | Öneri: Taşın → Sağlamlaştır → Yeniden kur | Alternatif: Yeniden kur → tek seferde taşın |
|---|---|---|
| Kesim sayısı | Üç küçük | Bir büyük |
| Kesimde değişen | Her seferinde tek şey | Çalışma zamanı + şema + ekranlar + belki motor |
| Veri riski | Düşük; ilk kesimde veri oynamaz | En yüksek: 227 tablonun tamamı tek gecede dönüşür |
| Geri dönüş | Kolay | Fiilen yok |
| Hareketli hedef | Eski depo kesimde donar, kısa sürer | Yeni ürün yazılırken eski sistem aylarca değişmeye devam eder |
| Kullanıcı | Önce hiçbir fark görmez, sonra dilim dilim yenilenir | Tek günde her şey değişir |
| Ne zaman doğru | Canlı müşteri varken | Canlı müşteri yokken |

**Öneri:** birinci yol. Kopyalama sözleşmesi G1 kesiminde biter; eski depo donar; yeniden tasarım yalnız yeni depoda yürür. Bunu yazan yeni mimari karar kaydı (ADR-0002) Hamle 3'ün önkoşuludur.

## 4. Çalışma düzeni (Hamle 2 sonrası)

```mermaid
flowchart LR
  T[Tarayıcı] --> V[Ters vekil + TLS]
  V --> W[Web süreci: API + herkese açık sayfalar]
  W --> D[(Veritabanı)]
  I[İşçi süreci: zamanlanmış işler, kuyruk, giden kutusu] --> D
  W --> N[(Nesne deposu: dosyalar)]
  I --> N
  I --> X[Dış: e-posta, push, webhook, takvim, kur, yapay zekâ]
  W -. olay .-> D
```

| Parça | Karar | Gerekçe |
|---|---|---|
| Barındırma | Paylaşımlı panelden kendi sunucumuza; Türkiye'de (**KARAR K-03**) | Bugün doğrudan veritabanı erişimi ve uzak masaüstü yok; işçiler uygulama havuzu yaşadıkça çalışıyor (rapor 10) |
| Veritabanı | Tek sağlayıcı; öneri PostgreSQL (**KARAR K-02**) | Ayrıntı: [DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) §7 |
| Web ve işçi | Aynı kod, iki süreç | 24 dönemsel işçi ve kuyruk bugün web sürecinin içinde; bazı günlük işler havuz geri dönüşümünde hiç çalışmayabiliyor (rapor 10) |
| Dosyalar | Nesne deposu; indirme imzalı adresle | Bugün tek düz klasör, uygulama sürecinden akıyor |
| Önbellek | Bellek içi; dağıtık önbellek yok | İkinci web örneği gerekene kadar |
| Ortamlar | Yerel · prova (dış dünyaya kapalı) · canlı | Prova ortamı kesimlerin önkoşulu |
| Yedek | Günlük tam + sürekli günlük yedeği; üç ayda bir geri yükleme denemesi | Bugün belgelenmiş bir yedek adımı yok |

## 5. Modüller

| Modül | Sahip olduğu | Kiracı |
|---|---|---|
| Kurum ve Kimlik | Kurum, üyelik, rol, izin, paket, abonelik, protokol, onay | İşletim kaydı + kurum |
| Katalog | Program, çağrı, künye, kaynak, tarama, geçmiş | **Kiracısız** (platform verisi) |
| Hibe Dosyası | Dosya, başvuru, karar, sözleşme, rapor | Kurum |
| Proje | Proje, iş adımı, görev, gösterge, risk, takvim | Kurum |
| Finans | Bütçe, hareket, fatura, dilim, kur damgası | Kurum (kur tablosu platform) |
| Belge | Dosya nesnesi, belge, istenen belge, form, paylaşım | Kurum |
| Bildirim | Olay, alıcı kuralı, tercih, giden kutusu, teslim | Kurum |
| Yapay Zekâ | Öneri, iş hattı, izin, kota, iz | Kurum + platform |
| İşletim | Zamanlama, denetim, sağlık, aktarım, geri bildirim | Platform |

Kurallar: modüller birbirinin tablosuna doğrudan erişmez; yalnız açık arayüz ve olay. Tek veritabanı bağlamı, modül başına veritabanı şeması. Kurallar mimari testle zorlanır (yeni depoda bu tür test zaten var).

## 6. Veri modeli ilkeleri

| Konu | Kural | Bugün |
|---|---|---|
| Kiracı | Kuruma ait her tabloda **boş olamayan** kurum kimliği; çocuk tablolarda da. Katalog tablolarında kurum kimliği **yoktur** | Kiracısız satır iki anlam taşıyor: "host'un verisi" ve "ortak katalog" (rapor 07 §6) |
| Bağ | Her mantıksal bağ yabancı anahtardır; kurum + kimlik bileşik anahtarla kurumlar arası bağ imkânsızdır | 116 yabancı anahtar var ama ödeme→fatura, görev→proje, fatura→proje yok |
| Silme | Host kaydından kurum verisine basamaklı silme yok | Çağrı silinirse başvurular da silinir |
| Para | Tutar + para birimi + kur + kur tarihi + damga durumu tek değer nesnesi | Birimsiz tutarlar, karışık toplamlar |
| Zaman | Olay anı UTC; takvim günü `date`; son tarih gün + kural; uygulama saat dilimi yapılandırmadan | Hepsi dilimsiz, çoğu yerel, bazısı UTC |
| Numara | Sayaç tablosu; kilitli artırma | Oku-artır-yaz ve "o yılın kayıt sayısı" |
| Eşzamanlılık | Her güncelleme sürüm damgası ister | Çoğu ekranda son yazan kazanır |
| Geçmiş | Kendi değişiklik geçmişi tablosu, sabit varlık kodu | Çerçeve tablosu, sınıf adıyla, 90 günde siliniyor |
| Numaralandırma | Sayısal değerler sabit | Uyuluyor |
| Dosya | Tek dosya nesnesi (özet, boyut, tür, anahtar) + bağ | 16 ayrı sütun |
| JSON | Sürümlü; içindeki kimlikler korunur | Sürümsüz |

## 7. Çekirdek kayıtlar

| Kayıt | Öz | Bugünkü karşılığı |
|---|---|---|
| **Kurum** | Tek müşteri kaydı; açık yaşam döngüsü | Kiracı + kiracı profili + firma profili + kayıt talebi |
| **Üyelik** | Kişi ↔ kurum ↔ rol; danışman ataması | Kullanıcıdaki kiracı sütunu |
| **Hibe dosyası** | İlgiyle doğar, kapanışa kadar tek kayıt; saklanan aşama | İlgi + başvuru + karar + sözleşme + rapor, dört aşama ekseni |
| **Proje** | Tek kapıdan doğar: tek plan nesnesi, tek yazıcı | İki ayrı kurma yolu; biri para birimini kaybediyor, diğeri dilim açmıyor (rapor 01) |
| **İş (görev)** | Tek taşıma komutu; geçiş kuralı | İki taşıma yolu farklı davranıyor |
| **Para hareketi** | Gider, gelir ve tahsilatın tek defteri; fatura hareket üretir | Üç ayrı tablo, bağsız |
| **Bütçe kalemi** | Onaylı bütçe yalnız revizyonla değişir | Kapalı projede bile düzenlenebiliyor |
| **Dilim** | Projede tek defter; dosya okur | İki ayrı dilim tablosu + gelir |
| **Gerçekleşme** | Tek okuma modeli; esası proje ayarı (**KARAR K-20**) | En az 8 ayrı hesap; faturalar hiç sayılmıyor |
| **İstenen belge** | Hibe gereksinimi, uyum ve teslim için tek kavram | Üç ayrı yapı |
| **Öneri** | Yapay zekânın her çıktısı: hedef, değer, alıntı, güven, karar | Alan başına ayrı yapılar |
| **Bekleyen iş** | Ana Sayfa'nın okuma modeli | Yok |

## 8. Eylem modeli

Durum makineleri kodda veri olarak tanımlanır: durum, geçiş, koşul, sahip, son tarih kuralı. Tek çözücü kayıt ve kullanıcıdan `eylemler` listesini üretir ([NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) §8). Aynı çözücü komutu çalıştırmadan önce de çağrılır: ekranda görünmeyen eylem API'den de yapılamaz. Bugün ilerletme ucunun kapısız olduğu biliniyor (rapor 01).

## 9. API

| Konu | Kural |
|---|---|
| Okuma | Ekran başına tek "ekran sorgusu"; sekme ve panel açılınca yüklenir |
| Yazma | Adlandırılmış komutlar (`POST …/eylemler/{kod}`); genel "güncelle" ucu yok |
| Liste | İmleçli sayfalama; süzgeç ve sıralama sunucuda |
| Eşzamanlılık | `ETag` ve `If-Match` |
| Hata | Tek biçim: kod, Türkçe ileti, alan, sonraki adım |
| İstemci | Sunucu şemasından üretilen tipli istemci; tek erişim yolu (bugün en az 7) |
| Kapsam | Her uç üç okuma yolundan birini açıkça seçer: katalog · kendi kurumum · danışman olarak (gerekçeli, kayıtlı) |

## 10. Ön yüz (KARAR K-23)

Bugün: 286 sayfa şablonu, 92 sayfa betiği, 16 React girişi; kabuk her sayfada betiklerle yeniden kuruluyor (rapor 08). Hedef: **tek React + TypeScript kabuk**; istemci yönlendirmesi; tek sorgu önbelleği; tek gerçek zaman bağlantısı; rota bazlı kod bölme. Sunucu tarafında yalnız herkese açık sayfalar ve giriş kalır.

Geçiş alan alandır: yeni kabuk önce gelir, eski sayfalar onun içinde açılmaya devam eder, her dilim kendi ekranlarını yeni rotaya taşır. Ekranlardan önce **bileşen seti** yazılır (liste, kayıt başlığı, aşama şeridi, yan panel, form, boş durum, para ve tarih gösterimi). Mevcut React yatırımı ve testleri korunur; yeni teknoloji eklenmez.

## 11. Yetki

Etkin izin = rol izinleri ∩ (paket + kuruma tanınan istisna); çalışma anında hesaplanır, kurum başına sürüm sayacıyla önbelleğe alınır. Bugün paket özellikleri kuruma kopyalanıyor ve sapabiliyor. İzin adları korunur. Proje bazlı görünürlük kurum ayarıdır (**KARAR K-16**). Tek kimlik ve çok kurumlu üyelik için model şimdi kurulur, özellik sonra açılır (**KARAR K-24**). Bürünme gerekçeli, süreli ve kayıtlıdır; işletim hesaplarında iki adımlı giriş zorunludur.

## 12. Arka plan işleri

Ayrı süreç · kalıcı zamanlama tablosu (son koşu, sonraki koşu, sonuç) · tek lider kilidi · her işte "ne yapardım" kipi · işler yinelemeye dayanıklı · dış çağrılar **giden kutusu** üzerinden. Bugün son koşu kaydı ve süreçler arası kilit yok; DbMigrator da işçileri yüklüyor (rapor 10).

## 13. Bildirim hattı

Olay → alıcı kuralı → kullanıcı tercihi → giden kutusu → kanal → teslim durumu. Kullanıcı üç düzey görür: "Benden iş bekliyor", "Bilgi", "Özet". E-postada kayda götüren tek düğme. "Bir kez gönderildi" hafızası kendi tablosunda. Mevcut 70 tür ve tür + kayıt kimliğinden bağlantı üretme düzeni korunur. Bugün teslim kaydı yok; öneri bildirimi kurumun **bütün** etkin kullanıcılarına gidiyor (rapor 10).

## 14. Yapay zekâ hattı

Tek eşzamansız iş hattı: izin ve sürüm denetimi → maskeleme → istem enjeksiyonu temizliği → kota → çağrı → öneri kaydı → insan onayı. Sağlayıcı ve model gerçek adıyla kaydedilir. Müşteriye giden çıktı insan onayı olmadan yayınlanmaz (**KARAR K-22**). Kullanılmayan asistan ucu taşınmaz. İz metni maskelenmiş saklanır.

## 15. Önbellek

| Veri | Strateji | Geçersiz kılma |
|---|---|---|
| Hibe kataloğu | Sürümlü anlık görüntü, bellek içi; koşullu istek | Yayın anında sürüm artar |
| Kurum ayarları | Kurum başına, bellek içi | Yazmada |
| Kullanıcı izinleri | Kurum sürüm sayacıyla | Rol ya da paket değişince sayaç artar |
| Pano özetleri | Önbellek değil **okuma modeli** | Olayla |
| Referans verileri | Özetli adla durağan dosya | Dağıtımda |
| Döviz kurları | Platform tablosu; gün kapandıktan sonra değişmez | Günlük eşitlemede |

Her önbellek anahtarı kurum kimliğini taşır; bugün bir önbellek öğesinde kiracı ayrımı eksik görünüyor (rapor 09; ŞÜPHE). Ayrıntı: [PERFORMANCE_OPTIMIZATION.md](PERFORMANCE_OPTIMIZATION.md).

**Dört kural (performans belgesinin itirazları üzerine):**

1. İşçi süreci web sürecinin belleğini silemez. Geçersiz kılma veritabanındaki **sürüm damgası** üzerinden yapılır; web süreci damgayı okur.
2. Kullanıcıya özel `eylemler` taşıyan yanıtlar `private` işaretlenir ve doğrulayıcısına izin sürümü girer; yoksa ortak doğrulayıcı yanlış "değişmedi" yanıtı üretir. Liste satırlarında eylem hesabı satır başına sorgu doğurmamalıdır; sorgu bütçesi testiyle zorlanır.
3. Olayla beslenen okuma modelleri, Hamle 3 boyunca yeniden kurulmamış dilimler olay üretmediği için sapar. Geçiş süresince **zamanlanmış yeniden hesaplama ve mutabakat** zorunludur.
4. Herkese açık katalog sayfaları (G-01) için süreç içi çıktı önbelleği istisnadır: bugün her anonim istekte önbelleksiz çok sayıda sorgu çalışıyor (G belgesi, PRF-10).

İndeks kararları veritabanı motoru kesinleşmeden (**KARAR K-02**) verilmez; imleçli sayfalama, sayfa numarası bekleyen kayıtlı görünümlerle birlikte ele alınır (**KARAR K-14**).

## 16. Gözlem, güvenlik, test

| Konu | Hedef | Bugün |
|---|---|---|
| Günlük | Yapılandırılmış, dönen dosya ya da merkezi toplama | Tek dosya, dönmüyor |
| Ölçüm | Uç başına süre ve sorgu sayısı; işçi başına son koşu | Yavaş istek kaydı var; gerisi yok |
| Sağlık | Gerçek denetimler (veritabanı, depo, kuyruk) | Hazır olma ucu denetim yapmıyor; kabuktaki durum sabit "çalışıyor" |
| Sırlar | Ortam yapılandırması; depoda sır yok | Depodaki ayar dosyasında dolu alanlar var; sır değişimi gecikmiş |
| Test: veritabanı | Gerçek sağlayıcıyla | Bellek içi SQLite; iki gerçek sağlayıcı da sınanmıyor |
| Test: kiracı | Her uç için "başka kurumun verisi dönmez" | Yetki testlerde hep açık |
| Test: uçtan uca | On altın yolculuk | Yok |
| Test: taşıma | Altın veri kümesi | Yok |

## 17. Teknoloji kararları

| Ekle | Ekleme | Kaldır |
|---|---|---|
| Tek gerçek veritabanı sağlayıcısı · nesne deposu · ayrı işçi süreci · tipli istemci üretimi · ölçüm | Dağıtık önbellek · ileti aracısı · mikroservis · ayrı arama motoru · olay kaynaklı model · kapsayıcı düzenleyici | ABP · ikinci veritabanı sağlayıcısı · jQuery sayfa betikleri · tema köprüsü · kimlik sunucusu (dış istemci yoksa) |

## 18. Öneriler

| Kimlik · Öncelik | Mevcut sorun | Çözüm | Kullanıcıya faydası | Teknik faydası | Maliyet | Risk | Bağımlılık | Kabul ölçütü |
|---|---|---|---|---|---|---|---|---|
| **H-01 · P0** ADR-0002 | İki yönerge çelişiyor | Sıralamayı ve sözleşmenin bitişini yazan karar | — | Herkes aynı plana çalışır | Düşük | — | KARAR K-01, KARAR K-04 | Kayıt yeni depoda |
| **H-02 · P0** Kiracı kapsamı | Süzgeç yaklaşık 80 yerde elle kapatılıyor (rapor 07 §6) | Üç açık okuma yolu + mimari test | Verisi başkasına görünmez | Sızıntı sınıfı kapanır | Yüksek | Unutulan sorgu | G1 | Elle kapatma sıfır; her uçta kiracı testi |
| **H-03 · P1** İşçi süreci | İşçiler web sürecinde, kilitsiz, kayıtsız | §12 | Hatırlatmalar zamanında gelir | Web hafifler | Orta | Çift koşu | Hamle 2 | Her işin son koşusu görünür |
| **H-04 · P1** Eylem modeli | Kurallar ekranlara dağılmış | §8 | Doğru düğme | Tek kural kaynağı | Orta | Davranış farkı | G1 | Eylem tablosu testleri |
| **H-05 · P1** Tek kabuk ve tipli istemci | 7 erişim yolu, 92 betik | §9, §10 | Hızlı ve tutarlı ekran | Bakım azalır | Yüksek | Uzun geçiş | Bileşen seti | İlk dilim yeni kabukta canlıda |
| **H-06 · P1** Gerçek veritabanıyla test | İki sağlayıcı da sınanmıyor | Sürekli tümleştirmede gerçek motor | — | Süzgeçli indeks, harf, saat hataları yakalanır | Orta | Süre | KARAR K-02 | Testler gerçek motorda yeşil |
| **H-07 · P2** Para ve zaman değer nesneleri | Birimsiz tutar, karışık saat | §6 | Doğru toplam, doğru saat | Hata sınıfı kapanır | Yüksek | Dönüşüm | G3.3, G3.8 | Birimsiz tutar sütunu kalmaz |
| **H-08 · P2** Gözlem | Kesinti ve yavaşlık görünmüyor | §16 | — | Ölçüme dayalı karar | Orta | — | Hamle 2 | Uç başına p95 panosu |
| **H-09 · P3** Veritabanı düzeyinde satır güvenliği | Tek savunma katmanı kod | Kurum bazlı satır ilkeleri | — | İkinci savunma hattı | Yüksek | Bağlantı havuzu ayrıntıları | H-02 | Ham sorgu bile başka kurumu göremez |

## 19. Bilinmeyenler

Veritabanı boyutu ve büyümesi · hedef sunucu maliyeti · canlı yük ve gerçek yanıt süreleri · kimlik sunucusu uçlarını kullanan dış istemci · yeni çerçevenin alan geçmişini ve sıralı kimliği eskiyle aynı biçimde üretip üretmediği · e-posta ve web push'un canlıda çalışıp çalışmadığı.
