using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Apya.Platform.Ai.Providers;

/// <summary>
/// "Kendi modelimiz": host'un tanımladığı OpenAI uyumlu uca (vLLM, Ollama, LM Studio…) <c>POST {uç}/chat/completions</c>.
/// Kurumun sağlayıcısı bu seçilince bütün yapay zekâ çağrıları buradan gider (kararlar 2026-11-30).
///
/// <para>🔴 Uç çalışmazsa HATA verilir; başka sağlayıcıya geçilmez — veri sessizce dış sağlayıcıya gitmesin.
/// <c>AiGateway</c> yeniden dener ve devre kesiciyi işletir, yedeğe düşmez.</para>
/// </summary>
public class OpenAiCompatibleProvider : INamedAiProvider
{
    /// <summary>Kurum ayarındaki sağlayıcı adı; <see cref="AiProviderType.OpenAiCompatible"/> ile aynı yazılır (etiket enum adından gelir).</summary>
    public const string ProviderName = "openaicompatible";

    public string Name => ProviderName;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IAiProviderCredentialStore _credentials;
    private readonly ILogger<OpenAiCompatibleProvider> _logger;

    public OpenAiCompatibleProvider(
        IHttpClientFactory httpClientFactory,
        IAiProviderCredentialStore credentials,
        ILogger<OpenAiCompatibleProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _credentials = credentials;
        _logger = logger;
    }

    public async Task<AiCompletionResult> CompleteAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default)
    {
        var settings = await _credentials.ResolveOwnModelAsync(cancellationToken)
            ?? throw new AiProviderException(PlatformDomainErrorCodes.AiProviderNotConfigured,
                "Kendi model ucu tanımlanmamış ya da kapalı.");
        return await SendAsync(_httpClientFactory, settings, systemPrompt, userMessage, _logger, cancellationToken);
    }

    /// <summary>Tek çağrı. "Bağlantıyı dene" de bunu kullanır: kaydedilmiş ayarla değil, denenen kaydın değerleriyle.</summary>
    public static async Task<AiCompletionResult> SendAsync(
        IHttpClientFactory httpClientFactory,
        AiOwnModelSettings settings,
        string systemPrompt,
        string userMessage,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var http = httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint.TrimEnd('/') + "/chat/completions");
        // Yerel sunucular çoğu zaman anahtar istemez; boşsa başlık hiç gönderilmez.
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        }
        request.Content = JsonContent.Create(new
        {
            model = settings.Model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            }
        });

        var stopwatch = Stopwatch.StartNew();
        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // İleti kuruma dönebilir: iç adres ("10.0.0.5:8000 refused") iletiye YAZILMAZ, loga yazılır.
            logger.LogError(ex, "Kendi model ucuna ulaşılamadı.");
            throw new AiProviderException(PlatformDomainErrorCodes.AiProviderUnavailable,
                "Kendi model ucuna ulaşılamadı.", ex);
        }
        stopwatch.Stop();

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                // İstem LOGLANMAZ (kurum verisi taşır); yalnız ucun cevabı.
                logger.LogError("Kendi model ucu hata {Status}: {Body}", (int)response.StatusCode, body);
                throw new AiProviderException(PlatformDomainErrorCodes.AiProviderUnavailable,
                    $"Kendi model ucu {(int)response.StatusCode} döndü.");
            }

            try
            {
                using var doc = JsonDocument.Parse(body);
                var root = doc.RootElement;
                var text = root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? string.Empty;

                var inputTokens = 0;
                var outputTokens = 0;
                if (root.TryGetProperty("usage", out var usage))
                {
                    if (usage.TryGetProperty("prompt_tokens", out var pt) && pt.ValueKind == JsonValueKind.Number) inputTokens = pt.GetInt32();
                    if (usage.TryGetProperty("completion_tokens", out var ct) && ct.ValueKind == JsonValueKind.Number) outputTokens = ct.GetInt32();
                }

                return new AiCompletionResult
                {
                    Response = text,
                    InputTokens = inputTokens,
                    OutputTokens = outputTokens,
                    Duration = stopwatch.Elapsed
                };
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
            {
                throw new AiProviderException(PlatformDomainErrorCodes.AiProviderUnavailable,
                    "Kendi model ucunun cevabı OpenAI biçiminde değil.", ex);
            }
        }
    }
}
