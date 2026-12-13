using System;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Gider ve gelir pencereleri kasa ve cari sormaz (kullanıcı kararı 2026-12-12); eski kaydın
/// kasa bağı da sayfaya basılmaz (korunması: LegacyCashMovement_Tests).
/// </summary>
public class FinanceModalFields_Tests : PlatformWebTestBase
{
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
                new Expense(expenseId, "Eski kasalı gider", 100m, cashId, DateTime.Today, ExpenseCategory.Service, "TRY"),
                autoSave: true);
            await GetRequiredService<IRepository<IncomeEntry, Guid>>().InsertAsync(
                new IncomeEntry(incomeId, "Eski kasalı gelir", 100m, DateTime.Today, cashAccountId: cashId),
                autoSave: true);

            await uow.CompleteAsync();
        }

        return (cashName, cashId, expenseId, incomeId);
    }

    [Fact]
    public async Task Gider_ve_gelir_pencereleri_kasa_ve_cari_sormaz()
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
            html.ShouldNotContain(cashId.ToString(), Case.Insensitive, $"{url}: eski kasa bağı sayfada.");
        }
    }
}
