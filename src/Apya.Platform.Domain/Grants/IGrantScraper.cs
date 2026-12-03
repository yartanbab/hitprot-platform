using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Kaynak kazıyıcısının SÖZLEŞMESİ. Gerçek uygulama AI modülündeki <c>AiGrantScraper</c>'dır
/// (akış <see cref="GrantSourceScrapeManager"/>'da); modül yüklü değilse
/// <see cref="NotConfiguredGrantScraper"/> geçerli olur.
/// </summary>
public interface IGrantScraper
{
    Task<GrantScrapeOutcome> ScrapeAsync(GrantSource source, CancellationToken cancellationToken = default);
}

/// <summary>Bir tarama koşusunun sonucu — <see cref="GrantScrapeRun"/>'a yazılır.</summary>
public sealed record GrantScrapeOutcome(
    GrantScrapeRunStatus Status,
    int FoundCount,
    int NewCount,
    string? Message = null)
{
    /// <summary>
    /// Günlük yapay zekâ kotası bu kaynakta doldu: koşu durur, kalan kaynaklara bugün dokunulmaz.
    /// Kaynak "atlandı" kaydedilir; son başarılı tarama değişmediği için ertesi gün yeniden sıraya girer.
    /// </summary>
    public bool QuotaExhausted { get; init; }

    /// <summary>Bu koşuda otomatik yayın kapısından geçip Açık olan çağrı sayısı (<see cref="NewCount"/>'un parçası).</summary>
    public int PublishedCount { get; init; }

    public static GrantScrapeOutcome Skipped(string? message = null)
        => new(GrantScrapeRunStatus.Atlandi, 0, 0, message);
}

/// <summary>
/// Kazıyıcı bağlanana kadar geçerli olan uygulama: hiçbir şey çekmez, koşuyu
/// <see cref="GrantScrapeRunStatus.Atlandi"/> olarak kapatır. Böylece "Tümünü Tara"
/// düğmesi sessizce başarısız olmak yerine konsolda dürüst bir durum bırakır.
/// </summary>
public class NotConfiguredGrantScraper : IGrantScraper, ITransientDependency
{
    public Task<GrantScrapeOutcome> ScrapeAsync(GrantSource source, CancellationToken cancellationToken = default)
        => Task.FromResult(GrantScrapeOutcome.Skipped());
}
