using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Export;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// 6a · Kiracı · Hibe dosyalarım. Host tarafındaki karşılığı <see cref="ApplicationsModel"/>.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class MyApplicationsModel : PlatformPageModel
{
    public void OnGet()
    {
    }

    /// <summary>Firmanın hibe dosyaları (.xlsx). <paramref name="filter"/> ekrandaki süzgeç: <see cref="GrantFileListGroup"/> adı ya da boş.</summary>
    public async Task<IActionResult> OnGetExcelAsync(string? filter,
        [FromServices] IGrantFileAppService files, [FromServices] IGrantMyApplicationsAppService myApplications)
    {
        var rows = GrantFileExport.Filter(await files.GetListAsync(), filter);
        var applications = (await myApplications.GetAsync()).Items.ToDictionary(i => i.Id);
        GrantMyApplicationRowDto? Application(GrantFileListItemDto f) =>
            f.ApplicationId is { } id ? applications.GetValueOrDefault(id) : null;

        var columns = new List<ExcelColumn<GrantFileListItemDto>>
        {
            new(L["Export:Col:Program"], f => f.GrantName),
            new(L["Export:Col:Issuer"], f => f.Issuer),
            new(L["Export:Col:Period"], f => f.Period),
            new(L["Export:Col:Stage"], f => GrantFileExport.Phase(f, L)),
            new(L["Export:Col:Status"], f => L[$"Grants:File:Detail:{f.Detail}"].Value),
            new(L["Grants:File:Who"], f => GrantFileExport.Party(f, L)),
            new(L["Export:Col:DueDate"], f => f.Next.DueDate, "dd.MM.yyyy"),
            new(L["Export:Col:Amount"], f => Application(f)?.Amount),
            new(L["Export:Col:Currency"], f => Application(f)?.AmountCurrency),
            new(L["Export:Col:SubmittedAt"], f => f.SubmittedAt, "dd.MM.yyyy"),
            new(L["Export:Col:Collected"], f => Application(f)?.CollectedAmount),
            new(L["Export:Col:Consultant"], f => Application(f)?.AssignedUserName),
        };

        var name = L["Export:MyGrantApplications:Name"].Value;
        return this.TableFile(name, columns, rows);
    }
}
