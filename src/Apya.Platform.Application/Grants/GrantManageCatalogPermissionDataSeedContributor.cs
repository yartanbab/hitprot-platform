using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Apya.Platform.Settings;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;

namespace Apya.Platform.Grants;

/// <summary>
/// <see cref="PlatformPermissions.Grants.ManageCatalog"/> iznini, bugün hibe programı yazabilen
/// <b>her host rolüne ve kullanıcısına</b> verir (ürün kararı 2026-12-14: yayın günü kimsenin yetkisi
/// daralmaz; künyeyi yalnız okuyacak danışman rolleri SONRA ayrılır).
///
/// <para>Ölçü <c>Create</c>, <c>Edit</c> ya da <c>Delete</c> izinlerinden birinin bulunmasıdır. Katalog
/// uçları yeni izni bunların ÜSTÜNE istediği için telafi kimsenin yetkisini genişletmez de.</para>
///
/// <para>🔴 BİR KEZ koşar (<see cref="PlatformSettings.Backfills.GrantManageCatalogGranted"/>): bir
/// rolden bilerek kaldırılan izin sonraki yayında geri gelmemeli. İzin host'a özeldir, kiracılar
/// dolaşılmaz.</para>
/// </summary>
public class GrantManageCatalogPermissionDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private static readonly string[] Permissions = { PlatformPermissions.Grants.ManageCatalog };

    private static readonly string[] WritePermissions =
    {
        PlatformPermissions.Grants.Create,
        PlatformPermissions.Grants.Edit,
        PlatformPermissions.Grants.Delete
    };

    private readonly IPermissionDataSeeder _permissionDataSeeder;
    private readonly IPermissionGrantRepository _grantRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ISettingManager _settingManager;

    public GrantManageCatalogPermissionDataSeedContributor(
        IPermissionDataSeeder permissionDataSeeder,
        IPermissionGrantRepository grantRepository,
        ICurrentTenant currentTenant,
        ISettingManager settingManager)
    {
        _permissionDataSeeder = permissionDataSeeder;
        _grantRepository = grantRepository;
        _currentTenant = currentTenant;
        _settingManager = settingManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId != null)
        {
            return;
        }

        var done = await _settingManager.GetOrNullGlobalAsync(PlatformSettings.Backfills.GrantManageCatalogGranted);
        if (done == "true")
        {
            return;
        }

        using (_currentTenant.Change(null))
        {
            var holders = (await _grantRepository.GetListAsync())
                .Where(g => WritePermissions.Contains(g.Name))
                .Select(g => (g.ProviderName, g.ProviderKey))
                .Distinct();

            foreach (var (providerName, providerKey) in holders)
            {
                await _permissionDataSeeder.SeedAsync(providerName, providerKey, Permissions, null);
            }
        }

        await _settingManager.SetGlobalAsync(PlatformSettings.Backfills.GrantManageCatalogGranted, "true");
    }
}
