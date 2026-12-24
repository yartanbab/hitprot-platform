# A · Yönetici özeti

> APYA Platform'un yeni depoda (`apya-platform-next`) yeniden tasarımı. Yalnız analiz ve tasarım; hiçbir kod, şema ya da veri değiştirilmedi. Canlı veriye bakılmadı.

## Karar

**Yapalım; ama dört ayrı hamlede.** Brifingin tamamı yeni depoyu hedefleyerek tasarlandı. Kayıtlı verinin sağlıklı geçmesi için tek kural her şeyi belirliyor: **her adımda yalnız bir şey değişir.**

| Hamle | Ne değişir | Veri |
|---|---|---|
| 0 · Güvenceye al | Hiçbir şey | Yedek kanıtlanır, canlı veri ölçülür, kaynak dondurulur |
| 1 · Taşın | Yalnız çalışma zamanı (ABP'siz yeni kod) | **Yerinden oynamaz** |
| 2 · Sağlamlaştır | Yalnız altyapı (sunucu, motor, dosya deposu) | Fiziksel kopya, özet doğrulamalı |
| 3 · Yeniden kur | Ürün, dilim dilim | Dilim başına: genişlet → doldur → doğrula → çevir → daralt |

## Bugün yapılması gereken üç iş

1. **Yedeğin geri yüklenebildiğini kanıtlamak.** Dağıtım belgelerinde yedek adımı yok.
2. **Denetim saklama süresini 3650 güne çıkarmak.** Her gün 90 günden eski görev ve alan geçmişi kalıcı siliniyor. İşletim ekranından tek ayar; kod gerekmez.
3. **Canlı veritabanının bir kopyasında veri sağlığını ölçmek.** Planın bütün sayıları buna bağlı.

## En önemli bulgular

| Alan | Bulgu |
|---|---|
| Ürün | Menüde 36'ya varan öğe, üç başlangıç ekranı; aynı hibenin aşaması dört ayrı eksende tutuluyor |
| Doğruluk | Bütçe gerçekleşmesi en az sekiz yerde ayrı hesaplanıyor; karışık para birimli toplamlar; aynı tahsilat üç kez giriliyor |
| Ölçek | Kurum, danışman işlem yapmadan başvurusunu ilerletemiyor; 1000+ kurum hedefiyle çelişir |
| Veri | Kritik bağlarda yabancı anahtar yok; yedi onarım işi her kurulumda bozuk satır düzeltiyor |
| Taşıma | Yeni kod eski şifreli alanları okuyamıyor; canlı şema yeni modelle hiç karşılaştırılmadı; tarihler iki veritabanı motorunda farklı anlamda saklanıyor |
| İşletim | 24 arka plan işi web sürecinde; kesinti ve yavaşlık görünmüyor; testler gerçek veritabanı motorunda koşmuyor |
| Yeni depo | Çerçeve hazır (Faz 0–4 bitti); gerçek veritabanı bağlantısı, migration ve web girişi henüz yok |

## Hedef ürün

- **Tek omurga:** hibe dosyası → proje → para. Keşiften kapanışa tek kayıt.
- **Her kayıt sonraki adımını söyler:** eylemleri sunucu hesaplar; ekranda tek birincil düğme.
- **Tek Ana Sayfa:** "sıradaki işin", bekleyenler, yaklaşan tarihler, riskler.
- **Yedi öğeli menü**; PARGETTO için ayrı işletim kabuğu.
- **Finans projenin içinde;** para her yerde tutar + para birimi; tek gerçekleşme hesabı.
- **Kurum danışmansız ilerler;** danışman onaylar.
- **Yapay zekâ öneri üretir,** insan onaylar; müşteriye giden hiçbir çıktı onaysız yayınlanmaz.

## Hedef mimari

Modüler tek uygulama · tek veritabanı motoru · ayrı işçi süreci · nesne deposu · tek React kabuğu ve üretilen tipli istemci · üç açık kiracı okuma yolu ve bunu zorlayan testler. Dağıtık önbellek, ileti aracısı, mikroservis ve ayrı arama motoru **eklenmez**.

## İlk beş değişiklik

1. Canlı veriyi güvenceye al: yedek kanıtı, saklama süresi, görev numarası dökümü.
2. Canlı kopyada veri sağlığını ölç; belirsiz satırlar için karar ver.
3. Kaynağı dondur ve taşın: aynı şema, aynı veritabanı, yeni kod; iki prova; sessiz açılış.
4. Eylem modeli ve tek Ana Sayfa.
5. Hibe dosyası → proje tek zinciri, tek para ve dilim modeliyle.

## Sizden beklenen kararlar

| Karar | Öneri |
|---|---|
| KARAR K-01 Sıralama | ✅ Onaylandı (2026-12-24). Taşın → Sağlamlaştır → Yeniden kur. Yeni deponun "şema farkı yok" kararıyla çelişkiyi yeni bir karar kaydı çözer |
| KARAR K-02 Veritabanı motoru | PostgreSQL, yalnız Hamle 2'de; boyut ve maliyet ölçüldükten sonra kesinleşir |
| KARAR K-03 Barındırma | Türkiye'de kendi sunucumuz; hukuk görüşüyle |
| KARAR K-05 Şifreli alanlar | Yeni biçime çevir; çözülemeyeni listele |
| KARAR K-18 Kurumun danışmansız ilerlemesi | Evet; onay danışmanda kalır |
| KARAR K-21 Açılış sayfası | Tek Ana Sayfa; önceki `/Makro` kararınızla çelişir, kullanım ölçülmeden değişmesin |

32 kararın tamamı: [README.md](README.md) §6.

## Belgeler

[README](README.md) · [Veri taşıma planı](DATA_MIGRATION_PLAN.md) · [B Mevcut durum](CURRENT_SYSTEM_AUDIT.md) · [C Yolculuklar](USER_JOURNEY_MAP.md) · [D Bilgi mimarisi](NEW_INFORMATION_ARCHITECTURE.md) · [E Geçiş ve eylem haritası](NAVIGATION_AND_ACTION_MAP.md) · [F Ekran tanımları](SCREEN_DESIGN_SPEC.md) · [G Performans](PERFORMANCE_OPTIMIZATION.md) · [H Hedef mimari](TARGET_ARCHITECTURE.md) · [I Yol haritası](IMPLEMENTATION_ROADMAP.md) · [J Eleştirel değerlendirme](CRITICAL_REVIEW.md) · [On beş soru](ON_BES_SORU.md) · Ekler: [sayfalar](EK-A_SAYFA_ENVANTERI.md), [tablolar](EK-B_TABLO_ENVANTERI.md), [ölçüm sorguları](EK-C_OLCUM_SORGULARI.md)
