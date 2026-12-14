# Apya Asistan — iç asistan kurgusu

**Tarih:** 2026-12-13 · **Jira:** APL-1223 · **Durum:** TASLAK, onay bekliyor
**Kullanıcı kararları (2026-12-13):**
1. Sorular dış bir yapay zekâya gönderilmez; cevap sistemin içinden gelir. Önce temel işlevler, sonra tüm ayrıntılar.
2. Eksik ya da yanlış harfi anlar: ya doğrudan yönlendirir ya "bunu mu demek istediniz?" der.
3. Her soruya mutlaka bir karşılık verir, konular arasında ilişki kurar.
4. Geri bildirim alır, öğrenir, zamanla daha doğru sonuç verir.

## 1. Özet

Kullanıcı nasıl yazarsa yazsın, asistan soruyu **bizim hazırladığımız sorularla** eşleştirir ve **bizim yazdığımız cevabı** ya da sistemdeki canlı rakamı gösterir. Emin olduğunda doğrudan cevaplar, kararsızsa sorar, tanımadığında en yakın yere götürür ve soruyu merkeze taşır.

| Tür | Kullanıcı yazar | Asistan |
|---|---|---|
| Nasıl yapılır | "masrf nerden grilir" | "Gider ekleme" adımları + pencereyi açan düğme |
| Canlı bilgi | "gecken gorvlerim" | "3 göreviniz gecikti" + listeye bağlantı |
| Takip | "peki nasıl silerim" (faturadan sonra) | Konunun hâlâ fatura olduğunu bilir |

Dışarı veri çıkmadığı için KVKK yurt dışı aktarım izni, sağlayıcı anahtarı, kota ve soru başı maliyet yoktur.

**Ne öğrenir, ne öğrenemez?** Hangi yazılışın hangi cevaba gittiğini kendisi öğrenir. **Yeni cevap metnini kendisi yazmaz**; onu insan yazar. Bu sayede uydurma cevap da çıkmaz.

## 2. Esnek anlama

```
"fatra nasl eklrim"
  1. Sadeleştir    küçük harf, Türkçe harf katlama, uzatılmış harfleri kısaltma
  2. Düzelt        fatra → fatura · nasl → nasıl · eklrim → ekle
  3. Anlamlandır   konu: FATURA · eylem: EKLE
  4. Puanla        24 hazır soru ve eş yazılışlarıyla karşılaştır
  5. Karar ver     eminse cevap, kararsızsa sor
```

- **Eksik, fazla, yanlış ve yer değiştirmiş harf** tolere edilir: 4–6 harfli kökte 1, daha uzunda 2 hata. 3 harfli terimlerde (fiş, KDV) hata kabul edilmez; yoksa alakasız kelimelere takılır.
- **Ekler serbesttir:** yalnız kelimenin başı karşılaştırılır ("faturalarımızı" = fatura).
- **Eş anlamlılar:** masraf = harcama = gider, teşvik = destek = çağrı = hibe, iş = görev.
- **Eylem ayrıdır:** "faturayı sil" sorusuna "fatura ekle" cevabı verilmez.
- **Ne anladığını söyler:** düzeltme yaptıysa üstte "«fatura ekleme» olarak anladım" yazar, yanında "Bunu sormadım" bağlantısı durur.

### Denendi mi?

Evet, küçük bir denemeyle (`deneme/`, ürün kodu değil). Biri dışında hiçbir cümle hazır sorulardaki yazılışla aynı değil.

| Cümleler | Sayı | Doğrudan doğru | 3 aday içinde | Toplam | Kesin ama yanlış |
|---|---|---|---|---|---|
| Düzgün yazılmış | 120 | %95,0 | %5,0 | %100 | 0 |
| Cümlede 1 yazım hatası | 1.200 | %90,3 | %7,3 | %97,6 | %0,3 |
| Cümlede 2 yazım hatası | 1.200 | %87,8 | %7,8 | %95,6 | %0,4 |
| Sonradan eklenen yeni cümleler, düzgün | 48 | %93,8 | %4,2 | %97,9 | 0 |
| Aynı yeni cümleler, 2 yazım hatası | 480 | %83,5 | %7,5 | %91,0 | 0 |
| **Her kelimesi bozuk**, elle yazılmış | 24 | %100 | — | %100 | 0 |
| Cevabı olmayan soru | 45 | — | — | — | 0 |

Kalan kısım boşta kalmaz, konu kartına ya da genel yönlendirmeye düşer (§3).

**Bu rakamlara ne kadar güvenilir?** Cümleleri de kataloğu da aynı kişi (ben) yazdı, yöntem bu cümlelerle ayarlandı ve katalog yalnız 24 soruluk. Gerçek kullanıcıda oran düşer. Deneme, yöntemin çalıştığını gösterir; canlı başarısını garanti etmez. Gerçek ölçüyü Faz 2'deki soru kaydı verecek. Sayfadan konu alma ve kayıt araması (§3–4) bu denemede yoktu.

## 3. Her soruya karşılık: beş basamak

Asistan hiçbir zaman yalnız "bilmiyorum" deyip bırakmaz. Yukarıdan aşağı ilk uyan basamak çalışır:

| # | Durum | Kullanıcı ne görür |
|---|---|---|
| 1 | Emin | Cevap + ilgili düğme |
| 2 | Kararsız | "Bunu mu demek istediniz?" — en çok 3 seçenek |
| 3 | Konuyu tanıdı, isteği tanımadı | **Konu kartı:** "Fatura silme için hazır cevabım yok. Faturayla ilgili şunları yapabilirsiniz: …" + Faturalar sayfası |
| 4 | Bir kayıttan söz ediliyor | Ctrl+K aramasının sonucu: eşleşen proje, görev, başvuru, fatura |
| 5 | Hiçbirini tanımadı | Bulunduğu sayfaya uygun sorular + **"Cevabı hazırlanınca haber ver"** |

**5. basamak soruyu gerçekten cevaba bağlar.** Düğme, soruyu var olan Geri Bildirim'e "Soru" türüyle kaydeder. Merkez yazınca kullanıcıya bildirim gider; bu akış sistemde zaten var (`FeedbackResponded`). Merkez aynı cevabı tek tıkla kataloğa ekler, sonraki soran anında görür.

Dürüst sınır: yazılmamış bir konunun cevabı **o an** verilemez. Verilen söz "boş çevrilmezsiniz ve cevabınız gelir"dir.

## 4. İlişki kurma

| İlişki | Nasıl | Örnek |
|---|---|---|
| **Konu** | Her soru bir konuya bağlı | Görev → oluştur, ata, gecikenler |
| **Sonraki adım** | Her cevabın altında elle seçilmiş 2–3 ilgili soru | Gider ekle → fişi fotoğrafla → bütçeye yansıması |
| **Takip sorusu** | Yeni soruda konu yoksa öncekinden taşınır | "Bana uygun hibe var mı?" → "son günü ne zaman?" |
| **Bulunulan sayfa** | Konu yoksa sayfadan alınır | Faturalar sayfasında "nasıl eklerim" → fatura |
| **Birlikte sorulanlar** | Faz 2'de kayıttan: A'dan sonra en çok B soruluyor | İlgili sorular gerçek kullanıma göre sıralanır |

Takip sorusu denemede 4 örnekte çalıştı: 2'sinde doğrudan cevap, 1'inde konu kartı, 1'inde aday listesi çıktı.

## 5. Öğrenme

### Neyden öğrenir?

| Kullanıcı ne yaptı | Anlamı |
|---|---|
| "Bunu mu demek istediniz?"de seçti | Bu yazılış = bu cevap. En güçlü işaret |
| "İşime yaradı" | Eşleşme doğru |
| "İşime yaramadı" | Eşleşme yanlış → hemen "Neyi arıyordunuz?" sorulur, seçimi doğru cevap sayılır |
| Cevap alamayıp soruyu başka türlü yazdı | Merkeze ipucu; kendiliğinden kural olmaz |

### Öğrendiğini kime uygular?

1. **Kişiye hemen:** Kullanıcı bir kez düzeltirse asistan ona aynı hatayı bir daha yapmaz.
2. **Herkese, onaylanınca:** Aynı yazılışı **3 farklı kullanıcı** aynı cevaba bağlarsa ya da merkez onaylarsa genel kural olur.
3. **Çelişirse sorar:** Kullanıcılar farklı cevaplar seçtiyse asistan ikisini de aday gösterir. Denemede "yeni çağrı var mı" ile "çağrıları görmek" böyle çakıştı.

### Neden bozulmaz?

- Kural yalnız **o yazılışı** etkiler, öteki soruların sonucunu değiştiremez. Yazılış kavramlarıyla saklandığı için aynı cümlenin hatalı yazımları da çoğunlukla yararlanır.
- Hazır soruların kendi metni hiçbir öğrenmeyle başka cevaba kaymaz.
- Bir kullanıcı bir yazılış için tek oy sayılır; tek kişi herkesin cevabını değiştiremez.
- İtirazlar onayların yarısını geçerse kural kendiliğinden kapanır. Merkez istediğini siler.
- Öğrenme yetki vermez: izin denetimi her cevapta yeniden yapılır.

Denemede 9 düzeltmeden sonra 168 düzgün cümlenin tamamı doğrudan doğru cevabı buldu (%94,6'dan %100'e); düzeltilen cümleler de bu 168'in içindedir. Aynı cümlelerin yazım hatalı hâllerinde kazanç küçük, 2–3 puan. Yani öğrenme asıl olarak **yeni söyleyişleri** kazandırır; yazım hatasını zaten §2 çözer.

### Merkez ekranı (`/Admin/Assistant`)

- **Cevap bekleyenler:** tanınmayan ve beğenilmeyen sorular, sıklığa göre gruplu. Yanında "cevap yaz" ve "var olan cevaba bağla".
- **Öğrenilenler:** onay bekleyen ve yürürlükteki kurallar; onayla, kapat.
- **Cevaplar:** merkezin eklediği cevaplar; sürüm beklemeden yayınlanır.
- **Karne:** doğrudan cevap, aday, konu kartı ve tanınmayan oranı; haftalık değişim. "Daha doğru sonuç veriyor mu?" sorusunun ölçüsü budur.

## 6. Hazır soru kataloğu

Kodda duran katalog (`MacroCatalog` ile aynı düzen) temel işlevleri taşır: anahtar, konu, soru, eş yazılışlar, cevap, gideceği yer, izin, ilgili sorular. Bağlantısı kırılan ya da izni yanlış yazılan cevabı test yakalar. Merkezin ekrandan yazdığı cevaplar buna eklenir.

### İlk içerik — 24 soru

| Alan | Nasıl yapılır (16) | Canlı bilgi (8) |
|---|---|---|
| Görev | Görev nasıl oluştururum? · Görevi birine nasıl atarım? · Takvimi nerede görürüm? | Geciken görevim var mı? · Bu hafta ne bitmeli? · Bana kaç görev atanmış? |
| Proje | Yeni proje nasıl açarım? · Proje bütçesini nereden görürüm? | Kaç projem riskte? |
| Hibe | Bana uygun hibeleri nerede görürüm? · Bir hibeye nasıl ilgi bildiririm? · Uyum puanı ne demek? | Bana uygun açık hibe var mı? · Başvurularım ne durumda? · En yakın son başvuru ne zaman? |
| Kurum bilgisi | Kurumsal verileri nasıl doldururum? | Hangi bilgilerim eksik? |
| Finans | Gider nasıl eklerim? · Fişi fotoğrafla nasıl girerim? · Fatura nasıl eklerim? · Gelir nasıl eklerim? | — |
| Belge ve hesap | Belge nasıl yüklerim? · Bildirim tercihlerimi nasıl değiştiririm? · Paketimi nasıl yükseltirim? | — |

Kasa ve cari soruları yazılmaz (ekranlardan gizlendi). Her cevap yazılırken ilgili ekran açılıp adımlar tek tek denenir.

**Canlı bilginin kaynağı** ekranların kullandığı servislerdir, yeni hesap yazılmaz: `TaskListSummaryDto` (`Overdue`, `DueIn7Days`, `AssignedToMe`), `ProjectsSummaryDto.AtRiskCount`, `GrantMyApplicationsDto` (`OpenCount`, `WaitingOnYouCount`, `NearestDeadlineDays`), `IGrantRecommendationAppService.GetMyRecommendationsAsync`, `IFirmDataAppService.GetMyGapsAsync`.

## 7. Mimari

```
Üst çubuk düğmesi → sağ panel (wwwroot/js/apya-assistant.js)
      ▼
IAssistantAppService          öneriler · sor · geri bildirim
      ▼
1. Öğrenilmiş kural (kişisel → genel)          ← Faz 2
2. AssistantMatcher (sözlük + yazım toleransı)  ← saf kod, veritabanına dokunmaz
3. Basamaklar: cevap → aday → konu → kayıt arama → haber ver
      ▼ yalnız gerektiğinde
Var olan AppService'ler: canlı bilgi · RecordSearch · Feedback
```

- **Yeri:** çekirdek modülde `Assistant` alanı. Yapay zekâ modülüne bağlı değil. Yeni modül ve paket yok.
- **Panel:** Ctrl+K paleti gibi hafif, sade JavaScript; her sayfada yüklendiği için React kullanılmaz. Durum işareti hazır `apya-mark`.
- **Hız:** denemede bir soru 1 milisaniyenin altında eşleşti.
- **Yetki:** izni olmayan soru önerilmez. Yine de sorulursa "Bu işlem için yetkiniz yok, kurum yöneticinize sorun"; paket kapsamıyorsa paket yükseltme bağlantısı.
- **Süresi dolmuş (salt okunur) kurum da sorabilir:** `ReadOnlyAllowedWrites` listesine eklenir. "Paketimi nasıl yenilerim?" en çok orada gerekir.

### Veri modeli (Faz 2, ŞEMA — onay ve iki migration)

| Tablo | Ne tutar |
|---|---|
| `AssistantQuestions` | Sorulan metin, anlaşılan kavramlar, sonuç basamağı, verilen cevap, geri bildirim, sayfa. Kurum ve kullanıcıya bağlı |
| `AssistantLearnedPhrases` | Yazılışın kavramları → cevap; onay ve itiraz sayısı; kişisel ya da genel |
| `AssistantArticles` | Merkezin yazdığı cevaplar: soru, eş yazılışlar, metin, bağlantı, izin, yayın durumu |

### Gizlilik

- Sorular yalnız kendi veritabanımızda durur. Panelde açıkça yazar: "Sorularınız asistanı geliştirmek için kaydedilir."
- Rakam ya da `@` içeren kelimeler (telefon, T.C. no, IBAN, e-posta) kayda girmeden atılır. Kişi adı yazılırsa kayıtta kalır; bu yüzden metin **90 günde silinir**, kural ve sayılar kalır.
- Soruyu yalnız soran kişi ve merkez görür. Genel kuralda kurum ya da kişi bilgisi bulunmaz.
- Soru metni adres satırına ve denetim kaydına yazılmaz (`DisableAuditing`).
- Aydınlatma metnine bir cümle eklenmesi gerekir; **hukuk görüşü alınmalı**.

## 8. Fazlar

| Faz | İçerik | Şema | Bitti sayılması için |
|---|---|---|---|
| **1a** (1 PR) | Esnek eşleştirici, sözlük, katalog, servis | — | §2'deki cümleler C# testinde aynı sonucu veriyor; kırık bağlantı ve izin testleri geçiyor |
| **1b** (1 PR) | Panel, 16 cevap, beş basamak, takip sorusu, "haber ver" | — | Her cevap tarayıcıda ve telefonda denendi |
| **2** (2 PR) | Soru kaydı, geri bildirim, kişisel ve genel öğrenme · merkez ekranı | **Var** | Düzeltilen soru ikinci kez doğru geliyor; tek kullanıcı genel kuralı değiştiremiyor |
| **3** (1 PR) | 8 canlı bilgi cevabı | — | Rakam ekrandakiyle aynı; yetkisiz kullanıcı ve başka kurum testleri |
| **4** (parça parça) | Modül modül tüm ayrıntılar; sıra "cevap bekleyenler" listesinden | — | Tanınmayan soru oranı düşüyor |

Faz 1'de geri bildirim henüz kaydedilmez; yalnız "haber ver" çalışır. Öğrenme Faz 2 ile açılır.

### Faz 1 gerçekleşmesi (13 Aralık 2026)

- İki karar kuralı eklendi: cümlede konu yok ama tanınmayan kelime varsa ("bugün hava nasıl") ve yalnız konu adı yazıldıysa ("görev") kesin cevap yerine adaylar sorulur. `deneme/` altındaki prototipte bu kurallar YOK; geçerli ölçüm `AssistantMatcher_Tests`.
- C# ölçümü (doğrudan / adaylarla birlikte / kesin yanlış): düzgün yazılmış 168 cümle %93,5 / %99,4 / %0 · bir hata %88,6 / %97,1 / %0,2 · iki hata %83,9 / %93,6 / %0,1.
- Sekiz canlı bilgi sorusu Faz 1'de yalnız ekrana götürüyordu; Faz 3 ile rakamı söyler (`AssistantLiveAnswers`). Sayılar düğmenin açtığı ekranın servislerinden gelir ve yanında alındığı saat yazar.
- Faz 1'de soru kaydedilmez; paneldeki not da bunu söyler. §7'deki "kaydedilir" metni Faz 2 ile gelir.

### Konu × istek tablosu (14 Aralık 2026, APL-1267)

Faz 4'ün ilk parçası: 24 soruya 78 soru eklendi (toplam 102). Şema yok, dış yapay zekâ yok.

- **Tablo:** 12 konu × 9 istek (düzenle, sil, yazdır, Excel, içe aktar, paylaş, kopyala, taşı, geri al). Hücre ayrı bir yapı değil, yazılışında o konu ve isteğin geçtiği katalog sorusudur. Tablonun kendisi `AssistantIntentMatrix_Tests` içinde durur; yeni konu ya da cevap orada bir hücre doldurur.
- **Uygulamada olmayan iş de cevaplanır** ("Excel'e aktarabilir miyim?"). Böyle cevabın düğmesi olmayabilir (`Info`, `Url` boş).
- **"Faturalar nerede"** sorusunun cevabı o konunun sayfasıdır; altında konunun soruları durur.
- **İstek tahmin edilmez:** sil, yazdır, değiştir, paylaş, taşı, kopyala, geri al, kapat, Excel, içe aktar sözcüklerinden biri geçiyor ve soruda yoksa kesin cevap verilmez. Başka konunun cevabı da önerilmez ("faturayı kopyala" → görev kopyalama değil, Faturalar konu kartı).
- **Üretilen ölçüm:** eş anlamlı × fiil × cümle kalıbından 1.632 cümle. Cevabı olan 1.068 cümlenin tamamı doğrudan doğru cevabı, cevabı olmayan 564 cümlenin hiçbiri kesin cevap almıyor. Bir yazım hatasıyla kesin yanlış %0,1.
- **Elle yazılmış 483 cümle** (doğrudan / adaylarla birlikte / kesin yanlış): düzgün %98,1 / %100 / %0 · bir hata %92,2 / %96,3 / %0,3 · iki hata %86,3 / %91,4 / %0,4. Cümleleri ve kataloğu aynı kişi yazdı; canlı başarı daha düşük olur.

### "Neden yapamıyorum", selamlaşma ve terim sözlüğü (14 Aralık 2026)

Şema yok, dış yapay zekâ yok.

- **Neden yapamıyorum:** `AssistantBlockedWords` olumsuz fiili yalın isteğe çevirir ("faturayı silemiyorum" → "faturayı sil" + engellendi); aynı katalog iki soruya da yeter. `AssistantDiagnosis` işi durduran kapının kendi kaynağına bakar, sırayla: salt okunur hesap → yetki ve paket (`AccessDenialExplainer`) → dolan proje/kullanıcı hakkı → yapay zekâ aktarım izni.
- **Kesin neden yoksa kesin konuşulmaz:** "yetkiniz ve paketiniz açık" denir, işi durdurabilen kurallar "olabilir" diye sıralanır. Kuralların çoğu sunucunun hata metnidir (`AssistantObstacles`); yeni cevap bir kayıt işiyse orada satırı olmalı. Belirli bir kaydın (şu fatura, şu görev) neden takıldığına bakılmaz.
- **Takip:** "fatura nasıl eklerim" → "yapamıyorum" önceki cevabın nedenini verir. İş anlaşılmazsa "hangisini yapamıyorsunuz" diye sorulur.
- **Selamlaşma ve terimler** katalogdan önce bakılan kalıplardır (`AssistantPhrases`, `AssistantGlossary`, 30 terim); kavram sözlüğüne girmez, çünkü orada her yeni kavram bütün soruların puanını oynatır.
- "Nasıl" sorusunda yetkisi olmayana da artık "olabilir" yerine eksik yetkinin ya da paketin adı yazılır.

### Kayıt hakkında soru (14 Aralık 2026, APL-1272)

"Kapadokya projesi ne durumda", "GRV-12 kimde", "fatura ödendi mi", ardından "peki bütçesi". Şema yok, dış yapay zekâ yok.

- **Çözümleme** (`AssistantRecordQuestion`): sorulan yan (durum, görevler, bütçe, ödeme, tarih, sorumlu), kayıt türü ve ad ayrılır. Tanınmayan her kelime ada sayılır ve hepsi kaydın adında geçmek zorundadır; bu yüzden "Kapadokya projesine görev nasıl eklerim" hazır cevaba kalır.
- **Bilgi** (`AssistantRecords`): yeni hesap yok, kaydın kendi ekranını besleyen servis okunur. İzin, kurum ve gizli görev kuralı o servisindir; proje bütçesi ayrıca bütçe yetkisi ister. Silinmiş ve görülemeyen kayda aynı cevap verilir.
- **Takip:** kayıt, bağlamda kimliğiyle taşınır. Ad yazılmadan sorulan "bütçesi", "ne zaman bitiyor" son konuşulan kaydı, yoksa açık olan proje ya da görev sayfasını sorar; "bu proje" önce sayfaya bakar. Araya hazır bir soru girerse takip biter.
- **Birden çok kayıt** bulunursa hangisi olduğu sorulur; adı tam yazılan kayıt öne geçer.
- **Sınır:** kayıt adında yazım hatası düzeltilmez; "goreme" yazan "Göreme"yi bulamaz.

## Sıralı liste soruları ve satır bağlantıları (14 Aralık 2026, APL-1274)

"Uygun hibeler" ardından "en uygun 3 tanesi hangisi" aynı sayfaya yönlendiriyordu. Artık liste sıralanır ve istenen kadarı verilir; kalıp hibeye ya da 3'e bağlı değildir.

- **Listeler:** önerilen çağrılar, başvurular, görevler, projeler, faturalar, giderler, gelirler, eksik kurum bilgileri.
- **Ne kadar:** rakam ya da yazıyla sayı, "bir tanesi", "birkaç", "hepsi" (en çok 10). Sayı yoksa tekil ad bir, çoğul ad beş kayıt ister.
- **Hangi sırayla:** en uygun, tarihi yakın/uzak, tutarı yüksek/düşük, en yeni/eski, en kolay, en riskli. Listede karşılığı olmayan sıra ("en kolay gider") söylenir, varsayılan sıra verilir. Farklı para birimleri karıştırılmaz.
- **Takip:** "başka var mı", "5 tane daha", "ikincisi", "peki en acili". Gösterilen liste bağlamda `#Liste:Sıra:atla:al:süzgeç` olarak taşınır. "İkincisi" kaydın kendi cevabını açar.
- **Bağlantı:** `AssistantReplyDto.Links` satırın sırasına göre adres verir; canlı cevapların, kayıt cevaplarının ve listelerin satırları tek tek tıklanır. Gider ve gelirin kendi sayfası yoktur; düzenleme yetkisi olana düzenleme penceresi açılır.
- **Yanlış yere gitmeme:** cümlede tanınmayan tek bir kelime varsa liste sorusu sayılmaz, hazır sorulara kalır.
- **Ölçüm:** `AssistantListQuestion_Tests` liste × ölçüt × sayı × söyleyiş kalıbından (düz, devrik, halk ağzı, takip) yaklaşık 69 bin cümle üretir; hepsi doğru çözülmelidir. Hazır cevapların cümlelerinin hiçbiri listeye kaymamalıdır.

## 9. Verdiğim kararlar

"Gerisini sen kurgula" dediğin için aşağıdakileri seçtim. İtirazın varsa değişir.

| Konu | Seçim | Neden |
|---|---|---|
| Paketler | Hepsi | Maliyeti yok, destek yükünü azaltır |
| İlk kullanıcılar | Kurum kullanıcıları | Merkez ekranları farklı, içeriği ayrıca yazılmalı |
| Genel kural eşiği | 3 farklı kullanıcı ya da merkez onayı | Tek kişinin hatası yayılmasın |
| Metin saklama | 90 gün | Yapay zekâ istem metinleriyle aynı süre |
| Cevabı kendiliğinden üretme | Yok | Yanlış yönlendirme riski; cevabı insan yazar |

**Senden gereken:** Faz 1'e başlama onayı. Faz 2'den önce üç tablo için şema onayı ve aydınlatma metni için hukuk görüşü.

## 10. Kurgu sırasında bulunanlar

- **Aylık yapay zekâ kotası yeni ayda açılmıyordu.** Asistandan bağımsız; 2026-12-13'te testiyle düzeltildi. Aynı yerde, elle sıfırlamanın yeni ayda sayacı eksiye düşürmesi de giderildi.
- **Kullanılmayan "AI asistan" kodu** (`Application/Agentic/`, Semantic Kernel) duruyor. Yeni asistanla ilgisi yok; silinmesi ayrı iş ve ayrı onay.
