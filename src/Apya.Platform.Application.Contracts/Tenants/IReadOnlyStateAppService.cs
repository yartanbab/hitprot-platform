using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Tenants;

/// <summary>
/// Salt okunur durumu. Paketim'den (TenantSettings izni) AYRI: şerit kurumun HER kullanıcısında
/// görünür, bu yüzden yalnız oturum ister.
/// </summary>
public interface IReadOnlyStateAppService : IApplicationService
{
    Task<ReadOnlyStateDto> GetAsync();
}
