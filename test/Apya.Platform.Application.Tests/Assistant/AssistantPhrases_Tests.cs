using System.Linq;
using Apya.Platform.Assistant;
using Shouldly;
using Xunit;

namespace Apya.Platform.Application.Tests.Assistant;

/// <summary>"Neden yapamıyorum", selamlaşma ve terim sözlüğü (APL-1271).</summary>
public class AssistantPhrases_Tests
{
    private static readonly AssistantMatcher Matcher = new(AssistantCatalog.All);

    [Theory]
    [InlineData("neden görev ekleyemiyorum", "TaskCreate")]
    [InlineData("gider ekleyemiyorum", "ExpenseCreate")]
    [InlineData("faturayı silemiyorum", "InvoiceCancel")]
    [InlineData("niye faturayı iptal edemiyorum", "InvoiceCancel")]
    [InlineData("projeyi silemedim", "ProjectDelete")]
    [InlineData("belge yüklenmiyor", "DocumentUpload")]
    [InlineData("belge yükleyemiyorum", "DocumentUpload")]
    [InlineData("görevi birine atayamıyorum", "TaskAssign")]
    [InlineData("kullanıcı ekleyemiyorum", "UserCreate")]
    [InlineData("yeni proje açamıyorum", "ProjectCreate")]
    [InlineData("neden proje oluşturamıyorum", "ProjectCreate")]
    [InlineData("belgeyi taşıyamıyorum", "DocumentMove")]
    [InlineData("görevi tamamlayamıyorum", "TaskComplete")]
    [InlineData("sildiğim belgeyi geri alamıyorum", "UndoDelete")]
    [InlineData("itiraz gönderemiyorum", "GrantAppeal")]
    [InlineData("gider kaydedemiyorum", "ExpenseCreate")]
    [InlineData("gider eklerken hata veriyor", "ExpenseCreate")]
    [InlineData("sistem gider eklememe izin vermiyor", "ExpenseCreate")]
    [InlineData("gider ekle düğmesi yok", "ExpenseCreate")]
    [InlineData("yapay zeka çalışmıyor", "AiPermission")]
    [InlineData("gidr ekliyemiyorum", "ExpenseCreate")]
    [InlineData("nden faturyi silemiyorum", "InvoiceCancel")]
    public void Yapilamayan_is_taninir(string text, string expected)
    {
        var match = Matcher.Match(text);

        match.IsBlocked.ShouldBeTrue();
        match.Ranking[0].Question.Key.ShouldBe(expected);
        match.Kind.ShouldBe(AssistantMatchKind.Answer);
    }

    [Theory]
    [InlineData("hibeler açılmıyor", AssistantConcept.Grant)]
    [InlineData("faturaları göremiyorum", AssistantConcept.Invoice)]
    [InlineData("giderler sayfası görünmüyor", AssistantConcept.Expense)]
    public void Acilmayan_sayfanin_konusu_taninir(string text, AssistantConcept topic)
    {
        var match = Matcher.Match(text);

        match.IsBlocked.ShouldBeTrue();
        match.AsksPage.ShouldBeTrue();
        match.Topics.ShouldBe(new[] { topic });
    }

    [Theory]
    [InlineData("yapamıyorum")]
    [InlineData("neden yapamıyorum")]
    [InlineData("olmuyor")]
    [InlineData("hata veriyor")]
    [InlineData("çalışmıyor")]
    public void Is_yazilmadan_soylenen_engel_de_taninir(string text)
    {
        var match = Matcher.Match(text);

        match.IsBlocked.ShouldBeTrue();
        match.HasConcepts.ShouldBeFalse();
        match.UnknownWords.ShouldBeEmpty();
    }

    /// <summary>Olumsuz ya da "neden" geçen her cümle engel sormaz.</summary>
    [Theory]
    [InlineData("hibeyle ilgilenmiyorum")]
    [InlineData("görev nasıl eklenir bilmiyorum")]
    [InlineData("uyum puanım neden düşük")]
    [InlineData("hata bildirmek istiyorum")]
    [InlineData("geciken görevim yok mu")]
    [InlineData("fatura ödemesi nasıl girilir")]
    public void Engel_sorulmayan_cumle_engel_sayilmaz(string text)
        => Matcher.Match(text).IsBlocked.ShouldBeFalse();

    [Fact]
    public void Hazir_cumlelerin_hicbiri_yanlislikla_engel_selam_ya_da_terim_sayilmaz()
    {
        var sentences = AssistantSentences.Clean.Select(s => s.Text).Concat(AssistantCatalog.All.SelectMany(q => q.Phrases)).ToList();

        // Bu ikisi gerçekten bir engel anlatıyor.
        sentences.Where(s => Matcher.Match(s).IsBlocked).Distinct().ShouldBe(new[] { "belge ekleyemiyorum", "yapay zeka çalışmıyor" }, ignoreOrder: true);
        sentences.Where(s => AssistantPhrases.SplitSmallTalk(s).Kind != null).ShouldBeEmpty();
        sentences.Where(s => AssistantPhrases.FindTerm(s) is { Asked: true }).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("merhaba", AssistantSmallTalk.Greeting)]
    [InlineData("Merhabalar!", AssistantSmallTalk.Greeting)]
    [InlineData("merhba", AssistantSmallTalk.Greeting)]
    [InlineData("iyi günler", AssistantSmallTalk.Greeting)]
    [InlineData("teşekkürler", AssistantSmallTalk.Thanks)]
    [InlineData("çok teşekkür ederim", AssistantSmallTalk.Thanks)]
    [InlineData("tamam teşekkürler", AssistantSmallTalk.Thanks)]
    [InlineData("teşekkürler iyi günler", AssistantSmallTalk.Thanks)]
    [InlineData("sağ ol", AssistantSmallTalk.Thanks)]
    [InlineData("görüşürüz", AssistantSmallTalk.Bye)]
    [InlineData("merhaba nasılsın", AssistantSmallTalk.Greeting)]
    [InlineData("kimsin sen", AssistantSmallTalk.WhoAreYou)]
    [InlineData("yapay zeka mısın", AssistantSmallTalk.WhoAreYou)]
    [InlineData("neler yapabilirsin", AssistantSmallTalk.WhatCanYouDo)]
    [InlineData("tamam", AssistantSmallTalk.Okay)]
    [InlineData("işe yaramadı", AssistantSmallTalk.Unhappy)]
    public void Soz_karsiligini_bulur(string text, AssistantSmallTalk expected)
    {
        var (kind, rest) = AssistantPhrases.SplitSmallTalk(text);

        kind.ShouldBe(expected);
        rest.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("merhaba fatura nasıl eklerim", "InvoiceCreate")]
    [InlineData("selam, takvim nerede", "Calendar")]
    [InlineData("fatura nasıl eklerim teşekkürler", "InvoiceCreate")]
    [InlineData("iyi günler görev eklemek istiyorum", "TaskCreate")]
    public void Selamla_baslayan_soru_cevaplanir(string text, string expected)
    {
        var match = Matcher.Match(AssistantPhrases.SplitSmallTalk(text).Remaining);

        match.Kind.ShouldBe(AssistantMatchKind.Answer);
        match.Ranking[0].Question.Key.ShouldBe(expected);
    }

    [Theory]
    [InlineData("eş finansman ne demek", "CoFinancing")]
    [InlineData("eş finansmanın anlamı nedir", "CoFinancing")]
    [InlineData("es finasman nedir", "CoFinancing")]
    [InlineData("konsorsiyum ne demek", "Consortium")]
    [InlineData("TRL nedir", "Trl")]
    [InlineData("teminat mektubu nedir", "Guarantee")]
    [InlineData("hibe ne demek", "Grant")]
    [InlineData("hibe payı ne demek", "GrantShare")]
    [InlineData("hibede teminat nedir", "Guarantee")]
    [InlineData("bütçe kalemi nedir", "BudgetLine")]
    [InlineData("ar-ge ne demek", "ResearchDevelopment")]
    [InlineData("iş paketi ne anlama geliyor", "WorkStep")]
    [InlineData("riskli proje ne demek", "RiskyProject")]
    [InlineData("salt okunur ne demek", "ReadOnlyAccount")]
    public void Anlami_sorulan_terim_bulunur(string text, string expected)
    {
        var found = AssistantPhrases.FindTerm(text);

        found.ShouldNotBeNull();
        found.Value.Asked.ShouldBeTrue();
        found.Value.Term.Key.ShouldBe(expected);
    }

    [Fact]
    public void Yalniz_yazilan_terim_taninir_is_istegi_terim_sayilmaz()
    {
        AssistantPhrases.FindTerm("teminat mektubu")!.Value.Asked.ShouldBeFalse();

        foreach (var text in new[] { "hibe", "bütçe kalemi ekle", "eş finansmanı nereye yazarım", "uyum puanı ne demek", "hibe puanı nedir", "itiraz" })
        {
            AssistantPhrases.FindTerm(text).ShouldBeNull(text);
        }
    }

    [Fact]
    public void Her_terimin_her_yazilisi_kendisini_bulur()
    {
        AssistantGlossary.All.Select(t => t.Key).ShouldBeUnique();

        foreach (var term in AssistantGlossary.All)
        {
            foreach (var name in term.Names)
            {
                AssistantPhrases.FindTerm(name + " ne demek")!.Value.Term.Key.ShouldBe(term.Key, name);
            }
        }
    }
}
