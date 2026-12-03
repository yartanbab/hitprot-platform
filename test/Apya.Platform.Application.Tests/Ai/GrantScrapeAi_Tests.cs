using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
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
using Volo.Abp.Timing;
using Xunit;
using Apya.Platform.Ai;
using Apya.Platform.Ai.Cost;
using Apya.Platform.Ai.Grants;
using Apya.Platform.Ai.Security;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Application.Ai;

/// <summary>
/// Hibe kaynak tarayıcısının yapay zekâ adımları: sahte sağlayıcıyla — gerçek modele istek gitmez.
/// Akış (özet, görülmüş bağlantı, taslak) çekirdekte sınanır (GrantSourceScrape_Tests).
/// </summary>
public class GrantScrapeAi_Tests
{
    private readonly IAiProvider _aiProvider;
    private readonly ICostPolicyEngine _costPolicy;
    private readonly IRepository<AiRequest, Guid> _aiRequestRepo;
    private readonly GrantScrapeAi _sut;
    private readonly GrantSource _source = new(Guid.NewGuid(), "TÜBİTAK Duyurular");

    private static readonly IReadOnlyList<GrantPageLink> Links =
    [
        new("https://k.gov.tr/a", "2027 Ar-Ge Destek Çağrısı Açıldı"),
        new("https://k.gov.tr/b", "Uzman Yardımcısı Alım İlanı Sonuçları")
    ];

    public GrantScrapeAi_Tests()
    {
        _aiProvider = Substitute.For<IAiProvider>();
        _aiProvider.Name.Returns("test-provider");
        _costPolicy = Substitute.For<ICostPolicyEngine>();
        _costPolicy.EvaluateAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(CostDecision.Allow(1_000_000));
        _aiRequestRepo = Substitute.For<IRepository<AiRequest, Guid>>();

        _sut = new GrantScrapeAi(_aiProvider, _aiRequestRepo, _costPolicy, new PromptInjectionSanitizer());

        var services = new ServiceCollection();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton<ICurrentTenant>(Substitute.For<ICurrentTenant>());
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 12, 2, 9, 0, 0));
        services.AddSingleton(clock);
        services.AddLogging();
        _sut.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        GivenUsedToday(0);
        _aiRequestRepo.InsertAsync(Arg.Any<AiRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.ArgAt<AiRequest>(0)));
        _aiRequestRepo.UpdateAsync(Arg.Any<AiRequest>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(ci.ArgAt<AiRequest>(0)));
    }

    private void GivenUsedToday(int tokens)
    {
        var earlier = new AiRequest(Guid.NewGuid(), "test-provider", GrantScrapeAi.ExtractRequestType);
        earlier.MarkCompleted(tokens, TimeSpan.FromSeconds(1));
        _aiRequestRepo.GetListAsync(Arg.Any<Expression<Func<AiRequest, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new List<AiRequest> { earlier });
    }

    private void GivenResponse(string response) =>
        _aiProvider.CompleteAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new AiCompletionResult { Response = response, InputTokens = 300, OutputTokens = 60, Duration = TimeSpan.FromSeconds(1) });

    [Fact]
    public async Task Basliklar_numarayla_eslesir_kullanim_kaydedilir()
    {
        GivenResponse("```json\n{\"items\":[{\"n\":1,\"grant\":true,\"reason\":\"çağrı açılışı\"},{\"n\":2,\"grant\":false},{\"n\":9,\"grant\":true}]}\n```");

        var verdicts = await _sut.ClassifyAsync(_source, Links);

        verdicts.Count.ShouldBe(2, "listede olmayan numara atılır");
        verdicts.Single(v => v.Url == "https://k.gov.tr/a").IsGrantCall.ShouldBeTrue();
        verdicts.Single(v => v.Url == "https://k.gov.tr/b").IsGrantCall.ShouldBeFalse();
        await _costPolicy.Received(1).RecordUsageAsync(Arg.Any<Guid?>(), 360, Arg.Any<CancellationToken>());
        await _aiProvider.Received(1).CompleteAsync(
            GrantScrapeAi.ClassifySystemPrompt,
            Arg.Is<string>(m => m.Contains("1. 2027 Ar-Ge Destek Çağrısı Açıldı — /a") && !m.Contains("https://")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Gecersiz_yanit_hata_olur()
    {
        GivenResponse("Üzgünüm, yardımcı olamam.");

        await Should.ThrowAsync<AiProviderException>(() => _sut.ClassifyAsync(_source, Links));
    }

    [Fact]
    public async Task Gunluk_tavan_dolunca_modele_gidilmez()
    {
        GivenUsedToday(GrantScrapeAi.DailyTokenCap - 10);

        var ex = await Should.ThrowAsync<BusinessException>(() => _sut.ClassifyAsync(_source, Links));

        ex.Code.ShouldBe(PlatformDomainErrorCodes.AiQuotaExceeded);
        await _aiProvider.DidNotReceiveWithAnyArgs().CompleteAsync(default!, default!, default);
    }

    [Fact]
    public void Detay_yaniti_alanlara_cevrilir()
    {
        var extraction = GrantScrapeAi.ParseExtraction("""
            {"is_grant_call":true,"eligible_from_turkey":null,"period":"2027/1","currency":"eur","reason":"açık çağrı",
             "fields":[
               {"key":"Name","value":"Yeşil Dönüşüm Destek Programı","confidence":95,"excerpt":"Yeşil Dönüşüm Destek Programı"},
               {"key":"MaxAmount","value":750000,"confidence":0.8,"excerpt":"750.000 Avro"},
               {"key":"EligibleCompanySizes","value":["Küçük","Orta"],"confidence":85},
               {"key":"RequiresConsortium","value":false,"confidence":70},
               {"key":"Name","value":"ikinci kez","confidence":10},
               {"key":"Bilinmeyen","value":"x","confidence":99}
             ]}
            """)!;

        extraction.IsGrantCall.ShouldBeTrue();
        extraction.EligibleFromTurkey.ShouldBeNull();
        extraction.Period.ShouldBe("2027/1");
        extraction.Currency.ShouldBe("EUR");
        extraction.Fields.Select(f => f.FieldKey).ShouldBe(new[] { "Name", "MaxAmount", "EligibleCompanySizes", "RequiresConsortium" });
        extraction.Fields.Single(f => f.FieldKey == "MaxAmount").Value.ShouldBe("750000");
        extraction.Fields.Single(f => f.FieldKey == "MaxAmount").Confidence.ShouldBe(80);
        extraction.Fields.Single(f => f.FieldKey == "EligibleCompanySizes").Value
            .ShouldBe(((int)(CompanySize.Kucuk | CompanySize.Orta)).ToString());
        extraction.Fields.Single(f => f.FieldKey == "RequiresConsortium").Value.ShouldBe("false");
    }

    [Fact]
    public void Hedefleme_etiketleri_dizi_ya_da_virgullu_metin_olarak_okunur()
    {
        var extraction = GrantScrapeAi.ParseExtraction("""
            {"is_grant_call":true,"fields":[
               {"key":"Sectors","value":["yazılım"," imalat ",""],"confidence":85},
               {"key":"Regions","value":"Konya, Karaman","confidence":90},
               {"key":"Keywords","value":[],"confidence":90}
             ]}
            """)!;

        extraction.Fields.Single(f => f.FieldKey == "Sectors").Value.ShouldBe("yazılım, imalat");
        extraction.Fields.Single(f => f.FieldKey == "Regions").Value.ShouldBe("Konya, Karaman");
        extraction.Fields.ShouldNotContain(f => f.FieldKey == "Keywords", "boş dizi alan sayılmaz");
    }

    [Fact]
    public void Desteklenmeyen_para_birimi_ve_eksik_karar_ele_alinir()
    {
        GrantScrapeAi.ParseExtraction("{\"fields\":[]}").ShouldBeNull("is_grant_call yoksa yanıt geçersiz");
        GrantScrapeAi.ParseExtraction("{\"is_grant_call\":false,\"currency\":\"XYZ\"}")!.Currency.ShouldBeNull();
    }
}
