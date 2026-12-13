using System;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Finance;

/// <summary>
/// Kasa Faz 6a'da (2026-12-04 kararı) kalktı: gider ve gelir yeni kasa hareketi yazmaz. Eski
/// kaydın kasa bağı ve hareketi düzenlemede olduğu gibi durur, kayıt silinince hareket de silinir.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class LegacyCashMovement_Tests : PlatformEntityFrameworkCoreTestBase
{
    private static readonly DateTime Day = new(2026, 9, 21);

    private readonly IExpenseAppService _expenses;
    private readonly IIncomeEntryAppService _incomes;
    private readonly IRepository<Expense, Guid> _expenseRepository;
    private readonly IRepository<IncomeEntry, Guid> _incomeRepository;
    private readonly IRepository<CashMovement, Guid> _movementRepository;

    public LegacyCashMovement_Tests()
    {
        _expenses = GetRequiredService<IExpenseAppService>();
        _incomes = GetRequiredService<IIncomeEntryAppService>();
        _expenseRepository = GetRequiredService<IRepository<Expense, Guid>>();
        _incomeRepository = GetRequiredService<IRepository<IncomeEntry, Guid>>();
        _movementRepository = GetRequiredService<IRepository<CashMovement, Guid>>();
    }

    private static CreateUpdateExpenseDto ExpenseInput(decimal amount)
        => new() { Title = "Eski gider", Amount = amount, Currency = "TRY", ExpenseDate = Day };

    private static CreateUpdateIncomeEntryDto IncomeInput(decimal amount)
        => new() { Title = "Eski gelir", Amount = amount, Currency = "TRY", IncomeDate = Day };

    /// <summary>Faz 6a öncesinden kalan kasalı gider ve gelir, hareketleriyle.</summary>
    private async Task<(Guid CashId, Guid ExpenseId, Guid IncomeId)> SeedLegacyAsync()
    {
        var cash = new CashAccount(Guid.NewGuid(), "Eski kasa", currency: "TRY");
        await GetRequiredService<IRepository<CashAccount, Guid>>().InsertAsync(cash, autoSave: true);

        var expense = new Expense(Guid.NewGuid(), "Eski gider", 250m, cash.Id, Day);
        var income = new IncomeEntry(Guid.NewGuid(), "Eski gelir", 250m, Day, cashAccountId: cash.Id);
        await _expenseRepository.InsertAsync(expense, autoSave: true);
        await _incomeRepository.InsertAsync(income, autoSave: true);
        await _movementRepository.InsertAsync(new CashMovement(Guid.NewGuid(), cash.Id, CashMovementDirection.Out,
            250m, Day, source: CashMovementSource.Expense, referenceId: expense.Id), autoSave: true);
        await _movementRepository.InsertAsync(new CashMovement(Guid.NewGuid(), cash.Id, CashMovementDirection.In,
            250m, Day, source: CashMovementSource.Income, referenceId: income.Id), autoSave: true);
        return (cash.Id, expense.Id, income.Id);
    }

    [Fact]
    public async Task Yeni_gider_ve_gelir_kasa_hareketi_yazmaz()
    {
        var expense = await _expenses.CreateAsync(ExpenseInput(100m));
        var income = await _incomes.CreateAsync(IncomeInput(100m));

        (await _movementRepository.GetListAsync(m => m.ReferenceId == expense.Id || m.ReferenceId == income.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Eski_kayit_duzenlenince_kasa_bagi_ve_hareketi_oldugu_gibi_durur()
    {
        var (cashId, expenseId, incomeId) = await SeedLegacyAsync();

        (await _expenses.UpdateAsync(expenseId, ExpenseInput(300m))).Amount.ShouldBe(300m);
        (await _incomes.UpdateAsync(incomeId, IncomeInput(300m))).Amount.ShouldBe(300m);

        (await _expenseRepository.GetAsync(expenseId)).CashAccountId.ShouldBe(cashId);
        (await _incomeRepository.GetAsync(incomeId)).CashAccountId.ShouldBe(cashId);
        var movements = await _movementRepository.GetListAsync(m => m.CashAccountId == cashId);
        movements.Count.ShouldBe(2);
        movements.ShouldAllBe(m => m.Amount == 250m);
    }

    [Fact]
    public async Task Eski_kayit_silinince_hareketi_de_silinir()
    {
        var (cashId, expenseId, incomeId) = await SeedLegacyAsync();

        await _expenses.DeleteAsync(expenseId);
        await _incomes.DeleteAsync(incomeId);

        (await _movementRepository.GetListAsync(m => m.CashAccountId == cashId)).ShouldBeEmpty();
    }
}
