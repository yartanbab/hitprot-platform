using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.Mvc.UI.Theme.Shared.Toolbars;
using Volo.Abp.Users;

namespace Apya.Platform.Web.Theme;

/// <summary>
/// Apya Asistan düğmesini sayfaya ekler (APL-1223); betik sağ alta taşır. Giriş yapmış herkese, danışmana (host) da:
/// canlı rakam ve liste cevapları kurum yoksa kendiliğinden atlanır, izinler her soruda ayrıca denetlenir.
/// </summary>
public class AssistantToggleToolbarContributor : IToolbarContributor
{
    public Task ConfigureToolbarAsync(IToolbarConfigurationContext context)
    {
        if (context.Toolbar.Name == StandardToolbars.Main
            && context.ServiceProvider.GetRequiredService<ICurrentUser>().IsAuthenticated)
        {
            context.Toolbar.Items.Add(new ToolbarItem(typeof(AssistantToggleViewComponent)));
        }

        return Task.CompletedTask;
    }
}
