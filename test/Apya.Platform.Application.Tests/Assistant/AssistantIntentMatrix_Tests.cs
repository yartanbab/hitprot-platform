using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Assistant;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>
/// Konu × istek tablosu (APL-1267): "her konu için düzenle, sil, yazdır, paylaş…" hücre hücre. Cümleler elle
/// yazılmaz, konu eş anlamlıları × fiil × cümle kalıbından üretilir. Cevabı olan hücre kendi sorusunu, cevabı
/// olmayan (null) hücre hiçbir kesin cevabı vermemeli: yanlış cevap, "bilmiyorum"dan kötüdür.
/// </summary>
public class AssistantIntentMatrix_Tests
{
    private static readonly AssistantMatcher Matcher = new(AssistantCatalog.All);

    /// <summary>Konu → kullanıcının yazdığı hâlleri (belirtme ekiyle: "görevi nasıl silerim").</summary>
    private static readonly (string Topic, string[] Words)[] Topics =
    {
        ("görev", new[] { "görevi", "işi" }),
        ("proje", new[] { "projeyi", "projemi" }),
        ("gider", new[] { "gideri", "masrafı", "harcamayı" }),
        ("gelir", new[] { "geliri", "tahsilatı" }),
        ("fatura", new[] { "faturayı", "faturalarımı" }),
        ("belge", new[] { "belgeyi", "dosyayı", "evrakı" }),
        ("bütçe", new[] { "bütçeyi", "bütçe kalemini" }),
        ("takvim", new[] { "takvimi", "ajandayı" }),
        ("form", new[] { "formu", "anketi" }),
        ("kullanıcı", new[] { "kullanıcıyı" }),
        ("rapor", new[] { "raporu" }),
        ("hibe", new[] { "hibeyi", "çağrıyı" })
    };

    /// <summary>İstek → (çekimli, mastar) fiiller.</summary>
    private static readonly (string Intent, (string Finite, string Infinitive)[] Verbs)[] Intents =
    {
        ("düzenle", new[] { ("düzenlerim", "düzenlemek"), ("değiştiririm", "değiştirmek"), ("güncellerim", "güncellemek") }),
        ("sil", new[] { ("silerim", "silmek"), ("kaldırırım", "kaldırmak") }),
        ("yazdır", new[] { ("yazdırırım", "yazdırmak"), ("indiririm", "indirmek"), ("pdf yaparım", "pdf almak") }),
        ("excel", new[] { ("excele aktarırım", "excele aktarmak"), ("excel olarak alırım", "dışa aktarmak") }),
        ("içe aktar", new[] { ("içe aktarırım", "içe aktarmak") }),
        ("paylaş", new[] { ("paylaşırım", "paylaşmak") }),
        ("kopyala", new[] { ("kopyalarım", "kopyalamak"), ("çoğaltırım", "çoğaltmak") }),
        ("taşı", new[] { ("taşırım", "taşımak") }),
        ("geri al", new[] { ("geri alırım", "geri almak"), ("geri getiririm", "geri getirmek") })
    };

    /// <summary>
    /// Hücreler; satır <see cref="Topics"/>, sütun <see cref="Intents"/> sırasında. "-" = uygulamada karşılığı
    /// yok ve hazır cevabı da yok. Yeni konu ya da yeni cevap burada bir hücre doldurur.
    /// </summary>
    private static readonly Dictionary<string, string[]> Cells = new()
    {
        //                      düzenle         sil               yazdır             excel          içe aktar      paylaş           kopyala     taşı            geri al
        ["görev"] = new[]     { "TaskEdit",     "TaskDelete",     "TaskPrint",       "ExportExcel", "ImportExcel", "TaskShare",     "TaskCopy", "TaskCopy",     "UndoDelete" },
        ["proje"] = new[]     { "ProjectEdit",  "ProjectDelete",  "-",               "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["gider"] = new[]     { "ExpenseEdit",  "ExpenseDelete",  "-",               "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["gelir"] = new[]     { "IncomeEdit",   "IncomeDelete",   "-",               "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["fatura"] = new[]    { "InvoiceEdit",  "InvoiceCancel",  "InvoicePrint",    "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["belge"] = new[]     { "DocumentEdit", "DocumentDelete", "DocumentDownload", "ExportExcel", "ImportExcel", "DocumentShare", "-",        "DocumentMove", "UndoDelete" },
        ["bütçe"] = new[]     { "BudgetLine",   "BudgetLine",     "-",               "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["takvim"] = new[]    { "CalendarEvent", "-",             "CalendarPrint",   "ExportExcel", "CalendarSync", "CalendarSync", "-",        "-",            "UndoDelete" },
        ["form"] = new[]      { "FormEdit",     "FormDelete",     "-",               "ExportExcel", "ImportExcel", "FormPublish",   "-",        "-",            "UndoDelete" },
        ["kullanıcı"] = new[] { "UserRole",     "UserDeactivate", "-",               "ExportExcel", "ImportExcel", "-",             "-",        "-",            "UndoDelete" },
        ["rapor"] = new[]     { "ReportCreate", "-",              "ReportCreate",    "ExportExcel", "-",           "-",             "-",        "-",            "-" },
        ["hibe"] = new[]      { "-",            "GrantWithdraw",  "-",               "ExportExcel", "-",           "-",             "-",        "-",            "-" }
    };

    private readonly ITestOutputHelper _output;

    public AssistantIntentMatrix_Tests(ITestOutputHelper output)
    {
        _output = output;
    }

    private static IEnumerable<string> Sentences(string word, string finite, string infinitive) => new[]
    {
        $"{word} nasıl {finite}", $"{word} {infinitive} istiyorum", $"nasıl {finite} {word}", $"acaba {word} {infinitive} için ne lazım"
    };

    private static List<(string Cell, string Key, string Text)> Generate()
    {
        var all = new List<(string, string, string)>();
        foreach (var (topic, words) in Topics)
        {
            for (var i = 0; i < Intents.Length; i++)
            {
                foreach (var word in words)
                {
                    foreach (var (finite, infinitive) in Intents[i].Verbs)
                    {
                        all.AddRange(Sentences(word, finite, infinitive).Select(s => ($"{topic} × {Intents[i].Intent}", Cells[topic][i], s)));
                    }
                }
            }
        }

        return all;
    }

    private sealed class Tally
    {
        public int Count, Direct, Offered, Wrong;
    }

    private Tally Measure(string name, IEnumerable<(string Cell, string Key, string Text)> sentences)
    {
        var total = new Tally();
        foreach (var cell in sentences.GroupBy(s => s.Cell))
        {
            var tally = new Tally();
            foreach (var (_, key, text) in cell)
            {
                var match = Matcher.Match(text);
                tally.Count++;
                if (match.Kind == AssistantMatchKind.Answer)
                {
                    var found = match.Ranking[0].Question.Key;
                    if (found == key) { tally.Direct++; }
                    else
                    {
                        tally.Wrong++;
                        _output.WriteLine($"  YANLIŞ [{cell.Key}] {text} → {found}");
                    }
                }
                else if (key == "-" || (match.Kind == AssistantMatchKind.Candidates && match.Ranking.Take(3).Any(s => s.Question.Key == key)))
                {
                    tally.Offered++;
                }
            }

            if (tally.Direct + tally.Offered < tally.Count)
            {
                _output.WriteLine($"  [{cell.Key}] {tally.Count} cümle: doğrudan {tally.Direct}, soruldu {tally.Offered}, yanlış {tally.Wrong}");
            }

            total.Count += tally.Count;
            total.Direct += tally.Direct;
            total.Offered += tally.Offered;
            total.Wrong += tally.Wrong;
        }

        _output.WriteLine($"{name}: n={total.Count} doğrudan={(double)total.Direct / total.Count:P1} toplam={(double)(total.Direct + total.Offered) / total.Count:P1} yanlış={(double)total.Wrong / total.Count:P1}");
        return total;
    }

    [Fact]
    public void Uretilen_cumle_kendi_hucresini_bulur()
    {
        var sentences = Generate();
        sentences.Count.ShouldBeGreaterThan(1000);

        var answered = Measure("cevabı olan", sentences.Where(s => s.Key != "-"));
        var without = Measure("cevabı olmayan", sentences.Where(s => s.Key == "-"));

        answered.Direct.ShouldBe(answered.Count);
        without.Wrong.ShouldBe(0);
    }

    [Fact]
    public void Uretilen_cumlede_yazim_hatasi_yanlis_cevap_verdirmez()
    {
        var generator = new TypoGenerator(seed: 11);
        var tally = Measure("1 hata", Generate().Select(s => (s.Cell, s.Key, generator.Damage(s.Text, 1))));

        ((double)(tally.Direct + tally.Offered) / tally.Count).ShouldBeGreaterThanOrEqualTo(0.98);
        ((double)tally.Wrong / tally.Count).ShouldBeLessThanOrEqualTo(0.005);
    }

    /// <summary>"X nerede" sorusunun cevabı X'in sayfasıdır; hazır sorusu olan konu kendi cevabını verir.</summary>
    [Theory]
    [InlineData("faturalar nerede", AssistantConcept.Invoice)]
    [InlineData("giderleri nerede görürüm", AssistantConcept.Expense)]
    [InlineData("gelirler nerde", AssistantConcept.Income)]
    [InlineData("görevlerim nerede", AssistantConcept.Task)]
    [InlineData("belgelerimi göster", AssistantConcept.Document)]
    [InlineData("kullanıcılar nerede", AssistantConcept.User)]
    [InlineData("formlar nerede", AssistantConcept.Form)]
    [InlineData("fatralar nerde", AssistantConcept.Invoice)]
    public void Yeri_sorulan_konunun_sayfasi_verilir(string text, AssistantConcept topic)
    {
        var match = Matcher.Match(text);

        match.Kind.ShouldNotBe(AssistantMatchKind.Answer);
        match.AsksPage.ShouldBeTrue();
        match.Topics.ShouldBe(new[] { topic });
    }
}
