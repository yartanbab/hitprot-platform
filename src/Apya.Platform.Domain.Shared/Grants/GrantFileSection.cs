namespace Apya.Platform.Grants;

/// <summary>
/// Hibe dosyasının sekme ve bölümleri. Beş sekme vardır; <see cref="FikirVeGorusme"/>,
/// <see cref="BasvuruKaydi"/> ve <see cref="Karar"/> "Başvuru ve karar" sekmesinin bölümleridir.
/// Hepsi her zaman görünür ve okunur; kademeli açılan yalnız MÜDAHALEDİR.
/// </summary>
public enum GrantFileSection
{
    Ozet = 0,
    FikirVeGorusme = 1,
    BasvuruKaydi = 2,
    Karar = 3,
    Belgeler = 4,
    ProjePlani = 5,
    Raporlar = 6
}

/// <summary>Bir bölümde müdahaleyi açan olay; etkin olmayan bölüm bunu kullanıcıya söyler.</summary>
public enum GrantFileUnlockEvent
{
    /// <summary>Danışan ilgisini iletti.</summary>
    IlgiIletildi = 0,

    /// <summary>Danışman başvuru sürecini açtı.</summary>
    SurecAcildi = 1,

    /// <summary>Kabul (tam ya da kısmi) kararı kaydedildi.</summary>
    KabulKarari = 2,

    /// <summary>Başvuru projeye bağlandı.</summary>
    ProjeBasladi = 3
}
