using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Telemetry;
using Shouldly;
using Volo.Abp.Identity;
using Volo.Abp.SecurityLog;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Telemetry;

/// <summary>Koruma yalnız ABP'nin kendi deposunun yerine geçerse işler.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class SignInSafeSecurityLogStore_Registration_Tests : PlatformEntityFrameworkCoreTestBase
{
    [Fact]
    public async Task Varsayilan_deponun_yerini_alir_ve_kaydi_yazar()
    {
        var store = GetRequiredService<ISecurityLogStore>();
        store.ShouldBeOfType<SignInSafeSecurityLogStore>();

        await store.SaveAsync(new SecurityLogInfo
        {
            Identity = IdentitySecurityLogIdentityConsts.Identity,
            Action = "APL-1181"
        });

        var logs = await WithUnitOfWorkAsync(() =>
            GetRequiredService<IIdentitySecurityLogRepository>().GetListAsync());
        logs.Count(l => l.Action == "APL-1181").ShouldBe(1);
    }
}
