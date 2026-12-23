namespace Apya.Platform.Grants;

public static class GrantContractConsts
{
    public const int MaxContractNoLength = 64;
    public const int MaxFileNameLength = 256;
    public const int MaxUserNameLength = 96;
    public const int MaxDifferenceReasonLength = 512;
    public const int MaxReadErrorLength = 512;

    /// <summary>Taslaktaki satır anahtarı; görev, kalemine ve iş adımına bununla bağlanır.</summary>
    public const int MaxKeyLength = 64;
    public const int MaxTaskTitleLength = 256;
    public const int MaxProjectNameLength = 128;

    /// <summary>Belgeden okunan satırın alıntısı.</summary>
    public const int MaxExcerptLength = 500;

    /// <summary>Sözleşme · Bütçe kalemleri · İş adımları ve görevler · Onay.</summary>
    public const int StepCount = 4;

    /// <summary>Bu kadar dakikadır süren okuma yarıda kalmış sayılır ve yeniden istenebilir.</summary>
    public const int ReadTimeoutMinutes = 10;

    public const int MaxBudgetLines = 300;
    public const int MaxWorkSteps = 100;
    public const int MaxTasks = 500;
}
