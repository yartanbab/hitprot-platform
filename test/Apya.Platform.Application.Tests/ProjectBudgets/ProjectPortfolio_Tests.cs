using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace Apya.Platform.Tests.Application.ProjectBudgets;

/// <summary>
/// Portföy toplamının sözleşmesi (tasarım 2d).
///
/// Buradaki üç kural para ekranına doğrudan yazıyor:
///   1) Dilimli projede "gelen para" tahsilattır, gelir kayıtları DEĞİL — ikisi
///      toplanırsa aynı para iki kez sayılır.
///   2) Farklı para birimleri TOPLANMAZ; toplam para birimi başına verilir.
///   3) Bütçesi ve kaydı olmayan proje tabloya girmez, sayılır.
/// </summary>
public class ProjectPortfolio_Tests
{
    private readonly IRepository<ProjectBudgetLine, Guid> _lineRepo = Substitute.For<IRepository<ProjectBudgetLine, Guid>>();
    private readonly IRepository<FundingTranche, Guid> _trancheRepo = Substitute.For<IRepository<FundingTranche, Guid>>();
    private readonly IRepository<TrancheDeduction, Guid> _deductionRepo = Substitute.For<IRepository<TrancheDeduction, Guid>>();
    private readonly IRepository<BudgetRevision, Guid> _revisionRepo = Substitute.For<IRepository<BudgetRevision, Guid>>();
    private readonly IRepository<Project, Guid> _projectRepo = Substitute.For<IRepository<Project, Guid>>();
    private readonly IRepository<Expense, Guid> _expenseRepo = Substitute.For<IRepository<Expense, Guid>>();
    private readonly IRepository<IncomeEntry, Guid> _incomeRepo = Substitute.For<IRepository<IncomeEntry, Guid>>();
    private readonly IRepository<TaskItem, Guid> _taskRepo = Substitute.For<IRepository<TaskItem, Guid>>();
    private readonly IRepository<ProjectCategoryDefinition, Guid> _categoryRepo = Substitute.For<IRepository<ProjectCategoryDefinition, Guid>>();
    private readonly IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid> _matchRepo = Substitute.For<IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid>>();

    private readonly ProjectBudgetAppService _sut;

    public ProjectPortfolio_Tests()
    {
        var manager = new ProjectBudgetManager(
            _lineRepo, _trancheRepo, _revisionRepo, _expenseRepo, _incomeRepo, _taskRepo);

        // Portföy okuması bildirim üretmez; yine de gerçek bağımlılık verilir ki
        // ileride bu yola bir bildirim eklenirse test NullReference ile değil,
        // beklentiyle karşılaşsın.
        _sut = new ProjectBudgetAppService(
            _lineRepo, _trancheRepo, _deductionRepo, _revisionRepo, _projectRepo,
            _categoryRepo, _expenseRepo, _incomeRepo, _taskRepo, _matchRepo,
            Substitute.For<IRepository<Apya.Platform.Documents.DocumentFile, Guid>>(), manager,
            Substitute.For<IFinanceNotificationPublisher>(),
            Substitute.For<IRepository<Apya.Platform.Grants.Grant, Guid>>());

        var services = new ServiceCollection();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        // Sağlayıcısız yürütücü bellekteki sorguyu doğrudan çalıştırır.
        services.AddSingleton<IAsyncQueryableExecuter>(
            new AsyncQueryableExecuter(Array.Empty<IAsyncQueryableProvider>()));

        // Kiracı bağlamı: CurrentTenant.Id dolu → HostScope filtreye DOKUNMAZ.
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns(Guid.NewGuid());
        services.AddSingleton(tenant);
        services.AddSingleton(Substitute.For<IDataFilter>());

        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc));
        services.AddSingleton<IClock>(clock);
        services.AddLogging();

        _sut.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        GivenAll();
    }

    /* ─── kurulum yardımcıları ─────────────────────────────────────── */

    private void GivenAll(
        List<Project>? projects = null,
        List<ProjectBudgetLine>? lines = null,
        List<FundingTranche>? tranches = null,
        List<Expense>? expenses = null,
        List<IncomeEntry>? incomes = null,
        List<TrancheDeduction>? deductions = null)
    {
        _projectRepo.GetQueryableAsync().Returns((projects ?? new List<Project>()).AsQueryable());
        _lineRepo.GetQueryableAsync().Returns((lines ?? new List<ProjectBudgetLine>()).AsQueryable());
        _trancheRepo.GetQueryableAsync().Returns((tranches ?? new List<FundingTranche>()).AsQueryable());
        _expenseRepo.GetQueryableAsync().Returns((expenses ?? new List<Expense>()).AsQueryable());
        _incomeRepo.GetQueryableAsync().Returns((incomes ?? new List<IncomeEntry>()).AsQueryable());
        _deductionRepo.GetQueryableAsync().Returns((deductions ?? new List<TrancheDeduction>()).AsQueryable());
        _categoryRepo.GetQueryableAsync().Returns(new List<ProjectCategoryDefinition>().AsQueryable());
    }

    private static Project Proje(string name, decimal budget, string currency = "TRY")
        => new(Guid.NewGuid(), null, null, name, "PRJ", "", budget, 0m, currency);

    private static Expense Gider(Guid projectId, decimal amount)
        => new(Guid.NewGuid(), "Gider", amount, Guid.NewGuid(), new DateTime(2026, 8, 1),
               projectId: projectId);

    private static IncomeEntry Gelir(Guid projectId, decimal amount)
        => new(Guid.NewGuid(), "Gelir", amount, new DateTime(2026, 8, 1), projectId: projectId);

    /* ─── testler ─────────────────────────────────────────────────── */

    [Fact]
    public async Task Butcesiz_ve_kayitsiz_proje_tabloya_GIRMEZ_ama_sayilir()
    {
        var bos = Proje("Boş proje", 0m);
        var dolu = Proje("Bütçeli proje", 100_000m);
        GivenAll(projects: new List<Project> { bos, dolu });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.Rows.Count.ShouldBe(1);
        portfolio.Rows.Single().Name.ShouldBe("Bütçeli proje");
        portfolio.SkippedProjectCount.ShouldBe(1);
    }

    [Fact]
    public async Task Farkli_para_birimleri_TOPLANMAZ()
    {
        var tl = Proje("TL projesi", 100_000m, "TRY");
        var eur = Proje("EUR projesi", 50_000m, "EUR");
        GivenAll(projects: new List<Project> { tl, eur });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.IsMixedCurrency.ShouldBeTrue();
        portfolio.Totals.Count.ShouldBe(2);
        portfolio.Totals.Single(t => t.Currency == "TRY").ApprovedBudget.ShouldBe(100_000m);
        portfolio.Totals.Single(t => t.Currency == "EUR").ApprovedBudget.ShouldBe(50_000m);
    }

    [Fact]
    public async Task Tek_para_biriminde_toplam_tek_satir_doner()
    {
        GivenAll(projects: new List<Project> { Proje("A", 100_000m), Proje("B", 40_000m) });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.IsMixedCurrency.ShouldBeFalse();
        portfolio.Totals.Single().ApprovedBudget.ShouldBe(140_000m);
        portfolio.Totals.Single().ProjectCount.ShouldBe(2);
    }

    [Fact]
    public async Task Dilimli_projede_gelen_para_TAHSILATTIR_gelir_kaydi_eklenmez()
    {
        // Aynı para hem dilim tahsilatı hem gelir kaydı olarak duruyor; toplanırsa
        // "gelen" iki katına çıkar.
        var proje = Proje("Hibe", 100_000m);
        var dilim = new FundingTranche(Guid.NewGuid(), null, proje.Id, 1, 60_000m, null, null);
        dilim.RegisterCollection(60_000m, new DateTime(2026, 8, 1), null);

        GivenAll(
            projects: new List<Project> { proje },
            tranches: new List<FundingTranche> { dilim },
            incomes: new List<IncomeEntry> { Gelir(proje.Id, 60_000m) });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.Rows.Single().MoneyIn.ShouldBe(60_000m);
    }

    [Fact]
    public async Task Dilimsiz_projede_gelen_para_GELIR_KAYITLARIDIR()
    {
        var proje = Proje("Kurumsal", 100_000m);
        GivenAll(
            projects: new List<Project> { proje },
            incomes: new List<IncomeEntry> { Gelir(proje.Id, 25_000m) });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.Rows.Single().MoneyIn.ShouldBe(25_000m);
    }

    [Fact]
    public async Task Nakit_riski_olan_proje_EN_USTE_gelir()
    {
        // Sağlıklı proje daha yüksek kullanım yüzdesine sahip olsa bile altta kalır.
        var saglikli = Proje("Sağlıklı", 100_000m);
        var riskli = Proje("Riskli", 100_000m);

        GivenAll(
            projects: new List<Project> { saglikli, riskli },
            expenses: new List<Expense> { Gider(saglikli.Id, 90_000m), Gider(riskli.Id, 10_000m) },
            incomes: new List<IncomeEntry> { Gelir(saglikli.Id, 95_000m) });

        var portfolio = await _sut.GetPortfolioAsync();

        // Riskli: geliri yok, harcaması var → kullanılabilir nakit negatif.
        portfolio.Rows.First().Name.ShouldBe("Riskli");
        portfolio.Rows.First().HasCashRisk.ShouldBeTrue();
        portfolio.Rows.Last().HasCashRisk.ShouldBeFalse();
    }

    [Fact]
    public async Task Kalem_varsa_onaylanan_KALEMLERDEN_gelir_proje_butcesinden_degil()
    {
        var proje = Proje("Hibe", 999_999m);
        GivenAll(
            projects: new List<Project> { proje },
            lines: new List<ProjectBudgetLine>
            {
                new(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 55_000m),
                new(Guid.NewGuid(), null, proje.Id, "2", "Hizmet", 40_000m, 40_000m)
            });

        var portfolio = await _sut.GetPortfolioAsync();

        portfolio.Rows.Single().ApprovedBudget.ShouldBe(95_000m);
    }

    /* ─── KALEM ↔ GÖREV MATRİSİ (tasarım 4b) ──────────────────────── */

    private void GivenProject(Project project)
        => _projectRepo.GetAsync(project.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(project);

    private void GivenScoped(
        List<ProjectBudgetLine>? lines = null,
        List<TaskItem>? tasks = null,
        List<Expense>? expenses = null)
    {
        _lineRepo.GetListAsync(Arg.Any<Expression<Func<ProjectBudgetLine, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(lines ?? new List<ProjectBudgetLine>());
        _taskRepo.GetListAsync(Arg.Any<Expression<Func<TaskItem, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(tasks ?? new List<TaskItem>());
        _expenseRepo.GetListAsync(Arg.Any<Expression<Func<Expense, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(expenses ?? new List<Expense>());
    }

    private static TaskItem Gorev(Guid projectId, string title, Guid? lineId = null, decimal? plan = null)
    {
        var t = new TaskItem(Guid.NewGuid(), title, projectId, now: new DateTime(2026, 9, 1));
        if (lineId != null) { t.SetBudgetLink(lineId, plan); }
        return t;
    }

    private static Expense GiderKalemli(Guid projectId, Guid lineId, decimal amount, Guid? taskId = null)
    {
        var e = new Expense(Guid.NewGuid(), "Gider", amount, Guid.NewGuid(), new DateTime(2026, 8, 1),
                            projectId: projectId, taskId: taskId);
        e.BudgetLineId = lineId;
        return e;
    }

    [Fact]
    public async Task Matris_gorevi_kalemin_ALTINDA_listeler()
    {
        var proje = Proje("Hibe", 100_000m);
        var kalem = new ProjectBudgetLine(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 60_000m);
        var gorev = Gorev(proje.Id, "Yazılım ekibi", kalem.Id, 40_000m);

        GivenProject(proje);
        GivenScoped(
            lines: new List<ProjectBudgetLine> { kalem },
            tasks: new List<TaskItem> { gorev },
            expenses: new List<Expense> { GiderKalemli(proje.Id, kalem.Id, 15_000m, gorev.Id) });

        var matrix = await _sut.GetLineTaskMatrixAsync(proje.Id);

        var satir = matrix.Lines.Single();
        satir.ApprovedAmount.ShouldBe(60_000m);
        satir.SpentAmount.ShouldBe(15_000m);

        var gorevSatiri = satir.Tasks.Single();
        gorevSatiri.PlannedAmount.ShouldBe(40_000m);
        gorevSatiri.SpentAmount.ShouldBe(15_000m);
        gorevSatiri.RemainingAmount.ShouldBe(25_000m);
    }

    [Fact]
    public async Task Goreve_baglanmamis_harcama_AYRI_satirda_toplanir()
    {
        // Bordro/kira meşrudur: uyarı değil, kendi satırı.
        var proje = Proje("Hibe", 100_000m);
        var kalem = new ProjectBudgetLine(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 60_000m);

        GivenProject(proje);
        GivenScoped(
            lines: new List<ProjectBudgetLine> { kalem },
            expenses: new List<Expense> { GiderKalemli(proje.Id, kalem.Id, 9_000m) });

        var satir = (await _sut.GetLineTaskMatrixAsync(proje.Id)).Lines.Single();

        satir.UnassignedSpentAmount.ShouldBe(9_000m);
        satir.Tasks.ShouldBeEmpty();
    }

    [Fact]
    public async Task Plani_olmayan_ama_harcamasi_olan_gorev_satir_URETIR()
    {
        // Kalem KAYDIN üzerinde seçilir; görevin bağlı olduğu kalemden farklı
        // olabilir. Bu satır hata değil, meşru kullanımdır.
        var proje = Proje("Hibe", 100_000m);
        var kalem = new ProjectBudgetLine(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 60_000m);
        var gorev = Gorev(proje.Id, "Bağsız görev");

        GivenProject(proje);
        GivenScoped(
            lines: new List<ProjectBudgetLine> { kalem },
            tasks: new List<TaskItem> { gorev },
            expenses: new List<Expense> { GiderKalemli(proje.Id, kalem.Id, 5_000m, gorev.Id) });

        var gorevSatiri = (await _sut.GetLineTaskMatrixAsync(proje.Id)).Lines.Single().Tasks.Single();

        gorevSatiri.PlannedAmount.ShouldBeNull();
        gorevSatiri.SpentAmount.ShouldBe(5_000m);
        gorevSatiri.RemainingAmount.ShouldBeNull();
    }

    [Fact]
    public async Task Dagitilmamis_tutar_kalem_eksi_gorev_planlari()
    {
        var proje = Proje("Hibe", 100_000m);
        var kalem = new ProjectBudgetLine(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 60_000m);

        GivenProject(proje);
        GivenScoped(
            lines: new List<ProjectBudgetLine> { kalem },
            tasks: new List<TaskItem> { Gorev(proje.Id, "A", kalem.Id, 25_000m), Gorev(proje.Id, "B", kalem.Id, 10_000m) });

        var satir = (await _sut.GetLineTaskMatrixAsync(proje.Id)).Lines.Single();

        satir.PlannedTotal.ShouldBe(35_000m);
        satir.UndistributedAmount.ShouldBe(25_000m);
    }

    [Fact]
    public async Task Kaleme_yazilmamis_harcama_matrisin_DISINDA_raporlanir()
    {
        var proje = Proje("Hibe", 100_000m);
        var kalem = new ProjectBudgetLine(Guid.NewGuid(), null, proje.Id, "1", "Personel", 60_000m, 60_000m);
        var kalemsiz = new Expense(Guid.NewGuid(), "İdari", 7_000m, Guid.NewGuid(), new DateTime(2026, 8, 1),
                                   projectId: proje.Id);

        GivenProject(proje);
        GivenScoped(
            lines: new List<ProjectBudgetLine> { kalem },
            expenses: new List<Expense> { kalemsiz });

        var matrix = await _sut.GetLineTaskMatrixAsync(proje.Id);

        matrix.UnassignedToLineAmount.ShouldBe(7_000m);
        matrix.Lines.Single().SpentAmount.ShouldBe(0m);
    }
}
