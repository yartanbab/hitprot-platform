using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// 6a · Kiracı · Başvurularım.
///
/// <para>Kiracı bağlamında çalışır: <c>IMultiTenant</c> filtresi başvuruları
/// zaten firmanın kendi satırlarıyla sınırlar. Katalog (Grant/GrantCall) host'ta
/// TenantId=null durduğu için okurken filtre kapatılır ve 🔴 <c>TenantId == null</c>
/// koşulu ELLE konur.</para>
///
/// <para>Ekran "sıradaki iş kimde" sorusuna cevap verir. Cümle sunucuda kurulmaz:
/// <see cref="GrantNextAction"/> + sayı döner, metni istemci yerelleştirir.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantMyApplicationsAppService : PlatformAppService, IGrantMyApplicationsAppService
{
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantApplicationBudgetLine, Guid> _budgetRepo;
    private readonly IRepository<GrantApplicationDocument, Guid> _docRepo;
    private readonly IRepository<GrantDisbursementTranche, Guid> _trancheRepo;
    private readonly IRepository<GrantDecision, Guid> _decisionRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantEligibleCostItem, Guid> _costItemRepo;
    private readonly IIdentityUserRepository _userRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantMyApplicationsAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantApplicationBudgetLine, Guid> budgetRepo,
        IRepository<GrantApplicationDocument, Guid> docRepo,
        IRepository<GrantDisbursementTranche, Guid> trancheRepo,
        IRepository<GrantDecision, Guid> decisionRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantEligibleCostItem, Guid> costItemRepo,
        IIdentityUserRepository userRepo,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _appRepo = appRepo;
        _budgetRepo = budgetRepo;
        _docRepo = docRepo;
        _trancheRepo = trancheRepo;
        _decisionRepo = decisionRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _costItemRepo = costItemRepo;
        _userRepo = userRepo;
        _mtFilter = mtFilter;
    }

    public async Task<GrantMyApplicationsDto> GetAsync()
    {
        var dto = new GrantMyApplicationsDto();

        var applications = await _appRepo.GetListAsync();
        if (applications.Count == 0) { return dto; }

        var appIds = applications.Select(a => a.Id).ToList();
        var callIds = applications.Select(a => a.GrantCallId).Distinct().ToList();

        var budgetLines = (await _budgetRepo.GetListAsync(l => appIds.Contains(l.GrantApplicationId)))
            .GroupBy(l => l.GrantApplicationId).ToDictionary(g => g.Key, g => g.ToList());
        var documents = (await _docRepo.GetListAsync(d => appIds.Contains(d.GrantApplicationId)))
            .GroupBy(d => d.GrantApplicationId).ToDictionary(g => g.Key, g => g.ToList());
        var tranches = (await _trancheRepo.GetListAsync(t => appIds.Contains(t.GrantApplicationId)))
            .GroupBy(t => t.GrantApplicationId).ToDictionary(g => g.Key, g => g.ToList());
        var decisions = (await _decisionRepo.GetListAsync(x => appIds.Contains(x.GrantApplicationId)))
            .ToDictionary(x => x.GrantApplicationId);

        List<GrantCall> calls;
        Dictionary<Guid, Grant> grants;
        Dictionary<Guid, List<GrantEligibleCostItem>> costItems;

        using (_mtFilter.Disable())
        {
            calls = await _callRepo.GetListAsync(c => callIds.Contains(c.Id) && c.TenantId == null);
            var grantIds = calls.Select(c => c.GrantId).Distinct().ToList();
            grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null))
                .ToDictionary(g => g.Id);
            costItems = (await _costItemRepo.GetListAsync(c => grantIds.Contains(c.GrantId) && c.TenantId == null))
                .GroupBy(c => c.GrantId).ToDictionary(g => g.Key, g => g.ToList());
        }

        // Danışman adları: host kullanıcılarıdır, kiracı sorgulayamaz — filtre kapalı okunur.
        Dictionary<Guid, string> consultants;
        using (_mtFilter.Disable())
        {
            consultants = (await _userRepo.GetListAsync())
                .ToDictionary(u => u.Id, u => $"{u.Name} {u.Surname}".Trim());
        }

        var today = Clock.Now.Date;

        // H-03 · Başvuru başına son mesajın göndereni (Bugün ekranıyla aynı okuma).
        var lastSenders = (await AsyncExecuter.ToListAsync(
                (await LazyServiceProvider.LazyGetRequiredService<IRepository<GrantApplicationMessage, Guid>>().GetQueryableAsync())
                .Where(m => m.GrantApplicationId != null && appIds.Contains(m.GrantApplicationId.Value))
                .Select(m => new { GrantApplicationId = m.GrantApplicationId!.Value, m.CreationTime, m.SenderRole })))
            .GroupBy(m => m.GrantApplicationId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.CreationTime).First().SenderRole);

        foreach (var application in applications)
        {
            var call = calls.FirstOrDefault(c => c.Id == application.GrantCallId);
            if (call == null) { continue; }
            var grant = grants.GetValueOrDefault(call.GrantId);

            var row = new GrantMyApplicationRowDto
            {
                Id = application.Id,
                GrantCallId = call.Id,
                GrantName = grant?.Name ?? "—",
                Issuer = grant?.Issuer ?? "—",
                Period = call.Period,
                Stage = application.Stage,
                Deadline = call.Deadline,
                DaysRemaining = call.Deadline.HasValue
                    ? (int)(call.Deadline.Value.Date - today).TotalDays
                    : null,
                SubmittedAt = application.SubmittedAt,
                PendingParty = application.PendingParty,
                ProjectId = application.ProjectId,
                Currency = grant?.Currency ?? GrantCurrencies.Try,
                CollectedAmount = tranches.GetValueOrDefault(application.Id, new())
                    .Where(t => t.Status == GrantDisbursementTrancheStatus.Odendi)
                    .Sum(t => t.Amount)
            };

            if (application.AssignedUserId.HasValue)
            {
                row.AssignedUserName = consultants.GetValueOrDefault(application.AssignedUserId.Value);
            }

            // Şablon adımı bir İŞTİR, aşama adı değildir; ad hibe dosyasındaki aşamadır.
            row.StageName = L["Grants:File:Phase:" + GrantStageMapping.PhaseOf(application.Stage)];
            row.ProgressPercent = (int)Math.Round(((int)application.Stage + 1) * 100.0 / 4);

            // --- Tutar ---
            if (application.ApprovedAmount is > 0)
            {
                row.Amount = application.ApprovedAmount;
                row.IsApprovedAmount = true;
                row.AmountCurrency = row.Currency;
            }
            else if (budgetLines.TryGetValue(application.Id, out var lines) && grant != null)
            {
                var items = costItems.GetValueOrDefault(grant.Id, new());
                var byKind = lines.ToDictionary(l => l.Kind);
                row.Amount = GrantBudgetCalculator.Calculate(
                    items.Select(i => new GrantBudgetCalculator.LineInput(
                        i.Kind, byKind.TryGetValue(i.Kind, out var l) ? l.Amount : 0m, i.LimitPercent)),
                    grant.SupportRatePercent, grant.TryMaxAmount).TotalSupport;
            }

            // --- Sıradaki iş ---
            var missingDocs = documents.GetValueOrDefault(application.Id, new())
                .Count(d => d.Obligation == GrantDocumentObligation.Zorunlu
                            && d.Status != GrantDocumentStatus.Onaylandi
                            && d.UploaderParty != GrantPartyRole.Danisman);
            var emptyFields = GrantNextActionResolver.CountEmptyFields(
                application, budgetLines.GetValueOrDefault(application.Id, new()),
                grant == null ? new() : costItems.GetValueOrDefault(grant.Id, new()));

            (row.NextAction, row.NextActionValue) = GrantNextActionResolver.Resolve(
                application, missingDocs, emptyFields);

            // 6b · Red kararı satırı işaretler ve itiraz geri sayımını taşır.
            if (decisions.TryGetValue(application.Id, out var decision))
            {
                row.IsRejected = decision.Outcome == GrantDecisionOutcome.Reddedildi;
                if (row.IsRejected && decision.IsAppealWindowOpen(today) && decision.AppealDeadline.HasValue)
                {
                    row.AppealDaysLeft = (int)(decision.AppealDeadline.Value.Date - today).TotalDays;
                }

                // 🔴 LIF-11: İtiraz gönderilince pencere kapanır (ikinci kez gönderilemez) ve satır
                // o andan itibaren "kapanmış" sayılıyordu — oysa dosya kurumda, yanıt bekleniyor.
                row.AppealPending = decision.IsAppealPending;
            }

            // Reddedilen başvuru itiraz penceresi kapandıktan sonra kapanmış sayılır —
            // itirazı kurumda bekleyen hariç.
            row.IsClosed = application.ProjectId.HasValue
                           || application.Stage == GrantApplicationStage.Odeme
                           || (row.IsRejected && row.AppealDaysLeft == null && !row.AppealPending);
            row.AwaitingReply = !row.IsClosed
                                && lastSenders.TryGetValue(application.Id, out var lastSender)
                                && lastSender == GrantPartyRole.Danisman;

            dto.Items.Add(row);
        }

        // --- KPI ---
        dto.OpenCount = dto.Items.Count(i => !i.IsClosed);
        dto.ApprovedCount = dto.Items.Count(i => i.IsApprovedAmount);
        dto.WaitingOnYouCount = dto.Items
            .Where(i => i.NextAction is GrantNextAction.CompleteForm or GrantNextAction.UploadDocuments)
            .Sum(i => Math.Max(1, i.NextActionValue));
        dto.CollectedAmounts = dto.Items
            .Where(i => i.IsApprovedAmount || i.CollectedAmount > 0)
            .GroupBy(i => i.Currency)
            .Select(g => new GrantCurrencyAmountDto { Currency = g.Key, Amount = g.Sum(i => i.CollectedAmount) })
            .OrderByDescending(c => c.Amount)
            .ToList();
        dto.NearestDeadlineDays = dto.Items
            .Where(i => !i.IsClosed && i.DaysRemaining is >= 0)
            .Select(i => i.DaysRemaining!.Value)
            .DefaultIfEmpty(-1)
            .Min() is var nearest && nearest >= 0 ? nearest : null;

        dto.Items = dto.Items
            .OrderBy(i => i.IsClosed)
            .ThenBy(i => i.DaysRemaining ?? int.MaxValue)
            .ToList();

        return dto;
    }

}
