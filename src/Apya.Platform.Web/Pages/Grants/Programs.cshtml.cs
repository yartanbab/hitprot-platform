using System.Collections.Generic;
using System.Linq;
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
    private readonly IGrantIssuerAppService _issuers;

    public ProgramsModel(IGrantProgramProfileAppService programs, IGrantIssuerAppService issuers)
    {
        _programs = programs;
        _issuers = issuers;
    }

    /// <summary>Programı olmayan kurum da listelenir. Kurumu girilmemiş programlar sonda, kurumsuz grupta durur.</summary>
    public List<(GrantIssuerDto? Issuer, List<GrantProgramListItemDto> Programs)> Groups { get; private set; } = new();

    /// <summary>"Kurum ekle" yalnız künye iznine basılır.</summary>
    public bool CanManage { get; private set; }

    public async Task OnGetAsync()
    {
        CanManage = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.ManageCatalog);
        var programs = (await _programs.GetListAsync()).ToLookup(p => p.IssuerId);
        Groups = (await _issuers.GetListAsync())
            .Select(i => ((GrantIssuerDto?)i, programs[i.Id].ToList())).ToList();
        if (programs[null].Any()) { Groups.Add((null, programs[null].ToList())); }
    }
}
