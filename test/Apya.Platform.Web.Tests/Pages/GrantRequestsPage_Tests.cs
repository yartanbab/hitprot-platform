using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Tur 22 · hibe menüsü sadeleşti ve Talepler ekranı kuruldu. Test host'u host bağlamında ve
/// AddAlwaysAllowAuthorization ile koşar: host menüsü ve host ekranları ölçülür.
/// </summary>
public class GrantRequestsPage_Tests : PlatformWebTestBase
{
    [Fact]
    public async Task Talepler_Sayfasi_Iki_Sekme_Ve_Suzgeclerle_Render_Oluyor()
    {
        var html = await GetResponseAsStringAsync("/Grants/Requests");

        html.ShouldContain("Yanıt bekleyen");
        // 🔴 OPS-03: ikinci sekme Fikir Havuzu. "Yürüyen başvuru" sekmesi Başvurular menü
        // öğesine çıktı; Talepler artık yalnız cevap bekleyen işi taşıyor.
        html.ShouldContain("Fikir Havuzu");
        html.ShouldContain("href=\"/Grants/Ideas\"");
        // "Yürüyen başvuru" sekmesi kalktı. Ölçüt olarak o sekmenin SAYAÇ KANCASI aranıyor:
        // serbest metin Shouldly'nin harf duyarsız karşılaştırmasında sayfa açıklamasıyla
        // yanlış eşleşiyor — kanca yalnız sekme şeridinde geçiyor.
        html.ShouldNotContain("data-request-count=\"running\"");
        html.ShouldContain("ConsultantFilter");
        html.ShouldContain("CallFilter");
        html.ShouldContain("StateFilter");
        html.ShouldContain("DueStrip");
        html.ShouldContain("RequestRows");
        Regex.IsMatch(html, @"Requests[^""]*\.js").ShouldBeTrue("sayfa demeti Requests.js içermeli");
        // Yanıt bekleyen ekranında pano/liste düğmesi yok: o görünüm yürüyen başvurunun.
        html.ShouldNotContain("apya-req-views");
    }

    /// <summary>
    /// K21 · Pano menüden kalktı: Başvurular listeyi açar, listede panoya bağlantı ve aşamayı elle
    /// ilerleten düğme yoktur. Pano adresiyle açılırsa listeye dönüş yolu taşır.
    /// </summary>
    [Fact]
    public async Task Basvurular_Listeyi_Acar_Panoya_Baglanti_Yok()
    {
        var list = await GetResponseAsStringAsync("/Grants/Applications");

        Regex.IsMatch(list, "href=\"/Grants/Applications\"[^>]*id=\"MenuItem_Apya_Grants_Applications\"|id=\"MenuItem_Apya_Grants_Applications\"[^>]*href=\"/Grants/Applications\"")
            .ShouldBeTrue("menü öğesi listeye gitmeli");
        list.ShouldNotContain("/Grants/Pipeline");
        list.ShouldNotContain("apya-req-views");
        list.ShouldNotContain("apya-req-tabs");

        var board = await GetResponseAsStringAsync("/Grants/Pipeline");
        board.ShouldContain("apya-req-views");
        board.ShouldContain("href=\"/Grants/Applications\"");
    }

    /// <summary>
    /// 🔴 OPS-03: Fikir Havuzu Talepler'in sekmesi oldu — şeridi ve sayaç kancasını taşımalı.
    /// </summary>
    [Fact]
    public async Task Fikir_Havuzu_Talepler_Sekmesini_Tasir()
    {
        var html = await GetResponseAsStringAsync("/Grants/Ideas");

        html.ShouldContain("apya-req-tabs");
        html.ShouldContain("href=\"/Grants/Requests\"");
        html.ShouldContain("Yanıt bekleyen");
        html.ShouldContain("data-request-count=\"ideas\"");
        Regex.IsMatch(html, @"RequestTabs[^""]*\.js").ShouldBeTrue("sekme sayaçları için RequestTabs.js yüklenmeli");
    }

    /// <summary>
    /// Host menüsü farklı nesne başına bir öğe: Bugün · Çağrılar · Talepler · Başvurular · Raporlar
    /// (🔴 OPS-03, onaylı 5+3 mimarisi). Fikir Havuzu Talepler'in sekmesine indi; Başvurular
    /// tersine üst seviyeye çıktı — ayrı nesne ve en yüksek kullanımlı yüzey.
    /// Aşamalar sekmeye, şablonlar Ayarlar'a indi; eski öğeler kenar çubuğunda basılmaz.
    /// LeptonX öğe kimliğini "MenuItem_" + ad (nokta → alt çizgi) olarak basar.
    /// </summary>
    [Fact]
    public async Task Host_Hibe_Menusu_Sadelesti()
    {
        var html = await GetResponseAsStringAsync("/Grants/Requests");

        html.ShouldContain("MenuItem_Apya_Grants_Today");
        html.ShouldContain("MenuItem_Apya_Grants_Calls");
        html.ShouldContain("MenuItem_Apya_Grants_Requests");
        html.ShouldContain("MenuItem_Apya_Grants_Applications");
        html.ShouldContain("MenuItem_Apya_Grants_Reports");

        // Kaynaklar Çağrılar'ın sekmesi oldu (21a/22).
        html.ShouldNotContain("MenuItem_Apya_Grants_Sources");
        // Fikir Havuzu sekmeye indi: menüde kendi öğesi yok.
        html.ShouldNotContain("MenuItem_Apya_Grants_Ideas");
        html.ShouldNotContain("MenuItem_Apya_Grants_Pipeline");
        html.ShouldNotContain("MenuItem_Apya_Grants_Interests");
        html.ShouldNotContain("MenuItem_Apya_Grants_Leads");
        html.ShouldNotContain("MenuItem_Apya_Grants_Funnel");
        html.ShouldNotContain("MenuItem_Apya_Grants_StageTemplates");
        html.ShouldNotContain("MenuItem_Apya_Grants_NotificationTemplates");
    }

    [Fact]
    public async Task Ayarlar_Hibe_Grubu_Sablon_Ekranlarini_Tasir()
    {
        var html = await GetResponseAsStringAsync("/Settings");

        html.ShouldContain("apya-settings-group");
        html.ShouldContain("href=\"/Grants/StageTemplates\"");
        html.ShouldContain("href=\"/Grants/NotificationTemplates\"");
    }

    [Fact]
    public void Varsayilan_Igne_Menude_Karsiligi_Olan_Adi_Tasir()
    {
        Apya.Platform.Settings.PlatformSettingDefaults.ShellPins.ShouldContain("Apya.Grants.Requests");
        Apya.Platform.Settings.PlatformSettingDefaults.ShellPins.ShouldNotContain("Apya.Grants.Applications");
    }
}
