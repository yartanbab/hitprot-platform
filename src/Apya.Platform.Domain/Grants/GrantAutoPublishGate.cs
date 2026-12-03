using System;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>
/// Kaynak tarayıcısının ürettiği taslak çağrı elle onay beklemeden yayına alınabilir mi?
/// Kapıdan geçen çağrı Açık olur ve saatlik duyuru işi (<see cref="GrantCallAnnouncer"/>) firmalara
/// bildirir; geçemeyen taslakta kalır, neden kaynak bağlantısının notuna yazılır.
///
/// <para>Kapı: resmî kaynak + duyuru kaynağın kendi sitesinde + Türkiye'den başvurulabilir + son tarih
/// ileride + yayın için zorunlu alanlar dolu ve metinden yüksek güvenle okunmuş. Bir kaynağın
/// otomatik yayınını durdurmak için güvenilirliği "Resmi"den düşürmek yeter.</para>
/// </summary>
public static class GrantAutoPublishGate
{
    /// <summary>
    /// Yeni programda metinden yüksek güvenle okunması gereken alanlar. Yeni dönemde program
    /// parametreleri host'un onayladığı hâliyle kalır; yalnız son tarih metinden gelir.
    /// </summary>
    private static readonly string[] NewGrantFields =
    {
        GrantTextExtractor.FieldName, GrantTextExtractor.FieldIssuer, GrantTextExtractor.FieldDeadline,
        GrantTextExtractor.FieldSupportRate, GrantTextExtractor.FieldDuration
    };

    private static readonly string[] NewPeriodFields = { GrantTextExtractor.FieldDeadline };

    /// <summary>Döner: null = yayınlanabilir; değilse taslakta kalma nedeni.</summary>
    public static string? Check(
        GrantSource source,
        string callUrl,
        GrantCallExtraction extraction,
        Grant grant,
        GrantCall call,
        int criteriaTagCount,
        bool isNewGrant,
        DateTime now)
    {
        if (source.Reliability != GrantSourceReliability.Resmi)
        {
            return "Kaynak resmî değil; yayın onayı bekliyor.";
        }
        if (!IsOnSourceSite(source.Url, callUrl))
        {
            return "Duyuru kaynağın kendi sitesinde değil; yayın onayı bekliyor.";
        }
        if (extraction.EligibleFromTurkey != true)
        {
            return "Türkiye'den başvurulabildiği metinde açık değil; yayın onayı bekliyor.";
        }
        if (call.Deadline is not { } deadline || deadline.Date <= now.Date)
        {
            return "Son başvuru tarihi okunamadı ya da geçmiş; yayın onayı bekliyor.";
        }

        var lowConfidence = (isNewGrant ? NewGrantFields : NewPeriodFields)
            .Where(key => !extraction.Fields.Any(f => f.FieldKey == key && f.Confidence >= GrantDraftField.HighConfidenceThreshold))
            .ToList();
        if (lowConfidence.Count > 0)
        {
            return $"Düşük güvenli ya da okunamayan alan: {string.Join(", ", lowConfidence)}; yayın onayı bekliyor.";
        }

        var missing = GrantPublishRequirements.FindMissing(grant, criteriaTagCount);
        if (missing.Count > 0)
        {
            return $"Yayın için eksik alan: {string.Join(", ", missing)}; yayın onayı bekliyor.";
        }

        return null;
    }

    /// <summary>Duyuru adresi kaynağın alan adında ya da onun alt alan adında mı (www. yok sayılır)?</summary>
    public static bool IsOnSourceSite(string? sourceUrl, string callUrl)
    {
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var source)
            || !Uri.TryCreate(callUrl, UriKind.Absolute, out var call)
            || call.Scheme is not ("http" or "https"))
        {
            return false;
        }
        var sourceHost = StripWww(source.Host);
        var callHost = StripWww(call.Host);
        return callHost == sourceHost || callHost.EndsWith("." + sourceHost, StringComparison.Ordinal);
    }

    private static string StripWww(string host)
        => host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..].ToLowerInvariant() : host.ToLowerInvariant();
}
