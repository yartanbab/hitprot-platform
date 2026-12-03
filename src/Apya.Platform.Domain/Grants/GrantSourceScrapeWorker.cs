using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Apya.Platform.Grants;

/// <summary>
/// 1a · Hibe kaynaklarını her gün bir kez tarar. Saatte bir uyanır; 08:00'den sonra ve o gün
/// henüz koşu yoksa (elle "Tümünü Tara" da sayılır) tarar. Kazıyıcı bağlı değilse hiçbir şey
/// yapmaz — boş "atlandı" koşularıyla konsolu doldurmaz.
/// </summary>
public class GrantSourceScrapeWorker : AsyncPeriodicBackgroundWorkerBase
{
    public const int StartHour = 8;

    public GrantSourceScrapeWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = 60 * 60 * 1000; // 60 dakika
    }

    // İşlemsiz: tarama dakikalar sürer, her yazım autoSave ile hemen kalıcılaşır (bkz. GrantScrapeRunner).
    [UnitOfWork(isTransactional: false)]
    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        if (services.GetRequiredService<IClock>().Now.Hour < StartHour)
        {
            return;
        }

        var runner = services.GetRequiredService<GrantScrapeRunner>();
        if (!runner.IsScraperConnected)
        {
            return;
        }

        // Kaynaklar host kataloğudur.
        using (services.GetRequiredService<ICurrentTenant>().Change(null))
        {
            if (await runner.HasRunTodayAsync())
            {
                return;
            }

            var summary = await runner.RunAllAsync(dueOnly: true);
            Logger.LogInformation(
                "Günlük hibe taraması: {Sources} kaynak, {Ok} başarılı, {Failed} hatalı, {New} yeni taslak.",
                summary.SourceCount, summary.SucceededCount, summary.FailedCount, summary.NewDraftCount);

            await services.GetRequiredService<GrantScrapeDigestSender>()
                .SendAsync(summary, services.GetRequiredService<IClock>().Now);
        }
    }
}
