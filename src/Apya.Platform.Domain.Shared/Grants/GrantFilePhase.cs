namespace Apya.Platform.Grants;

/// <summary>
/// Hibe dosyasının kullanıcıya gösterilen altı aşaması. SAKLANMAZ: gönderim, karar, proje ve
/// rapor kayıtlarından hesaplanır. Panonun ve şablonların kullandığı
/// <see cref="GrantApplicationStage"/> ayrı durur ve değişmez.
/// </summary>
public enum GrantFilePhase
{
    Basvuru = 0,
    Degerlendirme = 1,
    Sozlesme = 2,
    Uygulama = 3,

    /// <summary>Proje bittikten sonraki nihai rapor dönemi; ara raporlar Uygulama'dadır.</summary>
    Raporlama = 4,
    Kapanis = 5
}

/// <summary>Aşamanın altında gösterilen alt durum (aşama çubuğunda ayrı nokta değildir).</summary>
public enum GrantFilePhaseDetail
{
    // Başvuru · başvuru kaydı yok, yalnız ilgi var
    IlgiIletildi = 0,
    IlgiInceleniyor = 1,
    IlgiUygunDegil = 2,
    IlgiGeriCekildi = 3,
    IlgiKacirildi = 4,

    // Başvuru · süreç açık
    Hazirlaniyor = 5,

    // Değerlendirme
    KararBekleniyor = 6,
    ItirazEdilebilir = 7,
    ItirazIncelemede = 8,
    Reddedildi = 9,

    SozlesmeBekleniyor = 10,
    Yurutuluyor = 11,
    NihaiRaporBekleniyor = 12,
    KapatilmayiBekliyor = 13,
    Kapandi = 14
}

/// <summary>
/// Hibe dosyaları listesinin süzgeci. Aşamayla birebir değildir: ilgi aşaması ayrı durur, kabulden
/// sonraki aşamalar tek grupta toplanır, iş kalmayan dosya hangi aşamada biterse bitsin Kapanan'dır.
/// </summary>
public enum GrantFileListGroup
{
    Ilgi = 0,
    Basvuru = 1,
    Degerlendirme = 2,
    Proje = 3,
    Kapanan = 4
}
