using System;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>
/// Künyeden yazılan rapor kuralı. Sınırlar <c>GrantReportRule</c>'da da denetlenir; dayanağın geçerliliği
/// yalnız orada. Alan adları ve ileti kalıpları yerelleştirme dosyalarındadır (<c>DisplayName:GrantReportRuleInput.*</c>).
/// </summary>
public class GrantReportRuleInput
{
    [Required]
    [StringLength(GrantReportRuleConsts.MaxNameLength)]
    public string Name { get; set; } = string.Empty;

    public GrantReportAnchor Anchor { get; set; }

    [Range(0, GrantReportRuleConsts.MaxOffsetMonths)]
    public int OffsetMonths { get; set; }

    [Range(0, GrantReportRuleConsts.MaxOffsetDays)]
    public int OffsetDays { get; set; }

    /// <summary>null = tek rapor.</summary>
    [Range(1, GrantReportRuleConsts.MaxRepeatMonths)]
    public int? RepeatMonths { get; set; }

    /// <summary>Program dosyasının serisi; null = şablon yok.</summary>
    public Guid? TemplateFileSeriesId { get; set; }
}
