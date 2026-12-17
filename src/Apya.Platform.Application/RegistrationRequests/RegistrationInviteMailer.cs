using System;
using System.Net;
using System.Threading.Tasks;
using Apya.Platform.Localization;
using Apya.Platform.Tenants;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Emailing;
using Volo.Abp.Localization;

namespace Apya.Platform.RegistrationRequests;

/// <summary>
/// Davet bağlantısını adaya e-postayla iletir.
///
/// <para>🔑 <b>Gönderim ZORUNLU DEĞİLDİR.</b> Gönderilemezse metot <c>false</c> döner ve
/// host bağlantıyı ekrandan kopyalayıp kendisi iletir. Akışın
/// e-postaya bağlanması, posta ayarı gelene kadar hesap açılışını tamamen durdururdu.</para>
///
/// <para>🔴 Hata da YUTULUR: davet zaten üretilmiştir ve ham jeton host'un ekranında
/// duruyordur. Gönderim hatasında istisna fırlatmak, host'a "davet üretilemedi" dedirtir
/// ve elindeki geçerli bağlantıyı çöpe attırır.</para>
/// </summary>
public class RegistrationInviteMailer : ITransientDependency
{
    private readonly IEmailSender _emailSender;
    private readonly ILogger<RegistrationInviteMailer> _logger;
    private readonly IStringLocalizer<PlatformResource> _l;

    public RegistrationInviteMailer(
        IEmailSender emailSender,
        ILogger<RegistrationInviteMailer> logger,
        IStringLocalizer<PlatformResource> localizer)
    {
        _emailSender = emailSender;
        _logger = logger;
        _l = localizer;
    }

    /// <summary>
    /// Postayı gönderir. <c>true</c> = gönderildi; <c>false</c> = SMTP yapılandırılmamış
    /// ya da gönderim düştü — her iki durumda da host bağlantıyı elle iletmeli.
    /// </summary>
    public async Task<bool> TrySendAsync(RegistrationRequest request, string protocolUrl)
    {
        // 🔴 "SMTP yapılandırılmış mı" diye ÖNDEN bakmıyoruz. ABP'nin Smtp.Host ayarının
        // VARSAYILANI vardır (127.0.0.1), yani boşluk kontrolü hiçbir zaman false dönmez ve
        // sahte bir güven verir (ölçüldü: test ortamında da "yapılandırılmış" görünüyordu).
        // Tek dürüst kontrol göndermeyi denemektir: SMTP yoksa bağlantı reddedilir, aşağıdaki
        // yakalama devreye girer ve host "siz iletin" uyarısını görür.
        try
        {
            string subject, body;
            // Posta adaya gider: dil, gönderen host'un arayüz dili değil Türkçe.
            using (CultureHelper.Use("tr"))
            {
                subject = _l["RegistrationRequest:InviteMail:Subject"];
                body = BuildBody(request, protocolUrl);
            }

            await _emailSender.SendAsync(request.Email, subject, body);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Davet e-postası gönderilemedi ({Email}); bağlantı ekranda duruyor.", request.Email);

            return false;
        }
    }

    /// <summary>
    /// 🔐 Adaydan gelen değerler (unvan, ad) HTML olarak kaçırılır: e-posta gövdesi HTML
    /// gönderiliyor ve bu metinler formdan geliyor.
    /// </summary>
    private string BuildBody(RegistrationRequest request, string protocolUrl)
    {
        var company = WebUtility.HtmlEncode(request.CompanyName);
        var name = WebUtility.HtmlEncode(request.FullName);
        var plan = WebUtility.HtmlEncode(SalesPlanCatalog.DisplayName(request.EffectivePlan));

        // Bağlantı jetonu taşıyor: kaçırma URL'yi bozmasın diye öznitelik içine
        // HtmlEncode ile konuyor (jeton base64url — & veya < içermez, yine de kural aynı).
        var url = WebUtility.HtmlEncode(protocolUrl);

        var expiry = request.InviteExpiresAt.HasValue
            ? $"<p>{_l["RegistrationRequest:InviteMail:ExpiresAt", $"<strong>{request.InviteExpiresAt.Value:dd.MM.yyyy}</strong>"]}</p>"
            : string.Empty;

        return $"""
            <p>{_l["RegistrationRequest:InviteMail:Greeting", name]}</p>
            <p>{_l["RegistrationRequest:InviteMail:Approved", $"<strong>{company}</strong>"]}</p>
            <p>{_l["RegistrationRequest:InviteMail:Plan", $"<strong>{plan}</strong>"]}</p>
            <p>{_l["RegistrationRequest:InviteMail:Action"]}</p>
            <p><a href="{url}">{_l["RegistrationRequest:InviteMail:Link"]}</a></p>
            {expiry}
            <p>{_l["RegistrationRequest:InviteMail:SingleUse"]}</p>
            <p>{_l["RegistrationRequest:InviteMail:Signature"]}</p>
            """;
    }
}
