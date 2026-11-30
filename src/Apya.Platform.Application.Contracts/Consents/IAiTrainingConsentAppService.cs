using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Consents;

/// <summary>
/// Kurumun yapay zekâ geliştirme izni (<see cref="ConsentType.AiTraining"/>): Kurumsal Veriler ekranında
/// kurum yöneticisi açar/kapatır. HTTP API olarak AÇILMAZ: IP ve tarayıcı bilgisi Web sınırında sunucuda
/// yakalanır (rıza delili).
/// </summary>
public interface IAiTrainingConsentAppService : IApplicationService
{
    Task<AiTrainingConsentDto> GetMineAsync();

    /// <summary>İzni açar ya da kapatır. Kapatınca kurumun bu amaçla tutulan kayıtları silinir.</summary>
    Task<AiTrainingConsentDto> SetMineAsync(SetAiTrainingConsentInput input);
}

public class AiTrainingConsentDto
{
    public bool Granted { get; set; }

    /// <summary>Son değişiklik; hiç karar verilmediyse null (izin kapalı).</summary>
    public DateTime? ChangedAt { get; set; }
}

public class SetAiTrainingConsentInput
{
    public bool Granted { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}
