using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Apya.Platform.Permissions;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Program künyesi: merkez tamamını görür ve düzenler, firma yalnız kendisini ilgilendiren programı okur.</summary>
public class GrantProgramProfile_Tests : PlatformWebTestBase
{
    private readonly IGrantProgramProfileAppService _programs;
    private readonly ICurrentTenant _currentTenant;

    public GrantProgramProfile_Tests()
    {
        _programs = GetRequiredService<IGrantProgramProfileAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    /// <summary>Üç adımlı şablonu, evrakı ve kalemi olan; açık, kapalı ve taslak dönemli program.</summary>
    private async Task<(Guid GrantId, Guid OpenCallId, Guid ClosedCallId, Guid TenantId)> SetupAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);

        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Kunye-" + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var template = new GrantStageTemplate(Guid.NewGuid(), "Kunye sablonu");
        await GetRequiredService<IRepository<GrantStageTemplate, Guid>>().InsertAsync(template, autoSave: true);
        var steps = GetRequiredService<IRepository<GrantStageTemplateStep, Guid>>();
        await steps.InsertAsync(new GrantStageTemplateStep(Guid.NewGuid(), template.Id, 1, "PIC numarasi al") { Stage = GrantApplicationStage.Basvuru });
        await steps.InsertAsync(new GrantStageTemplateStep(Guid.NewGuid(), template.Id, 2, "Sozlesmeyi imzala") { Stage = GrantApplicationStage.Onay });
        await steps.InsertAsync(new GrantStageTemplateStep(Guid.NewGuid(), template.Id, 3, "Serbest is"));

        var grant = new Grant(Guid.NewGuid(), "Kunye programi " + Guid.NewGuid().ToString("N")[..4], "Kunye Kurumu", 500_000m, 0)
        {
            SupportRatePercent = 80,
            ProjectDurationUnspecified = true,
            StageTemplateId = template.Id,
            Objective = "Amac korunur"
        };
        await GetRequiredService<GrantIssuerManager>().LinkAsync(grant);
        await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        await GetRequiredService<IRepository<GrantCriteriaTag, Guid>>()
            .InsertAsync(new GrantCriteriaTag(Guid.NewGuid(), grant.Id, GrantCriteriaKind.Sektor, "Egitim"));
        await GetRequiredService<IRepository<GrantDocumentRequirement, Guid>>()
            .InsertAsync(new GrantDocumentRequirement(Guid.NewGuid(), grant.Id, 1, "Vergi levhasi"));

        var today = DateTime.Now.Date;
        var calls = GetRequiredService<IRepository<GrantCall, Guid>>();
        var open = new GrantCall(Guid.NewGuid(), grant.Id, "Acik-Donem", GrantCallStatus.Acik);
        open.SetSchedule(today.AddDays(-5), today.AddDays(20));
        var closed = new GrantCall(Guid.NewGuid(), grant.Id, "Kapali-Donem", GrantCallStatus.Kapandi);
        closed.SetSchedule(today.AddDays(-300), today.AddDays(-200));
        var draft = new GrantCall(Guid.NewGuid(), grant.Id, "Taslak-Donem", GrantCallStatus.Taslak);
        await calls.InsertManyAsync([open, closed, draft], autoSave: true);

        await uow.CompleteAsync();
        return (grant.Id, open.Id, closed.Id, tenant.Id);
    }

    private async Task CloseAsync(Guid callId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var calls = GetRequiredService<IRepository<GrantCall, Guid>>();
        var call = await calls.GetAsync(callId);
        call.ChangeStatus(GrantCallStatus.Kapandi);
        await calls.UpdateAsync(call);
        await uow.CompleteAsync();
    }

    private async Task AddInterestAsync(Guid tenantId, Guid callId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await GetRequiredService<IRepository<GrantInterest, Guid>>()
            .InsertAsync(new GrantInterest(Guid.NewGuid(), tenantId, callId, null, "Fikir"));
        await uow.CompleteAsync();
    }

    [Fact]
    public async Task Merkez_kunyenin_tamamini_ve_eksiklerini_gorur()
    {
        var (grantId, openCallId, _, tenantId) = await SetupAsync();
        await AddInterestAsync(tenantId, openCallId);

        var program = await _programs.GetAsync(grantId);

        program.CanEdit.ShouldBeTrue();
        program.OpenPeriod.ShouldBe("Acik-Donem");
        program.FileCount.ShouldBe(1);
        program.Periods.Count.ShouldBe(3, "merkez taslak dönemi de görür");
        program.Steps.Select(s => s.Phase).ShouldBe([GrantFilePhase.Basvuru, GrantFilePhase.Sozlesme, null]);
        program.Documents.Single().Name.ShouldBe("Vergi levhasi");
        program.Sectors.ShouldBe(["Egitim"]);

        // Değerlendirme eksik sayılmaz; "belirtilmemiş" işaretli süre de eksik değildir.
        program.Gaps.Select(g => (g.Kind, g.Phase)).ShouldBe([
            (GrantProgramGapKind.NoTasksInPhase, GrantFilePhase.Uygulama),
            (GrantProgramGapKind.NoTasksInPhase, GrantFilePhase.Raporlama),
            (GrantProgramGapKind.NoTasksInPhase, GrantFilePhase.Kapanis),
            (GrantProgramGapKind.NoCostItems, null),
            (GrantProgramGapKind.NoSystem, null),
            (GrantProgramGapKind.NoSystem, null),
            (GrantProgramGapKind.NoSystem, null)]);

        var row = (await _programs.GetListAsync()).Single(p => p.GrantId == grantId);
        row.GapCount.ShouldBe(program.Gaps.Count, "liste ile künye aynı sayıyı gösterir");
        row.OpenPeriod.ShouldBe("Acik-Donem");
    }

    [Fact]
    public async Task Firma_acik_programi_okur_merkeze_ait_bilgi_almaz()
    {
        var (grantId, _, _, tenantId) = await SetupAsync();

        using (_currentTenant.Change(tenantId))
        {
            var program = await _programs.GetAsync(grantId);

            program.CanEdit.ShouldBeFalse();
            program.IssuerId.ShouldBeNull("kurum kaydı merkezindir; firma yalnız adını görür");
            program.FileCount.ShouldBeNull();
            program.Gaps.ShouldBeEmpty();
            program.StageTemplateProgramCount.ShouldBe(0);
            program.Periods.Select(p => p.Period).ShouldBe(["Acik-Donem", "Kapali-Donem"], "taslak dönem firmaya dönmez");
            program.Steps.Count.ShouldBe(3);

            await Should.ThrowAsync<AbpAuthorizationException>(() => _programs.GetListAsync());
        }
    }

    [Fact]
    public async Task Kapanan_programi_yalniz_dosyasi_olan_firma_okur()
    {
        var (grantId, openCallId, closedCallId, tenantId) = await SetupAsync();
        var (_, _, _, otherTenantId) = await SetupAsync();
        await CloseAsync(openCallId);
        await AddInterestAsync(tenantId, closedCallId);

        using (_currentTenant.Change(tenantId))
        {
            (await _programs.GetAsync(grantId)).OpenPeriod.ShouldBeNull();
        }
        using (_currentTenant.Change(otherTenantId))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => _programs.GetAsync(grantId));
        }
    }

    /// <summary>Merkez üç bölümü birden çizer; firma aynı adreste düzenleme öğesi almaz.</summary>
    [Fact]
    public async Task Sayfa_merkezde_duzenlenir_firmada_salt_okunur()
    {
        var (grantId, _, _, tenantId) = await SetupAsync();

        var host = Parse(await GetResponseAsStringAsync($"/Grants/Program?id={grantId}&tab=tasks"));
        host.SelectNodes("//form[@data-form]")!.Count.ShouldBe(6);
        host.SelectNodes("//div[contains(@class,'tab-pane') and contains(@class,'active')]")!.Single().Id.ShouldBe("GpPane-tasks");
        Text(host).ShouldContain("Serbest is");
        AssertLocalized(host);

        await WithTenantClientAsync(tenantId, async client =>
        {
            var response = await client.GetAsync($"/Grants/Program?id={grantId}");
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var firm = Parse(await response.Content.ReadAsStringAsync());
            var page = firm.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;

            page.SelectNodes(".//form").ShouldBeNull();
            page.SelectNodes(".//button").ShouldBeNull();
            page.InnerHtml.ShouldNotContain("/Grants/Parameters");
            page.InnerHtml.ShouldNotContain("/Grants/StageTemplates");
            Text(page).ShouldNotContain("Künye eksikleri");
            Text(page).ShouldContain("Salt okunur");
            Text(page).ShouldContain("PIC numarasi al");
            AssertLocalized(page);
        });
    }

    [Fact]
    public async Task Programlar_kuruma_gore_gruplu_acilir_ve_kunyeye_goturur()
    {
        var (grantId, _, _, _) = await SetupAsync();

        var page = Parse(await GetResponseAsStringAsync("/Grants/Programs"));

        var group = page.SelectSingleNode("//section[@data-issuer='Kunye Kurumu']")!;
        group.InnerHtml.ShouldContain($"/Grants/Program?id={grantId}");
        page.SelectSingleNode("//nav[contains(@class,'apya-call-tabs')]/a[@aria-current='page']")!
            .GetAttributeValue("href", "").ShouldBe("/Grants/Programs");
        AssertLocalized(page);
    }

    [Fact]
    public async Task Olmayan_program_bulunamadi_doner()
    {
        var response = await GetResponseAsync($"/Grants/Program?id={Guid.NewGuid()}", HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldContain("404");
    }

    /// <summary>
    /// Yerinde düzenleme kaydı okuyup aynısını geri yazar. Güncelleme modelinde olup okuma modelinde
    /// olmayan her alan o anda sessizce silinirdi.
    /// </summary>
    [Fact]
    public void Guncelleme_modelinin_her_alani_okuma_modelinde_de_var()
    {
        foreach (var property in typeof(UpdateGrantParameterDto).GetProperties())
        {
            typeof(GrantParameterDto).GetProperty(property.Name).ShouldNotBeNull(property.Name);
        }
    }

    private static HtmlAgilityPack.HtmlNode Parse(string html)
    {
        var doc = new HtmlAgilityPack.HtmlDocument();
        doc.LoadHtml(html);
        return doc.DocumentNode;
    }

    private static string Text(HtmlAgilityPack.HtmlNode node) => HtmlAgilityPack.HtmlEntity.DeEntitize(node.InnerText);

    private static void AssertLocalized(HtmlAgilityPack.HtmlNode node)
    {
        var page = node.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;
        Text(page).ShouldNotContain("Grants:");
        Text(page).ShouldNotContain("{0}");
    }
}

/// <summary>"Künyeyi yönet" izni olmayan danışman: Programlar'ı ve künyeyi okur, düzenleyemez.</summary>
public class GrantProgramProfileReadOnly_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Grants.ManageCatalog);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Izinsiz_danisman_kunyeyi_salt_okunur_gorur()
    {
        Guid grantId;
        using (GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            grantId = (await GetRequiredService<IRepository<Grant, Guid>>().GetListAsync(g => g.TenantId == null)).First().Id;
        }

        (await GetRequiredService<IGrantProgramProfileAppService>().GetAsync(grantId)).CanEdit.ShouldBeFalse();

        var html = await GetResponseAsStringAsync($"/Grants/Program?id={grantId}");
        html.ShouldNotContain("data-edit");
        html.ShouldNotContain($"/Grants/Parameters?id={grantId}");

        (await GetResponseAsStringAsync("/Grants/Programs")).ShouldContain($"/Grants/Program?id={grantId}");
    }
}
