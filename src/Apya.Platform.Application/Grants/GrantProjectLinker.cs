using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Apya.Platform.Projects;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurulan projeyi başvuruya bağlayan ortak adımlar. Projeyi iki yol kurar (başvurudan dönüştürme, sözleşme
/// planının onayı); kod üretimi, aşama, iz ve duyuru ikisinde de aynıdır.
/// </summary>
public class GrantProjectLinker : ITransientDependency
{
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<Project, Guid> _projectRepo;
    private readonly GrantApplicationStepAligner _stepAligner;
    private readonly GrantActivityRecorder _activityRecorder;
    private readonly GrantNotificationDispatcher _notifyDispatcher;
    private readonly IClock _clock;

    public GrantProjectLinker(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<Project, Guid> projectRepo,
        GrantApplicationStepAligner stepAligner,
        GrantActivityRecorder activityRecorder,
        GrantNotificationDispatcher notifyDispatcher,
        IClock clock)
    {
        _appRepo = appRepo;
        _projectRepo = projectRepo;
        _stepAligner = stepAligner;
        _activityRecorder = activityRecorder;
        _notifyDispatcher = notifyDispatcher;
        _clock = clock;
    }

    /// <summary>PRJ-{yıl}-{sıra}: Projeler ekranındaki kod üretimiyle AYNI biçim. Kurumun bağlamında çağrılır.</summary>
    public async Task<string> BuildNextCodeAsync()
    {
        var prefix = $"PRJ-{_clock.Now.Year}-";
        var existing = (await _projectRepo.GetListAsync(p => p.Code.StartsWith(prefix)))
            .Select(p => p.Code).ToList();

        var next = 1;
        foreach (var code in existing)
        {
            if (int.TryParse(code[prefix.Length..], out var seq) && seq >= next)
            {
                next = seq + 1;
            }
        }

        return prefix + next.ToString("D3");
    }

    /// <summary>
    /// 🔴 NTF-02: Dönüşüm bugüne kadar ne iz ne bildirim üretiyordu — sürecin en
    /// sevindirici geçişi ("hibeniz projeye döndü") firma için tamamen sessizdi.
    ///
    /// <para>İz kaydı bildirimden ÖNCE yazılır: host şablonu kapatsa bile zaman
    /// çizelgesi dönüşümü göstermeli.</para>
    /// </summary>
    public async Task LinkAsync(
        GrantApplication application, Project project, string grantName, int budgetLineCount, GrantPartyRole actorRole)
    {
        application.LinkToProject(project.Id);
        await _stepAligner.AlignToStageAsync(application);
        await _appRepo.UpdateAsync(application, autoSave: true);

        await _activityRecorder.RecordAsync(
            application.TenantId, application.Id, GrantActivityKind.ConvertedToProject,
            $"{project.Code} · {budgetLineCount} bütçe kalemi", actorRole);

        await _notifyDispatcher.DispatchToTenantAsync(
            GrantNotificationTrigger.ConvertedToProject,
            application.TenantId,
            new Dictionary<string, string?>
            {
                ["{çağrı_adı}"] = grantName,
                ["{proje_adı}"] = project.Name,
                ["{proje_kodu}"] = project.Code
            },
            // Derin link PROJEYE çıkar: firmanın bundan sonra çalışacağı yer orası.
            nameof(Project), project.Id);
    }
}
