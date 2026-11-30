using System;
using System.Linq;
using System.Text.Json.Nodes;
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
/// Öneri modeli verisinin dışa aktarımı (Faz 6b): yalnız izni şu an açık kurum yazılır, kurum kimliği takma
/// kimliktir, ciro gibi sayılar aralıktır; veri sözlüğü her alanı ve parametreyi açıklar.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantTrainingData_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IGrantTrainingDataAppService _trainingData;
    private readonly IGrantRecommendationAppService _feed;
    private readonly ICurrentTenant _currentTenant;

    public GrantTrainingData_Tests()
    {
        _trainingData = GetRequiredService<IGrantTrainingDataAppService>();
        _feed = GetRequiredService<IGrantRecommendationAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<GrantCall> HostCallAsync(string name)
    {
        var grant = new Grant(Guid.NewGuid(), name, "Kalkınma Ajansı", maxAmount: 0m, minMatchScore: 0);
        await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        await GetRequiredService<IRepository<GrantCriteriaTag, Guid>>().InsertAsync(
            new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, "yazılım"), autoSave: true);
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/1", GrantCallStatus.Acik);
        call.SetSchedule(null, DateTime.Now.Date.AddDays(30));
        await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
        return call;
    }

    /// <summary>Cirosu 12 milyon TL olan, izni açık kurum bir çağrıyı "ilgilenmiyorum" diye kapatır.</summary>
    private async Task<Guid> ConsentingTenantDismissingAsync(Guid callId)
    {
        var tenantId = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                await GetRequiredService<IRepository<FirmProfile, Guid>>().InsertAsync(
                    new FirmProfile(Guid.NewGuid(), tenantId) { AnnualRevenue = 12_345_678m, StaffCount = 12 }, autoSave: true);
                await GetRequiredService<IAiTrainingConsentAppService>().SetMineAsync(new SetAiTrainingConsentInput { Granted = true });
            }
        });
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(tenantId))
            {
                await _feed.DismissRecommendationAsync(new DismissGrantRecommendationInput
                {
                    GrantCallId = callId,
                    Reason = GrantDismissReason.BudgetInsufficient
                });
            }
        });
        return tenantId;
    }

    [Fact]
    public async Task Yalniz_izinli_kurum_takma_kimlik_ve_araliklarla_disa_aktarilir()
    {
        var call = await HostCallAsync("Dijital Dönüşüm Programı");
        var consenting = await ConsentingTenantDismissingAsync(call.Id);

        // İkinci kapı: izni olmayan kurumun satırı bir şekilde kalmış olsa da dışa aktarılmaz.
        var silent = Guid.NewGuid();
        await WithUnitOfWorkAsync(async () =>
        {
            using (_currentTenant.Change(silent))
            {
                var snapshot = await GetRequiredService<IRepository<FirmProfileSnapshot, Guid>>().InsertAsync(
                    new FirmProfileSnapshot(Guid.NewGuid(), silent, new string('a', 64), "{\"schema\":1}"), autoSave: true);
                var score = new GrantScoreBreakdown(40, Array.Empty<GrantScoreDimension>(), false);
                await GetRequiredService<IRepository<GrantLearningEvent, Guid>>().InsertAsync(new GrantLearningEvent(
                    Guid.NewGuid(), silent, GrantLearningEventKind.DetailViewed, call.Id, call.GrantId, snapshot.Id,
                    score, GrantEligibilityBucket.Uygun), autoSave: true);
            }
        });

        var jsonl = await WithUnitOfWorkAsync(() => _trainingData.GetJsonlAsync());
        var lines = jsonl.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        lines.ShouldHaveSingleItem("yalnız izni açık kurumun olayı");
        var line = JsonNode.Parse(lines[0])!;
        line["kind"]!.GetValue<string>().ShouldBe(nameof(GrantLearningEventKind.Dismissed));
        line["dismissReason"]!.GetValue<string>().ShouldBe(nameof(GrantDismissReason.BudgetInsufficient));
        line["org"]!.GetValue<string>().ShouldStartWith("org-");
        line["profile"]!["annualRevenue"]!.GetValue<string>().ShouldBe("10M-50M");
        line["profile"]!["staffCount"]!.GetValue<string>().ShouldBe("10-49");
        line["program"]!["name"]!.GetValue<string>().ShouldBe("Dijital Dönüşüm Programı");
        line["program"]!["tags"]!["Sektor"]![0]!.GetValue<string>().ShouldBe("yazılım");
        jsonl.ShouldNotContain(consenting.ToString());
        jsonl.ShouldNotContain(silent.ToString());
        jsonl.ShouldNotContain("12345678");

        var summary = await WithUnitOfWorkAsync(() => _trainingData.GetSummaryAsync());
        summary.ConsentingTenantCount.ShouldBeGreaterThanOrEqualTo(1);
        summary.EventsByKind.ShouldContainKey(nameof(GrantLearningEventKind.Dismissed));
        summary.EventsByKind.ShouldNotContainKey(nameof(GrantLearningEventKind.DetailViewed), "izinsiz kurumun olayı sayılmaz");
    }

    [Fact]
    public async Task Veri_sozlugu_her_alani_ve_parametreyi_aciklar_serbest_metin_parametresi_yoktur()
    {
        var dictionary = JsonNode.Parse(await WithUnitOfWorkAsync(() => _trainingData.GetDictionaryAsync()))!;

        var fields = dictionary["fields"]!.AsArray();
        fields.Count.ShouldBe(GrantTrainingDataAppService.Fields.Count);
        foreach (var field in fields)
        {
            field!["description"]!.GetValue<string>().ShouldNotStartWith("TrainingData:",
                customMessage: field["path"] + " alanının açıklaması yerelleştirmede yok");
        }

        var parameters = dictionary["parameters"]!.AsArray().Select(p => p!).ToList();
        parameters.Single(p => p["code"]!.GetValue<string>() == "cofinancing_capacity")["band"]!.GetValue<string>().ShouldBe("money");
        parameters.ShouldNotContain(p => p["code"]!.GetValue<string>() == "expertise_areas", "serbest metin profil fotoğrafına girmez");
        parameters.Single(p => p["code"]!.GetValue<string>() == "excluded_support_types")["values"]!.AsArray()
            .Select(v => v!.GetValue<string>()).ShouldContain(FirmParameterOptionsProvider.RepayableSupportKey);
        dictionary["bands"]!["money"]!.AsArray().Select(v => v!.GetValue<string>()).ShouldBe(GrantTrainingAnonymizer.MoneyBands);
        dictionary["enums"]!["kind"]!.AsArray().Count.ShouldBe(Enum.GetValues<GrantLearningEventKind>().Length);
    }
}
