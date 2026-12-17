using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;
using Volo.Abp.Users;

namespace Apya.Platform.Web.Theme;

/// <summary>
/// Apya Asistan düğmesini sayfaya ekler (APL-1223); betik sağ alta taşır. Yalnız kurum kullanıcısına: hazır cevaplar
/// kurum ekranlarını anlatır, danışmanın (host) menüsü farklıdır.
/// </summary>
public class AssistantToggleToolbarContributor : IToolbarContributor
{
    public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name == StandardToolbars.Main
            && context.ServiceProvider.GetRequiredService<ICurrentUser>().TenantId != null)
        {
            context.Toolbar.Items.Add(new ToolbarItem(typeof(AssistantToggleViewComponent)));
        }

        return Task.CompletedTask;
    }
}
