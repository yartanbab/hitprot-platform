using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Application.Permissions;

/// <summary>
/// "Künyeyi yönet" ayrı izindir (ürün kararı 2026-12-14): <c>Grants.Edit</c> sahibi danışman, künye
/// izni yoksa program künyesini yalnız OKUR.
///
/// <para>Entegrasyon testleri <c>AddAlwaysAllowAuthorization</c> altında koştuğu için sözleşme
/// öznitelik üzerinden kilitlenir. İki <c>CrudAppService</c>'in (program, çağrı) çalışma zamanı testi
/// Web.Tests'teki <c>GrantCatalogPermission_Tests</c>'tedir.</para>
/// </summary>
public class GrantCatalogPermissionContract_Tests
{
    private static bool AsksCatalog(MemberInfo member) =>
        member.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Any(a => a.Policy == PlatformPermissions.Grants.ManageCatalog);

    private static MethodInfo[] Endpoints(Type service) => service
        .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        .Where(m => typeof(Task).IsAssignableFrom(m.ReturnType))
        .ToArray();

    /// <summary>
    /// Katalog servisinde okuma ucu ADIYLA sayılır, geri kalan her uç künye iznini ister: yeni bir
    /// yazma ucu eklenip öznitelik unutulursa burada kırmızı verir.
    /// </summary>
    [Theory]
    [InlineData(typeof(GrantParameterAppService), "GetAsync", "PreviewMatchAsync")]
    [InlineData(typeof(GrantParameterCriterionAppService), "GetAsync")]
    [InlineData(typeof(GrantMatchWeightAppService), "GetAsync", "PreviewImpactAsync", "GetMissingDataAsync")]
    [InlineData(typeof(GrantSourceAppService), "GetConsoleAsync")]
    [InlineData(typeof(GrantStageTemplateAppService), "GetListAsync", "GetAsync")]
    [InlineData(typeof(GrantDraftAppService))]
    [InlineData(typeof(GrantIssuerAppService), "GetListAsync", "GetAsync")]
    [InlineData(typeof(GrantProgramFileAppService), "GetFileRefAsync")]
    [InlineData(typeof(GrantHistoryAppService), "GetBoardAsync", "FindForProgramAsync")]
    [InlineData(typeof(GrantProgramTaskAppService))]
    [InlineData(typeof(GrantReportRuleAppService))]
    public void Katalog_servisinin_her_yazma_ucu_kunye_izni_ister(Type service, params string[] readOnly)
    {
        var endpoints = Endpoints(service);
        endpoints.ShouldNotBeEmpty();

        var unguarded = endpoints
            .Where(m => !readOnly.Contains(m.Name) && !AsksCatalog(m) && !AsksCatalog(service))
            .Select(m => m.Name);
        unguarded.ShouldBeEmpty();

        var overGuarded = endpoints
            .Where(m => readOnly.Contains(m.Name) && (AsksCatalog(m) || AsksCatalog(service)))
            .Select(m => m.Name);
        overGuarded.ShouldBeEmpty("okuma ucu künye izni istememeli");
    }

    /// <summary>Danışman işi künye iznine bağlanmaz: izni olmayan danışman dosyalarını yönetmeye devam eder.</summary>
    [Fact]
    public void Katalog_disindaki_hibe_servisleri_kunye_izni_istemez()
    {
        var catalog = new[]
        {
            typeof(GrantParameterAppService), typeof(GrantParameterCriterionAppService),
            typeof(GrantMatchWeightAppService), typeof(GrantSourceAppService),
            typeof(GrantStageTemplateAppService), typeof(GrantDraftAppService), typeof(GrantIssuerAppService),
            typeof(GrantProgramFileAppService), typeof(GrantProgramTaskAppService), typeof(GrantReportRuleAppService),
            typeof(GrantHistoryAppService)
        };

        var others = typeof(GrantAppService).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsClass: true } && t.Name.EndsWith("AppService")
                        && t.Namespace == typeof(GrantAppService).Namespace && !catalog.Contains(t))
            .ToArray();
        others.ShouldContain(typeof(GrantHostDispatchAppService));

        others.Where(t => AsksCatalog(t) || Endpoints(t).Any(AsksCatalog)).Select(t => t.Name).ShouldBeEmpty();
    }
}
