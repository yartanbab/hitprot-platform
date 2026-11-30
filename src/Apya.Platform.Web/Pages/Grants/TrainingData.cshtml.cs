using System.Text;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Öneri modeli eğitim verisi (Faz 6b): kaç kurumun izin verdiği, ne kadar olay biriktiği ve iki indirme —
/// anonim JSONL ile veri sözlüğü. İşleyici adları "Export…" ile başlar: indirme katmanı ekranı kilitlemez.
/// </summary>
[Authorize(PlatformPermissions.Grants.ExportTrainingData)]
public class TrainingDataModel : AbpPageModel
{
    private readonly IGrantTrainingDataAppService _trainingData;

    public TrainingDataModel(IGrantTrainingDataAppService trainingData)
    {
        _trainingData = trainingData;
    }

    public GrantTrainingDataSummaryDto Summary { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Summary = await _trainingData.GetSummaryAsync();
    }

    public async Task<IActionResult> OnGetExportJsonlAsync()
        => File(Encoding.UTF8.GetBytes(await _trainingData.GetJsonlAsync()), "application/x-ndjson",
            $"apya-oneri-verisi-{Clock.Now:yyyyMMdd}.jsonl");

    public async Task<IActionResult> OnGetExportDictionaryAsync()
        => File(Encoding.UTF8.GetBytes(await _trainingData.GetDictionaryAsync()), "application/json",
            $"apya-oneri-verisi-sozluk-{Clock.Now:yyyyMMdd}.json");
}
