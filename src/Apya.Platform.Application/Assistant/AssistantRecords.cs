using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Invoices;
using Apya.Platform.Localization;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Search;
using Apya.Platform.Tasks;
using Microsoft.Extensions.Localization;
using Volo.Abp;
using Volo.Abp.Auditing;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using TaskStatus = Apya.Platform.Tasks.TaskStatus;

namespace Apya.Platform.Assistant;

public sealed record AssistantRecordHit(AssistantRecordRef Record, string Title, string? Subtitle);

/// <summary>Kaydın adı, sayfası ve sorulan bilgisi; ilk satır özettir.</summary>
public sealed record AssistantRecordFacts(string Title, string Url, List<AssistantLine> Lines);

/// <summary>
/// Adı geçen kaydı bulur ve güncel bilgisini söyler (APL-1272). Yeni hesap YOK: bilgi, kaydın kendi ekranını
/// besleyen servislerden gelir; izin, kiracı ve gizli görev süzgeci de onlarındır.
/// </summary>
public class AssistantRecords : ITransientDependency
{
    private const int MaxItems = 3;
    private const int MaxPeople = 5;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly Dictionary<string, AssistantAspect[]> Supported = new()
    {
        [AssistantRecordRef.Project] = new[]
        {
            AssistantAspect.Status, AssistantAspect.Tasks, AssistantAspect.Budget, AssistantAspect.Deadline, AssistantAspect.Assignee
        },
        [AssistantRecordRef.Task] = new[] { AssistantAspect.Status, AssistantAspect.Assignee, AssistantAspect.Deadline },
        [AssistantRecordRef.Invoice] = new[] { AssistantAspect.Status, AssistantAspect.Payment, AssistantAspect.Deadline },
        [AssistantRecordRef.Grant] = new[] { AssistantAspect.Status, AssistantAspect.Budget, AssistantAspect.Deadline }
    };

    private readonly IRecordSearchAppService _search;
    private readonly IProjectAppService _projects;
    private readonly IProjectBudgetAppService _budgets;
    private readonly ITaskAppService _tasks;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly IInvoiceAppService _invoices;
    private readonly IGrantMyApplicationsAppService _applications;
    private readonly AssistantLiveAnswers _liveAnswers;
    private readonly IAuditingManager _auditing;
    private readonly IStringLocalizer<PlatformResource> _l;
    private readonly IClock _clock;

    public AssistantRecords(
        IRecordSearchAppService search,
        IProjectAppService projects,
        IProjectBudgetAppService budgets,
        ITaskAppService tasks,
        IRepository<TaskItem, Guid> taskRepository,
        IInvoiceAppService invoices,
        IGrantMyApplicationsAppService applications,
        AssistantLiveAnswers liveAnswers,
        IAuditingManager auditing,
        IStringLocalizer<PlatformResource> localizer,
        IClock clock)
    {
        _search = search;
        _projects = projects;
        _budgets = budgets;
        _tasks = tasks;
        _taskRepository = taskRepository;
        _invoices = invoices;
        _applications = applications;
        _liveAnswers = liveAnswers;
        _auditing = auditing;
        _l = localizer;
        _clock = clock;
    }

    /// <summary>Bu türde söylenebilen bilgiler.</summary>
    public static IReadOnlyList<AssistantAspect> AspectsOf(string kind) => Supported[kind];

    /// <summary>Kaydı görme izni; projenin parası ayrı bir izindir.</summary>
    public static string PermissionOf(string kind, AssistantAspect aspect) => kind switch
    {
        AssistantRecordRef.Project when aspect is AssistantAspect.Budget or AssistantAspect.Payment => PlatformPermissions.Projects.ViewBudget,
        AssistantRecordRef.Project => PlatformPermissions.Projects.Default,
        AssistantRecordRef.Task => PlatformPermissions.Tasks.Default,
        AssistantRecordRef.Invoice => PlatformPermissions.Invoices.Default,
        _ => PlatformPermissions.Grants.Default
    };

    /// <summary>Sorudaki adın TAMAMINI taşıyan kayıtlar. Adı tam yazılan kayıt varsa yalnız o döner.</summary>
    public async Task<List<AssistantRecordHit>> FindAsync(AssistantRecordQuestion question)
    {
        if (question.TaskNumber is { } number && question.Names.Count == 0)
        {
            // Numara yalnız kimliği verir; görme kuralı kayıt okunurken uygulanır (TaskAppService.GetAsync).
            var task = await _taskRepository.FirstOrDefaultAsync(t => t.Number == number);
            return task == null
                ? new List<AssistantRecordHit>()
                : new List<AssistantRecordHit> { new(new AssistantRecordRef(AssistantRecordRef.Task, task.Id), string.Empty, null) };
        }

        foreach (var term in question.SearchTerms.SelectMany(Variants).Distinct())
        {
            List<RecordSearchResultDto> results;

            // Kaydedilmeyen ayrı kapsam: aramanın parametresi denetim kaydına yazılmaz.
            using (_auditing.BeginScope()) { results = await _search.SearchAsync(term); }

            var hits = results
                .Where(r => question.IsNamedBy(r.Title, r.Subtitle))
                .Select(r => AssistantRecordRef.OfUrl(r.Kind, r.Url) is { } record ? new AssistantRecordHit(record, r.Title, r.Subtitle) : null)
                .OfType<AssistantRecordHit>()
                .Where(h => question.Kind == null || h.Record.Kind == question.Kind)
                .ToList();

            // "Kapadokya bütçesi", "Kapadokya görevleri": adı taşıyan görev değil, proje soruluyor.
            if (question.Aspect is AssistantAspect.Budget or AssistantAspect.Tasks)
            {
                hits = Prefer(hits, h => h.Record.Kind == AssistantRecordRef.Project);
            }

            hits = Prefer(hits, h => question.IsFullName(h.Title));
            if (hits.Count > 0) { return hits; }
        }

        return new List<AssistantRecordHit>();
    }

    /// <summary>Kaydın sorulan bilgisi. Silinmiş, başka kuruma ait ya da gizli kayıtta null: hangisi olduğu söylenmez.</summary>
    public async Task<AssistantRecordFacts?> ReadAsync(AssistantRecordRef record, AssistantAspect aspect)
    {
        // Faturanın "tutarı" ile "ödemesi" aynı satırdır; projede ve başvuruda ikisi de para sorusudur.
        if (aspect is AssistantAspect.Budget or AssistantAspect.Payment)
        {
            aspect = record.Kind == AssistantRecordRef.Invoice ? AssistantAspect.Payment : AssistantAspect.Budget;
        }

        try
        {
            var facts = record.Kind switch
            {
                AssistantRecordRef.Project => await ProjectAsync(record.Id, aspect),
                AssistantRecordRef.Task => await TaskAsync(record.Id, aspect),
                AssistantRecordRef.Invoice => await InvoiceAsync(record.Id, aspect),
                _ => await GrantAsync(record.Id, aspect)
            };
            if (!Supported[record.Kind].Contains(aspect)) { facts?.Lines.Insert(0, _l["Assistant:R:NotKept"]); }
            return facts;
        }
        catch (Exception e) when (e is EntityNotFoundException or AbpAuthorizationException or BusinessException)
        {
            return null;
        }
    }

    private async Task<AssistantRecordFacts> ProjectAsync(Guid id, AssistantAspect aspect)
    {
        var project = await _projects.GetDetailAsync(id);
        var end = Due("ProjectEnd", project.EndDate, project.Status == ProjectStatus.Closed);
        var lines = new List<AssistantLine>();
        switch (aspect)
        {
            case AssistantAspect.Budget:
                lines.AddRange(await BudgetAsync(id));
                break;
            case AssistantAspect.Tasks:
                lines.AddRange(Progress(project));
                lines.AddRange(project.Tasks.Where(IsOpen).OrderBy(t => t.DueDate ?? DateTime.MaxValue).Take(MaxItems)
                    .Select(t => new AssistantLine(_l["Assistant:R:NextTask", _liveAnswers.TaskLine(t)], AssistantLiveAnswers.TaskUrl(t.Id))));
                break;
            case AssistantAspect.Deadline:
                lines.Add(end);
                break;
            case AssistantAspect.Assignee:
                lines.Add(People(project));
                break;
            default:
                lines.Add(_l["Assistant:R:Project:" + project.Status]);
                lines.AddRange(Progress(project));
                if (project.Status == ProjectStatus.Active && project.AiRiskColor == "danger") { lines.Add(_l["Assistant:R:AtRisk"]); }
                lines.Add(end);
                break;
        }

        return new AssistantRecordFacts(project.Name, AssistantLiveAnswers.ProjectUrl(id), lines);
    }

    private List<AssistantLine> Progress(ProjectDetailDto project)
    {
        if (project.TaskCount == 0) { return new List<AssistantLine> { _l["Assistant:R:Progress:None"] }; }

        var lines = new List<AssistantLine> { _l["Assistant:R:Progress", project.TaskCount, project.CompletedTaskCount, project.ProgressPercent] };
        if (project.OverdueTaskCount > 0) { lines.Add(_l["Assistant:R:Overdue", project.OverdueTaskCount]); }
        return lines;
    }

    private string People(ProjectDetailDto project)
    {
        var names = project.Tasks.Select(t => t.AssigneeName).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList();
        return names.Count == 0
            ? _l["Assistant:R:People:None"]
            : _l["Assistant:R:People", names.Count, string.Join(", ", names.Take(MaxPeople)) + (names.Count > MaxPeople ? "…" : string.Empty)];
    }

    private async Task<List<AssistantLine>> BudgetAsync(Guid projectId)
    {
        var budget = await _budgets.GetOverviewAsync(projectId);
        string Money(decimal amount) => MoneyOf(amount, budget.Currency);

        return budget.ApprovedBudget <= 0
            ? new List<AssistantLine> { _l["Assistant:R:Budget:None"], _l["Assistant:R:Spent", Money(budget.SpentAmount)] }
            : new List<AssistantLine>
            {
                _l["Assistant:R:Budget", Money(budget.ApprovedBudget), Money(budget.SpentAmount), budget.BudgetUsagePercent],
                budget.IsOverBudget
                    ? _l["Assistant:R:Budget:Over", Money(-budget.RemainingBudget)]
                    : _l["Assistant:R:Budget:Left", Money(budget.RemainingBudget)]
            };
    }

    private async Task<AssistantRecordFacts> TaskAsync(Guid id, AssistantAspect aspect)
    {
        var task = await _tasks.GetAsync(id);
        string assignee = string.IsNullOrWhiteSpace(task.AssigneeName)
            ? _l["Assistant:R:Assignee:None"]
            : _l["Assistant:R:Assignee", task.AssigneeName];
        var due = Due("TaskDue", task.DueDate, !IsOpen(task));

        var lines = aspect switch
        {
            AssistantAspect.Assignee => new List<AssistantLine> { assignee },
            AssistantAspect.Deadline => new List<AssistantLine> { due },
            _ => new List<AssistantLine> { _l["Assistant:R:State", _l["Tasks:Status:" + task.Status].Value], assignee, due }
        };
        if (aspect is not (AssistantAspect.Assignee or AssistantAspect.Deadline) && task.SubTasks.Count > 0)
        {
            lines.Add(_l["Assistant:R:Subtasks", task.SubTasks.Count, task.SubTasks.Count(t => t.Status == TaskStatus.Done)]);
        }

        return new AssistantRecordFacts($"{task.Code} · {task.Title}", AssistantLiveAnswers.TaskUrl(id), lines);
    }

    private async Task<AssistantRecordFacts> InvoiceAsync(Guid id, AssistantAspect aspect)
    {
        var invoice = await _invoices.GetAsync(id);
        var due = Due("InvoiceDue", invoice.DueDate, invoice.Status is InvoiceStatus.Paid or InvoiceStatus.Cancelled);
        string payment = _l["Assistant:R:Payment", MoneyOf(invoice.TotalAmount, invoice.Currency),
            MoneyOf(invoice.PaidAmount, invoice.Currency), MoneyOf(invoice.Balance, invoice.Currency)];

        return new AssistantRecordFacts(invoice.InvoiceNumber, AssistantLiveAnswers.InvoiceUrl(id), aspect switch
        {
            AssistantAspect.Payment => new List<AssistantLine> { payment },
            AssistantAspect.Deadline => new List<AssistantLine> { due },
            _ => new List<AssistantLine>
            {
                _l["Assistant:R:State", _l["Invoice:Status:" + (invoice.IsOverdue ? InvoiceStatus.Overdue : invoice.Status)].Value], payment, due
            }
        });
    }

    private async Task<AssistantRecordFacts?> GrantAsync(Guid id, AssistantAspect aspect)
    {
        var application = (await _applications.GetAsync()).Items.FirstOrDefault(a => a.Id == id);
        if (application == null) { return null; }

        var due = Due("GrantDue", application.Deadline, application.IsClosed || application.SubmittedAt != null);
        string amount = application.Amount is { } value
            ? _l[application.IsApprovedAmount ? "Assistant:R:Amount:Approved" : "Assistant:R:Amount", MoneyOf(value, "TRY")]
            : _l["Assistant:R:Amount:None"];

        return new AssistantRecordFacts(application.GrantName, AssistantLiveAnswers.ApplicationUrl(id), aspect switch
        {
            AssistantAspect.Deadline => new List<AssistantLine> { due },
            AssistantAspect.Budget => new List<AssistantLine> { amount },
            _ => new List<AssistantLine> { _l["Assistant:R:State", _liveAnswers.StatusOf(application)], due, amount }
        });
    }

    /// <summary>"Son tarihi: 5 Ocak 2027 (20 gün kaldı)"; bitmiş işte kalan gün yazılmaz.</summary>
    private string Due(string label, DateTime? date, bool finished)
    {
        if (date == null) { return _l[$"Assistant:R:{label}:None"]; }

        var day = date.Value.ToString("d MMMM yyyy", CultureInfo.CurrentUICulture);
        var left = (date.Value.Date - _clock.Now.Date).Days;
        var distance = left > 0 ? _l["Assistant:R:DaysLeft", left] : left == 0 ? _l["Assistant:R:Today"] : _l["Assistant:R:DaysPast", -left];
        return _l["Assistant:R:" + label, finished ? day : $"{day} ({distance.Value})"];
    }

    private static bool IsOpen(TaskDto task) => task.Status is not (TaskStatus.Done or TaskStatus.Cancelled);

    private static string MoneyOf(decimal amount, string currency)
        => amount.ToString("#,0.##", CultureInfo.CurrentUICulture) + " " + currency;

    /// <summary>
    /// "kapadokyanın" adın içinde geçmez: bulunamazsa son üç harf atılır. Büyük harfli biçim, veritabanının "istanbul"
    /// ile "İstanbul"u ayrı saydığı durum içindir.
    /// </summary>
    private static IEnumerable<string> Variants(string term)
    {
        if (term.Any(char.IsDigit)) { return new[] { term }; }

        var stem = term.Length >= 7 ? term[..^3] : term;
        return new[] { term, stem, Turkish.TextInfo.ToTitleCase(stem.ToLower(Turkish)) };
    }

    private static List<AssistantRecordHit> Prefer(List<AssistantRecordHit> hits, Func<AssistantRecordHit, bool> preferred)
        => hits.Any(preferred) ? hits.Where(preferred).ToList() : hits;
}
