using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Apya.Platform.Grants;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Öneri modeli verisinin anonimleştirme kuralları (kullanıcı kararı 2026-11-30): sayı aralığa, kuruluş tarihi
/// yaş aralığına, kurum kimliği anahtarlı takma kimliğe çevrilir; tipi bilinmeyen parametre yazılmaz.
/// </summary>
public class GrantTrainingAnonymizer_Tests
{
    [Theory]
    [InlineData(0, "0-100K")]
    [InlineData(99_999.99, "0-100K")]
    [InlineData(100_000, "100K-500K")]
    [InlineData(12_000_000, "10M-50M")]
    [InlineData(750_000_000, "500M+")]
    public void Tutar_ust_siniri_haric_araliga_cevrilir(decimal value, string band)
        => GrantTrainingAnonymizer.MoneyBand(value).ShouldBe(band);

    [Theory]
    [InlineData(0, "0")]
    [InlineData(1, "1")]
    [InlineData(4, "2-4")]
    [InlineData(49, "10-49")]
    [InlineData(250, "250+")]
    public void Sayi_KOBI_bantlarina_cevrilir(decimal value, string band)
        => GrantTrainingAnonymizer.CountBand(value).ShouldBe(band);

    [Fact]
    public void Takma_kimlik_ayni_anahtarla_tutarli_baska_anahtarla_farklidir()
    {
        var tenantId = Guid.NewGuid();
        var key = new byte[32];
        var other = new byte[32];
        other[0] = 1;

        var pseudonym = GrantTrainingAnonymizer.Pseudonym(key, tenantId);

        pseudonym.ShouldStartWith("org-");
        pseudonym.Length.ShouldBe(20);
        pseudonym.ShouldNotContain(tenantId.ToString("N")[..8]);
        GrantTrainingAnonymizer.Pseudonym(key, tenantId).ShouldBe(pseudonym);
        GrantTrainingAnonymizer.Pseudonym(other, tenantId).ShouldNotBe(pseudonym, "anahtar her indirmede yenilenir");
    }

    [Fact]
    public void Profilde_sayilar_araliga_kurulus_tarihi_yasa_cevrilir_bilinmeyen_kod_yazilmaz()
    {
        var snapshot = JsonNode.Parse("""
        {
          "annualRevenue": 12000000, "staffCount": 12, "foundedOn": "2019-06-15", "trl": 5,
          "companySize": "Kucuk", "tags": { "Sektor": ["yazılım"] },
          "parameters": {
            "cofinancing_capacity": { "number": 120000, "stale": false },
            "export_share": { "number": 40, "stale": true },
            "partnership_records": { "number": 3, "stale": false },
            "priority_topics": { "choices": ["Cevre"], "stale": false },
            "removed_parameter": { "number": 99, "stale": false }
          }
        }
        """)!.AsObject();
        var types = new Dictionary<string, FirmParameterDataType>
        {
            ["cofinancing_capacity"] = FirmParameterDataType.Money,
            ["export_share"] = FirmParameterDataType.Percent,
            ["partnership_records"] = FirmParameterDataType.RecordList,
            ["priority_topics"] = FirmParameterDataType.MultiSelect
        };

        var profile = GrantTrainingAnonymizer.Profile(snapshot, types, new DateTime(2026, 11, 30));
        var json = profile.ToJsonString();

        profile["annualRevenue"]!.GetValue<string>().ShouldBe("10M-50M");
        profile["staffCount"]!.GetValue<string>().ShouldBe("10-49");
        profile["companyAgeYears"]!.GetValue<string>().ShouldBe("6-10"); // 7 yaş
        profile["trl"]!.GetValue<int>().ShouldBe(5, "seviye ölçektir, aralığa çevrilmez");
        profile["parameters"]!["cofinancing_capacity"]!["band"]!.GetValue<string>().ShouldBe("100K-500K");
        profile["parameters"]!["export_share"]!["band"]!.GetValue<string>().ShouldBe("26-50");
        profile["parameters"]!["partnership_records"]!["band"]!.GetValue<string>().ShouldBe("2-4");
        profile["parameters"]!["priority_topics"]!["choices"]![0]!.GetValue<string>().ShouldBe("Cevre");
        profile["parameters"]!["removed_parameter"].ShouldBeNull("tipi bilinmeyen sayı aralığa çevrilemez");
        json.ShouldNotContain("12000000");
        json.ShouldNotContain("120000");
        json.ShouldNotContain("2019");
    }
}
