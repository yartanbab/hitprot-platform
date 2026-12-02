using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Apya.Platform.Grants;

namespace Apya.Platform.Ai.Grants;

/// <summary>
/// 1a · Yapay zekâ ile kaynak tarayıcısı. AI modülü yüklüyse çekirdeğin
/// <see cref="NotConfiguredGrantScraper"/>'ının yerini alır; konsoldaki "Tümünü Tara" ve günlük
/// arka plan işi böylece gerçek taramaya bağlanır. Akış ve kredi önlemleri
/// <see cref="GrantSourceScrapeManager"/>'da, istemler <see cref="GrantScrapeAi"/>'dadır.
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IGrantScraper))]
public class AiGrantScraper : IGrantScraper, ITransientDependency
{
    private readonly GrantSourceScrapeManager _manager;
    private readonly IGrantScrapeAi _ai;

    public AiGrantScraper(GrantSourceScrapeManager manager, IGrantScrapeAi ai)
    {
        _manager = manager;
        _ai = ai;
    }

    public Task<GrantScrapeOutcome> ScrapeAsync(GrantSource source, CancellationToken cancellationToken = default)
        => _manager.ScrapeAsync(source, _ai, cancellationToken);
}
