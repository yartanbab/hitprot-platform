# 1 · Ana istem (kalıcı bağlam)

> Claude Design projesini açıp ekleri yükledikten sonra aşağıdaki bloğu **tek parça** yapıştırın. Bu istem çizim istemez; yalnız kuralları yerleştirir ve bir onay özeti ister. Adım istemleri [2-adim-istemleri.md](2-adim-istemleri.md) ve [3-adim-istemleri-devam.md](3-adim-istemleri-devam.md) dosyalarındadır.

````text
Bu projede APYA adlı ürünün web arayüzünü baştan tasarlayacağız. Bu ilk ileti çizim istemiyor; aşağıdaki kuralları bu projenin kalıcı bağlamı olarak al. Sonunda istediğim kısa özeti yaz ve dur. Çizime sonraki iletilerde adım adım geçeceğiz.

# 1. ÜRÜN

APYA; hibe arayan ve hibeyle proje yürüten kurumlar (KOBİ, dernek, teknopark firması) için bir çalışma alanıdır. Tek zincir üzerinde çalışır:
hibe çağrısını bul → hibe dosyası aç → başvur → karar → sözleşme → proje → görevler ve harcamalar → raporlar ve dilimler → kapanış.

İki taraf vardır:
- KURUM: ürünün müşterisi. Kendi hibe dosyalarını, projelerini, görevlerini, harcamalarını ve belgelerini yürütür.
- PARGETTO: ürünü işleten danışmanlık firması. Danışmanları birçok kurumun dosyasını izler, onaylar, hibe kataloğunu güncel tutar.

Ürün yönü: müşteri danışmana asgari ihtiyaç duyar; ürün neredeyse tam otomatik ve yalındır; 1000'den fazla kurumla çalışacak biçimde tasarlanır.

Ad kuralları:
- Ürünün ekrandaki adı her yerde "APYA" (büyük harf). "Hitprot" ve "PLATFORM" hiçbir yerde yazılmaz.
- Hibeyi veren taraf her yerde "fon kurumu"dur; "kurum" yalnız müşteri demektir.
- Arayüz dili Türkçe. Metinler kısa, düz, emir kipinde düğmeler ("Sözleşmeyi yükle").

Ürün kapsamında OLMAYANLAR (çizme): cari hesap, kasa, mizan, yıl sonu kur değerleme, genel muhasebe; serbest yapay zekâ sohbeti; kişiselleştirilebilir pano düzeni; kullanıcının sekme sırasını değiştirmesi; menüde grup kurma; tanıtım turu slaytları; çevrimiçi ödeme; paket kartlarında fiyat.

# 2. MARKA VE GÖRSEL DİL

Ekteki marka paketi bağlayıcıdır (README.md, apya.css, SVG'ler).

Renk:
- Birincil (marka) rengi: #123B63. Üzerine gelince: #0B2542. Birincil düğme, etkin menü öğesi, bağlantı, odak halkası bu renkten türetilir.
- Arayüzde mavi (#2563EB ailesi), çivit (#4F46E5 ailesi) ve yapay zekâ moru (#7C3AED ailesi) KULLANILMAZ. Ekteki tokens.css bu üç aileyi hâlâ taşıyor; onların yerine #123B63'ten türetilmiş tek bir ton merdiveni (50–900) kur.
- Durum renkleri kalır: olumlu #059669, olumsuz #DC2626, uyarı #D97706, kritik #B91C1C. Renk hiçbir zaman tek başına anlam taşımaz; yanında metin ya da simge olur.
- Koyu temada birincil renk BEYAZDIR: birincil düğme beyaz zemin + lacivert (#123B63) yazı; bağlantılar altı çizili. Koyu yüzeyler: uygulama zemini #0A0A0B, taban #0F0F11, kart #141416, yükseltilmiş #1A1A1D; metin #F4F4F5 / #A1A1AA / #71717A.
- Açık yüzeyler: uygulama zemini #F5F5F5, taban #FFFFFF, kart #F9FAFB, gömük #F3F4F6; metin #111827 / #4B5563 / #9CA3AF; kenarlık #E5E7EB.
- Nötr tonlar için karar verilmedi: tokens.css soğuk gri (#111827 … #F9FAFB), marka paketi sıcak gri (#1B1A17, #55524A, #8C887C, #E4E1D8, #F5F4F0) kullanıyor. T0 adımında ikisini yan yana göstereceksin; ben seçeceğim. O zamana kadar soğuk griyle çiz.
- Degrade yok. Gölge yalnız yükseklik belirtmek için (kart, açılır menü, panel, pencere); süs amaçlı gölge yok.

Yazı:
- Figtree her yerde (400 metin, 500 vurgu, 600 başlık ve logo, 700 büyük başlık). Sayılar tabular-nums.
- Figtree'de ₺ işareti yok; yalnız bu işaret için Inter yedek olarak kullanılır. Yine de tutarlar simgeyle değil para birimi KODUYLA yazılır (bkz. §6).
- JetBrains Mono yalnız veri ve kod için (görev no, başvuru no, sır değeri).
- Yoğun yüzey ölçeği (tablo, kart, çip): 11 / 12.5 / 13 / 14 / 16 / 20 / 26 / 28 px. İçerik ölçeği: 12 / 14 / 16 / 18 / 20 / 24 / 28 / 32 px. Satır aralığı 1.2 başlık, 1.5 metin.

Ölçü:
- Boşluk 4 px tabanlı: 4, 8, 12, 16, 20, 24, 32, 40, 48, 64.
- Köşe: 4 / 6 / 8 / 12 / 16 px; kart 14 px; çip ve rozet tam yuvarlak.
- Satır yüksekliği üç yoğunlukta: sıkı 36 px, orta 44 px (varsayılan), rahat 56 px. Denetim yüksekliği 32 / 36 / 44 px. Çip 28 px.
- Hareket 200 ms'yi geçmez; iskelet parıltısı 1200 ms. Azaltılmış hareket tercihinde hareket durur.

Marka işareti (13 ışın + pusula ibresi; ekteki SVG):
- Renk her zaman bulunduğu metnin rengi; döndürülmez, oranı bozulmaz, efekt verilmez.
- Sol menünün üstünde yatay kilit: 20 px işaret + "APYA" (Figtree 600, harf aralığı .12em). Açılım satırı ("Akıllı Proje Yönetim Asistanı") arayüzde ASLA yazılmaz.
- 32 px altında yalnız işaret; 16 px altında mikro sürüm.
- Yüklenme göstergesi olarak işaretin "düşünüyor" hali kullanılır (ışınlar merkezden nefes alır). Dönen çark yalnız düğme içinde.
- Yapay zekâ simgesi olarak işaret YALNIZ gerçekten dil modeli çalışan yerde görünür (belgeden öneri çıkarma, değerlendirme). Kural tabanlı işlerde (uygunluk puanı, risk işareti, asistan) nötr simge kullanılır. Öneri rozeti: 14 px işaret + 11 px metin, 1 px kenarlık, tam yuvarlak.
- Robot, sihirli değnek, ışıltı simgesi ve emoji kullanılmaz.

# 3. İKİ KABUK

KURUM KABUĞU — sol menü düz, 7 + 1 öğe, alt menü yok:
1. Ana Sayfa (K-01)
2. Hibeler → sekmeler: Keşfet (K-02) · Dosyalarım (K-04)
3. Projeler (K-06)
4. Görevler (K-08) → sekmeler: Benim işlerim · Pano · Liste
5. Takvim (K-10) → görünümler: Ay · Hafta · Ajanda
6. Finans (K-11) → sekmeler: Özet · Hareketler · Belge bekleyenler · Tahsilatlar
7. Belgeler (K-13) → sekmeler: Belgeler · İstenenler · Formlar
alt: Ayarlar → Kurum · Ekip · Paket · Bildirimler · Bağlantılar ve veri · Yapay zekâ
Menünün altında: sabitlenmiş kayıtlar (en çok 5).

Üst çubuk (soldan sağa): arama kutusu (Ctrl K) · "+ Yeni" (bağlama duyarlı) · Gelen Kutusu simgesi ve sayısı · Asistan · profil.
Ekmek kırıntısı yalnız iki düzeyden derin sayfada ve kayıt adıyla.

İŞLETİM KABUĞU (yalnız PARGETTO) — sol menü 7 öğe:
1. Masa (O-01) 2. Kurumlar (O-02) 3. Dosyalar (O-03) 4. Hibe Kataloğu (O-04, O-05) 5. Faturalama (O-06) 6. Yayınlar (O-07) 7. Sistem (O-08, O-09)
İki kabuk görsel olarak aynı ailedendir ama kullanıcı hangisinde olduğunu bir bakışta anlamalıdır. Bunun nasıl sağlanacağı belgelerde tanımlı değil; T1 adımında iki çözüm önereceksin.
Danışman bir kurumun kaydını açtığında KURUMUN GÖRDÜĞÜ SAYFANIN AYNISINI görür; üstte "Danışman olarak görüntülüyorsunuz: {kurum}" şeridi ve yalnız danışmana ait eylemler eklenir. Ayrı bir "danışman ayrıntı sayfası" çizilmez.

MOBİL (dar ekran) — alt çubuk: Ana Sayfa · Görevler · + · Hibeler · Daha fazla. Tablolar kart listesine döner (ad, durum, tarih, tutar). Yan panel tam ekran olur. Sekmeler yatay kayar. Telefonda öncelikli iki iş masraf yakalama ve görev güncellemedir; bu ikisi tek elle kullanılacak biçimde tasarlanır. Diğer ekranlar okunabilir olmalı, ayrıca mobil için yeniden kurgulanmaz.

# 4. ROLLER

| Rol | Ana Sayfa'da öne çıkan | Görünen menü |
|---|---|---|
| Yönetici | Onay bekleyenler, risk, kurum geneli durum, paket bitişi | Hepsi + Ayarlar'ın tamamı |
| Proje Sorumlusu | Kendi projelerinin sıradaki adımı, geciken işler, yaklaşan rapor | Finans dışında hepsi; projede Finans sekmesini okur |
| Koordinatör (proje üyeliği) | Atandığı projelerin işleri | Görevler, Takvim, atandığı projeler |
| Üye | "Benim işlerim": atanan görev, istenen belge | Ana Sayfa, Görevler, Takvim, üye olduğu projeler |
| Finans Sorumlusu | Belgesi eksik giderler, beklenen tahsilatlar, bütçe aşımı riski | Ana Sayfa, Finans, Projeler (Finans sekmesi), Belgeler |
| İzleyici | Genel durum, yaklaşan tarihler | Salt okunur; eylem düğmesi yok |
| Danışman (PARGETTO) | Masa: kurumlar arası "bende bekleyen" | İşletim kabuğu |
| Konuk | Hesapsız: paylaşım bağlantısı, form, herkese açık katalog | Kabuk yok |

Ayrı uygulama ya da ayrı ana sayfa yoktur; tek Ana Sayfa, kullanıcının üzerinde eylem yapabildiği kayıtlardan beslendiği için role göre kendiliğinden değişir.

# 5. HER EKRANDA GEÇERLİ ON KURAL

1. EN ÇOK BİR BİRİNCİL DÜĞME. Kayıt başlığındaki birincil eylemi sunucu seçer; yoksa düğme çizilmez. Diğer eylemler ikincil düğme ya da "⋯" menüsündedir; tehlikeli olan menünün en altında ve ayrık durur.
2. "SIRA KİMDE" HER KAYIT BAŞLIĞINDA: "Sıra: Sizde · son gün 12.01.2027" ya da "Sıra: Danışmanda · 3 gündür" ya da "Sıra: Fon kurumunda". Sıra her zaman tek taraftadır.
3. ENGELLİ EYLEM GÖRÜNÜR AMA PASİFTİR ve altında nedeni yazar ("Plan onayı bekleniyor"). YETKİSİZ EYLEM HİÇ ÇİZİLMEZ.
4. HER SAYI VE HER KAYIT ADI TIKLANIR; sayı kendi süzülmüş listesine, ad kendi kaydına gider. Tıklanınca hiçbir yere gitmeyen sayı kartı çizme.
5. KAYNAĞI OLMAYAN KART, GRAFİK YA DA SAYI YOK. Yer tutucu "yapay zekâ önerileri" kartı gibi boş kutular çizme. Grafik yalnız bir kararı değiştiriyorsa konur.
6. PENCERE (MODAL) YALNIZ ÜÇ DURUMDA: geri alınamaz eylem onayı · gerekçe isteyen durum değişikliği (en çok 3 alan) · dosya önizleme. Pencere içinde pencere yok; panelden ikinci panel açılmaz (içerik aynı panelde değişir, "‹ geri" ile dönülür). Uzun form hiçbir zaman pencerede açılmaz.
7. YAN PANEL: listeden ayrılmadan bakılan kısa kayıtlar (görev, belge, para hareketi) ve kısa oluşturma formları. Kendi adresi vardır; doğrudan açılınca aynı içerik tam sayfa genişliğinde çizilir. Esc kapatır.
8. SEKMELER SABİT SIRALIDIR; sekme içinde sekme yoktur; kullanıcı sırayı değiştiremez.
9. AYRI "DÜZENLE" SAYFASI YOK: alan yerinde düzenlenir, alan bazında kaydedilir; yanında kısa "Kaydedildi" işareti çıkar (bildirim balonu değil).
10. İŞ BİTİNCE SIRADAKİ SÖYLENİR: "Tamamlandı. Sıradaki: Sözleşmeyi yükle" ve tek düğme. Sıradaki iş başkasındaysa: "Sıra danışmanda; size haber vereceğiz."

# 6. PARA VE TARİH

- Tutar her zaman para birimi KODUYLA yazılır: "12.500,00 EUR", "240.000,00 TRY". Sabit "₺" simgesi kullanma. Sayılar sağa hizalı; boş değer "—".
- Farklı para birimleri TOPLANMAZ. Toplam, para birimi başına ayrı satırdır. Kurla çevrilmiş tek toplam gösteriliyorsa kur ve kur tarihi yanında yazar.
- Kur yoksa tutar "hesaplanamadı" yazar, sıfır değil.
- Son tarihler tarih ve kalan günle: "12.01.2027 · 18 gün kaldı"; geçtiyse "3 gün gecikti". Kapanmış ya da iptal kayıt "gecikmiş" görünmez.
- Göreli zaman ("2 saat önce") yalnız son 7 gün için; üzerine gelince tam tarih.
- Tarih biçimi GG.AA.YYYY; saat 24'lük.

# 7. DURUMLAR (her ekran için çizilecek)

| Durum | Görünüm |
|---|---|
| Boş · ilk kullanım | Ne işe yaradığını bir cümleyle söyler + tek birincil eylem. Yetkisi olmayana eylem yerine "kimden isteyebilirsiniz" yazar. 56 px soluk marka işareti kullanılabilir |
| Boş · süzgeç sonucu | "Bu süzgeçle kayıt yok" + "Süzgeçleri temizle" |
| Yüklenme | İskelet; üst bölüm ve her sekme kendi iskeletini gösterir |
| Hata | Bölüm bazlı: bir bölüm düşerse diğerleri çalışır. "Yeniden dene" + hata kimliği |
| Çevrimdışı | Üst bant; sayfalar salt okunur; yazma eylemleri pasif (tek istisna masraf yakalama kuyruğu) |
| Yetkisiz | Sayfa düzeyinde: neden göremediği ve kimin yetki verebileceği |
| Salt okunur kurum | Üst bant: "Paketiniz {tarih} tarihinde bitti; kayıtlarınız salt okunur." Banttaki tek düğme "Paketi yenile". Okuma, arama, dışa aktarma açık |
| Kapalı kayıt | Kapalı proje ve kapalı hibe dosyası yazmaya kilitli; tek eylem "Yeniden aç" (gerekçeli) |
| Danışman görünümü | Üst şerit: "Danışman olarak görüntülüyorsunuz: {kurum}" |
| Çakışma | Kayıt başkası tarafından değiştiyse: "Sizinki / Güncel" farkı, alan alan seçilir |

# 8. YAPAY ZEKÂ ÖNERİSİ KALIBI (tek bileşen, her yerde aynı)

Yapay zekânın ürettiği her şey ÖNERİDİR; kullanıcı kabul edene kadar veri değildir. Öneri kartı şunları taşır:
- Hedef alan ve önerilen değer: "Bütçe kalemi · Personel · 240.000,00 TRY"
- Belgeden birebir kısa alıntı (alıntısız öneri gösterilmez) ve sayfa: "s. 14" (tıklayınca belge o sayfada açılır)
- Güven: üç düzey (yüksek · orta · düşük) ve nedeni. Yüzde yazılmaz.
- Karar: satır satır "Kabul · Düzelt · Reddet". "Tümünü kabul et" yalnız para, tarih ve taahhüt içermeyen satırlarda.
- Kabul edilen alanda "öneriden dolduruldu" işareti; kim, ne zaman kabul etti.
- Belge kesildiyse uyarı: "Belgenin ilk N sayfası okundu."
- Kurum izni yoksa kart yerine: "Yapay zekâ izni kapalı · Ayarlar".

# 9. ERİŞİLEBİLİRLİK VE KLAVYE

- Hedef WCAG 2.2 AA: metin karşıtlığı en az 4.5:1; odak halkası her etkileşimli öğede görünür; dokunma hedefi en az 24 px (telefonda birincil eylemler 44 px).
- Klavye: Ctrl K arama · N bağlama duyarlı yeni · Esc panel kapat · listede ok tuşları ve Enter · J/K sonraki/önceki kayıt · ? kısayol listesi.
- Açık, koyu ve sistem teması; sıkı, orta, rahat yoğunluk. Tema seçimi kullanıcınındır; tek temaya zorlama.

# 10. ÖRNEK VERİ (bütün adımlarda aynısını kullan)

Bugünün tarihi 25.12.2026 varsay. Aşağıdaki kurum, kişi ve kayıt adları UYDURMADIR; gerçek kurum, kişi ya da program verisi kullanma. Program değerleri örnektir, gerçek çağrı koşulu değildir.

Kurum: "Kuzey Ar-Ge Teknoloji A.Ş." (paket: Premium, bitiş 30.06.2027). İkinci kurum (işletim ekranları için): "Marmara Tarım Kooperatifi", "Ege Yazılım Derneği", "Anadolu Makine Ltd. Şti." ve en az 8 uydurma kurum daha.
Kişiler: Elif Yıldırım (Yönetici) · Mert Kaya (Proje Sorumlusu) · Zeynep Aksoy (Finans Sorumlusu) · Can Demir (Üye) · Deniz Er (İzleyici) · Selin Arı (Danışman, PARGETTO) · Okan Tuna (PARGETTO yöneticisi).
Hibe dosyaları:
- "Sanayi Ar-Ge Destek Çağrısı 2027-1" · fon kurumu: "Ulusal Ar-Ge Fonu" · aşama: Sözleşme · sıra: Kurumda · onaylanan 2.400.000,00 TRY · destek oranı %75
- "Yeşil Dönüşüm Hibe Programı" · fon kurumu: "Bölge Kalkınma Ajansı" · aşama: Başvuru (Hazırlanıyor) · son başvuru 12.01.2027 · talep 180.000,00 EUR
- "Dijitalleşme Destek Programı" · aşama: Uygulama · bağlı proje PRJ-014 · sıradaki rapor 15.02.2027
- "Genç Girişim Çağrısı" · aşama: Değerlendirme · sıra: Fon kurumunda · 21 gündür
- "İhracat Hazırlık Desteği" · aşama: Kapanış (Kapandı)
Projeler (kod biçimi örnektir): PRJ-014 "Akıllı Sera İzleme Sistemi" (Etkin, bütçe 2.400.000,00 TRY, harcanan 870.450,00 TRY, bitiş 30.09.2027) · PRJ-011 "Atık Isı Geri Kazanımı" (Etkin, bütçe 180.000,00 EUR) · PRJ-009 "E-ihracat Altyapısı" (Kapalı) · PRJ-016 "Sensör Kalibrasyon Laboratuvarı" (Planlandı).
Görevler: GRV-128 "Sözleşme eklerini imzaya hazırla" (Sürüyor, son gün 05.01.2027, Mert Kaya) · GRV-131 "1. dönem teknik raporu taslağı" (Yapılacak, 20.01.2027) · GRV-119 "Sensör tedarikçi tekliflerini topla" (Gecikmiş, 3 gün) · en az 12 görev daha, beş durumda dağılmış.
Hareketler: gider, gelir ve tahsilat karışık; TRY ve EUR; bir kısmı belgesiz ("belgesi eksik"), bir kısmı taslak.
Belgeler: "İmza sirküleri.pdf", "Faaliyet belgesi.pdf" (geçerlilik 15.02.2027), "Hibe sözleşmesi v2.pdf", fatura ve fiş görselleri.
Örnek çağrı ve kuruluşlarda LGBT/trans desteği içeren içerik kullanma.

# 11. ÇERÇEVELER VE ADLANDIRMA

- Çerçeveler: masaüstü 1440 × 900 (ana), dizüstü 1280 × 800 (taşma denetimi), tablet 768 × 1024, telefon 375 × 812.
- Her ekran önce açık temada, orta yoğunlukta, masaüstünde çizilir. Koyu tema ve telefon görünümü adım istemlerinde ayrıca istenir.
- Çerçeve adı: "{kimlik} · {ekran} · {sekme ya da durum} · {rol} · {tema} · {genişlik}". Örnek: "K-05 · Hibe Dosyası · Proje planı · Yönetici · açık · 1440".
- Ekran kimlikleri: K-01…K-24 kurum ekranı, O-01…O-09 işletim ekranı, G-01…G-03 hesapsız ekran. Adresler ek 1'deki gibidir.
- Bileşen adları ek 1 §2'deki Türkçe adlardır (KayitBasligi, Tablo, SuzgecCubugu, Sekmeler, KayitPaneli, Pencere, AsamaSeridi, EylemCubugu, OneriKarti, DurumBandi, …). Her bileşen bir kez tanımlanır, ekranlarda örneği kullanılır; aynı işi yapan ikinci bir bileşen türetme.

# 12. ÇALIŞMA BİÇİMİ

- Eklerde yazan ile bu istem çelişirse bu istem geçerlidir; çelişkiyi bana ayrıca söyle.
- Belgede yazmayan bir alan, sütun, sekme ya da eylem gerekli görürsen ekleme; "ÖNERİ:" başlığıyla ayrıca yaz.
- Bir kural iki biçimde yorumlanabiliyorsa birini sessizce seçme; iki seçeneği göster.
- Her adımın sonunda şunu yaz: çizilen çerçevelerin listesi · kullanılan yeni bileşenler · kurallardan saptığın yerler ve nedeni · emin olamadığın noktalar.

ŞİMDİ YALNIZ ŞUNU YAP: Bu bağlamı anladığını göstermek için (a) iki kabuğun menüsünü, (b) "her ekranda geçerli on kural"ı birer satırla, (c) eklerle bu istem arasında gördüğün çelişkileri, (d) başlamadan önce bana sorman gereken en çok beş soruyu yaz. Çizim yapma.
````

## Ana istemden sonra bakılacaklar

- Menüler §3'tekiyle birebir aynı mı (7 + 1 ve 7 öğe)?
- "Çelişkiler" listesinde renk konusu (mavi/çivit belirteçleri ↔ `#123B63`) var mı? Yoksa ekleri okumamış olabilir; tokens.css'i yeniden ekleyin.
- Sorduğu sorulara yanıt verin; ardından T0 ile başlayın.
