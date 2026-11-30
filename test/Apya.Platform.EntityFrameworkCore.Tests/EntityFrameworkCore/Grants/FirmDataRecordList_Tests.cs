using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Kayıt listesinin veritabanı yolu: satırlar ayrı kayıt olarak yazılır, yeniden kayıtta eskiler
/// silinir (yanlarına eklenmez), boş liste "bilinmiyor"dur ve satırlar kiracı süzgecinden geçer.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class FirmDataRecordList_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IFirmParameterAdminAppService _admin;
    private readonly IFirmDataAppService _firmData;
    private readonly IRepository<FirmParameterRecord, Guid> _records;
    private readonly IRepository<FirmParameterValue, Guid> _values;
    private readonly ICurrentTenant _currentTenant;

    public FirmDataRecordList_Tests()
    {
        _admin = GetRequiredService<IFirmParameterAdminAppService>();
        _firmData = GetRequiredService<IFirmDataAppService>();
        _records = GetRequiredService<IRepository<FirmParameterRecord, Guid>>();
        _values = GetRequiredService<IRepository<FirmParameterValue, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private static List<FirmParameterColumnDto> Columns() => new()
    {
        new() { Key = "organization", Label = "Kurum", Type = FirmParameterColumnType.Text, Required = true },
        new() { Key = "country", Label = "Ülke", Type = FirmParameterColumnType.Select, Required = true, Options = { "Türkiye", "Almanya" } },
        new() { Key = "year", Label = "Yıl", Type = FirmParameterColumnType.Year }
    };

    private async Task<FirmParameterDefinitionDto> CreateListAsync() => await _admin.CreateAsync(new SaveFirmParameterDefinitionDto
    {
        Code = "test_partner_list", // katalogdaki partnership_records ile çakışmasın
        Name = "Ortaklıklar",
        DataType = FirmParameterDataType.RecordList,
        Group = FirmParameterGroup.Ortaklik,
        Columns = Columns()
    });

    private static SaveFirmDataDto Save(Guid id, params (string? Organization, string? Country, string? Year)[] rows) => new()
    {
        Items =
        {
            new SaveFirmDataItemDto
            {
                DefinitionId = id,
                Records = rows.Select(r => new Dictionary<string, string?>
                {
                    ["organization"] = r.Organization,
                    ["country"] = r.Country,
                    ["year"] = r.Year
                }).ToList()
            }
        }
    };

    private static FirmDataItemDto Item(FirmDataDto data, Guid id)
        => data.Groups.SelectMany(g => g.Items).Single(i => i.DefinitionId == id);

    private async Task<long> RecordCountAsync() => await WithUnitOfWorkAsync(() => _records.GetCountAsync());

    [Fact]
    public async Task Satirlar_ayri_kayit_olarak_yazilir_ve_kurumun_sirasiyla_okunur()
    {
        var list = await CreateListAsync();

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var saved = Item(await _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024"), ("Fraunhofer", "Almanya", null))), list.Id);
            saved.HasValue.ShouldBeTrue();

            // Yeni istek: satırlar veritabanından ayrıntıyla okunmalı (önceki sorgunun izine güvenmeden).
            var item = Item(await _firmData.GetMineAsync(), list.Id);
            item.Columns.Select(c => c.Key).ShouldBe(new[] { "organization", "country", "year" });
            item.Records.Select(r => r.Cells["organization"]).ShouldBe(new[] { "ODTÜ", "Fraunhofer" });
            item.Records[0].Cells["year"].ShouldBe("2024");
            item.Records[1].Cells["year"].ShouldBeNull();
            item.Records.ShouldAllBe(r => r.Source == FirmParameterSource.Kullanici);
            (await RecordCountAsync()).ShouldBe(2);
        }
    }

    [Fact]
    public async Task Yeniden_kayitta_eski_satirlar_silinir_bos_liste_bilinmiyora_doner()
    {
        var list = await CreateListAsync();

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024"), ("Fraunhofer", "Almanya", null)));
            await _firmData.SaveMineAsync(Save(list.Id, ("Fraunhofer", "Almanya", "2025")));

            (await RecordCountAsync()).ShouldBe(1, "eski satırlar yeni satırın yanında kalmamalı");
            Item(await _firmData.GetMineAsync(), list.Id).Records.Single().Cells["year"].ShouldBe("2025");

            // "+ Ekle" ile açılıp boş bırakılan satır bir cevap değildir.
            var cleared = Item(await _firmData.SaveMineAsync(Save(list.Id, (" ", null, ""))), list.Id);
            cleared.HasValue.ShouldBeFalse();
            (await RecordCountAsync()).ShouldBe(0, "değer satırı silinince satırları da gider");
        }
    }

    [Fact]
    public async Task Degismeyen_liste_yeniden_yazilmaz()
    {
        var list = await CreateListAsync();

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024")));
            await _firmData.SaveMineAsync(Save(list.Id, (" ODTÜ ", "Türkiye", "2024")));

            var value = await WithUnitOfWorkAsync(() => _values.GetAsync(v => v.DefinitionId == list.Id, includeDetails: false));
            value.LastModificationTime.ShouldBeNull("aynı içerik güncellik saatini ve kökeni sıfırlamamalı");
        }
    }

    [Fact]
    public async Task Baska_kurumun_satirlari_gorunmez()
    {
        var list = await CreateListAsync();

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024")));
        }

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            Item(await _firmData.GetMineAsync(), list.Id).Records.ShouldBeEmpty();
            (await RecordCountAsync()).ShouldBe(0, "satır doğrudan sorgulandığında da kiracı süzgecinden geçer");
        }
    }

    [Fact]
    public async Task Hatali_hucre_hicbir_seyi_yarim_kaydetmez()
    {
        var list = await CreateListAsync();

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var error = await Should.ThrowAsync<BusinessException>(() =>
                _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024"), ("MIT", "ABD", null))));

            error.Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterRecordOptionNotAllowed);
            error.Data["Row"].ShouldBe(2);
            (await RecordCountAsync()).ShouldBe(0);
        }
    }

    [Fact]
    public async Task Deger_girilmis_listede_sutun_kaldirilamaz_tipi_degistirilemez_eklenebilir()
    {
        var list = await CreateListAsync();
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _firmData.SaveMineAsync(Save(list.Id, ("ODTÜ", "Türkiye", "2024")));
        }

        var input = new SaveFirmParameterDefinitionDto
        {
            Code = list.Code,
            Name = list.Name,
            DataType = list.DataType,
            Group = list.Group,
            Columns = Columns().Where(c => c.Key != "year").ToList()
        };
        (await Should.ThrowAsync<BusinessException>(() => _admin.UpdateAsync(list.Id, input)))
            .Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnLocked);

        input.Columns = Columns();
        input.Columns.Single(c => c.Key == "year").Type = FirmParameterColumnType.Text;
        (await Should.ThrowAsync<BusinessException>(() => _admin.UpdateAsync(list.Id, input)))
            .Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnLocked);

        input.Columns = Columns();
        input.Columns.Single(c => c.Key == "organization").Label = "Kurum adı";
        input.Columns.Add(new FirmParameterColumnDto { Key = "topic", Label = "Konu", Type = FirmParameterColumnType.Text });
        var updated = await _admin.UpdateAsync(list.Id, input);
        updated.Columns.Select(c => c.Key).ShouldBe(new[] { "organization", "country", "year", "topic" });
        updated.Columns[0].Label.ShouldBe("Kurum adı");

        // Sütun düzenleyicisi olmayan form (Columns = null) şemayı silmez.
        input.Columns = null;
        input.Name = "Ortaklıklarımız";
        (await _admin.UpdateAsync(list.Id, input)).Columns.Count.ShouldBe(4);
    }

    /// <summary>
    /// Serbest metinden listeye çevrilen alan: eski tanım formdan kalkar, kurumun eski metni yeni
    /// listenin yanında salt okunur gelir. Metin kendiliğinden satıra dönüşmez (kurum aktarır).
    /// </summary>
    [Fact]
    public async Task Listeye_cevrilen_alanda_eski_metin_salt_okunur_gelir_eski_alan_formdan_kalkar()
    {
        var oldGoals = FirmParameterCatalog.IdOf(19);
        var newGoals = FirmParameterCatalog.IdOf(41);
        var tenantId = Guid.NewGuid();
        var definitions = GetRequiredService<IRepository<FirmParameterDefinition, Guid>>();

        // Eski metin, alan kullanımdan kalkmadan önce girilmiş gibi yazılır.
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var definition = await definitions.GetAsync(oldGoals);
                definition.IsActive.ShouldBeFalse("katalog eski serbest metni pasif kurar");
                definition.IsActive = true;
                await _values.InsertAsync(new FirmParameterValue(Guid.NewGuid(), tenantId, definition,
                    new FirmParameterInput(Text: "Bölgesel büyüme\nİhracat"), FirmParameterOrigin.UserEntry, DateTime.Now));
                definition.IsActive = false;
            }
        });

        using (_currentTenant.Change(tenantId))
        {
            var items = (await _firmData.GetMineAsync()).Groups.SelectMany(g => g.Items).ToList();

            items.ShouldNotContain(i => i.DefinitionId == oldGoals, "pasif alan formda sorulmaz");
            var list = items.Single(i => i.DefinitionId == newGoals);
            list.PreviousText.ShouldBe("Bölgesel büyüme\nİhracat");
            list.HasValue.ShouldBeFalse("eski metin satıra kendiliğinden dönüşmez");
            list.Columns.Select(c => c.Key).ShouldBe(new[] { "goal", "metric", "target", "target_year" });
        }
    }

    private Task<decimal?> DerivedAsync(string code) => WithUnitOfWorkAsync(async () =>
    {
        var id = FirmParameterCatalog.Build().Single(d => d.Code == code).Id;
        return (await _values.FindAsync(v => v.DefinitionId == id, includeDetails: false))?.ValueNumber;
    });

    private static SaveFirmDataDto SaveRows(Guid id, params Dictionary<string, string?>[] rows)
        => new() { Items = { new SaveFirmDataItemDto { DefinitionId = id, Records = rows.ToList() } } };

    private static Dictionary<string, string?> Row(params (string Key, string? Value)[] cells)
        => cells.ToDictionary(c => c.Key, c => c.Value);

    /// <summary>
    /// Ortaklık listesi yazılınca hesaplanan sinyaller de yazılır; yurt dışı ortak kalmayınca sayı 0
    /// olur (bilinen sıfır), liste "bilinmiyor"a dönünce sinyaller de silinir.
    /// </summary>
    [Fact]
    public async Task Liste_yazilinca_hesaplanan_sinyaller_yazilir_liste_bosalinca_silinir()
    {
        var partnerships = FirmParameterCatalog.IdOf(38);

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _firmData.SaveMineAsync(SaveRows(partnerships,
                Row(("organization", "ODTÜ"), ("scope", "Yurt içi"), ("organization_type", "Üniversite")),
                Row(("organization", "Fraunhofer"), ("scope", "AB ülkesi"), ("organization_type", "Araştırma merkezi"))));

            (await DerivedAsync("international_partner_count")).ShouldBe(1m);
            (await DerivedAsync("eu_partner_count")).ShouldBe(1m);
            (await DerivedAsync("academic_partner_count")).ShouldBe(2m);

            await _firmData.SaveMineAsync(SaveRows(partnerships,
                Row(("organization", "ODTÜ"), ("scope", "Yurt içi"), ("organization_type", "Üniversite"))));
            (await DerivedAsync("international_partner_count")).ShouldBe(0m, "liste dolu, yurt dışı ortak yok: bilinen sıfır");

            await _firmData.SaveMineAsync(SaveRows(partnerships, Row(("organization", " "))));
            (await DerivedAsync("international_partner_count")).ShouldBeNull("liste bilinmiyorsa sinyal de bilinmiyor");
            (await DerivedAsync("academic_partner_count")).ShouldBeNull();
        }
    }

    /// <summary>
    /// APYA dışı projeler: en büyük bütçeye konan program şartı ölçülür; APYA'da bütçeli proje yoksa
    /// proje geçmişi uyumu dış projelerin ortalamasıyla ölçülür.
    /// </summary>
    [Fact]
    public async Task Dis_projeler_program_sartina_ve_proje_gecmisi_butcesine_girer()
    {
        var tenantId = Guid.NewGuid();
        using (_currentTenant.Change(tenantId))
        {
            await _firmData.SaveMineAsync(SaveRows(FirmParameterCatalog.IdOf(39),
                Row(("program", "TÜBİTAK 1501"), ("role", "Yürütücü"), ("budget", "1200000"), ("status", "Tamamlandı")),
                Row(("program", "KOSGEB Ar-Ge"), ("role", "Ortak"), ("budget", "800000"), ("status", "Sürüyor"))));
        }

        var signals = await WithUnitOfWorkAsync(() => GetRequiredService<FirmSignalsBuilder>().BuildAsync(tenantId));
        signals.TypicalProjectBudget.ShouldBe(1000000m, "APYA'da bütçeli proje yok: dış projelerin ortalaması");

        var maxBudget = await WithUnitOfWorkAsync(() =>
            GetRequiredService<IRepository<FirmParameterDefinition, Guid>>().GetAsync(FirmParameterCatalog.IdOf(47)));
        new GrantParameterCriterion(Guid.NewGuid(), Guid.NewGuid(), maxBudget, GrantParameterOperator.EnAz, 1_000_000m, null, null, true)
            .Evaluate(signals.Parameters[maxBudget.Id]).ShouldBe(GrantRuleOutcome.Passed);
        new GrantParameterCriterion(Guid.NewGuid(), Guid.NewGuid(), maxBudget, GrantParameterOperator.EnAz, 2_000_000m, null, null, true)
            .Evaluate(signals.Parameters[maxBudget.Id]).ShouldBe(GrantRuleOutcome.Failed);
        signals.Parameters[FirmParameterCatalog.IdOf(45)].Number.ShouldBe(1m, "tamamlanmış proje sayısı");
    }

    [Fact]
    public async Task Yeni_liste_sutunsuz_acilamaz()
    {
        var error = await Should.ThrowAsync<BusinessException>(() => _admin.CreateAsync(new SaveFirmParameterDefinitionDto
        {
            Code = "empty_list",
            Name = "Boş liste",
            DataType = FirmParameterDataType.RecordList,
            Group = FirmParameterGroup.Deneyim
        }));

        error.Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterColumnsRequired);
    }
}
