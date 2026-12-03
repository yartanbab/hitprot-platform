using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Kiracı Yönetimi → İşlemler → "Seçenekler (Features)" penceresi açılır.
///
/// <para>Betik pencereyi <c>TenantManagement/Tenants/FeatureManagementModal</c> adresinden
/// istiyordu; o klasörde böyle bir sayfa yok, menü 2026-03-24'ten beri "Kaynak bulunamadı"
/// (404) veriyordu. Pencere ABP'nin FeatureManagement modülündedir.</para>
/// </summary>
public class TenantFeaturesModal_Tests : PlatformWebTestBase
{
    private static readonly Regex FeaturesModal = new(
        @"manageFeaturesModal\s*=\s*new\s+abp\.ModalManager\(\s*abp\.appPath\s*\+\s*'(?<path>[^']+)'",
        RegexOptions.Compiled);

    [Fact]
    public async Task Ozellikler_penceresinin_adresi_gercek_bir_sayfaya_gider()
    {
        var script = File.ReadAllText(Path.Combine(
            WebSourceFiles.RepoRoot(), "src", "Apya.Platform.Web", "Pages", "TenantManagement", "Tenants", "Index.js"));

        var match = FeaturesModal.Match(script);
        match.Success.ShouldBeTrue("Tenants/Index.js'te manageFeaturesModal tanımı bulunamadı — tarama bozuldu");
        var path = match.Groups["path"].Value;
        path.ShouldBe("FeatureManagement/FeatureManagementModal");

        // ABP ModalManager pencereyi AJAX ile ister.
        var request = new HttpRequestMessage(HttpMethod.Get,
            $"/{path}?providerName=T&providerKey={Guid.NewGuid()}");
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");

        var response = await Client.SendAsync(request);

        response.StatusCode.ShouldNotBe(HttpStatusCode.NotFound);
    }
}
