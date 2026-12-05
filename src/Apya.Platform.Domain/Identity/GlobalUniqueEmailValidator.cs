using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Accounts;
using Microsoft.AspNetCore.Identity;
using Volo.Abp.Identity;

namespace Apya.Platform.Identity;

/// <summary>
/// E-posta başka bir kiracıda (ya da host'ta) zaten kullanılıyorsa kullanıcıyı reddeder.
/// Yeni müşteri, davet ve protokol onayı kapıları <see cref="RegisteredEmailChecker"/>'a önceden
/// bakıyordu; kullanıcı yönetimi ve profil ekranı ise hiç bakmıyordu. Bu doğrulayıcı her kaydı
/// aynı kurala bağlar. Kural <see cref="RegisteredEmailChecker"/>'da.
///
/// <para>Hata kodu bilerek <c>DuplicateEmail</c>: ABP hatayı bu koda göre yerelleştirir. Metin
/// <c>Localization/Identity/tr.json</c>'da: "Bu e-posta adresi kullanılamaz." — adresin başka bir
/// kiracıda kayıtlı olduğunu söylemez.</para>
///
/// <para>🔑 E-posta DEĞİŞMİYORSA kontrol edilmez. Bu kuraldan önce açılmış çakışan hesaplar var
/// (DbMigrator onları raporlar, dokunmaz); giriş, kilitlenme sayacı, profil kaydı gibi her
/// güncelleme doğrulayıcıdan geçtiği için aksi halde o kişiler hiçbir şeyini kaydedemezdi.</para>
/// </summary>
public class GlobalUniqueEmailValidator : IUserValidator<IdentityUser>
{
    private readonly RegisteredEmailChecker _checker;

    public GlobalUniqueEmailValidator(RegisteredEmailChecker checker)
    {
        _checker = checker;
    }

    public async Task<IdentityResult> ValidateAsync(UserManager<IdentityUser> manager, IdentityUser user)
    {
        var email = await manager.GetEmailAsync(user);
        if (string.IsNullOrWhiteSpace(email))
        {
            // Boş adresin uyarısını Identity'nin kendi doğrulayıcısı üretir.
            return IdentityResult.Success;
        }

        // Veritabanındaki adres yeni adresle aynıysa değişiklik yok. Varlığın kendi NormalizedEmail'i
        // kullanılamaz: ABP onu kurucuda doldurur, yeni kullanıcı da "değişmemiş" görünürdü.
        var storedEmail = await _checker.FindStoredNormalizedEmailAsync(user.Id);
        if (storedEmail != null && storedEmail == manager.NormalizeEmail(email))
        {
            return IdentityResult.Success;
        }

        var owners = await _checker.FindOwnerTenantIdsAsync(email, user.Id);

        // Identity tekil e-posta istiyorsa aynı kiracıdaki çakışmayı kendisi bildirir; ikinci kez
        // eklenirse mesaj iki kere basılırdı.
        var conflicts = manager.Options.User.RequireUniqueEmail
            ? owners.Where(tenantId => tenantId != user.TenantId)
            : owners;
        if (!conflicts.Any())
        {
            return IdentityResult.Success;
        }

        return IdentityResult.Failed(manager.ErrorDescriber.DuplicateEmail(email));
    }
}
