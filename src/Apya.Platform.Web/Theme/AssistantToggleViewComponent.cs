using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace Apya.Platform.Web.Theme;

/// <summary>Apya Asistan düğmesi; panel apya-assistant.js'tedir (#ApyaAssistantTrigger).</summary>
public class AssistantToggleViewComponent : AbpViewComponent
{
    public IViewComponentResult Invoke() => View();
}
