using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Gelir/gider kayıtlarını GÖREN ama GİREMEYEN kullanıcı (ör. Proje Sorumlusu rolü).
///
/// <para>/Incomes'taki "Yeni Gelir" ve /Expenses'taki "Yeni Gider" / "Masraf Yakala" izne
/// bakmadan çiziliyordu; tıklayan kullanıcı formu doldurup kaydederken 403 alıyordu. Düğmeler
/// artık yalnız Create iznine çizilir. Pencerelerin kendi izni
/// <see cref="FinanceCreatePagePermissionContract_Tests"/>'te kilitlidir.</para>
/// </summary>
public class FinanceCreateButtonPermission_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(
            PlatformPermissions.Incomes.Create, PlatformPermissions.Expenses.Create);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Gelirler_sayfasi_olusturma_dugmesini_cizmez()
    {
        var html = await GetResponseAsStringAsync("/Incomes");

        html.ShouldContain("IncomesTable");
        html.ShouldNotContain("NewIncomeButton");
    }

    [Fact]
    public async Task Giderler_sayfasi_olusturma_ve_masraf_yakala_dugmelerini_cizmez()
    {
        var html = await GetResponseAsStringAsync("/Expenses");

        html.ShouldContain("ExpensesTable");
        html.ShouldNotContain("NewExpenseButton");
        html.ShouldNotContain("href=\"/Expenses/Capture\"");
    }
}
