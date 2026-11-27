using System;
using System.Threading.Tasks;
using Apya.Platform.Tenants;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Tenants;

/// <summary>
/// Şeridin ve Paketim'in okuduğu durum: açık hesapta boş, deneme bitince tarihli, host elle
/// kilitlediyse tarihsiz; host bağlamında hiçbir zaman salt okunur değil.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class ReadOnlyState_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IReadOnlyStateAppService _readOnlyState;
    private readonly TenantPackageManager _packageManager;
    private readonly IRepository<TenantSubscription, Guid> _subscriptionRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public ReadOnlyState_Tests()
    {
        _readOnlyState = GetRequiredService<IReadOnlyStateAppService>();
        _packageManager = GetRequiredService<TenantPackageManager>();
        _subscriptionRepository = GetRequiredService<IRepository<TenantSubscription, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
        _clock = GetRequiredService<IClock>();
    }

    private async Task<ReadOnlyStateDto> GetInTenantAsync(Guid tenantId)
    {
        using (_currentTenant.Change(tenantId))
        {
            return await _readOnlyState.GetAsync();
        }
    }

    [Fact]
    public async Task Open_Tenant_Is_Not_ReadOnly()
    {
        var state = await WithUnitOfWorkAsync(() => GetInTenantAsync(Guid.NewGuid()));

        state.IsReadOnly.ShouldBeFalse();
        state.TrialEndedOn.ShouldBeNull();
    }

    [Fact]
    public async Task Ended_Trial_Tenant_Is_ReadOnly_With_Date()
    {
        var tenantId = Guid.NewGuid();
        var trial = TenantSubscription.CreateTrial(
            Guid.NewGuid(), tenantId, PackageCode.Premium, _clock.Now.AddDays(-20), 14);
        trial.Expire(_clock.Now.AddDays(-6));

        await WithUnitOfWorkAsync(async () =>
        {
            await _subscriptionRepository.InsertAsync(trial, autoSave: true);
            await _packageManager.SetReadOnlyAsync(tenantId, true);
        });

        var state = await WithUnitOfWorkAsync(() => GetInTenantAsync(tenantId));

        state.IsReadOnly.ShouldBeTrue();
        state.TrialEndedOn.ShouldBe(trial.EndDate);
    }

    [Fact]
    public async Task Host_Locked_Tenant_Is_ReadOnly_Without_Date()
    {
        var tenantId = Guid.NewGuid();
        await WithUnitOfWorkAsync(() => _packageManager.SetReadOnlyAsync(tenantId, true));

        var state = await WithUnitOfWorkAsync(() => GetInTenantAsync(tenantId));

        state.IsReadOnly.ShouldBeTrue();
        state.TrialEndedOn.ShouldBeNull();
    }

    [Fact]
    public async Task Host_Context_Is_Never_ReadOnly()
    {
        (await WithUnitOfWorkAsync(() => _readOnlyState.GetAsync())).IsReadOnly.ShouldBeFalse();
    }
}
