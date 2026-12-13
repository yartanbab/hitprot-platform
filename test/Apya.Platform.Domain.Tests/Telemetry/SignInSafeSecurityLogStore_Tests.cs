using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp.Guids;
using Volo.Abp.Identity;
using Volo.Abp.SecurityLog;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Telemetry;

/// <summary>APL-1181: güvenlik günlüğü tablosu kilitliyken giriş 500 vermemeli.</summary>
public class SignInSafeSecurityLogStore_Tests
{
    private readonly IIdentitySecurityLogRepository _repository = Substitute.For<IIdentitySecurityLogRepository>();
    private readonly ILogger<SignInSafeSecurityLogStore> _logger = Substitute.For<ILogger<SignInSafeSecurityLogStore>>();

    public static TheoryData<string> SignInIdentities => new()
    {
        IdentitySecurityLogIdentityConsts.Identity,
        IdentitySecurityLogIdentityConsts.IdentityExternal
    };

    [Theory]
    [MemberData(nameof(SignInIdentities))]
    public async Task Giris_kaydi_yazilamazsa_hata_yukselmez_ve_gunluge_yazilir(string identity)
    {
        RepositoryTimesOut();

        // Korumasız ABP deposu aynı durumda hatayı girişe kadar taşır.
        await Should.ThrowAsync<TimeoutException>(() => Inner().SaveAsync(Info(identity)));

        await Should.NotThrowAsync(() => Store().SaveAsync(Info(identity)));

        _logger.ReceivedCalls().ShouldContain(c =>
            c.GetMethodInfo().Name == nameof(ILogger.Log) && Equals(c.GetArguments()[0], LogLevel.Error));
    }

    [Theory]
    [InlineData("Apya.Impersonation")]
    [InlineData(null)]
    public async Task Giris_disi_kayit_yazilamazsa_hata_yukselir(string? identity)
    {
        RepositoryTimesOut();

        await Should.ThrowAsync<TimeoutException>(() => Store().SaveAsync(Info(identity)));
    }

    [Fact]
    public async Task Calisan_tabloda_kayit_yazilir()
    {
        await Store().SaveAsync(Info(IdentitySecurityLogIdentityConsts.Identity));

        await _repository.Received(1).InsertAsync(
            Arg.Is<IdentitySecurityLog>(l => l.Action == "LoginSucceeded"),
            Arg.Any<bool>(), Arg.Any<CancellationToken>());
        _logger.ReceivedCalls().ShouldBeEmpty();
    }

    private void RepositoryTimesOut()
        => _repository.InsertAsync(Arg.Any<IdentitySecurityLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("AbpSecurityLogs kilitli"));

    private SignInSafeSecurityLogStore Store() => new(Inner(), _logger);

    private IdentitySecurityLogStore Inner() => new(
        NullLogger<IdentitySecurityLogStore>.Instance,
        Options.Create(new AbpSecurityLogOptions()),
        _repository,
        SimpleGuidGenerator.Instance,
        Substitute.For<IUnitOfWorkManager>());

    private static SecurityLogInfo Info(string? identity)
        => new() { Identity = identity, Action = "LoginSucceeded", UserName = "deneme" };
}
