using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Belgeden okunan kayıt listesi satırları (Faz 5a, kararlar 2026-11-30): yalnız ortaklıklar ve dış projeler okunur;
/// modelin satırı hoşgörüyle düzeltilir (geçersiz isteğe bağlı hücre atılır); aynı satır ilk sütun + yılla tanınır.
/// </summary>
public class FirmDataRowExtraction_Tests
{
    private static FirmParameterDefinition Definition(string code) => FirmParameterCatalog.Build().Single(d => d.Code == code);

    [Fact]
    public void Belgeden_okunan_listeler_ortakliklar_ve_dis_projelerdir()
    {
        var codes = FirmDataExtractionManager.SelectCandidates(FirmParameterCatalog.Build(), null).Select(d => d.Code).ToList();

        codes.ShouldContain("partnership_records");
        codes.ShouldContain("external_project_records");
        codes.ShouldNotContain("upcoming_project_records", "gelecek projeler kurumun niyetidir");
        codes.ShouldNotContain("strategic_goal_records");
    }

    [Fact]
    public void Gecersiz_istege_bagli_hucre_atilir_satir_kalir()
    {
        var definition = Definition("partnership_records");

        var json = FirmParameterRecords.TryNormalize(definition,
            "{\"organization\":\" Ankara Üniversitesi \",\"scope\":\"Yurt içi\",\"organization_type\":\"Devlet üniversitesi\"," +
            "\"START_YEAR\":2021,\"has_agreement\":true,\"extra\":\"x\"}");

        json.ShouldNotBeNull();
        var cells = FirmParameterRecords.ReadCells(definition, json);
        cells["organization"].ShouldBe("Ankara Üniversitesi");
        cells["organization_type"].ShouldBeNull("seçeneklerde olmayan değer atılır");
        cells["start_year"].ShouldBe("2021", "anahtar büyük/küçük harf duyarsız okunur");
        cells["has_agreement"].ShouldBe("true");
        json.ShouldNotContain("extra");
    }

    [Theory]
    [InlineData("{\"scope\":\"Yurt içi\",\"start_year\":2021}")]       // zorunlu kurum yok
    [InlineData("{\"organization\":\"X Vakfı\",\"scope\":\"Türkiye\"}")] // zorunlu seçim geçersiz
    [InlineData("\"yalnız metin\"")]
    [InlineData("{bozuk")]
    public void Zorunlu_hucre_yoksa_ya_da_gecersizse_satir_yoktur(string raw)
        => FirmParameterRecords.TryNormalize(Definition("partnership_records"), raw).ShouldBeNull();

    [Fact]
    public void Ayni_satir_ilk_sutun_ve_yilla_tanınır()
    {
        var definition = Definition("partnership_records");
        string Key(string organization, string? year)
            => FirmParameterRecords.DuplicateKey(definition, new Dictionary<string, string?>
            {
                ["organization"] = organization, ["start_year"] = year, ["topic"] = organization.Length.ToString()
            });

        Key("İSTANBUL  Teknik Üniversitesi", "2021").ShouldBe(Key("istanbul teknik üniversitesi", "2021"), "Türkçe büyük/küçük harf ve boşluk sayılmaz");
        Key("İstanbul Teknik Üniversitesi", "2021").ShouldNotBe(Key("İstanbul Teknik Üniversitesi", "2022"));
    }
}
