using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Settings;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Uow;

namespace Apya.Platform.Ai;

/// <summary>
/// Yapay zekâ istem/yanıt METİNLERİNİN saklama süresini uygular (12-04 kararı, Faz 5): süresi dolan
/// <see cref="AiDecisionTrace"/>'in sistem istemi, kullanıcı mesajı ve yanıtı boşaltılır. Satır ve
/// <see cref="AiRequest"/> özeti (sağlayıcı, token, süre, durum) KALIR — maliyet ve kota raporları bozulmaz;
/// izi okuyan bir ekran yok, değerlendirme merkezi izleri yalnız yazar.
///
/// <para>Süre <see cref="PlatformSettings.Ai.TraceRetentionDays"/> ayarından okunur (varsayılan 90 gün).
/// Yaş isteğin <c>CreationTime</c>'ından ölçülür: iz isteğin içinde aynı anda yazılır.</para>
/// </summary>
public class AiTraceRetentionCleaner : DomainService
{
    public const int BatchSize = 500;
    public const int MinRetentionDays = 7;
    public const int MaxRetentionDays = 3650;

    private readonly IRepository<AiDecisionTrace, Guid> _traceRepository;
    private readonly IRepository<AiRequest, Guid> _requestRepository;
    private readonly ISettingProvider _settingProvider;
    private readonly IDataFilter _dataFilter;

    public AiTraceRetentionCleaner(
        IRepository<AiDecisionTrace, Guid> traceRepository,
        IRepository<AiRequest, Guid> requestRepository,
        ISettingProvider settingProvider,
        IDataFilter dataFilter)
    {
        _traceRepository = traceRepository;
        _requestRepository = requestRepository;
        _settingProvider = settingProvider;
        _dataFilter = dataFilter;
    }

    /// <returns>Metni boşaltılan iz sayısı.</returns>
    [UnitOfWork]
    public virtual async Task<int> RunAsync(DateTime now)
    {
        // Ayar Global sağlayıcıyla sınırlı: varsayılan değer zincirde yok, açık varsayılan ŞART
        // (TelemetryRetentionWorker'daki aynı tuzak).
        var days = await _settingProvider.GetAsync(PlatformSettings.Ai.TraceRetentionDays, PlatformSettings.Ai.DefaultTraceRetentionDays);
        var cutoff = now.AddDays(-Math.Clamp(days, MinRetentionDays, MaxRetentionDays));

        var purged = 0;
        // Bütün kiracılar ve silinmiş istekler: süre dolan metin kimin olursa olsun boşaltılır.
        using (_dataFilter.Disable<IMultiTenant>())
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var oldRequestIds = (await _requestRepository.GetQueryableAsync())
                .Where(r => r.CreationTime < cutoff)
                .Select(r => r.Id);

            while (true)
            {
                var batch = await AsyncExecuter.ToListAsync(
                    (await _traceRepository.GetQueryableAsync())
                        .Where(t => oldRequestIds.Contains(t.AiRequestId))
                        .Where(t => t.SystemPrompt != "" || t.UserMessage != "" || t.Response != "")
                        .OrderBy(t => t.Id)
                        .Take(BatchSize));
                if (batch.Count == 0)
                {
                    break;
                }

                foreach (var trace in batch)
                {
                    trace.PurgeContent();
                }

                await _traceRepository.UpdateManyAsync(batch, autoSave: true);
                purged += batch.Count;

                if (batch.Count < BatchSize)
                {
                    break;
                }
            }
        }

        return purged;
    }
}
