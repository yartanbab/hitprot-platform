using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Tenants;

public class TenantProfileManager : DomainService
{
    private readonly IRepository<TenantProfile, Guid> _tenantProfileRepository;

    public TenantProfileManager(IRepository<TenantProfile, Guid> tenantProfileRepository)
    {
        _tenantProfileRepository = tenantProfileRepository;
    }

    public async Task<TenantProfile> CreateProfileAsync(
        Guid tenantId,
        CompanyType companyType,
        string taxNumber,
        string corporateEmail)
    {
        await CheckTaxNumberUniqueAsync(taxNumber);

        return new TenantProfile(
            GuidGenerator.Create(),
            tenantId,
            companyType,
            taxNumber,
            corporateEmail
        );
    }

    public async Task CheckTaxNumberUniqueAsync(string taxNumber, Guid? excludeProfileId = null)
    {
        if (string.IsNullOrWhiteSpace(taxNumber)) return;

        var existingProfile = await _tenantProfileRepository.FirstOrDefaultAsync(x => x.TaxNumber == taxNumber);
        
        if (existingProfile != null && existingProfile.Id != excludeProfileId)
        {
            throw new Volo.Abp.BusinessException("Platform:Error:TaxNumberAlreadyExists")
                .WithData("TaxNumber", taxNumber);
        }
    }

    /// <summary>Verilen numaralardan müşteride kayıtlı olanlar; <see cref="CheckTaxNumberUniqueAsync"/> ile aynı kural, liste için tek sorgu.</summary>
    public async Task<HashSet<string>> FindUsedTaxNumbersAsync(IEnumerable<string> taxNumbers)
    {
        var candidates = taxNumbers.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct().ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        var query = await _tenantProfileRepository.GetQueryableAsync();
        var used = await AsyncExecuter.ToListAsync(
            query.Where(p => candidates.Contains(p.TaxNumber)).Select(p => p.TaxNumber).Distinct());
        return used.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
