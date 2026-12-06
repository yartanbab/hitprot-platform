using System;
using System.Collections.Generic;
using System.Linq;
using static Apya.Platform.Grants.FirmParameterAudience;
using static Apya.Platform.Grants.FirmParameterDataType;
using static Apya.Platform.Grants.FirmParameterGroup;
using static Apya.Platform.Grants.FirmParameterMatchUsage;
using static Apya.Platform.Grants.FirmParameterRequirement;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurum parametrelerinin başlangıç kataloğu. İki küme taşır:
/// (1) değeri platformun mevcut alanında yaşayan sistem parametreleri — eşleştirme motorunun
/// bugün okuduğu her şey; (2) bugün hiçbir kaynağı olmayan, kurumun gireceği yeni parametreler.
///
/// <para>Saf veri: kalıcılık yok. Tohumlayıcı (<see cref="FirmParameterDefinitionDataSeedContributor"/>)
/// yalnız eksik olanı ekler; host'un sonradan değiştirdiği tanıma dokunmaz.</para>
///
/// <para>🔴 Satır numarası KİMLİKTİR (Id ondan türer). Satır silme ya da numarayı yeniden
/// kullanma: yeni parametre sona, yeni numarayla eklenir.</para>
/// </summary>
public static class FirmParameterCatalog
{
    private const FirmParameterSource Elle = FirmParameterSource.Kullanici;
    private const FirmParameterSource ElleVeyaBelge = FirmParameterSource.Kullanici | FirmParameterSource.BelgeAi;
    private const FirmParameterSource Hesap = FirmParameterSource.Hesaplama;

    /// <summary>Eş finansman kapasitesi: programın destek oranıyla karşılaştırılan tek parametre, bu yüzden kodu sabittir.</summary>
    public const string CofinancingCapacityCode = "cofinancing_capacity";

    public static readonly Guid CofinancingCapacityId = IdOf(26);

    /// <summary>Öncelikli grup beyanları: uyum puanının <see cref="GrantMatchDimension.PriorityGroup"/> boyutu bunları okur.</summary>
    public static readonly Guid FemaleEntrepreneurId = IdOf(32);
    public static readonly Guid YoungEntrepreneurId = IdOf(33);

    /// <summary>Vadesi geçmiş kamu borcu beyanı: tohumdaki "borç yok" ölçütü ve giderilebilirlik buna bakar.</summary>
    public static readonly Guid PublicDebtId = IdOf(34);

    /// <summary>Kayıtlı merkez ili: "bu illerde yerleşik" kapsamlı programda il kuralı buna bakar.</summary>
    public static readonly Guid HeadquartersProvinceId = IdOf(35);

    public static Guid IdOf(int number) => Guid.Parse($"f17a0000-0000-4000-8000-{number:D12}");

    /// <summary>
    /// Kayıt listesine çevrilen serbest metin alanları: yeni liste → eski metin. Eski tanım
    /// kullanımdan kalkar (satır numarası kimlik olduğu için silinmez); kurumun eski metni
    /// yeni listenin üstünde salt okunur "önceki kaydınız" olarak gösterilir, satırlara kurum aktarır.
    /// </summary>
    public static readonly IReadOnlyDictionary<Guid, Guid> Replacements = new Dictionary<Guid, Guid>
    {
        [IdOf(38)] = IdOf(27), // ortaklıklar
        [IdOf(39)] = IdOf(28), // APYA dışında yürütülen projeler
        [IdOf(40)] = IdOf(21), // gelecek dönem proje hedefleri
        [IdOf(41)] = IdOf(19), // stratejik hedefler
        // Çoklu seçime çevrilenler (seçenekler katalogdan): eski metin yine "önceki kaydınız".
        [IdOf(49)] = IdOf(20), // öncelikli proje alanları
        [IdOf(50)] = IdOf(29), // başvurmak istenen programlar
        [IdOf(51)] = IdOf(30)  // başvurmak istenmeyen alanlar (destek türü ayrı soruldu: 52)
    };

    /// <summary>Kurumun tercihleri: öneri sıralaması bunları okur.</summary>
    public static readonly Guid PriorityTopicsId = IdOf(49);
    public static readonly Guid DesiredProgramsId = IdOf(50);
    public static readonly Guid ExcludedTopicsId = IdOf(51);
    public static readonly Guid ExcludedSupportTypesId = IdOf(52);

    /// <summary>Kayıt listesinden hesaplanan sinyaller: hangi tanım, hangi listeden, nasıl.</summary>
    public static readonly IReadOnlyList<FirmParameterDerivation> Derivations = new[]
    {
        new FirmParameterDerivation(IdOf(42), IdOf(38), "scope", FirmParameterDerivationKind.CountMatching, new[] { "AB ülkesi", "AB dışı ülke" }),
        new FirmParameterDerivation(IdOf(43), IdOf(38), "scope", FirmParameterDerivationKind.CountMatching, new[] { "AB ülkesi" }),
        new FirmParameterDerivation(IdOf(44), IdOf(38), "organization_type", FirmParameterDerivationKind.CountMatching, new[] { "Üniversite", "Araştırma merkezi" }),
        new FirmParameterDerivation(IdOf(45), IdOf(39), "status", FirmParameterDerivationKind.CountMatching, new[] { "Tamamlandı" }),
        new FirmParameterDerivation(IdOf(46), IdOf(39), "role", FirmParameterDerivationKind.CountMatching, new[] { "Yürütücü" }),
        new FirmParameterDerivation(IdOf(47), IdOf(39), "budget", FirmParameterDerivationKind.Max),
        // IdOf(48) doğrudan: alttaki adlı alan bu listeden SONRA ilklenir (statik alanlar yazım sırasıyla).
        new FirmParameterDerivation(IdOf(48), IdOf(39), "budget", FirmParameterDerivationKind.Average)
    };

    /// <summary>APYA'da bütçeli proje yoksa proje geçmişi uyumu bu ortalamayla ölçülür (bkz. FirmSignalsBuilder).</summary>
    public static readonly Guid AverageSupportedProjectBudgetId = IdOf(48);

    public static IReadOnlyList<FirmParameterDefinition> Build() => Rows.Select(r => r.ToDefinition()).ToList();

    private static readonly Row[] Rows =
    {
        // --- Sistem parametreleri: değer FirmProfile'da, profil etiketlerinde ya da projelerde yaşar ---
        new(1, "organization_type", "Kurum türü", Select, Kimlik, Zorunlu, Tumu, Kullanilmaz, Elle,
            "Şirket ile dernek, vakıf gibi kuruluşların başvurabildiği programlar ve sorulan bilgiler farklıdır.",
            Key: FirmParameterSystemKey.KurumTuru),
        new(2, "company_size", "Ölçek", Select, Kimlik, Onerilen, YalnizSirket, Eleme, Elle,
            "Birçok program yalnız belirli ölçekteki işletmelere (mikro, küçük, orta, büyük) açıktır.",
            Key: FirmParameterSystemKey.Olcek),
        new(3, "founded_on", "Kuruluş tarihi", Date, Kimlik, Onerilen, Tumu, Eleme, Elle,
            "Bazı programlar kurumun en az ya da en fazla kaç yıllık olması gerektiğini şart koşar.",
            Key: FirmParameterSystemKey.KurulusTarihi),
        new(4, "staff_count", "Personel sayısı", Number, Kapasite, Opsiyonel, YalnizSirket, Eleme, Elle,
            "Asgari personel şartı olan programlarda uygunluk bu sayıyla ölçülür.",
            Key: FirmParameterSystemKey.PersonelSayisi, ValidityMonths: 12),
        new(5, "rd_staff_count", "Ar-Ge personeli sayısı", Number, Kapasite, Opsiyonel, YalnizSirket, Eleme, Elle,
            "Ar-Ge destekleri çoğunlukla asgari Ar-Ge personeli ister.",
            Key: FirmParameterSystemKey.ArgePersoneli, ValidityMonths: 12),
        new(6, "annual_revenue", "Yıllık ciro", Money, Finans, Opsiyonel, YalnizSirket, Eleme, Elle,
            "Ciro alt ya da üst sınırı koyan programlarda uygunluk bu tutarla ölçülür.",
            Key: FirmParameterSystemKey.YillikCiro, ValidityMonths: 12),
        new(7, "trl", "Teknoloji hazırlık seviyesi (TRL)", Number, Kapasite, Opsiyonel, YalnizSirket, Eleme, Elle,
            "Teknoloji destekleri ürünün hangi olgunluk aralığında olması gerektiğini belirtir.",
            Key: FirmParameterSystemKey.Trl, ValidityMonths: 12),
        new(8, "has_consortium_partner", "Konsorsiyum ortağı", FirmParameterDataType.Boolean, Ortaklik, Onerilen, YalnizSirket, Eleme, Elle,
            "Ortaklı başvuru isteyen programlara ancak bir ortağınız varsa başvurabilirsiniz.",
            Key: FirmParameterSystemKey.KonsorsiyumOrtagi, ValidityMonths: 12),
        new(9, "nace_codes", "NACE faaliyet kodları", MultiSelect, Kimlik, Zorunlu, YalnizSirket, Skor, Elle,
            "Programlar hedefledikleri faaliyet kodlarını belirtir; kodunuz uyum puanını belirler.",
            Key: FirmParameterSystemKey.NaceKodu),
        new(10, "sectors", "Sektörler", MultiSelect, Kimlik, Zorunlu, YalnizSirket, Skor, Elle,
            "Her program belirli sektörleri hedefler; sektörünüz girilmeden uyum puanı hesaplanamaz.",
            Key: FirmParameterSystemKey.Sektor),
        new(11, "thematic_areas", "Tematik alanlar", MultiSelect, Kimlik, Zorunlu, YalnizStk, Skor, Elle,
            "Sivil toplum programları çalışma alanına göre hedeflenir; alanınız uyum puanını belirler.",
            Key: FirmParameterSystemKey.TematikAlan),
        new(12, "regions", "Faaliyet illeri", MultiSelect, Kimlik, Zorunlu, Tumu, Eleme, Elle,
            "Kalkınma ajansı gibi bölgesel programlara yalnız o illerde faaliyet gösteren kurumlar başvurabilir.",
            Key: FirmParameterSystemKey.Bolge),
        new(13, "keywords", "Anahtar kelimeler", MultiSelect, Strateji, Onerilen, Tumu, Skor, Elle,
            "Çalışma konularınızı anlatan kelimeler program konularıyla karşılaştırılır.",
            Key: FirmParameterSystemKey.AnahtarKelime),
        new(14, "ngo_staff_band", "Ücretli ekip büyüklüğü", Select, Kapasite, Onerilen, YalnizStk, Eleme, Elle,
            "Asgari personel şartı olan programlarda uygunluk ücretli ekibinizin büyüklüğüyle ölçülür.",
            Key: FirmParameterSystemKey.StkEkipBandi, ValidityMonths: 12),
        new(15, "ngo_project_experience", "Proje deneyimi", Select, Deneyim, Onerilen, Tumu, Kullanilmaz, Elle,
            "Bugüne kadar yürüttüğünüz proje sayısı, deneyim arayan programlarda değerlendirmeye girer.",
            Key: FirmParameterSystemKey.StkProjeDeneyimi),
        new(16, "typical_project_budget", "Tipik proje bütçesi", Money, Deneyim, Opsiyonel, Tumu, Skor, Hesap,
            "APYA'daki projelerinizin ortalama bütçesi, programın destek tavanıyla karşılaştırılır.",
            Key: FirmParameterSystemKey.TipikProjeButcesi),
        new(17, "dominant_project_category", "Baskın proje kategorisi", Select, Deneyim, Opsiyonel, Tumu, Skor, Hesap,
            "APYA'daki projelerinizde en sık görülen kategori, hibe projesi deneyiminizi gösterir.",
            Key: FirmParameterSystemKey.BaskinProjeKategorisi),
        new(18, "active_project_count", "Süren proje sayısı", Number, Kapasite, Opsiyonel, Tumu, Kullanilmaz, Hesap,
            "Aynı anda yürüttüğünüz proje sayısı, yeni bir proje için kalan kapasitenizi gösterir.",
            Key: FirmParameterSystemKey.AktifProjeSayisi),

        // --- Kurumun gireceği yeni parametreler: bugün hiçbir kaynağı yok ---
        // Yardım metinleri (Guidance/Example/Placeholder) yalnız yeni kurulan katalogda buradan gelir;
        // önceden kurulmuş veritabanına Add_FirmParameterHelp migration'ı bir kez taşır.
        new(19, "strategic_goals", "Stratejik hedefler", LongText, Strateji, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Kurumunuzun önümüzdeki yıllar için hedefleri, size uygun programların seçiminde ve başvuru metinlerinde kullanılır.",
            ValidityMonths: 24,
            Guidance: "Önümüzdeki 2–3 yıl için 3–5 somut hedef yazın. Her hedefte ne yapılacağı, ölçüsü ve tarihi olsun.\nKaçının: misyon cümlesi ya da slogan (\"sektörün lideri olmak\" gibi).",
            Example: "Şirket:\n1. 2027 sonuna kadar ihracatın ciroya oranını %10'dan %25'e çıkarmak\n2. 2026'da Ar-Ge merkezi başvurusu yapmak\n3. Üretimde enerji tüketimini 2028'e kadar %20 azaltmak\n\nDernek ya da vakıf:\n1. 2027'ye kadar 3 ilde gençlik merkezi açmak\n2. Bağışçı sayısını iki yılda 500'den 2.000'e çıkarmak",
            Placeholder: "Her satıra bir hedef: ne, ne kadar, ne zamana kadar",
            Active: false), // → 41 (kayıt listesi)
        new(20, "priority_project_areas", "Öncelikli proje alanları", LongText, Strateji, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Öncelik verdiğiniz konular bilinirse yalnız bu konulardaki fırsatlar öne çıkarılabilir.",
            ValidityMonths: 12,
            Guidance: "Önümüzdeki dönemde proje yapmak istediğiniz 3–5 konuyu kısa başlıklarla yazın.\nGenel sektör adı yerine konuyu yazın: \"gıda\" yerine \"gıda atıklarının geri kazanımı\" gibi.",
            Example: "Şirket: endüstriyel otomasyon, yenilenebilir enerjiyle üretim, ürün sertifikasyonu\nDernek ya da vakıf: kırsalda kadın istihdamı, gençlere dijital beceri eğitimi",
            Placeholder: "Örn. enerji verimliliği, dijital dönüşüm, ihracat",
            Active: false), // → 49 (çoklu seçim)
        new(21, "upcoming_project_goals", "Gelecek dönem proje hedefleri", LongText, Strateji, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Önümüzdeki dönemde yapmak istediğiniz projeler, açılacak çağrılarla önceden eşleştirilebilir.",
            ValidityMonths: 12,
            Guidance: "Önümüzdeki 12 ayda başlatmak istediğiniz projeleri yazın. Her proje için bir satır: konusu, yaklaşık bütçesi ve ne zaman başlamak istediğiniz.",
            Example: "1. Paketleme hattının otomasyonu — yaklaşık 3 milyon TL — 2027 ilk yarısı\n2. Yeni ürün için CE belgesi — yaklaşık 400 bin TL — 2026 sonu",
            Placeholder: "Her satıra bir proje: konu, yaklaşık bütçe, başlangıç",
            Active: false), // → 40 (kayıt listesi)
        new(22, "target_beneficiaries", "Hedeflenen faydalanıcı profili", LongText, Strateji, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Programlar çoğunlukla belirli bir hedef kitleye ulaşan projeleri destekler.",
            Guidance: "Projelerinizin kime ulaştığını yazın: kim oldukları, nerede oldukları ve yaklaşık kaç kişi ya da kurum oldukları.",
            Example: "Şirket: Konya ve Karaman'daki yaklaşık 200 küçük süt üreticisi\nDernek ya da vakıf: Diyarbakır'da okula ya da işe devam etmeyen, 15–24 yaş arası yaklaşık 500 genç",
            Placeholder: "Kim, nerede, yaklaşık kaç kişi"),
        new(23, "annual_project_capacity", "Yıllık proje kapasitesi", Number, Kapasite, Onerilen, Tumu, Kullanilmaz, Elle,
            "Bir yılda yürütebileceğiniz proje sayısı, danışmanınızla başvuru takvimini planlarken kullanılır.",
            ValidityMonths: 12, Min: 0, Max: 500,
            Guidance: "Aynı yıl içinde yürütebileceğiniz destekli proje sayısı (hibe, teşvik ya da destekli kredi ile yürütülen projeler).\nMevcut ekibinizle gerçekçi olan sayıyı yazın, hedeflediğiniz sayıyı değil.",
            Placeholder: "Örn. 2"),
        new(24, "expertise_areas", "İnsan kaynağı ve uzmanlık alanları", LongText, Kapasite, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Ekibinizin uzmanlıkları, başvurularda programın aradığı yetkinliklere sahip olduğunuzu göstermek için kullanılır.",
            ValidityMonths: 12,
            Guidance: "Ekibinizdeki uzmanlıkları kişi sayısıyla yazın: alan, kaç kişi, varsa unvan ya da belge.\nKişilerin adını yazmanıza gerek yok.",
            Example: "3 makine mühendisi (biri doktoralı), 2 yazılım geliştirici, 1 gıda mühendisi, 1 ISO 9001 iç denetçisi",
            Placeholder: "Örn. 3 makine mühendisi, 2 yazılım geliştirici"),
        new(25, "technical_infrastructure", "Teknik altyapı ve ekipman", LongText, Kapasite, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Mevcut altyapınız, projeyi uygulayabileceğinizi göstermek için başvurularda sorulur.",
            ValidityMonths: 24,
            Guidance: "Projelerde kullanabileceğiniz tesis, makine, laboratuvar ve yazılımları yazın; mümkünse alan, kapasite ya da adet belirtin.\nKiralık olanları da yazabilirsiniz, kiralık olduğunu belirtin.",
            Example: "1.200 m² üretim alanı, 2 CNC tezgâhı, kalite kontrol laboratuvarı (kiralık), ERP yazılımı",
            Placeholder: "Örn. 500 m² atölye, 3D yazıcı, test laboratuvarı"),
        new(26, CofinancingCapacityCode, "Eş finansman kapasitesi (TL)", Money, Finans, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Programların çoğu bütçenin bir bölümünü kurumun karşılamasını ister. Ayırabileceğiniz öz kaynak bilinmeden mali uygunluk değerlendirilemez.",
            ValidityMonths: 6, Min: 0,
            Guidance: "Tek bir proje için kendi kaynağınızdan ayırabileceğiniz en yüksek tutarı TL olarak, kuruşsuz yazın.\nSayılır: serbest nakit, ortakların koymayı taahhüt ettiği sermaye, kullanabileceğiniz kredi.\nSayılmaz: başka bir hibe ya da destekten gelecek para, yıllık ciro.",
            Placeholder: "Örn. 250000"),
        new(27, "partnerships", "Ulusal ve uluslararası ortaklıklar", LongText, Ortaklik, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Mevcut ortaklıklarınız, ortaklı başvuru isteyen programlarda hazır olduğunuzu gösterir.",
            ValidityMonths: 24,
            Guidance: "Birlikte proje yürüttüğünüz ya da protokol imzaladığınız kurumları yazın. Her kurum için bir satır: adı, ülkesi, ortaklığın konusu ve yılı.",
            Example: "Bölgedeki bir devlet üniversitesi (Türkiye) — Ar-Ge iş birliği protokolü — 2024\nAlmanya'dan bir araştırma enstitüsü — AB projesi başvurusunda ortak — 2025",
            Placeholder: "Her satıra bir kurum: ad, ülke, konu, yıl",
            Active: false), // → 38 (kayıt listesi)
        new(28, "external_past_projects", "APYA dışında yürütülen projeler", LongText, Deneyim, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "APYA'ya kaydedilmemiş projeleriniz girilmezse deneyiminiz olduğundan az görünür.",
            Guidance: "APYA'ya kaydetmediğiniz, tamamlanmış ya da süren destekli projeleri yazın. Her proje için bir satır: destek programı, proje adı, yılı ve bütçesi.",
            Example: "KOSGEB Ar-Ge İnovasyon — Akıllı sulama sensörü — 2023 — 1,2 milyon TL\nKalkınma ajansı mali destek programı — Atölye modernizasyonu — 2022 — 800 bin TL",
            Placeholder: "Her satıra bir proje: program, ad, yıl, bütçe",
            Active: false), // → 39 (kayıt listesi)
        new(29, "desired_grant_programs", "Başvurmak istenen hibe programları", LongText, Tercih, Opsiyonel, Tumu, Kullanilmaz, Elle,
            "İlgilendiğiniz programlar bilinirse çağrıları açıldığında size haber verilebilir.",
            ValidityMonths: 12,
            Guidance: "Başvurmayı düşündüğünüz programların ya da destek veren kurumların adını yazın. Programın adını bilmiyorsanız kurumun adı da yeter.",
            Example: "TÜBİTAK 1501, KOSGEB Ar-Ge İnovasyon, kalkınma ajansı mali destek programları, Ufuk Avrupa",
            Placeholder: "Örn. TÜBİTAK 1501, KOSGEB, Erasmus+",
            Active: false), // → 50 (çoklu seçim)
        new(30, "excluded_areas", "Başvurmak istenmeyen alanlar", LongText, Tercih, Opsiyonel, Tumu, Kullanilmaz, Elle,
            "Başvurmayı düşünmediğiniz alanlar bilinirse bu alanlardaki fırsatlar önerilmez.",
            ValidityMonths: 12,
            Guidance: "Size uygun görünse de başvurmak istemediğiniz konu, program ya da destek türlerini yazın. Kısa gerekçe eklerseniz neden önerilmediği daha iyi anlaşılır.",
            Example: "Geri ödemeli destekler, AB programları (İngilizce başvuru hazırlayamıyoruz), tarım projeleri",
            Placeholder: "Örn. geri ödemeli destekler, tarım projeleri",
            Active: false), // → 51 + 52 (çoklu seçim)
        new(31, "implementation_sustainability", "Uygulama ve sürdürülebilirlik kapasitesi", LongText, Kapasite, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Projeyi nasıl yürütüp destek bittikten sonra nasıl sürdüreceğiniz hemen her başvuruda sorulur.",
            ValidityMonths: 24,
            Guidance: "İki soruyu yanıtlayın:\n1. Projeyi kim yönetecek? (proje ekibi ve deneyimi)\n2. Destek bittikten sonra sonuçlar nasıl sürecek? (gelir, kadro, bakım)",
            Example: "Projeleri 2 kişilik proje ofisimiz yönetir; ikisi de daha önce 3 kalkınma ajansı projesi yürüttü. Destek bittikten sonra kurulan hat kendi satış gelirinden finanse edilir, bakım personeli kadroya alınır.",
            Placeholder: "Kim yürütecek, destek bitince nasıl sürecek"),
        new(32, "female_entrepreneur", "Kadın girişimci", FirmParameterDataType.Boolean, Kimlik, Opsiyonel, Tumu, Skor, Elle,
            "Bazı programlar kadın girişimcilere öncelik ya da ek puan verir.",
            Guidance: "Kurucunuz, ortağınız ya da yöneticiniz kadın girişimciyse \"Evet\" seçin.\nTanım programa göre değişir (sermaye payı, yöneticilik gibi); başvuruda programın kendi tanımına bakılır."),
        new(33, "young_entrepreneur", "Genç girişimci", FirmParameterDataType.Boolean, Kimlik, Opsiyonel, Tumu, Skor, Elle,
            "Bazı programlar genç girişimcilere öncelik ya da ek puan verir.",
            ValidityMonths: 12,
            Guidance: "Kurucunuz, ortağınız ya da yöneticiniz genç girişimci sayılıyorsa \"Evet\" seçin.\nYaş sınırı programa göre değişir; başvuruda programın kendi tanımına bakılır."),
        new(34, "has_public_debt", "Vadesi geçmiş kamu borcu", FirmParameterDataType.Boolean, Finans, Onerilen, Tumu, Eleme, Elle,
            "Vadesi geçmiş vergi ya da SGK borcu olan kurumlar birçok kamu desteğine başvuramaz.",
            ValidityMonths: 3,
            Guidance: "Vergi dairesinden ya da SGK'dan \"borcu yoktur\" yazısı alamıyorsanız \"Evet\" seçin.\nBu yazıları e-Devlet üzerinden alabilirsiniz."),
        new(35, "headquarters_province", "Kayıtlı merkez ili", Select, Kimlik, Onerilen, Tumu, Eleme, Elle,
            "Bazı bölgesel programlar başvuranın o illerde kayıtlı olmasını şart koşar; faaliyet gösterilen il yetmez.",
            Options: TurkeyProvinces.All.Select(p => p.Name).ToList(),
            Guidance: "Ticaret sicilinde ya da dernek ve vakıf kaydında yazan merkez adresinizin ili.\nŞubenizin, fabrikanızın ya da faaliyet gösterdiğiniz yerin ili değil."),
        new(36, "eu_pic_registered", "AB katılımcı kimlik kodu (PIC)", FirmParameterDataType.Boolean, Ortaklik, Opsiyonel, Tumu, Eleme, Elle,
            "Ufuk Avrupa, Erasmus+ gibi AB programlarına başvuru için kurumun AB Katılımcı Kaydı'nda PIC kodu olmalıdır.",
            Guidance: "Kurumunuzun 9 haneli bir PIC kodu varsa \"Evet\" seçin.\nEmin değilseniz AB Fonlama ve İhale Fırsatları Portalı'nda (Funding & Tenders) kurumunuzun adıyla arayabilirsiniz."),
        new(37, "english_proposal_capacity", "İngilizce başvuru hazırlayabilir", FirmParameterDataType.Boolean, Kapasite, Opsiyonel, Tumu, Eleme, ElleVeyaBelge,
            "Uluslararası programların çoğunda başvuru metni İngilizce yazılır.",
            ValidityMonths: 24,
            Guidance: "Ekibinizden biri ya da düzenli çalıştığınız bir danışman İngilizce başvuru metni yazabiliyorsa \"Evet\" seçin."),

        // --- Kayıt listeleri: serbest metin yerine satır satır (bkz. Replacements) ---
        // Sütun anahtarları DEĞİŞMEZ: eşleştirme ve dışa aktarılan veri bu adlarla okur.
        // Belgeden okuma kayıt listesinde henüz yok: kaynak yalnız elle giriş.
        new(38, "partnership_records", "Ulusal ve uluslararası ortaklıklar", RecordList, Ortaklik, Opsiyonel, Tumu, Kullanilmaz, ElleVeyaBelge,
            "Mevcut ortaklıklarınız, ortaklı başvuru isteyen programlarda hazır olduğunuzu gösterir.",
            ValidityMonths: 24,
            Guidance: "Birlikte proje yürüttüğünüz ya da protokol imzaladığınız her kurum için bir satır ekleyin.\nYalnız fiilen birlikte çalıştığınız kurumları yazın.",
            Example: "Bölgedeki bir devlet üniversitesi · Yurt içi · Üniversite · Ar-Ge iş birliği · 2024 · Protokol var\nAlmanya'dan bir araştırma enstitüsü · AB ülkesi · Araştırma merkezi · AB projesi başvurusu · 2025",
            Columns: new[]
            {
                new FirmParameterColumn("organization", "Kurum", FirmParameterColumnType.Text, Required: true, Placeholder: "Örn. Ankara Üniversitesi"),
                new FirmParameterColumn("scope", "Nereden", FirmParameterColumnType.Select, Required: true,
                    Options: new[] { "Yurt içi", "AB ülkesi", "AB dışı ülke" }),
                new FirmParameterColumn("organization_type", "Kurum türü", FirmParameterColumnType.Select,
                    Options: new[] { "Üniversite", "Araştırma merkezi", "Kamu kurumu", "Özel sektör", "STK, dernek ya da vakıf", "Uluslararası kuruluş", "Diğer" }),
                new FirmParameterColumn("topic", "Ortaklığın konusu", FirmParameterColumnType.Text, Placeholder: "Örn. Ar-Ge iş birliği"),
                new FirmParameterColumn("start_year", "Başlangıç yılı", FirmParameterColumnType.Year),
                new FirmParameterColumn("has_agreement", "Protokol ya da sözleşme var", FirmParameterColumnType.Boolean)
            }),
        new(39, "external_project_records", "APYA dışında yürütülen projeler", RecordList, Deneyim, Onerilen, Tumu, Kullanilmaz, ElleVeyaBelge,
            "APYA'ya kaydedilmemiş projeleriniz girilmezse deneyiminiz olduğundan az görünür.",
            Guidance: "APYA'ya kaydetmediğiniz, tamamlanmış ya da süren her destekli proje için bir satır ekleyin.\nBütçe, projenin toplam bütçesidir (yalnız aldığınız destek değil).",
            Example: "TÜBİTAK 1501 · TÜBİTAK · Akıllı sulama sensörü · Yürütücü · 2023 · 1200000 · Tamamlandı\nMali destek programı · Kalkınma ajansı · Atölye modernizasyonu · Yürütücü · 2022 · 800000 · Tamamlandı",
            Columns: new[]
            {
                new FirmParameterColumn("program", "Destek programı", FirmParameterColumnType.Text, Required: true, Placeholder: "Örn. TÜBİTAK 1501"),
                new FirmParameterColumn("funder", "Destekleyen", FirmParameterColumnType.Select,
                    Options: new[] { "TÜBİTAK", "KOSGEB", "Kalkınma ajansı", "Bakanlık", "AB programı", "Uluslararası fon", "Özel fon ya da vakıf", "Diğer" }),
                new FirmParameterColumn("title", "Proje adı", FirmParameterColumnType.Text),
                new FirmParameterColumn("role", "Rolünüz", FirmParameterColumnType.Select, Options: new[] { "Yürütücü", "Ortak" }),
                new FirmParameterColumn("start_year", "Başlangıç yılı", FirmParameterColumnType.Year),
                new FirmParameterColumn("budget", "Toplam bütçe (TL)", FirmParameterColumnType.Money, Placeholder: "Örn. 1200000"),
                new FirmParameterColumn("status", "Durum", FirmParameterColumnType.Select, Options: new[] { "Tamamlandı", "Sürüyor", "Yarıda kaldı" })
            }),
        new(40, "upcoming_project_records", "Gelecek dönem proje hedefleri", RecordList, Strateji, Opsiyonel, Tumu, Kullanilmaz, Elle,
            "Önümüzdeki dönemde yapmak istediğiniz projeler, açılacak çağrılarla önceden eşleştirilebilir.",
            ValidityMonths: 12,
            Guidance: "Önümüzdeki 12 ayda başlatmak istediğiniz her proje için bir satır ekleyin.\nBütçe tahmini olabilir; bilmiyorsanız boş bırakın.",
            Example: "Paketleme hattının otomasyonu · 3000000 · 2027 · Ortak gerekmiyor\nYeni ürün için CE belgesi · 400000 · 2026 · Ortak gerekmiyor",
            Columns: new[]
            {
                new FirmParameterColumn("topic", "Proje konusu", FirmParameterColumnType.Text, Required: true, Placeholder: "Örn. Paketleme hattı otomasyonu"),
                new FirmParameterColumn("budget", "Tahmini bütçe (TL)", FirmParameterColumnType.Money, Placeholder: "Örn. 3000000"),
                new FirmParameterColumn("start_year", "Planlanan başlangıç yılı", FirmParameterColumnType.Year),
                new FirmParameterColumn("needs_partner", "Ortak gerekiyor", FirmParameterColumnType.Boolean)
            }),
        new(41, "strategic_goal_records", "Stratejik hedefler", RecordList, Strateji, Onerilen, Tumu, Kullanilmaz, Elle,
            "Kurumunuzun önümüzdeki yıllar için hedefleri, size uygun programların seçiminde ve başvuru metinlerinde kullanılır.",
            ValidityMonths: 24,
            Guidance: "Önümüzdeki 2–3 yıl için 3–5 somut hedef ekleyin; her hedefin ölçüsü ve tarihi olsun.\nKaçının: misyon cümlesi ya da slogan (\"sektörün lideri olmak\" gibi).",
            Example: "İhracat payını artırmak · İhracatın ciroya oranı · %25 · 2027\nEnerji tüketimini azaltmak · Üretimde kWh/ton · %20 azalma · 2028",
            Columns: new[]
            {
                new FirmParameterColumn("goal", "Hedef", FirmParameterColumnType.Text, Required: true, Placeholder: "Örn. İhracat payını artırmak"),
                new FirmParameterColumn("metric", "Ölçü", FirmParameterColumnType.Text, Placeholder: "Örn. İhracatın ciroya oranı"),
                new FirmParameterColumn("target", "Hedef değer", FirmParameterColumnType.Text, Placeholder: "Örn. %25"),
                new FirmParameterColumn("target_year", "Hedef yılı", FirmParameterColumnType.Year)
            }),

        // --- Kayıt listelerinden hesaplanan sinyaller (bkz. Derivations): kurum girmez, liste yazılınca
        // güncellenir; geçerlilik süresi kaynak listeninkidir. Host programa "en az / en fazla" şartı koyabilir.
        new(42, "international_partner_count", "Yurt dışı ortak sayısı", Number, Ortaklik, Opsiyonel, Tumu, Eleme, Hesap,
            "Ortaklıklar listesinde yurt dışından (AB ya da AB dışı ülke) olan kurum sayısı. Uluslararası ortak isteyen programlarda şart olarak kullanılır.",
            ValidityMonths: 24),
        new(43, "eu_partner_count", "AB ülkesinden ortak sayısı", Number, Ortaklik, Opsiyonel, Tumu, Eleme, Hesap,
            "Ortaklıklar listesinde AB ülkesinden olan kurum sayısı. Ufuk Avrupa, Erasmus+ gibi programlar çoğunlukla AB'den ortak ister.",
            ValidityMonths: 24),
        new(44, "academic_partner_count", "Üniversite ya da araştırma merkezi ortağı sayısı", Number, Ortaklik, Opsiyonel, Tumu, Eleme, Hesap,
            "Ortaklıklar listesinde üniversite ya da araştırma merkezi olan kurum sayısı. Üniversite-sanayi iş birliği isteyen programlarda kullanılır.",
            ValidityMonths: 24),
        new(45, "completed_supported_project_count", "Tamamlanmış destekli proje sayısı", Number, Deneyim, Opsiyonel, Tumu, Eleme, Hesap,
            "APYA dışında yürütülen projeler listesinde tamamlanmış olanların sayısı. Deneyim şartı olan programlarda kullanılır."),
        new(46, "lead_supported_project_count", "Yürütücü olunan destekli proje sayısı", Number, Deneyim, Opsiyonel, Tumu, Eleme, Hesap,
            "APYA dışında yürütülen projeler listesinde kurumun yürütücü olduğu projelerin sayısı."),
        new(47, "max_supported_project_budget", "En büyük destekli proje bütçesi (TL)", Money, Deneyim, Opsiyonel, Tumu, Eleme, Hesap,
            "APYA dışında yürütülen projelerin en büyük toplam bütçesi. Daha önce benzer büyüklükte proje yürütmüş olmayı isteyen programlarda kullanılır."),
        new(48, "average_supported_project_budget", "Destekli projelerin ortalama bütçesi (TL)", Money, Deneyim, Opsiyonel, Tumu, Skor, Hesap,
            "APYA dışında yürütülen projelerin ortalama bütçesi. APYA'da bütçeli proje yoksa proje geçmişi uyumu bu tutarla ölçülür."),

        // --- Tercihler: seçenekleri katalogdan gelen çoklu seçimler (bkz. FirmParameterOptionsSource) ---
        // Değer kararlı anahtardır (program kimliği, etiket metni, enum adı); ad okunurken çözülür.
        new(49, "priority_topics", "Öncelikli proje alanları", MultiSelect, Strateji, Onerilen, Tumu, Skor, Elle,
            "Öncelik verdiğiniz konular bilinirse bu konulardaki fırsatlar öne çıkarılır.",
            ValidityMonths: 12,
            Guidance: "Önümüzdeki dönemde proje yapmak istediğiniz konuları listeden seçin; 3–5 konu yeterlidir.\nListede programlardaki sektörler ve sivil toplum çalışma alanları var; aramak için yazmaya başlayın.",
            OptionsSource: FirmParameterOptionsSource.KonuSozlugu),
        new(50, "desired_programs", "Başvurmak istenen hibe programları", MultiSelect, Tercih, Opsiyonel, Tumu, Skor, Elle,
            "İlgilendiğiniz programlar bilinirse çağrıları size öncelikli gösterilir ve yeni çağrı açılınca haber verilir.",
            ValidityMonths: 12,
            Guidance: "Başvurmayı düşündüğünüz programları katalogdan seçin; program adıyla ya da destekleyen kurumla arayabilirsiniz.\nAradığınız program listede yoksa danışmanınıza bildirin.",
            OptionsSource: FirmParameterOptionsSource.HibeProgramlari),
        new(51, "excluded_topics", "Başvurmak istenmeyen alanlar", MultiSelect, Tercih, Opsiyonel, Tumu, Skor, Elle,
            "Başvurmayı düşünmediğiniz konulardaki çağrılar listenin altına iner; gizlenmez.",
            ValidityMonths: 12,
            Guidance: "Size uygun görünse de başvurmak istemediğiniz konuları seçin.\nBu konulardaki çağrılar gizlenmez: uyum skoru yarıya iner ve \"alan dışı dediniz\" notuyla gösterilir.",
            OptionsSource: FirmParameterOptionsSource.KonuSozlugu),
        new(52, "excluded_support_types", "İstenmeyen destek türleri", MultiSelect, Tercih, Opsiyonel, Tumu, Skor, Elle,
            "İstemediğiniz destek türündeki (örneğin geri ödemeli) çağrılar listenin altına iner; gizlenmez.",
            ValidityMonths: 12,
            Guidance: "Kullanmak istemediğiniz destek türlerini seçin; örneğin kredi kullanmak istemiyorsanız \"Geri ödemeli destek\" ve \"Faizsiz kredi\".\nBu türdeki çağrılar gizlenmez: uyum skoru yarıya iner.",
            OptionsSource: FirmParameterOptionsSource.DestekTurleri)
    };

    private sealed record Row(
        int Number,
        string Code,
        string Name,
        FirmParameterDataType DataType,
        FirmParameterGroup Group,
        FirmParameterRequirement Requirement,
        FirmParameterAudience Audience,
        FirmParameterMatchUsage MatchUsage,
        FirmParameterSource Sources,
        string Description,
        FirmParameterSystemKey? Key = null,
        int? ValidityMonths = null,
        int? Min = null,
        int? Max = null,
        IReadOnlyList<string>? Options = null,
        string? Guidance = null,
        string? Example = null,
        string? Placeholder = null,
        IReadOnlyList<FirmParameterColumn>? Columns = null,
        bool Active = true,
        FirmParameterOptionsSource OptionsSource = FirmParameterOptionsSource.Sabit)
    {
        public FirmParameterDefinition ToDefinition()
        {
            var definition = new FirmParameterDefinition(IdOf(Number), Code, Name, DataType, Group, Key)
            {
                Requirement = Requirement,
                Audience = Audience,
                AllowedSources = Sources,
                Order = Number * 10,
                IsActive = Active
            };
            definition.SetText(Name, Description);
            definition.SetHelp(Guidance, Example, Placeholder);
            if (Columns != null)
            {
                definition.SetColumns(Columns);
            }
            definition.SetValidity(ValidityMonths);
            definition.SetNumberRange(Min, Max);
            definition.SetMatchUsage(MatchUsage);
            if (Options != null)
            {
                definition.SetOptions(Options);
            }
            if (OptionsSource != FirmParameterOptionsSource.Sabit)
            {
                definition.SetOptionsSource(OptionsSource);
            }
            return definition;
        }
    }
}
