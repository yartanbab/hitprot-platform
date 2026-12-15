using Apya.Platform.Tenants;
using Shouldly;
using Xunit;

namespace Apya.Platform.Application.Tests.Tenants;

/// <summary>Kayıt formu bu kurala göre şirketin vergi numarasını reddeder; yanlış ret adayı kapıda bırakır.</summary>
public class TaxIdentityNumber_Tests
{
    [Theory]
    [InlineData("1234567890")]
    [InlineData("4840847211")]
    [InlineData("9000068418")]
    [InlineData(" 484 084 7211 ")]
    [InlineData("10000000146")]
    public void Saglamasi_tutan_numara_gecerlidir(string value)
        => TaxIdentityNumber.IsValid(value).ShouldBeTrue();

    [Theory]
    [InlineData("1234567891")]
    [InlineData("4840847212")]
    [InlineData("10000000147")]
    [InlineData("00000000000")]
    [InlineData("123456789")]
    [InlineData("34-123-456")]
    [InlineData("")]
    [InlineData(null)]
    public void Saglamasi_tutmayan_ya_da_bicimi_farkli_deger_gecersizdir(string? value)
        => TaxIdentityNumber.IsValid(value).ShouldBeFalse();
}
