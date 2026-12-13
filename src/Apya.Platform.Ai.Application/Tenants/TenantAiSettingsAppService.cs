using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Timing;
using Apya.Platform.Ai.Permissions;
using Apya.Platform.Ai.Providers;

namespace Apya.Platform.Ai.Tenants;

[Authorize(AiPermissions.TenantSettings.Default)]
public class TenantAiSettingsAppService : ApplicationService, ITenantAiSettingsAppService
{
    private readonly IRepository<TenantAiSettings, Guid> _repository;
    private readonly IClock _clock;
    private readonly IAiProviderResolver _providerResolver;

    public TenantAiSettingsAppService(
        IRepository<TenantAiSettings, Guid> repository,
        IClock clock,
        IAiProviderResolver providerResolver)
    {
        _repository = repository;
        _clock = clock;
        _providerResolver = providerResolver;
    }

    public Task<List<string>> GetProviderNamesAsync() =>
        Task.FromResult(_providerResolver.GetProviderNames().ToList());

    // TenantAiSettings IMultiTenant: host bağlamında (CurrentTenant.Id == null) çok kiracılı
    // süzgeç sorguya "TenantId == null" ekliyordu. Kiracının satırı hiç bulunmuyor, her
    // açılışta yeniden eklenmeye çalışılıp benzersiz indeksle 500 veriyor; kayıt ve kota
    // sıfırlama da satırı bulamıyordu. Üç metot da hedef kiracının bağlamında çalışır.
    public async Task<TenantAiSettingsDto> GetAsync(Guid? tenantId)
    {
        EnsureCallerAuthorized(tenantId);
        using (CurrentTenant.Change(tenantId))
        {
            var entity = await _repository.FirstOrDefaultAsync(x => x.TenantId == tenantId);
            if (entity == null)
            {
                try
                {
                    entity = new TenantAiSettings(GuidGenerator.Create(), tenantId, BuildPeriodStart(_clock.Now));
                    await _repository.InsertAsync(entity, autoSave: true);
                }
                catch (Exception)
                {
                    // Eşzamanlı insert yarışı: başka bir istek zaten oluşturmuş olabilir.
                    entity = await _repository.FirstOrDefaultAsync(x => x.TenantId == tenantId);
                    if (entity == null) throw;
                }
            }

            // Yeni ayda henüz kullanım yokken ekran geçen ayın dolu sayacını gösteriyordu.
            entity.StartNewPeriodIfDue(_clock.Now);
            return ObjectMapper.Map<TenantAiSettings, TenantAiSettingsDto>(entity);
        }
    }

    [Authorize(AiPermissions.TenantSettings.Manage)]
    public async Task<TenantAiSettingsDto> UpdateAsync(Guid? tenantId, UpdateTenantAiSettingsDto input)
    {
        EnsureHost();

        // Serbest metin kabul ediliyordu: yazım hatası ("opnai") kaydediliyor, hata ancak AI çağrısında
        // ("kayıtlı değil") çıkıyordu. Önce doğrula, sonra değiştir: varlığa dokunmadan reddedilir.
        // Kayıtlı adın kanonik yazımı saklanır ("OpenAI" → "openai").
        var requested = input.PreferredProvider?.Trim();
        var provider = _providerResolver.GetProviderNames()
                           .FirstOrDefault(n => string.Equals(n, requested, StringComparison.OrdinalIgnoreCase))
                       ?? throw new BusinessException(PlatformDomainErrorCodes.AiProviderUnknown)
                           .WithData("Provider", input.PreferredProvider);

        using (CurrentTenant.Change(tenantId))
        {
            var entity = await _repository.FirstOrDefaultAsync(x => x.TenantId == tenantId);
            // Yeni varlığın Id'si GuidGenerator'dan dolu gelir; "Id == default" hiç tutmuyor,
            // yeni satır UpdateAsync'e düşüp 0 satır/eşzamanlılık hatası veriyordu.
            var isNew = entity == null;
            entity ??= new TenantAiSettings(GuidGenerator.Create(), tenantId, BuildPeriodStart(_clock.Now));

            entity.SetProvider(provider, input.PreferredModel);
            entity.SetQuota(input.MonthlyTokenQuota);
            if (input.IsEnabled) entity.Enable();
            else entity.Disable();

            if (isNew) await _repository.InsertAsync(entity, autoSave: true);
            else await _repository.UpdateAsync(entity, autoSave: true);

            return ObjectMapper.Map<TenantAiSettings, TenantAiSettingsDto>(entity);
        }
    }

    [Authorize(AiPermissions.TenantSettings.Manage)]
    public async Task ResetQuotaAsync(Guid? tenantId)
    {
        EnsureHost();
        using (CurrentTenant.Change(tenantId))
        {
            var entity = await _repository.FirstOrDefaultAsync(x => x.TenantId == tenantId)
                ?? throw new UserFriendlyException("Bu tenant için AI ayarı bulunamadı.");
            entity.ResetUsage(_clock.Now);
            await _repository.UpdateAsync(entity, autoSave: true);
        }
    }

    private static DateTime BuildPeriodStart(DateTime now) =>
        new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

    private void EnsureHost()
    {
        if (CurrentTenant.Id != null)
            throw new UserFriendlyException("Sadece host yöneticisi tenant AI ayarlarını değiştirebilir.");
    }

    private void EnsureCallerAuthorized(Guid? requestedTenantId)
    {
        if (CurrentTenant.Id != null && requestedTenantId != CurrentTenant.Id)
            throw new UserFriendlyException("Başka bir tenant'ın AI ayarına erişim yetkiniz yok.");
    }
}
