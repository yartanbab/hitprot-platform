using System;
using System.Collections.Generic;
using Apya.Platform.Projects;

namespace Apya.Platform.Grants;

/// <summary>
/// Eşleştirici girdisi (genişletilebilir). Faz B1: elle profil sinyalleri.
/// Faz B2: proje sinyalleri eklendi (tipik bütçe, baskın kategori). ActiveProjectCount
/// alanı hazır ama Score() henüz kullanmıyor — kapasite yönü/formülü netleşmedi (B3/C).
/// </summary>
public sealed class FirmSignals
{
    /// <summary>
    /// Kurum türü. STK'da (şirket dışı her tür) şirkete özgü şartlar — ölçek, TRL, Ar-Ge
    /// personeli, ciro, konsorsiyum — UYGULANMAZ: profil formunda bu alanlar yoktur, sunucu da
    /// null'lar; "veri eksik" sayılsaydı kurum hiçbir zaman dolduramayacağı bir alan yüzünden
    /// kalıcı olarak "Koşullu" kalırdı. Varsayılan Sirket: türü bilinmeyen girdi eski davranışı korur.
    /// </summary>
    public OrganizationType Type { get; set; }

    /// <summary>
    /// <see cref="Type"/> gerçekten biliniyor mu? Hibe profili de kurum profilindeki türün
    /// karşılığı da yoksa false: "başvurabilecek kurum türü" kuralı Unknown döner (kurum
    /// elenmez, Koşullu olur). <see cref="Type"/>'ın Şirket varsayılanı yalnız alan grubunu
    /// seçer, tür şartında kanıt sayılmaz.
    /// </summary>
    public bool IsTypeKnown { get; set; } = true;

    public CompanySize? Size { get; set; }
    public IReadOnlyList<FirmSignalTag> Tags { get; set; } = new List<FirmSignalTag>();

    /// <summary>
    /// Tenant'ın bütçesi &gt;0 olan projelerinin ortalama TotalBudget'ı. Böyle proje yoksa kurumun
    /// APYA dışında yürüttüğü destekli projelerin ortalaması; o da yoksa null.
    /// </summary>
    public decimal? TypicalProjectBudget { get; set; }

    /// <summary>Tenant'ın projelerinde en sık görülen Category. Proje yoksa null.</summary>
    public ProjectCategory? DominantCategory { get; set; }

    /// <summary>Devam eden (EndDate boş veya bugünden ileri) proje sayısı. B3/C'de kapasite sinyali için.</summary>
    public int ActiveProjectCount { get; set; }

    // --- 1b · uygunluk kurallarının firma tarafı (FirmProfile'dan okunur) ---
    // null = veri girilmemiş → ilgili kural Unknown döner, firma elenmez.
    public DateTime? FoundedOn { get; set; }
    public int? StaffCount { get; set; }
    public int? RdStaffCount { get; set; }
    public decimal? AnnualRevenue { get; set; }
    public int? Trl { get; set; }
    public bool? HasConsortiumPartner { get; set; }

    /// <summary>
    /// Kurumun elle girdiği parametre değerleri (tanım kimliğine göre). Anahtar YOKSA bilgi
    /// bilinmiyordur; sıfır ve "hayır" kayıt olarak durur.
    /// </summary>
    public IReadOnlyDictionary<Guid, FirmSignalParameter> Parameters { get; set; }
        = new Dictionary<Guid, FirmSignalParameter>();

    /// <summary>Çoklu seçimin güncel seçimleri; değer yoksa ya da süresi dolduysa boş (tercih ölçülmez).</summary>
    public IReadOnlyList<string> CurrentChoices(Guid definitionId)
        => Parameters.TryGetValue(definitionId, out var p) && !p.IsStale ? p.Choices : Array.Empty<string>();

    /// <summary>
    /// Kurumun son <see cref="FirmSignalsBuilder.ReactionWindowDays"/> gündeki tepkileri (yeniden eskiye):
    /// ilgi/takip/başvuru ve "alan dışı" kapatma. Benzer programların skorunu oynatır.
    /// </summary>
    public IReadOnlyList<FirmReaction> Reactions { get; set; } = new List<FirmReaction>();
}

/// <param name="Liked">true: ilgi, takip ya da başvuru · false: "alan dışı" gerekçesiyle kapatma.</param>
/// <param name="Topics">Programın sektör ve tematik alan etiketleri (ham; eşleştirici katlar).</param>
public sealed record FirmReaction(bool Liked, Guid GrantId, string GrantName, IReadOnlyList<string> Topics);

/// <summary>Bir parametre değerinin eşleştiriciye taşınan hâli. Süresi dolan değer ölçülemez sayılır.</summary>
public sealed record FirmSignalParameter(
    decimal? Number,
    string? Text,
    bool? Bool,
    IReadOnlyList<string> Choices,
    bool IsStale);

public sealed record FirmSignalTag(GrantCriteriaKind Kind, string Value);
