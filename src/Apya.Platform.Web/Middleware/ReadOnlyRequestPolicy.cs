using System;
using Microsoft.AspNetCore.Http;

namespace Apya.Platform.Web.Middleware;

public enum ReadOnlyDecision
{
    /// <summary>İstek olduğu gibi geçer.</summary>
    Pass = 0,

    /// <summary>API / AJAX yazması: 403 + ABP hata gövdesi.</summary>
    RejectApi = 1,

    /// <summary>Klasik form gönderimi: açıklama sayfasına yönlendirilir.</summary>
    RedirectForm = 2
}

/// <summary>
/// Salt okunur hesapta bir isteğe ne olacağının SAF kararı. Kiracı, bayrak ve bürünme
/// denetimi <see cref="ReadOnlyTenantMiddleware"/>'dedir; burada yalnız yöntem ve yol.
/// </summary>
public static class ReadOnlyRequestPolicy
{
    /// <summary>
    /// Klasik form gönderiminin yönlendirildiği sayfa. Oturumlu HER kullanıcıya açıktır —
    /// Paketim TenantSettings izni istediği için oraya yönlendirmek izni olmayana 403 olurdu.
    /// </summary>
    public const string ExplanationPath = "/Subscription/ReadOnly";

    public static ReadOnlyDecision Decide(string method, PathString path, bool isApiCall)
    {
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
            || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method))
        {
            return ReadOnlyDecision.Pass;
        }

        if (ReadOnlyAllowedWrites.IsAllowed(path))
        {
            return ReadOnlyDecision.Pass;
        }

        return isApiCall ? ReadOnlyDecision.RejectApi : ReadOnlyDecision.RedirectForm;
    }

    /// <summary>
    /// abp.ajax / jQuery <c>X-Requested-With</c> gönderir; <c>fetch</c> göndermez ama
    /// <c>/api</c> altına gider. İkisi de JSON hata gövdesi bekler.
    /// </summary>
    public static bool IsApiCall(HttpRequest request)
        => request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
           || string.Equals(request.Headers.XRequestedWith.ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
           || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
