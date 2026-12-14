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

/// <summary>Program dosyası: yeni sürüm eskisini silmez, serinin tek güncel satırı kalır.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantProgramFileManager_Tests : PlatformEntityFrameworkCoreTestBase
{
    private GrantProgramFileManager Manager => GetRequiredService<GrantProgramFileManager>();
    private IRepository<GrantProgramFile, Guid> Files => GetRequiredService<IRepository<GrantProgramFile, Guid>>();

    private static GrantProgramFileContent Content(string hash, string? sourceUrl = null)
        => new($"{Guid.NewGuid():N}.pdf", "sablon.pdf", hash, sourceUrl);

    private Task<Guid> InsertGrantAsync(Guid? tenantId = null) => WithUnitOfWorkAsync(async () =>
        (await GetRequiredService<IRepository<Grant, Guid>>()
            .InsertAsync(new Grant(Guid.NewGuid(), "Dosyali program", "Kurum", 0m, 0) { TenantId = tenantId })).Id);

    private async Task<GrantProgramFile> AddAsync(string hash, string? sourceUrl = null)
    {
        var grantId = await InsertGrantAsync();
        return await WithUnitOfWorkAsync(() => Manager.AddAsync(
            grantId, " Başvuru formu ", GrantProgramFileKind.BasvuruSablonu, GrantFilePhase.Basvuru, Content(hash, sourceUrl)));
    }

    private Task<GrantProgramFile> AddVersionAsync(Guid id, string hash)
        => WithUnitOfWorkAsync(() => Manager.AddVersionAsync(id, Content(hash)));

    [Fact]
    public async Task Yeni_surum_ayni_seride_acilir_eskisi_silinmez()
    {
        var first = await AddAsync("a", "https://kurum.example/formlar");
        var second = await AddVersionAsync(first.Id, "b");
        var third = await AddVersionAsync(second.Id, "c");

        var series = (await WithUnitOfWorkAsync(() => Files.GetListAsync(f => f.SeriesId == first.Id)))
            .OrderBy(f => f.VersionNo).ToList();

        series.Select(f => f.VersionNo).ShouldBe([1, 2, 3]);
        series.Single(f => f.IsCurrent).Id.ShouldBe(third.Id);
        series.ShouldAllBe(f => f.Name == "Başvuru formu" && f.Phase == GrantFilePhase.Basvuru
                                && f.Kind == GrantProgramFileKind.BasvuruSablonu
                                && f.SourceUrl == "https://kurum.example/formlar");
    }

    [Fact]
    public async Task Ayni_dosya_ve_eskimis_surum_uzerine_yukleme_reddedilir()
    {
        var first = await AddAsync("a");

        (await Should.ThrowAsync<BusinessException>(() => AddVersionAsync(first.Id, "A")))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantProgramFileUnchanged);

        await AddVersionAsync(first.Id, "b");
        (await Should.ThrowAsync<BusinessException>(() => AddVersionAsync(first.Id, "c")))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantProgramFileNotCurrent);
    }

    [Fact]
    public async Task Kiracinin_programina_dosya_eklenmez_kaynak_yalniz_http_olur()
    {
        var tenantGrantId = await InsertGrantAsync(Guid.NewGuid());
        await Should.ThrowAsync<EntityNotFoundException>(() => WithUnitOfWorkAsync(() => Manager.AddAsync(
            tenantGrantId, "Form", GrantProgramFileKind.Rehber, null, Content("a"))));

        (await Should.ThrowAsync<BusinessException>(() => AddAsync("a", "javascript:alert(1)")))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantSystemUrlInvalid);
    }
}
