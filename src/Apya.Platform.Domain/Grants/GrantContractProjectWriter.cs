using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;

namespace Apya.Platform.Grants;

/// <summary>
/// Onaylanan proje planını gerçek kayıtlara yazar: proje, bütçe kalemleri, iş adımları, görevler.
/// Çağıran kurumun bağlamında olmalıdır; proje KURUMUNDUR.
///
/// <para>🔴 Tek kaynak sözleşmedir (K19): başvurunun bütçesi okunmaz ve kalemler ona bağlanmaz.</para>
/// </summary>
public class GrantContractProjectWriter : DomainService
{
    private readonly ProjectManager _projects;
    private readonly TaskManager _tasks;
    private readonly IRepository<Project, Guid> _projectRepo;
    private readonly IRepository<ProjectBudgetLine, Guid> _lineRepo;
    private readonly IRepository<ProjectWorkStep, Guid> _stepRepo;
    private readonly IRepository<TaskItem, Guid> _taskRepo;

    public GrantContractProjectWriter(
        ProjectManager projects,
        TaskManager tasks,
        IRepository<Project, Guid> projectRepo,
        IRepository<ProjectBudgetLine, Guid> lineRepo,
        IRepository<ProjectWorkStep, Guid> stepRepo,
        IRepository<TaskItem, Guid> taskRepo)
    {
        _projects = projects;
        _tasks = tasks;
        _projectRepo = projectRepo;
        _lineRepo = lineRepo;
        _stepRepo = stepRepo;
        _taskRepo = taskRepo;
    }

    public async Task<Project> WriteAsync(
        GrantContract contract, Guid grantId, string code, string name, string description, string? purpose)
    {
        var tenantId = contract.TenantId;
        var plan = contract.GetPlan();

        var project = await _projects.CreateAsync(
            grantId, name, code, description,
            totalBudget: contract.TotalBudget!.Value,
            currency: contract.Currency,
            purpose: purpose,
            startDate: contract.StartDate,
            endDate: contract.EndDate,
            categoryId: ProjectCategoryConsts.SystemIds.GrantProject,
            overrideTenantId: tenantId);
        project.SetSupportRate(contract.GetSupportRate());
        await _projectRepo.InsertAsync(project, autoSave: true);

        // Kimlikler önce dağıtılır: üst kalem listede altından sonra gelebilir, görev ikisine de bağlanır.
        var lineIds = plan.BudgetLines.ToDictionary(l => l.Key, _ => GuidGenerator.Create());
        var stepIds = plan.WorkSteps.ToDictionary(s => s.Key, _ => GuidGenerator.Create());

        await _lineRepo.InsertManyAsync(plan.BudgetLines.Select((source, index) =>
        {
            var line = new ProjectBudgetLine(
                lineIds[source.Key], tenantId, project.Id, (index + 1).ToString("00"), source.Name,
                plannedAmount: source.Amount, approvedAmount: source.Amount, order: index + 1);
            line.SetParent(source.ParentKey == null ? null : lineIds[source.ParentKey]);
            line.SetGrantAmount(source.GrantAmount);
            return line;
        }).ToList(), autoSave: true);

        await _stepRepo.InsertManyAsync(plan.WorkSteps.Select((source, index) => new ProjectWorkStep(
            stepIds[source.Key], tenantId, project.Id, index + 1, source.Name, source.StartDate, source.EndDate)).ToList(),
            autoSave: true);

        var stepStarts = plan.WorkSteps.ToDictionary(s => s.Key, s => s.StartDate);
        var tasks = new List<TaskItem>();
        foreach (var source in plan.Tasks)
        {
            // Görev onay gününde değil planlandığı gün başlar: iş adımının, o yoksa projenin başlangıcında.
            var start = (source.WorkStepKey == null ? null : stepStarts[source.WorkStepKey]) ?? contract.StartDate!.Value;
            var task = new TaskItem(
                GuidGenerator.Create(), source.Title, project.Id,
                startDate: source.DueDate < start ? source.DueDate : start,
                dueDate: source.DueDate,
                tenantId: tenantId);
            task.SetWorkStep(source.WorkStepKey == null ? null : stepIds[source.WorkStepKey]);
            task.SetBudgetLink(source.BudgetLineKey == null ? null : lineIds[source.BudgetLineKey], null);
            task.AssignNumber(await _tasks.GetNextNumberAsync());
            tasks.Add(task);
        }
        await _taskRepo.InsertManyAsync(tasks, autoSave: true);

        return project;
    }
}
