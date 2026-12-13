using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurum kararını kim kaydetti, danışman onayladı mı. Ayrı alan yoktur; süreç akışındaki karar
/// kayıtlarından okunur.
///
/// <para>Onay aşamayı BEKLETMEZ: firma kararı girince aşama hemen ilerler, danışman sonradan onaylar
/// ya da düzeltir. Danışmanın kendi kaydı ve akışta izi olmayan eski karar (yalnız danışman
/// girebiliyordu) onaylı sayılır.</para>
/// </summary>
internal sealed record GrantDecisionReview
{
    private static readonly GrantActivityKind[] Kinds =
    [
        GrantActivityKind.DecisionAccepted, GrantActivityKind.DecisionRejected,
        GrantActivityKind.DecisionConfirmationRequested, GrantActivityKind.DecisionConfirmed
    ];

    /// <summary>Kararın son kaydı ya da düzeltmesi; akışta izi yoksa null.</summary>
    public GrantApplicationActivity? Record { get; private init; }

    /// <summary>Son kayıttan SONRA gelen onay; karar yeniden düzeltilirse önceki onay geçerli değildir.</summary>
    public GrantApplicationActivity? Confirmation { get; private init; }

    public GrantApplicationActivity? Request { get; private init; }

    public bool IsConfirmed =>
        Record == null || Record.ActorRole == GrantPartyRole.Danisman || Confirmation != null;

    public static bool IsDecisionKind(GrantActivityKind kind) => Kinds.Contains(kind);

    public static GrantDecisionReview From(IEnumerable<GrantApplicationActivity> activities)
    {
        var ordered = activities.Where(a => IsDecisionKind(a.Kind)).OrderByDescending(a => a.CreationTime).ToList();
        var record = ordered.FirstOrDefault(a =>
            a.Kind is GrantActivityKind.DecisionAccepted or GrantActivityKind.DecisionRejected);

        GrantApplicationActivity? After(GrantActivityKind kind) =>
            ordered.FirstOrDefault(a => a.Kind == kind && a.CreationTime >= record?.CreationTime);

        return new GrantDecisionReview
        {
            Record = record,
            Confirmation = After(GrantActivityKind.DecisionConfirmed),
            Request = After(GrantActivityKind.DecisionConfirmationRequested)
        };
    }
}
