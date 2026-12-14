namespace Apya.Platform.Grants;

/// <summary>Hibe veren kurumun türü.</summary>
public enum GrantIssuerKind
{
    Kamu = 0,
    AvrupaBirligi = 1,
    KalkinmaAjansi = 2,
    Vakif = 3,
    UluslararasiKurulus = 4,
    OzelSektor = 5,
    Diger = 6
}

/// <summary>Kurum kaydı nasıl doğdu.</summary>
public enum GrantIssuerOrigin
{
    Elle = 0,

    /// <summary>Kaynak taramasında ilk kez görüldü; merkez onaylayana kadar "onay bekliyor" görünür.</summary>
    Tarama = 1
}

/// <summary>Kurumun ya da programın bir adresinin ne işe yaradığı.</summary>
public enum GrantSystemPurpose
{
    Duyuru = 0,
    Basvuru = 1,
    Yurutme = 2,
    Raporlama = 3,
    Diger = 4
}
