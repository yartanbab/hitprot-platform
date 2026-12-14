using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Grants;
using Apya.Platform.Incomes;
using Apya.Platform.Invoices;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Localization;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;
using TaskStatus = Apya.Platform.Tasks.TaskStatus;

namespace Apya.Platform.Assistant;

/// <summary>Cevabın bir satırı; adresi varsa satır o kaydın bağlantısıdır.</summary>
public sealed record AssistantLine(string Text, string? Url = null, bool IsModal = false)
{
    public static implicit operator AssistantLine(string text) => new(text);

    public static implicit operator AssistantLine(LocalizedString text) => new(text.Value);
}

public sealed record AssistantListItem(AssistantLine Line, AssistantRecordRef? Record = null);

/// <summary>Sıralanmış listenin istenen dilimi. <c>Query</c> gerçekten uygulanan sıradır (bkz. <c>OrderRefused</c>).</summary>
public sealed record AssistantListPage(AssistantListQuery Query, List<AssistantListItem> Items, int Total, bool OrderRefused, bool MixedCurrency);

/// <summary>
/// "En uygun 3 hibe", "son 5 gider" (APL-1274): listeyi sıralar ve istenen dilimi verir. Kayıtlar ekranların
/// servislerinden gelir; izin, kiracı ve gizli görev süzgeci onlarındır.
/// </summary>
public class AssistantLists : ITransientDependency
{
    /// <summary>Bellekte sıralanan listelerin okunacak en çok kaydı (ABP'nin sayfa sınırı).</summary>
    private const int MaxRead = 1000;

    private static readonly TaskStatus[] OpenStatuses = { TaskStatus.Todo, TaskStatus.InProgress, TaskStatus.InReview };

    /// <summary>Listede yapılabilen sıralamalar; ilki varsayılandır.</summary>
    public static IReadOnlyDictionary<AssistantList, AssistantOrder[]> Orders { get; } = new Dictionary<AssistantList, AssistantOrder[]>
    {
        [AssistantList.Grants] = new[] { AssistantOrder.Best, AssistantOrder.Soonest, AssistantOrder.Latest, AssistantOrder.Largest, AssistantOrder.Smallest, AssistantOrder.Newest, AssistantOrder.Easiest },
        [AssistantList.Applications] = new[] { AssistantOrder.Soonest, AssistantOrder.Latest, AssistantOrder.Largest, AssistantOrder.Smallest, AssistantOrder.Best },
        [AssistantList.Tasks] = new[] { AssistantOrder.Soonest, AssistantOrder.Latest, AssistantOrder.Best, AssistantOrder.Newest, AssistantOrder.Oldest },
        [AssistantList.Projects] = new[] { AssistantOrder.Soonest, AssistantOrder.Latest, AssistantOrder.Best, AssistantOrder.Risky, AssistantOrder.Largest, AssistantOrder.Smallest, AssistantOrder.Newest, AssistantOrder.Oldest },
        [AssistantList.Invoices] = new[] { AssistantOrder.Newest, AssistantOrder.Oldest, AssistantOrder.Soonest, AssistantOrder.Latest, AssistantOrder.Largest, AssistantOrder.Smallest },
        [AssistantList.Expenses] = new[] { AssistantOrder.Newest, AssistantOrder.Oldest, AssistantOrder.Largest, AssistantOrder.Smallest },
        [AssistantList.Incomes] = new[] { AssistantOrder.Newest, AssistantOrder.Oldest, AssistantOrder.Largest, AssistantOrder.Smallest },
        [AssistantList.Gaps] = new[] { AssistantOrder.Best }
    };

    private readonly IGrantRecommendationAppService _grants;
    private readonly IGrantMyApplicationsAppService _applications;
    private readonly ITaskAppService _tasks;
    private readonly IProjectAppService _projects;
    private readonly IInvoiceAppService _invoices;
    private readonly IExpenseAppService _expenses;
    private readonly IIncomeEntryAppService _incomes;
    private readonly IFirmDataAppService _firmData;
    private readonly AssistantLiveAnswers _liveAnswers;
    private readonly IAuthorizationService _authorization;
    private readonly IStringLocalizer<PlatformResource> _l;
    private readonly IClock _clock;

    public AssistantLists(
        IGrantRecommendationAppService grants,
        IGrantMyApplicationsAppService applications,
        ITaskAppService tasks,
        IProjectAppService projects,
        IInvoiceAppService invoices,
        IExpenseAppService expenses,
        IIncomeEntryAppService incomes,
        IFirmDataAppService firmData,
        AssistantLiveAnswers liveAnswers,
        IAuthorizationService authorization,
        IStringLocalizer<PlatformResource> localizer,
        IClock clock)
    {
        _grants = grants;
        _applications = applications;
        _tasks = tasks;
        _projects = projects;
        _invoices = invoices;
        _expenses = expenses;
        _incomes = incomes;
        _firmData = firmData;
        _liveAnswers = liveAnswers;
        _authorization = authorization;
        _l = localizer;
        _clock = clock;
    }

    public static string PermissionOf(AssistantList list) => list switch
    {
        AssistantList.Tasks => PlatformPermissions.Tasks.Default,
        AssistantList.Projects => PlatformPermissions.Projects.Default,
        AssistantList.Invoices => PlatformPermissions.Invoices.Default,
        AssistantList.Expenses => PlatformPermissions.Expenses.Default,
        AssistantList.Incomes => PlatformPermissions.Incomes.Default,
        _ => PlatformPermissions.Grants.Default
    };

    /// <summary>Süzgeç bu listede uygulanıyor mu; uygulanmayan başlıkta da yazılmaz.</summary>
    public static bool Supports(AssistantList list, AssistantListFilter filter) => filter switch
    {
        AssistantListFilter.Overdue => list is AssistantList.Tasks or AssistantList.Projects or AssistantList.Invoices,
        AssistantListFilter.Week => list == AssistantList.Tasks,
        AssistantListFilter.Unpaid => list == AssistantList.Invoices,
        _ => false
    };

    public static string PageOf(AssistantList list) => list switch
    {
        AssistantList.Tasks => "/Tasks",
        AssistantList.Projects => "/Projects",
        AssistantList.Invoices => "/Invoices",
        AssistantList.Expenses => "/Expenses",
        AssistantList.Incomes => "/Incomes",
        AssistantList.Applications => "/Grants/MyApplications",
        AssistantList.Gaps => "/CompanyProfile/Data",
        _ => "/Grants"
    };

    /// <summary>Hazır canlı cevabın gösterdiği liste: ardından gelen "en acil 2 tanesi" onu sorar.</summary>
    public static AssistantListQuery? OfAnswer(string questionKey) => questionKey switch
    {
        "OverdueTasks" => new(AssistantList.Tasks, AssistantOrder.Soonest, 0, AssistantLiveAnswers.MaxItems, AssistantListFilter.Overdue),
        "WeekTasks" => new(AssistantList.Tasks, AssistantOrder.Soonest, 0, AssistantLiveAnswers.MaxItems, AssistantListFilter.Week),
        "MyTasks" => new(AssistantList.Tasks, AssistantOrder.Soonest, 0, AssistantLiveAnswers.MaxItems),
        "ProjectsAtRisk" => new(AssistantList.Projects, AssistantOrder.Risky, 0, AssistantLiveAnswers.MaxItems),
        "GrantsSuitable" => new(AssistantList.Grants, AssistantOrder.Best, 0, AssistantLiveAnswers.MaxItems),
        "MyApplications" or "GrantDeadlines" => new(AssistantList.Applications, AssistantOrder.Soonest, 0, AssistantLiveAnswers.MaxItems),
        "CompanyGaps" => new(AssistantList.Gaps, AssistantOrder.Best, 0, AssistantLiveAnswers.MaxItems),
        _ => null
    };

    public async Task<AssistantListPage> ReadAsync(AssistantListQuery query, Guid userId)
    {
        var refused = !Orders[query.List].Contains(query.Order)
                      || (query.List == AssistantList.Projects && query.Order is AssistantOrder.Largest or AssistantOrder.Smallest
                          && !await _authorization.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget));
        if (refused) { query = query with { Order = Orders[query.List][0] }; }

        var (items, total, mixed) = query.List switch
        {
            AssistantList.Grants => await GrantsAsync(query),
            AssistantList.Applications => await ApplicationsAsync(query),
            AssistantList.Tasks => await TasksAsync(query, userId),
            AssistantList.Projects => await ProjectsAsync(query),
            AssistantList.Invoices => await InvoicesAsync(query),
            AssistantList.Expenses => await ExpensesAsync(query),
            AssistantList.Incomes => await IncomesAsync(query),
            _ => await GapsAsync(query)
        };
        return new AssistantListPage(query, items, total, refused, mixed);
    }

    private async Task<(List<AssistantListItem>, int, bool)> GrantsAsync(AssistantListQuery query)
    {
        // Servisin sırası kart akışının sırasıdır: kova, tercih, puan.
        var calls = await _grants.GetMyRecommendationsAsync();
        if (query.Order == AssistantOrder.Newest) { calls = calls.Where(c => c.IsNew).ToList(); }
        var sorted = query.Order switch
        {
            AssistantOrder.Soonest => calls.Where(c => c.DaysRemaining >= 0).OrderBy(c => c.DaysRemaining),
            AssistantOrder.Latest => calls.Where(c => c.DaysRemaining >= 0).OrderByDescending(c => c.DaysRemaining),
            AssistantOrder.Largest or AssistantOrder.Smallest => ByAmount(calls, query.Order, c => c.MaxAmount, c => c.Currency),
            AssistantOrder.Easiest => calls.OrderBy(c => c.Difficulty),
            _ => calls.OrderBy(_ => 0)
        };

        return Page(query, sorted.ToList(), c => new AssistantListItem(new AssistantLine(
                Join(c.GrantName, _l["Assistant:List:Score", c.Score],
                    query.Order is AssistantOrder.Largest or AssistantOrder.Smallest && c.MaxAmount is { } amount ? Money(amount, c.Currency) : null,
                    Day(c.Deadline)),
                "/Grants/Detail?id=" + c.GrantCallId)),
            IsMixed(query, calls.Where(c => c.MaxAmount > 0).Select(c => c.Currency)));
    }

    private async Task<(List<AssistantListItem>, int, bool)> ApplicationsAsync(AssistantListQuery query)
    {
        var open = (await _applications.GetAsync()).Items.Where(a => !a.IsClosed).ToList();
        var sorted = query.Order switch
        {
            AssistantOrder.Latest => open.OrderByDescending(a => a.DaysRemaining ?? int.MinValue),
            AssistantOrder.Largest => open.Where(a => a.Amount > 0).OrderByDescending(a => a.Amount),
            AssistantOrder.Smallest => open.Where(a => a.Amount > 0).OrderBy(a => a.Amount),
            AssistantOrder.Best => open.OrderByDescending(a => a.ProgressPercent),
            _ => open.OrderBy(a => a.DaysRemaining is >= 0 ? a.DaysRemaining : int.MaxValue)
        };
        return Page(query, sorted.ToList(), a => new AssistantListItem(
            new AssistantLine(Join(a.GrantName, _liveAnswers.StatusOf(a),
                query.Order is AssistantOrder.Largest or AssistantOrder.Smallest ? Money(a.Amount ?? 0, "TRY") : Day(a.Deadline)), AssistantLiveAnswers.ApplicationUrl(a.Id)),
            new AssistantRecordRef(AssistantRecordRef.Grant, a.Id)));
    }

    private async Task<(List<AssistantListItem>, int, bool)> TasksAsync(AssistantListQuery query, Guid userId)
    {
        var today = _clock.Now.Date;
        var input = new GetTasksInput
        {
            AssigneeId = query.Filter.HasFlag(AssistantListFilter.Everyone) ? null : userId,
            Statuses = OpenStatuses.ToList(),
            MinDueDate = query.Filter.HasFlag(AssistantListFilter.Week) ? today : null,
            MaxDueDate = query.Filter.HasFlag(AssistantListFilter.Overdue) ? today.AddSeconds(-1)
                : query.Filter.HasFlag(AssistantListFilter.Week) ? today.AddDays(8).AddSeconds(-1) : null,
            Sorting = query.Order switch
            {
                AssistantOrder.Latest => "dueDate desc",
                AssistantOrder.Best => "priority desc, dueDate",
                AssistantOrder.Newest => "creationTime desc",
                AssistantOrder.Oldest => "creationTime",
                _ => "dueDate"
            },
            SkipCount = query.Skip,
            MaxResultCount = query.Take
        };

        var page = await _tasks.GetListAsync(input);
        return (page.Items.Select(t => new AssistantListItem(
            new AssistantLine(_liveAnswers.TaskLine(t), AssistantLiveAnswers.TaskUrl(t.Id)),
            new AssistantRecordRef(AssistantRecordRef.Task, t.Id))).ToList(), (int)page.TotalCount, false);
    }

    private async Task<(List<AssistantListItem>, int, bool)> ProjectsAsync(AssistantListQuery query)
    {
        var projects = (await _projects.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = MaxRead })).Items
            .Where(p => p.Status != ProjectStatus.Closed).ToList();
        if (query.Filter.HasFlag(AssistantListFilter.Overdue)) { projects = projects.Where(p => p.OverdueTaskCount > 0 || p.DaysRemaining < 0).ToList(); }

        var sorted = query.Order switch
        {
            AssistantOrder.Latest => projects.Where(p => p.EndDate != null).OrderByDescending(p => p.EndDate),
            AssistantOrder.Best => projects.OrderByDescending(p => p.ProgressPercent),
            AssistantOrder.Risky => projects.Where(p => p.DisplayStatus == "Risk" || p.OverdueTaskCount > 0)
                .OrderByDescending(p => p.DisplayStatus == "Risk").ThenByDescending(p => p.OverdueTaskCount),
            AssistantOrder.Largest or AssistantOrder.Smallest => ByAmount(projects, query.Order, p => p.TotalBudget, p => p.Currency),
            AssistantOrder.Newest => projects.OrderByDescending(p => p.CreationTime),
            AssistantOrder.Oldest => projects.OrderBy(p => p.CreationTime),
            _ => projects.OrderBy(p => p.EndDate ?? DateTime.MaxValue)
        };
        return Page(query, sorted.ToList(), p => new AssistantListItem(
                new AssistantLine(Join(p.Name, query.Order switch
                {
                    AssistantOrder.Largest or AssistantOrder.Smallest => Money(p.TotalBudget, p.Currency),
                    AssistantOrder.Risky => _l["Assistant:R:Overdue", p.OverdueTaskCount].Value.TrimEnd('.'),
                    AssistantOrder.Best => "%" + p.ProgressPercent,
                    _ => Day(p.EndDate)
                }), AssistantLiveAnswers.ProjectUrl(p.Id)),
                new AssistantRecordRef(AssistantRecordRef.Project, p.Id)),
            IsMixed(query, projects.Where(p => p.TotalBudget > 0).Select(p => p.Currency)));
    }

    private async Task<(List<AssistantListItem>, int, bool)> InvoicesAsync(AssistantListQuery query)
    {
        var invoices = (await _invoices.GetListAsync(new GetInvoicesInput { MaxResultCount = MaxRead })).Items
            .Where(i => i.Status != InvoiceStatus.Cancelled).ToList();

        // Vade yalnız ödenmemiş faturada sorulur: ödenenin "en yakın vadesi" iş değildir.
        if (query.Filter.HasFlag(AssistantListFilter.Unpaid) || query.Order is AssistantOrder.Soonest or AssistantOrder.Latest)
        {
            invoices = invoices.Where(i => i.Status != InvoiceStatus.Paid && i.Balance > 0).ToList();
        }

        if (query.Filter.HasFlag(AssistantListFilter.Overdue)) { invoices = invoices.Where(i => i.IsOverdue).ToList(); }

        var sorted = query.Order switch
        {
            AssistantOrder.Oldest => invoices.OrderBy(i => i.InvoiceDate),
            AssistantOrder.Soonest => invoices.OrderBy(i => i.DueDate),
            AssistantOrder.Latest => invoices.OrderByDescending(i => i.DueDate),
            AssistantOrder.Largest or AssistantOrder.Smallest => ByAmount(invoices, query.Order, i => i.TotalAmount, i => i.Currency),
            _ => invoices.OrderByDescending(i => i.InvoiceDate)
        };
        var byDue = query.Order is AssistantOrder.Soonest or AssistantOrder.Latest || query.Filter != AssistantListFilter.None;
        return Page(query, sorted.ToList(), i => new AssistantListItem(
                new AssistantLine(Join(i.InvoiceNumber, i.CustomerName, Money(i.TotalAmount, i.Currency), Day(byDue ? i.DueDate : i.InvoiceDate)),
                    AssistantLiveAnswers.InvoiceUrl(i.Id)),
                new AssistantRecordRef(AssistantRecordRef.Invoice, i.Id)),
            IsMixed(query, invoices.Select(i => i.Currency)));
    }

    private async Task<(List<AssistantListItem>, int, bool)> ExpensesAsync(AssistantListQuery query)
    {
        var page = await _expenses.GetListAsync(new GetExpensesInput
        {
            Sorting = MoneySorting(query.Order, "expenseDate"), SkipCount = query.Skip, MaxResultCount = query.Take
        });
        var canOpen = await _authorization.IsGrantedAsync(PlatformPermissions.Expenses.Edit);
        return (page.Items.Select(e => new AssistantListItem(new AssistantLine(
            Join(e.Title, Money(e.Amount, e.Currency), Day(e.ExpenseDate)), canOpen ? "/Expenses/EditModal?id=" + e.Id : null, canOpen))).ToList(),
            (int)page.TotalCount, false);
    }

    private async Task<(List<AssistantListItem>, int, bool)> IncomesAsync(AssistantListQuery query)
    {
        var page = await _incomes.GetListAsync(new GetIncomeEntriesInput
        {
            Sorting = MoneySorting(query.Order, "incomeDate"), SkipCount = query.Skip, MaxResultCount = query.Take
        });
        var canOpen = await _authorization.IsGrantedAsync(PlatformPermissions.Incomes.Edit);
        return (page.Items.Select(e => new AssistantListItem(new AssistantLine(
            Join(e.Title, Money(e.Amount, e.Currency), Day(e.IncomeDate)), canOpen ? "/Incomes/EditModal?id=" + e.Id : null, canOpen))).ToList(),
            (int)page.TotalCount, false);
    }

    private async Task<(List<AssistantListItem>, int, bool)> GapsAsync(AssistantListQuery query)
        => Page(query, await _firmData.GetMyGapsAsync(), g => new AssistantListItem(_liveAnswers.GapLine(g)));

    /// <summary>Tutar ₺ defter karşılığıyla sıralanır: 1.000 EUR, 5.000 TRY'den büyüktür.</summary>
    private static string MoneySorting(AssistantOrder order, string date) => order switch
    {
        AssistantOrder.Largest => "bookAmount desc",
        AssistantOrder.Smallest => "bookAmount",
        AssistantOrder.Oldest => date,
        _ => date + " desc"
    };

    /// <summary>Kur bu listelerde tutulmaz; farklı para birimleri karıştırılmadan, çok kullanılandan başlayarak sıralanır.</summary>
    private static IEnumerable<T> ByAmount<T>(List<T> items, AssistantOrder order, Func<T, decimal?> amount, Func<T, string> currency)
    {
        var groups = items.Where(i => amount(i) > 0).GroupBy(currency).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
        return groups.SelectMany(g => order == AssistantOrder.Largest ? g.OrderByDescending(amount) : g.OrderBy(amount));
    }

    private static bool IsMixed(AssistantListQuery query, IEnumerable<string> currencies)
        => query.Order is AssistantOrder.Largest or AssistantOrder.Smallest && currencies.Distinct().Count() > 1;

    private static (List<AssistantListItem>, int, bool) Page<T>(AssistantListQuery query, List<T> sorted, Func<T, AssistantListItem> item, bool mixed = false)
        => (sorted.Skip(query.Skip).Take(query.Take).Select(item).ToList(), sorted.Count, mixed);

    private static string Join(params string?[] parts) => string.Join(" · ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private static string? Day(DateTime? date) => date?.ToString("d MMMM yyyy", CultureInfo.CurrentUICulture);

    private static string Money(decimal amount, string currency) => amount.ToString("#,0.##", CultureInfo.CurrentUICulture) + " " + currency;
}
