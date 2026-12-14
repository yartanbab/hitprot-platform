using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe veren kurumlar ve adresler. Yalnız merkez; yazma "Künyeyi yönet" ister. Programın kendi
/// adresleri de buradan yazılır, okuması <see cref="IGrantProgramProfileAppService"/>'tedir.
/// </summary>
public interface IGrantIssuerAppService : IApplicationService
{
    Task<List<GrantIssuerDto>> GetListAsync();
    Task<GrantIssuerDetailDto> GetAsync(Guid id);

    Task<GrantIssuerDto> CreateAsync(CreateUpdateGrantIssuerDto input);

    /// <summary>Ad değişirse bağlı programların kurum adı da değişir.</summary>
    Task<GrantIssuerDto> UpdateAsync(Guid id, CreateUpdateGrantIssuerDto input);

    /// <summary>Taramanın açtığı kurumu onaylar.</summary>
    Task ApproveAsync(Guid id);

    /// <summary>Programı olan kurum silinmez.</summary>
    Task DeleteAsync(Guid id);

    /// <summary>Kurumu hedefle birleştirir: programlar ve hedefte karşılığı olmayan adresler taşınır, kurum silinir.</summary>
    Task MergeAsync(Guid id, Guid targetId);

    Task AddSystemAsync(Guid id, CreateUpdateGrantSystemDto input);
    Task RemoveSystemAsync(Guid systemId);

    Task AddProgramSystemAsync(Guid grantId, CreateUpdateGrantSystemDto input);
    Task RemoveProgramSystemAsync(Guid systemId);
}
