using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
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

/// <summary>
/// Canlı bilgi soruları ("geciken görevim var mı"). Yeni hesap YOK: sayılar, cevabın düğmesinin açtığı
/// ekranı besleyen servislerden gelir; ikinci bir hesap ekranla farklı sayı söylerdi. İzin, kiracı ve gizli
/// görev süzgeci de o servislerindir.
/// </summary>
public class AssistantLiveAnswers : ITransientDependency
{
    internal const int MaxItems = 3;

    /// <summary>Okunacak en çok proje (ABP'nin sayfa sınırı).</summary>
    private const int MaxRead = 1000;

    /// <summary>Görev listesinin "Gecikmiş" ve "7 gün" süzgeçleriyle aynı açık durumlar (Pages/Tasks/index.js).</summary>
    private static readonly TaskStatus[] OpenStatuses = { TaskStatus.Todo, TaskStatus.InProgress, TaskStatus.InReview };

    private readonly ITaskAppService _tasks;
    private readonly IProjectAppService _projects;
    private readonly IGrantRecommendationAppService _recommendations;
    private readonly IGrantMyApplicationsAppService _applications;
    private readonly IFirmDataAppService _firmData;
    private readonly IAuthorizationService _authorization;
    private readonly IStringLocalizer<PlatformResource> _l;
    private readonly IClock _clock;

    public AssistantLiveAnswers(
        ITaskAppService tasks,
        IProjectAppService projects,
        IGrantRecommendationAppService recommendations,
        IGrantMyApplicationsAppService applications,
        IFirmDataAppService firmData,
        IAuthorizationService authorization,
        IStringLocalizer<PlatformResource> localizer,
        IClock clock)
    {
        _tasks = tasks;
        _projects = projects;
        _recommendations = recommendations;
        _applications = applications;
        _firmData = firmData;
        _authorization = authorization;
        _l = localizer;
        _clock = clock;
    }

    /// <summary>İlk satır özet, sonrakiler ayrıntı. Soru canlı bilgi sormuyorsa null.</summary>
    public async Task<List<AssistantLine>?> FindAsync(string key, Guid userId) => key switch
    {
        "OverdueTasks" => await OverdueTasksAsync(userId),
        "WeekTasks" => await WeekTasksAsync(userId),
        "MyTasks" => await MyTasksAsync(userId),
        "ProjectsAtRisk" => await ProjectsAtRiskAsync(),
        "GrantsSuitable" => await GrantsSuitableAsync(),
        "MyApplications" => await MyApplicationsAsync(),
        "GrantDeadlines" => await GrantDeadlinesAsync(),
        "CompanyGaps" => await CompanyGapsAsync(),
        _ => null
    };

    private async Task<List<AssistantLine>> OverdueTasksAsync(Guid userId)
    {
        var mine = await _tasks.GetListAsync(Overdue(userId));
        var everyone = (await _tasks.GetSummaryAsync(new GetTasksInput())).Overdue;

        var lines = mine.TotalCount == 0
            ? Lines(_l["Assistant:L:OverdueTasks:None"])
            : WithItems(_l["Assistant:L:OverdueTasks", mine.TotalCount], mine.Items.Select(TaskLink), mine.TotalCount);
        if (everyone > mine.TotalCount) { lines.Add(_l["Assistant:L:OverdueTasks:Everyone", everyone]); }
        return lines;
    }

    private async Task<List<AssistantLine>> WeekTasksAsync(Guid userId)
    {
        var today = _clock.Now.Date;
        var mine = await _tasks.GetListAsync(Open(userId, today, today.AddDays(8).AddSeconds(-1)));
        var everyone = (await _tasks.GetSummaryAsync(new GetTasksInput())).DueIn7Days;

        var lines = mine.TotalCount == 0
            ? Lines(_l["Assistant:L:WeekTasks:None"])
            : WithItems(_l["Assistant:L:WeekTasks", mine.TotalCount], mine.Items.Select(TaskLink), mine.TotalCount);
        if (everyone > mine.TotalCount) { lines.Add(_l["Assistant:L:WeekTasks:Everyone", everyone]); }
        return lines;
    }

    private async Task<List<AssistantLine>> MyTasksAsync(Guid userId)
    {
        var count = (await _tasks.GetSummaryAsync(new GetTasksInput())).AssignedToMe;
        if (count == 0) { return Lines(_l["Assistant:L:MyTasks:None"]); }

        var overdue = (await _tasks.GetListAsync(Overdue(userId))).TotalCount;
        return Lines(_l["Assistant:L:MyTasks", count],
            overdue == 0 ? _l["Assistant:L:MyTasks:NoOverdue"] : _l["Assistant:L:MyTasks:Overdue", overdue]);
    }

    private async Task<List<AssistantLine>> ProjectsAtRiskAsync()
    {
        var summary = await _projects.GetProjectsSummaryAsync();
        if (summary.TotalCount == 0) { return Lines(_l["Assistant:L:ProjectsAtRisk:Empty"]); }

        if (summary.AtRiskCount == 0) { return Lines(_l["Assistant:L:ProjectsAtRisk:None", summary.TotalCount]); }

        var projects = await _projects.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = MaxRead });
        return WithItems(
            _l["Assistant:L:ProjectsAtRisk", summary.TotalCount, summary.AtRiskCount],
            projects.Items.Where(p => p.DisplayStatus == "Risk").OrderByDescending(p => p.OverdueTaskCount).Select(p => new AssistantLine(p.Name, ProjectUrl(p.Id))),
            summary.AtRiskCount);
    }

    private async Task<List<AssistantLine>> GrantsSuitableAsync()
    {
        var calls = await _recommendations.GetMyRecommendationsAsync();
        return calls.Count == 0
            ? Lines(_l["Assistant:L:GrantsSuitable:None"])
            : WithItems(_l["Assistant:L:GrantsSuitable", calls.Count], calls.Select(c => new AssistantLine(DeadlineLine(c.GrantName, c.Deadline), CallUrl(c.GrantCallId))), calls.Count);
    }

    private async Task<List<AssistantLine>> MyApplicationsAsync()
    {
        var applications = await _applications.GetAsync();
        if (applications.Items.Count == 0) { return Lines(_l["Assistant:L:MyApplications:None"]); }
        if (applications.OpenCount == 0) { return Lines(_l["Assistant:L:MyApplications:AllClosed", applications.Items.Count]); }

        return WithItems(
            _l["Assistant:L:MyApplications", applications.OpenCount],
            applications.Items.Where(a => !a.IsClosed).Select(a => new AssistantLine($"{a.GrantName}: {StatusOf(a)}", ApplicationUrl(a.Id))),
            applications.OpenCount);
    }

    private async Task<List<AssistantLine>> GrantDeadlinesAsync()
    {
        var lines = new List<AssistantLine>();

        var application = (await _applications.GetAsync()).Items
            .Where(a => !a.IsClosed && a.DaysRemaining >= 0).MinBy(a => a.DaysRemaining);
        if (application != null)
        {
            lines.Add(new AssistantLine(_l["Assistant:L:GrantDeadlines:Application",
                DeadlineLine(application.GrantName, application.Deadline), application.DaysRemaining!], ApplicationUrl(application.Id)));
        }

        var call = (await _recommendations.GetMyRecommendationsAsync())
            .Where(c => !c.AlreadyApplied && c.DaysRemaining >= 0).MinBy(c => c.DaysRemaining);
        if (call != null)
        {
            lines.Add(new AssistantLine(
                _l["Assistant:L:GrantDeadlines:Call", DeadlineLine(call.GrantName, call.Deadline), call.DaysRemaining!], CallUrl(call.GrantCallId)));
        }

        return lines.Count > 0 ? lines : Lines(_l["Assistant:L:GrantDeadlines:None"]);
    }

    /// <summary>Eksik listesi hibe iznine bağlı; Kurumsal Veriler sayfası değil. İzni olmayana hazır metin kalır.</summary>
    private async Task<List<AssistantLine>?> CompanyGapsAsync()
    {
        if (!await _authorization.IsGrantedAsync(PlatformPermissions.Grants.Default)) { return null; }

        var gaps = await _firmData.GetMyGapsAsync();
        return gaps.Count == 0
            ? Lines(_l["Assistant:L:CompanyGaps:None"])
            : WithItems(
                _l["Assistant:L:CompanyGaps", gaps.Count],
                gaps.Select(GapLine),
                gaps.Count);
    }

    private GetTasksInput Overdue(Guid userId) => Open(userId, null, _clock.Now.Date.AddSeconds(-1));

    private static GetTasksInput Open(Guid userId, DateTime? from, DateTime to) => new()
    {
        AssigneeId = userId, Statuses = OpenStatuses.ToList(), MinDueDate = from, MaxDueDate = to,
        Sorting = "dueDate", MaxResultCount = MaxItems
    };

    /// <summary>Başvurularım satırındaki durum cümlesi (Pages/Grants/MyApplications.js ile aynı öncelik).</summary>
    internal string StatusOf(GrantMyApplicationRowDto row)
    {
        if (row.AppealPending) { return _l["Grants:Mine:Action:AppealPending"]; }
        return row.IsRejected
            ? _l["Grants:Mine:Action:Rejected", row.AppealDaysLeft ?? 0]
            : _l["Grants:Mine:Action:" + row.NextAction, row.NextActionValue];
    }

    internal static string TaskUrl(Guid id) => "/Tasks/Detail/" + id;

    internal static string ProjectUrl(Guid id) => "/Projects/ProjectDetails/" + id;

    internal static string InvoiceUrl(Guid id) => "/Invoices?invoiceId=" + id;

    internal static string ApplicationUrl(Guid id) => "/Grants/Wizard?id=" + id;

    internal static string CallUrl(Guid grantCallId) => "/Grants/Detail?id=" + grantCallId;

    internal AssistantLine GapLine(FirmDataGapDto gap)
        => new(gap.UnlockCount > 0 ? _l["Assistant:L:CompanyGaps:Item", gap.Name, gap.UnlockCount] : gap.Name, gap.Url);

    private AssistantLine TaskLink(TaskDto task) => new(TaskLine(task), TaskUrl(task.Id));

    internal string TaskLine(TaskDto task) => DeadlineLine(task.Title, task.DueDate);

    private string DeadlineLine(string name, DateTime? date) => date == null
        ? name
        : _l["Assistant:L:WithDate", name, date.Value.ToString("d MMMM yyyy", CultureInfo.CurrentUICulture)];

    private List<AssistantLine> WithItems(string summary, IEnumerable<AssistantLine> items, long total)
    {
        var lines = Lines(summary);
        lines.AddRange(items.Take(MaxItems));
        if (total > MaxItems) { lines.Add(_l["Assistant:L:More", total - MaxItems]); }
        return lines;
    }

    private static List<AssistantLine> Lines(params string[] lines) => lines.Select(line => new AssistantLine(line)).ToList();
}
