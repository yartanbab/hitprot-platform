using System.IO;
using System.Linq;
using Shouldly;
using Xunit;

namespace Apya.Platform.Notifications;

/// <summary>
/// N-01 · Anlık bildirim kanalı her sayfada: SignalR istemcisi global demette zilden ve AI
/// istemcisinden ÖNCE; kopukken zil sayacı yedek tazelemeyle güncel; sunucu yayını commit'ten sonra.
/// </summary>
public class NotificationLiveChannel_Tests
{
    private static string Src(params string[] parts) =>
        File.ReadAllText(Path.Combine(new[] { WebSourceFiles.RepoRoot(), "src", "Apya.Platform.Web" }.Concat(parts).ToArray()));

    [Fact]
    public void SignalR_istemcisi_global_demette_tuketicilerden_once()
    {
        var module = Src("PlatformWebModule.cs");
        var signalr = module.IndexOf("\"/libs/signalr/signalr.min.js\"");
        signalr.ShouldBeGreaterThan(0);
        signalr.ShouldBeLessThan(module.IndexOf("\"/Pages/Notifications/notification-bell.js\""));
        signalr.ShouldBeLessThan(module.IndexOf("\"/js/ai-hub-client.js\""));

        Src("Pages", "Grants", "Wizard.cshtml").ShouldNotContain("signalr.min.js", customMessage: "global demet zaten yüklüyor");
    }

    [Fact]
    public void Zil_kopukken_yedek_tazelemeyle_guncel_kalir()
    {
        var bell = Src("wwwroot", "Pages", "Notifications", "notification-bell.js");
        bell.ShouldContain("if (!live && document.visibilityState === 'visible') { refreshBadge(); }");
        bell.ShouldContain("document.addEventListener('visibilitychange'");
        bell.ShouldNotContain("l('Connection:Lost'), l('Connection:ErrorTitle'), { sticky: true }", customMessage: "geçici kopma her sayfada kalıcı uyarı üretmesin");
    }

    /// <summary>QA 10-22 · Betik global demette; giriş sayfasında oturumsuz başlayıp 401 üretmez.</summary>
    [Fact]
    public void Zil_oturum_yokken_baslamaz()
    {
        var bell = Src("wwwroot", "Pages", "Notifications", "notification-bell.js");
        bell.ShouldContain("if (!(window.abp && abp.currentUser && abp.currentUser.isAuthenticated)) { return; }");
    }

    /// <summary>
    /// Anlık bildirim kartı (#1044 balonun yerini aldı) gövdeyi gösterir, kullanıcı metni
    /// <c>.text()</c> ile kaçışlanır, tıklayınca kayda gider.
    /// </summary>
    [Fact]
    public void Kart_govdeyi_kacislanmis_gosterir_ve_kayda_goturur()
    {
        var bell = Src("wwwroot", "Pages", "Notifications", "notification-bell.js");
        bell.ShouldContain("$('<span class=\"apya-ncard-body\"></span>').text(body)");
        bell.ShouldContain("if (dto.deepLinkUrl) { window.location.href = dto.deepLinkUrl; }");
    }

    [Fact]
    public void Sunucu_yayini_committen_sonra_ve_hata_yutularak()
    {
        var handler = Src("Notifications", "SignalRNotificationEventHandler.cs");
        handler.ShouldContain("uow.OnCompleted(() => SafeSendAsync(send));");
        handler.ShouldContain("catch (Exception ex)");
    }
}
