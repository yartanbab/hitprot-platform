using System;
using System.Threading.Tasks;
using Apya.Platform.Localization;
using Apya.Platform.Notifications;
using Microsoft.Extensions.Localization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Localization;

namespace Apya.Platform.Grants;

/// <summary>
/// Günlük kaynak taramasının özetini host'un hibe ekibine bildirir: kaç kaynak tarandı, kaçı otomatik
/// yayınlandı, kaç taslak onay bekliyor, kaç kaynak hatalı. Tarama sessiz çalıştığı için ekip ancak
/// konsolu açınca görüyordu; otomatik yayınla birlikte ne yayına girdiğinin günlük izi de budur.
///
/// <para>Günde bir kez (tarih anahtarı). Taranacak kaynak yoksa gönderilmez.</para>
/// </summary>
public class GrantScrapeDigestSender : DomainService
{
    /// <summary>PlatformPermissions.Grants.ManageCatalog (onay künye iznindedir) — Domain sabite başvuramaz; değer eşitliği testle kilitli.</summary>
    public const string RecipientPermission = "Platform.Grants.ManageCatalog";

    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly NotificationManager _notificationManager;
    private readonly PermittedUserFinder _permittedUsers;
    private readonly IStringLocalizer<PlatformResource> _l;

    public GrantScrapeDigestSender(
        IRepository<GrantCall, Guid> callRepo,
        NotificationManager notificationManager,
        PermittedUserFinder permittedUsers,
        IStringLocalizer<PlatformResource> l)
    {
        _callRepo = callRepo;
        _notificationManager = notificationManager;
        _permittedUsers = permittedUsers;
        _l = l;
    }

    /// <summary>Host bağlamında çağrılmalı. Döner: bildirim alan kullanıcı sayısı.</summary>
    public async Task<int> SendAsync(GrantScrapeSummary summary, DateTime now)
    {
        if (summary.SourceCount == 0)
        {
            return 0;
        }

        var recipients = await _permittedUsers.WithPermissionAsync(
            await _permittedUsers.ActiveUserIdsAsync(), RecipientPermission);
        if (recipients.Count == 0)
        {
            return 0;
        }

        // Bugünkü değil TOPLAM bekleyen: dünden kalan taslak da onay bekler.
        var pending = await _callRepo.CountAsync(c => c.Origin == GrantCallOrigin.Kazima && c.Status == GrantCallStatus.Taslak);

        string title, body;
        using (CultureHelper.Use("tr"))
        {
            title = _l["Grants:ScrapeDigest:Title"].Value;
            body = _l["Grants:ScrapeDigest:Body", summary.SourceCount, summary.PublishedCount,
                summary.NewDraftCount - summary.PublishedCount, summary.FailedCount, pending].Value;
            if (summary.QuotaHit)
            {
                body += " " + _l["Grants:ScrapeDigest:QuotaHit"].Value;
            }
        }

        var onceKey = $"{(int)NotificationType.GrantScrapeDigest}:GrantScrape:{now:yyyyMMdd}";
        var sent = 0;
        foreach (var userId in recipients)
        {
            if (await _notificationManager.PublishOnceAsync(userId, onceKey, title, body, NotificationType.GrantScrapeDigest))
            {
                sent++;
            }
        }
        return sent;
    }
}
