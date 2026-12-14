using System;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Permissions;
using Apya.Platform.Settings;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Tenants;

/// <summary>
/// "Künyeyi yönet" izni (<see cref="PlatformPermissions.Grants.ManageCatalog"/>) kurulu sisteme nasıl
/// ulaşır (ürün kararı 2026-12-14): hibe programı yazabilen her host rolü VE kullanıcısı alır, yalnız
/// görüntüleyen almaz; telafi yalnız bir kez koşar.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantManageCatalogBackfill_Tests : PlatformEntityFrameworkCoreTestBase
{
    private const string Permission = PlatformPermissions.Grants.ManageCatalog;

    private readonly IPermissionGrantRepository _grantRepository;
    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly GrantManageCatalogPermissionDataSeedContributor _seeder;

    public GrantManageCatalogBackfill_Tests()
    {
        _grantRepository = GetRequiredService<IPermissionGrantRepository>();
        _permissionDataSeeder = GetRequiredService<IPermissionDataSeeder>();
        _seeder = GetRequiredService<GrantManageCatalogPermissionDataSeedContributor>();
    }

    private Task GiveAsync(string provider, string key, params string[] permissions)
        => WithUnitOfWorkAsync(() => _permissionDataSeeder.SeedAsync(provider, key, permissions, null));

    private Task<bool> HasAsync(string provider, string key)
        => WithUnitOfWorkAsync(async () => await _grantRepository.FindAsync(Permission, provider, key) != null);

    private Task SeedAsHostAsync() => WithUnitOfWorkAsync(() => _seeder.SeedAsync(new DataSeedContext()));

    /// <summary>Test barındırıcısı açılışta tohumlayıcıları bir kez koşturur; işaret zaten "yapıldı"dır.</summary>
    private Task ResetBackfillFlagAsync() => WithUnitOfWorkAsync(() =>
        GetRequiredService<ISettingManager>().SetGlobalAsync(PlatformSettings.Backfills.GrantManageCatalogGranted, null));

    [Fact]
    public async Task Yazabilen_rol_ve_kullanici_izni_alir_yalniz_goren_almaz()
    {
        var userId = Guid.NewGuid().ToString();
        await GiveAsync("R", "kunye-duzenler", PlatformPermissions.Grants.Default, PlatformPermissions.Grants.Edit);
        await GiveAsync("R", "kunye-yalniz-siler", PlatformPermissions.Grants.Default, PlatformPermissions.Grants.Delete);
        await GiveAsync("R", "kunye-yalniz-gorur", PlatformPermissions.Grants.Default);
        await GiveAsync("U", userId, PlatformPermissions.Grants.Create);
        await ResetBackfillFlagAsync();

        await SeedAsHostAsync();

        (await HasAsync("R", "kunye-duzenler")).ShouldBeTrue();
        (await HasAsync("R", "kunye-yalniz-siler")).ShouldBeTrue("programı silebiliyordu, silebilmeye devam etmeli");
        (await HasAsync("U", userId)).ShouldBeTrue("izin doğrudan kullanıcıya verilmiş olabilir");
        (await HasAsync("R", "kunye-yalniz-gorur")).ShouldBeFalse();
    }

    [Fact]
    public async Task Rolden_kaldirilan_izin_sonraki_yayinda_geri_gelmez()
    {
        await GiveAsync("R", "kunye-tek-sefer", PlatformPermissions.Grants.Edit);
        await ResetBackfillFlagAsync();
        await SeedAsHostAsync();

        await WithUnitOfWorkAsync(async () =>
        {
            var grant = await _grantRepository.FindAsync(Permission, "R", "kunye-tek-sefer");
            await _grantRepository.DeleteAsync(grant!, autoSave: true);
        });
        await SeedAsHostAsync();

        (await HasAsync("R", "kunye-tek-sefer")).ShouldBeFalse();
    }
}
