using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Host · Öneri karnesi: kurum tepkileri program başına kurum sayısı olarak, "Geri al" ile kalkan kapatma
/// sayılmadan; boyut tablosu ilgilenilen ile "alan dışı" denen programların bugünkü boyut değerini karşılaştırır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantLearningBoard_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IGrantLearningBoardAppService _board;
    private readonly ICurrentTenant _currentTenant;

    public GrantLearningBoard_Tests()
    {
        _board = GetRequiredService<IGrantLearningBoardAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<GrantCall> HostCallAsync(string name, params string[] sectors)
    {
        var grant = await GetRequiredService<IRepository<Grant, Guid>>()
            .InsertAsync(new Grant(Guid.NewGuid(), name, "Kurum", maxAmount: 0m, minMatchScore: 0), autoSave: true);
        foreach (var sector in sectors)
        {
            await GetRequiredService<IRepository<GrantCriteriaTag, Guid>>()
                .InsertAsync(new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, sector), autoSave: true);
        }
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(null, DateTime.Now.Date.AddDays(30));
        return await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
    }

    private async Task<Guid> TenantInSectorAsync(string sector)
    {
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Firma " + Guid.NewGuid().ToString("N")[..8]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);
        using (_currentTenant.Change(tenant.Id))
        {
            var profile = new FirmProfile(Guid.NewGuid(), tenant.Id);
            await GetRequiredService<IRepository<FirmProfile, Guid>>().InsertAsync(profile, autoSave: true);
            await GetRequiredService<IRepository<FirmProfileTag, Guid>>().InsertAsync(
                new FirmProfileTag(Guid.NewGuid(), profile.Id, GrantCriteriaKind.Sektor, sector), autoSave: true);
        }
        return tenant.Id;
    }

    private async Task DismissAsync(Guid tenantId, GrantCall call, GrantDismissReason reason)
    {
        using (_currentTenant.Change(tenantId))
        {
            await GetRequiredService<IRepository<GrantRecommendationEvent, Guid>>().InsertAsync(
                GrantRecommendationEvent.Dismissed(Guid.NewGuid(), tenantId, call.Id, call.GrantId, reason, null, 100,
                    GrantEligibilityBucket.Uygun, false), autoSave: true);
        }
    }

    [Fact]
    public async Task Karne_tepkileri_kurum_basina_sayar_geri_alinan_kapatma_sayilmaz()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var followed = await HostCallAsync("Takip Edilen", sector);               // Sektör 100
        var outOfScope = await HostCallAsync("Alan Dışı", sector, "x" + sector);  // Sektör 50
        var late = await HostCallAsync("Süresi Yetişmeyen", sector);
        var liker = await TenantInSectorAsync(sector);
        var refuser = await TenantInSectorAsync(sector);

        using (_currentTenant.Change(liker))
        {
            await GetRequiredService<IRepository<GrantBookmark, Guid>>()
                .InsertAsync(new GrantBookmark(Guid.NewGuid(), liker, followed.Id), autoSave: true);
        }
        // Danışmanın firma adına açtığı takip ("Firmalara gönder") ilgi sayılmaz.
        using (_currentTenant.Change(refuser))
        {
            await GetRequiredService<IRepository<GrantBookmark, Guid>>()
                .InsertAsync(new GrantBookmark(Guid.NewGuid(), refuser, late.Id, markedByUserId: Guid.NewGuid()), autoSave: true);
        }
        await DismissAsync(refuser, outOfScope, GrantDismissReason.OutOfScope);
        await DismissAsync(liker, late, GrantDismissReason.NotEnoughTime);

        // Kapatıp geri alan kurum sayılmaz: çağrının bugünkü hâli son olaydır.
        await DismissAsync(refuser, late, GrantDismissReason.OutOfScope);
        await Task.Delay(20);
        using (_currentTenant.Change(refuser))
        {
            await GetRequiredService<IRepository<GrantRecommendationEvent, Guid>>().InsertAsync(
                GrantRecommendationEvent.Restored(Guid.NewGuid(), refuser, late.Id, late.GrantId, 100, GrantEligibilityBucket.Uygun, false),
                autoSave: true);
        }

        var board = await _board.GetAsync();

        board.Days.ShouldBe(180);
        var followedRow = board.Programs.Single(p => p.GrantId == followed.GrantId);
        followedRow.Interested.ShouldBe(1);
        followedRow.Dismissed.ShouldBe(0);
        followedRow.SuitableTenants.ShouldNotBeNull();
        followedRow.SuitableTenants!.Value.ShouldBeGreaterThanOrEqualTo(2);

        var outOfScopeRow = board.Programs.Single(p => p.GrantId == outOfScope.GrantId);
        outOfScopeRow.Dismissed.ShouldBe(1);
        outOfScopeRow.DismissReasons.Single().Reason.ShouldBe(GrantDismissReason.OutOfScope);

        var lateRow = board.Programs.Single(p => p.GrantId == late.GrantId);
        lateRow.Interested.ShouldBe(0);
        lateRow.Dismissed.ShouldBe(1);
        lateRow.DismissReasons.Single().Reason.ShouldBe(GrantDismissReason.NotEnoughTime);

        var sectorRow = board.Dimensions.Single(d => d.Dimension == GrantMatchDimension.Sector);
        sectorRow.LikedCount.ShouldBe(1);
        sectorRow.LikedAverage.ShouldBe(100);
        sectorRow.OutOfScopeCount.ShouldBe(1);
        sectorRow.OutOfScopeAverage.ShouldBe(50);
    }

    [Fact]
    public async Task Karne_yalniz_host_baglaminda_acilir()
    {
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _board.GetAsync());
        }
    }
}
