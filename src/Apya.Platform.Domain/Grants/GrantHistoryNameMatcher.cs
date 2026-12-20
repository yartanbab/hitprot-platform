using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Apya.Platform.Grants;

/// <summary>
/// Katalog programına veri setinden en yakın adayı bulur. Yalnız ÖNERİDİR, eşlemeyi insan onaylar.
/// Nadir kelime ("KA153", "PRODES") çok, yaygın kelime ("destek", "program") az ağırlık alır.
/// </summary>
public partial class GrantHistoryNameMatcher
{
    /// <summary>Bunun altındaki benzerlik aday sayılmaz. 2026-12 veri setinde 0,36 altı adaylar çoğunlukla yanlıştı.</summary>
    private const double MinSimilarity = 0.36;

    private readonly List<(GrantHistoryProgram Program, HashSet<string> Words)> _programs;
    private readonly Dictionary<string, double> _weights;

    public GrantHistoryNameMatcher(IEnumerable<GrantHistoryProgram> programs)
    {
        _programs = programs.Select(p => (p, WordsOf(p.Name + " " + p.Funder))).ToList();
        _weights = _programs.SelectMany(p => p.Words).CountBy(w => w)
            .ToDictionary(w => w.Key, w => Math.Log(1 + (double)_programs.Count / w.Value));
    }

    public GrantHistoryProgram? FindBest(string name, string issuer)
    {
        var words = WordsOf(name + " " + issuer);
        var best = _programs
            .Select(p => (p.Program, Similarity: Similarity(words, p.Words)))
            .OrderByDescending(p => p.Similarity).ThenBy(p => p.Program.Name).FirstOrDefault();
        return best.Similarity >= MinSimilarity ? best.Program : null;
    }

    private double Similarity(HashSet<string> a, HashSet<string> b)
    {
        double Squares(IEnumerable<string> words) => words.Sum(w => Math.Pow(Weight(w), 2));
        var norm = Math.Sqrt(Squares(a) * Squares(b));
        return norm == 0 ? 0 : Squares(a.Intersect(b)) / norm;
    }

    /// <summary>Veri setinde hiç geçmeyen kelime en nadir kelime kadar ağırdır.</summary>
    private double Weight(string word) => _weights.GetValueOrDefault(word, Math.Log(1 + _programs.Count));

    private static HashSet<string> WordsOf(string text) =>
        Word().Matches(GrantIssuerName.Normalize(text)).Select(m => m.Value).Where(w => w.Length > 1).ToHashSet();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
