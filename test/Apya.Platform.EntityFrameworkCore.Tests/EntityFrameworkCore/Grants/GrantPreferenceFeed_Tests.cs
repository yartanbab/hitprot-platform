using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Kurumsal Veriler tercihlerinin çağrı akışına etkisi: başvurmak istenen program rozetle işaretlenir ve
/// aynı uygunluk kovasında skoru daha yüksek programın önüne geçer; istenmeyen konudaki program
/// gizlenmez, yarıya inen skoru ve nedeniyle listede kalır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantPreferenceFeed_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IGrantRecommendationAppService _feed;
    private readonly FirmParameterManager _parameters;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepo;
    private readonly ICurrentTenant _currentTenant;

    public GrantPreferenceFeed_Tests()
    {
        _feed = GetRequiredService<IGrantRecommendationAppService>();
        _parameters = GetRequiredService<FirmParameterManager>();
        _grantRepo = GetRequiredService<IRepository<Grant, Guid>>();
        _callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();
        _tagRepo = GetRequiredService<IRepository<GrantCriteriaTag, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    /// <summary>Host kataloğunda açık çağrısı olan program; sektör etiketleri skoru belirler.</summary>
    private async Task<GrantCall> HostCallAsync(string name, params string[] sectors)
    {
        var grant = new Grant(Guid.NewGuid(), name, "Kurum", maxAmount: 0m, minMatchScore: 0);
        await _grantRepo.InsertAsync(grant, autoSave: true);
        foreach (var sector in sectors)
        {
            await _tagRepo.InsertAsync(new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, sector), autoSave: true);
        }
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(null, DateTime.Now.Date.AddDays(30));
        await _callRepo.InsertAsync(call, autoSave: true);
        return call;
    }

    private async Task<Guid> TenantInSectorAsync(string sector)
    {
        var tenantId = Guid.NewGuid();
        using (_currentTenant.Change(tenantId))
        {
            var profile = new FirmProfile(Guid.NewGuid(), tenantId);
            await GetRequiredService<IRepository<FirmProfile, Guid>>().InsertAsync(profile, autoSave: true);
            await GetRequiredService<IRepository<FirmProfileTag, Guid>>().InsertAsync(
                new FirmProfileTag(Guid.NewGuid(), profile.Id, GrantCriteriaKind.Sektor, sector), autoSave: true);
        }
        return tenantId;
    }

    private Task ChooseAsync(Guid tenantId, Guid definitionId, params string[] choices) => WithUnitOfWorkAsync(async () =>
    {
        using (_currentTenant.Change(tenantId))
        {
            await _parameters.SetValueAsync(definitionId, new FirmParameterInput(Choices: choices), FirmParameterOrigin.UserEntry);
        }
    });

    [Fact]
    public async Task Istenen_program_rozetlenir_ve_ayni_kovada_ustte_gelir()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var full = await HostCallAsync("Tam Örtüşen Program", sector);                       // 100
        var desired = await HostCallAsync("İstenen Program", sector, "x" + sector);          // 50 → 75 artı puanla
        var tenantId = await TenantInSectorAsync(sector);
        await ChooseAsync(tenantId, FirmParameterCatalog.DesiredProgramsId, desired.GrantId.ToString());

        using (_currentTenant.Change(tenantId))
        {
            var feed = await _feed.GetOpenCallsAsync();
            var fullRow = feed.Single(r => r.GrantCallId == full.Id);
            var desiredRow = feed.Single(r => r.GrantCallId == desired.Id);

            desiredRow.IsDesiredProgram.ShouldBeTrue();
            fullRow.IsDesiredProgram.ShouldBeFalse();
            desiredRow.Score.ShouldBe(75);
            fullRow.Score.ShouldBe(100);
            // Kartın "Neden?" penceresi: döküm ayrıntı panelindekiyle aynı hesaptan gelir.
            desiredRow.ScoreDimensions.Single(d => d.Dimension == GrantMatchDimension.Sector).Value.ShouldBe(50);
            desiredRow.ScoreDimensions.Single(d => d.Dimension == GrantMatchDimension.DesiredProgram).Value.ShouldBe(100);
            desiredRow.Bucket.ShouldBe(fullRow.Bucket, "test ön koşulu: iki program aynı kovada");
            feed.IndexOf(desiredRow).ShouldBeLessThan(feed.IndexOf(fullRow), "aynı kovada istenen program üstte");
        }
    }

    [Fact]
    public async Task Istenmeyen_konudaki_program_listede_kalir_skoru_yariya_iner()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var call = await HostCallAsync("Alan Dışı Program", sector);
        var tenantId = await TenantInSectorAsync(sector);
        await ChooseAsync(tenantId, FirmParameterCatalog.ExcludedTopicsId, sector);

        using (_currentTenant.Change(tenantId))
        {
            var row = (await _feed.GetOpenCallsAsync()).Single(r => r.GrantCallId == call.Id);

            row.Score.ShouldBe(50);
            row.PreferenceExclusion.ShouldBe(GrantPreferenceExclusion.Topic);
        }
    }

    [Fact]
    public async Task Takip_edilen_programa_benzeyen_program_on_puan_alir()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var other = "x" + sector;
        var target = await HostCallAsync("Hedef Program", sector, other);   // 50
        var followed = await HostCallAsync("Takip Edilen Program", other);
        var tenantId = await TenantInSectorAsync(sector);
        using (_currentTenant.Change(tenantId))
        {
            await GetRequiredService<IRepository<GrantBookmark, Guid>>().InsertAsync(
                new GrantBookmark(Guid.NewGuid(), tenantId, followed.Id), autoSave: true);

            var row = (await _feed.GetOpenCallsAsync()).Single(r => r.GrantCallId == target.Id);

            row.Score.ShouldBe(60);
            row.SimilarLikedProgram.ShouldBe("Takip Edilen Program");
        }
    }

    [Fact]
    public async Task Danismanin_firma_adina_actigi_takip_benzer_programa_puan_vermez()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var other = "x" + sector;
        var target = await HostCallAsync("Hedef Program", sector, other);   // 50
        var pushed = await HostCallAsync("Danışmanın Gönderdiği Program", other);
        var tenantId = await TenantInSectorAsync(sector);
        using (_currentTenant.Change(tenantId))
        {
            // "Firmalara gönder" firma adına takip açar: MarkedByUserId danışmandır.
            await GetRequiredService<IRepository<GrantBookmark, Guid>>().InsertAsync(
                new GrantBookmark(Guid.NewGuid(), tenantId, pushed.Id, markedByUserId: Guid.NewGuid()), autoSave: true);

            var row = (await _feed.GetOpenCallsAsync()).Single(r => r.GrantCallId == target.Id);

            row.Score.ShouldBe(50);
            row.SimilarLikedProgram.ShouldBeNull();
        }
    }

    [Fact]
    public async Task Yalniz_alan_disi_kapatma_benzer_programi_dusurur()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var target = await HostCallAsync("Hedef Program", sector);           // 100
        var late = await HostCallAsync("Süresi Yetişmeyen Program", sector);
        var outOfScope = await HostCallAsync("Alan Dışı Program", sector);
        var tenantId = await TenantInSectorAsync(sector);
        using (_currentTenant.Change(tenantId))
        {
            var events = GetRequiredService<IRepository<GrantRecommendationEvent, Guid>>();
            await events.InsertAsync(GrantRecommendationEvent.Dismissed(Guid.NewGuid(), tenantId, late.Id, late.GrantId,
                GrantDismissReason.NotEnoughTime, null, 100, GrantEligibilityBucket.Uygun, false), autoSave: true);
            await events.InsertAsync(GrantRecommendationEvent.Dismissed(Guid.NewGuid(), tenantId, outOfScope.Id, outOfScope.GrantId,
                GrantDismissReason.OutOfScope, null, 100, GrantEligibilityBucket.Uygun, false), autoSave: true);

            var row = (await _feed.GetOpenCallsAsync()).Single(r => r.GrantCallId == target.Id);

            row.Score.ShouldBe(75);
            row.SimilarOutOfScopeProgram.ShouldBe("Alan Dışı Program");
            row.SimilarLikedProgram.ShouldBeNull();
        }
    }

    /// <summary>Akış kartındaki "Yeni" rozeti: son 7 günde yayına giren çağrı işaretlenir, eskisi işaretlenmez.</summary>
    [Fact]
    public async Task Yeni_yayina_giren_cagri_yeni_isaretlenir_eskisi_isaretlenmez()
    {
        var sector = "s" + Guid.NewGuid().ToString("N")[..8];
        var fresh = await HostCallAsync("Yeni Açılan Program", sector);
        var old = await HostCallAsync("Eski Program", sector);
        await WithUnitOfWorkAsync(async () =>
        {
            var call = await _callRepo.GetAsync(old.Id);
            call.SetSchedule(DateTime.Now.Date.AddDays(-20), DateTime.Now.Date.AddDays(30));
            await _callRepo.UpdateAsync(call, autoSave: true);
        });
        var tenantId = await TenantInSectorAsync(sector);

        using (_currentTenant.Change(tenantId))
        {
            var feed = await _feed.GetOpenCallsAsync();
            feed.Single(r => r.GrantCallId == fresh.Id).IsNew.ShouldBeTrue();
            feed.Single(r => r.GrantCallId == old.Id).IsNew.ShouldBeFalse();
        }
    }
}
