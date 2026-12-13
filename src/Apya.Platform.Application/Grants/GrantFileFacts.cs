using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants;

/// <summary>
/// Dosyanın aşamasını, sekme durumunu ve sıradaki işini belirleyen OLGULAR.
/// <see cref="GrantApplication.Stage"/> bilerek burada YOKTUR: elle taşınabilen bir alandır ve
/// gönderim, karar ya da projeyle çelişebilir.
/// </summary>
internal sealed record GrantFileFacts
{
    /// <summary>Bugünün tarihi (saat yok sayılır).</summary>
    public required DateTime Today { get; init; }

    /// <summary>Dosyanın ilgi kaydı yoksa (ör. eski başvuru) null.</summary>
    public GrantInterestStatus? InterestStatus { get; init; }

    public bool HasApplication { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public DateTime? CallDeadline { get; init; }

    /// <summary>Kurum kararı; kayıt yoksa null.</summary>
    public GrantDecision? Decision { get; init; }

    /// <summary>
    /// Kabul kararı geçmişte kaydedilmiş, sonra düzeltilmiş olabilir. Etkinleşmiş sekme bir daha
    /// salt okunura dönmediği için geçmiş kabul ayrıca taşınır.
    /// </summary>
    public bool HadPositiveDecision { get; init; }

    public bool HasProject { get; init; }
    public bool IsProjectClosed { get; init; }
    public DateTime? ProjectEndDate { get; init; }

    public IReadOnlyCollection<GrantReport> Reports { get; init; } = Array.Empty<GrantReport>();

    /// <summary>Firmanın yüklemesi beklenen, onaylanmamış zorunlu evrak sayısı.</summary>
    public int MissingFirmDocuments { get; init; }

    /// <summary>Danışmanın yüklemesi ya da onaylaması beklenen zorunlu evrak sayısı.</summary>
    public int MissingConsultantDocuments { get; init; }

    /// <summary>
    /// Yürürlükteki karar kabul mü. Sonucu güncellenmeden kabul edilmiş itiraz da kabul sayılır
    /// (LIF-10 öncesi kayıtlar kararı "Reddedildi" bırakıyordu).
    /// </summary>
    public bool HasPositiveDecision =>
        Decision != null
        && (Decision.Outcome != GrantDecisionOutcome.Reddedildi || Decision.AppealAccepted == true);
}
