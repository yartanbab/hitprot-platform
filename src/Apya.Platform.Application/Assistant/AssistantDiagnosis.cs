using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Apya.Platform.Assistant.Dtos;
using Apya.Platform.Consents;
using Apya.Platform.Features;
using Apya.Platform.Localization;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Tenants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace Apya.Platform.Assistant;

/// <summary>Bir işi durduran kesin neden: açıklama satırları ve varsa çözümün ekranı.</summary>
public sealed record AssistantCause(List<string> Lines, AssistantActionDto? Action = null);

/// <summary>
/// "Neden yapamıyorum": işi GERÇEKTEN durduran nedeni bulur (APL-1271). Yeni kural yoktur; her denetim, işlemi
/// durduran kapının kullandığı kaynağa bakar: salt okunur hesap (ReadOnlyTenantMiddleware), izin ve paket
/// (<see cref="AccessDenialExplainer"/>), paket hakkı (MaxProjects / MaxUsers) ve yapay zekâ aktarım izni.
/// Neden bulunamazsa null döner; tahmin kesinmiş gibi söylenmez.
/// </summary>
public class AssistantDiagnosis : ITransientDependency
{
    private readonly AccessDenialExplainer _explainer;
    private readonly AiTransferConsentChecker _aiConsent;
    private readonly IAuthorizationService _authorization;
    private readonly IFeatureChecker _features;
    private readonly IRepository<Project, Guid> _projects;
    private readonly IRepository<IdentityUser, Guid> _users;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _user;
    private readonly IStringLocalizer<PlatformResource> _l;

    public AssistantDiagnosis(
        AccessDenialExplainer explainer,
        AiTransferConsentChecker aiConsent,
        IAuthorizationService authorization,
        IFeatureChecker features,
        IRepository<Project, Guid> projects,
        IRepository<IdentityUser, Guid> users,
        ICurrentTenant tenant,
        ICurrentUser user,
        IStringLocalizer<PlatformResource> localizer)
    {
        _explainer = explainer;
        _aiConsent = aiConsent;
        _authorization = authorization;
        _features = features;
        _projects = projects;
        _users = users;
        _tenant = tenant;
        _user = user;
        _l = localizer;
    }

    /// <summary>
    /// Salt okunur hesap önce gelir: o açıkken yetki ya da hak eklemek işi çözmez. Yetkisi olmayan kişiye
    /// paket hakkı ya da yapay zekâ izni anlatılmaz; onun ilk engeli yetkidir.
    /// </summary>
    public async Task<AssistantCause?> FindAsync(AssistantQuestion question)
    {
        var obstacle = AssistantObstacles.Of(question.Key);
        return (obstacle.ClosedWhenReadOnly ? await ReadOnlyAsync() : null)
               ?? await PermissionAsync(question.Permission)
               ?? await PermissionAsync(obstacle.Permissions)
               ?? await QuotaAsync(obstacle.Quota)
               ?? (obstacle.NeedsAiConsent ? await AiConsentAsync() : null);
    }

    public async Task<AssistantCause?> ReadOnlyAsync()
    {
        // Bürünen merkez kullanıcısı kapıdan muaftır (ReadOnlyTenantMiddleware ile aynı kural).
        if (_tenant.Id == null || _user.FindImpersonatorUserId() != null || !await _features.IsEnabledAsync(PlatformFeatures.ReadOnly))
        {
            return null;
        }

        return await WithPackageAsync(_l[PlatformDomainErrorCodes.SubscriptionReadOnly], "ReadOnly:Banner.AskAdmin");
    }

    /// <param name="permissions">Biri yeterlidir; hiçbiri yoksa ilki anlatılır.</param>
    public async Task<AssistantCause?> PermissionAsync(params IReadOnlyList<string?> permissions)
    {
        string? first = null;
        foreach (var permission in permissions)
        {
            if (permission == null || await _authorization.IsGrantedAsync(permission)) { return null; }
            first ??= permission;
        }

        if (first == null) { return null; }

        var denial = await _explainer.ExplainAsync(new[] { first });
        return denial.Reason switch
        {
            AccessDenialReason.Package => await WithPackageAsync(
                denial.ModuleDisplayName == null ? _l["AccessDenied:Package:Generic"] : _l["AccessDenied:Package", denial.ModuleDisplayName],
                "AccessDenied:Package:AskAdmin"),
            AccessDenialReason.HostOnly => Cause(_l["AccessDenied:HostOnly"]),
            AccessDenialReason.NotGranted => Cause(_l["Assistant:Why:NotGranted", denial.PermissionDisplayName!], _l["Assistant:Why:AskAdmin"]),
            _ => Cause(_l["Assistant:Why:NoAccess"], _l["Assistant:Why:AskAdmin"])
        };
    }

    private async Task<AssistantCause?> QuotaAsync(AssistantQuota quota)
    {
        if (quota == AssistantQuota.None || _tenant.Id == null) { return null; }

        var isProject = quota == AssistantQuota.Projects;
        var max = await _features.GetAsync<int>(isProject ? PlatformFeatures.MaxProjects : PlatformFeatures.MaxUsers);
        var used = isProject ? await _projects.GetCountAsync() : await _users.GetCountAsync();
        return used < max
            ? null
            : await WithPackageAsync(_l[isProject ? "Assistant:Why:Quota:Projects" : "Assistant:Why:Quota:Users", max, used], "AccessDenied:Package:AskAdmin");
    }

    private async Task<AssistantCause?> AiConsentAsync()
    {
        if (_tenant.Id is not { } tenantId || await _aiConsent.IsGrantedAsync(tenantId)) { return null; }

        return Cause(_l[PlatformDomainErrorCodes.AiTransferConsentRequired]) with
        {
            Action = await _authorization.IsGrantedAsync(PlatformPermissions.TenantSettings.Default)
                ? new AssistantActionDto { Label = _l["Assistant:Go:AiPermission"], Url = AssistantCatalog.Find("AiPermission")!.Url! }
                : null
        };
    }

    /// <summary>Çözümü paket olan neden: ekranı açabilene düğme, açamayana kime soracağı.</summary>
    private async Task<AssistantCause> WithPackageAsync(string reason, string askAdminKey)
        => await _authorization.IsGrantedAsync(PlatformPermissions.TenantSettings.Default)
            ? Cause(reason) with { Action = new AssistantActionDto { Label = _l["AccessDenied:ViewPackage"], Url = "/Subscription" } }
            : Cause(reason, _l[askAdminKey]);

    private static AssistantCause Cause(params string[] lines) => new(new List<string>(lines));
}
