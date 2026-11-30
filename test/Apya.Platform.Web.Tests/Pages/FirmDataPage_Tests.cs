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
    private static readonly Guid StrategicGoals = FirmParameterCatalog.IdOf(19);
    private static readonly Guid PublicDebt = FirmParameterCatalog.IdOf(34);

    [Fact]
    public async Task Host_baglaminda_bilgi_notu_gosterir()
    {
        var html = HtmlEntity.DeEntitize(await GetResponseAsStringAsync("/CompanyProfile/Data"));

        html.ShouldContain("Platform yönetim hesabının kurumsal verisi yoktur");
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
            var goals = Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='strategic_goals']");

            var card = goals.SelectSingleNode(".//*[@data-firm-param-guidance]");
            card.GetAttributeValue("data-bs-toggle", "").ShouldBe("popover");
            HtmlEntity.DeEntitize(card.GetAttributeValue("data-bs-title", "")).ShouldBe("Nasıl doldurulur");
            HtmlEntity.DeEntitize(card.GetAttributeValue("data-bs-content", "")).ShouldContain("3–5 somut hedef");
            goals.SelectSingleNode(".//label").SelectSingleNode(".//*[@data-firm-param-guidance]")
                .ShouldBeNull("etiketin içindeki tıklama kutuya odak verirdi");

            var textarea = goals.SelectSingleNode(".//textarea");
            HtmlEntity.DeEntitize(textarea.GetAttributeValue("placeholder", "")).ShouldBe("Her satıra bir hedef: ne, ne kadar, ne zamana kadar");
            textarea.InnerText.Trim().ShouldBeEmpty("örnek değer olarak yazılmaz");

            var toggle = goals.SelectSingleNode(".//button[@data-firm-param-example-toggle]");
            toggle.GetAttributeValue("type", "").ShouldBe("button", "formu göndermesin");
            var example = goals.SelectSingleNode(".//*[@id='" + toggle.GetAttributeValue("aria-controls", "") + "']");
            HtmlEntity.DeEntitize(example.InnerText).ShouldContain("ihracatın ciroya oranını");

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
            var prefix = form.Single(f => f.Key.EndsWith(".Records[0][organization]")).Key[..^"[0][organization]".Length];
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
            HtmlEntity.DeEntitize(after.DocumentNode.SelectSingleNode("//*[@data-firm-data-progress]").InnerText)
                .ShouldContain("2 /");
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
            Set(form, StrategicGoals, "Bölgesel büyüme");

            var response = await client.PostAsync("/CompanyProfile/Data", new FormUrlEncodedContent(form));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var html = await response.Content.ReadAsStringAsync();
            HtmlEntity.DeEntitize(html).ShouldContain("\"Eş finansman kapasitesi (TL)\" en az 0 olabilir.");
            HtmlEntity.DeEntitize(Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='strategic_goals']//textarea")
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
            Load(html).DocumentNode.SelectSingleNode("//*[@data-firm-param='strategic_goals']//button[@data-firm-param-confirm]")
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

    // --- Yardımcılar ---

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
