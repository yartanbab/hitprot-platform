using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>Hibe veren kurumlar. Kural <see cref="GrantIssuerManager"/>'dadır.</summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantIssuerAppService : PlatformAppService, IGrantIssuerAppService
{
    private static readonly StringComparer TurkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    private readonly IRepository<GrantIssuer, Guid> _issuerRepo;
    private readonly IRepository<GrantIssuerSystem, Guid> _issuerSystemRepo;
    private readonly IRepository<GrantProgramSystem, Guid> _programSystemRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly GrantIssuerManager _issuers;
    private readonly IGrantProgramProfileAppService _programs;

    public GrantIssuerAppService(
        IRepository<GrantIssuer, Guid> issuerRepo,
        IRepository<GrantIssuerSystem, Guid> issuerSystemRepo,
        IRepository<GrantProgramSystem, Guid> programSystemRepo,
        IRepository<Grant, Guid> grantRepo,
        GrantIssuerManager issuers,
        IGrantProgramProfileAppService programs)
    {
        _issuerRepo = issuerRepo;
        _issuerSystemRepo = issuerSystemRepo;
        _programSystemRepo = programSystemRepo;
        _grantRepo = grantRepo;
        _issuers = issuers;
        _programs = programs;
    }

    public async Task<List<GrantIssuerDto>> GetListAsync()
    {
        EnsureHostContext();
        return ObjectMapper.Map<List<GrantIssuer>, List<GrantIssuerDto>>(await _issuerRepo.GetListAsync())
            .OrderBy(i => i.Name, TurkishOrder).ToList();
    }

    public async Task<GrantIssuerDetailDto> GetAsync(Guid id)
    {
        EnsureHostContext();
        var dto = ObjectMapper.Map<GrantIssuer, GrantIssuerDetailDto>(await _issuerRepo.GetAsync(id, includeDetails: false));
        dto.CanEdit = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.ManageCatalog);
        dto.Systems = ObjectMapper.Map<List<GrantIssuerSystem>, List<GrantSystemDto>>(
            (await _issuerSystemRepo.GetListAsync(s => s.IssuerId == id)).OrderBy(s => s.Purpose).ThenBy(s => s.Name).ToList());
        dto.Programs = (await _programs.GetListAsync()).Where(p => p.IssuerId == id).ToList();
        dto.ProgramsWithoutTemplate = await _grantRepo.CountAsync(g => g.IssuerId == id && g.StageTemplateId == null);
        return dto;
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantIssuerDto> CreateAsync(CreateUpdateGrantIssuerDto input)
    {
        EnsureHostContext();
        return Map(await _issuers.CreateAsync(input.Name, input.Kind, GrantIssuerOrigin.Elle));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantIssuerDto> UpdateAsync(Guid id, CreateUpdateGrantIssuerDto input)
    {
        EnsureHostContext();
        var issuer = await _issuerRepo.GetAsync(id);
        issuer.Kind = input.Kind;
        await _issuers.RenameAsync(issuer, input.Name);
        return Map(issuer);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task ApproveAsync(Guid id)
    {
        EnsureHostContext();
        var issuer = await _issuerRepo.GetAsync(id);
        issuer.Approve();
        await _issuerRepo.UpdateAsync(issuer);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task DeleteAsync(Guid id)
    {
        EnsureHostContext();
        await _issuers.DeleteAsync(await _issuerRepo.GetAsync(id));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task MergeAsync(Guid id, Guid targetId)
    {
        EnsureHostContext();
        await _issuers.MergeAsync(await _issuerRepo.GetAsync(id), await _issuerRepo.GetAsync(targetId));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task AddSystemAsync(Guid id, CreateUpdateGrantSystemDto input)
    {
        EnsureHostContext();
        await _issuerRepo.GetAsync(id);
        await _issuerSystemRepo.InsertAsync(new GrantIssuerSystem(GuidGenerator.Create(), id, input.Purpose, input.Name, input.Url));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task RemoveSystemAsync(Guid systemId)
    {
        EnsureHostContext();
        await _issuerSystemRepo.DeleteAsync(await _issuerSystemRepo.GetAsync(systemId));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task AddProgramSystemAsync(Guid grantId, CreateUpdateGrantSystemDto input)
    {
        EnsureHostContext();
        await _grantRepo.GetAsync(grantId);
        await _programSystemRepo.InsertAsync(new GrantProgramSystem(GuidGenerator.Create(), grantId, input.Purpose, input.Name, input.Url));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task RemoveProgramSystemAsync(Guid systemId)
    {
        EnsureHostContext();
        await _programSystemRepo.DeleteAsync(await _programSystemRepo.GetAsync(systemId));
    }

    private GrantIssuerDto Map(GrantIssuer issuer) => ObjectMapper.Map<GrantIssuer, GrantIssuerDto>(issuer);

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Kurum kayıtlarına yalnızca host bağlamında erişilebilir.");
        }
    }
}
