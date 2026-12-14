using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;

namespace Apya.Platform.Grants;

/// <summary>
/// Programların serbest metin kurum adlarını kurum kaydına dönüştürür. Yalnız bağı olmayan programa
/// dokunur; her yayında güvenle koşar ve katalog tohumlarının yeni eklediği programları da bağlar.
/// </summary>
public class GrantIssuerBackfillDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly GrantIssuerManager _issuers;
    private readonly ILogger<GrantIssuerBackfillDataSeedContributor> _logger;

    public GrantIssuerBackfillDataSeedContributor(
        IRepository<Grant, Guid> grantRepo,
        GrantIssuerManager issuers,
        ILogger<GrantIssuerBackfillDataSeedContributor> logger)
    {
        _grantRepo = grantRepo;
        _issuers = issuers;
        _logger = logger;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        // Kurumlar merkez kataloğudur; kiracı turunda iş yok.
        if (context.TenantId != null) { return; }

        var grants = (await _grantRepo.GetListAsync(g => g.TenantId == null && g.IssuerId == null))
            .Where(g => !string.IsNullOrWhiteSpace(g.Issuer)).ToList();
        if (grants.Count == 0) { return; }

        // Aynı kurumun farklı yazımlarından en çok kullanılanı kurumun adı olur.
        foreach (var spellings in grants.GroupBy(g => GrantIssuerName.Normalize(g.Issuer)))
        {
            foreach (var grant in spellings.GroupBy(g => g.Issuer).OrderByDescending(g => g.Count()).SelectMany(g => g))
            {
                await _issuers.LinkAsync(grant);
                await _grantRepo.UpdateAsync(grant, autoSave: true);
            }
        }

        _logger.LogInformation("{Count} program kurum kaydına bağlandı.", grants.Count);
    }
}
