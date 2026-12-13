using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace Apya.Platform.Web.Middleware;

/// <summary>
/// Salt okunur hesapta DA çalışan yazma uçları — "ücretsiz zemin" (tasarım:
/// docs/superpowers/specs/2026-11-27-ucretsiz-hesap-ve-deneme-design.md §5.3).
///
/// <para>🔴 Yeni bir firma-tarafı hibe ucu ya da kişisel tercih ucu eklenince buraya bak:
/// listede olmayan her yazma salt okunur hesapta 403 döner. <c>ReadOnlyAllowedWrites_Tests</c>
/// her girdinin gerçek bir uca karşılık geldiğini ölçer.</para>
/// </summary>
public static class ReadOnlyAllowedWrites
{
    /// <summary>
    /// <c>/api/app/grant-…</c>: hibe servislerinin tamamı. Host'a özel olanlar zaten
    /// <c>Grants.Edit/Create</c> iznine bağlı; kiracı onları çağıramaz.
    /// </summary>
    public const string GrantServicePrefix = "grant-";

    /// <summary>
    /// <c>/api/app/{servis}/…</c> — servis segmenti TAM eşleşir: "firm-data" izinli,
    /// "firm-data-extraction" (yapay zekâyla belgeden doldurma) değil.
    /// </summary>
    public static readonly IReadOnlyCollection<string> AppServices = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "notification",        // okundu, tercih, sessiz saat
        "notification-device", // anlık bildirim aboneliği
        "shell",               // sabitlemeler, pano görünümü
        "dashboard",           // Genel Bakış düzeni
        "macro-screen",        // Makro kullanım sayacı
        "assistant",           // Apya Asistan: soru sorma (kayıt değiştirmez)
        "feedback",            // geri bildirim gönderme
        "consent",             // onay kaydı
        "telemetry",           // istemci hata kaydı
        "my-company-profile",  // Kurum Profili
        "firm-data",           // Kurumsal Veriler (elle)
        "firm-profile",        // hibe eşleştirme profili
    };

    /// <summary>Okuma niteliğinde ama POST olan eylemler (K4: indirme açık kalır).</summary>
    public static readonly IReadOnlyList<string> Actions = new[]
    {
        "/api/app/document/prepare-download",
        "/api/app/delivery-package/prepare-download",
        "/api/app/delivery-package/prepare-run-download",
    };

    /// <summary>Razor sayfa kökleri ve diğer uçlar (segment önekiyle eşleşir).</summary>
    public static readonly IReadOnlyList<string> PathPrefixes = new[]
    {
        "/Account",                 // giriş, çıkış, bürünmeden dönüş
        "/api/account",             // profil ve şifre
        "/connect",                 // OpenIddict jeton uçları
        "/Grants",                  // hibe ekranları (firma tarafı)
        "/CompanyProfile",          // Kurum Profili ve Kurumsal Veriler
        "/Subscription",            // Paketim: "Ödedim" bildirimi
        "/consent/ack",
        "/release-notes/mark-seen",
        "/product-tour/mark-seen",
    };

    /// <summary>Bir önekin İÇİNDE olup ücretli kalanlar.</summary>
    public static readonly IReadOnlyList<string> ExcludedPrefixes = new[]
    {
        "/CompanyProfile/DataImport", // yapay zekâyla belgeden doldurma
    };

    public static bool IsAllowed(PathString path)
    {
        if (ExcludedPrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (path.StartsWithSegments("/api/app", StringComparison.OrdinalIgnoreCase, out var rest))
        {
            var service = FirstSegment(rest);
            return service.StartsWith(GrantServicePrefix, StringComparison.OrdinalIgnoreCase)
                   || AppServices.Contains(service)
                   || Actions.Any(a => path.StartsWithSegments(a, StringComparison.OrdinalIgnoreCase));
        }

        return PathPrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase))
               || SlowRequestLoggingMiddleware.HubPrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>"/grant-interest/express" → "grant-interest".</summary>
    private static string FirstSegment(PathString rest)
    {
        var value = (rest.Value ?? string.Empty).TrimStart('/');
        var slash = value.IndexOf('/');
        return slash < 0 ? value : value[..slash];
    }
}
