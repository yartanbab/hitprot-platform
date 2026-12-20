using System;
using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>Künyedeki boş alan için geçmiş veriden öneri. <see cref="Mask"/> yalnız tür alanlarında doludur.</summary>
public record GrantHistorySuggestion(GrantHistoryField Field, decimal? Number = null, string? Currency = null, int Mask = 0);

/// <summary>
/// Künyenin BOŞ alanlarına öneri üretir ve onaylananı yazar. Dolu alana dokunmaz; kapanmış programın kuralını ve
/// kabul listelerinden gözlenen tutarı (program limiti değildir) önermez.
/// </summary>
public static class GrantHistorySuggestions
{
    private static readonly Dictionary<GrantHistoryApplicantType, OrganizationType> Platform = new()
    {
        [GrantHistoryApplicantType.Dernek] = OrganizationType.Dernek,
        [GrantHistoryApplicantType.Vakif] = OrganizationType.Vakif,
        [GrantHistoryApplicantType.Federasyon] = OrganizationType.Federasyon,
        [GrantHistoryApplicantType.SporKulubu] = OrganizationType.Kulup,
        [GrantHistoryApplicantType.Kooperatif] = OrganizationType.Kooperatif,
        [GrantHistoryApplicantType.Kobi] = OrganizationType.Sirket,
        [GrantHistoryApplicantType.SirketBelirsiz] = OrganizationType.Sirket,
        [GrantHistoryApplicantType.BuyukSirket] = OrganizationType.Sirket
    };

    private static readonly Dictionary<GrantHistoryApplicantType, ExternalApplicantType> External = new()
    {
        [GrantHistoryApplicantType.DevletUniversitesi] = ExternalApplicantType.Universite,
        [GrantHistoryApplicantType.VakifUniversitesi] = ExternalApplicantType.Universite,
        [GrantHistoryApplicantType.UniversiteBelirsiz] = ExternalApplicantType.Universite,
        [GrantHistoryApplicantType.KamuKurumu] = ExternalApplicantType.KamuKurumu,
        [GrantHistoryApplicantType.Belediye] = ExternalApplicantType.Belediye,
        [GrantHistoryApplicantType.MeslekOdasi] = ExternalApplicantType.OdaBorsa,
        [GrantHistoryApplicantType.Sendika] = ExternalApplicantType.Sendika,
        [GrantHistoryApplicantType.ArastirmaKurumu] = ExternalApplicantType.ArastirmaMerkezi,
        [GrantHistoryApplicantType.Okul] = ExternalApplicantType.Okul,
        [GrantHistoryApplicantType.GercekKisi] = ExternalApplicantType.GercekKisi
    };

    private static readonly int AllPlatformTypes = Enum.GetValues<OrganizationType>().Sum(t => t.ToMaskBit());

    public static List<GrantHistorySuggestion> Find(Grant grant, GrantHistoryProgram source)
    {
        var result = new List<GrantHistorySuggestion>();
        if (!source.IsActive || !source.IsCurrent) { return result; }

        // Künyede tutar varken yalnız aynı para birimindeki eksik uç önerilir.
        var hasMin = grant.MinAmount > 0;
        var hasMax = grant.MaxAmount > 0;
        if (source.Currency != null && !source.AmountsObserved && ((!hasMin && !hasMax) || source.Currency == grant.Currency))
        {
            if (!hasMin && source.MinAmount is { } min && (!hasMax || min <= grant.MaxAmount))
            {
                result.Add(new(GrantHistoryField.MinAmount, min, source.Currency));
            }
            if (!hasMax && source.MaxAmount is { } max && (!hasMin || max >= grant.MinAmount))
            {
                result.Add(new(GrantHistoryField.MaxAmount, max, source.Currency));
            }
        }
        // "Duyuruda belirtilmemiş" bilinçli cevaptır, boş sayılmaz.
        if (grant.SupportRatePercent == null && !grant.SupportRateUnspecified && source.CofinancingPercent is { } share)
        {
            result.Add(new(GrantHistoryField.SupportRate, 100 - share));
        }
        if (grant.ProjectDurationMonths == null && !grant.ProjectDurationUnspecified && source.DurationMonths is { } months)
        {
            result.Add(new(GrantHistoryField.ProjectDuration, months));
        }
        if (!grant.RequiresConsortium && source.RequiresPartnership == true)
        {
            result.Add(new(GrantHistoryField.Consortium));
        }

        // Bütün türlere açıksa kısıt yoktur; platform türlerinin hiçbirine açık değilse karar formda verilir.
        var platform = MaskOf(source, Platform, t => t.ToMaskBit());
        if (grant.EligibleApplicantTypes == 0 && !grant.ClosedToPlatformApplicants && platform != 0 && platform != AllPlatformTypes)
        {
            result.Add(new(GrantHistoryField.ApplicantTypes, Mask: platform));
        }
        var external = MaskOf(source, External, t => t.ToMaskBit());
        if (grant.ExternalApplicantTypes == 0 && external != 0)
        {
            result.Add(new(GrantHistoryField.ExternalApplicantTypes, Mask: external));
        }
        return result;
    }

    public static void Apply(Grant grant, GrantHistorySuggestion suggestion)
    {
        switch (suggestion.Field)
        {
            case GrantHistoryField.MinAmount:
                grant.MinAmount = suggestion.Number;
                grant.Currency = suggestion.Currency!;
                break;
            case GrantHistoryField.MaxAmount:
                grant.MaxAmount = suggestion.Number;
                grant.Currency = suggestion.Currency!;
                break;
            case GrantHistoryField.SupportRate:
                grant.SupportRatePercent = (int)suggestion.Number!;
                break;
            case GrantHistoryField.ProjectDuration:
                grant.ProjectDurationMonths = (int)suggestion.Number!;
                break;
            case GrantHistoryField.Consortium:
                grant.RequiresConsortium = true;
                break;
            case GrantHistoryField.ApplicantTypes:
                grant.EligibleApplicantTypes = suggestion.Mask;
                break;
            case GrantHistoryField.ExternalApplicantTypes:
                grant.ExternalApplicantTypes = suggestion.Mask;
                break;
        }
    }

    private static int MaskOf<T>(GrantHistoryProgram source, Dictionary<GrantHistoryApplicantType, T> map, Func<T, int> bit) => map
        .Where(m => (source.EligibleTypes & m.Key.ToMaskBit()) != 0).Aggregate(0, (mask, m) => mask | bit(m.Value));
}
