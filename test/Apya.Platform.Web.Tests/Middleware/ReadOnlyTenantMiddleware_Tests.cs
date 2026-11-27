using System;
using System.IO;
using System.Security.Claims;
using System.Threading.Tasks;
using Apya.Platform.Features;
using Apya.Platform.Localization;
using Apya.Platform.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using Volo.Abp.Features;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace Apya.Platform.Middleware;

/// <summary>
/// SUNUCU KAPISI: salt okunur kiracıda izinsiz yazma durur (API → 403 + ABP hata gövdesi,
/// form → açıklama sayfası); okuma, izinli yazma, host, bürünen host ve açık hesap geçer.
/// </summary>
public class ReadOnlyTenantMiddleware_Tests
{
    private static (ReadOnlyTenantMiddleware Middleware, IFeatureChecker Features) Create(
        Guid? tenantId, bool authenticated = true, bool readOnly = true, bool impersonated = false)
    {
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(tenantId);

        var user = Substitute.For<ICurrentUser>();
        user.IsAuthenticated.Returns(authenticated);
        user.FindClaim(AbpClaimTypes.ImpersonatorUserId).Returns(impersonated
            ? new Claim(AbpClaimTypes.ImpersonatorUserId, Guid.NewGuid().ToString())
            : null);

        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(PlatformFeatures.ReadOnly).Returns(readOnly);

        var l = Substitute.For<IStringLocalizer<PlatformResource>>();
        l[Arg.Any<string>()].Returns(ci => new LocalizedString((string)ci[0], "Bu işlem paket gerektirir."));

        return (new ReadOnlyTenantMiddleware(tenant, user, features, l), features);
    }

    private static DefaultHttpContext Request(string method, string path, bool ajax = false)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        if (ajax)
        {
            context.Request.Headers.XRequestedWith = "XMLHttpRequest";
        }
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<bool> RunAsync(ReadOnlyTenantMiddleware middleware, HttpContext context)
    {
        var passed = false;
        await middleware.InvokeAsync(context, _ => { passed = true; return Task.CompletedTask; });
        return passed;
    }

    [Fact]
    public async Task API_yazmasi_403_ve_ABP_hata_govdesi_doner()
    {
        var (middleware, _) = Create(Guid.NewGuid());
        var context = Request("POST", "/api/app/task");

        (await RunAsync(middleware, context)).ShouldBeFalse();

        context.Response.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        context.Response.Headers["_AbpErrorFormat"].ToString().ShouldBe("true");
        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        body.ShouldContain(PlatformDomainErrorCodes.SubscriptionReadOnly);
    }

    [Fact]
    public async Task Form_gonderimi_aciklama_sayfasina_yonlenir()
    {
        var (middleware, _) = Create(Guid.NewGuid());
        var context = Request("POST", "/Tasks/CreateModal");

        (await RunAsync(middleware, context)).ShouldBeFalse();

        context.Response.StatusCode.ShouldBe(StatusCodes.Status302Found);
        context.Response.Headers.Location.ToString().ShouldBe(ReadOnlyRequestPolicy.ExplanationPath);
    }

    [Fact]
    public async Task Okuma_bayrak_sorulmadan_gecer()
    {
        var (middleware, features) = Create(Guid.NewGuid());

        (await RunAsync(middleware, Request("GET", "/Tasks"))).ShouldBeTrue();
        await features.DidNotReceive().IsEnabledAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Izinli_yazma_gecer()
    {
        var (middleware, _) = Create(Guid.NewGuid());
        (await RunAsync(middleware, Request("POST", "/api/app/grant-interest/express"))).ShouldBeTrue();
    }

    [Fact]
    public async Task Burunen_host_gecer()
    {
        var (middleware, _) = Create(Guid.NewGuid(), impersonated: true);
        (await RunAsync(middleware, Request("POST", "/api/app/task"))).ShouldBeTrue();
    }

    [Fact]
    public async Task Acik_hesap_gecer()
    {
        var (middleware, _) = Create(Guid.NewGuid(), readOnly: false);
        (await RunAsync(middleware, Request("POST", "/api/app/task"))).ShouldBeTrue();
    }

    [Fact]
    public async Task Host_ve_oturumsuz_istek_gecer()
    {
        var (host, _) = Create(tenantId: null);
        (await RunAsync(host, Request("POST", "/api/app/task"))).ShouldBeTrue();

        var (anonymous, _) = Create(Guid.NewGuid(), authenticated: false);
        (await RunAsync(anonymous, Request("POST", "/api/app/task"))).ShouldBeTrue();
    }
}
