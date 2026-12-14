using System.Globalization;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>Kurum adının eşitlik anahtarı: "Erasmus+ (Ulusal Ajans)" ile "erasmus+  ulusal ajans" aynı kurumdur.</summary>
public static class GrantIssuerName
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Normalize(string? name)
    {
        var letters = (name ?? string.Empty).Select(c => c is '.' or ',' or '-' or '(' or ')' ? ' ' : c).ToArray();
        return string.Join(' ', new string(letters)
                .Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries))
            .ToUpper(Turkish)
            // "ADRESLI" ile "Adresli" aynı ad: kaynaklar büyük harfe çevirirken noktayı düşürür.
            .Replace('İ', 'I');
    }
}
