using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// Host · Öneri karnesi. Kurumların tepkileri (ilgi, takip, başvuru, "İlgilenmiyorum") kiracılarda durur;
/// kiracı süzgeci kapalı sayılır. "Uygun kurum" ve boyut değerleri akış kartıyla AYNI hesaptan
/// (<see cref="FirmSignalsBuilder"/> + <see cref="GrantMatchManager"/> + kayıtlı ağırlıklar) bugünkü
/// verilerle çıkar. Hiçbir şey yazmaz.
/// </summary>
public class GrantLearningBoardAppService : PlatformAppService, IGrantLearningBoardAppService
{
    private static readonly int[] AllowedWindows = { 90, 180, 365 };

    private readonly IRepository<Grant, Guid> _grantRepository;
    private readonly IRepository<GrantCall, Guid> _callRepository;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepository;
    private readonly IRepository<GrantInterest, Guid> _interestRepository;
    private readonly IRepository<GrantBookmark, Guid> _bookmarkRepository;
    private readonly IRepository<GrantApplication, Guid> _applicationRepository;
    private readonly IRepository<GrantRecommendationEvent, Guid> _eventRepository;
    private readonly IRepository<GrantRecommendation, Guid> _recommendationRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly FirmSignalsBuilder _signalsBuilder;
    private readonly GrantMatchManager _matcher;
    private readonly GrantMatchWeightResolver _weightResolver;
    private readonly GrantParameterCriterionManager _parameterCriteria;
    private readonly IDataFilter<IMultiTenant> _multiTenantFilter;

    public GrantLearningBoardAppService(
        IRepository<Grant, Guid> grantRepository,
        IRepository<GrantCall, Guid> callRepository,
        IRepository<GrantCriteriaTag, Guid> tagRepository,
        IRepository<GrantInterest, Guid> interestRepository,
        IRepository<GrantBookmark, Guid> bookmarkRepository,
        IRepository<GrantApplication, Guid> applicationRepository,
        IRepository<GrantRecommendationEvent, Guid> eventRepository,
        IRepository<GrantRecommendation, Guid> recommendationRepository,
        ITenantRepository tenantRepository,
        FirmSignalsBuilder signalsBuilder,
        GrantMatchManager matcher,
        GrantMatchWeightResolver weightResolver,
        GrantParameterCriterionManager parameterCriteria,
        IDataFilter<IMultiTenant> multiTenantFilter)
    {
        _grantRepository = grantRepository;
        _callRepository = callRepository;
        _tagRepository = tagRepository;
        _interestRepository = interestRepository;
        _bookmarkRepository = bookmarkRepository;
        _applicationRepository = applicationRepository;
        _eventRepository = eventRepository;
        _recommendationRepository = recommendationRepository;
        _tenantRepository = tenantRepository;
        _signalsBuilder = signalsBuilder;
        _matcher = matcher;
        _weightResolver = weightResolver;
        _parameterCriteria = parameterCriteria;
        _multiTenantFilter = multiTenantFilter;
    }

    [Authorize(PlatformPermissions.Grants.Edit)]
    public async Task<GrantLearningBoardDto> GetAsync(int days = 180)
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Bu işlem yalnızca host bağlamında yapılabilir.");
        }

        var window = AllowedWindows.Contains(days) ? days : 180;
        var since = Clock.Now.Date.AddDays(-(window - 1));

        // Host bağlamında süzgeç yalnız host kataloğunu (TenantId null) döndürür.
        var grants = (await _grantRepository.GetListAsync()).ToDictionary(g => g.Id);
        var calls = await _callRepository.GetListAsync();
        var grantOfCall = calls.ToDictionary(c => c.Id, c => c.GrantId);
        var openGrantIds = calls.Where(c => c.Status == GrantCallStatus.Acik).Select(c => c.GrantId).ToHashSet();

        List<(Guid Tenant, Guid Call)> liked, hostRecommended;
        List<(Guid Tenant, Guid Call, GrantDismissReason Reason)> dismissed;
        using (_multiTenantFilter.Disable())
        {
            liked = (await _interestRepository.GetListAsync(i => i.TenantId != null && i.GrantCallId != null && i.WithdrawnAt == null && i.CreationTime >= since))
                .Select(i => (i.TenantId!.Value, i.GrantCallId!.Value))
                // Danışmanın firma adına açtığı takip ("Firmalara gönder") firmanın tepkisi değildir.
                .Concat((await _bookmarkRepository.GetListAsync(b => b.TenantId != null && b.MarkedByUserId == null && b.CreationTime >= since))
                    .Select(b => (b.TenantId!.Value, b.GrantCallId)))
                .Concat((await _applicationRepository.GetListAsync(a => a.TenantId != null && a.CreationTime >= since))
                    .Select(a => (a.TenantId!.Value, a.GrantCallId)))
                .ToList();

            // Çağrının bugünkü hâli kurumun o çağrıdaki SON olayıdır: "Geri al" kapatmayı siler.
            dismissed = (await _eventRepository.GetListAsync(e => e.TenantId != null))
                .GroupBy(e => (e.TenantId!.Value, e.GrantCallId))
                .Select(g => g.OrderByDescending(e => e.CreationTime).First())
                .Where(e => e.Kind == GrantRecommendationEventKind.Dismissed && e.Reason != null && e.CreationTime >= since)
                .Select(e => (e.TenantId!.Value, e.GrantCallId, e.Reason!.Value))
                .ToList();

            hostRecommended = (await _recommendationRepository.GetListAsync(r => r.TenantId != null
                    && r.Source == GrantRecommendationSource.Host && r.CreationTime >= since))
                .Select(r => (r.TenantId!.Value, r.GrantCallId))
                .ToList();
        }

        // Çağrıdan programa: aynı programın iki çağrısına tepki veren kurum bir sayılır.
        HashSet<(Guid Tenant, Guid Grant)> ToGrant(IEnumerable<(Guid Tenant, Guid Call)> rows) => rows
            .Where(r => grantOfCall.TryGetValue(r.Call, out var g) && grants.ContainsKey(g))
            .Select(r => (r.Tenant, grantOfCall[r.Call]))
            .ToHashSet();

        var likedPairs = ToGrant(liked);
        var recommendedPairs = ToGrant(hostRecommended);
        var dismissedPairs = dismissed
            .Where(d => grantOfCall.TryGetValue(d.Call, out var g) && grants.ContainsKey(g))
            .GroupBy(d => (d.Tenant, Grant: grantOfCall[d.Call]))
            .ToDictionary(g => g.Key, g => g.Select(d => d.Reason).ToList());
        var outOfScopePairs = dismissedPairs
            .Where(p => p.Value.Contains(GrantDismissReason.OutOfScope) && !likedPairs.Contains(p.Key))
            .Select(p => p.Key)
            .ToHashSet();

        var shownGrantIds = openGrantIds
            .Concat(likedPairs.Select(p => p.Grant))
            .Concat(recommendedPairs.Select(p => p.Grant))
            .Concat(dismissedPairs.Keys.Select(p => p.Grant))
            .Where(grants.ContainsKey)
            .ToHashSet();

        var tagsOf = (await _tagRepository.GetListAsync(t => shownGrantIds.Contains(t.GrantId)))
            .GroupBy(t => t.GrantId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<GrantCriteriaTag>)g.ToList());
        var weightsOf = new Dictionary<Guid, GrantMatchWeightSet>();
        var criteriaOf = new Dictionary<Guid, IReadOnlyList<GrantParameterCriterion>>();
        foreach (var grantId in shownGrantIds)
        {
            weightsOf[grantId] = await _weightResolver.ResolveAsync(grantId);
            criteriaOf[grantId] = await _parameterCriteria.ResolveAsync(grantId);
        }

        IReadOnlyList<GrantCriteriaTag> Tags(Guid grantId) => tagsOf.GetValueOrDefault(grantId) ?? Array.Empty<GrantCriteriaTag>();

        var suitable = openGrantIds.Where(shownGrantIds.Contains).ToDictionary(id => id, _ => 0);
        var dimensionSamples = new List<(bool Liked, GrantScoreDimension Dimension)>();
        var tenants = await _tenantRepository.GetListAsync();
        var today = Clock.Now.Date;

        // Kurum başına sinyal BİR kez kurulur; her program onun üzerinde skorlanır.
        foreach (var tenant in tenants)
        {
            var signals = await _signalsBuilder.BuildAsync(tenant.Id);

            foreach (var grantId in suitable.Keys.ToList())
            {
                var eligibility = _matcher.Evaluate(signals, grants[grantId], Tags(grantId), today, criteriaOf[grantId]);
                var breakdown = _matcher.Explain(signals, grants[grantId], Tags(grantId), weightsOf[grantId]);
                if (GrantAudienceResolver.Qualifies(eligibility.Bucket, breakdown))
                {
                    suitable[grantId]++;
                }
            }

            foreach (var (pairs, isLiked) in new[] { (likedPairs, true), (outOfScopePairs, false) })
            {
                foreach (var pair in pairs.Where(p => p.Tenant == tenant.Id))
                {
                    // İlgi ve "alan dışı" birlikteyse kurumun ne dediği belirsizdir; karşılaştırmaya girmez.
                    if (isLiked && dismissedPairs.TryGetValue(pair, out var reasons) && reasons.Contains(GrantDismissReason.OutOfScope))
                    {
                        continue;
                    }

                    var breakdown = _matcher.Explain(signals, grants[pair.Grant], Tags(pair.Grant), weightsOf[pair.Grant]);
                    dimensionSamples.AddRange(breakdown.Dimensions.Select(d => (isLiked, d)));
                }
            }
        }

        var dto = new GrantLearningBoardDto { Days = window, TenantCount = tenants.Count };

        dto.Programs = shownGrantIds
            .Select(id => new GrantLearningProgramDto
            {
                GrantId = id,
                Name = grants[id].Name,
                Issuer = grants[id].Issuer,
                SuitableTenants = suitable.TryGetValue(id, out var count) ? count : null,
                HostRecommended = recommendedPairs.Count(p => p.Grant == id),
                Interested = likedPairs.Count(p => p.Grant == id),
                Dismissed = dismissedPairs.Keys.Count(p => p.Grant == id),
                DismissReasons = dismissedPairs
                    .Where(p => p.Key.Grant == id)
                    .SelectMany(p => p.Value.Distinct())
                    .GroupBy(r => r)
                    .Select(g => new GrantLearningReasonCountDto { Reason = g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count).ThenBy(r => r.Reason)
                    .ToList()
            })
            .OrderByDescending(p => p.Interested + p.Dismissed)
            .ThenByDescending(p => p.SuitableTenants ?? 0)
            .ThenBy(p => p.Name)
            .ToList();

        static int? Average(IEnumerable<int> values) => values.Any() ? (int)Math.Round(values.Average()) : null;

        dto.Dimensions = dimensionSamples
            .GroupBy(s => s.Dimension.Dimension)
            .OrderBy(g => g.Key)
            .Select(g => new GrantLearningDimensionDto
            {
                Dimension = g.Key,
                LikedCount = g.Count(s => s.Liked),
                LikedAverage = Average(g.Where(s => s.Liked).Select(s => s.Dimension.Value)),
                OutOfScopeCount = g.Count(s => !s.Liked),
                OutOfScopeAverage = Average(g.Where(s => !s.Liked).Select(s => s.Dimension.Value))
            })
            .ToList();

        return dto;
    }
}
