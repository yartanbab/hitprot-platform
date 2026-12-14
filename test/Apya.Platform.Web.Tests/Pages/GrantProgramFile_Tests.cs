using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Program dosyaları: merkez yükler, firma yalnız okuyabildiği programın güncel dosyasını indirir.</summary>
public class GrantProgramFile_Tests : PlatformWebTestBase
{
    private async Task<(Guid GrantId, Guid TenantId)> SetupAsync(GrantCallStatus status = GrantCallStatus.Acik)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Dosya-" + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var grant = new Grant(Guid.NewGuid(), "Dosyali program", "Dosya Kurumu", 0m, 0);
        await GetRequiredService<IRepository<Grant, Guid>>().InsertAsync(grant, autoSave: true);
        var call = new GrantCall(Guid.NewGuid(), grant.Id, "Donem", status);
        call.SetSchedule(DateTime.Now.Date.AddDays(-5), DateTime.Now.Date.AddDays(20));
        await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call);
        await uow.CompleteAsync();
        return (grant.Id, tenant.Id);
    }

    internal static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, Guid grantId, string token, byte[] bytes, params (string Name, string Value)[] fields)
    {
        using var content = new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", "basvuru formu.docx" } };
        foreach (var (name, value) in fields.Append(("__RequestVerificationToken", token)))
        {
            content.Add(new StringContent(value), name);
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/Grants/Program?handler=UploadFile&id={grantId}") { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(request);
    }

    /// <summary>Jeton oturuma bağlıdır; form basan herhangi bir sayfadan alınır.</summary>
    internal static async Task<string> TokenAsync(HttpClient client)
    {
        var doc = new HtmlAgilityPack.HtmlDocument();
        doc.LoadHtml(await client.GetStringAsync("/Admin/Billing"));
        return doc.DocumentNode.SelectSingleNode("//input[@name='__RequestVerificationToken']")!.GetAttributeValue("value", "");
    }

    private async Task<GrantProgramFileDto> CurrentFileAsync(Guid grantId)
        => (await GetRequiredService<IGrantProgramProfileAppService>().GetAsync(grantId)).Files.Single();

    private async Task<List<string>> StoredPathsAsync(Guid grantId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var root = GetRequiredService<IUploadedFileRootFolderProvider>();
        return (await GetRequiredService<IRepository<GrantProgramFile, Guid>>().GetListAsync(f => f.GrantId == grantId))
            .OrderBy(f => f.VersionNo).Select(f => root.ResolveSafePath(f.StoredFileName)!).ToList();
    }

    [Fact]
    public async Task Yuklenir_surumlenir_indirilir_kaldirilir_eski_dosya_diskte_kalir()
    {
        var (grantId, tenantId) = await SetupAsync();
        var token = await TokenAsync(Client);
        try
        {
            var added = await PostAsync(Client, grantId, token, [1, 2, 3],
                ("name", "Başvuru formu"), ("kind", "1"), ("phase", "0"), ("sourceUrl", "https://kurum.example/formlar"));
            added.StatusCode.ShouldBe(HttpStatusCode.OK, await added.Content.ReadAsStringAsync());
            var first = await CurrentFileAsync(grantId);
            first.Phase.ShouldBe(GrantFilePhase.Basvuru);
            first.OriginalFileName.ShouldBe("basvuru formu.docx");

            // Aynı içerik yeni sürüm sayılmaz ve diskte sahipsiz dosya bırakmaz.
            var uploads = Path.GetDirectoryName((await StoredPathsAsync(grantId)).Single())!;
            var before = Directory.GetFiles(uploads).Length;
            (await PostAsync(Client, grantId, token, [1, 2, 3], ("replacesFileId", first.Id.ToString())))
                .IsSuccessStatusCode.ShouldBeFalse();
            Directory.GetFiles(uploads).Length.ShouldBe(before);

            (await PostAsync(Client, grantId, token, [4, 5], ("replacesFileId", first.Id.ToString())))
                .StatusCode.ShouldBe(HttpStatusCode.OK);
            var second = await CurrentFileAsync(grantId);
            second.VersionNo.ShouldBe(2);
            second.Name.ShouldBe("Başvuru formu");

            var page = await GetResponseAsStringAsync($"/Grants/Program?id={grantId}&tab=files");
            page.ShouldContain($"data-replace-file=\"{second.Id}\"");
            page.ShouldContain("kurum.example");
            page.ShouldNotContain("Grants:ProgramFile");

            await WithTenantClientAsync(tenantId, async client =>
            {
                // Hibe dosyasının Belgeler bölümü listeyi bu uçtan okur; diskteki ad dışarı çıkmaz.
                var profile = await client.GetStringAsync($"/api/app/grant-program-profile/{grantId}");
                profile.ShouldContain(second.Id.ToString());
                profile.ShouldNotContain("storedFileName", Case.Insensitive);

                var current = await client.GetAsync($"/Grants/Program?handler=File&fileId={second.Id}");
                current.StatusCode.ShouldBe(HttpStatusCode.OK);
                (await current.Content.ReadAsByteArrayAsync()).ShouldBe([4, 5]);
                current.Content.Headers.ContentType!.MediaType.ShouldBe("application/octet-stream");

                (await client.GetAsync($"/Grants/Program?handler=File&fileId={first.Id}")).StatusCode
                    .ShouldNotBe(HttpStatusCode.OK, "eski sürüm firmaya verilmez");
                (await PostAsync(client, grantId, await TokenAsync(client), [9], ("name", "Firma dosyası"), ("kind", "1")))
                    .IsSuccessStatusCode.ShouldBeFalse();
            });

            await GetRequiredService<IGrantProgramFileAppService>().RemoveAsync(second.Id);
            (await GetRequiredService<IGrantProgramProfileAppService>().GetAsync(grantId)).Files.ShouldBeEmpty();
            (await StoredPathsAsync(grantId)).Select(File.Exists).ShouldBe([true, true], "kaldırılan dosya diskte durur");
        }
        finally
        {
            foreach (var path in await StoredPathsAsync(grantId)) { File.Delete(path); }
        }
    }

    [Fact]
    public async Task Kunyeyi_okuyamayan_firma_dosyayi_indiremez_adsiz_dosya_kaydedilmez()
    {
        var (grantId, tenantId) = await SetupAsync(GrantCallStatus.Taslak);
        var files = GetRequiredService<IGrantProgramFileAppService>();
        var input = new RegisterGrantProgramFileInput
        {
            GrantId = grantId, StoredFileName = "x.pdf", OriginalFileName = "x.pdf", ContentHash = "a"
        };
        await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() => files.RegisterAsync(input));
        input.Name = "Rehber";
        var file = await files.RegisterAsync(input);

        using (GetRequiredService<ICurrentTenant>().Change(tenantId))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => files.GetFileRefAsync(file.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => files.RemoveAsync(file.Id));
        }
        (await files.GetFileRefAsync(file.Id)).StoredFileName.ShouldBe("x.pdf");
    }
}

/// <summary>"Künyeyi yönet" izni olmayan danışman dosyayı görür ama yükleyemez.</summary>
public class GrantProgramFileReadOnly_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);
        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Grants.ManageCatalog);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Izinsiz_danisman_yukleyemez()
    {
        Guid grantId;
        using (GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            grantId = (await GetRequiredService<IRepository<Grant, Guid>>().GetListAsync(g => g.TenantId == null)).First().Id;
        }

        (await GetResponseAsStringAsync($"/Grants/Program?id={grantId}&tab=files")).ShouldNotContain("ProgramFileForm");
        var response = await GrantProgramFile_Tests.PostAsync(
            Client, grantId, await GrantProgramFile_Tests.TokenAsync(Client), [1], ("name", "Form"), ("kind", "1"));
        // Test istemcisi oturum açmadığı için reddin kodu 401; oturumlu kullanıcıda 403 olur.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await GetRequiredService<IGrantProgramProfileAppService>().GetAsync(grantId)).Files.ShouldBeEmpty();
    }
}
