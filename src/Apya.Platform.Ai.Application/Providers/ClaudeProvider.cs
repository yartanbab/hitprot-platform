using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Apya.Platform.Ai.Providers;

/// <summary>
/// Anthropic Claude provider (Messages API). Credentials/model come from the tenant's
/// <c>AiProviderConfig</c>. Registered as <see cref="INamedAiProvider"/> in the module.
/// </summary>
public class ClaudeProvider : INamedAiProvider
{
    public string Name => "claude";

    private const string Endpoint = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersion = "2023-06-01";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAiProviderCredentialStore _credentials;
    private readonly ILogger<ClaudeProvider> _logger;

    public ClaudeProvider(
        IHttpClientFactory httpClientFactory,
        IAiProviderCredentialStore credentials,
        ILogger<ClaudeProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _credentials = credentials;
        _logger = logger;
    }

    public async Task<AiCompletionResult> CompleteAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default)
    {
        var creds = await _credentials.ResolveAsync(AiProviderType.Claude, cancellationToken)
            ?? throw new AiProviderException(PlatformDomainErrorCodes.AiProviderNotConfigured, "Claude için API anahtarı yapılandırılmamış.");

        var http = _httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("x-api-key", creds.ApiKey);
        request.Headers.Add("anthropic-version", AnthropicVersion);
        request.Content = JsonContent.Create(new
        {
            model = creds.Model,
            // Düşünme blokları da bu sınırdan yer (yeni modellerde düşünme kapatılamaz); 4096'da
            // yanıt yarıda kesilip geçersiz JSON'a dönebiliyordu. Akışsız istek için önerilen değer.
            max_tokens = 16000,
            system = systemPrompt,
            messages = new[] { new { role = "user", content = userMessage } }
        });

        var stopwatch = Stopwatch.StartNew();
        var response = await http.SendAsync(request, cancellationToken);
        stopwatch.Stop();

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Claude API hata {Status}: {Body}", (int)response.StatusCode, body);
            throw new AiProviderException(PlatformDomainErrorCodes.AiProviderUnavailable, "Claude API çağrısı başarısız oldu.");
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        if (root.TryGetProperty("stop_reason", out var stopReason) && stopReason.GetString() == "refusal")
        {
            _logger.LogWarning("Claude isteği güvenlik sınıflandırıcısı tarafından reddetti: {Body}", body);
            throw new AiProviderException(PlatformDomainErrorCodes.AiResponseInvalid, "Claude bu isteği yanıtlamayı reddetti.");
        }

        var text = ExtractText(root);

        var inputTokens = 0;
        var outputTokens = 0;
        if (root.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("input_tokens", out var it)) inputTokens = it.GetInt32();
            if (usage.TryGetProperty("output_tokens", out var ot)) outputTokens = ot.GetInt32();
        }

        return new AiCompletionResult
        {
            Response = text,
            InputTokens = inputTokens,
            OutputTokens = outputTokens,
            Duration = stopwatch.Elapsed
        };
    }

    /// <summary>
    /// Yanıttaki <c>text</c> bloklarının birleşimi. Yeni modellerde (Opus 5.5 vb.) düşünme her zaman
    /// açıktır ve <c>content</c> metinden önce <c>thinking</c> blokları taşır; ilk bloğu metin saymak
    /// <see cref="System.Collections.Generic.KeyNotFoundException"/> ile düşüyordu.
    /// </summary>
    public static string ExtractText(JsonElement root)
    {
        if (!root.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var builder = new System.Text.StringBuilder();
        foreach (var block in content.EnumerateArray())
        {
            if (block.TryGetProperty("type", out var type) && type.GetString() == "text"
                && block.TryGetProperty("text", out var text))
            {
                builder.Append(text.GetString());
            }
        }
        return builder.ToString();
    }
}
