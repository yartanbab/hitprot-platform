using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// İlgi talebi yüzeyleri: kiracı "İlgileniyorum" der, host kutusu karar verir.
///
/// <para>Kilitlenen sözleşme: kiracı detayında BAŞVURU AÇAN düğme kalmadı. Düğme geri
/// gelirse başvuru host'un kararı olmadan doğar ve kutu boş kalır.</para>
/// </summary>
public class GrantInterestsPage_Tests : PlatformWebTestBase
{
    /// <summary>
    /// Tur 22 · İlgi Talepleri listesi Talepler › Yanıt bekleyen'e taşındı. Eski adres eski
    /// bildirimlerde ve yer imlerinde duruyor; kırılmasın diye yönlendirir.
    /// </summary>
    [Fact]
    public async Task Eski_Ilgi_Talepleri_Adresi_Taleplere_Yonlendirir()
    {
        var response = await Client.GetAsync("/Grants/Interests");

        ((int)response.StatusCode).ShouldBe(302);
        response.Headers.Location!.ToString().ShouldContain("/Grants/Requests");
    }

    /// <summary>18a · Talep inceleme ekranı: fikir, iç not, karar + devret, firma kartı, ortak önerisi.</summary>
    [Fact]
    public async Task Ilgi_Inceleme_Sayfasi_Render_Oluyor()
    {
        var html = await GetResponseAsStringAsync("/Grants/InterestReview?id=6f2f3a1e-0000-4000-8000-00000000ab01");

        html.ShouldContain("apya-irv-layout");
        // Tur 19 · formun 2-9. soru cevapları fikir kartında listelenir.
        html.ShouldContain("IdeaAnswers");
        html.ShouldContain("ConsultantNote");
        html.ShouldContain("Firmaya gitmez");
        html.ShouldContain("AssignSelect");
        html.ShouldContain("PartnerSection");
        html.ShouldContain("RejectModal");
        // 18e · Ön görüşme kartı ve başka saat penceresi.
        html.ShouldContain("MeetingSection");
        html.ShouldContain("MeetingOtherModal");
        html.ShouldContain("Görüşmeyi onayla");
        System.Text.RegularExpressions.Regex.IsMatch(html, @"InterestReview[^""]*\.js")
            .ShouldBeTrue("sayfa demeti InterestReview.js içermeli");
    }

    [Fact]
    public async Task Ilgi_Inceleme_Id_Verilmezse_Kutuya_Doner()
    {
        var response = await Client.GetAsync("/Grants/InterestReview");

        ((int)response.StatusCode).ShouldBe(302);
        response.Headers.Location!.ToString().ShouldContain("/Grants/Requests");
    }

    [Fact]
    public async Task Kiraci_Detayinda_Basvuru_Acan_Dugme_Yok()
    {
        var html = await GetResponseAsStringAsync("/Grants/Detail?id=6f2f3a1e-0000-4000-8000-00000000ab01");

        html.ShouldContain("InterestBtn");
        html.ShouldContain("InterestModal");
        html.ShouldNotContain("ApplyBtn", Case.Sensitive);
    }

    /// <summary>
    /// Tur 14: "İlgileniyorum" önce ne olacağını anlatan onay adımını, sonra proje fikrini
    /// açar; gönderilince sayfada "İlginiz iletildi" şeridi ve geri çekme düğmesi durur.
    /// </summary>
    [Fact]
    public async Task Kiraci_Detayi_Onay_Adimi_Ve_Ilgi_Seridini_Tasiyor()
    {
        var html = await GetResponseAsStringAsync("/Grants/Detail?id=6f2f3a1e-0000-4000-8000-00000000ab01");

        html.ShouldContain("data-pane=\"confirm\"");
        html.ShouldContain("data-pane=\"form\"");
        html.ShouldContain("Çağrıya ilginiz kaydedilecek");
        html.ShouldContain("InterestPartnerBlock");
        html.ShouldContain("InterestState");
        html.ShouldContain("InterestWithdrawBtn");
        html.ShouldContain("İlgimi geri çek");
        // Eski tek adımlı not modalı geri gelmemeli.
        html.ShouldNotContain("Talebi gönder");
    }

    /// <summary>
    /// Tur 19: proje fikri formu APYA bilgi formunun dokuz sorusunu taşır; ilk ikisi zorunlu,
    /// her sorunun altında örnek ipucu var.
    /// </summary>
    [Fact]
    public async Task Kiraci_Detayi_Proje_Fikri_Formu_Dokuz_Soruyu_Tasiyor()
    {
        var html = await GetResponseAsStringAsync("/Grants/Detail?id=6f2f3a1e-0000-4000-8000-00000000ab01");

        foreach (var id in new[]
                 {
                     "InterestNote", "InterestProblem", "InterestAudience", "InterestActivities",
                     "InterestDuration", "InterestSupport", "InterestExperience", "InterestTeam",
                     "InterestStakeholders"
                 })
        {
            html.ShouldContain("id=\"" + id + "\"");
        }

        html.ShouldContain("Projenin hedef kitlesi kimler?");
        html.ShouldContain("apya-interest-hint");
        // Zorunlu olan yalnız ilk iki soru: iki required textarea.
        System.Text.RegularExpressions.Regex.Matches(html, @"<textarea[^>]*\brequired\b").Count.ShouldBe(2);
    }

    [Fact]
    public async Task Hibe_Dosyalarim_Listeyi_Ve_Havuzdaki_Fikirleri_Tasir()
    {
        var html = await GetResponseAsStringAsync("/Grants/MyApplications");

        // İlgi talepleri ayrı bölüm değil, listenin "İlgi" satırlarıdır; çağrısız fikir altta kalır.
        html.ShouldContain("GrantFileList");
        html.ShouldContain("IdeaRows");
        html.ShouldContain("href=\"/Grants/Idea\"");
        html.ShouldNotContain("href=\"/Grants/Journey\"");
    }
}
