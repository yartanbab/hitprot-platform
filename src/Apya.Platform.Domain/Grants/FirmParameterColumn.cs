using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Volo.Abp;

namespace Apya.Platform.Grants;

/// <summary>
/// Kayıt listesinin bir sütunu. <see cref="Key"/> makine anahtarıdır: hücre JSON'unda, eşleştirmede
/// ve dışa aktarılan veride bu adla geçer; değer girildikten sonra DEĞİŞMEZ. <see cref="Label"/>
/// kuruma görünen addır, serbestçe düzeltilir.
/// </summary>
public sealed record FirmParameterColumn(
    string Key,
    string Label,
    FirmParameterColumnType Type,
    bool Required = false,
    IReadOnlyList<string>? Options = null,
    string? Placeholder = null);

/// <summary>Sütun listesinin JSON yazımı ve kuralları.</summary>
public static class FirmParameterColumns
{
    // Tip adla yazılır ("Money"): sayı yazılsaydı enum sırası değişince eski şema yanlış okunurdu.
    // Türkçe harfler kaçırılmaz (bkz. FirmParameterJson).
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Write(IReadOnlyList<FirmParameterColumn> columns) => JsonSerializer.Serialize(columns, Options);

    public static IReadOnlyList<FirmParameterColumn> Read(string? json)
        => string.IsNullOrEmpty(json)
            ? Array.Empty<FirmParameterColumn>()
            : JsonSerializer.Deserialize<List<FirmParameterColumn>>(json, Options) ?? new List<FirmParameterColumn>();

    /// <summary>Sütunları temizler ve doğrular: anahtar biçimi, tekillik, ad, seçimli sütunun seçenekleri, sayı sınırı.</summary>
    public static IReadOnlyList<FirmParameterColumn> Normalize(IEnumerable<FirmParameterColumn> columns)
    {
        var result = new List<FirmParameterColumn>();
        foreach (var column in columns)
        {
            var key = (column.Key ?? string.Empty).Trim();
            var label = (column.Label ?? string.Empty).Trim();
            var options = (column.Options ?? Array.Empty<string>())
                .Where(o => !string.IsNullOrWhiteSpace(o))
                .Select(o => o.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            var valid = IsValidKey(key)
                        && label.Length is > 0 and <= FirmParameterConsts.MaxColumnLabelLength
                        && Enum.IsDefined(column.Type)
                        && (column.Type != FirmParameterColumnType.Select || options.Count > 0);
            if (!valid)
            {
                throw new BusinessException(PlatformDomainErrorCodes.FirmParameterColumnInvalid)
                    .WithData("Column", label.Length > 0 ? label : key);
            }
            if (result.Any(c => c.Key == key))
            {
                throw new BusinessException(PlatformDomainErrorCodes.FirmParameterColumnDuplicate).WithData("Column", key);
            }

            result.Add(new FirmParameterColumn(
                key,
                label,
                column.Type,
                column.Required,
                column.Type == FirmParameterColumnType.Select ? options : null,
                string.IsNullOrWhiteSpace(column.Placeholder) ? null : column.Placeholder.Trim()));
        }

        if (result.Count == 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterColumnsRequired);
        }
        if (result.Count > FirmParameterConsts.MaxColumnCount)
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterColumnInvalid)
                .WithData("Column", result[FirmParameterConsts.MaxColumnCount].Label);
        }
        return result;
    }

    /// <summary>Parametre koduyla aynı kural: küçük ASCII harfle başlar, harf/rakam/alt çizgi.</summary>
    private static bool IsValidKey(string key)
        => key.Length is > 0 and <= FirmParameterConsts.MaxColumnKeyLength
           && key[0] is >= 'a' and <= 'z'
           && key.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');
}
