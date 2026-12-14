using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Assistant;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>
/// "En uygun 3 hibe", "ikincisi", "başka var mı" (APL-1274). Cümleler elle yazılmaz: liste × ölçüt × sayı ×
/// söyleyiş kalıbından üretilir (düz, devrik, halk ağzı, takip).
/// </summary>
public class AssistantListQuestion_Tests
{
    /// <summary>Liste → (çoğul, yalın tekil) adları.</summary>
    private static readonly (AssistantList List, (string Plural, string Single)[] Names)[] Lists =
    {
        (AssistantList.Grants, new[] { ("hibeler", "hibe"), ("destekler", "destek"), ("çağrılar", "çağrı"), ("teşvikler", "teşvik") }),
        (AssistantList.Applications, new[] { ("başvurular", "başvuru"), ("başvurularım", "başvurum") }),
        (AssistantList.Tasks, new[] { ("görevler", "görev"), ("işler", "iş"), ("görevlerim", "görevim") }),
        (AssistantList.Projects, new[] { ("projeler", "proje"), ("projelerimiz", "projemiz") }),
        (AssistantList.Invoices, new[] { ("faturalar", "fatura"), ("faturalarım", "faturam") }),
        (AssistantList.Expenses, new[] { ("giderler", "gider"), ("masraflar", "masraf"), ("harcamalar", "harcama") }),
        (AssistantList.Incomes, new[] { ("gelirler", "gelir"), ("tahsilatlar", "tahsilat") })
    };

    private static readonly (AssistantOrder Order, string[] Words)[] Orders =
    {
        (AssistantOrder.Best, new[] { "uygun", "iyi", "mantıklı", "önemli" }),
        (AssistantOrder.Soonest, new[] { "yakın", "acil", "yakın tarihli", "süresi az kalan", "erken biten" }),
        (AssistantOrder.Latest, new[] { "uzak tarihli", "geç biten", "süresi çok olan" }),
        (AssistantOrder.Largest, new[] { "yüksek", "büyük", "pahalı", "yüksek tutarlı", "çok para veren" }),
        (AssistantOrder.Smallest, new[] { "düşük", "küçük", "ucuz", "az tutarlı" }),
        (AssistantOrder.Newest, new[] { "yeni", "güncel" }),
        (AssistantOrder.Oldest, new[] { "eski" }),
        (AssistantOrder.Easiest, new[] { "kolay", "zahmetsiz" }),
        (AssistantOrder.Risky, new[] { "riskli", "sıkıntılı" })
    };

    private static readonly (int Take, string Word)[] Counts = { (1, "1"), (2, "iki"), (3, "3"), (3, "üç"), (5, "beş"), (10, "10") };

    private readonly ITestOutputHelper _output;

    public AssistantListQuestion_Tests(ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>{n}: sayı, {o}: ölçüt, {p}: çoğul ad, {s}: tekil ad.</summary>
    private static readonly string[] CountedTemplates =
    {
        "en {o} {n} {s}", "en {o} {n} {s} hangisi", "{p} içinden en {o} {n} tanesi", "bana en {o} {n} {s} göster", "{n} tane en {o} {s} söyle",
        "{p} en {o} {n} tanesi hangileri", "{p} arasından en {o} {n} taneyi getir", "en {o} {n} {s} listele lütfen",
        // Devrik
        "göster bana en {o} {n} {s}", "hangisi en {o} {n} {s}", "söyle bakalım en {o} {n} {s}", "{n} tanesi {p} en {o} olan", "getir en {o} {n} {s} bana",
        // Halk ağzı
        "abi en {o} {n} {s} söylesene", "şu {p} en {o} {n} tanesini çıkarsana", "en {o} {n} {s} at bana", "hele en {o} {n} {s} göster", "ya en {o} {n} {s} neymiş"
    };

    private static readonly string[] FollowTemplates =
    {
        "en {o} {n} tanesi hangisi", "en {o} {n} tanesi", "{n} tane en {o} olanı göster", "bunlardan en {o} {n} tanesi", "peki en {o} {n} tanesi",
        "içlerinden en {o} {n} tane", "hangisi en {o} {n} tane söyle", "en {o} {n} taneyi göstersene", "bana en {o} {n} tanesini ver", "en {o} ilk {n}"
    };

    private static readonly string[] SingleTemplates =
    {
        "en {o} {s} hangisi", "hangisi en {o} {s}", "en {o} {s} ne", "bana en {o} {s} göster", "{p} içinde en {o} olanı", "en {o} bir tane {s} söyle"
    };

    private void Check(string name, IEnumerable<(string Text, AssistantListQuery Expected, AssistantListQuery? Previous)> sentences)
    {
        var all = sentences.ToList();
        var failed = new List<string>();
        foreach (var (text, expected, previous) in all)
        {
            var found = AssistantListQuestion.Parse(text, previous);
            if (found?.List != expected.List || found.Order != expected.Order || found.Take != expected.Take || found.Skip != expected.Skip)
            {
                failed.Add($"{text} → {found?.ToContext() ?? "yok"} (beklenen {expected.ToContext()})");
            }
        }

        _output.WriteLine($"{name}: {all.Count} cümle, {failed.Count} hatalı");
        failed.ShouldBeEmpty(string.Join('\n', failed.Take(25)));
    }

    /// <summary>"En büyük iş" en önemli iştir; görevin tutarı yoktur.</summary>
    private static AssistantOrder Expected(AssistantOrder order, AssistantList list)
        => order == AssistantOrder.Largest && list == AssistantList.Tasks ? AssistantOrder.Best : order;

    private static string Fill(string template, string order, string count = "", string plural = "", string single = "")
        => template.Replace("{o}", order).Replace("{n}", count).Replace("{p}", plural).Replace("{s}", single);

    [Fact]
    public void Sayi_ve_olcut_her_listede_anlasilir()
        => Check("sayılı",
            from list in Lists from name in list.Names from order in Orders from word in order.Words from count in Counts from template in CountedTemplates
            select (Fill(template, word, count.Word, name.Plural, name.Single),
                new AssistantListQuery(list.List, Expected(order.Order, list.List), 0, count.Take), (AssistantListQuery?)null));

    [Fact]
    public void Konu_yazilmayan_takip_son_listeyi_sorar()
        => Check("takip",
            from list in Lists from order in Orders from word in order.Words from count in Counts from template in FollowTemplates
            let previous = new AssistantListQuery(list.List, AssistantOrder.Soonest, 0, 3)
            select (Fill(template, word, count.Word), new AssistantListQuery(list.List, Expected(order.Order, list.List), 0, count.Take), (AssistantListQuery?)previous));

    [Fact]
    public void Sayi_yoksa_tekil_ad_bir_kayit_ister()
        => Check("tekil",
            from list in Lists from name in list.Names from order in Orders from word in order.Words from template in SingleTemplates
            select (Fill(template, word, "", name.Plural, name.Single),
                new AssistantListQuery(list.List, Expected(order.Order, list.List), 0, template.StartsWith("{p}") ? 5 : 1), (AssistantListQuery?)null));

    /// <summary>Bir yazım hatası yanlış listeye götürmemeli; anlaşılmazsa hazır sorulara kalır.</summary>
    [Fact]
    public void Yazim_hatasi_yanlis_listeye_goturmez()
    {
        var generator = new TypoGenerator(seed: 23);
        int count = 0, found = 0, wrong = 0;
        foreach (var (list, names) in Lists)
        {
            foreach (var (order, words) in Orders)
            {
                foreach (var template in CountedTemplates)
                {
                    var query = AssistantListQuestion.Parse(generator.Damage(Fill(template, words[0], "3", names[0].Plural, names[0].Single), 1), null);
                    count++;
                    if (query == null) { continue; }
                    if (query.List == list) { found++; } else { wrong++; }
                }
            }
        }

        _output.WriteLine($"1 hata: {count} cümle, doğru liste {(double)found / count:P1}, yanlış liste {(double)wrong / count:P1}");
        ((double)wrong / count).ShouldBeLessThanOrEqualTo(0.01);
        ((double)found / count).ShouldBeGreaterThanOrEqualTo(0.7);
    }

    [Theory]
    [InlineData("en uygun 3 tanesi hanigis", "#Grants:Best:0:3:0")]
    [InlineData("hepsini göster", "#Grants:Best:0:10:0")]
    [InlineData("tamamını listele", "#Grants:Best:0:10:0")]
    [InlineData("başka var mı", "#Grants:Best:3:3:0")]
    [InlineData("diğerleri neler", "#Grants:Best:3:3:0")]
    [InlineData("devamını getir", "#Grants:Best:3:3:0")]
    [InlineData("5 tane daha göster", "#Grants:Best:3:5:0")]
    [InlineData("bir tane daha", "#Grants:Best:3:1:0")]
    [InlineData("başka 5 tane göster", "#Grants:Best:3:5:0")]
    [InlineData("ikincisi", "#Grants:Best:1:1:0")]
    [InlineData("ilkini göster", "#Grants:Best:0:1:0")]
    [InlineData("sonuncusu hangisi", "#Grants:Best:2:1:0")]
    [InlineData("en acili", "#Grants:Soonest:0:1:0")]
    [InlineData("hangisi daha kolay", "#Grants:Easiest:0:5:0")]
    [InlineData("birkaç tane göster", "#Grants:Best:0:3:0")]
    [InlineData("en çok para vereni hangisi", "#Grants:Largest:0:1:0")]
    [InlineData("süresi en az kalan 2 tane", "#Grants:Soonest:0:2:0")]
    [InlineData("bi tane söyle en iyisinden", "#Grants:Best:0:1:0")]
    [InlineData("son 5 faturam", "#Invoices:Newest:0:5:0")]
    [InlineData("son faturalar", "#Invoices:Newest:0:5:0")]
    [InlineData("en son giderim", "#Expenses:Newest:0:1:0")]
    [InlineData("ödenmemiş faturalar", "#Invoices:Newest:0:5:8")]
    [InlineData("geciken faturalar hangileri", "#Invoices:Newest:0:5:2")]
    [InlineData("ekipteki en acil 4 görev", "#Tasks:Soonest:0:4:1")]
    [InlineData("eksik bilgilerimin hepsi", "#Gaps:Best:0:10:0")]
    public void Takip_soyleyisleri(string text, string expected)
        => AssistantListQuestion.Parse(text, new AssistantListQuery(AssistantList.Grants, AssistantOrder.Best, 0, 3)).ShouldNotBeNull().ToContext().ShouldBe(expected);

    [Theory]
    [InlineData("ilki ne durumda", 0, AssistantAspect.Status)]
    [InlineData("ikincisinin bütçesi", 1, AssistantAspect.Budget)]
    [InlineData("peki üçüncüsü kimde", 2, AssistantAspect.Assignee)]
    [InlineData("ne zaman bitiyor ikincisi", 1, AssistantAspect.Deadline)]
    public void Siradaki_kaydin_bilgisi_sorulur(string text, int skip, AssistantAspect aspect)
    {
        var pick = AssistantListQuestion.ParsePick(text, new AssistantListQuery(AssistantList.Projects, AssistantOrder.Newest, 0, 3)).ShouldNotBeNull();

        pick.Query.Skip.ShouldBe(skip);
        pick.Query.Take.ShouldBe(1);
        pick.Aspect.ShouldBe(aspect);
    }

    [Theory]
    [InlineData("en yakın arkadaşım")]
    [InlineData("3 görev ekle")]
    [InlineData("en son faturayı sil")]
    [InlineData("kaç hibe var")]
    [InlineData("5000 tl gider")]
    [InlineData("2 kişi ekledim")]
    [InlineData("hibe nasıl bulunur")]
    [InlineData("Kapadokya projesi ne durumda")]
    public void Liste_olmayan_soru_hazir_cevaplara_kalir(string text)
        => AssistantListQuestion.Parse(text, new AssistantListQuery(AssistantList.Grants, AssistantOrder.Best, 0, 3)).ShouldBeNull();

    /// <summary>Var olan hazır cevaplar, liste konuşulurken de yerinde kalmalı.</summary>
    [Fact]
    public void Hazir_cumleler_listeye_kaymaz()
    {
        var previous = new AssistantListQuery(AssistantList.Grants, AssistantOrder.Best, 0, 3);
        var taken = AssistantSentences.Clean.Concat(AssistantSentences.Misspelled)
            .Select(s => (s.Key, s.Text, Query: AssistantListQuestion.Parse(s.Text, previous)))
            .Where(s => s.Query != null).Select(s => $"{s.Key}: {s.Text} → {s.Query!.ToContext()}");
        var catalog = AssistantCatalog.All.SelectMany(q => q.Phrases.Select(p => (q.Key, Text: p)))
            .Select(s => (s.Key, s.Text, Query: AssistantListQuestion.Parse(s.Text, previous)))
            .Where(s => s.Query != null).Select(s => $"{s.Key}: {s.Text} → {s.Query!.ToContext()}");

        taken.Concat(catalog).ShouldBeEmpty();
    }

    [Fact]
    public void Liste_baglamda_ve_anahtarda_tasinir_bozugu_yok_sayilir()
    {
        var query = new AssistantListQuery(AssistantList.Invoices, AssistantOrder.Largest, 5, 10, AssistantListFilter.Unpaid);

        AssistantListQuery.OfContext("Invoice,=InvoiceCreate," + query.ToContext()).ShouldBe(query);
        AssistantListQuery.OfKey(query.ToKey()).ShouldBe(query);
        foreach (var bad in new[] { "Grants:Best:0:5000:0", "Grants:Best:-1:3:0", "Grants:99:0:3:0", "Users:Best:0:3:0", "Grants:Best:0:3" })
        {
            AssistantListQuery.OfKey("List:" + bad).ShouldBeNull(bad);
        }
    }
}
