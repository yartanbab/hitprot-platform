using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Projects;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.ProjectBudgets;

/// <summary>
/// Portföy toplamları veritabanında hesaplanır; kuralları <c>ProjectPortfolio_Tests</c> bellekte
/// sınar. Burada ölçülen: sorguların gerçekten SQL'e çevrildiği, sonucun tek proje özetiyle aynı
/// olduğu ve toplamın kiracı sınırını aşmadığı.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class ProjectPortfolioQuery_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IProjectBudgetAppService _budget;
    private readonly IRepository<Project, Guid> _projects;
    private readonly IRepository<Expense, Guid> _expenses;
    private readonly IRepository<IncomeEntry, Guid> _incomes;
    private readonly ICurrentTenant _currentTenant;

    private static readonly DateTime Day = new(2026, 11, 2);

    public ProjectPortfolioQuery_Tests()
    {
        _budget = GetRequiredService<IProjectBudgetAppService>();
        _projects = GetRequiredService<IRepository<Project, Guid>>();
        _expenses = GetRequiredService<IRepository<Expense, Guid>>();
        _incomes = GetRequiredService<IRepository<IncomeEntry, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<Guid> ProjectAsync(decimal budget)
    {
        var project = new Project(Guid.NewGuid(), _currentTenant.Id, null, "Portföy",
            "PRT-" + Guid.NewGuid().ToString("N")[..8], "", budget, 0m, "TRY");
        await _projects.InsertAsync(project, autoSave: true);
        return project.Id;
    }

    private Task SpendAsync(Guid? projectId, decimal amount)
        => _expenses.InsertAsync(new Expense(Guid.NewGuid(), "Gider", amount, null, Day,
            projectId: projectId, tenantId: _currentTenant.Id), autoSave: true);

    private Task EarnAsync(Guid? projectId, decimal amount)
        => _incomes.InsertAsync(new IncomeEntry(Guid.NewGuid(), "Gelir", amount, Day,
            projectId: projectId, tenantId: _currentTenant.Id), autoSave: true);

    [Fact]
    public async Task Toplamlar_tek_proje_ozetiyle_ayni()
    {
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            // Kalemli ve dilimli proje: onaylanan kalemlerden, gelen dilim tahsilatından.
            var withLines = await ProjectAsync(999_999m);
            await _budget.CreateLineAsync(withLines, new CreateUpdateBudgetLineDto { Code = "1", Name = "Personel", PlannedAmount = 60_000m });
            await _budget.CreateLineAsync(withLines, new CreateUpdateBudgetLineDto { Code = "2", Name = "Makine", PlannedAmount = 40_000m });
            await SpendAsync(withLines, 10_000m);
            await SpendAsync(withLines, 5_500.25m);
            var tranche = await _budget.CreateTrancheAsync(withLines, new CreateUpdateTrancheDto { PlannedAmount = 50_000m });
            var deducted = await _budget.AddDeductionAsync(tranche.Id, new CreateDeductionDto
            {
                Amount = 7_000m, Reason = "Denetim", DeductionDate = Day
            });
            await _budget.MarkDeductionUnfundedAsync(deducted.Deductions.Single().Id);

            // Kalemsiz, dilimsiz proje: onaylanan proje alanından, gelen gelir kayıtlarından.
            var plain = await ProjectAsync(20_000m);
            await EarnAsync(plain, 12_000m);
            await EarnAsync(plain, 3_000m);

            // Projeye bağlı olmayan kayıtlar hiçbir projeye yazılmaz.
            await SpendAsync(null, 1_000_000m);
            await EarnAsync(null, 1_000_000m);

            var portfolio = await _budget.GetPortfolioAsync();

            portfolio.Rows.Count.ShouldBe(2);
            foreach (var id in new[] { withLines, plain })
            {
                var row = portfolio.Rows.Single(r => r.ProjectId == id);
                var overview = await _budget.GetOverviewAsync(id);
                row.ApprovedBudget.ShouldBe(overview.ApprovedBudget);
                row.SpentAmount.ShouldBe(overview.SpentAmount);
            }

            var lined = portfolio.Rows.Single(r => r.ProjectId == withLines);
            lined.ApprovedBudget.ShouldBe(100_000m);
            lined.SpentAmount.ShouldBe(15_500.25m);
            lined.MoneyIn.ShouldBe(0m);
            lined.UnfundedTotal.ShouldBe(7_000m);

            portfolio.Rows.Single(r => r.ProjectId == plain).MoneyIn.ShouldBe(15_000m);
        }
    }

    [Fact]
    public async Task Baska_kurumun_kaydi_toplama_girmez()
    {
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            await SpendAsync(await ProjectAsync(10_000m), 4_000m);
        }

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var own = await ProjectAsync(10_000m);
            await SpendAsync(own, 1_000m);

            var portfolio = await _budget.GetPortfolioAsync();

            portfolio.Rows.ShouldHaveSingleItem().ProjectId.ShouldBe(own);
            portfolio.Totals.Single().SpentAmount.ShouldBe(1_000m);
        }
    }
}
