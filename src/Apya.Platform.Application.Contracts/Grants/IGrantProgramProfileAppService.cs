using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Program künyesi (okuma). Yazma yok: alanlar <see cref="IGrantParameterAppService"/> ile güncellenir.
/// </summary>
public interface IGrantProgramProfileAppService : IApplicationService
{
    /// <summary>
    /// Künyenin tamamı. Firma yalnız başvuruya açık dönemi olan ya da kendi dosyası bulunan programı
    /// okuyabilir; diğerleri "bulunamadı" olur. Parametrenin adı `id` kalır: adrese girer ve listenin ucundan ayrılır.
    /// </summary>
    Task<GrantProgramProfileDto> GetAsync(Guid id);

    /// <summary>Katalogdaki bütün programlar, kuruma ve ada göre sıralı. Yalnız merkez.</summary>
    Task<List<GrantProgramListItemDto>> GetListAsync();
}
