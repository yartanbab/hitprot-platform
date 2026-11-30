using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Volo.Abp;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Kayıt listesi: sütunlar tanımda, satırlar ayrı kayıt. Hücreler tipiyle yazılır, değer satırı
/// satır sayısını tutar ve değişmeyen satır yeniden kaydedilince kökenini korur.
/// </summary>
public class FirmParameterRecordList_Tests
{
    private static readonly DateTime Now = new(2026, 11, 30);

    private static FirmParameterDefinition Partnerships()
    {
        var definition = new FirmParameterDefinition(Guid.NewGuid(), "partnership_records", "Ortaklıklar",
            FirmParameterDataType.RecordList, FirmParameterGroup.Ortaklik)
        {
            AllowedSources = FirmParameterSource.Kullanici | FirmParameterSource.BelgeAi
        };
        definition.SetColumns(new[]
        {
            new FirmParameterColumn("organization", "Kurum", FirmParameterColumnType.Text, Required: true),
            new FirmParameterColumn("country", "Ülke", FirmParameterColumnType.Select, Required: true, Options: new[] { "Türkiye", "Almanya" }),
            new FirmParameterColumn("year", "Yıl", FirmParameterColumnType.Year),
            new FirmParameterColumn("budget", "Bütçe", FirmParameterColumnType.Money),
            new FirmParameterColumn("signed", "Protokol var", FirmParameterColumnType.Boolean)
        });
        return definition;
    }

    private static FirmParameterRecordInput Row(string? organization, string? country, string? year = null,
        string? budget = null, string? signed = null, FirmParameterOrigin? origin = null)
        => new(new Dictionary<string, string?>
        {
            ["organization"] = organization,
            ["country"] = country,
            ["year"] = year,
            ["budget"] = budget,
            ["signed"] = signed
        }, origin, Guid.NewGuid());

    private static FirmParameterValue NewValue(FirmParameterDefinition definition, params FirmParameterRecordInput[] rows)
        => new(Guid.NewGuid(), Guid.NewGuid(), definition, new FirmParameterInput(Records: rows), FirmParameterOrigin.UserEntry, Now);

    private static string CodeOf(Action action) => Should.Throw<BusinessException>(action).Code!;

    [Fact]
    public void Hucreler_sutun_tipiyle_ve_Turkce_harfler_kacirilmadan_yazilir()
    {
        var value = NewValue(Partnerships(), Row(" ODTÜ ", "Türkiye", "2024", "250000.50", "true"));

        value.GetRecords().Single().CellsJson
            .ShouldBe("{\"organization\":\"ODTÜ\",\"country\":\"Türkiye\",\"year\":2024,\"budget\":250000.5,\"signed\":true}");
    }

    [Fact]
    public void Bos_satir_atlanir_deger_satiri_satir_sayisini_tutar()
    {
        var value = NewValue(Partnerships(),
            Row("ODTÜ", "Türkiye"),
            Row(" ", null, ""),
            Row("Fraunhofer", "Almanya", "2025"));

        value.ValueNumber.ShouldBe(2m);
        value.GetRecords().Select(r => r.Order).ShouldBe(new[] { 0, 1 });
        FirmParameterRecords.ReadCells(Partnerships(), value.GetRecords()[1].CellsJson)["year"].ShouldBe("2025");
    }

    [Fact]
    public void Hic_dolu_satir_yoksa_deger_yazilamaz()
    {
        CodeOf(() => NewValue(Partnerships(), Row(null, " ")))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterValueRequired, "boş liste 'bilinmiyor'dur, satır olarak yazılmaz");
    }

    [Fact]
    public void Hucre_hatasi_kurumun_gordugu_satir_numarasini_ve_sutunu_tasir()
    {
        var error = Should.Throw<BusinessException>(() => NewValue(Partnerships(),
            Row("ODTÜ", "Türkiye"),
            Row(null, "Almanya")));

        error.Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterRecordCellRequired);
        error.Data["Row"].ShouldBe(2);
        error.Data["Column"].ShouldBe("Kurum");
    }

    [Theory]
    [InlineData("1850", null, PlatformDomainErrorCodes.FirmParameterRecordCellInvalid)]
    [InlineData("iki bin", null, PlatformDomainErrorCodes.FirmParameterRecordCellInvalid)]
    [InlineData(null, "-5", PlatformDomainErrorCodes.FirmParameterRecordCellInvalid)]
    [InlineData(null, "1,000", PlatformDomainErrorCodes.FirmParameterRecordCellInvalid)] // binlik ayracı kabul edilmez
    public void Okunamayan_hucre_sessizce_bos_sayilmaz(string? year, string? budget, string code)
    {
        CodeOf(() => NewValue(Partnerships(), Row("ODTÜ", "Türkiye", year, budget))).ShouldBe(code);
    }

    [Fact]
    public void Secimli_sutuna_tanimsiz_secenek_yazilamaz()
    {
        CodeOf(() => NewValue(Partnerships(), Row("MIT", "ABD")))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterRecordOptionNotAllowed);
    }

    [Fact]
    public void Satir_siniri_asilamaz()
    {
        var rows = Enumerable.Range(1, FirmParameterConsts.MaxRecordCount + 1)
            .Select(i => Row("Kurum " + i, "Türkiye"))
            .ToArray();

        CodeOf(() => NewValue(Partnerships(), rows)).ShouldBe(PlatformDomainErrorCodes.FirmParameterRecordLimit);
    }

    /// <summary>
    /// Eğitim verisinin dayanağı: belgeden okunmuş satır, liste elle yeniden kaydedildi diye
    /// "kullanıcı" olmaz. "250000.50" ile "250000.5" aynı içeriktir.
    /// </summary>
    [Fact]
    public void Degismeyen_satir_kokenini_korur_degisen_ve_yeni_satir_kaydedenin_kokenini_alir()
    {
        var definition = Partnerships();
        var fromDocument = new FirmParameterOrigin(FirmParameterSource.BelgeAi, Confidence: 91, Page: 4, Excerpt: "ODTÜ ile protokol");
        var value = NewValue(definition,
            Row("ODTÜ", "Türkiye", budget: "250000.50", origin: fromDocument),
            Row("Eski ortak", "Türkiye", origin: fromDocument));

        value.Set(definition, new FirmParameterInput(Records: new[]
        {
            Row("Fraunhofer", "Almanya"),
            Row("ODTÜ", "Türkiye", budget: "250000.5")
        }), FirmParameterOrigin.UserEntry, Now.AddDays(1));

        var records = value.GetRecords();
        records.Count.ShouldBe(2, "kaldırılan satır gider");
        records[0].Source.ShouldBe(FirmParameterSource.Kullanici);
        records[1].Source.ShouldBe(FirmParameterSource.BelgeAi);
        records[1].SourcePage.ShouldBe(4);
        records[1].Confidence.ShouldBe(91);
        value.ValueNumber.ShouldBe(2m);
    }

    [Fact]
    public void Satir_kokeni_tanimin_izin_verdigi_kaynaklardan_olmali()
    {
        var definition = Partnerships();
        definition.AllowedSources = FirmParameterSource.Kullanici;

        CodeOf(() => NewValue(definition, Row("ODTÜ", "Türkiye", origin: new FirmParameterOrigin(FirmParameterSource.BelgeAi))))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterSourceNotAllowed);
    }

    [Fact]
    public void Sutunlar_temizlenir_tip_adla_yazilir()
    {
        var definition = Partnerships();

        definition.ColumnsJson!.ShouldContain("\"type\":\"Money\"", Case.Sensitive, "sayı yazılsaydı enum sırası değişince şema yanlış okunurdu");
        definition.GetColumns().Single(c => c.Key == "country").Options.ShouldBe(new[] { "Türkiye", "Almanya" });
        definition.GetColumns().Single(c => c.Key == "year").Options.ShouldBeNull("seçimsiz sütunda seçenek tutulmaz");
    }

    /// <summary>
    /// Seçenekleri katalogdan gelen çoklu seçim: tanımda liste tutulmaz, değer çağıranın çözdüğü
    /// anahtarlarla doğrulanır; çözülmeden gelen değer (liste boş) kabul edilmez.
    /// </summary>
    [Fact]
    public void Katalogdan_secenekli_coklu_secim_cozulen_anahtarlarla_dogrulanir()
    {
        var topics = new FirmParameterDefinition(Guid.NewGuid(), "topics", "Konular", FirmParameterDataType.MultiSelect, FirmParameterGroup.Strateji);
        topics.SetOptionsSource(FirmParameterOptionsSource.KonuSozlugu);
        var resolved = new[] { "Egitim", "Gıda" };

        var value = new FirmParameterValue(Guid.NewGuid(), Guid.NewGuid(), topics,
            new FirmParameterInput(Choices: new[] { "Gıda", "Egitim" }), FirmParameterOrigin.UserEntry, Now, resolved);
        value.GetChoices(topics).ShouldBe(new[] { "Gıda", "Egitim" });

        CodeOf(() => new FirmParameterValue(Guid.NewGuid(), Guid.NewGuid(), topics,
                new FirmParameterInput(Choices: new[] { "Uzay" }), FirmParameterOrigin.UserEntry, Now, resolved))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterOptionNotAllowed);
        CodeOf(() => new FirmParameterValue(Guid.NewGuid(), Guid.NewGuid(), topics,
                new FirmParameterInput(Choices: new[] { "Gıda" }), FirmParameterOrigin.UserEntry, Now))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterOptionNotAllowed, "seçenekler çözülmeden yazılamaz");

        Should.Throw<InvalidOperationException>(() =>
            new FirmParameterDefinition(Guid.NewGuid(), "plain", "Düz", FirmParameterDataType.Text, FirmParameterGroup.Kimlik)
                .SetOptionsSource(FirmParameterOptionsSource.HibeProgramlari));
    }

    [Fact]
    public void Gecersiz_sutun_tanimi_reddedilir()
    {
        FirmParameterDefinition New() => new(Guid.NewGuid(), "x_list", "X", FirmParameterDataType.RecordList, FirmParameterGroup.Kimlik);

        CodeOf(() => New().SetColumns(Array.Empty<FirmParameterColumn>()))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnsRequired);
        CodeOf(() => New().SetColumns(new[] { new FirmParameterColumn("Ülke", "Ülke", FirmParameterColumnType.Text) }))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnInvalid, "anahtar ASCII küçük harf");
        CodeOf(() => New().SetColumns(new[] { new FirmParameterColumn("country", "Ülke", FirmParameterColumnType.Select) }))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnInvalid, "seçimli sütun seçeneksiz olamaz");
        CodeOf(() => New().SetColumns(new[]
            {
                new FirmParameterColumn("year", "Yıl", FirmParameterColumnType.Year),
                new FirmParameterColumn("year", "Başlangıç", FirmParameterColumnType.Year)
            }))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnDuplicate);
        CodeOf(() => New().SetColumns(Enumerable.Range(1, FirmParameterConsts.MaxColumnCount + 1)
                .Select(i => new FirmParameterColumn("c" + i, "Sütun " + i, FirmParameterColumnType.Text))))
            .ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnInvalid);

        Should.Throw<InvalidOperationException>(() =>
            new FirmParameterDefinition(Guid.NewGuid(), "plain", "Düz", FirmParameterDataType.Text, FirmParameterGroup.Kimlik)
                .SetColumns(new[] { new FirmParameterColumn("a", "A", FirmParameterColumnType.Text) }));
    }
}
