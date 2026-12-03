using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

public sealed record GrantScrapeSummary(int SourceCount, int SucceededCount, int FailedCount, int SkippedCount, int NewDraftCount)
{
    /// <summary>Yeni taslaklardan otomatik yayına alınanlar.</summary>
    public int PublishedCount { get; init; }

    /// <summary>Koşu yapay zekâ kotası dolduğu için yarıda kaldı.</summary>
    public bool QuotaHit { get; init; }
}

/// <summary>
/// 1a · Etkin kaynakların tümünü sırayla tarar ve her kaynak için bir <see cref="GrantScrapeRun"/>
/// yazar. "Tümünü Tara" düğmesi ve günlük arka plan işi aynı yoldan geçer.
///
/// <para>🔴 Çağıran işlem-SİZ (non-transactional) bir iş biriminde çalıştırmalı: tarama dakikalar
/// sürer (sayfa çekme + yapay zekâ); açık bir işlem o süre boyunca çağrı tablolarını kilitlerdi.
/// Her yazım <c>autoSave</c> ile hemen kalıcılaşır, yarıda kalan koşunun ilerlemesi kaybolmaz.</para>
/// </summary>
public class GrantScrapeRunner : DomainService
{
    private readonly IGrantScraper _scraper;
    private readonly IRepository<GrantSource, Guid> _sourceRepo;
    private readonly IRepository<GrantScrapeRun, Guid> _runRepo;

    public GrantScrapeRunner(
        IGrantScraper scraper,
        IRepository<GrantSource, Guid> sourceRepo,
        IRepository<GrantScrapeRun, Guid> runRepo)
    {
        _scraper = scraper;
        _sourceRepo = sourceRepo;
        _runRepo = runRepo;
    }

    /// <summary>Kazıyıcı bağlı mı (AI modülü yüklü)? Değilse koşular "atlandı" olur.</summary>
    public bool IsScraperConnected => _scraper is not NotConfiguredGrantScraper;

    /// <param name="dueOnly">
    /// true: yalnız taranma zamanı gelen kaynaklar (<see cref="GrantSource.IsDue"/>) — günlük iş.
    /// false: bütün etkin kaynaklar — konsoldaki "Tümünü Tara".
    /// </param>
    public async Task<GrantScrapeSummary> RunAllAsync(bool dueOnly = false, CancellationToken cancellationToken = default)
    {
        var now = Clock.Now;
        var sources = (await _sourceRepo.GetListAsync(s => s.IsActive, cancellationToken: cancellationToken))
            .Where(s => !dueOnly || s.IsDue(now))
            // Kota sınırlı: önce günlük kaynaklar, sonra en uzun süredir taranmayan (hiç taranmamış en başta).
            .OrderBy(s => s.Frequency)
            .ThenBy(s => s.LastScrapedAt ?? DateTime.MinValue)
            .ThenBy(s => s.Name)
            .ToList();
        int succeeded = 0, failed = 0, skipped = 0, newDrafts = 0, published = 0;
        var quotaHit = false;

        foreach (var source in sources)
        {
            var startedAt = Clock.Now;
            GrantScrapeOutcome outcome;
            try
            {
                outcome = string.IsNullOrWhiteSpace(source.Url)
                    // Adresi olmayan kaynak taranamaz; koşu yine de kaydedilir ki
                    // konsolda "düzelt" yerine "atlandı" görünsün.
                    ? GrantScrapeOutcome.Skipped()
                    : await _scraper.ScrapeAsync(source, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bir kaynağın beklenmedik hatası diğerlerini durdurmaz.
                Logger.LogError(ex, "Hibe kaynağı taranamadı. Kaynak: {Source}", source.Name);
                outcome = new GrantScrapeOutcome(GrantScrapeRunStatus.Hatali, 0, 0, "Beklenmeyen hata; ayrıntı sunucu günlüğünde.");
            }

            var run = new GrantScrapeRun(GuidGenerator.Create(), source.Id, startedAt)
            {
                FinishedAt = Clock.Now,
                Status = outcome.Status,
                FoundCount = outcome.FoundCount,
                NewCount = outcome.NewCount,
                Message = outcome.Message
            };
            await _runRepo.InsertAsync(run, autoSave: true, cancellationToken: cancellationToken);

            switch (outcome.Status)
            {
                case GrantScrapeRunStatus.Basarili:
                    succeeded++;
                    newDrafts += outcome.NewCount;
                    source.LastScrapedAt = run.FinishedAt;
                    await _sourceRepo.UpdateAsync(source, autoSave: true, cancellationToken: cancellationToken);
                    break;
                case GrantScrapeRunStatus.Hatali:
                    failed++;
                    // Yarıda kalan koşuda da taslak oluşmuş olabilir; özet sayıya girer.
                    newDrafts += outcome.NewCount;
                    break;
                default:
                    skipped++;
                    newDrafts += outcome.NewCount;
                    break;
            }
            published += outcome.PublishedCount;

            if (outcome.QuotaExhausted)
            {
                quotaHit = true;
                // Kalan kaynaklar bugün yapay zekâya ulaşamaz; her biri için "hatalı" koşu yazmak konsolu kirletirdi.
                Logger.LogInformation("Günlük yapay zekâ kotası doldu; tarama {Source} kaynağında durdu.", source.Name);
                break;
            }
        }

        return new GrantScrapeSummary(sources.Count, succeeded, failed, skipped, newDrafts)
        {
            PublishedCount = published,
            QuotaHit = quotaHit
        };
    }

    /// <summary>Bugün (yerel saat) en az bir koşu yapıldı mı — günlük işin ikinci kez çalışmaması için.</summary>
    public async Task<bool> HasRunTodayAsync(CancellationToken cancellationToken = default)
    {
        var today = Clock.Now.Date;
        return await _runRepo.AnyAsync(r => r.StartedAt >= today, cancellationToken);
    }
}
