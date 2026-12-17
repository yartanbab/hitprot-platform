using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Apya.Platform.Features;
using Apya.Platform.RegistrationRequests;
using Apya.Platform.Tenants;
using HtmlAgilityPack;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Kayıt talebi akışının SAYFA sözleşmesi: giriş ekranı adayı doğru kapıya
/// yönlendirir, oturumsuz sihirbaz render olur, panel kaydı gösterir ve
/// değerlendirme kararı yazılır.
///
/// <para>Test host'u <c>AddAlwaysAllowAuthorization</c> kullanır: panel izin kapısı
/// burada ölçülmez (gerçek kapı <c>[Authorize]</c> ile konur ve izin tohumu
/// DbMigrator tarafından verilir). Buradaki iddialar YAPI hakkındadır — Razor,
/// DI ve tag-helper hataları bu suite'te yakalanır.</para>
/// </summary>
public class RegistrationRequestPages_Tests : PlatformWebTestBase
{
    /// <summary>
    /// Razor'un bastığı antiforgery jetonu. Jeton olmadan POST 400 döner ve
    /// test "kaydetmedi" diye YANLIŞ bir kusur raporlar.
    /// </summary>
    private static string AntiforgeryToken(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var input = doc.DocumentNode.SelectSingleNode("//input[@name='__RequestVerificationToken']");
        input.ShouldNotBeNull("Sayfada antiforgery jetonu yok — POST kurulamaz.");

        return input.GetAttributeValue("value", "");
    }

    private async Task<Guid> CreateRegistrationRequestAsync(
        string fullName,
        string company,
        SalesPlan plan = SalesPlan.Standard)
    {
        var id = Guid.NewGuid();

        // Web test tabanında WithUnitOfWorkAsync yok — UoW elle açılır.
        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var repository = GetRequiredService<IRepository<RegistrationRequest, Guid>>();

            var request = new RegistrationRequest(
                id,
                fullName,
                "Yönetim Kurulu Başkanı",
                "aday@ornek.com",
                "05551112233",
                company,
                CompanyType.Association,
                "1234567890",
                "Merkez Mah. Atatürk Cad. No:1, Küçükçekmece / İstanbul",
                plan);

            request.SetOptionalDetails(
                "Halkalı",
                "info@ornek.com",
                RegistrationRequestCompanySize.From11To50,
                "Mehmet Kaya",
                "05559998877",
                "Hibe takibi için bakıyoruz.");

            await repository.InsertAsync(request, autoSave: true);

            await uow.CompleteAsync();
        }

        return id;
    }

    /// <summary>
    /// Self-servis kayıt kapatıldı: giriş ekranı artık ABP'nin kayıt sayfasına DEĞİL
    /// kayıt talebine götürmeli. Bağlantının geri sızması sessiz bir gerileme olurdu.
    /// </summary>
    [Fact]
    public async Task Giris_ekrani_kayit_yerine_kayit_talebine_yonlendirir()
    {
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Account/Login"));

        html.ShouldContain("/Account/RegistrationRequest");
        html.ShouldContain("Kayıt talebi oluşturun");
        html.ShouldNotContain("/Account/Register");
    }

    [Fact]
    public async Task Sihirbaz_oturumsuz_render_olur()
    {
        var html = await GetResponseAsStringAsync("/Account/RegistrationRequest");

        // 1. adım: paket seçimi
        html.ShouldContain("name=\"Input.RequestedPlan\"");

        // 2. adım: kurum kimliği — protokolün istediği alanlar
        html.ShouldContain("name=\"Input.CompanyName\"");
        html.ShouldContain("name=\"Input.CompanyType\"");
        html.ShouldContain("name=\"Input.TaxNumber\"");
        html.ShouldContain("name=\"Input.Address\"");

        // 3. adım: yetkili
        html.ShouldContain("name=\"Input.FullName\"");
        html.ShouldContain("name=\"Input.AuthorizedTitle\"");
        html.ShouldContain("name=\"Input.Email\"");
        html.ShouldContain("name=\"Input.Phone\"");

        // 4. adım: KVKK onayı
        html.ShouldContain("name=\"AcceptKvkk\"");

        // Demo talebi döneminin proje soruları KALDIRILDI; geri sızmamalı.
        html.ShouldNotContain("Input.TargetAudience");
        html.ShouldNotContain("Input.ProblemStatement");
        html.ShouldNotContain("Input.BudgetRange");

        // Bal küpü render EDİLMELİ ama ekran dışına atılmış olmalı.
        html.ShouldContain("apya-auth__hp");
        html.ShouldContain("id=\"Website\"");

        // Antiforgery olmadan POST reddedilirdi; token basıldığından emin ol.
        html.ShouldContain("__RequestVerificationToken");
    }

    /// <summary>
    /// Sihirbaz iskeleti JS'e bağlı. Panellerin ve adım göstergesinin kancaları
    /// markup'ta yoksa script hiçbir şey yapmaz ve form sessizce tek sayfaya döner —
    /// görünüşte çalıştığı için gözden kaçar.
    /// </summary>
    [Fact]
    public async Task Sihirbaz_adim_kancalarini_basar()
    {
        var html = await GetResponseAsStringAsync("/Account/RegistrationRequest");

        html.ShouldContain("data-wizard-form");
        html.ShouldContain("data-wizard-panel=\"1\"");
        html.ShouldContain("data-wizard-panel=\"2\"");
        html.ShouldContain("data-wizard-panel=\"3\"");
        html.ShouldContain("data-wizard-panel=\"4\"");
        html.ShouldContain("data-wizard-next");
        html.ShouldContain("data-wizard-back");
        html.ShouldContain("data-wizard-submit");

        // Yol DÜZ metinle aranmaz: ABP demetleme betiğin adresine sürüm/minify eki
        // ekliyor. Repodaki diğer sayfa testleri de bu yüzden regex kullanıyor.
        System.Text.RegularExpressions.Regex.IsMatch(html, @"RegistrationRequest[^""]*\.js")
            .ShouldBeTrue("Sihirbaz betiği sayfaya bağlanmamış — adımlar çalışmaz.");
    }

    /// <summary>
    /// Yalnız satıştaki iki paket kart olarak görünmeli; Ortak Paket satıştan kalktı.
    /// </summary>
    [Fact]
    public async Task Yalniz_satistaki_paketler_secenek_olarak_basilir()
    {
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Account/RegistrationRequest"));

        html.ShouldContain("Standart Paket");
        html.ShouldContain("Kurumsal Paket");
        html.ShouldNotContain("Ortak Paket");

        html.ShouldContain("value=\"Standard\"");
        html.ShouldContain("value=\"Corporate\"");
        html.ShouldNotContain("value=\"Joint\"");
    }

    /// <summary>
    /// Bedel kartta GÖSTERİLMEZ (yalnız sözleşmede); proje sayısı paketin
    /// <c>/PackageManagement</c>'taki üst sınırından okunur, host değiştirince kart da değişir.
    /// </summary>
    [Fact]
    public async Task Paket_kartlari_bedel_gostermez_proje_sayisini_paketten_okur()
    {
        var packages = GetRequiredService<IPackageAppService>();
        var settings = await packages.GetSubscriptionSettingsAsync();
        settings.StandardPlanPrice = 24000m;
        settings.CorporatePlanPrice = 48000m;
        await packages.UpdateSubscriptionSettingsAsync(settings);

        await packages.GetListAsync(); // varsayılan paketleri tohumlar
        await packages.UpdateFeaturesAsync(new UpdatePackageFeaturesDto
        {
            Code = PackageCode.Standard,
            Features = new Dictionary<string, string> { [PlatformFeatures.MaxProjects] = "1" }
        });
        await packages.UpdateFeaturesAsync(new UpdatePackageFeaturesDto
        {
            Code = PackageCode.Premium,
            Features = new Dictionary<string, string> { [PlatformFeatures.MaxProjects] = "3" }
        });

        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Account/RegistrationRequest"));

        html.ShouldContain("1 kurum · 2 kullanıcı · 1 proje", Case.Sensitive);
        html.ShouldContain("1 kurum · 10 kullanıcı · 3 proje", Case.Sensitive);
        html.ShouldNotContain("24.000");
        html.ShouldNotContain("48.000");
        html.ShouldNotContain("TL + KDV");
    }

    [Fact]
    public async Task Panel_talebi_ve_degerlendirme_alanlarini_gosterir()
    {
        var id = await CreateRegistrationRequestAsync("Zeynep Demir", "Ege Kalkınma Vakfı", SalesPlan.Corporate);

        // Razor, @-ifadelerinden gelen Türkçe harfleri sayısal varlığa çevirir
        // ("ı" → "&#x131;"), .cshtml'e düz yazılan metni ise çevirmez. Model'den
        // gelen değeri ham HTML'de aramak bu yüzden YANLIŞ negatif verir.
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Admin/RegistrationRequests"));

        html.ShouldContain("Zeynep Demir");
        html.ShouldContain("Ege Kalkınma Vakfı");

        // Kurum kimliği panelde görünmeli — onay kararı buna bakılarak veriliyor.
        html.ShouldContain("1234567890");
        html.ShouldContain("Kurumsal Paket");

        // Değerlendirme yüzeyi: durum, paket, bedel, iç not.
        html.ShouldContain($"id=\"status-{id}\"");
        html.ShouldContain($"id=\"plan-{id}\"");
        html.ShouldContain($"id=\"amount-{id}\"");
        html.ShouldContain($"id=\"note-{id}\"");
        html.ShouldContain("İncelemede");

        // Detay satırı çöken bölümle açılıyor.
        html.ShouldContain($"registration-detail-{id}");
    }

    /// <summary>
    /// Panelden "Kaydet" gerçekten yazıyor mu?
    ///
    /// <para>Bu yol demo talebi panelinde bir kez sessizce kırılmıştı: satırdaki durum
    /// seçicisi <c>name="status"</c> iken form, süzgeci korumak için ayrıca
    /// <c>Status</c> gizli alanını taşıyordu. Model bağlama alan adlarında
    /// büyük/küçük harfe DUYARSIZ olduğu için iki değer tek parametreye düşüyor ve
    /// bağlama İLKİNİ alıyordu — gizli alan formda seçiciden önce geldiği için satır,
    /// seçilen duruma değil SÜZGECİN durumuna geçiyordu. Seçici bu yüzden
    /// <c>newStatus</c>; bu test çakışmanın geri gelmesini engelliyor.</para>
    /// </summary>
    [Fact]
    public async Task Panelden_karar_ve_not_kaydedilir()
    {
        var id = await CreateRegistrationRequestAsync("Kayit Testi", "Kayit Kurumu");

        var listHtml = await GetResponseAsStringAsync("/Admin/RegistrationRequests");
        var token = AntiforgeryToken(listHtml);

        // ALAN SIRASI ÖNEMLİ — gerçek formdaki sırayla aynı olmalı: süzgeci koruyan
        // gizli alanlar ÖNCE, satırın seçicisi SONRA gelir. Süzgeç bilerek DOLU:
        // hatanın çıktığı durum "listeyi süz, sonra bir satırı kaydet".
        var response = await Client.PostAsync(
            "/Admin/RegistrationRequests?handler=Update",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["Status"] = nameof(RegistrationRequestStatus.New),
                ["Filter"] = string.Empty,
                ["PageIndex"] = "1",
                ["newStatus"] = nameof(RegistrationRequestStatus.Approved),
                ["approvedPlan"] = nameof(SalesPlan.Corporate),
                // 🔴 __Invariant ŞART: onsuz tr-TR bağlaması noktayı BİNLİK ayracı
                // sayar ve 24000.50 → 2400050 olur. Gerçek form da bu gizli alanı
                // basıyor; testte atlanırsa çalışan alan bozuk sanılır.
                ["offeredAmount"] = "24000.50",
                ["__Invariant"] = "offeredAmount",
                ["adminNote"] = "Onaylandı, protokol gönderilecek.",
                ["__RequestVerificationToken"] = token
            }));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var repository = GetRequiredService<IRepository<RegistrationRequest, Guid>>();
            var saved = await repository.GetAsync(id);

            saved.Status.ShouldBe(RegistrationRequestStatus.Approved);
            saved.ApprovedPlan.ShouldBe(SalesPlan.Corporate);
            saved.OfferedAmount.ShouldBe(24000.50m);
            saved.AdminNote.ShouldBe("Onaylandı, protokol gönderilecek.");

            await uow.CompleteAsync();
        }
    }

    /// <summary>
    /// K-03 · "Onayla ve davet gönder" kararı kaydeder ve daveti aynı adımda üretir: talep "protokol
    /// bekliyor" durumuna geçer. Eskiden önce durum "Onaylandı" seçilip kaydediliyor, sonra ayrı formdan
    /// davet üretiliyordu; ikinci adım unutulunca aday bekliyordu.
    /// </summary>
    [Fact]
    public async Task Onayla_ve_davet_gonder_karari_ve_daveti_tek_adimda_yazar()
    {
        var id = await CreateRegistrationRequestAsync("Tek Adim Testi", "Tek Adim Kurumu");

        var listHtml = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Admin/RegistrationRequests"));
        listHtml.ShouldContain("Onayla ve davet gönder");
        var token = AntiforgeryToken(listHtml);

        var response = await Client.PostAsync(
            "/Admin/RegistrationRequests?handler=ApproveAndInvite",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["Status"] = string.Empty,
                ["Filter"] = string.Empty,
                ["PageIndex"] = "1",
                ["approvedPlan"] = nameof(SalesPlan.Standard),
                ["offeredAmount"] = "12000.25",
                ["__Invariant"] = "offeredAmount",
                ["adminNote"] = "Tek adımda onay.",
                ["__RequestVerificationToken"] = token
            }));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var saved = await GetRequiredService<IRepository<RegistrationRequest, Guid>>().GetAsync(id);

            saved.Status.ShouldBe(RegistrationRequestStatus.AwaitingProtocol);
            saved.ApprovedPlan.ShouldBe(SalesPlan.Standard);
            saved.OfferedAmount.ShouldBe(12000.25m);
            saved.AdminNote.ShouldBe("Tek adımda onay.");
            saved.InviteIssuedAt.ShouldNotBeNull();

            await uow.CompleteAsync();
        }
    }

    /// <summary>
    /// Panelde basılan bedel, HTML sayı alanının beklediği NOKTALI biçimde olmalı.
    /// Türkçe kültürle basılsaydı ("24.000,50") tarayıcı alanı boş gösterir ve
    /// kaydeden host bedeli sessizce siler.
    /// </summary>
    [Fact]
    public async Task Bedel_alani_noktali_basilir()
    {
        var id = await CreateRegistrationRequestAsync("Bedel Testi", "Bedel Kurumu");

        var listHtml = await GetResponseAsStringAsync("/Admin/RegistrationRequests");
        var token = AntiforgeryToken(listHtml);

        await Client.PostAsync(
            "/Admin/RegistrationRequests?handler=Update",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["id"] = id.ToString(),
                ["Status"] = string.Empty,
                ["Filter"] = string.Empty,
                ["PageIndex"] = "1",
                ["newStatus"] = nameof(RegistrationRequestStatus.Approved),
                ["offeredAmount"] = "18500.75",
                ["__Invariant"] = "offeredAmount",
                ["__RequestVerificationToken"] = token
            }));

        var html = await GetResponseAsStringAsync("/Admin/RegistrationRequests");

        html.ShouldContain("value=\"18500.75\"");
        html.ShouldContain("name=\"__Invariant\" value=\"offeredAmount\"");
        // Kültüre bağlı biçim sızarsa alan tarayıcıda boş görünür.
        html.ShouldNotContain("18.500,75");
    }

    [Fact]
    public async Task Panel_bos_susgecte_uyari_basar()
    {
        // Var olmayan bir metinle süzülünce tablo değil bilgilendirme çıkmalı.
        var html = await GetResponseAsStringAsync("/Admin/RegistrationRequests?Filter=zzz-eslesmeyen-kayit-zzz");

        html.ShouldContain("Bu süzgece uyan kayıt talebi yok.");
    }

    /// <summary>
    /// Talep alındı sayfası sürecin devamını anlatmalı: aday, hesabının hemen
    /// açılmadığını burada öğreniyor. Boş bir "teşekkürler" ekranı, protokol
    /// bağlantısını bekleyen adayı destek hattına yönlendirirdi.
    /// </summary>
    [Fact]
    public async Task Talep_alindi_sayfasi_sonraki_adimlari_anlatir()
    {
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Account/RegistrationRequestSent"));

        html.ShouldContain("Talebiniz Alındı");
        html.ShouldContain("protokol");
    }

    /// <summary>
    /// X-05 · Aday yönetici şifresini protokol sayfasında kendisi belirler, hesap onayla birlikte
    /// açılır. Sayfa "giriş bilgileriniz e-postayla iletilir" diyordu; böyle bir e-posta yok, aday
    /// gelmeyecek bir postayı bekliyordu.
    /// </summary>
    [Fact]
    public async Task Talep_alindi_sayfasi_giris_bilgisi_epostasi_vaat_etmez()
    {
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Account/RegistrationRequestSent"));

        html.ShouldNotContain("giriş bilgileriniz e-postayla");
        html.ShouldContain("şifrenizi siz belirlersiniz");
    }

    /// <summary>
    /// Hesap düzeninin kahraman sütunundaki yasal bağlantılar YENİ SEKMEDE açılmalı.
    /// Düzendeki her sayfada bir form var; aynı sekmede açılan "Aydınlatma Metni"
    /// kayıt talebi sihirbazında yarıda kalan bilgileri siliyordu (ACC-08).
    /// </summary>
    [Theory]
    [InlineData("/Account/RegistrationRequest")]
    [InlineData("/Account/Login")]
    public async Task Hesap_duzenindeki_yasal_baglantilar_yeni_sekmede_acilir(string url)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(await GetResponseAsStringAsync(url));

        // Bağlantılar adresleriyle seçilir (sayfadaki TÜM yasal bağlantılar: düzen +
        // varsa formun kendi KVKK bağlantısı) — hiçbiri aynı sekmede açılmamalı.
        var links = doc.DocumentNode.SelectNodes(
            "//a[contains(@href,'aydinlatma-metni') or contains(@href,'gizlilik-politikasi')]");

        links.ShouldNotBeNull("Hesap düzeninde yasal bağlantılar basılmadı.");

        var notice = 0;
        var privacy = 0;

        foreach (var link in links)
        {
            var href = link.GetAttributeValue("href", "");
            if (href.Contains("aydinlatma-metni")) { notice++; }
            if (href.Contains("gizlilik-politikasi")) { privacy++; }

            link.GetAttributeValue("target", "").ShouldBe("_blank", $"'{href}' aynı sekmede açılıyor");
            link.GetAttributeValue("rel", "").ShouldContain("noopener", customMessage: $"'{href}' rel=noopener taşımıyor");
        }

        notice.ShouldBeGreaterThan(0, "Aydınlatma Metni bağlantısı basılmadı.");
        privacy.ShouldBeGreaterThan(0, "Gizlilik Politikası bağlantısı basılmadı.");
    }

    /// <summary>
    /// Aynı e-postayla ikinci gönderim formda ALAN HATASI olarak dönmeli.
    /// <para>
    /// Ölçülen şey domain kuralı değil (o <c>DuplicateEmailAccount_Tests</c>'te);
    /// buradaki risk, kuralın fırlattığı <c>BusinessException</c>'ın sayfada
    /// yakalanmayıp oturumsuz adayın önüne hata ekranı çıkarmasıdır.
    /// </para>
    /// </summary>
    [Fact]
    public async Task Ayni_eposta_ile_ikinci_gonderim_alan_hatasiyla_doner()
    {
        var email = "mukerrer-" + Guid.NewGuid().ToString("N") + "@ornek.com";

        var first = await SubmitRegistrationFormAsync(email);
        first.StatusCode.ShouldBe(HttpStatusCode.Redirect);

        var second = await SubmitRegistrationFormAsync(email);

        // 302 DEĞİL: ikinci talep kaydedilmemeli. 500 de değil: mesaj formda çıkmalı.
        second.StatusCode.ShouldBe(HttpStatusCode.OK);

        var html = WebUtility.HtmlDecode(await second.Content.ReadAsStringAsync());
        html.ShouldContain("daha önce bir kayıt talebi alınmış");
    }

    /// <summary>Oturumsuz sihirbazı tek gönderimde doldurur (JS kapalı yolu).</summary>
    private async Task<HttpResponseMessage> SubmitRegistrationFormAsync(
        string email,
        string companyType = nameof(Tenants.CompanyType.Association),
        string? taxNumber = null)
    {
        var token = AntiforgeryToken(await GetResponseAsStringAsync("/Account/RegistrationRequest"));

        return await Client.PostAsync(
            "/Account/RegistrationRequest",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Input.RequestedPlan"] = nameof(SalesPlan.Standard),
                ["Input.CompanyName"] = "Mükerrer Form Derneği",
                ["Input.CompanyType"] = companyType,
                ["Input.TaxNumber"] = taxNumber ?? Random.Shared.NextInt64(1_000_000_000L, 9_999_999_999L).ToString(),
                ["Input.Address"] = "Merkez Mah. Atatürk Cad. No:1, İstanbul",
                ["Input.FullName"] = "Ayşe Yılmaz",
                ["Input.AuthorizedTitle"] = "Yönetim Kurulu Başkanı",
                ["Input.Email"] = email,
                ["Input.Phone"] = "05551112233",
                ["AcceptKvkk"] = "true",
                ["__RequestVerificationToken"] = token
            }));
    }

    /// <summary>
    /// K-03 · Şirketin yanlış yazılmış vergi numarası formda döner; derneğin kütük numarası (biçimi serbest) geçer.
    /// </summary>
    [Theory]
    [InlineData(nameof(CompanyType.Company), "1234567891", false)]
    [InlineData(nameof(CompanyType.Company), "1234567890", true)]
    [InlineData(nameof(CompanyType.Association), "34-123-456", true)]
    public async Task Sirketin_hatali_vergi_numarasi_formda_doner(string companyType, string taxNumber, bool accepted)
    {
        var response = await SubmitRegistrationFormAsync(
            "vergi-" + Guid.NewGuid().ToString("N") + "@ornek.com", companyType, taxNumber);

        response.StatusCode.ShouldBe(accepted ? HttpStatusCode.Redirect : HttpStatusCode.OK);
        if (!accepted)
        {
            WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync())
                .ShouldContain("Vergi numarası hatalı görünüyor");
        }
    }

    /// <summary>K-03 · Süresi dolan ve bitmek üzere olan davet listede görünür; erken davet uyarı vermez.</summary>
    [Theory]
    [InlineData(-1, "Davetin süresi doldu")]
    [InlineData(3, "Davetin bitmesine 3 gün")]
    [InlineData(20, null)]
    public async Task Davetin_kalan_suresi_listede_uyarilir(int daysLeft, string? expected)
    {
        var company = "Davet Kurumu " + Guid.NewGuid().ToString("N");
        var id = await CreateRegistrationRequestAsync("Davet Testi", company);
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var repository = GetRequiredService<IRepository<RegistrationRequest, Guid>>();
            var request = await repository.GetAsync(id);
            request.SetStatus(RegistrationRequestStatus.Approved);
            request.IssueInvite(new string('a', 64), DateTime.Now.AddDays(-10), DateTime.Now.AddDays(daysLeft));
            await repository.UpdateAsync(request, autoSave: true);
            await uow.CompleteAsync();
        }

        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync(
            "/Admin/RegistrationRequests?Filter=" + Uri.EscapeDataString(company)));

        html.ShouldContain(company);
        if (expected != null)
        {
            html.ShouldContain(expected);
        }
        else
        {
            html.ShouldNotContain("Davetin süresi doldu");
            html.ShouldNotContain("Davetin bitmesine");
        }
    }

    /// <summary>
    /// K-03 · Vergi numarası başka müşterideyse liste uyarır; yine de "Onayla ve davet gönder" denirse hata
    /// sayfası değil, nedeni yazan uyarı çıkar ve karar kaybolmaz.
    /// </summary>
    [Fact]
    public async Task Cakisan_vergi_numarasi_uyarilir_ve_davet_nedeniyle_durur()
    {
        var company = "Cakisan Kurum " + Guid.NewGuid().ToString("N");
        var id = await CreateRegistrationRequestAsync("Cakisma Testi", company);
        Guid profileId;
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var profile = new TenantProfile(Guid.NewGuid(), Guid.NewGuid(), CompanyType.Company, "1234567890", "info@ornek.com");
            profileId = profile.Id;
            await GetRequiredService<IRepository<TenantProfile, Guid>>().InsertAsync(profile, autoSave: true);
            await uow.CompleteAsync();
        }

        try
        {
            var url = "/Admin/RegistrationRequests?Filter=" + Uri.EscapeDataString(company);
            var listHtml = WebUtility.HtmlDecode(await GetResponseAsStringAsync(url));
            listHtml.ShouldContain("Vergi no başka müşteride");

            var response = await Client.PostAsync(
                "/Admin/RegistrationRequests?handler=ApproveAndInvite",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["id"] = id.ToString(),
                    ["adminNote"] = "Çakışma denemesi.",
                    ["__RequestVerificationToken"] = AntiforgeryToken(listHtml)
                }));

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
            var saved = await GetRequiredService<IRepository<RegistrationRequest, Guid>>().GetAsync(id);
            saved.Status.ShouldBe(RegistrationRequestStatus.Approved);
            saved.AdminNote.ShouldBe("Çakışma denemesi.");
            saved.InviteIssuedAt.ShouldBeNull();
        }
        finally
        {
            // Aynı numarayı kullanan diğer testlerin davetini engellemesin.
            using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
            await GetRequiredService<IRepository<TenantProfile, Guid>>().DeleteAsync(profileId, autoSave: true);
            await uow.CompleteAsync();
        }
    }
}
