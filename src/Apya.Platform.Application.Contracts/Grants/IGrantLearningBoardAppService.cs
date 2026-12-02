using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Host · Öneri karnesi: kurumların önerilere verdiği tepkinin okunur özeti. Ağırlıkları DEĞİŞTİRMEZ;
/// danışman bakar, gerekirse ağırlık ekranından kendisi ayarlar.
/// </summary>
public interface IGrantLearningBoardAppService : IApplicationService
{
    /// <param name="days">Pencere: 90, 180 ya da 365 gün (başka değer 180'e yuvarlanır).</param>
    Task<GrantLearningBoardDto> GetAsync(int days = 180);
}
