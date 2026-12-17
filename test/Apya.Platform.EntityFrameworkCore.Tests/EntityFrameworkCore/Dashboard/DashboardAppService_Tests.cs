using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Dashboard;
using Apya.Platform.Dashboard.Dtos;
using Apya.Platform.Invoices;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Dashboard;

/// <summary>
/// Teslim/gecikme hesabının uçtan uca testi. Testlerde yetkilendirme
/// <c>AddAlwaysAllowAuthorization</c> ile açıktır; kilit sözleşmesi ayrıca
/// <c>DashboardStatisticsProvider_Tests</c> içinde birim testle doğrulanır.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class DashboardAppService_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IDashboardAppService _dashboard;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public DashboardAppService_Tests()
    {
        _dashboard = GetRequiredService<IDashboardAppService>();
        _taskRepository = GetRequiredService<IRepository<TaskItem, Guid>>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
        _clock = GetRequiredService<IClock>();
    }

    private async Task<TaskItem> SeedTaskAsync(string title, DateTime dueDate)
    {
        var task = new TaskItem(
            Guid.NewGuid(), title,
            dueDate: dueDate,
            tenantId: _currentTenant.Id,
            now: _clock.Now.AddDays(-30));

        await _taskRepository.InsertAsync(task, autoSave: true);
        return task;
    }

    [Fact]
    public async Task GetSummaryAsync_gecikmis_gorevleri_dogru_sayar()
    {
        var today = _clock.Now.Date;
        var marker = Guid.NewGuid().ToString("N")[..8];

        await SeedTaskAsync($"{marker} gecikmis-1", today.AddDays(-5));
        await SeedTaskAsync($"{marker} gecikmis-2", today.AddDays(-1));
        await SeedTaskAsync($"{marker} zamaninda", today.AddDays(3));

        var before = await _dashboard.GetSummaryAsync(new DashboardQueryDto());

        // Yalnız bu testin eklediği kayıtların etkisini ölçmek için delta bakılmaz;
        // en eski gecikme bu testin 5 günlük kaydından küçük OLAMAZ.
        before.Overdue.ShouldBeGreaterThanOrEqualTo(2);
        before.OldestOverdueDays.ShouldNotBeNull();
        before.OldestOverdueDays!.Value.ShouldBeGreaterThanOrEqualTo(5);
    }

    [Fact]
    public async Task GetDeliveriesAsync_gecikmis_satiri_Overdue_ve_gun_sayisiyla_doner()
    {
        var today = _clock.Now.Date;
        var title = $"gecikmis-{Guid.NewGuid():N}";
        // QA-46: kartta en yeni 10 gecikmiş gösterilir; dünkü gecikme paylaşılan veritabanında da listede kalır.
        await SeedTaskAsync(title, today.AddDays(-1));

        var deliveries = await _dashboard.GetDeliveriesAsync(new DashboardQueryDto());

        var item = deliveries.Single(d => d.Title == title);
        item.State.ShouldBe(DeliveryState.Overdue);
        item.OverdueDays.ShouldBe(1);
    }

    [Fact]
    public async Task GetDeliveriesAsync_bu_hafta_ve_gelecek_hafta_gruplarini_ayirir()
    {
        var today = _clock.Now.Date;
        var weekStart = DashboardPeriod.StartOfWeek(today);
        var marker = Guid.NewGuid().ToString("N")[..8];

        // Bu haftanın içinde kalan ve GEÇMEMİŞ bir gün (bugün) ve gelecek haftanın ortası. QA-46'dan
        // beri geçmiş gün "Gecikmiş" grubuna düşer; hafta başı + 1 Çarşamba'dan itibaren geçmişte kalırdı.
        var thisWeekDue = today;
        var nextWeekDue = weekStart.AddDays(9);

        await SeedTaskAsync($"{marker}-bu-hafta", thisWeekDue);
        await SeedTaskAsync($"{marker}-gelecek-hafta", nextWeekDue);

        // Ay penceresi iki haftayı da kapsasın diye Quarter kullanılır.
        var deliveries = await _dashboard.GetDeliveriesAsync(
            new DashboardQueryDto { Range = DashboardDateRange.Quarter });

        deliveries.Single(d => d.Title == $"{marker}-bu-hafta")
            .GroupKey.ShouldBe(DeliveryGroup.ThisWeek);
        deliveries.Single(d => d.Title == $"{marker}-gelecek-hafta")
            .GroupKey.ShouldBe(DeliveryGroup.NextWeek);
    }

    [Fact]
    public async Task Layout_kaydedilir_okunur_ve_sifirlanir()
    {
        var input = new SaveDashboardLayoutInput
        {
            ViewKey = DashboardDefaultLayouts.Today,
            Cards = new()
            {
                new DashboardCardDto
                {
                    CardKey = "deliveries",
                    ChartType = DashboardChartType.RankBar,
                    X = 0, Y = 0, W = 6, H = 4
                }
            }
        };

        await _dashboard.SaveLayoutAsync(input);

        var saved = await _dashboard.GetLayoutAsync(DashboardDefaultLayouts.Today);
        saved.IsDefault.ShouldBeFalse();
        saved.Cards.ShouldHaveSingleItem().CardKey.ShouldBe("deliveries");

        await _dashboard.ResetLayoutAsync(DashboardDefaultLayouts.Today);

        var afterReset = await _dashboard.GetLayoutAsync(DashboardDefaultLayouts.Today);
        afterReset.IsDefault.ShouldBeTrue();
        afterReset.Cards.Count.ShouldBeGreaterThan(1);
    }

    /// <summary>
    /// Sıfırlama kaydı SİLER; DashboardLayout soft-delete olmadığı için aynı
    /// kullanıcı+görünüm tekrar kaydedilebilmeli (tekil indeks ihlali olmamalı).
    /// </summary>
    [Fact]
    public async Task Layout_sifirlandiktan_sonra_tekrar_kaydedilebilir()
    {
        var input = new SaveDashboardLayoutInput
        {
            ViewKey = DashboardDefaultLayouts.Grants,
            Cards = new()
            {
                new DashboardCardDto { CardKey = "deliveries", W = 4, H = 4 }
            }
        };

        await _dashboard.SaveLayoutAsync(input);
        await _dashboard.ResetLayoutAsync(DashboardDefaultLayouts.Grants);
        await _dashboard.SaveLayoutAsync(input);

        var saved = await _dashboard.GetLayoutAsync(DashboardDefaultLayouts.Grants);
        saved.IsDefault.ShouldBeFalse();
        saved.Cards.ShouldHaveSingleItem().CardKey.ShouldBe("deliveries");
    }

    /// <summary>
    /// Yetkili yolun şekli (SHL-15): finans kartları kilitsiz döner; gelir/gider kaydı olmasa da
    /// altı ayın tamamı gelir — boş-ama-kilitsiz ile kilitli ayrımı bu bayrağa dayanır. Kilit
    /// yolu <c>DashboardFinanceCardLock_Tests</c>'te birim testle ölçülür.
    /// </summary>
    [Fact]
    public async Task Yetkili_kullanicida_finans_kartlari_kilitsiz_doner()
    {
        var approvals = await _dashboard.GetPendingApprovalsAsync();
        approvals.Locked.ShouldBeFalse();
        approvals.Items.ShouldNotBeNull();

        var incomeExpense = await _dashboard.GetIncomeExpenseAsync(new DashboardQueryDto());
        incomeExpense.Locked.ShouldBeFalse();
        incomeExpense.Points.Count.ShouldBe(GetRequiredService<IOptions<DashboardOptions>>().Value.IncomeExpenseMonths);
    }

    private async Task<TaskItem> SeedStaleTaskAsync(string title, int idleDays, Guid? assigneeId = null)
    {
        var task = new TaskItem(Guid.NewGuid(), title, assigneeId: assigneeId,
            tenantId: _currentTenant.Id, now: _clock.Now.AddDays(-idleDays))
        {
            CreationTime = _clock.Now.AddDays(-idleDays)
        };
        return await _taskRepository.InsertAsync(task, autoSave: true);
    }

    /// <summary>Kart listesi sınırla kısalır; özet şeridindeki sayı ve ortalama kısalmaz.</summary>
    [Fact]
    public async Task Ozet_sayilari_kart_listesinin_sinirina_takilmaz()
    {
        var limit = GetRequiredService<IOptions<DashboardOptions>>().Value.MaxListRows;

        using (_currentTenant.Change(Guid.NewGuid()))
        {
            for (var i = 0; i < limit + 3; i++)
            {
                await SeedStaleTaskAsync($"atanmamış-{i}", idleDays: 40);
            }

            var project = new Project(Guid.NewGuid(), _currentTenant.Id, null, "Onay", "ONY-1", "");
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(project, autoSave: true);
            for (var i = 0; i < limit + 2; i++)
            {
                var invoice = new Invoice(Guid.NewGuid(), _currentTenant.Id, project.Id, $"ONY-{i}",
                    _clock.Now.Date, _clock.Now.Date.AddDays(30), 0m, "TRY", InvoiceDirection.Sales, null, null);
                invoice.AddItem(Guid.NewGuid(), "Kalem", 1m, 100m);
                await GetRequiredService<IRepository<Invoice, Guid>>().InsertAsync(invoice, autoSave: true);
            }

            var summary = await _dashboard.GetSummaryAsync(new DashboardQueryDto());

            summary.Blocked.ShouldBe(limit + 3);
            summary.BlockedAvgIdleDays.ShouldBe(40m);
            summary.PendingApprovals.ShouldBe(limit + 2);
            summary.PendingApprovalAmount.ShouldBe((limit + 2) * 100m);

            (await _dashboard.GetBlockedTasksAsync()).Count.ShouldBe(limit);
            (await _dashboard.GetPendingApprovalsAsync()).Items.Count.ShouldBe(limit);
        }
    }

    /// <summary>
    /// Bağımlılık yalnız öncül AÇIKSA tıkar; "bekleyen" sayısı da yalnız açık ardılları sayar.
    /// </summary>
    [Fact]
    public async Task Tikanan_isler_yalniz_acik_bagimliliklari_sayar()
    {
        using (_currentTenant.Change(Guid.NewGuid()))
        {
            var links = GetRequiredService<IRepository<TaskDependency, Guid>>();
            // Atanan kişi gerçek bir kullanıcı olmalı: görevin AssigneeId alanı yabancı anahtardır.
            var someone = Guid.NewGuid();
            await GetRequiredService<IIdentityUserRepository>().InsertAsync(
                new IdentityUser(someone, "tikanan-" + someone.ToString("N")[..8],
                    $"tikanan-{someone:N}@apya.test", _currentTenant.Id), autoSave: true);

            var open = await SeedStaleTaskAsync("öncül açık", 30);
            var done = await SeedStaleTaskAsync("öncül bitti", 30, someone);
            done.ChangeStatus(Apya.Platform.Tasks.TaskStatus.Done, _clock.Now);
            await _taskRepository.UpdateAsync(done, autoSave: true);

            var waiting = await SeedStaleTaskAsync("açık öncülü bekliyor", 20, someone);
            var free = await SeedStaleTaskAsync("öncülü bitmiş", 20, someone);

            await links.InsertAsync(new TaskDependency(Guid.NewGuid(), waiting.Id, open.Id), autoSave: true);
            await links.InsertAsync(new TaskDependency(Guid.NewGuid(), free.Id, done.Id), autoSave: true);
            await links.InsertAsync(new TaskDependency(Guid.NewGuid(), done.Id, open.Id), autoSave: true);

            var blocked = await _dashboard.GetBlockedTasksAsync();

            blocked.Select(b => b.TaskId).ShouldBe(new[] { open.Id, waiting.Id });
            blocked[0].BlockReason.ShouldBe(TaskBlockReason.Unassigned);
            blocked[0].DependentCount.ShouldBe(1);
            blocked[1].BlockReason.ShouldBe(TaskBlockReason.Dependency);
            blocked[1].DependentCount.ShouldBe(0);
        }
    }
}
