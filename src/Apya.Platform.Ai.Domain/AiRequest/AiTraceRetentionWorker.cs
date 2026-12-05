using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Apya.Platform.Ai;

/// <summary>Günde bir kez <see cref="AiTraceRetentionCleaner"/>.</summary>
public class AiTraceRetentionWorker : AsyncPeriodicBackgroundWorkerBase
{
    public AiTraceRetentionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 24 * 60 * 60 * 1000;
    }

    [UnitOfWork]
    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var now = workerContext.ServiceProvider.GetRequiredService<IClock>().Now;
        var purged = await workerContext.ServiceProvider.GetRequiredService<AiTraceRetentionCleaner>().RunAsync(now);
        if (purged > 0)
        {
            Logger.LogInformation("Saklama süresi dolan yapay zekâ izi: {Count} kaydın metni boşaltıldı.", purged);
        }
    }
}
