using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurumun yapay zekâ geliştirme izni (<see cref="ConsentType.AiTraining"/>). Rıza kayıtları eklenerek
/// tutulur (hukuki delil); güncel durum kurumun SON kaydıdır. Hiç kayıt yoksa izin YOKTUR (varsayılan kapalı).
/// </summary>
public class AiTrainingConsentChecker : DomainService
{
    private readonly IRepository<ConsentRecord, Guid> _repository;

    public AiTrainingConsentChecker(IRepository<ConsentRecord, Guid> repository)
    {
        _repository = repository;
    }

    public async Task<ConsentRecord?> GetLatestAsync(Guid tenantId)
    {
        using (CurrentTenant.Change(tenantId))
        {
            var query = (await _repository.GetQueryableAsync())
                .Where(c => c.Type == ConsentType.AiTraining && c.TenantId == tenantId)
                .OrderByDescending(c => c.OccurredAt);
            return await AsyncExecuter.FirstOrDefaultAsync(query);
        }
    }

    public async Task<bool> IsGrantedAsync(Guid tenantId) => (await GetLatestAsync(tenantId))?.Granted == true;
}
