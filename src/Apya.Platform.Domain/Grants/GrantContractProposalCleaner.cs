using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Apya.Platform.ProjectBudgets;

namespace Apya.Platform.Grants;

/// <summary>
/// Yapay zekânın ham yanıtını taslağa alınabilir öneriye çevirir. Yanıta güvenilmez: adsız ve yinelenen satır
/// atılır, kopuk bağ koparılır, geçersiz tutar ve tarih silinir, belgede bulunmayan alıntı kanıt sayılmaz.
/// </summary>
public static class GrantContractProposalCleaner
{
    /// <summary>Alıntısı belgede bulunamayan satırın güveni bunu aşamaz; ekran o satırı seçili getirmez.</summary>
    public const int UnverifiedConfidence = 30;

    private const decimal MaxMoney = 999_999_999_999.99m;

    /// <summary>Alıntının aranan baş kısmı: model uzun alıntıyı sonda kısaltabilir.</summary>
    private const int ExcerptProbeLength = 60;

    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    /// <param name="keyPrefix">Okumaya özgü ön ek: iki belgenin ya da elle girilen satırın anahtarı çakışmasın.</param>
    public static GrantContractProposal Clean(
        GrantContractProposal raw, Guid fileId, string keyPrefix, IReadOnlyList<FirmDocumentPage> pages)
    {
        var texts = pages.Select(p => (p.Number, Text: Flatten(p.Text))).ToList();
        GrantContractPlanSource Source(GrantContractPlanSource? source) => Verify(source, fileId, texts);

        var lines = CleanLines(raw.BudgetLines, keyPrefix, Source);
        var lineKeys = lines.Select(l => l.Key).ToHashSet();

        var steps = Distinct(raw.WorkSteps, s => s.Key, s => s.Name, GrantContractConsts.MaxWorkSteps)
            .Select(s =>
            {
                var isValid = !(s.EndDate < s.StartDate);
                return s with
                {
                    Key = keyPrefix + s.Key,
                    StartDate = isValid ? s.StartDate : null,
                    EndDate = isValid ? s.EndDate : null,
                    Source = Source(s.Source)
                };
            }).ToList();
        var stepKeys = steps.Select(s => s.Key).ToHashSet();

        var tasks = Distinct(raw.Tasks, t => t.Key, t => t.Title, GrantContractConsts.MaxTasks)
            .Select(t => t with
            {
                Key = keyPrefix + t.Key,
                WorkStepKey = Known(t.WorkStepKey, stepKeys),
                BudgetLineKey = Known(t.BudgetLineKey, lineKeys),
                Source = Source(t.Source)
            }).ToList();

        // Metin uzunlukları, kuruş ve gün: taslağın kendi kuralı.
        var plan = new GrantContractPlan { BudgetLines = lines, WorkSteps = steps, Tasks = tasks }.Normalize();
        return new GrantContractProposal
        {
            Terms = CleanTerms(raw.Terms),
            BudgetLines = plan.BudgetLines,
            WorkSteps = plan.WorkSteps,
            Tasks = plan.Tasks
        };

        string? Known(string? key, HashSet<string> keys) => key != null && keys.Contains(keyPrefix + key) ? keyPrefix + key : null;
    }

    private static List<GrantContractPlanBudgetLine> CleanLines(
        IReadOnlyList<GrantContractPlanBudgetLine> raw, string keyPrefix, Func<GrantContractPlanSource?, GrantContractPlanSource> source)
    {
        var rows = Distinct(raw.Where(l => l.Amount is >= 0 and <= MaxMoney), l => l.Key, l => l.Name, GrantContractConsts.MaxBudgetLines);
        var written = rows.ToDictionary(l => l.Key, l => l.ParentKey);
        foreach (var row in rows)
        {
            // Listede olmayan ya da dönüp kendine gelen üst kalem koparılır.
            if (row.ParentKey != null && (!written.ContainsKey(row.ParentKey) || IsOwnAncestor(row.Key, written)))
            {
                written[row.Key] = null;
            }
        }

        // Belgede üst kalemin karşısında ARA TOPLAM yazar; taslakta ise kalemin KENDİ tutarı durur. Düşülmezse
        // aynı para iki kez sayılır. Düşme belgedeki ağaca göredir; derinlik sınırı sonra uygulanır.
        var children = rows.Where(l => written[l.Key] != null).ToLookup(l => written[l.Key]!);
        return rows.Select(l =>
        {
            var below = children[l.Key].ToList();
            var amount = Math.Max(0, l.Amount - below.Sum(c => c.Amount));
            var grant = l.GrantAmount - below.Sum(c => c.GrantAmount ?? 0);
            return l with
            {
                Key = keyPrefix + l.Key,
                ParentKey = AllowedParent(l.Key, written) is { } parent ? keyPrefix + parent : null,
                Amount = amount,
                GrantAmount = amount > 0 && grant >= 0 && grant <= amount ? grant : null,
                Source = source(l.Source)
            };
        }).ToList();
    }

    private static bool IsOwnAncestor(string key, Dictionary<string, string?> parents)
    {
        var seen = new HashSet<string>();
        for (var parent = parents[key]; parent != null && seen.Add(parent); parent = parents.GetValueOrDefault(parent))
        {
            if (parent == key)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Üst kalem; ağaç izin verilenden derinse izin verilen en derin üst.</summary>
    private static string? AllowedParent(string key, Dictionary<string, string?> parents)
    {
        var chain = new List<string>();
        for (var parent = parents[key]; parent != null; parent = parents[parent])
        {
            chain.Add(parent);
        }
        return chain.Count == 0 ? null : chain[Math.Max(0, chain.Count - (ProjectBudgetConsts.MaxLineDepth - 1))];
    }

    private static GrantContractProposalTerms CleanTerms(GrantContractProposalTerms terms)
    {
        var hasValidPeriod = !(terms.EndDate < terms.StartDate);
        var total = Money(terms.TotalBudget);
        var grant = Money(terms.GrantAmount);
        var currency = terms.Currency?.Trim().ToUpperInvariant();
        return new GrantContractProposalTerms
        {
            ContractNo = string.IsNullOrWhiteSpace(terms.ContractNo) || terms.ContractNo.Trim().Length > GrantContractConsts.MaxContractNoLength
                ? null
                : terms.ContractNo.Trim(),
            SignedOn = terms.SignedOn?.Date,
            StartDate = hasValidPeriod ? terms.StartDate?.Date : null,
            EndDate = hasValidPeriod ? terms.EndDate?.Date : null,
            Currency = currency != null && GrantCurrencies.All.Contains(currency) ? currency : null,
            TotalBudget = total,
            GrantAmount = grant > total ? null : grant,
            SupportRatePercent = terms.SupportRatePercent is > 0 and <= 100 ? terms.SupportRatePercent : null
        };

        static decimal? Money(decimal? value) => value is > 0 and <= MaxMoney ? Math.Round(value.Value, 2, MidpointRounding.AwayFromZero) : null;
    }

    private static GrantContractPlanSource Verify(
        GrantContractPlanSource? source, Guid fileId, List<(int? Number, string Text)> pages)
    {
        var excerpt = Flatten(source?.Excerpt);
        var probe = excerpt.Length > ExcerptProbeLength ? excerpt[..ExcerptProbeLength] : excerpt;
        var hits = probe.Length == 0
            ? []
            : pages.Where(p => p.Text.Contains(probe, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count == 0)
        {
            return new GrantContractPlanSource(fileId, null, Math.Min(source?.Confidence ?? 0, UnverifiedConfidence), null);
        }

        // Model sayfa numarasını kaydırır: alıntının gerçekten geçtiği sayfa yazılır.
        var page = hits.Any(p => p.Number == source!.Page) ? source!.Page : hits[0].Number;
        return new GrantContractPlanSource(fileId, page, source!.Confidence, excerpt);
    }

    private static List<T> Distinct<T>(IEnumerable<T> rows, Func<T, string> key, Func<T, string> name, int max)
        => rows.Where(r => !string.IsNullOrWhiteSpace(key(r)) && key(r).Length <= GrantContractConsts.MaxKeyLength / 2
                           && !string.IsNullOrWhiteSpace(name(r)))
            .DistinctBy(key).Take(max).ToList();

    private static string Flatten(string? text)
        => string.IsNullOrWhiteSpace(text) ? string.Empty : Whitespace.Replace(text, " ").Trim();
}
