using System;
using System.Collections.Generic;
using Volo.Abp.Auditing;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Kazananların bir tür grubu; metin anahtarı "Grants:History:Group:{Group}".</summary>
public class GrantHistoryShareDto
{
    public string Group { get; set; } = string.Empty;
    public int Count { get; set; }
    public int Percent { get; set; }
}

/// <summary>"Kimler kazandı?" — türler ve tutarlar; kurum adı taşımaz.</summary>
public class GrantWinnerHistoryDto
{
    public int WinnerCount { get; set; }
    public int PeriodCount { get; set; }
    public int? FirstYear { get; set; }
    public int? LastYear { get; set; }
    public GrantHistoryEvidence Evidence { get; set; }

    /// <summary>Kural gereği tek tür başvurabiliyor: pay başarı göstergesi değildir.</summary>
    public bool IsSingleTypeRule { get; set; }
    public List<GrantHistoryShareDto> Shares { get; set; } = new();

    /// <summary>Kazanan başına ortalama destek; tutarlar eksikse null.</summary>
    public decimal? AverageAmount { get; set; }
    public string? Currency { get; set; }
    public List<string> SourceUrls { get; set; } = new();
}

public class GrantHistoryImportDto
{
    public string FileName { get; set; } = string.Empty;
    public DateTime DatasetDate { get; set; }
    public DateTime CreationTime { get; set; }
    public int ProgramCount { get; set; }
    public int PeriodCount { get; set; }
    public int AddedCount { get; set; }
    public int RemovedCount { get; set; }
}

/// <summary>Veri setindeki program; eşleme listesinde seçenek.</summary>
public class GrantHistoryProgramDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Funder { get; set; } = string.Empty;
    public GrantHistoryEvidence Evidence { get; set; }
    public int WinnerCount { get; set; }
}

/// <summary>Eşleme ekranının satırı: katalogdaki bir program.</summary>
public class GrantHistoryMatchDto
{
    public Guid GrantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public GrantHistoryLinkState State { get; set; }

    /// <summary>Eşlendiği program; bekleyen satırda ad benzerliğine göre aday (onaylanmamış), aday yoksa null.</summary>
    public Guid? HistoryProgramId { get; set; }

    /// <summary>Künyede bu kaynaktan doldurulabilecek boş alan sayısı.</summary>
    public int SuggestionCount { get; set; }
}

public class GrantHistoryBoardDto
{
    public List<GrantHistoryImportDto> Imports { get; set; } = new();
    public List<GrantHistoryProgramDto> Programs { get; set; } = new();
    public List<GrantHistoryMatchDto> Matches { get; set; } = new();
}

/// <summary>Künyenin boş alanı için öneri. Tür alanlarında <see cref="TypeKeys"/>, ötekilerde <see cref="Number"/> dolu.</summary>
public class GrantHistorySuggestionDto
{
    public GrantHistoryField Field { get; set; }
    public decimal? Number { get; set; }
    public string? Currency { get; set; }

    /// <summary>Türlerin yerelleştirme anahtarları.</summary>
    public List<string> TypeKeys { get; set; } = new();

    /// <summary>Ortaklık şartının kaynaktaki açıklaması.</summary>
    public string? Note { get; set; }
}

/// <summary>Program künyesindeki "Geçmiş verisi" bölümü (yalnız merkez).</summary>
public class GrantProgramHistoryDto
{
    public string ProgramName { get; set; } = string.Empty;
    public string Funder { get; set; } = string.Empty;

    /// <summary>Firma bu özeti hibe sayfasında görüyor mu (yeterli kazanan, eksiksiz dağılım).</summary>
    public bool IsShownToFirms { get; set; }
    public GrantWinnerHistoryDto Summary { get; set; } = new();
    public List<GrantHistorySuggestionDto> Suggestions { get; set; } = new();
}

public class ImportGrantHistoryInput
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>Veri setinin tamamı; birkaç MB olduğu için denetim kaydına yazılmaz.</summary>
    [DisableAuditing]
    public string Json { get; set; } = string.Empty;
}
