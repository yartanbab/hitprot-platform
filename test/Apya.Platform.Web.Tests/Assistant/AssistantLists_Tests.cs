using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Expenses;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Invoices;
using Apya.Platform.Permissions;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>"En uygun 3 hibe", "başka var mı", "ikincisi": sıralı liste ve satır bağlantıları (APL-1274).</summary>
public class AssistantLists_Tests : AssistantRecordTestBase
{
    private static string[] UrlsOf(AssistantReplyDto reply) => reply.Links.OrderBy(l => l.Step).Select(l => l.Url).ToArray();

    [Fact]
    public async Task Gorevde_devami_ikincisi_ve_ekip()
    {
        var (tenantId, userId, colleagueId) = await CreateFirmAsync();
        var projectId = await AddProjectAsync(tenantId, "Kapadokya Turizm");
        var ids = Enumerable.Range(1, 5).Select(_ => Guid.NewGuid()).ToArray();
        for (var i = 0; i < ids.Length; i++)
        {
            await InsertAsync(new TaskItem(ids[i], $"İş {i + 1}", projectId, startDate: DateTime.Today, dueDate: DateTime.Today.AddDays(i + 1), assigneeId: userId, tenantId: tenantId));
        }

        var theirs = Guid.NewGuid();
        await InsertAsync(new TaskItem(theirs, "Arkadaşın işi", projectId, startDate: DateTime.Today, dueDate: DateTime.Today, assigneeId: colleagueId, tenantId: tenantId));
        using var session = As(tenantId, userId);

        var first = await AskAsync("en acil iki işim hangisi");
        UrlsOf(first).ShouldBe(new[] { "/Tasks/Detail/" + ids[0], "/Tasks/Detail/" + ids[1] });

        var second = await AskAsync("ikincisi", first.Context);
        second.Message.ShouldContain("İş 2");
        All(await AskAsync("ne zaman bitiyor", second.Context)).ShouldContain("2 gün kaldı");
        All(await AskAsync("ikincisi ne zaman bitiyor", first.Context)).ShouldContain("2 gün kaldı");
        UrlsOf(await AskAsync("başka var mı", second.Context)).ShouldBe(new[] { "/Tasks/Detail/" + ids[2], "/Tasks/Detail/" + ids[3], "/Tasks/Detail/" + ids[4] });

        // "Devamını göster" düğmesi de aynı dilimi verir; liste bitince söyler.
        var more = await AnswerAsync(first.Options[0].Key);
        more.Links.Count.ShouldBe(3);
        var end = await AskAsync("başka var mı", more.Context);
        end.Links.ShouldBeEmpty();
        end.Steps.ShouldHaveSingleItem().ShouldContain("5");

        UrlsOf(await AskAsync("ekipteki en acil 1 görev")).ShouldBe(new[] { "/Tasks/Detail/" + theirs });
    }

    [Fact]
    public async Task Fatura_gider_ve_proje_tutara_gore_siralanir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var small = await AddProjectAsync(tenantId, "Küçük Proje", budget: 1000);
        var big = await AddProjectAsync(tenantId, "Büyük Proje", budget: 90000);
        var old = new Invoice(Guid.NewGuid(), tenantId, small, "FTR-1", DateTime.Today.AddDays(-40), DateTime.Today.AddDays(-10), 20, "TRY", default, null, null);
        var recent = new Invoice(Guid.NewGuid(), tenantId, small, "FTR-2", DateTime.Today, DateTime.Today.AddDays(20), 20, "TRY", default, null, null);
        await InsertAsync(old);
        await InsertAsync(recent);
        // Sıra ₺ karşılığına (BookAmount) göredir; onu gider servisi doldurur, burada kayıt doğrudan eklenir.
        var cheap = new Expense(Guid.NewGuid(), "Kırtasiye", 100, null, DateTime.Today, tenantId: tenantId) { BookAmount = 100 };
        var dear = new Expense(Guid.NewGuid(), "Salon", 5000, null, DateTime.Today.AddDays(-3), tenantId: tenantId) { BookAmount = 5000 };
        await InsertAsync(cheap);
        await InsertAsync(dear);
        using var session = As(tenantId, userId);

        UrlsOf(await AskAsync("bütçesi en yüksek proje hangisi")).ShouldBe(new[] { "/Projects/ProjectDetails/" + big });
        UrlsOf(await AskAsync("son 2 faturam")).ShouldBe(new[] { "/Invoices?invoiceId=" + recent.Id, "/Invoices?invoiceId=" + old.Id });

        var expense = await AskAsync("en pahalı gider");
        expense.Links.ShouldHaveSingleItem().Url.ShouldBe("/Expenses/EditModal?id=" + dear.Id);
        expense.Links[0].IsModal.ShouldBeTrue();
        expense.Steps[1].ShouldContain("5.000 TRY");

        // Gider "kolay"a göre sıralanamaz: söylenir, varsayılan sıra verilir.
        var refused = await AskAsync("en kolay 2 gider");
        refused.Steps[0].ShouldContain("sıralanamıyor");
        refused.Links.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Baska_kurumun_kaydi_listelenmez_bos_liste_soylenir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var (otherTenantId, _, _) = await CreateFirmAsync();
        await AddProjectAsync(otherTenantId, "Yabancı Nemrut", budget: 500);
        using var session = As(tenantId, userId);

        var reply = await AskAsync("en yeni 5 proje");
        reply.Links.ShouldBeEmpty();
        reply.Steps.ShouldHaveSingleItem().ShouldNotContain("Assistant:");
        All(reply).ShouldNotContain("Nemrut");
    }

    [Fact]
    public async Task Her_listenin_her_siralamasi_calisir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var projectId = await AddProjectAsync(tenantId, "Kapadokya Turizm", budget: 1000);
        await InsertAsync(new TaskItem(Guid.NewGuid(), "İş", projectId, startDate: DateTime.Today, dueDate: DateTime.Today.AddDays(1), assigneeId: userId, tenantId: tenantId));
        await InsertAsync(new Invoice(Guid.NewGuid(), tenantId, projectId, "FTR-1", DateTime.Today, DateTime.Today, 20, "TRY", default, null, null));
        await InsertAsync(new Expense(Guid.NewGuid(), "Salon", 5000, null, DateTime.Today, tenantId: tenantId));
        using var session = As(tenantId, userId);

        foreach (var (list, orders) in AssistantLists.Orders)
        {
            foreach (var order in orders)
            {
                var reply = await AnswerAsync(new AssistantListQuery(list, order, 0, 5).ToKey());
                reply.Outcome.ShouldBe(AssistantOutcome.Answer, $"{list} {order}");
                reply.Steps.Append(reply.Message).Concat(reply.Options.Select(o => o.Title))
                    .ShouldAllBe(s => !s.Contains("Assistant:") && !s.Contains("{0}") && !s.Contains("Grants:"), $"{list} {order}");
                reply.Context!.Length.ShouldBeLessThan(200);
            }
        }
    }
}

/// <summary>Test kurumuna çağrı önerilmez; öneri akışı sabit veriyle verilir.</summary>
public class AssistantListGrant_Tests : AssistantRecordTestBase
{
    private static readonly GrantRecommendationDto[] Calls =
    {
        Call("Birinci Destek", score: 90, days: 40, amount: 1000, difficulty: 4),
        Call("İkinci Destek", score: 80, days: 5, amount: 9000, difficulty: 3),
        Call("Üçüncü Destek", score: 70, days: 90, amount: 500, difficulty: 1),
        Call("Dördüncü Destek", score: 60, days: 20, amount: 7000, difficulty: 2)
    };

    private static GrantRecommendationDto Call(string name, int score, int days, decimal amount, int difficulty) => new()
    {
        GrantCallId = Guid.NewGuid(), GrantName = name, Score = score, DaysRemaining = days, Deadline = DateTime.Today.AddDays(days),
        MaxAmount = amount, Difficulty = difficulty
    };

    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var grants = Substitute.For<IGrantRecommendationAppService>();
        grants.GetMyRecommendationsAsync().Returns(_ => Calls.ToList());
        services.Replace(ServiceDescriptor.Singleton(grants));
    }

    [Fact]
    public async Task En_uygunlar_onerilenlerin_sirasiyla_ve_baglantiyla_gelir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var suitable = await AskAsync("uygun hibeler");
        suitable.Links.Count.ShouldBe(3);
        suitable.Context!.ShouldContain("#Grants:Best");

        var best = await AskAsync("en uygun 3 tanesi hanigis", suitable.Context);
        NamesOf(best).ShouldBe(new[] { "Birinci", "İkinci", "Üçüncü" });
        best.Steps[1].ShouldContain("%90 uyum");
        best.Links.Select(l => l.Url).ShouldBe(Calls.Take(3).Select(c => "/Grants/Detail?id=" + c.GrantCallId));
        best.Links.Select(l => l.Step).ShouldBe(new[] { 1, 2, 3 });

        NamesOf(await AskAsync("başka var mı", best.Context)).ShouldBe(new[] { "Dördüncü" });
        NamesOf(await AskAsync("hangisi en kolay", best.Context)).ShouldBe(new[] { "Üçüncü" });
        NamesOf(await AskAsync("son başvurusu en yakın 2 hibe")).ShouldBe(new[] { "İkinci", "Dördüncü" });
        NamesOf(await AskAsync("en çok para veren hibe hangisi")).ShouldBe(new[] { "İkinci" });
        NamesOf(await AskAsync("ikincisi", best.Context)).ShouldBe(new[] { "İkinci" });
        NamesOf(await AskAsync("hepsini göster", best.Context)).Length.ShouldBe(4);
    }

    private static string[] NamesOf(AssistantReplyDto reply)
        => reply.Links.Select(l => reply.Steps[l.Step].Split(' ')[0]).ToArray();
}

/// <summary>Liste, sayfasını göremeyene ya da tutarını göremeyene bilgi vermez.</summary>
public class AssistantListPermission_Tests : AssistantRecordTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Projects.ViewBudget, PlatformPermissions.Invoices.Default, PlatformPermissions.Expenses.Edit);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Yetkisi_olmayana_liste_ve_tutar_verilmez()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        var id = await AddProjectAsync(tenantId, "Kapadokya Turizm", budget: 250000);
        await InsertAsync(new Invoice(Guid.NewGuid(), tenantId, id, "FTR-1", DateTime.Today, DateTime.Today, 20, "TRY", default, null, null));
        await InsertAsync(new Expense(Guid.NewGuid(), "Salon", 5000, null, DateTime.Today, tenantId: tenantId));
        using var session = As(tenantId, userId);

        var invoices = await AskAsync("son 3 fatura");
        invoices.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        invoices.Steps.ShouldBeEmpty();
        invoices.Message.ShouldNotContain("FTR-1");

        var projects = await AskAsync("bütçesi en yüksek 3 proje");
        projects.Steps[0].ShouldContain("sıralanamıyor");
        All(projects).ShouldNotContain("250");

        // Düzenleyemeyen gideri görür, düzenleme penceresine yönlendirilmez.
        var expenses = await AskAsync("son 3 gider");
        All(expenses).ShouldContain("Salon");
        expenses.Links.ShouldBeEmpty();
    }
}
