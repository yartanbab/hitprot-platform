using System.Threading.Tasks;
using Apya.Platform.Features;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Features;

namespace Apya.Platform.Tenants;

/// <inheritdoc cref="IReadOnlyStateAppService"/>
[Authorize]
public class ReadOnlyStateAppService : PlatformAppService, IReadOnlyStateAppService
{
    private readonly IFeatureChecker _featureChecker;
    private readonly TenantSubscriptionManager _subscriptionManager;

    public ReadOnlyStateAppService(IFeatureChecker featureChecker, TenantSubscriptionManager subscriptionManager)
    {
        _featureChecker = featureChecker;
        _subscriptionManager = subscriptionManager;
    }

    public async Task<ReadOnlyStateDto> GetAsync()
    {
        var tenantId = CurrentTenant.Id;
        if (tenantId == null || !await _featureChecker.IsEnabledAsync(PlatformFeatures.ReadOnly))
        {
            return new ReadOnlyStateDto();
        }

        // Abonelik satırları host-side'dır (MySubscriptionAppService ile aynı okuma).
        TenantSubscription? trial;
        using (CurrentTenant.Change(null))
        {
            trial = await _subscriptionManager.GetLatestEndedTrialOrNullAsync(tenantId.Value);
        }

        return new ReadOnlyStateDto
        {
            IsReadOnly = true,
            TrialEndedOn = trial?.EndDate
        };
    }
}
