using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Hibe veren kurum; listede ve seçimde kullanılan özet.</summary>
public class GrantIssuerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public GrantIssuerKind Kind { get; set; }
    public GrantIssuerOrigin Origin { get; set; }

    /// <summary>Taramada ilk kez görüldü; merkez onayı bekliyor.</summary>
    public bool IsPendingApproval { get; set; }
}

/// <summary>Kurum sayfası: adresleri ve programları.</summary>
public class GrantIssuerDetailDto : GrantIssuerDto
{
    /// <summary>"Künyeyi yönet" izni var; false ise düzenleme öğesi basılmaz.</summary>
    public bool CanEdit { get; set; }
    public List<GrantSystemDto> Systems { get; set; } = new();
    public List<GrantProgramListItemDto> Programs { get; set; } = new();

    /// <summary>Aşama şablonu seçilmemiş program sayısı.</summary>
    public int ProgramsWithoutTemplate { get; set; }
}

public class GrantSystemDto
{
    public Guid Id { get; set; }
    public GrantSystemPurpose Purpose { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }

    /// <summary>Programın kendi adresi; false ise kurumdan gelir ve programdan kaldırılamaz.</summary>
    public bool IsProgramSpecific { get; set; }
}

public class CreateUpdateGrantIssuerDto
{
    [Required(ErrorMessage = "Kurum adı zorunludur.")]
    [StringLength(GrantIssuerConsts.MaxNameLength, ErrorMessage = "Kurum adı en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [EnumDataType(typeof(GrantIssuerKind), ErrorMessage = "Kurum türü geçersiz.")]
    public GrantIssuerKind Kind { get; set; } = GrantIssuerKind.Diger;
}

public class CreateUpdateGrantSystemDto
{
    [EnumDataType(typeof(GrantSystemPurpose), ErrorMessage = "Adresin amacı geçersiz.")]
    public GrantSystemPurpose Purpose { get; set; }

    [Required(ErrorMessage = "Sistem adı zorunludur.")]
    [StringLength(GrantIssuerConsts.MaxSystemNameLength, ErrorMessage = "Sistem adı en fazla {1} karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(GrantIssuerConsts.MaxSystemUrlLength, ErrorMessage = "Adres en fazla {1} karakter olabilir.")]
    public string? Url { get; set; }
}
