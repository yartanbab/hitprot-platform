# Görev Detay Ekranı — Değerlendirme Raporu (2026-12-06)

> Yöntem: `CLAUDE_PLATFORM_DEGERLENDIRME_MASTER_PROMPT.md`. Kod okundu, çalışan yerel
> uygulamada (https://localhost:44386, görev **GRV-8 "Veri göçü provası yapılacak"**)
> üç çözünürlükte ölçüm yapıldı. **Kodda değişiklik yapılmadı.**

---

## 1. Genel değerlendirme

| | |
|---|---|
| **İncelenen bileşen** | Görev detay penceresi (V3) — `dynamic-assets/src/task-detail/v3/TaskDetailRootV3.jsx` ve alt bileşenleri |
| **Amacı** | Bir görevin tüm alanlarını, açıklamasını, yorumlarını ve göreve bağlı modülleri (alt görev, dosya, finans…) tek ekranda düzenlemek |
| **Platformdaki konumu** | /Tasks panoları, proje detayı, takvim, bildirim bağlantıları ve tam sayfa görünümünden (`?task=<id>`) açılan ortak pencere |
| **Genel değerlendirme** | Veri ve izin tarafı sağlam (backend kontrollü, kaydedilmemiş değişiklik koruması, tazeleme koruması var). Sorun **yerleşimde**: alanların %55'ini üst bilgi ızgarası kaplıyor, yorumlar ilk bakışta hiçbir ekranda görünmüyor. Bir de **işlevsel hata** bulundu: tamamlanmış görev "223 gün gecikti" diye kırmızı uyarı gösteriyor. |
| **Karar** | **DÜZELTİLMELİ** (yerleşim yeniden düzenlenmeli; temel mimari doğru, yeniden yazım gerekmiyor) |

---

## 2. Mevcut yapının analizi

**Teknoloji:** React adası (Vite, `wwwroot/dynamic-assets`), TanStack Query, Radix Dialog, Tailwind token'ları. Veri ABP JS proxy'si (`window.apya.platform.tasks.task.*`) üzerinden `TaskAppService`'e gider.

**Dikey yerleşim (yukarıdan aşağıya):**

1. **Başlık** (`TaskDetailHeaderV3`) — kod çipi, durum çipi, gizlilik, tam ekran, menü, kapat; altında başlık.
2. **Üst bilgi ızgarası** (`TaskMetadataGridV3`) — 4 sütun × 3 satır: Sorumlu, Son tarih, Başlangıç, İlerleme / Durum, Öncelik, Etiketler, Proje / Harcanan-Tahmin.
3. **Sekme çubuğu** (`TaskFeatureNavbarV3`) — çekirdek sekmeler + göreve eklenmiş modüller + "＋".
4. **Sekme içeriği** — Genel sekmesinde: Açıklama (zengin metin, min 150px) → Kontrol listesi kartı → Yorumlar & güncellemeler; sağda "Detaylar" kartı.
5. **Alt çubuk** (`TaskDetailFooterV3`) — son kayıt, Vazgeç, Kaydet.

2–4 tek bir kaydırma alanında (`overflow-y-auto`); başlık ve alt çubuk sabit.

**Sekmelerin kaynağı** (`TaskFeatureRegistry.js`):

| Sekme | Nasıl görünür |
|---|---|
| Genel, Alt Görevler, Dosyalar | `isCore: true` → her görevde, kaldırılamaz |
| Tablo, Finans, Takvim, Gantt… | `isCore: false` → yalnız "＋" ile **o göreve** eklenmişse (`TaskFeatureAssignment` tablosu) |

Yani ekran görüntüsündeki "Tablo" ve "Finans" bu göreve elle eklenmiş; **yeni bir görevde Finans sekmesi yok.** Sekme sırası kullanıcı bazında saklanıyor (`useTabOrder` → `Shell.BoardTabs` "taskdetail" kapsamı, yoksa localStorage).

---

## 3. İşlevsellik değerlendirmesi

**Doğru çalışanlar**
- Kaydedilmemiş değişiklikte kapatma koruması, tazelemede formun ezilmemesi, doğrulama hatalarının alanın altında gösterilmesi.
- Çekirdek olmayan sekme ekleme/kaldırma idempotent, `Tasks.Edit` izni + görev erişim kontrolü backend'de.
- Atama izni olmayan kullanıcıya sorumlu listesinin daraltılması (sunucu da reddediyor).
- Uydurma içerik basan sekmelerin (Onaylar, AI, Otomasyon…) gizlenmiş olması — doğru karar.

**Hatalı / eksik**
- **Tamamlanmış görevde gecikme uyarısı** (bkz. S-1).
- **İlerleme yalnız kontrol listesinden hesaplanıyor**: tamamlanmış görev "%0 · 0/0 madde" gösteriyor (S-3).
- **Durum iki kez** görünüyor: başlıktaki çip + ızgaradaki "DURUM" alanı (S-4).
- **Kontrol listesi kartı** madde yokken de Genel sekmesinde yer kaplıyor; ayrıca ayrı bir "Kontrol Listesi" modülü de var (S-5).
- **Yorumlar ilk bakışta görünmüyor** (S-2) — kullanıcının asıl şikâyeti.

---

## 4. Platform bağlantıları

- **Öncesi:** /Tasks panoları, proje detay konsolu, takvim, bildirim ve e-posta bağlantıları `?task=<id>` ile bu pencereyi açar. Proje seçimi bütçe kalemlerini (Finans sekmesi) belirler.
- **Sonrası:** Kayıt → `TaskAppService.UpdateAsync`; durum değişikliği pano sütunlarını, proje ilerlemesini (Faz 3 durum matrisi, #1020) ve izleyen bildirimlerini tetikler. Finans sekmesinden açılan Gider/Gelir/Fatura kayıtları Finans Merkezi raporlarına akar.
- **İlişkili modüller:** Proje durumu, Finans Merkezi (bütçe raporu, 6a-1), bildirimler (izleyenler), Dosyalar/Belgeler, sekme sırası (Shell ayarı — proje ve /Tasks yüzeyleriyle ortak `surfaces` alanı).
- **Ortak bileşenler:** `dueUrgency` hem bu ızgarada hem `SubtaskTableTabV3`'te kullanılıyor — düzeltme ikisini birden etkiler (istenen etki).
- **Doğrulanamayan:** Proje detayı ve /Tasks yüzeyindeki "Finans" sabit sekmesinin bütçe kapısı burada test edilmedi.

---

## 5. Test sonuçları

Ölçüm: yerel uygulama, host oturumu, GRV-8, pencere modu (tam ekran kapalı). JS ile DOM yükseklikleri okundu.

| Test senaryosu | Beklenen | Gerçek | Durum |
|---|---|---|---|
| 1366×768 (15" dizüstü, %100) — yorumlar ilk bakışta görünür | Görünür | Pencere 676px, kaydırma alanı **476px**, içerik **1051px**; "Yorumlar" başlığı **798px**'te → ~320px kaydırma gerekiyor | Başarısız |
| 1536×864 (15" dizüstü, Windows %125 ölçek — en yaygın) | Görünür | Kaydırma alanı 561px, içerik 1051px → ~490px taşma | Başarısız |
| 1920×1080 (masaüstü) | Görünür | Kaydırma alanı 740px, içerik 1051px → ~310px taşma | Başarısız |
| Üst ızgaranın payı (1366×768) | Gövdenin ≤ %25'i | **261px / 476px = %55** | Başarısız |
| Tamamlanmış görevde son tarih uyarısı | Uyarı yok | "223 gün gecikti" (kırmızı) | Başarısız |
| Tamamlanmış görevde ilerleme | %100 ya da gizli | %0 · 0/0 madde | Başarısız |
| Yeni görevde Finans sekmesi | Kullanıcı beklentisi: var | Yok (yalnız "＋" ile) | Beklentiyle uyumsuz |
| Durum alanı tekrarı | Tek yerde | Başlık + ızgara | Başarısız (UX) |

**Yapılamayanlar:** Frontend birim testleri bu worktree'de çalıştırılmadı (`node_modules` kurulu değil). Mobil/tablet ölçümü, kiracı kullanıcısıyla (host değil) izin testi ve çok uzun açıklama/yorum içeren görevlerde ölçüm yapılmadı.

---

## 6. Tespit edilen sorunlar

| No | Sorun | Önem |
|---|---|---|
| S-1 | `dueUrgency()` (`taskMetaV3.js:87`) görevin durumuna bakmıyor → Tamamlandı/İptal görevde "N gün gecikti" kırmızı uyarısı. Alt görev tablosunda da aynı. Kullanıcıyı yanıltıyor, gecikme algısını bozuyor. | **P1** |
| S-2 | Sabit başlık (134px) + alt çubuk (66px) + 3 satırlık ızgara (261px) + sekme çubuğu (~60px) = ~520px "kabuk"; 768px ekranda içeriğe ~150px kalıyor. Yorumlar hiçbir çözünürlükte ilk bakışta görünmüyor. | **P1** |
| S-3 | İlerleme = kontrol listesi oranı; madde yoksa %0. Tamamlanmış görevde %0 çelişkili. | P2 |
| S-4 | Durum hem başlık çipinde hem ızgarada — bir satırlık yer israfı ve iki kontrol. | P2 |
| S-5 | Boş kontrol listesi kartı Genel sekmesinde ~180px kaplıyor; aynı içerik ayrı modül olarak da var. | P2 |
| S-6 | "Detaylar" kartı (oluşturan, tarih, sprint, izleyenler) sağ sütunu kaplıyor; sık bakılan bir bilgi değil, yorumlara ayrılabilecek en iyi alanı alıyor. | P2 |
| S-7 | Finans sekmesi varsayılan değil; finansla çalışan kurum her görevde "＋ → Finans" demek zorunda. | P2 (kullanıcı isteği) |
| S-8 | `AddFeatureAsync` özellik kodunu kayıt defterine göre doğrulamıyor (yalnız uzunluk). Kötü niyetli değil ama çöp satır üretebilir. | P3 |
| S-9 | "Tamamlandi" (ı yerine i) — DemoWorld tohumundaki pano sütun adı (`DemoWorldSeeder.Work.cs`). Kod değil veri; yalnız demo. | P3 |

---

## 7. Geliştirme önerileri

### P1 — Tamamlanmış görevde gecikme uyarısını kaldır (S-1)
- **Nasıl:** `dueUrgency(dueDate, today, status)` → durum Tamamlandı/İptal ise `{ tone: nötr, hint: '' }` (ya da "Zamanında / N gün geç tamamlandı" — bkz. karar 3). Çağıran iki yer (`TaskMetadataGridV3`, `SubtaskTableTabV3`) durumu geçer.
- **Etki:** yalnız frontend; şema/API yok. `taskMetaV3` testine 2 vaka.
- **Zorluk:** Düşük · **Risk:** Yok.

### P1 — Ekranı kaydırmasız sığacak şekilde yeniden yerleştir (S-2, S-4, S-5, S-6)
"Hiç kaydırma olmasın" mutlak olarak mümkün değil — 40 yorumlu bir görev hiçbir ekrana sığmaz. Doğru hedef: **sayfa (pencere) kaydırması olmasın; her şey ilk bakışta görünsün, yalnız uzun içerik kendi sütununda kaysın.**

| Değişiklik | Kazanç (yaklaşık) |
|---|---|
| Izgara 3 satırdan **tek satıra**: Sorumlu · Başlangıç→Son tarih · Öncelik · Proje · Etiketler · Süre · İlerleme (kompakt, etiket üstte küçük) | 261 → ~70px |
| Izgaradaki **Durum** kalkar, başlıktaki çip tek kontrol olur | (yukarıdakine dahil) |
| Başlık bloğu sıkılaşır (kod/durum çipleri başlıkla aynı satıra) | 134 → ~80px |
| Genel sekmesi **iki sütun**: solda Açıklama (kalan yüksekliği doldurur, kendi içinde kayar), **sağda Yorumlar** (yazma kutusu üstte, liste kendi içinde kayar) | Yorumlar ilk bakışta görünür |
| "Detaylar" kartı → başlıktaki "⋯" menüsünde "Kayıt bilgisi" ya da alt çubukta tek satır ("Oluşturan · tarih · izleyenler") | Sağ sütun yorumlara kalır |
| Boş kontrol listesi kartı Genel'den kalkar (madde varsa kompakt şerit) | ~180px |
| Pencere yüksekliği sabit `calc(100dvh - 48px)`, gövde `flex` — sekme içeriği kalan alanı alır | Tüm ekran boyutlarında aynı davranış |

Tahmini bütçe (1366×768): başlık 80 + ızgara 70 + sekmeler 48 + alt çubuk 56 = ~255px kabuk → içeriğe **~420px** (bugün ~150px). 1536×864 ve 1080p'de daha da rahat.

- **Etki alanı:** `TaskDetailHeaderV3`, `TaskMetadataGridV3`, `TaskGeneralTabV3`, `TaskSidePanelV3`, `TaskDetailRootV3` (gövde flex düzeni). Tam sayfa görünümü (`presentation === 'page'`, sol ray) ve ≤860px tek sütun düzeni ayrıca korunmalı. Şema/API değişikliği yok.
- **Regresyon riski:** Orta — `TaskMetadataGridV3.test`, `TaskGeneralTabV3.test`, `TaskSidePanelV3.test`, Root testleri güncellenmeli. Alt görev paneli (`SubtaskSheetV3`) aynı ızgarayı kullanmıyor, etkilenmez.
- **Zorluk:** Orta (2 PR önerilir: ① ızgara+başlık sıkılaştırma, ② Genel sekmesi iki sütun + Detaylar taşıma).

### P2 — Finans varsayılan sekme, sıra Genel → Alt Görevler → Dosyalar → Finans (S-7)
İki yol var:

| | A) Finans çekirdek sekme olur (önerilen) | B) Yeni görevde Finans otomatik atanır |
|---|---|---|
| Nasıl | Kayıt defterinde `finance`: `isCore: true, order: 3` | Görev oluştururken `TaskFeatureAssignment` satırı yazılır |
| Mevcut görevler | Hepsinde anında görünür | Görünmez (veri taşıma gerekir) |
| Şema/backend | Yok, tek dosya | Backend + tohum/taşıma |
| Kaldırılabilir mi | Hayır (çekirdek) | Evet |

**Öneri: A**, ama bir koşulla — Finans sekmesi **yalnız finans yetkisi olanlara** (Gider/Gelir/Fatura oluşturma ya da `Projects.ViewBudget`) görünsün; yoksa finansla işi olmayan kullanıcıya boş bir sekme açılır. `getVisibleTabs` bugün izin süzmüyor; çekirdek sekme için izin süzmesi eklenmeli. Kullanıcı daha önce Finans'ı "＋" ile eklemişse atama satırı zararsız kalır (çekirdek olduğu için yok sayılır). "Tablo" varsayılan değil, bu görevde elle eklenmiş — dokunulmaz. Kullanıcının daha önce sürükleyerek kaydettiği sıra varsa o sıra öncelikli olur (yeni çekirdek sekme sona eklenir) — bkz. karar 2.

### P2 — İlerleme göstergesi (S-3)
Kontrol listesi yoksa ilerleme alanı gizlenir; görev Tamamlandı ise %100 gösterilir. Alt görev oranını katmak ayrı karar (proje ilerleme hesabıyla tutarlı olmalı, #1020 durum matrisi).

### P3
- `AddFeatureAsync`'e kod listesi doğrulaması (S-8) — kayıt defteri JS'te olduğundan backend'e sabit liste gerekir; fayda düşük.
- Demo tohumundaki "Tamamlandi" → "Tamamlandı" (S-9) — yalnız yeni demo kurulumlarını etkiler.

---

## 8. İdeal olması gereken yapı

```
┌──────────────────────────────────────────────────────────────────────┐
│ #GRV-8  Veri göçü provası yapılacak     [● Tamamlandı ▾] 🌐 ⛶ ⋯ ✕ ☆ │  ~80px
├──────────────────────────────────────────────────────────────────────┤
│ SORUMLU      TARİH            ÖNCELİK  PROJE           ETİKET   SÜRE │  ~70px
│ (DA) Deniz   17.04 → 27.04    – Orta   E-Ticaret…      + Etiket 0/46s│
├──────────────────────────────────────────────────────────────────────┤
│ Genel · Alt Görevler · Dosyalar · Finans · [Tablo] · ＋               │  48px
├───────────────────────────────────────┬──────────────────────────────┤
│ Açıklama                     (araç ç.)│ Yorumlar & güncellemeler (3) │
│ ┌───────────────────────────────────┐ │ ┌──────────────────────────┐ │
│ │                                   │ │ │ Yorum yaz…    @ 📎 Gönder │ │
│ │  (kalan yüksekliği doldurur,      │ │ └──────────────────────────┘ │
│ │   uzun metinde kendi içinde kayar)│ │ • Ali · 2 sa önce …          │
│ │                                   │ │ • Ayşe · dün …               │
│ └───────────────────────────────────┘ │ (kendi içinde kayar)         │
├───────────────────────────────────────┴──────────────────────────────┤
│ Oluşturan Bilinmiyor · 20.08.2026 · İzleyen: —    [Vazgeç] [Kaydet]  │  56px
└──────────────────────────────────────────────────────────────────────┘
```

- Sol/sağ oran ~60/40; ≤1100px genişlikte yorumlar açıklamanın altına iner (bugünkü gibi), ≤860px tek sütun.
- Diğer sekmeler (Alt Görevler, Dosyalar, Finans…) aynı kalan yüksekliği kullanır; kendi listeleri içeride kayar.
- Tam sayfa görünümü (sol ray) aynı ilkeyle: ray + iki sütun.

---

## 9. Uygulama planı

1. **PR-1 — Gecikme uyarısı düzeltmesi (S-1)** → doğrulama: `taskMetaV3` testi + GRV-8'de uyarı yok.
2. **PR-2 — Finans çekirdek sekme + izin süzmesi (S-7)** → doğrulama: `TaskFeatureRegistry.test`, yetkisiz kullanıcıda sekme yok, yeni görevde sıra Genel/Alt Görevler/Dosyalar/Finans.
3. **PR-3 — Başlık + ızgara sıkılaştırma, Durum tekrarı kalkar (S-2a, S-4)** → doğrulama: 1366×768'de ızgara ≤80px.
4. **PR-4 — Genel sekmesi iki sütun, Detaylar alt çubuğa, boş kontrol listesi kalkar (S-2b, S-5, S-6)** → doğrulama: 1366×768, 1536×864, 1920×1080'de pencere kaydırması yok, yorum kutusu ilk bakışta görünür; ≤860px düzeni bozulmadı.
5. **PR-5 (isteğe bağlı) — İlerleme kuralı (S-3).**

Hepsi yalnız frontend; **şema ve API değişikliği yok**, DbMigrator gerekmez. PR-1 ve PR-2 bağımsız; PR-4, PR-3'ten sonra.

---

## 10. Nihai karar

1. **Mevcut haliyle doğru mu?** Veri/izin tarafı doğru; yerleşim ve gecikme uyarısı yanlış.
2. **Onaylıyor musun?** Hayır — **Düzeltilmeli**.
3. **Zorunlu:** S-1 (tamamlanmış görevde gecikme), S-2 (yorumların görünmemesi / kabuğun %55 yer kaplaması).
4. **İsteğe bağlı:** S-3 ilerleme, S-8 kod doğrulama, S-9 demo verisi.
5. **Platform riski:** Yanlış gecikme uyarısı panolar ve alt görev tablosunda da gecikme algısını bozuyor; Finans'ın varsayılan olmaması görev bazlı harcama girişini düşürüyor (bütçe raporu eksik beslenir).
6. **En doğru çözüm:** Kompakt tek satır üst bilgi + iki sütunlu Genel sekmesi (Açıklama | Yorumlar), pencere kaydırması yerine sütun içi kaydırma; Finans izin kapılı çekirdek sekme.
7. **Sonraki adım:** PR-1 (küçük, risksiz) → PR-2 → PR-3/PR-4.

### Kullanıcıdan beklenen kararlar
1. ~~Finans: A mı B mi?~~ → **2026-12-06 kararı: A (sabit sekme, izin kapılı).** Uygulandı (PR-2): `finance` `isCore: true, order: 3`, `anyPermission` = Expenses / Incomes / Invoices / Projects.ViewBudget'tan biri.
2. Sekme sırasını daha önce sürükleyip kaydetmiş kullanıcılarda Finans 4. sıraya mı zorlansın, yoksa kendi sıraları mı korunsun? (PR-2 şimdilik **kendi sıralarını korur**: kayıtlı sırada Finans yoksa sona eklenir.)
3. Tamamlanmış görevde son tarih alanı: hiç uyarı yok mu, yoksa "N gün geç tamamlandı" bilgisi (nötr renk) mi?
4. "Detaylar" bilgisi alt çubuğa mı, "⋯" menüsüne mi?
