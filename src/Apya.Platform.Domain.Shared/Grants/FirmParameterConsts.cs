namespace Apya.Platform.Grants;

public static class FirmParameterConsts
{
    public const int MaxCodeLength = 64;
    public const int MaxNameLength = 128;
    public const int MaxDescriptionLength = 512;

    /// <summary>"Ne yazmalısınız?" kartı: kapsam, birim, neyin sayılıp sayılmadığı.</summary>
    public const int MaxGuidanceLength = 1000;

    /// <summary>"Örnek göster" ile açılan iyi örnek.</summary>
    public const int MaxExampleLength = 1000;

    /// <summary>Kutu içi örnek (placeholder); yazmaya başlayınca kaybolur, kaydedilmez.</summary>
    public const int MaxPlaceholderLength = 200;

    public const int MaxOptionsJsonLength = 2000;

    /// <summary>Text tipinin varsayılan üst sınırı.</summary>
    public const int MaxTextLength = 256;

    /// <summary>LongText tipinin üst sınırı; değer kolonunun da sınırıdır.</summary>
    public const int MaxLongTextLength = 4000;

    public const int MaxSourceExcerptLength = 512;

    /// <summary>Belgeden okunan değerde "yüksek güven" eşiği (hibe metni çıkarımıyla aynı: %80).</summary>
    public const int HighConfidenceThreshold = 80;
}
