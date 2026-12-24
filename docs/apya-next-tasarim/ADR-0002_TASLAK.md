# ADR-0002 (TASLAK) · Geçiş sıralaması ve kopyalama sözleşmesinin bitişi

> **Durum:** taslak. Bu dosya eski depodaki tasarım klasöründe durur; yeni depoya (`apya-platform-next`) **yazılmadı**. Oraya, o depoda çalışan oturum ya da ürün sahibi tarafından `docs/adr/` altına alınmalıdır.
> **Karar sahibi:** ürün sahibi. Sıralama 2026-12-24'te onaylandı (KARAR K-01). Dondurma günü (KARAR K-04) ayrıca belirlenecek.

## Bağlam

ADR-0001 şunu söyler: alan kodu eski depodan kopyalanır, tek dönüşüm `Volo.Abp` → `Apya.Framework`'tür, mimari korunur ve şema farkı boştur.

Ürün sahibinin 2026-12-24 yönergesi şunu söyler: yeni depoda altyapıda her şey değiştirilebilir, çünkü sistem sonunda oraya taşınacak; en önemli unsur kayıtlı verinin sağlıklı geçmesidir.

Bu ikisi aynı anda geçerli olamaz. Bu kayıt ikisini **zamana yayarak** bağdaştırır.

## Karar

1. Geçiş dört hamlede yapılır ve her hamlede yalnız bir şey değişir:

   | Hamle | Değişen | ADR-0001 |
   |---|---|---|
   | 0 · Güvenceye al | Hiçbir şey | Yürürlükte |
   | 1 · Taşın | Yalnız çalışma zamanı | Yürürlükte: şema farkı boş |
   | 2 · Sağlamlaştır | Yalnız altyapı (sunucu, veritabanı motoru, dosya deposu, işçi süreci) | Şema **anlamı** korunur; motor değişirse tür eşlemesi bu kaydın ekidir |
   | 3 · Yeniden kur | Ürün ve veri modeli, dilim dilim | **Sona erer** |

2. **Kopyalama sözleşmesi Hamle 1 kesiminde biter.** O günden sonra eski depo donar: yalnız en yüksek öncelikli düzeltme girer ve her düzeltme yeni depoya da işlenir.

3. **Dondurma noktası** eski depoda adlandırılmış tek bir commit'tir. Canlı veritabanı o noktanın şemasına yükseltilir; yeni depo o noktaya eşitlenir.

4. **Soğuma süresi:** Hamle 1 kesiminden sonra 7 gün boyunca yeni depoda şema değişikliği canlıya çıkmaz. Bu süre içinde eski pakete geri dönüş mümkündür.

5. **Hamle 3'te her şema değişikliği** "genişlet → doldur → doğrula → çevir → daralt" adımlarıyla yapılır. Arşiv adımı olmadan veri silen ya da daraltan değişiklik yazılmaz.

6. **Tek veritabanı sağlayıcısı.** Yeni depoda ikinci sağlayıcı tutulmaz. Hangisi olacağı KARAR K-02'dir; Hamle 1 her durumda canlıdaki motorla (SQL Server) yapılır.

7. **Hamle 1'in çıkış kapıları** (hepsi zorunlu):
   - canlı şema ile yeni modelin farkı boş ya da tek tek açıklanmış;
   - şifreli alanlar yeni biçime çevrilmiş, çözülemeyenler listelenmiş;
   - canlı verinin kopyasında iki tam prova, mutabakat sıfır açıklanmamış farkla;
   - geri dönüş bir provada gerçekten denenmiş;
   - yeni sistem gönderimler kapalı açılabiliyor.

## Sonuçlar

- Faz 5 "Geçiş", bu kaydın Hamle 1'idir; kapsamına gerçek veritabanı sağlayıcısı, başlangıç migration'ı, DbMigrator, Web giriş noktası, şema farkı aracı ve şifre çevirme aracı girer.
- Ürün yeniden tasarımı Hamle 1 bitmeden yeni depoda **başlamaz**; tasarım belgeleri hazır bekler.
- Eski depoda Hamle 1'e kadar yapılan her değişiklik yeni depoya eşitlenmek zorundadır; bu yüzden dondurma öncesi eski depoya yalnız gerçekten gerekli işler alınmalıdır.

## Reddedilen seçenek

Önce yeni ürünü yazıp tek gecede taşımak. Reddedilme nedeni: 227 tablonun tamamı, çalışma zamanı, ekranlar ve belki veritabanı motoru aynı gece değişir; bir fark çıktığında nedeni bulunamaz ve geri dönüş fiilen yoktur. Ayrıntı: [TARGET_ARCHITECTURE.md](TARGET_ARCHITECTURE.md) §3.

## Dayanak

[DATA_MIGRATION_PLAN.md](DATA_MIGRATION_PLAN.md) · [IMPLEMENTATION_ROADMAP.md](IMPLEMENTATION_ROADMAP.md) · [README.md](README.md) §3 ve §6.
