using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Kaynak kataloğu ve günlük iş sırası: sıklığa göre zamanı gelen kaynak seçilir, günlük kaynaklar
/// önce taranır, yapay zekâ kotası dolunca koşu durur; katalog tohumu yinelenmez ve silineni geri getirmez.
/// Kazıyıcı sahtedir — internete ve modele istek gitmez.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantSourceSchedule_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly FakeScraper _scraper = new();

    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.AddSingleton<IGrantScraper>(_scraper);
    }

    private IRepository<GrantSource, Guid> Sources => GetRequiredService<IRepository<GrantSource, Guid>>();
    private IRepository<GrantScrapeRun, Guid> Runs => GetRequiredService<IRepository<GrantScrapeRun, Guid>>();

    [Theory]
    [InlineData(GrantSourceFrequency.Gunluk, 1, true)]
    [InlineData(GrantSourceFrequency.Gunluk, 0, false)]
    [InlineData(GrantSourceFrequency.Haftalik, 6, false)]
    [InlineData(GrantSourceFrequency.Haftalik, 7, true)]
    [InlineData(GrantSourceFrequency.Aylik, 29, false)]
    [InlineData(GrantSourceFrequency.Aylik, 30, true)]
    public void Kaynak_sikligin_gun_sayisi_gecince_taranir(GrantSourceFrequency frequency, int daysAgo, bool due)
    {
        var now = new DateTime(2026, 12, 3, 8, 30, 0);
        var source = new GrantSource(Guid.NewGuid(), "Kaynak")
        {
            Frequency = frequency,
            LastScrapedAt = now.AddDays(-daysAgo).Date.AddHours(23)
        };

        source.IsDue(now).ShouldBe(due);
    }

    [Fact]
    public void Hic_taranmamis_kaynak_her_sikilikta_taranir()
    {
        new GrantSource(Guid.NewGuid(), "Yeni") { Frequency = GrantSourceFrequency.Aylik }
            .IsDue(DateTime.Now).ShouldBeTrue();
    }

    [Fact]
    public async Task Gunluk_is_yalniz_zamani_gelenleri_once_gunlukleri_tarar()
    {
        await OnlyTheseSourcesAsync(
            new GrantSource(Guid.NewGuid(), "Aylık yeni") { Url = "https://a.gov.tr", Frequency = GrantSourceFrequency.Aylik },
            new GrantSource(Guid.NewGuid(), "Haftalık dün") { Url = "https://b.gov.tr", Frequency = GrantSourceFrequency.Haftalik, LastScrapedAt = DateTime.Now.AddDays(-1) },
            new GrantSource(Guid.NewGuid(), "Günlük dün") { Url = "https://c.gov.tr", Frequency = GrantSourceFrequency.Gunluk, LastScrapedAt = DateTime.Now.AddDays(-1) });

        GrantScrapeSummary summary = null!;
        await WithUnitOfWorkAsync(async () => summary = await GetRequiredService<GrantScrapeRunner>().RunAllAsync(dueOnly: true));

        _scraper.Scraped.ShouldBe(new List<string> { "Günlük dün", "Aylık yeni" }, "haftalık kaynağın günü gelmedi");
        summary.SourceCount.ShouldBe(2);
    }

    [Fact]
    public async Task Kota_dolunca_kosu_durur_kalan_kaynaklara_dokunulmaz()
    {
        await OnlyTheseSourcesAsync(
            new GrantSource(Guid.NewGuid(), "A kaynağı") { Url = "https://a.gov.tr" },
            new GrantSource(Guid.NewGuid(), "B kaynağı") { Url = "https://b.gov.tr" },
            new GrantSource(Guid.NewGuid(), "C kaynağı") { Url = "https://c.gov.tr" });
        _scraper.QuotaAt = "B kaynağı";

        GrantScrapeSummary summary = null!;
        await WithUnitOfWorkAsync(async () => summary = await GetRequiredService<GrantScrapeRunner>().RunAllAsync(dueOnly: true));

        _scraper.Scraped.ShouldBe(new List<string> { "A kaynağı", "B kaynağı" });
        summary.PublishedCount.ShouldBe(2, "günlük özet otomatik yayınlananları sayar");
        summary.QuotaHit.ShouldBeTrue();
        await WithUnitOfWorkAsync(async () =>
        {
            var c = await Sources.SingleAsync(s => s.Name == "C kaynağı");
            (await Runs.CountAsync(r => r.SourceId == c.Id)).ShouldBe(0, "kota sonrası kaynak için koşu yazılmaz");
            var b = await Sources.SingleAsync(s => s.Name == "B kaynağı");
            b.LastScrapedAt.ShouldBeNull("kota yüzünden yarım kalan kaynak yarın yeniden sıraya girer");
        });
    }

    [Fact]
    public async Task Katalog_tohumu_yinelenmez_ve_silinen_kaynagi_geri_getirmez()
    {
        var seeds = await GrantSourceCatalogDataSeedContributor.ReadSeedsAsync();
        seeds.Length.ShouldBeGreaterThan(100);
        var deletedUrl = seeds[0].Url;

        await WithUnitOfWorkAsync(async () =>
        {
            var seeded = await Sources.SingleAsync(s => s.Url == deletedUrl);
            await Sources.DeleteAsync(seeded);
        });

        await WithUnitOfWorkAsync(() => GetRequiredService<GrantSourceCatalogDataSeedContributor>().SeedAsync(new DataSeedContext()));

        await WithUnitOfWorkAsync(async () =>
        {
            (await Sources.CountAsync(s => s.Url == deletedUrl)).ShouldBe(0, "host'un sildiği kaynak geri gelmez");
            var urls = (await Sources.GetListAsync(s => s.Url != null))
                .Select(s => GrantSourceCatalogDataSeedContributor.Normalize(s.Url!)).ToList();
            urls.Count.ShouldBe(urls.Distinct().Count(), "tohum ikinci çalışmada kaynak eklememeli");
            urls.Count.ShouldBe(seeds.Length - 1);
        });
    }

    [Fact]
    public async Task Tohum_var_olan_siniflanmamis_kaynagi_siniflar_adina_dokunmaz()
    {
        var seed = (await GrantSourceCatalogDataSeedContributor.ReadSeedsAsync()).First(s => s.Kind != GrantSourceKind.Diger);
        await WithUnitOfWorkAsync(async () =>
        {
            var seeded = await Sources.SingleAsync(s => s.Url == seed.Url);
            await Sources.HardDeleteAsync(seeded);
            await Sources.InsertAsync(new GrantSource(Guid.NewGuid(), "Elle eklenmiş") { Url = seed.Url.TrimEnd('/') + "/", IsActive = false });
        });

        await WithUnitOfWorkAsync(() => GetRequiredService<GrantSourceCatalogDataSeedContributor>().SeedAsync(new DataSeedContext()));

        await WithUnitOfWorkAsync(async () =>
        {
            var source = await Sources.SingleAsync(s => s.Name == "Elle eklenmiş");
            source.Kind.ShouldBe(seed.Kind);
            source.Reliability.ShouldBe(seed.Reliability);
            source.Frequency.ShouldBe(seed.Frequency);
            source.IsActive.ShouldBeFalse("host'un etkinlik seçimine dokunulmaz");
        });
    }

    /// <summary>Tohumdan gelen katalog kaynakları pasife alınır; koşu yalnız testin kaynaklarını görür.</summary>
    private async Task OnlyTheseSourcesAsync(params GrantSource[] sources)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            foreach (var existing in await Sources.GetListAsync(s => s.IsActive))
            {
                existing.IsActive = false;
                await Sources.UpdateAsync(existing);
            }
            await Sources.InsertManyAsync(sources);
        });
    }

    private sealed class FakeScraper : IGrantScraper
    {
        public List<string> Scraped { get; } = new();
        public string? QuotaAt { get; set; }

        public Task<GrantScrapeOutcome> ScrapeAsync(GrantSource source, CancellationToken cancellationToken = default)
        {
            Scraped.Add(source.Name);
            return Task.FromResult(source.Name == QuotaAt
                ? new GrantScrapeOutcome(GrantScrapeRunStatus.Atlandi, 3, 0, "kota") { QuotaExhausted = true }
                : new GrantScrapeOutcome(GrantScrapeRunStatus.Basarili, 3, 2) { PublishedCount = 2 });
        }
    }
}
