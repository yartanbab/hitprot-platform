using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;

namespace Apya.Platform.Web.Pages.Projects;

/// <summary>Faz 3 · Proje durumunu değiştirme penceresi. Kapalı projeyi açarken gerekçe zorunlu.</summary>
[Authorize(PlatformPermissions.Projects.Edit)]
public class ChangeStatusModalModel : AbpPageModel
{
    private readonly IProjectAppService _projectAppService;

    [HiddenInput]
    [BindProperty(SupportsGet = true)]
    public Guid ProjectId { get; set; }

    [BindProperty]
    public ProjectStatus Status { get; set; }

    [BindProperty]
    [StringLength(Project.MaxStatusReasonLength)]
    public string? Reason { get; set; }

    public ProjectStatus CurrentStatus { get; set; }
    public string ProjectName { get; set; } = string.Empty;

    public List<SelectListItem> StatusOptions { get; } = new()
    {
        new("Planlandı", nameof(ProjectStatus.Planned)),
        new("Devam ediyor", nameof(ProjectStatus.Active)),
        new("Beklemede", nameof(ProjectStatus.OnHold)),
        new("Kapandı", nameof(ProjectStatus.Closed))
    };

    public ChangeStatusModalModel(IProjectAppService projectAppService)
    {
        _projectAppService = projectAppService;
    }

    public virtual async Task<IActionResult> OnGetAsync()
    {
        var project = await _projectAppService.GetAsync(ProjectId);
        ProjectName = project.Name;
        CurrentStatus = project.Status;
        Status = project.Status;
        return Page();
    }

    public virtual async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _projectAppService.ChangeStatusAsync(ProjectId, new ChangeProjectStatusDto { Status = Status, Reason = Reason });
        return NoContent();
    }
}
