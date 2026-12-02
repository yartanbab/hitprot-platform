using System;
using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Grants;

/// <summary>Çekilen sayfa: yönlendirmeler sonrası son adres ve HTML/metin içerik.</summary>
public sealed record GrantFetchedPage(string Url, string Content);

/// <summary>
/// 1a · Kaynak tarayıcısının sayfa çekicisi. Çekirdek tanımlar, uygulama katmanı HTTP ile
/// uygular (iç ağa çıkış ve boyut/süre sınırları orada).
/// </summary>
public interface IGrantPageFetcher
{
    /// <exception cref="GrantPageFetchException">Sayfa okunamadı.</exception>
    Task<GrantFetchedPage> FetchAsync(string url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Sayfa okunamadı. <see cref="IsPermanent"/>: yeniden denemek anlamsız (desteklenmeyen içerik
/// türü, 404, izin verilmeyen adres); aksi hâlde geçici sayılır (zaman aşımı, 5xx, 403).
/// </summary>
public class GrantPageFetchException : Exception
{
    public bool IsPermanent { get; }

    public GrantPageFetchException(string message, bool isPermanent = false, Exception? inner = null)
        : base(message, inner)
    {
        IsPermanent = isPermanent;
    }
}
