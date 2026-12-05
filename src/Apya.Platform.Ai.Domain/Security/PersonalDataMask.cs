using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace Apya.Platform.Ai.Security;

/// <summary>
/// Yapay zekâ sağlayıcısına giden metindeki kişisel veriyi yer tutucuya çevirir, dönen yanıtta
/// geri koyar (12-04 kararı, Faz 5). Sağlayıcı yalnız <c>[E-POSTA-1]</c>, <c>[TELEFON-1]</c>,
/// <c>[TCKN-1]</c>, <c>[IBAN-1]</c> görür; kullanıcı kendi verisini yanıtta eksiksiz görür.
///
/// <para>Tek çağrıya özeldir: sistem istemi ve kullanıcı mesajı aynı örnekten geçer, böylece aynı
/// adres iki yerde aynı yer tutucuyu alır. Saf ve durumsuzdur (örnek dışında); veritabanına bakmaz.</para>
///
/// <para>Yanlış pozitif dengesi: TCKN yalnız sağlama basamakları tutuyorsa, telefon yalnız başında
/// 0 / +90 varsa ya da cep numarası ayraçlı yazılmışsa maskelenir — bütçe tutarı gibi düz sayılar
/// modele olduğu gibi gider. IBAN yalnız TR biçimindedir.</para>
/// </summary>
public sealed class PersonalDataMask
{
    private const RegexOptions Options = RegexOptions.CultureInvariant | RegexOptions.Compiled;

    private static readonly Regex Iban = new(
        @"(?<![A-Za-z0-9])TR\d{2}(?:\s?\d{4}){5}\s?\d{2}(?!\d)", Options | RegexOptions.IgnoreCase);

    private static readonly Regex Email = new(
        @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", Options);

    private static readonly Regex Tckn = new(@"(?<!\d)[1-9]\d{10}(?!\d)", Options);

    private static readonly Regex Phone = new(
        @"(?<![\d+])(?:(?:\+90|0)[\s.-]?\(?[2-5]\d{2}\)?[\s.-]?\d{3}[\s.-]?\d{2}[\s.-]?\d{2}|\(?5\d{2}\)?[\s.-]\d{3}[\s.-]\d{2}[\s.-]\d{2})(?!\d)",
        Options);

    private readonly Dictionary<string, string> _placeholderByOriginal = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _originalByPlaceholder = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _counters = new(StringComparer.Ordinal);

    /// <summary>Bu örnekte yer tutucuya çevrilen farklı değer sayısı.</summary>
    public int Count => _originalByPlaceholder.Count;

    public string Apply(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        // Sıra önemli: IBAN rakamları TCKN/telefon sanılmasın diye önce, e-postadaki rakamlar
        // telefona benzemesin diye e-posta TCKN'den önce.
        var result = Iban.Replace(text, m => Placeholder("IBAN", m.Value));
        result = Email.Replace(result, m => Placeholder("E-POSTA", m.Value));
        result = Tckn.Replace(result, m => IsValidTckn(m.Value) ? Placeholder("TCKN", m.Value) : m.Value);
        result = Phone.Replace(result, m => Placeholder("TELEFON", m.Value));
        return result;
    }

    /// <summary>Yanıttaki yer tutucuları özgün değerlerle değiştirir.</summary>
    public string Restore(string? text)
    {
        if (string.IsNullOrEmpty(text) || Count == 0)
        {
            return text ?? string.Empty;
        }

        // Köşeli ayraç sayesinde "[TCKN-1]" "[TCKN-12]"nin öneki değildir; sıra fark etmez.
        return _originalByPlaceholder.Aggregate(text, (current, pair) => current.Replace(pair.Key, pair.Value));
    }

    private string Placeholder(string kind, string original)
    {
        if (_placeholderByOriginal.TryGetValue(original, out var existing))
        {
            return existing;
        }

        _counters[kind] = _counters.GetValueOrDefault(kind) + 1;
        var placeholder = $"[{kind}-{_counters[kind]}]";
        _placeholderByOriginal[original] = placeholder;
        _originalByPlaceholder[placeholder] = original;
        return placeholder;
    }

    /// <summary>T.C. kimlik numarası sağlama kuralı: 10. ve 11. basamaklar ilk basamaklardan türetilir.</summary>
    public static bool IsValidTckn(string value)
    {
        if (value.Length != 11 || value[0] == '0' || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        var d = value.Select(c => c - '0').ToArray();
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        var tenth = ((odd * 7 - even) % 10 + 10) % 10;
        return d[9] == tenth && d[10] == d.Take(10).Sum() % 10;
    }

    // --- Muafiyet kapsamı ---

    private static readonly AsyncLocal<int> SuppressionDepth = new();

    /// <summary>
    /// Kapsam boyunca yapılan yapay zekâ çağrıları maskelenmez. Yalnız işi kişisel veriyi OKUMAK olan
    /// akışlar içindir ("Belgeden doldur": belgedeki telefonu, IBAN'ı kurum verisine çıkarmak ister).
    /// Rıza kapısını AŞMAZ.
    /// </summary>
    public static IDisposable Suppress()
    {
        SuppressionDepth.Value++;
        return new SuppressionHandle();
    }

    public static bool IsSuppressed => SuppressionDepth.Value > 0;

    private sealed class SuppressionHandle : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            SuppressionDepth.Value--;
        }
    }
}
