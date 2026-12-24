# I · Uygulama yol haritası

> Sözlük: [README.md](README.md). Süre verilmedi: canlı ölçüm ve ekip kapasitesi bilinmeden verilecek her süre uydurma olur. Sıra ve kapılar kesindir.

## 1. Fazlar

| Faz | Hamle | Amaç | Çıkış kapısı |
|---|---|---|---|
| **A** Ölç ve güvenceye al | 0 | Yedek kanıtı, saklama süresi, canlı kopyada ölçüm | Geri yüklenen kopya açıldı; ölçüm tablosu dolu |
| **B** Kaynağı dondur | 0 | Canlı son şemada; eski depo donuk; yeni depo eşit | Migration sayısı eşit; ADR-0002 yazıldı |
| **C** Taşın | 1 | Yeni kod, aynı veritabanı | İki prova sıfır farkla; kesim; 7 gün soğuma |
| **D** Sağlamlaştır | 2 | Sunucu, motor, dosya deposu, işçi süreci, gözlem | Mutabakat sıfır fark; geri yükleme denemesi yeni ortamda |
| **E** Temel | 3 | Bileşen seti, kabuk, API sözleşmesi, eylem altyapısı, kiracı kapsamı, bütünlük dilimi | İlk ekran yeni kabukta canlıda; elle süzgeç kapatma sıfır |
| **F1…F9** Dilimler | 3 | Ürünün alan alan yeniden kurulması | Her dilimin kendi ölçütü |

## 2. Faz ayrıntıları

### A · Ölç ve güvenceye al (P0)

| İş | Bağımlılık | Risk | Test | Kabul |
|---|---|---|---|---|
| A1 Yedek al, başka makinede geri yükle | Barındırma erişimi | Yedek alınamıyor | Uygulama kopyayla açılır | Giriş + bir belge indirme |
| A2 Denetim saklama süresini 3650 yap | — | — | Ertesi gün işçi günlüğü | Silinen satır yok |
| A3 Prova kopyasını dış dünyaya kapat | A1 | Unutulursa gerçek ileti | Giden istek kaydı | Sıfır dış istek |
| A4 Ölçüm sorguları ve dosya envanteri | A1, A3 | Kişisel veri | — | Her sıfır dışı sonuca karar |
| A5 Sunucu saat dilimi, parola anahtarının varlığı, kimlik sunucusu kullanımı | Barındırma erişimi | — | — | Üç yanıt yazılı |
| A6 Eski sistemde acil düzeltmeler (aşağıda §4) | Onay | Dondurmayı geciktirir | Mevcut testler | Her biri ayrı küçük değişiklik |

### B · Kaynağı dondur (P0)

| İş | Bağımlılık | Kabul |
|---|---|---|
| B1 Görev numarası dökümü | A1 | Döküm arşivde |
| B2 Bekleyen paketler canlıya; şema son sürümde | A1, B1 | Günlükte başarı satırı; migration sayısı eşit |
| B3 Onarım tohumlarının onardığı satır sayıları | B2 | Sayılar kayıtlı |
| B4 ADR-0002; eski depo donar | KARAR K-01, KARAR K-04 | Dondurma commit'i adlandırıldı |
| B5 Yeni depo dondurma noktasına eşitlenir | B4 | Şema testi yeşil |

### C · Taşın (P0)

| İş | Bağımlılık | Risk | Kabul |
|---|---|---|---|
| C1 SQL Server sağlayıcısı, başlangıç migration'ı, DbMigrator, Web giriş noktası | B5 | Yeni deponun en büyük eksiği | Uygulama kopyayla açılır |
| C2 Şema farkı aracı | C1 | Sağlayıcı ayrıntıları | Fark boş ya da açıklanmış |
| C3 Şifre çevirme aracı | A5, KARAR K-05 | Eski parola yok | Çözülen yüzde yüz ya da liste |
| C4 Sessiz açılış ve "ne yapardım" kipi | C1 | İşçi başına iş | Her işçide sayı okunur |
| C5 Mutabakat aracı ve altın ekranlar | A4 | Eksik ölçüt | Kurum başına rapor |
| C6 Prova 1 ve 2; geri dönüş denemesi | C1–C5 | Süre pencereye sığmaz | Sıfır fark; süre ölçüldü |
| C7 Duyuru, kesim, soğuma | C6, KARAR K-15, KARAR K-28 | — | 7 gün olaysız |

### D · Sağlamlaştır (P1)

| İş | Bağımlılık | Kabul |
|---|---|---|
| D1 Hedef sunucu, yedek düzeni, gözlem | KARAR K-03 | Geri yükleme denemesi yeni ortamda |
| D2 Açık uygulama saat dilimi | A5 | Farklı dilimli makinede aynı saat (test) |
| D3 İşçi sürecinin ayrılması | C7 | Web sürecinde işçi yok; her işin son koşusu görünür |
| D4 Motor değişimi (seçilirse) | KARAR K-02, C7 | Prova ×2; sayım, toplam, özet eşit |
| D5 Dosyaların nesne deposuna taşınması | D1 | Özet eşitliği yüzde yüz |
| D6 Testlerin gerçek motorla koşması | D4 | Sürekli tümleştirme yeşil |

### E · Temel (P1)

| İş | Bağımlılık | Kabul |
|---|---|---|
| E1 Bileşen seti ve yeni kabuk; eski sayfalar içinde açılır | C7, KARAR K-23 | Bir ekran yeni kabukta canlıda |
| E2 API sözleşmesi ve üretilen istemci | E1 | Yeni ekran elle yazılmış çağrı içermez |
| E3 Üç açık kiracı okuma yolu + mimari test | C7 | Elle süzgeç kapatma sıfır |
| E4 Eylem çözücü ve durum makineleri altyapısı | C7 | Bir kayıt türünde eylem tablosu testleri |
| E5 Bütünlük dilimi (G3.1) | A4 kararları | Onarım tohumları sıfır satır onarır |
| E6 Sayaç tablosu, sürüm damgası, kendi değişiklik geçmişi | E5 | Eşzamanlı numara testi; geçmiş ekranı yeni tablodan |

### F · Dilimler

| Dilim | İçerik | Bağımlılık | Kabul ölçütü |
|---|---|---|---|
| **F1** Ana Sayfa, Gelen Kutusu, arama (P1) | Bekleyen iş okuma modeli; üç başlangıç ekranının yerine tek ekran | E1, E4, KARAR K-21 | Sayfa tek sorguyla açılır; her satır kayda götürür; eski üç adres yönlendirilir |
| **F2** Hibe dosyası tek zincir (P1) | Tek dosya kaydı, saklanan aşama, tek proje kurma kapısı, kurumun danışmansız ilerlemesi | E4, E5, G3.4, KARAR K-18 | Bir dosya ilgiden kapanışa tek sayfada; proje kurulunca dilim ve bütçe bağlı; iki ayrı kurma yolu kalmaz |
| **F3** Proje ve görev (P1) | Tek taşıma komutu, geçiş kuralı, kapalı proje kilidi, proje görünürlüğü | E4, KARAR K-16, KARAR K-17 | İki taşıma yolu aynı sonucu verir; kapalı projeye yazılamaz |
| **F4** Finans tek defter (P1) | Para değer nesnesi, tek hareket defteri, tek gerçekleşme hesabı | G3.3, KARAR K-08–KARAR K-10, KARAR K-20 | Gerçekleşme tek yerden; karışık para birimli toplam yok; mutabakat kuruşu kuruşuna |
| **F5** Belge ve dosya (P2) | Tek dosya nesnesi, tek "istenen belge", form alanlarının gerçek hale gelmesi | G3.2, KARAR K-26 | Her dosyada özet; form dosya alanı gerçekten yükler |
| **F6** Kurum, kimlik, işletim kabuğu (P2) | Tek kurum kaydı, davet, etkin izin hesabı, kurum verisinin dışa aktarımı | G3.6, KARAR K-06, KARAR K-24 | Etkin izin kümesi öncesiyle eşit; kullanıcı daveti parolasız |
| **F7** Yapay zekâ öneri modeli (P2) | Tek öneri kaydı, tek iş hattı, onay katmanları | E2, KARAR K-22, KARAR K-27 | Müşteriye giden hiçbir çıktı onaysız yayınlanmaz; sağlayıcı gerçek adıyla kayıtlı |
| **F8** Bildirim hattı (P2) | Giden kutusu, teslim durumu, üç düzey | D3, G3.7 | Her bildirimin teslim durumu görünür; yinelenen gönderim sıfır |
| **F9** Kalıntı ve zaman (P3) | Kaldırılan modüllerin arşivi, zaman türleri, ad temizliği | G3.8–G3.10, KARAR K-07, KARAR K-25 | Kalıntı sütunu kalmaz; son tarihler günü değişmeden dönüşür |

Her dilimin ortak testleri: eylem tablosu · başka kurumun verisi dönmez · dönüşüm mutabakatı · altın yolculuk uçtan uca · eski adres yönlendirmesi.

## 3. Bağımlılık sırası

```mermaid
flowchart LR
  A[A Ölç] --> B[B Dondur] --> C[C Taşın] --> D[D Sağlamlaştır]
  C --> E[E Temel]
  E --> F1[F1 Ana Sayfa]
  E --> F2[F2 Hibe dosyası]
  E --> F3[F3 Proje ve görev]
  F3 --> F4[F4 Finans]
  F2 --> F4
  E --> F5[F5 Belge]
  E --> F6[F6 Kurum ve kimlik]
  F5 --> F7[F7 Yapay zekâ]
  D --> F8[F8 Bildirim]
  F4 --> F9[F9 Kalıntı ve zaman]
```

D ile E aynı anda yürüyebilir; D'nin motor değişimi (D4) sırasında şema değişikliği yapılmaz.

## 4. Kesimi beklemeden eski sistemde düzeltilmesi önerilenler

Bunlar bugün müşteriyi etkiliyor ve taşımayla ilgisiz. Her biri onay ister; hiçbiri uygulanmadı.

| # | Sorun | Kanıt |
|---|---|---|
| 1 | Ödeme penceresi kalan tutarı değil faturanın tamamını öneriyor | `P/Invoices/PaymentModal.cshtml.cs:63` |
| 2 | Formdaki "Dosya Yükleme" alanı dosya yüklemiyor | Rapor 04 |
| 3 | Sistem belge türlerinin alanları kurumlara görünmüyor | Rapor 04 |
| 4 | Başvuru aşamasını ilerleten uç kapısız | Rapor 01 |
| 5 | Kapalı projeye yazılabiliyor | Rapor 02, 03 |
| 6 | Sözleşme onayından kurulan projede dilim ve kaynak bağı oluşmuyor | Rapor 01 |
| 7 | Hibe tutarları sabit ₺ ile gösteriliyor | Rapor 01 |
| 8 | Kota satırı yoksa yapay zekâ kullanımı sınırsız | Rapor 06 |
| 9 | Kullanılmayan asistan ucu açık | Rapor 06 |
| 10 | Kurum listesinde saklanan betik çalıştırma olasılığı | Rapor 05 (DOĞRULANMADI) |

Dondurma kararıyla gerilim vardır: bu düzeltmeler dondurmadan **önce** yapılmalı, sonra yeni depoya eşitlenmelidir.

## 5. Riskler

| Risk | Önlem |
|---|---|
| İkinci sistem etkisi: yeniden tasarım büyüdükçe bitmez | Dilim canlıya çıkmadan sonraki başlamaz; her dilimin kapsamı kabul ölçütüyle sınırlı |
| Eski ve yeni ekranların uzun süre birlikte yaşaması | Kabuk önce; her dilim kendi eski sayfalarını kapatır |
| Tek kişilik karar darboğazı | Karar sicili; faz başında o fazın kararları toplu sorulur |
| Canlı ölçümün gecikmesi | A fazı başka hiçbir şeyi beklemez |
