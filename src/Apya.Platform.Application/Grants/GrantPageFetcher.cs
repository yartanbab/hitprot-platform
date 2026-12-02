using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Kaynak sayfalarını çeker. Host'un girdiği adrese sunucudan gidildiği için webhook ve
/// iCal ile aynı SSRF koruması kullanılır: "GrantSourceClient" bağlantı anında çözülen IP'yi
/// denetler ve kendiliğinden yönlendirme izlemez; yönlendirmeler burada, adres her adımda
/// yeniden denetlenerek izlenir.
/// </summary>
public class GrantPageFetcher : IGrantPageFetcher, ITransientDependency
{
    public const string HttpClientName = "GrantSourceClient";
    public const int MaxRedirects = 5;
    public const int MaxBytes = 3 * 1024 * 1024;

    private readonly IHttpClientFactory _httpClientFactory;

    // Eski kamu siteleri windows-1254 / iso-8859-9 ile yayın yapabilir; .NET bu kod sayfalarını
    // sağlayıcı kaydedilmeden tanımaz.
    static GrantPageFetcher() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public GrantPageFetcher(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<GrantFetchedPage> FetchAsync(string url, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient(HttpClientName);
        var current = ParseOrThrow(url);

        for (var hop = 0; hop <= MaxRedirects; hop++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new GrantPageFetchException("Zaman aşımı.", inner: ex);
            }
            catch (HttpRequestException ex)
            {
                throw new GrantPageFetchException($"Bağlantı kurulamadı ({ex.Message}).", inner: ex);
            }

            using (response)
            {
                if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { } location)
                {
                    current = ParseOrThrow(new Uri(current, location).AbsoluteUri);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var code = (int)response.StatusCode;
                    // 404/410 kalıcıdır; 403 (bot engeli) ve 5xx geçici sayılır.
                    throw new GrantPageFetchException($"Sunucu {code} döndü.", isPermanent: code is 404 or 410);
                }

                var mediaType = response.Content.Headers.ContentType?.MediaType;
                if (mediaType != null
                    && !mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
                    && !mediaType.Contains("html", StringComparison.OrdinalIgnoreCase)
                    && !mediaType.Contains("xml", StringComparison.OrdinalIgnoreCase))
                {
                    throw new GrantPageFetchException($"Desteklenmeyen içerik türü ({mediaType}); elle bakılmalı.", isPermanent: true);
                }

                var content = await ReadLimitedAsync(response.Content, cancellationToken);
                return new GrantFetchedPage(current.AbsoluteUri, content);
            }
        }

        throw new GrantPageFetchException("Çok fazla yönlendirme.", isPermanent: true);
    }

    private static Uri ParseOrThrow(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new GrantPageFetchException("Adres http/https değil.", isPermanent: true);
        }
        // Düz IP literal'i iç aralıktaysa bağlanmadan reddedilir; alan adları bağlantı anında denetlenir.
        if (IPAddress.TryParse(uri.Host.Trim('[', ']'), out var ip)
            && Apya.Platform.DynamicAssets.Webhooks.WebhookUrlGuard.IsBlockedIp(ip))
        {
            throw new GrantPageFetchException("İç ağ adreslerine izin verilmez.", isPermanent: true);
        }
        return uri;
    }

    /// <summary>En çok <see cref="MaxBytes"/> okunur; fazlası kesilir (liste sayfasının başı yeter).</summary>
    private static async Task<string> ReadLimitedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while (buffer.Length < MaxBytes && (read = await stream.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, (int)Math.Min(read, MaxBytes - buffer.Length));
        }

        return ResolveEncoding(content.Headers.ContentType).GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    private static Encoding ResolveEncoding(MediaTypeHeaderValue? contentType)
    {
        var charset = contentType?.CharSet?.Trim('"', '\'');
        if (!string.IsNullOrWhiteSpace(charset))
        {
            try
            {
                return Encoding.GetEncoding(charset);
            }
            catch (ArgumentException)
            {
                // Tanınmayan karakter kümesi (ör. windows-1254 kod sayfası sağlayıcısı yoksa): UTF-8'e düş.
            }
        }
        return Encoding.UTF8;
    }
}
