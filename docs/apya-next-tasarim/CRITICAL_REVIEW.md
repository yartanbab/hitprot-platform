# J · Eleştirel değerlendirme

> Sözlük: [README.md](README.md). Bu belge brifingi ve bu çalışmanın kendi önerilerini sorgular.

## 1. Nerelerde haklısınız

| Görüş | Neden doğru (kanıt) |
|---|---|
| Ürün modül ezberletiyor | Menüde 36'ya varan öğe, üç ayrı başlangıç ekranı, aynı hibe için dört aşama ekseni (rapor 01, 08) |
| Sonraki adım sistem tarafından söylenmeli | Sonraki eylemi hesaplayan iki ayrı ve çelişen kural var (rapor 01) |
| Pano modüllerin küçük kopyası olmamalı | Üç pano aynı sayıları farklı hesaplıyor (rapor 08, 09) |
| Yeni depoda altyapı serbestçe değişebilmeli | Çerçeve zaten yeniden yazıldı; ikinci sağlayıcı, jQuery kabuğu ve web içindeki işçiler taşınmaya değmez |
| En önemli unsur verinin sağlıklı geçmesi | Kaynak veride düzenli onarım gerektiren bozulmalar ve geri alınamayan toplu güncellemeler var (rapor 07 §8, §9) |
| Yapay zekâ her yere zorlanmamalı | Yedi çalışan kullanımın hepsi belge ve metin okuma işidir (rapor 06) |

## 2. Nerelerde yanılıyor olabilirsiniz

1. **Sorunun ağırlık merkezi gezinme değil doğruluk.** Müşterinin güvenini sarsan şeyler yanlış sayılardır: karışık para birimli toplamlar, sekiz ayrı gerçekleşme hesabı, üç kez girilen tahsilat, faturanın tamamını öneren ödeme penceresi. Yeni bir menü bunların hiçbirini düzeltmez. Bu yüzden yol haritasında finans ve hibe zinciri, görsel yenilikten önce gelir.
2. **"Her şeyi değiştirebiliriz" ile "veri sağlıklı geçsin" birbirine karşı çalışır.** Aynı anda değişen her şey, bir fark çıktığında nedenini bulmayı zorlaştırır. Serbestlik vardır ama sırayla kullanılmalıdır.
3. **Role göre ayrı çalışma alanları ürünü bölebilir.** Küçük kurumlarda bir kişi üç rolü birden taşır. Öneri: tek kabuk; rol yalnız Ana Sayfa'nın içeriğini ve görünen eylemleri değiştirir.
4. **Altı kullanıcı tipi bugünkü müşteriye fazla olabilir.** Kurum başına kullanıcı sayısı ölçülmedi. Bir-iki kişilik kurumlar çoğunluktaysa "koordinatör" ve "personel" ayrımı yük olur.
5. **Kullanıcı davranışına dair elimizde veri yok.** Brifing "kullanıcı davranışına dayan" diyor; ürün kullanım ölçümü yok denecek kadar az. Bu çalışmadaki yolculuklar koddan çıkarıldı, gözlemden değil.
6. **Danışmanın döngüde kalması 1000+ kurum hedefiyle çelişir.** Bugün kurum, danışman işlem yapmadan başvuruyu ilerletemiyor (rapor 01). Tasarım değişmeden ölçek gelmez; bu bir ekran değil iş modeli kararıdır (KARAR K-18).
7. **Açılış sayfası kararı (`/Makro`) yeniden açılıyor.** Bu çalışma tek Ana Sayfa öneriyor; önceki kararınızla çelişir. Kullanım ölçülmeden değiştirilmemeli (KARAR K-21).

## 3. Hangi öneriler gereksiz ya da erken

| Öneri | Neden |
|---|---|
| Çalışma geçmişi ayrı sayfa olarak | "Son görüntülenenler" aynı ihtiyacı karşılar |
| Geniş menü özelleştirme | Yedi öğeli menüde gerek kalmaz; gizle ve iğnele yeter |
| Dağıtık önbellek, ileti aracısı, ayrı arama motoru, mikroservis | Ölçülmüş bir darboğaz yok |
| Veritabanı düzeyinde satır güvenliği | Değerli ama P3; önce koddaki kapsam düzeltilmeli |
| Tablo adlarının temizliği | Kullanıcıya faydası sıfır; yalnız modül yeniden yazılırken |
| Her yerde yapay zekâ asistanı | Kararınız zaten dış yapay zekâsız iç asistan yönünde |
| PostgreSQL'e geçiş | Gerekli değil, tercihtir; boyut ve maliyet ölçülmeden kesinleştirilmemeli |
| Yeni tek kabuğun tamamı | Değerli ama en pahalı kalem; kullanıcının ilk hissedeceği fayda doğru sayılardır |

## 4. Gözden kaçan önemli ihtiyaçlar

| İhtiyaç | Bugün |
|---|---|
| **Kanıtlanmış yedek ve geri yükleme** | Belgelenmiş adım yok |
| Kişisel verilerde saklama ve imha | Silinmiş kurumun verisi duruyor; ekrandaki "kalıcı" sözü doğru değil |
| Kurumun ayrılması ve verisini alması | Yol yok |
| Kullanıcı daveti | Yok; yönetici parola belirliyor |
| Destek araçları | Bürünme var; gerekçe ve süre yok |
| Gözlem | Kesinti ve yavaşlık görünmüyor; sağlık göstergesi sabit |
| E-postanın gerçekten ulaşması | Teslim kaydı yok; canlıda çalıştığı doğrulanmadı |
| Ürün kullanım ölçümü | Hangi ekranın kullanıldığı bilinmiyor |
| Güvenlik borcu | Sır değişimi gecikmiş; işletim hesaplarında iki adımlı giriş yok |
| İlk kurulum deneyimi | Yeni kurum boş ekranlarla karşılaşıyor |
| Erişilebilirlik ve mobil | Sistemli bir denetim yok |
| Eşzamanlı düzenleme | Çoğu ekranda son yazan kazanır |
| Abonelik öz hizmeti | Ödeme ve yenileme elle |

## 5. Daha iyi bir çözüm var mı

Brifingin istediği "kapsamlı yeniden tasarım" yerine **aynı hedefe daha az riskle varan yol**: önce taşın, sonra dört omurgayı düzelt (eylem modeli, hibe dosyası → proje zinciri, tek para defteri, tek Ana Sayfa), geri kalan ekranları omurga oturduktan sonra dilim dilim yenile. Kullanıcı açısından sonuç aynıdır; fark, her adımın tek başına canlıya çıkabilmesi ve geri alınabilmesidir.

Tek seferde yeniden yazıp tek gecede taşımak yalnız canlı müşteri yokken doğru olurdu.

## 6. Henüz verilmemesi gereken kararlar

| Karar | Neyi beklemeli |
|---|---|
| Veritabanı motoru (KARAR K-02) | Veritabanı boyutu, sunucu maliyeti |
| Zaman dönüşümü (KARAR K-25) | Sunucu saat dilimi |
| Şifreli alanların kaderi (KARAR K-05) | Şifreli satır sayısı, parolanın varlığı |
| Saklama süreleri, imha, yurt dışı aktarım (KARAR K-13, KARAR K-27) | Hukuk görüşü |
| Açılış sayfası (KARAR K-21) | Kullanım ölçümü |
| Proje bazlı görünürlük ve altı rol (KARAR K-16) | Kurum başına kullanıcı sayısı |
| Çok kurumlu tek kimlik (KARAR K-24) | Gerçek talep |
| Kesim tarihi (KARAR K-28) | İki başarılı prova |

## 7. En büyük riskler

**Teknik**

1. Geri yüklenebilir yedeğin olmaması.
2. Canlı şemanın yeni modelle hiç karşılaştırılmamış olması.
3. Tarihlerin iki motorda farklı anlamda saklanması; motor ya da sunucu değişirken sessiz 3 saatlik kayma.
4. Kiracı süzgecinin yaklaşık 80 yerde elle kapatılması; her yeniden yazım bir sızıntı fırsatıdır.
5. Şifreli alanların sessizce okunamaz hale gelmesi.
6. Testlerin gerçek veritabanı motorunda koşmaması.
7. Prova ortamından gerçek müşterilere ileti gitmesi.

**Ürün**

1. Yeniden tasarımın büyüyüp bitmemesi; bu sırada eski sistemin de değişmeye devam etmesi.
2. Danışmana bağımlı akışın ölçeklenmemesi.
3. Müşterinin alıştığı düzenin bir günde değişmesi.
4. Hukuki görüşlerin gecikmesi yüzünden yapay zekâ ve saklama kararlarının askıda kalması.
5. Bütün kararların tek kişide toplanması.

## 8. Bu çalışmanın sınırları

- Canlı veriye bakılmadı; veri sağlığına dair her sayı eksiktir.
- Hiçbir performans ölçümü yapılmadı; performans önerilerinin kazancı **TAHMİN**'dir.
- Yolculuklar koddan çıkarıldı; gerçek kullanıcıyla doğrulanmadı.
- Rakip taraması herkese açık kaynaklara dayanır.
- Yeni depo yalnız okundu; oradaki oturumun güncel planı bu belgelerle çelişebilir.
- Bazı bulgular alt denetim raporlarından aktarıldı ve tek tek yeniden doğrulanmadı; "ŞÜPHE" ve "DOĞRULANMADI" etiketleri bunun içindir.
