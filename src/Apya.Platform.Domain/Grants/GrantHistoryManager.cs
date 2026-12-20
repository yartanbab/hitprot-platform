using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>Bir tür grubunun kazananlar içindeki payı.</summary>
public record GrantHistoryShare(string Group, int Count, int Percent);

/// <summary>Programın geçmiş kazananlarının özeti. Kazanma olasılığı DEĞİLDİR: kaç kurumun başvurduğunu bilmez.</summary>
public record GrantHistorySummary(
    GrantHistoryProgram Program, int WinnerCount, int PeriodCount, int? FirstYear, int? LastYear,
    List<GrantHistoryShare> Shares, decimal? AverageAmount, List<string> SourceUrls)
{
    /// <summary>Firmaya gösterilebilir mi: yeterli kazanan var ve dağılım bütünü temsil ediyor.</summary>
    public bool IsPresentable => WinnerCount >= GrantHistoryConsts.MinWinnersToShow && !Program.IsPartial;
}

/// <summary>Program geçmişi: sürümlü aktarım, katalogla eşleme ve özet. Uyum skoruna GİRMEZ.</summary>
public partial class GrantHistoryManager : DomainService
{
    public const string OtherGroup = "Diger";

    /// <summary>Kartta ayrı satır alan en çok grup; kalanı "Diğer"de toplanır.</summary>
    private const int MaxShares = 5;

    private readonly IRepository<GrantHistoryImport, Guid> _importRepo;
    private readonly IRepository<GrantHistoryProgram, Guid> _programRepo;
    private readonly IRepository<GrantHistoryPeriod, Guid> _periodRepo;
    private readonly IRepository<GrantHistoryTypeCount, Guid> _countRepo;
    private readonly IRepository<GrantHistoryLink, Guid> _linkRepo;

    public GrantHistoryManager(
        IRepository<GrantHistoryImport, Guid> importRepo,
        IRepository<GrantHistoryProgram, Guid> programRepo,
        IRepository<GrantHistoryPeriod, Guid> periodRepo,
        IRepository<GrantHistoryTypeCount, Guid> countRepo,
        IRepository<GrantHistoryLink, Guid> linkRepo)
    {
        _importRepo = importRepo;
        _programRepo = programRepo;
        _periodRepo = periodRepo;
        _countRepo = countRepo;
        _linkRepo = linkRepo;
    }

    /// <summary>Programlar anahtarla güncellenir (eşlemeler korunur), dönemler bütünüyle yeniden yazılır.</summary>
    public async Task<GrantHistoryImport> ImportAsync(string fileName, string json)
    {
        var (datasetDate, records) = GrantHistoryDataset.Parse(json);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
        if ((await _importRepo.GetListAsync()).MaxBy(i => i.CreationTime)?.ContentHash == hash)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantHistoryFileUnchanged);
        }

        var existing = (await _programRepo.GetListAsync()).ToDictionary(p => p.SourceKey);
        var before = existing.Values.Where(p => p.IsCurrent).Select(p => p.SourceKey).ToHashSet();
        var after = records.Select(r => r.SourceKey).ToHashSet();

        await _countRepo.DeleteDirectAsync(c => true);
        await _periodRepo.DeleteDirectAsync(p => true);

        var added = new List<GrantHistoryProgram>();
        var periods = new List<GrantHistoryPeriod>();
        var counts = new List<GrantHistoryTypeCount>();
        foreach (var record in records)
        {
            if (!existing.TryGetValue(record.SourceKey, out var program))
            {
                program = new GrantHistoryProgram(GuidGenerator.Create(), record.SourceKey);
                added.Add(program);
            }
            program.Apply(record);

            foreach (var source in record.Periods.Where(p => p.Counts.Count > 0))
            {
                var period = new GrantHistoryPeriod(GuidGenerator.Create(), program.Id, source);
                periods.Add(period);
                counts.AddRange(source.Counts.Where(c => c.Value > 0)
                    .Select(c => new GrantHistoryTypeCount(GuidGenerator.Create(), period.Id, c.Key, c.Value)));
            }
        }
        foreach (var missing in existing.Values.Where(p => !after.Contains(p.SourceKey))) { missing.Retire(); }

        await _programRepo.InsertManyAsync(added, autoSave: true);
        await _programRepo.UpdateManyAsync(existing.Values, autoSave: true);
        await _periodRepo.InsertManyAsync(periods, autoSave: true);
        await _countRepo.InsertManyAsync(counts, autoSave: true);

        var import = new GrantHistoryImport(GuidGenerator.Create(), fileName, hash, datasetDate);
        import.SetCounts(records.Count, periods.Count, after.Except(before).Count(), before.Except(after).Count());
        return await _importRepo.InsertAsync(import, autoSave: true);
    }

    /// <summary>Katalog programını geçmişe bağlar; <paramref name="historyProgramId"/> null ise "karşılığı yok" kararı yazılır.</summary>
    public async Task<GrantHistoryLink> LinkAsync(Guid grantId, Guid? historyProgramId)
    {
        if (historyProgramId != null && !await _programRepo.AnyAsync(p => p.Id == historyProgramId && p.IsCurrent))
        {
            throw new EntityNotFoundException(typeof(GrantHistoryProgram), historyProgramId);
        }

        var link = await _linkRepo.FirstOrDefaultAsync(l => l.GrantId == grantId);
        if (link == null)
        {
            return await _linkRepo.InsertAsync(new GrantHistoryLink(GuidGenerator.Create(), grantId, historyProgramId), autoSave: true);
        }
        link.PointTo(historyProgramId);
        return await _linkRepo.UpdateAsync(link, autoSave: true);
    }

    /// <summary>Eşlenmemiş ya da kaynağı veri setinden çıkmış programda null. Kiracıdan çağıran süzgeci kapatır.</summary>
    public async Task<GrantHistorySummary?> FindSummaryAsync(Guid grantId)
    {
        var link = await _linkRepo.FirstOrDefaultAsync(l => l.GrantId == grantId && l.TenantId == null);
        if (link?.HistoryProgramId is not { } programId) { return null; }
        var program = await _programRepo.FirstOrDefaultAsync(p => p.Id == programId && p.IsCurrent && p.TenantId == null);
        if (program == null) { return null; }

        var periods = await _periodRepo.GetListAsync(p => p.ProgramId == programId && p.CountsInTotal);
        var periodIds = periods.Select(p => p.Id).ToList();
        var counts = await _countRepo.GetListAsync(c => periodIds.Contains(c.PeriodId));
        return Summarize(program, periods, counts);
    }

    private static GrantHistorySummary Summarize(
        GrantHistoryProgram program, List<GrantHistoryPeriod> periods, List<GrantHistoryTypeCount> counts)
    {
        var total = counts.Sum(c => c.Count);
        var shown = counts.GroupBy(c => GroupOf(c.Type))
            .Select(g => (Group: g.Key, Count: g.Sum(c => c.Count)))
            .Where(g => g.Group != OtherGroup)
            .OrderByDescending(g => g.Count).ThenBy(g => g.Group)
            .Take(MaxShares).ToList();
        if (total - shown.Sum(g => g.Count) is > 0 and var rest) { shown.Add((OtherGroup, rest)); }

        // Ortalama yalnız BÜTÜN kazananlarının tutarı bilinen dönemlerden: eksik tutar ortalamayı düşürürdü.
        var priced = periods.Where(p => p.AwardedAmount != null).ToDictionary(p => p.Id, p => p.AwardedAmount!.Value);
        var pricedWinners = counts.Where(c => priced.ContainsKey(c.PeriodId)).Sum(c => c.Count);

        var years = periods.SelectMany(p => Year().Matches(p.Label)).Select(m => int.Parse(m.Value)).ToList();
        return new GrantHistorySummary(
            program, total, periods.Count,
            years.Count > 0 ? years.Min() : null,
            years.Count > 0 ? years.Max() : null,
            shown.Select(g => new GrantHistoryShare(g.Group, g.Count, (int)Math.Round(100m * g.Count / total))).ToList(),
            pricedWinners > 0 ? Math.Round(priced.Values.Sum() / pricedWinners) : null,
            periods.Select(p => p.SourceUrl).Append(program.SourceUrl).OfType<string>().Distinct().ToList());
    }

    /// <summary>Firmanın tanıyacağı gruplar; metin anahtarı "Grants:History:Group:{grup}".</summary>
    private static string GroupOf(GrantHistoryApplicantType type) => type switch
    {
        GrantHistoryApplicantType.DevletUniversitesi or GrantHistoryApplicantType.VakifUniversitesi
            or GrantHistoryApplicantType.UniversiteBelirsiz => "Universite",
        GrantHistoryApplicantType.Kobi or GrantHistoryApplicantType.SirketBelirsiz
            or GrantHistoryApplicantType.BuyukSirket => "Sirket",
        GrantHistoryApplicantType.Okul or GrantHistoryApplicantType.OzelOgretim => "Okul",
        GrantHistoryApplicantType.Belediye or GrantHistoryApplicantType.BelediyeSirketi => "Belediye",
        _ => type.ToString()
    };

    [GeneratedRegex(@"(?<!\d)20\d{2}(?!\d)")]
    private static partial Regex Year();
}
