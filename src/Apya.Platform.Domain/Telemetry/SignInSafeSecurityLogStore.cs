using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.SecurityLog;

namespace Apya.Platform.Telemetry;

/// <summary>
/// Giriş/çıkış güvenlik günlüğü (<c>AbpSecurityLogs</c>) yazılamazsa kullanıcının girişini düşürmez;
/// kaydı uygulama günlüğüne hata olarak yazar.
/// <para>
/// ABP denetim kaydının (<c>AbpAuditLogs</c>) hatasını kendisi yutar ama güvenlik günlüğününkini yutmaz:
/// tablo kilitliyken şifresi doğru, oturumu açılmış kullanıcı 500 alıyordu.
/// </para>
/// <para>
/// 🔴 Yalnız giriş/çıkış kayıtları için. Kiracıya geçiş gibi başka kaynaklı kayıtlarda hata olduğu gibi
/// yükselir: orada bu satır "kim, hangi kiracıya girdi" sorusunun tek kaydıdır, iz bırakmadan sürmemeli.
/// </para>
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(ISecurityLogStore))]
public class SignInSafeSecurityLogStore : ISecurityLogStore, ITransientDependency
{
    private readonly IdentitySecurityLogStore _inner;
    private readonly ILogger<SignInSafeSecurityLogStore> _logger;

    public SignInSafeSecurityLogStore(
        IdentitySecurityLogStore inner,
        ILogger<SignInSafeSecurityLogStore> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task SaveAsync(SecurityLogInfo securityLogInfo)
    {
        try
        {
            await _inner.SaveAsync(securityLogInfo);
        }
        catch (Exception ex) when (IsSignInRecord(securityLogInfo))
        {
            _logger.LogError(ex,
                "Güvenlik günlüğü yazılamadı, giriş sürdürüldü: {Identity} / {Action}, kullanıcı {UserId} ({UserName}), kiracı {TenantId}, IP {ClientIpAddress}",
                securityLogInfo.Identity, securityLogInfo.Action, securityLogInfo.UserId,
                securityLogInfo.UserName, securityLogInfo.TenantId, securityLogInfo.ClientIpAddress);
        }
    }

    private static bool IsSignInRecord(SecurityLogInfo info)
        => info.Identity == IdentitySecurityLogIdentityConsts.Identity
           || info.Identity == IdentitySecurityLogIdentityConsts.IdentityExternal;
}
