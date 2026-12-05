using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurumun yapay zekâ aktarım izni (<see cref="ConsentType.AiTransfer"/>): Kurumsal Veriler ekranında kurum
/// yöneticisi açar/kapatır. İzin kapalıyken kurumun hiçbir yapay zekâ isteği sağlayıcıya gitmez.
/// HTTP API olarak AÇILMAZ: IP ve tarayıcı bilgisi Web sınırında sunucuda yakalanır (rıza delili).
/// </summary>
public interface IAiTransferConsentAppService : IApplicationService
{
    Task<AiTransferConsentDto> GetMineAsync();

    Task<AiTransferConsentDto> SetMineAsync(SetAiTransferConsentInput input);
}

public class AiTransferConsentDto
{
    public bool Granted { get; set; }

    /// <summary>Son değişiklik; hiç karar verilmediyse null (izin kapalı).</summary>
    public DateTime? ChangedAt { get; set; }
}

public class SetAiTransferConsentInput
{
    public bool Granted { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
