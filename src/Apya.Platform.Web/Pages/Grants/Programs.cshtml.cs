using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Çağrılar › Programlar: katalogdaki bütün programlar, kuruma göre gruplu. Grants.Edit yalnız merkezde verilir.</summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class ProgramsModel : PlatformPageModel
{
    private readonly IGrantProgramProfileAppService _programs;

    public ProgramsModel(IGrantProgramProfileAppService programs)
    {
        _programs = programs;
    }

    public List<GrantProgramListItemDto> Programs { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Programs = await _programs.GetListAsync();
    }
}
