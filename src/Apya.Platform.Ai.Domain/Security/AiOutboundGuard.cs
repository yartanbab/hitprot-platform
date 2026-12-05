using System;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Ai.Security;

/// <summary>
/// Yapay zekâ sağlayıcısına giden HER isteğin geçtiği kapı (12-04 kararı, Faz 5). <c>AiGateway</c> tek
/// <see cref="IAiProvider"/> kaydı olduğu için bütün yapay zekâ akışları buradan geçer.
///
/// <list type="number">
/// <item><b>Rıza:</b> kurum bağlamında (<c>CurrentTenant.Id</c> dolu) istek, kurumun yapay zekâ aktarım
/// izni (<see cref="ConsentType.AiTransfer"/>) yoksa sağlayıcıya HİÇ gitmez. Host işleri (ör. hibe
/// kaynağı taraması) kurum verisi taşımaz, muaftır.</item>
/// <item><b>Maskeleme:</b> e-posta, telefon, TCKN ve IBAN yer tutucuya çevrilir, yanıtta geri konur
/// (<see cref="PersonalDataMask"/>). <see cref="PersonalDataMask.Suppress"/> kapsamındaki çağrılar muaftır.</item>
/// </list>
/// </summary>
public class AiOutboundGuard : ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly AiTransferConsentChecker _consentChecker;

    public AiOutboundGuard(ICurrentTenant currentTenant, AiTransferConsentChecker consentChecker)
    {
        _currentTenant = currentTenant;
        _consentChecker = consentChecker;
    }

    public async Task<AiCompletionResult> RunAsync(
        string systemPrompt,
        string userMessage,
        Func<string, string, Task<AiCompletionResult>> send)
    {
        if (_currentTenant.Id is { } tenantId && !await _consentChecker.IsGrantedAsync(tenantId))
        {
            throw new AiProviderException(
                PlatformDomainErrorCodes.AiTransferConsentRequired,
                "Yapay zekâ özellikleri kurumunuzda kapalı: kurum yöneticisi Kurumsal Veriler ekranından yapay zekâ aktarım iznini vermeli.");
        }

        if (PersonalDataMask.IsSuppressed)
        {
            return await send(systemPrompt, userMessage);
        }

        var mask = new PersonalDataMask();
        var result = await send(mask.Apply(systemPrompt), mask.Apply(userMessage));
        if (mask.Count == 0)
        {
            return result;
        }

        return new AiCompletionResult
        {
            Response = mask.Restore(result.Response),
            InputTokens = result.InputTokens,
            OutputTokens = result.OutputTokens,
            Duration = result.Duration
        };
    }
}
