using System.Collections.Generic;
using Apya.Platform.Web.Import;
using Shouldly;
using Xunit;

namespace Apya.Platform.Import;

/// <summary>
/// İçe aktarmada eşleşmeyen değer için "bunu mu demek istediniz?" önerileri: tire/boşluk/harf farkı yok sayılır,
/// kısmi ad ve küçük yazım hatası bulunur, benzemeyen kayıt önerilmez; öneri yazıldığında tek kayda uyar.
/// </summary>
public class ImportSuggest_Tests
{
    private sealed record Option(string Name, string Code);

    private static readonly List<Option> Projects =
    [
        new("SEYF – Social Entrepreneurship for Youth Framework", "SEYF"),
        new("Dijital Dönüşüm Projesi", "DDP"),
        new("Yeşil Enerji", "YE-1"),
    ];

    private static IReadOnlyList<string> Rank(string text) => ImportSuggest.Rank(text, Projects, p => [p.Name, p.Code]);

    [Theory]
    [InlineData("SEYF - Social Entrepreneurship for Youth Framework")] // kısa tire
    [InlineData("seyf  —  social entrepreneurship for youth framework")] // küçük harf, uzun tire, fazla boşluk
    [InlineData("Social Entrepreneurship for Youth")] // kısmi ad
    public void Tire_bosluk_ve_kismi_ad_farkinda_dogru_proje_ilk_oneridir(string typed)
        => Rank(typed)[0].ShouldBe(Projects[0].Name);

    [Fact]
    public void Kucuk_yazim_hatasi_bulunur()
        => Rank("Dijital Donusum Projsi").ShouldBe(new[] { "Dijital Dönüşüm Projesi" });

    [Fact]
    public void Benzemeyen_deger_icin_oneri_yoktur()
        => Rank("Muhasebe").ShouldBeEmpty();

    [Fact]
    public void Ayni_adli_kayitlar_tek_basina_eslesen_adla_onerilir()
    {
        List<Option> twins = [new("Ortak Ad", "A-1"), new("Ortak Ad", "A-2")];
        ImportSuggest.Disambiguate(twins, twins, p => [p.Name, p.Code]).ShouldBe(new[] { "A-1", "A-2" });
    }

    [Fact]
    public void Duzeltme_yalniz_ayni_degerdeki_hucreye_uygulanir()
    {
        var fix = new ImportFix("Proje", "seyf - x", "SEYF – X");
        var match = new ImportRow(2, new Dictionary<string, object?> { ["Proje"] = "SEYF - X" });
        var other = new ImportRow(3, new Dictionary<string, object?> { ["Proje"] = "Başka" });

        match.Apply(fix);
        other.Apply(fix);

        match.Text("Proje").ShouldBe("SEYF – X");
        other.Text("Proje").ShouldBe("Başka");
    }
}
