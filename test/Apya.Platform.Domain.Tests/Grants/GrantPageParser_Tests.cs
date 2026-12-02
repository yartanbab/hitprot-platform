using System;
using System.Linq;
using Shouldly;
using Xunit;
using Apya.Platform.Grants;

namespace Apya.Platform.Tests.Domain.Grants;

/// <summary>
/// Kaynak sayfası yapay zekâsız ayrıştırılır: modele yalnız buradan geçen yeni başlıklar gider,
/// liste özeti değişmediyse hiç istek atılmaz.
/// </summary>
public class GrantPageParser_Tests
{
    private static readonly Uri Base = new("https://kurum.gov.tr/duyurular/");

    private const string ListHtml = """
        <html><head><script>var x = "<a href='/gizli'>Script içindeki bağlantı başlığı</a>";</script></head>
        <body>
          <nav><a href="/hakkimizda">Hakkımızda ve iletişim bilgileri</a></nav>
          <header class="site"><a href="/">Ana sayfa</a></header>
          <form id="aspnetForm">
            <article><header><h2><a href="cagri-2027-1">2027 Yılı 1. Dönem Ar-Ge Destek Çağrısı Açıldı</a></h2></header></article>
            <a href="https://kurum.gov.tr/duyurular/cagri-2027-1#detay">2027 Yılı 1. Dönem Ar-Ge Destek Çağrısı Açıldı</a>
            <a href="/sonuc">2026 &amp; 2. Dönem Sonuçları Açıklandı</a>
            <a href="/devam">Devamı</a>
            <a href="/kart" title="Kadın Girişimci Hibe Programı Başvuruları"><img src="k.png"></a>
            <a href="mailto:bilgi@kurum.gov.tr">bilgi@kurum.gov.tr adresine yazın</a>
          </form>
          <footer><a href="/kvkk">Kişisel verilerin korunması aydınlatma metni</a></footer>
        </body></html>
        """;

    [Fact]
    public void Duyuru_baglantilari_ayiklanir_gezinme_ve_kisa_metin_atilir()
    {
        var links = GrantPageParser.ExtractLinks(ListHtml, Base);

        links.Select(l => l.Url).ShouldBe(new[]
        {
            "https://kurum.gov.tr/duyurular/cagri-2027-1",
            "https://kurum.gov.tr/sonuc",
            "https://kurum.gov.tr/kart"
        });
        links[0].Title.ShouldBe("2027 Yılı 1. Dönem Ar-Ge Destek Çağrısı Açıldı");
        links[1].Title.ShouldBe("2026 & 2. Dönem Sonuçları Açıklandı", "HTML varlıkları çözülür");
        links[2].Title.ShouldBe("Kadın Girişimci Hibe Programı Başvuruları", "görsel kartta başlık title özniteliğinden");
    }

    [Fact]
    public void Ozet_siradan_bagimsizdir_ve_baslik_degisince_degisir()
    {
        var a = new GrantPageLink("https://k.gov.tr/1", "Birinci duyuru başlığı");
        var b = new GrantPageLink("https://k.gov.tr/2", "İkinci duyuru başlığı");

        GrantPageParser.Fingerprint([a, b]).ShouldBe(GrantPageParser.Fingerprint([b, a]));
        GrantPageParser.Fingerprint([a, b]).ShouldNotBe(GrantPageParser.Fingerprint([a, b with { Title = "Güncellendi" }]));
        GrantPageParser.Fingerprint([a]).Length.ShouldBe(64);
    }

    [Fact]
    public void Detay_duz_metne_cevrilir_ve_kisaltilir()
    {
        const string html = "<body><nav>Menü</nav><h1>Çağrı</h1><p>Son başvuru:&nbsp;<b>15.01.2027</b></p><style>p{}</style><ul><li>Bir</li><li>İki</li></ul></body>";

        var text = GrantPageParser.ToPlainText(html, 1000);

        text.ShouldNotContain("Menü");
        text.ShouldNotContain("p{}");
        text.ShouldContain("Son başvuru: 15.01.2027");
        text.Split('\n').ShouldContain("Bir");
        GrantPageParser.ToPlainText(html, 5).Length.ShouldBe(5);
    }
}
