using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>Başvurunun, yürütmenin ya da raporun yapıldığı dış sistem; kurumda ve programda aynı alanları taşır.</summary>
public abstract class GrantSystem : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public GrantSystemPurpose Purpose { get; private set; }
    public string Name { get; private set; } = null!;

    /// <summary>Boş olabilir: sistemin adı biliniyor, adresi henüz girilmedi.</summary>
    public string? Url { get; private set; }

    protected GrantSystem() { }

    protected GrantSystem(Guid id, GrantSystemPurpose purpose, string name, string? url) : base(id)
    {
        Update(purpose, name, url);
    }

    public void Update(GrantSystemPurpose purpose, string name, string? url)
    {
        Purpose = purpose;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), GrantIssuerConsts.MaxSystemNameLength).Trim();

        Url = Check.Length(NormalizeUrl(url), nameof(url), GrantIssuerConsts.MaxSystemUrlLength);
    }

    /// <summary>Adres bağlantı olarak basılır; http dışındaki şema (javascript: gibi) kabul edilmez.</summary>
    internal static string? NormalizeUrl(string? url)
    {
        url = string.IsNullOrWhiteSpace(url) ? null : url.Trim();
        if (url != null && !(Uri.TryCreate(url, UriKind.Absolute, out var uri)
                             && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantSystemUrlInvalid);
        }
        return url;
    }
}

/// <summary>Kurumun bütün programlarında geçerli adres.</summary>
public class GrantIssuerSystem : GrantSystem
{
    public Guid IssuerId { get; private set; }

    protected GrantIssuerSystem() { }

    public GrantIssuerSystem(Guid id, Guid issuerId, GrantSystemPurpose purpose, string name, string? url)
        : base(id, purpose, name, url)
    {
        IssuerId = issuerId;
    }

    /// <summary>Kurum birleştirmede adres kalan kuruma geçer.</summary>
    internal void MoveTo(Guid issuerId) => IssuerId = issuerId;
}

/// <summary>Yalnız bu programda geçerli adres.</summary>
public class GrantProgramSystem : GrantSystem
{
    public Guid GrantId { get; private set; }

    protected GrantProgramSystem() { }

    public GrantProgramSystem(Guid id, Guid grantId, GrantSystemPurpose purpose, string name, string? url)
        : base(id, purpose, name, url)
    {
        GrantId = grantId;
    }
}
