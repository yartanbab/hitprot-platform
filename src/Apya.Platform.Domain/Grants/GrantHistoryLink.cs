using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Katalog programının geçmiş verideki karşılığı. Kararı insan verir; program başına TEK satırdır, böylece
/// veri setinde iki kez geçen program (kural satırı + kayıt düzeyi satır) toplanıp iki kez sayılmaz.
/// </summary>
public class GrantHistoryLink : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid GrantId { get; private set; }

    /// <summary>null = bakıldı, veri setinde karşılığı yok.</summary>
    public Guid? HistoryProgramId { get; private set; }

    /// <summary>"Önerme" denen alanların <see cref="GrantHistoryField"/> değerleri, virgülle.</summary>
    public string DismissedFields { get; private set; } = string.Empty;

    protected GrantHistoryLink() { }

    internal GrantHistoryLink(Guid id, Guid grantId, Guid? historyProgramId) : base(id)
    {
        GrantId = grantId;
        HistoryProgramId = historyProgramId;
    }

    /// <summary>Karşılık değişince önceki kaynağın reddedilen önerileri de geçersizleşir.</summary>
    internal void PointTo(Guid? historyProgramId)
    {
        if (HistoryProgramId == historyProgramId) { return; }
        HistoryProgramId = historyProgramId;
        DismissedFields = string.Empty;
    }

    public HashSet<GrantHistoryField> GetDismissed() => DismissedFields
        .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(v => (GrantHistoryField)int.Parse(v)).ToHashSet();

    public void Dismiss(GrantHistoryField field) =>
        DismissedFields = string.Join(',', GetDismissed().Append(field).Distinct().Order().Select(f => (int)f));
}
