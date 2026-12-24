# E · Sayfa geçiş ve aksiyon haritası

> Sözlük, etiketler, öncelikler, yol kısaltmaları, ekran kimlikleri ve karar sicili: [README.md](README.md).
> Bu belge [NEW_INFORMATION_ARCHITECTURE.md](NEW_INFORMATION_ARCHITECTURE.md) (kısaca **D**) §5, §6 ve §8'in ayrıntısıdır. D ile ayrıştığı ya da D'nin boş bıraktığı yerler §10.2'de tek tek yazılıdır.
> Bugünkü her sayfanın kaderi: EK-A_SAYFA_ENVANTERI.md.

## 0. Nasıl okunur

| Konu | Kural |
|---|---|
| "Bugün" | Bugünkü davranışı anlatan her cümle **KANIT**'tır: dosya ve satır verilir. Kaynak, alan denetimleri (rapor 01–05 ve 10) ile bu belge için yeniden okunan dosyalardır. Derleme, test ve canlı veri yoktur |
| Geçiş, matris ve eylem tabloları | §2–§7'nin tamamı **HEDEF**'tir; satır satır etiketlenmedi. Bugünden sapılan yerde hücrede "bugün: …" notu vardır |
| Numaralandırma | Durum adının yanındaki sayı bugün saklanan `int` değeridir ve **korunur**. Yeni durum önerilen iki yer açıkça işaretlidir: §4.6 (dilim) ve §4.7 (bütçe revizyonu) |
| Taraf adları | **Kurum** = müşteri (kiracı) · **Danışman** = PARGETTO çalışanı (host) · **Fon kurumu** = hibeyi veren kuruluş. Kodda `GrantPartyRole`: Firma 0 = kurum, Danisman 1, Ortak 2, **Kurum 3 = fon kurumu**. Bugünkü "Kuruma gönderdim" metnindeki kurum fon kurumudur; bu belgedeki düğme metinleri iki anlamı karıştırmaz |
| Beyan | APYA fon kurumuna hiçbir şey göndermez. "…gönderdim" diyen eylemler, kullanıcının dışarıda yaptığı işin **beyanıdır** (`A/Grants/GrantNextActionResolver.cs`, `DeclareSubmission`) |
| Sekme adresi | `?sekme=`. K-05: `ozet`, `basvuru`, `belgeler`, `plan`, `raporlar`. K-07: `ozet`, `isler`, `finans`, `belgeler`, `rapor` |
| Eylem vurgusu | `?eylem=` ve eylem kodu: bildirimden, e-postadan ve Ana Sayfa kartından gelindiğinde o eylem vurgulanır (D §8.4) |
| † işareti | **KARAR K-18**'e bağlı hücre. "Evet" ise eylem kurumda da vardır; "hayır" ise yalnız danışmandadır (bugünkü davranış) |

Rol kısaltmaları (D §6):

| Kısaltma | Rol | Bugünkü karşılığı |
|---|---|---|
| Y | Yönetici | Kurum yöneticisi (`admin`) |
| PS | Proje Sorumlusu | Aynı ad |
| Ko | Koordinatör (proje üyeliği) | Yok; **KARAR K-16** |
| Ü | Üye | Yok (yeni rol) |
| FS | Finans Sorumlusu | Muhasebe |
| İz | İzleyici | Gözlemci |
| D | Danışman | Host kullanıcısı |
| İş | İşletmen | Host yöneticisi |
| Konuk | Hesapsız kişi | Anonim |

"Tümü" = oturumu açık her kurum rolü. "Yazan" = Y, PS, Ko, Ü (kaydı değiştirebilenler).

---

## 1. Eylem kodu ve eylem türleri

### 1.1 Kod adlandırma kuralı

| Kural | Açıklama | Örnek |
|---|---|---|
| Biçim | `<nesne>.<fiil>`; küçük harf, Türkçe karaktersiz, sözcükler tire ile | `plan.onayla`, `sozlesme.yukle` (D §8.2) |
| Nesne | Eylemin üzerinde yapıldığı kayıt ya da alt nesne; tekil | `dosya`, `cagri`, `belge`, `karar`, `itiraz`, `rapor`, `dilim`, `proje`, `gorev`, `hareket`, `fatura` |
| Fiil | Emir kipi. Beyanlar `…-bildir`, geri almalar `…-geri-al` ile biter | `basvuru.gonderim-bildir`, `odeme.geri-al` |
| Sabitlik | Kod yeniden adlandırılmaz. Kalkan eylemin kodu silinmez, "emekli" işaretlenir; eski bildirim ve e-posta bağlantıları onu taşır | — |
| Tek kapı | Bir iş için tek kod vardır | Bugünkü iki gönderim yolu tek `basvuru.gonderim-bildir` olur |
| Ekrandan bağımsızlık | Aynı kod listede, panelde, bildirimde ve asistanda aynı işi yapar ve aynı kuralla korunur | — |

### 1.2 Eylem türleri

| Tür | Anlamı | Nerede çizilir | Sınır |
|---|---|---|---|
| `birincil` | Kaydın bu kullanıcı için sıradaki adımı | Kayıt başlığında dolu düğme; Ana Sayfa kartı; bildirim ve e-posta düğmesi | Kayıt başına en çok 1 |
| `ikincil` | Şu an yapılabilen diğer işler | Başlıkta çizgili düğme; ikiden fazlası menüye taşar | — |
| `menude` | Seyrek ya da yardımcı işler: kopyala, dışa ver, paylaş, taşı | "⋯" menüsü | — |
| `tehlikeli` | Kayıt silen, iptal eden ya da başkasının erişimini kapatan iş | "⋯" menüsünün dibinde, ayrı renkte; hiçbir zaman birincil olmaz | Her zaman onay ister |

Onay penceresi türe bağlı değildir: eylem kataloğunda (§5) eylem başına yazılıdır. Geri alınamayan bir iş birincil olabilir (ör. `plan.onayla`); o zaman onay penceresi "geri alınamaz" der.

### 1.3 `eylemler` sözleşmesi

Alanlar D §8.2 ile aynıdır; sekiz alan, başka alan yok.

| Alan | Tip | Anlamı | Kural |
|---|---|---|---|
| `kod` | metin | Eylemin sabit kodu | §1.1 |
| `etiket` | metin | Türkçe düğme metni; sayı ve ad içerebilir ("3 zorunlu belgeyi yükle") | Sunucu üretir |
| `tur` | `birincil` · `ikincil` · `menude` · `tehlikeli` | §1.2 | En çok bir `birincil` |
| `etkin` | mantıksal | Şu an yapılabilir mi | `false` ise düğme pasif çizilir |
| `engelNedeni` | metin ya da boş | Neden yapılamıyor | `etkin = false` iken zorunlu; tek cümle, kullanıcının dilinde |
| `sahibi` | `kurum` · `danisman` · `fon-kurumu` · `sistem` | İşin kimde olduğu | Kullanıcının tarafı değilse eylem **bilgi** olarak gelir: düğme yok, "Danışmanda bekliyor · 3 gündür" |
| `sonTarih` | tarih ya da boş | İşin son günü | Yalnız gün taşır |
| `hedef` | adres | Etkin eylemde işin yapılacağı yer; pasif eylemde **eksiğin bulunduğu yer** | Uygulama içi göreli adres |

- Yetkisi olmayan eylem listede **hiç yoktur**; istemci yetki hesaplamaz (D §8.2).
- `sahibi` alanının değerleri D'de sayılmamıştır; dört değer bu belgenin önerisidir. Bugünkü "Ortak" (iki tarafta) değeri kalkar (§6).
- "Onay ister mi" ve "geri alınabilir mi" bu sekiz alanda yoktur; eylem kataloğunun (§5) sabit özellikleridir (soru E-09).
- Eylem yanıtı kaydın yeni `eylemler` listesini ve `sonraki` alanını taşır (§2.3).

---

## 2. Genel geçiş kuralları

### 2.1 Kurallar

| # | Konu | Kural (**HEDEF**) | Bugün (**KANIT**) |
|---|---|---|---|
| G-1 | Liste → kayıt | Çağrı, hibe dosyası ve proje **tam sayfa** açılır (K-03, K-05, K-07). Görev, para hareketi ve belge **yan panelde** açılır (K-09, K-12, K-14); liste arkada kalır. Panelin kendi adresi vardır; adres doğrudan açılırsa arkaya kaydın doğal listesi çizilir. Pencere içinde pencere açılmaz (D §13) | Görev için birden çok düzenleme yüzeyi var (rapor 02 §4.4); gider ve gelir yalnız kendi listesinden düzenleniyor; defter satırı kayda değil listeye gidiyor (rapor 03 §5) |
| G-2 | Geliş bağlamı | §2.2 | Listeden açılan kayıt listeye aynı süzgeçle dönmüyor; takvim öğesi kayda değil listeye gidiyor (`CalendarFeedProvider:266`, rapor 02) |
| G-3 | Kaydetme | Yeni tam sayfa kaydı → kaydın Özet sekmesi. Yeni panel kaydı → panel açık kalır, satır listede yerinde belirir; "Kaydet ve yenisini ekle" ikincildir. Düzenleme alan bazında yerinde kaydedilir; sayfa yenilenmez | Görev güncellemesi kaydın tamamını yeniden yazıyor (`UpdateAsync`, rapor 02); masraf yakalama bitince `/Dashboard`'a dönüyor (`ExpenseCaptureFlow.jsx:135`) |
| G-4 | Eylem sonrası | Kullanıcı aynı yerde kalır. Yanıt, kaydın yeni `eylemler` listesini ve `sonraki` alanını taşır; ekran "Tamamlandı. Sıradaki: …" satırını gösterir | Başlıktaki "Sıradaki iş" düz metin, düğme değil (`W/GrantFileHeader.js`, `nextRow`) |
| G-5 | Silme | Silme çöp kutusuna taşır; kısa süreli "Geri al" satırı ve çöp kutusundan geri yükleme vardır (D §13). Panel kapanır, liste konumu korunur; tam sayfa kaydı silindiyse üst listeye dönülür. Bağlı kaydı olan silinemez: eylem pasif gelir, `engelNedeni` bağı söyler | Tahsil edilmiş dilim silinebiliyor (`A/ProjectBudgets/ProjectBudgetAppService.cs:636`); kalem silme faturaya bakmıyor (`ProjectBudgetManager.cs:113-128`); belgede çöp kutusu var (rapor 04) |
| G-6 | İptal ve geri alma | Para ve hukuk kayıtları silinmez: fatura **iptal edilir**, ödeme **geri alınır** (verilmiş karar); onaylı plan ve protokol değişmez. Geri alma ayrı bir eylemdir, gerekçe ister ve iz bırakır | Fatura iptali ve ödeme geri alma var (`D/Invoices/InvoiceManager.cs:148-257`); iptal gerekçesi `Notes` metninin sonuna ekleniyor (`D/Invoices/Invoice.cs:157`) |
| G-7 | Yetkisiz erişim | Oturum yoksa giriş sayfası; dönüş adresi korunur (yalnız aynı kök). Modül izni yoksa "Bu bölüm rolünüzde yok" sayfası nedeni ve kimden isteneceğini söyler. Engel paketse neden paket diye yazılır; Y'ye "Paketi gör", diğerlerine "Yöneticine ilet" gelir. Salt okunur kurumda sayfalar açılır, yazma eylemleri gönderilmez. İşletim adresleri kurum kullanıcısına **404** döner | Paketim sayfası `TenantSettings.Default` istiyor; yönetici olmayan erişim reddine düşüyor (rapor 05 §5) |
| G-8 | Olmayan ya da başka kuruma ait kayıt | Tek yanıt: **404 "Kayıt bulunamadı ya da erişiminiz yok"**. İki durum gövdeyle, durum koduyla ya da yanıt süresiyle ayırt edilemez; ad, tür ve kurum sızmaz. Arama, bildirim ve yönlendirme tablosu aynı kuralı uygular. Kullanıcının kendi kurumundaki çöpe atılmış kayıt "çöp kutusunda" diye açılır | Tek belge paylaşım bağlantısı üretilebiliyor ama açılmıyor (`ExternalShareAppService.cs:243`) |
| G-9 | Kapalı kayıt | Kapalı proje ve kapanmış dosya okunur. Yazma eylemi **gönderilmez**; tek eylem gerekçeli "Yeniden aç"tır. Kilit istisnasızdır | Kilit kısmi (`Project.EnsureOpenForWrites`, `D/Projects/Project.cs:321`): bütçe, dilim ve kur yeniden hesaplama kilide bakmıyor (rapor 02 §2.3, rapor 03); kapalı projede aynı düğmeler çiziliyor (`ProjectDetails.cshtml:156-158`) |
| G-10 | Danışmanın girişi | Danışman K-05'i kurumun gördüğü haliyle, üstte "Danışman olarak görüntülüyorsunuz: {kurum}" şeridiyle açar (D §6). Kurumun başka ekranlarında yazmak için O-02'deki "Kurum olarak görüntüle" kullanılır: gerekçeli ve süreli | Bürünmede gerekçe ve süre yok (`W/Controllers/ImpersonationController.cs:86-96`); pasif hedefe bakılmıyor (`D/Tenants/ImpersonationTargetFinder.cs:54`) |
| G-11 | Eşzamanlı düzenleme | Her yazma sürüm damgası taşır. Kayıt arada değiştiyse yazma reddedilir ve fark gösterilir | Görevde damga yok; son yazan kazanıyor (rapor 02) |
| G-12 | Yarım form | Yarım kalan form taslak olarak durur, aynı yerden sürdürülür | — |
| G-13 | Eski adres | Eski adresler kalıcı yönlendirilir (§9). Kimlik eşlemesi gereken tek durum (ilgi → dosya) yalnız kullanıcının kendi kurumunda aranır; bulunamazsa G-8 uygulanır | — |

### 2.2 Geliş bağlamı: kullanıcı nereden geldi

| Nereden | Başlıktaki geri bağlantısı | "Sonraki ›" | Eylem vurgusu | Eylem bitince |
|---|---|---|---|---|
| Süzgeçli liste | "‹ {liste adı} (3 / 12)"; aynı süzgeç, aynı satır | Listenin sıradaki kaydı | Yok | Listenin sıradaki kaydı önerilir |
| Ana Sayfa › Sıradaki işin | "‹ Ana Sayfa" | Kuyruğun sıradaki işi | Kartın eylemi | "Tamamlandı. Sıradaki: …" |
| Bildirim ya da e-posta | "‹ Gelen Kutusu" | Yok | Bildirimin eylemi. Eylem artık geçerli değilse "Bu iş tamamlanmış" notu | Kayıtta kalır |
| Başka kayıt (etiket, bağlı satır) | "‹ {kaynak kaydın adı}" | Yok | Yok | Kaynak kayda dönüş önerilir |
| Proje içi (K-07 › İşler, Finans, Belgeler) | Panel kapanınca aynı sekme | Sekmedeki sıradaki satır | Yok | `+ Yeni` aynı projeye bağlı açılır |
| O-01 ya da O-03 (danışman) | "‹ Masa" ya da "‹ Dosyalar" + danışman şeridi | Danışmanın kuyruğundaki sıradaki dosya | Varsa danışmanın eylemi | Sıradaki dosya önerilir |
| Arama | Tarayıcının geri adımı | Yok | Yok | — |
| Yer imi, paylaşılan adres | Kaydın doğal üst listesi | Yok | Adreste `?eylem=` varsa o | — |

Bağlam (geri adresi, sıra, komşu kayıtlar) tarayıcı geçmişinin durumunda tutulur, adrese yazılmaz. Böylece kaydın adresi tek ve paylaşılabilir kalır (soru E-08).

### 2.3 "Sonraki": sıradaki muhtemel ihtiyaç

Seçim sırası: (1) aynı kayıtta sırası yine bu kullanıcıda olan yeni birincil eylem → (2) gelinen kuyruğun ya da listenin sıradaki işi → (3) "Ana Sayfa'ya dön". D §8.4 iki kaynağı sayar; öncelik bu belgenin önerisidir.

| Biten eylem | Önerilen sıradaki adım |
|---|---|
| `cagri.ilgilen` | "Görüşme saati öner"; † "Başvuruyu başlat" |
| `basvuru.baslat` | "N zorunlu belgeyi yükle" (K-05 › Belgeler) |
| Son zorunlu `belge.yukle` | "Başvuruyu gönderdim" (K-05 › Başvuru ve karar) |
| `karar.gir` (kabul) | "Sözleşmeyi yükle" (K-05 › Proje planı) |
| `karar.gir` (ret) | "İtirazı hazırla" ve itirazın son günü |
| `sozlesme.yukle` | "Sözleşmeden öneri çıkar", ardından "Planı onayla ve projeyi aç" |
| `plan.onayla` | Doğan proje (K-07 › Özet): "Ekibi kur" ve ilk raporun tarihi |
| `rapor.gonderim-bildir` | Bağlı dilim varsa "Ödeme talebini işaretle" |
| `rapor.sonuc-isle` (onay) | Bağlı dilim varsa "Para geldi" |
| `dilim.tahsil-et` | Doğan hareket (K-12): "Dekontu ekle" |
| `hareket.yakala` | "Bir masraf daha" ya da gelinen yere dönüş |
| `gorev.bitir`, `gorev.onayla` | Kuyruğun sıradaki görevi |
| `talep.onayla-davet-et` | Sıradaki kayıt talebi |

---

## 3. Ekran geçiş haritası

Her tabloda önce **geliş** (hedef = bu ekran), sonra **gidiş** satırları vardır. "Buton" sütunu kullanıcının bastığı şeydir; eylem kodu varsa ayraç içindedir. Kod taşımayan satır gezinmedir (durum değiştirmez).

### K-01 · Ana Sayfa `/`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-24 giriş | K-01 | Oturum açıldı | Dönüş adresi yok | Tümü | — | — | Rolüne göre "Sıradaki işin" (en çok 3) çizilir. Bugün kök `/Makro`'ya gider (rapor 05) |
| Herhangi bir ekran | K-01 | Menü ya da logo | — | Tümü | — | "Ana Sayfa" | Kuyruk yeniden hesaplanır |
| K-01 | K-05 `?sekme=belgeler&eylem=belge.yukle` | Sıradaki iş kartı | Dosya Hazırlanıyor; kurumun eksik zorunlu belgesi var | Y, PS, Ko | Hazırlanıyor (5) | "3 zorunlu belgeyi yükle" (`belge.yukle`) | Belgeler sekmesi, eksik satırlar vurgulu |
| K-01 | K-09 | Sıradaki iş kartı | Görev kullanıcıya atanmış, bitmemiş | Yazan | Yapılacak (1), Sürüyor (2) | "Başlat" (`gorev.baslat`) ya da "Bitir" (`gorev.bitir`) | Görev paneli Görevler listesi üzerinde açılır |
| K-01 | K-05 | "Bekleyenler › Başkasında" satırı | Sıra danışmanda ya da fon kurumunda | Tümü | Herhangi | Düğme yok; satır bağlantısı | Dosya açılır; başlıkta "Danışmanda bekliyor · N gündür" |
| K-01 | K-11 `?sekme=belge-bekleyenler` | "Risk altında" satırı | Belgesiz hareket var | Y, FS, PS | — | "5 belgesiz hareketi tamamla" | Süzülmüş hareket listesi |
| K-01 | K-10 | "Yaklaşan tarihler" (14 gün) | — | Tümü | — | "Takvimde gör" | Ajanda görünümü, aynı aralık |
| K-01 | K-02 | Boş durum: dosya ve proje yok | Kurumda hiç dosya yok | Y, PS | — | "Size uygun hibeleri gör" | Keşfet, profil eşleşmesine göre sıralı |
| K-01 | K-20 | Abonelik uyarı şeridi | Abonelik Ek süre (2) ya da Süresi doldu (3) | Y | — | "Paketi gör" | Paket ve faturalar. Y dışındakilere "Yöneticine ilet" |

### K-02 · Hibe Keşfet `/hibe/kesfet`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Hibeler | K-02 | Hibe aramak | Pakette hibe keşfi açık (**KARAR K-19**) | Tümü | — | "Keşfet" | Açık çağrılar, uyuma göre sıralı |
| K-16 "Size önerilen çağrı" | K-02 ya da K-03 | Bildirim | — | Tümü | Çağrı Açık (1) | Bildirim satırı | Tek çağrı ise K-03, özet ise K-02 |
| G-01 "Giriş yap" | K-02 | Konuk hesabıyla devam ediyor | Oturum açıldı | Tümü | — | — | Aynı çağrı K-03'te açılır |
| K-02 | K-03 | Çağrıyı incelemek | — | Tümü | Açık (1), Planlandı (0) | Kart / "İncele" | Çağrı sayfası; geri bağlantısı süzgeci korur |
| K-02 | K-05 | Bu çağrı için dosya zaten var | Kurumun bu çağrıda ilgisi ya da başvurusu var | Tümü | Herhangi | "Dosyaya git" ("İlgileniyorum" yerine) | Var olan dosya; ikinci ilgi açılmaz |
| K-02 | K-18 | Öneri zayıf: profil eksik | Kurum profili eksik alan taşıyor | Y | — | "Profili tamamla" | Kurum profili; dönüşte öneriler yenilenir |
| K-02 | K-04 | Kendi dosyalarına geçiş | — | Tümü | — | "Dosyalarım" sekmesi | Dosya listesi |
| K-02 | K-20 | Paket dosya açmaya izin vermiyor | Temel paket (**KARAR K-19**) | Y | — | Pasif "İlgileniyorum" + "Paketi gör" | Paket sayfası; diğer rollere "Yöneticine ilet" |

### K-03 · Hibe Çağrısı `/hibe/cagri/{id}`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-02, K-17, K-16, K-10 | K-03 | Çağrıyı okumak | Çağrı yayında | Tümü | Planlandı (0), Açık (1), Kapandı (2) | — | Künye, koşullar, son tarih. Taslak (3) çağrı kuruma 404 |
| K-03 | K-05 (yeni) | İlgi bildirmek | Çağrı Açık; kurumun bu çağrıda dosyası yok | Y, PS | Açık (1) | "İlgileniyorum" (`cagri.ilgilen`) | Dosya doğar (İlgi iletildi, 0); danışmana bildirim; kullanıcı dosyanın Özet'ine geçer |
| K-03 | K-05 | Var olan dosya | Dosya var | Tümü | Herhangi | "Dosyaya git" | Dosya açılır |
| K-03 | K-03 | Çağrı kapalı | — | Tümü | Kapandı (2) | Pasif "İlgileniyorum" — neden: "Son başvuru tarihi geçti" | Durum değişmez; "Benzer çağrılar" önerilir |
| K-03 | K-03 | Çağrı henüz açılmadı | — | Y, PS | Planlandı (0) | "Açılınca haber ver" (`cagri.takip-et`) | Takip kaydı; açılışta bildirim. Bugün karşılığı DOĞRULANMADI |
| K-03 | Dış adres (yeni sekme) | Resmî duyuruyu okumak | Kaynak adresi var | Tümü | — | "Resmî duyuru" | APYA dışına çıkıldığı belirtilir |
| K-03 | O-04 | Çağrıyı düzeltmek | — | D, İş | Herhangi | "Katalogda düzenle" | İşletim kataloğunda aynı çağrı |
| K-03 | K-02 | Geri | — | Tümü | — | "‹ Keşfet (n / m)" | Süzgeç ve konum korunur |

### K-04 · Hibe Dosyalarım `/hibe/dosyalar`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Hibeler › Dosyalarım | K-04 | Dosyaları görmek | — | Tümü | — | — | Beş öbek: İlgi · Başvuru · Değerlendirme · Proje · Kapanan (`GrantFileListGroup` 0–4) |
| K-01 "Tüm dosyalar" | K-04 | Kuyruktan listeye | — | Tümü | — | "Tümünü gör" | "Sıra bende" süzgeci açık gelir |
| K-04 | K-05 | Dosyayı açmak | — | Tümü | Herhangi | Satır | Dosya; geri bağlantısı "‹ Dosyalarım (n / m)" |
| K-04 | K-05 `?eylem=…` | Satırdaki birincil eylem | Sıra kullanıcının tarafında | Y, PS, Ko | Hazırlanıyor (5), İtiraz edilebilir (7), Sözleşme bekleniyor (10)… | Satırda tek düğme: o dosyanın birincil eylemi | İlgili sekme, eylem vurgulu |
| K-04 | K-02 | Yeni fırsat | — | Y, PS | — | "Hibe keşfet" | Keşfet |
| K-04 | K-07 | Projeye geçmek | Dosyanın projesi var | Tümü | Yürütülüyor (11) ve sonrası | Satırda "Proje ›" etiketi | Projenin Özet sekmesi |
| K-04 | K-04 | Kapananları görmek | — | Tümü | Uygun değil (2), Geri çekildi (3), Kaçırıldı (4), Reddedildi (9), Kapandı (14) | "Kapanan" öbeği | Salt okunur satırlar; düğme yok |

### K-05 · Hibe Dosyası `/hibe/dosyalar/{id}`

Başlık her sekmede aynıdır: aşama şeridi (6 aşama), "Sıra kimde" rozeti, tek birincil eylem. Sekmeler kilitlenmez; hepsi okunur, müdahale geri dönüşü olmayan olgularla açılır (`A/Grants/GrantFileSectionResolver.cs`: İlgi iletildi → Özet, fikir ve görüşme; Süreç açıldı → başvuru, karar, belgeler; Kabul kararı → proje planı; Proje başladı → raporlar).

#### K-05 · Özet `?sekme=ozet`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-03, K-04, K-01, K-16, K-17 | K-05 › Özet | Dosyayı açmak | Kullanıcının kurumuna ait | Tümü | Herhangi | — | Künye, aşama, sıradaki iş, son hareketler |
| O-01, O-03 | K-05 › Özet | Danışman dosyaya giriyor | Danışman bu kuruma atanmış | D | Herhangi | "Dosyayı aç" | Aynı sayfa + danışman şeridi; okuma kayda geçer |
| K-05 › Özet | K-05 › ilgili sekme | Birincil eylem | Sıra kullanıcının tarafında | Y, PS, Ko / D | §4.1'e göre | Başlıktaki birincil düğme | Eylemin yapıldığı sekme ve bölüm açılır |
| K-05 › Özet | K-05 › Özet | Sıra başkasında | — | Tümü | İlgi iletildi (0), Karar bekleniyor (6), İtiraz incelemede (8) | Düğme yok: "Danışmanda bekliyor · N gündür" / "Fon kurumunda" | İkincil: "Mesaj yaz" (`dosya.mesaj-yaz`) |
| K-05 › Özet | K-05 › Özet | İlgiden vazgeçmek | İlgi karara bağlanmamış (`GrantInterest.Withdraw`, `D/Grants/GrantInterest.cs:203-212`) | Y, PS | İlgi iletildi (0), İlgi inceleniyor (1) | "⋯ › İlgiyi geri çek" (`ilgi.geri-cek`) | Geri çekildi (3); dosya Kapanan öbeğine geçer |
| K-05 › Özet | K-03 | Çağrı künyesini okumak | — | Tümü | Herhangi | Çağrı adı bağlantısı | Çağrı sayfası; geri "‹ {dosya}" |
| K-05 › Özet | K-07 › Özet | Projeye geçmek | Proje doğmuş | Tümü | Yürütülüyor (11) – Kapandı (14) | "Projeyi aç" | Proje sayfası; başlıkta "‹ Hibe dosyası" |
| K-05 › Özet | K-02 | Kapanmış dosyadan yeni fırsata | — | Y, PS | Uygun değil (2), Kaçırıldı (4), Reddedildi (9) | "Benzer çağrılara bak" | Keşfet, aynı alan süzgeciyle |

#### K-05 · Başvuru ve karar `?sekme=basvuru`

Üç bölüm tek sekmede: Fikir ve görüşme · Başvuru kaydı · Karar (`GrantFileSection` 1–3).

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-16 "Karar girildi" / "İtiraz sonuçlandı" | K-05 › Başvuru ve karar | Bildirim | — | Tümü | Karar sonrası | — | Karar bölümü açık |
| K-05 › Başvuru | K-05 › Başvuru | Görüşme istemek | Görüşme önerisi yok ya da "Başka saat istendi" (2) | Y, PS | İlgi iletildi (0), İlgi inceleniyor (1) | "Görüşme saati öner" (`gorusme.oner`) | Görüşme Bekliyor (0); danışmana bildirim |
| K-05 › Başvuru | K-05 › Belgeler | Süreci başlatmak | İlgi karara bağlanmamış; çağrı Açık | D († Y, PS) | İlgi iletildi (0), İlgi inceleniyor (1) | "Başvuruyu başlat" (`basvuru.baslat`) | Hazırlanıyor (5); istenen belge listesi doğar. Bugün yalnız danışman (`A/Grants/GrantInterestHostAppService.cs:177`) |
| K-05 › Başvuru | K-05 › Başvuru | İlgiyi kapatmak | Gerekçe yazılı (`GrantInterest.Reject`, :262-276) | D | İlgi iletildi (0), İlgi inceleniyor (1) | "⋯ › Uygun değil" (`ilgi.uygun-degil`) | Uygun bulunmadı (2); gerekçe kuruma gider |
| K-05 › Başvuru | K-05 › Başvuru | Dışarıda yapılan gönderimi beyan | Başvuru açık, gönderilmemiş. Eksik belge **engellemez**, uyarır | Y, PS († bugün de kurum) | Hazırlanıyor (5) | "Başvuruyu gönderdim" (`basvuru.gonderim-bildir`) | Karar bekleniyor (6); belgeler kilitlenir (`EnsureNotLocked`); danışmana bildirim |
| K-05 › Başvuru | K-05 › Başvuru | Karar geldi | Gönderim beyan edilmiş | Y, PS, D | Karar bekleniyor (6) | "Kararı gir" (`karar.gir`) | Kabul / kısmi → Sözleşme bekleniyor (10); ret → İtiraz edilebilir (7) ya da Reddedildi (9) |
| K-05 › Başvuru | K-05 › Başvuru | İtiraz | Ret; itiraz gönderilmemiş; son gün geçmemiş (`GrantDecision.SubmitAppeal`, `D/Grants/GrantDecision.cs:90-105`) | Y, PS, D | İtiraz edilebilir (7) | "İtirazı gönderdim" (`itiraz.gonderim-bildir`) | İtiraz incelemede (8) |
| K-05 › Başvuru | K-05 › Proje planı | Kabulden sonraki adım | Karar olumlu | Y, PS | Sözleşme bekleniyor (10) | "Sözleşmeyi yükle" (`sozlesme.yukle`); "Başvuruyu gönderdim" **gösterilmez** | Proje planı sekmesi |

#### K-05 · Belgeler `?sekme=belgeler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-01, K-16 "Belge revizyonu istendi" | K-05 › Belgeler | Eksik ya da geri dönen belge | — | Y, PS, Ko | Belge: Bekleniyor (0), Revizyon istendi (3) | — | İlgili satır vurgulu |
| K-13 › İstenenler | K-05 › Belgeler | Kütüphaneden isteğe | — | Tümü | — | Satır | Aynı istenen belge satırı |
| K-05 › Belgeler | K-05 › Belgeler | Belgeyi vermek | Başvuru gönderilmemiş (kilit yok); kalem kurumun | Y, PS, Ko, Ü | Belge: Bekleniyor (0), Revizyon istendi (3) | "Yükle" (`belge.yukle`) | Belge İncelemede (1); danışmana bildirim; kütüphanede (K-13) aynı dosya |
| K-05 › Belgeler | K-05 › Belgeler | Belgeyi incelemek | Belge yüklü; başvuru gönderilmemiş | D | Belge: İncelemede (1) | "Onayla" (`belge.onayla`) · "Revizyon iste" (`belge.revizyon-iste`) | Onaylandı (2) ya da Revizyon istendi (3) + notlu bildirim (`A/Grants/GrantApplicationDocumentAppService.cs:126-170`) |
| K-05 › Belgeler | K-05 › Belgeler | Listeye kalem eklemek | Başvuru gönderilmemiş | D | Hazırlanıyor (5) | "Belge iste" (`belge.iste`) | Yeni satır Bekleniyor (0) |
| K-05 › Belgeler | K-14 | Dosyayı görmek, sürümlerine bakmak | Belge yüklü | Tümü | Herhangi | Dosya adı | Belge paneli bu sekmenin üzerinde açılır |
| K-05 › Belgeler | K-05 › Başvuru | Belgeler tamam | Eksik zorunlu belge kalmadı | Y, PS | Hazırlanıyor (5) | "Sıradaki: Başvuruyu gönderdim" | Başvuru kaydı bölümü |
| K-05 › Belgeler | K-05 › Belgeler | Kilitli dönem | Başvuru gönderilmiş | Tümü | Karar bekleniyor (6) ve sonrası | Yükle / Onayla gönderilmez; "Başvuru gönderildi, belgeler kilitli" | Salt okunur liste |

#### K-05 · Proje planı `?sekme=plan`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-05 › Başvuru (kabul) | K-05 › Proje planı | Sonraki adım | Olumlu karar var ya da vardı | Y, PS, D | Sözleşme bekleniyor (10) | — | Sözleşme, bütçe kalemleri, iş planı, dilimler, rapor kuralları |
| K-16 "Proje planı onaylandı" | K-05 › Proje planı | Bildirim | — | Tümü | Yürütülüyor (11) | — | Onaylı plan salt okunur |
| K-05 › Plan | K-05 › Plan | Sözleşmeyi eklemek | Sözleşme Taslak (0) | Y, PS, D | Sözleşme bekleniyor (10) | "Sözleşmeyi yükle" (`sozlesme.yukle`) | Dosya eklenir; "Öneri çıkar" görünür |
| K-05 › Plan | K-05 › Plan | Kalem ve görev önerisi | Sözleşme dosyası yüklü; yapay zekâ kurum ayarında açık | Y, PS, D | Sözleşme bekleniyor (10) | "Sözleşmeden öneri çıkar" (`sozlesme.oneri-cikar`) | Öneriler taslak olarak listelenir; hiçbiri kendiliğinden kaydedilmez |
| K-05 › Plan | K-07 › Özet | Projeyi açmak | Sözleşme yüklü; en az bir bütçe kalemi; başlangıç ve bitiş tarihi dolu | Y, PS († onayı D ister ise D) | Sözleşme bekleniyor (10) | "Planı onayla ve projeyi aç" (`plan.onayla`) — onay ister, **geri alınamaz** | Sözleşme Onaylandı (1); proje aynı işlemde doğar (`A/Grants/GrantContractAppService.cs:122-159`); dosya Yürütülüyor (11) |
| K-05 › Plan | K-05 › Plan | Eksik plan | Yukarıdaki koşullardan biri eksik | Y, PS | Sözleşme bekleniyor (10) | Pasif "Planı onayla…" — neden: "Bütçe kalemi yok"; `hedef` = eksik bölüm | Eksik bölüme kaydırır |
| K-05 › Plan | K-07 › Finans | Plan sonrası değişiklik | Proje açık | Y, PS, FS | Yürütülüyor (11) | "Bütçeyi projede yönet" | Değişiklik yalnız bütçe revizyonuyla (§4.7) |

#### K-05 · Raporlar `?sekme=raporlar`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-16 "Rapor tarihi yaklaşıyor" | K-05 › Raporlar | Hatırlatma (30 / 14 / 3 gün) | Proje başlamış | Y, PS, D | Rapor: Planlandı (0), Hazırlanıyor (1) | — | İlgili rapor satırı vurgulu |
| K-07 › Rapor | K-05 › Raporlar | Fon kurumuna verilecek raporlar | Proje hibe dosyasına bağlı | Tümü | — | "Fon raporları" | Aynı rapor takvimi |
| K-05 › Raporlar | K-05 › Raporlar | Takvime rapor eklemek | Proje başlamış | D († Y, PS) | Yürütülüyor (11) | "Rapor ekle" (`rapor.ekle`) | Rapor Planlandı (0). Bugün rapor yalnız danışman eliyle doğar (`A/Grants/GrantImplementationAppService.cs:117`) |
| K-05 › Raporlar | K-05 › Raporlar | Hazırlığa başlamak | — | Y, PS, Ko | Rapor: Planlandı (0), Revizyon istendi (4) | "Hazırlamaya başla" (`rapor.hazirla`) | Hazırlanıyor (1) |
| K-05 › Raporlar | K-05 › Raporlar | Gönderimi beyan | Rapor dosyası ekli (**yeni alan**: bugün rapor kaydında dosya yok) | Y, PS | Rapor: Hazırlanıyor (1) | "Raporu gönderdim" (`rapor.gonderim-bildir`) | Gönderildi (2); sıra fon kurumunda |
| K-05 › Raporlar | K-05 › Raporlar | Fon kurumunun yanıtı | — | D († Y, PS) | Rapor: Gönderildi (2) | "Yanıtı işle" (`rapor.sonuc-isle`): Onaylandı / Revizyon istendi | Onaylandı (3) ya da Revizyon istendi (4, not zorunlu) |
| K-05 › Raporlar | K-07 › Finans | Dilimi tahsil etmek | Dilime bağlı bütün raporlar Onaylandı (`D/Grants/GrantTrancheManager.cs:30-45`) | Y, FS, D | Dilim: Talep edildi (1) | "Para geldi" (`dilim.tahsil-et`) | Dilim Ödendi (2); para hareketi doğar (K-12) |
| K-05 › Raporlar | K-05 › Raporlar | Dosyayı kapatmak | Proje bitiş tarihi geçmiş; bütün raporlar Onaylandı | Y, PS, D | Kapatılmayı bekliyor (13) | "Dosyayı kapat" (`dosya.kapat`) — onay ister | Proje Kapalı (3); dosya Kapandı (14). Kendiliğinden kapanmaz |

### K-06 · Projeler `/projeler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Projeler | K-06 | Projeleri görmek | **K-16** açıksa yalnız üyesi olunan projeler | Tümü | — | — | Varsayılan süzgeç: Etkin + Planlandı |
| K-01 "Risk altında" | K-06 | Bitişi yaklaşan projeler | — | Y, PS | Etkin (1) | "Tümünü gör" | Süzülmüş liste |
| K-06 | K-07 › Özet | Projeyi açmak | — | Tümü | Herhangi | Satır / kart | Proje sayfası |
| K-06 | K-07 › Özet (yeni) | Hibesiz proje açmak | Paket proje sınırı dolmamış | Y, PS | — | "Yeni proje" (`proje.olustur`) | Proje Planlandı (0). Bugün yeni proje Etkin (1) doğar (`D/Projects/Project.cs:58`) — soru E-05 |
| K-06 | K-20 | Proje sınırı dolu | Paket sınırına ulaşıldı | Y | — | Pasif "Yeni proje" — neden: "Paketinizde N proje var" + "Paketi gör" | Paket sayfası |
| K-06 | K-05 | Hibe projesinin dosyası | Proje dosyaya bağlı | Tümü | — | Satırda "Hibe dosyası ›" | Dosyanın Özet sekmesi |
| K-06 | K-06 | Kapalıları görmek | — | Tümü | Kapalı (3) | "Kapalı" süzgeci | Salt okunur satırlar |

### K-07 · Proje `/projeler/{id}`

Başlık: durum rozeti, bitiş tarihi, bağlıysa "‹ Hibe dosyası", tek birincil eylem.

#### K-07 · Özet `?sekme=ozet`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-06, K-05, K-16, K-17 | K-07 › Özet | Projeyi açmak | Kullanıcı görebiliyor (**K-16**) | Tümü | Herhangi | — | İlerleme, bütçe özeti, yaklaşan tarihler, ekip |
| K-05 › Plan (`plan.onayla`) | K-07 › Özet | Proje yeni doğdu | — | Y, PS | Etkin (1) | "Ekibi kur" (`proje.uye-ekle`) | Ekip bölümü |
| K-07 › Özet | K-07 › Özet | Çalışmayı başlatmak | — | Y, PS | Planlandı (0) | "Projeyi başlat" (`proje.baslat`) | Etkin (1) |
| K-07 › Özet | K-07 › Özet | Ara vermek / sürdürmek | Gerekçe isteğe bağlı | Y, PS | Etkin (1) ↔ Beklemede (2) | "⋯ › Beklemeye al" (`proje.beklet`) · "Sürdür" (`proje.surdur`) | Durum değişir; gerekçe `StatusReason`'da |
| K-07 › Özet | K-07 › Özet | Kapatmak | Hibe projesinde: dosya Kapatılmayı bekliyor (13); değilse uyarı | Y, PS | Etkin (1), Beklemede (2) | "Projeyi kapat" (`proje.kapat`) — onay ister | Kapalı (3); yazma eylemleri gönderilmez (G-9) |
| K-07 › Özet | K-07 › Özet | Yeniden açmak | Gerekçe **zorunlu** (`Project.ChangeStatus`, `D/Projects/Project.cs:306-317`) | Y | Kapalı (3) | "Yeniden aç" (`proje.yeniden-ac`) — sayfadaki tek eylem | Etkin (1); gerekçe iz kaydında |
| K-07 › Özet | K-07 › Özet | Süre uzatımı | Yeni bitiş tarihi > eskisi | Y, PS | Etkin (1), Beklemede (2) | "⋯ › Süreyi uzat" (`proje.sure-uzat`) | Bitiş tarihi değişir; dosya aşaması yeniden hesaplanır |

#### K-07 · İşler `?sekme=isler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-07 › Özet | K-07 › İşler | Görevleri görmek | — | Tümü | — | Sekme | Pano / liste; görünüm kullanıcıya özel hatırlanır |
| K-08 | K-07 › İşler | Görevin projesine geçmek | Görev projeye bağlı | Tümü | — | Proje etiketi | Aynı görev satırı vurgulu |
| K-07 › İşler | K-09 | Görevi açmak | — | Tümü | Herhangi | Kart / satır | Panel sekmenin üzerinde açılır |
| K-07 › İşler | K-09 (yeni) | Görev eklemek | Proje Kapalı değil | Yazan | Proje: Planlandı, Etkin, Beklemede | "Yeni görev" (`gorev.olustur`) | Görev Yapılacak (1), proje dolu gelir |
| K-07 › İşler | K-07 › İşler | Panoda sürüklemek | §4.3 matrisinin izin verdiği geçiş; kullanıcı görevi değiştirebilir | Yazan | Yapılacak ↔ Sürüyor ↔ İncelemede ↔ Bitti | Sürükle-bırak; izinsiz sütun bırakmayı kabul etmez | Durum değişir. İptal sütununa sürüklenmez (`TaskItem.ChangeStatus`, `D/Tasks/TaskItem.cs:219-232`) |
| K-07 › İşler | K-07 › İşler | Kapalı projede | — | Tümü | Proje Kapalı (3) | "Yeni görev" ve sürükleme yok | Salt okunur. Bugün istemci proje durumuna bakmıyor (`taskPermissions.js`) |

#### K-07 · Finans `?sekme=finans`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-11 (proje satırı), K-16 finans bildirimi | K-07 › Finans | Proje bütçesini görmek | Finans görme izni | Y, PS, FS, İz | — | — | Kalemler, dilimler, hareketler, gerçekleşme (**K-20**) |
| K-05 › Plan / Raporlar | K-07 › Finans | Bütçe ya da tahsilat işi | Proje dosyaya bağlı | Y, PS, FS, D | — | "Bütçeyi projede yönet" / "Para geldi" | İlgili bölüm açık |
| K-07 › Finans | K-12 (yeni) | Masraf girmek | Proje Kapalı değil | Y, PS, FS, Ko | Proje Etkin (1) | "Masraf ekle" (`hareket.ekle`) | Panel; proje dolu, kalem seçimi zorunlu (proje kalemliyse) |
| K-07 › Finans | K-12 | Hareketi açmak | — | Y, PS, FS, İz | Herhangi | Satır | Hareket paneli. Bugün defter satırı listeye gider (`_PanelLedger.cshtml:149-178`) |
| K-07 › Finans | K-07 › Finans | Bütçeyi değiştirmek | Proje Kapalı değil | Y, PS | Proje Etkin (1) | "Bütçe revizyonu başlat" (`butce.revizyon-baslat`) | Revizyon Taslak (§4.7) |
| K-07 › Finans | K-07 › Finans | Dilimi tahsil etmek | Hibe dilimi ise bağlı raporlar Onaylandı | Y, FS | Dilim: Bekliyor / Kısmi | "Para geldi" (`dilim.tahsil-et`); tutar varsayılanı **kalan** | Tahsilat hareketi doğar; dilim Kısmi ya da Tahsil edildi |
| K-07 › Finans | K-07 › Finans | Kesinti kararı | Kesinti Açık (0) | Y, FS | Kesinti: Açık (0) | "Bütçeye uygula" · "Fonsuz bırak" (`kesinti.karar-ver`) | Uygulandı (1) ya da Fonsuz (2); "Kararı geri al" tam geri alır |

#### K-07 · Belgeler `?sekme=belgeler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-07 › Özet | K-07 › Belgeler | Proje belgeleri | — | Tümü | — | Sekme | Projeye bağlı belgeler (K-13'ün süzülmüş görünümü) |
| K-13 | K-07 › Belgeler | Belgeden projeye | Belge projeye bağlı | Tümü | — | Proje etiketi | Aynı belge vurgulu |
| K-07 › Belgeler | K-14 | Belgeyi açmak | — | Tümü | Herhangi | Satır | Belge paneli |
| K-07 › Belgeler | K-07 › Belgeler | Belge eklemek | Proje Kapalı değil | Yazan, FS | — | "Belge yükle" (`belge.yukle`) | Belge Taslak (1), projeye bağlı. Klasör seçimi istenmez (bugün klasörsüz yüklenemiyor, rapor 04) |
| K-07 › Belgeler | G-02 (bağlantı üretilir) | Dışarıyla paylaşmak | Paylaşım izni | Y, PS | — | "Teslim paketi oluştur" (`paket.uret`) | Paket Üretildi (2); bağlantı kopyalanır |
| K-07 › Belgeler | K-12 | Belgenin bağlı hareketi | Belge bir harekete eşlenmiş | Y, PS, FS | Belge: Eşlendi (3) | "Bağlı hareket ›" | Hareket paneli |

#### K-07 · Rapor `?sekme=rapor`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-07 › Özet | K-07 › Rapor | Durum raporu almak | — | Tümü | — | Sekme | İlerleme, göstergeler, bütçe gerçekleşmesi |
| K-16 "Gösterge geride" | K-07 › Rapor | Bildirim | — | Y, PS | — | — | Göstergeler bölümü açık |
| K-07 › Rapor | K-05 › Raporlar | Fon kurumuna rapor | Proje dosyaya bağlı | Y, PS, D | — | "Fon raporları ›" | Dosyanın Raporlar sekmesi |
| K-07 › Rapor | K-07 › Rapor | Çıktı almak | — | Y, PS, FS | — | "PDF / Excel indir" (`proje.rapor-indir`) | Dosya iner; durum değişmez |
| K-07 › Rapor | K-07 › Belgeler | Raporu teslim paketine koymak | — | Y, PS | — | "Teslim paketine ekle" | Paket taslağı açılır |
| K-07 › Rapor | K-07 › İşler | Geciken işi görmek | — | Tümü | — | "N geciken görev" | Süzülmüş görev listesi |

### K-08 · Görevler `/gorevler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Görevler | K-08 | İşlerini görmek | — | Tümü | — | — | "Benim işlerim" sekmesi; diğerleri Pano · Liste |
| K-01 "Geciken görevler" | K-08 | Kuyruktan listeye | — | Tümü | Yapılacak (1), Sürüyor (2); son tarihi geçmiş | "Tümünü gör" | "Geciken" süzgeci açık |
| K-16 "Görev taslakları hazır" | K-08 `?taslaklar={id}` | Yapay zekâ taslakları | Taslak grubu duruyor | Y, PS | — | "Taslakları incele" | Taslak listesi; kabul edilen görev olur |
| K-08 | K-09 | Görevi açmak | — | Tümü | Herhangi | Satır / kart | Panel; "‹ Benim işlerim (n / m)" ve "Sonraki ›" |
| K-08 | K-09 (yeni) | Görev eklemek | — | Yazan | — | "Yeni görev" (`gorev.olustur`); üst çubuktaki `+ Yeni` aynı kapı | Yapılacak (1); projesiz de olabilir |
| K-08 | K-08 | Toplu işlem | Seçilenlerin hepsinde izin var | Y, PS, Ko | Seçime göre | "Ata" · "Tarih ver" · "Bitir"; seçimde izin verilmeyen varsa eylem pasif, kaç kaydın engel olduğunu söyler | Seçilenler güncellenir; tek "Geri al" |
| K-08 | K-07 › İşler | Projeye geçmek | Görev projeye bağlı | Tümü | — | Proje etiketi | Projenin İşler sekmesi |
| K-08 | K-10 | Tarihe göre görmek | — | Tümü | — | "Takvimde gör" | Hafta görünümü, yalnız görevler |

### K-09 · Görev paneli `/gorevler/{id}`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-08, K-07 › İşler, K-10, K-01, K-16, K-17 | K-09 | Görevi açmak | Görev görünür (özel görev yalnız sahibine ve atanana) | Tümü | Herhangi | — | Panel; arkada geliş listesi |
| K-09 | K-09 | İşe başlamak | Kullanıcı atanan ya da oluşturan; proje Kapalı değil | Yazan | Yapılacak (1) | "Başlat" (`gorev.baslat`) | Sürüyor (2) |
| K-09 | K-09 | İşi teslim etmek | Görevde "inceleme gerekli" işaretli (**K-17**) | Atanan | Sürüyor (2) | "İncelemeye gönder" (`gorev.incelemeye-gonder`) | İncelemede (3); inceleyene bildirim |
| K-09 | K-09 | İşi bitirmek | İnceleme gerekli değil | Atanan, PS, Ko | Yapılacak (1), Sürüyor (2) | "Bitir" (`gorev.bitir`) | Bitti (4); tamamlanma tarihi yazılır; "Sıradaki: …" |
| K-09 | K-09 | İncelemek | Kullanıcı inceleyen (PS, Ko, Y); gönderen kendisi değil | PS, Ko, Y | İncelemede (3) | "Onayla" (`gorev.onayla`) · "Geri çevir" (`gorev.geri-cevir`, not zorunlu) | Bitti (4) ya da Sürüyor (2) + notlu bildirim |
| K-09 | K-09 | İptal | Gerekçe zorunlu (`TaskItem.Cancel`, `D/Tasks/TaskItem.cs:270-279`) | Oluşturan, PS, Y | İptal dışı | "⋯ › İptal et" (`gorev.iptal-et`) | İptal (0); önceki durum saklanır |
| K-09 | K-09 | İptali geri almak | — | Oluşturan, PS, Y | İptal (0) | "İptali geri al" (`gorev.iptali-geri-al`) — tek eylem | İptalden önceki duruma döner (`RestoreFromCancel`, :285-291) |
| K-09 | K-09 (alt görev) | Alt görev eklemek | Derinlik < 10 (`TaskConsts.MaxSubTaskDepth = 10`) | Yazan | Bitti ve İptal dışı | "Alt görev ekle" (`gorev.alt-gorev-ekle`); 10. düzeyde pasif — neden: "En çok 10 düzey" | Alt görev aynı projede doğar |
| K-09 | K-07 › İşler | Başka projeye taşımak | İki projede de yazma izni; hedef Kapalı değil | PS, Y | Bitti ve İptal dışı | "⋯ › Taşı" (`gorev.tasi`) | Alt görevler birlikte taşınır; bütçe kalemi bağı temizlenir (bugün alt görev eski projede kalıyor, rapor 02 H1–H3) |

### K-10 · Takvim `/takvim`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Takvim | K-10 | Tarihleri görmek | — | Tümü | — | — | Ay · Hafta · Ajanda |
| K-01 "Yaklaşan tarihler" | K-10 | Tümünü görmek | — | Tümü | — | "Takvimde gör" | Ajanda, 14 gün |
| K-10 | K-09 | Görev öğesi | — | Tümü | — | Öğe | Görev paneli takvimin üzerinde. Bugün öğe listeye gider (`CalendarFeedProvider:266`) |
| K-10 | K-05 › Raporlar / Başvuru | Rapor, itiraz ya da başvuru son günü | — | Tümü | — | Öğe | Dosyanın ilgili sekmesi, satır vurgulu |
| K-10 | K-03 | Çağrı son günü | — | Tümü | Çağrı Açık (1) | Öğe | Çağrı sayfası |
| K-10 | K-07 › Finans | Dilim vadesi | Finans görme izni | Y, PS, FS | — | Öğe | Dilimler bölümü |
| K-10 | K-09 (yeni) | Güne görev eklemek | — | Yazan | — | Boş güne tıkla → "Yeni görev" | Son tarihi o gün olan görev |
| K-10 | K-22 | Dış takvime bağlamak | — | Tümü | — | "Takvimime ekle" | Bağlantılar; `/ical/u/{token}.ics` adresi değişmez |

### K-11 · Finans `/finans`

Yalnız proje finansı vardır: cari, mizan, kasa ve yıl sonu kur değerleme yoktur (verilmiş karar).

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Finans | K-11 | Para durumunu görmek | Finans görme izni | Y, FS, PS, İz | — | — | Özet · Hareketler · Belge bekleyenler · Tahsilatlar |
| K-16 "Bütçe aşıldı" / "Dilim gecikti" | K-11 `?proje={id}` ya da K-07 › Finans | Bildirim | — | Y, FS, PS | — | — | İlgili proje süzgeciyle açılır |
| K-11 | K-12 | Hareketi açmak | — | Y, FS, PS, İz | Herhangi | Satır | Panel; "‹ Hareketler (n / m)" |
| K-11 | K-12 (yeni) | Fişten masraf girmek | Yazma izni; kurum salt okunur değil | Y, FS, PS, Ko, Ü | — | "Masraf yakala" (`hareket.yakala`) | Yakalama akışı; bitince **gelinen yere** döner |
| K-11 › Belge bekleyenler | K-12 `?eylem=hareket.belge-ekle` | Eksik belgeyi tamamlamak | Hareketin belgesi yok | Y, FS, PS | Belgesiz | "Belge ekle" | Panel, yükleme alanı vurgulu; "Sonraki ›" sıradaki belgesiz hareket |
| K-11 › Tahsilatlar | K-11 (fatura paneli) | Ödeme işlemek | Fatura iptal değil; kalan > 0 | Y, FS | Fatura: Taslak (0), Kısmi ödendi (1) | "Ödeme işle" (`fatura.odeme-isle`); tutar varsayılanı **kalan** | Ödeme kaydı; fatura Kısmi (1) ya da Ödendi (2) |
| K-11 | K-07 › Finans | Projenin bütçesine inmek | — | Y, FS, PS | — | Proje adı | Projenin Finans sekmesi |

### K-12 · Para hareketi ve masraf yakalama `/finans/hareket/{id}`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-11, K-07 › Finans, K-14, K-17, K-01 | K-12 | Hareketi açmak | Finans görme izni | Y, FS, PS, İz | Herhangi | — | Panel: tutar, proje, kalem, belge, kur; üç bütünlük işareti (§4.9) |
| `+ Yeni › Masraf` (her ekrandan) | K-12 (yakalama) | Fiş çekmek | Yazma izni | Y, FS, PS, Ko, Ü | — | "Fotoğraf çek / dosya seç" | Alanlar okunur, kullanıcı doğrular; kaydetmeden hiçbir şey yazılmaz |
| K-12 | K-12 | Belge eksik | Belge yok | Y, FS, PS, hareketi giren | Belgesiz | "Belge ekle" (`hareket.belge-ekle`) | Belge kütüphaneye de düşer; belge durumu Eşlendi (3) |
| K-12 | K-12 | Kalem eksik | Proje kalemli; hareket kalemsiz | Y, FS, PS | Kalemsiz | "Bütçe kalemi seç" (`hareket.kalem-sec`) | Gerçekleşme güncellenir. Kalemli projede kalem zorunlu (`ProjectBudgetManager.EnsureBudgetLineIsValidAsync:139`) |
| K-12 | K-12 | Kur eksik | Yabancı para; kur bulunamadı | Y, FS | Kur damgasız | "Kuru gir" (`hareket.kur-gir`) | Defter tutarı hesaplanır. Bugün kur yoksa tutar 0 yazılıyor (`FxLedgerStamper`) |
| K-12 | K-14 | Belgeyi görmek | Belge ekli | Y, FS, PS, İz | — | Belge küçük resmi | Belge paneli; geri "‹ Hareket" |
| K-12 | Gelinen yer | Kaydet | Zorunlu alanlar dolu | — | — | "Kaydet" · "Kaydet ve bir masraf daha" | Geliş ekranına döner; satır yerinde belirir. Bugün `/Dashboard` |
| K-12 | K-11 | Silmek | Proje Kapalı değil; hareket bir dilim tahsilatı ya da fatura ödemesi **değil** | Y, FS | — | "⋯ › Sil" (`hareket.sil`); bağlıysa pasif — neden: "Ödemeyi faturadan geri alın" | Çöp kutusu; "Geri al" |

### K-13 · Belgeler `/belgeler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü › Belgeler | K-13 | Belgeleri görmek | — | Tümü | — | — | Belgeler · İstenenler · Formlar |
| K-16 "Belgenin süresi doluyor" | K-13 `?klasor={id}` | Bildirim | — | Y, PS | — | — | Klasör açık, belge vurgulu |
| K-13 | K-14 | Belgeyi açmak | — | Tümü | Herhangi | Satır | Belge paneli |
| K-13 | K-13 | Belge eklemek | Yazma izni | Yazan, FS | — | "Belge yükle" (`belge.yukle`) | Taslak (1). Aynı klasörde aynı ad = yeni sürüm (bugünkü kural, `DocumentAppService:82-84`); kullanıcıya yükleme anında söylenir |
| K-13 › İstenenler | K-05 › Belgeler | İstenen belgeyi vermek | Kalem kurumda bekliyor | Y, PS, Ko, Ü | Bekleniyor (0), Revizyon istendi (3) | "Yükle" (`belge.yukle`) | Dosyanın Belgeler sekmesi, satır vurgulu |
| K-13 › Formlar | K-15 | Form işleri | Form izni | Y, PS | — | Sekme | Form listesi; `/f/{slug}` adresleri değişmez |
| K-13 | K-13 › Çöp kutusu | Silineni geri almak | — | Y, PS | Silinmiş | "Çöp kutusu" → "Geri yükle" (`belge.geri-yukle`) | Belge eski klasörüne döner |

### K-14 · Belge paneli `/belgeler/{id}`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-13, K-05 › Belgeler, K-07 › Belgeler, K-12, K-17 | K-14 | Belgeyi açmak | — | Tümü | Herhangi | — | Önizleme, sürümler, bağlı kayıtlar |
| K-14 | K-14 | Yeni sürüm | Yazma izni | Yazan, FS | Taslak (1), Kesin (2) | "Yeni sürüm yükle" (`belge.surum-yukle`) | Sürüm artar; eski sürüm durur |
| K-14 | K-14 | Kesinleştirmek | — | Y, PS | Taslak (1) | "Kesinleştir" (`belge.kesinlestir`) | Kesin (2) |
| K-14 | G-02 (bağlantı) | Dışarıyla paylaşmak | Paylaşım izni | Y, PS | Herhangi | "Paylaşım bağlantısı oluştur" (`belge.paylas`) | Süreli bağlantı. Alıcı **paylaşılan sürümü** indirir (bugün son sürümü indiriyor; tek belge bağlantısı hiç açılmıyor, `ExternalShareAppService.cs:243`) |
| K-14 | K-14 | Paylaşımı kesmek | Etkin bağlantı var | Y, PS | Paylaşım etkin | "Bağlantıyı iptal et" (`paylasim.iptal-et`) | `RevokedAt` dolar; bağlantı G-8 yanıtını verir |
| K-14 | K-05 / K-07 / K-12 | Bağlı kayda gitmek | Bağ var | Tümü | — | Bağlı kayıt etiketi | İlgili kayıt; geri "‹ {belge adı}" |
| K-14 | K-13 | Silmek | Belge onaylı bir istenen belgeyi ya da hareketi karşılamıyor | Y, PS | — | "⋯ › Sil" (`belge.sil`); bağlıysa pasif + neden | Çöp kutusu; "Geri al" |

### K-16 · Gelen Kutusu `/gelen-kutusu`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Üst çubuk zil simgesi | K-16 | Bildirimleri görmek | — | Tümü, D | — | — | Sekmeler: Sıra bende · Bilgi · Tümü |
| Anlık bildirim, e-posta | K-16 ya da doğrudan kayıt | Bildirime dokunmak | Oturum açık | Tümü | — | Bildirimin düğmesi | Kayıt + vurgulu eylem (§7) |
| K-16 | Kayıt (K-05, K-07, K-09, K-12…) | Bildirimin işi | Kayıt hâlâ erişilebilir | Tümü | — | Satır; iş bildiriminde eylem düğmesi | Kayıt açılır; bildirim okundu olur; geri "‹ Gelen Kutusu" |
| K-16 | K-16 | Eylem artık geçersiz | Kayıt başka durumda | Tümü | — | Düğme yok; "Bu iş tamamlanmış" | Satır "Bilgi"ye düşer |
| K-16 | G-8 sayfası | Kayıt silinmiş ya da erişim kalkmış | — | Tümü | — | Satır | 404 metni; bildirim başlığı dışında bilgi sızmaz |
| K-16 | K-21 | Bildirimleri ayarlamak | — | Tümü | — | "Bildirim ayarları" | Kanal ve tür tercihleri. Zorunlu tür (bugün yalnız "Karar çıktı") kapatılamaz |
| K-16 | K-16 | Temizlemek | — | Tümü | — | "Tümünü okundu yap" | Okunmamış sayısı sıfırlanır; iş kuyruğu **değişmez** |

### K-17 · Arama `/ara`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Her ekran (Ctrl K) | K-17 (açılır katman) | Bir kaydı bulmak | — | Tümü, D | — | Arama kutusu | Son açılanlar ve "Sıradaki işin" listelenir |
| K-17 katmanı | K-17 tam sayfa | Sonuç çok | — | Tümü | — | "Tüm sonuçlar" | Türlere göre öbeklenmiş sonuç |
| K-17 | K-05 / K-07 / K-03 | Kaydı açmak | Kullanıcı kaydı görebiliyor | Tümü | Herhangi | Sonuç satırı | Tam sayfa kayıt |
| K-17 | K-09 / K-12 / K-14 | Panel kaydını açmak | Aynı | Tümü | Herhangi | Sonuç satırı | Panel, kaydın doğal listesi üzerinde |
| K-17 | Eylem | Komut çalıştırmak | Kullanıcının o eylemi var | Yazan | — | "Yeni görev", "Masraf yakala"… | `+ Yeni` ile aynı kapı |
| K-17 | K-17 | Sonuç yok | — | Tümü | — | "Sonuç yok" | Erişilemeyen kayıt **hiç listelenmez**; "var ama göremezsin" denmez (G-8) |
| K-17 (danışman) | O-02 / K-05 | Kurumlar arası arama | İşletim kabuğunda | D, İş | — | Sonuç satırı + kurum adı | Yalnız atanmış kurumların kayıtları |

### K-18 · Kurum profili `/ayarlar/kurum`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Ayarlar menüsü | K-18 | Kurum bilgisini görmek | — | Y (yazar); PS, FS (okur) | — | — | Kimlik, sektör, bölge, büyüklük, veri kaynakları |
| K-02 "Profili tamamla" | K-18 | Öneriler zayıf | — | Y | — | — | Eksik alanlar vurgulu |
| K-16 "Kurum verisi eskidi" | K-18 | Bildirim | — | Y | — | — | Eskiyen bölüm açık |
| K-24 ilk kurulum | K-18 | Kurulum adımı | İlk giriş | Y | — | "Devam" | Kaydedince kurulumun sonraki adımı |
| K-18 | K-18 | Belgeden doldurmak | Yapay zekâ açık (K-23) | Y | — | "Belgeden doldur" (`kurum.belgeden-doldur`) | Öneriler alan alan gösterilir; kullanıcı onaylamadan yazılmaz |
| K-18 | K-02 | Profil tamamlandı | — | Y | — | "Uygun hibeleri gör" | Keşfet, yenilenmiş öneriler |
| K-18 | K-19 | Ekibe geçmek | — | Y | — | "Ekip ve roller" | Ekip sayfası |

### K-19 · Ekip ve roller `/ayarlar/ekip`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Ayarlar menüsü | K-19 | Kullanıcıları yönetmek | — | Y | — | — | Kullanıcılar, roller, bekleyen davetler |
| K-07 › Özet "Ekibi kur" | K-19 | Projeye eklenecek kişi kurumda yok | — | Y | — | "Kuruma kişi davet et" | Davet formu; dönüşte projeye eklenir |
| K-19 | K-19 | Kişi eklemek | Paket kullanıcı sınırı dolmamış | Y | — | "Kişi davet et" (`uye.davet-et`) | E-posta daveti; kişi parolasını kendi belirler. Bugün yönetici parola yazıyor (`apya-shell-actions.js:148-166`) |
| K-19 | K-20 | Kullanıcı sınırı dolu | — | Y | — | Pasif "Kişi davet et" — neden: "Paketinizde N kullanıcı var" + "Paketi gör" | Paket sayfası |
| K-19 | K-19 | Rol değiştirmek | Kurumda en az bir Yönetici kalır | Y | Etkin kullanıcı | "Rolü değiştir" (`uye.rol-degistir`) | Yeni rol sonraki istekte geçerli |
| K-19 | K-19 | Kişiyi çıkarmak | Son Yönetici değil; kendisi değil | Y | Etkin kullanıcı | "⋯ › Kurumdan çıkar" (`uye.cikar`) — onay ister | Kullanıcı pasif; atanmış işleri "sahipsiz" listesine düşer, silinmez |
| K-19 | K-19 | Daveti yenilemek / iptal | Davet bekliyor | Y | Davet bekliyor | "Yeniden gönder" · "İptal et" | Eski bağlantı geçersiz olur |

### K-20 · Paket ve faturalar `/ayarlar/paket`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Ayarlar menüsü | K-20 | Paketi görmek | — | Y, FS | — | — | Paket, bitiş tarihi, kullanım, lisans faturaları |
| Herhangi bir "Paketi gör" | K-20 | Sınır ya da kilit | — | Y | — | — | İlgili sınır vurgulu. Y dışındakiler bu sayfaya düşmez: "Yöneticine ilet" |
| K-16 "Aboneliğin bitiyor" | K-20 | Bildirim | — | Y | Abonelik: Etkin (1), Ek süre (2) | — | Bitiş tarihi ve açık fatura |
| K-20 | K-20 | Ödemeyi bildirmek | Fatura açık | Y, FS | Lisans faturası: Kesildi (1), Kısmi (2) | "Ödedim" (`lisans.odedim-bildir`) | Ödeme beyanı; işletmene bildirim; fatura durumu onaya kadar değişmez |
| K-20 | K-20 | Paket yükseltmek | — | Y | Abonelik Etkin (1) | "Paket yükseltme iste" (`abonelik.yukseltme-iste`) | İşletmene talep; paket kendiliğinden değişmez |
| K-20 | K-20 | Faturayı indirmek | — | Y, FS | Herhangi | "PDF indir" | Dosya iner |
| K-20 | K-01 | Salt okunurdan çıkış | Ödeme onaylandı | Y | Abonelik: Süresi doldu (3) → Etkin (1) | — | Yazma eylemleri yeniden gelir |

### K-24 · Giriş, kayıt talebi, protokol, ilk kurulum `/Account/*`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Korumalı herhangi bir adres | K-24 giriş | Oturum yok | — | Konuk | — | "Giriş yap" | Girişten sonra **istenen adrese** döner (yalnız aynı kök) |
| G-01 "Kayıt ol" | K-24 kayıt talebi | Hesap istemek | — | Konuk | — | "Talep gönder" (`talep.gonder`) | Talep Yeni (0); işletmene bildirim; "Talebiniz alındı" sayfası |
| E-postadaki protokol bağlantısı | K-24 protokol `/Account/Protokol` | Protokolü onaylamak | Talep Protokol bekliyor (5); bağlantı geçerli | Konuk (davetli) | Protokol bekliyor (5) | "Protokolü onayla ve hesabı aç" (`protokol.onayla`) | Talep Hesap açıldı (6); kurum ve yönetici doğar; **tek girişle** ilk kuruluma geçer (bugün ikinci giriş isteniyor, rapor 05) |
| K-24 protokol | K-24 ilk kurulum | Kurumu hazırlamak | Hesap yeni açıldı | Y | — | "Başla" | Adımlar: kurum profili → ekip daveti → ilk hibe önerileri; her adım atlanabilir |
| K-24 ilk kurulum | K-01 | Kurulum bitti ya da atlandı | — | Y | — | "Ana Sayfa'ya geç" | Ana Sayfa; eksik adımlar "Sıradaki işin"de |
| K-24 giriş | K-24 parola sıfırlama | Parolayı unuttu | — | Konuk | — | "Parolamı unuttum" | Hesap olsun olmasın aynı yanıt; `/Account/ResetPassword` adresi değişmez |
| K-24 giriş | O-01 | Danışman girişi | Kullanıcı danışman | D, İş | — | — | İşletim kabuğu, Masa |
| E-postadaki davet bağlantısı | K-24 davet kabul | Ekibe katılmak | Davet geçerli, kullanılmamış | Konuk (davetli) | Davet bekliyor | "Parolanı belirle ve katıl" (`uye.daveti-kabul-et`) | Kullanıcı etkin; K-01 |

### G-01 · Herkese açık katalog `/Hibeler`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Arama motoru, paylaşılan bağlantı | G-01 `/Hibeler/{id}` | Çağrıyı okumak | Çağrı yayında | Konuk | Açık (1), Planlandı (0), Kapandı (2) | — | Çağrı sayfası; adres değişmez. Taslak (3) hiç görünmez |
| G-01 liste | G-01 `/Hibeler/{id}` | İncelemek | — | Konuk | — | Kart | Çağrı sayfası |
| G-01 | K-24 kayıt talebi | Başvurmak istiyor | Oturum yok | Konuk | Açık (1) | "Bu hibeye başvurmak istiyorum" | Talep formu; çağrı kimliği talebe iliştirilir |
| G-01 | G-01 `/Hibeler/Randevu` | Görüşmek istiyor | — | Konuk | — | "Görüşme iste" | Randevu formu; işletmene bildirim |
| G-01 | K-03 | Oturumu açık kullanıcı | Oturum var | Tümü | — | "Uygulamada aç" | Aynı çağrı kurum kabuğunda; "İlgileniyorum" görünür |
| G-01 | K-24 giriş | Hesabı var | — | Konuk | — | "Giriş yap" | Girişten sonra K-03, aynı çağrı |
| G-01 | G-01 | Çağrı kapalı | — | Konuk | Kapandı (2) | Başvuru düğmesi yok; "Benzer açık çağrılar" | Liste, aynı alan süzgeciyle |

### O-01 · Masa `/isletim`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| K-24 giriş | O-01 | Danışman oturumu | — | D, İş | — | — | Kuyruk: sıra danışmanda olan işler, bütün kurumlar |
| O-01 | K-05 `?eylem=ilgi.incelemeye-al` | Yeni ilgi | İlgi atanmamış ya da kullanıcıya atanmış | D | İlgi iletildi (0) | "İncelemeye al" (`ilgi.incelemeye-al`) | İlgi inceleniyor (1); atanan yoksa üstlenen olur (`GrantInterest.StartReview`, :215-222) |
| O-01 | K-05 › Belgeler | İncelenecek belge | — | D | Belge: İncelemede (1) | "Belgeyi incele" | Belgeler sekmesi, satır vurgulu |
| O-01 | K-05 › Başvuru | Görüşme önerisi | — | D | Görüşme: Bekliyor (0) | "Onayla" · "Başka saat iste" (`gorusme.yanitla`) | Onaylandı (1) ya da Başka saat istendi (2); kuruma bildirim |
| O-01 | O-02 `?durum=talep` | Yeni kayıt talebi | — | İş | Talep: Yeni (0) | "Talebi incele" | Kurumlar, talep süzgeci |
| O-01 | O-06 | Ödeme beyanı | — | İş | Lisans faturası: Kesildi (1) + "Ödedim" beyanı | "Ödemeyi doğrula" | Faturalama, ilgili fatura |
| O-01 | O-03 | Bütün dosyalar | — | D, İş | — | "Tüm dosyalar" | Dosyalar, "Sıra bende" süzgeci |

### O-02 · Kurumlar `/isletim/kurumlar`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü, O-01 | O-02 | Kurumları yönetmek | — | D (atanmış kurumlar), İş (hepsi) | — | — | Liste; satırda yaşam döngüsü durumu (§4.10) ve **yalnız o duruma uyan** eylemler. Bugün her satırda aynı 9 eylem var (`Index.js:26-117`) |
| O-02 | O-02 (kurum paneli) | Kurumu açmak | — | D, İş | Herhangi | Satır | Özet, abonelik, kullanıcılar, dosyalar |
| O-02 | O-02 | Talebi karara bağlamak | — | İş | Talep: Yeni (0), İncelemede (1) | "Onayla ve davet et" (`talep.onayla-davet-et`) · "Reddet" (`talep.reddet`, gerekçe) | Protokol bekliyor (5) + davet e-postası, ya da Reddedildi (4). Reddedilmiş ve kapanmış talepte düğme **yok** |
| O-02 | O-02 | Süre uzatmak | Etkin ya da ek süredeki abonelik var | İş | Abonelik: Etkin (1), Ek süre (2) | "Süreyi uzat" (`abonelik.sure-uzat`) | Bitiş tarihi ilerler. Abonelik yoksa düğme yerine "Paket ata" (bugün hata veriyor) |
| O-02 | Kurum kabuğu (K-01) | Kurumun gözünden bakmak | Gerekçe yazılı; kurum Kapatıldı değil; hedef kullanıcı etkin | D, İş | Etkin, Salt okunur | "Kurum olarak görüntüle" (`kurum.olarak-goruntule`) | Süreli oturum; şerit görünür; giriş, çıkış ve gerekçe kayda geçer |
| O-02 | O-03 `?kurum={id}` | Kurumun dosyaları | — | D, İş | — | "Dosyaları" | Süzülmüş dosya listesi |
| O-02 | O-02 | Erişimi durdurmak | Gerekçe yazılı | İş | Etkin, Salt okunur | "⋯ › Askıya al" (`kurum.askiya-al`) — onay ister | Askıda: giriş kapanır, veri durur. Geri: "Askıyı kaldır" |

### O-03 · Dosyalar `/isletim/dosyalar`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü, O-01, O-02 | O-03 | Bütün kurumların dosyaları | — | D (atanmış), İş | — | — | Liste: kurum, çağrı, aşama, sıra kimde, bekleme süresi |
| O-03 | K-05 | Dosyayı açmak | — | D | Herhangi | Satır | Kurumun gördüğü sayfa + danışman şeridi; "‹ Dosyalar (n / m)", "Sonraki ›" |
| O-03 | K-05 `?eylem=…` | Satırdaki danışman eylemi | Sıra danışmanda | D | §4.1'e göre | Satırda tek düğme | İlgili sekme, eylem vurgulu |
| O-03 | O-03 | Dosyayı devretmek | Dosya kapanmamış | D, İş | Kapanan dışı | "⋯ › Devret" (`dosya.devret`) | Yeni danışmana bildirim; eski danışmanın kuyruğundan düşer |
| O-03 | O-03 | Fikri kurum adına girmek | Kurum etkin | D | — | "Kurum adına ilgi aç" (`cagri.ilgilen`, kurum seçimiyle) | Dosya doğar; kuruma bildirim; kayıtta "danışman açtı" izi |
| O-03 | O-04 | Çağrıya geçmek | — | D, İş | — | Çağrı adı | Katalogda çağrı |
| O-03 | O-02 | Kuruma geçmek | — | D, İş | — | Kurum adı | Kurum paneli |

### O-04 · Hibe Kataloğu `/isletim/katalog`

| Kaynak sayfa | Hedef sayfa | Geçiş nedeni | Geçiş koşulu | Kullanıcı rolü | Kayıt durumu | Gösterilecek buton | Beklenen sonuç |
|---|---|---|---|---|---|---|---|
| Menü, O-03, K-03 | O-04 | Çağrıları yönetmek | Katalog izni | D, İş | — | — | Liste: Taslak · Planlandı · Açık · Kapandı |
| K-16 "Günlük tarama özeti" | O-04 `?durum=taslak` | Taramadan gelen taslaklar | — | D, İş | Çağrı: Taslak (3) | "Taslakları incele" | Taslak süzgeci |
| O-04 | O-04 (çağrı düzenleme) | Çağrıyı düzeltmek | — | D, İş | Herhangi | Satır | Düzenleme sayfası; kaynak adresi yanında |
| O-04 | O-04 | Yayınlamak | Zorunlu alanlar dolu; son tarih gelecekte | D, İş | Taslak (3) | "Yayınla" (`cagri.yayinla`) | Açık (1) ya da Planlandı (0); `/Hibeler/{id}` yayına girer |
| O-04 | O-04 | Kurumlara önermek | Çağrı Açık | D | Açık (1) | "Kurumlara öner" (`cagri.oner`) | Seçilen kurumların **hibe izni olan** kullanıcılarına bildirim (bugün izin süzgeci yok, `GrantHostDispatchAppService.cs:312`) |
| O-04 | O-04 | Kapatmak | İlgisi süren kurum sayısı onay penceresinde gösterilir | D, İş | Açık (1) | "Çağrıyı kapat" (`cagri.kapat`) — onay ister | Kapandı (2); karara bağlanmamış ilgiler Kaçırıldı (4) olur (`GrantInterest.MarkMissed`, :228-234). Son tarihi geçen çağrıyı sistem de kapatır (`GrantDeadlineReminderWorker`, tur başına en çok 20) |
| O-04 | O-05 | Kaynakları yönetmek | — | İş | — | "Kaynaklar" | Tarama kaynakları |
| O-04 | K-03 | Kurumun gördüğünü görmek | — | D, İş | Yayında | "Kurum görünümü" | Çağrı sayfası |

---

## 4. Durum–eylem matrisleri

Matrisler sunucudaki tek kuralın tablo halidir: ekran, bildirim ve asistan aynı kuraldan beslenir. "Bilgi" = düğme yok, kimin beklediği ve kaç gündür beklediği yazılır.

### 4.1 Hibe dosyası (6 aşama · 15 ayrıntı)

**KANIT.** Aşama saklanmaz, olgulardan hesaplanır: proje → karar → gönderim → başvuru → ilgi sırasıyla (`A/Grants/GrantFilePhaseResolver.cs:14-84`; olgular `A/Grants/GrantFileFacts.cs`). Değerler `DS/Grants/GrantFilePhase.cs`'tedir ve korunur. Bugün iki ayrı "sıradaki iş" kuralı vardır (`GrantNextActionResolver.Resolve` ve `ResolveAll`); hedefte tek kural kalır.

| Aşama | Ayrıntı (değer) | Sıra kimde | Kurumun birincil eylemi | Danışmanın birincil eylemi | İkincil eylemler | Engel koşulları |
|---|---|---|---|---|---|---|
| Başvuru (0) | İlgi iletildi (0) | Danışman | Bilgi: "Danışmanda bekliyor". † `basvuru.baslat` | `ilgi.incelemeye-al` | Kurum: `gorusme.oner`, `dosya.mesaj-yaz`, `ilgi.geri-cek` · Danışman: `ilgi.uygun-degil`, `ilgi.devret` | Çağrı Kapandı ise `basvuru.baslat` pasif |
| Başvuru (0) | İlgi inceleniyor (1) | Danışman | Bilgi. † `basvuru.baslat` | `basvuru.baslat` | Aynı; danışmanda `gorusme.yanitla` | Aynı |
| Başvuru (0) | Uygun bulunmadı (2) | Kimsede | Yok (gezinme: "Benzer çağrılara bak") | Yok | — | Salt okunur; gerekçe görünür |
| Başvuru (0) | Geri çekildi (3) | Kimsede | Yok. Çağrı hâlâ Açık ise `cagri.ilgilen` yeni dosya açar (soru E-04) | Yok | — | Salt okunur |
| Başvuru (0) | Kaçırıldı (4) | Kimsede | Yok | Yok | — | Salt okunur; otomatik gerekçe görünür |
| Başvuru (0) | Hazırlanıyor (5) | Kurum (eksik kurum belgesi varsa ya da hepsi tamamsa) · Danışman (incelenecek belge ya da danışman belgesi eksikse) | Eksik varsa `belge.yukle` ("N zorunlu belgeyi yükle"); yoksa `basvuru.gonderim-bildir` | İncelemede belge varsa `belge.onayla`; danışman belgesi eksikse `belge.yukle` | `belge.iste` (D), `belge.revizyon-iste` (D), `dosya.mesaj-yaz`; kurumda eksik varken `basvuru.gonderim-bildir` ikincildir | Eksik belge gönderim beyanını **engellemez**, onay penceresinde sayılır (bugünkü kural). Çağrı son günü geçtiyse beyan yine yapılabilir; geçmiş tarih girilir |
| Değerlendirme (1) | Karar bekleniyor (6) | Fon kurumu | Bilgi: "Fon kurumunda bekliyor" | Bilgi | `karar.gir` (kurum ve danışman), `basvuru.gonderimi-geri-al` (D, gerekçeli) | Belgeler kilitli |
| Değerlendirme (1) | Reddedildi, itiraz edilebilir (7) | Kurum | `itiraz.gonderim-bildir`; `sonTarih` = itiraz son günü | Bilgi; ikincil `itiraz.gonderim-bildir` | `karar.duzelt` (D) | Bugün en az bir "İtiraz" maddesi gerekir (`A/Grants/GrantAppealAppService.cs:347-353`). Son gün geçince ayrıntı kendiliğinden Reddedildi (9) olur |
| Değerlendirme (1) | İtiraz incelemede (8) | Fon kurumu | Bilgi | Bilgi | `itiraz.sonuc-isle` (kurum ve danışman) | İkinci itiraz gönderilemez (`GrantDecision.SubmitAppeal`) |
| Değerlendirme (1) | Reddedildi (9) | Kimsede | Yok | Yok | `karar.duzelt` (D, gerekçeli) | Salt okunur |
| Sözleşme (2) | Sözleşme bekleniyor (10) | Kurum | Sözleşme yoksa `sozlesme.yukle`; varsa `plan.onayla` | Bilgi; ikincil olarak aynı eylemler | `sozlesme.oneri-cikar`, `dosya.mesaj-yaz` | `plan.onayla`: sözleşme dosyası, en az bir bütçe kalemi, başlangıç ve bitiş tarihi |
| Uygulama (3) | Yürütülüyor (11) | Rapora göre: Gönderildi → fon kurumu; onaysız başka rapor → kurum; rapor yok → kimsede | Son günü en yakın onaysız rapor için `rapor.hazirla` / `rapor.gonderim-bildir`; yoksa gezinme: "Projeyi aç" | Gönderilmiş rapor varsa † `rapor.sonuc-isle`; yoksa bilgi | `rapor.ekle`, `dilim.talep-et`, `dilim.tahsil-et`, `proje.sure-uzat` | `dilim.tahsil-et`: dilime bağlı bütün raporlar Onaylandı |
| Raporlama (4) | Nihai rapor bekleniyor (12) | Aynı kural | Nihai rapor için `rapor.gonderim-bildir` | Aynı | Aynı | Proje bitiş tarihi geçmiş; rapor hiç yoksa önce `rapor.ekle` |
| Kapanış (5) | Kapatılmayı bekliyor (13) | Kurum | `dosya.kapat` | Bilgi; ikincil `dosya.kapat` | `dilim.tahsil-et`, `proje.sure-uzat` | Tahsil edilmemiş dilim varsa onay penceresi tutarı söyler. **Kendiliğinden kapanmaz** |
| Kapanış (5) | Kapandı (14) | Kimsede | Yok | Yok | `proje.yeniden-ac` (Y; gerekçe zorunlu) | Salt okunur (G-9) |

Bugünden fark: 13'te bugün kapatma düğmesi yoktur, dosya yalnız proje durumu elle Kapalı yapılınca kapanır; kabulden sonra "Bugün" ekranı susar (`A/Grants/GrantTodayAppService.cs:413-440`).

### 4.2 Proje (4 durum)

**KANIT.** `Projects.Edit` izniyle her durumdan her duruma geçilir; tek kural Kapalı'dan çıkarken gerekçedir (`D/Projects/Project.cs:306-317`). Yeni kayıt Etkin doğar (:58).

| Durum (değer) | Birincil eylem | İkincil ve menü | Yasak / engel | Çıkış (**HEDEF**) |
|---|---|---|---|---|
| Planlandı (0) | `proje.baslat` | `proje.uye-ekle`, `gorev.olustur`, `proje.sil` (hareket ve dilim yoksa) | Para hareketi girilemez (soru E-05) | → Etkin |
| Etkin (1) | Yok; proje içindeki sıradaki iş (görev, rapor, belgesiz hareket) birincil olur | `proje.beklet`, `proje.sure-uzat`, `proje.kapat`, `proje.uye-ekle` | `proje.sil` pasif: hareket, dilim ya da dosya bağı varsa | → Beklemede · → Kapalı |
| Beklemede (2) | `proje.surdur` | `proje.kapat`, `proje.sure-uzat` | Yeni görev ve hareket girilebilir; hatırlatmalar susar | → Etkin · → Kapalı |
| Kapalı (3) | `proje.yeniden-ac` (Y; gerekçe zorunlu) | `proje.rapor-indir` | Bütün yazma eylemleri gönderilmez (G-9) | → Etkin |

Planlandı'ya geri dönüş yoktur. Kapalı → Beklemede doğrudan geçiş yoktur (önce yeniden açılır).

### 4.3 Görev (5 durum) — önerilen geçiş matrisi · **KARAR K-17**

**KANIT.** Yapılacak, Sürüyor, İncelemede ve Bitti arası serbesttir; İptal'e yalnız gerekçeli `Cancel` ile girilir, yalnız `RestoreFromCancel` ile çıkılır (`D/Tasks/TaskItem.cs:219-291`). "İncelemede" bir onay değildir; ekrandaki adı "Testte"dir, Bitti'nin adı "Tamamlandı". Yazma kuralı: uç izni **ve** (oluşturan ya da atanan ya da `Projects.ManageTeam`) **ve** proje açık (`A/Tasks/TaskAppService.cs:397-408`).

| Nereden ↓ / Nereye → | Yapılacak (1) | Sürüyor (2) | İncelemede (3) | Bitti (4) | İptal (0) |
|---|---|---|---|---|---|
| **Yapılacak (1)** | — | `gorev.baslat` | ✗ | `gorev.bitir` (inceleme gerekli değilse) | `gorev.iptal-et` |
| **Sürüyor (2)** | "Beklet" (`gorev.durdur`) | — | `gorev.incelemeye-gonder` (inceleme gerekliyse) | `gorev.bitir` (inceleme gerekli değilse) | `gorev.iptal-et` |
| **İncelemede (3)** | ✗ | `gorev.geri-cevir` (not zorunlu) | — | `gorev.onayla` (inceleyen; gönderen kendisi değil) | `gorev.iptal-et` |
| **Bitti (4)** | ✗ | `gorev.yeniden-ac` | ✗ | — | ✗ |
| **İptal (0)** | `gorev.iptali-geri-al` → iptalden önceki durum | aynı | aynı | aynı | — |

| Durum | Atananın birincil eylemi | İnceleyenin birincil eylemi | Not |
|---|---|---|---|
| Yapılacak (1) | `gorev.baslat` | Atanan yoksa `gorev.ata` | Atanmamış görevde Ü'ye `gorev.ustlen` ("Bana ata"; bugünkü karşılığı DOĞRULANMADI) |
| Sürüyor (2) | `gorev.incelemeye-gonder` ya da `gorev.bitir` | Bilgi | Açık alt görev varken `gorev.bitir` uyarır, engellemez (soru E-06) |
| İncelemede (3) | Bilgi: "{inceleyen} inceliyor" | `gorev.onayla` | İkincil `gorev.geri-cevir` |
| Bitti (4) | Yok | Yok | İkincil `gorev.yeniden-ac` |
| İptal (0) | Yok | `gorev.iptali-geri-al` | Gerekçe görünür |

"İnceleme gerekli" görev bazında bir işarettir; kurum varsayılanı kapalıdır (K-17: inceleme isteğe bağlı). Ekran adları "İncelemede" ve "Bitti" olur.

### 4.4 İstenen belge (4 durum)

**KANIT.** `GrantDocumentStatus`; onay ve revizyon danışmandadır, ikisi de kuruma bildirilir; başvuru gönderilince kilitlenir (`A/Grants/GrantApplicationDocumentAppService.cs:126-170`).

| Durum (değer) | Sıra kimde | Birincil eylem | İkincil | Engel |
|---|---|---|---|---|
| Bekleniyor (0) | Kalemin sahibi (kurum ya da danışman) | `belge.yukle` | `belge.kalemi-kaldir` (D; koşullu kalemde) | Başvuru gönderildiyse kilitli |
| İncelemede (1) | Danışman | `belge.onayla` | `belge.revizyon-iste` (not zorunlu); kurumda `belge.surum-yukle` | Aynı |
| Onaylandı (2) | Kimsede | Yok | `belge.onayi-geri-al` (D, gerekçeli) | Dosya silinemez (K-14) |
| Revizyon istendi (3) | Kalemin sahibi | `belge.yukle` (danışmanın notu görünür) | `dosya.mesaj-yaz` | — |

### 4.5 Rapor (5 durum)

**KANIT — bugün kural yok.** Danışman her durumdan her duruma geçirir: `GrantReport.SetStatus` yalnız atama yapar (`D/Grants/GrantReport.cs:64-68`), çağıran uç da denetlemez (`A/Grants/GrantImplementationAppService.cs:127-139`). Kurum rapor durumunu değiştiremez; rapor kaydında dosya alanı yoktur.

| Nereden (değer) | İzinli geçiş (**HEDEF**) | Eylem | Kim | Koşul |
|---|---|---|---|---|
| Planlandı (0) | → Hazırlanıyor (1) | `rapor.hazirla` | Y, PS, Ko | — |
| Hazırlanıyor (1) | → Gönderildi (2) | `rapor.gonderim-bildir` | Y, PS | Rapor dosyası ekli; gönderim tarihi girilir |
| Gönderildi (2) | → Onaylandı (3) · → Revizyon istendi (4) | `rapor.sonuc-isle` | D († Y, PS) | Revizyonda not zorunlu |
| Gönderildi (2) | → Hazırlanıyor (1) | `rapor.gonderimi-geri-al` | D | Gerekçe zorunlu |
| Revizyon istendi (4) | → Hazırlanıyor (1) | `rapor.hazirla` | Y, PS, Ko | — |
| Onaylandı (3) | → Gönderildi (2) | `rapor.onayi-geri-al` | D | Gerekçe zorunlu; bağlı dilim Ödendi ise **yasak** |

Diğer bütün geçişler reddedilir (ör. Planlandı → Onaylandı). Onaylandı'dan çıkış, dilim ödeme kapısını (`GrantTrancheManager`) arkadan dolanmayı kapatır.

### 4.6 Dilim

**KANIT.** Bugün iki ayrı dilim kaydı vardır: hibe dosyasındaki `GrantDisbursementTrancheStatus` (Planlandı 0 · Talep edildi 1 · Ödendi 2) ve projedeki `FundingTrancheStatus` (Bekliyor 0 · Kısmi tahsil 1 · Tahsil edildi 2 · İtirazlı 3; `D/ProjectBudgets/FundingTranche.cs:124`). Aynı hibe ödemesi üç yerde girilebilir (rapor 03). Tek dilim hedefi için birleşik durum **yeni öneridir** (soru E-01).

| Birleşik durum (**HEDEF**) | Bugünkü karşılığı | Birincil eylem | İkincil | Engel |
|---|---|---|---|---|
| Planlandı | Hibe 0 · Proje 0 | `dilim.talep-et` (Y, PS, FS) | `dilim.duzenle` | Bağlı rapor onaysızsa talep yapılır, tahsilat yapılamaz |
| Talep edildi | Hibe 1 · Proje 0 | `dilim.tahsil-et` (Y, FS, D) | `dilim.itirazli-isaretle` | Bağlı bütün raporlar Onaylandı (`D/Grants/GrantTrancheManager.cs:30-45`) |
| Kısmi tahsil | Proje 1 | `dilim.tahsil-et` (kalan tutar) | `kesinti.ekle`, `dilim.tahsilati-geri-al` | — |
| Tahsil edildi | Hibe 2 · Proje 2 | Yok | `dilim.tahsilati-geri-al` (gerekçeli) | **Silinemez** (bugün silinebiliyor) |
| İtirazlı | Proje 3 | `dilim.itirazi-kapat` | `kesinti.ekle` | Elle girilir ve elle çıkılır |

### 4.7 Bütçe revizyonu

**KANIT — bugün durum alanı yok.** `BudgetRevision` yalnız sıra no, gerekçe, yürürlük tarihi ve toplam taşır; `ProjectBudgetManager.ApplyRevisionAsync` ile tek adımda uygulanır (`D/ProjectBudgets/BudgetRevision.cs`). D §8.7'deki dört durum bugünkü değer **değildir**; aşağıdaki matris yeni alan gerektirir (soru E-02). Taşımada bugünkü bütün revizyonlar "Onaylandı" sayılır.

| Durum (**HEDEF**) | Birincil eylem | Kim | İkincil | Sonuç |
|---|---|---|---|---|
| Taslak | `butce.revizyon-onaya-gonder` | PS, FS | `butce.revizyon-sil` | Onay bekliyor |
| Onay bekliyor | `butce.revizyon-onayla` | Y (hibe projesinde D görüşü ikincil bilgi) | `butce.revizyon-reddet` (gerekçe), `butce.revizyon-geri-cek` | Onaylandı: kalemler güncellenir, bildirim gider · Reddedildi |
| Onaylandı | Yok | — | — | Değişmez; düzeltme yeni revizyondur |
| Reddedildi | `butce.revizyon-kopyala` ("Yeniden düzenle") | PS, FS | — | Yeni Taslak |

Aynı projede aynı anda tek açık revizyon (Taslak ya da Onay bekliyor) olur. Kapalı projede revizyon başlatılamaz.

### 4.8 Fatura ve ödeme

**KANIT.** `InvoiceStatus`: Taslak 0 → Gönderildi 1 → Ödendi 2; İptal 3; Vadesi geçti 4. Değer 1'in gerçek anlamı **kısmi ödenmiş**tir; 4 hiç saklanmaz, vadeden hesaplanır (`D/Invoices/Invoice.cs:166`, `D/Invoices/InvoiceManager.cs:148-257`). Ödemesi olan fatura iptal edilemez; ödeme geri alınınca durum yeniden hesaplanır. Fatura silme ucu yoktur.

| Durum (değer) | Ekran adı (**HEDEF**) | Birincil eylem | İkincil / tehlikeli | Engel |
|---|---|---|---|---|
| Taslak (0) | Ödenmedi | `fatura.odeme-isle` (tutar varsayılanı: kalan) | `fatura.duzenle`, `fatura.iptal-et` | — |
| Gönderildi (1) | Kısmi ödendi | `fatura.odeme-isle` | `odeme.geri-al` | `fatura.iptal-et` **pasif**: "Önce N ödemeyi geri alın" (bugün düğme görünüyor, sunucu reddediyor) |
| Ödendi (2) | Ödendi | Yok | `odeme.geri-al` (gerekçeli) | `fatura.duzenle` yok |
| İptal (3) | İptal edildi | Yok | `fatura.kopyala` | Geri alınmaz; gerekçe ayrı alanda (bugün `Notes` sonuna ekleniyor) |
| Vadesi geçti (4) | — (durum değil, **işaret**) | Taslak ya da Kısmi'nin eylemleri | — | Saklanmaz |

Ödeme: aynı referansla ikinci ödeme sessizce yok sayılmaz, "Bu ödeme zaten kayıtlı" denir. Bugün pencere kalan yerine tam tutarı öneriyor (`PaymentModal.cshtml.cs:63`).

### 4.9 Para hareketi — durum yerine bütünlük işaretleri

Hareketin iş akışı durumu yoktur; üç işaret taşır. Üçü de tamam olan hareket "Tamam" görünür; biri eksikse hareket **K-11 › Belge bekleyenler** ya da "Eksik bilgi" süzgecine düşer.

| İşaret | Eksikken ne olur | Birincil eylem | Kim | Kural |
|---|---|---|---|---|
| Belge var mı | "Belge bekleyenler"de listelenir; proje raporunda "belgesiz" sayılır | `hareket.belge-ekle` | Giren, FS, PS, Y | Eksik belge kaydı engellemez |
| Bütçe kalemi var mı | Kalem gerçekleşmesine girmez | `hareket.kalem-sec` | FS, PS, Y | Proje kalemliyse kayıt anında zorunlu (bugünkü kural); kalemsiz projede işaret hiç aranmaz |
| Kur damgası var mı | Proje para birimindeki tutar **boş** görünür, toplamlara girmez | `hareket.kur-gir` | FS, Y | Bugün kur yoksa 0 yazılıyor: toplam sessizce düşük çıkıyor. Hedefte 0 yazılmaz, "kur bekliyor" denir |

Birincil sıra: kur → kalem → belge (toplamı bozan önce). Fatura ödemesinden ya da dilim tahsilatından doğan hareket kendi panelinden silinemez ve tutarı değiştirilemez; kaynağından geri alınır.

### 4.10 Kurum (müşteri) yaşam döngüsü

**KANIT.** Bugün tek bir "kurum durumu" alanı yoktur; durum üç kayıttan okunur: kayıt talebi (`RegistrationRequestStatus`: Yeni 0 · İncelemede 1 · Kapalı 2 · Onaylandı 3 · Reddedildi 4 · Protokol bekliyor 5 · Hesap açıldı 6; ilk beşi arasında geçiş serbest, `D/RegistrationRequests/RegistrationRequest.cs:181-184`), abonelik (§4.11) ve salt okunur ara katmanı. Askıya alma yoktur (`IsActive = true` sabit, `TenantProfileAppService.cs:102`); silme yumuşaktır ama metin "kalıcı" der. Aşağıdaki adlar D §8.7'den alınmıştır ve **HEDEF**'tir.

| Durum (**HEDEF**) | Bugün nereden türetilir | İşletmenin birincil eylemi | Kurumun (Y) birincil eylemi | İkincil | Engel |
|---|---|---|---|---|---|
| Talep | Talep: Yeni (0), İncelemede (1) | `talep.onayla-davet-et` | — (hesap yok) | `talep.incelemeye-al`, `talep.reddet`, `talep.kapat` | Reddedilmiş (4) ve kapalı (2) talepte eylem yok; yeniden açmak ayrı eylem: `talep.yeniden-ac` |
| Protokol bekliyor | Talep: Protokol bekliyor (5) | Bilgi: "Kurumda bekliyor" | `protokol.onayla` (bağlantıdan) | `talep.daveti-yenile`, `talep.daveti-iptal-et` | Bağlantı süreli |
| Etkin | Talep: Hesap açıldı (6); abonelik Etkin (1) | Yok | Yok | `abonelik.sure-uzat`, `abonelik.paket-degistir`, `kurum.olarak-goruntule`, `kurum.askiya-al` | — |
| Yenileme bekliyor | Abonelik Ek süre (2) | `lisans.odeme-onayla` (beyan varsa) | `lisans.odedim-bildir` | `abonelik.sure-uzat` | Yazma açık |
| Salt okunur | Abonelik Süresi doldu (3) | `abonelik.sure-uzat` | `lisans.odedim-bildir` | `kurum.askiya-al`, `kurum.kapat` | Kurumda yazma eylemleri gönderilmez; okuma ve dışa aktarma açık |
| Askıda | **Yok** (yeni) | `kurum.askiyi-kaldir` | Giriş kapalı | `kurum.kapat` | Paylaşım bağlantıları ve form adresleri de kapanır (soru E-07) |
| Kapatıldı | Yumuşak silme | Yok | — | `kurum.geri-ac` (saklama süresi içinde) | Veri saklama süresi sonunda silinir; süre karar ister |

### 4.11 Abonelik ve lisans faturası

**KANIT.** `SubscriptionStatus`: Etkin 1 · Ek süre 2 · Süresi doldu 3 · Yerine yenisi geldi 5 (`D/Tenants/TenantSubscriptionManager.cs`, `A/Tenants/SubscriptionExpiryProcessor.cs`). Lisans faturası `SubscriptionInvoiceStatus`: Kesildi 1 · Kısmi ödendi 2 · Ödendi 3 · İptal 4; onaylı ödemesi olan fatura iptal edilemez (`SubscriptionInvoice.cs:201-218`); kurum yalnız "Ödedim" der.

| Kayıt | Durum (değer) | Geçiş | Kimin eylemi | Ekranda |
|---|---|---|---|---|
| Abonelik | Etkin (1) | Süre bitince → Ek süre (2) | Sistem | Bitişe 30 / 7 gün kala Y'ye uyarı |
| Abonelik | Etkin (1) | Paket değişince → Yerine yenisi geldi (5) + yeni Etkin | İş: `abonelik.paket-degistir` | Eski kayıt geçmişte durur |
| Abonelik | Ek süre (2) | Ek süre bitince → Süresi doldu (3) | Sistem | Şerit: "N gün içinde salt okunur olacak" |
| Abonelik | Süresi doldu (3) | Uzatma ya da ödeme onayı → yeni Etkin (1) | İş: `abonelik.sure-uzat` | Kurum salt okunur |
| Lisans faturası | Kesildi (1), Kısmi (2) | Beyan → durum değişmez; onay → Kısmi (2) / Ödendi (3) | Y, FS: `lisans.odedim-bildir` · İş: `lisans.odeme-onayla` | Beyan edilmiş faturada kurumda "Onay bekliyor" bilgisi |
| Lisans faturası | Ödendi (3) | Onayı geri alma → Kısmi / Kesildi | İş: `lisans.odeme-onayini-geri-al` (gerekçeli) | Onaylı ödeme **silinmez** (bugün silinebiliyor, `Admin/Billing/Index.cshtml:360-430`) |
| Lisans faturası | İptal (4) | Yok | İş: `lisans.fatura-iptal-et` (ödemesi yokken) | Geri alınmaz |

---

## 5. Eylem kataloğu

Sahibi: K = kurum · D = danışman · İş = işletmen · S = sistem. "Geri alınır" sütununda eylem kodu varsa geri alma o eylemle yapılır. "Onay" = onay penceresi; "gerekçe" = metin zorunlu. † = **K-18**.

| Kod | Etiket | Kayıt türü | Sahibi | Ön koşul | Sonuç (durum değişimi) | Doğan bildirim | Geri alınır mı | Onay |
|---|---|---|---|---|---|---|---|---|
| `cagri.ilgilen` | İlgileniyorum | Çağrı → dosya | K (D kurum adına) | Çağrı Açık; kurumun dosyası yok | Dosya doğar: İlgi iletildi (0) | Danışmana "yeni ilgi" | `ilgi.geri-cek` | Hayır |
| `cagri.takip-et` | Açılınca haber ver | Çağrı | K | Çağrı Planlandı | Takip kaydı | Açılışta kuruma | Evet | Hayır |
| `ilgi.geri-cek` | İlgiyi geri çek | Dosya | K | İlgi iletildi / inceleniyor | Geri çekildi (3) | Danışmana | Hayır (yeni ilgi açılır) | Onay |
| `ilgi.incelemeye-al` | İncelemeye al | Dosya | D | İlgi iletildi | İlgi inceleniyor (1); üstlenen atanır | Kuruma "inceleniyor" | Hayır | Hayır |
| `ilgi.uygun-degil` | Uygun değil | Dosya | D | İlgi karara bağlanmamış | Uygun bulunmadı (2) | Kuruma, gerekçeyle | Hayır | Gerekçe |
| `ilgi.devret` | Başka danışmana devret | Dosya | D, İş | İlgi karara bağlanmamış | Atanan değişir | Yeni danışmana | Evet (yeniden devret) | Hayır |
| `gorusme.oner` | Görüşme saati öner | Dosya | K | İlgi karara bağlanmamış | Görüşme Bekliyor (0) | Danışmana | Evet (yeni öneri) | Hayır |
| `gorusme.yanitla` | Onayla / Başka saat iste | Dosya | D | Görüşme Bekliyor | Onaylandı (1) / Başka saat istendi (2) | Kuruma | Hayır | Hayır |
| `dosya.mesaj-yaz` | Mesaj yaz | Dosya | K, D | Dosya kapanmamış | Mesaj eklenir | Karşı tarafa | Hayır | Hayır |
| `dosya.devret` | Dosyayı devret | Dosya | D, İş | Dosya kapanmamış | Sorumlu danışman değişir | Yeni danışmana | Evet | Hayır |
| `basvuru.baslat` | Başvuruyu başlat | Dosya | D († K) | İlgi karara bağlanmamış; çağrı Açık | Hazırlanıyor (5); belge listesi doğar | Kuruma "süreç açıldı" | Hayır | Onay |
| `belge.iste` | Belge iste | İstenen belge | D | Başvuru gönderilmemiş | Kalem Bekleniyor (0) | Kuruma | `belge.kalemi-kaldir` | Hayır |
| `belge.yukle` | Belge yükle / Yükle | Belge, istenen belge | K, D | Yazma izni; istenen belgede kilit yok | Belge Taslak (1); istenen belge İncelemede (1) | İstenen belgede danışmana | `belge.sil` | Hayır |
| `belge.onayla` | Onayla | İstenen belge | D | İncelemede; kilit yok | Onaylandı (2) | Kuruma | `belge.onayi-geri-al` | Hayır |
| `belge.revizyon-iste` | Revizyon iste | İstenen belge | D | İncelemede; kilit yok | Revizyon istendi (3) | Kuruma, notla | Hayır | Not |
| `basvuru.gonderim-bildir` | Başvuruyu gönderdim | Dosya | K | Hazırlanıyor | Karar bekleniyor (6); belgeler kilitlenir | Danışmana | `basvuru.gonderimi-geri-al` (D) | Onay (eksikleri sayar) |
| `basvuru.gonderimi-geri-al` | Gönderim beyanını geri al | Dosya | D | Karar girilmemiş | Hazırlanıyor (5); kilit açılır | Kuruma | — | Gerekçe |
| `karar.gir` | Kararı gir | Dosya | K, D | Gönderim beyan edilmiş | Kabul / kısmi → 10; ret → 7 ya da 9 | Karşı tarafa; "Karar çıktı" zorunlu türdür | `karar.duzelt` | Onay |
| `karar.teyit-et` | Kararı teyit et | Dosya | D | Kararı kurum girmiş | Teyit damgası | Kuruma | Hayır | Hayır |
| `karar.duzelt` | Kararı düzelt | Dosya | D | Proje doğmamış | Karar güncellenir; aşama yeniden hesaplanır | Kuruma | — | Gerekçe |
| `itiraz.gonderim-bildir` | İtirazı gönderdim | Dosya | K, D | Ret; itiraz yok; son gün geçmemiş | İtiraz incelemede (8) | Karşı tarafa | Hayır | Onay |
| `itiraz.sonuc-isle` | İtiraz sonucunu işle | Dosya | K, D | İtiraz gönderilmiş | Kabul → 10; ret → 9 | Karşı tarafa | `karar.duzelt` | Onay |
| `sozlesme.yukle` | Sözleşmeyi yükle | Dosya | K, D | Olumlu karar; sözleşme Taslak | Dosya eklenir | Danışmana | Evet (dosya değiştirilir) | Hayır |
| `sozlesme.oneri-cikar` | Sözleşmeden öneri çıkar | Dosya | K, D | Sözleşme yüklü; yapay zekâ açık | Kalem ve görev önerileri (kaydedilmez) | — | Evet (öneriler atılır) | Hayır |
| `plan.onayla` | Planı onayla ve projeyi aç | Dosya → proje | K | Sözleşme, kalem, tarihler tam | Sözleşme Onaylandı (1); proje doğar; Yürütülüyor (11) | Danışmana ve ekibe "plan onaylandı" | **Hayır** | Onay ("geri alınamaz") |
| `rapor.ekle` | Rapor ekle | Rapor | D († K) | Proje başlamış | Rapor Planlandı (0) | Kuruma | Evet (sil; Planlandı iken) | Hayır |
| `rapor.hazirla` | Hazırlamaya başla | Rapor | K | Planlandı / Revizyon istendi | Hazırlanıyor (1) | — | Hayır | Hayır |
| `rapor.gonderim-bildir` | Raporu gönderdim | Rapor | K | Hazırlanıyor; dosya ekli | Gönderildi (2) | Danışmana | `rapor.gonderimi-geri-al` (D) | Onay |
| `rapor.sonuc-isle` | Yanıtı işle | Rapor | D († K) | Gönderildi | Onaylandı (3) / Revizyon istendi (4) | Kuruma | `rapor.onayi-geri-al` | Revizyonda not |
| `rapor.onayi-geri-al` | Onayı geri al | Rapor | D | Onaylandı; bağlı dilim Ödendi değil | Gönderildi (2) | Kuruma | — | Gerekçe |
| `dilim.talep-et` | Ödeme talebini işaretle | Dilim | K | Planlandı | Talep edildi | Danışmana | Evet | Hayır |
| `dilim.tahsil-et` | Para geldi | Dilim | K (FS), D | Bağlı raporlar Onaylandı | Kısmi / Tahsil edildi; para hareketi doğar | PS ve Y'ye "dilim tahsil edildi" | `dilim.tahsilati-geri-al` | Onay (tutar) |
| `dilim.tahsilati-geri-al` | Tahsilatı geri al | Dilim | K (FS, Y) | Tahsilat var; proje Kapalı değil | Hareket iptal; durum yeniden hesaplanır | PS'ye | — | Gerekçe |
| `dilim.itirazli-isaretle` | İtirazlı işaretle | Dilim | K (FS, Y) | Tahsil edilmemiş | İtirazlı | PS ve danışmana | `dilim.itirazi-kapat` | Gerekçe |
| `kesinti.karar-ver` | Bütçeye uygula / Fonsuz bırak | Kesinti | K (FS, Y) | Kesinti Açık (0) | Uygulandı (1) / Fonsuz (2) | PS'ye | `kesinti.karari-geri-al` (tam) | Onay |
| `dosya.kapat` | Dosyayı kapat | Dosya, proje | K (Y, PS), D | Kapatılmayı bekliyor (13) | Proje Kapalı (3); dosya Kapandı (14) | Ekibe ve danışmana | `proje.yeniden-ac` | Onay |
| `proje.olustur` | Yeni proje | Proje | K | Proje sınırı dolmamış | Proje Planlandı (0) | — | `proje.sil` | Hayır |
| `proje.baslat` | Projeyi başlat | Proje | K (Y, PS) | Planlandı | Etkin (1) | Ekibe | Hayır | Hayır |
| `proje.beklet` | Beklemeye al | Proje | K (Y, PS) | Etkin | Beklemede (2) | Ekibe | `proje.surdur` | Onay |
| `proje.surdur` | Sürdür | Proje | K (Y, PS) | Beklemede | Etkin (1) | Ekibe | `proje.beklet` | Hayır |
| `proje.kapat` | Projeyi kapat | Proje | K (Y, PS) | Etkin / Beklemede | Kapalı (3) | Ekibe; hibe projesinde danışmana | `proje.yeniden-ac` | Onay |
| `proje.yeniden-ac` | Yeniden aç | Proje | K (Y) | Kapalı | Etkin (1) | Ekibe | `proje.kapat` | Gerekçe |
| `proje.sure-uzat` | Süreyi uzat | Proje | K (Y, PS) | Kapalı değil | Bitiş tarihi ilerler; aşama yeniden hesaplanır | Ekibe ve danışmana | Evet (tarih düzeltilir) | Onay |
| `proje.uye-ekle` | Ekibe ekle | Proje | K (Y, PS) | Kişi kurumda etkin | Üyelik | Eklenen kişiye | Evet (çıkar) | Hayır |
| `proje.sil` | Projeyi sil | Proje | K (Y) | Hareket, dilim, dosya bağı yok | Çöp kutusu | — | Evet (çöp kutusu) | Onay |
| `gorev.olustur` | Yeni görev | Görev | K | Proje Kapalı değil | Yapılacak (1) | Atanana | `gorev.sil` | Hayır |
| `gorev.alt-gorev-ekle` | Alt görev ekle | Görev | K | Derinlik < 10 | Alt görev, aynı proje | Atanana | `gorev.sil` | Hayır |
| `gorev.ata` / `gorev.ustlen` | Ata / Bana ata | Görev | K | Yazma izni | Atanan değişir | Yeni atanana | Evet | Hayır |
| `gorev.baslat` | Başlat | Görev | K | Yapılacak | Sürüyor (2) | — | `gorev.durdur` | Hayır |
| `gorev.incelemeye-gonder` | İncelemeye gönder | Görev | K (atanan) | Sürüyor; inceleme gerekli | İncelemede (3) | İnceleyene | `gorev.geri-cevir` | Hayır |
| `gorev.onayla` | Onayla | Görev | K (inceleyen) | İncelemede; gönderen kendisi değil | Bitti (4) | Atanana | `gorev.yeniden-ac` | Hayır |
| `gorev.geri-cevir` | Geri çevir | Görev | K (inceleyen) | İncelemede | Sürüyor (2) | Atanana, notla | Hayır | Not |
| `gorev.bitir` | Bitir | Görev | K | Yapılacak / Sürüyor; inceleme gerekli değil | Bitti (4); tamamlanma tarihi | Oluşturana | `gorev.yeniden-ac` | Hayır |
| `gorev.yeniden-ac` | Yeniden aç | Görev | K | Bitti | Sürüyor (2); tamamlanma tarihi silinir | Atanana | `gorev.bitir` | Hayır |
| `gorev.iptal-et` | İptal et | Görev | K (oluşturan, PS, Y) | İptal değil | İptal (0); önceki durum saklanır | Atanana | `gorev.iptali-geri-al` | Gerekçe |
| `gorev.iptali-geri-al` | İptali geri al | Görev | K | İptal | Önceki durum | Atanana | — | Hayır |
| `gorev.tasi` | Başka projeye taşı | Görev | K (PS, Y) | İki projede yazma izni | Proje değişir; alt görevler birlikte; kalem bağı temizlenir | Atanana | Evet (geri taşı) | Onay |
| `gorev.sil` | Sil | Görev | K (oluşturan, PS, Y) | Alt görevi yok ya da birlikte silinir | Çöp kutusu | — | Evet (çöp kutusu) | Onay |
| `hareket.yakala` | Masraf yakala | Para hareketi | K | Yazma izni | Hareket doğar; belge ekli | — | `hareket.sil` | Hayır |
| `hareket.ekle` | Masraf / gelir ekle | Para hareketi | K | Proje Kapalı değil | Hareket doğar | Eşik aşılırsa "bütçe kullanımı" | `hareket.sil` | Hayır |
| `hareket.belge-ekle` | Belge ekle | Para hareketi | K | Belge yok | Belge işareti tamam | — | Evet (belge kaldırılır) | Hayır |
| `hareket.kalem-sec` | Bütçe kalemi seç | Para hareketi | K (FS, PS, Y) | Proje kalemli | Kalem işareti tamam | Kalem aşılırsa "bütçe aşıldı" | Evet | Hayır |
| `hareket.kur-gir` | Kuru gir | Para hareketi | K (FS, Y) | Kur damgası yok | Proje para birimindeki tutar hesaplanır | — | Evet | Hayır |
| `hareket.sil` | Sil | Para hareketi | K (FS, Y) | Ödeme ya da tahsilattan doğmamış; proje Kapalı değil | Çöp kutusu | — | Evet (çöp kutusu) | Onay |
| `fatura.olustur` | Fatura oluştur | Fatura | K (FS, Y) | Finans yazma izni | Taslak (0) | — | `fatura.iptal-et` | Hayır |
| `fatura.odeme-isle` | Ödeme işle | Fatura | K (FS, Y) | İptal değil; kalan > 0 | Kısmi (1) / Ödendi (2); para hareketi doğar | PS'ye | `odeme.geri-al` | Hayır |
| `odeme.geri-al` | Ödemeyi geri al | Ödeme | K (FS, Y) | Ödeme var; proje Kapalı değil | Ödeme iptal; fatura durumu yeniden hesaplanır | PS'ye | Hayır (yeniden işlenir) | Gerekçe |
| `fatura.iptal-et` | Faturayı iptal et | Fatura | K (FS, Y) | Ödemesi yok | İptal (3) | PS'ye | **Hayır** | Gerekçe |
| `butce.revizyon-baslat` | Bütçe revizyonu başlat | Bütçe revizyonu | K (PS, FS) | Açık revizyon yok; proje Kapalı değil | Taslak | — | Evet (sil) | Hayır |
| `butce.revizyon-onaya-gonder` | Onaya gönder | Bütçe revizyonu | K (PS, FS) | Taslak; gerekçe dolu | Onay bekliyor | Y'ye | `butce.revizyon-geri-cek` | Hayır |
| `butce.revizyon-onayla` | Revizyonu onayla | Bütçe revizyonu | K (Y) | Onay bekliyor | Onaylandı; kalemler güncellenir | PS, FS ve danışmana | **Hayır** (yeni revizyon) | Onay |
| `butce.revizyon-reddet` | Reddet | Bütçe revizyonu | K (Y) | Onay bekliyor | Reddedildi | Gönderene | Hayır | Gerekçe |
| `belge.surum-yukle` | Yeni sürüm yükle | Belge | K | Yazma izni | Sürüm artar | — | Evet (sürüm silinir) | Hayır |
| `belge.kesinlestir` | Kesinleştir | Belge | K (Y, PS) | Taslak (1) | Kesin (2) | — | Evet | Hayır |
| `belge.paylas` | Paylaşım bağlantısı oluştur | Belge, paket | K (Y, PS) | Paylaşım izni | Süreli bağlantı | — | `paylasim.iptal-et` | Hayır |
| `paylasim.iptal-et` | Bağlantıyı iptal et | Paylaşım | K (Y, PS) | Bağlantı etkin | İptal | — | Hayır (yenisi üretilir) | Onay |
| `belge.sil` / `belge.geri-yukle` | Sil / Geri yükle | Belge | K | Onaylı istenen belgeyi ya da hareketi karşılamıyor | Çöp kutusu / eski klasör | — | Evet | Onay |
| `paket.uret` | Teslim paketini üret | Teslim paketi | K (Y, PS) | Ön denetim temiz | Taslak (1) → Üretildi (2) | — | Evet (yeniden üret) | Hayır |
| `paket.gonderildi-isaretle` | Gönderildi işaretle | Teslim paketi | K (Y, PS) | Üretildi | Gönderildi (3); içerik kilitlenir | — | Hayır | Onay |
| `talep.gonder` | Talep gönder | Kayıt talebi | Konuk | — | Yeni (0) | İşletmene | Hayır | Hayır |
| `talep.onayla-davet-et` | Onayla ve davet et | Kayıt talebi | İş | Yeni / İncelemede | Protokol bekliyor (5); davet e-postası | Talep sahibine e-posta | `talep.daveti-iptal-et` | Onay |
| `talep.reddet` | Reddet | Kayıt talebi | İş | Yeni / İncelemede | Reddedildi (4) | Talep sahibine e-posta | `talep.yeniden-ac` | Gerekçe |
| `protokol.onayla` | Protokolü onayla ve hesabı aç | Kayıt talebi → kurum | Konuk (davetli) | Protokol bekliyor; bağlantı geçerli | Hesap açıldı (6); kurum ve yönetici doğar | İşletmene | **Hayır** | Onay (metin okunur) |
| `uye.davet-et` | Kişi davet et | Kullanıcı | K (Y) | Kullanıcı sınırı dolmamış | Davet bekliyor | Davetliye e-posta | Evet (davet iptal) | Hayır |
| `uye.daveti-kabul-et` | Parolanı belirle ve katıl | Kullanıcı | Konuk (davetli) | Davet geçerli | Kullanıcı etkin | Y'ye | Hayır | Hayır |
| `uye.rol-degistir` | Rolü değiştir | Kullanıcı | K (Y) | En az bir Yönetici kalır | Rol değişir | İlgili kişiye | Evet | Onay |
| `uye.cikar` | Kurumdan çıkar | Kullanıcı | K (Y) | Son Yönetici değil; kendisi değil | Kullanıcı pasif; işleri sahipsiz listesine | — | Evet (yeniden etkinleştir) | Onay |
| `lisans.odedim-bildir` | Ödedim | Lisans faturası | K (Y, FS) | Fatura açık | Ödeme beyanı; durum değişmez | İşletmene | Evet (beyan geri çekilir) | Hayır |
| `lisans.odeme-onayla` | Ödemeyi onayla | Lisans faturası | İş | Beyan ya da dekont var | Kısmi (2) / Ödendi (3); gerekirse abonelik uzar | Y'ye | `lisans.odeme-onayini-geri-al` | Onay |
| `lisans.fatura-iptal-et` | Faturayı iptal et | Lisans faturası | İş | Onaylı ödemesi yok | İptal (4) | Y'ye | **Hayır** | Gerekçe |
| `abonelik.sure-uzat` | Süreyi uzat | Abonelik | İş | Kurum Kapatıldı değil | Bitiş ilerler; Süresi doldu ise yeni Etkin (1) | Y'ye | Evet (tarih düzeltilir) | Onay |
| `abonelik.paket-degistir` | Paketi değiştir | Abonelik | İş | Kurum etkin | Eski: Yerine yenisi geldi (5); yeni Etkin (1) | Y'ye | Evet (yeniden değiştir) | Onay (sınır etkisini söyler) |
| `kurum.olarak-goruntule` | Kurum olarak görüntüle | Kurum | D, İş | Hedef etkin; kurum kapalı değil | Süreli oturum | — (iz kaydı; kurum Y'si kayıtları görür) | Evet (çık) | Gerekçe |
| `kurum.askiya-al` / `kurum.askiyi-kaldir` | Askıya al / Askıyı kaldır | Kurum | İş | Etkin ya da salt okunur / Askıda | Askıda / önceki durum | Y'ye e-posta | Evet | Gerekçe |
| `kurum.kapat` | Kurumu kapat | Kurum | İş | Açık lisans faturası yok ya da iptal | Kapatıldı; saklama süresi başlar | Y'ye e-posta | `kurum.geri-ac` (süre içinde) | Onay (kurum adı yazdırılır) |
| `cagri.yayinla` | Yayınla | Çağrı | D, İş | Zorunlu alanlar; son tarih gelecekte | Açık (1) / Planlandı (0) | — (öneri ayrı eylemdir) | Evet (taslağa al; ilgi yoksa) | Hayır |
| `cagri.oner` | Kurumlara öner | Çağrı | D | Çağrı Açık | Değişmez | Seçilen kurumların hibe izinli kullanıcılarına | Hayır | Onay (alıcı sayısı) |
| `cagri.kapat` | Çağrıyı kapat | Çağrı | D, İş, S | Çağrı Açık | Kapandı (2); bekleyen ilgiler Kaçırıldı (4) | İlgisi olan kurumlara | **Hayır** | Onay (etkilenen kurum sayısı) |

---

## 6. "Sıra kimde" kuralları

**KANIT.** Bugün `PendingParty` başvuru kaydında elle değiştirilen bir alandır; `MoveToStep` ve `AdvanceStage` kapısızdır (`D/Grants/GrantApplication.cs:146-176`). Yeni kural (`ResolveAll`) tarafı ayrıntıdan türetir ama eski kural (`Resolve`) hâlâ `PendingParty` okur; iki ekran farklı yanıt verebilir. "Ortak" (iki tarafta) değeri kimseyi sorumlu kılmaz.

**HEDEF.** "Sıra kimde" saklanmaz; aşağıdaki sırayla ilk tutan satırdan türetilir. Sıra her zaman **tek** taraftadır. "Bekleme süresi" sıranın o tarafa geçtiği olgunun tarihinden sayılır.

| # | Olgu (ilk tutan kazanır) | Sıra | Birincil eylem | Bekleme başlangıcı |
|---|---|---|---|---|
| 1 | Dosya Uygun bulunmadı, Geri çekildi, Kaçırıldı, Reddedildi ya da Kapandı | Kimsede | — | — |
| 2 | İlgi iletildi ya da inceleniyor; kurumun cevaplanmamış görüşme önerisi var | Danışman | `gorusme.yanitla` | Öneri tarihi |
| 3 | İlgi iletildi ya da inceleniyor | Danışman | `ilgi.incelemeye-al` / `basvuru.baslat` | İlgi tarihi |
| 4 | Hazırlanıyor; İncelemede belge var | Danışman | `belge.onayla` | En eski yükleme |
| 5 | Hazırlanıyor; kurumun Bekleniyor ya da Revizyon istendi belgesi var | Kurum | `belge.yukle` | Kalemin istenme ya da revizyon tarihi |
| 6 | Hazırlanıyor; yalnız danışmanın belgesi eksik | Danışman | `belge.yukle` | Kalemin istenme tarihi |
| 7 | Hazırlanıyor; eksik yok | Kurum | `basvuru.gonderim-bildir` | Son belgenin onay tarihi |
| 8 | Karar bekleniyor ya da İtiraz incelemede | Fon kurumu | — (`karar.gir` / `itiraz.sonuc-isle` ikincil) | Gönderim / itiraz tarihi |
| 9 | Reddedildi, itiraz edilebilir | Kurum | `itiraz.gonderim-bildir` | Karar tarihi |
| 10 | Sözleşme bekleniyor | Kurum | `sozlesme.yukle` → `plan.onayla` | Karar tarihi |
| 11 | Proje açık; Gönderildi durumunda rapor var ve başka onaysız rapor kurumda beklemiyor | Fon kurumu | — | Gönderim tarihi |
| 12 | Proje açık; Planlandı, Hazırlanıyor ya da Revizyon istendi rapor var | Kurum | `rapor.hazirla` / `rapor.gonderim-bildir` | Rapor son gününden 30 gün önce (hatırlatma eşiği) ya da revizyon tarihi |
| 13 | Proje açık; onaylı rapora bağlı tahsil edilmemiş dilim var | Kurum (FS) | `dilim.tahsil-et` | Rapor onay tarihi |
| 14 | Kapatılmayı bekliyor | Kurum | `dosya.kapat` | Son rapor onay tarihi |
| 15 | Hiçbiri | Kimsede | — | — |

Aynı anda iki taraf da iş yapabiliyorsa (ör. satır 4 ve 5 birlikte tutuyor) başlıktaki rozet ilk tutan satırı gösterir; diğer tarafın işi yine kendi `eylemler` listesinde birincil olarak gelir. Yani rozet **dosyanın** darboğazını, birincil eylem **kullanıcının** işini söyler (soru E-03). † K-18 "hayır" çıkarsa 7, 12 ve 13 danışmana geçmez; yalnız eylemin sahibi listesinden kurum düşer.

Görev, belge ve para hareketinde aynı fikir daha yalındır: görevde sıra atanandadır, İncelemede iken inceleyendedir; istenen belgede §4.4; lisans faturasında beyan yoksa kurumda, beyan varsa işletmendedir.

---

## 7. Bildirim → eylem eşlemesi

**KANIT.** 70 bildirim türü 8 kategoride tanımlıdır (`DS/Notifications/NotificationTypeRegistry.cs`; kategoriler `NotificationCategory`: Görevler 1 · Projeler 2 · Belgeler 3 · Hibeler 4 · Yapay zekâ 5 · Geri bildirim 6 · Sistem 7 · Finans 8). Bildirimin adresi veritabanında **saklanmaz**: her gösterimde `BuildDeepLink(tür, kayıt kimliği)` ile üretilir (:401-410). Hibe tarafında 28 tetikleyici vardır (`DS/Grants/GrantNotificationTriggerRegistry.cs:16-45`).

Taşıma açısından bunun anlamı: eski bildirimleri yeni adrese taşımak için **satır güncellemek gerekmez**; tür → adres tablosu değişince bütün geçmiş bildirimler yeni ekrana gider. Korunması gereken yalnız `Type` ve `EntityId`'dir. İki istisna: (1) gönderilmiş anlık bildirim yükü göreli `url` taşır (`A/Notifications/WebPushPayload.cs`, ömrü 1–3 gün) — §9'daki yönlendirmeler bunu karşılar; (2) e-postalarda bugün kayda bağlantı yoktur, hedefte e-posta da aynı tablodan `?eylem=` adresi alır.

| Kategori | Örnek türler (bugünkü adresi) | Açılan kayıt (**HEDEF**) | Vurgulanan eylem |
|---|---|---|---|
| Görevler (1) | Görev atandı (`/Tasks/Detail/{id}`) · son tarih yaklaşıyor | K-09 | `gorev.baslat`; İncelemede ise inceleyene `gorev.onayla` |
| Projeler (2) | Proje bitiyor (`/Projects/ProjectDetails/{id}`) · gösterge geride (`?view=indicators`) | K-07 › Özet · K-07 › Rapor | `proje.sure-uzat` ya da `dosya.kapat` · yok (bilgi) |
| Belgeler (3) | Belge süresi doluyor (`/Documents?folder={id}`, `/Documents`) | K-14; kimlik klasörse K-13 `?klasor=` | `belge.surum-yukle` |
| Hibeler (4) · ilgi | Yeni ilgi, görüşme önerisi (`/Grants/Requests`) · ilgi yanıtlandı, çağrı kapandı (`/Grants/MyApplications`) · ilgi mesajı (`/Grants/File?interestId=`) | Danışmana O-01 → K-05 · kuruma K-05 › Özet | `ilgi.incelemeye-al`, `gorusme.yanitla` · yok |
| Hibeler (4) · belge | Belge istendi, onaylandı, revizyon istendi (`/Grants/Documents?id=`) | K-05 › Belgeler, satır vurgulu | `belge.yukle` (kurum) · `belge.onayla` (danışman) |
| Hibeler (4) · başvuru ve karar | Aşama değişti, son gün yaklaşıyor, devredildi (`/Grants/Wizard?id=`) · gönderildi (`/Grants/DetailHost?id=`) · karar çıktı (zorunlu, kritik), karar girildi, itiraz sonuçlandı (`/Grants/Appeal?id=`) | K-05 › Başvuru ve karar | `basvuru.gonderim-bildir` · `karar.teyit-et` · ret ise `itiraz.gonderim-bildir`, kabul ise `sozlesme.yukle` |
| Hibeler (4) · proje ve rapor | Plan onaylandı (`/Grants/File?id=&section=ProjePlani`) · projeye dönüştü (`/Projects/ProjectDetails/{id}`) · rapor tarihi yaklaşıyor (`/Grants/Implementation?id=`) | K-05 › Proje planı · K-07 › Özet · K-05 › Raporlar | yok · `proje.uye-ekle` · `rapor.hazirla` / `rapor.gonderim-bildir` |
| Hibeler (4) · katalog | Çağrı yayınlandı (`/Grants/Detail?id=`) · önerilen çağrı, yönetici özeti (`/Grants`) · tarama özeti (`/Grants/Sources`) · kurum verisi eskidi (`/CompanyProfile/Data`) | K-03 · K-02 · O-04 `?durum=taslak` · K-18 | `cagri.ilgilen` · yok · `cagri.yayinla` · `kurum.belgeden-doldur` |
| Yapay zekâ (5) | Görev taslakları hazır (`/Tasks?drafts={id}`) · taslak üretilemedi (adresi yok) · değerlendirme (`/AiCenter/Evaluations`) | K-08 `?taslaklar=` · K-16'da kalır, "Yeniden dene" · K-23 | Taslakları incele · `sozlesme.oneri-cikar` yeniden · yok |
| Geri bildirim (6) | Geri bildirim yanıtlandı (`/Feedback`, `/Admin/Feedback?open=`) | Kurumda K-16 içi panel · işletimde O-08 | yok |
| Sistem (7) | Abonelik bitiyor, paket düştü, deneme bitti (`/Subscription`) · kayıt talebi geldi (`/Admin/RegistrationRequests?Status=New`) | K-20 (Y); diğer rollere gönderilmez · O-02 `?durum=talep` | `lisans.odedim-bildir` · `talep.onayla-davet-et` |
| Finans (8) | Revizyon uygulandı, bütçe eşiği, bütçe aşıldı (kritik), dilim tahsil edildi, dilim gecikti, kesinti eklendi, dilim itirazlı (hepsi `/Finance?projectId=`) · fatura vadesi geçti (`/Invoices?invoiceId=`) | K-07 › Finans, ilgili bölüm · K-11 fatura paneli | `butce.revizyon-onayla` (Y) · `dilim.tahsil-et` · `kesinti.karar-ver` · `fatura.odeme-isle` |

Kurallar: (a) bildirim kaydı açar, eylemi **kendisi yapmaz**; (b) eylem artık geçerli değilse kayıt açılır ve "Bu iş tamamlanmış" denir; (c) alıcı, eylemin sahibi olan ve kaydı görebilen kullanıcılardır — "önerilen çağrı" bugün izin süzgeci olmadan bütün etkin kullanıcılara gidiyor (`GrantHostDispatchAppService.cs:312`); (d) alıcının kaydı göremediği bildirim hiç üretilmez (G-8).

---

## 8. Bugünkü bağlamsal eylemlerle fark

| # | Bugün (**KANIT**) | Sorun | Hedef | Öncelik |
|---|---|---|---|---|
| 1 | Dosya başlığındaki "Sıradaki iş" düz metindir (`W/GrantFileHeader.js`, `nextRow`) | Kullanıcı işi nerede yapacağını arar | Tek birincil düğme; `hedef` işin yerine götürür | P1 |
| 2 | Başvuru gönderimi iki yoldan yapılır: sihirbaz `SubmitAsync` ve `DeclareSubmission` | İki kapı, iki farklı sonuç | Tek `basvuru.gonderim-bildir` | P1 |
| 3 | "İlerlet" düğmesi gizli ama `AdvanceStageAsync` ucu açık (`A/Grants/GrantApplicationHostAppService.cs:87`) | Aşama elle, kuralsız ilerletilebilir | Aşama yalnız olgulardan hesaplanır; uç kalkar | P0 |
| 4 | Başvuruyu yalnız danışman başlatır (`GrantInterestHostAppService.cs:177`) | Kurum bekler; ürün yönü asgari danışman | † K-18: kurum da başlatır | P1 |
| 5 | Kabulden sonra "Bugün" ekranı susar; kapalı proje "yürütülüyor" görünür; aşama şeridi takılır | Kullanıcı sıradaki adımı göremez | §4.1 satır 10–14; Ana Sayfa aynı kuraldan beslenir | P0 |
| 6 | Kapatılmayı bekleyen dosyada kapatma düğmesi yok | Dosya sonsuza dek açık kalır | `dosya.kapat`; kendiliğinden kapanma yok | P1 |
| 7 | Rapor durumu her durumdan her duruma geçer; kurum raporu gönderemez; raporda dosya yok | Ödeme kapısı dolanılabilir; kurum işini beyan edemez | §4.5 matrisi; `rapor.gonderim-bildir` kurumda; rapora dosya alanı | P0 |
| 8 | Aynı hibe ödemesi üç yerden girilir (hibe dilimi, proje dilimi, gelir) | Çift tahsilat | Tek dilim, tek `dilim.tahsil-et` | P0 |
| 9 | Kapalı projede bütün düğmeler çizilir (`ProjectDetails.cshtml:156-158`); bütçe, dilim, kur yazılabilir | Kapalı kayıt değişir | G-9: yazma eylemleri gönderilmez | P0 |
| 10 | Projede "Başlat", "Kapat", "Süre uzat", "Yeniden aç" düğmeleri yok; durum serbest bir seçim kutusu | Geçiş anlamı kaybolur | §4.2 eylemleri | P1 |
| 11 | Görevde "Onayla / Geri çevir" yok; "Testte" bir onay değil; istemci proje durumuna bakmaz (`taskPermissions.js`) | Düğme görünür, sunucu reddeder | §4.3; yetki yalnız sunucuda | P1 |
| 12 | Görev taşımada alt görevler eski projede kalır, bütçe kalemi bağı bayatlar (rapor 02 H1–H3) | Bozuk bağ | `gorev.tasi` tek kapı | P1 |
| 13 | Ödeme penceresi kalan yerine tam tutarı önerir (`PaymentModal.cshtml.cs:63`) | Fazla ödeme girilir | Varsayılan kalan tutar | P1 |
| 14 | Ödemesi olan faturada "İptal Et" görünür (`P/Invoices/index.js`) | Düğme hata verir | Pasif + neden: "Önce ödemeyi geri alın" | P2 |
| 15 | Tahsil edilmiş dilim silinebilir (`ProjectBudgetAppService.cs:636`); kalem silme faturaya bakmaz | Para izi kaybolur | Silme pasif; `dilim.tahsilati-geri-al` | P0 |
| 16 | "Kararı geri al" kesintide yarım çalışır | Bütçe tutarsız kalır | Tam geri alma | P1 |
| 17 | Masraf yakalama bitince `/Dashboard`'a döner (`ExpenseCaptureFlow.jsx:135`); defter satırı listeye gider | Bağlam kaybolur | Gelinen yere dönüş; satır K-12'yi açar | P2 |
| 18 | Takvim öğesi kayda değil listeye gider (`CalendarFeedProvider:266`) | İki tık fazla | Öğe kaydı açar | P2 |
| 19 | Tek belge paylaşım bağlantısı üretilir ama açılmaz; alıcı son sürümü indirir | Bozuk özellik; yanlış sürüm | `belge.paylas` paylaşılan sürümü verir | P1 |
| 20 | Teslim paketinde "Gönderildi" işareti ve klasör yeniden adlandırma yok; Muhasebe rolü belge bilgisini düzenleyemez | Yarım akış | `paket.gonderildi-isaretle`; FS belge yazar | P2 |
| 21 | Kurumlar listesinde her satırda aynı 9 eylem (`Index.js:26-117`); abonelik yokken "Süreyi Uzat" hata verir | Duruma uymayan düğme | §4.10: duruma göre eylem | P1 |
| 22 | Reddedilmiş ve kapanmış talepte "Onayla ve davet et" görünür; talep durumları arasında geçiş serbest | Yanlışlıkla davet | Eylem yalnız Yeni ve İncelemede'de | P1 |
| 23 | Onaylı lisans ödemesi silinebilir (`Admin/Billing/Index.cshtml:360-430`) | Para izi kaybolur | `lisans.odeme-onayini-geri-al` (gerekçeli) | P0 |
| 24 | Kullanıcı daveti yok; yönetici parola yazar | Parola paylaşımı | `uye.davet-et` | P1 |
| 25 | Bürünmede gerekçe ve süre yok | Denetlenemez erişim | `kurum.olarak-goruntule`: gerekçeli, süreli, kayıtlı | P0 |
| 26 | Kilitli menü Paketim'e götürür; sayfa yönetici dışına erişim reddi verir | Çıkmaz sokak | G-7: role göre metin | P2 |
| 27 | Proje Sorumlusu masraf giremez; Muhasebe rolünde hibe izni yok (rapor 03) | Dilimi tahsil edecek kişi dosyayı göremez | D §6 rol tablosu; `dilim.tahsil-et` FS'de | P1 |

---

## 9. Eski adres → yeni adres

Tam liste EK-A_SAYFA_ENVANTERI.md'dedir; aşağıdaki özet bildirimlerin ve yer imlerinin en çok taşıdığı adreslerdir. **Kayıt kimlikleri değişmez**: yönlendirme yalnız yolu çevirir, kimliği aynen taşır. Tek kimlik eşlemesi ilgi → dosyadır (G-13).

| Eski adres | Yeni adres | Not |
|---|---|---|
| `/`, `/Makro`, `/Dashboard` | `/` (K-01); danışmanda `/isletim` | — |
| `/Grants` | `/hibe/kesfet` | — |
| `/Grants/Detail?id=` | `/hibe/cagri/{id}` | — |
| `/Grants/MyApplications` | `/hibe/dosyalar` | — |
| `/Grants/File?id=&section=` | `/hibe/dosyalar/{id}?sekme=` | Bölüm eşlemesi: Ozet → `ozet`; FikirVeGorusme, BasvuruKaydi, Karar → `basvuru`; Belgeler → `belgeler`; ProjePlani → `plan`; Raporlar → `raporlar` |
| `/Grants/File?interestId=` | `/hibe/dosyalar/{id}` | İlgi kimliğinden dosya bulunur; yalnız kullanıcının kurumunda |
| `/Grants/Wizard?id=`, `/Grants/Appeal?id=` | `/hibe/dosyalar/{id}?sekme=basvuru` | Başvuru kimliği dosyayı bulur |
| `/Grants/Documents?id=` | `/hibe/dosyalar/{id}?sekme=belgeler` | — |
| `/Grants/Implementation?id=` | `/hibe/dosyalar/{id}?sekme=raporlar` | — |
| `/Grants/DetailHost?id=`, `/Grants/Requests` | `/hibe/dosyalar/{id}` (danışman şeridiyle) · `/isletim` | — |
| `/Grants/Sources` | `/isletim/katalog/kaynaklar` | — |
| `/Projects/ProjectDetails/{id}` | `/projeler/{id}` | `?view=indicators` → `?sekme=rapor` |
| `/Tasks`, `/Tasks/Detail/{id}`, `/Tasks?drafts=` | `/gorevler`, `/gorevler/{id}`, `/gorevler?taslaklar=` | — |
| `/Finance?projectId=` | `/projeler/{id}?sekme=finans` | Proje kimliği yoksa `/finans` |
| `/Invoices?invoiceId=` | `/finans?sekme=tahsilatlar&fatura={id}` | — |
| `/Documents`, `/Documents?folder=` | `/belgeler`, `/belgeler?klasor=` | — |
| `/CompanyProfile/Data` | `/ayarlar/kurum` | — |
| `/Subscription` | `/ayarlar/paket` | — |
| `/Admin/RegistrationRequests` | `/isletim/kurumlar?durum=talep` | — |
| `/Admin/Billing` | `/isletim/faturalama` | — |
| `/AiCenter/Evaluations` | `/ayarlar/yapay-zeka`; danışmanda `/isletim/yapay-zeka` | — |

Değişmeyen adresler (dışarıda dolaşıyor, yönlendirme değil **aynen** yaşar): `/Hibeler`, `/Hibeler/{id}`, `/Hibeler/Randevu`, `/Share/{token}`, `/Paylasim/{token}`, `/f/{slug}`, `/ical/u/{token}.ics`, `/Account/Protokol`, `/Account/ResetPassword`, `/Calendars/Callback`, `/aydinlatma-metni`, `/gizlilik-politikasi`, `/sw.js`.

---

## 10. Açık kararlar

### 10.1 Karar sicilindeki kararların bu belgedeki etkisi

| Karar | Konu | Bu belgede neyi değiştirir | Öneri |
|---|---|---|---|
| **K-16** | Proje bazlı görünürlük | K-06, K-07, K-08, K-17 "geçiş koşulu"; G-8 yanıtı üyesi olunmayan projede de 404 olur; Ko rolünün eylemleri | Kurum ayarı, varsayılan kapalı (README) |
| **K-17** | Görev geçiş kuralı ve "İncelemede" | §4.3 matrisi; `gorev.incelemeye-gonder`, `gorev.onayla`, `gorev.geri-cevir` | Basit matris; inceleme görev bazında isteğe bağlı |
| **K-18** | Kurum danışmansız ilerleyebilir mi | † işaretli her hücre: `basvuru.baslat`, `rapor.ekle`, `rapor.sonuc-isle`; §6 satır 7, 12, 13 | Evet: başlatma, belge, rapor taslağı kurumda; belge onayı danışmanda |
| **K-19** | Temel pakette hibe | K-02 ve K-03'te `cagri.ilgilen` pasif + "Paketi gör" | Keşif açık, dosya açma paketle |
| **K-20** | Gerçekleşme esası | K-07 › Finans ve §4.9: kalem gerçekleşmesine ödenen mi, tahakkuk eden mi girer | Proje ayarı; varsayılan ödeme |

### 10.2 Bilgi mimarisi belgesiyle (D) ayrışan ya da onda eksik kalan noktalar

| # | Nokta | Durum |
|---|---|---|
| 1 | D §8.7 bütçe revizyonunu "bugünkü değerler korunur" altında dört durumla sayar; kodda durum alanı **yoktur** (§4.7) | Çelişki: dört durum yeni alandır |
| 2 | D §8.7 dilimi üç durumla sayar (hibe dilimi); proje dilimindeki Kısmi tahsil ve İtirazlı yer almaz (§4.6) | Eksik |
| 3 | D §8.7'de fatura ve ödeme, para hareketi, abonelik, lisans faturası, kayıt talebi yoktur | Eksik; §4.8–§4.11 ekledi |
| 4 | D kurum yaşam döngüsünde "Yenileme bekliyor" der; rapor 05 "Deneme" ve "Ek süre" önerir; bugün "Askıda" yoktur, "Deneme" kaynağı kodda "kullanılmıyor" notludur | Ad birliği gerekli |
| 5 | D §8.2 `sahibi` alanının değerlerini saymaz; bu belge dört değer önerdi ve "Ortak"ı kaldırdı | Eksik |
| 6 | D §8.2'de onay ve geri alınabilirlik alanı yok; düğme davranışı için gerekli | Eksik (E-09) |
| 7 | D görev durum adlarını "İncelemede · Bitti" yazar; bugünkü ekran metni "Testte · Tamamlandı" | Ad değişikliği sürüm notu ister |
| 8 | D'de fatura değeri 1'in adı yok; kod adı "Gönderildi", gerçek anlamı kısmi ödeme | Ekran adı "Kısmi ödendi" önerildi |

### 10.3 Bu belgede doğan sorular

| # | Soru | Seçenekler | Öneri |
|---|---|---|---|
| E-01 | Hibe dilimi ile proje dilimi tek kayıt olunca durum kümesi ne olur? | (a) beş birleşik durum (§4.6) · (b) üç durum + "itirazlı" işareti | (a) |
| E-02 | Bütçe revizyonu onay adımı taşısın mı? | (a) dört durum (§4.7) · (b) bugünkü gibi tek adım | (a); küçük kurumda Y kendi revizyonunu onaylayabilir |
| E-03 | İki taraf aynı anda iş yapabiliyorsa rozet kimi gösterir? | (a) ilk tutan kural (§6) · (b) "İki tarafta" | (a) |
| E-04 | Geri çekilen ya da uygun bulunmayan ilgiden sonra aynı çağrıya yeniden ilgi açılabilir mi? | (a) evet, yeni dosya · (b) evet, eski dosya canlanır · (c) hayır | (a); bugünkü davranış DOĞRULANMADI |
| E-05 | Yeni proje Planlandı mı Etkin mi doğar; Planlandı projede para hareketi girilir mi? | (a) elle açılan Planlandı, plandan doğan Etkin · (b) hepsi Etkin (bugün) | (a) |
| E-06 | Açık alt görevi olan görev bitirilebilir mi? | (a) uyarır, izin verir · (b) engeller | (a) |
| E-07 | Askıdaki kurumun herkese açık paylaşım ve form adresleri kapanır mı? | (a) kapanır · (b) açık kalır | (a) |
| E-08 | Geliş bağlamı nerede tutulur? | (a) tarayıcı geçmişi durumu · (b) adres parametresi | (a) |
| E-09 | `eylemler` sözleşmesine `onay` ve `geriAlinir` alanları eklensin mi? | (a) eklenir · (b) istemci katalogdan okur | (a); D §8.2 güncellenir |
| E-10 | `plan.onayla` kimde: kurum mu, danışman mı? | (a) kurum (bugünkü yön) · (b) danışman onayı da gerekir | (a); K-18 ile birlikte karara bağlanmalı |
| E-11 | Rapor onayını ve gönderim beyanını geri alma yalnız danışmanda mı? | (a) yalnız danışman · (b) Y de | (a) |
| E-12 | Kapatılan kurumun verisi ne kadar saklanır, `kurum.geri-ac` süresi ne? | Süre hukuk görüşü ister | Karar bekliyor |

### 10.4 Doğrulanamayan adlar

| Ad | Neden |
|---|---|
| "Bana ata" (`gorev.ustlen`) | Bugünkü karşılığı rapor 02'de DOĞRULANMADI |
| `cagri.takip-et` ("Açılınca haber ver") | Bugünkü karşılığı aranmadı; yeni öneri sayılmalı |
| Karar teyidi durum adları | Bugün faaliyet kaydından türetiliyor (`GrantDecisionReview.From`); durum adları okunmadı |
| Form yanıtı durumlarının sayısal değerleri (Bekliyor · İncelemede · İncelendi) | Yalnız rapor 04'ten alındı |
| Belge "Süresi doldu (4)" ve teslim paketi "Gönderildi (3)" | Değer tanımlı ama bugün hiç atanmıyor; hedefte kullanılacağı varsayıldı |
| Kurum yaşam döngüsü adları | Tamamı HEDEF; bugün tek bir alan yok |
| "Deneme" aboneliği | Rapor 05 deneme akışını anlatır; `SubscriptionSource.Trial` yorumu "bugün kullanılmıyor" der |

