using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Öneri modeli profil fotoğrafının yükü: yalnız tipli değerler girer, serbest metin hiç girmez;
/// aynı profil her zaman aynı metni ve özeti üretir (fotoğraf tekrar yazılmasın).
/// </summary>
public class FirmProfileSnapshotPayload_Tests
{
    private static FirmParameterDefinition Definition(string code, FirmParameterDataType type)
        => new(Guid.NewGuid(), code, code, type, FirmParameterGroup.Finans);

    private readonly FirmParameterDefinition _cofinancing = Definition("cofinancing_capacity", FirmParameterDataType.Money);
    private readonly FirmParameterDefinition _expertise = Definition("expertise_areas", FirmParameterDataType.LongText);
    private readonly FirmParameterDefinition _shortText = Definition("contact_note", FirmParameterDataType.Text);
    private readonly FirmParameterDefinition _province = Definition("headquarters_province", FirmParameterDataType.Select);
    private readonly FirmParameterDefinition _topics = Definition("priority_topics", FirmParameterDataType.MultiSelect);

    private Dictionary<Guid, FirmParameterDefinition> Definitions
        => new[] { _cofinancing, _expertise, _shortText, _province, _topics }.ToDictionary(d => d.Id);

    private FirmSignals Profile(decimal capacity) => new()
    {
        Size = CompanySize.Kucuk,
        AnnualRevenue = 12_000_000.00m,
        Tags = new List<FirmSignalTag>
        {
            new(GrantCriteriaKind.Sektor, "yazılım"),
            new(GrantCriteriaKind.AnahtarKelime, "Ayşe Hanım'ın projesi")
        },
        Parameters = new Dictionary<Guid, FirmSignalParameter>
        {
            [_cofinancing.Id] = new(capacity, null, null, Array.Empty<string>(), false),
            [_expertise.Id] = new(null, "Gizli uzmanlık metni", null, Array.Empty<string>(), false),
            [_shortText.Id] = new(null, "Kısa serbest metin", null, Array.Empty<string>(), false),
            [_province.Id] = new(null, "Ankara", null, Array.Empty<string>(), false),
            [_topics.Id] = new(null, null, null, new[] { "KulturSanat", "Cevre" }, true)
        }
    };

    [Fact]
    public void Serbest_metin_ve_anahtar_kelime_yazilmaz_tipli_degerler_kodla_yazilir()
    {
        var (json, _) = FirmProfileSnapshotPayload.Build(Profile(120_000m), Definitions);

        // ASCII parçalar: kaçışlı yazım ("ı") olsa da sızıntı yakalansın.
        json.ShouldNotContain("Gizli");
        json.ShouldNotContain("serbest");
        json.ShouldNotContain("projesi");
        json.ShouldContain("\"Sektor\":[\"yazılım\"]", Case.Sensitive, "Türkçe harf kaçışsız yazılır");
        json.ShouldNotContain("expertise_areas", Case.Sensitive, "serbest metin alanı anahtar olarak da görünmez");
        json.ShouldContain("\"cofinancing_capacity\":{\"number\":120000,\"stale\":false}");
        json.ShouldContain("\"headquarters_province\":{\"option\":\"Ankara\",\"stale\":false}");
        json.ShouldContain("\"priority_topics\":{\"choices\":[\"Cevre\",\"KulturSanat\"],\"stale\":true}");
        json.ShouldContain("\"annualRevenue\":12000000");
    }

    [Fact]
    public void Ayni_profil_ayni_ozeti_uretir_ondalik_yazimi_fark_etmez()
    {
        FirmProfileSnapshotPayload.Build(Profile(120_000m), Definitions).Hash
            .ShouldBe(FirmProfileSnapshotPayload.Build(Profile(120_000.00m), Definitions).Hash);
    }

    [Fact]
    public void Profil_degisince_ozet_degisir()
    {
        FirmProfileSnapshotPayload.Build(Profile(120_000m), Definitions).Hash
            .ShouldNotBe(FirmProfileSnapshotPayload.Build(Profile(150_000m), Definitions).Hash);
    }
}
