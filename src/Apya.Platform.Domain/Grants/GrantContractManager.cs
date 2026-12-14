using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Sözleşme kaydının açılış kapısı: kabul kararı olmayan ya da projesi kurulmuş dosyada açılmaz,
/// dosya başına tektir. Kayıt KURUMUNDUR: danışman (host) açsa da kurumun bağlamında yazılır.
/// </summary>
public class GrantContractManager : DomainService
{
    private readonly IRepository<GrantContract, Guid> _contractRepo;
    private readonly IRepository<GrantDecision, Guid> _decisionRepo;

    public GrantContractManager(
        IRepository<GrantContract, Guid> contractRepo, IRepository<GrantDecision, Guid> decisionRepo)
    {
        _contractRepo = contractRepo;
        _decisionRepo = decisionRepo;
    }

    /// <summary>Dosyanın sözleşme kaydı, dosyalarıyla; yoksa açar.</summary>
    /// <param name="currency">Programın para birimi; sözleşmede başkaysa kullanıcı değiştirir.</param>
    public async Task<GrantContract> StartAsync(GrantApplication application, string? currency)
    {
        using (CurrentTenant.Change(application.TenantId))
        {
            var existing = await _contractRepo.FindAsync(c => c.GrantApplicationId == application.Id);
            if (existing != null)
            {
                return existing;
            }

            await EnsurePlannableAsync(application);
            return await _contractRepo.InsertAsync(
                new GrantContract(GuidGenerator.Create(), application.TenantId, application.Id, currency), autoSave: true);
        }
    }

    /// <summary>
    /// Dosyaya proje planı yapılabilir mi. Karar, taslak sürerken redde dönebileceği için onayda da sorulur.
    /// </summary>
    public async Task EnsurePlannableAsync(GrantApplication application)
    {
        if (application.ProjectId.HasValue)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantApplicationAlreadyConverted);
        }

        using (CurrentTenant.Change(application.TenantId))
        {
            var decision = await _decisionRepo.FirstOrDefaultAsync(d => d.GrantApplicationId == application.Id);
            if (decision is not { IsPositive: true })
            {
                throw new BusinessException(PlatformDomainErrorCodes.GrantContractDecisionRequired);
            }
        }
    }
}
