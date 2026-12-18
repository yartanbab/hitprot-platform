using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Künyeden yazılan aşama işi. Not, evrak ve tamamlanma koşulu şablon ekranındadır; burada değişmez.</summary>
public class GrantProgramTaskInput
{
    [Required(ErrorMessage = "Yapılacak iş zorunludur.")]
    [StringLength(96, ErrorMessage = "Yapılacak iş en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(GrantFilePhase), ErrorMessage = "Aşama geçersiz.")]
    public GrantFilePhase Phase { get; set; }

    [EnumDataType(typeof(GrantPartyRole), ErrorMessage = "Sorumlu geçersiz.")]
    public GrantPartyRole Owner { get; set; }

    /// <summary>null = kurum sistemi gerekmiyor.</summary>
    [EnumDataType(typeof(GrantSystemPurpose), ErrorMessage = "Sistem geçersiz.")]
    public GrantSystemPurpose? SystemPurpose { get; set; }

    /// <summary>true = kanıt ve danışman onayı; false = beyan yeter.</summary>
    public bool RequiresEvidence { get; set; }
}
