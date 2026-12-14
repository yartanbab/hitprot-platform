namespace Apya.Platform.Grants;

/// <summary>Programın kurumdan alınan dosyası ne işe yarar.</summary>
public enum GrantProgramFileKind
{
    Rehber = 0,
    BasvuruSablonu = 1,
    ButceSablonu = 2,
    Sozlesme = 3,
    RaporSablonu = 4,
    Diger = 5
}

public static class GrantProgramFileConsts
{
    public const int MaxNameLength = 128;
    public const int MaxStoredFileNameLength = 64;
    public const int MaxOriginalFileNameLength = 256;
    public const int MaxSourceUrlLength = 512;

    /// <summary>SHA-256, onaltılık.</summary>
    public const int ContentHashLength = 64;
}
