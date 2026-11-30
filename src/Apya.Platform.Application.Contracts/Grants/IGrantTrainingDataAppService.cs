using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modeli eğitim verisi (Faz 6b): özet, anonim JSONL ve veri sözlüğü. Yalnız host; HTTP API olarak
/// AÇILMAZ — dosyalar host ekranından indirilir.
/// </summary>
public interface IGrantTrainingDataAppService : IApplicationService
{
    Task<GrantTrainingDataSummaryDto> GetSummaryAsync();

    /// <summary>Her satır bir öğrenme olayı (UTF-8 JSONL). Olay yoksa boş metin.</summary>
    Task<string> GetJsonlAsync();

    /// <summary>JSONL'deki her alanın anlamı, tipi ve alabileceği değerler (JSON).</summary>
    Task<string> GetDictionaryAsync();
}

public class GrantTrainingDataSummaryDto
{
    /// <summary>Yapay zekâ geliştirme izni şu an açık kurum sayısı.</summary>
    public int ConsentingTenantCount { get; set; }

    public int EventCount { get; set; }

    /// <summary>Olay türü adı → sayı.</summary>
    public Dictionary<string, int> EventsByKind { get; set; } = new();

    public DateTime? FirstEventAt { get; set; }
    public DateTime? LastEventAt { get; set; }
}
