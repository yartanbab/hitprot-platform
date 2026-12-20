namespace Apya.Platform.Grants;

/// <summary>Program geçmişindeki dağılımın dayanağı (veri setindeki A–D harfi).</summary>
public enum GrantHistoryEvidence
{
    /// <summary>A · Yayımlanmış tam kazanan listesi.</summary>
    TamListe = 0,

    /// <summary>B · Resmî istatistik ya da örneklem.</summary>
    Istatistik = 1,

    /// <summary>C · Yalnız başvuru kuralı biliniyor, kazanan verisi yok.</summary>
    YalnizKural = 2,

    /// <summary>D · Bilgi sınırlı.</summary>
    Sinirli = 3
}
