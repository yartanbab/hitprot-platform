using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Grants;

/// <summary>Modelin bir başlık için kararı: hibe/destek çağrısı mı?</summary>
public sealed record GrantLinkVerdict(string Url, bool IsGrantCall, string? Reason);

/// <summary>
/// Detay sayfasından çıkarılan çağrı. <see cref="Fields"/> anahtarları
/// <see cref="GrantTextExtractor"/>'ın alan adlarıdır; değer biçimleri de onunkiyle aynıdır
/// (taslak <see cref="GrantDraftManager"/> ile aynı yoldan oluşur).
/// </summary>
public sealed record GrantCallExtraction(
    bool IsGrantCall,
    bool? EligibleFromTurkey,
    string? Period,
    string? Currency,
    string? Reason,
    IReadOnlyList<GrantDraftFieldInput> Fields);

/// <summary>
/// 1a · Kaynak tarayıcısının yapay zekâ adımları. Çekirdek tanımlar, AI modülü uygular
/// (bağımlılık yönü AI → çekirdek). Kota denetimi, istek kaydı ve iz uygulayıcının işidir;
/// kota aşımı ve sağlayıcı hatası istisna olarak döner.
/// </summary>
public interface IGrantScrapeAi
{
    /// <summary>Yalnız başlık + adres gönderilir (ucuz adım). Yanıtta olmayan bağlantı kararsız sayılır.</summary>
    Task<IReadOnlyList<GrantLinkVerdict>> ClassifyAsync(
        GrantSource source,
        IReadOnlyList<GrantPageLink> links,
        CancellationToken cancellationToken = default);

    /// <summary>Kısaltılmış detay metninden alanları güven ve alıntıyla çıkarır.</summary>
    Task<GrantCallExtraction> ExtractAsync(
        GrantSource source,
        GrantPageLink link,
        string pageText,
        CancellationToken cancellationToken = default);
}
