using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Apya.Platform.Accounts;

/// <summary>
/// Bir e-posta adresinin HERHANGİ bir kiracıda kullanıcıya tanımlı olup olmadığını söyler.
/// Aynı e-postayla ikinci bir hesap açılmasını engelleyen kuralın tek kaynağıdır.
///
/// <para><b>Neden gerekli:</b> kiracı yöneticisi ABP tarafından <c>UserName = "admin"</c> ile
/// tohumlanır; kiracılar arasında adayı ayırt eden tek alan e-postadır. Mükerrer e-posta,
/// kiracısız girişte <c>ProbeTenantsAsync</c>'i her aday kiracıda PBKDF2 denemeye zorlar
/// (ölçülen giriş yavaşlığının kaynağı) ve kullanıcı hangi hesabına düştüğünü bilemez.</para>
///
/// <para>🔴 Kiracı filtresi BİLEREK kapatılır — soru zaten "başka bir kiracıda var mı".
/// Sayılmayanlar: yumuşak silinmiş kullanıcılar ve silinmiş kiracıların kullanıcıları —
/// ikisi de giriş yapamaz, e-postalarını rezerve etmemeli (kullanıcı adı kuralıyla aynı,
/// bkz. <see cref="Identity.UniqueUserNameChecker"/>).</para>
///
/// <para>Bu bir AppService DEĞİL. <see cref="LoginTenantFinder"/> ile aynı gerekçe: REST ucu
/// olarak yayınlansaydı oturumsuz uçlardan "bu e-posta sistemde var mı" diye sorgulanabilen
/// bir kullanıcı sayım açığı doğardı.</para>
/// </summary>
public class RegisteredEmailChecker : DomainService
{
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly ILookupNormalizer _lookupNormalizer;
    private readonly IDataFilter<IMultiTenant> _multiTenantFilter;

    public RegisteredEmailChecker(
        IRepository<IdentityUser, Guid> userRepository,
        ITenantRepository tenantRepository,
        ILookupNormalizer lookupNormalizer,
        IDataFilter<IMultiTenant> multiTenantFilter)
    {
        _userRepository = userRepository;
        _tenantRepository = tenantRepository;
        _lookupNormalizer = lookupNormalizer;
        _multiTenantFilter = multiTenantFilter;
    }

    /// <summary>
    /// E-posta bir kullanıcıya tanımlı mı? Boş adres <c>false</c> döner — boşluğu burada
    /// hata saymak, zorunluluk doğrulamasını iki yere dağıtmak olurdu.
    /// </summary>
    [UnitOfWork]
    public virtual async Task<bool> IsRegisteredAsync(string? email)
    {
        if (email.IsNullOrWhiteSpace())
        {
            return false;
        }

        return (await FindOwnerTenantIdsAsync(email!)).Count > 0;
    }

    /// <summary>
    /// Verilen adreslerden bir kullanıcıya tanımlı olanlar (verildikleri yazımla). <see cref="IsRegisteredAsync"/>
    /// ile aynı kural; liste ekranı satır başına sorgu atmasın diye toplu.
    /// </summary>
    [UnitOfWork]
    public virtual async Task<HashSet<string>> FindRegisteredAsync(IEnumerable<string> emails)
    {
        var byNormalized = emails
            .Where(e => !e.IsNullOrWhiteSpace())
            .ToLookup(e => _lookupNormalizer.NormalizeEmail(e.Trim())!);
        var candidates = byNormalized.Select(g => g.Key).ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        using (_multiTenantFilter.Disable())
        {
            var queryable = await _userRepository.GetQueryableAsync();
            var owners = await AsyncExecuter.ToListAsync(
                queryable
                    .Where(u => candidates.Contains(u.NormalizedEmail))
                    .Select(u => new { u.NormalizedEmail, u.TenantId })
                    .Distinct());

            var registered = new HashSet<string>();
            foreach (var tenant in owners.GroupBy(o => o.TenantId))
            {
                // Silinmiş kiracının kullanıcısı adresi rezerve etmez (FindOwnerTenantIdsAsync ile aynı).
                if (tenant.Key == null || await _tenantRepository.FindAsync(tenant.Key.Value, includeDetails: false) != null)
                {
                    registered.UnionWith(tenant.SelectMany(o => byNormalized[o.NormalizedEmail]));
                }
            }

            return registered;
        }
    }

    /// <summary>
    /// Tanımlıysa iş kuralı hatası atar. Çağıranların hepsi aynı kodu üretsin diye burada;
    /// mesaj hem host'a (yeni müşteri / davet) hem adaya (protokol onayı) uyar.
    /// </summary>
    public async Task CheckNotRegisteredAsync(string? email)
    {
        if (await IsRegisteredAsync(email))
        {
            // email! güvenli: IsRegisteredAsync boş adrese false döner, buraya gelinemez.
            throw new BusinessException(PlatformDomainErrorCodes.TenantAdminEmailAlreadyInUse)
                .WithData("Email", email!);
        }
    }

    /// <summary>
    /// Bu e-postayı taşıyan, giriş yapabilecek kullanıcıların kiracı kimlikleri (host = <c>null</c>).
    /// <paramref name="exceptUserId"/> kendi kaydını saymamak içindir.
    /// </summary>
    [UnitOfWork]
    public virtual async Task<List<Guid?>> FindOwnerTenantIdsAsync(string email, Guid? exceptUserId = null)
    {
        // AbpUsers'ta arama normalize edilmiş sütun üzerinden yapılır; ham metinle
        // karşılaştırmak büyük/küçük harf yüzünden sessizce ıskalar.
        var normalizedEmail = _lookupNormalizer.NormalizeEmail(email.Trim());

        List<Guid?> tenantIds;
        using (_multiTenantFilter.Disable())
        {
            var queryable = await _userRepository.GetQueryableAsync();
            tenantIds = await AsyncExecuter.ToListAsync(
                queryable
                    .Where(u => u.NormalizedEmail == normalizedEmail && u.Id != exceptUserId)
                    .Select(u => u.TenantId)
                    .Distinct());
        }

        var owners = new List<Guid?>();
        foreach (var tenantId in tenantIds)
        {
            // Kiracı kataloğu yumuşak silme süzgeciyle okunur: silinmiş kiracı bulunmaz.
            if (tenantId == null || await _tenantRepository.FindAsync(tenantId.Value, includeDetails: false) != null)
            {
                owners.Add(tenantId);
            }
        }

        return owners;
    }

    /// <summary>Kullanıcının veritabanındaki normalize e-postası; kayıt henüz yoksa <c>null</c>.</summary>
    [UnitOfWork]
    public virtual async Task<string?> FindStoredNormalizedEmailAsync(Guid userId)
    {
        using (_multiTenantFilter.Disable())
        {
            var queryable = await _userRepository.GetQueryableAsync();
            return await AsyncExecuter.FirstOrDefaultAsync(
                queryable.Where(u => u.Id == userId).Select(u => u.NormalizedEmail));
        }
    }
}
