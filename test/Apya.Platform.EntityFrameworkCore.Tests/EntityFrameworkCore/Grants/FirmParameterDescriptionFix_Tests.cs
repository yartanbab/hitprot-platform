using System.Linq;
using Apya.Platform.Grants;
using Shouldly;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// <see cref="FirmParameterDescriptionFix"/> kurulu veritabanına katalogdaki metni taşır: yeni metin katalogla
/// birebir aynı olmalı (yoksa yeni kurulum ile güncellenen kurulum farklı metin gösterir) ve eski metin
/// katalogda kalmamalı. Yalnız "Kullanılmaz" parametrelerin açıklaması düzeltildi: eşleştirmeye girenin
/// açıklaması zaten doğruydu.
/// </summary>
public class FirmParameterDescriptionFix_Tests
{
    [Fact]
    public void Yeni_metin_katalogla_ayni_eski_metin_katalogda_yok()
    {
        var catalog = FirmParameterCatalog.Build().ToDictionary(d => d.Id);

        FirmParameterDescriptionFix.Changes.Length.ShouldBe(2);
        foreach (var (row, oldText, newText) in FirmParameterDescriptionFix.Changes)
        {
            var definition = catalog[FirmParameterCatalog.IdOf(row)];
            definition.Description.ShouldBe(newText);
            oldText.ShouldNotBe(newText);
            catalog.Values.ShouldNotContain(d => d.Description == oldText);
            definition.MatchUsage.ShouldBe(FirmParameterMatchUsage.Kullanilmaz);
        }
    }
}
