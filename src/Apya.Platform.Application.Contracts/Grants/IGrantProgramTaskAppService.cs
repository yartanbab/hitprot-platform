using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Programın aşama yapılacakları (yazma; yalnız merkez). İşler aşama şablonunda durur: şablon başka
/// programlarda da kullanılıyorsa değişiklik hepsine yansır. Okuması <see cref="IGrantProgramProfileAppService"/>'tedir.
/// </summary>
public interface IGrantProgramTaskAppService : IApplicationService
{
    /// <summary>Programın şablonu yoksa kendi şablonu açılır.</summary>
    Task AddAsync(Guid grantId, GrantProgramTaskInput input);
    Task UpdateAsync(Guid grantId, Guid stepId, GrantProgramTaskInput input);

    /// <summary>İşi kendi aşaması içinde bir sıra yukarı ya da aşağı alır.</summary>
    Task MoveAsync(Guid grantId, Guid stepId, bool up);
    Task RemoveAsync(Guid grantId, Guid stepId);

    Task UseTemplateAsync(Guid grantId, Guid templateId);

    /// <summary>Paylaşılan şablonun yalnız bu programın kullanacağı kopyasını açar.</summary>
    Task CopyTemplateAsync(Guid grantId);

    /// <summary>Kurumun şablonu olmayan bütün programlarını şablona bağlar; bağlanan program sayısını döner.</summary>
    Task<int> UseTemplateForIssuerAsync(Guid issuerId, Guid templateId);
}
