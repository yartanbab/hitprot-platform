using System;
using System.Linq;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Apya.Platform.Grants;

/// <summary>Kurum adının eşitliği, adres kuralı ve programda geçerli adreslerin çözümü.</summary>
public class GrantIssuer_Tests
{
    [Theory]
    [InlineData("Erasmus+ (Ulusal Ajans)", "erasmus+  ulusal ajans")]
    [InlineData("İzmir Kalkınma Ajansı", "izmir kalkınma ajansı")]
    [InlineData("Horizon Europe", "HORIZON EUROPE")]
    [InlineData("T.C. Sanayi Bakanlığı", " T C  Sanayi   Bakanlığı ")]
    public void Yazim_farki_ayni_kurumdur(string first, string second)
        => GrantIssuerName.Normalize(first).ShouldBe(GrantIssuerName.Normalize(second));

    [Fact]
    public void Farkli_kurumlar_birlesmez()
        => GrantIssuerName.Normalize("TÜBİTAK").ShouldNotBe(GrantIssuerName.Normalize("TÜBİTAK BİLGEM"));

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("eteydeb.tubitak.gov.tr")]
    [InlineData("/Grants")]
    public void Adres_yalniz_http_ya_da_https_olur(string url)
        => Should.Throw<BusinessException>(() => Address(GrantSystemPurpose.Basvuru, "PRODIS", url))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantSystemUrlInvalid);

    [Fact]
    public void Adresi_henuz_bilinmeyen_sistem_girilebilir()
        => Address(GrantSystemPurpose.Raporlama, " PRODIS ", "  ").ShouldSatisfyAllConditions(
            s => s.Name.ShouldBe("PRODIS"),
            s => s.Url.ShouldBeNull());

    [Fact]
    public void Programin_adresi_ayni_amacli_kurum_adresinin_yerine_gecer()
    {
        var issuer = new[]
        {
            Address(GrantSystemPurpose.Basvuru, "Kurum basvuru", "https://kurum.example"),
            Address(GrantSystemPurpose.Raporlama, "Kurum rapor", null),
            Address(GrantSystemPurpose.Diger, "Kurum diger", null)
        };
        var program = new[]
        {
            new GrantProgramSystem(Guid.NewGuid(), Guid.NewGuid(), GrantSystemPurpose.Basvuru, "Program basvuru", null),
            new GrantProgramSystem(Guid.NewGuid(), Guid.NewGuid(), GrantSystemPurpose.Diger, "Program diger", null)
        };

        GrantSystemResolver.Resolve(issuer, program).Select(s => s.Name)
            .ShouldBe(new[] { "Program basvuru", "Kurum rapor", "Kurum diger", "Program diger" });
    }

    private static GrantIssuerSystem Address(GrantSystemPurpose purpose, string name, string? url)
        => new(Guid.NewGuid(), Guid.NewGuid(), purpose, name, url);
}
