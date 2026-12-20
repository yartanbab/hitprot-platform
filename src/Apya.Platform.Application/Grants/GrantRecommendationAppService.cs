using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// Kiracı katalog yüzeyi (1d · 9a · 1e) — CANLI hesaplanır, kalıcı değildir.
/// Katalogun TAMAMI döner; uygunluk satır satır <see cref="GrantEligibilityBucket"/> ile
/// işaretlenir. Eşik listeden ELEMEZ, yalnız "Size Önerilen" bloğunu ayırır.
///
/// <para>Katalog (Grant/GrantCall/…) host'ta TenantId=null; okumak için IMultiTenant
/// filtresi geçici kapatılır. 🔴 Filtre kapalıyken TenantId koşulu ELLE konur — aksi
/// halde kiracı başka kiracının kataloğunu görürdü.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantRecommendationAppService : ApplicationService, IGrantRecommendationAppService
{
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantInterest, Guid> _interestRepo;
    private readonly IRepository<GrantRecommendation, Guid> _hostRecRepo;
    private readonly IRepository<GrantBookmark, Guid> _bookmarkRepo;
    private readonly IRepository<GrantRecommendationEvent, Guid> _eventRepo;
    private readonly IRepository<GrantDocumentRequirement, Guid> _documentRepo;
    private readonly IRepository<GrantEligibleCostItem, Guid> _costItemRepo;
    private readonly IRepository<GrantStageTemplate, Guid> _templateRepo;
    private readonly IRepository<GrantStageTemplateStep, Guid> _stepRepo;
    private readonly FirmSignalsBuilder _signalsBuilder;
    private readonly GrantMatchManager _matcher;
    private readonly GrantMatchWeightResolver _weightResolver;
    private readonly GrantDifficultyCalculator _difficulty;
    private readonly IIdentityUserRepository _userRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly GrantParameterCriterionManager _parameterCriteria;
    private readonly IRepository<FirmParameterDefinition, Guid> _parameterDefinitionRepo;
    private readonly GrantHistoryManager _history;

    public GrantRecommendationAppService(
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantInterest, Guid> interestRepo,
        IRepository<GrantRecommendation, Guid> hostRecRepo,
        IRepository<GrantBookmark, Guid> bookmarkRepo,
        IRepository<GrantDocumentRequirement, Guid> documentRepo,
        IRepository<GrantEligibleCostItem, Guid> costItemRepo,
        IRepository<GrantStageTemplate, Guid> templateRepo,
        IRepository<GrantStageTemplateStep, Guid> stepRepo,
        FirmSignalsBuilder signalsBuilder,
        GrantMatchManager matcher,
        GrantMatchWeightResolver weightResolver,
        GrantDifficultyCalculator difficulty,
        IIdentityUserRepository userRepo,
        IDataFilter<IMultiTenant> mtFilter,
        GrantParameterCriterionManager parameterCriteria,
        IRepository<FirmParameterDefinition, Guid> parameterDefinitionRepo,
        IRepository<GrantRecommendationEvent, Guid> eventRepo,
        GrantHistoryManager history)
    {
        _history = history;
        _eventRepo = eventRepo;
        _parameterCriteria = parameterCriteria;
        _parameterDefinitionRepo = parameterDefinitionRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _criteriaRepo = criteriaRepo;
        _appRepo = appRepo;
        _interestRepo = interestRepo;
        _hostRecRepo = hostRecRepo;
        _bookmarkRepo = bookmarkRepo;
        _documentRepo = documentRepo;
        _costItemRepo = costItemRepo;
        _templateRepo = templateRepo;
        _stepRepo = stepRepo;
        _signalsBuilder = signalsBuilder;
        _matcher = matcher;
        _weightResolver = weightResolver;
        _difficulty = difficulty;
        _userRepo = userRepo;
        _mtFilter = mtFilter;
    }

    public async Task<List<GrantRecommendationDto>> GetMyRecommendationsAsync()
    {
        return (await BuildOpenCallFeedAsync()).Where(r => r.IsRecommended && !r.IsDismissed).ToList();
    }

    public Task<List<GrantRecommendationDto>> GetOpenCallsAsync()
    {
        return BuildOpenCallFeedAsync();
    }

    public async Task<bool> ToggleBookmarkAsync(Guid grantCallId)
    {
        // Takip satırı FİRMANINDIR (kişiye ait değil): yazma izni ister.
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var existing = await _bookmarkRepo.FirstOrDefaultAsync(b => b.GrantCallId == grantCallId);
        if (existing != null)
        {
            await _bookmarkRepo.DeleteAsync(existing, autoSave: true);
            return false;
        }

        // Çağrı kimliği katalogda aranmıyordu: uydurma bir kimlik için de takip satırı açılıyordu.
        using (_mtFilter.Disable())
        {
            // Yalnız YAYINDAKİ çağrı takibe alınır: taslak çağrı kimliğiyle "var" yanıtı alınmamalı
            // (ayrıntı ucu da aynı koşulla "bulunamadı" der).
            if (!await _callRepo.AnyAsync(c =>
                    c.Id == grantCallId && c.TenantId == null && c.Status == GrantCallStatus.Acik))
            {
                throw new EntityNotFoundException(typeof(GrantCall), grantCallId);
            }
        }

        await _bookmarkRepo.InsertAsync(
            new GrantBookmark(GuidGenerator.Create(), CurrentTenant.Id, grantCallId), autoSave: true);
        return true;
    }

    public async Task DismissRecommendationAsync(DismissGrantRecommendationInput input)
    {
        // Öneri firmanın tamamı için kapanır (host da durumu görür): salt görüntüleyen kapatamaz.
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureTenantContext(input.GrantCallId);
        var snapshot = await SnapshotAsync(input.GrantCallId);

        // Başvurulmuş çağrı artık bir öneri değil, yürüyen bir iş (GrantRecommendation.Dismiss ile aynı kural).
        if (await _appRepo.AnyAsync(a => a.GrantCallId == input.GrantCallId))
        {
            return;
        }

        // Kiracı filtresi açık: yalnız bu firmaya gönderilmiş danışman önerileri bulunur.
        var hostRecs = await _hostRecRepo.GetListAsync(
            r => r.GrantCallId == input.GrantCallId && r.Source == GrantRecommendationSource.Host);
        var wasHostRecommended = hostRecs.Any(r => r.Status != GrantRecommendationStatus.Dismissed);
        foreach (var recommendation in hostRecs)
        {
            recommendation.Dismiss();
            await _hostRecRepo.UpdateAsync(recommendation, autoSave: true);
        }

        await _eventRepo.InsertAsync(GrantRecommendationEvent.Dismissed(
            GuidGenerator.Create(), CurrentTenant.Id, input.GrantCallId, snapshot.GrantId,
            input.Reason!.Value, input.Note, snapshot.Score, snapshot.Bucket, wasHostRecommended), autoSave: true);
        await Learning.RecordAsync(CurrentTenant.Id, GrantLearningEventKind.Dismissed, input.GrantCallId, input.Reason);
    }

    /// <summary>Öneri modeli verisi (Faz 6): yalnız yapay zekâ geliştirme izni açık kurumda yazar.</summary>
    private GrantLearningRecorder Learning => LazyServiceProvider.LazyGetRequiredService<GrantLearningRecorder>();

    public async Task RestoreRecommendationAsync(Guid grantCallId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureTenantContext(grantCallId);
        // Kiracı filtresi açık: yalnız bu firmanın olayları.
        var last = (await _eventRepo.GetListAsync(e => e.GrantCallId == grantCallId))
            .OrderByDescending(e => e.CreationTime)
            .FirstOrDefault();
        if (last?.Kind != GrantRecommendationEventKind.Dismissed)
        {
            return; // çift tık ya da zaten açık
        }

        var snapshot = await SnapshotAsync(grantCallId);
        var hostRecs = await _hostRecRepo.GetListAsync(
            r => r.GrantCallId == grantCallId && r.Source == GrantRecommendationSource.Host);
        foreach (var recommendation in hostRecs)
        {
            recommendation.Restore();
            await _hostRecRepo.UpdateAsync(recommendation, autoSave: true);
        }

        await _eventRepo.InsertAsync(GrantRecommendationEvent.Restored(
            GuidGenerator.Create(), CurrentTenant.Id, grantCallId, snapshot.GrantId,
            snapshot.Score, snapshot.Bucket, hostRecs.Count > 0), autoSave: true);
        await Learning.RecordAsync(CurrentTenant.Id, GrantLearningEventKind.Restored, grantCallId);
    }

    /// <summary>Öneri tepkisi firmanındır: host bağlamında kiracısız olay satırı yazılmaz.</summary>
    private void EnsureTenantContext(Guid grantCallId)
    {
        if (CurrentTenant.Id == null)
        {
            throw new EntityNotFoundException(typeof(GrantRecommendation), grantCallId);
        }
    }

    /// <summary>
    /// Olay anındaki skor ve uygunluk kovası — akış kartıyla AYNI hesap. Yalnız yayındaki açık
    /// çağrı için; taslak/kapalı/başka kiracının çağrısı "bulunamadı" olur (ayrıntı ucuyla aynı kapı).
    /// </summary>
    private async Task<(Guid GrantId, int Score, GrantEligibilityBucket Bucket)> SnapshotAsync(Guid grantCallId)
    {
        var signals = await _signalsBuilder.BuildAsync(CurrentTenant.Id);
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(
                c => c.Id == grantCallId && c.Status == GrantCallStatus.Acik && c.TenantId == null);
            if (call == null || call.IsPastDeadline(Clock.Now))
            {
                throw new EntityNotFoundException(typeof(GrantCall), grantCallId);
            }

            var grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                        ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
            var tags = await _criteriaRepo.GetListAsync(t => t.GrantId == grant.Id && t.TenantId == null);
            var score = _matcher.Score(signals, grant, tags, await _weightResolver.ResolveAsync(grant.Id));
            var eligibility = _matcher.Evaluate(signals, grant, tags, Clock.Now.Date,
                await _parameterCriteria.ResolveAsync(grant.Id));
            return (grant.Id, score, eligibility.Bucket);
        }
    }

    public async Task MarkRecommendationSeenAsync(Guid grantCallId)
    {
        // Kiracı filtresi açık: yalnız bu firmaya gönderilmiş yeni öneriler. Öneri yoksa sessizce
        // geçilir — ayrıntı her açılışta çağırır, önerisiz çağrı hata değildir.
        var recommendations = await _hostRecRepo.GetListAsync(r => r.GrantCallId == grantCallId
            && r.Source == GrantRecommendationSource.Host
            && r.Status == GrantRecommendationStatus.New);

        foreach (var recommendation in recommendations)
        {
            recommendation.MarkSeen();
            await _hostRecRepo.UpdateAsync(recommendation, autoSave: true);
        }

        // Ayrıntı her açılışta buraya gelir: gösterim olarak (günde bir) öneri modeline yazılır.
        await Learning.RecordAsync(CurrentTenant.Id, GrantLearningEventKind.DetailViewed, grantCallId);
    }

    public async Task SetBookmarkNoteAsync(SetGrantBookmarkNoteInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        // Kiracı filtresi açık: başka firmanın takibi bulunmaz. Takipte olmayan çağrıya
        // not yazılmaz — not takibin parçasıdır, yerine geçmez.
        var bookmark = await _bookmarkRepo.FirstOrDefaultAsync(b => b.GrantCallId == input.GrantCallId)
                       ?? throw new EntityNotFoundException(typeof(GrantBookmark), input.GrantCallId);
        bookmark.SetNote(input.Note);
        await _bookmarkRepo.UpdateAsync(bookmark, autoSave: true);
    }

    public async Task<GrantCallDetailDto> GetCallDetailAsync(Guid grantCallId)
    {
        var signals = await _signalsBuilder.BuildAsync(CurrentTenant.Id);
        var applied = (await _appRepo.GetListAsync()).Select(a => a.GrantCallId).ToHashSet();
        var bookmarked = (await _bookmarkRepo.GetListAsync()).Select(b => b.GrantCallId).ToHashSet();
        // Aynı çağrıya birden fazla talep bırakılabilir (red sonrası yeniden bildirim);
        // ekran SON kaydı gösterir, eski gerekçe geçmişte kalır.
        var interest = (await _interestRepo.GetListAsync(i => i.GrantCallId == grantCallId))
            .OrderByDescending(i => i.CreationTime)
            .FirstOrDefault();
        // H-07 · Danışmanın bu çağrı için gönderdiği (kapatılmamış) öneri ve notu.
        var hostRec = (await _hostRecRepo.GetListAsync(r => r.GrantCallId == grantCallId
                && r.Source == GrantRecommendationSource.Host
                && r.Status != GrantRecommendationStatus.Dismissed))
            .OrderByDescending(r => r.CreationTime)
            .FirstOrDefault();
        // "İlgilenmiyorum": çağrının SON olayı kapatmaysa kapalı.
        var lastEvent = (await _eventRepo.GetListAsync(e => e.GrantCallId == grantCallId))
            .OrderByDescending(e => e.CreationTime)
            .FirstOrDefault();
        var dismissal = lastEvent?.Kind == GrantRecommendationEventKind.Dismissed ? lastEvent : null;
        var today = Clock.Now.Date;

        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(
                c => c.Id == grantCallId && c.Status == GrantCallStatus.Acik && c.TenantId == null);
            // Son tarihi geçmiş çağrı da kapalı sayılır (otomatik kapanış çalışana kadar durumu "Açık" kalır).
            if (call == null || call.IsPastDeadline(Clock.Now))
            {
                // Taslak/kapalı çağrı ya da başka kiracının satırı — kiracıya YOK sayılır.
                throw new EntityNotFoundException(typeof(GrantCall), grantCallId);
            }

            var grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                        ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
            var tags = await _criteriaRepo.GetListAsync(t => t.GrantId == grant.Id && t.TenantId == null);
            var documents = await _documentRepo.GetListAsync(d => d.GrantId == grant.Id && d.TenantId == null);
            var costItems = await _costItemRepo.GetListAsync(c => c.GrantId == grant.Id && c.TenantId == null);
            var steps = await ResolveStepsAsync(grant.StageTemplateId);

            var weights = await _weightResolver.ResolveAsync(grant.Id);
            var breakdown = _matcher.Explain(signals, grant, tags, weights);
            var eligibility = _matcher.Evaluate(signals, grant, tags, today, await _parameterCriteria.ResolveAsync(grant.Id));
            var parameterRules = await MapParameterRulesAsync(eligibility, signals);
            var history = await _history.FindSummaryAsync(grant.Id);
            var days = DaysRemaining(call, today);
            var difficulty = _difficulty.Calculate(
                grant, documents.Count, documents.Any(d => d.RequiresESignature), steps.Count, days);

            return new GrantCallDetailDto
            {
                GrantCallId = call.Id,
                GrantId = grant.Id,
                GrantName = grant.Name,
                Issuer = grant.Issuer,
                Description = grant.Description,
                PosterFileName = grant.PosterFileName,
                SourceUrl = call.SourceUrl ?? grant.SourceUrl,
                Objective = grant.Objective,
                Priorities = grant.Priorities,
                EligibleApplicants = grant.EligibleApplicants,
                Period = call.Period,
                Deadline = call.Deadline,
                DaysRemaining = days,
                MinAmount = grant.MinAmount,
                MaxAmount = grant.MaxAmount,
                Currency = grant.Currency,
                SupportRatePercent = grant.SupportRatePercent,
                CoFinancingRatePercent = grant.SupportRatePercent.HasValue
                    ? 100 - grant.SupportRatePercent.Value
                    : null,
                ProjectDurationMonths = grant.ProjectDurationMonths,
                RepaymentType = grant.RepaymentType,
                HasAdvancePayment = grant.HasAdvancePayment,
                RequiresGuaranteeLetter = grant.RequiresGuaranteeLetter,
                Bucket = eligibility.Bucket,
                Rules = eligibility.Rules
                    .Select(r =>
                    {
                        var (firmValue, grantValue) = RuleValues(r.Rule, signals, grant, tags, today);
                        return new GrantRuleCheckDto
                        {
                            Rule = r.Rule,
                            Outcome = r.Outcome,
                            FirmValue = firmValue,
                            GrantValue = grantValue
                        };
                    })
                    .ToList(),
                // "Eksik iki şart eleyici değil" notu: eleyen kural yokken gösterilir.
                ParameterRules = parameterRules,
                MissingRulesAreNotBlocking = eligibility.UnknownCount > 0 && eligibility.IsEligible,
                CostItems = costItems
                    .OrderBy(c => c.Kind)
                    .Select(c => new GrantEligibleCostItemDto { Kind = c.Kind, LimitPercent = c.LimitPercent })
                    .ToList(),
                StageSteps = steps
                    .Select(s => new GrantStageTemplateStepDto
                    {
                        Order = s.Order,
                        Name = s.Name,
                        Note = s.Note,
                        Owner = s.Owner,
                        RequiredDocumentsNote = s.RequiredDocumentsNote,
                        CompletionCondition = s.CompletionCondition,
                        ReminderDays = s.ReminderDays
                    })
                    .ToList(),
                Documents = documents
                    .OrderBy(d => d.Order)
                    .Select(d => new GrantDocumentRequirementDto
                    {
                        Order = d.Order,
                        Name = d.Name,
                        Obligation = d.Obligation,
                        UploaderParty = d.UploaderParty,
                        RequiresESignature = d.RequiresESignature
                    })
                    .ToList(),
                WinnerHistory = history is { IsPresentable: true } ? GrantHistoryAppService.ToDto(history) : null,
                Score = breakdown.Total,
                IsDesiredProgram = breakdown.IsDesiredProgram,
                SimilarLikedProgram = breakdown.SimilarLikedProgram,
                SimilarOutOfScopeProgram = breakdown.SimilarOutOfScopeProgram,
                PreferenceExclusion = breakdown.Exclusion,
                ScoreDimensions = breakdown.Dimensions
                    .Select(d => new GrantScoreDimensionDto
                    {
                        Dimension = d.Dimension,
                        Value = d.Value,
                        Weight = d.Weight
                    })
                    .ToList(),
                MissingFirmData = breakdown.MissingFirmData?.ToList() ?? new(),
                Difficulty = difficulty.Level,
                DifficultyReasons = difficulty.Reasons.ToList(),
                IsHard = difficulty.IsHard,
                Similar = await BuildSimilarAsync(call, grant, signals, today),
                AlreadyApplied = applied.Contains(call.Id),
                IsBookmarked = bookmarked.Contains(call.Id),
                RequiresConsortium = grant.RequiresConsortium,
                IsHostRecommended = hostRec != null,
                HostRecommendationNote = hostRec?.Note,
                IsDismissed = dismissal != null,
                DismissReason = dismissal?.Reason,
                InterestId = interest?.Id,
                InterestCreationTime = interest?.CreationTime,
                InterestWithdrawnAt = interest?.WithdrawnAt,
                InterestStatus = interest?.Status,
                InterestFeedback = interest?.HostFeedback,
                InterestApplicationId = interest?.GrantApplicationId
            };
        }
    }

    /// <summary>
    /// Sihirbazla AYNI hesap (<see cref="GrantBudgetCalculator"/>); oran, kalem limitleri ve tavan istemciden
    /// alınmaz, katalogdan okunur. Programın desteklemediği kalem türleri hesaba girmez. Kayıt yok.
    /// </summary>
    public async Task<GrantBudgetEstimateDto> EstimateBudgetAsync(EstimateGrantBudgetInput input)
    {
        using (_mtFilter.Disable())
        {
            // Detay ekranıyla aynı kapı: yalnız katalogdaki (TenantId null) açık çağrı.
            var call = await _callRepo.FirstOrDefaultAsync(
                           c => c.Id == input.GrantCallId && c.Status == GrantCallStatus.Acik && c.TenantId == null)
                       ?? throw new EntityNotFoundException(typeof(GrantCall), input.GrantCallId);
            if (call.IsPastDeadline(Clock.Now))
            {
                throw new EntityNotFoundException(typeof(GrantCall), input.GrantCallId);
            }
            var grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                        ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
            var costItems = await _costItemRepo.GetListAsync(c => c.GrantId == grant.Id && c.TenantId == null);

            var amounts = input.Lines
                .GroupBy(l => l.Kind)
                .ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
            var budget = GrantBudgetCalculator.Calculate(
                costItems
                    .OrderBy(c => c.Kind)
                    .Select(c => new GrantBudgetCalculator.LineInput(
                        c.Kind, amounts.TryGetValue(c.Kind, out var amount) ? amount : 0m, c.LimitPercent)),
                grant.SupportRatePercent,
                grant.TryMaxAmount);

            return new GrantBudgetEstimateDto
            {
                Lines = budget.Lines
                    .Select(l => new GrantBudgetEstimateLineDto
                    {
                        Kind = l.Kind,
                        SupportAmount = l.SupportAmount,
                        LimitApplied = l.LimitApplied
                    })
                    .ToList(),
                TotalProject = budget.TotalProject,
                TotalSupport = budget.TotalSupport,
                OwnContribution = budget.OwnContribution,
                CapApplied = budget.CapApplied
            };
        }
    }

    /// <summary>Aynı kurumun ya da en yüksek skorlu diğer açık çağrılar (en fazla 3).</summary>
    private async Task<List<GrantSimilarCallDto>> BuildSimilarAsync(
        GrantCall call, Grant grant, FirmSignals signals, DateTime today)
    {
        var others = (await _callRepo.GetListAsync(
                c => c.Status == GrantCallStatus.Acik && c.TenantId == null && c.Id != call.Id))
            .Where(c => c.IsOpenOn(Clock.Now))
            .ToList();
        if (others.Count == 0)
        {
            return new List<GrantSimilarCallDto>();
        }

        var grantIds = others.Select(c => c.GrantId).Distinct().ToList();
        var grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null))
            .ToDictionary(g => g.Id);
        var tagsByGrant = (await _criteriaRepo.GetListAsync(t => grantIds.Contains(t.GrantId) && t.TenantId == null))
            .GroupBy(t => t.GrantId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<GrantCriteriaTag>)g.ToList());
        var weights = await _weightResolver.ResolveManyAsync(grantIds);

        return others
            .Where(c => grants.ContainsKey(c.GrantId))
            .Select(c =>
            {
                var g = grants[c.GrantId];
                var tags = tagsByGrant.TryGetValue(g.Id, out var t) ? t : new List<GrantCriteriaTag>();
                return new GrantSimilarCallDto
                {
                    GrantCallId = c.Id,
                    GrantName = g.Name,
                    Issuer = g.Issuer,
                    Score = _matcher.Score(signals, g, tags, weights[g.Id])
                };
            })
            // Aynı kurumun çağrıları önce, sonra skor.
            .OrderByDescending(s => s.Issuer == grant.Issuer)
            .ThenByDescending(s => s.Score)
            .Take(3)
            .ToList();
    }

    private async Task<List<GrantStageTemplateStep>> ResolveStepsAsync(Guid? templateId)
    {
        // Programın şablonu yoksa varsayılan şablon gösterilir (3b tohumu).
        var id = templateId;
        if (id == null)
        {
            var def = await _templateRepo.FirstOrDefaultAsync(t => t.IsDefault);
            id = def?.Id;
        }
        if (id == null)
        {
            return new List<GrantStageTemplateStep>();
        }
        return (await _stepRepo.GetListAsync(s => s.StageTemplateId == id.Value))
            .OrderBy(s => s.Order)
            .ToList();
    }

    private async Task<List<GrantRecommendationDto>> BuildOpenCallFeedAsync()
    {
        // 1) Firma sinyalleri (profil + proje geçmişi).
        var signals = await _signalsBuilder.BuildAsync(CurrentTenant.Id);

        // 2) Başvurduğum çağrılar + takip ettiklerim (tenant-scoped).
        var appliedIds = (await _appRepo.GetListAsync()).Select(a => a.GrantCallId).ToHashSet();
        var bookmarks = (await _bookmarkRepo.GetListAsync()).ToDictionary(b => b.GrantCallId);
        var bookmarkedIds = bookmarks.Keys.ToHashSet();

        // 13b · Firma adına işaretleyen danışman host kullanıcısıdır; kiracı sorgulayamaz,
        // filtre kapalı okunur. Yalnız gerektiğinde (işaretleyen varsa).
        var markerIds = bookmarks.Values.Where(b => b.MarkedByUserId.HasValue).Select(b => b.MarkedByUserId!.Value).Distinct().ToList();
        var markerNames = new Dictionary<Guid, string>();
        if (markerIds.Count > 0)
        {
            using (_mtFilter.Disable())
            {
                foreach (var user in await _userRepo.GetListByIdsAsync(markerIds))
                {
                    var full = $"{user.Name} {user.Surname}".Trim();
                    markerNames[user.Id] = full.IsNullOrWhiteSpace() ? user.UserName : full;
                }
            }
        }

        // 2a) Bıraktığım ilgi talepleri — kart CTA'sı buna bakar. Çağrı başına SON kayıt.
        // 🔴 Havuz fikri (çağrısız) süzülür: null anahtar ToDictionary'de patlar ve akış hiç açılmaz.
        var interestByCall = (await _interestRepo.GetListAsync(i => i.GrantCallId != null))
            .GroupBy(i => i.GrantCallId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(i => i.CreationTime).First().Status);

        // 2b) Host'un gönderdiği aktif öneriler (B3, tenant-scoped, Dismissed hariç) ve notları (H-07).
        var hostRecNotes = (await _hostRecRepo.GetListAsync(
                r => r.Source == GrantRecommendationSource.Host && r.Status != GrantRecommendationStatus.Dismissed))
            .GroupBy(r => r.GrantCallId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.CreationTime).First().Note);

        // 2c) "İlgilenmiyorum": çağrı başına SON olay kapatmaysa kapalı (tenant-scoped).
        var dismissals = (await _eventRepo.GetListAsync())
            .GroupBy(e => e.GrantCallId)
            .Select(g => g.OrderByDescending(e => e.CreationTime).First())
            .Where(e => e.Kind == GrantRecommendationEventKind.Dismissed)
            .ToDictionary(e => e.GrantCallId);

        // 3) Katalog (host TenantId=null → filtreyi kapat).
        // 🔴 Filtre kapalıyken TenantId koşulu ELLE konur: aksi halde sorgu TÜM kiracıların
        // çağrılarını döndürür ve kiracı, başka kiracının kataloğunu görür. Filtre yalnız
        // host satırlarına ERİŞMEK için kapatılıyor, kapsamı genişletmek için değil.
        var result = new List<GrantRecommendationDto>();
        using (_mtFilter.Disable())
        {
            // Son başvuru tarihi geçen çağrı önerilmez (otomatik kapanış çalışana kadar "Açık" kalır).
            var openCalls = (await _callRepo.GetListAsync(
                    c => c.Status == GrantCallStatus.Acik && c.TenantId == null))
                .Where(c => c.IsOpenOn(Clock.Now))
                .ToList();
            if (openCalls.Count == 0)
            {
                return result;
            }

            var grantIds = openCalls.Select(c => c.GrantId).Distinct().ToList();
            var grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null))
                .ToDictionary(g => g.Id);
            var tagsByGrant = (await _criteriaRepo.GetListAsync(t => grantIds.Contains(t.GrantId) && t.TenantId == null))
                .GroupBy(t => t.GrantId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<GrantCriteriaTag>)g.ToList());
            var docsByGrant = (await _documentRepo.GetListAsync(d => grantIds.Contains(d.GrantId) && d.TenantId == null))
                .GroupBy(d => d.GrantId)
                .ToDictionary(g => g.Key, g => g.ToList());
            var stepCountByTemplate = (await _stepRepo.GetListAsync())
                .GroupBy(s => s.StageTemplateId)
                .ToDictionary(g => g.Key, g => g.Count());
            var weightsByGrant = await _weightResolver.ResolveManyAsync(grantIds);
            var criteriaByGrant = await _parameterCriteria.ResolveManyAsync(grantIds);
            var parameterNames = (await _parameterDefinitionRepo.GetListAsync(d => d.SystemKey == null))
                .ToDictionary(d => d.Id, d => d.Name);

            var today = Clock.Now.Date;
            foreach (var call in openCalls)
            {
                if (!grants.TryGetValue(call.GrantId, out var grant))
                {
                    continue;
                }
                var gtags = tagsByGrant.TryGetValue(call.GrantId, out var lst)
                    ? lst : (IReadOnlyList<GrantCriteriaTag>)new List<GrantCriteriaTag>();
                var docs = docsByGrant.GetValueOrDefault(grant.Id) ?? new List<GrantDocumentRequirement>();
                var stepCount = grant.StageTemplateId.HasValue
                    ? stepCountByTemplate.GetValueOrDefault(grant.StageTemplateId.Value)
                    : 0;

                var breakdown = _matcher.Explain(signals, grant, gtags, weightsByGrant[grant.Id]);
                var score = breakdown.Total;
                var eligibility = _matcher.Evaluate(signals, grant, gtags, today,
                    criteriaByGrant.GetValueOrDefault(grant.Id) ?? Array.Empty<GrantParameterCriterion>());
                var days = DaysRemaining(call, today);
                var isHostRecommended = hostRecNotes.ContainsKey(call.Id);

                var reasonRule = ReasonRuleOf(eligibility);
                var (reasonFirm, reasonGrant) = reasonRule.HasValue
                    ? RuleValues(reasonRule.Value, signals, grant, gtags, today)
                    : (null, null);

                result.Add(new GrantRecommendationDto
                {
                    GrantCallId = call.Id,
                    GrantId = grant.Id,
                    GrantName = grant.Name,
                    Issuer = grant.Issuer,
                    PosterFileName = grant.PosterFileName,
                    Period = call.Period,
                    Deadline = call.Deadline,
                    DaysRemaining = days,
                    MaxAmount = grant.MaxAmount,
                    Currency = grant.Currency,
                    SupportRatePercent = grant.SupportRatePercent,
                    MinAmount = grant.MinAmount,
                    RepaymentType = grant.RepaymentType,
                    RequiresConsortium = grant.RequiresConsortium,
                    PrefersFemaleEntrepreneur = grant.PrefersFemaleEntrepreneur,
                    PrefersYoungEntrepreneur = grant.PrefersYoungEntrepreneur,
                    Sectors = TagValues(gtags, GrantCriteriaKind.Sektor),
                    Regions = TagValues(gtags, GrantCriteriaKind.Bolge),
                    Keywords = TagValues(gtags, GrantCriteriaKind.AnahtarKelime),
                    Score = score,
                    ScoreDimensions = breakdown.Dimensions
                        .Select(d => new GrantScoreDimensionDto { Dimension = d.Dimension, Value = d.Value, Weight = d.Weight })
                        .ToList(),
                    MissingFirmData = breakdown.MissingFirmData?.ToList() ?? new(),
                    AlreadyApplied = appliedIds.Contains(call.Id),
                    InterestStatus = interestByCall.TryGetValue(call.Id, out var interestStatus)
                        ? interestStatus
                        : null,
                    IsHostRecommended = isHostRecommended,
                    HostRecommendationNote = hostRecNotes.GetValueOrDefault(call.Id),
                    IsDesiredProgram = breakdown.IsDesiredProgram,
                    IsNew = call.IsNewOn(today),
                    SimilarLikedProgram = breakdown.SimilarLikedProgram,
                    SimilarOutOfScopeProgram = breakdown.SimilarOutOfScopeProgram,
                    PreferenceExclusion = breakdown.Exclusion,
                    // Kurum türü programa hiç uymuyorsa (yalnız şirkete açık programda dernek) skor
                    // ne olursa olsun önerilmez; "Tümü"nde gerekçesiyle soluk durur. Programın bölgesi
                    // dışındaki kurum da öyle. Host bilerek önerdiyse onun kararı geçerli.
                    IsRecommended = isHostRecommended
                                    || (score >= grant.MinMatchScore
                                        && !eligibility.IsExcludedByApplicantType
                                        && !eligibility.IsExcludedByRegion),
                    Bucket = eligibility.Bucket,
                    PassedRules = RulesWith(eligibility, GrantRuleOutcome.Passed),
                    FailedRules = RulesWith(eligibility, GrantRuleOutcome.Failed),
                    UnknownRules = RulesWith(eligibility, GrantRuleOutcome.Unknown),
                    // Kart gerekçesi: önce eleyen, yoksa ölçülemeyen parametre şartının adı.
                    FailedParameter = ParameterNameWith(eligibility, parameterNames, r => r.IsEliminating && r.Outcome == GrantRuleOutcome.Failed),
                    UnknownParameter = ParameterNameWith(eligibility, parameterNames, r => r.Outcome == GrantRuleOutcome.Unknown),
                    FailedParameters = ParameterNamesWith(eligibility, parameterNames, r => r.IsEliminating && r.Outcome == GrantRuleOutcome.Failed),
                    UnknownParameters = ParameterNamesWith(eligibility, parameterNames, r => r.Outcome == GrantRuleOutcome.Unknown),
                    ReasonRule = reasonRule,
                    ReasonFirmValue = reasonFirm,
                    ReasonGrantValue = reasonGrant,
                    IsFixable = eligibility.IsFixable,
                    Difficulty = _difficulty
                        .Calculate(grant, docs.Count, docs.Any(d => d.RequiresESignature), stepCount, days)
                        .Level,
                    IsBookmarked = bookmarkedIds.Contains(call.Id),
                    BookmarkNote = bookmarks.TryGetValue(call.Id, out var bm) ? bm.Note : null,
                    BookmarkedAt = bm?.CreationTime,
                    BookmarkedByName = bm?.MarkedByUserId is { } markerId ? markerNames.GetValueOrDefault(markerId) : null,
                    IsDismissed = dismissals.TryGetValue(call.Id, out var dismissal),
                    DismissReason = dismissal?.Reason,
                    DismissedAt = dismissal?.CreationTime
                });
            }
        }

        // Kurumun başvurmak istediği program aynı uygunluk kovasında en üste çıkar; daha iyi
        // kovadaki programın önüne geçmez.
        return result
            .OrderByDescending(r => r.IsRecommended)
            .ThenBy(r => r.Bucket)
            .ThenByDescending(r => r.IsDesiredProgram)
            .ThenByDescending(r => r.Score)
            .ThenBy(r => r.DaysRemaining ?? int.MaxValue)
            .ToList();
    }

    private static string? ParameterNameWith(
        GrantEligibilityResult eligibility,
        IReadOnlyDictionary<Guid, string> names,
        Func<GrantParameterRuleResult, bool> predicate)
        => ParameterNamesWith(eligibility, names, predicate).FirstOrDefault();

    private static List<string> ParameterNamesWith(
        GrantEligibilityResult eligibility,
        IReadOnlyDictionary<Guid, string> names,
        Func<GrantParameterRuleResult, bool> predicate)
        => eligibility.ParameterRules.Where(predicate)
            .Select(r => names.GetValueOrDefault(r.DefinitionId))
            .OfType<string>()
            .ToList();

    /// <summary>
    /// Parametreye bağlı şartların detay tablosundaki satırları: kurumun değeri ve programın
    /// istediği. Metin üretilmez; istemci yerelleştirir.
    /// </summary>
    private async Task<List<GrantParameterRuleCheckDto>> MapParameterRulesAsync(GrantEligibilityResult eligibility, FirmSignals signals)
    {
        if (eligibility.ParameterRules.Count == 0)
        {
            return new List<GrantParameterRuleCheckDto>();
        }

        var ids = eligibility.ParameterRules.Select(r => r.DefinitionId).Distinct().ToList();
        var definitions = (await _parameterDefinitionRepo.GetListAsync(d => ids.Contains(d.Id))).ToDictionary(d => d.Id);
        var c = CultureInfo.InvariantCulture;

        return eligibility.ParameterRules
            .Where(r => definitions.ContainsKey(r.DefinitionId))
            .Select(r =>
            {
                var definition = definitions[r.DefinitionId];
                signals.Parameters.TryGetValue(r.DefinitionId, out var value);
                return new GrantParameterRuleCheckDto
                {
                    Code = definition.Code,
                    Name = definition.Name,
                    DataType = definition.DataType,
                    Outcome = r.Outcome,
                    IsEliminating = r.IsEliminating,
                    IsStale = value?.IsStale == true,
                    FirmValue = value == null ? null
                        : value.Number?.ToString("0.##", c)
                          ?? value.Bool?.ToString().ToLowerInvariant()
                          ?? value.Text
                          ?? (value.Choices.Count > 0 ? string.Join(", ", value.Choices) : null),
                    // Ölçüt yoksa şart programın kendi alanından türemiştir (eş finansman).
                    Operator = r.Criterion?.Operator,
                    GrantValue = r.Criterion == null ? null
                        : r.Criterion.ValueNumber?.ToString("0.##", c)
                          ?? r.Criterion.ValueBool?.ToString().ToLowerInvariant()
                          ?? r.Criterion.ValueText
                };
            })
            .ToList();
    }

    private static int? DaysRemaining(GrantCall call, DateTime today)
        => call.Deadline.HasValue ? (int)(call.Deadline.Value.Date - today).TotalDays : null;

    private static List<string> TagValues(IReadOnlyList<GrantCriteriaTag> tags, GrantCriteriaKind kind)
        => tags.Where(t => t.Kind == kind).Select(t => t.Value).Distinct().OrderBy(v => v).ToList();

    private static List<GrantEligibilityRule> RulesWith(GrantEligibilityResult r, GrantRuleOutcome outcome)
        => r.Rules.Where(x => x.Outcome == outcome).Select(x => x.Rule).OrderBy(x => x).ToList();

    /// <summary>Tek satırlık gerekçenin dayanacağı şart: önce eleyen, yoksa ölçülemeyen.</summary>
    private static GrantEligibilityRule? ReasonRuleOf(GrantEligibilityResult r)
    {
        var failed = r.Rules.Where(x => x.Outcome == GrantRuleOutcome.Failed).OrderBy(x => x.Rule).ToList();
        if (failed.Count > 0)
        {
            return failed[0].Rule;
        }
        var unknown = r.Rules.Where(x => x.Outcome == GrantRuleOutcome.Unknown).OrderBy(x => x.Rule).ToList();
        return unknown.Count > 0 ? unknown[0].Rule : null;
    }

    /// <summary>
    /// Gerekçe ve uygunluk tablosu için (firmadaki değer, programın istediği) çifti.
    /// Metin üretilmez — istemci bu değerlerle yerelleştirilmiş cümleyi kurar.
    /// </summary>
    private static (string? FirmValue, string? GrantValue) RuleValues(
        GrantEligibilityRule rule, FirmSignals firm, Grant grant, IReadOnlyList<GrantCriteriaTag> grantTags, DateTime today)
    {
        var c = CultureInfo.InvariantCulture;
        return rule switch
        {
            GrantEligibilityRule.CompanySize => (
                firm.Size.HasValue ? ((int)firm.Size.Value).ToString(c) : null,
                grant.EligibleCompanySizes.ToString(c)),
            GrantEligibilityRule.CompanyAge => (
                firm.FoundedOn.HasValue ? YearsSince(firm.FoundedOn.Value, today).ToString(c) : null,
                Range(grant.MinCompanyAgeYears, grant.MaxCompanyAgeYears)),
            GrantEligibilityRule.Trl => (
                firm.Trl?.ToString(c),
                Range(grant.MinTrl, grant.MaxTrl)),
            GrantEligibilityRule.StaffCount => (
                firm.StaffCount?.ToString(c),
                grant.MinStaffCount?.ToString(c)),
            GrantEligibilityRule.RdStaffCount => (
                firm.RdStaffCount?.ToString(c),
                grant.MinRdStaffCount?.ToString(c)),
            GrantEligibilityRule.Revenue => (
                firm.AnnualRevenue?.ToString(c),
                Range(grant.MinRevenue, grant.MaxRevenue)),
            GrantEligibilityRule.Consortium => (
                firm.HasConsortiumPartner?.ToString().ToLowerInvariant(),
                grant.MinConsortiumPartners?.ToString(c) ?? "1"),
            GrantEligibilityRule.Region => (
                TurkeyProvinces.JoinKnown(firm.Tags.Where(t => t.Kind == GrantCriteriaKind.Bolge).Select(t => t.Value)),
                TurkeyProvinces.JoinKnown(grantTags.Where(t => t.Kind == GrantCriteriaKind.Bolge).Select(t => t.Value))),
            GrantEligibilityRule.OrganizationType => OrganizationTypeRuleValues.Of(firm, grant),
            _ => (null, null)
        };
    }

    /// <summary>
    /// Açık uçlu aralık okunabilir yazılır: yalnız alt sınır varsa "2+", yalnız üst sınır
    /// varsa "≤7". Ham "2-" biçimi kullanıcıya yarım cümle gibi görünüyordu.
    /// </summary>
    private static string? Range<T>(T? min, T? max) where T : struct
        => (min, max) switch
        {
            (null, null) => null,
            (not null, null) => $"{min}+",
            (null, not null) => $"≤{max}",
            _ => $"{min}-{max}"
        };

    private static int YearsSince(DateTime from, DateTime today)
    {
        var years = today.Year - from.Year;
        if (from.Date > today.AddYears(-years))
        {
            years--;
        }
        return years < 0 ? 0 : years;
    }
}
