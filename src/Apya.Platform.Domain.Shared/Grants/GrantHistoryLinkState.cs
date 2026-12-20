namespace Apya.Platform.Grants;

/// <summary>Katalog programının geçmiş verisiyle eşleme durumu.</summary>
public enum GrantHistoryLinkState
{
    /// <summary>Henüz bakılmadı.</summary>
    Bekliyor = 0,
    Eslendi = 1,

    /// <summary>Bakıldı, veri setinde yok.</summary>
    KarsiligiYok = 2,

    /// <summary>Eşlendiği program son veri setinde bulunmuyor; yeniden bakılmalı.</summary>
    KaynakCikti = 3
}
