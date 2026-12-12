using System;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Gider/gelir pencereleri, kasa yönetme ve cari izni OLMAYAN kullanıcıya da açılır.
///
/// <para>Canlıda görevin "Gider ekle" düğmesi (yalnız Expenses.Create'e bakar) pencereyi 403 ile
/// açamıyordu: pencere kasa listesini kasa servisinden (CashAccounts.Default) ve cari listesini
/// cari servisinden (Customers.Default) çekiyordu. Form artık ikisini de sormuyor
/// (kullanıcı kararı 2026-12-12); düzenlemede eski kaydın kasa bağı gizli alanla korunur.</para>
///
/// <para>Test barındırıcısı normalde her izne "evet" der; bu sınıf iki izni reddeder
/// (bkz. <see cref="DenyPermissionsAuthorizationService"/>).</para>
/// </summary>
public class FinanceModalLookupPermission_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(
            PlatformPermissions.CashAccounts.Default, PlatformPermissions.Customers.Default);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    private async Task<(string CashName, Guid CashId, Guid ExpenseId, Guid IncomeId)> SeedAsync()
    {
        var code = Guid.NewGuid().ToString("N")[..6];
        var cashName = "Etkin kasa " + code;
        var cashId = Guid.NewGuid();
        var expenseId = Guid.NewGuid();
        var incomeId = Guid.NewGuid();

        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<CashAccount, Guid>>()
                .InsertAsync(new CashAccount(cashId, cashName), autoSave: true);

            await GetRequiredService<IRepository<Expense, Guid>>().InsertAsync(
                new Expense(expenseId, "Kasa izinsiz gider", 100m, cashId, DateTime.Today, ExpenseCategory.Service, "TRY"),
                autoSave: true);
            await GetRequiredService<IRepository<IncomeEntry, Guid>>().InsertAsync(
                new IncomeEntry(incomeId, "Kasa izinsiz gelir", 100m, DateTime.Today, cashAccountId: cashId),
                autoSave: true);

            await uow.CompleteAsync();
        }

        return (cashName, cashId, expenseId, incomeId);
    }

    [Fact]
    public async Task Gider_ve_gelir_pencereleri_kasa_ve_cari_izni_olmadan_acilir_ve_ikisini_de_sormaz()
    {
        var (cashName, cashId, expenseId, incomeId) = await SeedAsync();

        foreach (var url in new[]
                 {
                     "/Expenses/CreateModal?TaskId=" + Guid.NewGuid(),
                     "/Expenses/EditModal?id=" + expenseId,
                     "/Incomes/CreateModal?TaskId=" + Guid.NewGuid(),
                     "/Incomes/EditModal?id=" + incomeId,
                 })
        {
            var html = System.Net.WebUtility.HtmlDecode(await GetResponseAsStringAsync(url));

            html.ShouldNotContain(cashName, Case.Sensitive, $"{url}: kasa formda görünüyor.");
            html.ShouldNotContain(">Kasa", Case.Insensitive, $"{url}: kasa etiketi formda.");
            html.ShouldNotContain(">Cari", Case.Insensitive, $"{url}: cari etiketi formda.");

            // Düzenleme eski bağı kaybetmez: değer gizli alanla geri gönderilir.
            if (url.Contains("EditModal"))
            {
                html.ShouldContain(cashId.ToString(), Case.Insensitive, $"{url}: eski kaydın kasa bağı taşınmıyor.");
            }
        }
    }
}
