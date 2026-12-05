using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Ai;
using Apya.Platform.Consents;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Consents;

/// <summary>
/// Faz 5 (12-04 kararları): yapay zekâ aktarım izni kurum bazında, varsayılan KAPALI; istem/yanıt
/// metinleri saklama süresi dolunca boşalır, istek özeti kalır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class AiTransferConsent_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IAiTransferConsentAppService _consent;
    private readonly AiTransferConsentChecker _checker;
    private readonly IRepository<ConsentRecord, Guid> _consents;
    private readonly ICurrentTenant _currentTenant;

    public AiTransferConsent_Tests()
    {
        _consent = GetRequiredService<IAiTransferConsentAppService>();
        _checker = GetRequiredService<AiTransferConsentChecker>();
        _consents = GetRequiredService<IRepository<ConsentRecord, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    [Fact]
    public async Task Izin_varsayilan_kapali_acilir_kapanir_her_degisiklik_delil_satiri()
    {
        var tenantId = Guid.NewGuid();

        (await WithUnitOfWorkAsync(() => _checker.IsGrantedAsync(tenantId))).ShouldBeFalse("kayıt yoksa izin yok");

        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                (await _consent.GetMineAsync()).Granted.ShouldBeFalse();
                (await _consent.SetMineAsync(new SetAiTransferConsentInput { Granted = true, IpAddress = "127.0.0.1" })).Granted.ShouldBeTrue();
                // Çift tıklama yeni delil satırı yazmaz.
                await _consent.SetMineAsync(new SetAiTransferConsentInput { Granted = true, IpAddress = "127.0.0.1" });
            }
        });
        (await WithUnitOfWorkAsync(() => _checker.IsGrantedAsync(tenantId))).ShouldBeTrue();

        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                await _consent.SetMineAsync(new SetAiTransferConsentInput { Granted = false, IpAddress = "127.0.0.1" });
            }
        });
        (await WithUnitOfWorkAsync(() => _checker.IsGrantedAsync(tenantId))).ShouldBeFalse();

        var records = await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                return await _consents.GetListAsync(c => c.Type == ConsentType.AiTransfer);
            }
        });
        records.Count.ShouldBe(2);
        records.ShouldAllBe(r => r.PolicyVersion == ConsentConsts.AiTransferPolicyVersion && r.IpAddress == "127.0.0.1");
    }

    [Fact]
    public async Task Gelistirme_izni_aktarim_izni_sayilmaz()
    {
        // KVKK rızayı amaca özgü ister: AiTraining kaydı aktarıma izin vermez.
        var tenantId = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                await GetRequiredService<IAiTrainingConsentAppService>()
                    .SetMineAsync(new SetAiTrainingConsentInput { Granted = true, IpAddress = "127.0.0.1" });
            }
        });

        (await WithUnitOfWorkAsync(() => _checker.IsGrantedAsync(tenantId))).ShouldBeFalse();
    }

    [Fact]
    public async Task Saklama_suresi_dolan_izin_metni_bosalir_ozet_kalir()
    {
        var tenantId = Guid.NewGuid();
        var requestId = await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var request = new AiRequest(Guid.NewGuid(), "test-provider", "Test", tenantId: tenantId);
                request.AddTrace(new AiDecisionTrace(
                    Guid.NewGuid(), request.Id, "sistem istemi", "ali@firma.com ile görüş", "yanıt",
                    DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, 40, 10));
                request.MarkCompleted(50, TimeSpan.FromSeconds(2));
                await GetRequiredService<IRepository<AiRequest, Guid>>().InsertAsync(request, autoSave: true);
                return request.Id;
            }
        });

        // Yapay zekâ alan modülü bu test kabında yüklü değil (çekirdek AI'ya bağlanmaz): elle kurulur.
        var cleaner = new AiTraceRetentionCleaner(
            GetRequiredService<IRepository<AiDecisionTrace, Guid>>(),
            GetRequiredService<IRepository<AiRequest, Guid>>(),
            GetRequiredService<ISettingProvider>(),
            GetRequiredService<IDataFilter>())
        {
            LazyServiceProvider = GetRequiredService<IAbpLazyServiceProvider>()
        };
        var now = GetRequiredService<IClock>().Now;

        // Süre dolmadan dokunulmaz.
        (await WithUnitOfWorkAsync(() => cleaner.RunAsync(now))).ShouldBe(0);

        // 90 günü geçince metin boşalır; ikinci tur aynı izi yeniden saymaz.
        (await WithUnitOfWorkAsync(() => cleaner.RunAsync(now.AddDays(91)))).ShouldBeGreaterThanOrEqualTo(1);
        (await WithUnitOfWorkAsync(() => cleaner.RunAsync(now.AddDays(91)))).ShouldBe(0);

        var (trace, summary) = await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                var t = (await GetRequiredService<IRepository<AiDecisionTrace, Guid>>().GetListAsync(x => x.AiRequestId == requestId)).Single();
                var r = await GetRequiredService<IRepository<AiRequest, Guid>>().GetAsync(requestId);
                return (t, r);
            }
        });
        trace.SystemPrompt.ShouldBeEmpty();
        trace.UserMessage.ShouldBeEmpty();
        trace.Response.ShouldBeEmpty();
        trace.InputTokens.ShouldBe(40);
        summary.TokensUsed.ShouldBe(50);
        summary.Status.ShouldBe(AiRequestStatus.Completed);
    }
}
