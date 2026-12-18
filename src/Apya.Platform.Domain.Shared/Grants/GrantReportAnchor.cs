namespace Apya.Platform.Grants;

/// <summary>Rapor kuralının saydığı tarih. Tarihin kendisi hibe dosyasında, onaylı proje planından gelir.</summary>
public enum GrantReportAnchor
{
    ProjeBaslangici = 0,
    ProjeBitisi = 1
}

public static class GrantReportRuleConsts
{
    public const int MaxNameLength = 96;
    public const int MaxOffsetMonths = 120;
    public const int MaxOffsetDays = 365;
    public const int MaxRepeatMonths = 24;
}
