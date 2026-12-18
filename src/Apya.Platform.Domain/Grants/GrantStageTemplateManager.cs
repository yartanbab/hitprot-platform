using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Programın aşama yapılacakları. İşler programlar arasında paylaşılan aşama şablonunda durur
/// (ürün kararı K6b, 2026-12-14); programın şablonu yoksa ilk işle birlikte kendi şablonu açılır.
///
/// <para>Her değişiklikten sonra açık başvuruların <see cref="GrantApplication.CurrentStepId"/>'si
/// listeyle yeniden hizalanır: adımı silinen ya da başka aşamaya geçen başvuru, kendi aşamasının ilk
/// işine alınır. Başvurunun AŞAMASI buradan hiç değişmez.</para>
/// </summary>
public class GrantStageTemplateManager : DomainService
{
    private readonly IRepository<GrantStageTemplate, Guid> _templateRepo;
    private readonly IRepository<GrantStageTemplateStep, Guid> _stepRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<GrantApplication, Guid> _applicationRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantStageTemplateManager(
        IRepository<GrantStageTemplate, Guid> templateRepo,
        IRepository<GrantStageTemplateStep, Guid> stepRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<GrantApplication, Guid> applicationRepo,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _templateRepo = templateRepo;
        _stepRepo = stepRepo;
        _grantRepo = grantRepo;
        _callRepo = callRepo;
        _applicationRepo = applicationRepo;
        _mtFilter = mtFilter;
    }

    /// <summary>Yeni iş aşamasının sonuna eklenir.</summary>
    public async Task AddStepAsync(
        Grant grant, string name, GrantFilePhase phase, GrantPartyRole owner, GrantSystemPurpose? systemPurpose,
        bool requiresEvidence)
    {
        if (grant.StageTemplateId == null) { await OpenTemplateAsync(grant, description: null); }

        var steps = await GetStepsAsync(grant.StageTemplateId!.Value);
        var step = new GrantStageTemplateStep(GuidGenerator.Create(), grant.StageTemplateId.Value, steps.Count, name)
        {
            Owner = owner,
            SystemPurpose = systemPurpose,
            RequiresEvidence = requiresEvidence
        };
        step.SetPhase(phase);
        await _stepRepo.InsertAsync(step, autoSave: true);

        Place(steps, step);
        await SaveOrderAsync(steps);
        await RealignTemplateAsync(grant.StageTemplateId.Value, steps);
    }

    /// <summary>Aşaması değişen iş, yeni aşamasının sonuna geçer.</summary>
    public async Task UpdateStepAsync(
        Grant grant, Guid stepId, string name, GrantFilePhase phase, GrantPartyRole owner, GrantSystemPurpose? systemPurpose,
        bool requiresEvidence)
    {
        var (steps, step) = await GetStepAsync(grant, stepId);
        var moved = step.FilePhase != phase;
        step.SetName(name);
        step.Owner = owner;
        step.SystemPurpose = systemPurpose;
        step.RequiresEvidence = requiresEvidence;
        step.SetPhase(phase);
        await _stepRepo.UpdateAsync(step, autoSave: true);
        if (!moved) { return; }

        steps.Remove(step);
        Place(steps, step);
        await SaveOrderAsync(steps);
        await RealignTemplateAsync(step.StageTemplateId, steps);
    }

    /// <summary>İşi aynı aşamadaki komşusuyla yer değiştirir; aşamanın ucundaysa bir şey yapmaz.</summary>
    public async Task MoveStepAsync(Grant grant, Guid stepId, bool up)
    {
        var (steps, step) = await GetStepAsync(grant, stepId);
        var samePhase = steps.Where(s => s.FilePhase == step.FilePhase).ToList();
        var neighbour = samePhase.ElementAtOrDefault(samePhase.IndexOf(step) + (up ? -1 : 1));
        if (neighbour == null) { return; }

        var (from, to) = (steps.IndexOf(step), steps.IndexOf(neighbour));
        (steps[from], steps[to]) = (neighbour, step);
        await SaveOrderAsync(steps);
    }

    public async Task RemoveStepAsync(Grant grant, Guid stepId)
    {
        var (steps, step) = await GetStepAsync(grant, stepId);
        steps.Remove(step);
        await _stepRepo.DeleteAsync(step, autoSave: true);
        await SaveOrderAsync(steps);
        await RealignTemplateAsync(step.StageTemplateId, steps);
    }

    /// <summary>Programları hazır şablona bağlar.</summary>
    public async Task UseTemplateAsync(IReadOnlyCollection<Grant> grants, Guid templateId)
    {
        await _templateRepo.GetAsync(templateId, includeDetails: false);
        foreach (var grant in grants) { grant.StageTemplateId = templateId; }
        await _grantRepo.UpdateManyAsync(grants, autoSave: true);
        await RealignAsync(grants.Select(g => g.Id).ToList(), await GetStepsAsync(templateId));
    }

    /// <summary>
    /// Programa paylaşılan şablonun kendi kopyasını açar; ortak şablon ve diğer programlar değişmez.
    /// Programın başvuruları bulundukları işin kopyasına geçer.
    /// </summary>
    public async Task CopyTemplateAsync(Grant grant)
    {
        if (grant.StageTemplateId is not { } sourceId) { return; }

        var source = await _templateRepo.GetAsync(sourceId, includeDetails: false);
        var sourceSteps = await GetStepsAsync(sourceId);
        await OpenTemplateAsync(grant, source.Description);

        var steps = sourceSteps.Select((s, order) =>
        {
            var copy = new GrantStageTemplateStep(GuidGenerator.Create(), grant.StageTemplateId!.Value, order, s.Name)
            {
                Note = s.Note,
                Owner = s.Owner,
                Stage = s.Stage,
                SystemPurpose = s.SystemPurpose,
                RequiresEvidence = s.RequiresEvidence,
                RequiredDocumentsNote = s.RequiredDocumentsNote,
                CompletionCondition = s.CompletionCondition,
                ReminderDays = s.ReminderDays
            };
            copy.SetPhase(s.Phase);
            return copy;
        }).ToList();
        await _stepRepo.InsertManyAsync(steps, autoSave: true);

        var copies = sourceSteps.Zip(steps).ToDictionary(p => p.First.Id, p => p.Second.Id);
        await RealignAsync([grant.Id], steps, copies);
    }

    /// <summary>Programın adıyla yalnız onun kullandığı boş şablon.</summary>
    private async Task OpenTemplateAsync(Grant grant, string? description)
    {
        var name = grant.Name.Trim();
        var template = new GrantStageTemplate(GuidGenerator.Create(), name.Length > 96 ? name[..96] : name)
        {
            Description = description
        };
        await _templateRepo.InsertAsync(template, autoSave: true);
        grant.StageTemplateId = template.Id;
        await _grantRepo.UpdateAsync(grant, autoSave: true);
    }

    private async Task<List<GrantStageTemplateStep>> GetStepsAsync(Guid templateId) =>
        (await _stepRepo.GetListAsync(s => s.StageTemplateId == templateId)).OrderBy(s => s.Order).ToList();

    private async Task<(List<GrantStageTemplateStep> Steps, GrantStageTemplateStep Step)> GetStepAsync(Grant grant, Guid stepId)
    {
        var steps = grant.StageTemplateId is { } templateId ? await GetStepsAsync(templateId) : [];
        return (steps, steps.FirstOrDefault(s => s.Id == stepId)
                       ?? throw new EntityNotFoundException(typeof(GrantStageTemplateStep), stepId));
    }

    private static void Place(List<GrantStageTemplateStep> steps, GrantStageTemplateStep step) =>
        steps.Insert(steps.FindLastIndex(s => s.FilePhase <= step.FilePhase) + 1, step);

    private async Task SaveOrderAsync(List<GrantStageTemplateStep> steps)
    {
        var changed = steps.Where((s, order) => s.Order != order).ToList();
        for (var order = 0; order < steps.Count; order++) { steps[order].Order = order; }
        await _stepRepo.UpdateManyAsync(changed, autoSave: true);
    }

    private async Task RealignTemplateAsync(Guid templateId, List<GrantStageTemplateStep> steps) => await RealignAsync(
        (await _grantRepo.GetListAsync(g => g.StageTemplateId == templateId)).Select(g => g.Id).ToList(), steps);

    /// <summary>Başvurular kiracılara aittir; bu yüzden süzgeç kapalı okunur ve yazılır.</summary>
    private async Task RealignAsync(
        List<Guid> grantIds, List<GrantStageTemplateStep> steps, IReadOnlyDictionary<Guid, Guid>? copies = null)
    {
        using (_mtFilter.Disable())
        {
            var callIds = (await _callRepo.GetListAsync(c => grantIds.Contains(c.GrantId))).Select(c => c.Id).ToList();
            var changed = new List<GrantApplication>();
            foreach (var application in await _applicationRepo.GetListAsync(a => callIds.Contains(a.GrantCallId)))
            {
                var currentId = application.CurrentStepId;
                if (currentId is { } old && copies != null && copies.TryGetValue(old, out var copyId)) { currentId = copyId; }

                var target = steps.FirstOrDefault(s => s.Id == currentId && (s.Stage == null || s.Stage == application.Stage))
                             ?? steps.FirstOrDefault(s => s.Stage == application.Stage);
                if (target?.Id == application.CurrentStepId) { continue; }

                if (target == null) { application.ClearStep(); } else { application.MoveToStep(target.Id); }
                changed.Add(application);
            }
            await _applicationRepo.UpdateManyAsync(changed, autoSave: true);
        }
    }
}
