using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Features;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Notifications;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Storage;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.FeatureManagement;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Sözleşmeden proje planı: yükleme, taslak, onayla projenin kurulması.</summary>
public class GrantContractPlan_Tests : PlatformWebTestBase
{
    private static readonly DateTime Start = new(2027, 1, 4);
    private static readonly DateTime End = new(2028, 1, 3);

    private readonly IGrantContractAppService _contracts;
    private readonly ICurrentTenant _currentTenant;

    public GrantContractPlan_Tests()
    {
        _contracts = GetRequiredService<IGrantContractAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    /// <summary>İzni reddedilecek kadar dar bir rol: yalnız proje oluşturma izni yok.</summary>
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Projects.Create);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    internal static async Task<(Guid TenantId, Guid ApplicationId)> SetupAsync(
        IServiceProvider services, GrantDecisionOutcome? outcome = GrantDecisionOutcome.Onaylandi)
    {
        using var uow = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var tenant = await services.GetRequiredService<ITenantManager>().CreateAsync("Sozlesme-" + Guid.NewGuid().ToString("N")[..6]);
        await services.GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var grant = new Grant(Guid.NewGuid(), "Sözleşmeli program", "Kurum", 1_000_000m, 0);
        await services.GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "2026/2", GrantCallStatus.Kapandi);
        await services.GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);

        var application = new GrantApplication(Guid.NewGuid(), tenant.Id, call.Id);
        application.Submit(DateTime.Now);
        await services.GetRequiredService<IRepository<GrantApplication, Guid>>().InsertAsync(application, autoSave: true);
        if (outcome.HasValue)
        {
            await services.GetRequiredService<IRepository<GrantDecision, Guid>>().InsertAsync(new GrantDecision(
                Guid.NewGuid(), tenant.Id, application.Id, outcome.Value, DateTime.Today, null, null), autoSave: true);
        }
        await uow.CompleteAsync();
        return (tenant.Id, application.Id);
    }

    private Task<(Guid TenantId, Guid ApplicationId)> SetupAsync(GrantDecisionOutcome? outcome = GrantDecisionOutcome.Onaylandi)
        => SetupAsync(Services, outcome);

    /// <summary>Üst kalem bilerek listede altından SONRA gelir; toplam 600.000 EUR.</summary>
    private static SaveGrantContractInput Draft(Guid applicationId, string? stamp = null) => new()
    {
        ApplicationId = applicationId,
        ConcurrencyStamp = stamp,
        ContractNo = "2026-417",
        SignedOn = new DateTime(2026, 12, 10),
        StartDate = Start,
        EndDate = End,
        Currency = "EUR",
        TotalBudget = 600_000m,
        GrantAmount = 450_000m,
        CurrentStep = 3,
        Plan = new GrantContractPlanDto
        {
            BudgetLines =
            [
                new() { Key = "b2", ParentKey = "b1", Name = "Araştırmacı", Amount = 200_000m, GrantAmount = 150_000m },
                new() { Key = "b1", Name = "Personel", Amount = 100_000m },
                new() { Key = "b3", Name = "Makine", Amount = 300_000m, Source = new() { FileId = Guid.NewGuid(), Page = 4, Confidence = 80, Excerpt = "Makine alımı" } }
            ],
            WorkSteps =
            [
                new() { Key = "s1", Name = "Hazırlık", StartDate = Start, EndDate = Start.AddMonths(3) },
                new() { Key = "s2", Name = "Uygulama", StartDate = Start.AddMonths(3), EndDate = End }
            ],
            Tasks =
            [
                new() { Key = "t1", Title = "Makine siparişi", DueDate = Start.AddMonths(5), WorkStepKey = "s2", BudgetLineKey = "b3" },
                new() { Key = "t2", Title = "Açılış toplantısı" }
            ]
        }
    };

    private Task<GrantContractDto> RegisterAsync(Guid applicationId, GrantContractFileKind kind = GrantContractFileKind.Sozlesme)
        => RegisterAsync(applicationId, stamp: null, kind);

    private Task<GrantContractDto> RegisterAsync(
        Guid applicationId, string? stamp, GrantContractFileKind kind = GrantContractFileKind.Sozlesme)
        => _contracts.RegisterFileAsync(new RegisterGrantContractFileInput
        {
            ApplicationId = applicationId, Kind = kind, ConcurrencyStamp = stamp,
            StoredFileName = Guid.NewGuid() + ".pdf", OriginalFileName = "sozlesme.pdf", SizeBytes = 10
        });

    private async Task<string?> StampAsync(Guid applicationId) => (await _contracts.GetAsync(applicationId)).ConcurrencyStamp;

    /// <summary>Onaya hazır taslak; son damgayı döner.</summary>
    private async Task<string> ReadyAsync(Guid applicationId)
        => (await _contracts.SaveAsync(Draft(applicationId, (await RegisterAsync(applicationId)).ConcurrencyStamp))).ConcurrencyStamp!;

    private async Task<GrantContractApprovalResultDto> ApproveAsync(Guid applicationId, string? reason = null, string? stamp = null)
        => await _contracts.ApproveAsync(new ApproveGrantContractInput
        {
            ApplicationId = applicationId, ProjectName = " Üretim hattı ", DifferenceReason = reason,
            ConcurrencyStamp = stamp ?? await StampAsync(applicationId)
        });

    private sealed record Stored(Project[] Projects, ProjectBudgetLine[] Lines, ProjectWorkStep[] Steps, TaskItem[] Tasks, GrantApplication Application);

    private async Task<Stored> ReadAsync(Guid tenantId, Guid applicationId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        using (_currentTenant.Change(tenantId))
        {
            return new Stored(
                (await GetRequiredService<IRepository<Project, Guid>>().GetListAsync()).ToArray(),
                (await GetRequiredService<IRepository<ProjectBudgetLine, Guid>>().GetListAsync()).OrderBy(l => l.Order).ToArray(),
                (await GetRequiredService<IRepository<ProjectWorkStep, Guid>>().GetListAsync()).OrderBy(s => s.Order).ToArray(),
                (await GetRequiredService<IRepository<TaskItem, Guid>>().GetListAsync()).OrderBy(t => t.Number).ToArray(),
                await GetRequiredService<IRepository<GrantApplication, Guid>>().GetAsync(applicationId));
        }
    }

    [Fact]
    public async Task Taslak_kaydedilir_yeniden_okunur_projeye_hicbir_sey_yazilmaz()
    {
        var (tenantId, applicationId) = await SetupAsync();
        using (_currentTenant.Change(tenantId))
        {
            (await _contracts.GetAsync(applicationId)).Id.ShouldBeNull("okumak kayıt açmaz");
            await ReadyAsync(applicationId);

            var dto = await _contracts.GetAsync(applicationId);
            dto.CanWrite.ShouldBeTrue();
            dto.Status.ShouldBe(GrantContractStatus.Taslak);
            dto.CurrentStep.ShouldBe(3);
            dto.ContractNo.ShouldBe("2026-417");
            dto.Currency.ShouldBe("EUR");
            dto.Files.Single().OriginalFileName.ShouldBe("sozlesme.pdf");
            dto.Plan.BudgetTotal.ShouldBe(600_000m);
            dto.Plan.BudgetLines.Select(l => l.Key).ShouldBe(["b2", "b1", "b3"]);
            dto.Plan.BudgetLines[2].Source!.Excerpt.ShouldBe("Makine alımı");
            dto.Plan.Tasks[0].BudgetLineKey.ShouldBe("b3");
            dto.SuggestedProjectName.ShouldBe("Sözleşmeli program");
        }

        var stored = await ReadAsync(tenantId, applicationId);
        (stored.Projects.Length + stored.Lines.Length + stored.Steps.Length + stored.Tasks.Length).ShouldBe(0);
        stored.Application.ProjectId.ShouldBeNull();
    }

    /// <summary>Firma, proje oluşturma izni olmadan onaylar; projedeki sayılar taslakla birebir aynıdır.</summary>
    [Fact]
    public async Task Firma_onaylar_proje_taslakla_ayni_kurulur()
    {
        var (tenantId, applicationId) = await SetupAsync();
        GrantContractApprovalResultDto result;
        using (_currentTenant.Change(tenantId))
        {
            result = await ApproveAsync(applicationId, stamp: await ReadyAsync(applicationId));
        }
        (result.BudgetLineCount, result.WorkStepCount, result.TaskCount).ShouldBe((3, 2, 2));

        var stored = await ReadAsync(tenantId, applicationId);
        var project = stored.Projects.Single();
        project.Id.ShouldBe(result.ProjectId);
        project.TenantId.ShouldBe(tenantId);
        project.Name.ShouldBe("Üretim hattı");
        project.Code.ShouldBe(result.ProjectCode);
        project.Currency.ShouldBe("EUR");
        project.TotalBudget.ShouldBe(600_000m);
        project.SupportRatePercent.ShouldBe(75m, "oran yazılmadıysa hibe / toplam");
        project.StartDate.ShouldBe(Start);
        project.EndDate.ShouldBe(End);
        project.CategoryId.ShouldBe(ProjectCategoryConsts.SystemIds.GrantProject);

        stored.Lines.Select(l => (l.Code, l.Name, l.ApprovedAmount)).ShouldBe(
            [("01", "Araştırmacı", 200_000m), ("02", "Personel", 100_000m), ("03", "Makine", 300_000m)]);
        stored.Lines[0].ParentId.ShouldBe(stored.Lines[1].Id);
        stored.Lines[0].GrantAmount.ShouldBe(150_000m);
        stored.Lines.ShouldAllBe(l => l.SourceGrantLineId == null && l.ProjectId == project.Id && l.TenantId == tenantId);

        stored.Steps.Select(s => s.Name).ShouldBe(["Hazırlık", "Uygulama"]);
        stored.Steps[1].EndDate.ShouldBe(End);

        var order = stored.Tasks[0];
        order.Title.ShouldBe("Makine siparişi");
        order.DueDate.ShouldBe(Start.AddMonths(5));
        order.StartDate.ShouldBe(Start.AddMonths(3), "görev onay gününde değil iş adımıyla başlar");
        order.WorkStepId.ShouldBe(stored.Steps[1].Id);
        order.BudgetLineId.ShouldBe(stored.Lines[2].Id);
        stored.Tasks[1].StartDate.ShouldBe(Start);
        stored.Tasks.Select(t => t.Number).Distinct().Count().ShouldBe(2);

        stored.Application.ProjectId.ShouldBe(project.Id);
        stored.Application.Stage.ShouldBe(GrantApplicationStage.Onay);

        using (_currentTenant.Change(tenantId))
        {
            var dto = await _contracts.GetAsync(applicationId);
            dto.Status.ShouldBe(GrantContractStatus.Onaylandi);
            dto.ApprovedByRole.ShouldBe(GrantPartyRole.Firma);
            dto.CanWrite.ShouldBeFalse();
            dto.ProjectId.ShouldBe(project.Id);
        }

        // Danışman ancak dosyayı açarsa görürdü: firma onaylayınca haber verilir.
        using (_currentTenant.Change(null))
        {
            (await GetRequiredService<IRepository<Notification, Guid>>().GetListAsync(
                n => n.Type == NotificationType.GrantProjectPlanApproved && n.EntityId == applicationId)).ShouldNotBeEmpty();
        }
    }

    [Fact]
    public async Task Danisman_onaylar_proje_kurumun_olur_ikinci_onay_ve_degisiklik_reddedilir()
    {
        var (tenantId, applicationId) = await SetupAsync();
        await ReadyAsync(applicationId);
        await ApproveAsync(applicationId);

        (await Should.ThrowAsync<BusinessException>(() => ApproveAsync(applicationId)))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractLocked);
        (await Should.ThrowAsync<BusinessException>(() => _contracts.SaveAsync(Draft(applicationId))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractLocked);
        (await Should.ThrowAsync<BusinessException>(() => RegisterAsync(applicationId)))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractLocked);

        (await ReadAsync(tenantId, applicationId)).Projects.Single().TenantId.ShouldBe(tenantId);
        (await _contracts.GetAsync(applicationId)).ApprovedByRole.ShouldBe(GrantPartyRole.Danisman);
    }

    [Fact]
    public async Task Baskasinin_kaydi_ezilmez_eski_taslak_onaylanamaz()
    {
        var (tenantId, applicationId) = await SetupAsync();
        var stamp = await ReadyAsync(applicationId);

        var other = Draft(applicationId, stamp);
        other.ContractNo = "Danışmanın yazdığı";
        await _contracts.SaveAsync(other);

        using (_currentTenant.Change(tenantId))
        {
            await Should.ThrowAsync<AbpDbConcurrencyException>(() => _contracts.SaveAsync(Draft(applicationId, stamp)));
            await Should.ThrowAsync<AbpDbConcurrencyException>(() => ApproveAsync(applicationId, stamp: stamp));
            await Should.ThrowAsync<AbpDbConcurrencyException>(() => RegisterAsync(applicationId, stamp));
            // Damgasız kayıt "açtığımda taslak yoktu" demektir; arada açılanın üstüne yazmaz.
            await Should.ThrowAsync<AbpDbConcurrencyException>(() => _contracts.SaveAsync(Draft(applicationId)));
            (await _contracts.GetAsync(applicationId)).ContractNo.ShouldBe("Danışmanın yazdığı");
        }
        (await ReadAsync(tenantId, applicationId)).Projects.ShouldBeEmpty();
    }

    [Fact]
    public async Task Eksik_ya_da_tutmayan_plan_onaylanmaz()
    {
        var (tenantId, applicationId) = await SetupAsync();

        await _contracts.SaveAsync(Draft(applicationId));
        (await Should.ThrowAsync<BusinessException>(() => ApproveAsync(applicationId)))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractFileRequired);

        var stamp = (await RegisterAsync(applicationId, await StampAsync(applicationId))).ConcurrencyStamp;
        var different = Draft(applicationId, stamp);
        different.TotalBudget = 650_000m;
        await _contracts.SaveAsync(different);
        (await Should.ThrowAsync<BusinessException>(() => ApproveAsync(applicationId)))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractDifferenceReasonRequired);
        (await ReadAsync(tenantId, applicationId)).Projects.ShouldBeEmpty();

        await ApproveAsync(applicationId, reason: "Öngörülemeyen giderler dağıtılmadı.");
        // Projenin bütçesi sözleşmedeki tutardır, kalem toplamı değil.
        (await ReadAsync(tenantId, applicationId)).Projects.Single().TotalBudget.ShouldBe(650_000m);
    }

    /// <summary>Karar taslak sürerken redde dönebilir; itiraz kabul edilirse plan kaldığı yerden sürer.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(GrantDecisionOutcome.Reddedildi)]
    public async Task Olumlu_karar_yoksa_plan_acilmaz(GrantDecisionOutcome? outcome)
    {
        var (_, applicationId) = await SetupAsync(outcome);

        (await Should.ThrowAsync<BusinessException>(() => _contracts.SaveAsync(Draft(applicationId))))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantContractDecisionRequired);
        (await _contracts.GetAsync(applicationId)).Id.ShouldBeNull();
    }

    [Fact]
    public async Task Baska_kurumun_sozlesmesi_acilmaz()
    {
        var (_, applicationId) = await SetupAsync();
        var fileId = (await RegisterAsync(applicationId)).Files.Single().Id;
        var (otherTenant, _) = await SetupAsync();

        using (_currentTenant.Change(otherTenant))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => _contracts.GetAsync(applicationId));
            await Should.ThrowAsync<EntityNotFoundException>(() => _contracts.SaveAsync(Draft(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => ApproveAsync(applicationId));
            await Should.ThrowAsync<EntityNotFoundException>(() => RegisterAsync(applicationId));
            await Should.ThrowAsync<EntityNotFoundException>(() => _contracts.GetFileRefAsync(fileId));
            await Should.ThrowAsync<EntityNotFoundException>(() => _contracts.RemoveFileAsync(fileId, null));
        }
    }

    /// <summary>Paketin proje sınırı elle proje açmayı durdurur, sözleşmesi imzalanmış işi durdurmaz.</summary>
    [Fact]
    public async Task Paketin_proje_siniri_onayi_durdurmaz()
    {
        var (tenantId, applicationId) = await SetupAsync();
        await GetRequiredService<IFeatureManager>().SetForTenantAsync(tenantId, PlatformFeatures.MaxProjects, "0");

        using (_currentTenant.Change(tenantId))
        {
            await ReadyAsync(applicationId);
            await ApproveAsync(applicationId);
        }
        (await ReadAsync(tenantId, applicationId)).Projects.Length.ShouldBe(1);
    }

    /// <summary>Firma da danışman da aynı sihirbazı görür; onaydan sonra yerini sözleşme özeti alır.</summary>
    [Fact]
    public async Task Sihirbaz_iki_tarafa_acilir_onaydan_sonra_sozlesme_gorunur()
    {
        var (tenantId, applicationId) = await SetupAsync();
        var url = $"/Grants/File?id={applicationId}&section=ProjePlani";

        async Task<string> FirmPageAsync()
        {
            var html = string.Empty;
            await WithTenantClientAsync(tenantId, async client => html = await client.GetStringAsync(url));
            return html;
        }

        foreach (var html in new[] { await GetResponseAsStringAsync(url), await FirmPageAsync() })
        {
            html.ShouldContain("id=\"GrantPlan\"");
            html.ShouldNotContain("/Grants/Convert");
            html.ShouldNotContain("Grants:Plan:");
        }

        await ReadyAsync(applicationId);
        await ApproveAsync(applicationId);

        foreach (var html in new[] { await GetResponseAsStringAsync(url), await FirmPageAsync() })
        {
            html.ShouldNotContain("id=\"GrantPlan\"");
            html.ShouldContain("id=\"GrantContract\"");
            html.ShouldContain("2026-417");
            html.ShouldContain("04.01.2027");
            html.ShouldContain("600.000,00 EUR");
            html.ShouldContain("/Projects/ProjectDetails/");
            html.ShouldNotContain("Grants:Plan:");
        }

        // Yürütme ekranı başvurunun açıldığı günü değil sözleşmedeki tarihleri gösterir.
        var implementation = await GetRequiredService<IGrantImplementationAppService>().GetAsync(applicationId);
        implementation.ContractStart.ShouldBe(Start);
        implementation.ContractEnd.ShouldBe(End);
    }

    [Fact]
    public async Task Dosya_yuklenir_indirilir_kaldirilir_diskte_kalmaz()
    {
        var (tenantId, applicationId) = await SetupAsync();
        var (otherTenant, _) = await SetupAsync();
        var uploads = Path.GetDirectoryName(GetRequiredService<IUploadedFileRootFolderProvider>().ResolveSafePath("x.pdf"))!;
        int Count() => Directory.Exists(uploads) ? Directory.GetFiles(uploads).Length : 0;
        var before = Count();

        Guid fileId = default;
        await WithTenantClientAsync(tenantId, async client =>
        {
            var token = await GrantProgramFile_Tests.TokenAsync(client);
            var response = await PostAsync(client, "UploadContractFile", applicationId, token, withFile: true);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
            json.ToString().ShouldNotContain("storedFileName", Case.Insensitive);
            fileId = json.GetProperty("files")[0].GetProperty("id").GetGuid();
            Count().ShouldBe(before + 1);

            var download = await client.GetAsync($"/Grants/File?handler=ContractFile&fileId={fileId}");
            download.StatusCode.ShouldBe(HttpStatusCode.OK);
            download.Content.Headers.ContentType!.MediaType.ShouldBe("application/octet-stream");
            (await download.Content.ReadAsByteArrayAsync()).ShouldBe([1, 2, 3]);
        });

        await WithTenantClientAsync(otherTenant, async client =>
        {
            (await client.GetAsync($"/Grants/File?handler=ContractFile&fileId={fileId}")).IsSuccessStatusCode.ShouldBeFalse();

            // Kaydı açılamayan yükleme diskte sahipsiz dosya bırakmaz.
            var token = await GrantProgramFile_Tests.TokenAsync(client);
            (await PostAsync(client, "UploadContractFile", applicationId, token, withFile: true)).IsSuccessStatusCode.ShouldBeFalse();
            Count().ShouldBe(before + 1);
        });

        await WithTenantClientAsync(tenantId, async client =>
        {
            var token = await GrantProgramFile_Tests.TokenAsync(client);
            string stamp;
            using (_currentTenant.Change(tenantId)) { stamp = (await StampAsync(applicationId))!; }
            var response = await PostAsync(client, "RemoveContractFile", applicationId, token, withFile: false,
                ("fileId", fileId.ToString()), ("concurrencyStamp", stamp));
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            Count().ShouldBe(before);
        });
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string handler, Guid applicationId, string token, bool withFile, params (string Name, string Value)[] fields)
    {
        using var content = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" }, { new StringContent("0"), "kind" }
        };
        if (withFile)
        {
            content.Add(new ByteArrayContent([1, 2, 3]), "file", "sozlesme.pdf");
        }
        foreach (var (name, value) in fields)
        {
            content.Add(new StringContent(value), name);
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/Grants/File?handler={handler}&id={applicationId}") { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(request);
    }
}
