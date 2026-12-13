// [beklenen, cümle] — katalogdaki yazılışların AYNISI değil
exports.pos=[
['gorev-ekle','yeni bir görev açmak istiyorum'],['gorev-ekle','görev oluşturma nerede'],['gorev-ekle','iş ekle'],['gorev-ekle','nasıl görev girerim'],['gorev-ekle','gorev eklicem nasil'],
['gorev-ata','görevi arkadaşa nasıl veririm atama'],['gorev-ata','işi başkasına devretmek istiyorum'],['gorev-ata','görev sorumlusunu nasıl seçerim'],['gorev-ata','gorev atama'],['gorev-ata','birine iş ata'],
['takvim','takvim nerede'],['takvim','takvime nasıl bakarım'],['takvim','ajandamı göster'],['takvim','takvimimi bulamıyorum'],['takvim','takvm'],
['geciken-gorev','gecikmiş işlerim neler'],['geciken-gorev','hangi görevler gecikti'],['geciken-gorev','günü geçmiş görev var mı'],['geciken-gorev','geciken işler'],['geciken-gorev','gecikenler'],
['hafta-gorev','bu hafta bitecek görevler'],['hafta-gorev','bugün ne yapmam lazım görev'],['hafta-gorev','haftalık işlerim'],['hafta-gorev','bu haftaki görevler'],['hafta-gorev','hafta sonuna kadar neler bitmeli'],
['bana-gorev','üstümde kaç iş var'],['bana-gorev','bana atanan görevler'],['bana-gorev','benim işlerim neler'],['bana-gorev','kaç görevim var'],['bana-gorev','üzerimdeki görevler'],
['proje-ekle','proje eklemek istiyorum'],['proje-ekle','yeni proje'],['proje-ekle','nasıl proje açılır'],['proje-ekle','proje olusturma'],['proje-ekle','projeyi nereden eklerim'],
['proje-butce','projenin bütçesi nerede'],['proje-butce','bütçeyi nasıl görürüm'],['proje-butce','bütçe durumu'],['proje-butce','butceye bakmak istiyorum'],['proje-butce','proje bütçesi'],
['riskli-proje','riskte olan projeler'],['riskli-proje','hangi projem tehlikede'],['riskli-proje','projelerin durumu ne'],['riskli-proje','riskli proje var mı'],['riskli-proje','kaç proje risk altında'],
['hibe-gor','hibeleri nereden bulurum'],['hibe-gor','destek çağrılarını göster'],['hibe-gor','teşvikler nerede'],['hibe-gor','hibe listesi nerde'],['hibe-gor','çağrıları görmek istiyorum'],
['hibe-ilgi','bu hibeyle ilgileniyorum ne yapmalıyım'],['hibe-ilgi','hibeye ilgi göstermek'],['hibe-ilgi','ilgi bildirimi nasıl yapılır hibe'],['hibe-ilgi','hibeye nasıl başvururum'],['hibe-ilgi','desteğe başvurmak istiyorum'],
['uyum-puani','uyum skoru nedir'],['uyum-puani','hibedeki puan ne demek'],['uyum-puani','uyum yüzdesi ne anlama geliyor'],['uyum-puani','puan nasıl hesaplanıyor'],['uyum-puani','uyum ne demek'],
['uygun-hibe','bize uygun destek var mı'],['uygun-hibe','uygun teşvik'],['uygun-hibe','firmama uygun hibe'],['uygun-hibe','yeni çağrı var mı'],['uygun-hibe','uygun hibeler'],
['basvuru-durum','başvurum ne oldu'],['basvuru-durum','başvurunun sonucu çıktı mı'],['basvuru-durum','başvuru hangi aşamada'],['basvuru-durum','basvurularim'],['basvuru-durum','başvurularımı göster'],
['son-basvuru','son başvuru günü'],['son-basvuru','yakında biten hibeler'],['son-basvuru','başvuru bitiş tarihi ne zaman'],['son-basvuru','hibelerin son tarihi'],['son-basvuru','başvuru için son gün'],
['kurum-doldur','şirket bilgilerini nereye gireceğim'],['kurum-doldur','kurum bilgisi doldurma'],['kurum-doldur','firma bilgilerimi güncellemek'],['kurum-doldur','kurumsal veriler nerede'],['kurum-doldur','kurum verisi ekle'],
['eksik-bilgi','eksik bilgilerim neler'],['eksik-bilgi','eksiğim ne'],['eksik-bilgi','kurumda eksik ne var'],['eksik-bilgi','neler eksik'],['eksik-bilgi','eksik veriler'],
['gider-ekle','harcama girmek istiyorum'],['gider-ekle','masrafı nereden giriyorum'],['gider-ekle','gider kaydı oluştur'],['gider-ekle','masraf ekleme'],['gider-ekle','gider nasıl girilir'],
['fis-foto','fişin fotoğrafını çekip yüklemek'],['fis-foto','makbuz fotoğrafı'],['fis-foto','fiş ekle'],['fis-foto','foto ile fiş'],['fis-foto','makbuzu nasıl girerim'],
['fatura-ekle','fatura girmek istiyorum'],['fatura-ekle','faturayı nereden eklerim'],['fatura-ekle','fatura oluştur'],['fatura-ekle','yeni fatura girişi'],['fatura-ekle','fatura kaydı'],
['gelir-ekle','tahsilat nasıl girilir'],['gelir-ekle','gelir kaydı ekle'],['gelir-ekle','gelir girişi yeni'],['gelir-ekle','geliri nereden ekliyorum'],['gelir-ekle','gelir oluştur'],
['belge-yukle','dosya yüklemek istiyorum'],['belge-yukle','evrak ekle'],['belge-yukle','doküman nasıl yüklenir'],['belge-yukle','belge yükleme nerede'],['belge-yukle','belge ekleyemiyorum'],
['bildirim-tercih','bildirimleri nasıl kapatırım'],['bildirim-tercih','bildirim ayarları'],['bildirim-tercih','uyarıları kapat'],['bildirim-tercih','bildirim tercihi'],['bildirim-tercih','çok bildirim geliyor değiştir'],
['paket-yukselt','paket yükseltme'],['paket-yukselt','üyeliğimi yenilemek istiyorum'],['paket-yukselt','aboneliği büyüt'],['paket-yukselt','paketi nasıl değiştiririm'],['paket-yukselt','üst pakete yükselt']];
// cevabı OLMAYAN: kesin cevap verilmemeli. 'konu' = tanıdığı konu varsa konu kartı beklenir
exports.neg=[['fatura nasıl silinir','FATURA'],['proje iptal etme','PROJE'],['görev excel indir','GOREV'],['gideri sil','GIDER'],['belge yazdır','BELGE'],['hibe pdf indir','HIBE'],['projeyi kaldırmak istiyorum','PROJE'],['takvimi yazdır','GOREV'],['gelir kaydını silmek','GELIR'],['faturayı iptal et','FATURA'],
['maaş bordrosu nasıl yapılır',null],['hava nasıl',null],['personel izni girmek',null],['şifremi unuttum',null],['telefon numaranız nedir',null],['logo nasıl değişir',null],['merhaba',null],['teşekkürler',null],['sözleşme imzalama',null],['döviz kuru kaç',null],['stok takibi',null],['kimsin sen',null],['asdfgh',null],['vergi dairesi',null],['toplantı notu',null],['kullanıcı davet et',null],['müşteri listesi',null],['rapor al',null],['dil ingilizce olsun',null],['sunucu hatası',null]];
