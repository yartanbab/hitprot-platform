using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Accounts;
using Apya.Platform.Identity;
using Microsoft.Extensions.Localization;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Localization;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Identity;

/// <summary>
/// E-posta host + bütün yaşayan kiracılarda tekil (Faz 4, 12-04). Yeni müşteri / davet / protokol
/// kapıları zaten bakıyordu; kullanıcı yönetimi ve profil bakmıyordu. Kuraldan önce açılmış çakışan
/// hesaplara dokunulmaz: e-postası değişmedikçe kaydedebilirler, DbMigrator onları yalnız raporlar.
/// </summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class UniqueEmail_Tests : PlatformEntityFrameworkCoreTestBase
{
    private static string NewEmail(string prefix) => prefix + Guid.NewGuid().ToString("N")[..8] + "@ornek.com";

    private async Task<Guid> CreateTenantAsync()
    {
        var tenant = await WithUnitOfWorkAsync(async () =>
        {
            var t = await GetRequiredService<ITenantManager>().CreateAsync("eposta-" + Guid.NewGuid().ToString("N")[..8]);
            return await GetRequiredService<ITenantRepository>().InsertAsync(t, autoSave: true);
        });
        return tenant.Id;
    }

    private Task DeleteTenantAsync(Guid tenantId)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var repo = GetRequiredService<ITenantRepository>();
            await repo.DeleteAsync(await repo.GetAsync(tenantId), autoSave: true);
        });
    }

    private Task<Microsoft.AspNetCore.Identity.IdentityResult> CreateUserAsync(Guid? tenantId, string email)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantId))
            {
                var user = new IdentityUser(Guid.NewGuid(), "k" + Guid.NewGuid().ToString("N")[..10], email, tenantId);
                return await GetRequiredService<IdentityUserManager>().CreateAsync(user);
            }
        });
    }

    /// <summary>Kuraldan önce açılmış çakışan hesabı canlandırır: doğrulayıcıyı atlayarak depoya yazar.</summary>
    private Task<IdentityUser> InsertLegacyUserAsync(Guid? tenantId, string email)
    {
        return WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantId))
            {
                var user = new IdentityUser(Guid.NewGuid(), "k" + Guid.NewGuid().ToString("N")[..10], email, tenantId);
                return await GetRequiredService<IRepository<IdentityUser, Guid>>().InsertAsync(user, autoSave: true);
            }
        });
    }

    [Fact]
    public async Task Baska_kiracidaki_eposta_kullanilamaz()
    {
        var email = NewEmail("ortak");
        (await CreateUserAsync(await CreateTenantAsync(), email)).Succeeded.ShouldBeTrue();

        // Büyük/küçük harf farkı kuralı aşamaz.
        var result = await CreateUserAsync(await CreateTenantAsync(), email.ToUpperInvariant());

        result.Succeeded.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("DuplicateEmail");
    }

    [Fact]
    public async Task Host_epostasi_kiracida_kullanilamaz()
    {
        var email = NewEmail("host");
        (await CreateUserAsync(null, email)).Succeeded.ShouldBeTrue();

        var result = await CreateUserAsync(await CreateTenantAsync(), email);

        result.Succeeded.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem().Code.ShouldBe("DuplicateEmail");
    }

    [Fact]
    public async Task Ayni_kiracida_cakisma_tek_mesaj_verir()
    {
        var tenantId = await CreateTenantAsync();
        var email = NewEmail("ayni");
        (await CreateUserAsync(tenantId, email)).Succeeded.ShouldBeTrue();

        var result = await CreateUserAsync(tenantId, email);

        result.Errors.Count(e => e.Code == "DuplicateEmail").ShouldBe(1);
    }

    [Fact]
    public async Task Mesaj_turkce_ve_adresin_varligini_soylemez()
    {
        using (CultureHelper.Use("tr"))
        {
            GetRequiredService<IStringLocalizer<IdentityResource>>()["Volo.Abp.Identity:DuplicateEmail"].Value
                .ShouldBe("Bu e-posta adresi kullanılamaz.");
        }
    }

    /// <summary>
    /// 🔑 Eski çakışan hesap kilitlenmez: girişte, profilde, kilitlenme sayacında her kayıt
    /// doğrulayıcıdan geçer. E-posta değişmiyorsa kural işlemez.
    /// </summary>
    [Fact]
    public async Task Epostasi_degismeyen_eski_cakisan_hesap_guncellenebilir()
    {
        var email = NewEmail("eski");
        await InsertLegacyUserAsync(await CreateTenantAsync(), email);
        var tenantId = await CreateTenantAsync();
        var legacy = await InsertLegacyUserAsync(tenantId, email);

        var result = await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantId))
            {
                var manager = GetRequiredService<IdentityUserManager>();
                var user = await manager.GetByIdAsync(legacy.Id);
                user.Name = "Yeni Ad";
                return await manager.UpdateAsync(user);
            }
        });

        result.Succeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Epostayi_baska_kiracidaki_adrese_cevirmek_reddedilir()
    {
        var taken = NewEmail("alinmis");
        (await CreateUserAsync(await CreateTenantAsync(), taken)).Succeeded.ShouldBeTrue();
        var tenantId = await CreateTenantAsync();
        var own = NewEmail("kendi");
        (await CreateUserAsync(tenantId, own)).Succeeded.ShouldBeTrue();

        // ABP'nin SetEmailAsync'i hatayı döndürmez, fırlatır (kullanıcı yönetimi / profil bu yolu kullanır).
        var exception = await Should.ThrowAsync<AbpIdentityResultException>(() => WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<ICurrentTenant>().Change(tenantId))
            {
                var manager = GetRequiredService<IdentityUserManager>();
                var user = await manager.FindByEmailAsync(own);
                return await manager.SetEmailAsync(user!, taken);
            }
        }));

        exception.IdentityResult.Errors.ShouldHaveSingleItem().Code.ShouldBe("DuplicateEmail");
    }

    /// <summary>Silinmiş kiracının kullanıcısı giriş yapamaz; adresini rezerve etmemeli — iki kapıda da.</summary>
    [Fact]
    public async Task Silinmis_kiracinin_epostasi_yeniden_kullanilabilir()
    {
        var email = NewEmail("yetim");
        var deleted = await CreateTenantAsync();
        (await CreateUserAsync(deleted, email)).Succeeded.ShouldBeTrue();
        await DeleteTenantAsync(deleted);

        (await WithUnitOfWorkAsync(() => GetRequiredService<RegisteredEmailChecker>().IsRegisteredAsync(email)))
            .ShouldBeFalse();
        (await CreateUserAsync(await CreateTenantAsync(), email)).Succeeded.ShouldBeTrue();
    }

    /// <summary>🔴 Rapor çakışmayı SAYAR ama hiçbir hesaba dokunmaz (12-04 kararı).</summary>
    [Fact]
    public async Task Rapor_cakismayi_sayar_hesaplara_dokunmaz()
    {
        var email = NewEmail("rapor");
        var first = await InsertLegacyUserAsync(await CreateTenantAsync(), email);
        var second = await InsertLegacyUserAsync(await CreateTenantAsync(), email);

        var count = await WithUnitOfWorkAsync(() => GetRequiredService<DuplicateEmailReporter>().ReportAsync());

        count.ShouldBeGreaterThanOrEqualTo(1);
        var emails = await WithUnitOfWorkAsync(async () =>
        {
            using (GetRequiredService<Volo.Abp.Data.IDataFilter<IMultiTenant>>().Disable())
            {
                var repo = GetRequiredService<IRepository<IdentityUser, Guid>>();
                return new[] { (await repo.GetAsync(first.Id)).Email, (await repo.GetAsync(second.Id)).Email };
            }
        });
        emails.ShouldAllBe(e => e == email);
    }

    [Fact]
    public void Rapor_adresi_maskeler()
    {
        DuplicateEmailReporter.Mask("AHMET.YILMAZ@FIRMA.COM").ShouldBe("ah***@firma.com");
        DuplicateEmailReporter.Mask("A@B.COM").ShouldBe("a***@b.com");
    }
}
