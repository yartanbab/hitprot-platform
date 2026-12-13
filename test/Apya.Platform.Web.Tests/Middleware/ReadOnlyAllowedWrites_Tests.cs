using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Apya.Platform.Web;
using Apya.Platform.Web.Middleware;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Xunit;

namespace Apya.Platform.Middleware;

/// <summary>
/// İzinli yazma listesi SÖZLEŞMESİ. Bir uç yeniden adlandırılınca liste sessizce ölür: salt
/// okunur hesapta o işlem 403 döner ve hiçbir test düşmez. Bu testler her girdinin gerçek bir
/// uca karşılık geldiğini ölçer.
/// </summary>
public class ReadOnlyAllowedWrites_Tests
{
    private static readonly Assembly ApplicationAssembly = typeof(PlatformApplicationModule).Assembly;

    private static string Pascal(string kebab)
        => string.Concat(kebab.Split('-').Select(p => char.ToUpperInvariant(p[0]) + p[1..]));

    private static string PagesRoot()
        => Path.Combine(
            Directory.GetCurrentDirectory(), "..", "..", "..", "..", "..",
            "src", "Apya.Platform.Web", "Pages");

    [Fact]
    public void Her_servis_girdisi_gercek_bir_AppServicee_karsilik_gelir()
    {
        var names = ApplicationAssembly.GetTypes().Select(t => t.Name).ToHashSet();

        var missing = ReadOnlyAllowedWrites.AppServices
            .Where(s => !names.Contains(Pascal(s) + "AppService"))
            .ToList();

        missing.ShouldBeEmpty("Karşılığı olmayan servis: " + string.Join(", ", missing));
    }

    [Fact]
    public void Her_eylem_girdisi_gercek_bir_metoda_karsilik_gelir()
    {
        foreach (var action in ReadOnlyAllowedWrites.Actions)
        {
            // "/api/app/document/prepare-download" → DocumentAppService.PrepareDownloadAsync
            var parts = action.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var type = ApplicationAssembly.GetTypes().SingleOrDefault(t => t.Name == Pascal(parts[2]) + "AppService");

            type.ShouldNotBeNull(action);
            type!.GetMethods().ShouldContain(m => m.Name == Pascal(parts[3]) + "Async", action);
        }
    }

    [Fact]
    public void Sayfa_onekleri_gercek_klasorlere_karsilik_gelir()
    {
        foreach (var folder in new[] { "Account", "Grants", "CompanyProfile", "Subscription" })
        {
            Directory.Exists(Path.Combine(PagesRoot(), folder)).ShouldBeTrue(folder);
        }

        File.Exists(Path.Combine(PagesRoot(), "CompanyProfile", "DataImport.cshtml")).ShouldBeTrue();
    }

    [Fact]
    public void Denetleyici_uclari_gercek_POST_eylemlerine_karsilik_gelir()
    {
        var posts = typeof(PlatformWebModule).Assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t =>
            {
                var route = t.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;
                return t.GetMethods()
                    .SelectMany(m => m.GetCustomAttributes<HttpPostAttribute>())
                    .Select(a => "/" + route + "/" + a.Template);
            })
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var endpoint in new[] { "/consent/ack", "/release-notes/mark-seen", "/product-tour/mark-seen" })
        {
            posts.ShouldContain(endpoint);
        }
    }

    [Theory]
    [InlineData("/api/app/grant-interest/express", true)]
    [InlineData("/api/app/firm-data", true)]
    [InlineData("/api/app/assistant/ask", true)]
    [InlineData("/api/app/firm-data-extraction/extract", false)]
    [InlineData("/CompanyProfile/Data", true)]
    [InlineData("/CompanyProfile/DataImport", false)]
    [InlineData("/api/app/document/prepare-download", true)]
    [InlineData("/api/app/document", false)]
    [InlineData("/api/app/task", false)]
    [InlineData("/Tasks/CreateModal", false)]
    [InlineData("/notification-hub/negotiate", true)]
    [InlineData("/api/ai-task-generator/create-tasks", false)]
    public void Ucretsiz_zemin_acik_ucretli_alan_kapali(string path, bool allowed)
    {
        ReadOnlyAllowedWrites.IsAllowed(path).ShouldBe(allowed);
    }
}
