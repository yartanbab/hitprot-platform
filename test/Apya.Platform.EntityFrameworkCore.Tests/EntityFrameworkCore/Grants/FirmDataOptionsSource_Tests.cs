using System;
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
/// Seçenekleri katalogdan çözülen çoklu seçimler (öncelikli alanlar, istenen programlar, istenmeyen
/// alanlar ve destek türleri): seçenek host kataloğundan gelir, kurumun kendi kaydı seçenek olmaz,
/// kaydedilen anahtar katalogdakilerle doğrulanır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class FirmDataOptionsSource_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IFirmDataAppService _service;
    private readonly IRepository<Grant, Guid> _grantRepository;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepository;
    private readonly ICurrentTenant _currentTenant;

    public FirmDataOptionsSource_Tests()
    {
        _service = GetRequiredService<IFirmDataAppService>();
        _grantRepository = GetRequiredService<IRepository<Grant, Guid>>();
        _tagRepository = GetRequiredService<IRepository<GrantCriteriaTag, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<Grant> InsertGrantAsync(string name, string? sector = null)
    {
        var grant = new Grant(Guid.NewGuid(), name, "KOSGEB", maxAmount: 10_000m, minMatchScore: 0);
        await _grantRepository.InsertAsync(grant, autoSave: true);
        if (sector != null)
        {
            await _tagRepository.InsertAsync(new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, sector), autoSave: true);
        }
        return grant;
    }

    private async Task<FirmDataItemDto> ItemAsync(Guid id)
        => (await _service.GetMineAsync()).Groups.SelectMany(g => g.Items).Single(i => i.DefinitionId == id);

    private static SaveFirmDataDto Choose(Guid id, params string[] choices) => new()
    {
        Items = { new SaveFirmDataItemDto { DefinitionId = id, Choices = choices.ToList() } }
    };

    [Fact]
    public async Task Program_secenekleri_host_katalogundan_gelir_kurumun_kendi_programi_gelmez()
    {
        var hostGrant = await InsertGrantAsync("Ar-Ge Destek Programı");

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var own = await InsertGrantAsync("Kurumun Kendi Programı");

            var item = await ItemAsync(FirmParameterCatalog.DesiredProgramsId);

            item.OptionsSource.ShouldBe(FirmParameterOptionsSource.HibeProgramlari);
            item.Options.ShouldContain(hostGrant.Id.ToString());
            item.Options.ShouldNotContain(own.Id.ToString(), "kiracı kaydı katalog değildir");
            item.OptionLabels[hostGrant.Id.ToString()].ShouldBe("Ar-Ge Destek Programı · KOSGEB");
        }
    }

    [Fact]
    public async Task Konu_sozlugu_tematik_alanlar_ve_host_sektor_etiketlerinden_tekrarsiz_olusur()
    {
        await InsertGrantAsync("Tarım Programı", "Tarım ve Hayvancılık");
        await InsertGrantAsync("Çevre Programı", GrantThematicArea.Cevre.ToString()); // tematik anahtarla aynı yazılmış etiket

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await InsertGrantAsync("Kurum Programı", "Kuruma Özel Sektör");

            var item = await ItemAsync(FirmParameterCatalog.ExcludedTopicsId);

            item.Options.ShouldContain(GrantThematicArea.Egitim.ToString());
            item.Options.ShouldContain("Tarım ve Hayvancılık");
            item.Options.ShouldNotContain("Kuruma Özel Sektör");
            item.Options.Count(o => o == GrantThematicArea.Cevre.ToString()).ShouldBe(1);
            item.OptionLabels[GrantThematicArea.Egitim.ToString()].ShouldNotBe("Grants:Thematic:Egitim", "çevrilmiş ad gelir");
            item.OptionLabels.ShouldNotContainKey("Tarım ve Hayvancılık", "etiket adı anahtarın kendisi: ekran anahtarı yazar");
        }
    }

    [Fact]
    public async Task Destek_turu_secenekleri_geri_odemeli_ile_baslar_belirtilmemis_secenek_olmaz()
    {
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var item = await ItemAsync(FirmParameterCatalog.ExcludedSupportTypesId);

            item.Options[0].ShouldBe(FirmParameterOptionsProvider.RepayableSupportKey);
            item.Options.ShouldNotContain(GrantSupportType.Belirtilmemis.ToString());
            item.OptionLabels[FirmParameterOptionsProvider.RepayableSupportKey]
                .ShouldNotBe("FirmData:SupportOption." + FirmParameterOptionsProvider.RepayableSupportKey);
        }
    }

    [Fact]
    public async Task Istenen_program_kaydedilir_katalogda_olmayan_kimlik_reddedilir()
    {
        var hostGrant = await InsertGrantAsync("İhracat Programı");

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await _service.SaveMineAsync(Choose(FirmParameterCatalog.DesiredProgramsId, hostGrant.Id.ToString()));
            (await ItemAsync(FirmParameterCatalog.DesiredProgramsId)).Choices.ShouldBe(new[] { hostGrant.Id.ToString() });

            var own = await InsertGrantAsync("Kurumun Kendi Programı");
            var error = await Should.ThrowAsync<BusinessException>(
                () => _service.SaveMineAsync(Choose(FirmParameterCatalog.DesiredProgramsId, own.Id.ToString())));

            error.Code.ShouldBe(PlatformDomainErrorCodes.FirmParameterOptionNotAllowed);
            // Hatalı gönderim önceki seçimi bozmaz.
            (await ItemAsync(FirmParameterCatalog.DesiredProgramsId)).Choices.ShouldBe(new[] { hostGrant.Id.ToString() });
        }
    }

    [Fact]
    public async Task Coklu_secime_cevrilen_alanda_eski_metin_salt_okunur_gelir()
    {
        var oldExcluded = FirmParameterCatalog.IdOf(30);
        var tenantId = Guid.NewGuid();
        var definitions = GetRequiredService<IRepository<FirmParameterDefinition, Guid>>();
        var values = GetRequiredService<IRepository<FirmParameterValue, Guid>>();

        // Eski metin, alan kullanımdan kalkmadan önce girilmiş gibi yazılır.
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var definition = await definitions.GetAsync(oldExcluded);
                definition.IsActive.ShouldBeFalse("katalog eski serbest metni pasif kurar");
                definition.IsActive = true;
                await values.InsertAsync(new FirmParameterValue(Guid.NewGuid(), tenantId, definition,
                    new FirmParameterInput(Text: "Savunma sanayii"), FirmParameterOrigin.UserEntry, DateTime.Now));
                definition.IsActive = false;
            }
        });

        using (_currentTenant.Change(tenantId))
        {
            var item = await ItemAsync(FirmParameterCatalog.ExcludedTopicsId);

            item.DataType.ShouldBe(FirmParameterDataType.MultiSelect);
            item.PreviousText.ShouldBe("Savunma sanayii");
            item.HasValue.ShouldBeFalse("eski metin seçime kendiliğinden dönüşmez");
        }
    }
}
