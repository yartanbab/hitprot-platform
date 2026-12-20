using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages;
using Apya.Platform.Web.Transfer;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Programlar › Geçmiş verisi: veri setinin aktarımı ve katalogla eşlenmesi. Grants.Edit yalnız merkezde
/// verilir; aktarma ve eşleme ayrıca "Künyeyi yönet" iznini ister.
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class HistoryModel : PlatformPageModel
{
    private readonly IGrantHistoryAppService _history;

    public HistoryModel(IGrantHistoryAppService history)
    {
        _history = history;
    }

    public GrantHistoryBoardDto Board { get; private set; } = null!;
    public bool CanManage { get; private set; }

    public async Task OnGetAsync()
    {
        CanManage = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.ManageCatalog);
        Board = await _history.GetBoardAsync();
    }

    public async Task<IActionResult> OnPostImportAsync(IFormFile? file)
    {
        await AuthorizationService.CheckAsync(PlatformPermissions.Grants.ManageCatalog);
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException(L["Grants:ProgramFiles:NoFile"]);
        }

        using var reader = new StreamReader(file.OpenReadStream());
        var import = await _history.ImportAsync(new ImportGrantHistoryInput
        {
            FileName = Path.GetFileName(file.FileName),
            Json = await reader.ReadToEndAsync()
        });

        TransferReport.Set(HttpContext, new TransferReport
        {
            FileName = import.FileName,
            Format = TransferReport.FormatOf(import.FileName),
            TotalRows = import.ProgramCount,
            SucceededRows = import.ProgramCount
        });
        // İşlem geçmişi başarıyı "ok" alanından okur.
        return new JsonResult(new { ok = true, import.ProgramCount, import.AddedCount, import.RemovedCount });
    }

    /// <summary>Seçeneğin listedeki metni. Ad ve kurum birlikte tekildir; betik kimliği bu metinden bulur.</summary>
    public string Label(GrantHistoryProgramDto program) =>
        $"{program.Name} · {program.Funder} · {L["Grants:History:Winners", program.WinnerCount].Value}";
}
