using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Kurum kaydı: form metni kuruma bağlanır, kurum adresi programda görünür, yazma yalnız merkezdedir.</summary>
public class GrantIssuerPage_Tests : PlatformWebTestBase
{
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..6];
    private readonly IGrantIssuerAppService _issuers;
    private readonly IGrantProgramProfileAppService _programs;

    public GrantIssuerPage_Tests()
    {
        _issuers = GetRequiredService<IGrantIssuerAppService>();
        _programs = GetRequiredService<IGrantProgramProfileAppService>();
    }

    private Task<GrantIssuerDto> CreateIssuerAsync(string name)
        => _issuers.CreateAsync(new CreateUpdateGrantIssuerDto { Name = $"{name} {_suffix}", Kind = GrantIssuerKind.Kamu });

    /// <summary>Program formunun kullandığı uçtan geçer: kurum yalnız metin olarak verilir.</summary>
    private async Task<Guid> CreateProgramAsync(string issuer)
        => (await GetRequiredService<IGrantAppService>().CreateAsync(new CreateUpdateGrantDto
        {
            Name = "Program " + _suffix, Issuer = issuer, Description = "Aciklama", MinMatchScore = 0
        })).Id;

    [Fact]
    public async Task Formdan_acilan_program_kurum_kaydina_baglanir_ve_kurum_adresini_alir()
    {
        var issuer = await CreateIssuerAsync("Adresli Kurum");
        await _issuers.AddSystemAsync(issuer.Id, new CreateUpdateGrantSystemDto
        {
            Purpose = GrantSystemPurpose.Basvuru, Name = "Basvuru sistemi", Url = "https://basvuru.example/giris"
        });
        var grantId = await CreateProgramAsync(issuer.Name.ToUpperInvariant());

        var program = await _programs.GetAsync(grantId);
        program.IssuerId.ShouldBe(issuer.Id);
        program.Issuer.ShouldBe(issuer.Name);
        program.Systems.Single().ShouldSatisfyAllConditions(
            s => s.Name.ShouldBe("Basvuru sistemi"),
            s => s.IsProgramSpecific.ShouldBeFalse());
        program.Gaps.Where(g => g.Kind == GrantProgramGapKind.NoSystem).Select(g => g.Purpose)
            .ShouldBe([GrantSystemPurpose.Yurutme, GrantSystemPurpose.Raporlama]);

        await _issuers.AddProgramSystemAsync(grantId, new CreateUpdateGrantSystemDto
        {
            Purpose = GrantSystemPurpose.Basvuru, Name = "Programin kendi sistemi"
        });
        var overridden = (await _programs.GetAsync(grantId)).Systems.Single();
        overridden.Name.ShouldBe("Programin kendi sistemi");
        overridden.IsProgramSpecific.ShouldBeTrue();

        await _issuers.RemoveProgramSystemAsync(overridden.Id);
        (await _programs.GetAsync(grantId)).Systems.Single().Name.ShouldBe("Basvuru sistemi", "kurum adresi geri gelir");
    }

    [Fact]
    public async Task Kurum_sayfasi_adresleri_ve_programlari_gosterir()
    {
        var issuer = await CreateIssuerAsync("Sayfa Kurumu");
        await _issuers.AddSystemAsync(issuer.Id, new CreateUpdateGrantSystemDto
        {
            Purpose = GrantSystemPurpose.Raporlama, Name = "Rapor sistemi", Url = "https://rapor.example/x"
        });
        var grantId = await CreateProgramAsync(issuer.Name);

        var page = Parse(await GetResponseAsStringAsync($"/Grants/Issuer?id={issuer.Id}"));
        page.SelectSingleNode("//a[@href='https://rapor.example/x']")!.InnerText.ShouldContain("rapor.example");
        page.SelectSingleNode($"//a[@href='/Grants/Program?id={grantId}']").ShouldNotBeNull();
        page.SelectNodes("//button[@data-remove-system]")!.Count.ShouldBe(1);
        page.SelectSingleNode("//*[@id='IssuerDelete']").ShouldBeNull("programı olan kurum silinemez");
        AssertLocalized(page);

        // Kurumdan gelen adres programın sayfasında kaldırılamaz.
        var program = Parse(await GetResponseAsStringAsync($"/Grants/Program?id={grantId}&tab=systems"));
        program.SelectSingleNode("//div[@id='GpPane-systems' and contains(@class,'active')]").ShouldNotBeNull();
        program.SelectNodes("//button[@data-remove-system]").ShouldBeNull();
        program.SelectSingleNode("//form[@id='GrantSystemForm']").ShouldNotBeNull();
        AssertLocalized(program);
    }

    [Fact]
    public async Task Programlar_programi_olmayan_kurumu_da_listeler()
    {
        var empty = await CreateIssuerAsync("Bos Kurum");

        var page = Parse(await GetResponseAsStringAsync("/Grants/Programs"));

        page.SelectSingleNode($"//section[@data-issuer='{empty.Name}']//a[@href='/Grants/Issuer?id={empty.Id}']").ShouldNotBeNull();
        page.SelectSingleNode("//form[@id='IssuerForm' and not(string(@data-id))]").ShouldNotBeNull("kurum buradan eklenir");
        AssertLocalized(page);
    }

    [Fact]
    public async Task Firma_kurum_kayitlarina_erisemez()
    {
        var issuer = await CreateIssuerAsync("Kapali Kurum");

        using (GetRequiredService<ICurrentTenant>().Change(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _issuers.GetListAsync());
            await Should.ThrowAsync<AbpAuthorizationException>(() => _issuers.GetAsync(issuer.Id));
            await Should.ThrowAsync<AbpAuthorizationException>(() => CreateIssuerAsync("Firma Kurumu"));
        }
    }

    [Fact]
    public async Task Olmayan_kurum_bulunamadi_doner()
    {
        var response = await GetResponseAsync($"/Grants/Issuer?id={Guid.NewGuid()}", HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldContain("404");
    }

    internal static HtmlAgilityPack.HtmlNode Parse(string html)
    {
        var doc = new HtmlAgilityPack.HtmlDocument();
        doc.LoadHtml(html);
        return doc.DocumentNode;
    }

    private static void AssertLocalized(HtmlAgilityPack.HtmlNode node)
    {
        var text = HtmlAgilityPack.HtmlEntity.DeEntitize(
            node.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!.InnerText);
        text.ShouldNotContain("Grants:");
        text.ShouldNotContain("{0}");
    }
}

/// <summary>"Künyeyi yönet" izni olmayan danışman kurumu ve adresleri okur, değiştiremez.</summary>
public class GrantIssuerPageReadOnly_Tests : PlatformWebTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        base.ConfigureServices(services);

        var deny = new DenyPermissionsAuthorizationService(PlatformPermissions.Grants.ManageCatalog);
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationService>(deny));
        services.Replace(ServiceDescriptor.Singleton<IAbpAuthorizationService>(deny));
    }

    [Fact]
    public async Task Izinsiz_danisman_kurumu_salt_okunur_gorur()
    {
        Guid issuerId;
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            issuerId = (await GetRequiredService<GrantIssuerManager>()
                .CreateAsync("Okunan Kurum " + Guid.NewGuid().ToString("N")[..6], GrantIssuerKind.Vakif, GrantIssuerOrigin.Tarama)).Id;
            await uow.CompleteAsync();
        }

        var page = GrantIssuerPage_Tests.Parse(await GetResponseAsStringAsync($"/Grants/Issuer?id={issuerId}"));
        var content = page.SelectSingleNode("//div[contains(@class,'apya-grant-scope')]")!;

        content.SelectNodes(".//form").ShouldBeNull();
        content.SelectNodes(".//button").ShouldBeNull();
        content.InnerText.ShouldContain("Okunan Kurum");
    }
}
