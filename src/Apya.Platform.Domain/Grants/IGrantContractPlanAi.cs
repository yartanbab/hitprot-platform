using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Grants;

/// <summary>
/// Sözleşme metninden proje planı önerisi çıkaran okuyucu. Çekirdek bu arayüzü tanımlar, yapay zekâ modülü
/// uygular (bağımlılık yönü AI → çekirdek). Modül yüklü değilse kayıt yoktur; çağıran "kullanılamıyor" sayar.
///
/// <para>Dönen öneri HAMDIR: <see cref="GrantContractProposalCleaner"/>'dan geçmeden kullanılmaz. Kota ve
/// sağlayıcı hatası <see cref="Volo.Abp.BusinessException"/> olarak gelir.</para>
/// </summary>
public interface IGrantContractPlanAi
{
    /// <summary>Tutarlar belgede YAZDIĞI gibidir: ara toplam gösteren üst kalem alt kalemlerini içerir.</summary>
    Task<GrantContractProposal> ReadAsync(
        Guid fileId,
        GrantContractFileKind kind,
        IReadOnlyList<FirmDocumentPage> pages,
        CancellationToken cancellationToken = default);
}
