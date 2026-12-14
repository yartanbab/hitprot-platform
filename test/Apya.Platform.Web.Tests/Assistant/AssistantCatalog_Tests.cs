using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Projects;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Shouldly;
using Volo.Abp.Authorization.Permissions;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>
/// Asistan kataloğunun derleyicinin görmediği bağları: adres, izin, metin ve ilgili soru anahtarları.
/// Bir sayfa taşınınca asistan sessizce olmayan adrese yollamasın.
/// </summary>
public class AssistantCatalog_Tests : PlatformWebTestBase
{
    [Fact]
    public void Anahtarlar_tekil_ve_ilgili_sorular_gercek()
    {
        AssistantCatalog.All.Select(q => q.Key).ShouldBeUnique();

        foreach (var question in AssistantCatalog.All)
        {
            question.Related.ShouldNotBeEmpty(question.Key);
            question.Related.ShouldNotContain(question.Key);
            question.Related.ShouldAllBe(key => AssistantCatalog.Find(key) != null, question.Key);
        }

        AssistantCatalog.Starters.ShouldAllBe(key => AssistantCatalog.Find(key) != null);
        AssistantObstacles.All.Keys.ShouldAllBe(key => AssistantCatalog.Find(key) != null);
        AssistantGlossary.All.SelectMany(t => t.Related).ShouldAllBe(key => AssistantCatalog.Find(key) != null);
    }

    [Fact]
    public void Her_adresin_sayfasi_var()
    {
        // Dosyaya değil yönlendirmeye bakılır: hesap ve kullanıcı sayfaları ABP modülünden gelir, bazılarının yolu @page ile değişir.
        var routes = GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<PageActionDescriptor>()
            .Select(p => "/" + p.AttributeRouteInfo?.Template?.Split("/{")[0]).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var urls = AssistantCatalog.All.Select(q => q.Url).OfType<string>().Concat(AssistantTopic.All.Select(t => t.Url)).Distinct();

        urls.Where(url => !routes.Contains(url.Split('?')[0])).ShouldBeEmpty();
    }

    [Fact]
    public void Her_konunun_sayfasi_tanimli()
    {
        // AssistantTopic.Of bulamazsa patlar: yeni konu sözlüğe girip tabloya girmezse "konu kartı" 500 verirdi.
        foreach (var concept in Enum.GetValues<AssistantConcept>().Where(AssistantVocabulary.IsTopic))
        {
            AssistantTopic.All.ShouldContain(t => t.Concept == concept, concept.ToString());
        }
    }

    [Fact]
    public async Task Her_izin_tanimli()
    {
        var definitions = GetRequiredService<IPermissionDefinitionManager>();
        var permissions = AssistantCatalog.All.Select(q => q.Permission)
            .Concat(AssistantTopic.All.Select(t => t.Permission)).OfType<string>()
            .Concat(AssistantObstacles.All.Values.SelectMany(o => o.Permissions)).Distinct();

        foreach (var permission in permissions)
        {
            (await definitions.GetOrNullAsync(permission)).ShouldNotBeNull(permission);
        }
    }

    [Theory]
    [InlineData("tr")]
    [InlineData("en")]
    public void Her_sorunun_metni_var(string language)
    {
        var texts = Texts(language);
        var keys = AssistantCatalog.All.SelectMany(TextKeys)
            .Concat(AssistantTopic.All.Select(t => t.TitleKey))
            .Concat(AssistantGlossary.All.SelectMany(t => new[] { t.TitleKey, t.MeaningKey }))
            .Concat(Enum.GetNames<AssistantSmallTalk>().Select(name => AssistantPhrases.SmallTalkPrefix + name))
            .Concat(AssistantObstacles.All.Values.SelectMany(o => o.Rules))
            .Concat(RecordKinds.SelectMany(kind => AssistantRecords.AspectsOf(kind).Select(aspect => $"Assistant:R:Ask:{kind}:{aspect}")))
            .Concat(Enum.GetNames<ProjectStatus>().Select(status => "Assistant:R:Project:" + status));

        keys.Where(key => !texts.TryGetValue(key, out var text) || string.IsNullOrWhiteSpace(text)).ShouldBeEmpty();
    }

    /// <summary>Hata metinleri asistanda olduğu gibi gösterilir; yer tutuculu metin ("{Max}") ham görünürdü.</summary>
    [Fact]
    public void Engel_metinlerinde_yer_tutucu_yok()
    {
        var texts = Texts("tr");

        AssistantObstacles.All.Values.SelectMany(o => o.Rules).Where(key => texts[key].Contains('{')).ShouldBeEmpty();
    }

    /// <summary>Kataloğdan çıkan sorunun metni dosyada öksüz kalmasın.</summary>
    [Fact]
    public void Katalogda_olmayan_sorunun_metni_kalmaz()
    {
        var known = AssistantCatalog.All.SelectMany(TextKeys).ToHashSet();
        known.UnionWith(AssistantGlossary.All.SelectMany(t => new[] { t.TitleKey, t.MeaningKey }));
        known.UnionWith(AssistantObstacles.All.Values.SelectMany(o => o.Rules));
        string[] prefixes =
        {
            AssistantQuestion.TitlePrefix, AssistantQuestion.AnswerPrefix, AssistantQuestion.ActionPrefix,
            AssistantTerm.TitlePrefix, AssistantTerm.MeaningPrefix, AssistantObstacles.RulePrefix
        };

        Texts("tr").Keys.Where(k => prefixes.Any(p => k.StartsWith(p, StringComparison.Ordinal)) && !known.Contains(k)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("/Grants/MyApplications", AssistantConcept.Application)]
    [InlineData("/grants/detail", AssistantConcept.Grant)]
    [InlineData("/Expenses/Capture", AssistantConcept.Receipt)]
    [InlineData("/Expenses", AssistantConcept.Expense)]
    [InlineData("/ExpensesReport", null)]
    [InlineData("/", null)]
    [InlineData(null, null)]
    public void Sayfanin_konusu_en_uzun_yoldan_bulunur(string? page, AssistantConcept? expected)
        => (AssistantTopic.OfPage(page)?.Concept).ShouldBe(expected);

    private static readonly string[] RecordKinds =
    {
        AssistantRecordRef.Project, AssistantRecordRef.Task, AssistantRecordRef.Invoice, AssistantRecordRef.Grant
    };

    private static Dictionary<string, string> Texts(string language)
    {
        var path = Path.Combine(WebSourceFiles.RepoRoot(), "src", "Apya.Platform.Domain.Shared", "Localization", "Platform", language + ".json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("texts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "");
    }

    /// <summary>Düğmesi olmayan cevabın (Url yok) düğme metni de olmaz.</summary>
    private static string[] TextKeys(AssistantQuestion question) => question.Url == null
        ? new[] { question.TitleKey, question.AnswerKey }
        : new[] { question.TitleKey, question.AnswerKey, question.ActionKey };
}
