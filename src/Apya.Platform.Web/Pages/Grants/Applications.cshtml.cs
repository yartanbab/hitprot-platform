using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Export;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

[Authorize(PlatformPermissions.Grants.Edit)]
public class ApplicationsModel : PlatformPageModel
{
    public void OnGet()
    {
    }

    /// <summary>Bütün firmaların hibe dosyaları (.xlsx). <paramref name="filter"/> ekrandaki süzgeç: <see cref="GrantFileListGroup"/> adı ya da boş.</summary>
    public async Task<IActionResult> OnGetExcelAsync(string? filter, [FromServices] IGrantFileAppService files)
    {
        var rows = GrantFileExport.Filter(await files.GetListAsync(), filter);
        var columns = new List<ExcelColumn<GrantFileListItemDto>>
        {
            new(L["Export:Col:Firm"], f => f.FirmName),
            new(L["Export:Col:Program"], f => f.GrantName),
            new(L["Export:Col:Period"], f => f.Period),
            new(L["Export:Col:Stage"], f => GrantFileExport.Phase(f, L)),
            new(L["Export:Col:Status"], f => L[$"Grants:File:Detail:{f.Detail}"].Value),
            new(L["Grants:File:Who"], f => GrantFileExport.Party(f, L)),
            new(L["Export:Col:DueDate"], f => f.Next.DueDate, "dd.MM.yyyy"),
            new(L["Export:Col:AppliedDate"], f => f.AppliedDate, "dd.MM.yyyy"),
            new(L["Export:Col:ApprovedAmount"], f => f.ApprovedAmount),
            new(L["Export:Col:Currency"], f => f.ApprovedAmount.HasValue ? f.Currency : null),
        };

        var name = L["Export:GrantApplications:Name"].Value;
        return this.TableFile(name, columns, rows);
    }
}
