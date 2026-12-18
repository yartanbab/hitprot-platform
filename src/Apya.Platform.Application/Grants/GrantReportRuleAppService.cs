using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>Künyedeki rapor kurallarının yazma uçları. Kural <see cref="GrantReportRuleManager"/>'dadır.</summary>
[Authorize(PlatformPermissions.Grants.ManageCatalog)]
public class GrantReportRuleAppService : PlatformAppService, IGrantReportRuleAppService
{
    private readonly GrantReportRuleManager _rules;

    public GrantReportRuleAppService(GrantReportRuleManager rules)
    {
        _rules = rules;
    }

    public async Task AddAsync(Guid grantId, GrantReportRuleInput input)
    {
        EnsureHostContext();
        await _rules.AddAsync(grantId, ToValues(input));
    }

    public async Task UpdateAsync(Guid grantId, Guid ruleId, GrantReportRuleInput input)
    {
        EnsureHostContext();
        await _rules.UpdateAsync(grantId, ruleId, ToValues(input));
    }

    public async Task MoveAsync(Guid grantId, Guid ruleId, bool up)
    {
        EnsureHostContext();
        await _rules.MoveAsync(grantId, ruleId, up);
    }

    public async Task RemoveAsync(Guid grantId, Guid ruleId)
    {
        EnsureHostContext();
        await _rules.RemoveAsync(grantId, ruleId);
    }

    private static GrantReportRuleValues ToValues(GrantReportRuleInput input) => new(
        input.Name, input.Anchor, input.OffsetMonths, input.OffsetDays, input.RepeatMonths, input.TemplateFileSeriesId);

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Rapor kuralları yalnızca host bağlamında değiştirilebilir.");
        }
    }
}
