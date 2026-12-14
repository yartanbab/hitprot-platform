using System;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.Grants;

/// <summary>Program dosyasının yazma kapısı: serinin tek güncel satırı kalır, eski sürüm silinmez.</summary>
public class GrantProgramFileManager : DomainService
{
    private readonly IRepository<GrantProgramFile, Guid> _fileRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;

    public GrantProgramFileManager(IRepository<GrantProgramFile, Guid> fileRepo, IRepository<Grant, Guid> grantRepo)
    {
        _fileRepo = fileRepo;
        _grantRepo = grantRepo;
    }

    public async Task<GrantProgramFile> AddAsync(
        Guid grantId, string name, GrantProgramFileKind kind, GrantFilePhase? phase, GrantProgramFileContent content)
    {
        // Künye merkezin kataloğudur; kiracının kendi programının künyesi yoktur.
        if (!await _grantRepo.AnyAsync(g => g.Id == grantId && g.TenantId == null))
        {
            throw new EntityNotFoundException(typeof(Grant), grantId);
        }

        return await _fileRepo.InsertAsync(
            new GrantProgramFile(GuidGenerator.Create(), grantId, name, kind, phase, content), autoSave: true);
    }

    public async Task<GrantProgramFile> AddVersionAsync(Guid currentFileId, GrantProgramFileContent content)
    {
        var current = await _fileRepo.GetAsync(currentFileId);
        var next = current.CreateNextVersion(GuidGenerator.Create(), content);
        await _fileRepo.UpdateAsync(current);
        return await _fileRepo.InsertAsync(next, autoSave: true);
    }
}
