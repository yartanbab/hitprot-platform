using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Apya.Platform.Grants;

/// <summary>
/// <see cref="FirmProfileSnapshot"/>'ın yükü: eşleştiricinin gördüğü kurum sinyallerinin
/// (<see cref="FirmSignals"/>) tipli kısmı, anahtarları sıralı JSON olarak. Aynı profil her zaman
/// aynı metni ve özeti üretir — fotoğraf tekrar yazılmaz.
///
/// <para>🔴 Veri en aza indirilir; şunlar HİÇ yazılmaz: serbest metin parametreleri (Text, LongText),
/// anahtar kelime etiketleri (kurumun yazdığı serbest sözcükler), kayıt listesi hücreleri (ortak kurum
/// adları — listeden yalnız satır sayısı ve hesaplanan sinyaller gelir). Tek seçimli listenin değeri
/// sabit seçenektir, alınır.</para>
/// </summary>
public static class FirmProfileSnapshotPayload
{
    // Türkçe harfler kaçışsız yazılır ("yazılım", "yazılım" değil): yük okunur kalır. Metin HTML'e
    // gömülmez, gevşek kaçış burada güvenlidir.
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static (string Json, string Hash) Build(
        FirmSignals signals,
        IReadOnlyDictionary<Guid, FirmParameterDefinition> definitions)
    {
        var parameters = new SortedDictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (definitionId, value) in signals.Parameters)
        {
            if (!definitions.TryGetValue(definitionId, out var definition)
                || definition.DataType is FirmParameterDataType.Text or FirmParameterDataType.LongText)
            {
                continue;
            }

            var cell = new SortedDictionary<string, object?>(StringComparer.Ordinal) { ["stale"] = value.IsStale };
            if (value.Number.HasValue)
            {
                cell["number"] = Normalize(value.Number.Value);
            }
            if (value.Bool.HasValue)
            {
                cell["bool"] = value.Bool.Value;
            }
            if (definition.DataType == FirmParameterDataType.Select && !string.IsNullOrWhiteSpace(value.Text))
            {
                cell["option"] = value.Text;
            }
            if (value.Choices.Count > 0)
            {
                cell["choices"] = value.Choices.OrderBy(c => c, StringComparer.Ordinal).ToList();
            }
            parameters[definition.Code] = cell;
        }

        var tags = signals.Tags
            .Where(t => t.Kind != GrantCriteriaKind.AnahtarKelime)
            .GroupBy(t => t.Kind.ToString())
            .ToDictionary(
                g => g.Key,
                g => (object?)g.Select(t => t.Value.Trim()).Where(v => v.Length > 0)
                    .Distinct(StringComparer.Ordinal).OrderBy(v => v, StringComparer.Ordinal).ToList());

        var root = new SortedDictionary<string, object?>(StringComparer.Ordinal)
        {
            ["schema"] = GrantLearningConsts.SnapshotSchemaVersion,
            ["organizationType"] = signals.IsTypeKnown ? signals.Type.ToString() : null,
            ["companySize"] = signals.Size?.ToString(),
            ["foundedOn"] = signals.FoundedOn?.ToString("yyyy-MM-dd"),
            ["staffCount"] = signals.StaffCount,
            ["rdStaffCount"] = signals.RdStaffCount,
            ["annualRevenue"] = Normalize(signals.AnnualRevenue),
            ["trl"] = signals.Trl,
            ["hasConsortiumPartner"] = signals.HasConsortiumPartner,
            ["typicalProjectBudget"] = Normalize(signals.TypicalProjectBudget),
            ["dominantCategory"] = signals.DominantCategory?.ToString(),
            ["activeProjectCount"] = signals.ActiveProjectCount,
            ["tags"] = new SortedDictionary<string, object?>(tags, StringComparer.Ordinal),
            ["parameters"] = parameters
        };

        var json = JsonSerializer.Serialize(root, Json);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
        return (json, hash);
    }

    /// <summary>Sondaki sıfırları atar: veritabanından 120000.00 da 120000 da gelse aynı metin yazılır.</summary>
    private static decimal? Normalize(decimal? value) => value / 1.0000000000000000000000000000m;
}
