using System.Collections.Generic;

namespace Apya.Platform.Grants;

/// <summary>
/// Programın yayınlanabilmesi için dolu olması gereken alanlar. Parametre formundaki yayın düğmesi
/// de kaynak tarayıcısının otomatik yayın kapısı da bu TEK kuralı kullanır.
/// </summary>
public static class GrantPublishRequirements
{
    public const string FieldIssuer = "Issuer";
    public const string FieldSupportRate = "SupportRatePercent";
    public const string FieldProjectDuration = "ProjectDurationMonths";
    public const string FieldCriteriaTags = "CriteriaTags";

    public static List<string> FindMissing(Grant grant, int criteriaTagCount)
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(grant.Issuer))
        {
            missing.Add(FieldIssuer);
        }
        // "Duyuruda belirtilmemiş" işareti boş değeri bilinçli bir cevaba çevirir.
        if (!grant.SupportRatePercent.HasValue && !grant.SupportRateUnspecified)
        {
            missing.Add(FieldSupportRate);
        }
        if (!grant.ProjectDurationMonths.HasValue && !grant.ProjectDurationUnspecified)
        {
            missing.Add(FieldProjectDuration);
        }
        // Hedefleme etiketi olmayan program hiçbir firmayla eşleşmez (GrantMatchManager.Score
        // etiketsiz programa 0 verir) — yayınlanması anlamsız olurdu.
        if (criteriaTagCount == 0)
        {
            missing.Add(FieldCriteriaTags);
        }
        return missing;
    }
}
