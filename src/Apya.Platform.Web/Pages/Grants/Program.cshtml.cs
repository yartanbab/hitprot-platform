using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Program künyesi: hibe programının merkezdeki tek tanımı. Bölümler birlikte çizilir, sekme
/// istemcide değişir. Firma ve "Künyeyi yönet" izni olmayan danışman aynı sayfayı salt okunur görür.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class ProgramModel : PlatformPageModel
{
    public static readonly string[] Tabs = { "general", "systems", "tasks", "documents" };

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IGrantProgramProfileAppService _programs;

    public ProgramModel(IGrantProgramProfileAppService programs)
    {
        _programs = programs;
    }

    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    public GrantProgramProfileDto Program { get; private set; } = null!;

    public bool IsHost => CurrentTenant.Id == null;

    public async Task<IActionResult> OnGetAsync()
    {
        Tab = Tabs.Contains(Tab) ? Tab : Tabs[0];
        try
        {
            Program = await _programs.GetAsync(Id);
            return Page();
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
    }

    /// <summary>İsterler tablosunun satırları. Null değer ekranda "Girilmemiş" yazılır.</summary>
    public IEnumerable<(string Key, string? Value)> Fields()
    {
        var p = Program;
        yield return ("SupportRate", p.SupportRatePercent.HasValue
            ? "%" + p.SupportRatePercent
            : p.SupportRateUnspecified ? L["Grants:Parameters:NotInAnnouncement"].Value : null);
        yield return ("MaxAmount", p.MaxAmount > 0 ? Money(p.MaxAmount.Value) : null);
        yield return ("MinAmount", p.MinAmount > 0 ? Money(p.MinAmount.Value) : null);
        yield return ("Duration", p.ProjectDurationMonths.HasValue
            ? L["Grants:File:Summary:Months", p.ProjectDurationMonths.Value].Value
            : p.ProjectDurationUnspecified ? L["Grants:Parameters:NotInAnnouncement"].Value : null);
        yield return ("Advance", L[p.HasAdvancePayment ? "Grants:Program:Advance:Yes" : "Grants:Program:Advance:No"].Value);
        yield return ("Guarantee", L[p.RequiresGuaranteeLetter ? "Grants:Program:Guarantee:Yes" : "Grants:Program:Guarantee:No"].Value);
        yield return ("Applicants", Applicants());
        yield return ("Region", Region());
        yield return ("Sector", p.Sectors.Count > 0 ? string.Join(", ", p.Sectors) : null);
    }

    private string Money(decimal value) => value.ToString("N0", Tr) + " " + Program.Currency;

    private string Applicants()
    {
        if (Program.ClosedToPlatformApplicants) { return L["Grants:OrgType:Closed"].Value; }
        if (Program.EligibleApplicantTypes == 0) { return L["Grants:Program:Applicants:Any"].Value; }
        return string.Join(", ", Enum.GetValues<OrganizationType>()
            .Where(t => (Program.EligibleApplicantTypes & t.ToMaskBit()) != 0)
            .Select(t => L["Grants:OrgType:" + t].Value));
    }

    private string? Region()
    {
        var provinces = Program.Provinces.Count > 0 ? string.Join(", ", Program.Provinces) : null;
        if (Program.GeographicScope == GrantGeographicScope.Belirtilmemis) { return provinces; }
        var scope = L["Grants:GeographicScope:" + Program.GeographicScope].Value;
        return provinces == null ? scope : scope + ": " + provinces;
    }
}
