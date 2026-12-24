namespace Apya.Platform.Grants;

public enum GrantContractStatus
{
    Taslak = 0,

    /// <summary>Plan onaylandı ve proje kuruldu; kayıt artık değişmez.</summary>
    Onaylandi = 1
}

public enum GrantContractFileKind
{
    /// <summary>İmzalı sözleşme; onay için en az biri gerekir.</summary>
    Sozlesme = 0,
    ButceEki = 1,
    IsPlani = 2,
    Diger = 3
}

/// <summary>Dosyanın yapay zekâyla okunma durumu. Okuma isteğe bağlıdır.</summary>
public enum GrantContractFileReadStatus
{
    Istenmedi = 0,
    Okunuyor = 1,
    Okundu = 2,

    /// <summary>Metin katmanı yok (taranmış belge) ya da dosya açılamadı.</summary>
    Okunamadi = 3,

    /// <summary>Yapay zekâ hatası; yeniden denenebilir.</summary>
    Hata = 4
}

/// <summary>Belgeden okunan önerinin ayrı ayrı onaylanan bölümleri. Görevler bütçe kalemlerinden sonra onaylanır.</summary>
public enum GrantContractProposalSection
{
    Bilgiler = 0,
    Butce = 1,
    Gorevler = 2
}
