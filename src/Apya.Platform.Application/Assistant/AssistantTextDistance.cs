using System;

namespace Apya.Platform.Assistant;

/// <summary>
/// Yazım hatası ölçüsü: eksik, fazla, yanlış harf ve yan yana iki harfin yer değiştirmesi birer hata sayılır.
/// </summary>
public static class AssistantTextDistance
{
    /// <summary>İki kelimenin tamamı arasındaki hata sayısı.</summary>
    public static int Full(string a, string b) => Table(a, b)[a.Length, b.Length];

    /// <summary>Kökün, kelimenin EN İYİ ön ekine uzaklığı: kelimenin sonundaki ekler hata sayılmaz.</summary>
    public static int ToBestPrefix(string root, string word)
    {
        var table = Table(root, word);
        var best = int.MaxValue;
        for (var j = 0; j <= word.Length; j++)
        {
            best = Math.Min(best, table[root.Length, j]);
        }

        return best;
    }

    private static int[,] Table(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) { d[i, 0] = i; }
        for (var j = 0; j <= b.Length; j++) { d[0, j] = j; }

        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var replace = d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), replace);
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }
        }

        return d;
    }
}
