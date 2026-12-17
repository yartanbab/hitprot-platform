using System.Collections.Generic;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe dosyası: başlık ve kendi sayfası olmayan bölümler. Firma da danışman da aynı uçları okur;
/// danışmana özel alanlar (<see cref="IGrantApplicationDetailAppService"/>) buraya girmez.
/// </summary>
public interface IGrantFileAppService : IApplicationService
{
    /// <summary>
    /// Firmanın bütün dosyaları; danışmanda bütün firmaların. Süreci açılmamış ilgi de bir dosyadır.
    /// Açık dosyalar önce, son tarihi yakın olan başta.
    /// </summary>
    Task<List<GrantFileListItemDto>> GetListAsync();

    Task<GrantFileHeaderDto> GetHeaderAsync(GrantFileKeyInput input);

    Task<GrantFileSummaryDto> GetSummaryAsync(GrantFileKeyInput input);

    Task<GrantFileIdeaDto> GetIdeaAsync(GrantFileKeyInput input);

    Task<GrantFileRecordDto> GetRecordAsync(GrantFileKeyInput input);

    Task<List<GrantFileRequirementDto>> GetRequirementsAsync(GrantFileKeyInput input);

    /// <summary>
    /// Süreç açılmadan karşı tarafa yazar. Mesaj süreç açılınca başvurunun yazışmasında kalır; süreç bu arada
    /// açıldıysa doğrudan oraya düşer.
    /// </summary>
    Task SendInterestMessageAsync(SendGrantInterestMessageInput input);
}
