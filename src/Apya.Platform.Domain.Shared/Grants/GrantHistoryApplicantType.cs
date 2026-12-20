namespace Apya.Platform.Grants;

/// <summary>
/// Program geçmişindeki kazananın tüzel kişilik türü (veri setinin sözlüğü). Kurum profilindeki
/// <see cref="OrganizationType"/>'tan ince ayrımlıdır: üniversite, belediye gibi platform dışı türleri de taşır.
/// Uygunluk listesi bit maskesi olarak saklanır; değerler DEĞİŞTİRİLMEZ, yeni tür sona eklenir.
/// </summary>
public enum GrantHistoryApplicantType
{
    Dernek = 0,
    Vakif = 1,
    Federasyon = 2,
    SporKulubu = 3,
    GenclikGrubu = 4,
    TuzelKisiliksizGrup = 5,
    StkBelirsiz = 6,
    DevletUniversitesi = 7,
    VakifUniversitesi = 8,
    UniversiteBelirsiz = 9,
    Okul = 10,
    OzelOgretim = 11,
    Belediye = 12,
    BelediyeSirketi = 13,
    KamuKurumu = 14,
    MeslekOdasi = 15,
    Sendika = 16,
    Kooperatif = 17,
    SosyalGirisim = 18,
    Kobi = 19,
    SirketBelirsiz = 20,
    BuyukSirket = 21,
    ArastirmaKurumu = 22,
    Osb = 23,
    GercekKisi = 24,
    UluslararasiKurulus = 25,
    Diger = 26
}

public static class GrantHistoryApplicantTypeExtensions
{
    public static int ToMaskBit(this GrantHistoryApplicantType type) => 1 << (int)type;
}
