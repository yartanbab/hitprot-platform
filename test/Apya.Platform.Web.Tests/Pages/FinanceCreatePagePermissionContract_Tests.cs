using System;
using System.Linq;
using System.Reflection;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Gelir/gider oluşturma pencereleri ve Masraf Yakala sayfası Create iznini AÇILIRKEN ister.
///
/// <para>Eskiden yalnız <c>[Authorize]</c> vardı; izin ancak kaydederken (uygulama servisinde)
/// sorulduğu için yetkisiz kullanıcı formu boşuna dolduruyordu. Sayfa izni servisin
/// <c>CreatePolicyName</c>'iyle AYNIDIR, daha sıkı değil: bugün kaydedebilen kimse kilitlenmez.</para>
///
/// <para>Sınıf düzeyi <c>[Authorize]</c> test barındırıcısında reddedilemediği için sözleşme
/// öznitelik üzerinden kilitlenir (bkz. <c>FinancePageAuthorizationContract_Tests</c>).</para>
/// </summary>
public class FinanceCreatePagePermissionContract_Tests
{
    [Theory]
    [InlineData(typeof(Apya.Platform.Web.Pages.Incomes.CreateModalModel), PlatformPermissions.Incomes.Create)]
    [InlineData(typeof(Apya.Platform.Web.Pages.Expenses.CreateModalModel), PlatformPermissions.Expenses.Create)]
    [InlineData(typeof(Apya.Platform.Web.Pages.Expenses.CaptureModel), PlatformPermissions.Expenses.Create)]
    public void Olusturma_sayfasi_create_iznini_acilirken_ister(Type model, string permission)
    {
        var policies = model.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Select(a => a.Policy)
            .ToArray();

        policies.ShouldBe(new[] { permission }, $"{model.Name}: sayfa izni servisin Create izniyle aynı olmalı");
    }
}
