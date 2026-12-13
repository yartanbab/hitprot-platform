using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Grants;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>Canlı bilgi soruları (APL-1223, Faz 3): rakam, düğmenin açtığı ekranınkiyle aynıdır.</summary>
public abstract class AssistantLiveTestBase : PlatformWebTestBase
{
    protected static readonly string[] LiveKeys =
    {
        "OverdueTasks", "WeekTasks", "MyTasks", "ProjectsAtRisk",
        "GrantsSuitable", "MyApplications", "GrantDeadlines", "CompanyGaps"
    };

    protected async Task<(Guid TenantId, Guid UserId, Guid ColleagueId)> CreateFirmAsync()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("canli-" + suffix);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var users = GetRequiredService<IIdentityUserRepository>();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        for (var i = 0; i < ids.Length; i++)
        {
            await users.InsertAsync(
                new IdentityUser(ids[i], $"kisi{i}-{suffix}", $"kisi{i}-{suffix}@example.test", tenant.Id), autoSave: true);
        }

        await uow.CompleteAsync();
        return (tenant.Id, ids[0], ids[1]);
    }

    /// <summary>Uygulamada kiracıyı ara katman kurar; burada kullanıcıyla birlikte elle geçirilir.</summary>
    protected IDisposable As(Guid tenantId, Guid userId)
    {
        var tenant = GetRequiredService<ICurrentTenant>().Change(tenantId);
        var principal = GetRequiredService<ICurrentPrincipalAccessor>().Change(
            new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(AbpClaimTypes.UserId, userId.ToString()),
                new Claim(AbpClaimTypes.TenantId, tenantId.ToString())
            }, "Test")));
        return new DisposeAction(() => { principal.Dispose(); tenant.Dispose(); });
    }

    protected async Task<AssistantReplyDto> AnswerAsync(string key)
        => await GetRequiredService<IAssistantAppService>().GetAnswerAsync(key);
}

public class AssistantLiveAnswers_Tests : AssistantLiveTestBase
{
    private async Task AddTasksAsync(Guid tenantId, params (string Title, int DueInDays, Guid Assignee)[] tasks)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        foreach (var (title, days, assignee) in tasks)
        {
            await GetRequiredService<IRepository<TaskItem, Guid>>().InsertAsync(
                new TaskItem(Guid.NewGuid(), title, startDate: DateTime.Today.AddDays(-40), dueDate: DateTime.Today.AddDays(days), assigneeId: assignee, tenantId: tenantId),
                autoSave: true);
        }

        await uow.CompleteAsync();
    }

    [Fact]
    public async Task Geciken_gorevde_yalniz_kendi_gorevleri_en_eskiden_baslayarak_sayilir()
    {
        var (tenantId, userId, colleagueId) = await CreateFirmAsync();
        var (otherTenantId, otherUserId, _) = await CreateFirmAsync();
        await AddTasksAsync(tenantId,
            ("Dün biten", -1, userId), ("En eski", -9, userId), ("Üç gün", -3, userId), ("Beş gün", -5, userId),
            ("Bugün biten", 0, userId), ("Arkadaşın", -20, colleagueId));
        await AddTasksAsync(otherTenantId, ("Başka kurum", -30, otherUserId));

        using (As(tenantId, userId))
        {
            var reply = await AnswerAsync("OverdueTasks");

            reply.IsLive.ShouldBeTrue();
            reply.Steps.Count.ShouldBe(6); // özet + 3 görev + "1 tane daha" + kurum toplamı
            reply.Steps[0].ShouldContain("4");
            reply.Steps[1].ShouldStartWith("En eski");
            reply.Steps[4].ShouldContain("1");
            reply.Steps[5].ShouldContain("toplam 5 görev");
            string.Join('|', reply.Steps).ShouldNotContain("Arkadaşın");
            string.Join('|', reply.Steps).ShouldNotContain("Başka kurum");
        }
    }

    [Fact]
    public async Task Hafta_ve_atanan_sayilari_gorev_ekraninin_sayaclariyla_ayni()
    {
        var (tenantId, userId, colleagueId) = await CreateFirmAsync();
        await AddTasksAsync(tenantId,
            ("Geçmiş", -1, userId), ("Bugün", 0, userId), ("Yedinci gün", 7, userId), ("Sekizinci gün", 8, userId),
            ("Arkadaşın haftası", 2, colleagueId));

        using (As(tenantId, userId))
        {
            var summary = await GetRequiredService<ITaskAppService>().GetSummaryAsync(new GetTasksInput());
            summary.DueIn7Days.ShouldBe(3);
            summary.AssignedToMe.ShouldBe(4);

            var week = await AnswerAsync("WeekTasks");
            week.Steps[0].ShouldContain("2 görev");
            week.Steps[1].ShouldStartWith("Bugün");
            week.Steps[^1].ShouldContain($"toplam {summary.DueIn7Days} görev");

            var mine = await AnswerAsync("MyTasks");
            mine.Steps[0].ShouldContain($"{summary.AssignedToMe} açık görev");
            mine.Steps[1].ShouldContain("1");
        }
    }

    [Fact]
    public async Task Hibe_cevaplari_hibe_ekranlarinin_servisleriyle_ayni()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var call = (await GetRequiredService<IRepository<GrantCall, Guid>>().GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
            await GetRequiredService<IRepository<GrantApplication, Guid>>()
                .InsertAsync(new GrantApplication(Guid.NewGuid(), tenantId, call.Id), autoSave: true);
            await uow.CompleteAsync();
        }

        using (As(tenantId, userId))
        {
            var row = (await GetRequiredService<IGrantMyApplicationsAppService>().GetAsync()).Items.Single();
            var applications = await AnswerAsync("MyApplications");
            applications.Steps.Count.ShouldBe(2);
            applications.Steps[0].ShouldContain("1 başvuru");
            applications.Steps[1].ShouldStartWith(row.GrantName);
            applications.Steps[1].ShouldNotContain("Grants:");

            row.DaysRemaining.ShouldNotBeNull();
            (await AnswerAsync("GrantDeadlines")).Steps[0].ShouldContain($"({row.DaysRemaining} gün");

            var recommended = (await GetRequiredService<IGrantRecommendationAppService>().GetMyRecommendationsAsync()).Count;
            var suitable = await AnswerAsync("GrantsSuitable");
            if (recommended > 0) { suitable.Steps[0].ShouldContain($"{recommended} açık çağrı"); }
            else { suitable.Steps.Count.ShouldBe(1); }

            var gaps = await GetRequiredService<IFirmDataAppService>().GetMyGapsAsync();
            gaps.ShouldNotBeEmpty();
            (await AnswerAsync("CompanyGaps")).Steps[0].ShouldContain($"{gaps.Count} bilgi");
        }
    }

    [Fact]
    public async Task Riskli_proje_sayisi_projeler_ekraniyla_ayni()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(
                new Project(Guid.NewGuid(), tenantId, null, "Canlı bilgi projesi", "CB-1", "Asistan testi"), autoSave: true);
            await uow.CompleteAsync();
        }

        using (As(tenantId, userId))
        {
            var summary = await GetRequiredService<IProjectAppService>().GetProjectsSummaryAsync();
            summary.TotalCount.ShouldBe(1);

            var line = (await AnswerAsync("ProjectsAtRisk")).Steps.ShouldHaveSingleItem();
            line.ShouldContain(summary.AtRiskCount == 0 ? "toplam 1" : $"{summary.AtRiskCount} tanesi");
        }
    }

    [Fact]
    public async Task Bos_kurumda_da_her_soru_metinle_cevaplanir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();

        using (As(tenantId, userId))
        {
            foreach (var key in LiveKeys)
            {
                var reply = await AnswerAsync(key);

                reply.IsLive.ShouldBeTrue(key);
                reply.Steps.ShouldAllBe(s => !s.Contains("Assistant:") && !s.Contains("{0}"), key);
            }

            (await AnswerAsync("TaskCreate")).IsLive.ShouldBeFalse();
        }
    }
}

/// <summary>Canlı bilgi izin kapısını aşmaz.</summary>
public class AssistantLivePermission_Tests : AssistantLiveTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Tasks.Default, PlatformPermissions.Grants.Default);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Izni_olmayana_rakam_soylenmez()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();

        using (As(tenantId, userId))
        {
            foreach (var key in new[] { "OverdueTasks", "WeekTasks", "MyTasks", "GrantsSuitable", "MyApplications", "GrantDeadlines" })
            {
                var reply = await AnswerAsync(key);
                reply.Outcome.ShouldBe(AssistantOutcome.Forbidden, key);
                reply.Steps.ShouldBeEmpty(key);
            }

            // Kurumsal Veriler herkese açık; eksik listesi hibe izni ister: hazır metin kalır.
            var gaps = await AnswerAsync("CompanyGaps");
            gaps.Outcome.ShouldBe(AssistantOutcome.Answer);
            gaps.IsLive.ShouldBeFalse();
            gaps.Steps.ShouldNotBeEmpty();
        }
    }
}
