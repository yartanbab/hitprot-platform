using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Tenants;
using HtmlAgilityPack;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// /CompanyProfile/Data — Kurumsal Veriler. Form katalogdaki tanımlardan çizilir; gönderim
/// tarayıcının yapacağı gibi (formdaki bütün alanlarla) sınanır.
/// </summary>
public class FirmDataPage_Tests : PlatformWebTestBase
{
    private static readonly Guid Cofinancing = FirmParameterCatalog.IdOf(26);
    private static readonly Guid Expertise = FirmParameterCatalog.IdOf(24); // uzun metin örneği (uzmanlık alanları)
    private static readonly Guid PublicDebt = FirmParameterCatalog.IdOf(34);

    [Fact]
    public async Task Host_baglaminda_bilgi_notu_gosterir()
    {
        var html = HtmlEntity.DeEntitize(await GetResponseAsStringAsync("/CompanyProfile/Data"));

        html.ShouldContain("Platform yönetim hesabının kurumsal verisi yoktur");
        html.ShouldNotContain("id=\"hibe-profili\"");
    }

    /// <summary>
    /// Üç bölüm, tek form, tek Kaydet (12-06 kararı). Hibe profili 1. bölümün ("Kurum kimliği") başında,
    /// formun İÇİNDE durur ama POST'a karışmaz: alanlarının adı yok, kendi API'siyle kaydolur (GrantProfile.js
    /// sayfanın Kaydet'inde önce onu gönderir). Formun koruması profili saymaz (data-dirty-ignore); profil kendi
    /// korumasındadır. Profil alanları okunana kadar kilitli; il listesi hibe klasöründeki parçadan çözülür.
    /// </summary>
    [Fact]
    public async Task Uc_bolum_tek_form_profil_ilk_bolumde_posta_karismaz()
    {
        await WithTenantClientAsync(await CreateTenantAsync(), async client =>
        {
            var doc = Load(await client.GetStringAsync("/CompanyProfile/Data"));

            var form = doc.DocumentNode.SelectSingleNode("//form[@id='firm-data-form']");
            form.ShouldNotBeNull();
            form.GetAttributeValue("data-dirty-guard", null).ShouldBe("");
            form.GetAttributeValue("data-firm-data-editable", null).ShouldBe("true");

            form.SelectNodes(".//section[@data-firm-section]").Select(s => s.GetAttributeValue("data-firm-section", ""))
                .ShouldBe(new[] { "Identity", "Goals", "Capacity" });
            doc.DocumentNode.SelectNodes("//*[@data-firm-param]").Count
                .ShouldBe(form.SelectNodes(".//*[@data-firm-param]").Count, "her soru bir bölümde");

            var profile = form.SelectSingleNode(".//section[@data-firm-section='Identity']//div[@id='hibe-profili']");
            profile.ShouldNotBeNull();
            profile.Attributes.Contains("data-dirty-ignore").ShouldBeTrue();
            profile.SelectNodes(".//*[@name]").ShouldBeNull("profil alanları sayfanın POST'una karışmamalı");
            profile.SelectSingleNode(".//fieldset[@id='ProfileForm']").GetAttributeValue("disabled", null).ShouldNotBeNull();
            profile.SelectNodes(".//datalist[@id='ApyaProvinceList']/option").ShouldNotBeEmpty();

            // Tek Kaydet: sayfada başka gönder düğmesi yok; Enter varsayılanı Kaydet olsun diye DOM'da ilk o.
            var bar = form.SelectSingleNode(".//*[@data-firm-data-savebar]");
            bar.SelectNodes(".//button[@type='submit']").Select(b => b.Attributes.Contains("data-firm-data-save-back"))
                .ShouldBe(new[] { false, true });
            doc.DocumentNode.SelectSingleNode("//*[@id='SaveProfileBtn' or @id='SaveProfileAndBackBtn']").ShouldBeNull();
        });
    }

    /// <summary>Her parametre grubu tam bir bölümde: yeni grup eklenip eşlenmezse soruları ekrandan düşerdi.</summary>
    [Fact]
    public void Her_grup_tam_bir_bolumde()
    {
        Apya.Platform.Web.Pages.CompanyProfile.DataModel.Sections.SelectMany(s => s.Groups)
            .ShouldBe(Enum.GetValues<FirmParameterGroup>(), ignoreOrder: true);
    }

    /// <summary>"Kaydet ve hibelere dön": kayıt başarılıysa güncel eşleşmeyle hibe listesi açılır.</summary>
    [Fact]
    public async Task Kaydet_ve_hibelere_don_hibe_listesine_yonlendirir()
    {
        await WithTenantClientAsync(await CreateTenantAsync(), async client =>
        {
            var form = ReadForm(await client.GetStringAsync("/CompanyProfile/Data"));
            form.Add(new KeyValuePair<string, string>("ReturnToGrants", "true"));

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));
            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            response.Headers.Location!.OriginalString.ShouldBe("/Grants");
        });
    }

    [Fact]
    public async Task Kurum_gozuyle_form_tanimlardan_cizilir()
    {
        await WithTenantClientAsync(await CreateTenantAsync(), async client =>
        {
            var doc = Load(await client.GetStringAsync("/CompanyProfile/Data"));

            var cofinancing = doc.DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']");
            cofinancing.ShouldNotBeNull();
            cofinancing.SelectSingleNode(".//input[@type='number']").ShouldNotBeNull();
            HtmlEntity.DeEntitize(cofinancing.InnerText).ShouldContain("Eş finansman kapasitesi");
            HtmlEntity.DeEntitize(cofinancing.InnerText).ShouldContain("Henüz girilmedi");

            // Evet/hayır onay kutusu değil: işaretsiz kutu "hayır" ile "bilmiyorum"u ayıramazdı.
            var debt = doc.DocumentNode.SelectSingleNode("//*[@data-firm-param='has_public_debt']");
            debt.SelectNodes(".//select/option").Select(o => o.GetAttributeValue("value", "?"))
                .ShouldBe(new[] { "", "true", "false" });

            doc.DocumentNode.SelectSingleNode("//*[@data-firm-param='annual_revenue']")
                .ShouldBeNull("sistem parametresi bu formda sorulmaz");
        });
    }

    /// <summary>
    /// Yardım üç katmandır: ⓘ kartı (nasıl doldurulur), kutu içi örnek ve "Örnek göster".
    /// Örnek hiçbir zaman değer olarak basılmaz: boş alan "bilinmiyor" kalmalı.
    /// </summary>
    [Fact]
    public async Task Alan_yardimi_kart_kutu_ici_ornek_ve_acilir_ornekle_basilir()
    {
        await WithTenantClientAsync(await CreateTenantAsync(), async client =>
        {
            var html = await client.GetStringAsync("/CompanyProfile/Data");
            var goals = Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='expertise_areas']");

            var card = goals.SelectSingleNode(".//*[@data-firm-param-guidance]");
            card.GetAttributeValue("data-bs-toggle", "").ShouldBe("popover");
            HtmlEntity.DeEntitize(card.GetAttributeValue("data-bs-title", "")).ShouldBe("Nasıl doldurulur");
            HtmlEntity.DeEntitize(card.GetAttributeValue("data-bs-content", "")).ShouldContain("kişi sayısıyla");
            goals.SelectSingleNode(".//label").SelectSingleNode(".//*[@data-firm-param-guidance]")
                .ShouldBeNull("etiketin içindeki tıklama kutuya odak verirdi");

            var textarea = goals.SelectSingleNode(".//textarea");
            HtmlEntity.DeEntitize(textarea.GetAttributeValue("placeholder", "")).ShouldBe("Örn. 3 makine mühendisi, 2 yazılım geliştirici");
            textarea.InnerText.Trim().ShouldBeEmpty("örnek değer olarak yazılmaz");

            var toggle = goals.SelectSingleNode(".//button[@data-firm-param-example-toggle]");
            toggle.GetAttributeValue("type", "").ShouldBe("button", "formu göndermesin");
            var example = goals.SelectSingleNode(".//*[@id='" + toggle.GetAttributeValue("aria-controls", "") + "']");
            HtmlEntity.DeEntitize(example.InnerText).ShouldContain("biri doktoralı");

            // Evet/hayır alanında kart var, örnek yok.
            var debt = Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='has_public_debt']");
            debt.SelectSingleNode(".//*[@data-firm-param-guidance]").ShouldNotBeNull();
            debt.SelectSingleNode(".//button[@data-firm-param-example-toggle]").ShouldBeNull();
        });
    }

    /// <summary>
    /// Kayıt listesi: satırlar sözlük bağlamasıyla (Items[k].Records[r][anahtar]) gelir. "+ Satır ekle"
    /// tarayıcıda yeni satıra ad verir; burada aynı adla eklenir. Şablonun alanları forma karışmaz.
    /// </summary>
    [Fact]
    public async Task Kayit_listesi_satir_satir_basilir_ve_formdan_kaydedilir()
    {
        var list = await GetRequiredService<IFirmParameterAdminAppService>().CreateAsync(new Grants.Dtos.SaveFirmParameterDefinitionDto
        {
            Code = "partner_list",
            Name = "Ortaklıklar",
            DataType = FirmParameterDataType.RecordList,
            Group = FirmParameterGroup.Ortaklik,
            Columns = new()
            {
                new() { Key = "organization", Label = "Kurum", Type = FirmParameterColumnType.Text, Required = true },
                new() { Key = "country", Label = "Ülke", Type = FirmParameterColumnType.Select, Options = { "Türkiye", "Almanya" } },
                new() { Key = "year", Label = "Yıl", Type = FirmParameterColumnType.Year }
            }
        });
        var tenantId = await CreateTenantAsync();

        await WithTenantClientAsync(tenantId, async client =>
        {
            var html = await client.GetStringAsync("/CompanyProfile/Data");
            var block = Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='partner_list']");
            block.SelectSingleNode(".//*[@data-firm-param-records]").ShouldNotBeNull();
            block.SelectSingleNode(".//*[@data-firm-param-record-add]").ShouldNotBeNull();
            block.SelectNodes(".//template//*[@name]").ShouldBeNull("şablonun alanları forma karışmamalı");

            var form = ReadForm(html);
            // Ad bu listenin kendi kutusundan okunur: katalogdaki ortaklık listesinde de "organization" sütunu var.
            var prefix = block.SelectSingleNode(".//input[contains(@name,'.Records[0][organization]')]")
                .GetAttributeValue("name", "")[..^"[0][organization]".Length];
            SetKey(form, prefix + "[0][organization]", "ODTÜ");
            SetKey(form, prefix + "[0][country]", "Türkiye");
            SetKey(form, prefix + "[0][year]", "2024");
            form.Add(new(prefix + "[1][organization]", "Fraunhofer"));
            form.Add(new(prefix + "[1][country]", "Almanya"));
            form.Add(new(prefix + "[1][year]", ""));

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));
            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

            var after = Load(await client.GetStringAsync("/CompanyProfile/Data"))
                .DocumentNode.SelectSingleNode("//*[@data-firm-param='partner_list']");
            var rows = after.SelectNodes(".//*[@data-repeater-rows]/*[@data-repeater-row]");
            rows.Count.ShouldBe(2);
            HtmlEntity.DeEntitize(rows[0].SelectSingleNode(".//input[@data-name and contains(@name,'[organization]')]").GetAttributeValue("value", ""))
                .ShouldBe("ODTÜ");
            HtmlEntity.DeEntitize(rows[1].SelectSingleNode(".//select[contains(@name,'[country]')]/option[@selected]").GetAttributeValue("value", ""))
                .ShouldBe("Almanya");
            HtmlEntity.DeEntitize(after.SelectSingleNode(".//*[@data-firm-param-origin]").InnerText).ShouldContain("Elle girildi");
        });

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            var records = await GetRequiredService<IRepository<FirmParameterRecord, Guid>>().GetListAsync();
            records.Count.ShouldBe(2);
            records.OrderBy(r => r.Order).First().CellsJson.ShouldBe("{\"organization\":\"ODTÜ\",\"country\":\"Türkiye\",\"year\":2024}");
        }
    }

    /// <summary>
    /// Serbest metinden listeye çevrilen alan: eski metin "Önceki kaydınız" olarak (liste boşken açık)
    /// gelir. 4'ten çok sütunlu liste dar sayfada yan yana sığmaz, masaüstünde de kart olur.
    /// </summary>
    [Fact]
    public async Task Listeye_cevrilen_alanda_onceki_kayit_gorunur_genis_liste_kart_duzenindedir()
    {
        var tenantId = await CreateTenantAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantId))
            {
                var definition = await GetRequiredService<IRepository<FirmParameterDefinition, Guid>>().GetAsync(FirmParameterCatalog.IdOf(19));
                definition.IsActive = true; // alan pasife alınmadan önce girilmiş metin
                await GetRequiredService<IRepository<FirmParameterValue, Guid>>().InsertAsync(
                    new FirmParameterValue(Guid.NewGuid(), tenantId, definition, new FirmParameterInput(Text: "Bölgesel büyüme"),
                        FirmParameterOrigin.UserEntry, DateTime.Now));
                definition.IsActive = false; // iş birimi kapanırken tanım değişmemiş görünür
            }
            await uow.CompleteAsync();
        }

        await WithTenantClientAsync(tenantId, async client =>
        {
            var doc = Load(await client.GetStringAsync("/CompanyProfile/Data")).DocumentNode;

            doc.SelectSingleNode("//*[@data-firm-param='strategic_goals']").ShouldBeNull("pasif serbest metin sorulmaz");
            var goals = doc.SelectSingleNode("//*[@data-firm-param='strategic_goal_records']");
            var previous = goals.SelectSingleNode(".//*[@data-firm-param-previous]");
            HtmlEntity.DeEntitize(previous.InnerText).ShouldContain("Bölgesel büyüme");
            previous.SelectSingleNode(".//*[contains(concat(' ', @class, ' '), ' collapse ')]").GetAttributeValue("class", "")
                .ShouldContain("show", Case.Sensitive, "liste boşken eski metin açık gelir");
            goals.SelectSingleNode(".//*[@data-repeater-row]").GetAttributeValue("class", "")
                .ShouldNotContain("apya-record-list__row--card", Case.Sensitive, "4 sütun yan yana sığar");

            doc.SelectSingleNode("//*[@data-firm-param='partnership_records']//*[@data-repeater-row]").GetAttributeValue("class", "")
                .ShouldContain("apya-record-list__row--card", Case.Sensitive, "6 sütun dar sayfada kart olur");
            doc.SelectSingleNode("//*[@data-firm-param='partnership_records']//*[@data-firm-param-previous]")
                .ShouldBeNull("eski metni olmayan listede blok yok");
        });
    }

    [Fact]
    public async Task Gonderim_girilenleri_kaydeder_bos_birakilani_bilinmiyor_birakir()
    {
        var tenantId = await CreateTenantAsync();

        await WithTenantClientAsync(tenantId, async client =>
        {
            var form = ReadForm(await client.GetStringAsync("/CompanyProfile/Data"));
            Set(form, Cofinancing, "0");
            Set(form, PublicDebt, "false");

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));
            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

            var after = Load(await client.GetStringAsync("/CompanyProfile/Data"));
            after.DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']//input[@type='number']")
                .GetAttributeValue("value", "").ShouldBe("0");
            HtmlEntity.DeEntitize(after.DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']//*[@data-firm-param-origin]").InnerText)
                .ShouldContain("Elle girildi");
            // Doluluk bölüm başlığında: eş finansman ve kamu borcu "Kapasite ve deneyim"de (Mali durum grubu).
            HtmlEntity.DeEntitize(after.DocumentNode.SelectSingleNode("//*[@data-firm-section='Capacity']//*[@data-firm-section-progress]").InnerText)
                .ShouldContain("2 /");
            after.DocumentNode.SelectSingleNode("//*[@data-firm-data-progress]").ShouldBeNull("sayfa başında ikinci doluluk sayısı yok");
        });

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            var rows = await GetRequiredService<IRepository<FirmParameterValue, Guid>>().GetListAsync();
            rows.Count.ShouldBe(2, "boş bırakılan alanlar satır olarak yazılmaz");
            rows.Single(r => r.DefinitionId == Cofinancing).ValueNumber.ShouldBe(0m);
            rows.Single(r => r.DefinitionId == PublicDebt).ValueBool.ShouldBe(false);
        }
    }

    [Fact]
    public async Task Hatali_deger_sayfada_gosterilir_ve_yazilanlar_formda_kalir()
    {
        await WithTenantClientAsync(await CreateTenantAsync(), async client =>
        {
            var form = ReadForm(await client.GetStringAsync("/CompanyProfile/Data"));
            Set(form, Cofinancing, "-5");
            Set(form, Expertise, "Bölgesel büyüme");

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var html = await response.Content.ReadAsStringAsync();
            HtmlEntity.DeEntitize(html).ShouldContain("\"Eş finansman kapasitesi (TL)\" en az 0 olabilir.");
            HtmlEntity.DeEntitize(Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='expertise_areas']//textarea")
                .InnerText).Trim().ShouldBe("Bölgesel büyüme");
        });
    }

    [Fact]
    public async Task Suresi_dolan_bilgi_hala_guncel_dugmesiyle_teyit_edilir()
    {
        var tenantId = await CreateTenantAsync();
        // Web test tabanında WithUnitOfWorkAsync yok — UoW elle açılır.
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
          using (GetRequiredService<ICurrentTenant>().Change(tenantId))
          {
            var definition = await GetRequiredService<IRepository<FirmParameterDefinition, Guid>>().GetAsync(Cofinancing);
            await GetRequiredService<IRepository<FirmParameterValue, Guid>>().InsertAsync(
                new FirmParameterValue(Guid.NewGuid(), tenantId, definition, new FirmParameterInput(Number: 75_000m),
                    FirmParameterOrigin.UserEntry, DateTime.Now.AddMonths(-7)),
                autoSave: true);
          }
          await uow.CompleteAsync();
        }

        await WithTenantClientAsync(tenantId, async client =>
        {
            var html = await client.GetStringAsync("/CompanyProfile/Data");
            var button = Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']//button[@data-firm-param-confirm]");
            button.ShouldNotBeNull("süresi dolan bilgide teyit düğmesi basılır");
            HtmlEntity.DeEntitize(button.InnerText).Trim().ShouldBe("Hâlâ güncel");
            Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='expertise_areas']//button[@data-firm-param-confirm]")
                .ShouldBeNull("değeri olmayan bilgide düğme yok");

            // Tarayıcı düğmenin formaction'ına bütün formu gönderir.
            var form = ReadForm(html);
            var action = WebUtility.HtmlDecode(button.GetAttributeValue("formaction", ""));
            var response = await client.PostAsync("/CompanyProfile/Data" + action, new FormUrlEncodedContent(form));
            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

            var after = Load(await client.GetStringAsync("/CompanyProfile/Data"));
            after.DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']//button[@data-firm-param-confirm]")
                .ShouldBeNull("teyit edilen bilgi artık güncel");
            after.DocumentNode.SelectSingleNode("//*[@data-firm-param='cofinancing_capacity']//input[@type='number']")
                .GetAttributeValue("value", "").ShouldBe("75000");
        });
    }

    /// <summary>
    /// Seçenekleri katalogdan gelen çoklu seçim: uzun liste aranabilir seçici, kısa liste onay kutusu
    /// olarak basılır; ikisinde de saklanan anahtar değil görünen ad okunur ve seçim formdan kaydedilir.
    /// </summary>
    [Fact]
    public async Task Katalogdan_gelen_secenekler_adiyla_basilir_ve_secim_kaydedilir()
    {
        var tenantId = await CreateTenantAsync();

        await WithTenantClientAsync(tenantId, async client =>
        {
            var html = await client.GetStringAsync("/CompanyProfile/Data");
            var doc = Load(html).DocumentNode;

            var topics = doc.SelectSingleNode("//*[@data-firm-param='priority_topics']//select[@multiple][@data-firm-param-searchable]");
            topics.ShouldNotBeNull("tematik alanlar 12'yi aşar: aranabilir seçici");
            HtmlEntity.DeEntitize(topics.SelectSingleNode(".//option[@value='Cevre']").InnerText).ShouldNotContain("Grants:");

            var support = doc.SelectSingleNode("//*[@data-firm-param='excluded_support_types']");
            support.SelectSingleNode(".//select").ShouldBeNull("kısa liste onay kutusudur");
            var repayable = support.SelectSingleNode(".//input[@type='checkbox'][@value='GeriOdemeli']");
            HtmlEntity.DeEntitize(support.SelectSingleNode($".//label[@for='{repayable.Id}']").InnerText).Trim()
                .ShouldBe("Geri ödemeli destek");

            var form = ReadForm(html);
            AddChoice(form, FirmParameterCatalog.PriorityTopicsId, "Cevre");
            AddChoice(form, FirmParameterCatalog.ExcludedSupportTypesId, "GeriOdemeli");
            AddChoice(form, FirmParameterCatalog.ExcludedSupportTypesId, "FaizsizKredi");

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));
            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);

            var after = Load(await client.GetStringAsync("/CompanyProfile/Data")).DocumentNode;
            after.SelectSingleNode("//*[@data-firm-param='priority_topics']//option[@value='Cevre']").Attributes["selected"].ShouldNotBeNull();
            after.SelectSingleNode("//*[@data-firm-param='excluded_support_types']//input[@value='FaizsizKredi']").Attributes["checked"].ShouldNotBeNull();
        });

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            var catalog = FirmParameterCatalog.Build().ToDictionary(d => d.Id);
            var rows = await GetRequiredService<IRepository<FirmParameterValue, Guid>>().GetListAsync();
            rows.Single(r => r.DefinitionId == FirmParameterCatalog.ExcludedSupportTypesId)
                .GetChoices(catalog[FirmParameterCatalog.ExcludedSupportTypesId])
                .ShouldBe(new[] { "GeriOdemeli", "FaizsizKredi" }, ignoreOrder: true);
        }
    }

    /// <summary>
    /// Yapay zekâ geliştirme izni (Faz 6): varsayılan kapalı, kurum yöneticisi ana formdan ayrı düğmeyle
    /// açar/kapatır; her değişiklik rıza delili olarak yazılır.
    /// </summary>
    [Fact]
    public async Task Yapay_zeka_gelistirme_izni_varsayilan_kapalidir_acilip_kapatilabilir()
    {
        var tenantId = await CreateTenantAsync();

        await WithTenantClientAsync(tenantId, async client =>
        {
            async Task<HtmlNode> CardAsync() => Load(await client.GetStringAsync("/CompanyProfile/Data"))
                .DocumentNode.SelectSingleNode("//*[@data-firm-ai-training]");
            static string State(HtmlNode card)
                => HtmlEntity.DeEntitize(card.SelectSingleNode(".//*[@data-firm-ai-training-state]").InnerText);
            async Task ToggleAsync(HtmlNode card)
            {
                var form = card.SelectSingleNode(".//form");
                var fields = form.SelectNodes(".//input[@name]")
                    .Select(i => new KeyValuePair<string, string>(i.GetAttributeValue("name", ""), WebUtility.HtmlDecode(i.GetAttributeValue("value", ""))))
                    .ToList();
                var response = await client.PostAsync(HtmlEntity.DeEntitize(form.GetAttributeValue("action", "")), new FormUrlEncodedContent(fields));
                response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            }

            var card = await CardAsync();
            card.ShouldNotBeNull("kurum yöneticisi izni görür");
            State(card).ShouldContain("İzin kapalı");

            await ToggleAsync(card);
            card = await CardAsync();
            State(card).ShouldContain("İzin açık");

            await ToggleAsync(card);
            State(await CardAsync()).ShouldContain("İzin kapalı");
        });

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            var records = await GetRequiredService<IRepository<Apya.Platform.Consents.ConsentRecord, Guid>>()
                .GetListAsync(c => c.Type == Apya.Platform.Consents.ConsentType.AiTraining);
            records.Select(r => r.Granted).OrderBy(g => g).ShouldBe(new[] { false, true });
            records.ShouldAllBe(r => r.SourceRef == "/CompanyProfile/Data");
        }
    }

    // --- Yardımcılar ---

    /// <summary>Tanımın çoklu seçimine bir seçenek ekler (tarayıcı işaretli her kutuyu ayrı gönderir).</summary>
    private static void AddChoice(List<KeyValuePair<string, string>> form, Guid definitionId, string value)
    {
        var idField = form.Single(f => f.Key.EndsWith(".DefinitionId") && f.Value == definitionId.ToString());
        form.Add(new KeyValuePair<string, string>(idField.Key.Replace(".DefinitionId", ".Choices"), value));
    }

    private async Task<Guid> CreateTenantAsync()
    {
        var created = await GetRequiredService<ITenantProfileAppService>().CreateTenantWithProfileAsync(new CreateTenantExtendedDto
        {
            Name = "veri-" + Guid.NewGuid().ToString("N")[..12],
            LegalName = "Kurumsal Veri Test Derneği",
            AdminEmailAddress = "veri-" + Guid.NewGuid().ToString("N") + "@ornek.org",
            AdminPassword = "1q2w3E*asd",
            CompanyType = CompanyType.Association,
            TaxNumber = Random.Shared.NextInt64(1_000_000_000L, 9_999_999_999L).ToString()
        });
        return created.TenantId;
    }

    private static HtmlDocument Load(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        return doc;
    }

    /// <summary>Formdaki alanları ve antiforgery jetonunu tarayıcının göndereceği sırayla okur.</summary>
    private static List<KeyValuePair<string, string>> ReadForm(string html)
    {
        var form = Load(html).DocumentNode.SelectSingleNode("//form[@method='post']");
        form.ShouldNotBeNull("Kurumsal veriler formu basılmadı.");

        var values = new List<KeyValuePair<string, string>>();
        foreach (var node in form.SelectNodes(".//input[@name] | .//textarea[@name] | .//select[@name]") ?? Enumerable.Empty<HtmlNode>())
        {
            var name = node.GetAttributeValue("name", "");
            var value = node.Name switch
            {
                "textarea" => node.InnerText.Trim(),
                "select" => node.SelectSingleNode(".//option[@selected]")?.GetAttributeValue("value", "") ?? "",
                _ => node.GetAttributeValue("value", "")
            };
            if (node.Name == "input" && node.GetAttributeValue("type", "") == "checkbox" && node.Attributes["checked"] == null)
            {
                continue;
            }
            values.Add(new KeyValuePair<string, string>(name, WebUtility.HtmlDecode(value)));
        }
        return values;
    }

    private static void SetKey(List<KeyValuePair<string, string>> form, string key, string value)
    {
        var at = form.FindIndex(f => f.Key == key);
        at.ShouldBeGreaterThanOrEqualTo(0, key + " alanı formda yok");
        form[at] = new KeyValuePair<string, string>(key, value);
    }

    /// <summary>Tanım kimliğinin gizli alanını bulur ve aynı satırın değerini yazar.</summary>
    private static void Set(List<KeyValuePair<string, string>> form, Guid definitionId, string raw)
    {
        var idField = form.Single(f => f.Key.EndsWith(".DefinitionId") && f.Value == definitionId.ToString());
        var valueKey = idField.Key.Replace(".DefinitionId", ".RawValue");
        var at = form.FindIndex(f => f.Key == valueKey);
        at.ShouldBeGreaterThanOrEqualTo(0);
        form[at] = new KeyValuePair<string, string>(valueKey, raw);
    }
}
