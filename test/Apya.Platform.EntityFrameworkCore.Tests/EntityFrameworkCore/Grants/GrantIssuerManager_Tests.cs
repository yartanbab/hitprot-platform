using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>Kurum kaydı: programın metni kayda bağlanır, ad tektir, birleştirme programı ve adresi kaybetmez.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantIssuerManager_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..6];

    private GrantIssuerManager Manager => GetRequiredService<GrantIssuerManager>();
    private IRepository<GrantIssuer, Guid> Issuers => GetRequiredService<IRepository<GrantIssuer, Guid>>();
    private IRepository<GrantIssuerSystem, Guid> Systems => GetRequiredService<IRepository<GrantIssuerSystem, Guid>>();
    private IRepository<Grant, Guid> Grants => GetRequiredService<IRepository<Grant, Guid>>();

    private Task<GrantIssuer> CreateIssuerAsync(string name) => WithUnitOfWorkAsync(
        () => Manager.CreateAsync($"{name} {_suffix}", GrantIssuerKind.Kamu, GrantIssuerOrigin.Elle));

    private Task<Grant> InsertUnlinkedAsync(string issuer, Guid? tenantId = null) => WithUnitOfWorkAsync(
        () => Grants.InsertAsync(new Grant(Guid.NewGuid(), "Program", issuer, 0m, 0) { TenantId = tenantId }));

    private Task<Guid> InsertLinkedAsync(string issuer, GrantIssuerOrigin origin = GrantIssuerOrigin.Elle) => WithUnitOfWorkAsync(async () =>
    {
        var grant = new Grant(Guid.NewGuid(), "Program", issuer, 0m, 0);
        await Manager.LinkAsync(grant, origin);
        await Grants.InsertAsync(grant);
        return grant.Id;
    });

    private Task<Grant> GetGrantAsync(Guid id) => WithUnitOfWorkAsync(() => Grants.GetAsync(id));

    [Fact]
    public async Task Program_yazim_farkina_ragmen_var_olan_kuruma_baglanir_ve_adini_alir()
    {
        var issuer = await CreateIssuerAsync("Kalkınma Ajansı");

        var grant = await GetGrantAsync(await InsertLinkedAsync($"KALKINMA  AJANSI ({_suffix})"));

        grant.IssuerId.ShouldBe(issuer.Id);
        grant.Issuer.ShouldBe(issuer.Name);
    }

    [Fact]
    public async Task Taramada_ilk_kez_gorulen_kurum_onay_bekler_onaylaninca_beklemez()
    {
        var grant = await GetGrantAsync(await InsertLinkedAsync("Yeni Kurum " + _suffix, GrantIssuerOrigin.Tarama));

        var issuer = await WithUnitOfWorkAsync(() => Issuers.GetAsync(grant.IssuerId!.Value));
        issuer.IsPendingApproval.ShouldBeTrue();
        issuer.Approve();
        issuer.IsPendingApproval.ShouldBeFalse();
    }

    [Fact]
    public async Task Ayni_ad_ikinci_kez_acilamaz()
    {
        await CreateIssuerAsync("Tekil Kurum");

        (await Should.ThrowAsync<BusinessException>(() => CreateIssuerAsync("tekil  kurum")))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantIssuerNameDuplicate);
    }

    [Fact]
    public async Task Ad_degisince_programin_kurum_metni_de_degisir()
    {
        var issuer = await CreateIssuerAsync("Eski Ad");
        var grantId = await InsertLinkedAsync(issuer.Name);

        await WithUnitOfWorkAsync(async () => await Manager.RenameAsync(await Issuers.GetAsync(issuer.Id), "Yeni Ad " + _suffix));

        (await GetGrantAsync(grantId)).Issuer.ShouldBe("Yeni Ad " + _suffix);
    }

    [Fact]
    public async Task Birlestirme_programi_ve_hedefte_olmayan_adresi_tasir()
    {
        var source = await CreateIssuerAsync("Kaynak");
        var target = await CreateIssuerAsync("Hedef");
        var grantId = await InsertLinkedAsync(source.Name);
        await WithUnitOfWorkAsync(() => Systems.InsertManyAsync(
        [
            new GrantIssuerSystem(Guid.NewGuid(), target.Id, GrantSystemPurpose.Basvuru, "Hedef basvuru", null),
            new GrantIssuerSystem(Guid.NewGuid(), source.Id, GrantSystemPurpose.Basvuru, "Kaynak basvuru", null),
            new GrantIssuerSystem(Guid.NewGuid(), source.Id, GrantSystemPurpose.Raporlama, "Kaynak rapor", null)
        ]));

        await WithUnitOfWorkAsync(async () => await Manager.MergeAsync(await Issuers.GetAsync(source.Id), await Issuers.GetAsync(target.Id)));

        (await GetGrantAsync(grantId)).IssuerId.ShouldBe(target.Id);
        (await WithUnitOfWorkAsync(() => Issuers.FindAsync(source.Id))).ShouldBeNull();
        (await WithUnitOfWorkAsync(() => Systems.GetListAsync(s => s.IssuerId == target.Id))).Select(s => s.Name)
            .ShouldBe(new[] { "Hedef basvuru", "Kaynak rapor" }, ignoreOrder: true);
    }

    [Fact]
    public async Task Programi_olan_kurum_silinmez_olmayan_adresleriyle_silinir()
    {
        var used = await CreateIssuerAsync("Dolu");
        await InsertLinkedAsync(used.Name);
        var empty = await CreateIssuerAsync("Bos");
        await WithUnitOfWorkAsync(() => Systems.InsertAsync(
            new GrantIssuerSystem(Guid.NewGuid(), empty.Id, GrantSystemPurpose.Basvuru, "Adres", null)));

        (await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(
                async () => await Manager.DeleteAsync(await Issuers.GetAsync(used.Id)))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantIssuerHasPrograms);
        await WithUnitOfWorkAsync(async () => await Manager.DeleteAsync(await Issuers.GetAsync(empty.Id)));

        (await WithUnitOfWorkAsync(() => Systems.AnyAsync(s => s.IssuerId == empty.Id))).ShouldBeFalse();

        // Silinen kurumun adı yeniden kullanılabilir.
        (await CreateIssuerAsync("Bos")).Id.ShouldNotBe(empty.Id);
    }

    [Fact]
    public async Task Geri_doldurma_yazimlari_tek_kurumda_toplar_ikinci_kosuda_degistirmez()
    {
        var common = await InsertUnlinkedAsync("Ortak Kurum " + _suffix);
        await InsertUnlinkedAsync("Ortak Kurum " + _suffix);
        var variant = await InsertUnlinkedAsync("ORTAK  KURUM " + _suffix);
        var tenantOwned = await InsertUnlinkedAsync("Ortak Kurum " + _suffix, Guid.NewGuid());
        var seeder = GetRequiredService<GrantIssuerBackfillDataSeedContributor>();

        await WithUnitOfWorkAsync(() => seeder.SeedAsync(new DataSeedContext()));
        var issuerId = (await GetGrantAsync(common.Id)).IssuerId.ShouldNotBeNull();
        var issuerCount = await WithUnitOfWorkAsync(() => Issuers.GetCountAsync());
        await WithUnitOfWorkAsync(() => seeder.SeedAsync(new DataSeedContext()));

        var linked = await GetGrantAsync(variant.Id);
        linked.IssuerId.ShouldBe(issuerId);
        linked.Issuer.ShouldBe("Ortak Kurum " + _suffix, "en çok kullanılan yazım kurumun adıdır");
        (await WithUnitOfWorkAsync(() => Issuers.GetAsync(issuerId))).IsPendingApproval.ShouldBeFalse();
        (await WithUnitOfWorkAsync(() => Issuers.GetCountAsync())).ShouldBe(issuerCount);

        var filter = GetRequiredService<IDataFilter<Volo.Abp.MultiTenancy.IMultiTenant>>();
        using (filter.Disable())
        {
            (await GetGrantAsync(tenantOwned.Id)).IssuerId.ShouldBeNull("kurum yalnız merkezin kataloğundadır");
        }
    }
}
