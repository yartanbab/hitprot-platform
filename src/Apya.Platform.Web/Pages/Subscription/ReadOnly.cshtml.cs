using System.Threading.Tasks;
using Apya.Platform.Tenants;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Apya.Platform.Web.Pages.Subscription;

/// <summary>
/// Salt okunur hesapta KLASİK form gönderiminin yönlendirildiği sayfa
/// (<c>ReadOnlyRequestPolicy.ExplanationPath</c>). Paketim'in aksine yalnız oturum ister:
/// izni olmayan kullanıcı da buraya düşer.
/// </summary>
[Authorize]
public class ReadOnlyModel : AbpPageModel
{
    private readonly IReadOnlyStateAppService _readOnlyState;

    public ReadOnlyModel(IReadOnlyStateAppService readOnlyState)
    {
        _readOnlyState = readOnlyState;
    }

    public ReadOnlyStateDto State { get; private set; } = new();

    public async Task OnGetAsync()
    {
        State = await _readOnlyState.GetAsync();
    }
}
