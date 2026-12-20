using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Veri setindeki bir hibe programı. Katalogdaki <see cref="Grant"/>'ten AYRIDIR: buradaki bilgi geçmişe ve
/// kaynağa aittir, künyeye yalnız kullanıcı onayıyla geçer (<see cref="GrantHistoryLink"/>). Kurum adı tutulmaz.
/// </summary>
public class GrantHistoryProgram : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }

    /// <summary>Fon veren + program adından türetilir; yeni sürümde aynı program aynı satırda güncellenir.</summary>
    public string SourceKey { get; private set; } = null!;
    public string Funder { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Son aktarılan sürümde var mı. Çıkan program silinmez, eşlemesi görünür kalır ama verisi kullanılmaz.</summary>
    public bool IsCurrent { get; private set; }

    /// <summary>Program hâlâ çağrı açıyor; kapanmış programın kuralı künyeye önerilmez.</summary>
    public bool IsActive { get; private set; }
    public GrantHistoryEvidence Evidence { get; private set; }

    /// <summary>Başvurabilen türler (<see cref="GrantHistoryApplicantType"/> maskesi); 0 = bilinmiyor.</summary>
    public int EligibleTypes { get; private set; }

    /// <summary>Kural gereği tek tür başvurabiliyor: %100 pay başarı göstergesi değildir.</summary>
    public bool IsSingleTypeRule { get; private set; }

    /// <summary>Kaynak yalnız bazı türleri saymış; dağılım bütünü göstermez.</summary>
    public bool IsPartial { get; private set; }
    public bool? RequiresPartnership { get; private set; }
    public string? PartnershipNote { get; private set; }
    public decimal? MinAmount { get; private set; }
    public decimal? MaxAmount { get; private set; }

    /// <summary>Tutarlar programın kuralı değil, kabul listelerinde görülen en düşük/en yüksek değer.</summary>
    public bool AmountsObserved { get; private set; }

    /// <summary>Platformun desteklediği kod; başka para biriminde null.</summary>
    public string? Currency { get; private set; }

    /// <summary>Başvuranın payı (%).</summary>
    public int? CofinancingPercent { get; private set; }

    /// <summary>En uzun proje süresi.</summary>
    public int? DurationMonths { get; private set; }
    public string? SourceUrl { get; private set; }

    protected GrantHistoryProgram() { }

    internal GrantHistoryProgram(Guid id, string sourceKey) : base(id)
    {
        SourceKey = sourceKey;
    }

    internal void Apply(GrantHistoryRecord record)
    {
        Funder = record.Funder;
        Name = record.Name;
        IsCurrent = true;
        IsActive = record.IsActive;
        Evidence = record.Evidence;
        EligibleTypes = record.EligibleTypes;
        IsSingleTypeRule = record.IsSingleTypeRule;
        IsPartial = record.IsPartial;
        RequiresPartnership = record.RequiresPartnership;
        PartnershipNote = record.PartnershipNote;
        MinAmount = record.MinAmount;
        MaxAmount = record.MaxAmount;
        AmountsObserved = record.AmountsObserved;
        Currency = record.Currency;
        CofinancingPercent = record.CofinancingPercent;
        DurationMonths = record.DurationMonths;
        SourceUrl = record.SourceUrl;
    }

    internal void Retire() => IsCurrent = false;
}

/// <summary>Programın bir çağrı dönemi. Her aktarımda yeniden yazılır.</summary>
public class GrantHistoryPeriod : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid ProgramId { get; private set; }
    public string Label { get; private set; } = null!;

    /// <summary>Yıllık satırları kapsayan kümülatif satır gibi kayıtlar toplama katılmaz (çift sayım).</summary>
    public bool CountsInTotal { get; private set; }

    /// <summary>Türü bilinen kazananların aldığı toplam; kaynak bütün türler için tutar vermiyorsa null.</summary>
    public decimal? AwardedAmount { get; private set; }
    public string? SourceUrl { get; private set; }

    protected GrantHistoryPeriod() { }

    internal GrantHistoryPeriod(Guid id, Guid programId, GrantHistoryRecordPeriod period) : base(id)
    {
        ProgramId = programId;
        Label = period.Label;
        CountsInTotal = period.CountsInTotal;
        AwardedAmount = period.AwardedAmount;
        SourceUrl = period.SourceUrl;
    }
}

/// <summary>Dönemde bir türden kaç kazanan olduğu.</summary>
public class GrantHistoryTypeCount : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid PeriodId { get; private set; }
    public GrantHistoryApplicantType Type { get; private set; }
    public int Count { get; private set; }

    protected GrantHistoryTypeCount() { }

    internal GrantHistoryTypeCount(Guid id, Guid periodId, GrantHistoryApplicantType type, int count) : base(id)
    {
        PeriodId = periodId;
        Type = type;
        Count = count;
    }
}
