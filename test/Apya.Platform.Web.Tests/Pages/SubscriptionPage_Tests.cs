using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Notifications;
using Apya.Platform.Web.Menus;
using HtmlAgilityPack;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// /Subscription — kiracının "Paketim" ekranı.
///
/// <para>Web testleri HOST bağlamında koşar; buradaki ölçüm bu yüzden iki şeye bakar:
/// sayfanın host'ta patlamadan açılması ve host'a paket yerine bilgi notu göstermesi.
/// Kiracı gözüyle içerik doğrulaması app service testlerindedir
/// (<c>MySubscription_Tests</c>).</para>
/// </summary>
public class SubscriptionPage_Tests : PlatformWebTestBase
{
    [Fact]
    public async Task Paketim_ekrani_host_baglaminda_paket_yerine_bilgi_notu_gosterir()
    {
        // Razor Türkçe harfleri HTML varlığı olarak basar ("hesab&#x131;nda") — karşılaştırmadan
        // önce çöz, yoksa doğru metin bulunamamış gibi görünür.
        var html = HtmlEntity.DeEntitize(await GetResponseAsStringAsync("/Subscription"));

        // Host'un paketi yoktur; geri sayım/kota basmak yanlış bilgi olurdu.
        html.ShouldContain("Platform yönetim hesabında paket");
    }

    /// <summary>
    /// Süre bildirimlerinin gideceği yer bu sayfadır. Şablon boşalırsa bildirim
    /// tıklanamaz hâle döner ve kullanıcı "yenileyin" denip nereye gideceğini bilemez —
    /// özelliğin ilk hâlindeki eksik tam da buydu.
    /// </summary>
    [Fact]
    public void Sure_bildirimleri_Paketim_ekranina_baglanir()
    {
        NotificationTypeRegistry.Get(NotificationType.SubscriptionExpiring)
            .DeepLinkTemplate.ShouldBe("/Subscription");

        NotificationTypeRegistry.Get(NotificationType.SubscriptionDowngraded)
            .DeepLinkTemplate.ShouldBe("/Subscription");
    }

    /// <summary>
    /// Katalog kaydı ile sayfanın adresi ayrışırsa Ayarlar'daki bağlantı 404'e gider.
    /// Kayıt ayrıca kiracıya özeldir: host'ta basılmamalı.
    /// </summary>
    [Fact]
    public void Paketim_baglantisi_katalogda_kiraciya_ozel_tanimlidir()
    {
        var link = PlatformAdminLinks.All.Single(x => x.Name == "Apya.Admin.Subscription");

        link.Url.ShouldBe("/Subscription");
        link.TenantOnly.ShouldBeTrue();
    }

    /// <summary>
    /// "Kilitli özellikler" keşif öğesi HOST'ta basılmamalı: host'un paketi yoktur ve
    /// tüm yetenekleri açıktır, öğe orada anlamsız bir yükseltme çağrısı olurdu.
    /// <para>Web testleri host bağlamında koştuğu için ölçülebilen taraf budur; kiracıda
    /// basılma şartı (kapalı yetenek + Paketim izni) çözümleyicinin kendi kodundadır.</para>
    /// </summary>
    [Fact]
    public async Task Kilitli_ozellikler_ogesi_host_menusunde_yer_almaz()
    {
        var html = await GetResponseAsStringAsync("/Settings");

        html.ShouldNotContain(PlatformNavigationResolver.LockedFeaturesItemName);
    }

    /// <summary>
    /// Öğe menü düzeni ayarında ADIYLA saklanıyor; ad alt çizgi içeremez (LeptonX
    /// `MenuItem_Apya_...` basıyor ve kabuk `_` → `.` çevirisiyle adı geri okuyor).
    /// </summary>
    [Fact]
    public void Kilitli_ozellikler_ogesinin_adi_menu_duzeniyle_uyumludur()
    {
        PlatformNavigationResolver.LockedFeaturesItemName.ShouldNotContain("_");
        PlatformNavigationResolver.LockedFeaturesItemName.ShouldStartWith("Apya.");
    }

    /// <summary>
    /// Salt okunur şeridi host'ta basılmaz; açıklama sayfası host'ta da patlamadan açılır
    /// (form yönlendirmesinin hedefi).
    /// </summary>
    [Fact]
    public async Task Salt_okunur_seridi_hostta_yok_aciklama_sayfasi_acilir()
    {
        var page = await GetResponseAsStringAsync("/Subscription");
        page.ShouldNotContain("apya-readonly-bar");

        var explanation = HtmlEntity.DeEntitize(await GetResponseAsStringAsync("/Subscription/ReadOnly"));
        explanation.ShouldContain("Hesabınız açık");
    }
}
