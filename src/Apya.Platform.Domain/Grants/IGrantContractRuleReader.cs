using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Apya.Platform.Grants;

/// <summary>
/// Belgeyi dış yapay zekâya göndermeden, bilinen bir kurum şablonunun kurallarıyla okuyan iç okuyucu.
/// <see cref="IGrantContractPlanAi"/>'den ÖNCE denenir; henüz uygulayan sınıf yok, kayıt olmadıkça akış değişmez.
///
/// <para>Dönen öneri HAMDIR ve yapay zekânınkiyle aynı kurallara uyar (tutar belgede yazdığı gibi, satırda alıntı).
/// Okuma isteği hâlâ yapay zekâ izni/rızası kapısından geçer: iç okuyucu tek başına yeterli olunca
/// <c>GrantContractAppService.GetAiBlockAsync</c> da gözden geçirilmeli.</para>
/// </summary>
public interface IGrantContractRuleReader
{
    /// <summary>Şablonu tanımıyorsa null döner; belge o zaman sıradaki okuyucuya geçer.</summary>
    /// <param name="content">Dosyanın kendisi: tablo okumak için kelimelerin sayfadaki yeri gerekir, düz metin yetmez.</param>
    Task<GrantContractProposal?> TryReadAsync(
        GrantContractFileKind kind,
        string fileName,
        Stream content,
        IReadOnlyList<FirmDocumentPage> pages,
        CancellationToken cancellationToken = default);
}
