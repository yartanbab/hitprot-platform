using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Ai.Providers;

/// <summary>Resolved (decrypted) credentials + model for a provider in the current tenant context.</summary>
public record AiProviderCredentials(string ApiKey, string Model);

/// <summary>"Kendi modelimiz" ucu: temel adres, model ve (varsa) anahtar. Yerel sunucular anahtar istemeyebilir.</summary>
public record AiOwnModelSettings(string Endpoint, string Model, string? ApiKey);

/// <summary>
/// Resolves per-tenant provider credentials from <c>AiProviderConfig</c> (decrypting the stored key).
/// Returns null when the provider is not configured/enabled for the current tenant.
/// </summary>
public interface IAiProviderCredentialStore
{
    Task<AiProviderCredentials?> ResolveAsync(AiProviderType provider, CancellationToken cancellationToken = default);

    /// <summary>
    /// HOST'un tanımladığı "Kendi modelimiz" ucu — hangi kurumun bağlamında çağrılırsa çağrılsın. Kurumlar bu türü
    /// tanımlayamaz (kararlar 2026-11-30). Etkin kayıt yoksa null.
    /// </summary>
    Task<AiOwnModelSettings?> ResolveOwnModelAsync(CancellationToken cancellationToken = default);
}
