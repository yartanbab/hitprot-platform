using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Security.Encryption;

namespace Apya.Platform.Ai.Providers;

public class AiProviderCredentialStore : IAiProviderCredentialStore, ITransientDependency
{
    private readonly IRepository<AiProviderConfig, Guid> _repository;
    private readonly ICurrentTenant _currentTenant;
    private readonly IStringEncryptionService _encryptionService;

    public AiProviderCredentialStore(
        IRepository<AiProviderConfig, Guid> repository,
        ICurrentTenant currentTenant,
        IStringEncryptionService encryptionService)
    {
        _repository = repository;
        _currentTenant = currentTenant;
        _encryptionService = encryptionService;
    }

    /// <summary>
    /// Sağlayıcı anahtarları MERKEZDEN yönetilir: hangi kurumun bağlamında çağrılırsa çağrılsın host'un kaydı
    /// okunur, kurum kayıtları kullanılmaz. Eskiden yalnız o anki kurumun kaydına bakılıyordu; host'a girilen
    /// anahtar kurum adına yapılan hiçbir istekte görünmüyordu.
    /// </summary>
    public async Task<AiProviderCredentials?> ResolveAsync(AiProviderType provider, CancellationToken cancellationToken = default)
    {
        using (_currentTenant.Change(null))
        {
            var config = (await _repository.GetListAsync(
                    x => x.TenantId == null && x.Provider == provider && x.IsEnabled,
                    cancellationToken: cancellationToken))
                .Where(x => x.HasApiKey)
                .OrderByDescending(x => x.IsDefault)
                .FirstOrDefault();
            if (config is null)
                return null;

            var apiKey = _encryptionService.Decrypt(config.ApiKey!);
            if (string.IsNullOrWhiteSpace(apiKey))
                return null;

            return new AiProviderCredentials(apiKey, config.Model);
        }
    }

    public async Task<AiOwnModelSettings?> ResolveOwnModelAsync(CancellationToken cancellationToken = default)
    {
        // Host bağlamına geçilir: kiracı süzgeci host satırlarını (TenantId null) gösterir, kiracınınkileri değil.
        using (_currentTenant.Change(null))
        {
            var config = (await _repository.GetListAsync(
                    x => x.TenantId == null && x.Provider == AiProviderType.OpenAiCompatible && x.IsEnabled,
                    cancellationToken: cancellationToken))
                .Where(x => !string.IsNullOrWhiteSpace(x.Endpoint))
                .OrderByDescending(x => x.IsDefault)
                .FirstOrDefault();
            if (config is null)
                return null;

            var apiKey = config.HasApiKey ? _encryptionService.Decrypt(config.ApiKey!) : null;
            return new AiOwnModelSettings(config.Endpoint!, config.Model, string.IsNullOrWhiteSpace(apiKey) ? null : apiKey);
        }
    }
}
