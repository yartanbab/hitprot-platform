using System;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Hibe profili editörünün YÜKLEME sözleşmesi (ADM-11 ile aynı kök). Editör /Grants'taki katlanır
/// panelden Kurumsal Veriler'in başına taşındı (_GrantProfileEditor + GrantProfile.js); akışla ilgili
/// kurallar /Grants'ta (Tenant.js) kaldı.
///
/// <para>Kayıt ucu (UpdateMyProfileAsync) profili ve etiketleri TAM değiştirir; boş liste "hepsini
/// kaldır" demektir (sunucu tarafı <c>FirmProfileTags_Tests</c>'te kilitli). Eskiden form, profil
/// okunmadan da açık ve kaydedilebilirdi: akış ya da profil okuması düşünce boş form kaydedilip
/// profil ve tüm etiketler siliniyordu. Tenant.js $(fn), bootstrap.Modal ve ABP proxy'leri
/// kullandığı için vitest'te koşulamıyor; sözleşme kaynaktan kilitlenir.</para>
/// </summary>
public class GrantFirmProfileEditorScript_Tests
{
    private static string ReadSource(params string[] relative)
    {
        // Test, Web.Tests'in bin klasöründen koşar; kaynaklar depodan okunur.
        var root = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "..");
        var path = Path.Combine(root, Path.Combine(relative));

        File.Exists(path).ShouldBeTrue($"Kaynak bulunamadı: {Path.GetFullPath(path)}");
        // Çalışma ağacı CRLF (autocrlf); eşleşmeler LF üzerinden yapılır.
        return File.ReadAllText(path).Replace("\r\n", "\n");
    }

    private static string Script() =>
        ReadSource("src", "Apya.Platform.Web", "Pages", "CompanyProfile", "GrantProfile.js");

    private static string Markup() =>
        ReadSource("src", "Apya.Platform.Web", "Pages", "CompanyProfile", "_GrantProfileEditor.cshtml");

    private static string FeedScript() =>
        ReadSource("src", "Apya.Platform.Web", "Pages", "Grants", "Tenant.js");

    /// <summary>4 boşluk girintili fonksiyon bildiriminin gövdesi (kapanan '    }' satırına kadar).</summary>
    private static string Body(string source, string declaration)
    {
        var from = source.IndexOf(declaration, StringComparison.Ordinal);
        from.ShouldBeGreaterThanOrEqualTo(0, $"'{declaration}' bulunamadı.");
        var to = source.IndexOf("\n    }\n", from, StringComparison.Ordinal);
        to.ShouldBeGreaterThan(from, $"'{declaration}' gövdesinin sonu bulunamadı.");
        return source.Substring(from, to - from);
    }

    private static void ShouldAppearInOrder(string text, params string[] parts)
    {
        var at = 0;
        foreach (var part in parts)
        {
            var next = text.IndexOf(part, at, StringComparison.Ordinal);
            next.ShouldBeGreaterThanOrEqualTo(0, $"'{part}' beklenen sırada bulunamadı.");
            at = next + part.Length;
        }
    }

    private static int Count(string text, string part) =>
        Regex.Matches(text, Regex.Escape(part)).Count;

    /// <summary>
    /// JS hiç çalışmasa da profil alanları kapalı: form markup'ta kilitli basılır. Tekrar dene
    /// kutusu fieldset'in DIŞINDA — içeride olsaydı kendi düğmesi de kilitlenirdi. Profilin kendi
    /// Kaydet'i yok (12-06): sayfanın tek Kaydet'i önce profili kaydeder.
    /// </summary>
    [Fact]
    public void Profil_formu_markupta_kilitli_basilir()
    {
        var markup = Markup();

        ShouldAppearInOrder(markup,
            "id=\"hibe-profili\" data-dirty-ignore",
            "<div id=\"ProfileLoadState\"></div>",
            "<fieldset id=\"ProfileForm\" class=\"d-flex flex-column gap-3\" disabled>",
            "id=\"ProfileOrgType\"",
            "class=\"apya-tag-input\" data-kind=\"2\"",
            "</fieldset>");
        markup.ShouldNotContain("SaveProfileBtn");
        // Alanların adı yok: sayfanın POST'una karışmaz, profil yalnız kendi API'siyle kaydolur.
        Regex.IsMatch(markup, "<(input|select|textarea)[^>]*\\sname=").ShouldBeFalse();
        Count(markup, "<fieldset id=\"ProfileForm\"").ShouldBe(1);
    }

    /// <summary>
    /// Proje deneyimi iki türde de ortak: tür gruplarından (data-org-group) ÖNCEKİ ortak satırda
    /// durur, şirket seçiliyken gizlenmez.
    /// </summary>
    [Fact]
    public void Proje_deneyimi_tur_gruplarinin_disinda_ortak_satirda()
    {
        var markup = Markup();

        Count(markup, "id=\"ProfileExperience\"").ShouldBe(1);
        ShouldAppearInOrder(markup,
            "id=\"ProfileOrgType\"",
            "id=\"ProfileExperience\"",
            "data-org-group=\"company\"");
    }

    /// <summary>
    /// Kilit istek BAŞINDA konur (kayıt sonrası yeniden yükleme sürerken girilen değer geç yanıtla
    /// ezilmesin), yalnız son isteğin başarılı profil okuması değerler yazıldıktan SONRA açar.
    /// Akış düşse de profil okunur; iki aşamanın da hata dalı Tekrar dene basar.
    /// </summary>
    [Fact]
    public void Profil_formu_yalniz_son_basarili_profil_okumasindan_sonra_acilir()
    {
        var script = Script();
        // Kilit, yazma izni olan kullanıcıda açılır; salt-okur kullanıcıda profil okunur ama
        // alanlar kapalı kalır (#653).
        const string unlock = "$('#ProfileForm').prop('disabled', !canWrite)";

        // Eski zincir: hata dalı yok, yanıt bekçisiz boyanıyordu.
        script.ShouldNotContain("}).then(paintProfile);");
        script.ShouldNotContain("return profileSvc.getMyProfile();");

        Count(script, unlock).ShouldBe(1, "form kilidini yalnız profil okuması açmalı");

        var load = Body(script, "function load()");
        ShouldAppearInOrder(load,
            "nextLoad()",
            "$('#ProfileForm').prop('disabled', true)",
            "Promise.resolve(profileSvc.getMyProfile({ abpHandleError: false }))",
            "if (!isLatest())",
            "paintProfile(p)",
            unlock,
            "}, function (err) {",
            "if (!isLatest())",
            "profile = null;",
            "js-grants-load-retry");
        Count(load, "if (!isLatest())").ShouldBe(2, "profil okumasının başarı ve hata dalları bayat yanıtı yutmalı");

        // Yükleniyor kutusu yalnız profil henüz boyanmamışken: kayıt sonrası yeniden yükleme açık
        // editörü büyük blokla aşağı itmez; kilit yine her yüklemede konur.
        ShouldAppearInOrder(load, "if (!profile) {", "apya.loadState.loadingHtml(");

        script.ShouldContain("var nextLoad = apya.latest();");
        script.ShouldContain(".on('click', '.js-grants-load-retry'");
    }

    /// <summary>
    /// Profil okuması akışı BEKLEMEZ: iki istek aynı anda başlar, form kilidini ve Kaydet'i yalnız
    /// profil okuması açar. Eskiden profil akıştan SONRA okunuyordu; canlıda open-calls 15 sn'de
    /// düşerken my-profile 2,6 sn'de gelmişti ve editör akış boyunca "yükleniyor" kilidinde kaldı.
    /// Akış sözü zincirlenmez ve döndürülmez: load()'un sözünü bekleyen Kaydet de akışı beklemez.
    /// </summary>
    [Fact]
    public void Profil_okumasi_akisi_beklemez()
    {
        var load = Body(Script(), "function load()");

        load.ShouldNotContain("loadFeed().then(");
        load.ShouldNotContain("Promise.all");
        Count(load, "loadFeed(").ShouldBe(1);
        ShouldAppearInOrder(load,
            "        loadFeed();\n",
            "        return Promise.resolve(profileSvc.getMyProfile({ abpHandleError: false })).then(function (p) {");
    }

    /// <summary>
    /// "N çağrı daha ölçülebilir" sayısı akıştan gelir. Akış gelmeden ya da düşünce boş dizi
    /// "0 çağrı" diye okunuyordu (canlı: gerçek değer 1 iken open-calls 500'de "0 çağrı"). Sayı
    /// yalnız son akış okuması başarıyla gelince basılır; bayrak her okumanın başında düşer, böylece
    /// kayıt sonrası yeni profil eski akışın sayısıyla eşlenmez. Hata dalı cümleyi yeniden boyayıp
    /// boşaltır. Eksiksiz profilin cümlesi akışa bağlı değil.
    /// </summary>
    [Fact]
    public void Kazanc_cumlesi_akis_gelmeden_ya_da_dusunce_sayi_basmaz()
    {
        var script = Script();
        script.ShouldContain("var feedLoaded = false;");
        Count(script, "feedLoaded = true;").ShouldBe(1, "sayıyı yalnız akışın başarı dalı açmalı");

        var gain = Body(script, "function paintGain()");
        ShouldAppearInOrder(gain,
            "if (!profile) { return; }",
            "profile.missingFieldCount === 0",
            "'Grants:Feed:Profile:Full')",
            ": feedLoaded ? l('Grants:Feed:Profile:Gain', conditional) : ''");
        Count(gain, "l('Grants:Feed:Profile:Gain'").ShouldBe(1);

        var feed = Body(script, "function loadFeed()");
        ShouldAppearInOrder(feed,
            "nextFeed()",
            "feedLoaded = false;",
            "recoSvc.getOpenCalls({ abpHandleError: false })",
            "if (!isLatest())",
            "feedLoaded = true;",
            "paintGain();",
            "}, function () {",
            "if (!isLatest())",
            "feed = [];",
            "paintGain();");
        // Sayı için okunan akış profil formuna dokunmaz: kaydedilmemiş girdi ezilmez.
        feed.ShouldNotContain("#ProfileForm");
        feed.ShouldNotContain("paintProfile");
    }

    /// <summary>
    /// /Grants akışının Tekrar dene'si yalnız akışı yeniden yükler, kendi biletiyle; profil
    /// editörü artık o sayfada yok, akış ona hiç dokunmaz.
    /// </summary>
    [Fact]
    public void Akisin_Tekrar_denesi_profil_formuna_dokunmaz()
    {
        var script = FeedScript();

        var feed = Body(script, "function loadFeed()");
        ShouldAppearInOrder(feed,
            "nextFeed()",
            "Promise.resolve(recoSvc.getOpenCalls({ abpHandleError: false }))",
            "}, function (err) {",
            "js-grants-feed-retry");
        Count(feed, "if (!isLatest())").ShouldBe(2);
        // Editör taşındı: /Grants'ta profil formu ve onun yükleme kutusu artık yok.
        script.ShouldNotContain("#ProfileForm");
        script.ShouldNotContain("#ProfileLoadState");
        script.ShouldNotContain("js-grants-load-retry");

        script.ShouldContain("var nextFeed = apya.latest();");
        script.ShouldContain(
            "$('#FeedGrid').on('click', '.js-grants-feed-retry', function () {\n" +
            "        $(this).prop('disabled', true);\n" +
            "        loadFeed();\n" +
            "    });");
    }

    /// <summary>Akış yüklenemediyse sekme değişimi hata kutusunu "uygun çağrı yok" ile ezmez.</summary>
    [Fact]
    public void Akis_hatasi_sekme_degisiminde_ezilmez()
    {
        var script = FeedScript();

        Body(script, "function paintFeed()").ShouldContain("if (feedFailed) { return; }");
        Body(script, "function loadFeed()").ShouldContain("feedFailed = true;");
    }

    /// <summary>
    /// Yükleme ve hata kutularının başlıkları tr/en kaynaklarından gelir. Gövde ve düğme zaten
    /// apya.loadState'te Common:FetchError / Common:Retry'dan geliyordu; gömülü Türkçe başlık
    /// İngilizce kiracıya Türkçe başlıklı, İngilizce gövdeli karışık kutu basıyordu.
    /// Faz 4 (karar 2): yükleme istekleri <c>{ abpHandleError: false }</c> taşır — ABP penceresi
    /// açılmaz, nedeni kutunun açıklaması söyler (hata nesnesi errorHtml'e verilir).
    /// </summary>
    [Fact]
    public void Yukleme_ve_hata_kutusu_basliklari_yerellestirilir()
    {
        var script = Script();
        var keys = new[] { "Grants:Feed:Profile:Loading", "Grants:Feed:Profile:LoadFailed", "Grants:Feed:LoadFailed" };

        script.ShouldNotContain("'Kurum profili yükleniyor…'");
        script.ShouldNotContain("'Kurum profili yüklenemedi.'");
        script.ShouldNotContain("'Hibe çağrıları yüklenemedi.'");

        var load = Body(script, "function load()");
        load.ShouldContain("apya.loadState.loadingHtml(l('Grants:Feed:Profile:Loading'))");
        load.ShouldContain("apya.loadState.errorHtml(l('Grants:Feed:Profile:LoadFailed'), 'js-grants-load-retry', err)");
        Body(FeedScript(), "function loadFeed()")
            .ShouldContain("apya.loadState.errorHtml(l('Grants:Feed:LoadFailed'), 'js-grants-feed-retry', err)");

        foreach (var culture in new[] { "tr", "en" })
        {
            using var json = JsonDocument.Parse(ReadSource(
                "src", "Apya.Platform.Domain.Shared", "Localization", "Platform", culture + ".json"));
            var texts = json.RootElement.GetProperty("texts");
            foreach (var key in keys)
            {
                texts.TryGetProperty(key, out var value)
                    .ShouldBeTrue($"{key} anahtarı {culture}.json'da yok; ekranda ham anahtar görünür.");
                value.GetString().ShouldNotBeNullOrWhiteSpace();
            }
        }
    }

    /// <summary>
    /// Profil kendi API'siyle kaydolur; kaydedilmemiş değişikliği sessizce kaybolmasın diye kendi
    /// korumasındadır (12-06). Etiket ve tematik alan düğme olduğundan alan taraması onları görmez; koruma
    /// kayda gidecek profilin anlık görüntüsüne bakar. Sunucudan boyamada temizlenir.
    /// </summary>
    [Fact]
    public void Kaydedilmemis_profil_degisikligi_korunur()
    {
        var script = Script();

        script.ShouldContain("apya.dirtyGuard.watch($editor[0], {");
        script.ShouldContain("snapshot: function () { return JSON.stringify(collectProfile()); }");
        ShouldAppearInOrder(Body(script, "function load()"), "paintProfile(p);", "guard.reset();");
    }

    /// <summary>
    /// Sayfanın TEK Kaydet'i (12-06): profil kirliyse gönderim durdurulur, profil ÖNCE kaydedilir, başarıda
    /// koruma temizlenip form gönderilir. Profil kaydı düşerse form GÖNDERİLMEZ (yalnız düğmeler açılır).
    /// Ertelenmiş gönderimde düğmenin adı gitmediği için "hibelere dön" gizli alanla taşınır; formun kendi
    /// koruması allowUnload ile serbest bırakılır. "Hâlâ güncel" (formaction) araya alınmaz.
    /// Yazma izni olmayanın profili kaydedilmeye çalışılmaz; kurumsal veri izni yoksa form gönderilmez.
    /// </summary>
    [Fact]
    public void Tek_Kaydet_once_profili_sonra_formu_kaydeder()
    {
        var script = Script();

        script.ShouldNotContain("SaveProfileBtn");
        script.ShouldContain("var formEditable = $form.attr('data-firm-data-editable') === 'true';");

        var from = script.IndexOf("$form.on('submit', function (e) {", StringComparison.Ordinal);
        from.ShouldBeGreaterThan(0);
        var handler = script.Substring(from, script.IndexOf("\n    });\n", from, StringComparison.Ordinal) - from);

        ShouldAppearInOrder(handler,
            "if (submitter && submitter.hasAttribute('formaction')) { return; }",
            "var profileDirty = canWrite && guard.isDirty();",
            "if (!profileDirty && formEditable) { return; }",
            "e.preventDefault();",
            "profileSvc.updateMyProfile(collectProfile()).then(function () {",
            "guard.reset();",
            "if (formEditable) {",
            "name=\"ReturnToGrants\" value=\"true\"",
            "apya.dirtyGuard.allowUnload();",
            "$form[0].submit();",
            "}, function () { $buttons.prop('disabled', false); });");
        Count(handler, "$form[0].submit()").ShouldBe(1, "form yalnız profil kaydı başarılıysa gönderilir");
    }

    /// <summary>"Konsorsiyum ortağı" evet/hayır sorusudur; kaynak ekranının "Etkin / pasif" metni gösteriliyordu.</summary>
    [Fact]
    public void Konsorsiyum_ortagi_evet_hayir_sorar()
    {
        var markup = Markup();

        markup.ShouldNotContain("Grants:Sources:Active");
        markup.ShouldNotContain("Grants:Sources:Chip:Passive");
        ShouldAppearInOrder(markup,
            "id=\"ProfileConsortium\"",
            "<option value=\"true\">@L[\"FirmData:Yes\"]</option>",
            "<option value=\"false\">@L[\"FirmData:No\"]</option>");
    }
}
