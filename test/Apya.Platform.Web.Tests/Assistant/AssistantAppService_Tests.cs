using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Search;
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

/// <summary>Apya Asistan'ın cevap basamakları (APL-1223): her sorunun bir karşılığı olur.</summary>
public class AssistantAppService_Tests : PlatformWebTestBase
{
    private IAssistantAppService Service => GetRequiredService<IAssistantAppService>();

    private Task<AssistantReplyDto> AskAsync(string text, string? context = null, string? page = null)
        => Service.AskAsync(new AskAssistantInput { Text = text, Context = context, Page = page });

    [Fact]
    public async Task Hatali_yazilan_soru_dogrudan_cevaplanir()
    {
        var reply = await AskAsync("fatra nasl eklrim");

        reply.Outcome.ShouldBe(AssistantOutcome.Answer);
        reply.Corrected.ShouldBeTrue();
        reply.Steps.Count.ShouldBeGreaterThan(1);
        reply.Action!.Url.ShouldBe("/Invoices/CreateModal");
        reply.Action.IsModal.ShouldBeTrue();
        reply.Options.ShouldContain(o => o.Key == "IncomeCreate");
    }

    [Fact]
    public async Task Belirsiz_soruda_adaylar_sorulur()
    {
        var reply = await AskAsync("görev");

        reply.Outcome.ShouldBe(AssistantOutcome.Candidates);
        reply.Options.Count.ShouldBeInRange(2, 3);
        reply.Action.ShouldBeNull();
    }

    [Fact]
    public async Task Cevabi_olmayan_istekte_konunun_sorulari_ve_sayfasi_gelir()
    {
        var reply = await AskAsync("faturayı nasıl kopyalarım");

        reply.Outcome.ShouldBe(AssistantOutcome.Topic);
        reply.Action!.Url.ShouldBe("/Invoices");
        reply.Options.ShouldContain(o => o.Key == "InvoiceCreate");
    }

    [Fact]
    public async Task Yeri_sorulan_konunun_sayfasi_dugme_olarak_gelir()
    {
        var reply = await AskAsync("faturalar nerede");

        reply.Outcome.ShouldBe(AssistantOutcome.Candidates);
        reply.Action!.Url.ShouldBe("/Invoices");
        reply.Options.ShouldContain(o => o.Key == "InvoiceCreate");
    }

    /// <summary>Uygulamada olmayan iş de cevaplanır: kullanıcı olmayan düğmeyi aramasın.</summary>
    [Fact]
    public async Task Uygulamada_olmayan_is_dugmesiz_cevaplanir()
    {
        var reply = await AskAsync("giderleri excele aktarmak istiyorum");

        reply.Outcome.ShouldBe(AssistantOutcome.Answer);
        reply.Steps.ShouldNotBeEmpty();
        reply.Action.ShouldBeNull();
    }

    [Fact]
    public async Task Taninmayan_soru_da_karsiliksiz_kalmaz()
    {
        var reply = await AskAsync("kahve makinesi bozuldu");

        reply.Outcome.ShouldBe(AssistantOutcome.Unknown);
        reply.Message.ShouldNotBeNullOrWhiteSpace();
        reply.Options.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Takip_sorusu_onceki_konudan_devam_eder()
    {
        var first = await AskAsync("fatura nasıl eklerim");
        var second = await AskAsync("peki nasıl silerim", first.Context);

        second.Outcome.ShouldBe(AssistantOutcome.Answer);
        second.Message.ShouldContain("iptal");
        second.Action!.Url.ShouldBe("/Invoices");
    }

    [Fact]
    public async Task Bulunulan_sayfa_eksik_konuyu_tamamlar()
    {
        (await AskAsync("nasıl eklerim", page: "/Invoices")).Action!.Url.ShouldBe("/Invoices/CreateModal");

        // Cümlede konu varsa sayfanın hükmü yoktur.
        (await AskAsync("gider nasıl eklerim", page: "/Invoices")).Action!.Url.ShouldBe("/Expenses/CreateModal");
    }

    [Fact]
    public async Task Istemciden_gelen_bozuk_baglam_yok_sayilir()
    {
        var reply = await AskAsync("nasıl silerim", context: "Delete,999,Olmayan,<b>");

        reply.Outcome.ShouldNotBe(AssistantOutcome.Answer);
    }

    [Fact]
    public async Task Acilis_onerilerinde_sayfanin_sorulari_once_gelir()
    {
        (await Service.GetStartAsync("/Invoices")).Options[0].Key.ShouldBe("InvoiceCreate");
        (await Service.GetStartAsync(null)).Options[0].Key.ShouldBe(AssistantCatalog.Starters[0]);
    }

    [Fact]
    public async Task Her_hazir_sorunun_cevabi_acilir()
    {
        foreach (var question in AssistantCatalog.All)
        {
            var reply = await Service.GetAnswerAsync(question.Key);

            reply.Outcome.ShouldBe(AssistantOutcome.Answer, question.Key);
            reply.Message.ShouldNotStartWith(AssistantQuestion.TitlePrefix);
            reply.Steps[0].ShouldNotStartWith(AssistantQuestion.AnswerPrefix);
            (reply.Action == null).ShouldBe(question.Url == null, question.Key);
            reply.Action?.Label.ShouldNotStartWith(AssistantQuestion.ActionPrefix);
        }

        (await Service.GetAnswerAsync("Olmayan")).Outcome.ShouldBe(AssistantOutcome.Unknown);
    }

    [Fact]
    public async Task Adi_gecen_kayit_bulunur_ve_soru_denetim_kaydina_yazilmaz()
    {
        var name = "Zeytindal" + Guid.NewGuid().ToString("N")[..6];
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(
                new Project(Guid.NewGuid(), null, null, name + " Tesisi", "Z-" + name[^4..], "Asistan testi"), autoSave: true);
            await uow.CompleteAsync();
        }

        var auditing = GetRequiredService<IAuditingManager>();
        using (auditing.BeginScope())
        {
            // Denetim: arama doğrudan çağrılınca kaydediliyor — yoksa aşağıdaki ölçüm hiçbir şey kanıtlamaz.
            await GetRequiredService<IRecordSearchAppService>().SearchAsync(name);
            auditing.Current!.Log.Actions.ShouldNotBeEmpty();
        }

        using (auditing.BeginScope())
        {
            var reply = await AskAsync(name + " nerede");

            reply.Records.ShouldContain(r => r.Title.Contains(name));
            auditing.Current!.Log.Actions.ShouldBeEmpty();
        }
    }
}

/// <summary>Kullanıcının açamayacağı ekran önerilmez, sorulursa nedeni söylenir.</summary>
public class AssistantPermission_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Invoices.Create, PlatformPermissions.Invoices.Default);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Yetkisiz_ekranin_cevabi_yerine_nedeni_soylenir()
    {
        var service = GetRequiredService<IAssistantAppService>();

        var reply = await service.AskAsync(new AskAssistantInput { Text = "fatura nasıl eklerim" });
        reply.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        reply.Action.ShouldBeNull();
        reply.Steps.ShouldBeEmpty();

        (await service.GetAnswerAsync("IncomeCreate")).Options.ShouldNotContain(o => o.Key == "InvoiceCreate");

        var topic = await service.AskAsync(new AskAssistantInput { Text = "faturayı nasıl kopyalarım" });
        topic.Action.ShouldBeNull();
        topic.Options.ShouldNotContain(o => o.Key == "InvoiceCreate");

        var page = await service.AskAsync(new AskAssistantInput { Text = "faturalar nerede" });
        page.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        page.Action.ShouldBeNull();
    }
}
