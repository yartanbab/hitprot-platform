using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Linq;
using Volo.Abp.Timing;
using Xunit;
using Apya.Platform.Ai.Cost;
using Apya.Platform.Ai.Tenants;

namespace Apya.Platform.Tests.Domain.Ai;

/// <summary>
/// Aylık kota ay başında kendiliğinden açılmalı. Sayaç yalnız kullanım KAYDEDİLİRKEN sıfırlanıyordu;
/// kotası dolan kurum reddedildiği için kullanım hiç kaydedilmiyor, yeni ayda da kapalı kalıyordu.
/// </summary>
public class TenantQuotaCostPolicyEngine_Tests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateTime May = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly List<TenantAiSettings> _rows = new();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly TenantQuotaCostPolicyEngine _sut;

    public TenantQuotaCostPolicyEngine_Tests()
    {
        var repository = Substitute.For<IRepository<TenantAiSettings, Guid>>();
        repository.GetQueryableAsync().Returns(_ => Task.FromResult(_rows.AsQueryable()));
        repository.AsyncExecuter.Returns(new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        _sut = new TenantQuotaCostPolicyEngine(repository, _clock, NullLogger<TenantQuotaCostPolicyEngine>.Instance);
    }

    private TenantAiSettings AddExhaustedInMay()
    {
        var settings = new TenantAiSettings(Guid.NewGuid(), TenantId, May);
        settings.SetQuota(1000);
        settings.RecordUsage(1000, May.AddDays(20));
        _rows.Add(settings);
        return settings;
    }

    [Fact]
    public async Task Kotasi_dolan_kurum_ay_icinde_reddedilir()
    {
        AddExhaustedInMay();
        _clock.Now.Returns(new DateTime(2026, 5, 31, 23, 59, 0));

        var decision = await _sut.EvaluateAsync(TenantId, 100);

        decision.IsAllowed.ShouldBeFalse();
        decision.RemainingTokens.ShouldBe(0);
    }

    [Fact]
    public async Task Kotasi_dolan_kurum_yeni_ayin_ilk_aninda_izin_alir()
    {
        AddExhaustedInMay();
        _clock.Now.Returns(new DateTime(2026, 6, 1, 0, 0, 0));

        var decision = await _sut.EvaluateAsync(TenantId, 100);

        decision.IsAllowed.ShouldBeTrue();
        decision.RemainingTokens.ShouldBe(1000);
    }

    [Fact]
    public async Task Yeni_ayda_tek_istek_kotadan_buyukse_yine_reddedilir()
    {
        AddExhaustedInMay();
        _clock.Now.Returns(new DateTime(2026, 6, 1, 0, 0, 0));

        (await _sut.EvaluateAsync(TenantId, 1001)).IsAllowed.ShouldBeFalse();
    }

    [Fact]
    public async Task Kapatilmis_kurum_yeni_ayda_da_kapali_kalir()
    {
        AddExhaustedInMay().Disable();
        _clock.Now.Returns(new DateTime(2026, 6, 1, 0, 0, 0));

        (await _sut.EvaluateAsync(TenantId, 100)).IsAllowed.ShouldBeFalse();
    }
}
