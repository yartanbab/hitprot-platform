# On beş soru

> Kısa yanıtlar. Gerekçe ve kanıt ilgili belgede.

| # | Soru | Yanıt | Ayrıntı |
|---|---|---|---|
| 1 | Ana navigasyon nasıl olmalı? | Kurum için yedi öğe: Ana Sayfa · Hibeler · Projeler · Görevler · Takvim · Finans · Belgeler; altta Ayarlar. Üst çubukta arama, "+ Yeni", Gelen Kutusu, Asistan. PARGETTO için ayrı işletim kabuğu. Alt menü yok; ayrıntı sekmededir | D §2–§4 |
| 2 | Girişte ilk ne görülmeli? | Tek Ana Sayfa. İlk satır: "Sıradaki işin". Rol içeriği değiştirir, sayfayı değil | D §7 |
| 3 | Ana pano nasıl olmalı? | Beş bölüm: sıradaki iş · bekleyenler (bende, başkasında) · yaklaşan tarihler · risk altında · genel durum. Grafik duvarı değil iş listesi; her satır kayda götürür | D §7 |
| 4 | Sonraki işlem nasıl tahmin edilmeli? | Tahmin değil kural: durum makinesi + rol + eksikler + son tarih. Sunucu her kayıtla `eylemler` listesini döndürür; en fazla bir birincil eylem. Seçim sırası: engeli kaldıran → en yakın son tarih → akışın sonraki adımı → eksik tamamlama | D §8, H §8 |
| 5 | Sayfalar nasıl bağlanmalı? | Kayıt başlığı (üst kayıt, aşama, sahip) + ilgili kayıtlar + geldiğin yere dönüş. Bildirim ve arama doğrudan kayda götürür | E, D §13 |
| 6 | Hangi modüller birleşmeli? | Üç pano → Ana Sayfa · ilgi, başvuru, karar, sözleşme, rapor → hibe dosyası · gider, gelir, tahsilat → para hareketi · iki dilim tablosu → tek defter · üç "istenen belge" yapısı → tek kavram · kiracı, profil, firma → kurum | D §9, H §7 |
| 7 | Hangileri ayrı kalmalı? | Hibe kataloğu (platform verisi) ile kurumun dosyaları · proje ile hibe dosyası (her proje hibeli değildir) · işletim kabuğu ile kurum kabuğu · herkese açık sayfalar | D §9 |
| 8 | Tekrar gösterilen bilgi ve çözümü? | Bütçe gerçekleşmesi en az sekiz yerde, aşama dört eksende, sayılar üç panoda ayrı hesaplanıyor. Çözüm: her bilginin tek sahibi ve tek okuma modeli; diğer ekranlar özet gösterir ve kaynağa götürür | D §10 |
| 9 | İşlem sayısı ve karar yükü nasıl azalır? | Birincil eylem tek düğme · varsayılanlar bağlamdan dolar (proje, para birimi, kalan tutar) · sihirbaz yerine kademeli açılım · sözleşmeden plan önerisi · kurumun danışmanı beklemeden ilerleyebilmesi | C, F |
| 10 | Arka ucu ve veritabanını hafifleten tasarım kararları? | Ekran başına tek sorgu · sekmenin açılınca yüklenmesi · pano için okuma modeli · imleçli sayfalama · izinlerin sürüm sayacıyla önbelleği · işçilerin ayrı süreci · her istekteki sabit sorguların azaltılması. Kazançlar ölçülmeden **TAHMİN**'dir | G |
| 11 | Role göre çalışma alanı? | Aynı kabuk. Yönetici: genel durum ve onaylar · Proje Sorumlusu: projeleri ve gecikenler · Finans Sorumlusu: bekleyen ödemeler ve raporlar · Üye: kendi işleri · İzleyici: salt okunur özet · Danışman: işletim masası | D §6 |
| 12 | Yapay zekâ nerede? | Belgeden alan çıkarma, sözleşmeden plan, uygunluk açıklaması, rapor taslağı, fiş okuma. Her çıktı kaynağı ve güveniyle "öneri"dir; kullanıcı onaylar. Müşteriye giden hiçbir şey onaysız yayınlanmaz | D §11, H §14 |
| 13 | Kaybolmayı ne engeller? | Sabit kayıt başlığı · aşama şeridi · kalıcı adresler · "geldiğin yere dön" · son görüntülenenler · her türü arayan arama · anlamlı boş durumlar | D §13 |
| 14 | Rakiplerden ayrışan deneyim? | Keşiften kapanışa tek kayıt · Türkiye'deki programların künyesi ve kuralları · "neden uygun, neden değil" açıklaması · sözleşmeden otomatik plan · danışman ve kurumun aynı dosyada çalışması · son tarihin kuralıyla gösterilmesi. Türkiye'de bu kapsamda bir ürün **bulunamadı**; yok demek değildir | Rapor 11 |
| 15 | Bugün yeniden başlasaydın? | Tek omurga: **hibe dosyası → proje → para**. Katalog platform verisi, gerisi kuruma ait. Her kayıt kendi sonraki adımını söyler. Para her yerde tutar + para birimi. Tek kabuk, tek API, tek veritabanı motoru, ayrı işçi süreci. Kurum danışmansız ilerler; danışman onaylar. İlk günden yedek, gözlem ve kiracı testleri | H |
