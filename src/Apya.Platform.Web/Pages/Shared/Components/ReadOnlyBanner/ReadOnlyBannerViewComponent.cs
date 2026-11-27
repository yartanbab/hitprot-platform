using System.Threading.Tasks;
using Apya.Platform.Tenants;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Apya.Platform.Web.Components.ReadOnlyBanner;

/// <summary>
/// Salt okunur hesap şeridi — <c>LayoutHooks.Body.First</c> ile her sayfaya, bürünme şeridinin
/// ardından. Oturumsuz sayfalarda (giriş) ve host'ta hiçbir şey basmaz: uç <c>[Authorize]</c>
/// olduğu için önce bakılır. Bürünen host da görür (kapıdan muaf olsa da durumu bilmeli).
/// </summary>
public class ReadOnlyBannerViewComponent : AbpViewComponent
{
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly IReadOnlyStateAppService _readOnlyState;

    public ReadOnlyBannerViewComponent(
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IReadOnlyStateAppService readOnlyState)
    {
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _readOnlyState = readOnlyState;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (!_currentUser.IsAuthenticated || _currentTenant.Id == null)
        {
            return Content(string.Empty);
        }

        var state = await _readOnlyState.GetAsync();
        return state.IsReadOnly ? View(state) : Content(string.Empty);
    }
}
