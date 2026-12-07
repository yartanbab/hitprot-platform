using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Apya.Platform.Settings;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace Apya.Platform.Web.Transfer;

/// <summary>
/// İçe/dışa aktarmanın erişim kuralı. Aktarım YALNIZ host oturumunda vardır (ürün kararı 2026-12-07):
/// kurum oturumunda — sistem yöneticisi kuruma bürünmüş olsa da — hiçbir aktarım ucu çalışmaz ve
/// düğmesi basılmaz. Host'ta "tek anahtar" geçerlidir: anahtar KAPALIYKEN (varsayılan) aktarım
/// izinleri denetlenmez, modülü gören dışa, modülde kayıt açabilen içe aktarır; host anahtarı
/// açtığında her işlem ayrıca ilgili aktarım iznini ister (<see cref="PlatformPermissions.DataTransfer"/>).
/// </summary>
public class TransferAccess : ITransientDependency
{
    private readonly ISettingProvider _settings;
    private readonly IAuthorizationService _authorization;
    private readonly ICurrentTenant _currentTenant;

    public TransferAccess(ISettingProvider settings, IAuthorizationService authorization, ICurrentTenant currentTenant)
    {
        _settings = settings;
        _authorization = authorization;
        _currentTenant = currentTenant;
    }

    // Ayar yalnız genel (host) sağlayıcıdan okunur; varsayılan değer zincirde olmadığı için açıkça verilir.
    public Task<bool> IsEnforcedAsync()
        => _settings.GetAsync(PlatformSettings.DataTransfer.EnforcePermissions, false);

    public async Task<bool> IsGrantedAsync(string permission)
        => _currentTenant.Id == null && (!await IsEnforcedAsync() || await _authorization.IsGrantedAsync(permission));

    public Task<bool> CanAsync(TransferDirection direction)
        => IsGrantedAsync(direction == TransferDirection.Export
            ? PlatformPermissions.DataTransfer.Export
            : PlatformPermissions.DataTransfer.Import);
}
