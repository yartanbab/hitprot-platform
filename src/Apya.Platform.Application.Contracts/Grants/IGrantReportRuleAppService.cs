using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>Programın rapor kuralları (yazma; yalnız merkez). Okuması <see cref="IGrantProgramProfileAppService"/>'tedir.</summary>
public interface IGrantReportRuleAppService : IApplicationService
{
    Task AddAsync(Guid grantId, GrantReportRuleInput input);
    Task UpdateAsync(Guid grantId, Guid ruleId, GrantReportRuleInput input);

    /// <summary>Kuralı bir sıra yukarı ya da aşağı alır.</summary>
    Task MoveAsync(Guid grantId, Guid ruleId, bool up);
    Task RemoveAsync(Guid grantId, Guid ruleId);
}
