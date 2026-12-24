using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Künyedeki rapor kuralları: cümle, şablon bağı, şablonsuz rapor eksiği, uçlar.</summary>
public class GrantReportRules_Tests : PlatformWebTestBase
{
    private IGrantReportRuleAppService Rules => GetRequiredService<IGrantReportRuleAppService>();
    private IGrantProgramProfileAppService Programs => GetRequiredService<IGrantProgramProfileAppService>();

    private async Task<Guid> InsertGrantAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var grant = await GetRequiredService<IRepository<Grant, Guid>>()
            .InsertAsync(new Grant(Guid.NewGuid(), "Raporlu program " + Guid.NewGuid().ToString("N")[..6], "Kurum", 0m, 0));
        await uow.CompleteAsync();
        return grant.Id;
    }

    private async Task<GrantProgramFile> AddTemplateFileAsync(Guid grantId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var file = await GetRequiredService<GrantProgramFileManager>().AddAsync(grantId, "Ara rapor sablonu",
            GrantProgramFileKind.RaporSablonu, GrantFilePhase.Raporlama,
            new GrantProgramFileContent($"{Guid.NewGuid():N}.docx", "ara.docx", Guid.NewGuid().ToString("N")));
        await uow.CompleteAsync();
        return file;
    }

    private static GrantReportRuleInput Input(string name, int months = 6, int? repeat = null, Guid? template = null) => new()
    {
        Name = name, Anchor = GrantReportAnchor.ProjeBaslangici, OffsetMonths = months, RepeatMonths = repeat,
        TemplateFileSeriesId = template
    };

    private async Task<HtmlAgilityPack.HtmlNode> PageAsync(Guid grantId)
    {
        var page = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync($"/Grants/Program?id={grantId}&tab=tasks"));
        var content = page.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;
        content.InnerText.ShouldNotContain("Grants:");
        content.InnerText.ShouldNotContain("{0}");
        return content.SelectSingleNode("//section[@id='GrantReportRules']")!;
    }

    [Fact]
    public async Task Sablonsuz_rapor_eksik_sayilir_sablon_baglaninca_eksik_kalkar()
    {
        var grantId = await InsertGrantAsync();
        (await PageAsync(grantId)).SelectSingleNode(".//form[@id='ReportRuleForm']").ShouldNotBeNull();

        await Rules.AddAsync(grantId, Input("Ara rapor", repeat: 6));
        var program = await Programs.GetAsync(grantId);
        var rule = program.ReportRules.Single();
        program.Gaps.Single(g => g.Kind == GrantProgramGapKind.NoReportTemplate).ReportName.ShouldBe("Ara rapor");
        (await Programs.GetListAsync()).Single(p => p.GrantId == grantId).GapCount.ShouldBe(program.Gaps.Count);

        var section = await PageAsync(grantId);
        section.InnerText.ShouldContain("6 ay sonra");
        section.InnerText.ShouldContain("her 6 ayda bir");

        var file = await AddTemplateFileAsync(grantId);
        await Rules.UpdateAsync(grantId, rule.Id, Input("Ara rapor", repeat: 6, template: file.SeriesId));

        program = await Programs.GetAsync(grantId);
        program.ReportRules.Single().TemplateFileId.ShouldBe(file.Id);
        program.Gaps.ShouldNotContain(g => g.Kind == GrantProgramGapKind.NoReportTemplate);
        (await Programs.GetListAsync()).Single(p => p.GrantId == grantId).GapCount.ShouldBe(program.Gaps.Count);
        (await PageAsync(grantId)).SelectSingleNode($".//a[contains(@href,'handler=File') and contains(@href,'fileId={file.Id}')]")
            .ShouldNotBeNull();
    }

    /// <summary>Sınır dışı değerde alan adı ve ileti yerelleştirme dosyasından, Türkçe gelir.</summary>
    [Fact]
    public async Task Sinir_disi_deger_turkce_iletiyle_reddedilir()
    {
        var grantId = await InsertGrantAsync();
        var form = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync("/Admin/Billing"));
        var token = form.SelectSingleNode("//input[@name='__RequestVerificationToken']")!.GetAttributeValue("value", "");

        async Task<string> PostAsync(string json)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/app/grant-report-rule?grantId={grantId}")
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("RequestVerificationToken", token);
            request.Headers.Add("X-Requested-With", "XMLHttpRequest");
            var response = await Client.SendAsync(request);
            response.IsSuccessStatusCode.ShouldBeFalse();
            return Regex.Unescape(await response.Content.ReadAsStringAsync());
        }

        var limits = await PostAsync("{\"name\":\"\",\"anchor\":0,\"offsetMonths\":121,\"offsetDays\":366,\"repeatMonths\":25}");
        limits.ShouldContain("Rapor adı boş bırakılamaz.");
        limits.ShouldContain("Ay 0 ile 120 arasında olmalıdır.");
        limits.ShouldContain("Gün 0 ile 365 arasında olmalıdır.");
        limits.ShouldContain("Tekrar aralığı (ay) 1 ile 24 arasında olmalıdır.");

        (await PostAsync("{\"name\":\"Ara rapor\",\"anchor\":99,\"offsetMonths\":6}")).ShouldContain("Raporun dayanağı geçersiz");
    }

    /// <summary>Uçların adresleri ayrı olmalı; çakışırsa istek 500 döner. Firma kural yazamaz.</summary>
    [Fact]
    public async Task Uclar_cakismaz_firma_reddedilir()
    {
        var actions = GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .Where(a => a.AttributeRouteInfo?.Template?.StartsWith("api/app/grant-report-rule") == true)
            .Select(a => string.Join(",", a.ActionConstraints!.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>()
                .SelectMany(c => c.HttpMethods)) + " " + a.AttributeRouteInfo!.Template).ToList();
        actions.Count.ShouldBe(4);
        actions.ShouldBeUnique();

        var grantId = await InsertGrantAsync();
        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Rules.AddAsync(grantId, Input("X")));
        }
    }
}
