using System.Threading.Tasks;
using Apya.Platform.Features;
using Apya.Platform.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Apya.Platform.Web.Middleware;

/// <summary>
/// SALT OKUNUR HESAP KAPISI (deneme bitti ya da host kilitledi). GET dışı her isteği,
/// <see cref="ReadOnlyAllowedWrites"/>'ta değilse durdurur: API/AJAX → 403 + ABP hata gövdesi
/// (istemci betiği paket penceresini açar), klasik form → açıklama sayfası.
///
/// <para>Kapı TEK noktadır: izin tavanıyla yapılsaydı düğmeler gizlenir ("tıklayınca pakete"
/// anı kaybolur) ve bazı <c>.Default</c> izinleri yazmaya da izin verdiği için sızıntı kalırdı.</para>
///
/// <para>Bürünen host muaftır (destek işi; işlem zaten güvenlik kaydına düşer). Arka plan işleri
/// bu kapıdan geçmez — kiracı adına yazan işler kendileri bakar (ScheduledReportWorker).</para>
/// </summary>
public class ReadOnlyTenantMiddleware : IMiddleware, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IFeatureChecker _featureChecker;
    private readonly IStringLocalizer<PlatformResource> _l;

    public ReadOnlyTenantMiddleware(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IFeatureChecker featureChecker,
        IStringLocalizer<PlatformResource> l)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _featureChecker = featureChecker;
        _l = l;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        // Ucuz karar ÖNCE: okumalar ve izinli yazmalar bayrak okunmadan geçer.
        var decision = ReadOnlyRequestPolicy.Decide(
            context.Request.Method,
            context.Request.Path,
            ReadOnlyRequestPolicy.IsApiCall(context.Request));

        if (decision == ReadOnlyDecision.Pass || !await IsEnforcedAsync())
        {
            await next(context);
            return;
        }

        if (decision == ReadOnlyDecision.RedirectForm)
        {
            context.Response.Redirect(ReadOnlyRequestPolicy.ExplanationPath);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        // abp.ajax bu başlığı görünce gövdeyi abp.ajax.showError'a verir; apya-quota-upsell.js
        // kodu tanıyıp düz hata kutusu yerine paket penceresini açar.
        context.Response.Headers["_AbpErrorFormat"] = "true";
        await context.Response.WriteAsJsonAsync(new
        {
            error = new
            {
                code = PlatformDomainErrorCodes.SubscriptionReadOnly,
                message = _l[PlatformDomainErrorCodes.SubscriptionReadOnly].Value
            }
        });
    }

    private async Task<bool> IsEnforcedAsync()
    {
        if (_currentTenant.Id == null || !_currentUser.IsAuthenticated)
        {
            return false;
        }

        if (_currentUser.FindImpersonatorUserId() != null)
        {
            return false;
        }

        return await _featureChecker.IsEnabledAsync(PlatformFeatures.ReadOnly);
    }
}
