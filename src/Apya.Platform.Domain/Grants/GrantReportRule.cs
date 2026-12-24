using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Program künyesindeki rapor kuralı: "Proje başlangıcından 6 ay sonra, sonra her 6 ayda bir".
/// Künyede tarih değil kural tutulur; tarih hibe dosyasında proje başlangıcından hesaplanır.
///
/// <para>Tekrar, proje süresi dosyadan dosyaya değiştiği için kuraldadır (ürün kararı 2026-12-18):
/// ayrı satırlar uzun projede eksik, kısa projede fazla rapor üretirdi. Rapor ödeme dilimine
/// künyede bağlanmaz; bağ dosyada kurulur.</para>
/// </summary>
public class GrantReportRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid GrantId { get; private set; }
    public int Order { get; internal set; }
    public string Name { get; private set; } = null!;
    public GrantReportAnchor Anchor { get; private set; }
    public int OffsetMonths { get; private set; }
    public int OffsetDays { get; private set; }

    /// <summary>Doluysa ilk rapordan sonra her N ayda bir, proje bitene kadar. Yalnız proje başlangıcına göre.</summary>
    public int? RepeatMonths { get; private set; }

    /// <summary>Rapor şablonunun dosya serisi (<see cref="GrantProgramFile.SeriesId"/>); null = şablon yok, künye eksiği.</summary>
    public Guid? TemplateFileSeriesId { get; private set; }

    protected GrantReportRule() { }

    internal GrantReportRule(Guid id, Guid grantId, int order, GrantReportRuleValues values) : base(id)
    {
        GrantId = grantId;
        Order = order;
        Set(values);
    }

    internal void Set(GrantReportRuleValues values)
    {
        if (!Enum.IsDefined(values.Anchor))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantReportRuleAnchorInvalid);
        }
        if (values.OffsetMonths is < 0 or > GrantReportRuleConsts.MaxOffsetMonths
            || values.OffsetDays is < 0 or > GrantReportRuleConsts.MaxOffsetDays
            || values.OffsetMonths + values.OffsetDays == 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantReportRuleOffsetInvalid);
        }
        if (values.RepeatMonths != null
            && (values.Anchor != GrantReportAnchor.ProjeBaslangici
                || values.RepeatMonths is < 1 or > GrantReportRuleConsts.MaxRepeatMonths))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantReportRuleRepeatInvalid);
        }

        Name = Check.NotNullOrWhiteSpace(values.Name, nameof(values.Name), GrantReportRuleConsts.MaxNameLength).Trim();
        Anchor = values.Anchor;
        OffsetMonths = values.OffsetMonths;
        OffsetDays = values.OffsetDays;
        RepeatMonths = values.RepeatMonths;
        TemplateFileSeriesId = values.TemplateFileSeriesId;
    }
}

public record GrantReportRuleValues(
    string Name, GrantReportAnchor Anchor, int OffsetMonths, int OffsetDays, int? RepeatMonths, Guid? TemplateFileSeriesId);
