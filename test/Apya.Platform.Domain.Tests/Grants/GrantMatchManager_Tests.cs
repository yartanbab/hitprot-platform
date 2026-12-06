using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;
using Apya.Platform.Grants;
using Apya.Platform.Projects;

namespace Apya.Platform.Tests.Domain.Grants;

public class GrantMatchManager_Tests
{
    private readonly GrantMatchManager _m = new();

    private static Grant Grant(int sizes, double minScore, decimal maxAmount = 1000000m) =>
        new Grant(Guid.NewGuid(), "P", "K", maxAmount, minScore) { EligibleCompanySizes = sizes };

    private static List<GrantCriteriaTag> Tags(params (GrantCriteriaKind, string)[] xs)
    {
        var gid = Guid.NewGuid();
        return xs.Select(x => new GrantCriteriaTag(Guid.NewGuid(), gid, x.Item1, x.Item2)).ToList();
    }

    private static FirmSignals Firm(
        CompanySize? size,
        params (GrantCriteriaKind, string)[] xs) => Firm(size, null, null, xs);

    private static FirmSignals Firm(
        CompanySize? size,
        decimal? typicalProjectBudget,
        ProjectCategory? dominantCategory,
        params (GrantCriteriaKind, string)[] xs) =>
        new FirmSignals
        {
            Size = size,
            Tags = xs.Select(x => new FirmSignalTag(x.Item1, x.Item2)).ToList(),
            TypicalProjectBudget = typicalProjectBudget,
            DominantCategory = dominantCategory
        };

    [Fact]
    public void Full_Overlap_Scores_100_When_Size_Ok()
    {
        var grant = Grant((int)CompanySize.Kucuk, 50);
        var gt = Tags((GrantCriteriaKind.Sektor, "yazılım"));
        var firm = Firm(CompanySize.Kucuk, (GrantCriteriaKind.Sektor, "Yazılım")); // case-insensitive
        _m.Score(firm, grant, gt).ShouldBe(100);
    }

    [Fact]
    public void No_Grant_Tags_Scores_Zero()
    {
        _m.Score(Firm(CompanySize.Kucuk), Grant(0, 0), new List<GrantCriteriaTag>()).ShouldBe(0);
    }

    [Fact]
    public void Partial_Overlap_Averaged_Across_Kinds()
    {
        var grant = Grant(0, 0);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.Sektor, "b"),
                      (GrantCriteriaKind.Bolge, "ankara"));
        // sektör 1/2 = .5, bölge 1/1 = 1 → ort .75 → 75
        var firm = Firm(null, (GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.Bolge, "Ankara"));
        _m.Score(firm, grant, gt).ShouldBe(75);
    }

    [Fact]
    public void Size_Mismatch_Applies_Penalty()
    {
        var grant = Grant((int)CompanySize.Buyuk, 0);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        var firm = Firm(CompanySize.Mikro, (GrantCriteriaKind.Sektor, "a")); // base 100, size uyumsuz → 30
        _m.Score(firm, grant, gt).ShouldBe(30);
    }

    [Fact]
    public void IsRecommended_Uses_MinMatchScore()
    {
        var grant = Grant(0, 80);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.Sektor, "b"));
        var firm = Firm(null, (GrantCriteriaKind.Sektor, "a")); // 50 < 80
        _m.IsRecommended(firm, grant, gt).ShouldBeFalse();
    }

    [Fact]
    public void No_Project_History_Skips_B2_Dimensions_Same_As_B1()
    {
        // TypicalProjectBudget/DominantCategory null → B1 davranışıyla birebir aynı.
        var grant = Grant((int)CompanySize.Kucuk, 50);
        var gt = Tags((GrantCriteriaKind.Sektor, "yazılım"));
        var firm = Firm(CompanySize.Kucuk, null, null, (GrantCriteriaKind.Sektor, "Yazılım"));
        _m.Score(firm, grant, gt).ShouldBe(100);
    }

    [Fact]
    public void Budget_Fit_Full_When_Typical_Budget_Under_MaxAmount()
    {
        var grant = Grant(0, 0, maxAmount: 100000m);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        // sektör 1/1=1.0, bütçe-uyumu 1.0 (50000 <= 100000) → ort 1.0 → 100
        var firm = Firm(null, 50000m, null, (GrantCriteriaKind.Sektor, "a"));
        _m.Score(firm, grant, gt).ShouldBe(100);
    }

    [Fact]
    public void Doviz_tavaninda_butce_boyutu_atlanir()
    {
        // TL olsaydı 50000/100000 → bütçe uyumu .5 → 75. EUR tavanı TL bütçeyle kıyaslanmaz: boyut atlanır.
        var grant = Grant(0, 0, maxAmount: 50000m);
        grant.Currency = GrantCurrencies.Eur;
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        var firm = Firm(null, 100000m, null, (GrantCriteriaKind.Sektor, "a"));
        _m.Score(firm, grant, gt).ShouldBe(100);
    }

    [Fact]
    public void Budget_Fit_Partial_When_Typical_Budget_Exceeds_MaxAmount()
    {
        var grant = Grant(0, 0, maxAmount: 50000m);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        // sektör 1.0, bütçe-uyumu 50000/100000=0.5 → ort .75 → 75
        var firm = Firm(null, 100000m, null, (GrantCriteriaKind.Sektor, "a"));
        _m.Score(firm, grant, gt).ShouldBe(75);
    }

    [Fact]
    public void Category_Fit_Full_For_GrantProject_Dominant()
    {
        var grant = Grant(0, 0);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        // sektör 1.0, kategori-uyumu 1.0 (GrantProject) → ort 1.0 → 100
        var firm = Firm(null, null, ProjectCategory.GrantProject, (GrantCriteriaKind.Sektor, "a"));
        _m.Score(firm, grant, gt).ShouldBe(100);
    }

    [Fact]
    public void Category_Fit_Half_For_Non_Grant_Dominant()
    {
        var grant = Grant(0, 0);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"));
        // sektör 1.0, kategori-uyumu 0.5 (Other) → ort .75 → 75
        var firm = Firm(null, null, ProjectCategory.Other, (GrantCriteriaKind.Sektor, "a"));
        _m.Score(firm, grant, gt).ShouldBe(75);
    }

    // ---------- Öncelikli grup (kadın / genç girişimci): yalnız artı puan ----------

    /// <summary>İki sektör isteyen program; kurum birini tutturur → taban skor 50.</summary>
    private static (Grant Grant, List<GrantCriteriaTag> Tags) PriorityProgram(bool female = false, bool young = false)
    {
        var grant = Grant(0, 40);
        grant.PrefersFemaleEntrepreneur = female;
        grant.PrefersYoungEntrepreneur = young;
        return (grant, Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.Sektor, "b")));
    }

    private static FirmSignals Declaring(bool? female = null, bool? young = null, bool stale = false, string sector = "a")
    {
        var parameters = new Dictionary<Guid, FirmSignalParameter>();
        if (female.HasValue)
        {
            parameters[FirmParameterCatalog.FemaleEntrepreneurId] =
                new FirmSignalParameter(null, null, female, Array.Empty<string>(), stale);
        }
        if (young.HasValue)
        {
            parameters[FirmParameterCatalog.YoungEntrepreneurId] =
                new FirmSignalParameter(null, null, young, Array.Empty<string>(), stale);
        }
        var firm = Firm(null, (GrantCriteriaKind.Sektor, sector));
        firm.Parameters = parameters;
        return firm;
    }

    [Fact]
    public void Oncelikli_Gruptaki_Kurumun_Skoru_Yukselir()
    {
        var (grant, tags) = PriorityProgram(female: true);

        var result = _m.Explain(Declaring(female: true), grant, tags);

        result.Total.ShouldBe(75); // sektör .5 + öncelik 1 → ort .75
        result.Dimensions.Single(d => d.Dimension == GrantMatchDimension.PriorityGroup).Value.ShouldBe(100);
    }

    [Fact]
    public void Genc_Girisimci_Beyani_Genc_Onceligini_Karsilar_Kadin_Beyani_Karsilamaz()
    {
        var (grant, tags) = PriorityProgram(young: true);

        _m.Score(Declaring(young: true), grant, tags).ShouldBe(75);
        _m.Score(Declaring(female: true), grant, tags).ShouldBe(50);
    }

    /// <summary>Öncelik eleyici değil: "hayır" diyen ya da beyan etmeyen kurumun skoru değişmez.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public void Grup_Disindaki_Kurumun_Skoru_Dusmez(bool? declared)
    {
        var (grant, tags) = PriorityProgram(female: true);

        var result = _m.Explain(Declaring(female: declared), grant, tags);

        result.Total.ShouldBe(50);
        result.Dimensions.ShouldNotContain(d => d.Dimension == GrantMatchDimension.PriorityGroup);
    }

    [Fact]
    public void Beyan_Yoksa_Eksik_Veri_Cezasi_Da_Kesilmez()
    {
        var (grant, tags) = PriorityProgram(female: true);
        var weights = new GrantMatchWeightSet { SkipMissingDimensions = false };
        var (noPriority, sameTags) = PriorityProgram();

        // Ceza açıkken bütçe boyutu tabanı düşürür; öncelik boyutu buna bir şey eklememeli.
        _m.Score(Declaring(), grant, tags, weights).ShouldBe(_m.Score(Declaring(), noPriority, sameTags, weights));
    }

    [Fact]
    public void Program_Oncelik_Vermiyorsa_Beyan_Puan_Getirmez()
    {
        var (grant, tags) = PriorityProgram();

        _m.Score(Declaring(female: true, young: true), grant, tags).ShouldBe(50);
    }

    [Fact]
    public void Suresi_Dolan_Beyan_Sayilmaz()
    {
        var (grant, tags) = PriorityProgram(young: true);

        _m.Score(Declaring(young: true, stale: true), grant, tags).ShouldBe(50);
    }

    /// <summary>Hedefle hiç örtüşmeyen kurumu öncelik tek başına eşiğin üstüne çıkarmaz.</summary>
    [Fact]
    public void Hedefle_Ortusmeyen_Kurumu_Oncelik_Onerdirmez()
    {
        var (grant, tags) = PriorityProgram(female: true);
        var firm = Declaring(female: true, sector: "z");

        _m.Score(firm, grant, tags).ShouldBe(0);
        _m.IsRecommended(firm, grant, tags).ShouldBeFalse();
    }

    [Fact]
    public void Agirligi_Sifir_Olan_Oncelik_Boyutu_Skora_Girmez()
    {
        var (grant, tags) = PriorityProgram(female: true);
        var weights = new GrantMatchWeightSet { [GrantMatchDimension.PriorityGroup] = 0 };

        _m.Score(Declaring(female: true), grant, tags, weights).ShouldBe(50);
    }

    // --- Kurumun tercihleri (Kurumsal Veriler · 49–52). Taban: sektör a/b, kurum a → 50. ---

    private static FirmSignals Preferring(Guid definitionId, string[] choices, bool stale = false)
    {
        var firm = Firm(null, (GrantCriteriaKind.Sektor, "a"));
        firm.Parameters = new Dictionary<Guid, FirmSignalParameter>
        {
            [definitionId] = new FirmSignalParameter(null, null, null, choices, stale)
        };
        return firm;
    }

    [Fact]
    public void Oncelikli_alan_programin_konusuysa_arti_puan_girer()
    {
        var (grant, tags) = PriorityProgram();

        var result = _m.Explain(Preferring(FirmParameterCatalog.PriorityTopicsId, new[] { "B" }), grant, tags);

        result.Total.ShouldBe(75); // sektör .5 + öncelikli alan 1 → .75; büyük/küçük harf fark etmez
        result.Dimensions.Single(d => d.Dimension == GrantMatchDimension.PriorityTopic).Value.ShouldBe(100);
    }

    [Fact]
    public void Oncelikli_alan_tematik_alan_anahtariyla_da_eslesir()
    {
        var grant = Grant(0, 40);
        var tags = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.TematikAlan, nameof(GrantThematicArea.Cevre)));

        _m.Explain(Preferring(FirmParameterCatalog.PriorityTopicsId, new[] { nameof(GrantThematicArea.Cevre) }), grant, tags)
            .Dimensions.ShouldContain(d => d.Dimension == GrantMatchDimension.PriorityTopic);
    }

    /// <summary>Artı puan eleyici değil: eşleşmeyen ya da süresi dolan tercih kimsenin skorunu düşürmez.</summary>
    [Fact]
    public void Eslesmeyen_ya_da_suresi_dolan_oncelikli_alan_skoru_degistirmez()
    {
        var (grant, tags) = PriorityProgram();

        _m.Score(Preferring(FirmParameterCatalog.PriorityTopicsId, new[] { "z" }), grant, tags).ShouldBe(50);
        _m.Score(Preferring(FirmParameterCatalog.PriorityTopicsId, new[] { "b" }, stale: true), grant, tags).ShouldBe(50);
    }

    [Fact]
    public void Istenen_program_arti_puan_alir_ve_isaretlenir()
    {
        var (grant, tags) = PriorityProgram();

        var desired = _m.Explain(Preferring(FirmParameterCatalog.DesiredProgramsId, new[] { grant.Id.ToString() }), grant, tags);
        desired.Total.ShouldBe(75);
        desired.IsDesiredProgram.ShouldBeTrue();

        var other = _m.Explain(Preferring(FirmParameterCatalog.DesiredProgramsId, new[] { Guid.NewGuid().ToString() }), grant, tags);
        other.Total.ShouldBe(50);
        other.IsDesiredProgram.ShouldBeFalse();
    }

    [Fact]
    public void Agirligi_sifir_olan_istenen_program_puan_getirmez_rozeti_kalir()
    {
        var (grant, tags) = PriorityProgram();
        var weights = new GrantMatchWeightSet { [GrantMatchDimension.DesiredProgram] = 0 };

        var result = _m.Explain(Preferring(FirmParameterCatalog.DesiredProgramsId, new[] { grant.Id.ToString() }), grant, tags, weights);

        result.Total.ShouldBe(50);
        result.IsDesiredProgram.ShouldBeTrue("ağırlık yalnız puanı kapatır; kurumun tercihi yine görünür");
    }

    [Fact]
    public void Istenmeyen_konudaki_program_gizlenmez_skoru_yariya_iner()
    {
        var (grant, tags) = PriorityProgram();

        var result = _m.Explain(Preferring(FirmParameterCatalog.ExcludedTopicsId, new[] { "b" }), grant, tags);

        result.Total.ShouldBe(25);
        result.Exclusion.ShouldBe(GrantPreferenceExclusion.Topic);
        _m.Score(Preferring(FirmParameterCatalog.ExcludedTopicsId, new[] { "b" }, stale: true), grant, tags).ShouldBe(50);
    }

    [Theory]
    [InlineData(GrantSupportType.FaizsizKredi, GrantRepaymentType.GeriOdemesiz, "FaizsizKredi", true)]
    [InlineData(GrantSupportType.NakdiHibe, GrantRepaymentType.GeriOdemeli, FirmParameterOptionsProvider.RepayableSupportKey, true)]
    [InlineData(GrantSupportType.NakdiHibe, GrantRepaymentType.GeriOdemesiz, FirmParameterOptionsProvider.RepayableSupportKey, false)]
    [InlineData(GrantSupportType.Belirtilmemis, GrantRepaymentType.GeriOdemesiz, "Belirtilmemis", false)]
    public void Istenmeyen_destek_turu_skoru_yariya_indirir(
        GrantSupportType support, GrantRepaymentType repayment, string excluded, bool halved)
    {
        var (grant, tags) = PriorityProgram();
        grant.SupportType = support;
        grant.RepaymentType = repayment;

        var result = _m.Explain(Preferring(FirmParameterCatalog.ExcludedSupportTypesId, new[] { excluded }), grant, tags);

        result.Total.ShouldBe(halved ? 25 : 50);
        result.Exclusion.ShouldBe(halved ? GrantPreferenceExclusion.SupportType : GrantPreferenceExclusion.None);
    }

    // ---------- Konu sözlüğü (2026-12-01): tematik alan köprüsü, Türkçe katlama, kelime içerme ----------

    private static FirmSignals Ngo(params (GrantCriteriaKind, string)[] xs)
    {
        var firm = Firm(null, xs);
        firm.Type = OrganizationType.Dernek;
        return firm;
    }

    [Fact]
    public void Stk_tematik_alani_programin_sektor_etiketiyle_eslesir()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "gençlik"));
        var firm = Ngo((GrantCriteriaKind.TematikAlan, nameof(GrantThematicArea.GenclikCocuk)));

        _m.Score(firm, Grant(0, 0), gt).ShouldBe(100);
    }

    [Fact]
    public void Stk_sivil_toplum_hedefli_programla_kendiliginden_eslesir_sirket_eslesmez()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "sivil toplum"), (GrantCriteriaKind.Sektor, "imalat"));

        _m.Score(Ngo(), Grant(0, 0), gt).ShouldBe(50);
        _m.Score(Firm(null), Grant(0, 0), gt).ShouldBe(0);
    }

    [Fact]
    public void Turkce_buyuk_harf_ve_aksan_farki_eslesmeyi_bozmaz()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "YAZILIM"), (GrantCriteriaKind.Sektor, "çevre"));
        var firm = Firm(null, (GrantCriteriaKind.Sektor, "yazılım"), (GrantCriteriaKind.Sektor, "CEVRE"));

        _m.Score(firm, Grant(0, 0), gt).ShouldBe(100);
    }

    [Fact]
    public void Kelime_icerme_eslesmedir_kisa_parca_eslesmez()
    {
        var firm = Firm(null, (GrantCriteriaKind.Sektor, "sosyal girişimcilik"), (GrantCriteriaKind.Sektor, "ar"));

        _m.Score(firm, Grant(0, 0), Tags((GrantCriteriaKind.Sektor, "girişimcilik"))).ShouldBe(100);
        _m.Score(firm, Grant(0, 0), Tags((GrantCriteriaKind.Sektor, "ar-ge"))).ShouldBe(0);
    }

    [Fact]
    public void Tutmayan_anahtar_kelime_skoru_dusurmez_tutan_arti_puan_olur()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "dijital dönüşüm"));

        var miss = _m.Explain(Firm(null, (GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "turizm")), Grant(0, 0), gt);
        miss.Total.ShouldBe(100);
        miss.Dimensions.ShouldNotContain(d => d.Dimension == GrantMatchDimension.Keyword);

        _m.Score(Firm(null, (GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "Dijital Dönüşüm")), Grant(0, 0), gt)
            .ShouldBe(100);
    }

    // --- Kurumun tepkileri: benzer programın skoru oynar ---

    private static FirmSignals WithReactions(FirmSignals firm, params FirmReaction[] reactions)
    {
        firm.Reactions = reactions;
        return firm;
    }

    [Fact]
    public void Ilgilenilen_programa_benzeyen_program_on_puan_alir()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "kültür"), (GrantCriteriaKind.Sektor, "turizm"));
        var firm = WithReactions(Firm(null, (GrantCriteriaKind.Sektor, "kültür")),
            new FirmReaction(true, Guid.NewGuid(), "Sanat Fonu", new[] { "Kültür ve Sanat" }));

        var result = _m.Explain(firm, Grant(0, 0), gt);

        result.Total.ShouldBe(60); // 50 + 10
        result.SimilarLikedProgram.ShouldBe("Sanat Fonu");
        result.SimilarOutOfScopeProgram.ShouldBeNull();
    }

    [Fact]
    public void Alan_disi_denen_programa_benzeyen_programin_skoru_ceyrek_duser()
    {
        var gt = Tags((GrantCriteriaKind.Sektor, "kültür"));
        var firm = WithReactions(Firm(null, (GrantCriteriaKind.Sektor, "kültür")),
            new FirmReaction(false, Guid.NewGuid(), "Kültür Programı", new[] { "KÜLTÜR" }));

        var result = _m.Explain(firm, Grant(0, 0), gt);

        result.Total.ShouldBe(75);
        result.SimilarOutOfScopeProgram.ShouldBe("Kültür Programı");
    }

    [Fact]
    public void Benzemeyen_kendi_ve_celiskili_tepki_skoru_degistirmez()
    {
        var grant = Grant(0, 0);
        var gt = Tags((GrantCriteriaKind.Sektor, "kültür"));
        var other = Guid.NewGuid();
        var firm = WithReactions(Firm(null, (GrantCriteriaKind.Sektor, "kültür")),
            new FirmReaction(false, Guid.NewGuid(), "Sağlık", new[] { "sağlık" }),      // benzemiyor
            new FirmReaction(false, grant.Id, "Kendisi", new[] { "kültür" }),           // programın kendisi
            new FirmReaction(true, other, "Çelişkili", new[] { "kültür" }),
            new FirmReaction(false, other, "Çelişkili", new[] { "kültür" }));

        var result = _m.Explain(firm, grant, gt);

        result.Total.ShouldBe(100);
        result.SimilarLikedProgram.ShouldBeNull();
        result.SimilarOutOfScopeProgram.ShouldBeNull();
    }

    /// <summary>
    /// Az ölçüt programın az bilgi tanımlamasından geliyorsa kurumun eksiği yoktur (2026-12-05: dolu profilli
    /// derneğe "bilginiz yok" deniyordu). Tutmayan anahtar kelime de eksik veri sayılmaz.
    /// </summary>
    [Fact]
    public void Program_Az_Olcut_Tanimliyorsa_Kurumun_Eksigi_Yok()
    {
        var grant = Grant(0, 0, maxAmount: 0m);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "taban örgütleri"));
        var firm = Firm(null, null, ProjectCategory.GrantProject,
            (GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "stk"));

        var result = _m.Explain(firm, grant, gt);

        result.Dimensions.Count.ShouldBe(2);
        result.MissingFirmData.ShouldBeEmpty();
    }

    [Fact]
    public void Programin_Baktigi_Ama_Kurumda_Olmayan_Veri_Eksik_Sayilir()
    {
        var grant = Grant(0, 0, maxAmount: 100000m);
        var gt = Tags((GrantCriteriaKind.Sektor, "a"), (GrantCriteriaKind.AnahtarKelime, "taban örgütleri"));
        var firm = Firm(null, null, null, (GrantCriteriaKind.Sektor, "a"));

        var result = _m.Explain(firm, grant, gt);

        result.MissingFirmData.ShouldBe(new[] { GrantMatchDimension.ProjectHistory, GrantMatchDimension.Keyword });
    }
}
