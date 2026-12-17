using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Domain.Entities;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Hibe veren kurum: adresleri ve programları. Grants.Edit yalnız merkezde verilir.</summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class IssuerModel : PlatformPageModel
{
    private readonly IGrantIssuerAppService _issuers;
    private readonly IGrantStageTemplateAppService _templates;

    public IssuerModel(IGrantIssuerAppService issuers, IGrantStageTemplateAppService templates)
    {
        _issuers = issuers;
        _templates = templates;
    }

    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    public GrantIssuerDetailDto Issuer { get; private set; } = null!;

    /// <summary>Birleştirilebilecek diğer kurumlar; düzenleme izni yoksa boş.</summary>
    public List<GrantIssuerDto> Others { get; private set; } = new();

    /// <summary>Şablonsuz programlara bağlanabilecek şablonlar; düzenleme izni ya da şablonsuz program yoksa boş.</summary>
    public List<GrantStageTemplateDto> Templates { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        try
        {
            Issuer = await _issuers.GetAsync(Id);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        if (Issuer.CanEdit) { Others = (await _issuers.GetListAsync()).Where(i => i.Id != Id).ToList(); }
        if (Issuer is { CanEdit: true, ProgramsWithoutTemplate: > 0 }) { Templates = await _templates.GetListAsync(); }
        return Page();
    }
}
