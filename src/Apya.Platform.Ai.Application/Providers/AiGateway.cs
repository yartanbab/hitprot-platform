using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Apya.Platform.Ai.Security;
using Volo.Abp.DependencyInjection;

namespace Apya.Platform.Ai.Providers;

/// <summary>
/// Resilient facade over the concrete <see cref="INamedAiProvider"/> strategies. Domain services
/// depend on <see cref="IAiProvider"/> and receive this gateway, which resolves the current tenant's
/// preferred provider and runs the call through the Polly retry + circuit-breaker pipeline.
/// This is the sole <see cref="IAiProvider"/> registration (concrete providers expose
/// <see cref="INamedAiProvider"/>), so consumers are never ambiguous.
/// </summary>
// 🔴 Açık kayıt ŞART: ABP arayüzü yalnız sınıf adı arayüz adıyla bitiyorsa kendiliğinden açar
// ("AiGateway" ≠ "…AiProvider"). Somut sağlayıcılar INamedAiProvider'a geçtiğinden beri (ec42c26e)
// IAiProvider'ı kaydeden kalmamıştı; ona bağlı her yapay zekâ servisi çözülemiyordu.
[ExposeServices(typeof(IAiProvider), typeof(AiGateway))]
public class AiGateway : IAiProvider, ITransientDependency
{
    public string Name => "ai-gateway";

    private readonly IAiProviderResolver _resolver;
    private readonly ResiliencePipeline<AiCompletionResult> _pipeline;
    private readonly ILogger<AiGateway> _logger;
    private readonly AiOutboundGuard _guard;

    public AiGateway(
        IAiProviderResolver resolver,
        ResiliencePipeline<AiCompletionResult> pipeline,
        ILogger<AiGateway> logger,
        AiOutboundGuard guard)
    {
        _resolver = resolver;
        _pipeline = pipeline;
        _logger = logger;
        _guard = guard;
    }

    /// <summary>
    /// Önce kapı (<see cref="AiOutboundGuard"/>): kurumun yapay zekâ aktarım izni yoksa istek buradan
    /// öteye geçmez; kişisel veri maskelenip yanıtta geri konur.
    /// </summary>
    public Task<AiCompletionResult> CompleteAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken cancellationToken = default)
        => _guard.RunAsync(systemPrompt, userMessage, (system, user) => SendAsync(system, user, cancellationToken));

    private async Task<AiCompletionResult> SendAsync(
        string systemPrompt,
        string userMessage,
        CancellationToken cancellationToken)
    {
        // Provider selection runs outside the resilience pipeline: a missing/misconfigured provider
        // is a configuration error (fail fast), not a transient fault worth retrying.
        var provider = await _resolver.ResolveForTenantAsync(cancellationToken);

        try
        {
            return await _pipeline.ExecuteAsync(
                async ct => await provider.CompleteAsync(systemPrompt, userMessage, ct),
                cancellationToken);
        }
        catch (BrokenCircuitException ex)
        {
            _logger.LogError(ex, "AI provider circuit açık — istek reddedildi.");
            throw new AiProviderException(
                PlatformDomainErrorCodes.AiProviderUnavailable,
                "AI sağlayıcı geçici olarak kullanılamıyor. Lütfen biraz sonra tekrar deneyin.",
                ex);
        }
        catch (AiProviderException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI Gateway retry tüketildi.");
            throw new AiProviderException(
                PlatformDomainErrorCodes.AiProviderUnavailable,
                ex.Message,
                ex);
        }
    }
}
