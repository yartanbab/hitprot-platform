# Apya Asistan — ileride dış yapay zekâ seçeneği

> **UYGULANMIYOR.** Kullanıcı kararı (2026-12-13): asistan dış yapay zekâya soru göndermeyecek. Geçerli kurgu: [altyapi-kurgusu.md](altyapi-kurgusu.md). Bu dosya, ileride istenirse başlangıç noktası olsun diye saklanıyor.

**Tarih:** 2026-12-13 · **Jira:** APL-1223 · **Durum:** TASLAK, onay bekliyor
**Dayanak:** `main` @ `b0778e2a`. Bulgular kod okunarak çıkarıldı; hiçbir şey derlenmedi, çalıştırılmadı, canlıda ölçülmedi.

## 1. Özet

Apya Asistan, kullanıcının sağ panelde Türkçe yazıştığı, **kendi yetkisiyle görebildiği** kayıtları sorup yorumlatabildiği ve onayladığı işlemleri yaptırabildiği bir sohbet asistanıdır.

Kurgunun beş temel kararı:

1. **Yeni modül yok.** Asistan, var olan `Apya.Platform.Ai.*` modülüne `Assistant` alanı olarak eklenir.
2. **Asistan veritabanına dokunmaz.** Her bilgiyi, ekranların kullandığı AppService'lerden o kullanıcının yetkisiyle okur. Kullanıcı ekranda neyi göremiyorsa asistan da göremez.
3. **Asistan kendiliğinden yazmaz.** Öneri kartı çıkarır; işlemi kullanıcı "Onayla" deyince sistem yapar.
4. **Tüm trafik bugünkü KVKK kapısından geçer:** kurum izni, kişisel veri maskeleme, süreli saklama.
5. **İlk değer hibede.** "Bana uygun hibe hangisi, neden, eksiğim ne, sıradaki adım ne?" Yalın ve otomatik ürün yönüne en yakın kullanım budur.

## 2. Bugün elde ne var?

| Parça | Durum | Asistanda kullanımı |
|---|---|---|
| `AiGateway` + `AiOutboundGuard` | Çalışan tek AI çıkış kapısı: izin, maskeleme, yeniden deneme | Temel alınır. Bugün tek soru–tek cevap çalışıyor; sohbet, araç ve akış desteği eklenmeli |
| `AiRequest` / `AiDecisionTrace` | İstek kaydı ve 90 gün sonra metin temizliği | Olduğu gibi kullanılır |
| `RecordSearchAppService` | Ctrl+K araması: görev, proje, hibe başvurusu, fatura; izinleri denetliyor, bağlantı döndürüyor | İlk araç |
| Hibe öneri, başvuru, kurumsal veri servisleri | İzin denetimli, puan ve gerekçe üretiyor | Asistanın asıl bilgi kaynağı |
| `DraftBatch` | AI taslağı → insan onayı örneği | Onaylı eylemin emsali |
| `apya-mark.js` | Marka işaretinin `ready / thinking / streaming / off` durumları hazır | Asistanın durum göstergesi |
| `AiAssist` paket özelliği | Ekranda adı zaten "Yapay Zekâ Asistanı"; Premium ve Enterprise'da açık | Paket kapısı |

### Kurguyu etkileyen bulgular

1. **Aylık kota yeni ayda kendiliğinden açılmıyor.** Sayaç yalnız kullanım kaydedilirken sıfırlanıyor (`TenantAiSettings.cs:48`). Kotası dolan kurum reddedildiği için kullanım hiç kaydedilmiyor, yeni ayda da kapalı kalıyor. Merkez elle sıfırlayana kadar sürer. Asistandan bağımsız, **bugünkü AI özelliklerini de etkileyen bir hata**.
2. **AI ayarı olmayan kurum sınırsız.** Ayar satırı yoksa motor sınırsız izin veriyor (`TenantQuotaCostPolicyEngine.cs:38-42`). Sohbet açılınca maliyet riski olur.
3. **Varsayılan kota sohbete yetmez.** 100.000 token, §7'deki varsayımla yaklaşık 6–13 sorudur. Asistanın kotası ayrı tutulmalı.
4. **Eski "AI asistan" kodu çalışmıyor.** `Application/Agentic/` altında Semantic Kernel ile yazılmış bir servis var; çekirdek nesnesi hiçbir yerde kaydedilmiyor, hiçbir ekran çağırmıyor. Ayrıca izin, maskeleme ve kota kapısını atlıyor. Üstüne kurulmaz. (Okuyarak saptandı, çalıştırılıp denenmedi.)
5. **KVKK izin metni sohbeti saymıyor.** Metin "görev oluşturma, belgeden doldurma, değerlendirme" diyor (`tr.json`, `FirmData:AiTransfer.Body`). Denetim metnin sürümüne de bakmıyor (`AiTransferConsentChecker.IsGrantedAsync`): metin değişse bile eski izin geçerli sayılır.
6. **Merkez (host) izin kapısından muaf.** `AiOutboundGuard.cs:37` izni yalnız kurum bağlamında soruyor. Merkez kullanıcısının asistanı kurum verisi okursa izin vermemiş kurumun verisi de dışarı çıkar.
7. **Sohbet metni denetim kaydına sızar.** ABP, POST parametrelerini denetim kaydına yazar; projede `DisableAuditing` kullanımı ve denetim kaydı temizliği bulunamadı. Uç kapatılmazsa sohbet metni süresiz kalır.
8. **Müşteriye dönük yardım içeriği yok.** "Nasıl yaparım?" soruları için bilgi tabanı sıfırdan yazılmalı.

## 3. Mimari

```
Tarayıcı: sağ panel (React adası "assistant")
   │  POST /api/ai/assistant/…/messages          ▲ akış: durum · metin · kart · bitti · hata
   ▼                                             │
Web boru hattı (bugünkü): kiracı → istek sınırı → yetki → salt okunur kurum → antiforgery
   ▼
AssistantController            Ai.HttpApi
   ▼
AssistantRunner                Ai.Application   ← soru–araç–cevap döngüsü (en çok 5 tur)
   ├── AssistantToolRegistry ──► Apya AppService'leri (kullanıcının kendi yetkisi)
   ├── AssistantQuota             kurum ve kullanıcı soru hakkı
   └── IAiChatGateway ──► sohbet korumaları (izin + maske) ──► Claude | OpenAI uyumlu
   ▼
AiConversation · AiMessage     Ai.Domain + EF ("ai" şeması)
```

| Katman | Yeni parça |
|---|---|
| `Ai.Domain.Shared` | Rol ve durum enum'ları, hata kodları |
| `Ai.Domain` | `AiConversation`, `AiMessage`, `IAiChatProvider`, sohbet koruması, saklama temizliği |
| `Ai.Application.Contracts` | `IAssistantAppService` (liste, aç, sil), DTO'lar, `Ai.Assistant` izni |
| `Ai.Application` | `AssistantRunner`, araçlar, Claude ve OpenAI uyumlu sohbet bağdaştırıcıları |
| `Ai.HttpApi` | Akışlı mesaj ucu (bugün boş olan modülün ilk denetleyicisi) |
| `Web` | `assistant` adası, üst çubuk düğmesi |

**Değerlendirilip elenenler**

- **Semantic Kernel:** KVKK kapısını atlıyor, ikinci bir AI yolu açıyor; ihtiyacımız olan döngü küçük.
- **Sağlayıcının barındırdığı ajan (Claude Managed Agents):** sohbet geçmişi sağlayıcıda kalır; yetki denetimimiz ise kendi sürecimizde.
- **Vektör veritabanı:** ilk sürümde gereği yok. Kayıtlar canlı servislerden, yardım metni anahtar kelimeyle bulunur.
- **SignalR ile mesajlaşma:** hub bağlantısı istek sınırını tek istek olarak geçer ve salt okunur kurum denetimine uğramaz. Mesaj başına POST bu kapıların hepsinden kendiliğinden geçer.

### Bir mesajın yolu

1. Panel soruyu ve açık sayfanın kimliğini (ör. proje no) yollar. Sayfa metnini yollamaz.
2. İzin, paket, kurum izni ve soru hakkı denetlenir. Eksikse AI'ye gitmeden anlaşılır bir kart döner.
3. Soru kaydedilir ve işlem kapatılır. AI beklenirken açık veritabanı işlemi tutulmaz.
4. Geçmiş maskelenmiş hâliyle AI'ye gider. AI araç isterse araç çalışır, sonuç maskelenip eklenir; en çok 5 tur.
5. Cevap parça parça panele akar; maskeler ekranda geri açılır. Bölünmüş bir `[E-POSTA-1]` doğru açılsın diye parça tamamlanana kadar bekletilir.
6. Cevap ve kullanım kaydedilir. Kullanıcı paneli kapatırsa AI isteği iptal edilir.

Canlıdaki Plesk/IIS akışı tamponlarsa cevap parça parça değil **tek seferde** gelir; asistan yine çalışır. Bu nedenle ölçüm önkoşul değildir, ilk yayında yapılır. Yanıt sıkıştırma ve "yavaş istek" kaydı bu uç için dışlanır.

## 4. Araçlar

Araç = AI'nin çağırabildiği, bizim yazdığımız işlev. Her biri var olan bir AppService'i çağırır, az sayıda satır ve kaydın bağlantısını döndürür.

| Araç | Servis | Kullanıcının sorusu | Faz |
|---|---|---|---|
| `hibe_onerilerim` | `IGrantRecommendationAppService` | Bana uygun hibe var mı? | 2 |
| `hibe_cagrisi` | aynı, `GetCallDetailAsync` | Neden uygunum, son gün ne zaman, hangi belgeler gerekli? | 2 |
| `basvurularim` | `IGrantMyApplicationsAppService` | Başvurum ne aşamada? | 2 |
| `eksik_bilgilerim` | `IFirmDataAppService.GetMyGapsAsync` | Daha iyi öneri için ne doldurmalıyım? | 2 |
| `kayit_ara` | `IRecordSearchAppService` | Şu projeyi bul | 3 |
| `gorevler` | `ITaskAppService` | Bu hafta neyim gecikiyor? | 3 |
| `proje_ozeti` | `IProjectAppService`, `IProjectBudgetAppService` | Proje nasıl gidiyor, bütçenin ne kadarı harcandı? | 3 |
| `yardim_ara` | yeni, koda gömülü Türkçe metinler | Gider nasıl eklenir? | 3 |

Kasa, cari ve mizan için araç yazılmaz (kasa ve cari ekranlardan gizlendi, mizan kullanılmıyor).

**Kurallar**

- Araç listesi ve sırası sabittir; kullanıcının yetkisi yoksa araç "yetkiniz yok" döner. Böylece hem önbellek bozulmaz hem geçmiş tutarlı kalır.
- Puan, tutar ve gün sayısını **servis hesaplar**, AI yalnız anlatır.
- Cevaptaki her kayıt, uygulama içi bağlantısıyla verilir.
- Yetki testleri ayrı düzenek ister: bugünkü entegrasyon testleri `AddAlwaysAllowAuthorization` ile çalışıyor, yani her izni açık sayar ve sızıntıyı yakalayamaz.

**Eylemler (Faz 4).** AI "şunu yapmayı öneriyorum" kartı çıkarır. Onay düğmesi, kullanıcının kendi oturumuyla var olan servise normal bir istek gönderir. Yetki, paket ve salt okunur denetimi o istekte yeniden çalışır. İlk eylem: görev oluşturma.

## 5. Güvenlik ve KVKK

| Risk | Önlem |
|---|---|
| Başka kurumun ya da yetkisiz kaydın sızması | Araçlar depoya değil AppService'e bağlanır. Sızıntı testleri her fazda zorunlu |
| Kayıt içine gizlenmiş talimat ("şunu sil") | AI'nin yazma yetkisi yok. Araç sonucu "veri" olarak işaretlenir |
| Cevap üzerinden dışarı veri taşıma | Yalnız uygulama içi bağlantı; dış görsel ve ham HTML çizilmez |
| Kişisel verinin sağlayıcıya gitmesi | Bugünkü maske tüm geçmişe uygulanır. **Kişi adları bugün de maskelenmiyor**; izin metni bunu kapsamalı |
| Metnin denetim kaydında kalması | Mesaj ucunda denetim kaydı kapatılır |
| Merkez kullanıcısı | İlk sürümde asistan yalnız kurum kullanıcısına açık. Kurum adına geçiş (impersonation) oturumunda kapalı |
| Sohbetin başkasınca okunması | Sohbet yalnız sahibine açık; kurum yöneticisi de göremez |
| Süresi dolmuş (salt okunur) kurum | Mesaj ucu izin listesine eklenmez; panel "paketiniz sona erdi" der |

## 6. Veri modeli (ŞEMA — onay ve iki migration gerekir)

**`ai.AiConversations`** — `TenantId`, `UserId`, `Title`, `Provider`, `Model`, `MaskMap`, `LastMessageAt`
**`ai.AiMessages`** — `TenantId`, `ConversationId`, `Order`, `Role`, `Text` (ekrandaki metin), `ProviderPayload` (sağlayıcıya giden maskeli hâl), `AiRequestId`
**`ai.AiPendingActions`** — yalnız Faz 4'te eklenir

- Sohbet, başladığı model ve sağlayıcıda sürer. Geçmiş değiştirilmez, yalnız sona eklenir: yeni Claude modelleri geçmişi değiştirilmiş isteği reddedebiliyor, önbellek de bozuluyor.
- `MaskMap` aynı e-postanın her turda aynı takma adı almasını sağlar. `PersonalDataMask` bugün her istekte sıfırdan başlıyor; kayıtlı eşlemeyle başlayabilmesi gerekir.
- Saklama süresi dolan sohbet silinir. Kullanıcı kendi sohbetini istediği an silebilir.
- **Soru hakkı ayrı sayaç istemez:** bu ay gönderilen kullanıcı mesajları sayılır. Ay başında kendiliğinden sıfırlanır. Silinen sohbet sayımdan düşmesin diye sayım `AiRequest` kayıtlarından yapılır (soru başına bir kayıt); bu satırlar 90 günlük temizlikte de kalıyor, yalnız metinleri boşaltılıyor.

## 7. Model ve maliyet

Varsayım: soru başına 2 AI çağrısı, 5.000 token sabit metin, çağrı başına 3.500 token yeni girdi, toplam 700 token cevap. Aralığın altı önbellek çalışırken, üstü çalışmazken. Liste fiyatıdır, **ölçüm değildir**; önbelleğe yazma ek ücreti katılmadı.

| Model | 1.000 soru | Kurum başına ayda 200 soru | 1.000 kurum × 100 soru / ay |
|---|---|---|---|
| Claude Haiku 5.5 | 1,2 – 2,1 $ | 0,2 – 0,4 $ | 115 – 205 $ |
| Claude Sonnet 5.5 | 22 – 41 $ | 4,4 – 8,2 $ | 2.200 – 4.100 $ |
| Claude Opus 5.5 | 44 – 82 $ | 8,8 – 16,4 $ | 4.400 – 8.200 $ |

**Öneri:** model şimdi seçilmesin. Faz 2'de aynı 40–50 Türkçe soru üç modelde de çalıştırılsın, doğruluk ve maliyet birlikte görülüp karar verilsin. Asistan modeli, merkezde ayrı bir ayar olur; öteki AI özelliklerinin modelini değiştirmez. Anahtar bugünkü gibi yalnız merkezde kalır.

Kurumlar bugün hangi sağlayıcıyla çalışıyor, canlıda hangi anahtar tanımlı: **ölçülmedi**, Faz 1'den önce bakılmalı.

## 8. Arayüz

- Üst çubukta marka işaretli düğme; sağdan açılan panel, telefonda tam ekran.
- Boş durumda sayfaya göre 3 hazır soru (hibe sayfasında hibe, projede proje soruları).
- Beklerken ne yaptığını söyler: "Başvurularınıza bakıyorum…"
- Cevabın altında kaynak kayıtların bağlantıları ve beğendim/beğenmedim.
- İzin yoksa: kurum yöneticisine izin ekranı bağlantısı, ötekilere "yöneticinize sorun".
- Paket kapsamıyorsa: var olan paket yükseltme yönlendirmesi. Hak bittiyse: ne zaman yenileneceği.

## 9. Fazlar

| Faz | İçerik | Şema | Bitti sayılması için |
|---|---|---|---|
| **0 · Önkoşul** (1 PR) | Kota ay başında kendiliğinden açılır | — | Kotası dolu kurum, yeni ayın ilk gününde izin alıyor testi |
| **1 · Omurga** (2 PR) | 1a: sohbet sözleşmesi, izin ve maske, sağlayıcı bağdaştırıcıları · 1b: tablolar, mesaj ucu, soru hakkı, saklama | **Var** | Sahte sağlayıcıyla uçtan uca test; izinsiz kurum, dolu hak ve bölünmüş maske testleri; iki veritabanında migration |
| **2 · Panel + hibe** (2 PR) | Sağ panel, 4 hibe aracı, soru seti ve model seçimi. **Önce tek pilot kurum** | — | Soru seti sonucu; kurumlar arası sızıntı testleri; canlıda akış ölçümü |
| **3 · Proje, görev, yardım** (2 PR) | Kalan 4 araç, Türkçe yardım metinleri | — | Gizli görev ve bütçe yetkisi testleri |
| **4 · Onaylı eylem** (1–2 PR) | Öneri kartı, ilk eylem görev oluşturma | **Var** | Onaysız hiçbir kayıt oluşmuyor testi |
| Sonra | Kendiliğinden hatırlatma, merkez/danışman asistanı | — | Ayrı karar |

İş listesindeki sıra yardım → veri → eylemdi. Burada hibe verisi öne alındı: yardım içeriği hiç yok ve yazılması gerekiyor, hibe servisleri ise hazır.

Her faz kendi sürüm notuyla çıkar; notlar yayın onayı kapısından geçer.

## 10. Karar bekleyenler

| # | Karar | Önerim | Ne zaman gerekli |
|---|---|---|---|
| 1 | İki yeni tablo (§6) | Onay | Faz 1b |
| 2 | Claude için resmî `Anthropic` NuGet paketi | Eklensin. Akış ve araç çağrısını elle HTTP ile yazmak hataya açık | Faz 1a |
| 3 | Kimler kullanacak? | İlk sürümde yalnız kurum kullanıcıları | Faz 1 |
| 4 | Hangi paket? | Bugünkü gibi Premium ve Enterprise; Standart'a sınırlı hak sonra | Faz 1 |
| 5 | Aylık soru hakkı | Kurum başına 200 ile başla, pilotta düzelt | Faz 1b |
| 6 | Sohbet saklama süresi | 90 gün (AI istek metinleriyle aynı) | Faz 1b |
| 7 | KVKK izin metni ve eski iznin geçerliliği | Metne sohbet eklensin, asistan için yeni sürüm izni aransın. **Hukuk görüşü gerekir** | Pilot öncesi |
| 8 | Çalışmayan Semantic Kernel kodu ve paketi | Ayrı bir PR'da silinsin | Bağımsız |
| 9 | Model | Faz 2'de ölçümle | Faz 2 |

**Uygulamada unutulmaması gerekenler:** yeni izin `TenantPackageManager.LateAddedPermissions` listesine yazılmazsa kurulu kurumlarda hiç açılamaz. Her migration iki sağlayıcı için üretilir, canlıda DbMigrator çalıştırılır. `docs/abp-cikis/izinli-yuzey.txt` dışına çıkan `Volo.*` ad alanı eklenmez.
