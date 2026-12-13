using System;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Hibe dosyasındaki tek bir "sıradaki iş": ne, kimde, ne zamana kadar.</summary>
public class GrantFileActionDto
{
    public GrantNextAction Action { get; set; }

    /// <summary>İşin sayısı (ör. eksik evrak adedi); sayısı olmayan işte 0.</summary>
    public int Value { get; set; }

    public GrantPartyRole Party { get; set; }
    public DateTime? DueDate { get; set; }

    /// <summary>İşin konusu (ör. rapor adı); yoksa null.</summary>
    public string? Subject { get; set; }
}
