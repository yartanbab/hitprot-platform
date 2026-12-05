using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurumun yapay zekâ aktarım izni (<see cref="ConsentType.AiTransfer"/>): kurum verisinin yurt dışındaki
/// bir yapay zekâ sağlayıcısına gönderilmesi. Rıza kayıtları eklenerek tutulur (hukuki delil); güncel
/// durum kurumun SON kaydıdır. Hiç kayıt yoksa izin YOKTUR (12-04 kararı: mevcut kurumlar da kapalı başlar).
///
/// <para><see cref="AiTrainingConsentChecker"/>'dan AYRI: o, APYA'nın kendi modelini geliştirme iznidir;
/// KVKK rızayı amaca özgü ister.</para>
/// </summary>
public class AiTransferConsentChecker : DomainService
{
    private readonly IRepository<ConsentRecord, Guid> _repository;

    public AiTransferConsentChecker(IRepository<ConsentRecord, Guid> repository)
    {
        _repository = repository;
    }

    public virtual async Task<ConsentRecord?> GetLatestAsync(Guid tenantId)
    {
        using (CurrentTenant.Change(tenantId))
        {
            var query = (await _repository.GetQueryableAsync())
                .Where(c => c.Type == ConsentType.AiTransfer && c.TenantId == tenantId)
                .OrderByDescending(c => c.OccurredAt);
            return await AsyncExecuter.FirstOrDefaultAsync(query);
        }
    }

    public virtual async Task<bool> IsGrantedAsync(Guid tenantId) => (await GetLatestAsync(tenantId))?.Granted == true;
}
