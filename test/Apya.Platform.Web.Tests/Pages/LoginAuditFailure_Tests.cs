using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Apya.Platform.EntityFrameworkCore;
using HtmlAgilityPack;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Volo.Abp.AuditLogging;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Denetim kaydı yazılamadığında giriş düşmez (APL-1181).
///
/// <para>
/// Hatayı yutan, ABP'nin <c>AbpAuditingOptions.HideErrors</c> varsayılanıdır; kodumuzda ona dair
/// bir satır yok. Ayar değişir ya da kayıt deposu yutmayan bir sınıfla değiştirilirse denetim
/// tablosundaki her arıza girişi 500'e çevirir; bu test onu yakalar.
/// </para>
/// </summary>
public class LoginAuditFailure_Tests : PlatformWebTestBase
{
    private const string Password = "Apya1!xyz";

    [Fact]
    public async Task Denetim_kaydi_yazilamazsa_giris_yine_tamamlanir()
    {
        var userName = await CreateUserAsync();

        // Önce sağlam tablo: giriş isteği gerçekten kayıt yazıyor olmalı, yoksa aşağısı bir şey ölçmez.
        (await PostLoginAsync(userName)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
        (await CountLoginAuditLogsAsync()).ShouldBe(1);

        await RejectAuditLogInsertsAsync();

        (await PostLoginAsync(userName)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
        (await CountLoginAuditLogsAsync()).ShouldBe(1, "Tetikleyici yazımı engellemedi; arıza kurulamadı.");
    }

    private Task RejectAuditLogInsertsAsync() => WithDbContextAsync(db => db.Database.ExecuteSqlRawAsync(
        "CREATE TRIGGER RejectAuditLogs BEFORE INSERT ON AbpAuditLogs " +
        "BEGIN SELECT RAISE(ABORT, 'denetim tablosu yazmayi reddediyor'); END;"));

    private Task<int> CountLoginAuditLogsAsync() => WithDbContextAsync(db => db.Set<AuditLog>()
        .CountAsync(x => x.HttpMethod == "POST" && x.Url!.StartsWith("/Account/Login")));

    private async Task<T> WithDbContextAsync<T>(Func<PlatformDbContext, Task<T>> action)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var db = await GetRequiredService<IDbContextProvider<PlatformDbContext>>().GetDbContextAsync();
        var result = await action(db);
        await uow.CompleteAsync();
        return result;
    }

    private async Task<string> CreateUserAsync()
    {
        var id = Guid.NewGuid();
        var userName = $"denetim-{id:N}";

        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var user = new IdentityUser(id, userName, $"{id:N}@test.local");
        (await GetRequiredService<IdentityUserManager>().CreateAsync(user, Password)).Succeeded.ShouldBeTrue();
        await uow.CompleteAsync();

        return userName;
    }

    private async Task<HttpResponseMessage> PostLoginAsync(string userName)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(await Client.GetStringAsync("/Account/Login"));
        var token = doc.DocumentNode.SelectSingleNode("//input[@name='__RequestVerificationToken']");
        token.ShouldNotBeNull("Giriş sayfasında antiforgery jetonu yok — POST kurulamaz.");

        return await Client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token.GetAttributeValue("value", ""),
                ["LoginInput.UserNameOrEmailAddress"] = userName,
                ["LoginInput.Password"] = Password,
                ["LoginInput.RememberMe"] = "false",
                ["Action"] = "Login"
            }));
    }
}
