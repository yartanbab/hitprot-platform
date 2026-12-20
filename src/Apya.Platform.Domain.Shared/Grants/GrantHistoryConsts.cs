namespace Apya.Platform.Grants;

public static class GrantHistoryConsts
{
    public const int MaxFunderLength = 256;
    public const int MaxNameLength = 400;
    public const int SourceKeyLength = 64;
    public const int MaxPartnershipNoteLength = 1000;
    public const int MaxPeriodLabelLength = 160;
    public const int MaxUrlLength = 1024;
    public const int MaxFileNameLength = 256;
    public const int MaxDismissedFieldsLength = 64;

    /// <summary>Bundan az kazananda oran firmaya gösterilmez: birkaç kayıt yüzdeyi yanıltıcı yapar.</summary>
    public const int MinWinnersToShow = 20;
}
