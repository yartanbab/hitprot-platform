using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Apya.Platform.Web.Import;

/// <summary>
/// Eşleşmeyen hücre değeri için "bunu mu demek istediniz?" önerileri. Hiçbir değeri kendisi değiştirmez:
/// kullanıcı önizlemede seçer, seçim bir sonraki istekte <see cref="ImportFix"/> olarak gelir.
/// </summary>
internal static class ImportSuggest
{
    public const int MaxCandidates = 3;

    /// <summary>Bu benzerliğin altındaki seçenek önerilmez (0–1).</summary>
    public const double MinScore = 0.6;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>
    /// <paramref name="text"/>'e en benzer seçenekleri, dosyaya yazıldığında tek kayıtla eşleşecek adlarıyla döndürür.
    /// </summary>
    public static IReadOnlyList<string> Rank<T>(string text, IReadOnlyList<T> options, Func<T, IEnumerable<string>> names)
    {
        var folded = Fold(text);
        if (folded.Length == 0) return [];

        return options
            .Select(o => (Option: o, Score: names(o).Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => Score(folded, Fold(n))).DefaultIfEmpty(0).Max()))
            .Where(x => x.Score >= MinScore)
            .OrderByDescending(x => x.Score)
            .Select(x => UniqueName(x.Option, options, names))
            .OfType<string>()
            .Distinct()
            .Take(MaxCandidates)
            .ToList();
    }

    /// <summary>Birden çok kayda uyan değerde: her kayıt için onu tek başına seçen ad.</summary>
    public static IReadOnlyList<string> Disambiguate<T>(IReadOnlyList<T> found, IReadOnlyList<T> options, Func<T, IEnumerable<string>> names)
        => found.Select(o => UniqueName(o, options, names)).OfType<string>().Distinct().Take(MaxCandidates).ToList();

    /// <summary>Seçeneğin, başka hiçbir seçenekle eşleşmeyen ilk adı; yoksa null (öneri olarak yazılamaz).</summary>
    private static string? UniqueName<T>(T option, IReadOnlyList<T> options, Func<T, IEnumerable<string>> names)
        => names(option).Where(n => !string.IsNullOrWhiteSpace(n))
            .FirstOrDefault(n => options.Count(o => names(o).Any(m => !string.IsNullOrWhiteSpace(m) && ExcelImport.Normalize(m) == ExcelImport.Normalize(n))) == 1);

    /// <summary>Katlanmış iki metnin benzerliği: aynı 1, biri ötekini içeriyorsa 0.9, yoksa harf/kelime benzerliğinin büyüğü.</summary>
    internal static double Score(string a, string b)
    {
        if (a.Length == 0 || b.Length == 0) return 0;
        if (a == b) return 1;
        if ((a.Length >= 3 && b.Contains(a)) || (b.Length >= 3 && a.Contains(b))) return 0.9;

        var letters = 1 - (double)Distance(a, b) / Math.Max(a.Length, b.Length);
        var ta = a.Split(' ').ToHashSet();
        var tb = b.Split(' ').ToHashSet();
        var words = (double)ta.Intersect(tb).Count() / ta.Union(tb).Count();
        return Math.Max(letters, words);
    }

    /// <summary>Büyük harf (Türkçe kural); tire türleri, noktalama ve fazla boşluk farkı yok sayılır.</summary>
    internal static string Fold(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToUpper(Tr))
        {
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
        }

        return sb.ToString().TrimEnd();
    }

    private static int Distance(string a, string b)
    {
        var prev = new int[b.Length + 1];
        var cur = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) prev[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            }

            (prev, cur) = (cur, prev);
        }

        return prev[b.Length];
    }
}

/// <summary>Önizlemede gösterilen öneri: <see cref="Header"/> sütunundaki <see cref="Value"/> için seçilebilecek adlar.</summary>
public sealed record ImportSuggestion(string Header, string Value, IReadOnlyList<string> Candidates);

/// <summary>Kullanıcının önizlemede seçtiği düzeltme: <see cref="Header"/> sütununda <see cref="From"/> yazan her hücre <see cref="To"/> okunur.</summary>
public sealed record ImportFix(string Header, string From, string To);
