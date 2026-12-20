namespace Apya.Platform.Grants;

/// <summary>Program geçmişinden doldurulması önerilebilen künye alanları. Uygulayan her zaman kullanıcıdır.</summary>
public enum GrantHistoryField
{
    MinAmount = 0,
    MaxAmount = 1,
    SupportRate = 2,
    ProjectDuration = 3,
    Consortium = 4,
    ApplicantTypes = 5,
    ExternalApplicantTypes = 6
}
