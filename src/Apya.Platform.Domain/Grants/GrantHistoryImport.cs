using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>Program geçmişi veri setinin bir sürümü: hangi dosya, ne zaman, ne değiştirdi.</summary>
public class GrantHistoryImport : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public string FileName { get; private set; } = null!;
    public string ContentHash { get; private set; } = null!;

    /// <summary>Veri setinin üretildiği gün.</summary>
    public DateTime DatasetDate { get; private set; }
    public int ProgramCount { get; private set; }
    public int PeriodCount { get; private set; }
    public int AddedCount { get; private set; }

    /// <summary>Önceki sürümde olup bu sürümde bulunmayan programlar.</summary>
    public int RemovedCount { get; private set; }

    protected GrantHistoryImport() { }

    internal GrantHistoryImport(Guid id, string fileName, string contentHash, DateTime datasetDate) : base(id)
    {
        FileName = Check.NotNullOrWhiteSpace(fileName, nameof(fileName), GrantHistoryConsts.MaxFileNameLength);
        ContentHash = contentHash;
        DatasetDate = datasetDate;
    }

    internal void SetCounts(int programs, int periods, int added, int removed)
    {
        ProgramCount = programs;
        PeriodCount = periods;
        AddedCount = added;
        RemovedCount = removed;
    }
}
