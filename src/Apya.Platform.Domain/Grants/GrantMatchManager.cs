using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Projects;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Kural-bazlı firma↔program uyum skoru (0-100). B2: bütçe-uyumu + kategori-uyumu
/// boyutları proje geçmişinden eklendi (veri yoksa atlanır). 4b: boyutlar artık
/// AĞIRLIKLI — ağırlık verilmezse <see cref="GrantMatchWeightSet.Default"/> kullanılır ve
/// sonuç ağırlıksız dönemle birebir aynı kalır. Saf hesap, kalıcılık yok.
/// </summary>
public class GrantMatchManager : DomainService
{
    public int Score(
        FirmSignals firm,
        Grant grant,
        IReadOnlyList<GrantCriteriaTag> grantTags,
        GrantMatchWeightSet? weights = null)
        => Explain(firm, grant, grantTags, weights).Total;

    /// <summary>
    /// Skoru VE boyut kırılımını döner. <see cref="Score"/> bunun yalnız toplamıdır —
    /// tek hesap, iki yüzey: kiracı detayındaki (1e) uyum barları ve host önizlemeleri
    /// aynı sayıyı görsün diye ayrı bir formül YOK.
    /// </summary>
    public GrantScoreBreakdown Explain(
        FirmSignals firm,
        Grant grant,
        IReadOnlyList<GrantCriteriaTag> grantTags,
        GrantMatchWeightSet? weights = null)
    {
        var w = weights ?? GrantMatchWeightSet.Default;
        var byKind = grantTags.GroupBy(t => t.Kind).ToList();
        var isDesired = firm.CurrentChoices(FirmParameterCatalog.DesiredProgramsId)
            .Contains(grant.Id.ToString(), StringComparer.OrdinalIgnoreCase);
        var dims = new List<(GrantMatchDimension Dimension, double Value, double Weight)>();
        var missingFirmData = new HashSet<GrantMatchDimension>();

        double baseScore;
        if (byKind.Count == 0)
        {
            baseScore = 0; // hedeflenmemiş program eşleşmez (host etiketlemeli)
        }
        else
        {
            var firmByKind = firm.Tags
                .GroupBy(t => t.Kind)
                .ToDictionary(g => g.Key, g => g.Select(x => Norm(x.Value)).ToHashSet());

            // (boyut, değer, ağırlık) üçlüleri; skor bunların ağırlıklı ortalamasıdır.
            // Boyut etiketi kırılım için taşınır — bir boyut birden çok kez katkı verebilir
            // (örn. sektör + NACE etiket grupları ikisi de Sector'a düşer).
            void Add(GrantMatchDimension dimension, bool grantRequires, bool firmHasData, Func<double> value)
            {
                if (!w.IsEnabled(dimension))
                {
                    return; // çarpanı 0 olan boyut ("kapalı") skora hiç girmez
                }
                if (firmHasData)
                {
                    dims.Add((dimension, value(), w[dimension]));
                }
                else if (grantRequires)
                {
                    missingFirmData.Add(dimension);
                    if (!w.SkipMissingDimensions)
                    {
                        // "Veri yoksa boyutu atla" kapalıysa eksik veri CEZA olur.
                        dims.Add((dimension, 0, w[dimension]));
                    }
                }
            }

            // Programın sektör etiketleri kurumun sektörleriyle birlikte tematik alanlarının karşılıklarıyla
            // da (GrantTopicVocabulary) karşılaştırılır; STK ayrıca "sivil toplum" hedefli programla eşleşir.
            var firmSectors = new HashSet<string>(firmByKind.GetValueOrDefault(GrantCriteriaKind.Sektor) ?? new HashSet<string>());
            foreach (var area in firm.Tags.Where(t => t.Kind == GrantCriteriaKind.TematikAlan))
            {
                firmSectors.UnionWith(GrantTopicVocabulary.SectorsOf(area.Value));
            }
            if (firm.Type.IsNgo())
            {
                firmSectors.Add(Norm(GrantTopicVocabulary.CivilSociety));
            }

            foreach (var g in byKind)
            {
                var dimension = DimensionOf(g.Key);
                if (!w.IsEnabled(dimension))
                {
                    continue;
                }
                var grantValues = g.Select(x => Norm(x.Value)).ToHashSet();
                var firmValues = g.Key == GrantCriteriaKind.Sektor
                    ? firmSectors
                    : firmByKind.TryGetValue(g.Key, out var fv) ? fv : new HashSet<string>();
                // Serbest metinli türlerde kelime içerme de eşleşmedir ("sosyal girişimcilik" ⊃ "girişimcilik");
                // il, NACE kodu ve sabit listeli tematik alan birebir eşleşir.
                var loose = g.Key is GrantCriteriaKind.Sektor or GrantCriteriaKind.AnahtarKelime;
                var matched = grantValues.Count(v => loose
                    ? firmValues.Any(f => GrantTopicVocabulary.Matches(f, v))
                    : firmValues.Contains(v));
                // Anahtar kelime YALNIZ ARTI PUAN: programın özgül kelimeleri kurumunkiyle nadiren örtüşür;
                // tutmayan kelime skoru düşürseydi hiçbir program eşiğe ulaşamazdı (2026-12-01 ölçümü).
                if (g.Key == GrantCriteriaKind.AnahtarKelime && matched == 0)
                {
                    if (firmValues.Count == 0)
                    {
                        missingFirmData.Add(dimension);
                    }
                    continue;
                }
                dims.Add((dimension, grantValues.Count == 0 ? 0 : (double)matched / grantValues.Count, w[dimension]));
            }

            // --- Proje geçmişi (B2) ---
            Add(GrantMatchDimension.ProjectHistory,
                // Döviz tavanı firmanın TL bütçesiyle kıyaslanmaz (kur çevrimi yok): boyut atlanır.
                grantRequires: grant.TryMaxAmount > 0,
                firmHasData: firm.TypicalProjectBudget is > 0 && grant.TryMaxAmount > 0,
                value: () => firm.TypicalProjectBudget!.Value <= grant.TryMaxAmount!.Value
                    ? 1.0
                    : Math.Min(1.0, (double)(grant.TryMaxAmount!.Value / firm.TypicalProjectBudget.Value)));

            // Kategori uyumu programın bir ŞARTI değil; verisi yoksa daima atlanır.
            Add(GrantMatchDimension.ProjectHistory,
                grantRequires: false,
                firmHasData: firm.DominantCategory.HasValue,
                value: () => firm.DominantCategory!.Value == ProjectCategory.GrantProject ? 1.0 : 0.5);

            // --- 4b ile gelen iki yeni boyut ---
            // İkisi de yalnız program şart koyuyorsa ve firma veriyi girdiyse devreye girer;
            // bu yüzden mevcut kataloğun skorlarını değiştirmezler.
            // STK'da ikisi de uygulanmaz (bkz. FirmSignals.Type): veri hiç girilemediği için
            // "eksik veri cezası" da kesilmez.
            var companyOnly = !firm.Type.IsNgo();
            var trlRequired = companyOnly && (grant.MinTrl.HasValue || grant.MaxTrl.HasValue);
            Add(GrantMatchDimension.TechnicalMaturity,
                grantRequires: trlRequired,
                firmHasData: trlRequired && firm.Trl.HasValue,
                value: () => InRange(firm.Trl!.Value, grant.MinTrl, grant.MaxTrl) == GrantRuleOutcome.Passed ? 1.0 : 0.0);

            var rdRequired = companyOnly && grant.MinRdStaffCount.HasValue;
            Add(GrantMatchDimension.RdStaff,
                grantRequires: rdRequired,
                firmHasData: rdRequired && firm.RdStaffCount.HasValue,
                value: () => firm.RdStaffCount!.Value >= grant.MinRdStaffCount!.Value ? 1.0 : 0.0);

            // --- Öncelikli grup: YALNIZ ARTI PUAN ---
            // Beyan Kurumsal Veriler'deki parametredir. Kurum programın öncelik verdiği gruptaysa
            // boyut 1 ile girer; değilse, beyan yoksa ya da süresi dolduysa hiç girmez
            // (grantRequires false: "eksik veri cezası" da kesilmez), kimsenin skoru düşmez.
            // Programın hedefiyle (sektör, bölge, anahtar kelime) hiç örtüşmeyen kurumda da
            // girmez: öncelik uyan programı öne çıkarır, uymayanı tek başına önerdirmez.
            bool Declares(Guid definitionId)
                => firm.Parameters.TryGetValue(definitionId, out var p) && !p.IsStale && p.Bool == true;
            var fitsTarget = dims.Any(d => d.Value > 0 && d.Dimension
                is GrantMatchDimension.Sector or GrantMatchDimension.Region or GrantMatchDimension.Keyword);
            var inPriorityGroup = fitsTarget
                && ((grant.PrefersFemaleEntrepreneur && Declares(FirmParameterCatalog.FemaleEntrepreneurId))
                    || (grant.PrefersYoungEntrepreneur && Declares(FirmParameterCatalog.YoungEntrepreneurId)));
            Add(GrantMatchDimension.PriorityGroup,
                grantRequires: false,
                firmHasData: inPriorityGroup,
                value: () => 1.0);

            // --- Kurumun tercihleri (Kurumsal Veriler): YALNIZ ARTI PUAN ---
            // Öncelikli proje alanlarından biri programın konusuysa ya da program kurumun başvurmak
            // istediği programlardansa ilgili boyut 1 ile girer; eşleşmezse hiç girmez, kimsenin
            // skoru düşmez. Seçimi olmayan ya da süresi dolan tercih ölçülmez.
            var grantTopics = TopicsOf(grantTags);
            Add(GrantMatchDimension.PriorityTopic,
                grantRequires: false,
                firmHasData: firm.CurrentChoices(FirmParameterCatalog.PriorityTopicsId).Any(t => grantTopics.Contains(Norm(t))),
                value: () => 1.0);
            Add(GrantMatchDimension.DesiredProgram,
                grantRequires: false,
                firmHasData: isDesired,
                value: () => 1.0);

            var totalWeight = dims.Sum(d => d.Weight);
            baseScore = totalWeight <= 0 ? 0 : dims.Sum(d => d.Value * d.Weight) / totalWeight * 100.0;
        }

        var sizeOk = grant.EligibleCompanySizes == 0
                     || firm.Size == null
                     || ((int)firm.Size.Value & grant.EligibleCompanySizes) != 0;

        var penaltyApplied = !sizeOk && w.SizePenaltyEnabled;
        var score = penaltyApplied ? baseScore * 0.3 : baseScore;

        // Kurumun "istemediğim" dediği konu ya da destek türü: program GİZLENMEZ, skoru yarıya
        // iner (kullanıcı kararı 2026-11-30); kart bunu "alan dışı dediniz" notuyla söyler.
        var exclusion = ExclusionOf(firm, grant, grantTags);
        if (exclusion != GrantPreferenceExclusion.None)
        {
            score *= 0.5;
        }

        // Kurumun kendi tepkileri (kullanıcı kararı 2026-12-01): "alan dışı" dediği programa benzeyen
        // programın skoru ¼ düşer, ilgilendiği programa benzeyen +10 alır. Program kendi tepkisinden
        // etkilenmez; aynı programa hem ilgi hem kapatma varsa çelişkili sayılır, ikisi de yok sayılır.
        string? similarOutOfScope = null;
        string? similarLiked = null;
        if (firm.Reactions.Count > 0 && byKind.Count > 0)
        {
            var topics = TopicsOf(grantTags);
            var contradictory = firm.Reactions.GroupBy(r => r.GrantId)
                .Where(g => g.Any(r => r.Liked) && g.Any(r => !r.Liked))
                .Select(g => g.Key)
                .ToHashSet();
            string? FirstSimilar(bool liked) => firm.Reactions
                .Where(r => r.Liked == liked && r.GrantId != grant.Id && !contradictory.Contains(r.GrantId))
                .FirstOrDefault(r => r.Topics.Any(t => topics.Any(own => GrantTopicVocabulary.Matches(own, Norm(t)))))
                ?.GrantName;

            similarOutOfScope = FirstSimilar(liked: false);
            if (similarOutOfScope != null)
            {
                score *= OutOfScopeSimilarityFactor;
            }
            similarLiked = FirstSimilar(liked: true);
            if (similarLiked != null)
            {
                score += LikedSimilarityBonus;
            }
        }

        // Aynı boyuta birden çok katkı düşebilir; kırılımda kendi içlerinde ağırlıklı
        // ortalamaları alınır ki bar 0-100 aralığında tek bir değer göstersin.
        var breakdown = dims
            .GroupBy(d => d.Dimension)
            .Select(g => new GrantScoreDimension(
                g.Key,
                (int)Math.Round(g.Sum(x => x.Value * x.Weight) / g.Sum(x => x.Weight) * 100.0),
                g.First().Weight))
            .OrderBy(d => d.Dimension)
            .ToList();

        return new GrantScoreBreakdown(
            (int)Math.Round(Math.Clamp(score, 0, 100)),
            breakdown,
            penaltyApplied,
            exclusion,
            isDesired,
            similarLiked,
            similarOutOfScope,
            missingFirmData.OrderBy(d => d).ToList());
    }

    /// <summary>"Alan dışı" denen programa benzeyen programın skor çarpanı.</summary>
    public const double OutOfScopeSimilarityFactor = 0.75;

    /// <summary>İlgilenilen programa benzeyen programa eklenen puan.</summary>
    public const int LikedSimilarityBonus = 10;

    /// <summary>
    /// Programın konuları: sektör ve tematik alan etiketleri — Kurumsal Veriler'deki konu sözlüğü
    /// de bunlardan kurulur (bkz. <see cref="FirmParameterOptionsProvider"/>), anahtarlar aynıdır.
    /// </summary>
    private static HashSet<string> TopicsOf(IReadOnlyList<GrantCriteriaTag> tags)
        => tags
            .Where(t => t.Kind is GrantCriteriaKind.Sektor or GrantCriteriaKind.TematikAlan)
            .Select(t => Norm(t.Value))
            .ToHashSet();

    private static GrantPreferenceExclusion ExclusionOf(FirmSignals firm, Grant grant, IReadOnlyList<GrantCriteriaTag> tags)
    {
        var result = GrantPreferenceExclusion.None;

        var excludedTopics = firm.CurrentChoices(FirmParameterCatalog.ExcludedTopicsId);
        if (excludedTopics.Count > 0)
        {
            var topics = TopicsOf(tags);
            if (excludedTopics.Any(t => topics.Contains(Norm(t))))
            {
                result |= GrantPreferenceExclusion.Topic;
            }
        }

        // Geri ödemeli oluş destek türünden ayrı alandır; ikisi de aynı soruda seçilir.
        var excludedSupport = firm.CurrentChoices(FirmParameterCatalog.ExcludedSupportTypesId);
        if ((grant.SupportType != GrantSupportType.Belirtilmemis && excludedSupport.Contains(grant.SupportType.ToString()))
            || (grant.RepaymentType == GrantRepaymentType.GeriOdemeli
                && excludedSupport.Contains(FirmParameterOptionsProvider.RepayableSupportKey)))
        {
            result |= GrantPreferenceExclusion.SupportType;
        }

        return result;
    }

    public bool IsRecommended(
        FirmSignals firm,
        Grant grant,
        IReadOnlyList<GrantCriteriaTag> grantTags,
        GrantMatchWeightSet? weights = null)
        => Score(firm, grant, grantTags, weights) >= grant.MinMatchScore;

    /// <summary>Etiket türünün hangi ağırlık boyutuna düştüğü (4b listesi).</summary>
    private static GrantMatchDimension DimensionOf(GrantCriteriaKind kind) => kind switch
    {
        GrantCriteriaKind.Bolge => GrantMatchDimension.Region,
        GrantCriteriaKind.AnahtarKelime => GrantMatchDimension.Keyword,
        _ => GrantMatchDimension.Sector // Sektor + NaceKodu aynı boyutta
    };

    /// <summary>
    /// Programın uygunluk şartlarını firma sinyalleriyle tek tek karşılaştırır (1b · Canlı Eşleşme).
    /// <see cref="Score"/>'dan BAĞIMSIZDIR: skor benzerlik ölçer, bu metot sert elemeyi ölçer.
    /// Program bir şart tanımlamamışsa o kural sonuca hiç girmez; firmada karşılığı yoksa
    /// <see cref="GrantRuleOutcome.Unknown"/> döner ve firmayı ELEMEZ.
    /// STK'da şirkete özgü şartlar (ölçek, TRL, Ar-Ge personeli, ciro, konsorsiyum) hiç
    /// üretilmez — bkz. <see cref="FirmSignals.Type"/>. Kuruluş yaşı, personel sayısı ve
    /// bölge STK'da da ölçülür (personel, ekip bandının alt sınırından).
    /// </summary>
    /// <param name="grantTags">
    /// Programın etiketleri; yalnız il (<see cref="GrantCriteriaKind.Bolge"/>) etiketleri okunur.
    /// Bölge şartı etiketle tutulduğu için <see cref="Grant"/> tek başına yetmez.
    /// </param>
    /// <param name="today">
    /// Şirket yaşı hesabının referans günü. ARCH-049 gereği IClock burada okunmaz —
    /// çağıran <c>Clock.Now.Date</c> geçirir; metot saf kalır ve DI'sız test edilebilir.
    /// </param>
    /// <param name="parameterCriteria">
    /// Host'un programa eklediği parametre ölçütleri. 🔴 null verilirse parametreye bağlı HİÇBİR
    /// şart (eş finansman dahil) değerlendirilmez: bu, kurumun parametre değerlerini taşımayan
    /// çağıranlar içindir (ziyaretçi testi, aday kaydı, kaydedilmemiş form önizlemesi) — onlarda
    /// kapasite hiç sorulmadığı için her program "ölçülemez" görünürdü. Kurum sinyalleri
    /// <see cref="FirmSignalsBuilder"/> ile kurulduysa boş da olsa bir liste geçirilir.
    /// </param>
    public GrantEligibilityResult Evaluate(
        FirmSignals firm,
        Grant grant,
        IReadOnlyList<GrantCriteriaTag> grantTags,
        DateTime today,
        IReadOnlyList<GrantParameterCriterion>? parameterCriteria = null)
    {
        var rules = new List<GrantRuleResult>();
        var companyOnly = !firm.Type.IsNgo();

        if (companyOnly && grant.EligibleCompanySizes != 0)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.CompanySize,
                firm.Size == null
                    ? GrantRuleOutcome.Unknown
                    : ((int)firm.Size.Value & grant.EligibleCompanySizes) != 0
                        ? GrantRuleOutcome.Passed
                        : GrantRuleOutcome.Failed));
        }

        if (grant.MinCompanyAgeYears.HasValue || grant.MaxCompanyAgeYears.HasValue)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.CompanyAge,
                firm.FoundedOn == null
                    ? GrantRuleOutcome.Unknown
                    : InRange(CompanyAgeInYears(firm.FoundedOn.Value, today), grant.MinCompanyAgeYears, grant.MaxCompanyAgeYears)));
        }

        if (companyOnly && (grant.MinTrl.HasValue || grant.MaxTrl.HasValue))
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.Trl,
                firm.Trl == null
                    ? GrantRuleOutcome.Unknown
                    : InRange(firm.Trl.Value, grant.MinTrl, grant.MaxTrl)));
        }

        if (grant.MinStaffCount.HasValue)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.StaffCount,
                firm.StaffCount == null
                    ? GrantRuleOutcome.Unknown
                    : InRange(firm.StaffCount.Value, grant.MinStaffCount, null)));
        }

        if (companyOnly && grant.MinRdStaffCount.HasValue)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.RdStaffCount,
                firm.RdStaffCount == null
                    ? GrantRuleOutcome.Unknown
                    : InRange(firm.RdStaffCount.Value, grant.MinRdStaffCount, null)));
        }

        if (companyOnly && (grant.MinRevenue.HasValue || grant.MaxRevenue.HasValue))
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.Revenue,
                firm.AnnualRevenue == null
                    ? GrantRuleOutcome.Unknown
                    : ((grant.MinRevenue.HasValue && firm.AnnualRevenue.Value < grant.MinRevenue.Value)
                       || (grant.MaxRevenue.HasValue && firm.AnnualRevenue.Value > grant.MaxRevenue.Value))
                        ? GrantRuleOutcome.Failed
                        : GrantRuleOutcome.Passed));
        }

        // Türk kurumu yalnız ortak olarak katılabiliyorsa konsorsiyum şartı gibi ölçülür.
        if (companyOnly && (grant.RequiresConsortium || grant.TurkeyParticipation == GrantTurkeyParticipation.YalnizOrtak))
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.Consortium,
                firm.HasConsortiumPartner == null
                    ? GrantRuleOutcome.Unknown
                    : firm.HasConsortiumPartner.Value
                        ? GrantRuleOutcome.Passed
                        : GrantRuleOutcome.Failed));
        }

        // Yalnız TANINAN iller sayılır: "Türkiye geneli" gibi eski serbest bölge metni
        // programa şart koydurmaz, firmada da veri sayılmaz.
        var grantProvinces = Provinces(grantTags.Select(t => (t.Kind, t.Value)));
        if (grantProvinces.Count > 0)
        {
            // "Bu illerde yerleşik" şartında kurumun kayıtlı merkez ili belirleyicidir; girilmemişse
            // faaliyet illerine bakılır (kapsam alanından önceki davranış).
            var headquarters = grant.GeographicScope == GrantGeographicScope.IllerdeYerlesik
                && firm.Parameters.TryGetValue(FirmParameterCatalog.HeadquartersProvinceId, out var hq) && !hq.IsStale
                    ? TurkeyProvinces.Find(hq.Text ?? hq.Choices.FirstOrDefault())?.Name
                    : null;
            var firmProvinces = headquarters != null
                ? new HashSet<string> { headquarters }
                : Provinces(firm.Tags.Select(t => (t.Kind, t.Value)));
            rules.Add(new GrantRuleResult(GrantEligibilityRule.Region,
                firmProvinces.Count == 0
                    ? GrantRuleOutcome.Unknown
                    : firmProvinces.Overlaps(grantProvinces)
                        ? GrantRuleOutcome.Passed
                        : GrantRuleOutcome.Failed));
        }
        else if (grant.GeographicScope.NeedsProvinces())
        {
            // Program "belirli iller" diyor ama iller girilmemiş: bilinmeyen uygun sayılmaz.
            rules.Add(new GrantRuleResult(GrantEligibilityRule.Region, GrantRuleOutcome.Unknown));
        }

        // Türkiye programa katılmıyor ya da Türk kurumu fon alamıyor: her kurum elenir.
        if (grant.TurkeyParticipation is GrantTurkeyParticipation.UygunDegil or GrantTurkeyParticipation.FonAlamaz)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.CountryParticipation, GrantRuleOutcome.Failed));
        }

        // Kurum türü: yalnız şirkete açık bir program derneğe önerilmesin. Platforma kapalı
        // program (yalnız birey/okul/kamu başvurur) her kurumu eler.
        if (grant.ClosedToPlatformApplicants || grant.EligibleApplicantTypes != 0)
        {
            rules.Add(new GrantRuleResult(GrantEligibilityRule.OrganizationType,
                grant.ClosedToPlatformApplicants
                    ? GrantRuleOutcome.Failed
                    : !firm.IsTypeKnown
                        ? GrantRuleOutcome.Unknown
                        : firm.Type.IsAllowedBy(grant.EligibleApplicantTypes)
                            ? GrantRuleOutcome.Passed
                            : GrantRuleOutcome.Failed));
        }

        return new GrantEligibilityResult(
            rules,
            parameterCriteria == null ? null : EvaluateParameters(firm, grant, parameterCriteria));
    }

    /// <summary>
    /// Kurumun elle girdiği parametrelere bağlı şartlar. Değer yoksa ya da süresi dolmuşsa şart
    /// Unknown döner (kurum ELENMEZ, "Koşullu" olur) — bilinmeyen kapasite sıfır sayılmaz.
    /// </summary>
    private static List<GrantParameterRuleResult> EvaluateParameters(
        FirmSignals firm,
        Grant grant,
        IReadOnlyList<GrantParameterCriterion> criteria)
    {
        var results = new List<GrantParameterRuleResult>();

        // Eş finansman: destek oranı %100'ün altındaysa kalan pay kurumdan beklenir. Kapasite
        // bilinmiyorsa ölçülemez; "ayıramam" (0) diyen kurum elenir; sıfırdan büyük her tutar geçer.
        // Tutar programın bütçesiyle KARŞILAŞTIRILMAZ: proje bütçesi başvurudan önce bilinmez.
        if (grant.SupportRatePercent is < 100)
        {
            firm.Parameters.TryGetValue(FirmParameterCatalog.CofinancingCapacityId, out var capacity);
            var outcome = capacity == null || capacity.IsStale || capacity.Number == null
                ? GrantRuleOutcome.Unknown
                : capacity.Number > 0 ? GrantRuleOutcome.Passed : GrantRuleOutcome.Failed;
            results.Add(new GrantParameterRuleResult(FirmParameterCatalog.CofinancingCapacityId, outcome, true, null));
        }

        foreach (var criterion in criteria)
        {
            firm.Parameters.TryGetValue(criterion.DefinitionId, out var value);
            results.Add(new GrantParameterRuleResult(
                criterion.DefinitionId, criterion.Evaluate(value), criterion.IsEliminating, criterion));
        }

        return results;
    }

    private static HashSet<string> Provinces(IEnumerable<(GrantCriteriaKind Kind, string Value)> tags)
        => tags
            .Where(t => t.Kind == GrantCriteriaKind.Bolge)
            .Select(t => TurkeyProvinces.Find(t.Value)?.Name)
            .Where(name => name != null)
            .Select(name => name!)
            .ToHashSet();

    /// <summary>Kuruluş tarihinden bugüne TAM yıl. Doğum günü hesabı — 364 gün 0 yıl sayılır.</summary>
    private static int CompanyAgeInYears(DateTime foundedOn, DateTime today)
    {
        today = today.Date;
        var years = today.Year - foundedOn.Year;
        if (foundedOn.Date > today.AddYears(-years))
        {
            years--;
        }
        return years < 0 ? 0 : years;
    }

    private static GrantRuleOutcome InRange(int value, int? min, int? max)
        => (min.HasValue && value < min.Value) || (max.HasValue && value > max.Value)
            ? GrantRuleOutcome.Failed
            : GrantRuleOutcome.Passed;

    private static string Norm(string s) => GrantTopicVocabulary.Fold(s);
}
