using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>Rapor kuralı: zaman sıfır olamaz, tekrar yalnız başlangıçtan, şablon programın güncel dosyası, sıra boşluksuz.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantReportRuleManager_Tests : PlatformEntityFrameworkCoreTestBase
{
    private GrantReportRuleManager Manager => GetRequiredService<GrantReportRuleManager>();
    private IRepository<GrantReportRule, Guid> Rules => GetRequiredService<IRepository<GrantReportRule, Guid>>();

    private static GrantReportRuleValues Values(
        string name = "Ara rapor", GrantReportAnchor anchor = GrantReportAnchor.ProjeBaslangici,
        int months = 6, int days = 0, int? repeat = null, Guid? template = null)
        => new(name, anchor, months, days, repeat, template);

    private Task<Guid> InsertGrantAsync(Guid? tenantId = null) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IRepository<Grant, Guid>>()
            .InsertAsync(new Grant(Guid.NewGuid(), "Raporlu program", "Kurum", 0m, 0) { TenantId = tenantId })).Id);

    private Task<GrantProgramFile> AddFileAsync(Guid grantId) => WithUnitOfWorkAsync(() =>
        GetRequiredService<GrantProgramFileManager>().AddAsync(grantId, "Ara rapor şablonu", GrantProgramFileKind.RaporSablonu,
            GrantFilePhase.Raporlama, new GrantProgramFileContent($"{Guid.NewGuid():N}.docx", "ara.docx", Guid.NewGuid().ToString("N"))));

    private async Task<string[]> NamesAsync(Guid grantId) =>
        (await WithUnitOfWorkAsync(() => Rules.GetListAsync(r => r.GrantId == grantId)))
        .OrderBy(r => r.Order).Select(r => $"{r.Order}:{r.Name}").ToArray();

    [Fact]
    public async Task Kural_sona_eklenir_tekrar_ve_sablonla_saklanir()
    {
        var grantId = await InsertGrantAsync();
        var file = await AddFileAsync(grantId);

        await WithUnitOfWorkAsync(() => Manager.AddAsync(grantId, Values(" Ara rapor ", repeat: 6, template: file.SeriesId)));
        await WithUnitOfWorkAsync(() => Manager.AddAsync(grantId, Values("Nihai rapor", GrantReportAnchor.ProjeBitisi, 0, 30)));

        (await NamesAsync(grantId)).ShouldBe(["0:Ara rapor", "1:Nihai rapor"]);
        var first = await WithUnitOfWorkAsync(() => Rules.FirstAsync(r => r.GrantId == grantId && r.Order == 0));
        first.RepeatMonths.ShouldBe(6);
        first.TemplateFileSeriesId.ShouldBe(file.SeriesId);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(121, 0)]
    [InlineData(0, 366)]
    [InlineData(-1, 5)]
    public async Task Zamani_sifir_ya_da_sinir_disi_kural_reddedilir(int months, int days)
    {
        var grantId = await InsertGrantAsync();
        (await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() =>
                Manager.AddAsync(grantId, Values(months: months, days: days)))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantReportRuleOffsetInvalid);
    }

    /// <summary>JSON'dan gelen sayı tanımlı olmayan bir dayanağa çevrilebilir; şemada böyle bir satır kalmamalı.</summary>
    [Fact]
    public async Task Tanimsiz_dayanak_reddedilir()
    {
        var grantId = await InsertGrantAsync();
        (await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() =>
                Manager.AddAsync(grantId, Values(anchor: (GrantReportAnchor)99)))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantReportRuleAnchorInvalid);
    }

    [Fact]
    public async Task Tekrar_yalniz_baslangictan_ve_sinir_icinde_olur()
    {
        var grantId = await InsertGrantAsync();
        (await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() =>
                Manager.AddAsync(grantId, Values(anchor: GrantReportAnchor.ProjeBitisi, repeat: 6)))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantReportRuleRepeatInvalid);
        (await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(() =>
                Manager.AddAsync(grantId, Values(repeat: 25)))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantReportRuleRepeatInvalid);
    }

    [Fact]
    public async Task Baska_programin_ya_da_kaldirilmis_dosyasi_sablon_olamaz_kiraci_programina_kural_eklenmez()
    {
        var grantId = await InsertGrantAsync();
        var otherFile = await AddFileAsync(await InsertGrantAsync());
        await Should.ThrowAsync<EntityNotFoundException>(() => WithUnitOfWorkAsync(() =>
            Manager.AddAsync(grantId, Values(template: otherFile.SeriesId))));

        var retired = await AddFileAsync(grantId);
        await WithUnitOfWorkAsync(async () =>
        {
            var files = GetRequiredService<IRepository<GrantProgramFile, Guid>>();
            var file = await files.GetAsync(retired.Id);
            file.Retire();
            await files.UpdateAsync(file);
        });
        await Should.ThrowAsync<EntityNotFoundException>(() => WithUnitOfWorkAsync(() =>
            Manager.AddAsync(grantId, Values(template: retired.SeriesId))));

        var tenantGrantId = await InsertGrantAsync(Guid.NewGuid());
        await Should.ThrowAsync<EntityNotFoundException>(() => WithUnitOfWorkAsync(() =>
            Manager.AddAsync(tenantGrantId, Values())));
    }

    [Fact]
    public async Task Siralama_ve_silme_sirayi_bosluksuz_tutar()
    {
        var grantId = await InsertGrantAsync();
        var a = await WithUnitOfWorkAsync(() => Manager.AddAsync(grantId, Values("A")));
        await WithUnitOfWorkAsync(() => Manager.AddAsync(grantId, Values("B")));
        var c = await WithUnitOfWorkAsync(() => Manager.AddAsync(grantId, Values("C")));

        await WithUnitOfWorkAsync(() => Manager.MoveAsync(grantId, c.Id, up: true));
        (await NamesAsync(grantId)).ShouldBe(["0:A", "1:C", "2:B"]);

        await WithUnitOfWorkAsync(() => Manager.MoveAsync(grantId, a.Id, up: true));
        (await NamesAsync(grantId)).ShouldBe(["0:A", "1:C", "2:B"]);

        await WithUnitOfWorkAsync(() => Manager.RemoveAsync(grantId, a.Id));
        (await NamesAsync(grantId)).ShouldBe(["0:C", "1:B"]);

        await WithUnitOfWorkAsync(() => Manager.UpdateAsync(grantId, c.Id, Values("C2", months: 0, days: 15)));
        (await NamesAsync(grantId)).ShouldBe(["0:C2", "1:B"]);
    }
}
