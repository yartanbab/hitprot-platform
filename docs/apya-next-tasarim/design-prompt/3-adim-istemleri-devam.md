# 3 · Adım istemleri T8–T13, denetim ve teslim

> Öncesi: [2-adim-istemleri.md](2-adim-istemleri.md). Her bloğu ayrı ileti olarak yapıştırın.

## T8 · Belgeler, belge paneli, formlar

````text
ADIM T8 — K-13, K-14, K-15.

K-13 · BELGELER ("/belgeler") — sekmeler: Belgeler · İstenenler · Formlar.
- Belge satırı: ad · tür · bağlı kayıt (proje, hibe dosyası, hareket) · tarih · sürüm · durum · yükleyen.
- İstenen satırı: ne · hangi kayıt için · kimden · son gün ve kalan gün · durum (Bekleniyor · İncelemede · Onaylandı · Revizyon istendi); satırda "Yükle".
- Birincil (Belgeler sekmesi): "Yükle" — bırakma alanı; bağ sonradan da kurulabilir. KLASÖR SEÇİMİ ZORUNLU DEĞİL; klasör bir görünümdür.
- İkincil: süzgeç (kayıt, tür, dönem, durum) · toplu indir (arka planda paketlenir, sonuç Gelen Kutusu'na düşer) · toplu etiket.
- Yükleme kuyruğu görünür: dosya başına ilerleme ve yeniden deneme. Aynı içerik: "Bu belge zaten var". Aynı ad farklı içerik: "Yeni sürüm mü, ayrı belge mi?".
- Boş: "Belgelerinizi buraya bırakın" + istenen belge varsa önce onlar.
- Kilitli (teslim edilmiş) belge değişmez. Salt okunur kurumda indirme açık.

K-14 · BELGE PANELİ ("/belgeler/{id}") — yan panel.
- Önizleme · ad · tür · bağlı kayıtlar · sürüm (kaçıncı, kim, ne zaman) · durum · belge tarihi.
- "Daha fazla": tutar ve para birimi, dönem, dış referans, geçerlilik bitişi, etiketler, sürüm geçmişi, erişim izi, inceleme notu.
- Birincil duruma göre: istenen belgede inceleyene "Onayla / Revizyon iste"; diğerlerinde "İndir".
- İkincil: yeni sürüm yükle · kayda bağla / bağı kaldır · yeniden adlandır · paylaşım bağlantısı (süreli) · belgeden öneri çıkar (OneriKarti) · sil (geri alınabilir).
- Tür önerisi ayrı onay adımı değil; alanın içinde görünür.
- Önizlenemeyen türde simge ve "İndir"; önizleme düşerse indirme çalışır.

K-15 · FORMLAR ("/belgeler/formlar") — kısa tanım.
- Liste: form adı · durum (taslak, yayında, kapalı) · yanıt sayısı · son yanıt · bağlı proje · herkese açık adres.
- Form sayfası sekmeleri: Tasarım · Yanıtlar · Paylaşım. Birincil: listede "Yeni form"; form sayfasında "Yayınla"; yanıtta "Göreve/kayda dönüştür".
- Alan paletinde "Dosya yükleme" ve "İmza" alanı YOK (gerçekten yapılana kadar).
- Yayındaki form değişince "yeni sürüm" bilgisi; eski yanıtlar kendi sürümüyle okunur.

ÇERÇEVELER: üç sekme · panel açıkken liste · yükleme kuyruğu (3 dosya: biri tamam, biri sürüyor, biri hatalı) · sürüm sorusu · kilitli belge · form tasarım sayfası · telefon 375: Belgeler ve panel · koyu tema: İstenenler.

KABUL ÖLÇÜTLERİ
- Ayrı "eşleştirme", "teslim", "zaman çizelgesi" sayfası yok; belge panelden harekete bağlanır.
- Belge kural motoru, entegrasyon sekmesi, şablon oluşturucu yok.
````

## T9 · Takvim, Gelen Kutusu, Arama

````text
ADIM T9 — K-10, K-16, K-17.

K-10 · TAKVİM ("/takvim") — görünümler: Ay · Hafta · Ajanda.
- Bütün tarihli yükümlülükler tek eksende: görev, rapor, son başvuru, dilim, toplantı, belge geçerliliği.
- Öğe: ad · tür (renk + simge + METİN) · tarih/saat · bağlı kayıt · durum (gecikmiş, tamamlandı).
- Süzgeç: tür, proje, "yalnız benim". Katmanları aç/kapat. Dış takvim etkinlikleri salt okunur.
- Öğeye tıklamak KAYDIN KENDİSİNİ açar (görev → görev paneli; rapor → hibe dosyası › Raporlar).
- Boş güne tıklayıp görev ya da toplantı ekle; görevi sürükleyerek ertele.
- Boş: "Bu aralıkta tarihli iş yok" + bir sonraki dolu aralığa git.
- Dış takvim düşerse iç öğeler görünür, üstte "Dış takvim alınamadı".
- İptal ve kapalı kayıtlar "gecikmiş" görünmez.

K-16 · GELEN KUTUSU ("/gelen-kutusu").
- Üç düzey: Benden iş bekliyor · Bilgi · Yenilikler.
- Satır: ne oldu (bir cümle) · hangi kayıt · kim · ne zaman · eylem düğmesi (varsa). Aynı kaydın art arda haberleri tek satır: "5 yeni yorum".
- Arka plan işlerinin sonucu burada: "Dışa aktarma hazır", "Belge okundu". Sürüm notları ve duyurular birer satır; açılışta çıkan yenilik penceresi YOK.
- İkincil: okundu işaretle · tümünü okundu yap · ertele · bu türü sustur (satırdan).
- Boş: "Hepsi tamam."
- Erişimi kalmayan kayıt: "Bu kayda erişiminiz kalmadı".
- Tercihler bu sayfada değil (Ayarlar › Bildirimler).

K-17 · ARAMA ("/ara") VE KOMUT PALETİ.
- Palet (Ctrl K): türe göre gruplu sonuç — hibe dosyası, çağrı, proje, görev, belge, hareket, kişi; danışmanda ayrıca kurum. Her sonuçta ad, tür, durum, bağlı kayıt. Tür başına 5 sonuç; "Tümünü gör".
- Boş palet: son görüntülenen 10 kayıt + sık eylemler.
- Paletten eylem: "yeni görev", "masraf ekle".
- Asistan aynı giriş kutusunu paylaşır.
- Sonuç sayfası ("/ara?q="): tür süzgeci, tarih, proje; eşleşen metin vurgulu.
- Boş: "Sonuç yok" + yazım önerisi + "bu adla yeni görev oluştur".
- Hata kullanıcıya söylenir (sessiz hata yok).

ÇERÇEVELER: Takvim üç görünüm · Gelen Kutusu dolu ve boş · palet (boş, sonuçlu, sonuçsuz, hata) · sonuç sayfası · telefon 375: Ajanda ve Gelen Kutusu · koyu tema: palet.

KABUL ÖLÇÜTLERİ
- Takvim türleri yalnız renkle ayrılmıyor.
- Gelen Kutusu satırındaki eylem kayda ve eyleme götürüyor, listeye değil.
````

## T10 · Ayarlar

````text
ADIM T10 — K-18 … K-23. Ayarlar tek sayfa ailesi; solda ya da üstte altı bölüm: Kurum · Ekip · Paket · Bildirimler · Bağlantılar ve veri · Yapay zekâ.

K-18 · KURUM PROFİLİ ("/ayarlar/kurum") — kurum kimliğinin ve hibe uygunluğunu belirleyen verilerin TEK kaynağı.
- Alanlar: unvan · vergi numarası · kurum türü ve sektör · adres ve il · yetkili temsilci · kuruluş yılı · çalışan sayısı · yıllık ciro aralığı · TAMAMLANMA DURUMU ("uygunluk için 4 alan eksik").
- İkincil bölümler: hibe parametreleri (gruplanmış) · kurum belgeleri (faaliyet belgesi, imza sirküleri; geçerlilik bitişiyle) · logo · bekleyen öneriler.
- Birincil: eksik varsa "Eksikleri tamamla" (yalnız eksik alanları sırayla gösterir); yoksa düğme yok, alanlar yerinde düzenlenir.
- "Belgeden doldur": belge yükle → aynı sayfada OneriKarti'ları (ayrı sihirbaz sayfası değil).
- Vergi numarası biçim denetimi alan terk edilince.
- Yalnız Yönetici düzenler; diğer roller okur; danışman kurum adına düzenleyebilir (şerit + iz).

K-19 · EKİP VE ROLLER ("/ayarlar/ekip").
- Satır: ad · e-posta · rol · durum (etkin, davet bekliyor, pasif) · son giriş · üyesi olduğu proje sayısı. Üstte paket kullanıcı sınırı ("7 / 10").
- Rol açıklamaları: her rol için "ne yapar, ne yapamaz" üç satır. 121 izinlik onay kutusu listesi YOK; kurum hazır rollerden seçer.
- Birincil: "Davet et" — e-posta ve rol; kişi parolasını kendisi belirler.
- İkincil: rol değiştir · pasifleştir (işleri devret adımıyla) · daveti yeniden gönder / iptal et.
- Sınır doluysa "Davet et" pasif, neden + "Paketi yükselt".
- Son yönetici pasifleştirilemez (neden yazılı). Boş: "Tek başınasınız. Ekibinizi davet edin."

K-20 · PAKET VE FATURALAR ("/ayarlar/paket").
- Paket adı · bitiş tarihi ve kalan gün · durum (Etkin, Yenileme bekliyor, Salt okunur) · kullanım (kullanıcı ve proje: kullanılan / sınır) · açık fatura (tutar, para birimi, son ödeme) · hizmet protokolü (no, tarih aralığı).
- Birincil duruma göre: "Paketi yenile" / "Yükseltme iste" / açık fatura varsa "Ödeme bildir". Ödeme bildirimi sonrası durum "Onay bekliyor".
- İkincil: faturayı indir · fatura bilgisini güncelle · protokolü indir.
- Paket karşılaştırmasında FİYAT GÖSTERİLMEZ. Çevrimiçi ödeme YOK.
- Salt okunur kurumda bu sayfa tam çalışır.

K-21 · BİLDİRİM TERCİHLERİ ("/ayarlar/bildirimler") — kişisel.
- Üç düzey × kanal tablosu: "Benden iş bekliyor", "Bilgi", "Özet" × uygulama içi, e-posta, anlık bildirim · sessiz saatler · günlük özet saati. "Ayrıntılı" altında kategori bazlı ince ayar.
- Birincil düğme yok; her anahtar anında kaydedilir. Kapatılamayan tür kilitli ve nedeni yazılı.

K-22 · BAĞLANTILAR VE VERİ ("/ayarlar/baglantilar").
- Dış takvim hesapları (durum, son eşitleme) · takvim abonelik adresi · web kancaları (adres, olaylar, son teslim sonucu) · veri aktarımı (içe aktarma geçmişi) · "Verimi indir".
- Bölüm başına eylem: "Bağla" / "Kanca ekle" / "Veri paketini hazırla".
- Bağlantı koptuysa satırda neden ve "Yeniden bağla". Sır değeri bir kez gösterilir, sonra maskelenir.

K-23 · YAPAY ZEKÂ ("/ayarlar/yapay-zeka").
- İzin durumu (belge işleme izni; kim, ne zaman verdi) · bu ayki kullanım ve kota · bekleyen öneriler (kayıt, sayı; her biri kendi kaydına götürür) · hangi işlerde kullanıldığının listesi.
- Birincil: "İzin ver" / "İzni geri al".
- Paket kapsamıyorsa: "Bu özellik paketinizde yok". Kota dolduysa nedeni yazılı. Serbest sohbet YOK.

ÇERÇEVELER: altı bölüm masaüstü · K-18 eksikli ve "Eksikleri tamamla" akışı · K-18 öneri kartlarıyla · K-19 davet paneli ve sınır dolu hali · K-20 üç durum (Etkin, Yenileme bekliyor, Salt okunur) · K-23 izin kapalı ve açık · Yönetici dışı rol (okur) · koyu tema: K-20.

KABUL ÖLÇÜTLERİ
- Unvan ve vergi numarası yalnız K-18'de düzenleniyor; başka ekran onu soruyor değil, okuyor.
- Paket ekranında fiyat yok.
````

## T11 · Giriş, kayıt, protokol ve hesapsız ekranlar

````text
ADIM T11 — K-24, G-01, G-02, G-03. Bu ekranlarda kabuk (menü, üst çubuk) YOK.

K-24 · GİRİŞ, KAYIT TALEBİ, PROTOKOL ("/Account/*").
- Giriş: e-posta, parola; "Giriş yap"; şifremi unuttum; aydınlatma metni ve gizlilik politikası bağlantıları. Hatalı girişte hangi alanın yanlış olduğu söylenmez; kilitlenmede bekleme süresi yazar.
- Açılış kilidi animasyonu (ışınlar merkezden çizilir, harfler sırayla belirir) oturum başına bir kez; kilidin son karesini çiz.
- Kayıt talebi: kurum unvanı, vergi no, yetkili adı, e-posta, telefon, paket tercihi; "Talebi gönder". Gönderim sonrası AYNI sayfada sonuç durumu ("Talebiniz inceleniyor") — ayrı "gönderildi" sayfası yok.
- Parola sıfırlama: istek, aynı sayfada "bağlantı gönderildi" durumu, yeni parola.
- Protokol: dondurulmuş protokol metni, onay, parola belirleme; "Onayla ve başla" — oturumu AÇAR ve Ana Sayfa'ya götürür (parola ikinci kez sorulmaz; paket ikinci kez seçtirilmez). Protokolde bedel yazmaz.
- Süresi dolmuş protokol bağlantısı: "yenisini iste".
- İlk kurulum ayrı sayfa değildir; Ana Sayfa'nın boş durumudur (T2'de çizildi).
- Birden çok kuruma üye kimlik için kurum seçme adımı (özellik sonra; yalnız bir çerçeve).

G-01 · HERKESE AÇIK KATALOG ("/Hibeler", "/Hibeler/{id}", "/Hibeler/Randevu").
- Liste ve çağrı sayfası: çağrı adı · fon kurumu · son başvuru ve kalan gün · destek tutarı (para birimiyle) · kısa uygunluk testi · kaynak ve son kontrol tarihi.
- Birincil: "Uygun muyum?" (kısa test) → sonuçta "Talep bırak" ya da "Kayıt ol".
- Kapanan çağrı: sayfa açılır, "kapandı · benzer açık çağrılar".
- Talep formu açık rıza metni ister.
- Randevu sayfası (belirteçli bağlantıyla açılır; içeriği belgelerde tanımlı değil, öneri olarak çiz): görüşme saati seçimi ve onay.

G-02 · PAYLAŞIM BAĞLANTISI ("/Share/{token}", "/Paylasim/{token}").
- Paylaşan kurum · kaydın adı · geçerlilik bitişi · içerik (dosyalar ya da görev özeti) · izin verilen eylem.
- Birincil: belge paketinde "İndir"; görevde "Yorum yaz / dosya ekle".
- Süresi dolmuş ya da iptal edilmiş bağlantı: açık mesaj.

G-03 · HERKESE AÇIK FORM ("/f/{slug}").
- Form başlığı ve açıklaması · alanlar · rıza metni · "Gönder" · gönderim sonucu (özet).
- Kapalı form: "yanıt almıyor". Uzun formda "taslak cihazınızda saklandı" bilgisi.

ÇERÇEVELER: her ekran masaüstü ve telefon 375 (hesapsız ekranların çoğu telefondan açılır) · giriş koyu tema.

KABUL ÖLÇÜTLERİ
- Ara "tamam" sayfaları yok; sonuç aynı sayfada.
- Hesapsız ekranlarda sabit "₺" yok.
- Logonun yanında açılım satırı yok.
````

## T12 · İşletim kabuğu ekranları

````text
ADIM T12 — O-01 … O-09. İşletim kabuğunda, PARGETTO kullanıcıları için. Örnek veride en az 12 uydurma kurum kullan.

O-01 · MASA ("/isletim") — danışmanın açılış ekranı: "Hangi kurum benden ne bekliyor?"
- Üç bölüm: BENDE (bana düşen işler: kurum, dosya, eylem, son gün) · KURUMDA (kurumu beklediğim işler ve kaç gündür) · FON KURUMUNDA (karar ve onay bekleyenler). Bölüm başına ilk 20 satır, "Tümünü gör" → Dosyalar.
- Ayrıca: bu hafta biten tarihler · yeni kayıt talebi ve yeni dosya sayıları.
- İkincil bilgi: ekip görünümü (danışman başına yük) · 7 günden uzun bekleyenler · paketi bitmek üzere olan kurumlar.
- Birincil: ilk "Bende" satırındaki eylem (kurumun dosyasını danışman şeridiyle açar).
- İkincil: kuruma hatırlat (hazır mesaj) · işi başka danışmana devret · ertele · "yalnız benim / ekip" geçişi.
- Boş: "Bende bekleyen iş yok" + kurumda en uzun bekleyenler.

O-02 · KURUMLAR VE KURUM KARTI ("/isletim/kurumlar").
- Liste: kurum adı · durum (Talep · Protokol bekliyor · Etkin · Yenileme bekliyor · Salt okunur · Askıda · Kapatıldı) · paket ve bitiş · danışman · açık dosya sayısı · son etkinlik.
- Satır eylemleri DURUMA GÖRE gelir (her satırda aynı 9 eylem değil).
- Kurum kartı sekmeleri: Özet (kimlik, kullanım, açık dosyalar) · Abonelik (protokoller, faturalar) · Kişiler · Geçmiş (durum değişiklikleri, danışman erişimleri).
- Birincil duruma göre: Talep → "Onayla ve davet et" / "Reddet" · Protokol bekliyor → "Hatırlat" · Etkin → "Kurum olarak görüntüle" (gerekçe ister, süreyle sınırlı) · Yenileme bekliyor → "Yenile".
- İkincil: danışman ata · paket değiştir · askıya al (gerekçeli) · yapay zekâ iznini ve kotasını ayarla · kurumu kapat (yazılı onay).
- Kayıt talepleri ayrı sayfa değil, "Talep" süzgeci.

O-03 · DOSYALAR ("/isletim/dosyalar") — bütün kurumların hibe dosyaları tek listede.
- Üstte aşama sayıları (her biri süzgeç).
- Satır: kurum · dosya (çağrı) · aşama ve ayrıntı durumu · sıra kimde ve kaç gündür · en yakın son gün · danışman · tutar (para birimiyle).
- Satır sonunda danışmana ait sıradaki eylem. Satır → hibe dosyası (danışman şeridiyle).
- Süzgeç: aşama, kurum, çağrı, danışman, "sıra bende", "Talepler" (hesapsız gelenler). Toplu danışman atama.
- Aşamayı elle ilerleten düğme YOK.

O-04 · HİBE KATALOĞU ("/isletim/katalog").
- Liste: program adı · fon kurumu · açık çağrı ve son başvuru · künye tamlığı ("11 / 14 alan") · yayın durumu (Taslak · Yayında · Kapandı) · kaynak ve son kontrol tarihi · açık dosya sayısı.
- Program sayfası sekmeleri: Genel (tutar, oran, süre, uygunluk) · Başvuru sistemleri · Dosyalar (sürümlü) · Yapılacaklar ve raporlar · Evrak ve bütçe · Geçmiş (dönemler, kazananlar).
- Birincil: listede "Çağrı ekle" (duyuru metni ya da bağlantısından; alanlar OneriKarti olarak gelir); program sayfasında taslak için "Yayınla".
- Yayınlamada eksik zorunlu alanlar listelenir; yayın engellenir, nedeni yazar. Yayın her zaman insan onayıyla; kendiliğinden yayın yok.
- Yayın denetim listesinde ayrı madde: "LGBT/trans desteği içeren çağrı ve kuruluşlar kataloğa alınmaz".
- İkincil: çağrıyı kurumlara gönder (aday kurumlar ve gerekçesiyle; yan panel) · süreyi uzat · fon kurumlarını birleştir · afiş yükle · kapat · "önizle" (kurumun gördüğü hali).

O-05 · KAYNAKLAR VE TARAMA KUYRUĞU ("/isletim/katalog/kaynaklar").
- Kaynak: ad, adres, son tarama, sonuç, bulunan öğe sayısı; düşerse neden ve son başarılı tarih. Günlük tarama kotası görünür.
- Kuyruk: taslak çağrı · kaynak · alan başına öneri (alıntı ve güvenle) · olası kopya uyarısı.
- Birincil: "Gözden geçir ve yayınla" (kataloğa taslak geçer) ya da "Reddet" (neden seçilir; nedenler arasında katalog kuralı ayrı seçenek).

O-06 · FATURALAMA VE PAKETLER ("/isletim/faturalama") — sekmeler: Faturalar · Ödeme bildirimleri · Paketler.
- Fatura: kurum · no · tutar ve para birimi · son ödeme · durum (Kesildi · Kısmen ödendi · Ödendi · İptal) · ödeme bildirimi var mı.
- Birincil: bildirim satırında "Ödemeyi onayla"; listede "Fatura kes".
- Paket değişikliği mevcut kurumları etkiliyorsa etkilenen sayı ve yazılı onay.

O-07 · YAYINLAR ("/isletim/yayinlar").
- Yayın: başlık · tür (sürüm notu, duyuru) · durum (taslak, yayında) · yayın tarihi · hedef (herkes, paket, rol) · okunma sayısı. Şablonlar: tür, kanal, son değişiklik.
- Birincil: "Yeni yayın" → önizle → "Yayınla" (onay adımıyla).

O-08 · SİSTEM ("/isletim/sistem") — sekmeler: Sağlık · İşler · Denetim · Geri bildirim · Veri aktarımı.
- Sağlık: bileşen durumu, son hata oranı, kanal durumu; ölçülemiyorsa "bilinmiyor" yazar (sahte "çalışıyor" yok).
- İşler: arka plan işleri — son koşu, sonuç, bekleyen; "Yeniden çalıştır".
- Denetim: kim, ne zaman, hangi kurumda ne yaptı.
- Yapay zekâ yönetimine bağlantı.

O-09 · YAPAY ZEKÂ YÖNETİMİ ("/isletim/yapay-zeka") — sekmeler: Sağlayıcılar (model, durum; anahtarın ADI, değeri değil) · İstemler (iş türü, etkin sürüm, geçmiş) · Kullanım (kurum × iş türü: çağrı, maliyet, kota, hata oranı, öneri kabul oranı).
- Birincil: istem sürümünü "Etkinleştir" (önce örnek belgeyle dene).
- Kotası tanımsız kurum listede işaretli.

ÇERÇEVELER: dokuz ekran masaüstü · O-01 boş ve ekip görünümü · O-02 liste + kurum kartının dört sekmesi + "Kurum olarak görüntüle" gerekçe penceresi · O-04 liste + program sayfası + yayın engeli · O-05 kuyruk satırı öneri kartlarıyla · koyu tema: O-01 ve O-03.

KABUL ÖLÇÜTLERİ
- İşletim ekranlarında "kurum" her zaman müşteri, hibeyi veren her zaman "fon kurumu".
- Hiçbir açılır listede 50, 100 ya da 1000 kurum önceden yüklü değil; arama var.
- Sır değeri hiçbir çerçevede açık yazılı değil.
````

## T13 · Uçtan uca tıklanabilir akışlar

````text
ADIM T13 — Çizilmiş çerçeveleri altı tıklanabilir akışa bağla. Yeni ekran çizme; eksik ara durum varsa söyle ve yalnız onu ekle. Aşağıdaki akışlar ek 4'teki (kullanıcı yolculukları) bir yolculukla çelişiyorsa çelişkiyi söyle.

AKIŞ 1 · Yeni kurumun ilk günü (Elif, Yönetici)
Protokol e-postası → Protokol: "Onayla ve başla" → Ana Sayfa (üç kurulum adımı) → Kurum profili: "Eksikleri tamamla" → Ekip: "Davet et" → Hibe Keşfet → Hibe Çağrısı: "Başvuruya başla" → Hibe Dosyası (boş Özet).

AKIŞ 2 · Başvurudan karara (Mert, Proje Sorumlusu)
Ana Sayfa kartı "3 zorunlu belgeyi yükle" → Hibe Dosyası › Belgeler → yükleme → "Tamamlandı. Sıradaki: Fon kurumuna gönderdim" → Başvuru ve karar → gönderim beyanı → "Sıra: Fon kurumunda" → "Kararı gir" (kabul) → aşama Sözleşme'ye geçer.

AKIŞ 3 · Sözleşmeden projeye (Mert)
Hibe Dosyası › Proje planı: "Sözleşmeyi yükle" → öneriler gelir → satır satır Kabul · Düzelt · Reddet → "Planı onayla ve projeyi başlat" → Proje (Özet) → başlıkta hibe dosyası etiketi.

AKIŞ 4 · Telefonda masraf (Can, Üye; 375)
Alt çubuk "+" → Masraf → kamera → tutar → "Kaydet" → "Kaydedildi. Bir masraf daha" → çevrimdışı hali → Zeynep (Finans Sorumlusu, masaüstü): Finans › Belge bekleyenler → hareket paneli → "Kesinleştir".

AKIŞ 5 · Rapor ve dilim (Mert, sonra Zeynep)
Gelen Kutusu "1. dönem raporu 20 gün içinde" → Hibe Dosyası › Raporlar → "Raporu hazırla" → "Gönderdim" → (danışman onayı) → dilim "Tahsil edildi" → Finans › Tahsilatlar'da aynı kayıt.

AKIŞ 6 · Danışmanın günü (Selin, Danışman)
Masa › Bende ilk satır → Hibe Dosyası (danışman şeridi) › Belgeler: "Onayla" / "Revizyon iste" → "Tamamlandı. Sıradaki: …" (başka kurumun işi) → Dosyalar (aşama süzgeci) → Hibe Kataloğu: "Çağrı ekle" → öneriler → "Yayınla".

HER AKIŞ İÇİN YAZ: adım sayısı · tam sayfa geçişi sayısı · açılan pencere sayısı · kullanıcının aynı bilgiyi iki kez girdiği yer (olmamalı).

KABUL ÖLÇÜTLERİ
- Her adımdan sonra kullanıcıya sıradaki söyleniyor.
- Hiçbir akışta kullanıcı listeye dönüp yeniden tıklamak zorunda kalmıyor.
- Akış 1'de parola bir kez giriliyor, paket bir kez seçiliyor.
````

## D1–D3 · Denetim istemleri

Her üç dört adımda bir ve teslimden önce sırayla çalıştırın.

````text
DENETİM D1 — Tutarlılık. Çizim yapma; yalnız denetle ve tablo olarak raporla, sonra onayımla düzelt.
Bütün çerçeveleri tara ve şu ihlalleri çerçeve adıyla listele:
1. Birden çok birincil düğme.
2. Kayıt başlığında "Sıra: …" satırı eksik.
3. Para birimi kodu olmayan tutar; "₺" simgesi; farklı para birimlerinin tek toplamı.
4. Tıklanamayan sayı kartı ya da kayıt adı.
5. Pencere içinde pencere; panelden açılan ikinci panel; sekme içinde sekme; üç izinli durum dışında pencere.
6. Aynı işi yapan iki farklı bileşen (iki ayrı tablo, başlık, boş durum, onay biçimi).
7. #123B63 ailesi ve durum renkleri dışında renk; mavi, çivit, mor.
8. "Hitprot", "PLATFORM", açılım satırı, "Testte", müşteri anlamı dışında "kurum".
9. Robot, değnek, ışıltı simgesi; kural tabanlı işte marka işareti.
10. Kaynağı olmayan kart, grafik ya da sayı; belgelerde olmayan alan, sütun, sekme, eylem.
Her ihlal için: çerçeve · ihlal · önerilen düzeltme.
````

````text
DENETİM D2 — Durum kapsamı. Çizim yapma; tablo üret.
Satırlar: 36 ekran (K-01…K-24, O-01…O-09, G-01…G-03). Sütunlar: boş · ilk kullanım | boş · süzgeç | yüklenme | hata | yetkisiz | salt okunur kurum | kapalı kayıt | danışman görünümü | telefon 375 | koyu tema.
Her hücre: "çizildi" (çerçeve adıyla) · "gerekmiyor" (neden) · "EKSİK".
Sonunda EKSİK hücreleri öncelik sırasıyla listele: önce K-05, K-07, K-09, K-12, K-01.
````

````text
DENETİM D3 — Erişilebilirlik ve yoğunluk. Çizim yapma; raporla.
1. Karşıtlık: bütün metin/zemin ve simge/zemin çiftleri, açık ve koyu temada; 4.5:1 altındakiler (büyük metinde 3:1).
2. Renkle tek başına anlam taşınan yerler (durum rozeti, takvim türü, risk işareti, grafik).
3. Odak sırası: K-05, K-09 paneli, komut paleti ve yazılı onay penceresi için sıra numaralı gösterim; panel ve pencere odağı tutuyor mu, kapanınca geri veriyor mu.
4. Dokunma hedefi 24 px altındaki öğeler; telefonda 44 px altındaki birincil eylemler.
5. Bilgi yoğunluğu: ilk görünümde 9'dan çok temel bilgi öğesi olan ekranlar; 7'den çok sütunlu tablolar; ilk görünümde 7'den çok alanlı formlar.
6. 1280 genişlikte taşan ya da kırpılan çerçeveler.
````

## H1 · Teslim paketi

````text
TESLİM H1 — Bu tasarımı bir geliştirme ekibine (Claude Code) teslim edilecek pakete dönüştür. Hedef: tek bir React kabuğu. Kod yazma; belirtim ve dışa aktarım üret.

1. BELİRTEÇLER: bütün renk, yazı, boşluk, köşe, gölge, hareket, yoğunluk değerleri CSS değişkeni olarak, "--apya-" önekiyle; açık ve koyu tema ayrı; tokens.css'teki adlarla eşleşen adlar aynen kalsın, yeni olanlar "YENİ" diye işaretlensin; kaldırılan mavi/çivit/mor aileleri "KALKTI" diye listelensin.
2. BİLEŞEN ENVANTERİ: 23 ortak bileşen ve temel denetimler için — ad · amaç · girdiler · durumlar · varyantlar · klavye davranışı · "ne zaman kullanılmaz" · kullanıldığı ekranlar.
3. EKRAN HARİTASI: 36 ekran için — kimlik · adres · sayfa türü · sekmeler ve adres parametresi · kullandığı bileşenler · çizilmiş durum çerçeveleri.
4. EYLEM HARİTASI: her ekrandaki birincil ve ikincil eylemler — etiket · hangi durumda görünür · engel nedeni metinleri · sonrası ("Tamamlandı. Sıradaki: …").
5. METİN DÖKÜMÜ: bütün arayüz metinleri (başlık, düğme, boş durum, hata, engel nedeni) anahtar–Türkçe değer tablosu olarak; koda gömülmeyecek.
6. SAPMALAR: belgelerden (ek 1–4) saptığın her yer ve nedeni; "ÖNERİ" diye işaretlediğin her ek.
7. AÇIK KARARLAR: iki seçenek çizdiğin konular (nötr renkler, 7/5 öğeli menü, kabuk ayrımı, Proje › Finans, görevde inceleme) — seçilen ve seçilmeyen çerçeveler.
8. ÇİZİLMEYENLER: kapsam dışı bırakılan her şey.

Paketi tek belge olarak ver; ayrıca çerçeveleri ve bileşenleri dışa aktarılabilir biçimde hazırla.
````
