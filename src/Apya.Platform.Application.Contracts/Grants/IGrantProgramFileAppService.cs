using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Program dosyaları. Liste künyeyle gelir (<see cref="GrantProgramProfileDto.Files"/>); dosya baytlarını
/// künye sayfası yazar ve okur.
/// </summary>
public interface IGrantProgramFileAppService : IApplicationService
{
    /// <summary>Diske yazılmış dosyayı kaydeder: yeni dosya ya da var olanın yeni sürümü.</summary>
    Task<GrantProgramFileDto> RegisterAsync(RegisterGrantProgramFileInput input);

    /// <summary>İndirilecek dosya. Künyeyi okuyamayan firma ve kaldırılmış dosya için "bulunamadı" döner.</summary>
    Task<GrantDocumentFileRefDto> GetFileRefAsync(Guid id);

    /// <summary>Dosyayı künyeden kaldırır; kayıt ve diskteki dosya silinmez.</summary>
    Task RemoveAsync(Guid id);
}
