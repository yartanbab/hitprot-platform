# Görev Listesi (/Tasks · Liste görünümü) — Değerlendirme Raporu

- **Tarih:** 2026-12-06
- **Kapsam:** `/Tasks` liste görünümü; aynı ortak altyapıyı kullanan Proje Detayı › Görevler listesi; görev kodu (GRV-N) üretimi
- **Yöntem:** Kod okuma + yerel uygulamada (https://localhost:44386, host `admin`) tarayıcı ölçümü + yerel SQL Server veritabanında sorgu
- **Kod değişikliği:** YAPILMADI (yalnız bu rapor)

---

## 1. Genel değerlendirme

| | |
|---|---|
| İncelenen bileşen | Görev listesi tablosu (DataTables, sunucu taraflı sayfalama), kolon seçici, varsayılan sıralama, görev kodu |
| Amacı | Tüm projelerdeki görevleri tek yerde süzmek, sıralamak, toplu işlem yapmak |
| Platformdaki yeri | Görev modülünün ana girişi; Kanban, Takvim, Gantt, Finans, Galeri sekmeleriyle aynı süzgeci paylaşır. Aynı tablo deseni Proje Detayı'nda da var |
| Genel değerlendirme | Süzgeç, şerit sayaçları, toplu işlem, klavye, mobil kart ve yükleme/hata durumları olgun. **Kolon genişliği** ve **görev kodu** tarafında kullanıcının fark ettiği iki sorun, ölçümle doğrulanmış gerçek hatalar. Görev kodunda ayrıca **veri bütünlüğü sorunu** var (aynı kurumda 57 görev aynı koda sahip) |
| **Karar** | **DÜZELTİLMELİ** — kolon genişliği P1, görev kodu üretimi P0/P1, sıralama P1 |

---

## 2. Bildirilen sorun 1 — “Kolon kapattıkça boşluk artıyor”

### Kök neden (doğrulandı)
`Pages/Tasks/index.js` kolonlara yüzde genişlik veriyor: seçim 34px, Başlık %26, Proje %12, Atanan %10, Durum %10, Öncelik %9, Efor %11, Başlangıç %10, Bitiş %12 (toplam %100). Tablo `table-layout: fixed`. Kolon gizlenince yüzdelerin toplamı %100'ün altına iniyor ve DataTables genişlikleri yeniden hesaplarken **boşalan alanın büyük kısmını ilk kolona — seçim kutusuna —** veriyor. Başlık neredeyse sabit kalıyor.

Ölçüm (1680px pencere, tablo 1330px):

| Durum | Seçim kutusu kolonu | Başlık kolonu |
|---|---|---|
| Tüm kolonlar açık | 36px | 336px |
| Efor + Başlangıç kapalı | **279px** | 346px |
| Proje + Efor + Başlangıç + Bitiş kapalı | **598px** | 346px |

1024px pencerede (Proje/Efor/Başlangıç dar ekranda otomatik düşüyor) kullanıcı hiçbir şey kapatmadan bile seçim kolonu **304px**. Ekran görüntüsündeki “başlık ortada yüzüyor” görüntüsü budur.

**Aynı hata Proje Detayı › Görevler'de de var** (`Pages/Projects/ProjectDetails.js`, aynı yüzde deseni): 3 kolon kapalıyken seçim kolonu 532px.

### Tercih edilen davranış: Başlık uzasın — doğru tercih
Başlık, satırdaki tek değişken uzunluklu ve en çok okunan alan; diğer kolonların içeriği (avatar, çip, tarih) sabit genişlikte. Boşalan alanın Başlık'a gitmesi hem okunabilirliği hem satır yüksekliğini (etiketler alt satıra daha az kayar) iyileştirir. Bu tercihe katılıyorum.

### Çözüm yönü (tarayıcıda denendi)
- Sabit içerikli kolonlara **piksel** genişlik (seçim 36, Atanan ~90, Durum ~130, Öncelik ~100, Tarih ~120, Proje ~160, Efor ~130), **Başlık'a genişlik verilmemesi**, `autoWidth: false`.
- Konsoldan geçici deneme sonucu: 4 kolon kapalıyken seçim kolonu 598px → **36–51px**, Başlık 346px → **419–499px**. Kalan küçük pay hâlâ diğer kolonlara da orantılı dağılıyor; “boşluğun TAMAMI Başlık'a” için uygulamada `columns.adjust()` sonrası colgroup'ta Başlık sütununun genişliğini boşaltan küçük bir adım gerekebilir — uygulama sırasında ölçülerek kesinleştirilecek.
- Düzeltme ortak yere (`apya-task-console.js` içindeki `createColumnPrefs`/kolon yardımcıları) konmalı ki iki sayfa birlikte düzelsin.

---

## 3. Bildirilen sorun 2 — “Görev kodu sırası belli değil, sıra yok gibi”

Bu tek bir hata değil; üç ayrı sorunun birleşimi.

### 3a. Listede görev kodu hiç görünmüyor ve koda göre sıralanamıyor
- `TaskDto.Code` (`GRV-17`) var; Kanban kartı, Galeri, alt görev satırı ve detay sayfası gösteriyor. **Liste görünümünde kod kolonu yok.** Kullanıcı listede kod göremediği için sıranın mantığını da çıkaramıyor.
- `/Tasks` varsayılan sırası **Bitiş tarihi artan** (QA-27 kararı). Ekran görüntüsünde ilk satırların hepsi “Tamamlandı” — eski tarihli kapanmış işler en üstte, açık iş aşağıda kalıyor.

### 3b. Proje Detayı listesi rastgele sırada (doğrulandı — HATA)
`ProjectDetails.js` → `order: [[0, 'asc']]`. Kullanıcının toplu işlem yetkisi varsa 0. kolon **seçim kutusudur** ve `data: 'id'` taşır. Sonuç, ağ isteğinde ölçüldü:

```
GET /api/app/task?projectId=…&rootOnly=true&sorting=id asc&…
```

Görevler **GUID'e göre** sıralanıyor; anlamsız, rastgele bir sıra. Aynı projede ilk sayfa: `GRV-12, GRV-2, GRV-1, GRV-9, GRV-14, GRV-13, GRV-186, GRV-8, GRV-6`. Toplu işlem yetkisi olmayan kullanıcıda 0. kolon Başlık olduğu için sıra alfabetik — yani **aynı ekran rolüne göre farklı sıralanıyor.**

### 3c. Görev kodu üretimi bozuk — aynı kod birden çok göreve veriliyor (doğrulandı — VERİ BÜTÜNLÜĞÜ)
Üretim: `TaskManager.GetNextNumberAsync()` = kiracıdaki `MAX(Number) + 1`. Dört kusur var:

1. **Toplu oluşturmada hepsi aynı numarayı alıyor.** `TaskAppService.CreateAsync` görevi `InsertAsync(newTask)` ile **autoSave olmadan** ekliyor. Excel içe aktarma (`FullImportModal.SaveAsync`) gibi tek istekte (tek unit of work) çok görev oluşturan akışlarda kaydedilmemiş satırlar `MAX`'a görünmüyor → her görev aynı numarayı alıyor.
   **Yerel veride kanıt (HÜDAYİM kiracısı):** 159 görev, yalnız 7 farklı numara. 2026-12-05 12:22'de 1 saniyede oluşturulan **57 görevin hepsi GRV-1**, 14:06'da oluşturulan **95 görevin hepsi GRV-2**.
2. **Silinen görevlerin numarası yeniden veriliyor.** `MAX` sorgusu soft-delete süzgecinden geçiyor; silinen en büyük numara tekrar kullanılıyor. HÜDAYİM'de Ekim'de oluşturulup silinen GRV-1…7 vardı → Aralık'ta numaralama yeniden 1'den başladı. Host'ta GRV-193 beş kez (4'ü silinmiş) verilmiş.
3. **Üç oluşturma yolu numara HİÇ atamıyor** (`AssignNumber` çağrısı yok → kod “GRV-—” olur):
   - `Ai.Application/AiTaskGeneratorAppService.cs` (yapay zekâ ile görev üretme)
   - `Application/Grants/GrantApplicationConversionAppService.cs` (hibe başvurusundan projeye dönüşüm)
   - `Application/Tasks/DraftApprovedEventHandler.cs` (taslak onayı)
   Yerel veride şu an 0 numaralı görev yok (bu yollar yerelde son dönemde kullanılmamış olabilir) — **canlı veride ölçülmedi.**
4. **Benzersizlik güvencesi yok.** `(TenantId, Number)` üzerinde ne benzersiz indeks ne eşzamanlılık koruması var; iki kullanıcı aynı anda görev açarsa da aynı kod çıkabilir.

Yerel veride tekrar eden numara görülen kiracı sayısı: **7** (host dâhil).

**Etkisi:** `GRV-N` kullanıcıya “kimlik” olarak sunuluyor: engelleyen görev listesi (`BlockedByCodes`), bütçe raporu, galeri, detay sayfası başlığı, şablondan oluşturma sırası (`TaskTemplateManager` alt görevleri `Number`'a göre diziyor). Aynı kodu taşıyan iki görev bu yerlerin hepsinde karışıklık üretir.

---

## 4. Genel değerlendirme (sorulan iki konu dışı)

### Doğru çalışanlar
- Süzgeç modeli (chip + “＋ Filtre”), URL'de durum saklama, şerit sayaçlarının süzgeçten bağımsız kapsam sayacı olması — tutarlı ve belgelenmiş.
- Yükleniyor (iskelet satır), hata (Tekrar dene kartı), boş durum; geç dönen eski isteğin yeni sonucu ezmemesi (`apya.latest`).
- Kolon tercihi `localStorage`'da; dar ekranda kolonların otomatik düşmesi; mobil kart düzeni sınıf tabanlı (nth-child değil) — doğru karar.
- Bitiş sıralamasında tarihsiz görevlerin sağlayıcıdan bağımsız sona gitmesi (`ApplySorting`) — doğru.

### Eksik / sorunlu (önem sırasına göre ayrıca §6'da)
- **Varsayılan sıra kapanmış işi üste çıkarıyor.** Bitiş artan + durum ayrımı yok → “Tamamlandı” satırları en üstte. Varsayılan beklenti: açık işler önce, sonra bitişe göre.
- **Efor “0s / 46s”** — “s” Türkçede saniye olarak da okunur. “sa” ya da “saat” daha az yanlış anlaşılır.
- **Sayfa başına 10 kayıt** varsayılanı tüm projeleri gösteren bir liste için az (88 kayıt → 9 sayfa).
- **Kolon seçicide Başlık/Atanan/Durum/Öncelik sabit** — makul; ama Proje kapatılınca proje bağlamı tamamen kayboluyor, satırda alt bilgi olarak bile görünmüyor.
- **Görev kodu listede yok** (§3a) — Kanban'da var, listede yok: görünümler arası tutarsızlık.

### Platform bağlantıları
- **Öncesi:** Görevler; elle oluşturma, Excel içe aktarma, şablon, proje oluşturma, kopyala/taşı, yapay zekâ üretimi, hibe dönüşümü, taslak onayı, sorun (issue) bağlantısıyla oluşuyor — **9 ayrı oluşturma yolu**, numara ataması her birinde ayrı ayrı yazılmış (kopyala-yapıştır; 3'ünde unutulmuş).
- **Sonrası:** `Code` → bağımlılık uyarıları, bütçe raporu, galeri, detay başlığı, şablon sırası. `Number` sıralaması → şablon alt görev sırası.
- **Yanında:** Proje Detayı görev listesi (aynı tablo deseni → aynı genişlik hatası + GUID sırası), Kanban (kodu zaten gösteriyor), `apya-task-console.js` ortak yardımcıları.

---

## 5. Test sonuçları

| Test | Beklenen | Gerçek | Durum |
|---|---|---|---|
| /Tasks, 4 kolon kapat (1680px) | Boşalan alan Başlık'a | Seçim kolonu 598px, Başlık 346px sabit | ❌ |
| /Tasks, hiçbir kolon kapatmadan 1024px | Seçim kolonu ~36px | 304px (otomatik düşen kolonların payı) | ❌ |
| Proje Detayı, 3 kolon kapat | Boşalan alan Başlık'a | Seçim kolonu 532px | ❌ |
| Önerilen px + Başlık genişliksiz (konsol denemesi) | Seçim ~36px, Başlık büyür | Seçim 36–51px, Başlık 419–499px | ✅ (kısmi — kalan pay orantılı dağılıyor) |
| Proje Detayı varsayılan sıralama isteği | Anlamlı bir alan | `sorting=id asc` (GUID) | ❌ |
| Görev numarası tekilliği (yerel DB, kiracı başına) | Her numara tek | 7 kiracıda tekrar; HÜDAYİM'de 57×GRV-1, 95×GRV-2 | ❌ |
| Numarasız görev (Number=0) | Yok | Yerel DB'de yok | ✅ (yerel) |

**Yapılamayanlar:** Canlı veritabanında tekrar eden / 0 numaralı görev sayımı; yapay zekâ, hibe dönüşümü ve taslak onayı yollarının uçtan uca denenmesi; mobil cihazda görsel kontrol; eşzamanlı oluşturma (yarış) testi. Deneyler yalnız konsoldan geçiciydi; kullanıcı kolon tercihi (`apya.tasks.columns`) değiştirilmedi.

---

## 6. Tespit edilen sorunlar ve öneriler

### P0 — Kritik
**P0-1 · Görev kodu toplu oluşturmada çoğalıyor, silinen numaralar yeniden veriliyor**
- *Neden önemli:* Kullanıcıya kimlik olarak sunulan kod birden çok görevi gösteriyor; bağımlılık uyarıları, bütçe raporu, dışarıyla yapılan yazışmalar yanlış göreve işaret eder. Veri her içe aktarmada bozulmaya devam ediyor.
- *Çözüm (en düşük riskli sıra):*
  1. `GetNextNumberAsync`: soft-delete süzgecini kapatarak MAX al (`DataFilter.Disable<ISoftDelete>()`), böylece silinen numara tekrar verilmez.
  2. Aynı unit of work içinde verilen son numarayı hatırla (UoW'a bağlı küçük sayaç) **ya da** `CreateAsync`'te `InsertAsync(…, autoSave: true)` — diğer yollarda (`TaskManager.Clone`, `TaskTemplateManager`) zaten bu desen kullanılıyor.
  3. Tüm oluşturma yollarını tek noktaya topla: numara ataması `TaskManager` içinde bir “oluştur” metoduna alınsın; 9 yol bunu çağırsın.
- *Etki alanı:* `TaskManager`, `TaskAppService.CreateAsync`, 3 eksik yol; şema değişikliği yok (1–3).
- *Zorluk:* Düşük–orta. *Risk:* Düşük; mevcut numaralar değişmez.

**P0-2 · Mevcut bozuk numaraların onarımı** — **KARAR GEREKİR**
- Tekrar eden numaralara yeni numara verilmesi (en eskisi kodunu korur, diğerleri MAX+1'den yeniden numaralanır). Bu, kullanıcıların gördüğü kodu değiştirir; canlıda da aynı durum varsa dışarıya iletilmiş kodlar eskir.
- Onarım sonrası `(TenantId, Number)` için **benzersiz indeks** (şema değişikliği, çift provider migration) — yarışları kalıcı olarak keser. Önce canlıda tekrar sayısı ölçülmeli.

### P1 — Yüksek
**P1-1 · Kolon gizlenince boşluk seçim kolonuna gidiyor** (iki sayfa)
- *Çözüm:* §2'deki px + Başlık genişliksiz + `autoWidth:false`; ortak yardımcıda. Başlık'a `min-width` korunmalı.
- *Etki:* `Pages/Tasks/index.js`, `Pages/Projects/ProjectDetails.js`, `wwwroot/js/apya-task-console.js`, gerekirse `apya-shell.css`. Mobil kart düzeni sınıf tabanlı olduğu için etkilenmemeli — yine de 375px'te kontrol edilmeli.
- *Zorluk:* Düşük. *Risk:* Düşük (yalnız görsel).

**P1-2 · Proje Detayı GUID'e göre sıralıyor, sıra role göre değişiyor**
- *Çözüm:* `order` sabit indeks yerine ada göre (`/Tasks`'taki `dueColumn` deseni) — Bitiş ya da Kod kolonu.
- *Zorluk:* Çok düşük.

**P1-3 · 3 oluşturma yolunda numara atanmıyor** (P0-1 madde 3 ile birlikte kapanır)

### P2 — Orta
**P2-1 · Listeye “Kod” kolonu + koda göre sıralama.** `Number` entity alanı olduğu için ABP dinamik sıralaması ek kod istemeden çalışır. Kolon dar (≈80px), monospace, Başlık'ın solunda; kolon seçicide kapatılabilir. P0-1 düzelmeden eklenirse kullanıcı tekrar eden kodları açıkça görür — **önce P0-1.**
**P2-2 · Varsayılan sıra: açık işler önce.** Sunucuda `Status` kapalı/açık ayrımı + Bitiş (ya da varsayılan “açık” süzgeci). QA-27 kararını genişletir, onu bozmaz.
**P2-3 · `(TenantId, Number)` indeksi** — koda göre sıralama ve MAX sorgusu için de gerekli (P0-2 ile aynı migration).

### P3 — Düşük
- Efor birimi “s” → “sa”.
- Varsayılan sayfa boyutu 10 → 25.
- Proje kolonu kapalıyken proje adını başlık altında küçük metin olarak gösterme seçeneği.

---

## 7. İdeal yapı (özet)

- **Görev kodu:** tek giriş noktası (`TaskManager`), kiracı içinde silinenler dâhil MAX, UoW içinde artan sayaç, veritabanında `(TenantId, Number)` benzersiz indeks. Kod hiçbir zaman yeniden kullanılmaz.
- **Liste:** `[✓ 36px] [Kod 80px] [Başlık — kalan tüm alan] [Proje 160] [Atanan 90] [Durum 130] [Öncelik 100] [Efor 130] [Başlangıç 110] [Bitiş 130]`. Kolon kapatıldıkça yalnız Başlık genişler. Varsayılan sıra: açık işler önce, sonra Bitiş; koda göre sıralama tek tıkla.
- **Proje Detayı:** aynı kolon/sıralama kuralları, aynı ortak yardımcı.

## 8. Uygulama planı (öneri — onay bekliyor)

1. **PR-A (şemasız):** numara üretimi düzeltmesi (P0-1 madde 1–3) + birim testleri (toplu oluşturmada farklı numara; silinen numara yeniden verilmez; 3 yol numara atar). → doğrulama: `dotnet test` ilgili testler, Excel içe aktarma ile 5 görev → 5 farklı kod.
2. **PR-B (şemasız, UI):** kolon genişliği (P1-1) + Proje Detayı sıralaması (P1-2). → doğrulama: tarayıcıda 1024/1680/375px'te kolon kapat-aç ölçümü, ağ isteğinde `sorting`.
3. **Ölçüm:** canlıda tekrar eden / 0 numaralı görev sayısı.
4. **KARAR → PR-C (ŞEMA):** mevcut numaraları onarma + benzersiz indeks (çift provider migration, DbMigrator).
5. **PR-D:** Kod kolonu + koda göre sıralama + açık işler önce (P2) — PR-A ve PR-C'den sonra.

## 9. Nihai karar

1. **Mevcut haliyle doğru mu?** Hayır. Liste altyapısı sağlam, ama kolon genişliği ve sıralama hatalı; görev kodu veri bütünlüğü açısından bozuk.
2. **Onay:** Verilmedi — **DÜZELTİLMELİ**.
3. **Zorunlu:** P0-1, P1-1, P1-2 (P1-3 P0-1'e dâhil).
4. **İsteğe bağlı:** P2 ve P3 maddeleri.
5. **Platform riski:** Görev kodu çoğaldıkça bağımlılık, bütçe raporu ve dış yazışmalarda yanlış göreve atıf; her içe aktarma veriyi daha da bozuyor.
6. **En doğru çözüm:** Önce kod üretimini düzelt (kanamayı durdur), sonra UI, sonra ölçülen veriye göre onarım + benzersiz indeks.
7. **Sonraki adım:** PR-A.
