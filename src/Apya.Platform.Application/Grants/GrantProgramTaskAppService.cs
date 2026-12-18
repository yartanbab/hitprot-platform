using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>Künyedeki yapılacakların yazma uçları. Kural <see cref="GrantStageTemplateManager"/>'dadır.</summary>
[Authorize(PlatformPermissions.Grants.ManageCatalog)]
public class GrantProgramTaskAppService : PlatformAppService, IGrantProgramTaskAppService
{
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly GrantStageTemplateManager _templates;

    public GrantProgramTaskAppService(IRepository<Grant, Guid> grantRepo, GrantStageTemplateManager templates)
    {
        _grantRepo = grantRepo;
        _templates = templates;
    }

    public async Task AddAsync(Guid grantId, GrantProgramTaskInput input) => await _templates.AddStepAsync(
        await GetGrantAsync(grantId), input.Name, input.Phase, input.Owner, input.SystemPurpose, input.RequiresEvidence);

    public async Task UpdateAsync(Guid grantId, Guid stepId, GrantProgramTaskInput input) => await _templates.UpdateStepAsync(
        await GetGrantAsync(grantId), stepId, input.Name, input.Phase, input.Owner, input.SystemPurpose, input.RequiresEvidence);

    public async Task MoveAsync(Guid grantId, Guid stepId, bool up) =>
        await _templates.MoveStepAsync(await GetGrantAsync(grantId), stepId, up);

    public async Task RemoveAsync(Guid grantId, Guid stepId) =>
        await _templates.RemoveStepAsync(await GetGrantAsync(grantId), stepId);

    public async Task UseTemplateAsync(Guid grantId, Guid templateId) =>
        await _templates.UseTemplateAsync([await GetGrantAsync(grantId)], templateId);

    public async Task CopyTemplateAsync(Guid grantId) =>
        await _templates.CopyTemplateAsync(await GetGrantAsync(grantId));

    public async Task<int> UseTemplateForIssuerAsync(Guid issuerId, Guid templateId)
    {
        EnsureHostContext();
        var grants = await _grantRepo.GetListAsync(g => g.IssuerId == issuerId && g.StageTemplateId == null);
        await _templates.UseTemplateAsync(grants, templateId);
        return grants.Count;
    }

    private Task<Grant> GetGrantAsync(Guid grantId)
    {
        EnsureHostContext();
        return _grantRepo.GetAsync(grantId);
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Program yapılacakları yalnızca host bağlamında değiştirilebilir.");
        }
    }
}
