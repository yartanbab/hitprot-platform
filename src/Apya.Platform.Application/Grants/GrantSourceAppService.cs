using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Threading;
using Volo.Abp.Uow;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Kaynak &amp; Kazıma Konsolu.
///
/// <para>🔴 <b>Kazıma yalnız TASLAK üretir.</b> Bu servis hiçbir çağrıyı yayına almaz;
/// yayın 1b'deki parametre formunun işidir. Yayınlanmayan çağrı kiracıda ve kamu
/// sayfasında görünmez.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class GrantSourceAppService : ApplicationService, IGrantSourceAppService
{
    private readonly IRepository<GrantSource, Guid> _sourceRepo;
    private readonly IRepository<GrantScrapeRun, Guid> _runRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantDraftField, Guid> _draftFieldRepo;
    private readonly GrantScrapeRunner _scrapeRunner;

    public GrantSourceAppService(
        IRepository<GrantSource, Guid> sourceRepo,
        IRepository<GrantScrapeRun, Guid> runRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantDraftField, Guid> draftFieldRepo,
        GrantScrapeRunner scrapeRunner)
    {
        _sourceRepo = sourceRepo;
        _runRepo = runRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _draftFieldRepo = draftFieldRepo;
        _scrapeRunner = scrapeRunner;
    }

    public async Task<GrantSourceConsoleDto> GetConsoleAsync()
    {
        EnsureHostContext();

        var sources = (await _sourceRepo.GetListAsync()).OrderBy(s => s.Name).ToList();
        var calls = await _callRepo.GetListAsync();
        var drafts = calls.Where(c => c.Status == GrantCallStatus.Taslak).ToList();

        var grantIds = drafts.Select(d => d.GrantId).Distinct().ToList();
        var grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id))).ToDictionary(g => g.Id);

        var draftIds = drafts.Select(d => d.Id).ToList();
        var fieldsByCall = (await _draftFieldRepo.GetListAsync(f => draftIds.Contains(f.GrantCallId)))
            .GroupBy(f => f.GrantCallId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var allRuns = await _runRepo.GetListAsync();
        var lastRunBySource = allRuns
            .GroupBy(r => r.SourceId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.StartedAt).First());

        // 7c · Son BAŞARILI koşu ayrı tutulur: hatalı kaynakta "en son ne zaman
        // veri geldi" sorusunun cevabı budur. LastScrapedAt başarısız koşuyu da
        // sayıyor ve "dün tarandı" diyerek yanıltıyor.
        var lastSuccessBySource = allRuns
            .Where(r => r.Status == GrantScrapeRunStatus.Basarili)
            .GroupBy(r => r.SourceId)
            .ToDictionary(g => g.Key, g => g.Max(r => r.FinishedAt ?? r.StartedAt));

        var weekAgo = Clock.Now.AddDays(-7);

        return new GrantSourceConsoleDto
        {
            ActiveSourceCount = sources.Count(s => s.IsActive),
            DraftQueueCount = drafts.Count,
            PublishedCallCount = calls.Count(c => c.Status == GrantCallStatus.Acik),
            ChangedThisWeekCount = calls.Count(c => (c.LastModificationTime ?? c.CreationTime) >= weekAgo),
            Sources = sources.Select(s => new GrantSourceDto
            {
                Id = s.Id,
                Name = s.Name,
                Url = s.Url,
                IsActive = s.IsActive,
                LastScrapedAt = s.LastScrapedAt,
                Initial = s.Initial,
                Kind = s.Kind,
                Reliability = s.Reliability,
                Frequency = s.Frequency,
                CallCount = calls.Count(c => c.SourceId == s.Id),
                LastRunStatus = lastRunBySource.TryGetValue(s.Id, out var run) ? run.Status : null,
                LastRunNewCount = lastRunBySource.TryGetValue(s.Id, out var r2) ? r2.NewCount : 0,
                LastSuccessAt = lastSuccessBySource.TryGetValue(s.Id, out var ok) ? ok : null,
                LastRunMessage = lastRunBySource.TryGetValue(s.Id, out var r3)
                                 && r3.Status == GrantScrapeRunStatus.Hatali ? r3.Message : null
            }).ToList(),
            Drafts = drafts
                .Select(d => new GrantDraftQueueItemDto
                {
                    GrantCallId = d.Id,
                    GrantId = d.GrantId,
                    Title = grants.TryGetValue(d.GrantId, out var g) ? g.Name : string.Empty,
                    Issuer = grants.TryGetValue(d.GrantId, out var g2) ? g2.Issuer : string.Empty,
                    Period = d.Period,
                    Deadline = d.Deadline,
                    MaxAmount = grants.TryGetValue(d.GrantId, out var g3) ? g3.MaxAmount : null,
                    Currency = grants.TryGetValue(d.GrantId, out var g4) ? g4.Currency : GrantCurrencies.Try,
                    Origin = d.Origin,
                    FieldConfidence = AverageConfidence(fieldsByCall.GetValueOrDefault(d.Id))
                })
                .OrderBy(d => d.FieldConfidence)
                .ThenBy(d => d.Deadline ?? DateTime.MaxValue)
                .ToList()
        };
    }

    /// <summary>
    /// Alan kaydı olmayan çağrı (kazıma öncesi elle girilmiş) 100 sayılır: onaylanacak
    /// bir öneri yoktur, kuyruğun başında "düşük güven" gibi görünmemeli.
    /// </summary>
    private static int AverageConfidence(List<GrantDraftField>? fields)
        => fields == null || fields.Count == 0
            ? 100
            : (int)Math.Round(fields.Average(f => (double)f.Confidence));

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantSourceDto> CreateAsync(CreateUpdateGrantSourceDto input)
    {
        EnsureHostContext();

        var source = new GrantSource(GuidGenerator.Create(), input.Name)
        {
            Url = input.Url,
            IsActive = input.IsActive,
            Kind = input.Kind,
            Reliability = input.Reliability,
            Frequency = input.Frequency
        };
        await _sourceRepo.InsertAsync(source, autoSave: true);
        return Map(source);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantSourceDto> UpdateAsync(Guid id, CreateUpdateGrantSourceDto input)
    {
        EnsureHostContext();

        var source = await _sourceRepo.GetAsync(id);
        source.SetName(input.Name);
        source.Url = input.Url;
        source.IsActive = input.IsActive;
        source.Kind = input.Kind;
        source.Reliability = input.Reliability;
        source.Frequency = input.Frequency;
        await _sourceRepo.UpdateAsync(source, autoSave: true);
        return Map(source);
    }

    [Authorize(PlatformPermissions.Grants.Delete)]
    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task DeleteAsync(Guid id)
    {
        EnsureHostContext();
        // Çağrılar kalır; FK SetNull olduğu için yalnız kaynak bağı kopar.
        await _sourceRepo.DeleteAsync(id);
    }

    // İşlemsiz: tarama dakikalar sürer; açık işlem çağrı tablolarını o süre kilitlerdi (bkz. GrantScrapeRunner).
    [UnitOfWork(isTransactional: false)]
    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public virtual async Task<GrantScrapeResultDto> ScrapeAllAsync()
    {
        EnsureHostContext();

        // İsteğin iptali (sayfadan ayrılmak) taramayı yarıda kesmesin: ABP aksi hâlde depo
        // çağrılarına HttpContext.RequestAborted'ı geçirir ve yapay zekâ yanıtı ücreti ödenmişken
        // kaydedilmeden kaybolur. Tarama, kullanıcı beklemese de sonuna kadar sürer.
        GrantScrapeSummary summary;
        using (LazyServiceProvider.LazyGetRequiredService<ICancellationTokenProvider>().Use(CancellationToken.None))
        {
            summary = await _scrapeRunner.RunAllAsync(cancellationToken: CancellationToken.None);
        }
        return new GrantScrapeResultDto
        {
            SourceCount = summary.SourceCount,
            SucceededCount = summary.SucceededCount,
            FailedCount = summary.FailedCount,
            SkippedCount = summary.SkippedCount,
            NewDraftCount = summary.NewDraftCount
        };
    }

    private static GrantSourceDto Map(GrantSource s) => new()
    {
        Id = s.Id,
        Name = s.Name,
        Url = s.Url,
        IsActive = s.IsActive,
        LastScrapedAt = s.LastScrapedAt,
        Initial = s.Initial,
        Kind = s.Kind,
        Reliability = s.Reliability,
        Frequency = s.Frequency
    };

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Hibe kaynakları yalnızca host bağlamında yönetilebilir.");
        }
    }
}
