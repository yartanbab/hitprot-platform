using System;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurum bazında yapay zekâ geliştirme izni (kullanıcı kararı 2026-11-30: açık rıza, varsayılan kapalı).
/// Kurum verisini değiştiren yetkiyle verilir (<c>TenantSettings</c>) — Kurumsal Veriler ile aynı kural.
/// </summary>
[RemoteService(false)]
[Authorize(PlatformPermissions.TenantSettings.Default)]
public class AiTrainingConsentAppService : ApplicationService, IAiTrainingConsentAppService
{
    /// <summary>Rızanın alındığı ekran (rıza kaydının kaynağı).</summary>
    public const string SourceRef = "/CompanyProfile/Data";

    private readonly IRepository<ConsentRecord, Guid> _repository;
    private readonly AiTrainingConsentChecker _checker;
    private readonly GrantLearningRecorder _learning;

    public AiTrainingConsentAppService(
        IRepository<ConsentRecord, Guid> repository,
        AiTrainingConsentChecker checker,
        GrantLearningRecorder learning)
    {
        _repository = repository;
        _checker = checker;
        _learning = learning;
    }

    public async Task<AiTrainingConsentDto> GetMineAsync()
    {
        var latest = await _checker.GetLatestAsync(RequireTenant());
        return new AiTrainingConsentDto { Granted = latest?.Granted == true, ChangedAt = latest?.OccurredAt };
    }

    public async Task<AiTrainingConsentDto> SetMineAsync(SetAiTrainingConsentInput input)
    {
        var tenantId = RequireTenant();
        var latest = await _checker.GetLatestAsync(tenantId);
        if ((latest?.Granted == true) == input.Granted)
        {
            // Durum zaten bu: çift tıklama yeni delil satırı yazmaz.
            return new AiTrainingConsentDto { Granted = input.Granted, ChangedAt = latest?.OccurredAt };
        }

        var record = new ConsentRecord(
            GuidGenerator.Create(),
            ConsentType.AiTraining,
            ConsentSubjectKind.User,
            CurrentUser.Id?.ToString(),
            ConsentConsts.AiTrainingPolicyVersion,
            input.Granted,
            Clock.Now,
            tenantId,
            ipAddress: input.IpAddress,
            userAgent: input.UserAgent,
            sourceRef: SourceRef);
        await _repository.InsertAsync(record, autoSave: true);

        if (!input.Granted)
        {
            await _learning.ForgetAsync(tenantId);
        }

        return new AiTrainingConsentDto { Granted = input.Granted, ChangedAt = record.OccurredAt };
    }

    private Guid RequireTenant()
        => CurrentTenant.Id ?? throw new BusinessException(PlatformDomainErrorCodes.FirmParameterTenantRequired);
}
