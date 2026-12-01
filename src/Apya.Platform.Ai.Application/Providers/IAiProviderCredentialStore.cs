using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Ai.Providers;

/// <summary>Resolved (decrypted) credentials + model for a provider in the current tenant context.</summary>
public record AiProviderCredentials(string ApiKey, string Model);

/// <summary>"Kendi modelimiz" ucu: temel adres, model ve (varsa) anahtar. Yerel sunucular anahtar istemeyebilir.</summary>
public record AiOwnModelSettings(string Endpoint, string Model, string? ApiKey);

/// <summary>
/// Resolves provider credentials from the HOST's <c>AiProviderConfig</c> (decrypting the stored key),
/// whichever tenant context it is called in. Returns null when the host has no enabled config with a key.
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
