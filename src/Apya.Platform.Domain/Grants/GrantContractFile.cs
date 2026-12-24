using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Sözleşme ya da eki. Başvurunun evrak listesine GİRMEZ: o liste programın başvuru şartlarıdır ve
/// gönderimden sonra kilitlenir.
/// </summary>
public class GrantContractFile : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid GrantContractId { get; private set; }
    public GrantContractFileKind Kind { get; private set; }
    public string StoredFileName { get; private set; } = null!;
    public string OriginalFileName { get; private set; } = null!;
    public long SizeBytes { get; private set; }

    /// <summary>Kopya: danışman host kullanıcısıdır, kurum onun kullanıcı kaydını okuyamaz.</summary>
    public string UploaderName { get; private set; } = null!;

    // Yapay zekâ okuması arka planda koşar; öneriler kullanıcı taslağa alana kadar burada bekler.
    public GrantContractFileReadStatus ReadStatus { get; private set; }
    public DateTime? ReadRequestedAt { get; private set; }
    public Guid? ReadRequestedByUserId { get; private set; }
    public int? PageCount { get; private set; }

    /// <summary>Belge okuma sınırından uzundu; kalanı okunmadı.</summary>
    public bool IsTruncated { get; private set; }
    public string? ReadError { get; private set; }
    public string? ProposalJson { get; private set; }

    protected GrantContractFile() { }

    internal GrantContractFile(
        Guid id, Guid? tenantId, Guid grantContractId, GrantContractFileKind kind,
        string storedFileName, string originalFileName, long sizeBytes, string uploaderName) : base(id)
    {
        TenantId = tenantId;
        GrantContractId = grantContractId;
        Kind = kind;
        StoredFileName = Check.NotNullOrWhiteSpace(storedFileName, nameof(storedFileName), GrantContractConsts.MaxFileNameLength);
        OriginalFileName = Check.NotNullOrWhiteSpace(originalFileName, nameof(originalFileName), GrantContractConsts.MaxFileNameLength);
        SizeBytes = sizeBytes;
        UploaderName = Check.NotNullOrWhiteSpace(uploaderName, nameof(uploaderName), GrantContractConsts.MaxUserNameLength);
    }

    /// <summary>Belgeden okunan öneriler; okunmadıysa null.</summary>
    public GrantContractProposal? GetProposal()
        => ReadStatus == GrantContractFileReadStatus.Okundu ? GrantContractProposal.Parse(ProposalJson) : null;

    /// <summary>Okuma istenebilir mi: okunmuş belge yeniden okunmaz, süren okuma ancak yarıda kaldıysa.</summary>
    public bool CanRequestRead(DateTime now)
        => ReadStatus != GrantContractFileReadStatus.Okundu
           && (ReadStatus != GrantContractFileReadStatus.Okunuyor
               || ReadRequestedAt < now.AddMinutes(-GrantContractConsts.ReadTimeoutMinutes));

    internal void RequestRead(Guid userId, DateTime now)
    {
        if (!CanRequestRead(now))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractReadNotAllowed);
        }
        ReadStatus = GrantContractFileReadStatus.Okunuyor;
        ReadRequestedAt = now;
        ReadRequestedByUserId = userId;
        ReadError = null;
    }

    public void CompleteRead(GrantContractProposal proposal, int? pageCount, bool isTruncated)
    {
        ReadStatus = GrantContractFileReadStatus.Okundu;
        PageCount = pageCount;
        IsTruncated = isTruncated;
        ReadError = null;
        SetProposal(proposal);
    }

    /// <summary>Okuma sonuçsuz bitti. Metin değil hata KODU saklanır; ekranda kullanıcının dilinde yazılır.</summary>
    public void FailRead(GrantContractFileReadStatus status, string errorCode)
    {
        ReadStatus = status;
        ReadError = errorCode;
    }

    internal void SetProposal(GrantContractProposal proposal) => ProposalJson = proposal.ToJson();
}
