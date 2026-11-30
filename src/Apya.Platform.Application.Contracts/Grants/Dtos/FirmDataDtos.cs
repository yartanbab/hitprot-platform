using System;
using System.Collections.Generic;

namespace Apya.Platform.Grants.Dtos;

/// <summary>Kurumun elle girdiği kurumsal veriler: gruplu parametre listesi ve doluluk özeti.</summary>
public class FirmDataDto
{
    public List<FirmDataGroupDto> Groups { get; set; } = new();

    /// <summary>Değeri girilmiş parametre sayısı (0 ve "hayır" girilmiş sayılır).</summary>
    public int FilledCount { get; set; }

    public int TotalCount { get; set; }
}

public class FirmDataGroupDto
{
    public FirmParameterGroup Group { get; set; }
    public List<FirmDataItemDto> Items { get; set; } = new();
}

public class FirmDataItemDto
{
    public Guid DefinitionId { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>Ne yazılacağı (ⓘ kartı). Boşsa kart çizilmez.</summary>
    public string? Guidance { get; set; }

    /// <summary>"Örnek göster" ile açılan iyi örnek. Değer olarak forma yazılmaz.</summary>
    public string? Example { get; set; }

    public string? Placeholder { get; set; }
    public FirmParameterDataType DataType { get; set; }
    public FirmParameterRequirement Requirement { get; set; }
    /// <summary>Seçenek anahtarları (saklanan değer). Katalogdan gelen kaynakta okunurken çözülür.</summary>
    public List<string> Options { get; set; } = new();

    /// <summary>Anahtar → görünen ad (program "ad · kurum", tematik alan, destek türü). Yoksa anahtarın kendisi gösterilir.</summary>
    public Dictionary<string, string> OptionLabels { get; set; } = new();

    public FirmParameterOptionsSource OptionsSource { get; set; }
    public decimal? MinNumber { get; set; }
    public decimal? MaxNumber { get; set; }
    public int? MaxLength { get; set; }

    /// <summary>false = bilgi BİLİNMİYOR (satır yok). true ise değer 0 ya da "hayır" da olabilir.</summary>
    public bool HasValue { get; set; }

    /// <summary>
    /// Değerin kültürden bağımsız yazımı: sayı "1234.5", tarih "yyyy-MM-dd", evet/hayır
    /// "true"/"false", metin olduğu gibi. Çoklu seçimde boş; seçimler <see cref="Choices"/>'ta.
    /// </summary>
    public string? RawValue { get; set; }

    public List<string> Choices { get; set; } = new();

    /// <summary>Kayıt listesinin sütunları; diğer tiplerde boş.</summary>
    public List<FirmParameterColumnDto> Columns { get; set; } = new();

    /// <summary>Kayıt listesinin satırları, kurumun girdiği sırayla; diğer tiplerde boş.</summary>
    public List<FirmDataRecordDto> Records { get; set; } = new();

    /// <summary>
    /// Bu liste eskiden serbest metin olarak sorulduysa kurumun o metni (salt okunur).
    /// Kurum satırlara kendisi aktarır; metin kullanımdan kalkmış tanımda durur.
    /// </summary>
    public string? PreviousText { get; set; }

    public FirmParameterSource? Source { get; set; }
    public FirmParameterVerification? Verification { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    /// <summary>Tanımın geçerlilik süresi dolmuş: değer duruyor ama güncel sayılmıyor.</summary>
    public bool IsStale { get; set; }

    public FirmParameterReliability? Reliability { get; set; }
}

/// <summary>Kayıt listesinin bir satırı: hücreler kültürden bağımsız metin (sayı "250000.5", yıl "2024").</summary>
public class FirmDataRecordDto
{
    public Dictionary<string, string?> Cells { get; set; } = new();

    /// <summary>Satırın kökeni: elle mi, belgeden mi geldiği satır satır tutulur.</summary>
    public FirmParameterSource Source { get; set; }
}

public class SaveFirmDataDto
{
    public List<SaveFirmDataItemDto> Items { get; set; } = new();
}

/// <summary>
/// Tek parametrenin gönderilen değeri. <see cref="RawValue"/> boş ve <see cref="Choices"/>
/// boşsa bilgi "bilinmiyor"a döner — sıfır yazmak için "0" gönderilir.
/// </summary>
public class SaveFirmDataItemDto
{
    public Guid DefinitionId { get; set; }
    public string? RawValue { get; set; }
    public List<string> Choices { get; set; } = new();

    /// <summary>Kayıt listesinin satırları (sütun anahtarı → ham hücre). Hiç dolu satır yoksa bilgi "bilinmiyor"a döner.</summary>
    public List<Dictionary<string, string?>> Records { get; set; } = new();
}

/// <summary>Eksik ya da güncelliğini yitirmiş bir kurum bilgisi; liste faydaya göre sıralı gelir.</summary>
public class FirmDataGapDto
{
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>Değer girilmiş ama geçerlilik süresi dolmuş.</summary>
    public bool IsStale { get; set; }

    /// <summary>Bu bilgi tamamlanınca ölçülebilir hâle gelecek açık çağrı sayısı.</summary>
    public int UnlockCount { get; set; }

    /// <summary>Bilginin girileceği ekran (alanın kendisine iner).</summary>
    public string Url { get; set; } = null!;
}
