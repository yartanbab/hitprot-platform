using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Volo.Abp.Validation;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Künyeden yönetilen aşama işleri ve kurum sayfasından toplu şablon bağlama.</summary>
public class GrantProgramTasks_Tests : PlatformWebTestBase
{
    private IGrantProgramTaskAppService Tasks => GetRequiredService<IGrantProgramTaskAppService>();
    private IGrantProgramProfileAppService Programs => GetRequiredService<IGrantProgramProfileAppService>();

    private async Task<(Guid IssuerId, Guid[] GrantIds)> SetupAsync(int programs)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var issuer = await GetRequiredService<GrantIssuerManager>()
            .CreateAsync("Isli Kurum " + Guid.NewGuid().ToString("N")[..6], GrantIssuerKind.Vakif, GrantIssuerOrigin.Elle);
        await GetRequiredService<IRepository<GrantIssuerSystem, Guid>>().InsertAsync(new GrantIssuerSystem(
            Guid.NewGuid(), issuer.Id, GrantSystemPurpose.Basvuru, "Basvuru kapisi", "https://basvuru.example/giris"));
        var ids = Enumerable.Range(0, programs).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids)
        {
            var grant = new Grant(id, "Isli program " + id.ToString("N")[..6], issuer.Name, 0m, 0);
            await GetRequiredService<GrantIssuerManager>().LinkAsync(grant);
            await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant);
        }
        await uow.CompleteAsync();
        return (issuer.Id, ids);
    }

    private static GrantProgramTaskInput Input(string name, GrantFilePhase phase, GrantSystemPurpose? system = null)
        => new() { Name = name, Phase = phase, Owner = GrantPartyRole.Firma, SystemPurpose = system };

    private async Task<HtmlAgilityPack.HtmlNode> PageAsync(string url)
    {
        var page = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync(url));
        var content = page.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;
        content.InnerText.ShouldNotContain("Grants:");
        content.InnerText.ShouldNotContain("{0}");
        return content;
    }

    [Fact]
    public async Task Sablonsuz_programda_ilk_is_listeyi_acar_adres_kurumdan_gelir()
    {
        var (_, grantIds) = await SetupAsync(1);
        var url = $"/Grants/Program?id={grantIds[0]}&tab=tasks";
        (await PageAsync(url)).SelectSingleNode("//form[@id='TaskTemplateForm']").ShouldNotBeNull();

        await Tasks.AddAsync(grantIds[0], Input("Formu gonder", GrantFilePhase.Basvuru, GrantSystemPurpose.Basvuru));
        await Tasks.AddAsync(grantIds[0], Input("Raporu ver", GrantFilePhase.Raporlama, GrantSystemPurpose.Raporlama));

        var program = await Programs.GetAsync(grantIds[0]);
        program.Steps[0].SystemName.ShouldBe("Basvuru kapisi");
        program.Steps[1].SystemName.ShouldBeNull("raporlama adresi tanımlı değil");
        program.StageTemplateProgramCount.ShouldBe(1);
        program.Gaps.Where(g => g.Kind == GrantProgramGapKind.NoTasksInPhase).Select(g => g.Phase)
            .ShouldBe([GrantFilePhase.Sozlesme, GrantFilePhase.Uygulama, GrantFilePhase.Kapanis]);

        var page = await PageAsync(url);
        page.SelectSingleNode("//div[@id='GpPane-tasks']//a[@href='https://basvuru.example/giris']")!.InnerText.ShouldContain("Basvuru kapisi");
        page.InnerText.ShouldContain("Raporlama (adres tan");
        page.SelectSingleNode("//form[@id='TaskTemplateForm']").ShouldBeNull();
        page.SelectSingleNode("//*[@id='TaskCopyTemplate']").ShouldBeNull("yalnız bu programda kullanılan şablon kopyalanmaz");
    }

    [Fact]
    public async Task Kurumun_sablonsuz_programlari_tek_seferde_baglanir()
    {
        var (issuerId, grantIds) = await SetupAsync(3);
        await Tasks.AddAsync(grantIds[0], Input("Kendi isi", GrantFilePhase.Basvuru));
        var template = (await GetRequiredService<IGrantStageTemplateAppService>().GetListAsync()).Single(t => t.IsDefault);
        (await PageAsync($"/Grants/Issuer?id={issuerId}")).SelectSingleNode("//form[@id='IssuerTemplateForm']")!
            .GetAttributeValue("data-count", "").ShouldBe("2");

        (await Tasks.UseTemplateForIssuerAsync(issuerId, template.Id)).ShouldBe(2);

        (await Programs.GetAsync(grantIds[0])).Steps.Single().Name.ShouldBe("Kendi isi");
        (await Programs.GetAsync(grantIds[1])).StageTemplateName.ShouldBe(template.Name);
        (await PageAsync($"/Grants/Issuer?id={issuerId}")).SelectSingleNode("//form[@id='IssuerTemplateForm']").ShouldBeNull();
        (await PageAsync($"/Grants/Program?id={grantIds[1]}&tab=tasks")).SelectSingleNode("//*[@id='TaskCopyTemplate']").ShouldNotBeNull();
    }

    /// <summary>Uçların adresleri ayrı olmalı; çakışırsa istek 500 döner. Geçersiz aşama reddedilir.</summary>
    [Fact]
    public async Task Uclar_cakismaz_gecersiz_girdi_ve_firma_reddedilir()
    {
        var actions = GetRequiredService<Microsoft.AspNetCore.Mvc.Infrastructure.IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .Where(a => a.AttributeRouteInfo?.Template?.StartsWith("api/app/grant-program-task") == true)
            .Select(a => string.Join(",", a.ActionConstraints!.OfType<Microsoft.AspNetCore.Mvc.ActionConstraints.HttpMethodActionConstraint>()
                .SelectMany(c => c.HttpMethods)) + " " + a.AttributeRouteInfo!.Template).ToList();
        actions.Count.ShouldBe(7);
        actions.ShouldBeUnique();

        var (_, grantIds) = await SetupAsync(1);
        await Should.ThrowAsync<AbpValidationException>(() => Tasks.AddAsync(grantIds[0], Input("X", (GrantFilePhase)9)));
        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => Tasks.AddAsync(grantIds[0], Input("X", GrantFilePhase.Basvuru)));
        }
    }

    [Fact]
    public async Task Danisman_onayi_yalniz_isaretlenen_iste_istenir()
    {
        var (_, grantIds) = await SetupAsync(1);
        var withApproval = Input("Onayla kapanir", GrantFilePhase.Basvuru);
        withApproval.RequiresEvidence = true;
        await Tasks.AddAsync(grantIds[0], Input("Beyanla kapanir", GrantFilePhase.Basvuru));
        await Tasks.AddAsync(grantIds[0], withApproval);

        var program = await Programs.GetAsync(grantIds[0]);
        program.Steps.Select(s => s.RequiresEvidence).ShouldBe([false, true]);
        var page = await PageAsync($"/Grants/Program?id={grantIds[0]}&tab=tasks");
        page.SelectNodes("//div[@id='GpPane-tasks']//span[contains(@class,'apya-chip-warning')]")!.Count.ShouldBe(1);
        page.SelectSingleNode("//select[@id='TaskClose']/option[1]")!.GetAttributeValue("value", "").ShouldBe("0", "varsayılan beyan yeter");

        await Tasks.UpdateAsync(grantIds[0], program.Steps[1].Id, Input("Onayla kapanir", GrantFilePhase.Basvuru));
        (await Programs.GetAsync(grantIds[0])).Steps.ShouldAllBe(s => !s.RequiresEvidence);
    }
}
