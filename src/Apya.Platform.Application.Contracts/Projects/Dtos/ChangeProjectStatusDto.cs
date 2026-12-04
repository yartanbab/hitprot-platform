using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Projects.Dtos;

/// <summary>Faz 3 · Proje durumu değişikliği. Kapalı projeyi yeniden açarken gerekçe zorunludur.</summary>
public class ChangeProjectStatusDto
{
    public ProjectStatus Status { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}
