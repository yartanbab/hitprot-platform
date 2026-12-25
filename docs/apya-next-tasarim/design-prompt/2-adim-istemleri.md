# 2 · Adım istemleri T0–T7

> Her bloğu ayrı ileti olarak yapıştırın. Sıra ve bağımlılık: [0-kullanim-ve-plan.md](0-kullanim-ve-plan.md) §3. Devamı: [3-adim-istemleri-devam.md](3-adim-istemleri-devam.md).
> Göndermeler: **F** = SCREEN_DESIGN_SPEC.md · **D** = NEW_INFORMATION_ARCHITECTURE.md · **E** = NAVIGATION_AND_ACTION_MAP.md.

## T0 · Tasarım sistemi

````text
ADIM T0 — Tasarım sistemi. Henüz ekran çizme; yalnız temel ve bileşenler.

A. TEMEL SAYFASI
1. Renk: #123B63'ten türetilmiş birincil ton merdiveni (50–900), her tonun açık ve koyu zemindeki karşıtlık oranıyla. Durum renkleri (olumlu, olumsuz, uyarı, kritik) 50/100/500/600/700. Nötr merdiven İKİ SEÇENEK yan yana: (a) soğuk gri, tokens.css'teki değerler; (b) sıcak gri, marka paketindeki değerler. Aynı örnek kartı, tabloyu ve formu iki seçenekle göster; ben seçeceğim.
2. Yüzeyler: uygulama zemini, taban, kart, gömük, üzerine gelme, yükseltilmiş, örtü — açık ve koyu.
3. Yazı: Figtree ölçeği (yoğun yüzey ve içerik ölçekleri), ağırlıklar, tabular-nums örneği; JetBrains Mono örneği ("GRV-128").
4. Boşluk, köşe, gölge (yükseklik düzeyleri), hareket süreleri.
5. Yoğunluk: aynı tablo sıkı 36 / orta 44 / rahat 56 px satırla.
6. Marka işareti: yatay kilit, yalnız işaret, mikro; "düşünüyor" yüklenme hali; öneri rozeti (14 px).
7. Simge dili: tek çizgi kalınlığında, dolgusuz bir set seç ve adını yaz. Robot, değnek, ışıltı yok.

B. TEMEL DENETİMLER (her biri: varsayılan, üzerine gelme, odak, basılı, pasif, yükleniyor, hatalı)
Düğme (birincil, ikincil, sessiz, tehlikeli; 32/36/44 px) · bağlantı · metin girişi · çok satırlı giriş · seçim kutusu · onay kutusu · radyo · anahtar · çip (süzgeç, etiket) · rozet (durum; her zaman metinli) · avatar · araç ipucu · açılır menü · ilerleme çubuğu · iskelet.

C. 23 ORTAK BİLEŞEN (her biri tek tanım; yanında "ne zaman kullanılmaz" notu)
1. SayfaBasligi — liste ve rapor sayfası başlığı: ad, kısa açıklama, "+ Yeni".
2. KayitBasligi — ekmek kırıntısı (yalnız derin sayfada) · kayıt adı ve tür etiketi · tek durum rozeti · aşama şeridi yuvası · en çok BİR birincil düğme · "Sıra: …" satırı · en çok 4 ilgili kayıt etiketi · "⋯" menüsü · liste bağlamı ("‹ Geciken görevler (3 / 12) · Sonraki ›").
3. AsamaSeridi — 6 aşamalı (hibe dosyası) ve 4 durumlu (proje) biçimler; geçmiş aşamaya bakılabilir, bakmak aşamayı değiştirmez; geçilmiş, şimdiki, gelecek, takılı (engelli) görünümleri.
4. EylemCubugu — sunucudan gelen eylem listesini çizer: bir birincil, ikinciller, "⋯"; engelli eylem pasif + altında neden; yetkisiz eylem yok.
5. Sekmeler — sabit sıra; sayı rozeti; dar ekranda yatay kayar; sekme içinde sekme yok.
6. Tablo — en çok 7 sütun; ilk sütun kayıt adı; sütun başlığından sıralama; sayılar sağa hizalı; satıra tıklamak kaydı açar; satır sonunda en çok bir görünür eylem + "⋯"; seçim çubuğu ("7 kayıt seçildi · Sorumlu ata · Son gün · Durum"); "Daha fazla yükle"; "Sütunlar" menüsü; telefonda kart listesi.
7. SuzgecCubugu — etkin süzgeçler çip olarak; sonuç sayısı; kayıtlı görünüm (ad satır içinde yazılır, açılır pencere sormaz); "Süzgeçleri temizle".
8. KayitPaneli — sağdan açılan yan panel (masaüstü 480–640 px), tam sayfa genişliğindeki hali, telefonda tam ekran hali; panel içi "‹ geri".
9. Pencere — üç biçim: yazılı onay (kullanıcı kayıt adını yazar), gerekçeli durum değişikliği (en çok 3 alan), dosya önizleme.
10. Bildirim — satır içi "Kaydedildi" işareti VE 10 saniyelik "Geri al" çubuğu ("7 kayıt güncellendi · Geri al").
11. BosDurum — ilk kullanım ve süzgeç sonucu biçimleri.
12. HataDurumu — bölüm bazlı; "Yeniden dene" + hata kimliği.
13. SayiKarti — sayı, etiket, "şu saatte hesaplandı"; tıklanır; para birimi başına ayrı satır örneği.
14. DurumBandi — dört tür: salt okunur kurum, çevrimdışı, danışman görünümü, paket bitiş uyarısı.
15. OneriKarti — yapay zekâ önerisi kalıbı (ana istem §8) bütün parçalarıyla; güvenin üç düzeyi; "izin kapalı" hali.
16. DosyaBirakmaAlani — bırakma alanı, dosya başına ilerleme, yeniden deneme, "Bu belge zaten var", "Yeni sürüm mü, ayrı belge mi?".
17. IlgiliKayitEtiketi — tür simgesi + ad; tıklanır.
18. KisiSecici / KayitSecici — yazdıkça arar; liste önceden dolu gelmez; "kişi yok → davet et".
19. ParaAlani — tutar ve birim tek alanda; kur satırı (kaynak ve tarih); "hesaplanamadı" hali.
20. Pano — sütunlar, kartlar, sütun başına "Daha fazla"; sürükleme; hata olursa kartın yerine dönmesi.
21. AktarimAkisi — beş adım: şablon → eşleme → önizleme → hata satırları → yazma.
22. KomutPaleti — arama ve eylem; türe göre gruplu sonuç; boş hali (son görüntülenen 10 kayıt, sık eylemler).
23. Grafik seti — yalnız iki grafik: bütçe/gerçekleşme karşılaştırması ve zaman içinde ilerleme. Başka grafik türü ekleme.

D. ÖRNEK DESEN SAYFALARI
- "Liste" sayfa türü: SayfaBasligi + SuzgecCubugu + Tablo + boş durum.
- "Ayrıntı" sayfa türü: KayitBasligi + Sekmeler + içerik + sağda açılır kayıt geçmişi.
- "Oluşturma": yan panelde kısa form, en çok 7 alan (en çok 5 zorunlu), "Daha fazla".
- Form kuralları: doğrulama alan terk edilince; hata metni ne yapılacağını söyler; zorunlu alan işaretli, isteğe bağlı alan işaretsiz.

KABUL ÖLÇÜTLERİ
- Mavi, çivit, mor yok. Birincil düğme #123B63; koyu temada beyaz zemin + lacivert yazı.
- Bütün metin/zemin çiftlerinde karşıtlık en az 4.5:1; oranlar yazılı.
- 23 bileşenin her biri açık ve koyu temada; durumları eksiksiz.
- Aynı işi yapan iki bileşen yok.
- Adım sonu özeti (ana istem §12).
````

## T1 · Kabuklar

````text
ADIM T1 — İki kabuk ve kabuk düzeyi durumlar. T0 bileşenlerini kullan.

ÇİZİLECEKLER
1. Kurum kabuğu · masaüstü: sol menü (7 + Ayarlar; sabitlenmiş kayıtlar bölümü; daraltılmış hali), üst çubuk (arama · "+ Yeni" · Gelen Kutusu sayısıyla · Asistan · profil). İçerik alanı boş bir "Liste" deseniyle dolu olsun.
2. Menü İKİ SEÇENEK: (a) 7 öğe (Takvim ve Belgeler menüde); (b) 5 öğe (Takvim, Görevler'in görünümü; Belgeler aramadan ve kayıt sekmelerinden). Yan yana göster.
3. "+ Yeni" menüsü: bağlama duyarlı. Proje sayfasındayken "Yeni görev" o projeye açılır. Öğeler (belgelerde kesin liste yok; öneridir): Görev · Masraf · Belge · Proje · Hibe ilgisi · Form · Takvim kaydı.
4. Gelen Kutusu açılır özeti: üç düzey (Benden iş bekliyor · Bilgi · Yenilikler), "Tümünü gör".
5. Profil menüsü (yerleşim öneridir): tema (açık, koyu, sistem), yoğunluk (sıkı, orta, rahat), dil (Türkçe, İngilizce), çıkış.
6. Asistan: arama kutusuyla aynı giriş kutusunu paylaşır; hazır sorular listesi; dış yapay zekâ kullanmadığı için marka işareti değil nötr simge.
7. İşletim kabuğu · masaüstü: 7 öğeli menü; kurum araması (liste önceden dolu gelmez). İki kabuğu ayırt etmek için İKİ ÇÖZÜM öner ve göster.
8. Danışman bir kurum kaydına baktığında: kurum kabuğunun üstünde "Danışman olarak görüntülüyorsunuz: Kuzey Ar-Ge Teknoloji A.Ş." şeridi; şeritte işletim kabuğuna dönüş (öneridir).
9. Kabuk bantları (DurumBandi): salt okunur kurum · çevrimdışı · paket bitişine 30 gün kala uyarı. Üçü aynı anda görünürse sıralama ve yığılma kuralını göster.
10. Telefon: alt çubuk (Ana Sayfa · Görevler · + · Hibeler · Daha fazla); "Daha fazla" sayfası; üst çubuğun dar hali.
11. Tablet 768: menü daraltılmış.
12. Sayfa düzeyi durumlar: yetkisiz sayfa; bulunamayan kayıt; "Bu kayda erişiminiz kalmadı".
13. Klavye kısayolları listesi ("?" ile açılır).

KABUL ÖLÇÜTLERİ
- Menüde alt menü ve grup yok; "Hızlı İşlemler", "Genel Bakış" gibi araç adları yok.
- "PLATFORM" etiketi yok; logonun yanında açılım satırı yok.
- Kurum değiştirme açılır listeyle değil aramayla.
- Her şey açık ve koyu temada.
````

## T2 · Ana Sayfa

````text
ADIM T2 — K-01 Ana Sayfa ("/"). Amaç: "Bugün benden ne bekleniyor?" sorusunu tek ekranda yanıtlamak ve kullanıcıyı işin yapılacağı kayda götürmek. Ana Sayfa modüllerin küçük kopyası değildir; sekmesi yoktur.

BEŞ BÖLÜM (bu sırayla)
1. Sıradaki işin — en çok 3 kart. Kart: kayıt adı ve türü · eylem düğmesi ("Sözleşmeyi yükle") · son gün ve kalan gün. İlk kartın düğmesi sayfanın tek birincil düğmesidir. Kartta "Ertele" (yarın, haftaya).
2. Bekleyenler — katlı liste, iki sekme: "Bende" ve "Başkasında" (kimde, kaç gündür).
3. Yaklaşan tarihler — 14 gün, en çok 7 satır; tür simgesi + metin; "Takvimde aç" (aynı aralık).
4. Risk altında — en çok 5 satır: bütçe aşımı eşiği, geciken gösterge, son güne yakın eksik belge, süresi dolan kurum belgesi, paket bitişi. Her satır ilgili kaydın ilgili sekmesine gider.
5. Genel durum — en çok 4 sayı (yalnız Yönetici ve Proje Sorumlusu): aşamaya göre açık hibe dosyası · etkin proje · bu ayın harcaması (TRY ve EUR AYRI satır) · açık ve geciken görev. Her sayı kendi listesine gider; "şu saatte hesaplandı" yazar.
Kenarda: son görüntülenen 10 kayıt.

ROL GÖRÜNÜMLERİ (ayrı çerçeve)
- Yönetici (Elif): beş bölüm + paket bitiş uyarısı.
- Proje Sorumlusu (Mert): kendi projelerinin sıradaki adımı, geciken işler, yaklaşan rapor.
- Finans Sorumlusu (Zeynep): belgesi eksik giderler, beklenen tahsilatlar, bütçe aşımı riski.
- Üye (Can): yalnız kendi işleri; Genel durum yok.
- İzleyici (Deniz): eylemsiz kartlar.

DURUMLAR
- Yeni kurum (boş): üç kurulum adımı — "Kurum bilgisini tamamla" · "Ekibini davet et" · "Sana uygun hibeyi gör"; ilerleme; "Adımı atla". Tanıtım turu slaytı yok.
- İşi biten kullanıcı: "Bekleyen işin yok" + yaklaşan tarihler.
- Yüklenme: beş bölüm ayrı iskelet. Hata: yalnız bir bölüm düşmüş, diğerleri dolu.
- Salt okunur kurum: yalnız "Paketi yenile" eylemi.
- Eylem tamamlandıktan sonra: "Tamamlandı. Sıradaki: …".
- Telefon 375: Yönetici ve Üye görünümleri. Koyu tema: Yönetici görünümü.

KABUL ÖLÇÜTLERİ
- Tek birincil düğme; hızlı işlem kutucukları, makro kartları, haber şeridi, istatistik bandı yok.
- Kaynağı olmayan kart yok; grafik yok (karar değiştirmiyorsa).
- Para birimleri toplanmamış.
````

## T3 · Hibe: keşif, çağrı, dosya listesi

````text
ADIM T3 — K-02, K-03, K-04.

K-02 · HİBE KEŞFET ("/hibe/kesfet") — Hibeler'in "Keşfet" sekmesi. Liste sayfa türü.
- Satır: çağrı adı ve fon kurumu · son başvuru ve kalan gün · destek tutarı aralığı (para birimiyle) · destek oranı · uygunluk özeti ("3 ölçüt tamam, 1 eksik") · durum (açık, yakında, kapandı) · kurumun bu çağrıdaki durumu (yer imi, ilgi iletildi, dosya açık).
- Satır açılınca uygunluk gerekçesinin dökümü, kaynak ve son kontrol tarihi.
- Listede birincil düğme yok; satıra tıklamak çağrıyı açar.
- İkincil: yer imi · "Bana uygun değil" (neden seçilir) · süzgeç (sektör, tutar, son gün, fon kurumu) · kayıtlı görünüm · "Fikrim var, çağrı arıyorum" (kısa form paneli).
- Uygunluk kural tabanlıdır: nötr simge, marka işareti değil. Tek puan yerine ölçüt dökümü.
- Boş durumlar: profil eksik ("Size uygun çağrıları gösterebilmemiz için 4 bilgi eksik" → Kurum profili) · uygun çağrı yok (bütün açık çağrılar + "yeni çağrıda haber ver").
- Puan hesaplanamadıysa: çağrılar yine listelenir, uygunluk sütunu "hesaplanıyor".
- Temel paket: keşif açık.

K-03 · HİBE ÇAĞRISI ("/hibe/cagri/{id}") — Ayrıntı sayfa türü. Amaç: başvurup başvurmamaya karar verdirmek.
- Üstte: çağrı adı, fon kurumu, dönem · son başvuru ve kalan gün · destek tutarı aralığı ve para birimi · destek oranı · proje süresi · kimler başvurabilir (kısa) · uygunluk sonucu ve eksikler · kurumun bu çağrıdaki durumu.
- Birincil düğme duruma göre TEK: "Başvuruya başla" (dosya açar) ya da dosya varsa "Dosyayı aç".
- İkincil: yer imi · "Danışmana sor" · paylaş · program dosyasını indir · takvime ekle.
- Altta bölümler (sekme değil, açılır bölümler): PROGRAM KÜNYESİ (genel · başvuru sistemleri ve adresleri · program dosyaları · istenen evrak ve uygun maliyet kalemleri · rapor kuralları) · "Kimler kazandı?" (geçmiş dönem) · kaynak bağlantısı ve son kontrol tarihi · çağrı afişi.
- Künyede boş alan iki ayrı metinle: "Duyuruda belirtilmemiş" ya da "Henüz girilmedi".
- Durumlar: çağrı kapandı (birincil yerine "Kapandı · benzer çağrılar") · Temel pakette birincil pasif, neden "Paket gerekli" · İzleyici (eylem yok) · Danışman görünümü ("Kurumlara gönder").
- İki adımlı ilgi penceresi YOK.

K-04 · HİBE DOSYALARIM ("/hibe/dosyalar") — Hibeler'in "Dosyalarım" sekmesi. Liste.
- Satır: dosya adı (çağrı) · aşama (6'dan biri) ve ayrıntı durumu · sıradaki adım · sıra kimde · en yakın son gün · talep ya da onaylanan tutar (para birimiyle) · bağlı proje.
- Satır sonunda sıradaki adım düğmesi (yalnız kullanıcıya aitse).
- Süzgeç: aşama, "sıra bende", yıl; kapalı dosyalar varsayılan gizli.
- Boş: "Henüz hibe dosyanız yok. Size uygun çağrılara bakın" → Keşfet.
- Örnek verideki beş dosyayı kullan; beşi beş ayrı aşamada.

HER ÜÇ EKRAN İÇİN: açık tema masaüstü tam; K-02 ve K-04 telefon kart listesi; K-03 koyu tema.

KABUL ÖLÇÜTLERİ
- Hiçbir tutar para birimsiz değil; sabit "₺" yok.
- Destek oranı, tutar ve süre yalnız künyeden okunuyor; aynı bilgi aynı ekranda iki kez yazmıyor.
- "Fon kurumu" ve "kurum" karışmamış.
````

## T4 · Hibe Dosyası

````text
ADIM T4 — K-05 Hibe Dosyası ("/hibe/dosyalar/{id}"). Ürünün en önemli ekranı. Amaç: bir hibenin ilk ilgiden kapanışa kadar bütün işini tek kayıtta yürütmek; kurum ve danışman AYNI sayfada çalışır.

BAŞLIK (KayitBasligi)
- Dosya adı ve çağrı · 6 aşamalı şerit: Başvuru · Değerlendirme · Sözleşme · Uygulama · Raporlama · Kapanış · ayrıntı durumu rozeti · TEK birincil eylem · "Sıra: …" ve kaç gündür · en yakın son gün · etiketler: çağrı, proje, (danışmanda) kurum.
- Birincil eylem sekmeden bağımsız başlıkta durur; tıklanınca ilgili sekmeye ve alana götürür.
- "⋯": mesaj yaz · danışmanla görüşme saati öner · dosyayı PDF indir · geri çek (gerekçeli) · Dosyayı kapat (yalnız Kapanış aşamasında; bağlı projeyi aynı işlemde kapatır).
- Sağda açılır: kayıt geçmişi, dosya yazışması, aşama rehberi ("bu aşamada ne olur").

BEŞ SEKME (sıra sabit; adres ?sekme=ozet|basvuru|belgeler|plan|raporlar)
1. ÖZET — Yapılacaklar (bu dosyada bana ve karşı tarafa düşenler) · PROGRAM KÜNYESİ KARTI (destek oranı, üst tutar ve para birimi, süre, başvuru sistemi adresi, "künyeyi aç") · açık tarihler · son hareketler ve yazışma · proje fikri ve görüşme (Başvuru aşamasında).
2. BAŞVURU VE KARAR — TEK akan sayfa, üç bölüm (alt sekme YOK): (1) başvuru kaydı: proje özeti, bütçe özeti, tamamlanma yüzdesi · (2) gönderim: "Fon kurumuna gönderdim" beyanı, tarih, başvuru no, kanıt dosyası · (3) karar: sonuç, tarih, onaylanan tutar, itiraz son günü, itiraz.
3. BELGELER — istenen evrak listesi: ne, kimden, son gün, durum (Bekleniyor · İncelemede · Onaylandı · Revizyon istendi) · sürüm · program dosyaları (şablonlar). Kurumda "Yükle"; danışmanda "Onayla / Revizyon iste".
4. PROJE PLANI — sözleşme (no, tarihler, toplam bütçe, hibe tutarı, para birimi, destek oranı) · sözleşmeden çıkan ÖNERİLER: bütçe kalemleri ve görevler (OneriKarti kalıbı; alıntı, sayfa, güven, Kabul · Düzelt · Reddet) · plan durumu. Eylem sırası: "Sözleşmeyi yükle" → "Önerileri gözden geçir" → "Planı onayla ve projeyi başlat".
5. RAPORLAR — rapor takvimi (ad, son gün, durum: Planlandı · Hazırlanıyor · Gönderildi · Onaylandı · Revizyon istendi) · her raporun dosyası ve bölümleri · dilimler (planlanan, talep edilen, ödenen; para birimiyle; durum: Planlandı · Talep edildi · Ödendi) · kapanış denetim listesi.
Kilitli sekme yoktur: hepsi okunur. Henüz açılmamış sekme boş değil salt okunurdur ve "Bu bölüm {olay} gerçekleşince açılır" der (Proje planı: kabul kararı; Raporlar: proje başlayınca).

AŞAMA–DURUM ÇERÇEVELERİ (her biri ayrı çerçeve; başlık + ilgili sekme)
| # | Aşama · ayrıntı | Sıra | Kurumun birincil eylemi | Açık sekme |
|---|---|---|---|---|
| 1 | Başvuru · İlgi iletildi | Danışmanda | (bilgi: "Danışmanda bekliyor"; KARAR K-18 varsayımıyla ayrıca "Başvuruya başla") | Özet |
| 2 | Başvuru · Hazırlanıyor, eksik belge var | Kurumda | "3 zorunlu belgeyi yükle" | Belgeler |
| 3 | Başvuru · Hazırlanıyor, eksik yok | Kurumda | "Fon kurumuna gönderdim" | Başvuru ve karar |
| 4 | Değerlendirme · Karar bekleniyor | Fon kurumunda | (bilgi; ikincil "Kararı gir") | Başvuru ve karar |
| 5 | Değerlendirme · Reddedildi, itiraz edilebilir | Kurumda | "İtiraz hazırla" (itiraz son günü görünür) | Başvuru ve karar |
| 6 | Sözleşme · Sözleşme bekleniyor, sözleşme yok | Kurumda | "Sözleşmeyi yükle" | Proje planı |
| 7 | Sözleşme · öneriler geldi | Kurumda | "Planı onayla ve projeyi başlat" (2 kalem karar beklerken PASİF + neden) | Proje planı |
| 8 | Uygulama · Yürütülüyor | Kurumda | "Raporu hazırla" (son günü en yakın rapor) | Raporlar |
| 9 | Raporlama · Nihai rapor bekleniyor | Kurumda | "Raporu gönderdim" | Raporlar |
| 10 | Kapanış · Kapatılmayı bekliyor | Kurumda | "Dosyayı kapat" (tahsil edilmemiş dilim varsa onay penceresi tutarı söyler) | Raporlar |
| 11 | Kapanış · Kapandı | Kimsede | (yok; "⋯" içinde "Yeniden aç", gerekçeli) | Özet |
| 12 | Başvuru · Uygun bulunmadı | Kimsede | (yok; "Benzer çağrılara bak") | Özet |

DİĞER ÇERÇEVELER
- Danışman görünümü (çerçeve 2 ve 8'in danışman hali): üst şerit; danışmana özgü eylemler ("Belgeyi onayla", "Revizyon iste", "Rapor sonucunu işle").
- İzleyici: eylemsiz.
- Yeni açılan dosya (boş Özet): "İlk adım: proje fikrinizi 3 cümleyle yazın" + istenen evrak listesi.
- Yapay zekâ izni kapalı (Proje planı sekmesi): öneri kartı yerine "Yapay zekâ izni kapalı · Ayarlar".
- Belge kesik okunmuş: "Belgenin ilk 40 sayfası okundu" uyarısı.
- Çakışma: "Sizinki / Güncel".
- Eylem sonrası: "Tamamlandı. Sıradaki: Önerileri gözden geçir".
- Yüklenme: başlık + Özet iskeleti; sekme iskeleti.
- Telefon 375: çerçeve 2 ve 8. Koyu tema: çerçeve 7.

KABUL ÖLÇÜTLERİ
- Her çerçevede en çok bir birincil düğme ve bir "Sıra" satırı.
- Rozet dosyanın darboğazını, birincil eylem kullanıcının işini söyler; ikisi farklı olabilir.
- "Başvuru ve karar"da alt sekme yok; karar, görüşme ve çağrı için açılır pencere yok (sekme içi satır formu).
- Aşamayı elle ilerleten düğme yok; aşama olgulardan doğar.
- Onaylanan tutar kaydın para birimiyle; EUR'lu dosyada "₺" yok.
````

## T5 · Projeler ve Proje

````text
ADIM T5 — K-06 ve K-07.

K-06 · PROJELER ("/projeler") — Liste.
- Satır: proje adı ve kodu · durum (Planlandı · Etkin · Beklemede · Kapalı) · sorumlu · bitiş tarihi ve kalan gün · iş ilerlemesi (biten / toplam) · bütçe gerçekleşmesi (harcanan / onaylı, para birimiyle) · risk işareti ve NEDENİ (adlandırılmış kural; "yapay zekâ" değil, nötr simge).
- "+ Yeni proje": "Nereden başlıyoruz?" → Hibe sözleşmesinden · Şablondan · Boş. Kısa panel; asgari alan: ad ve tarih aralığı. Para birimi kurum varsayılanıyla ön dolu, değiştirilebilir.
- Süzgeç: durum, sorumlu, kategori; varsayılan kapalı projeleri gizler. İçe aktarma tek AktarimAkisi.
- Boş: "İlk projenizi oluşturun" ya da (açık hibe dosyası varsa) "Projeler, onaylanan hibe planından kendiliğinden doğar."
- Danışman kurum bağlamı olmadan gelirse: boş tablo değil, "Kurum seçin".

K-07 · PROJE ("/projeler/{id}") — Ayrıntı.
BAŞLIK: proje adı, kodu · durum şeridi (4 durum) · TEK birincil eylem · "Sıra: …" · bitiş tarihi ve kalan gün · etiketler: hibe dosyası, sorumlu.
Birincil eylem duruma göre: Planlandı → "Başlat" · Etkin → sıradaki iş (yaklaşan rapor, ödeme talebi, geciken iş) · bitişi geçmiş → "Kapat" ya da "Süre uzat" · Beklemede → "Sürdür" · Kapalı → "Yeniden aç" (gerekçeli).
"⋯": beklemeye al · ekip üyesi ekle · dışa aktar · arşivle. Ekip ve proje ayarları yan panelde.

BEŞ SEKME (?sekme=ozet|isler|finans|belgeler|rapor)
1. ÖZET — sıradaki iş · gecikenler (sayı → süzülmüş İşler) · bütçe gerçekleşmesi (para birimi başına) · ilerleme · yaklaşan tarihler (hibe rapor ve dilim takvimi dahil) · risk satırları. Grafik yalnız bütçe/zaman karşılaştırması.
2. İŞLER — görevler; görünüm geçişi: Liste · Pano · Zaman çizelgesi; iş adımına göre gruplama; süzgeç: sorumlu, durum, etiket; "+ Görev" (proje ön dolu).
3. FİNANS — İKİ SEÇENEK ÇİZ: (a) tek sayfada dört çapa bölüm: Özet (onaylı, harcanan, kalan) · Bütçe (kalem ağacı: planlanan, onaylı, gerçekleşen) · Hareketler (bu projenin defteri) · Fonlama (dilimler, kesintiler, bütçe revizyonu); (b) Bütçe ayrı, altıncı sekme. "+ Hareket" yan paneli açar. Kur, destek oranı, KDV istisnası tek "Finans ayarları" panelinde. Bütçe revizyonu durumları: Taslak · Onay bekliyor · Onaylandı · Reddedildi.
4. BELGELER — tek liste: proje belgeleri + görev ekleri + hareket belgeleri; üstte "İstenenler" bölümü (ne, kimden, son gün, durum); "Yükle" (proje ön dolu; tür ve klasör sorulmaz).
5. RAPOR — göstergeler (hedef, gerçekleşen, son giriş) · risk kütüğü · dönem raporu taslağı · teslim paketi (hazır olma yüzdesi, eksikler); "Paketi hazırla" ya da "Gösterge gir"; dönem seçici.

ÇERÇEVELER
- PRJ-014 (Etkin, TRY): beş sekmenin beşi.
- PRJ-011 (Etkin, EUR): Finans sekmesi — TRY ve EUR hareketler, para birimi başına ayrı toplam, kuru olmayan satırda "hesaplanamadı · kur ekle".
- PRJ-016 (Planlandı): Özet'in boş hali — "Üç adım: ekibi ekle · ilk işleri oluştur ya da şablondan al · bütçeyi gir"; birincil "Başlat".
- PRJ-009 (Kapalı): bütün yazma eylemleri pasif, neden "Proje kapalı"; tek eylem "Yeniden aç".
- Rol: Finans Sorumlusu (Finans sekmesinde "Belgesi eksik 4 hareket"), Proje Sorumlusu (Finans'ı okur, masraf yakalar; kesinleştiremez), İzleyici.
- Satır içi düzenleme: bütçe kalemi tutarı yerinde düzenlenir, "Kaydedildi" işareti.
- Telefon 375: Özet ve İşler (Liste). Koyu tema: Finans.

KABUL ÖLÇÜTLERİ
- 5 sekme (b seçeneğinde 6); sekme içinde sekme yok; ayrı "Düzenle" sayfası yok.
- Bütçe kalemi, dilim, kesinti, revizyon, destek oranı, KDV, kur için açılır pencere yok.
- "Harcanan" tek tanımla, her yerde aynı sayı.
````

## T6 · Görevler ve görev paneli

````text
ADIM T6 — K-08 ve K-09.

K-08 · GÖREVLER ("/gorevler") — sekmeler: Benim işlerim · Pano · Liste.
- Satır/kart: görev no ve adı (GRV-128) · durum · sorumlu · son gün ve kalan gün · proje · öncelik · alt görev ilerlemesi (3/5).
- Durumlar: Yapılacak · Sürüyor · İncelemede · Bitti · İptal.
- Benim işlerim: gruplama — gecikmiş · bugün · bu hafta · sonra.
- "+ Görev": TEK SATIRDA ad; Enter kaydeder; sorumlu = ben, proje = bağlam. Ayrıntı panelde. 16 alanlı oluşturma penceresi YOK.
- Pano: sürükleyerek durum değiştirme; sütun başına "Daha fazla"; sürükleme başarısız olursa kart yerine döner ve nedeni yazar.
- Toplu işlem (sorumlu, son gün, durum) → "7 kayıt güncellendi · Geri al".
- Öneri kutusu: toplantı metni ya da PDF'ten çıkan görev taslakları (OneriKarti kalıbı; güven üç düzey, yüzde değil).
- Boş: Benim işlerim "Sana atanmış iş yok."; Pano "İlk görevi oluştur ya da şablondan al."
- Kapalı projenin görevleri salt okunur; özel görev yalnız sahibine görünür.

K-09 · GÖREV PANELİ ("/gorevler/{id}") — yan panel; doğrudan açılınca tam genişlik. Sekme YOK; tek akan sayfa.
- Üst: görev no ve adı · durum · sorumlu · son gün ve kalan gün · proje ve üst görev.
- Gövde: açıklama · alt görevler ve kontrol listesi · ekler.
- "Daha fazla": öncelik, etiket, iş adımı, başlangıç tarihi, tahmini saat, bağımlılıklar, izleyenler, bağlı form, zaman kayıtları.
- Altta: yorumlar ve geçmiş TEK akışta.
- Birincil eylem duruma göre TEK: "Başla" → "Bitir". İKİ SEÇENEK ÇİZ: (a) inceleme kapalı: "Bitir" doğrudan bitirir; (b) inceleme açık: "İncelemeye gönder" → inceleyende "Onayla / Geri çevir".
- İkincil: bana ata · alt görev ekle · yorum yaz · dosya ekle · masraf yakala (görev ve proje ön dolu) · paylaşım bağlantısı · iptal et (gerekçeli) · çoğalt.
- Ekli belgeye tıklanınca belge AYNI panelde açılır, "‹ geri" ile dönülür.
- Boş bölüm başlığı çizilmez: açıklama yoksa yalnız "Açıklama ekle" satırı.
- Alan bazlı kaydetme; çakışmada "Sizinki / Güncel".

ÇERÇEVELER: üç sekme (masaüstü) · panel açıkken liste · tam genişlikte panel · kapalı projede salt okunur panel · konuk görünümü (yalnız yorum ve dosya) · telefon 375: Benim işlerim, panel (tam ekran), durum değiştirme tek elle · koyu tema: Pano.

KABUL ÖLÇÜTLERİ
- Panelde sekme yok; "Sprint", "Görev türü", birimsiz "planlanan tutar" alanları yok.
- "Testte" adı hiçbir yerde yok; karşılığı "İncelemede".
````

## T7 · Finans ve masraf yakalama

````text
ADIM T7 — K-11 ve K-12. Yalnız proje finansı; genel muhasebe değildir. Cari, kasa, mizan, kur değerleme ekranı YOK.

K-11 · FİNANS ("/finans") — sekmeler: Özet · Hareketler · Belge bekleyenler · Tahsilatlar.
- Özet: proje başına onaylı bütçe, harcanan, kalan (PARA BİRİMİ BAŞINA) · aşım riski olan kalemler · bu dönemin toplamı. "şu anda hesaplandı: …".
- Hareketler (tek defter; fatura, gider, gelir ayrı liste değil): tarih · açıklama · proje ve kalem · tür (gider, gelir, tahsilat) · tutar ve para birimi · belge durumu · durum (taslak, kesin). Satır açılınca: karşı taraf, kur ve kur tarihi, uygunluk işareti (uygun, şartlı, uygun değil), kategori, ilgili görev.
- Belge bekleyenler: satır başına "Belge ekle".
- Tahsilatlar: hibe dilimleri; her satır hibe dosyasının Raporlar sekmesine bağlı.
- Birincil: "+ Hareket". İkincil: süzgeç (proje, kalem, dönem, tür, belge durumu) · toplu kalem atama · dışa aktarma · içe aktarma · kur ekle (yan panel).
- Boş: "Henüz hareket yok. İlk masrafınızı telefonla fotoğraflayarak ekleyebilirsiniz."
- Kur eksikse ilgili toplam: "hesaplanamadı · kur ekle".
- Rol: Finans Sorumlusu tam; Proje Sorumlusu ve Üye yalnız kendi yakaladığı taslakları görür; İzleyici ve Danışman salt okur.

K-12 · PARA HAREKETİ VE MASRAF YAKALAMA ("/finans/hareket/{id}") — yan panel; telefonda tam ekran. Amaç: en az yazıyla kaydetmek — fotoğraf çek, tutarı doğrula, bitti.
- Alanlar: tutar ve para birimi · tarih · proje (bağlamdan dolu) · bütçe kalemi · açıklama · belge (fotoğraf ya da dosya) · tür (gider varsayılan).
- "Daha fazla": karşı taraf, belge türü ve numarası, KDV, ilgili görev, ödeme yöntemi, kur (kaynak ve tarihiyle), uygunluk sonucu ve dayandığı künye maddesi.
- Birincil: yakalayanda "Kaydet" (taslak olur) · Finans Sorumlusu'nda "Kesinleştir".
- İkincil: belge ekle/değiştir · kalemi değiştir · böl (iki kaleme) · sil (geri alınabilir) · "Danışmana sor".
- Yeni hareket: kamera/dosya alanı ÖNDE, alanlar altında. Belgesiz kaydedilebilir; "belgesi eksik" işaretlenir.
- Kaydetme sonrası: "Kaydedildi. Bir masraf daha" — gelinen yere dönüş, panoya atma yok.
- Çevrimdışı: hareket fotoğrafıyla birlikte cihaz kuyruğuna girer; kuyruk görünür ("2 masraf gönderilmeyi bekliyor"); gönderim başarısızsa kayıt kaybolmaz.
- Kapalı projeye hareket eklenmez (neden yazılı). Kesinleşmiş hareketi yalnız Finans Sorumlusu değiştirir.

TELEFON AKIŞI (375, tek elle; ayrı çerçeveler, sırayla)
1. Alt çubukta "+" → "Masraf" 2. Kamera 3. Fotoğraf + tutar alanı (sayısal klavye) + proje ön dolu 4. Kalem seçimi (yazdıkça arar; 1000 projelik liste yok) 5. "Kaydet" 6. "Kaydedildi. Bir masraf daha" 7. Çevrimdışı hali ve kuyruk 8. Gönderim hatası.

DİĞER ÇERÇEVELER: masaüstünde dört sekme · panel açıkken defter · EUR hareket (kur satırıyla) · bölünmüş hareket · Finans Sorumlusu kesinleştirme · koyu tema: Hareketler.

KABUL ÖLÇÜTLERİ
- Gider, gelir, fatura için ayrı pencere yok; tek panel.
- Karışık para birimi tek toplamda değil.
- "Onay bekleyen" adında, onay akışı olmayan bir sayı yok.
- Telefonda birincil eylem başparmak bölgesinde, en az 44 px.
````
