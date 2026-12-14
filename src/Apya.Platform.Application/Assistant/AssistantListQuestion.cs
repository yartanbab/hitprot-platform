using System;
using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Assistant;

/// <summary>Asistanın sıralayıp sayabildiği listeler.</summary>
public enum AssistantList { Grants, Applications, Tasks, Projects, Invoices, Expenses, Incomes, Gaps }

public enum AssistantOrder { Best, Soonest, Latest, Largest, Smallest, Newest, Oldest, Easiest, Risky }

[Flags]
public enum AssistantListFilter
{
    None = 0,

    /// <summary>Görevde varsayılan yalnız soranınkilerdir; "ekipteki", "herkesin" hepsini ister.</summary>
    Everyone = 1,
    Overdue = 2,
    Week = 4,
    Unpaid = 8
}

/// <summary>
/// Gösterilen liste: takip bağlamında <c>#Grants:Best:0:3:0</c>, "devamı" düğmesinde <c>List:Grants:Best:3:3:0</c>.
/// </summary>
public sealed record AssistantListQuery(AssistantList List, AssistantOrder Order, int Skip, int Take, AssistantListFilter Filter = AssistantListFilter.None)
{
    public const int MaxTake = 10;
    private const int MaxSkip = 1000;
    private const string KeyPrefix = "List:";
    private const char ContextMark = '#';

    private string Value => $"{List}:{Order}:{Skip}:{Take}:{(int)Filter}";

    public string ToContext() => ContextMark + Value;

    public string ToKey() => KeyPrefix + Value;

    public static AssistantListQuery? OfContext(string? context)
        => (context ?? string.Empty).Split(',').Where(c => c.StartsWith(ContextMark)).Select(c => Of(c[1..])).FirstOrDefault();

    public static AssistantListQuery? OfKey(string key)
        => key.StartsWith(KeyPrefix, StringComparison.Ordinal) ? Of(key[KeyPrefix.Length..]) : null;

    private static AssistantListQuery? Of(string value)
    {
        var parts = value.Split(':');
        return parts.Length == 5
               && Enum.TryParse<AssistantList>(parts[0], out var list) && Enum.IsDefined(list)
               && Enum.TryParse<AssistantOrder>(parts[1], out var order) && Enum.IsDefined(order)
               && int.TryParse(parts[2], out var skip) && skip is >= 0 and <= MaxSkip
               && int.TryParse(parts[3], out var take) && take is > 0 and <= MaxTake
               && int.TryParse(parts[4], out var filter) && filter is >= 0 and < 16
            ? new AssistantListQuery(list, order, skip, take, (AssistantListFilter)filter)
            : null;
    }
}

/// <summary>
/// "En uygun 3 tanesi", "son beş fatura", "başka var mı", "ikincisi": listeden ne kadar, hangi sırayla istendiği.
/// Hangi liste olduğu yazılmadıysa son gösterilen listedir. Cümlede tanınmayan ya da iş isteyen tek bir kelime
/// varsa ("en yakın arkadaşım", "3 görev ekle") liste sorusu sayılmaz; hazır sorulara kalır.
/// </summary>
public static class AssistantListQuestion
{
    private const int DefaultTake = 5;
    private const int FewTake = 3;

    private static readonly string[] Numbers = { "bir", "iki", "uc", "dort", "bes", "alti", "yedi", "sekiz", "dokuz", "on" };

    private static readonly string[] Ordinals =
    {
        "birinci", "ikinci", "ucuncu", "dorduncu", "besinci", "altinci", "yedinci", "sekizinci", "dokuzuncu", "onuncu"
    };

    /// <summary>Kelimenin BAŞI karşılaştırılır; <c>=</c> birebir.</summary>
    private static readonly (AssistantOrder Order, string[] Roots)[] Orders =
    {
        (AssistantOrder.Easiest, "kolay basit zahmetsiz ugrastirmayan".Split(' ')),
        (AssistantOrder.Risky, "risk tehlike sikinti sorunlu kotu geride".Split(' ')),
        (AssistantOrder.Largest, "yuksek buyuk pahali fazla kabarik dolgun bol comert paral =cok kazandir".Split(' ')),
        (AssistantOrder.Smallest, "dusuk kucuk ucuz =az =azi ufak".Split(' ')),
        (AssistantOrder.Latest, "uzak uzun =gec ileri".Split(' ')),
        (AssistantOrder.Newest, "yeni guncel taze".Split(' ')),
        (AssistantOrder.Oldest, "eski".Split(' ')),
        (AssistantOrder.Soonest, "yakin acil ivedi sikisik aceleci erken =once =oncelikle kapanan kapanacak biten bitecek dolan dolacak yaklasan gecik".Split(' ')),
        (AssistantOrder.Best, "uygun iyi uyumlu uyan mantikli guzel onemli oncelikli avantajli isabetli tavsiye oner parlak saglam guclu".Split(' '))
    };

    private static readonly string[] AllWords = "hepsi tumu tamami butun =tum komple topu".Split(' ');
    private static readonly string[] MoreWords = "baska digerleri =diger obur kalanlar =kalanlari gerisi gerikalan devam sonraki siradaki arkasi =otekiler =otekileri".Split(' ');
    private static readonly string[] ListingWords = "listele sirala".Split(' ');
    private static readonly string[] PieceWords = "tane adet =tanecik".Split(' ');
    private static readonly string[] EveryoneWords = "ekip herkes kurum sirket firma takim".Split(' ');
    private static readonly string[] UnpaidWords = "odenmemis odenmeyen odenmedi bekleyen =acik tahsiledilmemis".Split(' ');
    private static readonly string[] OverdueWords = "gecik gecmis =gecen =gecenler".Split(' ');
    private static readonly string[] OnlyWords = "sadece yalniz".Split(' ');

    /// <summary>Tutarı ya da süreyi niteleyen kelimeler: "süresi en az kalan", "en çok para veren".</summary>
    private static readonly string[] TimeWords = "sure =gun =gunu =vade vadesi =vakti =zamani tarih kalan kalmis biten".Split(' ');
    private static readonly string[] MoneyWords = "para tutar butce miktar meblag limit ust bedel =veren =verenler =verenleri odeyen".Split(' ');

    private static readonly HashSet<string> Fillers = new((
        "hangisi hangileri hangi neler ne nedir nelerdir ver verir versene verin misin misiniz goster gosterir gostersene soyle soyler "
        + "soylesene say sayar saysana yaz yazar yazsana cikar cikarsana getir getirir getirsene dok doksene at atsana bak bakayim bakalim "
        + "gorelim goreyim gorsem bilelim ogrenelim ogrenebilir bana bize benim bizim bana icin gore olan olani olanlar olanlari olur olsun olabilir "
        + "acaba lutfen peki tamam ya yaw abi hocam be hele bi bir tek sence bence sana kalsa simdi su an bu bunlardan bunlarin bunlar "
        + "onlardan icinden icinde iclerinden iclerinde arasindan arasinda aralarindan aralarinda listeden listesi liste listeyi var varsa mi mu "
        + "mevcut isterim istiyorum istiyom lazim alabilir miyim cek ceksene siralamasi sirasi sira ile ve de da daha en ilk son "
        + "kayit kayitlar neymis hangisiymis hangisidir birak gec sec secer secsene sekilde seklinde toplam").Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static readonly Dictionary<AssistantConcept, AssistantList> Lists = new()
    {
        [AssistantConcept.Grant] = AssistantList.Grants,
        [AssistantConcept.Application] = AssistantList.Applications,
        [AssistantConcept.Task] = AssistantList.Tasks,
        [AssistantConcept.Project] = AssistantList.Projects,
        [AssistantConcept.Invoice] = AssistantList.Invoices,
        [AssistantConcept.Expense] = AssistantList.Expenses,
        [AssistantConcept.Income] = AssistantList.Incomes
    };

    public static AssistantOrder DefaultOrder(AssistantList list) => list switch
    {
        AssistantList.Grants or AssistantList.Gaps => AssistantOrder.Best,
        AssistantList.Invoices or AssistantList.Expenses or AssistantList.Incomes => AssistantOrder.Newest,
        _ => AssistantOrder.Soonest
    };

    /// <summary>"İkincisinin bütçesi", "ilki ne durumda": son listeden seçilen kayıt ve onun hakkında sorulan.</summary>
    public static (AssistantListQuery Query, AssistantAspect Aspect)? ParsePick(string text, AssistantListQuery? previous)
    {
        if (previous == null) { return null; }

        var words = AssistantMatcher.SplitWords(text).Select(w => w.Folded).ToList();
        var picks = words.Where(w => OrdinalOf(w, previous) != null).ToList();
        if (picks.Count != 1 || OrdinalOf(picks[0], previous) is not { } index || index >= AssistantListQuery.MaxTake) { return null; }

        // Sıra sözü "onun" yerine geçer; gerisi kaydın takip sorusudur.
        var asked = AssistantRecordQuestion.Parse(string.Join(' ', words.Select(w => w == picks[0] ? "onun" : w)));
        return asked is { IsFollowUp: true, Aspect: { } aspect } ? (previous with { Skip = previous.Skip + index, Take = 1 }, aspect) : null;
    }

    /// <summary>"İkincisi": son gösterilen listede kaçıncı (sıfırdan); "sonuncusu" gösterilenlerin sonu.</summary>
    private static int? OrdinalOf(string word, AssistantListQuery? previous)
    {
        var index = Array.FindIndex(Ordinals, o => word.StartsWith(o, StringComparison.Ordinal));
        if (index >= 0) { return index; }
        if (word is "ilki" or "ilkini" or "ilkinin" or "bastaki" or "bastakini") { return 0; }
        return previous != null && (word.StartsWith("sonuncu", StringComparison.Ordinal) || word is "sondaki" or "sondakini") ? previous.Take - 1 : null;
    }

    private static int? NumberOf(string word)
    {
        if (int.TryParse(word, out var digits)) { return digits; }
        var index = Array.FindIndex(Numbers, n => word == n || (n.Length >= 2 && n != "bir" && n != "on" && IsCounted(word, n)));
        return index > 0 ? index + 1 : null;
    }

    /// <summary>"üçünü", "beşi", "ikisini": sayının üleştirilmiş hâli.</summary>
    private static bool IsCounted(string word, string number)
        => word.StartsWith(number, StringComparison.Ordinal) && word[number.Length..] is "u" or "unu" or "i" or "ini" or "si" or "sini" or "sine" or "er";

    /// <param name="text">Kullanıcının yazdığı cümle.</param>
    /// <param name="previous">Son gösterilen liste.</param>
    /// <param name="topics">Cümlede konu yoksa önceki sorunun ya da sayfanın konuları.</param>
    public static AssistantListQuery? Parse(string text, AssistantListQuery? previous, IReadOnlyCollection<AssistantConcept>? topics = null)
    {
        var words = AssistantMatcher.SplitWords(text).Select(w => w.Folded).ToList();

        // "En yakın son başvuru ne zaman", "kaç tane hibe var", "nasıl sıralarım": liste değil, tek bir cevap istenir.
        if (words.Count == 0 || words.Any(w => w is "nasil" or "nasi" or "nerede" or "nerde" or "nereden" or "neden" or "niye" or "kac" or "kim" or "kimde")
            || (words.Contains("ne") && words.Contains("zaman")))
        {
            return null;
        }

        List<int> numbers = new(), ordinals = new();
        List<(AssistantOrder Order, string Word)> orders = new();
        AssistantList? list = null;
        var filter = AssistantListFilter.None;
        bool all = false, more = false, few = false, piece = false, plural = false, listing = false, only = false, time = false, money = false;
        bool superlative = words.Contains("en"), first = words.Contains("ilk"), last = words.Contains("son"), missing = false, mine = false;

        for (var i = 0; i < words.Count; i++)
        {
            var word = words[i];
            if (word is "tl" or "lira") { return null; }
            if (OrdinalOf(word, previous) is { } ordinal) { ordinals.Add(ordinal); continue; }
            if (NumberOf(word) is { } number) { numbers.Add(number); continue; }
            if (word is "birkac" or "bikac" or "ucbes") { few = true; continue; }
            if (word is "bitane" or "birtane" or "tekini" or "birini" or "birisini" or "biri") { numbers.Add(1); continue; }
            if (Is(word, PieceWords))
            {
                piece = true;
                if (i > 0 && words[i - 1] is "bir" or "bi" or "tek") { numbers.Add(1); }
                continue;
            }

            if (Is(word, AllWords)) { all = true; continue; }
            if (Is(word, MoreWords)) { more = true; continue; }
            if (Is(word, ListingWords)) { listing = true; continue; }
            if (Is(word, OnlyWords)) { only = true; continue; }
            if (Is(word, UnpaidWords)) { filter |= AssistantListFilter.Unpaid; continue; }
            if (word is "hangileri" or "neler" or "olanlar" or "olanlari") { plural = true; continue; }
            if (word is "bugun" or "hafta" or "haftaki" or "haftanin") { filter |= AssistantListFilter.Week; continue; }
            if (Is(word, OverdueWords))
            {
                filter |= AssistantListFilter.Overdue;
                plural |= word.Contains("ler", StringComparison.Ordinal);
                continue;
            }

            // Konu adı, yanlış yazılmış ölçütten önce gelir: "işlerim" "ileri"ye, "görevim" "göreyim"e benzer.
            var found = OrderOf(word) ?? (Fillers.Contains(word) || AssistantVocabulary.IsExactRoot(word) ? null : MistypedOrderOf(word));
            if (found != null && word != "cok" && word != "az") { orders.Add((found.Value, word)); time |= Is(word, TimeWords); continue; }
            if (Is(word, TimeWords)) { time = true; continue; }
            if (Is(word, MoneyWords)) { money = true; continue; }
            if (found != null) { orders.Add((found.Value, word)); continue; }
            if (Fillers.Contains(word)) { continue; }
            if (Is(word, EveryoneWords)) { filter |= AssistantListFilter.Everyone; continue; }
            if (word.StartsWith("eksik", StringComparison.Ordinal)) { missing = true; plural = true; continue; }

            var concept = AssistantMatcher.ConceptOf(word);
            if (concept is { } topic && Lists.TryGetValue(topic, out var named))
            {
                // "Hibe başvurularım" başvuruları, "proje giderleri" giderleri sorar: sonra yazılan konu geçerlidir.
                list = named;
                plural |= word.Contains("ler", StringComparison.Ordinal) || word.Contains("lar", StringComparison.Ordinal);
                mine |= word.EndsWith('m') || word.EndsWith("miz", StringComparison.Ordinal) || word.EndsWith("muz", StringComparison.Ordinal);
                continue;
            }

            if (concept is AssistantConcept.See or AssistantConcept.Mine || AssistantVocabulary.IsFiller(word) || (concept == null && IsMistypedFiller(word))) { continue; }
            return null;
        }

        // "5 tane daha göster" devamını ister; "hangisi daha kolay" istemez.
        more |= words.Contains("daha") && orders.Count == 0 && (numbers.Count > 0 || few || piece);

        if (missing)
        {
            if (list != null || (!all && numbers.Count == 0 && !superlative && !more)) { return null; }
            list = AssistantList.Gaps;
        }

        if (numbers.Any(n => n is < 1 or > 100)) { return null; }

        // "Son 5 fatura", "en son gider": yeniler. "Son başvurusu en yakın" değil.
        if (last && orders.Count == 0 && !time && (superlative || numbers.Count > 0 || (list != null && plural))) { orders.Add((AssistantOrder.Newest, "son")); }

        if (time && money) { time = false; }

        var asksLate = (filter & (AssistantListFilter.Overdue | AssistantListFilter.Unpaid)) != 0
                       && list is AssistantList.Invoices or AssistantList.Projects && plural;
        var follows = list == null && previous != null;
        var strong = numbers.Count > 0 || few || all || more || ordinals.Count > 0 || piece || listing || asksLate
                     || ((superlative || follows) && orders.Count > 0) || ((first || (last && plural && !time)) && list != null)
                     || (follows && (only || plural) && filter != AssistantListFilter.None
                         && previous!.List is AssistantList.Tasks or AssistantList.Projects or AssistantList.Invoices);
        if (!strong) { return null; }

        // "Uygun hibe": hazır sorudur; "en" ya da sayı yoksa yalnız konuşulan liste için sıralama sayılır.
        if (ordinals.Count > 0)
        {
            if (previous == null || (list != null && list != previous.List) || ordinals[0] >= AssistantListQuery.MaxTake) { return null; }
            return previous with { Skip = previous.Skip + ordinals[0], Take = 1 };
        }

        list ??= previous?.List ?? ListOf(topics);
        if (list == null) { return null; }

        var same = previous?.List == list;
        if (same && !superlative && orders.Count == 0 && list == previous!.List) { filter |= previous.Filter; }
        else if (follows) { filter |= previous!.Filter; }
        if (mine) { filter &= ~AssistantListFilter.Everyone; }

        var order = orders.Count > 0
            ? Meaning(orders, time, money, list.Value)
            : same ? previous!.Order : DefaultOrder(list.Value);

        var take = numbers.Count > 0 ? numbers.Max()
            : few ? FewTake
            : all ? AssistantListQuery.MaxTake
            : more ? Math.Max(FewTake, previous?.Take ?? FewTake)
            : superlative && !plural ? 1
            : DefaultTake;

        // "Başka var mı" gösterilenlerin ardından gelir; gösterilmiş liste yoksa baştan başlar.
        var skip = more && same && orders.Count == 0 ? previous!.Skip + previous.Take : 0;
        return new AssistantListQuery(list.Value, order, skip, Math.Min(take, AssistantListQuery.MaxTake), filter);
    }

    private static AssistantList? ListOf(IReadOnlyCollection<AssistantConcept>? topics)
        => topics == null ? null : topics.Where(Lists.ContainsKey).Select(t => (AssistantList?)Lists[t]).FirstOrDefault();

    /// <summary>"En az", "en çok" yanındaki kelimeye göre değişir: süresi en az kalan, en yakın olandır.</summary>
    private static AssistantOrder Meaning(List<(AssistantOrder Order, string Word)> orders, bool time, bool money, AssistantList list)
    {
        var order = orders.Select(o => o.Order).FirstOrDefault(o => o is not (AssistantOrder.Largest or AssistantOrder.Smallest), orders[0].Order);
        if (order is AssistantOrder.Largest or AssistantOrder.Smallest && time && !money)
        {
            return order == AssistantOrder.Largest ? AssistantOrder.Latest : AssistantOrder.Soonest;
        }

        // Görevin tutarı yoktur: "en büyük iş" en önemlisidir.
        return order == AssistantOrder.Largest && list == AssistantList.Tasks ? AssistantOrder.Best : order;
    }

    private static AssistantOrder? OrderOf(string word)
    {
        // "Güncellemek" iştir, "yenilikler" sürüm notlarıdır.
        if (word.StartsWith("guncelle", StringComparison.Ordinal) || word.StartsWith("yenili", StringComparison.Ordinal)) { return null; }
        foreach (var (order, roots) in Orders) { if (Is(word, roots)) { return order; } }

        return null;
    }

    private static AssistantOrder? MistypedOrderOf(string word)
    {
        // "en uygnu", "en yuksk": beş harften uzun kökte bir hata.
        foreach (var (order, roots) in Orders)
        {
            if (roots.Any(r => r.Length >= 5 && r[0] == word[0] && word.Length >= 4 && AssistantTextDistance.ToBestPrefix(r, word) <= 1)) { return order; }
        }

        return null;
    }

    /// <summary>"hanigis", "gostrsene": uzun dolgu kelimede iki hata.</summary>
    private static bool IsMistypedFiller(string word)
        => word.Length >= 6 && Fillers.Any(f => f.Length >= 7 && f[0] == word[0] && Math.Abs(f.Length - word.Length) <= 1
                                                && AssistantTextDistance.Full(f, word) <= 2);

    private static bool Is(string word, string[] roots)
        => roots.Any(r => r[0] == '=' ? word == r[1..] : word.StartsWith(r, StringComparison.Ordinal));
}
