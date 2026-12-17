using System.Linq;

namespace Apya.Platform.Tenants;

/// <summary>
/// Vergi kimlik numarası (10 hane) ve T.C. kimlik numarası (11 hane) sağlama kuralı. Numaranın gerçekten
/// verilmiş olduğunu söylemez, yalnız yazım hatasını yakalar.
/// </summary>
public static class TaxIdentityNumber
{
    /// <summary>Boşluklar sayılmaz. 10 ya da 11 rakamdan oluşmayan değer geçersizdir.</summary>
    public static bool IsValid(string? value)
    {
        var text = new string((value ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (!text.All(char.IsAsciiDigit))
        {
            return false;
        }

        var digits = text.Select(c => c - '0').ToArray();
        return digits.Length switch
        {
            10 => IsValidVkn(digits),
            11 => IsValidTckn(digits),
            _ => false
        };
    }

    private static bool IsValidVkn(int[] d)
    {
        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            var shifted = (d[i] + 9 - i) % 10;
            sum += shifted == 9 ? 9 : shifted * (1 << (9 - i)) % 9;
        }

        return d[9] == (10 - sum % 10) % 10;
    }

    private static bool IsValidTckn(int[] d)
    {
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        return d[0] != 0 && d[9] == tenth && d[10] == d.Take(10).Sum() % 10;
    }
}
