using Shouldly;
using Xunit;
using Apya.Platform.Ai.Security;

namespace Apya.Platform.Tests.Application.Ai;

/// <summary>Yapay zekâya giden metinde kişisel veri maskeleme (Faz 5): yer tutucu → sağlayıcı, yanıtta geri.</summary>
public class PersonalDataMask_Tests
{
    [Fact]
    public void Eposta_telefon_tckn_iban_yer_tutucuya_cevrilir()
    {
        var mask = new PersonalDataMask();

        var result = mask.Apply(
            "İletişim: ali.veli@firma.com.tr, 0 (532) 123 45 67. TCKN 10000000146. IBAN TR33 0006 1005 1978 6457 8413 26.");

        result.ShouldBe("İletişim: [E-POSTA-1], [TELEFON-1]. TCKN [TCKN-1]. IBAN [IBAN-1].");
        mask.Count.ShouldBe(4);
    }

    [Theory]
    [InlineData("+90 212 555 12 34")]
    [InlineData("0212-555-12-34")]
    [InlineData("05321234567")]
    [InlineData("532 123 45 67")]
    public void Telefon_bicimleri_maskelenir(string phone)
    {
        new PersonalDataMask().Apply($"Tel: {phone}").ShouldBe("Tel: [TELEFON-1]");
    }

    [Theory]
    [InlineData("Bütçe 2500000000 TL")] // ön eksiz düz sayı telefon sayılmaz
    [InlineData("Kod 12345678901")]     // sağlaması tutmayan 11 hane TCKN sayılmaz
    [InlineData("VKN 1234567890")]      // 10 haneli vergi numarası kişisel değil
    public void Duz_sayilar_modele_oldugu_gibi_gider(string text)
    {
        var mask = new PersonalDataMask();
        mask.Apply(text).ShouldBe(text);
        mask.Count.ShouldBe(0);
    }

    [Fact]
    public void Ayni_deger_ayni_yer_tutucuyu_alir_yanit_geri_cevrilir()
    {
        var mask = new PersonalDataMask();
        var system = mask.Apply("Firma e-postası: info@firma.com");
        var user = mask.Apply("info@firma.com ve satis@firma.com adreslerine yaz.");

        system.ShouldBe("Firma e-postası: [E-POSTA-1]");
        user.ShouldBe("[E-POSTA-1] ve [E-POSTA-2] adreslerine yaz.");
        mask.Restore("Görev: [E-POSTA-2] adresine teklif gönder ([E-POSTA-1] bilgide).")
            .ShouldBe("Görev: satis@firma.com adresine teklif gönder (info@firma.com bilgide).");
    }

    [Fact]
    public void Muafiyet_kapsami_ic_ice_ve_kapaninca_biter()
    {
        PersonalDataMask.IsSuppressed.ShouldBeFalse();
        using (PersonalDataMask.Suppress())
        {
            using (PersonalDataMask.Suppress())
            {
                PersonalDataMask.IsSuppressed.ShouldBeTrue();
            }
            PersonalDataMask.IsSuppressed.ShouldBeTrue();
        }
        PersonalDataMask.IsSuppressed.ShouldBeFalse();
    }
}
