using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Storage;
using Apya.Platform.Web.Pages;
using Apya.Platform.Web.Services;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Program künyesi: hibe programının merkezdeki tek tanımı. Bölümler birlikte çizilir, sekme
/// istemcide değişir. Firma ve "Künyeyi yönet" izni olmayan danışman aynı sayfayı salt okunur görür.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class ProgramModel : PlatformPageModel
{
    public static readonly string[] Tabs = { "general", "systems", "files", "tasks", "documents" };

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IGrantProgramProfileAppService _programs;
    private readonly IGrantProgramFileAppService _files;
    private readonly IGrantStageTemplateAppService _templates;
    private readonly IGrantHistoryAppService _history;
    private readonly IUploadedFileStorage _fileStorage;
    private readonly IUploadedFileRootFolderProvider _rootFolderProvider;

    public ProgramModel(
        IGrantProgramProfileAppService programs,
        IGrantProgramFileAppService files,
        IGrantStageTemplateAppService templates,
        IGrantHistoryAppService history,
        IUploadedFileStorage fileStorage,
        IUploadedFileRootFolderProvider rootFolderProvider)
    {
        _programs = programs;
        _files = files;
        _templates = templates;
        _history = history;
        _fileStorage = fileStorage;
        _rootFolderProvider = rootFolderProvider;
    }

    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    public GrantProgramProfileDto Program { get; private set; } = null!;

    /// <summary>Seçilebilecek hazır şablonlar; yalnız düzenleyen ve programı şablonsuz olan kullanıcıda dolu.</summary>
    public List<GrantStageTemplateDto> Templates { get; private set; } = new();

    /// <summary>Programın eşlendiği geçmiş; eşlenmemişse null.</summary>
    public GrantProgramHistoryDto? History { get; private set; }

    public bool ShowHistory { get; private set; }

    public bool IsHost => CurrentTenant.Id == null;

    public async Task<IActionResult> OnGetAsync()
    {
        Tab = Tabs.Contains(Tab) ? Tab : Tabs[0];
        try
        {
            Program = await _programs.GetAsync(Id);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }
        if (Program is { CanEdit: true, StageTemplateName: null }) { Templates = await _templates.GetListAsync(); }
        ShowHistory = IsHost && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Edit);
        if (ShowHistory) { History = await _history.FindForProgramAsync(Id); }
        return Page();
    }

    /// <summary>Program dosyası ya da var olanın yeni sürümü. Baytlar burada işlenir, servis yalnız saklanan adı tutar.</summary>
    public async Task<IActionResult> OnPostUploadFileAsync(
        Guid? replacesFileId, string? name, GrantProgramFileKind kind, GrantFilePhase? phase, string? sourceUrl, IFormFile? file)
    {
        // İzin dosya diske yazılmadan ÖNCE sorulur; yoksa izinsiz yükleme önce yazılıp sonra silinirdi.
        await AuthorizationService.CheckAsync(PlatformPermissions.Grants.ManageCatalog);
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException(L["Grants:ProgramFiles:NoFile"]);
        }

        string contentHash;
        await using (var content = file.OpenReadStream())
        {
            contentHash = Convert.ToHexString(await SHA256.HashDataAsync(content)).ToLowerInvariant();
        }
        var storedFileName = await _fileStorage.StoreAsync(file);
        try
        {
            return new JsonResult(await _files.RegisterAsync(new RegisterGrantProgramFileInput
            {
                GrantId = Id,
                ReplacesFileId = replacesFileId,
                Name = name,
                Kind = kind,
                Phase = phase,
                SourceUrl = sourceUrl,
                StoredFileName = storedFileName,
                OriginalFileName = Path.GetFileName(file.FileName),
                ContentHash = contentHash
            }));
        }
        catch
        {
            _fileStorage.TryDelete(storedFileName);
            throw;
        }
    }

    /// <summary>Programın güncel dosyasını indirir; firma yalnız künyesini okuyabildiği programdan indirebilir.</summary>
    public async Task<IActionResult> OnGetFileAsync(Guid fileId)
    {
        GrantDocumentFileRefDto reference;
        try
        {
            reference = await _files.GetFileRefAsync(fileId);
        }
        catch (EntityNotFoundException)
        {
            return NotFound();
        }

        var path = _rootFolderProvider.ResolveSafePath(reference.StoredFileName);
        if (path == null || !System.IO.File.Exists(path)) { return NotFound(); }

        // İçerik türü tahmin edilmez: tarayıcı dosyayı çalıştırmasın, indirsin.
        return PhysicalFile(path, "application/octet-stream", reference.OriginalFileName);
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
