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

/// <summary>
/// Hibe dosyasının kendi sayfası olmayan bölümleri: Özet (firma), Fikir ve görüşme, Başvuru kaydı,
/// Proje planı. Başvuru kaydı doğmamış dosyada Karar, Belgeler ve Raporlar'ın ön izlemesi de buradadır.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class FileModel : PlatformPageModel
{
    private readonly IGrantFileAppService _files;

    public FileModel(IGrantFileAppService files)
    {
        _files = files;
    }

    [BindProperty(SupportsGet = true)]
    public Guid? Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? InterestId { get; set; }

    [BindProperty(SupportsGet = true)]
    public GrantFileSection Section { get; set; }

    public GrantFileHeaderDto Header { get; private set; } = null!;
    public GrantFileSummaryDto? Summary { get; private set; }
    public GrantFileIdeaDto? Idea { get; private set; }
    public GrantFileRecordDto? Record { get; private set; }
    public List<GrantFileRequirementDto>? Requirements { get; private set; }

    public bool IsSectionEnabled => Header.Sections.First(s => s.Section == Section).IsEnabled;

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id == null && InterestId == null)
        {
            return Redirect(CurrentTenant.Id == null ? "/Grants/Applications" : "/Grants/MyApplications");
        }

        var key = new GrantFileKeyInput { ApplicationId = Id, InterestId = InterestId };
        try
        {
            Header = await _files.GetHeaderAsync(key);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        // İlgi bağlantısı süreç açıldıktan sonra da çalışır; kendi sayfası olan bölüm orada açılır.
        var canOpenHostDetail = CurrentTenant.Id == null
                                && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Edit);
        var url = GrantFileHeaderViewModel.UrlOf(Section, Header.ApplicationId, Header.InterestId, canOpenHostDetail);
        if (Header.ApplicationId.HasValue && (Id == null || !url.StartsWith("/Grants/File", StringComparison.Ordinal)))
        {
            return Redirect(url);
        }

        switch (Section)
        {
            case GrantFileSection.Ozet:
                Summary = await _files.GetSummaryAsync(key);
                // Süreç açılmadan önce dosyadaki tek hareket görüşme ve danışmanın yanıtıdır.
                if (Header.ApplicationId == null) { Idea = await _files.GetIdeaAsync(key); }
                break;
            case GrantFileSection.FikirVeGorusme:
                Idea = await _files.GetIdeaAsync(key);
                break;
            case GrantFileSection.BasvuruKaydi:
                Record = await _files.GetRecordAsync(key);
                break;
            case GrantFileSection.Belgeler:
                Requirements = await _files.GetRequirementsAsync(key);
                break;
        }
        return Page();
    }
}
