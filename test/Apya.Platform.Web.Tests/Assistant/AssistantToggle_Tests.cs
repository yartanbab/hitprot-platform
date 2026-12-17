using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp.Security.Claims;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Assistant;

/// <summary>Asistan düğmesi kurum kullanıcısının da danışmanın (host) da üst çubuğuna basılır; panel betiği ona bağlıdır.</summary>
public class AssistantToggle_Tests : PlatformWebTestBase
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Dugme_kurum_kullanicisina_ve_danismana_gorunur(bool isTenantUser)
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, Guid.NewGuid().ToString()),
            new(AbpClaimTypes.UserName, "asistan-test")
        };
        if (isTenantUser) { claims.Add(new Claim(AbpClaimTypes.TenantId, (await CreateTenantAsync()).ToString())); }

        Server.PreserveExecutionContext = true;
        using (GetRequiredService<ICurrentPrincipalAccessor>().Change(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))))
        {
            using var client = CreateClient();
            var html = await client.GetStringAsync("/Calendars");

            html.Contains("id=\"ApyaAssistantTrigger\"").ShouldBeTrue();
        }
    }

    private async Task<Guid> CreateTenantAsync()
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("asistan-" + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);
        await uow.CompleteAsync();
        return tenant.Id;
    }
}
