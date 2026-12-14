using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

[Authorize(PlatformPermissions.Grants.Default)]
public class GrantAppService :
    CrudAppService<
        Grant,
        GrantDto,
        Guid,
        PagedAndSortedResultRequestDto,
        CreateUpdateGrantDto>,
    IGrantAppService
{
    private readonly IRepository<GrantCall, Guid> _callRepository;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepository;
    private readonly IRepository<GrantApplication, Guid> _applicationRepository;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly GrantIssuerManager _issuers;

    public GrantAppService(
        IRepository<Grant, Guid> repository,
        IRepository<GrantCall, Guid> callRepository,
        IRepository<GrantCriteriaTag, Guid> criteriaRepository,
        IRepository<GrantApplication, Guid> applicationRepository,
        IDataFilter<IMultiTenant> mtFilter,
        GrantIssuerManager issuers)
        : base(repository)
    {
        _callRepository = callRepository;
        _criteriaRepository = criteriaRepository;
        _applicationRepository = applicationRepository;
        _mtFilter = mtFilter;
        _issuers = issuers;
        GetPolicyName    = PlatformPermissions.Grants.Default;
        GetListPolicyName = PlatformPermissions.Grants.Default;
        CreatePolicyName = PlatformPermissions.Grants.Create;
        UpdatePolicyName = PlatformPermissions.Grants.Edit;
        DeletePolicyName = PlatformPermissions.Grants.Delete;
    }

    protected override async Task<GrantDto> MapToGetOutputDtoAsync(Grant entity)
    {
        var dto = await base.MapToGetOutputDtoAsync(entity);
        dto.CallCount = (int)await _callRepository.CountAsync(c => c.GrantId == entity.Id);
        var tags = await _criteriaRepository.GetListAsync(t => t.GrantId == entity.Id);
        dto.CriteriaTags = tags
            .Select(t => new GrantCriteriaTagDto { Kind = t.Kind, Value = t.Value })
            .ToList();
        return dto;
    }

    // Liste de CallCount + kriterleri taşısın (base list mapping bunları atlar).
    // Host kataloğu küçük olduğundan program başına sorgu (N+1) kabul edilebilir.
    protected override Task<GrantDto> MapToGetListOutputDtoAsync(Grant entity)
        => MapToGetOutputDtoAsync(entity);

    // Formdaki kurum metni kaydetmeden önce kurum kaydına bağlanır.
    protected override async Task<Grant> MapToEntityAsync(CreateUpdateGrantDto input)
    {
        var entity = await base.MapToEntityAsync(input);
        await _issuers.LinkAsync(entity);
        return entity;
    }

    protected override async Task MapToEntityAsync(CreateUpdateGrantDto input, Grant entity)
    {
        await base.MapToEntityAsync(input, entity);
        await _issuers.LinkAsync(entity);
    }

    public override async Task<GrantDto> CreateAsync(CreateUpdateGrantDto input)
    {
        var dto = await base.CreateAsync(input);
        await SyncCriteriaAsync(dto.Id, input);
        return await GetAsync(dto.Id);
    }

    public override async Task<GrantDto> UpdateAsync(Guid id, CreateUpdateGrantDto input)
    {
        var dto = await base.UpdateAsync(id, input);
        await SyncCriteriaAsync(id, input);
        return await GetAsync(id);
    }

    /// <summary>
    /// Program çağrılarıyla birlikte silinir — onay metni "programını ve bütün çağrılarını" diyor,
    /// oysa yalnız program siliniyor, çağrılar programsız kalıyordu. Çağrılarından birine başvuru
    /// yapılmışsa hiçbir şey silinmez (bkz. <see cref="GrantCallAppService"/>: yetim başvuruyu
    /// firma açamaz).
    /// </summary>
    protected override async Task DeleteByIdAsync(Guid id)
    {
        var calls = await _callRepository.GetListAsync(c => c.GrantId == id);
        var callIds = calls.Select(c => c.Id).ToList();

        int applicationCount;
        // Başvurular kiracılarda durur; buraya yalnız host bağlamında gelinir (CheckDeletePolicyAsync).
        using (_mtFilter.Disable())
        {
            applicationCount = (int)await _applicationRepository.CountAsync(a => callIds.Contains(a.GrantCallId));
        }

        if (applicationCount > 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantProgramInUse)
                .WithData("ApplicationCount", applicationCount);
        }

        await _callRepository.DeleteManyAsync(calls);
        await base.DeleteByIdAsync(id);
    }

    // Katalog yazma izinleri host-only tanımlıdır (PlatformPermissionDefinitionProvider).
    // Aşağısı ikinci kilit: izin verisi elle kurcalansa bile kiracı bağlamında katalog yazılamaz.
    protected override async Task CheckCreatePolicyAsync()
    {
        EnsureHostContext();
        await AuthorizationService.CheckAsync(PlatformPermissions.Grants.ManageCatalog);
        await base.CheckCreatePolicyAsync();
    }

    protected override async Task CheckUpdatePolicyAsync()
    {
        EnsureHostContext();
        await AuthorizationService.CheckAsync(PlatformPermissions.Grants.ManageCatalog);
        await base.CheckUpdatePolicyAsync();
    }

    protected override async Task CheckDeletePolicyAsync()
    {
        EnsureHostContext();
        await AuthorizationService.CheckAsync(PlatformPermissions.Grants.ManageCatalog);
        await base.CheckDeletePolicyAsync();
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Hibe programı yalnızca host bağlamında yönetilebilir.");
        }
    }

    // Programın kriter etiketlerini DTO ile senkronla: mevcutları sil, yenilerini ekle.
    private async Task SyncCriteriaAsync(Guid grantId, CreateUpdateGrantDto input)
    {
        ProvinceTagGuard.EnsureKnown(input.CriteriaTags.Select(t => (t.Kind, t.Value)));

        var existing = await _criteriaRepository.GetListAsync(t => t.GrantId == grantId);
        await _criteriaRepository.DeleteManyAsync(existing);

        foreach (var tag in input.CriteriaTags.Where(t => !string.IsNullOrWhiteSpace(t.Value)))
        {
            await _criteriaRepository.InsertAsync(
                new GrantCriteriaTag(GuidGenerator.Create(), grantId, tag.Kind, tag.Value));
        }
    }
}
