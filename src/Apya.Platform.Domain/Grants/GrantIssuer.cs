using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe veren kurum. Host katalog verisidir (TenantId null). Adresleri kurumun bütün programlarında
/// geçerlidir; program aynı amaçlı kendi adresiyle bunu geçersiz kılar (<see cref="GrantSystemResolver"/>).
/// Ad benzersizliğini <see cref="GrantIssuerManager"/> korur.
/// </summary>
public class GrantIssuer : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public string Name { get; private set; } = null!;

    /// <summary>Eşitlik anahtarı (bkz. <see cref="GrantIssuerName"/>).</summary>
    public string NormalizedName { get; private set; } = null!;
    public GrantIssuerKind Kind { get; set; }
    public GrantIssuerOrigin Origin { get; private set; }

    /// <summary>Taramada ilk kez görüldü, merkez henüz onaylamadı. Programları yine kullanılır.</summary>
    public bool IsPendingApproval { get; private set; }

    public ICollection<GrantIssuerSystem> Systems { get; set; } = new List<GrantIssuerSystem>();

    protected GrantIssuer() { }

    internal GrantIssuer(Guid id, string name, GrantIssuerKind kind, GrantIssuerOrigin origin) : base(id)
    {
        SetName(name);
        Kind = kind;
        Origin = origin;
        IsPendingApproval = origin == GrantIssuerOrigin.Tarama;
    }

    internal void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name)).Trim();
        Check.Length(Name, nameof(name), GrantIssuerConsts.MaxNameLength);
        NormalizedName = GrantIssuerName.Normalize(Name);
    }

    public void Approve() => IsPendingApproval = false;
}
