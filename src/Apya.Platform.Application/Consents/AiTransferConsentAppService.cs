using System;
using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurum bazında yapay zekâ aktarım izni (12-04 kararı, Faz 5). Kurum verisini değiştiren yetkiyle verilir
/// (<c>TenantSettings</c>) — <see cref="AiTrainingConsentAppService"/> ile aynı kural ve aynı ekran.
/// </summary>
[RemoteService(false)]
[Authorize(PlatformPermissions.TenantSettings.Default)]
public class AiTransferConsentAppService : ApplicationService, IAiTransferConsentAppService
{
    /// <summary>Rızanın alındığı ekran (rıza kaydının kaynağı).</summary>
    public const string SourceRef = "/CompanyProfile/Data";

    private readonly IRepository<ConsentRecord, Guid> _repository;
    private readonly AiTransferConsentChecker _checker;

    public AiTransferConsentAppService(IRepository<ConsentRecord, Guid> repository, AiTransferConsentChecker checker)
    {
        _repository = repository;
        _checker = checker;
    }

    public async Task<AiTransferConsentDto> GetMineAsync()
    {
        var latest = await _checker.GetLatestAsync(RequireTenant());
        return new AiTransferConsentDto { Granted = latest?.Granted == true, ChangedAt = latest?.OccurredAt };
    }

    public async Task<AiTransferConsentDto> SetMineAsync(SetAiTransferConsentInput input)
    {
        var tenantId = RequireTenant();
        var latest = await _checker.GetLatestAsync(tenantId);
        if ((latest?.Granted == true) == input.Granted)
        {
            // Durum zaten bu: çift tıklama yeni delil satırı yazmaz.
            return new AiTransferConsentDto { Granted = input.Granted, ChangedAt = latest?.OccurredAt };
        }

        var record = new ConsentRecord(
            GuidGenerator.Create(),
            ConsentType.AiTransfer,
            ConsentSubjectKind.User,
            CurrentUser.Id?.ToString(),
            ConsentConsts.AiTransferPolicyVersion,
            input.Granted,
            Clock.Now,
            tenantId,
            ipAddress: input.IpAddress,
            userAgent: input.UserAgent,
            sourceRef: SourceRef);
        await _repository.InsertAsync(record, autoSave: true);

        return new AiTransferConsentDto { Granted = input.Granted, ChangedAt = record.OccurredAt };
    }

    private Guid RequireTenant()
        => CurrentTenant.Id ?? throw new BusinessException(PlatformDomainErrorCodes.FirmParameterTenantRequired);
}
