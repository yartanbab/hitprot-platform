using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// Host'un tüm tenant'ların başvuru pipeline'ını yönetmesi (Faz C — host ilerletir, tenant
/// salt-okunur izler). Yalnız host bağlamında çalışır.
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class GrantApplicationHostAppService : PlatformAppService, IGrantApplicationHostAppService
{
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantDisbursementTranche, Guid> _trancheRepo;
    private readonly IRepository<GrantMilestone, Guid> _milestoneRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly ITenantRepository _tenantRepo;
    private readonly ICurrentTenant _currentTenant;
    private readonly GrantNotificationDispatcher _notifyDispatcher;
    private readonly GrantApplicationStepAligner _stepAligner;
    private readonly GrantTrancheManager _trancheManager;
    private readonly GrantActivityRecorder _activity;

    public GrantApplicationHostAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantDisbursementTranche, Guid> trancheRepo,
        IRepository<GrantMilestone, Guid> milestoneRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        ITenantRepository tenantRepo,
        ICurrentTenant currentTenant,
        GrantNotificationDispatcher notifyDispatcher,
        GrantApplicationStepAligner stepAligner,
        GrantTrancheManager trancheManager,
        GrantActivityRecorder activity)
    {
        _appRepo = appRepo;
        _trancheRepo = trancheRepo;
        _milestoneRepo = milestoneRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _tenantRepo = tenantRepo;
        _currentTenant = currentTenant;
        _notifyDispatcher = notifyDispatcher;
        _stepAligner = stepAligner;
        _trancheManager = trancheManager;
        _activity = activity;
    }

    public async Task<List<GrantApplicationDto>> GetListAsync()
    {
        EnsureHostContext();

        var calls = (await _callRepo.GetListAsync()).ToDictionary(c => c.Id);
        var grantIds = calls.Values.Select(c => c.GrantId).Distinct().ToList();
        var grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id))).ToDictionary(g => g.Id);

        var tenants = await _tenantRepo.GetListAsync();
        var result = new List<GrantApplicationDto>();
        foreach (var tenant in tenants)
        {
            using (_currentTenant.Change(tenant.Id))
            {
                var apps = await _appRepo.GetListAsync();
                foreach (var app in apps)
                {
                    result.Add(await ToDtoAsync(app, tenant.Name, calls, grants));
                }
            }
        }

        return result.OrderByDescending(d => d.AppliedDate).ToList();
    }

    public async Task AdvanceStageAsync(AdvanceApplicationStageInput input)
    {
        EnsureHostContext();

        var tenantId = await FindApplicationTenantIdAsync(input.ApplicationId);
        Guid callId;
        bool stageChanged;
        using (_currentTenant.Change(tenantId))
        {
            var app = await _appRepo.GetAsync(input.ApplicationId);
            var previousAmount = app.ApprovedAmount;
            var previousStage = app.Stage;
            app.AdvanceStage(input.Stage, input.ApprovedAmount);
            await _stepAligner.AlignToStageAsync(app);
            await _appRepo.UpdateAsync(app, autoSave: true);
            callId = app.GrantCallId;
            stageChanged = previousStage != app.Stage;

            if (input.ApprovedAmount.HasValue && input.ApprovedAmount != previousAmount)
            {
                var currency = await _activity.GetCurrencyAsync(app.Id);
                await _activity.RecordAsync(tenantId, app.Id, GrantActivityKind.ApprovedAmountChanged,
                    $"{GrantActivityRecorder.Money(previousAmount, currency)} → {GrantActivityRecorder.Money(input.ApprovedAmount, currency)}");
            }

            // Panodan sürüklemeyle aynı iz: gerçek aşama değişimi süreç akışına düşer.
            if (stageChanged)
            {
                await _activity.RecordAsync(tenantId, app.Id, GrantActivityKind.StageMoved, L["Grants:Stage:" + app.Stage]);
            }
        }

        // 6d · Aşamayı hangi ekrandan ilerlettiğimiz firmayı ilgilendirmiyor;
        // pano ve 2d ile aynı bildirim buradan da çıkar. Pencere satırın mevcut aşamasıyla açılır;
        // yalnız tutar girilince aşama aynı kalır — bildirim/e-posta yalnız aşama gerçekten
        // değiştiyse gider (GRH-V01).
        if (!stageChanged)
        {
            return;
        }

        await _notifyDispatcher.DispatchToTenantAsync(
            GrantNotificationTrigger.ApplicationStageChanged,
            tenantId,
            new Dictionary<string, string?>
            {
                ["{çağrı_adı}"] = await GetGrantNameAsync(callId),
                // LIF-07: ham enum adı ("Degerlendirme") değil, yerelleştirilmiş karşılığı. Bildirim
                // kalıcı kayıttır; firma Türkçe karaktersiz teknik adı görüyordu. Emsal: karar bildirimi.
                ["{aşama}"] = L["Grants:Stage:" + input.Stage].Value
            },
            nameof(GrantApplication), input.ApplicationId);
    }

    /// <summary>
    /// Katalog okuması host bağlamında yapılır (çağıran <c>EnsureHostContext</c>'ten
    /// geçmiştir), bu yüzden kiracı filtresini kapatmaya gerek yok — filtre zaten
    /// <c>TenantId == null</c> satırlarını getiriyor.
    /// </summary>
    private async Task<string?> GetGrantNameAsync(Guid callId)
    {
        var call = await _callRepo.FirstOrDefaultAsync(c => c.Id == callId);
        return call == null
            ? null
            : (await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId))?.Name;
    }

    public async Task<GrantDisbursementTrancheDto> AddTrancheAsync(Guid applicationId, CreateUpdateTrancheDto input)
    {
        EnsureHostContext();

        var tenantId = await FindApplicationTenantIdAsync(applicationId);
        using (_currentTenant.Change(tenantId))
        {
            var tranche = new GrantDisbursementTranche(GuidGenerator.Create(), tenantId, applicationId, input.SequenceNo, input.Amount, input.DueDate);
            await EnsurePaymentAllowedAsync(tranche, input.Status);
            tranche.Update(input.SequenceNo, input.Amount, input.Status, input.DueDate);
            await _trancheRepo.InsertAsync(tranche, autoSave: true);

            await _activity.RecordAsync(tenantId, applicationId, GrantActivityKind.TrancheAdded,
                GrantActivityRecorder.Tranche(tranche.SequenceNo,
                    GrantActivityRecorder.Money(tranche.Amount, await _activity.GetCurrencyAsync(applicationId))));
            if (tranche.Status == GrantDisbursementTrancheStatus.Odendi)
            {
                await RecordPaidAsync(tranche);
            }

            return ObjectMapper.Map<GrantDisbursementTranche, GrantDisbursementTrancheDto>(tranche);
        }
    }

    public async Task UpdateTrancheAsync(Guid trancheId, CreateUpdateTrancheDto input)
    {
        EnsureHostContext();

        var tenantId = await FindTrancheTenantIdAsync(trancheId);
        using (_currentTenant.Change(tenantId))
        {
            var tranche = await _trancheRepo.GetAsync(trancheId);
            await EnsurePaymentAllowedAsync(tranche, input.Status);
            var (previousAmount, wasPaid) = (tranche.Amount, tranche.Status == GrantDisbursementTrancheStatus.Odendi);
            tranche.Update(input.SequenceNo, input.Amount, input.Status, input.DueDate);
            await _trancheRepo.UpdateAsync(tranche, autoSave: true);

            if (tranche.Amount != previousAmount)
            {
                var currency = await _activity.GetCurrencyAsync(tranche.GrantApplicationId);
                await _activity.RecordAsync(tenantId, tranche.GrantApplicationId, GrantActivityKind.TrancheAmountChanged,
                    GrantActivityRecorder.Tranche(tranche.SequenceNo,
                        $"{GrantActivityRecorder.Money(previousAmount, currency)} → {GrantActivityRecorder.Money(tranche.Amount, currency)}"));
            }
            if (!wasPaid && tranche.Status == GrantDisbursementTrancheStatus.Odendi)
            {
                await RecordPaidAsync(tranche);
            }
        }
    }

    private async Task RecordPaidAsync(GrantDisbursementTranche tranche) =>
        await _activity.RecordAsync(tranche.TenantId, tranche.GrantApplicationId, GrantActivityKind.TranchePaid,
            GrantActivityRecorder.Tranche(tranche.SequenceNo,
                GrantActivityRecorder.Money(tranche.Amount, await _activity.GetCurrencyAsync(tranche.GrantApplicationId))));

    /// <summary>Pencere dilimi Ödendi'ye taşıyorsa rapor kapısından geçer; diğer durum değişiklikleri serbesttir.</summary>
    private async Task EnsurePaymentAllowedAsync(GrantDisbursementTranche tranche, GrantDisbursementTrancheStatus target)
    {
        if (target == GrantDisbursementTrancheStatus.Odendi && tranche.Status != GrantDisbursementTrancheStatus.Odendi)
        {
            await _trancheManager.EnsureCanMarkPaidAsync(tranche);
        }
    }

    public async Task DeleteTrancheAsync(Guid trancheId)
    {
        EnsureHostContext();

        var tenantId = await FindTrancheTenantIdAsync(trancheId);
        using (_currentTenant.Change(tenantId))
        {
            var tranche = await _trancheRepo.GetAsync(trancheId);
            await _trancheRepo.DeleteAsync(tranche, autoSave: true);

            await _activity.RecordAsync(tenantId, tranche.GrantApplicationId, GrantActivityKind.TrancheRemoved,
                GrantActivityRecorder.Tranche(tranche.SequenceNo,
                    GrantActivityRecorder.Money(tranche.Amount, await _activity.GetCurrencyAsync(tranche.GrantApplicationId))));
        }
    }

    public async Task<GrantMilestoneDto> AddMilestoneAsync(Guid applicationId, CreateUpdateMilestoneDto input)
    {
        EnsureHostContext();

        var tenantId = await FindApplicationTenantIdAsync(applicationId);
        using (_currentTenant.Change(tenantId))
        {
            var milestone = new GrantMilestone(GuidGenerator.Create(), tenantId, applicationId, input.Title, input.DueDate);
            if (input.IsCompleted)
            {
                milestone.Complete();
            }
            await _milestoneRepo.InsertAsync(milestone, autoSave: true);
            return ObjectMapper.Map<GrantMilestone, GrantMilestoneDto>(milestone);
        }
    }

    public async Task UpdateMilestoneAsync(Guid milestoneId, CreateUpdateMilestoneDto input)
    {
        EnsureHostContext();

        var tenantId = await FindMilestoneTenantIdAsync(milestoneId);
        using (_currentTenant.Change(tenantId))
        {
            var milestone = await _milestoneRepo.GetAsync(milestoneId);
            milestone.Update(input.Title, input.DueDate, input.IsCompleted);
            await _milestoneRepo.UpdateAsync(milestone, autoSave: true);
        }
    }

    public async Task DeleteMilestoneAsync(Guid milestoneId)
    {
        EnsureHostContext();

        var tenantId = await FindMilestoneTenantIdAsync(milestoneId);
        using (_currentTenant.Change(tenantId))
        {
            await _milestoneRepo.DeleteAsync(milestoneId);
        }
    }

    private async Task<Guid?> FindApplicationTenantIdAsync(Guid applicationId)
    {
        foreach (var tenant in await _tenantRepo.GetListAsync())
        {
            using (_currentTenant.Change(tenant.Id))
            {
                if (await _appRepo.FindAsync(applicationId) != null)
                {
                    return tenant.Id;
                }
            }
        }
        throw new EntityNotFoundException(typeof(GrantApplication), applicationId);
    }

    private async Task<Guid?> FindTrancheTenantIdAsync(Guid trancheId)
    {
        foreach (var tenant in await _tenantRepo.GetListAsync())
        {
            using (_currentTenant.Change(tenant.Id))
            {
                if (await _trancheRepo.FindAsync(trancheId) != null)
                {
                    return tenant.Id;
                }
            }
        }
        throw new EntityNotFoundException(typeof(GrantDisbursementTranche), trancheId);
    }

    private async Task<Guid?> FindMilestoneTenantIdAsync(Guid milestoneId)
    {
        foreach (var tenant in await _tenantRepo.GetListAsync())
        {
            using (_currentTenant.Change(tenant.Id))
            {
                if (await _milestoneRepo.FindAsync(milestoneId) != null)
                {
                    return tenant.Id;
                }
            }
        }
        throw new EntityNotFoundException(typeof(GrantMilestone), milestoneId);
    }

    private async Task<GrantApplicationDto> ToDtoAsync(
        GrantApplication app, string tenantName,
        Dictionary<Guid, GrantCall> calls, Dictionary<Guid, Grant> grants)
    {
        var dto = ObjectMapper.Map<GrantApplication, GrantApplicationDto>(app);
        dto.TenantName = tenantName;
        if (calls.TryGetValue(app.GrantCallId, out var call))
        {
            dto.Period = call.Period;
            if (grants.TryGetValue(call.GrantId, out var grant))
            {
                dto.GrantName = grant.Name;
                dto.Currency = grant.Currency;
            }
        }

        var tranches = await _trancheRepo.GetListAsync(t => t.GrantApplicationId == app.Id);
        dto.Tranches = tranches.OrderBy(t => t.SequenceNo)
            .Select(t => ObjectMapper.Map<GrantDisbursementTranche, GrantDisbursementTrancheDto>(t)).ToList();

        var milestones = await _milestoneRepo.GetListAsync(m => m.GrantApplicationId == app.Id);
        dto.Milestones = milestones.OrderBy(m => m.DueDate)
            .Select(m => ObjectMapper.Map<GrantMilestone, GrantMilestoneDto>(m)).ToList();

        return dto;
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Bu işlem yalnızca host bağlamında yapılabilir.");
        }
    }
}
