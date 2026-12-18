using System;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Künyeden yazılan rapor kuralı. Sınırlar <c>GrantReportRule</c>'da da denetlenir.</summary>
public class GrantReportRuleInput
{
    [Required(ErrorMessage = "Rapor adı zorunludur.")]
    [StringLength(GrantReportRuleConsts.MaxNameLength, ErrorMessage = "Rapor adı en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(GrantReportAnchor), ErrorMessage = "Dayanak geçersiz.")]
    public GrantReportAnchor Anchor { get; set; }

    [Range(0, GrantReportRuleConsts.MaxOffsetMonths, ErrorMessage = "Ay 0 ile {2} arasında olmalı.")]
    public int OffsetMonths { get; set; }

    [Range(0, GrantReportRuleConsts.MaxOffsetDays, ErrorMessage = "Gün 0 ile {2} arasında olmalı.")]
    public int OffsetDays { get; set; }

    /// <summary>null = tek rapor.</summary>
    [Range(1, GrantReportRuleConsts.MaxRepeatMonths, ErrorMessage = "Tekrar 1 ile {2} ay arasında olmalı.")]
    public int? RepeatMonths { get; set; }

    /// <summary>Program dosyasının serisi; null = şablon yok.</summary>
    public Guid? TemplateFileSeriesId { get; set; }
}
