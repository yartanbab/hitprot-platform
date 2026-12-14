using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Programın kurumdan alınan resmî dosyasının TEK sürümü (başvuru şablonu, rehber, rapor örneği).
///
/// <para>Yeni sürüm yeni satırdır, eskisi ve diskteki dosyası SİLİNMEZ: kabul edilmiş hibe dosyası
/// o günkü sürümle sürer. Dosyaya bağlanan kayıtlar <see cref="SeriesId"/> tutar, adı değil.</para>
/// </summary>
public class GrantProgramFile : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid GrantId { get; private set; }

    /// <summary>Aynı dosyanın bütün sürümlerinde ortak; ilk sürümün kimliğidir.</summary>
    public Guid SeriesId { get; private set; }
    public int VersionNo { get; private set; }

    public string Name { get; private set; } = null!;
    public GrantProgramFileKind Kind { get; private set; }

    /// <summary>Dosyanın gerektiği aşama; null = bütün aşamalar (rehber gibi).</summary>
    public GrantFilePhase? Phase { get; private set; }

    /// <summary>App_Data/uploads altındaki ad. /file/get bu dosyayı SUNMAZ; künye sayfası sunar.</summary>
    public string StoredFileName { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public string ContentHash { get; private set; } = null!;

    /// <summary>Kurumun sitesinde dosyanın bulunduğu sayfa.</summary>
    public string? SourceUrl { get; private set; }

    /// <summary>Yenisi yüklenince ya da dosya kaldırılınca false olur; serinin en çok bir güncel satırı vardır.</summary>
    public bool IsCurrent { get; private set; }

    protected GrantProgramFile() { }

    public GrantProgramFile(
        Guid id, Guid grantId, string name, GrantProgramFileKind kind, GrantFilePhase? phase, GrantProgramFileContent content)
        : base(id)
    {
        GrantId = grantId;
        SeriesId = id;
        VersionNo = 1;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), GrantProgramFileConsts.MaxNameLength).Trim();
        Kind = kind;
        Phase = phase;
        StoredFileName = Check.NotNullOrWhiteSpace(
            content.StoredFileName, nameof(content.StoredFileName), GrantProgramFileConsts.MaxStoredFileNameLength);
        OriginalFileName = Check.NotNullOrWhiteSpace(
            content.OriginalFileName, nameof(content.OriginalFileName), GrantProgramFileConsts.MaxOriginalFileNameLength);
        ContentHash = Check.NotNullOrWhiteSpace(
            content.ContentHash, nameof(content.ContentHash), GrantProgramFileConsts.ContentHashLength);
        SourceUrl = Check.Length(
            GrantSystem.NormalizeUrl(content.SourceUrl), nameof(content.SourceUrl), GrantProgramFileConsts.MaxSourceUrlLength);
        IsCurrent = true;
    }

    /// <summary>Aynı dosyanın yeni sürümü; bu satır güncelliğini yitirir.</summary>
    internal GrantProgramFile CreateNextVersion(Guid id, GrantProgramFileContent content)
    {
        if (!IsCurrent)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantProgramFileNotCurrent);
        }
        if (string.Equals(ContentHash, content.ContentHash, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantProgramFileUnchanged);
        }

        // Kaynak sayfası yeniden sorulmaz; verilmediyse öncekinden gelir.
        var next = new GrantProgramFile(
            id, GrantId, Name, Kind, Phase, content with { SourceUrl = content.SourceUrl ?? SourceUrl })
        {
            TenantId = TenantId,
            SeriesId = SeriesId,
            VersionNo = VersionNo + 1
        };
        IsCurrent = false;
        return next;
    }

    /// <summary>Dosya künyeden kalkar; satır ve diskteki dosya durur.</summary>
    public void Retire() => IsCurrent = false;
}

/// <summary>Diske yazılmış dosyanın sürüme özgü bilgisi.</summary>
public record GrantProgramFileContent(
    string StoredFileName, string OriginalFileName, string ContentHash, string? SourceUrl = null);
