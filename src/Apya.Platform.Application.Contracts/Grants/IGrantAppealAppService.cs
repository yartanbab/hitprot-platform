using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// 6b · Kurum kararı ve itiraz. Kararı iki taraf da girer; firma itirazı gönderir, madde
/// görüşlerini danışman yazar.
/// </summary>
public interface IGrantAppealAppService : IApplicationService
{
    Task<GrantAppealConsoleDto> GetAsync(Guid applicationId);

    /// <summary>
    /// Kurum kararını kaydeder ya da düzeltir; aşama hemen ilerler. Firma, danışmanın girdiği ya da
    /// onayladığı kararı değiştiremez.
    /// </summary>
    Task<GrantAppealConsoleDto> SaveDecisionAsync(SaveGrantDecisionInput input);

    /// <summary>Danışman, firmanın girdiği kararı onaylar.</summary>
    Task<GrantAppealConsoleDto> ConfirmDecisionAsync(Guid applicationId);

    /// <summary>Firma, girdiği karar için danışmandan onay ister.</summary>
    Task<GrantAppealConsoleDto> RequestDecisionConfirmationAsync(Guid applicationId);

    Task<GrantAppealConsoleDto> AddItemAsync(AddGrantAppealItemInput input);
    Task<GrantAppealConsoleDto> SaveOpinionAsync(SaveGrantAppealOpinionInput input);

    /// <summary>İtiraz dosyasını gönderir; itiraza konu en az bir madde şart.</summary>
    Task<GrantAppealConsoleDto> SubmitAppealAsync(Guid applicationId);

    /// <summary>Kurumun itiraza verdiği yanıt — istatistikleri bu besler.</summary>
    Task<GrantAppealConsoleDto> ResolveAppealAsync(Guid applicationId, bool accepted);

    /// <summary>
    /// Kurum itirazı kabul etti: kararı (Onaylandı / Kısmi onay), aşamayı ve onaylanan tutarı
    /// birlikte günceller; başvuru yeniden canlanır.
    /// </summary>
    Task<GrantAppealConsoleDto> AcceptAppealAsync(AcceptGrantAppealInput input);
}
