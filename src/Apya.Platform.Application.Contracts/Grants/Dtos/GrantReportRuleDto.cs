using System;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Künyedeki rapor kuralı. Kural cümlesi ("Proje başlangıcından 6 ay sonra") ekranda kurulur.</summary>
public class GrantReportRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public GrantReportAnchor Anchor { get; set; }
    public int OffsetMonths { get; set; }
    public int OffsetDays { get; set; }
    public int? RepeatMonths { get; set; }
    public Guid? TemplateFileSeriesId { get; set; }

    /// <summary>Şablonun güncel sürümü; şablon yoksa ya da künyeden kaldırılmışsa null.</summary>
    public Guid? TemplateFileId { get; set; }
    public string? TemplateName { get; set; }
}
