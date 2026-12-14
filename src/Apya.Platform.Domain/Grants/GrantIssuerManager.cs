using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Kurum kaydının tek yazma kapısı. Aynı ad (bkz. <see cref="GrantIssuerName"/>) ikinci kez açılamaz;
/// veritabanındaki tekil indeks yalnız emniyet ağıdır.
/// </summary>
public class GrantIssuerManager : DomainService
{
    private readonly IRepository<GrantIssuer, Guid> _issuerRepo;
    private readonly IRepository<GrantIssuerSystem, Guid> _systemRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;

    public GrantIssuerManager(
        IRepository<GrantIssuer, Guid> issuerRepo,
        IRepository<GrantIssuerSystem, Guid> systemRepo,
        IRepository<Grant, Guid> grantRepo)
    {
        _issuerRepo = issuerRepo;
        _systemRepo = systemRepo;
        _grantRepo = grantRepo;
    }

    public Task<GrantIssuer?> FindByNameAsync(string? name)
    {
        var key = GrantIssuerName.Normalize(name);
        return _issuerRepo.FirstOrDefaultAsync(i => i.NormalizedName == key);
    }

    public async Task<GrantIssuer> CreateAsync(string name, GrantIssuerKind kind, GrantIssuerOrigin origin)
    {
        var issuer = new GrantIssuer(GuidGenerator.Create(), name, kind, origin);
        await EnsureNameIsFreeAsync(issuer);
        return await _issuerRepo.InsertAsync(issuer, autoSave: true);
    }

    /// <summary>Ad değişince bağlı programların kurum metni de değişir: liste, arama ve eşleştirme metni okur.</summary>
    public async Task RenameAsync(GrantIssuer issuer, string name)
    {
        issuer.SetName(name);
        await EnsureNameIsFreeAsync(issuer);
        await _issuerRepo.UpdateAsync(issuer, autoSave: true);
        await LinkProgramsAsync(issuer.Id, issuer);
    }

    /// <summary>
    /// Programın kurum METNİNİ kurum kaydına bağlar; kayıt yoksa açar. Programı yazan her yol
    /// (form, içe aktarma, tarama) kaydetmeden önce buradan geçer.
    /// </summary>
    public async Task LinkAsync(Grant grant, GrantIssuerOrigin origin = GrantIssuerOrigin.Elle)
    {
        // Kurum yalnız merkezin kataloğunda tutulur; kiracının kendi programı metinle kalır.
        if (grant.TenantId != null || string.IsNullOrWhiteSpace(grant.Issuer)) { return; }

        grant.SetIssuer(await FindByNameAsync(grant.Issuer)
                        ?? await CreateAsync(grant.Issuer, GrantIssuerKind.Diger, origin));
    }

    /// <summary>Aynı kurumun iki kaydını birleştirir: programlar ve hedefte karşılığı olmayan adresler taşınır.</summary>
    public async Task MergeAsync(GrantIssuer source, GrantIssuer target)
    {
        if (source.Id == target.Id)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantIssuerMergeSelf);
        }

        await LinkProgramsAsync(source.Id, target);

        var purposes = (await _systemRepo.GetListAsync(s => s.IssuerId == target.Id)).Select(s => s.Purpose).ToHashSet();
        foreach (var system in await _systemRepo.GetListAsync(s => s.IssuerId == source.Id))
        {
            if (system.Purpose != GrantSystemPurpose.Diger && purposes.Contains(system.Purpose))
            {
                await _systemRepo.DeleteAsync(system, autoSave: true);
                continue;
            }
            system.MoveTo(target.Id);
            await _systemRepo.UpdateAsync(system, autoSave: true);
        }

        await _issuerRepo.DeleteAsync(source, autoSave: true);
    }

    /// <summary>Programı olan kurum silinmez: programlar kurumsuz kalırdı. Yanlış kayıt birleştirilir.</summary>
    public async Task DeleteAsync(GrantIssuer issuer)
    {
        if (await _grantRepo.AnyAsync(g => g.IssuerId == issuer.Id))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantIssuerHasPrograms);
        }
        await _systemRepo.DeleteAsync(s => s.IssuerId == issuer.Id, autoSave: true);
        await _issuerRepo.DeleteAsync(issuer, autoSave: true);
    }

    private async Task LinkProgramsAsync(Guid issuerId, GrantIssuer target)
    {
        var grants = await _grantRepo.GetListAsync(g => g.IssuerId == issuerId);
        foreach (var grant in grants) { grant.SetIssuer(target); }
        await _grantRepo.UpdateManyAsync(grants, autoSave: true);
    }

    private async Task EnsureNameIsFreeAsync(GrantIssuer issuer)
    {
        if (await _issuerRepo.AnyAsync(i => i.NormalizedName == issuer.NormalizedName && i.Id != issuer.Id))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantIssuerNameDuplicate).WithData("Name", issuer.Name);
        }
    }
}
