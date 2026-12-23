using System;
using System.Threading.Tasks;
using Apya.Platform.Grants.Dtos;
using Volo.Abp.Application.Services;

namespace Apya.Platform.Grants;

/// <summary>
/// Sözleşmeden proje planı: sözleşme ve ekleri, plan taslağı, onayla projenin kurulması. Firma da danışman da
/// yazar ve onaylar. Dosya baytlarını hibe dosyası sayfası yazar ve okur.
/// </summary>
public interface IGrantContractAppService : IApplicationService
{
    /// <summary>Dosyanın sözleşme kaydı; henüz açılmadıysa boş taslak döner (kayıt yazılmaz).</summary>
    Task<GrantContractDto> GetAsync(Guid applicationId);

    /// <summary>Sözleşme bilgilerini ve plan taslağını bütün olarak kaydeder. Projeye hiçbir şey yazılmaz.</summary>
    Task<GrantContractDto> SaveAsync(SaveGrantContractInput input);

    /// <summary>Yalnız plan satırlarını değiştirir (Excel'den alma); sözleşme bilgileri ve kalınan adım aynı kalır.</summary>
    Task<GrantContractDto> ReplacePlanAsync(Guid applicationId, GrantContractPlanDto plan, string? concurrencyStamp);

    /// <summary>Planı onaylar ve projeyi kurar; ikisi tek işlemdir.</summary>
    Task<GrantContractApprovalResultDto> ApproveAsync(ApproveGrantContractInput input);

    /// <summary>Yüklenmiş belgeyi yapay zekâya okutur; okuma arka planda sürer, sonucu dosyanın kaydında belirir.</summary>
    Task<GrantContractDto> RequestReadAsync(RequestGrantContractReadInput input);

    /// <summary>
    /// Belgeden okunan önerinin bir bölümünü karara bağlar: seçilenler taslağa eklenir. Görevler, bütçe
    /// kalemleri karara bağlanmadan onaylanamaz.
    /// </summary>
    Task<GrantContractDto> DecideProposalAsync(DecideGrantContractProposalInput input);

    /// <summary>
    /// Diske yazılmış dosyayı sözleşmeye ekler. Sözleşme, bütçe eki ve iş planı, kurumda yapay zekâ açıksa
    /// kendiliğinden okunmaya başlar.
    /// </summary>
    Task<GrantContractDto> RegisterFileAsync(RegisterGrantContractFileInput input);

    /// <summary>İndirilecek dosya.</summary>
    Task<GrantDocumentFileRefDto> GetFileRefAsync(Guid fileId);

    /// <summary>Dosyayı taslaktan çıkarır; diskteki kopyasını çağıran siler.</summary>
    Task<GrantDocumentFileRefDto> RemoveFileAsync(Guid fileId, string? concurrencyStamp);
}
