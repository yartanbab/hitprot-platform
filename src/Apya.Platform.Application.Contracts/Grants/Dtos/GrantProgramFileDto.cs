using System;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Programın indirilebilir güncel dosyası.</summary>
public class GrantProgramFileDto
{
    public Guid Id { get; set; }

    /// <summary>Bütün sürümlerde ortak; rapor kuralı dosyaya bununla bağlanır.</summary>
    public Guid SeriesId { get; set; }
    public string Name { get; set; } = string.Empty;
    public GrantProgramFileKind Kind { get; set; }

    /// <summary>null = bütün aşamalar.</summary>
    public GrantFilePhase? Phase { get; set; }
    public int VersionNo { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string? SourceUrl { get; set; }

    /// <summary>Bu sürümün yüklendiği gün.</summary>
    public DateTime CreationTime { get; set; }
}

/// <summary>Diske yazılmış dosyanın kaydı. Saklanan adı taşıdığı için uzaktan kabul edilmez.</summary>
public class RegisterGrantProgramFileInput
{
    public Guid GrantId { get; set; }

    /// <summary>Doluysa bu dosyanın yeni sürümüdür; ad, tür ve aşama önceki sürümden gelir.</summary>
    public Guid? ReplacesFileId { get; set; }

    [StringLength(GrantProgramFileConsts.MaxNameLength, ErrorMessage = "Dosya adı en fazla {1} karakter olabilir.")]
    public string? Name { get; set; }

    [EnumDataType(typeof(GrantProgramFileKind), ErrorMessage = "Dosya türü geçersiz.")]
    public GrantProgramFileKind Kind { get; set; }

    [EnumDataType(typeof(GrantFilePhase), ErrorMessage = "Aşama geçersiz.")]
    public GrantFilePhase? Phase { get; set; }

    [StringLength(GrantProgramFileConsts.MaxSourceUrlLength, ErrorMessage = "Kaynak adresi en fazla {1} karakter olabilir.")]
    public string? SourceUrl { get; set; }

    [Required]
    [StringLength(GrantProgramFileConsts.MaxStoredFileNameLength)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(GrantProgramFileConsts.MaxOriginalFileNameLength, ErrorMessage = "Dosyanın adı en fazla {1} karakter olabilir.")]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(GrantProgramFileConsts.ContentHashLength)]
    public string ContentHash { get; set; } = string.Empty;
}
