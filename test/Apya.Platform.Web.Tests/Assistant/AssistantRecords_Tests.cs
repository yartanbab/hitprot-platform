using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Grants;
using Apya.Platform.Invoices;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>Adı geçen kaydın güncel bilgisi ve takip sorusu (APL-1272).</summary>
public abstract class AssistantRecordTestBase : AssistantLiveTestBase
{
    protected async Task InsertAsync<T>(T entity) where T : class, Volo.Abp.Domain.Entities.IEntity<Guid>
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await GetRequiredService<IRepository<T, Guid>>().InsertAsync(entity, autoSave: true);
        await uow.CompleteAsync();
    }

    protected async Task<Guid> AddProjectAsync(Guid tenantId, string name, decimal budget = 0)
    {
        var project = new Project(Guid.NewGuid(), tenantId, null, name, "K-" + Guid.NewGuid().ToString("N")[..5], "Asistan testi",
            totalBudget: budget, startDate: DateTime.Today.AddDays(-10), endDate: DateTime.Today.AddDays(30));
        await InsertAsync(project);
        return project.Id;
    }

    protected Task<AssistantReplyDto> AskAsync(string text, string? context = null, string? page = null)
        => GetRequiredService<IAssistantAppService>().AskAsync(new AskAssistantInput { Text = text, Context = context, Page = page });

    protected static string All(AssistantReplyDto reply) => string.Join('|', reply.Steps);
}

public class AssistantRecords_Tests : AssistantRecordTestBase
{
    [Fact]
    public async Task Proje_sorusu_ekranin_rakamlariyla_cevaplanir_ve_takip_ayni_kaydi_surdurur()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var id = await AddProjectAsync(tenantId, "Kapadokya Turizm", budget: 250000);
        await InsertAsync(new TaskItem(Guid.NewGuid(), "Afiş basımı", id, startDate: DateTime.Today.AddDays(-9), dueDate: DateTime.Today.AddDays(-2), assigneeId: userId, tenantId: tenantId));
        await InsertAsync(new TaskItem(Guid.NewGuid(), "Salon kirası", id, startDate: DateTime.Today, dueDate: DateTime.Today.AddDays(5), tenantId: tenantId));
        using var session = As(tenantId, userId);

        var status = await AskAsync("Kapadokya projesi ne durumda");
        status.Outcome.ShouldBe(AssistantOutcome.Answer);
        status.IsLive.ShouldBeTrue();
        status.Message.ShouldBe("Kapadokya Turizm");
        status.Action!.Url.ShouldBe("/Projects/ProjectDetails/" + id);
        All(status).ShouldContain("2 görevden 0");
        All(status).ShouldContain("1 görevin süresi geçti");
        All(status).ShouldContain("30 gün kaldı");
        status.Options.Count.ShouldBe(4);
        status.Context!.Length.ShouldBeLessThan(100);

        var budget = await AskAsync("peki bütçesi", status.Context);
        var overview = await GetRequiredService<IProjectBudgetAppService>().GetOverviewAsync(id);
        overview.ApprovedBudget.ShouldBe(250000);
        budget.Message.ShouldBe("Kapadokya Turizm");
        All(budget).ShouldContain("250.000 TRY");

        var tasks = await AskAsync("görevleri", budget.Context);
        tasks.Steps[^2].ShouldContain("Afiş basımı");
        (await AskAsync("ne zaman bitiyor", tasks.Context)).Steps.ShouldHaveSingleItem().ShouldContain("30 gün");

        // Öneriye tıklamak da aynı cevabı verir.
        (await AnswerAsync(status.Options.Single(o => o.Key.EndsWith(":Budget")).Key)).Steps.ShouldBe(budget.Steps);

        // Kayıt konuşulurken hazır soru kendi cevabını bulur.
        (await AskAsync("gider nasıl eklerim", status.Context)).Action!.Url.ShouldBe("/Expenses/CreateModal");
        (await AskAsync("Kapadokya projesine görev nasıl eklerim")).Action!.Url.ShouldNotContain("ProjectDetails");
    }

    [Fact]
    public async Task Bu_proje_bulunulan_sayfanin_projesidir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var talked = new AssistantRecordRef(AssistantRecordRef.Project, await AddProjectAsync(tenantId, "Kapadokya Turizm"));
        var open = await AddProjectAsync(tenantId, "Göbeklitepe Müze");
        using var session = As(tenantId, userId);

        (await AskAsync("bu proje ne durumda", talked.ToContext(), "/Projects/ProjectDetails/" + open)).Message.ShouldBe("Göbeklitepe Müze");
        (await AskAsync("ne durumda", talked.ToContext(), "/Projects/ProjectDetails/" + open)).Message.ShouldBe("Kapadokya Turizm");
    }

    [Fact]
    public async Task Ek_almis_ad_bulunur_birden_cok_kayitta_sorulur_tam_ad_kazanir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        await AddProjectAsync(tenantId, "Kapadokya Turizm");
        await AddProjectAsync(tenantId, "Kapadokya Müze");
        await AddProjectAsync(tenantId, "Göbeklitepe");
        await AddProjectAsync(tenantId, "Göbeklitepe Çevre");
        using var session = As(tenantId, userId);

        var which = await AskAsync("kapadokyanın bütçesi");
        which.Outcome.ShouldBe(AssistantOutcome.Candidates);
        which.Options.Count.ShouldBe(2);
        which.Options.ShouldAllBe(o => o.Key.EndsWith(":Budget"));

        (await AskAsync("kapadokya müzenin durumu")).Message.ShouldBe("Kapadokya Müze");
        (await AskAsync("göbeklitepe projesi")).Message.ShouldBe("Göbeklitepe");
    }

    [Fact]
    public async Task Gorev_fatura_ve_basvuru_da_sorulur()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var projectId = await AddProjectAsync(tenantId, "Kapadokya Turizm");
        var task = new TaskItem(Guid.NewGuid(), "Broşür çevirisi", projectId, startDate: DateTime.Today, dueDate: DateTime.Today.AddDays(3), assigneeId: userId, tenantId: tenantId);
        task.AssignNumber(4312);
        await InsertAsync(task);
        await InsertAsync(new Invoice(Guid.NewGuid(), tenantId, projectId, "FTR-2026-014", DateTime.Today, DateTime.Today.AddDays(7), 20, "TRY", default, null, null));
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var call = (await GetRequiredService<IRepository<GrantCall, Guid>>().GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
            await GetRequiredService<IRepository<GrantApplication, Guid>>().InsertAsync(new GrantApplication(Guid.NewGuid(), tenantId, call.Id), autoSave: true);
            await uow.CompleteAsync();
        }

        using var session = As(tenantId, userId);

        var byName = await AskAsync("broşür çevirisi görevi kimde");
        byName.Steps.ShouldHaveSingleItem().ShouldContain("kisi0");
        (await AskAsync("GRV-4312 ne durumda")).Message.ShouldContain("Broşür çevirisi");
        All(await AskAsync("GRV-4312 ne zaman bitiyor")).ShouldContain("3 gün kaldı");
        All(await AskAsync("bütçesi", byName.Context)).ShouldContain("tutulmuyor");

        var invoice = await AskAsync("FTR-2026-014 faturası ödendi mi");
        invoice.Message.ShouldBe("FTR-2026-014");
        All(invoice).ShouldContain("ödendi");
        All(await AskAsync("vadesi", invoice.Context)).ShouldContain("7 gün kaldı");

        var row = (await GetRequiredService<IGrantMyApplicationsAppService>().GetAsync()).Items.Single();
        var application = await AnswerAsync(new AssistantRecordRef(AssistantRecordRef.Grant, row.Id).ToKey(AssistantAspect.Status));
        application.Message.ShouldBe(row.GrantName);
        application.Action!.Url.ShouldContain(row.Id.ToString());
        application.Steps.ShouldAllBe(s => !s.Contains("Grants:") && !s.Contains("Assistant:"));
    }

    [Fact]
    public async Task Baska_kurumun_kaydinin_bilgisi_verilmez()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var (otherTenantId, _, _) = await CreateFirmAsync();
        var foreign = await AddProjectAsync(otherTenantId, "Yabancı Nemrut");
        using var session = As(tenantId, userId);

        var asked = await AskAsync("nemrut projesi ne durumda");
        (asked.Message + All(asked)).ShouldNotContain("Nemrut");
        asked.Records.ShouldBeEmpty();

        var reply = await AnswerAsync(new AssistantRecordRef(AssistantRecordRef.Project, foreign).ToKey(AssistantAspect.Status));
        reply.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        reply.Steps.ShouldBeEmpty();
        reply.Message.ShouldNotContain("Nemrut");
    }

    [Fact]
    public async Task Kayit_sorusu_denetim_kaydina_yazilmaz()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        await AddProjectAsync(tenantId, "Kapadokya Turizm");
        using var session = As(tenantId, userId);
        var auditing = GetRequiredService<IAuditingManager>();

        using (auditing.BeginScope())
        {
            (await AskAsync("kapadokya ne durumda")).IsLive.ShouldBeTrue();
            auditing.Current!.Log.Actions.ShouldAllBe(a => !a.Parameters.Contains("kapadokya", StringComparison.OrdinalIgnoreCase));
        }
    }
}

/// <summary>Bütçe ve gizli görev, ekrandaki yetki kuralına uyar.</summary>
public class AssistantRecordPermission_Tests : AssistantRecordTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Projects.ViewBudget, PlatformPermissions.Projects.ManageTeam);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Yetkisi_olmayana_butce_ve_gizli_gorev_soylenmez()
    {
        var (tenantId, userId, colleagueId) = await CreateFirmAsync();
        var id = await AddProjectAsync(tenantId, "Kapadokya Turizm", budget: 250000);
        var hidden = new TaskItem(Guid.NewGuid(), "Gizli pazarlık", id, startDate: DateTime.Today, dueDate: DateTime.Today.AddDays(1), assigneeId: colleagueId, isPrivate: true, tenantId: tenantId);
        hidden.AssignNumber(77);
        await InsertAsync(hidden);
        using var session = As(tenantId, userId);

        var budget = await AskAsync("kapadokya projesinin bütçesi");
        budget.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        budget.Steps.ShouldBeEmpty();
        budget.Message.ShouldNotContain("250");

        var tasks = await AskAsync("peki görevleri", budget.Context);
        tasks.IsLive.ShouldBeTrue();
        All(tasks).ShouldNotContain("pazarlık");
        tasks.Options.ShouldNotContain(o => o.Key.EndsWith(":Budget"));

        var secret = await AskAsync("GRV-77 ne durumda");
        secret.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        secret.Steps.ShouldBeEmpty();
        secret.Message.ShouldNotContain("pazarlık");
    }
}
