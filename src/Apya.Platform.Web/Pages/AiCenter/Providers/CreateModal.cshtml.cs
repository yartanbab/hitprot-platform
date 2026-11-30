using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Ai.Providers;
using Apya.Platform.Ai.Providers.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Apya.Platform.Web.Pages.AiCenter.Providers;

[Authorize]
public class CreateModalModel : AbpPageModel
{
    private readonly IAiProviderAppService _aiProviderAppService;

    [BindProperty]
    public CreateUpdateAiProviderConfigDto Config { get; set; } = new();

    public List<SelectListItem> Providers { get; set; } = new();

    public CreateModalModel(IAiProviderAppService aiProviderAppService)
    {
        _aiProviderAppService = aiProviderAppService;
    }

    public void OnGet()
    {
        LoadProviders();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await _aiProviderAppService.CreateAsync(Config);
        return NoContent();
    }

    /// <summary>"Kendi modelimiz" (OpenAI uyumlu uç) yalnız host'ta tanımlanır; kurum seçeneği hiç görmez.</summary>
    public bool IsHost => CurrentTenant.Id == null;

    private void LoadProviders()
    {
        Providers = Enum.GetValues<AiProviderType>()
            .Where(v => IsHost || v != AiProviderType.OpenAiCompatible)
            .Select(v => new SelectListItem(v.ToString(), ((int)v).ToString()))
            .ToList();
    }
}
