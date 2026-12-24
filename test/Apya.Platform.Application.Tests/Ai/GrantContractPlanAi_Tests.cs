using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;
using Apya.Platform.Ai;
using Apya.Platform.Ai.Cost;
using Apya.Platform.Ai.Grants;
using Apya.Platform.Ai.Security;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Application.Ai;

/// <summary>Sözleşmeden plan önerisi: sahte sağlayıcıyla — gerçek modele istek gitmez.</summary>
public class GrantContractPlanAi_Tests
{
    private const string Response = """
        Plan aşağıdadır:
        ```json
        {"terms":{"contractNo":"2026-417","startDate":"2027-01-04","endDate":"04.01.2028","currency":"TRY","totalBudget":600000.50},
         "budgetLines":[{"key":"b1","parentKey":null,"name":"Makine","amount":300000,"grantAmount":null,"page":4,"excerpt":"Makine 300.000","confidence":0.9},
                        {"key":"b2","name":"Belirsiz","amount":"1.250"}, "bozuk"],
         "workSteps":[{"key":"s1","name":"Hazırlık","startDate":"2027-01-04"}],
         "tasks":[{"key":"t1","title":"Makine siparişi","dueDate":"2027-06-01","workStepKey":"s1","budgetLineKey":"b1","confidence":80}]}
        ```
        """;

    private readonly IAiProvider _aiProvider = Substitute.For<IAiProvider>();
    private readonly ICostPolicyEngine _costPolicy = Substitute.For<ICostPolicyEngine>();
    private readonly IRepository<AiRequest, Guid> _requests = Substitute.For<IRepository<AiRequest, Guid>>();
    private readonly GrantContractPlanAi _sut;

    public GrantContractPlanAi_Tests()
    {
        _aiProvider.Name.Returns("test-provider");
        _sut = new GrantContractPlanAi(_aiProvider, _requests, _costPolicy, new PromptInjectionSanitizer());
        var services = new ServiceCollection();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(Substitute.For<ICurrentTenant>());
        services.AddLogging();
        _sut.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        _costPolicy.EvaluateAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(CostDecision.Allow(100_000));
    }

    private void GivenResponse(string response) =>
        _aiProvider.CompleteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AiCompletionResult { Response = response, InputTokens = 400, OutputTokens = 100, Duration = TimeSpan.FromSeconds(2) });

    private Task<GrantContractProposal> ReadAsync()
        => _sut.ReadAsync(Guid.NewGuid(), GrantContractFileKind.ButceEki, [new FirmDocumentPage(4, "Makine 300.000")]);

    [Fact]
    public void Yanit_plana_cevrilir_belirsiz_sayi_ve_tarih_okunmaz()
    {
        var plan = GrantContractPlanAi.Parse(Response)!;

        plan.Terms.ShouldBe(new GrantContractProposalTerms
        {
            ContractNo = "2026-417", StartDate = new DateTime(2027, 1, 4), Currency = "TRY", TotalBudget = 600_000.50m
        });
        plan.BudgetLines.Select(l => (l.Key, l.Amount)).ShouldBe([("b1", 300_000m), ("b2", 0m)]);
        plan.BudgetLines[0].Source.ShouldBe(new GrantContractPlanSource(Guid.Empty, 4, 90, "Makine 300.000"));
        plan.WorkSteps.Single().StartDate.ShouldBe(new DateTime(2027, 1, 4));
        var task = plan.Tasks.Single();
        (task.WorkStepKey, task.BudgetLineKey, task.DueDate).ShouldBe(("s1", "b1", new DateTime(2027, 6, 1)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Belgede plan bulamadım.")]
    [InlineData("{\"budgetLines\":[{\"key\":\"b1\"")]
    [InlineData("{\"baska\":1}")]
    public void Plan_olmayan_yanit_reddedilir(string? response) => GrantContractPlanAi.Parse(response).ShouldBeNull();

    [Fact]
    public async Task Istek_ve_kullanim_kaydedilir_belge_turu_ve_sayfa_modele_gider()
    {
        GivenResponse(Response);

        (await ReadAsync()).BudgetLines.Count.ShouldBe(2);

        await _aiProvider.Received(1).CompleteAsync(GrantContractPlanAi.SystemPrompt,
            Arg.Is<string>(m => m.Contains("onaylı bütçe eki") && m.Contains("=== Sayfa 4 ===") && m.Contains("Makine 300.000")),
            Arg.Any<CancellationToken>());
        await _costPolicy.Received(1).RecordUsageAsync(Arg.Any<Guid?>(), 500, Arg.Any<CancellationToken>());
        await _requests.Received().UpdateAsync(
            Arg.Is<AiRequest>(r => r.Status == AiRequestStatus.Completed), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Gecersiz_yanit_ve_kota_asimi_hata_doner()
    {
        GivenResponse("anlamadım");
        (await Should.ThrowAsync<BusinessException>(ReadAsync)).Code.ShouldBe(PlatformDomainErrorCodes.AiResponseInvalid);

        _aiProvider.ClearReceivedCalls();
        _costPolicy.EvaluateAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(CostDecision.Deny("doldu", 0));
        (await Should.ThrowAsync<BusinessException>(ReadAsync)).Code.ShouldBe(PlatformDomainErrorCodes.AiQuotaExceeded);
        await _aiProvider.DidNotReceive().CompleteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
