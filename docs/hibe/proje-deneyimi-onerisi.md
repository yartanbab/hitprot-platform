# Hibe kataloğu — asgari proje deneyimi önerisi

> **Durum:** UYGULANMAYACAK (2026-12-04 kararı). Şart yalnız 3 programda var. Programda bu alan yok ve profildeki "Proje deneyimi" eşleştirmede kullanılmıyor. 3 program için eşleştirme kuralı açmaya değmez görüldü. Tohum verisine ve koda dokunulmadı; bu doküman kayıt olarak duruyor. Makine verisi: [`proje-deneyimi-onerisi.json`](proje-deneyimi-onerisi.json) (`id, name, file, minExperienceBand, isPreference, confidence, sources, note`).

Bant değerleri (`NgoProjectExperienceBand`): Yok=0, BirUc=1 (1-3 proje), DortOn=2, OnBirYirmiBes=3, YirmiBesUstu=4. `null` = şart yok. Kaynak yalnız seed metinleridir (`eligibleApplicants`, `description`, `objective`, `priorities`, `documents`); gerçek çağrı rehberlerindeki puanlama ölçütleri seed'de yoksa burada da yoktur.

## Özet

- Asgari proje deneyimi **ŞARTI olan** program: **3** / 166 (hepsi BirUc = en az 1 proje)
- **Tercih/avantaj** olarak geçen (şart değil, `minExperienceBand = null`, `isPreference = true`): **5**
- Şart da tercih de olmayan: **158** (bunların 9 tanesi belirsiz/alternatif-yollu ifade taşıdığı için notlu)
- Bant dağılımı: BirUc (1-3 proje): 3; diğer bantlar (DortOn, OnBirYirmiBes, YirmiBesUstu): 0
- Güven: kesin 154 · belirsiz 1 · tahmin 11

## Şart olan programlar

| # | Program | Bant | Tercih? | Güven | Kaynak ifadeler | Gerekçe |
|---|---|---|---|---|---|---|
| 72 | EIC Transition 2027 | 1 BirUc (1-3 proje) | hayır | kesin | «Daha önce AB destekli projelerde (EIC Pathfinder, ERC Proof of Concept, Ufuk Avrupa/H2020 Sütun II RIA, EDF sivil uygulamaları vb.) en az TRL 3-4'e ulaşmış sonuçların» | Başvurunun konusu, daha önce AB destekli bir projede (EIC Pathfinder, ERC PoC, Ufuk Avrupa/H2020 vb.) elde edilmiş sonucun olgunlaştırılması → en az 1 önceki AB projesi gerekir. |
| 75 | EIT Community Enhance NEB 2027 Açık Çağrısı | 1 BirUc (1-3 proje) | hayır | kesin | «Lider ortak: Çağrı El Kitabı Ek 4'te listelenen 2025 veya 2026 Connect NEB / Co-create NEB projelerinde lider ya da ortak olarak yer almış kuruluş» • «Daha önce Connect NEB veya Co-create NEB projesi yürütmüş ortakların» | Lider ortak 2025/2026 Connect NEB veya Co-create NEB projesinde yer almış olmalı → en az 1 proje. |
| 159 | BiGG+ Tohum Yatırım 2026 Yılı 1. Çağrısı | 1 BirUc (1-3 proje) | hayır | kesin | «1812 programının tohum öncesi yatırım aşamasında yatırım almış ve projesini tamamlamış, Türkiye'de yerleşik sermaye şirketleri» • «1512 Girişimcilik Destek Programı ile desteklenen projesini tamamlamış, Türkiye'de yerleşik sermaye şirketleri» | TÜBİTAK 1812 veya 1512 destekli projesini tamamlamış şirketler → en az 1 tamamlanmış proje. |

## Gözden geçirilecekler (tercih, belirsiz ve alternatif yollu ifadeler)

| # | Program | Bant | Tercih? | Güven | Kaynak ifadeler | Gerekçe |
|---|---|---|---|---|---|---|
| 9 | Global EbA Fonu 2026 Küçük ve Orta Ölçekli Hibeler | — | hayır | belirsiz | «Yerel toplulukları, Yerli Halkların bilgisini ve toplumsal cinsiyet perspektiflerini kapsayan ilgili deneyime sahip olması» | "İlgili deneyime sahip olması" proje değerlendirme ölçütleri arasında; sayı/süre verilmemiş, proje sayısına çevrilemez → şart sayılmadı. |
| 15 | ETKİNİZ AB Programı Destekleri | — | evet | kesin | «Önceden izleme deneyimi şartı aranmadığından, izleme faaliyetine ilk kez başlayan STÖ’ler de başvuru yapabilir. • Önceden gerçekleştirilmiş bir izleme çalışması, uygunluk değerlendirmesinde tercih sebebidir» | Şart YOK (açıkça "önceden izleme deneyimi şartı aranmaz"); önceden yapılmış izleme çalışması uygunluk değerlendirmesinde TERCİH sebebi. Uzun Dönem Destekleri deneyimli örgütlere yönelik ama bant şartı verilmemiş. |
| 18 | EED Demokrasi Aktörlerine Hibe Desteği | — | hayır | tahmin | «Üç bağımsız referansın iletişim bilgileri» | Üç bağımsız referans kişisi isteniyor; proje sayısı şartı değil. |
| 30 | ETKİNİZ Çevresel Haklar ve İklim Adaleti Tematik Desteği | — | evet | kesin | «Önceden izleme deneyimi şartı aranmadığından, izleme faaliyetine ilk kez başlayan STÖ’ler de başvuru yapabilir. • Önceden gerçekleştirilmiş bir izleme çalışması, uygunluk değerlendirmesinde tercih sebebidir» | Şart YOK; önceki izleme çalışması TERCİH sebebi (ETKİNİZ ile aynı metin). |
| 31 | Interreg NEXT MED 2026 Üçüncü Teklif Çağrısı | — | hayır | tahmin | «Başvuru sahiplerinin, MMM kapsamındaki mevcut Interreg projelerinden en az bir çıktıyı temel alarak» | Kapitalizasyon çağrısı: mevcut bir Interreg MMM projesinin çıktısı temel alınmalı; başvuranın o projeyi yürütmüş olması istenmiyor → bant şartı verilmedi (isterseniz BirUc yapılabilir). |
| 48 | MEVKA 2026 Kırsal Kalkınma Teknik Destek Programı | — | hayır | tahmin | «Referans Mektupları / iş bitirme beyanı – son 5 yılda en az 2» | Referans mektubu/iş bitirme beyanı (son 5 yılda en az 2) danışman/yüklenici için; başvuranın proje deneyimi şartı değil. |
| 65 | OKA 2026 Anadoludakiler: Turizm ve Yöresel Değerler Teknik Destek Programı | — | evet | tahmin | «EK-F Daha Önce Alınan Teknik Destekler İçin Değerlendirme Formu (avantaj sağlayıcı, isteğe bağlı)» | Daha önce alınan teknik destekler için değerlendirme formu "avantaj sağlayıcı, isteğe bağlı" → TERCİH/avantaj, şart değil. |
| 66 | OKA 2026 İhracatta İkiz Dönüşüm Teknik Destek Programı | — | evet | tahmin | «EK-F Daha Önce Alınan Teknik Destekler İçin Değerlendirme Formu (avantaj sağlayıcı, isteğe bağlı)» | Daha önce alınan teknik destekler formu "avantaj sağlayıcı, isteğe bağlı" → TERCİH/avantaj, şart değil. |
| 85 | Alanı Genişlet Köklenme Desteği | — | hayır | tahmin | «Diğer STÖ'ler: son iki yılda gençlik hakları/katılımı programı yürütmüş olanlar» • «Gençlik örgütleri: kuruluş belgesinde gençlik çalışması ve yönetim kurulunun en az üçte biri 35 yaş altı» | "Diğer STÖ'ler" yolunda son 2 yılda gençlik programı yürütmüş olma şartı var (≈ BirUc), ama "Gençlik örgütleri" yolunda proje şartı yok (3 yıl örgütsel geçmiş) → yollardan en düşüğü: şart yok. |
| 117 | OKA 2026 Sosyal Kalkınma ve Girişimcilik Teknik Destek Programı | — | evet | tahmin | «EK-I Daha Önce Alınan Teknik Destekler İçin Değerlendirme Formu (avantaj sağlayıcı, isteğe bağlı)» | Daha önce alınan teknik destekler formu "avantaj sağlayıcı, isteğe bağlı" → TERCİH/avantaj, şart değil. |
| 122 | MEVKA 2026 Turizm Teknik Destek Programı | — | hayır | tahmin | «Referans Mektupları / iş bitirme beyanı – son 5 yılda en az 2» | Referans mektubu/iş bitirme beyanı (son 5 yılda en az 2) danışman/yüklenici için; başvuranın proje deneyimi şartı değil. |
| 140 | Oneness Revival Team Yerel ve Taban Örgütleri Hibesi (2026) | — | hayır | tahmin | «THRIVE için: daha önce ORT'den fon almış ve iyi durumda olan kuruluşlar» • «THRIVE (Gelişim) Hibesi: ORT tarafından daha önce fonlanmış ve iyi bir sicile sahip (good standing) kurumların» | THRIVE kanalı daha önce ORT fonu almış kuruluşa (≈ BirUc) bağlı, SEED kanalı ilk kez fon alanlara açık → program düzeyinde şart yok (kanal bazlı). |
| 146 | TÜBİTAK 2247-A Ulusal Lider Araştırmacılar ve 2247-D Ulusal Genç Liderler Programı | — | hayır | tahmin | «TÜBİTAK 1001/1003/1004/1005/1007/3501/COST/1071/1505/2232/2236/2247-B kapsamında en az bir projeyi yürütücü olarak tamamlamış olmak» • «Tablo 1 yayın puanı (2247-A fen/mühendislik/sağlık 30, sosyal 20; 2247-D 20/15) ya da tamamlanmış ERC/Ufuk Avrupa koordinatörlüğü ya da TÜBİTAK/TÜBA ödülü» | Bireysel araştırmacı programı: "tamamlanmış TÜBİTAK projesi" ile "yayın puanı / ERC / ödül" alternatif yollar → tek başına proje şartı sayılmadı. Platform müşterisi dışı. |
| 154 | TÜBİTAK 4006 Bilim Fuarları Destekleme Programı (13. Dönem) | — | hayır | tahmin | «4006-B: daha önce en az 2 bilim fuarı düzenlemiş okullar (liste yayımlanmıştır)» | 4006-B için "daha önce en az 2 bilim fuarı düzenlemiş okul" (≈ BirUc) var, 4006-A'da yok → program düzeyinde şart yok. Platform müşterisi dışı (okul). |

## Not

- Kalkınma ajansı programlarının çoğunda başvuru rehberindeki puanlama ölçütleri "benzer proje deneyimi" içerir, ancak seed'de bu ayrıntı yok; bu yüzden onlarda şart önerilmedi.
- STK profilindeki bant alanı yalnız doluluk yüzdesine sayılan profil verisi olduğundan (enum açıklaması), bu alan eşleştirmede bir **eleme** ölçütü olmayacaksa yalnız "şart" işaretli 3 program anlamlıdır.
- Şart önerilen 3 program da şirket/konsorsiyum odaklıdır (EIC Transition, EIT NEB Enhance, BiGG+); STK deneyim bandı bunlara doğrudan karşılık gelmez.
