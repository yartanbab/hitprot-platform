using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modelinin eğitim satırı: kurum bir çağrıya ne yaptı, o an profili neydi
/// (<see cref="ProfileSnapshotId"/>) ve sistem çağrıyı nasıl görüyordu (skor, kova, tercihler).
///
/// <para>Olay tutulur, durum değil: satır güncellenmez. <see cref="GrantRecommendationEvent"/>'ten
/// AYRIDIR — o, akışın "kapalı mı" durumunu taşır ve rızadan bağımsızdır; bu ise yalnız
/// <c>ConsentType.AiTraining</c> rızası açık kurumda yazılır ve rıza geri alınınca silinir.
/// Ne zaman olduğu <c>CreationTime</c>'dadır.</para>
/// </summary>
public class GrantLearningEvent : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public GrantLearningEventKind Kind { get; private set; }
    public Guid GrantCallId { get; private set; }
    public Guid GrantId { get; private set; }
    public Guid ProfileSnapshotId { get; private set; }

    /// <summary>Olay anındaki uyum skoru (0-100).</summary>
    public int MatchScore { get; private set; }

    public GrantEligibilityBucket Bucket { get; private set; }

    /// <summary>Program o an kurumun başvurmak istediği programlar arasında mıydı.</summary>
    public bool IsDesiredProgram { get; private set; }

    /// <summary>Program o an kurumun "istemediğim" dediği konu/destek türüne düşüyor muydu.</summary>
    public GrantPreferenceExclusion PreferenceExclusion { get; private set; }

    /// <summary>Yalnız <see cref="GrantLearningEventKind.Dismissed"/> olayında dolu.</summary>
    public GrantDismissReason? DismissReason { get; private set; }

    /// <summary>Yalnız <see cref="GrantLearningEventKind.DecisionRecorded"/> olayında dolu.</summary>
    public GrantDecisionOutcome? DecisionOutcome { get; private set; }

    protected GrantLearningEvent() { }

    public GrantLearningEvent(
        Guid id,
        Guid tenantId,
        GrantLearningEventKind kind,
        Guid grantCallId,
        Guid grantId,
        Guid profileSnapshotId,
        GrantScoreBreakdown score,
        GrantEligibilityBucket bucket,
        GrantDismissReason? dismissReason = null,
        GrantDecisionOutcome? decisionOutcome = null) : base(id)
    {
        TenantId = tenantId;
        Kind = kind;
        GrantCallId = grantCallId;
        GrantId = grantId;
        ProfileSnapshotId = profileSnapshotId;
        MatchScore = Math.Clamp(score.Total, 0, 100);
        Bucket = bucket;
        IsDesiredProgram = score.IsDesiredProgram;
        PreferenceExclusion = score.Exclusion;
        DismissReason = kind == GrantLearningEventKind.Dismissed ? dismissReason : null;
        DecisionOutcome = kind == GrantLearningEventKind.DecisionRecorded ? decisionOutcome : null;
    }
}
