namespace Apya.Platform.Grants;

public static class GrantLearningConsts
{
    /// <summary>Profil fotoğrafının içerik özeti: SHA-256, küçük harf onaltılık.</summary>
    public const int ContentHashLength = 64;

    /// <summary>
    /// Profil fotoğrafı biçiminin sürümü. Alan eklenir ya da anlamı değişirse artırılır; eski
    /// fotoğraflar kendi sürümüyle okunur.
    /// </summary>
    public const int SnapshotSchemaVersion = 1;
}
