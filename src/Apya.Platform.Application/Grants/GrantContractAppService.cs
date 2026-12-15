using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Tenants;

namespace Apya.Platform.Grants;

/// <summary>
/// Sözleşmeden proje planı. Kurallar <see cref="GrantContract"/> ve <see cref="GrantContractManager"/>'dadır,
/// projeyi <see cref="GrantContractProjectWriter"/> yazar.
///
/// <para>Firma da danışman da kaydeder ve onaylar; hibe yazma izni yeter, ayrıca proje oluşturma izni
/// aranmaz. Paketteki proje sınırı da onayı durdurmaz: sözleşmesi imzalanmış iş pakete takılmaz.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantContractAppService : PlatformAppService, IGrantContractAppService
{
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantContract, Guid> _contractRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly GrantContractManager _contracts;
    private readonly GrantContractProjectWriter _writer;
    private readonly GrantProjectLinker _linker;
    private readonly GrantNotificationDispatcher _notifyDispatcher;
    private readonly TenantDisplayNameResolver _displayNames;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantContractAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantContract, Guid> contractRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        GrantContractManager contracts,
        GrantContractProjectWriter writer,
        GrantProjectLinker linker,
        GrantNotificationDispatcher notifyDispatcher,
        TenantDisplayNameResolver displayNames,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _appRepo = appRepo;
        _contractRepo = contractRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _contracts = contracts;
        _writer = writer;
        _linker = linker;
        _notifyDispatcher = notifyDispatcher;
        _displayNames = displayNames;
        _mtFilter = mtFilter;
    }

    private GrantPartyRole ViewerRole => CurrentTenant.Id == null ? GrantPartyRole.Danisman : GrantPartyRole.Firma;

    private string ViewerName
    {
        get
        {
            var name = CurrentUser.Name.IsNullOrWhiteSpace()
                ? CurrentUser.UserName ?? "?"
                : $"{CurrentUser.Name} {CurrentUser.SurName}".Trim();
            return name.Truncate(GrantContractConsts.MaxUserNameLength)!;
        }
    }

    public async Task<GrantContractDto> GetAsync(Guid applicationId)
    {
        var canWrite = await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(applicationId);
        using (CurrentTenant.Change(application.TenantId))
        {
            var contract = await _contractRepo.FindAsync(c => c.GrantApplicationId == application.Id);
            return await BuildAsync(application, contract, canWrite);
        }
    }

    public async Task<GrantContractDto> SaveAsync(SaveGrantContractInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(input.ApplicationId);

        return await ChangeAsync(application, input.ConcurrencyStamp, contract =>
        {
            contract.SetTerms(input.ContractNo, input.SignedOn, input.StartDate, input.EndDate,
                input.Currency, input.TotalBudget, input.GrantAmount, input.SupportRatePercent);
            contract.SetPlan(ObjectMapper.Map<GrantContractPlanDto, GrantContractPlan>(input.Plan));
            contract.SetStep(input.CurrentStep);
        });
    }

    // Satırları dosyadan okuyan sayfa çağırır; uzaktan kayıt SaveAsync'tir.
    [RemoteService(IsEnabled = false)]
    public async Task<GrantContractDto> ReplacePlanAsync(Guid applicationId, GrantContractPlanDto plan, string? concurrencyStamp)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(applicationId);
        return await ChangeAsync(application, concurrencyStamp,
            contract => contract.SetPlan(ObjectMapper.Map<GrantContractPlanDto, GrantContractPlan>(plan)));
    }

    public async Task<GrantContractApprovalResultDto> ApproveAsync(ApproveGrantContractInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(input.ApplicationId);
        var (call, grant) = await GetCatalogAsync(application);
        var role = ViewerRole;

        GrantContractPlan plan;
        Project project;
        using (CurrentTenant.Change(application.TenantId))
        {
            var contract = await OpenAsync(application, grant, input.ConcurrencyStamp);
            contract.Approve(CurrentUser.GetId(), ViewerName, role, input.DifferenceReason, Clock.Now);
            await _contracts.EnsurePlannableAsync(application);
            // Projeden ÖNCE yazılır: aynı anda onaylayan ikinci kişi burada durur, ikinci proje doğmaz.
            await _contractRepo.UpdateAsync(contract, autoSave: true);

            plan = contract.GetPlan();
            project = await _writer.WriteAsync(
                contract, grant.Id, await _linker.BuildNextCodeAsync(), input.ProjectName.Trim(),
                $"{grant.Name} · {call.Period}", application.ProjectSummary);
        }

        await _linker.LinkAsync(application, project, grant.Name, plan.BudgetLines.Count, role);
        if (role == GrantPartyRole.Firma)
        {
            await NotifyConsultantAsync(application, grant, project);
        }

        return new GrantContractApprovalResultDto
        {
            ProjectId = project.Id,
            ProjectCode = project.Code,
            BudgetLineCount = plan.BudgetLines.Count,
            WorkStepCount = plan.WorkSteps.Count,
            TaskCount = plan.Tasks.Count
        };
    }

    // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
    [RemoteService(IsEnabled = false)]
    public async Task<GrantContractDto> RegisterFileAsync(RegisterGrantContractFileInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(input.ApplicationId);
        return await ChangeAsync(application, input.ConcurrencyStamp, contract => contract.AddFile(
            GuidGenerator.Create(), input.Kind, input.StoredFileName, input.OriginalFileName, input.SizeBytes, ViewerName));
    }

    // Diskteki adı döndürür: uzaktan çağrılmaz, dosyayı hibe dosyası sayfası sunar.
    [RemoteService(IsEnabled = false)]
    public async Task<GrantDocumentFileRefDto> GetFileRefAsync(Guid fileId)
    {
        var contract = await GetByFileAsync(fileId);
        return ToFileRef(contract.Files.First(f => f.Id == fileId));
    }

    [RemoteService(IsEnabled = false)]
    public async Task<GrantDocumentFileRefDto> RemoveFileAsync(Guid fileId, string? concurrencyStamp)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var contract = await GetByFileAsync(fileId);
        using (CurrentTenant.Change(contract.TenantId))
        {
            var file = contract.RemoveFile(fileId);
            contract.ConcurrencyStamp = concurrencyStamp ?? string.Empty;
            await _contractRepo.UpdateAsync(contract, autoSave: true);
            return ToFileRef(file);
        }
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>
    /// Sözleşme kaydı; yoksa açar. Var olan kayıt ancak çağıranın okuduğu sürümse yazılır: damgasız gelen,
    /// ekranı kayıt yokken açmıştır ve arada başkası yazmıştır.
    /// </summary>
    private async Task<GrantContract> OpenAsync(GrantApplication application, Grant grant, string? concurrencyStamp)
    {
        var existed = await _contractRepo.AnyAsync(c => c.GrantApplicationId == application.Id);
        var contract = await _contracts.StartAsync(application, grant.Currency);
        if (existed)
        {
            contract.ConcurrencyStamp = concurrencyStamp ?? string.Empty;
        }
        return contract;
    }

    /// <summary>Kaydı (yoksa açarak) kurumun bağlamında değiştirir.</summary>
    private async Task<GrantContractDto> ChangeAsync(
        GrantApplication application, string? concurrencyStamp, Action<GrantContract> change)
    {
        var (_, grant) = await GetCatalogAsync(application);
        using (CurrentTenant.Change(application.TenantId))
        {
            var contract = await OpenAsync(application, grant, concurrencyStamp);
            change(contract);
            await _contractRepo.UpdateAsync(contract, autoSave: true);
            return await BuildAsync(application, contract, canWrite: true);
        }
    }

    private async Task<GrantContractDto> BuildAsync(GrantApplication application, GrantContract? contract, bool canWrite)
    {
        var (_, grant) = await GetCatalogAsync(application);
        var dto = contract == null
            ? new GrantContractDto { GrantApplicationId = application.Id, Currency = grant.Currency }
            : ObjectMapper.Map<GrantContract, GrantContractDto>(contract);

        dto.CanWrite = canWrite && dto.Status == GrantContractStatus.Taslak && application.ProjectId == null;
        dto.ProjectId = application.ProjectId;
        dto.ApprovedAmount = application.ApprovedAmount;
        dto.ApprovedCurrency = grant.Currency;
        dto.SuggestedProjectName = application.ProjectTitle.IsNullOrWhiteSpace() ? grant.Name : application.ProjectTitle!.Trim();
        return dto;
    }

    /// <summary>Firma planı onayladı: danışman ancak dosyayı açarsa görürdü.</summary>
    private async Task NotifyConsultantAsync(GrantApplication application, Grant grant, Project project)
        => await _notifyDispatcher.DispatchToPartyAsync(application, GrantPartyRole.Danisman,
            GrantNotificationTrigger.ProjectPlanApproved,
            new Dictionary<string, string?>
            {
                ["{firma_adı}"] = application.TenantId is { } tid ? await _displayNames.GetAsync(tid) : null,
                ["{çağrı_adı}"] = grant.Name,
                ["{proje_adı}"] = project.Name,
                ["{proje_kodu}"] = project.Code
            });

    private async Task<GrantApplication> GetApplicationAsync(Guid id)
    {
        // Danışman her kurumun dosyasını açar; firma yalnız kendisininkini (süzgeç açık kalır).
        using (CurrentTenant.Id == null ? _mtFilter.Disable() : _mtFilter.Enable())
        {
            return await _appRepo.FirstOrDefaultAsync(a => a.Id == id)
                   ?? throw new EntityNotFoundException(typeof(GrantApplication), id);
        }
    }

    private async Task<GrantContract> GetByFileAsync(Guid fileId)
    {
        using (CurrentTenant.Id == null ? _mtFilter.Disable() : _mtFilter.Enable())
        {
            return await _contractRepo.FindAsync(c => c.Files.Any(f => f.Id == fileId))
                   ?? throw new EntityNotFoundException(typeof(GrantContractFile), fileId);
        }
    }

    private async Task<(GrantCall Call, Grant Grant)> GetCatalogAsync(GrantApplication application)
    {
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(
                           c => c.Id == application.GrantCallId && c.TenantId == null)
                       ?? throw new EntityNotFoundException(typeof(GrantCall), application.GrantCallId);
            var grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                        ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
            return (call, grant);
        }
    }

    private static GrantDocumentFileRefDto ToFileRef(GrantContractFile file)
        => new() { StoredFileName = file.StoredFileName, OriginalFileName = file.OriginalFileName };
}
