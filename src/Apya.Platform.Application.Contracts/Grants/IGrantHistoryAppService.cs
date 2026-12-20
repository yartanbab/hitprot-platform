using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Program geçmişi (yalnız merkez): veri setinin aktarımı, katalogla eşleme ve boş künye alanlarına öneri.
/// Firma özeti çağrı ayrıntısında okur (<see cref="GrantCallDetailDto.WinnerHistory"/>).
/// </summary>
public interface IGrantHistoryAppService : IApplicationService
{
    Task<GrantHistoryBoardDto> GetBoardAsync();

    /// <summary>Programın eşlendiği geçmiş; eşlenmemişse null.</summary>
    Task<GrantProgramHistoryDto?> FindForProgramAsync(Guid grantId);

    /// <summary>Veri setinin yeni sürümü. Eşlemeler korunur; bozuk dosya hiçbir şeyi değiştirmez.</summary>
    Task<GrantHistoryImportDto> ImportAsync(ImportGrantHistoryInput input);

    Task LinkAsync(Guid grantId, Guid historyProgramId);

    /// <summary>"Bakıldı, veri setinde karşılığı yok."</summary>
    Task MarkNoMatchAsync(Guid grantId);

    /// <summary>Kararı geri alır; program yeniden "Bekliyor" olur.</summary>
    Task UnlinkAsync(Guid grantId);

    /// <summary>Öneriyi künyeye yazar. Alan bu arada doldurulduysa dokunmaz.</summary>
    Task ApplySuggestionAsync(Guid grantId, GrantHistoryField field);

    Task DismissSuggestionAsync(Guid grantId, GrantHistoryField field);
}
