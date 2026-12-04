# Hibe kataloğu — başvurabilecek kurum türü önerisi

> **Durum:** UYGULANDI — #958 ile tohum verisine yazıldı (`applicantTypes`, `closedToPlatform`; bit maskesi, 0 = kısıt yok). 166 programın 165'i bu öneriyle aynı. Tek fark EIT Yükseköğretim Girişimi (EIT HEI): lideri yükseköğretim kurumu olmak zorunda olduğu için tohumda "platforma kapalı".

Kaynak: `src/Apya.Platform.Domain/Grants/SeedData/` altındaki 3 dosya, **166 program** (ab-ilan 68, arastirma-2026-10 64, stgm-tubitak 34). Makine verisi: [`kurum-turu-onerisi.json`](kurum-turu-onerisi.json) — her kayıt: `id, name, file, proposedTypes, outsidePlatform, closedToPlatform, confidence, sources, note`.

Kurum türleri: Şirket, Dernek, Kulüp, Vakıf, Federasyon + **Kooperatif** (enum'a eklenecek).

## 1. Özet

- **Kısıt yok** (her tür uygun, `proposedTypes = []`): **20** program
- **Tür kısıtlı**: **131** program
- **Platform müşterisine kapalı** (yalnız kamu/üniversite/birey vb.; `proposedTypes = []` + `closedToPlatform = true`): **15** program
- Güven: **kesin 138** · **tahmin 23** · **belirsiz 5**

### Tür başına program sayısı

"Listede" = kısıtlı programlardan türün önerildiği olanlar. "Elenir" = kısıtlı veya kapalı olup bu türü **içermeyen** program (o türdeki kurum bu programlardan elenir). Kısıt yok programları iki sütuna da girmez.

| Tür | Listede | Elenir | Kısıt yok (elenmez) |
|---|---:|---:|---:|
| Şirket | 84 | 62 | 20 |
| Dernek | 62 | 84 | 20 |
| Kulüp | 49 | 97 | 20 |
| Vakıf | 60 | 86 | 20 |
| Federasyon | 50 | 96 | 20 |
| Kooperatif | 32 | 114 | 20 |

### En sık görülen tür kümeleri

| Önerilen küme | Program |
|---|---:|
| Şirket | 65 |
| KISIT YOK | 20 |
| Dernek+Kulüp+Vakıf+Federasyon | 19 |
| Dernek+Kulüp+Vakıf+Federasyon+Kooperatif | 17 |
| KAPALI | 15 |
| Şirket+Dernek+Kulüp+Vakıf+Federasyon | 10 |
| Dernek+Vakıf+Federasyon+Kooperatif | 4 |
| Şirket+Dernek+Vakıf+Kooperatif | 4 |
| Şirket+Kooperatif | 3 |
| Dernek+Vakıf+Kooperatif | 2 |
| Dernek+Vakıf | 2 |
| Kulüp | 1 |
| Şirket+Dernek+Vakıf | 1 |
| Dernek+Kulüp | 1 |
| Şirket+Dernek+Kooperatif | 1 |
| Dernek+Kulüp+Vakıf+Kooperatif | 1 |

## 2. ÖNCE GÖZDEN GEÇİRİLECEKLER

### 2a. Belirsiz (5) — metin kurum türü söylemiyor; "kısıt yok" önerildi

| # | Program | Dosya | Önerilen tür | Platform dışı | Kaynak ifadeler | Gerekçe |
|---|---|---|---|---|---|---|
| 68 | Erasmus+ 2023 Yılı Teklif Çağrısı (`8c5b438f`) | ab-ilan | kısıt yok (tüm türler) | okul/eğitim kurumu; üniversite/araştırma kurumu; bireyler | «Program ülkelerinde (Türkiye program ülkesidir) kurulu eğitim, öğretim, gençlik ve spor alanındaki kurum ve kuruluşlar» • «Katılımcılar: öğrenci, stajyer, öğretmen, gençlik çalışanı, gönüllü» | KISIT YOK — tüm kurum türleri uygun. "Eğitim, öğretim, gençlik ve spor alanındaki kurum ve kuruluşlar": tür kısıtı yok sayıldı. (2023 çağrısı: güncelliği ayrıca kontrol edilmeli.) |
| 75 | EIT Community Enhance NEB 2027 Açık Çağrısı (`9f83d8aa`) | arastirma-2026-10 | kısıt yok (tüm türler) | belediye/mahalli idare; kamu kurumu | «2-4 tüzel kişiden oluşan, en az ikisi birbirinden bağımsız konsorsiyumlar» • «Konsorsiyumda en az bir şehir/yerel-bölgesel kamu otoritesi veya bağlı kuruluşu; diğer ortaklar için önceki NEB katılımı şart değil» | KISIT YOK — tüm kurum türleri uygun. Yalnız "tüzel kişilerden oluşan konsorsiyumlar" + yerel kamu otoritesi ortağı: tür kısıtı yok sayıldı. |
| 89 | MIT Solve 2027 Küresel Ekonomik Refah Çağrısı (`a5c31d06`) | arastirma-2026-10 | kısıt yok (tüm türler) | bireyler | «Prototip, pilot, büyüme veya ölçek aşamasındaki teknoloji tabanlı çözümler (kuruluş, ekip veya birey; coğrafi kısıt yok)» | KISIT YOK — tüm kurum türleri uygun. "Kuruluş, ekip veya birey" teknoloji çözümleri: tür kısıtı yok sayıldı. |
| 92 | POLICY ENLARGE Halklar Arası İş Birliği Küçük Hibeleri (Araç 3) (`319d5064`) | arastirma-2026-10 | kısıt yok (tüm türler) | bireyler | «Türkiye, Arnavutluk, Bosna-Hersek, Gürcistan, Kosova, Moldova, Karadağ, Kuzey Makedonya, Sırbistan ve Ukrayna'daki tüzel kişiliğe bağlı araştırmacılar, sanatçılar ve girişimciler» | KISIT YOK — tüm kurum türleri uygun. "Tüzel kişiliğe bağlı araştırmacılar, sanatçılar, girişimciler": başvuru kişi, bağlı kurum türü belirtilmemiş → kısıt yok. |
| 93 | Mohamed bin Zayed Tür Koruma Fonu — Ocak 2027 Dönemi (`ee50c0c0`) | arastirma-2026-10 | kısıt yok (tüm türler) | bireyler | «Tür koruma çalışması yürüten bireyler ve kuruluşlar (dünya genelinden; resmî sayfada ek kısıt belirtilmemiş)» | KISIT YOK — tüm kurum türleri uygun. "Bireyler ve kuruluşlar": kuruluş türü belirtilmemiş → kısıt yok. |

### 2b. Tahmin (23) — yorum içeriyor

| # | Program | Dosya | Önerilen tür | Platform dışı | Kaynak ifadeler | Gerekçe |
|---|---|---|---|---|---|---|
| 1 | TAP Vakfı 1 Aralık Gençlik Fonu (11. Dönem) (`8a7c798e`) | ab-ilan | Dernek, Kulüp, Vakıf, Federasyon | belediye/mahalli idare; tüzel kişiliği olmayan grup | «Üniversite kulüpleri/toplulukları» • «Ulusal veya uluslararası gençlik kuruluşlarının şubeleri/yerel grupları» • «Ulusal veya yerel sivil toplum kuruluşlarının gençlik grupları» • «Yerel gençlik kuruluşları» • «Yerel yönetimlerin ve kent konseylerinin gençlik yapıları» • «Belirli bir amaçla bir araya gelmiş, tüzel kişiliği olmayan gençlik grupları (bireysel başvuru kabul edilmez)» | Üniversite kulüpleri/toplulukları açıkça Kulüp; gençlik kuruluşları ve STK gençlik grupları genel STK sayıldı. Tüzel kişiliği olmayan gruplar (bireysel başvuru kabul edilmez) platform dışı. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 8 | Uluslararası Ortak Yapım Fonu (IKF) 2026 (`8d07b74a`) | ab-ilan | kısıt yok (tüm türler) | — | «Almanya dışında yerleşik tüzel kişiler (bağımsız sanatçı kolektifleri, kültür kuruluşları, girişimler)» | KISIT YOK — tüm kurum türleri uygun. Almanya dışında yerleşik "tüzel kişiler (sanatçı kolektifleri, kültür kuruluşları, girişimler)": tür kısıtı yok sayıldı. |
| 9 | Global EbA Fonu 2026 Küçük ve Orta Ölçekli Hibeler (`662c0fff`) | ab-ilan | Şirket, Dernek, Kulüp, Vakıf, Federasyon | hükümetler arası kuruluş; üniversite/araştırma kurumu | «Ulusal ve uluslararası STK'lar, hükümetler arası kuruluşlar, topluluk temelli örgütler, yerli halk örgütleri» • «Üniversiteler, akademik kurumlar, araştırma enstitüleri ve düşünce kuruluşları» • «Özel sektör şirketleri (sektörel yükümlülük, telafi tedbiri veya kâr amaçlı faaliyet finanse edilmez)» | STK/topluluk temelli örgütler kesin. Özel sektör şirketleri "koşullu" (kâr amaçlı faaliyet finanse edilmez) → Şirket tahmin olarak dahil. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 20 | Pulitzer Center Toplumsal Cinsiyet Eşitliği Hibe Programı (`0eb70ee3`) | ab-ilan | Şirket, Dernek, Vakıf | bireyler; tüzel kişiliği olmayan grup | «Serbest gazeteciler» • «Kadrolu gazeteciler ve haber odaları» • «Belirli bir proje etrafında bir araya gelen gazetecilik ekipleri (ABD ve dünya genelinden; Türkiye dahil)» | Serbest gazeteciler/ekipler bireysel; "haber odaları" (medya kuruluşu) için Şirket+Dernek+Vakıf tahmin edildi. |
| 24 | Urgent Action Fund Güvenlik Hibesi (`69127840`) | ab-ilan | Dernek, Kulüp, Vakıf, Federasyon | tüzel kişiliği olmayan grup | «Kadın, trans ve non-binary liderliğindeki aktivist grupları ve örgütler (yıllık bütçesi US$1 milyonun altında)» | "Aktivist grupları ve örgütler" (bütçesi < US$1M): örgüt kısmı genel STK sayıldı; gayriresmî gruplar platform dışı. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 25 | Urgent Action Fund Fırsat Hibesi (`ff18da78`) | ab-ilan | Dernek, Kulüp, Vakıf, Federasyon | tüzel kişiliği olmayan grup | «Kadın, trans ve non-binary liderliğindeki aktivist grupları ve örgütler (yıllık bütçesi US$1 milyonun altında)» | Urgent Action Fund Güvenlik Hibesi ile aynı başvuru sahibi ifadesi. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 51 | Erasmus for Young Entrepreneurs (`33b93069`) | ab-ilan | Şirket | — | «Katılımcı ülkelerde (Türkiye dâhil, 45 ülke) ikamet eden, işini en fazla 3 yıl önce kurmuş veya kurmayı planlayan yeni girişimciler» • «Katılımcı ülkelerdeki KOBİ sahibi/yöneticisi deneyimli ev sahibi girişimciler (AB finansmanı almaz)» | Yeni girişimciler/KOBİ sahibi girişimciler: kişiler, ancak "girişimci → Şirket" kuralı uygulandı. |
| 67 | UN Women Kadın Haklarını Güçlendirmeye Yönelik Teknik ve Lojistik Destek Çağrısı (`4a3ff82e`) | ab-ilan | Dernek, Kulüp, Vakıf, Federasyon | bireyler | «Türkiye'de faaliyet gösteren mevcut ve kurulmakta olan kadın ağları ve platformları» • «Türkiye'de yerleşik kadın STK'larının bireysel üyeleri/iştirakleri ve kadın hakları savunucuları» | Kadın ağları/platformları ve kadın STK'ları; bireysel üyeler platform dışı. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 70 | EIC Pathfinder Challenges 2026 (`28a84d03`) | arastirma-2026-10 | Şirket | üniversite/araştırma kurumu | «Üç veya daha fazla bağımsız tüzel kişiden oluşan konsorsiyumlar: en az biri AB üye devletinde, en az ikisi farklı üye/ortak ülkelerde (Türkiye dâhil) kurulu üniversite, araştırma kuruluşu, KOBİ, sanayi» • «Challenges'a özgü olarak tek başvuran ve iki ortaklı konsorsiyumlar da uygundur (tek yararlanıcılı projelerde büyük şirketler/mid-cap hariç)» | Konsorsiyum üyeleri: üniversite, araştırma kuruluşu, KOBİ, sanayi → Şirket tahmin; tek başvuran büyük şirket hariç. |
| 77 | EIT Yükseköğretim Girişimi (EIT HEI) 2026 Teklif Çağrısı (`1f71977b`) | arastirma-2026-10 | Şirket, Dernek, Kulüp, Vakıf, Federasyon | üniversite/araştırma kurumu; kamu kurumu | «Bir yükseköğretim kurumunun liderliğinde, Ufuk Avrupa'ya uygun ülkelerden (Türkiye dâhil) en az 5 finanse edilen ortak» • «En az biri AB üye devletinden olmak üzere 3 farklı ülkeden en az 3 yükseköğretim kurumu» • «En az 2 iş dünyası/sanayi ortağı veya sektör temsil kuruluşu; ayrıca araştırma kuruluşları, TTO'lar, kamu kurumları, STK'lar» | Lider yükseköğretim kurumu olmalı (platform dışı); ortaklar: iş dünyası/sanayi, STK → Şirket+STK tahmin. Yalnız ortak olarak girilebilir. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 78 | EIT Culture & Creativity İnovasyon Projeleri Açık Çağrısı 2026 (`5d082801`) | arastirma-2026-10 | Şirket | — | «AB üye devletleri, bağlı denizaşırı ülke ve topraklar, Ufuk Avrupa ortak ülkeleri (Türkiye dâhil) ve belirli düşük/orta gelirli ülkelerde kurulu tüzel kişiler» • «1. aşama tek bir şirket tarafından sunulur; 2. aşama konsorsiyum kuralları çağrı rehberinde» | 1. aşama "tek bir şirket" teklif sunar; 2. aşama konsorsiyum kuralları metinde yok. |
| 80 | Global EbA Fonu Orta Ölçekli Hibeler – 1. Çağrı (2026) (`d67eb040`) | arastirma-2026-10 | Şirket, Dernek, Kulüp, Vakıf, Federasyon | hükümetler arası kuruluş; üniversite/araştırma kurumu; kamu kurumu | «Ulusal ve uluslararası STK'lar, hükümetler arası kuruluşlar, topluluk temelli örgütler, yerli halk örgütleri» • «Üniversiteler, araştırma enstitüleri ve düşünce kuruluşları» • «Özel sektör şirketleri (koşullu; sektörel yükümlülük, telafi tedbiri veya kâr amaçlı faaliyet finanse edilmez)» • «Lider kuruluşu belirli konsorsiyumlar; kamu kurumları fon alamaz ama ortak olabilir; yalnız ODA uygun ülkeleri (Türkiye dâhil) hedefleyen projeler» | STK/topluluk örgütleri; özel sektör şirketleri koşullu → Şirket tahmin. Kamu kurumları fon alamaz. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 81 | EIT Food Seedbed Venture Catalyst Startup Çağrısı (`ab8c22bb`) | arastirma-2026-10 | Şirket | bireyler | «Yalnız Seedbed Venture Catalyst ortaklarının (Carbon13, Enviu, FOOD FOUNDERS, Fresh Ventures, Ivoro, Kost Studio, Zinc) güncel kohort/programlarına kayıtlı, henüz tüzel kişilik olarak kurulmamış kurucu ekipler (tek yararlanıcı/bireyler)» | Henüz tüzel kişilik kurulmamış kurucu ekipler (startup çağrısı) → "girişimci → Şirket" kuralı. |
| 82 | 2027 Avrupa Kadın Yenilikçiler Ödülü (`6cdb6da6`) | arastirma-2026-10 | Şirket | bireyler | «AB üye devletleri ve Ufuk Avrupa ortak ülkelerinde (Türkiye dâhil) kurulu şirketlerin kadın kurucu/eş-kurucuları» • «Rising Innovators için 35 yaş altı kadın yenilikçiler» • «EIT Women Leadership için EIT Topluluğu üyeleri» | Şirketlerin kadın kurucu/eş-kurucuları (kişi başvurur, şirket temelli) → Şirket tahmin. |
| 86 | Wikimedia Rapid Fund (Hızlı Fon) 2026/3 (`ae8c001d`) | arastirma-2026-10 | Dernek, Kulüp, Vakıf, Federasyon | bireyler; tüzel kişiliği olmayan grup | «Bireyler, gruplar, Wikimedia bağlı kuruluşları ve hareket kuruluşları (Wikimedia topluluğuna aktif katılmayanlar ekibe topluluk üyesi dahil etmeli)» | Bireyler/gruplar + Wikimedia bağlı kuruluşları (çoğunlukla dernek/vakıf) → genel STK tahmin. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 87 | NED (National Endowment for Democracy) Hibe Programı (`71a81335`) | arastirma-2026-10 | Şirket, Dernek, Kulüp, Vakıf, Federasyon | bireyler; kamu kurumu; üniversite/araştırma kurumu | «Sivil toplum kuruluşları, dernekler, bağımsız medya ve benzeri bağımsız örgütler» • «Bireyler, devlet kurumları ve devlet destekli kurumlar (devlet üniversiteleri dahil) uygun değil» | STK, dernekler, "bağımsız medya ve benzeri bağımsız örgütler"; medya şirketleri ihtimali için Şirket tahmin. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 104 | KOSGEB Sektörel Gelişim Merkezi (SEGEM) Destek Programı (`f4e978f1`) | arastirma-2026-10 | — (boş) | yönetici/işletici A.Ş. (SEGEM/TEKMER/model fabrika); üniversite/araştırma kurumu; kamu kurumu | «Bakanlıkla protokol imzalamış veya Bakanlıkça statü verilmiş anonim şirket statüsündeki model fabrikalar» • «Rekabetçi Sektörler Programı kapsamında Bakanlık onayıyla yürütücü olan anonim şirket statüsündeki merkezler» • «Sermayesinin çoğunluğu kamu kurumu, üniversite ya da bunların vakıf/şirketlerine ait anonim şirketler (NACE 70.22.02 veya 70.20.01, en az 10 nitelikli çalışan; yeni kurulacak A.Ş. için en az 5 Düzey-1 bölge ve 30 nitelikli çalışan)» • «KOSGEB veri tabanında kayıtlı ve aktif kuruluşlar» | PLATFORM MÜŞTERİSİNE KAPALI — tür kümesi boş. Model fabrika/SEGEM işletici A.Ş.'ler (Bakanlık protokollü, çoğunluğu kamu/üniversite sermayeli) → platform müşterisi değil sayıldı. |
| 105 | KOSGEB Teknoloji Merkezi (TEKMER) Destek Programı – Kuruluş Desteği (`335711c4`) | arastirma-2026-10 | — (boş) | yönetici/işletici A.Ş. (SEGEM/TEKMER/model fabrika); OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; üniversite/araştırma kurumu; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler | «Anonim şirket statüsündeki TEKMER işletici kuruluşları (3 yaşın altında)» • «Teknoloji Geliştirme Bölgesi yönetici şirketleri» • «Kurucu olarak üniversiteler, TTO'lar, OSB yönetimleri, kamu kurumları, TOBB ve odalar, TİM ve birlikler, Ar-Ge merkezleri, vakıf/dernek/kooperatifler, bireysel yatırımcılar ve tüzel kişi firmalar (üniversite veya TGB yönetici şirketi dışındakiler en az bir üniversite ve/veya TGB ile iş birliği yapmalı)» | PLATFORM MÜŞTERİSİNE KAPALI — tür kümesi boş. Başvuran TEKMER işletici A.Ş./TGB yönetici şirketi; vakıf/dernek/kooperatif/firma yalnız kurucu ortak olarak anılıyor → kapalı sayıldı. |
| 110 | İŞKUR İşbaşı Eğitim Programı (İşveren Desteği) (`d1a040b3`) | arastirma-2026-10 | kısıt yok (tüm türler) | kamu kurumu | «İŞKUR'a kayıtlı, en az 5 sigortalı çalışanı olan, kamu kurumu olmayan işverenler» • «Kısa çalışma ödeneği ve ücret garanti fonundan yararlanmayan işverenler» • «Programın uygulanabildiği sektörlerde faaliyet gösteren işyerleri» | KISIT YOK — tüm kurum türleri uygun. "Kamu kurumu olmayan işverenler" (≥5 sigortalı): kurum türü kısıtı yok sayıldı. |
| 114 | IPARD III M7 – Çiftlik Faaliyetlerinin Çeşitlendirilmesi ve İş Geliştirme 2026 Çağrısı (`2503a5be`) | arastirma-2026-10 | Şirket | — | «81 ilde kırsal alanda faaliyet gösteren gerçek kişiler ve tüzel kişiler (alt tedbir bazında çağrı rehberinde tanımlanır)» | "Gerçek ve tüzel kişiler" (kırsal faaliyet): tür belirtilmemiş, işletme varsayıldı. |
| 134 | Selanik Belgesel Festivali Docs in Progress Programı (`e5b71c13`) | stgm-tubitak | Şirket | bireyler | «Uygun ülkelerden (Türkiye dahil) yönetmen ve yapımcılar; bir yapımcı/şirket en fazla iki proje sunabilir» | Yönetmen ve yapımcılar; "bir yapımcı/şirket en fazla iki proje" → Şirket tahmin. |
| 136 | Cold Noses Vakfı Hayvan Refahı Hibesi (`578731a1`) | stgm-tubitak | Dernek, Kulüp, Vakıf, Federasyon | — | «Son mali yılda geliri US$200.000 veya altında olan kuruluşlar (bireyler ve özel vakıflar hariç)» | Yalnız "gelir ≤ US$200.000 kuruluşlar (bireyler ve özel vakıflar hariç)" yazıyor; hayvan refahı STK'sı varsayıldı. [Genel STK ifadesi → Dernek+Vakıf+Federasyon+Kulüp] |
| 155 | TÜBİTAK 2518 TÜBİTAK–Özbekistan (MHESI) İkili İşbirliği Çağrısı (`06ae482e`) | stgm-tubitak | Şirket | üniversite/araştırma kurumu | «Türkiye tarafı: üniversiteler, araştırma kuruluşları, araştırma enstitüleri ve sanayi kuruluşları (1071 kuralları)» • «Özbekistan tarafı: üniversiteler, araştırma merkezleri ve enstitüler» | "Sanayi kuruluşları" Şirket olarak yorumlandı. |

## 3. Platform müşterisine kapalı programlar (15)

Başvuru sahibi yalnız kamu kurumu/üniversite/birey/yönetici şirket vb. Öneri: eşleştirmede bu programlar **tüm kurum türleri için elenir** (ya da ayrı bir "uygun değil" işaretiyle gösterilir) — karar sizde.

| # | Program | Dosya | Platform dışı başvuru sahipleri | Güven | Not |
|---|---|---|---|---|---|
| 27 | EIT Urban Mobility Öğrenci Girişimci Hibe Programı (SEGS) | ab-ilan | bireyler | kesin | Yalnız öğrenciler/yeni mezunlar. |
| 33 | AI4Gov-X Mali Destek Çağrısı (Cascade Funding) | ab-ilan | bireyler | kesin | Yalnız gerçek kişiler / kayıtlı öğrenciler. |
| 38 | Türkiye-Ermenistan Seyahat Fonu 2026-2027 | ab-ilan | bireyler | kesin | Türkiye/Ermenistan'da yaşayan bireyler. |
| 39 | TÜBİTAK 2224 Bilimsel Etkinliklere Katılımı Destekleme Programları | ab-ilan | bireyler | kesin | Araştırmacılar (bireysel başvuru). |
| 79 | EIT Culture & Creativity Yaratıcı Teknolojide Yeni Girişimler (Spark) Kuluçka Programı | arastirma-2026-10 | bireyler; tüzel kişiliği olmayan grup | kesin | Kayıtlı şirketi OLMAYAN bireyler veya küçük ekipler. |
| 90 | Awesome Foundation Doğa Koruma ve İklim Mikro Hibesi | arastirma-2026-10 | bireyler | kesin | Bireyler ve küçük ekipler. |
| 91 | FMSH THEMIS Araştırma Hareketliliği Programı 2027 | arastirma-2026-10 | bireyler | kesin | Doktoralı bireysel araştırmacılar. |
| 94 | National Geographic Society — The Human Thread Hikâye Anlatımı Hibesi | arastirma-2026-10 | bireyler | kesin | 18 yaş üzeri proje liderleri (bireysel). |
| 104 | KOSGEB Sektörel Gelişim Merkezi (SEGEM) Destek Programı | arastirma-2026-10 | yönetici/işletici A.Ş. (SEGEM/TEKMER/model fabrika); üniversite/araştırma kurumu; kamu kurumu | tahmin | Model fabrika/SEGEM işletici A.Ş.'ler (Bakanlık protokollü, çoğunluğu kamu/üniversite sermayeli) → platform müşterisi değil sayıldı. |
| 105 | KOSGEB Teknoloji Merkezi (TEKMER) Destek Programı – Kuruluş Desteği | arastirma-2026-10 | yönetici/işletici A.Ş. (SEGEM/TEKMER/model fabrika); OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; üniversite/araştırma kurumu; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler | tahmin | Başvuran TEKMER işletici A.Ş./TGB yönetici şirketi; vakıf/dernek/kooperatif/firma yalnız kurucu ortak olarak anılıyor → kapalı sayıldı. |
| 144 | Generations Global Grant — Çocuk İstismarını Önleme Öğrenci Projeleri | stgm-tubitak | bireyler | kesin | Her yaştan öğrenciler (bireysel/ekip). |
| 146 | TÜBİTAK 2247-A Ulusal Lider Araştırmacılar ve 2247-D Ulusal Genç Liderler Programı | stgm-tubitak | bireyler | kesin | Bireysel araştırmacılar; kurum yalnız ev sahibi. |
| 149 | TÜBİTAK 2223 Yurt İçi Bilimsel Etkinlikleri Destekleme Programları | stgm-tubitak | üniversite/araştırma kurumu; bireyler | kesin | Kurumda çalışan doktoralı etkinlik yürütücüsü. |
| 154 | TÜBİTAK 4006 Bilim Fuarları Destekleme Programı (13. Dönem) | stgm-tubitak | okul/eğitim kurumu | kesin | Resmî ve özel eğitim okulları. |
| 166 | TÜBİTAK 2224 Bilimsel Etkinliklere Katılımı Destekleme Programları | stgm-tubitak | bireyler | kesin | Araştırmacılar (bireysel başvuru). |

## 4. Karar kuralları ve ifade sözlüğü

- **Genel "STK / sivil toplum kuruluşları"** → Dernek + Vakıf + Federasyon + Kulüp (hukuken hepsi sivil toplum; fazla kapsamak yanlış eleme riskini azaltır). Metin yalnız "dernek, vakıf" yazdıysa yalnız o iki tür; "kulüp"/"federasyon" yazıldıysa açıkça eklendi.
- **Kooperatif** yalnız metinde "kooperatif" geçiyorsa. "Birlikler" (üretici birlikleri, mahalli idare birlikleri, ihracatçı birlikleri) Kooperatif sayılmadı → platform dışı.
- **Şirket**: işletme, KOBİ, sermaye şirketi, startup, girişimci, ihracatçı, seyahat acentesi, "kâr amacı güden gerçek/tüzel kişi". Şahıs işletmesi de Şirket (tek program açıkça hariç tutuyor: Ticaret Bakanlığı E-İhracat).
- **Yönetici şirketler** (OSB/KSS/TGB/TTO/İŞGEM/endüstri bölgesi/serbest bölge işleticisi) ve kamu iştirakleri Şirket sayılmadı.
- **Bireyler** (araştırmacı, öğrenci, gazeteci, aktivist) ve tüzel kişiliği olmayan gruplar platform dışı. Yalnız bunlara açık programlar "kapalı".
- Tüm altı tür birden uygunsa `proposedTypes = []` ve not "KISIT YOK" ile başlar (0 = kısıt yok ile aynı anlam).
- Aynı programda farklı önceliklere farklı başvuru sahipleri varsa (Kalkınma Ajansı "Öncelik" ayrımı) **birleşimi** alındı.
- Konsorsiyum ortağı olarak girilebilen programlarda ortak türleri de sayıldı (güven "tahmin").

### Sık görülen ifadeler → tür

Sayı: ifadeyi (benzerini) içeren program sayısı. Elle gruplanmış olduğundan yaklaşıktır.

| İfade | Program | Çevrilen tür | Not |
|---|---:|---|---|
| Sivil toplum kuruluşları / STK / STÖ / sivil toplum örgütleri (genel ifade) | 58 | Dernek + Vakıf + Federasyon + Kulüp | Genel STK ifadesi; sınırlama yoksa hepsi dahil |
| "…(vakıf, dernek vb.)" yazan STK | 2 | Dernek + Vakıf + Federasyon + Kulüp | "vb." genel STK sayıldı |
| "…(vakıf, dernek)" / "(dernekler, vakıflar)" yazan STK | 3 | Dernek + Vakıf | Parantezde yalnız iki tür sayılmış |
| Dernek, vakıf, federasyon/konfederasyon, sendika (açık liste) | 6 | Yazılan türler (Dernek/Vakıf/Federasyon/Kulüp) | Sendika/baro karşılığı yok → platform dışı notu |
| Kulüp / üniversite kulüpleri ve toplulukları / spor kulüpleri | 5 | Kulüp (+ Dernek yelken kulübü dernekleri gibi açıkça yazılıysa) |  |
| Kooperatifler / "birlikler ve kooperatifler" / kâr amacı gütmeyen kooperatif | 46 | Kooperatif | "Birlikler" kısmı ayrıca platform dışı |
| İşletmeler / KOBİ / sermaye şirketi / startup / girişim / ihracatçı / seyahat acentesi | 81 | Şirket | Şahıs işletmesi de Şirket (bir programda açıkça hariç) |
| Kâr amacı güden gerçek ve tüzel kişiler | 11 | Şirket (+ "kâr amacı güden kooperatif" yazılıysa Kooperatif) |  |
| Üniversiteler / yükseköğretim / araştırma enstitü-merkezleri | 69 | — platform dışı | Üniversite türü yok |
| Kamu kurum ve kuruluşları / valilik / kaymakamlık / il-ilçe müdürlükleri | 66 | — platform dışı |  |
| Yerel yönetimler / belediyeler / mahalli idareler / il özel idareleri | 49 | — platform dışı |  |
| Kamu kurumu niteliğindeki meslek kuruluşları / TOBB odaları / esnaf odaları / ziraat odaları | 44 | — platform dışı |  |
| OSB / KSS / teknopark-TGB / TTO / İŞGEM / serbest bölge / endüstri bölgesi yönetici şirketi | 30 | — platform dışı | Yönetici şirket olduğu için Şirket sayılmadı |
| Birlikler (üretici birlikleri, mahalli idare birlikleri, ihracatçı birlikleri) | 43 | — platform dışı | Yalnız "kooperatif" kısmı Kooperatif |
| Hükümetler arası kuruluşlar | 2 | — platform dışı |  |
| Bireyler / araştırmacılar / öğrenciler / gerçek kişiler | 35 | — platform dışı (programlar "kapalı" işaretlenir) | Girişimci/KOBİ sahibi gerçek kişi → Şirket |
| Tüzel kişiliği olmayan grup / inisiyatif / kolektif | 9 | — platform dışı | Kulüp/STK ile birlikte yazıldıysa o türler ayrıca eklenir |
| "Kuruluşlar" / "tüzel kişiler" (tür belirtilmemiş) | 53 | Kısıt yok (tüm türler) | Güven: belirsiz/tahmin |

## 5. Dikkat çeken noktalar

- **Kopya id:** `372301eb-10a5-43e0-87cd-269ef9b677c1` (TÜBİTAK 2224) hem `ab-ilan` hem `stgm-tubitak` dosyasında var → 166 kayıt, 165 benzersiz id. JSON'da iki kaydın ayrımı `file` alanıyla; tohumlama `id`'ye göre eşleştirecekse ikisi aynı hükmü alır (ikisi de kapalı/bireysel).
- **Erasmus+ 2023 Yılı Teklif Çağrısı** (#68) başlığı geçmiş yılı gösteriyor; katalogda güncelliği ayrıca kontrol edilmeli.
- "Kısıt yok" önerilen **20** programın yaklaşık yarısı tüm türleri açıkça sayan listelerdir (ör. Kalkınma Ajansı: STK + kooperatif + kâr amacı güden kişiler); "belirsiz" olanlar ise metnin kurum türü hakkında hiçbir şey söylemediği programlardır.
- Ufuk Avrupa/EIT/Eureka gibi konsorsiyum programlarında yalnız şirketin yürütücü olabildiği durumlar Şirket olarak bırakıldı; yükseköğretim/kamu ortakları platform dışı not edildi.

## 6. Kesin olan 125 program (kapalılar hariç) — gözden geçirme tablosu

| # | Program | Önerilen tür | Platform dışı |
|---|---|---|---|
| 2 | EIT Culture & Creativity Shape Acceleration ve Scale Post-Acceleration | Şirket | — |
| 3 | Göç Bağlamında Adalete, Hukuki ve Diğer Hizmetlere Erişimi Artırma Hibe Programı | Dernek, Kulüp, Vakıf, Federasyon | — |
| 4 | Kadınların Adalete Erişimini Güçlendirme STK Hibe Programı | Dernek, Kulüp, Vakıf, Federasyon | — |
| 5 | ÜNİDES - Üniversite Öğrenci Toplulukları İş Birliği ve Destek Programı (7. Dönem) | Kulüp | üniversite/araştırma kurumu |
| 6 | Ortaklaşa AB-Türkiye Kültürel İşbirliği Proje Teklif Çağrısı | Dernek, Vakıf, Kooperatif | belediye/mahalli idare |
| 7 | Avustralya Büyükelçiliği Doğrudan Yardım Programı (DAP) 2026-2027 | Dernek, Kulüp, Vakıf, Federasyon | üniversite/araştırma kurumu; belediye/mahalli idare |
| 10 | İSTKA 2026 Yaratıcı Ekonominin Güçlendirilmesi Mali Destek Programı | Dernek, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler; üniversite/araştırma kurumu; sendika/baro (kurum türü karşılığı yok) |
| 11 | Trakya KA 2026 Tarım ve Kırsal Kalkınma Teknik Destek Programı-02 | kısıt yok (tüm türler) | birlikler; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; kamu kurumu |
| 12 | Ahiler KA 2026 Sanayide Verimlilik, Kalite ve Kurumsallaşma Teknik Destek Programı | Şirket | — |
| 13 | Internet Freedom Fund | kısıt yok (tüm türler) | bireyler |
| 14 | KOSGEB İstihdamı Koruma Destek Programı | Şirket | — |
| 15 | ETKİNİZ AB Programı Destekleri | Dernek, Vakıf, Federasyon, Kooperatif | üniversite/araştırma kurumu; sendika/baro (kurum türü karşılığı yok) |
| 16 | Ankara KA Kreatif Endüstriler Teknik Destek Programı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | üniversite/araştırma kurumu; kamu kurumu; belediye/mahalli idare; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 17 | EIT Urban Mobility 2026 Startup Finansal Destek Çağrısı | Şirket | — |
| 18 | EED Demokrasi Aktörlerine Hibe Desteği | Dernek, Kulüp, Vakıf, Federasyon | tüzel kişiliği olmayan grup; bireyler |
| 19 | ORAN 2026 Orta Anadolu'yu Keşfet Alternatif Mali Destek Programı | Şirket | — |
| 21 | Eureka Celtic-Next 2026 Sonbahar Çağrısı | Şirket | — |
| 22 | DAKA 2026 Fizibilite Desteği Programı | Dernek, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler; sendika/baro (kurum türü karşılığı yok); üniversite/araştırma kurumu |
| 23 | DAKA 2026 Teknik Destek Programı | kısıt yok (tüm türler) | belediye/mahalli idare; üniversite/araştırma kurumu; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler |
| 26 | Women TechEU 2 EIC Programı | Şirket | — |
| 28 | DİKA 2026 Fizibilite Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; üniversite/araştırma kurumu; belediye/mahalli idare; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler |
| 29 | KOSGEB Yapay Zekâ Kredi Programı | Şirket | — |
| 30 | ETKİNİZ Çevresel Haklar ve İklim Adaleti Tematik Desteği | Dernek, Vakıf, Federasyon, Kooperatif | üniversite/araştırma kurumu; sendika/baro (kurum türü karşılığı yok) |
| 31 | Interreg NEXT MED 2026 Üçüncü Teklif Çağrısı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; birlikler; hükümetler arası kuruluş |
| 32 | Trakya KA 2026 Teknik Destek-01 Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; birlikler; üniversite/araştırma kurumu; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 34 | DOKA Yalın Dönüşüm Teknik Destek Programı | Şirket | — |
| 35 | DOKA Mavi Ekonomi Teknik Destek Programı | Dernek, Kulüp | belediye/mahalli idare; kamu kurumu; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 36 | Eureka Network Afetlerde Dirençlilik 2026 Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 37 | Ahiler KA Tarımsal Üretimde Kapasite Geliştirme Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler |
| 40 | Ankara KA 2026 Türk Dünyası Turizm Başkenti Ankara Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; birlikler; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 41 | DİKA 2026 Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; belediye/mahalli idare; birlikler; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; üniversite/araştırma kurumu |
| 42 | Çukurova KA 2026 Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; birlikler; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 43 | Eureka Network Biyoteknoloji 2026 Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 44 | Ankara KA 2026 Kırsal İşletmeler Teknik Destek Programı | kısıt yok (tüm türler) | OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; kamu kurumu; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; birlikler |
| 45 | ORAN TR72 İmalat Sanayi Ekosistemini Geliştirme Programı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; üniversite/araştırma kurumu; belediye/mahalli idare; kamu niteliğindeki meslek kuruluşu/oda |
| 46 | DOĞAKA 2026 Yeşil Dönüşüm Teknik Destek Programı | Şirket | — |
| 47 | ORAN Anadoludakiler - Kırsal Kalkınma Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; birlikler; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 48 | MEVKA 2026 Kırsal Kalkınma Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; kamu kurumu; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 49 | FKA 2026 Yönetim Danışmanlığı Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 50 | IPARD III Programı 2026 Yılı Çağrı Takvimi | Şirket | kamu kurumu |
| 52 | MATRA Toplumsal Dönüşüm Programı 2026 | Dernek, Kulüp, Vakıf, Federasyon | belediye/mahalli idare; kamu kurumu |
| 53 | Eureka Network Projects Açık Çağrısı | Şirket | — |
| 54 | GEKA 2026 Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler; üniversite/araştırma kurumu |
| 55 | Ankara KA 2026 Ankara Sağlık Turizmi Teknik Destek Programı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 56 | Karacadağ KA 2026 İmalat Sektörlerinde Dönüşüm Teknik Destek Programı | Şirket | — |
| 57 | Ankara KA 2026 Sosyal Yenilik ve Sosyal Kalkınma Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 58 | GMKA 2026 Teknik Destek Programları (3 Program) | Şirket, Kooperatif | birlikler; kamu kurumu |
| 59 | MARKA 2026 Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; üniversite/araştırma kurumu; belediye/mahalli idare; kamu kurumu |
| 60 | MARKA 2026 Fizibilite Desteği Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; üniversite/araştırma kurumu; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 61 | BEBKA 2026 Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; üniversite/araştırma kurumu; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi; birlikler; sendika/baro (kurum türü karşılığı yok) |
| 62 | GEKA 2026 Rekabetçi Sanayi İşletmeleri Alternatif Destek Programı | Şirket | — |
| 63 | SERKA 2026 Fizibilite Destek Programı | Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; belediye/mahalli idare; birlikler; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 64 | MEVKA 2026 İmalat Sanayinde Dönüşüm Teknik Destek Programı | Şirket, Dernek, Kooperatif | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 65 | OKA 2026 Anadoludakiler: Turizm ve Yöresel Değerler Teknik Destek Programı | kısıt yok (tüm türler) | belediye/mahalli idare; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 66 | OKA 2026 İhracatta İkiz Dönüşüm Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; birlikler; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 69 | EIC Accelerator 2026 (Open ve Challenges) | Şirket | — |
| 71 | EIC STEP Scale Up 2026 | Şirket | — |
| 72 | EIC Transition 2027 | Şirket | üniversite/araştırma kurumu |
| 73 | Innowwide 5. Çağrı – Uluslararası Pazar Fizibilite Projeleri | Şirket | — |
| 74 | EIT Urban Mobility KOBİ Pazar Genişleme Açık Çağrısı 2027 | Şirket | — |
| 76 | EIT Health İnovasyon Doğrulama Çağrısı 2027 | Şirket | — |
| 83 | Alanı Genişlet Cansuyu Desteği (Dönem I) | Dernek, Kulüp, Vakıf, Kooperatif | tüzel kişiliği olmayan grup |
| 84 | Alanı Genişlet Çekirdek Destek (Dönem I) | Dernek, Vakıf, Kooperatif | — |
| 85 | Alanı Genişlet Köklenme Desteği | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | — |
| 88 | Front Line Defenders Koruma Hibeleri | Dernek, Kulüp, Vakıf, Federasyon | bireyler |
| 95 | TÜBİTAK 1007 Balistik Kıyafet Geliştirilmesi Projesi Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 96 | TÜBİTAK 1007 Balistik Amaçlı Aromatik Poliamid Geliştirilmesi Projesi Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 97 | Ufuk Avrupa BiodivERsA+ 2026 Ortak Çağrısı (BiodivFuture) | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 98 | TÜBİTAK 1831 Yeşil İnovasyon Teknoloji Mentörlük Çağrısı | Şirket | kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 99 | Teknoloji Hamlesi Programı – İleri Malzeme Teknolojileri ve Kritik Hammaddeler Çağrısı | Şirket | — |
| 100 | KOSGEB Stratejik Ürün Destek Programı | Şirket | — |
| 101 | KOSGEB Girişimci Destek Programı – İş Kurma Desteği | Şirket | — |
| 102 | KOSGEB KOBİ Dijital Dönüşüm Destek Programı | Şirket | — |
| 103 | KOSGEB YÖNDE – Yönderlik ve Değerlendirme Destek Programı | Şirket | — |
| 106 | Ticaret Bakanlığı Pazara Giriş Belgesi Desteği (5973 sayılı Karar) | Şirket | — |
| 107 | Ticaret Bakanlığı Yurt Dışı Fuar Katılım Desteği (5973 sayılı Karar) | Şirket | birlikler |
| 108 | Ticaret Bakanlığı Marka ve TURQUALITY® Desteği (5973 sayılı Karar) | Şirket | birlikler |
| 109 | Ticaret Bakanlığı E-İhracat Destekleri (5986 sayılı Karar) | Şirket | birlikler |
| 111 | Kültür ve Turizm Bakanlığı Sinema Genel Müdürlüğü Etkinlik ve Proje Destekleri | kısıt yok (tüm türler) | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; bireyler; sendika/baro (kurum türü karşılığı yok) |
| 112 | Teknogirişim Rozeti (Sanayi ve Teknoloji Bakanlığı) | Şirket | — |
| 113 | Yatırım Teşvik Belgesi – 9903 sayılı Yatırımlarda Devlet Yardımları Hakkında Karar | Şirket, Dernek, Vakıf, Kooperatif | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler |
| 115 | OKA 2026 Katma Değerli Üretim ve İhracat Odaklı Fizibilite Desteği Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 116 | OKA 2026 Turizm Odaklı Yatırım Projeleri Fizibilite Desteği Programı | Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; birlikler |
| 117 | OKA 2026 Sosyal Kalkınma ve Girişimcilik Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; birlikler; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 118 | KUZKA 2026 Destinasyon Geliştirme Teknik Destek Programı | Şirket, Dernek, Vakıf, Kooperatif | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; belediye/mahalli idare; üniversite/araştırma kurumu; birlikler |
| 119 | KUZKA 2026 Tarımda Verimlilik ve Katma Değerin Artırılması Teknik Destek Programı | Şirket, Kooperatif | belediye/mahalli idare; üniversite/araştırma kurumu; birlikler; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 120 | KUZKA 2026 Yerel Ürün Ticarileştirme ve KOBİ Destek Merkezi Teknik Destek Programı | Şirket, Kooperatif | üniversite/araştırma kurumu; okul/eğitim kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 121 | MEVKA 2026 Sosyal Kalkınma ve Girişimcilik Teknik Destek Programı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; üniversite/araştırma kurumu; belediye/mahalli idare |
| 122 | MEVKA 2026 Turizm Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; okul/eğitim kurumu |
| 123 | DOKA 2026 Turizm Teknik Destek Programı | Dernek, Kulüp, Vakıf, Federasyon | belediye/mahalli idare; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 124 | Çukurova KA 2026 Fizibilite Desteği Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 125 | SERKA 2026 Teknik Destek Programı | kısıt yok (tüm türler) | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 126 | MARKA 2026 Yenilikçi Tarım Faizsiz Kredi Desteği Programı | Şirket | — |
| 127 | BAKKA 2026 Yönetim Danışmanlığı Teknik Destek Programı | Şirket | kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 128 | BAKKA 2026 Yerel Ürünlerin Markalaşması Teknik Destek Programı | Şirket, Dernek, Vakıf, Kooperatif | kamu kurumu; belediye/mahalli idare; kamu niteliğindeki meslek kuruluşu/oda; birlikler; üniversite/araştırma kurumu |
| 129 | BAKKA 2026 Fizibilite Desteği Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | belediye/mahalli idare; üniversite/araştırma kurumu; kamu kurumu; kamu niteliğindeki meslek kuruluşu/oda; OSB/KSS/teknopark/TTO/İŞGEM/serbest bölge yönetimi |
| 130 | KUDAKA 2026 Anadoludakiler Coğrafi İşaretli Ürünlerin Üretimi ve Tanıtımı Mali Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 131 | FKA 2026 Uygulamalı Dış Ticaret Danışmanlığı Programı | Şirket | — |
| 132 | İSTKA GovTech İstanbul Destek Programı | Şirket | kamu kurumu; belediye/mahalli idare; üniversite/araştırma kurumu; kamu niteliğindeki meslek kuruluşu/oda |
| 133 | Alanı Genişlet Gençlik Örgütleri Destek Programı | Dernek, Kulüp, Vakıf, Federasyon, Kooperatif | tüzel kişiliği olmayan grup |
| 135 | Sumitomo Vakfı Yurt Dışı Kültürel Miras Koruma Hibesi | Dernek, Vakıf | kamu kurumu; bireyler |
| 137 | EFCSN Doğruluk Kontrolü Kuruluşları Koruma Hibesi | kısıt yok (tüm türler) | — |
| 138 | Akdeniz Tatlı Su Ekosistemleri Donörler Girişimi (DIMFE) 2026 Hibe Çağrısı | Şirket, Dernek, Kulüp, Vakıf, Federasyon | belediye/mahalli idare; üniversite/araştırma kurumu |
| 139 | Ankara KA Sosyal Girişimcilik Ekosistemi Kapasite Geliştirme Mali Destek Programı | Şirket, Dernek, Vakıf, Kooperatif | — |
| 140 | Oneness Revival Team Yerel ve Taban Örgütleri Hibesi (2026) | Dernek, Kulüp, Vakıf, Federasyon | — |
| 141 | CIVICUS Kriz Müdahale Fonu 2026 | Dernek, Kulüp, Vakıf, Federasyon | tüzel kişiliği olmayan grup |
| 142 | Wildlife Acoustics Ekipman Hibesi 2026 | Dernek, Vakıf | üniversite/araştırma kurumu |
| 143 | Sense Foundation Brussels 2026 Çağrısı | Dernek, Kulüp, Vakıf, Federasyon | — |
| 145 | TÜBİTAK 2531 TÜBİTAK–DAAD (Almanya) İkili İş Birliği Seyahat Desteği 7. Çağrı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 147 | Eureka Globalstars Japonya 2026 Çağrısı | Şirket | — |
| 148 | TÜBİTAK 2572 TÜBİTAK–Ürdün (NCRD) İkili İşbirliği Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 150 | TÜBİTAK 1007 Alternatif Haberleşme Sistemi Geliştirilmesi Projesi Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 151 | Innowwide 5. Çağrısı (Yenilikçi KOBİ’ler İçin Avrupa Ortaklığı) | Şirket | — |
| 152 | Ufuk Avrupa Sürdürülebilir Mavi Ekonomi Ortaklığı (SBEP) 2026 Ortak Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 153 | Ufuk Avrupa FOREST Ortaklığı 2026 Ortak Çağrısı (FORESTPathways) | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 156 | Ufuk Avrupa Su Güvenliği Ortaklığı (Water4All) 2026 Ortak Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 157 | Ufuk Avrupa Kentsel Geçişler Ortaklığı (DUT) 2026 Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 158 | TÜBİTAK 1707 Siparişe Dayalı Ar-Ge KOBİ Destekleme Çağrısı (2026/3) | Şirket | — |
| 159 | BiGG+ Tohum Yatırım 2026 Yılı 1. Çağrısı | Şirket | — |
| 160 | Eureka EUROGIA2030 Kümesi 31. Çağrısı | Şirket | — |
| 161 | TÜBİTAK 1501 Sanayi Ar-Ge Destek Programı (2026/2) | Şirket | — |
| 162 | TÜBİTAK 1507 KOBİ Ar-Ge Başlangıç Destek Programı (2026/2) | Şirket | — |
| 163 | Eureka Xecs 2026 Uygulamalı Kuantum Teknolojileri Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |
| 164 | Eureka SMART Kümesi 10. Çağrısı | Şirket | — |
| 165 | Temiz Enerji Geçişi Ortaklığı (CETPartnership) 2026 Ortak Çağrısı | Şirket | üniversite/araştırma kurumu; kamu kurumu |

Not: Bu tablodaki sıra numarası, JSON dizisindeki sıradır (1 tabanlı). Kaynak ifadelerin tamamı JSON'da `sources` alanında kelimesi kelimesine durur.
