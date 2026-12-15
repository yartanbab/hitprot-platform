using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Uow;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Storage;
using Apya.Platform.Web.Export;
using Apya.Platform.Web.Pages;
using Apya.Platform.Web.Services;
using Apya.Platform.Web.Transfer;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Hibe dosyasının kendi sayfası olmayan bölümleri: Özet (firma), Fikir ve görüşme, Başvuru kaydı,
/// Proje planı. Başvuru kaydı doğmamış dosyada Karar, Belgeler ve Raporlar'ın ön izlemesi de buradadır.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class FileModel : PlatformPageModel
{
    private readonly IGrantFileAppService _files;
    private readonly IGrantContractAppService _contracts;
    private readonly IUploadedFileStorage _fileStorage;
    private readonly IUploadedFileRootFolderProvider _rootFolderProvider;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public FileModel(
        IGrantFileAppService files,
        IGrantContractAppService contracts,
        IUploadedFileStorage fileStorage,
        IUploadedFileRootFolderProvider rootFolderProvider,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _files = files;
        _contracts = contracts;
        _fileStorage = fileStorage;
        _rootFolderProvider = rootFolderProvider;
        _unitOfWorkManager = unitOfWorkManager;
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

    /// <summary>Projeyi kuran onaylı sözleşme; başvurudan dönüştürülmüş eski dosyada null.</summary>
    public GrantContractDto? Contract { get; private set; }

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
            case GrantFileSection.ProjePlani when Header.ProjectId.HasValue:
                var contract = await _contracts.GetAsync(Header.ApplicationId!.Value);
                Contract = contract.Status == GrantContractStatus.Onaylandi ? contract : null;
                break;
        }
        return Page();
    }

    /// <summary>Sözleşmeyi ya da ekini yükler.</summary>
    public async Task<IActionResult> OnPostUploadContractFileAsync(
        GrantContractFileKind kind, IFormFile? file, string? concurrencyStamp)
    {
        // İzin dosya diske yazılmadan ÖNCE sorulur; yoksa izinsiz yükleme önce yazılıp sonra silinirdi.
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException(L["Grants:Contract:NoFile"]);
        }

        var storedFileName = await _fileStorage.StoreAsync(file);
        try
        {
            return new JsonResult(await _contracts.RegisterFileAsync(new RegisterGrantContractFileInput
            {
                ApplicationId = Id ?? Guid.Empty,
                Kind = kind,
                StoredFileName = storedFileName,
                OriginalFileName = Path.GetFileName(file.FileName),
                SizeBytes = file.Length,
                ConcurrencyStamp = concurrencyStamp
            }));
        }
        catch
        {
            _fileStorage.TryDelete(storedFileName);
            throw;
        }
    }

    public async Task<IActionResult> OnGetContractFileAsync(Guid fileId)
    {
        var reference = await _contracts.GetFileRefAsync(fileId);
        var path = _rootFolderProvider.ResolveSafePath(reference.StoredFileName);
        if (path == null || !System.IO.File.Exists(path))
        {
            return NotFound();
        }

        // İçerik türü tahmin edilmez: tarayıcı dosyayı çalıştırmasın, indirsin.
        return PhysicalFile(path, "application/octet-stream", reference.OriginalFileName);
    }

    public async Task<IActionResult> OnPostRemoveContractFileAsync(Guid fileId, string? concurrencyStamp)
    {
        var removed = await _contracts.RemoveFileAsync(fileId, concurrencyStamp);
        // Diskten ancak kayıt gerçekten silinince: işlem geri alınırsa dosya yerinde kalmalı.
        _unitOfWorkManager.Current!.OnCompleted(() =>
        {
            _fileStorage.TryDelete(removed.StoredFileName);
            return Task.CompletedTask;
        });
        return new JsonResult(await _contracts.GetAsync(Id ?? Guid.Empty));
    }

    /// <summary>Proje planının boş Excel şablonu. Plan uçları yalnız danışman hesabında çalışır (TransferCatalog).</summary>
    public IActionResult OnGetPlanTemplate()
        => PlanFile(new GrantContractPlanDto(), $"{L["Import:Template"]}_{L["DataTransfer:Module:GrantProjectPlan"]}");

    /// <summary>Kayıtlı taslağın satırlarıyla dolu şablon; düzenlenip geri alınabilir.</summary>
    public async Task<IActionResult> OnGetPlanExcelAsync()
    {
        var plan = (await _contracts.GetAsync(Id ?? Guid.Empty)).Plan;
        var count = plan.BudgetLines.Count + plan.WorkSteps.Count + plan.Tasks.Count;
        TransferReport.Set(HttpContext, new TransferReport { TotalRows = count, SucceededRows = count });
        return PlanFile(plan, L["DataTransfer:Module:GrantProjectPlan"]);
    }

    private FileContentResult PlanFile(GrantContractPlanDto plan, string name)
        => File(new GrantPlanWorkbook(L).Build(plan), ExcelTable.ContentType, ExcelTable.FileName(name, Clock.Now));

    /// <summary>
    /// Dosyadaki satırları taslaktakilerin yerine koyar. Hatalı tek satır bile varsa hiçbir şey yazılmaz;
    /// hatalar sayfa ve satır numarasıyla döner.
    /// </summary>
    public async Task<IActionResult> OnPostImportPlanAsync(IFormFile? file, string? concurrencyStamp)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        if (file == null || file.Length == 0)
        {
            throw new UserFriendlyException(L["Grants:Contract:NoFile"]);
        }

        await using var stream = file.OpenReadStream();
        var (plan, rows, errors) = new GrantPlanWorkbook(L).Read(stream);
        var failed = errors.Where(e => e.Row != null).Select(e => (e.Sheet, e.Row)).Distinct().Count();
        TransferReport.Set(HttpContext, new TransferReport
        {
            FileName = Path.GetFileName(file.FileName), Format = TransferReport.FormatOf(file.FileName),
            TotalRows = rows, SucceededRows = errors.Count == 0 ? rows : 0, FailedRows = failed
        });
        if (errors.Count > 0)
        {
            return new JsonResult(new { ok = false, message = L["Grants:Plan:Excel:HasErrors"].Value, errors });
        }

        var contract = await _contracts.ReplacePlanAsync(Id ?? Guid.Empty, plan, concurrencyStamp);
        return new JsonResult(new
        {
            ok = true,
            message = L["Grants:Plan:Excel:Done", plan.BudgetLines.Count, plan.WorkSteps.Count, plan.Tasks.Count].Value,
            contract
        });
    }
}
