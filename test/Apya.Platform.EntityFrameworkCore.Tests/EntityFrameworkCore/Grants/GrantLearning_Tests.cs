using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Öneri modeli verisi (Faz 6, kullanıcı kararları 2026-11-30): yalnız yapay zekâ geliştirme izni açık
/// kurumda yazılır; olay o anki profil fotoğrafına bağlanır, aynı profil tek fotoğraftır; gösterim günde
/// birdir; izin kapatılınca kurumun bu kayıtları silinir, rıza delili kalır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantLearning_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IGrantRecommendationAppService _feed;
    private readonly IAiTrainingConsentAppService _consent;
    private readonly IRepository<GrantLearningEvent, Guid> _events;
    private readonly IRepository<FirmProfileSnapshot, Guid> _snapshots;
    private readonly IRepository<ConsentRecord, Guid> _consents;
    private readonly ICurrentTenant _currentTenant;

    public GrantLearning_Tests()
    {
        _feed = GetRequiredService<IGrantRecommendationAppService>();
        _consent = GetRequiredService<IAiTrainingConsentAppService>();
        _events = GetRequiredService<IRepository<GrantLearningEvent, Guid>>();
        _snapshots = GetRequiredService<IRepository<FirmProfileSnapshot, Guid>>();
        _consents = GetRequiredService<IRepository<ConsentRecord, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<GrantCall> HostCallAsync()
    {
        var grant = new Grant(Guid.NewGuid(), "Öğrenme Programı", "Kurum", maxAmount: 0m, minMatchScore: 0);
        await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        await GetRequiredService<IRepository<GrantCriteriaTag, Guid>>().InsertAsync(
            new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, "yazılım"), autoSave: true);
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(null, DateTime.Now.Date.AddDays(30));
        await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
        return call;
    }

    private Task SetConsentAsync(Guid tenantId, bool granted) => WithUnitOfWorkAsync(async () =>
    {
        using (_currentTenant.Change(tenantId))
        {
            await _consent.SetMineAsync(new SetAiTrainingConsentInput { Granted = granted, IpAddress = "127.0.0.1" });
        }
    });

    private Task DismissAsync(Guid tenantId, Guid callId) => WithUnitOfWorkAsync(async () =>
    {
        using (_currentTenant.Change(tenantId))
        {
            await _feed.DismissRecommendationAsync(new DismissGrantRecommendationInput
            {
                GrantCallId = callId,
                Reason = GrantDismissReason.OutOfScope,
                Note = "Bu not eğitim verisine girmez"
            });
        }
    });

    private Task<(int Events, int Snapshots)> CountAsync(Guid tenantId) => WithUnitOfWorkAsync(async () =>
    {
        using (_currentTenant.Change(tenantId))
        {
            return ((int)await _events.CountAsync(), (int)await _snapshots.CountAsync());
        }
    });

    [Fact]
    public async Task Izin_yoksa_hicbir_egitim_kaydi_birikmez()
    {
        var call = await HostCallAsync();
        var tenantId = Guid.NewGuid();

        await DismissAsync(tenantId, call.Id);

        (await CountAsync(tenantId)).ShouldBe((0, 0));
        using (_currentTenant.Change(tenantId))
        {
            (await _consent.GetMineAsync()).Granted.ShouldBeFalse("varsayılan kapalı");
        }
    }

    [Fact]
    public async Task Izin_aciksa_olay_profil_fotografiyla_yazilir_ayni_profil_tek_fotograftir()
    {
        var call = await HostCallAsync();
        var tenantId = Guid.NewGuid();
        await SetConsentAsync(tenantId, true);

        await DismissAsync(tenantId, call.Id);
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                await _feed.RestoreRecommendationAsync(call.Id);
            }
        });

        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var events = await _events.GetListAsync();
                events.Select(e => e.Kind).ShouldBe(
                    new[] { GrantLearningEventKind.Dismissed, GrantLearningEventKind.Restored }, ignoreOrder: true);
                var dismissed = events.Single(e => e.Kind == GrantLearningEventKind.Dismissed);
                dismissed.DismissReason.ShouldBe(GrantDismissReason.OutOfScope);
                dismissed.GrantId.ShouldBe(call.GrantId);
                events.Single(e => e.Kind == GrantLearningEventKind.Restored).DismissReason.ShouldBeNull();
                events.Select(e => e.ProfileSnapshotId).Distinct().ShouldHaveSingleItem("profil değişmedi");

                var snapshot = await _snapshots.GetAsync(dismissed.ProfileSnapshotId);
                snapshot.ContentHash.Length.ShouldBe(GrantLearningConsts.ContentHashLength);
                snapshot.PayloadJson.ShouldNotContain("not eğitim", Case.Insensitive, "not hiç alınmaz");
            }
        });
    }

    [Fact]
    public async Task Gosterim_ayni_gun_ayni_cagri_icin_bir_kez_yazilir()
    {
        var call = await HostCallAsync();
        var tenantId = Guid.NewGuid();
        await SetConsentAsync(tenantId, true);

        for (var i = 0; i < 3; i++)
        {
            await WithUnitOfWorkAsync(async () =>
            {
                using (_currentTenant.Change(tenantId))
                {
                    await _feed.MarkRecommendationSeenAsync(call.Id);
                }
            });
        }

        (await CountAsync(tenantId)).Events.ShouldBe(1);
    }

    /// <summary>Danışman başvuruyu host bağlamında açar: olay yine kurumun adına ve onun izniyle yazılır.</summary>
    [Fact]
    public async Task Host_baglamindaki_olay_kurumun_iznine_bakar()
    {
        var call = await HostCallAsync();
        var consenting = Guid.NewGuid();
        var silent = Guid.NewGuid();
        await SetConsentAsync(consenting, true);
        var recorder = GetRequiredService<GrantLearningRecorder>();

        _currentTenant.Id.ShouldBeNull("test ön koşulu: host bağlamı");
        await recorder.RecordAsync(consenting, GrantLearningEventKind.ApplicationOpened, call.Id);
        await recorder.RecordAsync(silent, GrantLearningEventKind.ApplicationOpened, call.Id);

        (await CountAsync(consenting)).Events.ShouldBe(1);
        (await CountAsync(silent)).ShouldBe((0, 0));
    }

    [Fact]
    public async Task Izin_kapatilinca_kayitlar_silinir_riza_delili_kalir()
    {
        var call = await HostCallAsync();
        var tenantId = Guid.NewGuid();
        await SetConsentAsync(tenantId, true);
        await DismissAsync(tenantId, call.Id);
        (await CountAsync(tenantId)).ShouldBe((1, 1));

        await SetConsentAsync(tenantId, false);

        (await CountAsync(tenantId)).ShouldBe((0, 0));
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var records = await _consents.GetListAsync(c => c.Type == ConsentType.AiTraining);
                records.Select(r => r.Granted).OrderBy(g => g).ShouldBe(new[] { false, true });
                records.ShouldAllBe(r => r.PolicyVersion == ConsentConsts.AiTrainingPolicyVersion && r.IpAddress == "127.0.0.1");
                (await _consent.GetMineAsync()).Granted.ShouldBeFalse();
            }
        });
    }
}
