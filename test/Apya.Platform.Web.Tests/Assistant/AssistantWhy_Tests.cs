using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Features;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>"Neden yapamıyorum" (APL-1271): işi durduran gerçek neden söylenir, bulunamazsa kesin konuşulmaz.</summary>
public class AssistantWhy_Tests : AssistantLiveTestBase
{
    private Task<AssistantReplyDto> AskAsync(string text, string? context = null)
        => GetRequiredService<IAssistantAppService>().AskAsync(new AskAssistantInput { Text = text, Context = context });

    private async Task SetFeatureAsync(Guid tenantId, string name, string value)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await GetRequiredService<IFeatureManager>().SetForTenantAsync(tenantId, name, value);
        await uow.CompleteAsync();
    }

    [Fact]
    public async Task Engel_yoksa_olasi_kurallar_ve_yapilisi_gelir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var reply = await AskAsync("neden faturayı silemiyorum");

        reply.Outcome.ShouldBe(AssistantOutcome.Explanation);
        reply.Steps[0].ShouldContain("olabilir");
        reply.Steps.ShouldContain(s => s.Contains("Ödemesi olan fatura iptal edilemez"));
        reply.Action!.Url.ShouldBe("/Invoices");
        reply.Options[0].Key.ShouldBe("InvoiceCancel");
    }

    [Fact]
    public async Task Salt_okunur_hesapta_kayit_isi_paketi_hibe_isi_kurali_soyler()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        await SetFeatureAsync(tenantId, PlatformFeatures.ReadOnly, "true");
        using var session = As(tenantId, userId);

        var expense = await AskAsync("gider ekleyemiyorum");
        expense.Steps[0].ShouldContain("salt okunur");
        expense.Action!.Url.ShouldBe("/Subscription");

        (await AskAsync("neden yapamıyorum")).Steps[0].ShouldContain("salt okunur");
        (await AskAsync("itiraz gönderemiyorum")).Steps.ShouldNotContain(s => s.Contains("salt okunur"));
    }

    [Fact]
    public async Task Dolan_paket_hakki_sayisiyla_soylenir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync(); // iki kullanıcı
        await SetFeatureAsync(tenantId, PlatformFeatures.MaxUsers, "2");
        using var session = As(tenantId, userId);

        var full = await AskAsync("kullanıcı ekleyemiyorum");
        full.Steps[0].ShouldContain("en fazla 2");
        full.Action!.Url.ShouldBe("/Subscription");

        (await AskAsync("yeni proje açamıyorum")).Steps[0].ShouldNotContain("hakkı doldu");
    }

    [Fact]
    public async Task Yapay_zeka_izni_kapaliysa_o_soylenir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var reply = await AskAsync("yapay zeka çalışmıyor");

        reply.Steps[0].ShouldContain("aktarım izni");
        reply.Action!.Url.ShouldBe("/CompanyProfile/Data");
    }

    [Fact]
    public async Task Soz_edilmeyen_is_onceki_cevaptan_anlasilir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var first = await AskAsync("proje nasıl oluşturulur");
        var why = await AskAsync("yapamıyorum", first.Context);

        why.Outcome.ShouldBe(AssistantOutcome.Explanation);
        why.Message.ShouldBe(first.Message);
        why.Steps.ShouldContain(s => s.Contains("proje kodu"));
    }

    [Fact]
    public async Task Is_anlasilmazsa_hangisi_diye_sorulur_ve_secilenin_nedeni_gelir()
    {
        var which = await AskAsync("neden yapamıyorum");
        which.Outcome.ShouldBe(AssistantOutcome.Candidates);
        which.Options.ShouldNotBeEmpty();

        var chosen = await AnswerAsync(which.Options[0].Key);
        chosen.Outcome.ShouldBe(AssistantOutcome.Explanation);

        var page = await AskAsync("faturaları göremiyorum");
        page.Action!.Url.ShouldBe("/Invoices");
        page.Options.ShouldAllBe(o => o.Key.StartsWith("Why:"));
    }

    [Fact]
    public async Task Selam_ve_terim_karsilik_bulur()
    {
        var hello = await AskAsync("merhaba", "Invoice,=InvoiceCreate");
        hello.Outcome.ShouldBe(AssistantOutcome.Start);
        hello.Message.ShouldStartWith("Merhaba");
        hello.Options.ShouldNotBeEmpty();

        (await AskAsync("merhaba fatura nasıl eklerim")).Action!.Url.ShouldBe("/Invoices/CreateModal");

        var term = await AskAsync("eş finansman ne demek");
        term.Outcome.ShouldBe(AssistantOutcome.Explanation);
        term.Message.ShouldBe("Eş finansman");
        term.Steps.Count.ShouldBe(2);
        (await AskAsync("teminat mektubu")).Outcome.ShouldBe(AssistantOutcome.Explanation);
    }

    [Fact]
    public async Task Her_sorunun_nedeni_acilir()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        foreach (var question in AssistantCatalog.All)
        {
            var reply = await AnswerAsync("Why:" + question.Key);

            reply.Outcome.ShouldBe(AssistantOutcome.Explanation, question.Key);
            reply.Steps.ShouldNotBeEmpty(question.Key);
            reply.Steps.ShouldAllBe(s => !s.StartsWith("Assistant:") && !s.StartsWith("Platform:"), question.Key);
        }
    }
}

/// <summary>Yetkisi olmayan kişiye eksik yetkinin adı söylenir.</summary>
public class AssistantWhyPermission_Tests : AssistantLiveTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(
            PlatformPermissions.Invoices.Delete, PlatformPermissions.Tasks.Delete, PlatformPermissions.TenantSettings.Default);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
        // Açıklayıcı izni ayrıca sorar; test barındırıcısı her izne "evet" der.
        services.Replace(ServiceDescriptor.Singleton(Substitute.For<IPermissionChecker>()));
    }

    [Theory]
    [InlineData("neden faturayı silemiyorum", "Faturalar")]
    [InlineData("görevi silemiyorum", "Görevler › Görev Silme")]
    public async Task Eksik_yetkinin_adi_soylenir(string text, string permission)
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var reply = await GetRequiredService<IAssistantAppService>().AskAsync(new AskAssistantInput { Text = text });

        reply.Outcome.ShouldBe(AssistantOutcome.Explanation);
        reply.Steps[0].ShouldContain(permission);
        reply.Steps.Count.ShouldBe(2);
        reply.Action.ShouldBeNull();
    }

    [Fact]
    public async Task Nasil_sorusunda_da_eksik_yetki_yazar()
    {
        var (tenantId, userId, _) = await CreateFirmAsync();
        using var session = As(tenantId, userId);

        var reply = await AnswerAsync("InvoiceCancel");

        reply.Outcome.ShouldBe(AssistantOutcome.Forbidden);
        reply.Message.ShouldContain("gereken yetki");
    }
}
