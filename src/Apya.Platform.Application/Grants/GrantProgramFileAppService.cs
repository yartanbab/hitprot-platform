using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>Program dosyaları. Sürüm kuralı <see cref="GrantProgramFileManager"/>'dadır.</summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantProgramFileAppService : PlatformAppService, IGrantProgramFileAppService
{
    private readonly IRepository<GrantProgramFile, Guid> _fileRepo;
    private readonly GrantProgramFileManager _files;
    private readonly IGrantProgramProfileAppService _programs;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantProgramFileAppService(
        IRepository<GrantProgramFile, Guid> fileRepo,
        GrantProgramFileManager files,
        IGrantProgramProfileAppService programs,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _fileRepo = fileRepo;
        _files = files;
        _programs = programs;
        _mtFilter = mtFilter;
    }

    // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
    [RemoteService(IsEnabled = false)]
    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantProgramFileDto> RegisterAsync(RegisterGrantProgramFileInput input)
    {
        EnsureHostContext();
        var content = new GrantProgramFileContent(
            input.StoredFileName, input.OriginalFileName, input.ContentHash, input.SourceUrl);

        if (input.ReplacesFileId is { } replacedId)
        {
            return Map(await _files.AddVersionAsync(replacedId, content));
        }
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new UserFriendlyException(L["Grants:ProgramFiles:NameRequired"]);
        }
        return Map(await _files.AddAsync(input.GrantId, input.Name, input.Kind, input.Phase, content));
    }

    // Diskteki adı döndürür: uzaktan çağrılmaz, dosyayı künye sayfası sunar.
    [RemoteService(IsEnabled = false)]
    public async Task<GrantDocumentFileRefDto> GetFileRefAsync(Guid id)
    {
        GrantProgramFile file;
        using (_mtFilter.Disable())
        {
            file = await _fileRepo.FirstOrDefaultAsync(f => f.Id == id && f.TenantId == null && f.IsCurrent)
                   ?? throw new EntityNotFoundException(typeof(GrantProgramFile), id);
        }
        // Görünürlük kuralı künyededir: firma künyeyi okuyamıyorsa dosyayı da indiremez.
        await _programs.GetAsync(file.GrantId);

        return new GrantDocumentFileRefDto { StoredFileName = file.StoredFileName, OriginalFileName = file.OriginalFileName };
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task RemoveAsync(Guid id)
    {
        EnsureHostContext();
        var file = await _fileRepo.GetAsync(id);
        file.Retire();
        await _fileRepo.UpdateAsync(file);
    }

    private GrantProgramFileDto Map(GrantProgramFile file) => ObjectMapper.Map<GrantProgramFile, GrantProgramFileDto>(file);

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Program dosyaları yalnızca host bağlamında değiştirilebilir.");
        }
    }
}
