using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Tek bir kaynağın taranması. Kredi önlemleri sırasıyla:
/// <list type="number">
///   <item>Liste sayfası yapay zekâsız ayrıştırılır; bağlantı özeti değişmediyse yeni bağlantı aranmaz.</item>
///   <item>Daha önce görülmüş (<see cref="GrantSourceItem"/>) ya da listede zaten olan adresler modele gitmez.</item>
///   <item>Yeni başlıklar TEK istekte elenir (yalnız başlık + adres).</item>
///   <item>Detay sayfası yalnız hibe çıkan başlıklar için, kısaltılmış metinle ve koşu başına sınırlı sayıda okunur.</item>
/// </list>
/// <para>🔴 Yalnız TASLAK üretir; yayın host'un işidir.</para>
/// </summary>
public class GrantSourceScrapeManager : DomainService
{
    /// <summary>Tek sınıflandırma isteğine giren en çok başlık; fazlası sonraki koşuya kalır.</summary>
    public const int MaxLinksPerClassification = 80;

    /// <summary>Koşu başına okunan en çok detay sayfası.</summary>
    public const int MaxDetailsPerRun = 5;

    /// <summary>Modele gönderilen detay metninin üst sınırı (karakter).</summary>
    public const int MaxDetailChars = 12_000;

    /// <summary>Bundan kısa detay metni "okunamadı" sayılır (JavaScript ile yüklenen sayfa).</summary>
    public const int MinDetailChars = 200;

    private const int MaxGrantNameLength = 128;
    private const int MaxIssuerLength = 64;
    private const int MaxPeriodLength = 32;

    private readonly IGrantPageFetcher _fetcher;
    private readonly IRepository<GrantSource, Guid> _sourceRepo;
    private readonly IRepository<GrantSourceItem, Guid> _itemRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly GrantDraftManager _draftManager;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly GrantIssuerManager _issuers;

    public GrantSourceScrapeManager(
        IGrantPageFetcher fetcher,
        IRepository<GrantSource, Guid> sourceRepo,
        IRepository<GrantSourceItem, Guid> itemRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        GrantDraftManager draftManager,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        GrantIssuerManager issuers)
    {
        _fetcher = fetcher;
        _sourceRepo = sourceRepo;
        _itemRepo = itemRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _draftManager = draftManager;
        _criteriaRepo = criteriaRepo;
        _issuers = issuers;
    }

    public async Task<GrantScrapeOutcome> ScrapeAsync(GrantSource source, IGrantScrapeAi ai, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(source.Url))
        {
            return GrantScrapeOutcome.Skipped();
        }

        GrantFetchedPage page;
        IReadOnlyList<GrantPageLink> links;
        try
        {
            page = await _fetcher.FetchAsync(source.Url, cancellationToken);
            links = GrantPageParser.ExtractLinks(page.Content, new Uri(page.Url));
        }
        catch (Exception ex) when (ex is GrantPageFetchException or RegexMatchTimeoutException)
        {
            return Failed($"Liste sayfası okunamadı: {ex.Message}");
        }

        if (links.Count == 0)
        {
            return Failed("Sayfada duyuru bağlantısı bulunamadı (içerik JavaScript ile yükleniyor olabilir).");
        }

        var items = await _itemRepo.GetListAsync(i => i.SourceId == source.Id, cancellationToken: cancellationToken);
        var classified = 0;
        var fingerprint = GrantPageParser.Fingerprint(links);

        if (fingerprint != source.ListFingerprint)
        {
            int? classifiedOrNull;
            try
            {
                classifiedOrNull = await ClassifyNewLinksAsync(source, ai, links, items, cancellationToken);
            }
            catch (Exception ex) when (IsQuotaExceeded(ex))
            {
                // Özet kaydedilmez; kaynak yarın yeniden sıraya girer.
                return QuotaOutcome(links.Count, 0, 0);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Sağlayıcı hatası, geçersiz yanıt: özet kaydedilmez ki sonraki koşu yeniden denesin.
                Logger.LogWarning(ex, "Hibe kaynağı sınıflandırılamadı. Kaynak: {Source}", source.Name);
                return Failed($"Yapay zekâ başlıkları sınıflandıramadı: {ex.Message}");
            }

            if (classifiedOrNull is { } n)
            {
                classified = n;
                source.ListFingerprint = fingerprint;
                await _sourceRepo.UpdateAsync(source, autoSave: true, cancellationToken: cancellationToken);
            }
            else
            {
                classified = -1; // bir kısmı sonraki koşuya kaldı
            }
        }

        var (created, published, detailError, quotaHit) = await ProcessPendingAsync(source, ai, items, cancellationToken);
        if (quotaHit)
        {
            // Bekleyen detaylar kalır; yarınki koşu (özet değişmediği için yapay zekâya başlık sormadan) onları okur.
            return QuotaOutcome(links.Count, created, published);
        }

        var message = $"{links.Count} bağlantı, {classified} yeni başlık sınıflandı, {created} yeni taslak";
        if (classified < 0)
        {
            message = $"{links.Count} bağlantı, {created} yeni taslak; başlıkların bir kısmı sonraki taramaya kaldı";
        }
        if (published > 0)
        {
            message += $"; {published} çağrı otomatik yayınlandı";
        }
        if (detailError != null)
        {
            // Detay adımı yarıda kaldı (kota/sağlayıcı): üretilen taslaklar kalır, koşu hatalı görünür.
            return new GrantScrapeOutcome(GrantScrapeRunStatus.Hatali, links.Count, created, Clip($"{message}; {detailError}")) { PublishedCount = published };
        }

        return new GrantScrapeOutcome(GrantScrapeRunStatus.Basarili, links.Count, created, Clip(message)) { PublishedCount = published };
    }

    /// <summary>
    /// Yeni bağlantıları kaydeder. Döner: sınıflandırılan sayı; tüm yeni bağlantılar işlenemediyse
    /// (sınır aşıldı ya da model bazılarını yanıtlamadı) null — özet o zaman güncellenmez.
    /// </summary>
    private async Task<int?> ClassifyNewLinksAsync(
        GrantSource source,
        IGrantScrapeAi ai,
        IReadOnlyList<GrantPageLink> links,
        List<GrantSourceItem> items,
        CancellationToken cancellationToken)
    {
        var known = items.Select(i => i.UrlHash).ToHashSet(StringComparer.Ordinal);
        var fresh = links.Where(l => !known.Contains(GrantSourceItem.HashUrl(l.Url))).ToList();
        if (fresh.Count == 0)
        {
            return 0;
        }

        // Listede zaten olan çağrının duyurusu modele gitmez.
        var catalogUrls = await CatalogUrlsAsync(cancellationToken);
        foreach (var link in fresh.Where(l => catalogUrls.ContainsKey(Normalize(l.Url))))
        {
            var item = new GrantSourceItem(GuidGenerator.Create(), source.Id, link.Url, link.Title, GrantSourceItemState.Mukerrer, null);
            item.MarkDuplicate(catalogUrls[Normalize(link.Url)], "Bu adres listede zaten kayıtlı.");
            await InsertAsync(item, items, cancellationToken);
        }

        var toClassify = fresh.Where(l => !catalogUrls.ContainsKey(Normalize(l.Url))).ToList();
        var batch = toClassify.Take(MaxLinksPerClassification).ToList();
        if (batch.Count == 0)
        {
            return 0;
        }

        var verdicts = (await ai.ClassifyAsync(source, batch, cancellationToken))
            .GroupBy(v => v.Url, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var answered = 0;
        foreach (var link in batch)
        {
            if (!verdicts.TryGetValue(link.Url, out var verdict))
            {
                continue; // kararsız: kaydedilmez, sonraki koşuda yeniden sorulur
            }

            var state = verdict.IsGrantCall ? GrantSourceItemState.Bekliyor : GrantSourceItemState.HibeDegil;
            await InsertAsync(new GrantSourceItem(GuidGenerator.Create(), source.Id, link.Url, link.Title, state, verdict.Reason), items, cancellationToken);
            answered++;
        }

        return answered == toClassify.Count ? answered : null;
    }

    /// <summary>Bekleyen detayları okur. Döner: oluşturulan taslak sayısı ve (varsa) yarıda kesen hata.</summary>
    private async Task<(int Created, int Published, string? Error, bool QuotaHit)> ProcessPendingAsync(
        GrantSource source,
        IGrantScrapeAi ai,
        List<GrantSourceItem> items,
        CancellationToken cancellationToken)
    {
        var pending = items
            .Where(i => i.State == GrantSourceItemState.Bekliyor)
            .OrderBy(i => i.CreationTime)
            .Take(MaxDetailsPerRun)
            .ToList();

        var created = 0;
        var published = 0;
        foreach (var item in pending)
        {
            string text;
            try
            {
                var page = await _fetcher.FetchAsync(item.Url, cancellationToken);
                text = GrantPageParser.ToPlainText(page.Content, MaxDetailChars);
            }
            catch (GrantPageFetchException ex)
            {
                if (ex.IsPermanent) { item.MarkFailed(ex.Message); } else { item.RecordFailedAttempt(ex.Message); }
                await _itemRepo.UpdateAsync(item, autoSave: true, cancellationToken: cancellationToken);
                continue;
            }
            catch (RegexMatchTimeoutException)
            {
                item.MarkFailed("Sayfa ayrıştırılamadı.");
                await _itemRepo.UpdateAsync(item, autoSave: true, cancellationToken: cancellationToken);
                continue;
            }

            if (text.Length < MinDetailChars)
            {
                item.RecordFailedAttempt("Sayfa metni boş (JavaScript ile yükleniyor olabilir).");
                await _itemRepo.UpdateAsync(item, autoSave: true, cancellationToken: cancellationToken);
                continue;
            }

            GrantCallExtraction extraction;
            try
            {
                extraction = await ai.ExtractAsync(source, new GrantPageLink(item.Url, item.Title), text, cancellationToken);
            }
            catch (Exception ex) when (IsQuotaExceeded(ex))
            {
                return (created, published, null, true);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Bağlantı beklemede kalır; sonraki koşu yeniden dener.
                Logger.LogWarning(ex, "Hibe detayı çıkarılamadı. Adres: {Url}", item.Url);
                return (created, published, $"yapay zekâ detayı okuyamadı: {ex.Message}", false);
            }

            var (isCreated, isPublished) = await TryCreateDraftAsync(source, item, extraction, cancellationToken);
            created += isCreated ? 1 : 0;
            published += isPublished ? 1 : 0;
            await _itemRepo.UpdateAsync(item, autoSave: true, cancellationToken: cancellationToken);
        }

        return (created, published, null, false);
    }

    private async Task<(bool Created, bool Published)> TryCreateDraftAsync(GrantSource source, GrantSourceItem item, GrantCallExtraction extraction, CancellationToken cancellationToken)
    {
        if (!extraction.IsGrantCall || extraction.EligibleFromTurkey == false)
        {
            item.MarkNotGrant(extraction.Reason ?? (extraction.IsGrantCall ? "Türkiye'den başvurulamıyor." : "Hibe çağrısı değil."));
            return (false, false);
        }

        var name = Value(extraction, GrantTextExtractor.FieldName);
        var issuer = Value(extraction, GrantTextExtractor.FieldIssuer);
        if (name == null || issuer == null)
        {
            item.MarkFailed("Program adı ya da kurum okunamadı; elle girilmeli.");
            return (false, false);
        }
        if (name.Length > MaxGrantNameLength || issuer.Length > MaxIssuerLength)
        {
            item.MarkFailed($"Program adı ({MaxGrantNameLength}) ya da kurum adı ({MaxIssuerLength}) sınırı aşıyor; elle girilmeli.");
            return (false, false);
        }

        var period = extraction.Period?.Trim();
        if (period is { Length: > MaxPeriodLength })
        {
            period = null; // GrantDraftManager son tarihten türetir
        }

        // Aynı kurumun aynı adlı programı: yeni dönem ya da mükerrer. Kurum kaydı, duyuruda farklı
        // yazılmış adı da tanır; metinle karşılaştırmak aynı programı ikinci kez açardı.
        var issuerId = (await _issuers.FindByNameAsync(issuer))?.Id;
        var sameIssuer = await _grantRepo.GetListAsync(
            g => g.Issuer == issuer || (issuerId != null && g.IssuerId == issuerId), cancellationToken: cancellationToken);
        var existing = sameIssuer.FirstOrDefault(g => Normalize(g.Name) == Normalize(name));
        if (existing != null)
        {
            var calls = await _callRepo.GetListAsync(c => c.GrantId == existing.Id, cancellationToken: cancellationToken);
            var live = calls.FirstOrDefault(c =>
                c.Status is GrantCallStatus.Taslak or GrantCallStatus.Acik or GrantCallStatus.Planlandi
                || (period != null && string.Equals(c.Period, period, StringComparison.OrdinalIgnoreCase)));
            if (live != null)
            {
                item.MarkDuplicate(live.Id, $"Listede zaten var: {existing.Name} ({live.Period}).");
                return (false, false);
            }
        }

        var result = await _draftManager.CreateAsync(new GrantDraftRequest(extraction.Fields)
        {
            GrantSourceUrl = existing == null ? item.Url : null,
            CallSourceUrl = item.Url,
            Period = period,
            Currency = extraction.Currency,
            Origin = GrantCallOrigin.Kazima,
            SourceId = source.Id,
            ExistingGrant = existing
        });
        item.MarkDraftCreated(result.Call.Id);

        var tagCount = await _criteriaRepo.CountAsync(t => t.GrantId == result.Grant.Id, cancellationToken);
        var heldReason = GrantAutoPublishGate.Check(source, item.Url, extraction, result.Grant, result.Call,
            tagCount, isNewGrant: existing == null, Clock.Now);
        if (heldReason != null)
        {
            item.NoteDraft(heldReason);
            return (true, false);
        }

        result.Call.Publish();
        await _callRepo.UpdateAsync(result.Call, autoSave: true, cancellationToken: cancellationToken);
        return (true, true);
    }

    /// <summary>Listedeki çağrı ve program adresleri → çağrı kimliği (program adresi için null).</summary>
    private async Task<Dictionary<string, Guid?>> CatalogUrlsAsync(CancellationToken cancellationToken)
    {
        var map = new Dictionary<string, Guid?>(StringComparer.Ordinal);
        foreach (var call in await _callRepo.GetListAsync(c => c.SourceUrl != null, cancellationToken: cancellationToken))
        {
            map.TryAdd(Normalize(call.SourceUrl!), call.Id);
        }
        foreach (var grant in await _grantRepo.GetListAsync(g => g.SourceUrl != null, cancellationToken: cancellationToken))
        {
            map.TryAdd(Normalize(grant.SourceUrl!), null);
        }
        return map;
    }

    private async Task InsertAsync(GrantSourceItem item, List<GrantSourceItem> items, CancellationToken cancellationToken)
    {
        await _itemRepo.InsertAsync(item, autoSave: true, cancellationToken: cancellationToken);
        items.Add(item);
    }

    private static string? Value(GrantCallExtraction e, string key)
        => e.Fields.FirstOrDefault(f => f.FieldKey == key)?.Value is { } v && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

    /// <summary>Karşılaştırma için: küçük harf, şema ve sondaki eğik çizgi olmadan, boşluklar tekilleşmiş.</summary>
    private static string Normalize(string s)
    {
        var t = s.Trim().ToLowerInvariant();
        t = t.Replace("https://", string.Empty).Replace("http://", string.Empty).TrimEnd('/');
        return Regex.Replace(t, @"\s+", " ");
    }

    private static bool IsQuotaExceeded(Exception ex)
        => ex is BusinessException { Code: PlatformDomainErrorCodes.AiQuotaExceeded };

    private static GrantScrapeOutcome QuotaOutcome(int found, int created, int published)
        => new(GrantScrapeRunStatus.Atlandi, found, created,
            $"Günlük yapay zekâ kotası doldu; {created} yeni taslak. Kaynak yarın kaldığı yerden taranır.")
        {
            QuotaExhausted = true,
            PublishedCount = published
        };

    private static GrantScrapeOutcome Failed(string message)
        => new(GrantScrapeRunStatus.Hatali, 0, 0, Clip(message));

    /// <summary><see cref="GrantScrapeRun.Message"/> kolonu 512 karakter.</summary>
    private static string Clip(string message) => message.Length > 500 ? message[..500] : message;
}
