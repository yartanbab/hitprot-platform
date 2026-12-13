using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Assistant;

/// <summary>
/// Apya Asistan (APL-1223): soruyu hazır sorularla eşleştirir. Soru sistem dışına çıkmaz ve bu aşamada
/// kaydedilmez. Her soruya bir karşılık döner (bkz. <see cref="AssistantOutcome"/>).
/// </summary>
public interface IAssistantAppService : IApplicationService
{
    /// <summary>Panelin açılış önerileri; bulunulan sayfanın soruları önce gelir.</summary>
    Task<AssistantReplyDto> GetStartAsync(string? page);

    Task<AssistantReplyDto> AskAsync(AskAssistantInput input);

    /// <summary>Önerilen bir soruya tıklandığında o sorunun cevabı.</summary>
    Task<AssistantReplyDto> GetAnswerAsync(string key);
}
