using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Kayıt listesinden hesaplanan sinyaller: hesap doğru, katalog tutarlı (yazım hatası sessizce
/// hep 0 saydırırdı) ve programın şartı ölçülemiyorsa fayda kaynak listeye yazılır.
/// </summary>
public class FirmParameterDerivation_Tests
{
    private static readonly IReadOnlyList<FirmParameterDefinition> Catalog = FirmParameterCatalog.Build();

    private static FirmParameterDerivation Derivation(string code)
        => FirmParameterCatalog.Derivations.Single(d => d.DefinitionId == Catalog.Single(c => c.Code == code).Id);

    private static IReadOnlyDictionary<string, string?> Row(params (string Key, string? Value)[] cells)
        => cells.ToDictionary(c => c.Key, c => c.Value);

    [Fact]
    public void Sayim_secenege_gore_yapilir_eslesen_yoksa_bilinen_sifirdir()
    {
        var partners = new[]
        {
            Row(("scope", "Yurt içi"), ("organization_type", "Üniversite")),
            Row(("scope", "AB ülkesi"), ("organization_type", "Araştırma merkezi")),
            Row(("scope", "AB dışı ülke"), ("organization_type", null))
        };

        Derivation("international_partner_count").Compute(partners).ShouldBe(2m);
        Derivation("eu_partner_count").Compute(partners).ShouldBe(1m);
        Derivation("academic_partner_count").Compute(partners).ShouldBe(2m);
        Derivation("international_partner_count").Compute(new[] { Row(("scope", "Yurt içi")) })
            .ShouldBe(0m, "liste dolu ama yurt dışı ortak yok: bilinen sıfır");
    }

    [Fact]
    public void Butce_en_buyugu_ve_ortalamasi_bos_hucreyi_saymaz_hic_tutar_yoksa_bilinmiyor()
    {
        var projects = new[]
        {
            Row(("budget", "1200000"), ("status", "Tamamlandı"), ("role", "Yürütücü")),
            Row(("budget", "800000.5"), ("status", "Sürüyor"), ("role", "Ortak")),
            Row(("budget", null), ("status", "Tamamlandı"), ("role", "Yürütücü"))
        };

        Derivation("max_supported_project_budget").Compute(projects).ShouldBe(1200000m);
        Derivation("average_supported_project_budget").Compute(projects).ShouldBe(1000000.25m);
        Derivation("completed_supported_project_count").Compute(projects).ShouldBe(2m);
        Derivation("lead_supported_project_count").Compute(projects).ShouldBe(2m);
        Derivation("max_supported_project_budget").Compute(new[] { Row(("budget", null)) })
            .ShouldBeNull("bütçe girilmemişse en büyük bütçe bilinmiyor");
    }

    [Fact]
    public void Hesaplanan_sinyal_katalogda_kaynak_listesiyle_tutarlidir()
    {
        var byId = Catalog.ToDictionary(d => d.Id);
        FirmParameterCatalog.Derivations.Select(d => d.DefinitionId).ShouldBeUnique();

        foreach (var derivation in FirmParameterCatalog.Derivations)
        {
            var derived = byId[derivation.DefinitionId];
            var source = byId[derivation.SourceId];

            derived.AllowedSources.ShouldBe(FirmParameterSource.Hesaplama, derived.Code + ": kurum girmez");
            derived.DataType.ShouldBeOneOf(FirmParameterDataType.Number, FirmParameterDataType.Money);
            derived.IsActive.ShouldBeTrue(derived.Code);
            derived.ValidityMonths.ShouldBe(source.ValidityMonths, derived.Code + ": güncellik kaynak listeden gelir");

            source.DataType.ShouldBe(FirmParameterDataType.RecordList);
            var column = source.GetColumns().SingleOrDefault(c => c.Key == derivation.Column);
            column.ShouldNotBeNull($"{derived.Code}: '{derivation.Column}' sütunu {source.Code} listesinde yok");
            if (derivation.Kind == FirmParameterDerivationKind.CountMatching)
            {
                derivation.Matches.ShouldNotBeEmpty(derived.Code);
                derivation.Matches!.ShouldAllBe(m => column!.Options!.Contains(m), derived.Code + ": seçenek adı listede olmalı");
            }
            else
            {
                column!.Type.ShouldBeOneOf(FirmParameterColumnType.Number, FirmParameterColumnType.Money);
            }
        }
    }

    [Fact]
    public void Hesaplanan_sinyale_konan_sart_olculemiyorsa_fayda_kaynak_listeye_yazilir()
    {
        var grant = new Grant(Guid.NewGuid(), "Ufuk Avrupa", "AB", 0m, 0);
        var partnerCount = Catalog.Single(d => d.Code == "international_partner_count");
        var criterion = new GrantParameterCriterion(Guid.NewGuid(), grant.Id, partnerCount, GrantParameterOperator.EnAz, 1, null, null, true);
        var call = new FirmDataOpenCall(grant, new List<GrantCriteriaTag>(), new[] { criterion });

        var gaps = new FirmDataGapCalculator(new GrantMatchManager())
            .Calculate(Catalog, new Dictionary<Guid, FirmParameterValue>(), null, new FirmSignals(), new[] { call }, new DateTime(2026, 11, 30));

        gaps.Single(g => g.Definition.Code == "partnership_records").UnlockCount.ShouldBe(1);
        gaps.ShouldNotContain(g => g.Definition.Code == "international_partner_count", "hesaplanan sinyal kullanıcıdan istenmez");
    }
}
