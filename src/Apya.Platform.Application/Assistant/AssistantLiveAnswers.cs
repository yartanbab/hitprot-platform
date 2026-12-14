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
    private const int MaxItems = 3;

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
    public async Task<List<string>?> FindAsync(string key, Guid userId) => key switch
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

    private async Task<List<string>> OverdueTasksAsync(Guid userId)
    {
        var mine = await _tasks.GetListAsync(Overdue(userId));
        var everyone = (await _tasks.GetSummaryAsync(new GetTasksInput())).Overdue;

        var lines = mine.TotalCount == 0
            ? Lines(_l["Assistant:L:OverdueTasks:None"])
            : WithItems(_l["Assistant:L:OverdueTasks", mine.TotalCount], mine.Items.Select(TaskLine), mine.TotalCount);
        if (everyone > mine.TotalCount) { lines.Add(_l["Assistant:L:OverdueTasks:Everyone", everyone]); }
        return lines;
    }

    private async Task<List<string>> WeekTasksAsync(Guid userId)
    {
        var today = _clock.Now.Date;
        var mine = await _tasks.GetListAsync(Open(userId, today, today.AddDays(8).AddSeconds(-1)));
        var everyone = (await _tasks.GetSummaryAsync(new GetTasksInput())).DueIn7Days;

        var lines = mine.TotalCount == 0
            ? Lines(_l["Assistant:L:WeekTasks:None"])
            : WithItems(_l["Assistant:L:WeekTasks", mine.TotalCount], mine.Items.Select(TaskLine), mine.TotalCount);
        if (everyone > mine.TotalCount) { lines.Add(_l["Assistant:L:WeekTasks:Everyone", everyone]); }
        return lines;
    }

    private async Task<List<string>> MyTasksAsync(Guid userId)
    {
        var count = (await _tasks.GetSummaryAsync(new GetTasksInput())).AssignedToMe;
        if (count == 0) { return Lines(_l["Assistant:L:MyTasks:None"]); }

        var overdue = (await _tasks.GetListAsync(Overdue(userId))).TotalCount;
        return Lines(_l["Assistant:L:MyTasks", count],
            overdue == 0 ? _l["Assistant:L:MyTasks:NoOverdue"] : _l["Assistant:L:MyTasks:Overdue", overdue]);
    }

    private async Task<List<string>> ProjectsAtRiskAsync()
    {
        var summary = await _projects.GetProjectsSummaryAsync();
        if (summary.TotalCount == 0) { return Lines(_l["Assistant:L:ProjectsAtRisk:Empty"]); }

        return Lines(summary.AtRiskCount == 0
            ? _l["Assistant:L:ProjectsAtRisk:None", summary.TotalCount]
            : _l["Assistant:L:ProjectsAtRisk", summary.TotalCount, summary.AtRiskCount]);
    }

    private async Task<List<string>> GrantsSuitableAsync()
    {
        var calls = await _recommendations.GetMyRecommendationsAsync();
        return calls.Count == 0
            ? Lines(_l["Assistant:L:GrantsSuitable:None"])
            : WithItems(_l["Assistant:L:GrantsSuitable", calls.Count], calls.Select(c => DeadlineLine(c.GrantName, c.Deadline)), calls.Count);
    }

    private async Task<List<string>> MyApplicationsAsync()
    {
        var applications = await _applications.GetAsync();
        if (applications.Items.Count == 0) { return Lines(_l["Assistant:L:MyApplications:None"]); }
        if (applications.OpenCount == 0) { return Lines(_l["Assistant:L:MyApplications:AllClosed", applications.Items.Count]); }

        return WithItems(
            _l["Assistant:L:MyApplications", applications.OpenCount],
            applications.Items.Where(a => !a.IsClosed).Select(a => $"{a.GrantName}: {StatusOf(a)}"),
            applications.OpenCount);
    }

    private async Task<List<string>> GrantDeadlinesAsync()
    {
        var lines = new List<string>();

        var application = (await _applications.GetAsync()).Items
            .Where(a => !a.IsClosed && a.DaysRemaining >= 0).MinBy(a => a.DaysRemaining);
        if (application != null)
        {
            lines.Add(_l["Assistant:L:GrantDeadlines:Application",
                DeadlineLine(application.GrantName, application.Deadline), application.DaysRemaining!]);
        }

        var call = (await _recommendations.GetMyRecommendationsAsync())
            .Where(c => !c.AlreadyApplied && c.DaysRemaining >= 0).MinBy(c => c.DaysRemaining);
        if (call != null)
        {
            lines.Add(_l["Assistant:L:GrantDeadlines:Call", DeadlineLine(call.GrantName, call.Deadline), call.DaysRemaining!]);
        }

        return lines.Count > 0 ? lines : Lines(_l["Assistant:L:GrantDeadlines:None"]);
    }

    /// <summary>Eksik listesi hibe iznine bağlı; Kurumsal Veriler sayfası değil. İzni olmayana hazır metin kalır.</summary>
    private async Task<List<string>?> CompanyGapsAsync()
    {
        if (!await _authorization.IsGrantedAsync(PlatformPermissions.Grants.Default)) { return null; }

        var gaps = await _firmData.GetMyGapsAsync();
        return gaps.Count == 0
            ? Lines(_l["Assistant:L:CompanyGaps:None"])
            : WithItems(
                _l["Assistant:L:CompanyGaps", gaps.Count],
                gaps.Select(g => g.UnlockCount > 0 ? _l["Assistant:L:CompanyGaps:Item", g.Name, g.UnlockCount].Value : g.Name),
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

    internal string TaskLine(TaskDto task) => DeadlineLine(task.Title, task.DueDate);

    private string DeadlineLine(string name, DateTime? date) => date == null
        ? name
        : _l["Assistant:L:WithDate", name, date.Value.ToString("d MMMM yyyy", CultureInfo.CurrentUICulture)];

    private List<string> WithItems(string summary, IEnumerable<string> items, long total)
    {
        var lines = Lines(summary);
        lines.AddRange(items.Take(MaxItems));
        if (total > MaxItems) { lines.Add(_l["Assistant:L:More", total - MaxItems]); }
        return lines;
    }

    private static List<string> Lines(params string[] lines) => lines.ToList();
}
