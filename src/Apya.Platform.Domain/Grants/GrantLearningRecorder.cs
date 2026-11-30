using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modelinin eğitim satırını yazar: olay + o anki profil fotoğrafı + sistemin o anki görüşü
/// (skor, kova, tercihler — akış kartıyla AYNI hesap).
///
/// <para>🔴 Yalnız <see cref="ConsentType.AiTraining"/> izni açık kurum için yazar (kullanıcı kararı
/// 2026-11-30); izin yokken hiçbir şey birikmez. Kayıt BEST-EFFORT'tur: kendi iş biriminde yürür ve
/// hatası kurumun işlemini (ilgilenmiyorum, ilgi bildirme, başvuru, karar) düşürmez.</para>
/// </summary>
public class GrantLearningRecorder : DomainService
{
    private readonly AiTrainingConsentChecker _consent;
    private readonly FirmSignalsBuilder _signalsBuilder;
    private readonly GrantMatchManager _matcher;
    private readonly GrantMatchWeightResolver _weightResolver;
    private readonly GrantParameterCriterionManager _parameterCriteria;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepo;
    private readonly IRepository<FirmParameterDefinition, Guid> _definitionRepo;
    private readonly IRepository<FirmProfileSnapshot, Guid> _snapshotRepo;
    private readonly IRepository<GrantLearningEvent, Guid> _eventRepo;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantLearningRecorder(
        AiTrainingConsentChecker consent,
        FirmSignalsBuilder signalsBuilder,
        GrantMatchManager matcher,
        GrantMatchWeightResolver weightResolver,
        GrantParameterCriterionManager parameterCriteria,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCriteriaTag, Guid> tagRepo,
        IRepository<FirmParameterDefinition, Guid> definitionRepo,
        IRepository<FirmProfileSnapshot, Guid> snapshotRepo,
        IRepository<GrantLearningEvent, Guid> eventRepo,
        IUnitOfWorkManager unitOfWorkManager,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _consent = consent;
        _signalsBuilder = signalsBuilder;
        _matcher = matcher;
        _weightResolver = weightResolver;
        _parameterCriteria = parameterCriteria;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _tagRepo = tagRepo;
        _definitionRepo = definitionRepo;
        _snapshotRepo = snapshotRepo;
        _eventRepo = eventRepo;
        _unitOfWorkManager = unitOfWorkManager;
        _mtFilter = mtFilter;
    }

    /// <param name="tenantId">Olayın kurumu; host bağlamında (danışman başvuru açar, karar girer) açıkça verilir. null ise yazılmaz.</param>
    public async Task RecordAsync(
        Guid? tenantId,
        GrantLearningEventKind kind,
        Guid grantCallId,
        GrantDismissReason? dismissReason = null,
        GrantDecisionOutcome? decisionOutcome = null)
    {
        if (tenantId == null)
        {
            return;
        }

        try
        {
            using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            using (CurrentTenant.Change(tenantId))
            {
                if (!await _consent.IsGrantedAsync(tenantId.Value))
                {
                    return;
                }

                // Gösterim günde bir: ayrıntıyı on kez açmak on ayrı örnek değildir.
                if (kind == GrantLearningEventKind.DetailViewed)
                {
                    var today = Clock.Now.Date;
                    if (await _eventRepo.AnyAsync(e => e.GrantCallId == grantCallId && e.Kind == kind && e.CreationTime >= today))
                    {
                        return;
                    }
                }

                // Katalog HOST verisidir; süzgeç kapatılınca kapsam genişler, TenantId == null elle konur.
                // Çağrının durumuna bakılmaz: karar, çağrı kapandıktan çok sonra girilir.
                Grant? grant;
                GrantCall? call;
                List<GrantCriteriaTag> tags;
                using (_mtFilter.Disable())
                {
                    call = await _callRepo.FindAsync(c => c.Id == grantCallId && c.TenantId == null);
                    grant = call == null ? null : await _grantRepo.FindAsync(g => g.Id == call.GrantId && g.TenantId == null);
                    tags = grant == null
                        ? new List<GrantCriteriaTag>()
                        : await _tagRepo.GetListAsync(t => t.GrantId == grant.Id && t.TenantId == null);
                }
                if (call == null || grant == null)
                {
                    return;
                }

                var signals = await _signalsBuilder.BuildAsync(tenantId);
                var score = _matcher.Explain(signals, grant, tags, await _weightResolver.ResolveAsync(grant.Id));
                var bucket = _matcher.Evaluate(signals, grant, tags, Clock.Now.Date,
                    await _parameterCriteria.ResolveAsync(grant.Id)).Bucket;

                var definitionIds = signals.Parameters.Keys.ToList();
                var definitions = (await _definitionRepo.GetListAsync(d => definitionIds.Contains(d.Id))).ToDictionary(d => d.Id);
                var (json, hash) = FirmProfileSnapshotPayload.Build(signals, definitions);
                var snapshot = await _snapshotRepo.FirstOrDefaultAsync(s => s.ContentHash == hash)
                               ?? await _snapshotRepo.InsertAsync(
                                   new FirmProfileSnapshot(GuidGenerator.Create(), tenantId.Value, hash, json), autoSave: true);

                await _eventRepo.InsertAsync(new GrantLearningEvent(
                    GuidGenerator.Create(), tenantId.Value, kind, call.Id, grant.Id, snapshot.Id,
                    score, bucket, dismissReason, decisionOutcome), autoSave: true);
            }
            await uow.CompleteAsync();
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Öğrenme olayı yazılamadı. Kurum: {TenantId}, olay: {Kind}, çağrı: {GrantCallId}",
                tenantId, kind, grantCallId);
        }
    }

    /// <summary>
    /// İzin geri alınınca kurumun bu amaçla tutulan bütün kayıtları silinir (fotoğraflar ve olaylar).
    /// Rıza kayıtları SİLİNMEZ: onlar iznin ne zaman verilip geri alındığının delilidir.
    /// </summary>
    public async Task ForgetAsync(Guid tenantId)
    {
        using (CurrentTenant.Change(tenantId))
        {
            await _eventRepo.DeleteDirectAsync(e => e.TenantId == tenantId);
            await _snapshotRepo.DeleteDirectAsync(s => s.TenantId == tenantId);
        }
    }
}
