using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Notifications;
using Apya.Platform.Permissions;
using Shouldly;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.PermissionManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>
/// Günlük tarama özeti host'un hibe ekibine (Grants.ManageCatalog) günde BİR KEZ gider; sayıları ve onay
/// bekleyen toplam taranmış taslağı yazar, kota dolduysa söyler. Kaynak taranmadıysa gitmez.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantScrapeDigest_Tests : PlatformEntityFrameworkCoreTestBase
{
    private static readonly DateTime Today = new(2026, 12, 3, 9, 0, 0);

    private GrantScrapeDigestSender Sender => GetRequiredService<GrantScrapeDigestSender>();

    [Fact]
    public void Izin_adi_PlatformPermissions_ile_ayni()
        => GrantScrapeDigestSender.RecipientPermission.ShouldBe(PlatformPermissions.Grants.ManageCatalog);

    [Fact]
    public async Task Ozet_hibe_ekibine_gunde_bir_kez_gider()
    {
        var team = await HostUserAsync(canEdit: true);
        var other = await HostUserAsync(canEdit: false);
        await ScrapedDraftAsync();
        var pending = await WithUnitOfWorkAsync(() => GetRequiredService<IRepository<GrantCall, Guid>>()
            .CountAsync(c => c.Origin == GrantCallOrigin.Kazima && c.Status == GrantCallStatus.Taslak));
        var summary = new GrantScrapeSummary(5, 3, 1, 1, 4) { PublishedCount = 1, QuotaHit = true };

        await WithUnitOfWorkAsync(() => Sender.SendAsync(summary, Today));
        await WithUnitOfWorkAsync(() => Sender.SendAsync(summary, Today.AddHours(3)));

        var received = await NotificationsAsync(team);
        received.Count.ShouldBe(1, "aynı gün ikinci özet gitmez");
        received[0].Title.ShouldBe("Günlük hibe taraması");
        received[0].Body.ShouldBe(
            $"5 kaynak tarandı: 1 çağrı otomatik yayınlandı, 3 yeni taslak oluştu, 1 kaynak hata verdi. Onayınızı bekleyen taranmış taslak: {pending}. " +
            "Günlük yapay zekâ kotası doldu; kalan kaynaklar yarın taranacak.");
        (await NotificationsAsync(other)).ShouldBeEmpty("hibe düzenleme izni olmayan özet almaz");

        await WithUnitOfWorkAsync(() => Sender.SendAsync(summary, Today.AddDays(1)));
        (await NotificationsAsync(team)).Count.ShouldBe(2, "ertesi gün yeni özet");
    }

    [Fact]
    public async Task Taranacak_kaynak_yoksa_ozet_gitmez()
    {
        var team = await HostUserAsync(canEdit: true);

        var sent = await WithUnitOfWorkAsync(() => Sender.SendAsync(new GrantScrapeSummary(0, 0, 0, 0, 0), Today));

        sent.ShouldBe(0);
        (await NotificationsAsync(team)).ShouldBeEmpty();
    }

    private async Task<Guid> HostUserAsync(bool canEdit)
    {
        var id = Guid.NewGuid();
        var suffix = id.ToString("N")[..8];
        await WithUnitOfWorkAsync(async () =>
        {
            await GetRequiredService<IIdentityUserRepository>().InsertAsync(
                new IdentityUser(id, "ekip-" + suffix, $"ekip-{suffix}@apya.test"), autoSave: true);
            if (canEdit)
            {
                await GetRequiredService<IPermissionGrantRepository>().InsertAsync(new PermissionGrant(
                    Guid.NewGuid(), PlatformPermissions.Grants.ManageCatalog,
                    UserPermissionValueProvider.ProviderName, id.ToString()), autoSave: true);
            }
        });
        return id;
    }

    private Task ScrapedDraftAsync()
        => WithUnitOfWorkAsync(async () =>
        {
            var grant = new Grant(Guid.NewGuid(), "Taranmış Program", "Test Kurumu", 0m, 0);
            await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
            await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(
                new GrantCall(Guid.NewGuid(), grant.Id, "2027/1", GrantCallStatus.Taslak) { Origin = GrantCallOrigin.Kazima },
                autoSave: true);
        });

    private Task<System.Collections.Generic.List<Notification>> NotificationsAsync(Guid userId)
        => WithUnitOfWorkAsync(() => GetRequiredService<IRepository<Notification, Guid>>()
            .GetListAsync(n => n.UserId == userId && n.Type == NotificationType.GrantScrapeDigest));
}
