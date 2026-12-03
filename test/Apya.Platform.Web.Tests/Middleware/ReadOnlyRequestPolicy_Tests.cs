using Apya.Platform.Web.Middleware;
using Microsoft.AspNetCore.Http;
using Shouldly;
using Xunit;

namespace Apya.Platform.Middleware;

/// <summary>
/// Salt okunur kapının SAF kararı: hangi istek geçer, hangisi API hatası, hangisi form
/// yönlendirmesi olur. Kiracı/bayrak/bürünme kararı middleware'de, burada değil.
/// </summary>
public class ReadOnlyRequestPolicy_Tests
{
    [Theory]
    [InlineData("GET", "/Tasks")]
    [InlineData("HEAD", "/Tasks")]
    [InlineData("OPTIONS", "/api/app/task")]
    [InlineData("GET", "/Tasks/CreateModal")]
    [InlineData("GET", "/api/app/expense/excel")]
    public void Okuma_istekleri_gecer(string method, string path)
    {
        ReadOnlyRequestPolicy.Decide(method, path, isApiCall: true).ShouldBe(ReadOnlyDecision.Pass);
    }

    [Theory]
    [InlineData("POST", "/api/app/grant-interest/express")]
    [InlineData("POST", "/api/app/notification/mark-as-read")]
    [InlineData("POST", "/Account/Logout")]
    [InlineData("POST", "/Subscription")]
    [InlineData("POST", "/notification-hub/negotiate")]
    public void Izinli_yazmalar_gecer(string method, string path)
    {
        ReadOnlyRequestPolicy.Decide(method, path, isApiCall: true).ShouldBe(ReadOnlyDecision.Pass);
    }

    [Theory]
    [InlineData("POST", "/api/app/task")]
    [InlineData("PUT", "/api/app/project/1")]
    [InlineData("DELETE", "/api/app/expense/1")]
    public void Diger_API_yazmalari_reddedilir(string method, string path)
    {
        ReadOnlyRequestPolicy.Decide(method, path, isApiCall: true).ShouldBe(ReadOnlyDecision.RejectApi);
    }

    [Fact]
    public void Klasik_form_gonderimi_aciklama_sayfasina_yonlenir()
    {
        ReadOnlyRequestPolicy.Decide("POST", "/Tasks/CreateModal", isApiCall: false)
            .ShouldBe(ReadOnlyDecision.RedirectForm);
        ReadOnlyRequestPolicy.ExplanationPath.ShouldBe("/Subscription/ReadOnly");
    }

    [Fact]
    public void API_cagrisi_yol_ya_da_baslikla_taninir()
    {
        var api = new DefaultHttpContext().Request;
        api.Path = "/api/app/task";
        ReadOnlyRequestPolicy.IsApiCall(api).ShouldBeTrue();

        var ajax = new DefaultHttpContext().Request;
        ajax.Path = "/Tasks/CreateModal";
        ajax.Headers.XRequestedWith = "XMLHttpRequest";
        ReadOnlyRequestPolicy.IsApiCall(ajax).ShouldBeTrue();

        var form = new DefaultHttpContext().Request;
        form.Path = "/Tasks/CreateModal";
        ReadOnlyRequestPolicy.IsApiCall(form).ShouldBeFalse();
    }
}
