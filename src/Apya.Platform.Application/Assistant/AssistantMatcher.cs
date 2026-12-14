using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Apya.Platform.Assistant;

/// <summary>Eşleştirmenin vardığı sonuç (cevap basamağı).</summary>
public enum AssistantMatchKind
{
    /// <summary>Emin: tek soru.</summary>
    Answer,

    /// <summary>Kararsız: "Bunu mu demek istediniz?"</summary>
    Candidates,

    /// <summary>Konuyu tanıdı, isteği tanımadı.</summary>
    Topic,

    /// <summary>Hiçbirini tanımadı.</summary>
    Unknown
}

public sealed record AssistantScore(AssistantQuestion Question, double Value);

public sealed class AssistantMatch
{
    public required AssistantMatchKind Kind { get; init; }

    /// <summary>Bütün sorular, puana göre azalan.</summary>
    public required IReadOnlyList<AssistantScore> Ranking { get; init; }

    /// <summary>Cümledeki (ya da önceki sorudan / sayfadan gelen) konular.</summary>
    public required IReadOnlyList<AssistantConcept> Topics { get; init; }

    /// <summary>Kullanıcının yazdığı hâliyle tanınmayan kelimeler: kayıt araması bunlara bakar.</summary>
    public required IReadOnlyList<string> UnknownWords { get; init; }

    /// <summary>Yazım hatası düzeltilerek anlaşıldı.</summary>
    public required bool Corrected { get; init; }

    /// <summary>Yalnız yeri soruluyor ("faturalar nerede"): konunun sayfası cevabın kendisidir.</summary>
    public required bool AsksPage { get; init; }

    /// <summary>İşin nasıl yapılacağı değil neden yapılamadığı soruluyor: "faturayı silemiyorum", "düğme neden yok".</summary>
    public required bool IsBlocked { get; init; }

    /// <summary>Cümlede kavram var; yoksa ("yapamıyorum") ne sorulduğu önceki cevaptan anlaşılır.</summary>
    public required bool HasConcepts { get; init; }
}

/// <summary>
/// Asistanın soru eşleştiricisi. Dış yapay zekâ kullanmaz, veritabanına dokunmaz: cümleyi sözlükteki kavramlara
/// çevirir ve katalogdaki soruların yazılışlarıyla karşılaştırır. Eşikler deneme cümleleriyle ayarlandı
/// (docs/design/apya-asistan/altyapi-kurgusu.md §2); AssistantMatcher_Tests aynı ölçümü kilitler.
/// </summary>
public sealed class AssistantMatcher
{
    /// <summary>Doğrudan cevap için en düşük puan.</summary>
    private const double AnswerScore = 0.62;

    /// <summary>Doğrudan cevapta ikinciyle en az fark.</summary>
    private const double AnswerMargin = 0.08;

    /// <summary>Aday gösterilecek en düşük puan.</summary>
    private const double CandidateScore = 0.34;

    /// <summary>Sorunun yazılışında olmayan kavramın puanı düşürme payı.</summary>
    private const double ExtraConceptPenalty = 0.55;

    private const double UnknownWordPenalty = 0.35;

    /// <summary>Yalnız konu adı yazıldığında aranan tam eşleşme (yazım hatası payı düşülmüş).</summary>
    private const double ExactTopicScore = 0.8;

    /// <summary>Konular eylemlerden ağır basar.</summary>
    private const double TopicWeight = 1.25;

    /// <summary>Önceki sorudan ya da sayfadan gelen konu, yazılmış konudan biraz zayıftır.</summary>
    private const double InheritedStrength = 0.9;

    /// <summary>Sil, taşı, paylaş… istendi ama soruda yok: "yüklediğim evrakı kaldır" yükleme sorusu değildir.</summary>
    private const double MissingActionFactor = 0.5;

    /// <summary>İki kelimelik kökte bağışlanan hata.</summary>
    private const double SpanningTypo = 1;

    private static readonly Regex RepeatedLetters = new(@"(.)\1{2,}", RegexOptions.Compiled);

    private static readonly AssistantConcept[] NeverGuessedActions =
    {
        AssistantConcept.Delete, AssistantConcept.Print, AssistantConcept.Export, AssistantConcept.Import, AssistantConcept.Share,
        AssistantConcept.Copy, AssistantConcept.Move, AssistantConcept.Undo, AssistantConcept.Close, AssistantConcept.Change
    };

    private readonly List<(AssistantQuestion Question, List<HashSet<AssistantConcept>> Phrases, HashSet<AssistantConcept> Concepts)> _questions;
    private readonly Dictionary<AssistantConcept, double> _weights;

    public AssistantMatcher(IEnumerable<AssistantQuestion> questions)
    {
        _questions = questions.Select(q =>
        {
            var phrases = q.Phrases.Select(p => Parse(p).Concepts.Keys.ToHashSet()).ToList();
            return (q, phrases, phrases.SelectMany(p => p).ToHashSet());
        }).ToList();

        // Az soruda geçen kavram ayırt edicidir, ağır basar.
        _weights = Enum.GetValues<AssistantConcept>().ToDictionary(c => c, c =>
        {
            var usedBy = _questions.Count(q => q.Concepts.Contains(c));
            return Math.Log(1 + _questions.Count / (usedBy == 0 ? 0.6 : usedBy))
                   * (AssistantVocabulary.IsTopic(c) ? TopicWeight : 1);
        });
    }

    /// <param name="text">Kullanıcının yazdığı cümle.</param>
    /// <param name="inheritedTopics">Cümlede konu yoksa kullanılacak konular (önceki soru ya da bulunulan sayfa).</param>
    public AssistantMatch Match(string text, IReadOnlyCollection<AssistantConcept>? inheritedTopics = null)
    {
        var sentence = Parse(text);
        var concepts = sentence.Concepts;
        var hasConcepts = concepts.Count > 0;
        if (inheritedTopics is { Count: > 0 } && !concepts.Keys.Any(AssistantVocabulary.IsTopic))
        {
            foreach (var topic in inheritedTopics.Where(AssistantVocabulary.IsTopic))
            {
                concepts[topic] = InheritedStrength;
            }
        }

        var ranking = _questions
            .Select(q => new AssistantScore(q.Question,
                q.Phrases.Max(p => Score(p, sentence)) * (LacksAction(sentence, q.Concepts) ? MissingActionFactor : 1)))
            .OrderByDescending(s => s.Value)
            .ToList();
        var topics = concepts.Keys.Where(AssistantVocabulary.IsTopic)
            .OrderByDescending(c => _weights[c] * concepts[c]).ToList();

        var asksPage = sentence.UnknownWords.Count == 0 && topics.Count == 1
                       && concepts.Count == 2 && concepts.ContainsKey(AssistantConcept.See);

        return new AssistantMatch
        {
            Kind = Decide(sentence, ranking, topics.Count > 0, asksPage),
            Ranking = ranking,
            Topics = topics,
            UnknownWords = sentence.UnknownWords,
            Corrected = sentence.Corrected,
            AsksPage = asksPage,
            IsBlocked = sentence.IsBlocked,
            HasConcepts = hasConcepts
        };
    }

    /// <summary>Sorunun yazılışlarında geçen konular.</summary>
    public IReadOnlyList<AssistantConcept> TopicsOf(AssistantQuestion question)
        => _questions.First(q => q.Question == question).Concepts.Where(AssistantVocabulary.IsTopic).ToList();

    private AssistantMatchKind Decide(Sentence sentence, List<AssistantScore> ranking, bool hasTopic, bool asksPage)
    {
        var best = ranking[0];
        var bestConcepts = _questions.First(q => q.Question == best.Question).Concepts;

        // "Faturayı kopyala" → "görevi kopyala" yalnız eylemi tutturdu; başka konunun cevabı önerilmez.
        if (hasTopic && bestConcepts.Any(AssistantVocabulary.IsTopic)
            && !bestConcepts.Any(c => AssistantVocabulary.IsTopic(c) && sentence.Concepts.ContainsKey(c)))
        {
            return AssistantMatchKind.Topic;
        }

        // "Gideri sil" sorusuna "gider ekle" cevabı verilmez: karşılığı olmayan eylem tahmin edilmez.
        if (LacksAction(sentence, bestConcepts))
        {
            return hasTopic ? AssistantMatchKind.Topic : AssistantMatchKind.Unknown;
        }

        // "Giderler nerede" sorusuna "gider ekle" değil, giderler sayfası verilir.
        var isNamed = IsNamedByTopics(best.Question, sentence);
        if (asksPage && !isNamed && !_questions.First(q => q.Question == best.Question).Phrases.Any(p => p.SetEquals(sentence.Concepts.Keys)))
        {
            return AssistantMatchKind.Candidates;
        }

        // Yalnız tahminle (yazım hatası payıyla) tanınan kelime var ve tanınmayanlar ondan az değilse güvenilmez.
        if (sentence.Concepts.Values.All(v => v < 1)
            && sentence.UnknownWords.Count >= sentence.Concepts.Count)
        {
            return AssistantMatchKind.Unknown;
        }

        // "Geciken ödeme": konu yazılmadı, tanınan bir istek de bu soruda yok → "geciken görevler" kesin değildir.
        if (!hasTopic && sentence.Concepts.Keys.Any(c => !bestConcepts.Contains(c)) && best.Value >= CandidateScore)
        {
            return AssistantMatchKind.Candidates;
        }

        if (IsCertain(sentence, hasTopic, isNamed, best) && (ranking.Count == 1 || best.Value - ranking[1].Value >= AnswerMargin))
        {
            return AssistantMatchKind.Answer;
        }

        if (best.Value >= CandidateScore) { return AssistantMatchKind.Candidates; }

        return hasTopic ? AssistantMatchKind.Topic : AssistantMatchKind.Unknown;
    }

    /// <summary>Konunun adı tek başına bu sorunun yazılışıdır: "kvkk", "kısayol", "çıkış".</summary>
    private bool IsNamedByTopics(AssistantQuestion question, Sentence sentence)
    {
        var topics = sentence.Concepts.Keys.Where(c => c != AssistantConcept.See).ToHashSet();
        return topics.Count > 0 && topics.All(AssistantVocabulary.IsTopic)
               && _questions.First(q => q.Question == question).Phrases.Any(p => p.SetEquals(topics));
    }

    private static bool IsCertain(Sentence sentence, bool hasTopic, bool isNamed, AssistantScore best)
    {
        // "Bugün hava nasıl": konu yok, tanınmayan kelime var → "bugün" tek başına cevap seçtirmez.
        if (!hasTopic && sentence.UnknownWords.Count > 0) { return false; }

        // Hepsi tahminle tanındı, konu da yok ("sunucu hatası" → sonuç + hafta): sorulur.
        if (!hasTopic && sentence.Concepts.Values.All(v => v < 1)) { return false; }

        // "Gideri taımak": konu tanındı ama yanındaki kelime tanınmadı; istek o kelimede olabilir.
        if (!isNamed && sentence.UnknownWords.Count > 0 && sentence.Concepts.Keys.All(AssistantVocabulary.IsTopic)) { return false; }

        // "Görev": yalnız konu adı. Hazır yazılış değilse ("takvim", "bütçe") ne istendiği sorulur.
        if (sentence.Concepts.Keys.All(AssistantVocabulary.IsTopic) && best.Value < ExactTopicScore) { return false; }

        return best.Value >= AnswerScore;
    }

    private static bool LacksAction(Sentence sentence, HashSet<AssistantConcept> concepts)
        => NeverGuessedActions.Any(a => sentence.Concepts.ContainsKey(a) && !concepts.Contains(a));

    private double Score(HashSet<AssistantConcept> phrase, Sentence sentence)
    {
        double hit = 0, total = 0;
        foreach (var concept in phrase)
        {
            total += _weights[concept];
            if (sentence.Concepts.TryGetValue(concept, out var strength)) { hit += _weights[concept] * strength; }
        }

        var extra = sentence.Concepts.Keys.Where(c => !phrase.Contains(c)).Sum(c => _weights[c]);
        return hit / (total + ExtraConceptPenalty * extra + UnknownWordPenalty * sentence.UnknownWords.Count);
    }

    private sealed class Sentence
    {
        public Dictionary<AssistantConcept, double> Concepts { get; } = new();
        public List<string> UnknownWords { get; } = new();
        public bool Corrected { get; set; }
        public bool IsBlocked { get; set; }
    }

    private static Sentence Parse(string text)
    {
        var result = new Sentence();
        var words = SplitWords(text);
        result.IsBlocked = AssistantBlockedWords.Extract(words);
        for (var i = 0; i < words.Count; i++)
        {
            var (raw, word) = words[i];
            (AssistantConcept Concept, double Distance)? found = null;

            if (!AssistantVocabulary.IsExactFiller(word))
            {
                found = FindConcept(word);
                if (found is { Distance: > 0 } && AssistantVocabulary.IsFiller(word)) { found = null; }
            }

            // Bölünmüş kelime ("fat ura") ya da iki kelimelik kök ("geri bildirim", "alt görev").
            if (i + 1 < words.Count && !AssistantVocabulary.IsExactFiller(word)
                && FindSpanning(word, words[i + 1].Folded) is { } whole)
            {
                found = whole;
                i++;
            }

            if (found is { } match)
            {
                var strength = 1 - match.Distance * 0.15;
                result.Concepts[match.Concept] = Math.Max(result.Concepts.GetValueOrDefault(match.Concept), strength);
                result.Corrected |= match.Distance > 0;
            }
            else if (!AssistantVocabulary.IsFiller(word))
            {
                result.UnknownWords.Add(raw);
            }
        }

        return result;
    }

    /// <summary>Kelimeler hem yazıldığı hâliyle hem katlanmış olarak; "gideeer" → "gider".</summary>
    internal static List<(string Raw, string Folded)> SplitWords(string text)
    {
        var words = new List<(string, string)>();
        var raw = new StringBuilder();
        foreach (var c in text + " ")
        {
            if (char.IsLetterOrDigit(c))
            {
                raw.Append(c);
            }
            else if (raw.Length > 0)
            {
                var word = raw.ToString();
                words.Add((word, RepeatedLetters.Replace(AssistantVocabulary.Fold(word), "$1")));
                raw.Clear();
            }
        }

        return words;
    }

    /// <summary>Katlanmış tek kelimenin kavramı (yazım hatası payıyla).</summary>
    internal static AssistantConcept? ConceptOf(string word) => FindConcept(word)?.Concept;

    private static (AssistantConcept Concept, double Distance)? FindConcept(string word)
    {
        (AssistantConcept Concept, double Distance)? best = null;
        var bestRank = double.MaxValue;
        foreach (var root in AssistantVocabulary.Roots)
        {
            if (DistanceTo(root, word) is not { } distance) { continue; }

            // Önce az hata, eşitlikte uzun kök.
            var rank = distance * 10 - root.Text.Length;
            if (rank < bestRank)
            {
                bestRank = rank;
                best = (root.Concept, distance);
            }
        }

        // "ilgilnmiyorum": kök "ilgi" tutar, oysa istek tersidir.
        return best is { Concept: AssistantConcept.Interest } interest && AssistantVocabulary.IsNegated(word)
            ? (AssistantConcept.Dismiss, interest.Distance)
            : best;
    }

    /// <summary>
    /// İki kelimeyi birlikte kapsayan kök; "gelir gider" gibi yalnız ilkine uyan kök sayılmaz. Kök ikinci
    /// kelimeden de yeterince taşıyorsa bir yazım hatası bağışlanır: "alt grev", "yapy zeka".
    /// </summary>
    private static (AssistantConcept Concept, double Distance)? FindSpanning(string first, string second)
    {
        var joined = first + second;
        if (joined.Length < 5) { return null; }

        (AssistantConcept Concept, double Distance)? best = null;
        foreach (var root in AssistantVocabulary.Roots.Where(r => r.Text.Length > first.Length))
        {
            if (DistanceTo(root, joined) is not { } distance || distance >= (best?.Distance ?? double.MaxValue)) { continue; }
            if (distance == 0 || (distance <= SpanningTypo && root.Text.Length > first.Length + 2)) { best = (root.Concept, distance); }
        }

        return best;
    }

    private static double? DistanceTo(AssistantVocabulary.Root root, string word)
    {
        if (root.Exact) { return word == root.Text ? 0 : null; }
        if (word.StartsWith(root.Text, StringComparison.Ordinal)) { return 0; }

        // Üç harfli kelime yalnız dört harfli kökün eksik yazılışı sayılır ("hbe" = hibe); "prj" tanınmaz.
        if (word.Length < 3 || (word.Length == 3 && (root.Text.Length != 4 || word[0] != root.Text[0]))) { return null; }

        double distance = AssistantTextDistance.ToBestPrefix(root.Text, word);
        if (distance > Tolerance(root.Text.Length)) { return null; }

        if (word[0] != root.Text[0]) { distance += 0.5; }
        if (Math.Abs(word.Length - root.Text.Length) > 6) { distance += 0.5; }
        return distance;
    }

    /// <summary>Kısa kökte hata kabul edilmez: "fiş" her üç harfli kelimeye takılırdı.</summary>
    private static int Tolerance(int rootLength) => rootLength <= 3 ? 0 : rootLength <= 6 ? 1 : 2;
}
