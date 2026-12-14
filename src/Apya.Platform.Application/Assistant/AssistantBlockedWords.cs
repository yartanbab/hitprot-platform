using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Apya.Platform.Assistant;

/// <summary>
/// "Yapamıyorum" anlamını tanır ve cümleyi yalın isteğe çevirir (APL-1271): "neden faturayı silemiyorum" →
/// "faturayı sil" + engellendi. Böylece aynı katalog hem "nasıl" hem "neden" sorusuna yeter.
/// </summary>
public static class AssistantBlockedWords
{
    /// <summary>ekleyemiyorum → ekle · açılmıyor → açıl · yapamadım → yap (katlanmış yazılışla).</summary>
    private static readonly Regex Negative = new(
        "^(?<stem>.{2,}?)(?:(?:y?[ae])?m[iu]yo.*|y?[ae]m[ae]d[iu].*)$", RegexOptions.Compiled);

    /// <summary>Engel anlatmayan olumsuzlar: "ilgilenmiyorum", "istemiyorum", "takvimi bulamıyorum", "nasıl yapılır bilmiyorum".</summary>
    private static readonly string[] NotBlocked = { "ilg", "iste", "bula", "bilm", "anla", "hatirla", "emin", "gerek" };

    /// <summary>Tek başına iş anlatmayan fiiller; cümleden düşer.</summary>
    private static readonly HashSet<string> EmptyStems = new() { "yap", "yapil", "ol", "calis", "et", "edil", "gel", "islem" };

    private static readonly HashSet<string> WhyWords = new() { "neden", "niye", "nicin" };
    private static readonly HashSet<string> AbsenceWords = new() { "yok", "pasif", "gri", "soluk", "kilitli" };

    /// <summary>Engeli sorulan cümlede yer ve nesne adı; kayıt aramasına gitmesin.</summary>
    private static readonly string[] ControlRoots = { "dugme", "buton" };

    /// <summary>Kelimeleri yerinde değiştirir; engel soruluyorsa true.</summary>
    public static bool Extract(List<(string Raw, string Folded)> words)
    {
        var blocked = false;
        var asksWhy = words.RemoveAll(w => WhyWords.Contains(w.Folded)) > 0;

        for (var i = words.Count - 1; i >= 0; i--)
        {
            if (i >= words.Count || StemOf(words[i].Folded) is not { } stem) { continue; }

            blocked = true;
            if (i > 0 && stem == "ver" && words[i - 1].Folded == "izin")
            {
                words.RemoveRange(i - 1, 2);
            }
            else if (EmptyStems.Contains(stem))
            {
                words.RemoveAt(i);
            }
            else
            {
                // "Sayfa açılmıyor", "hibeler çıkmıyor": eklemek değil görmek istiyor.
                words[i] = (words[i].Raw, stem is "acil" or "cik" ? "gorun" : stem);
            }
        }

        // "Hata veriyor", "hata alıyorum"; "hata bildirmek" geri bildirimdir.
        var error = words.FindIndex(w => w.Folded == "hata");
        if (error >= 0 && error + 1 < words.Count && Regex.IsMatch(words[error + 1].Folded, "^(ver|al|cik)"))
        {
            words.RemoveRange(error, 2);
            blocked = true;
        }

        var hasControl = words.Any(IsControl);
        if ((asksWhy || hasControl) && words.RemoveAll(w => AbsenceWords.Contains(w.Folded)) > 0) { blocked = true; }
        if (blocked) { words.RemoveAll(IsControl); }
        return blocked;
    }

    private static bool IsControl((string Raw, string Folded) word)
        => ControlRoots.Any(r => word.Folded.StartsWith(r, StringComparison.Ordinal));

    private static string? StemOf(string word)
    {
        if (NotBlocked.Any(p => word.StartsWith(p, StringComparison.Ordinal))) { return null; }

        var match = Negative.Match(word);
        return match.Success ? match.Groups["stem"].Value : null;
    }
}
