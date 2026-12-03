namespace Apya.Platform.Grants;

/// <summary>Hibe kaynağının kurum türü. 0 = henüz sınıflanmamış.</summary>
public enum GrantSourceKind
{
    Diger = 0,
    Kamu = 1,
    KalkinmaAjansi = 2,
    AvrupaBirligi = 3,
    UluslararasiKurulus = 4,
    Vakif = 5,
    Ozel = 6,
    Buyukelcilik = 7
}

/// <summary>
/// Kaynağın güvenilirliği. Varsayılan (0) en temkinli değerdir: sınıflanmamış kaynak resmî sayılmaz.
/// </summary>
public enum GrantSourceReliability
{
    Ikincil = 0,
    YariResmi = 1,
    Resmi = 2
}

/// <summary>Kaynağın günlük işte hangi sıklıkla taranacağı.</summary>
public enum GrantSourceFrequency
{
    Gunluk = 0,
    Haftalik = 1,
    Aylik = 2
}
