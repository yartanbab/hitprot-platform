using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Menus;
using HtmlAgilityPack;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// /Grants/TrainingData — öneri modeli verisi (Faz 6b). Host özeti görür ve iki dosyayı indirir; bağlantı
/// host'a özel izne bağlıdır. İşleyici adları "Export…" ile başlar: indirme katmanı ekranı kilitlemez (#983).
/// </summary>
public class GrantTrainingDataPage_Tests : PlatformWebTestBase
{
    [Fact]
    public void Baglanti_hibe_grubunda_ve_host_iznine_bagli()
    {
        var link = PlatformAdminLinks.All.Single(x => x.Name == "Apya.Admin.GrantTrainingData");

        link.Url.ShouldBe("/Grants/TrainingData");
        link.Group.ShouldBe(PlatformAdminLinks.Grants);
        link.PermissionName.ShouldBe(PlatformPermissions.Grants.ExportTrainingData);
    }

    [Fact]
    public async Task Host_ozeti_gorur_ve_veri_ile_sozlugu_indirir()
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(await GetResponseAsStringAsync("/Grants/TrainingData"));

        doc.DocumentNode.SelectSingleNode("//*[@data-training-summary]").ShouldNotBeNull();
        HtmlEntity.DeEntitize(doc.DocumentNode.SelectSingleNode("//*[@data-training-summary]").InnerText).ShouldContain("İzin veren kurum");
        doc.DocumentNode.SelectSingleNode("//a[@data-training-export]").GetAttributeValue("href", "")
            .ShouldContain("handler=ExportJsonl");

        var jsonl = await GetResponseAsync("/Grants/TrainingData?handler=ExportJsonl");
        jsonl.Content.Headers.ContentType!.MediaType.ShouldBe("application/x-ndjson");
        jsonl.Content.Headers.ContentDisposition!.FileName!.ShouldContain(".jsonl");

        var dictionary = await GetResponseAsync("/Grants/TrainingData?handler=ExportDictionary");
        dictionary.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        JsonNode.Parse(await dictionary.Content.ReadAsStringAsync())!["fields"]!.AsArray().Count.ShouldBeGreaterThan(0);
    }
}
