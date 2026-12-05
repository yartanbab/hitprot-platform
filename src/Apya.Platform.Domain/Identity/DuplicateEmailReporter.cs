using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;

namespace Apya.Platform.Identity;

/// <summary>
/// Tekil e-posta kuralından (<see cref="GlobalUniqueEmailValidator"/>) ÖNCE açılmış, aynı adresi
/// paylaşan yaşayan hesapları DbMigrator log'una yazar. 🔴 Hiçbir hesaba DOKUNMAZ (12-04 kararı):
/// e-posta, kişinin giriş ve şifre sıfırlama kimliğidir; hangisinin değişeceğine insan karar verir.
///
/// <para>Sayılmayanlar <see cref="Accounts.RegisteredEmailChecker"/> ile aynı: yumuşak silinmiş
/// kullanıcılar ve silinmiş kiracıların kullanıcıları. Adres log'a maskeli yazılır; hesabı bulmak
/// için kullanıcı kimliği yeter.</para>
/// </summary>
public class DuplicateEmailReporter : DomainService
{
    private readonly IRepository<IdentityUser, Guid> _userRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IDataFilter<IMultiTenant> _multiTenantFilter;

    public DuplicateEmailReporter(
        IRepository<IdentityUser, Guid> userRepository,
        ITenantRepository tenantRepository,
        IDataFilter<IMultiTenant> multiTenantFilter)
    {
        _userRepository = userRepository;
        _tenantRepository = tenantRepository;
        _multiTenantFilter = multiTenantFilter;
    }

    /// <returns>Birden fazla yaşayan hesabın paylaştığı adres sayısı.</returns>
    [UnitOfWork]
    public virtual async Task<int> ReportAsync()
    {
        var tenantNames = (await _tenantRepository.GetListAsync()).ToDictionary(t => t.Id, t => t.Name);

        List<(Guid Id, Guid? TenantId, string NormalizedEmail)> users;
        using (_multiTenantFilter.Disable())
        {
            var queryable = await _userRepository.GetQueryableAsync();
            var duplicateEmails = queryable
                .GroupBy(u => u.NormalizedEmail)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            users = (await AsyncExecuter.ToListAsync(
                    queryable
                        .Where(u => duplicateEmails.Contains(u.NormalizedEmail))
                        .Select(u => new { u.Id, u.TenantId, u.NormalizedEmail })))
                .Select(u => (u.Id, u.TenantId, u.NormalizedEmail))
                .ToList();
        }

        var groups = users
            .Where(u => u.TenantId == null || tenantNames.ContainsKey(u.TenantId.Value))
            .GroupBy(u => u.NormalizedEmail)
            .Where(g => g.Count() > 1)
            .ToList();

        foreach (var group in groups)
        {
            var accounts = string.Join(", ", group.Select(u =>
                $"{(u.TenantId == null ? "host" : tenantNames[u.TenantId.Value])} ({u.Id})"));
            Logger.LogWarning(
                "E-posta çakışması (dokunulmadı): {Email} → {Accounts}.",
                Mask(group.Key), accounts);
        }

        return groups.Count;
    }

    /// <summary>"AHMET.YILMAZ@FIRMA.COM" → "ah***@firma.com".</summary>
    public static string Mask(string normalizedEmail)
    {
        var email = normalizedEmail.ToLowerInvariant();
        var at = email.IndexOf('@');
        return at < 0
            ? "***"
            : email[..Math.Min(2, at)] + "***" + email[at..];
    }
}
