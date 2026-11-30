using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modeli verisinin dışa aktarımında anonimleştirme kuralları (kullanıcı kararı 2026-11-30):
/// kurum kimliği takma kimliğe, ciro/personel/bütçe gibi sayılar ARALIĞA çevrilir. Serbest metin
/// zaten profil fotoğrafına hiç girmez (<see cref="FirmProfileSnapshotPayload"/>).
///
/// <para>Aralık etiketleri veri sözlüğünde de aynen listelenir (<see cref="MoneyBands"/> …): modelin
/// gördüğü değer kümesi sabittir.</para>
/// </summary>
public static class GrantTrainingAnonymizer
{
    private static readonly (decimal Upper, string Label)[] Money =
    {
        (100_000m, "0-100K"), (500_000m, "100K-500K"), (1_000_000m, "500K-1M"), (5_000_000m, "1M-5M"),
        (10_000_000m, "5M-10M"), (50_000_000m, "10M-50M"), (100_000_000m, "50M-100M"), (500_000_000m, "100M-500M")
    };

    private static readonly (decimal Upper, string Label)[] Counts =
    {
        (1m, "0"), (2m, "1"), (5m, "2-4"), (10m, "5-9"), (50m, "10-49"), (250m, "50-249")
    };

    private static readonly (decimal Upper, string Label)[] Percents =
    {
        (1m, "0"), (26m, "1-25"), (51m, "26-50"), (76m, "51-75")
    };

    private static readonly (decimal Upper, string Label)[] Ages =
    {
        (1m, "0"), (3m, "1-2"), (6m, "3-5"), (11m, "6-10"), (21m, "11-20")
    };

    /// <summary>TL tutarlar. Üst sınır HARİÇ: 100.000 TL "100K-500K"dir.</summary>
    public static IReadOnlyList<string> MoneyBands { get; } = Labels(Money, "500M+");

    /// <summary>Kişi, proje, kayıt sayıları (KOBİ ölçek bantlarıyla uyumlu).</summary>
    public static IReadOnlyList<string> CountBands { get; } = Labels(Counts, "250+");

    public static IReadOnlyList<string> PercentBands { get; } = Labels(Percents, "76-100");

    /// <summary>Kuruluştan olay gününe tam yıl.</summary>
    public static IReadOnlyList<string> AgeBands { get; } = Labels(Ages, "21+");

    public static string MoneyBand(decimal value) => Band(value, Money, "500M+");
    public static string CountBand(decimal value) => Band(value, Counts, "250+");
    public static string PercentBand(decimal value) => Band(value, Percents, "76-100");
    public static string AgeBand(int years) => Band(years, Ages, "21+");

    /// <summary>
    /// Kurum takma kimliği: anahtarlı özet (HMAC-SHA256), ilk 16 onaltılık hane. Aynı anahtarla aynı kurum
    /// hep aynı takma kimliği alır; anahtar olmadan geri çevrilemez.
    /// </summary>
    public static string Pseudonym(byte[] key, Guid tenantId)
        => "org-" + Convert.ToHexString(HMACSHA256.HashData(key, tenantId.ToByteArray()))[..16].ToLowerInvariant();

    /// <summary>
    /// Profil fotoğrafının dışa aktarılacak hâli: sayılar aralığa, kuruluş tarihi olay günündeki yaşa çevrilir;
    /// seçimler ve evet/hayır olduğu gibi kalır. Kataloğu bilinmeyen parametre (silinmiş ya da yeniden
    /// adlandırılmış kod) hiç yazılmaz: tipi bilinmeyen sayı aralığa çevrilemez.
    /// </summary>
    public static JsonObject Profile(
        JsonObject snapshot,
        IReadOnlyDictionary<string, FirmParameterDataType> parameterTypes,
        DateTime eventDate)
    {
        var profile = new JsonObject
        {
            ["organizationType"] = Copy(snapshot["organizationType"]),
            ["companySize"] = Copy(snapshot["companySize"]),
            ["companyAgeYears"] = AgeOf(snapshot["foundedOn"], eventDate),
            ["staffCount"] = Banded(snapshot["staffCount"], CountBand),
            ["rdStaffCount"] = Banded(snapshot["rdStaffCount"], CountBand),
            ["annualRevenue"] = Banded(snapshot["annualRevenue"], MoneyBand),
            ["trl"] = Copy(snapshot["trl"]),
            ["hasConsortiumPartner"] = Copy(snapshot["hasConsortiumPartner"]),
            ["typicalProjectBudget"] = Banded(snapshot["typicalProjectBudget"], MoneyBand),
            ["dominantCategory"] = Copy(snapshot["dominantCategory"]),
            ["activeProjectCount"] = Banded(snapshot["activeProjectCount"], CountBand),
            ["tags"] = Copy(snapshot["tags"]) ?? new JsonObject()
        };

        var parameters = new JsonObject();
        if (snapshot["parameters"] is JsonObject source)
        {
            foreach (var (code, node) in source.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                if (node is not JsonObject cell || !parameterTypes.TryGetValue(code, out var type))
                {
                    continue;
                }
                var output = new JsonObject { ["stale"] = Copy(cell["stale"]) };
                if (cell["number"] is JsonValue number && number.TryGetValue<decimal>(out var value))
                {
                    output["band"] = type switch
                    {
                        FirmParameterDataType.Money => MoneyBand(value),
                        FirmParameterDataType.Percent => PercentBand(value),
                        _ => CountBand(value) // sayı ve kayıt listesi satır sayısı
                    };
                }
                foreach (var key in new[] { "bool", "option", "choices" })
                {
                    if (cell[key] != null)
                    {
                        output[key] = Copy(cell[key]);
                    }
                }
                parameters[code] = output;
            }
        }
        profile["parameters"] = parameters;
        return profile;
    }

    private static string Band(decimal value, (decimal Upper, string Label)[] bands, string last)
    {
        foreach (var (upper, label) in bands)
        {
            if (value < upper)
            {
                return label;
            }
        }
        return last;
    }

    private static IReadOnlyList<string> Labels((decimal Upper, string Label)[] bands, string last)
        => bands.Select(b => b.Label).Append(last).ToList();

    private static JsonNode? Copy(JsonNode? node) => node?.DeepClone();

    private static JsonNode? Banded(JsonNode? node, Func<decimal, string> band)
        => node is JsonValue value && value.TryGetValue<decimal>(out var number) ? band(number) : null;

    private static JsonNode? AgeOf(JsonNode? foundedOn, DateTime eventDate)
    {
        if (foundedOn is not JsonValue value || !value.TryGetValue<string>(out var text)
            || !DateTime.TryParseExact(text, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var founded))
        {
            return null;
        }
        var years = eventDate.Year - founded.Year;
        if (founded.Date > eventDate.Date.AddYears(-years))
        {
            years--;
        }
        return AgeBand(Math.Max(0, years));
    }
}
