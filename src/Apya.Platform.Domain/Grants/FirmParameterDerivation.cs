using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Apya.Platform.Grants;

public enum FirmParameterDerivationKind
{
    /// <summary>Sütunu verilen değerlerden biri olan satır sayısı.</summary>
    CountMatching = 1,

    /// <summary>Sayısal sütunun en büyüğü; hiç değer yoksa bilinmiyor.</summary>
    Max = 2,

    /// <summary>Sayısal sütunun ortalaması; hiç değer yoksa bilinmiyor.</summary>
    Average = 3
}

/// <summary>
/// Kayıt listesinden hesaplanan sayısal sinyal: "yurt dışı ortak sayısı", "en büyük proje bütçesi".
/// Hesaplanan değer sıradan bir parametre değeri olarak yazılır (kaynak: Hesaplama); eşleştirme
/// motoru ve programın "en az / en fazla" ölçütü onu başka hiçbir değişiklik olmadan okur.
///
/// <para>Bildirimseldir: sütun anahtarı ve seçenek adları katalog testinde kaynak listenin
/// sütunlarıyla karşılaştırılır — yazım hatası sessizce hep 0 saydırırdı.</para>
/// </summary>
public sealed record FirmParameterDerivation(
    Guid DefinitionId,
    Guid SourceId,
    string Column,
    FirmParameterDerivationKind Kind,
    IReadOnlyList<string>? Matches = null)
{
    /// <summary>
    /// Satırlardan değeri hesaplar. Liste doluysa sayım 0 olabilir (bilinen sıfır); en büyük ve
    /// ortalama için hiç sayı yoksa null (bilinmiyor) döner.
    /// </summary>
    public decimal? Compute(IReadOnlyList<IReadOnlyDictionary<string, string?>> rows)
    {
        switch (Kind)
        {
            case FirmParameterDerivationKind.CountMatching:
                return rows.Count(r => r.TryGetValue(Column, out var cell) && cell != null
                                       && (Matches ?? Array.Empty<string>()).Contains(cell, StringComparer.Ordinal));
            case FirmParameterDerivationKind.Max:
            case FirmParameterDerivationKind.Average:
                var numbers = rows
                    .Select(r => r.TryGetValue(Column, out var cell) ? cell : null)
                    .Where(c => c != null)
                    .Select(c => decimal.Parse(c!, NumberStyles.Number, CultureInfo.InvariantCulture))
                    .ToList();
                if (numbers.Count == 0)
                {
                    return null;
                }
                // Değer kolonu iki ondalık tutar; ortalama oraya sığacak biçimde yuvarlanır.
                return Kind == FirmParameterDerivationKind.Max ? numbers.Max() : Math.Round(numbers.Average(), 2);
            default:
                throw new ArgumentOutOfRangeException(nameof(Kind), Kind, null);
        }
    }
}
