using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Host · Öneri karnesi: kurumların önerilere tepkisi. Kiracı verisini saydığı için yalnız host; kiracı
/// "Bugün"e yönlenir, servis ayrıca host bağlamı denetler. Salt okunur.
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class LearningBoardModel : PlatformPageModel
{
    private readonly IGrantLearningBoardAppService _board;

    public LearningBoardModel(IGrantLearningBoardAppService board)
    {
        _board = board;
    }

    public GrantLearningBoardDto Board { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int days = 180)
    {
        if (CurrentTenant.Id != null)
        {
            return Redirect("/Grants/Today");
        }

        Board = await _board.GetAsync(days);
        return Page();
    }
}
