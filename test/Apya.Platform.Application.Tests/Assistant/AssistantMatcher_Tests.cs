using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Assistant;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>
/// Apya Asistan'ın soru eşleştiricisi (APL-1223): yazım hatasını anlar, emin olmadığında sorar, cevabı
/// olmayan soruya kesin cevap vermez. Sözlük ya da katalog değişince buradaki oranlar düşmemeli.
/// </summary>
public class AssistantMatcher_Tests
{
    private static readonly AssistantMatcher Matcher = new(AssistantCatalog.All);

    private readonly ITestOutputHelper _output;

    public AssistantMatcher_Tests(ITestOutputHelper output)
    {
        _output = output;
    }

    private sealed record Rates(double Direct, double Offered, double Wrong);

    /// <summary>Direct: doğru cevap doğrudan · Offered: doğrudan ya da üç aday içinde · Wrong: kesin ama yanlış.</summary>
    private Rates Measure(string name, IReadOnlyCollection<(string Key, string Text)> sentences)
    {
        int direct = 0, offered = 0, wrong = 0;
        foreach (var (key, text) in sentences)
        {
            var match = Matcher.Match(text);
            var best = match.Ranking[0].Question.Key;
            if (match.Kind == AssistantMatchKind.Answer)
            {
                if (best == key) { direct++; } else { wrong++; _output.WriteLine($"  YANLIŞ: {text} → {best} (beklenen {key})"); }
            }
            else if (match.Kind == AssistantMatchKind.Candidates && match.Ranking.Take(3).Any(s => s.Question.Key == key))
            {
                offered++;
                if (sentences.Count < 1000) { _output.WriteLine($"  soruldu: {text} → {best} (beklenen {key})"); }
            }
            else if (sentences.Count < 1000) { _output.WriteLine($"  BULUNAMADI: {text} → {match.Kind} {best} (beklenen {key})"); }
        }

        var n = (double)sentences.Count;
        var rates = new Rates(direct / n, (direct + offered) / n, wrong / n);
        _output.WriteLine($"{name}: n={sentences.Count} doğrudan={rates.Direct:P1} toplam={rates.Offered:P1} yanlış={rates.Wrong:P1}");
        return rates;
    }

    [Fact]
    public void Duzgun_yazilmis_cumle_dogru_soruyu_bulur()
    {
        var rates = Measure("temiz", AssistantSentences.Clean);

        rates.Direct.ShouldBeGreaterThanOrEqualTo(0.96);
        rates.Offered.ShouldBeGreaterThanOrEqualTo(0.99);
        rates.Wrong.ShouldBe(0);
    }

    [Fact]
    public void Turkce_harf_kullanmadan_yazan_ayni_sonucu_alir()
    {
        foreach (var (_, text) in AssistantSentences.Clean)
        {
            var plain = Matcher.Match(AssistantVocabulary.Fold(text));
            var typed = Matcher.Match(text);

            plain.Kind.ShouldBe(typed.Kind, text);
            plain.Ranking[0].Question.ShouldBe(typed.Ranking[0].Question, text);
        }
    }

    [Theory]
    [InlineData(1, 0.90, 0.95)]
    [InlineData(2, 0.84, 0.91)]
    public void Yazim_hatasi_dogru_cevabi_engellemez(int typos, double minDirect, double minOffered)
    {
        var generator = new TypoGenerator(seed: 7);
        var sentences = Enumerable.Range(0, 10)
            .SelectMany(_ => AssistantSentences.Clean.Select(s => (s.Key, generator.Damage(s.Text, typos))))
            .ToList();

        var rates = Measure($"{typos} hata", sentences);

        rates.Direct.ShouldBeGreaterThanOrEqualTo(minDirect);
        rates.Offered.ShouldBeGreaterThanOrEqualTo(minOffered);
        rates.Wrong.ShouldBeLessThanOrEqualTo(0.01);
    }

    [Fact]
    public void Her_kelimesi_bozuk_cumle_de_anlasilir()
    {
        var rates = Measure("her kelimesi bozuk", AssistantSentences.Misspelled);

        rates.Offered.ShouldBe(1);
        Matcher.Match("fatra nasl eklrim").Corrected.ShouldBeTrue();
        Matcher.Match("fatura nasıl eklerim").Corrected.ShouldBeFalse();
    }

    [Fact]
    public void Cevabi_olmayan_soruya_kesin_cevap_verilmez()
    {
        foreach (var text in AssistantSentences.WithoutAnswer)
        {
            Matcher.Match(text).Kind.ShouldNotBe(AssistantMatchKind.Answer, text);
        }
    }

    [Theory]
    [InlineData("bugün hava nasıl olacak")]
    [InlineData("bu hafta toplantı")]
    [InlineData("geciken ödeme")]
    [InlineData("görev")]
    [InlineData("proje")]
    public void Yarim_anlasilan_soruda_kesin_cevap_yerine_sorulur(string text)
        => Matcher.Match(text).Kind.ShouldBe(AssistantMatchKind.Candidates);

    [Theory]
    [InlineData("takvim", "Calendar")]
    [InlineData("geciken", "OverdueTasks")]
    [InlineData("bütçe", "ProjectBudget")]
    public void Tek_kelimelik_hazir_yazilis_dogrudan_cevaplanir(string text, string expected)
    {
        var match = Matcher.Match(text);

        match.Kind.ShouldBe(AssistantMatchKind.Answer);
        match.Ranking[0].Question.Key.ShouldBe(expected);
    }

    /// <summary>"Faturayı kopyala" sorusuna "fatura ekle" cevabı vermek, hiç cevap vermemekten kötüdür.</summary>
    [Theory]
    [InlineData("faturayı kopyala", AssistantConcept.Invoice)]
    [InlineData("gideri paylaş", AssistantConcept.Expense)]
    [InlineData("proje yazdır", AssistantConcept.Project)]
    public void Karsiligi_olmayan_eylem_konu_kartina_duser(string text, AssistantConcept topic)
    {
        var match = Matcher.Match(text);

        match.Kind.ShouldBe(AssistantMatchKind.Topic);
        match.Topics[0].ShouldBe(topic);
    }

    [Fact]
    public void Takip_sorusu_konuyu_onceki_sorudan_alir()
    {
        var first = Matcher.Match("bana uygun hibe var mı");
        Matcher.Match("son günü ne zaman", first.Topics).Ranking[0].Question.Key.ShouldBe("GrantDeadlines");

        Matcher.Match("peki nasıl silerim", new[] { AssistantConcept.Invoice }).Topics.ShouldBe(new[] { AssistantConcept.Invoice });
        Matcher.Match("gider nasıl eklerim", new[] { AssistantConcept.Invoice }).Topics
            .ShouldBe(new[] { AssistantConcept.Expense }, "cümlede konu varsa öncekinin hükmü yok");
    }

    [Fact]
    public void Taninmayan_kelime_yazildigi_gibi_kalir()
    {
        // Kayıt araması bu kelimeyi arar; katlanmış hâli ("kapadokya degil") ada uymazdı.
        Matcher.Match("Çağlayan projesi nerede").UnknownWords.ShouldBe(new[] { "Çağlayan" });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("???")]
    [InlineData("🙂🙂")]
    public void Bos_ya_da_anlamsiz_metin_hata_vermez(string text)
        => Matcher.Match(text).Kind.ShouldBe(AssistantMatchKind.Unknown);

    [Fact]
    public void Her_sorunun_kendi_yazilisi_kendisini_bulur()
    {
        foreach (var question in AssistantCatalog.All)
        {
            foreach (var phrase in question.Phrases)
            {
                Matcher.Match(phrase).Ranking[0].Question.Key.ShouldBe(question.Key, phrase);
            }
        }
    }
}
