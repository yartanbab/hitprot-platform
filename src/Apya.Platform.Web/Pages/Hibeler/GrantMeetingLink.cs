using System;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Apya.Platform.Web.Pages.Hibeler;

/// <summary>
/// APL-1169 · Randevu bağlantısının jetonu. Talep kimliği tek başına bağlantı OLAMAZ: randevu sayfası
/// anonimdir ve talebin firma/iletişim bilgisini gösterir, tercih yazdırır. Jeton sunucunun anahtar
/// halkasıyla şifreli ve imzalıdır (Data Protection), <see cref="Lifetime"/> sonunda geçersizleşir.
/// Anahtar halkası App_Data'da kalıcı (PlatformWebModule) — uygulama yeniden başlasa da bağlantı bozulmaz.
/// </summary>
internal static class GrantMeetingLink
{
    private const string Purpose = "Apya.Platform.Hibeler.Randevu.v1";

    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public static string Create(IDataProtectionProvider provider, Guid leadId) =>
        Create(provider, leadId, DateTimeOffset.UtcNow.Add(Lifetime));

    public static string Create(IDataProtectionProvider provider, Guid leadId, DateTimeOffset expiresAt) =>
        Protector(provider).Protect(leadId.ToString("N"), expiresAt);

    /// <summary>Jeton yok, bozuk, başka amaçla üretilmiş ya da süresi dolmuşsa <c>null</c>.</summary>
    public static Guid? Read(IDataProtectionProvider provider, string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) { return null; }

        try
        {
            return Guid.TryParseExact(Protector(provider).Unprotect(token, out _), "N", out var leadId) ? leadId : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider provider) =>
        provider.CreateProtector(Purpose).ToTimeLimitedDataProtector();
}
