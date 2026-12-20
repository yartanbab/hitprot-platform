using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Apya.Platform.DataTransfers;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Geçmiş verisi ekranı: aday kutuya dolar, onaylanan program künyede özet ve öneriyle görünür.</summary>
public class GrantHistoryPage_Tests : PlatformWebTestBase
{
    internal static string Dataset(string name) => $$"""
        { "meta": { "üretim_tarihi": "2026-12-19" },
          "programlar": [ { "fon_veren": "Fon Veren", "program": "{{name}}", "durum": "aktif", "uygun": ["dernek"],
            "ortaklık_şartı": "Evet", "ortaklık_notu": "En az iki kuruluş", "para_birimi": "TRY", "eş_finansman": "10", "süre_ay": "12",
            "diğer_parametreler": [], "kaynaklar": ["https://kaynak.example/a"],
            "özet": { "kanıt_düzeyi": "A – tam liste", "tek_tür_kuralı": false, "kısmi_tür": false },
            "çağrılar": [ { "dönem": "2025", "toplama_dahil": true, "dağılım": { "dernek": 30, "vakıf": 10 }, "tutar": {}, "kaynaklar": [] } ] } ] }
        """;

    [Fact]
    public async Task Eslenen_program_kunyede_ozet_ve_oneriyle_gorunur()
    {
        var name = "Kırsal Miras Desteği " + Guid.NewGuid().ToString("N")[..6];
        var history = GetRequiredService<IGrantHistoryAppService>();
        await history.ImportAsync(new ImportGrantHistoryInput { FileName = "veri.json", Json = Dataset(name) });
        var grantId = (await GetRequiredService<IGrantAppService>().CreateAsync(new CreateUpdateGrantDto
        {
            Name = name, Issuer = "Fon Veren", Description = "Aciklama", MinMatchScore = 0
        })).Id;

        var page = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync("/Grants/History"));
        var row = page.SelectSingleNode($"//tr[@data-grant='{grantId}']")!;
        row.GetAttributeValue("data-state", "").ShouldBe("Bekliyor");
        var label = row.SelectSingleNode(".//input")!.GetAttributeValue("value", "");
        label.ShouldContain("40");
        page.SelectNodes("//datalist/option")!.Count(o => o.GetAttributeValue("value", "") == label).ShouldBe(1);
        AssertLocalized(page);

        var before = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync($"/Grants/Program?id={grantId}"));
        before.SelectSingleNode("//*[@id='GrantProgramHistory']//a[@href='/Grants/History']").ShouldNotBeNull();

        await history.LinkAsync(grantId, (await history.GetBoardAsync()).Programs.Single(p => p.Name == name).Id);
        var program = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync($"/Grants/Program?id={grantId}"));
        program.SelectNodes("//*[@data-suggestion]")!.Count.ShouldBe(4, "destek oranı, süre, ortaklık, kurum türü");
        HtmlAgilityPack.HtmlEntity.DeEntitize(program.SelectSingleNode("//*[@id='GrantProgramHistory']")!.InnerText).ShouldContain("%75");
        AssertLocalized(program);
    }

    [Fact]
    public async Task Yuklenen_dosya_islem_gecmisine_basarili_yazilir()
    {
        var fileName = Guid.NewGuid().ToString("N")[..8] + ".json";
        using var content = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(Dataset("Yüklenen " + fileName))), "file", fileName },
            { new StringContent(await GrantProgramFile_Tests.TokenAsync(Client)), "__RequestVerificationToken" }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Grants/History?handler=Import") { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var response = await Client.SendAsync(request);

        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
        var run = (await GetRequiredService<IRepository<DataTransferRun, Guid>>().GetListAsync(r => r.FileName == fileName)).ShouldHaveSingleItem();
        run.Succeeded.ShouldBeTrue();
        run.TotalRows.ShouldBe(1);
    }

    private static void AssertLocalized(HtmlAgilityPack.HtmlNode node)
    {
        var text = node.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!.InnerText;
        text.ShouldNotContain("Grants:");
        text.ShouldNotContain("{0}");
    }
}

/// <summary>"Künyeyi yönet" izni olmayan danışman geçmişi okur; aktarma ve eşleme düğmelerini görmez. Servis izni: GrantCatalogPermissionContract_Tests.</summary>
public class GrantHistoryPageReadOnly_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Grants.ManageCatalog);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Izinsiz_danisman_yalniz_okur()
    {
        var page = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync("/Grants/History"));
        var content = page.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;

        content.SelectNodes(".//form").ShouldBeNull();
        content.SelectNodes(".//button").ShouldBeNull();
    }
}
