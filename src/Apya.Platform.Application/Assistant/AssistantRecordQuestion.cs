using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Apya.Platform.Assistant;

/// <summary>Kaydın sorulan yanı.</summary>
public enum AssistantAspect
{
    Status,
    Tasks,
    Budget,
    Payment,
    Deadline,
    Assignee
}

/// <summary>
/// Tek bir kayıt; türü <see cref="Search.RecordSearchResultDto.Kind"/> değeridir. Takip bağlamında
/// <c>@project:{id}</c>, öneri anahtarında <c>Rec:project:{id}:Budget</c> olarak taşınır.
/// </summary>
public sealed record AssistantRecordRef(string Kind, Guid Id)
{
    public const string Project = "project";
    public const string Task = "task";
    public const string Invoice = "invoice";
    public const string Grant = "grant";

    private const string KeyPrefix = "Rec:";
    private const char ContextMark = '@';

    private static readonly string[] Kinds = { Project, Task, Invoice, Grant };

    private static readonly Regex LastId = new(
        "[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}", RegexOptions.Compiled | RegexOptions.RightToLeft);

    public string ToContext() => $"{ContextMark}{Kind}:{Id:N}";

    public string ToKey(AssistantAspect aspect) => $"{KeyPrefix}{Kind}:{Id:N}:{aspect}";

    public static AssistantRecordRef? OfContext(string? context)
        => (context ?? string.Empty).Split(',').Where(c => c.StartsWith(ContextMark))
            .Select(c => Of(c[1..].Split(':'))).FirstOrDefault();

    public static (AssistantRecordRef Record, AssistantAspect Aspect)? OfKey(string key)
    {
        var parts = key.Split(':');
        return parts.Length == 4 && key.StartsWith(KeyPrefix, StringComparison.Ordinal)
               && Of(parts[1..3]) is { } record
               && Enum.TryParse<AssistantAspect>(parts[3], out var aspect) && Enum.IsDefined(aspect)
            ? (record, aspect)
            : null;
    }

    /// <summary>Arama sonucunun ya da kaydın kendi sayfasının adresinden.</summary>
    public static AssistantRecordRef? OfUrl(string kind, string? url)
        => LastId.Match(url ?? string.Empty) is { Success: true } match ? new(kind, Guid.Parse(match.Value)) : null;

    /// <summary>Kayıt sayfasındayken "bu proje" o kayıttır.</summary>
    public static AssistantRecordRef? OfPage(string? path)
    {
        if (path?.StartsWith("/Projects/ProjectDetails/", StringComparison.OrdinalIgnoreCase) == true) { return OfUrl(Project, path); }
        return path?.StartsWith("/Tasks/Detail/", StringComparison.OrdinalIgnoreCase) == true ? OfUrl(Task, path) : null;
    }

    private static AssistantRecordRef? Of(string[] parts)
        => parts.Length == 2 && Kinds.Contains(parts[0]) && Guid.TryParse(parts[1], out var id) ? new(parts[0], id) : null;
}

/// <summary>
/// "Kapadokya projesinin bütçesi ne kadar", "peki görevleri" (APL-1272): sorulan yan, kaydın türü ve adı.
/// Tanınmayan HER kelime ada sayılır; hepsi kaydın adında geçmiyorsa soru kayıt sorusu değildir. Böylece
/// "Kapadokya projesine görev nasıl eklerim" hazır cevaba kalır ("eklerim" adda yok).
/// </summary>
public sealed class AssistantRecordQuestion
{
    private const int MaxSearchTerms = 2;
    private const RegexOptions Options = RegexOptions.Compiled;

    private static readonly Regex TaskCode = new(
        @"\bgrv[\s-]*(\d{1,9})\b", Options | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex NumberedToken = new(@"[\p{L}\d][\p{L}\d\-/._]*\d[\p{L}\d\-/._]*", Options);

    /// <summary>"Projem", "görevlerim": soru tek kaydı değil, soranın kendi kayıtlarını anlatır.</summary>
    private static readonly Regex Mine = new(
        "^(proje|fatura|basvuru|gorev|butce|is|gider|durum)(ler|lar)?[iu]?m([iu]z)?([iu]n?|d[ea]|[ea])?$", Options);

    private static readonly Regex Possessive = new("(leri|lari|[sc]i|masi)(n[iea]?|nin|nde|nda)?$", Options);

    private static readonly (string Kind, Regex Word)[] KindWords =
    {
        (AssistantRecordRef.Project, new("^proje(?!ler)", Options)),
        (AssistantRecordRef.Task, new("^gorev(?!ler|len)", Options)),
        (AssistantRecordRef.Invoice, new("^fatura(?!lar)", Options)),
        (AssistantRecordRef.Grant, new("^(basvuru|hibe)(?!lar|ler)", Options))
    };

    /// <summary>Öncelik sırasıyla: "görevleri ne durumda" görevleri sorar. Çekimler kısıtlıdır: "nasıl ödenir" yol sorar.</summary>
    private static readonly (AssistantAspect Aspect, Regex Word)[] AspectWords =
    {
        (AssistantAspect.Budget, new("^(butce|harca(ma|ndi|nan|dik)|gider|masraf|tutar)", Options)),
        (AssistantAspect.Tasks, new("^(gorevler|isler)", Options)),
        (AssistantAspect.Payment, new("^(odeme|odendi|odenmis|odenen|tahsil)", Options)),
        (AssistantAspect.Assignee, new("^(sorumlu|atanan|kim$|kimde|kimin|kime$|kimler)", Options)),
        (AssistantAspect.Deadline, new("^(bitiyor|bitis|bitecek|biter$|bitmeli|vade|gun$|suresi$|tarih|son$|zaman$)", Options)),
        (AssistantAspect.Status, new("^(durum|asama|gidiyor|gidisat|risk|ilerle(me|di|yor)|tamamlan(di|mis)|bitti|sonuc)", Options))
    };

    private static readonly Regex Late = new("^(gecik|gecti$)", Options);

    private static readonly HashSet<string> Pronouns = new() { "onun", "ona", "onda", "o", "su", "sunun", "peki", "ya", "ayni" };
    private static readonly HashSet<string> PagePronouns = new() { "bu", "bunun", "buna", "bunda" };

    private static readonly HashSet<string> Fillers = new((
        "ne neler nedir kac kadar kaldi kalan toplam var yok mu mi simdi an suan hakkinda ilgili hangi goster soyle "
        + "olan acik adli isimli numarali nolu calisiyor calisan").Split(' '));

    /// <summary>Sorulan yan; yazılmadıysa null ("Kapadokya projesi").</summary>
    public AssistantAspect? Aspect { get; private set; }

    /// <summary>Yazılan kayıt türü: "projesi", "görevi".</summary>
    public string? Kind { get; private set; }

    /// <summary>Kaydın adı olabilecek kelimeler.</summary>
    public List<(string Raw, string Folded)> Names { get; } = new();

    /// <summary>Kayıt aramasına verilecek parçalar: numara, sonra sözlüğün tanımadığı en uzun kelimeler.</summary>
    public List<string> SearchTerms { get; private set; } = new();

    /// <summary>Görev kodu ("GRV-12"): adında geçmez, numarasıyla bulunur.</summary>
    public int? TaskNumber { get; private set; }

    /// <summary>Ad yazmadan önceki kaydı soruyor: "bütçesi", "ne zaman bitiyor".</summary>
    public bool IsFollowUp { get; private set; }

    /// <summary>"Bu proje": bulunulan sayfanın kaydı, konuşulandan önce gelir.</summary>
    public bool PointsAtPage { get; private set; }

    /// <summary>Soru bir kaydı anlatıyor olamazsa null.</summary>
    public static AssistantRecordQuestion? Parse(string text)
    {
        if (AssistantBlockedWords.Extract(AssistantMatcher.SplitWords(text))) { return null; }

        var question = new AssistantRecordQuestion();
        if (TaskCode.Match(text) is { Success: true } code)
        {
            question.TaskNumber = int.Parse(code.Groups[1].Value);
            question.Kind = AssistantRecordRef.Task;
            text = text.Remove(code.Index, code.Length);
        }

        var aspects = new HashSet<AssistantAspect>();
        bool late = false, how = false, pronoun = false, owned = false, mine = false, exists = false;
        foreach (var word in AssistantMatcher.SplitWords(text))
        {
            var folded = word.Folded;
            var kind = KindWords.FirstOrDefault(k => k.Word.IsMatch(folded)).Kind;
            var aspect = AspectWords.Where(a => a.Word.IsMatch(folded)).Select(a => (AssistantAspect?)a.Aspect).FirstOrDefault();

            mine |= Mine.IsMatch(folded);
            exists |= folded == "var";
            if (folded == "nasil") { how = true; }
            else if (PagePronouns.Contains(folded)) { pronoun = question.PointsAtPage = true; }
            else if (Pronouns.Contains(folded)) { pronoun = true; }
            else if (Late.IsMatch(folded)) { late = true; }
            else if (kind != null)
            {
                // "Projenin geciken görevi": ikinci tür, birincinin içindekini sorar.
                if (kind == AssistantRecordRef.Task && question.Kind == AssistantRecordRef.Project) { aspects.Add(AssistantAspect.Tasks); }
                question.Kind ??= kind;
            }
            else if (aspect != null)
            {
                aspects.Add(aspect.Value);
                owned |= Possessive.IsMatch(folded) || folded.StartsWith("harcan", StringComparison.Ordinal);
            }
            else if (!Fillers.Contains(folded) && !AssistantVocabulary.IsExactFiller(folded))
            {
                question.Names.Add(word);
            }
        }

        if (late) { aspects.Add(question.Kind is null or AssistantRecordRef.Project ? AssistantAspect.Tasks : AssistantAspect.Deadline); }
        if (aspects.Count > 0) { question.Aspect = AspectWords.Select(a => a.Aspect).First(aspects.Contains); }

        // "Görevleri nasıl…" yol sorar; "proje nasıl gidiyor" durum.
        if (how && question.Aspect is not (null or AssistantAspect.Status)) { return null; }

        if (question.Names.Count == 0 && question.TaskNumber == null)
        {
            // Yalnız konu adı ("bütçe", "görevler") hazır sorulara aittir; "bütçesi", "bu proje" konuşulan kayda.
            // "Riskli proje var mı" belirli bir projeyi değil, hepsini sorar.
            question.IsFollowUp = !mine && (pronoun || !exists || question.Kind == null) && (pronoun
                ? question.Aspect != null || question.Kind != null
                : question.Aspect is AssistantAspect.Budget or AssistantAspect.Tasks ? owned : question.Aspect != null);
            return question.IsFollowUp ? question : null;
        }

        // "Kapadokya'daki görevlerim" soran kişinindir, projenin bütün görevleri değil.
        if (mine && question.Aspect == AssistantAspect.Tasks) { return null; }

        question.SearchTerms = NumberedToken.Matches(text).Select(m => m.Value.TrimEnd('-', '/', '.', '_'))
            .Concat(question.Names.Where(n => n.Folded.Length >= 3 && !AssistantVocabulary.IsExactRoot(n.Folded))
                .Select(n => n.Raw).OrderByDescending(n => n.Length))
            .Distinct().Take(MaxSearchTerms).ToList();
        return question.TaskNumber != null || question.SearchTerms.Count > 0 ? question : null;
    }

    /// <summary>Yazılan bütün ad kelimeleri kaydın adında (numara yazıldıysa kodunda da) geçiyor mu?</summary>
    public bool IsNamedBy(string title, string? subtitle)
    {
        var hasNumber = Names.Any(n => n.Folded.Any(char.IsDigit));
        var words = AssistantMatcher.SplitWords(hasNumber ? title + " " + subtitle : title).Select(w => w.Folded).ToList();
        return Names.All(n => words.Any(w => IsSameWord(n.Folded, w)));
    }

    /// <summary>Adın tamamı yazıldı: "Kapadokya" hem kendisini hem "Kapadokya Turizm"i bulunca kendisi kazanır.</summary>
    public bool IsFullName(string title)
        => AssistantMatcher.SplitWords(title).All(w =>
            Names.Any(n => IsSameWord(n.Folded, w.Folded)) || KindWords.Any(k => k.Word.IsMatch(w.Folded)));

    /// <summary>Yazılan kelime ek almış ("kapadokyanin") ya da addaki ek yazılmamış olabilir; numara birebirdir.</summary>
    private static bool IsSameWord(string typed, string word)
    {
        if (typed == word) { return true; }
        if (typed.Any(char.IsDigit) || word.Any(char.IsDigit)) { return false; }

        return (word.Length >= 4 && typed.Length - word.Length is > 0 and <= 6 && typed.StartsWith(word, StringComparison.Ordinal))
               || (typed.Length >= 5 && word.Length - typed.Length is > 0 and <= 3 && word.StartsWith(typed, StringComparison.Ordinal));
    }
}
