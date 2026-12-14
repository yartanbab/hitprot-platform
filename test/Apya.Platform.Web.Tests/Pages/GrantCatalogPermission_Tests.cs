using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Web.Pages.Grants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Xunit;
using Volo.Abp.Uow;
using Volo.Abp.Domain.Repositories;

namespace Apya.Platform.Pages;

/// <summary>
/// "Künyeyi yönet" izni olmayan danışman (<c>Grants.Create/Edit/Delete</c> var, <c>ManageCatalog</c>
/// yok): program ve çağrı yazamaz, katalog sayfalarını açamaz, Çağrılar'da yazma düğmesi görmez;
/// okuma ve firmalara gönderim çalışır.
/// </summary>
public class GrantCatalogPermission_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Grants.ManageCatalog);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Kunye_izni_olmadan_program_ve_cagri_yazilamaz_okunur()
    {
        var programs = GetRequiredService<IGrantAppService>();
        var calls = GetRequiredService<IGrantCallAppService>();

        // Güncelleme ucu izinden önce kaydı okur: olmayan kayıtla denemek izni değil "bulunamadı"yı ölçerdi.
        var id = Guid.NewGuid();
        var callId = Guid.NewGuid();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(new Grant(id, "Program", "Kurum", 0m, 0), autoSave: true);
            await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(new GrantCall(callId, id, "2027", GrantCallStatus.Taslak));
            await uow.CompleteAsync();
        }

        var program = new CreateUpdateGrantDto { Name = "Program", Issuer = "Kurum" };
        var call = new CreateUpdateGrantCallDto { GrantId = id, Period = "2027" };

        await Should.ThrowAsync<AbpAuthorizationException>(() => programs.CreateAsync(program));
        await Should.ThrowAsync<AbpAuthorizationException>(() => programs.UpdateAsync(id, program));
        await Should.ThrowAsync<AbpAuthorizationException>(() => programs.DeleteAsync(id));
        await Should.ThrowAsync<AbpAuthorizationException>(() => calls.CreateAsync(call));
        await Should.ThrowAsync<AbpAuthorizationException>(() => calls.UpdateAsync(callId, call));
        await Should.ThrowAsync<AbpAuthorizationException>(() => calls.DeleteAsync(callId));

        await Should.NotThrowAsync(() => programs.GetListAsync(new PagedAndSortedResultRequestDto()));
    }

    [Fact]
    public async Task Cagrilar_acilir_ama_katalog_dugmeleri_basilmaz()
    {
        var html = await GetResponseAsStringAsync("/Grants");

        html.ShouldContain("data-call-tab=\"live\"");
        html.ShouldNotContain("href=\"/Grants/Import\"");
        html.ShouldNotContain("href=\"/Grants/Sources\"");
        html.ShouldNotContain("id=\"CallsImportExcel\"");
    }

    [Theory]
    [InlineData(typeof(ParametersModel))]
    [InlineData(typeof(MatchWeightsModel))]
    [InlineData(typeof(ParameterCriteriaModel))]
    [InlineData(typeof(StageTemplatesModel))]
    [InlineData(typeof(SourcesModel))]
    [InlineData(typeof(ImportModel))]
    [InlineData(typeof(CreateModalModel))]
    [InlineData(typeof(EditModalModel))]
    [InlineData(typeof(CallImportModalModel))]
    [InlineData(typeof(ProgramImportModalModel))]
    public void Katalog_sayfasi_kunye_izni_ister(Type page) => Policies(page).ShouldContain(PlatformPermissions.Grants.ManageCatalog);

    [Theory]
    [InlineData(typeof(DispatchModel))]
    [InlineData(typeof(DetailHostModel))]
    [InlineData(typeof(PipelineModel))]
    [InlineData(typeof(RequestsModel))]
    public void Danisman_sayfasi_kunye_izni_istemez(Type page) => Policies(page).ShouldNotContain(PlatformPermissions.Grants.ManageCatalog);

    private static string?[] Policies(Type page) =>
        page.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Select(a => a.Policy).ToArray();
}
