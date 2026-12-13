using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Hibe dosyası: ortak başlık, sekmeler, başvuru kaydı. Test host'u danışman bağlamında koşar;
/// firma tarafı <c>ICurrentTenant.Change</c> ile okunur.
/// </summary>
public class GrantFile_Tests : PlatformWebTestBase
{
    private readonly IGrantFileAppService _files;
    private readonly IGrantApplicationWizardAppService _wizard;
    private readonly ICurrentTenant _currentTenant;

    public GrantFile_Tests()
    {
        _files = GetRequiredService<IGrantFileAppService>();
        _wizard = GetRequiredService<IGrantApplicationWizardAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<(Guid TenantId, Guid InterestId, Guid? ApplicationId)> SetupAsync(
        bool withApplication = true, int deadlineInDays = 30)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Dosya-" + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();
        var call = (await callRepo.GetListAsync(c => c.Status == GrantCallStatus.Acik && c.TenantId == null)).First();
        call.SetSchedule(DateTime.Now.Date.AddDays(-90), DateTime.Now.Date.AddDays(deadlineInDays));
        await callRepo.UpdateAsync(call, autoSave: true);

        var interest = new GrantInterest(Guid.NewGuid(), tenant.Id, call.Id, null, "Akıllı sera fikri");
        interest.SetConsultantNote("GIZLI-IC-NOT");

        Guid? applicationId = null;
        if (withApplication)
        {
            var application = new GrantApplication(Guid.NewGuid(), tenant.Id, call.Id);
            await GetRequiredService<IRepository<GrantApplication, Guid>>().InsertAsync(application, autoSave: true);
            applicationId = application.Id;
            interest.MarkApplicationStarted(application.Id, null, DateTime.Now);
        }
        await GetRequiredService<IRepository<GrantInterest, Guid>>().InsertAsync(interest, autoSave: true);

        await uow.CompleteAsync();
        return (tenant.Id, interest.Id, applicationId);
    }

    private static GrantFileKeyInput App(Guid? id) => new() { ApplicationId = id };
    private static GrantFileKeyInput Interest(Guid id) => new() { InterestId = id };

    private static List<GrantFileSection> Enabled(GrantFileHeaderDto header) =>
        header.Sections.Where(s => s.IsEnabled).Select(s => s.Section).ToList();

    [Fact]
    public async Task Ilgi_Asamasinda_Yalniz_Ozet_Ve_Fikir_Etkin()
    {
        var (tenantId, interestId, _) = await SetupAsync(withApplication: false);

        using (_currentTenant.Change(tenantId))
        {
            var header = await _files.GetHeaderAsync(Interest(interestId));

            header.ApplicationId.ShouldBeNull();
            header.Phase.ShouldBe(GrantFilePhase.Basvuru);
            header.Detail.ShouldBe(GrantFilePhaseDetail.IlgiIletildi);
            header.Sections.Count.ShouldBe(Enum.GetValues<GrantFileSection>().Length, "etkin olmayan bölüm de döner");
            Enabled(header).ShouldBe([GrantFileSection.Ozet, GrantFileSection.FikirVeGorusme]);
            header.FirmName.ShouldBeNull("firma kendi adını başlıkta görmez");
            header.IsConsultant.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task Surec_Acilinca_Ilgi_Kimligi_De_Basvurunun_Dosyasini_Acar()
    {
        var (_, interestId, applicationId) = await SetupAsync();

        var header = await _files.GetHeaderAsync(Interest(interestId));

        header.ApplicationId.ShouldBe(applicationId);
        header.FirmName.ShouldNotBeNullOrWhiteSpace();
        Enabled(header).ShouldBe([
            GrantFileSection.Ozet, GrantFileSection.FikirVeGorusme, GrantFileSection.BasvuruKaydi,
            GrantFileSection.Karar, GrantFileSection.Belgeler]);
        header.Actions.ShouldContain(a => a.Action == GrantNextAction.DeclareSubmission);
    }

    [Fact]
    public async Task Baska_Firmanin_Dosyasi_Ve_Ilgisi_Bulunamaz()
    {
        var (_, interestId, applicationId) = await SetupAsync();
        var (otherTenantId, _, _) = await SetupAsync(withApplication: false);

        using (_currentTenant.Change(otherTenantId))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetHeaderAsync(App(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetHeaderAsync(Interest(interestId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetIdeaAsync(App(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetRecordAsync(App(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetRequirementsAsync(App(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _wizard.DeclareSubmissionAsync(
                new DeclareGrantSubmissionInput { ApplicationId = applicationId!.Value, AppliedOn = DateTime.Now.Date }));
        }
    }

    /// <summary>İki taraf aynı uçları okur; danışmana özel bilgi hiçbirinde taşınmaz.</summary>
    [Fact]
    public async Task Danismana_Ozel_Alan_Donmez()
    {
        var (tenantId, interestId, _) = await SetupAsync();

        var names = new[] { typeof(GrantFileHeaderDto), typeof(GrantFileIdeaDto), typeof(GrantFileRecordDto), typeof(GrantMeetingDto) }
            .SelectMany(t => t.GetProperties().Select(p => p.Name)).ToList();
        foreach (var forbidden in new[] { "ConsultantNote", "SuccessFee", "Hours", "Revenue", "MatchScore" })
        {
            names.ShouldNotContain(n => n.Contains(forbidden), forbidden);
        }

        using (_currentTenant.Change(tenantId))
        {
            var idea = await _files.GetIdeaAsync(Interest(interestId));
            idea.Note.ShouldBe("Akıllı sera fikri");
            JsonSerializer.Serialize(idea).ShouldNotContain("GIZLI-IC-NOT");
        }
    }

    // ── Gönderim beyanı ──────────────────────────────────────────────────────

    private async Task DeclareAsync(Guid tenantId, Guid applicationId, DateTime appliedOn)
    {
        using (_currentTenant.Change(tenantId))
        {
            await _wizard.DeclareSubmissionAsync(new DeclareGrantSubmissionInput
            {
                ApplicationId = applicationId, AppliedOn = appliedOn
            });
        }
    }

    [Fact]
    public async Task Beyan_Dosyayi_Degerlendirmeye_Gecirir()
    {
        var (tenantId, _, applicationId) = await SetupAsync();

        (await _files.GetRecordAsync(App(applicationId))).CanDeclare.ShouldBeTrue();
        await DeclareAsync(tenantId, applicationId!.Value, DateTime.Now.Date.AddDays(-2));

        var header = await _files.GetHeaderAsync(App(applicationId));
        header.Phase.ShouldBe(GrantFilePhase.Degerlendirme);
        header.Detail.ShouldBe(GrantFilePhaseDetail.KararBekleniyor);

        var record = await _files.GetRecordAsync(App(applicationId));
        record.SubmittedAt.ShouldBe(DateTime.Now.Date.AddDays(-2));
        record.CanDeclare.ShouldBeFalse();

        // İkinci beyan ilk tarihi ezmez.
        await Should.ThrowAsync<BusinessException>(() => DeclareAsync(tenantId, applicationId.Value, DateTime.Now.Date));
    }

    /// <summary>Başvuru kurumda olmuş bir olaydır: çağrı kapandıktan sonra da, tarihi son güne uyuyorsa kaydedilir.</summary>
    [Fact]
    public async Task Kapanan_Cagrida_Son_Gunden_Onceki_Basvuru_Beyan_Edilir()
    {
        var (tenantId, _, applicationId) = await SetupAsync(deadlineInDays: -5);

        var late = await Should.ThrowAsync<BusinessException>(
            () => DeclareAsync(tenantId, applicationId!.Value, DateTime.Now.Date.AddDays(-4)));
        late.Code.ShouldBe(PlatformDomainErrorCodes.GrantSubmissionAfterDeadline);

        await DeclareAsync(tenantId, applicationId!.Value, DateTime.Now.Date.AddDays(-5));
        (await _files.GetRecordAsync(App(applicationId))).SubmittedAt.ShouldBe(DateTime.Now.Date.AddDays(-5));
    }

    [Fact]
    public async Task Gelecek_Tarihli_Basvuru_Beyan_Edilemez()
    {
        var (tenantId, _, applicationId) = await SetupAsync();

        var ex = await Should.ThrowAsync<BusinessException>(
            () => DeclareAsync(tenantId, applicationId!.Value, DateTime.Now.Date.AddDays(1)));

        ex.Code.ShouldBe(PlatformDomainErrorCodes.GrantSubmissionDateInFuture);
    }

    // ── Sayfalar ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Danışmanın Özet'i uyum skorunu kiracı süzgeci KAPALI hesaplıyordu: bütün firmaların parametreleri
    /// karışıyor, iki firma aynı parametreyi girdiğinde sayfa hata veriyordu.
    /// </summary>
    [Fact]
    public async Task Iki_Firma_Ayni_Parametreyi_Girince_Danisman_Ozeti_Acilir()
    {
        var (first, _, applicationId) = await SetupAsync();
        var (second, _, _) = await SetupAsync(withApplication: false);

        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var definition = (await GetRequiredService<IRepository<FirmParameterDefinition, Guid>>()
                .GetListAsync(d => d.DataType == FirmParameterDataType.Number && d.IsActive))
                .First(d => !d.IsSystem && d.AllowedSources.HasFlag(FirmParameterOrigin.UserEntry.Source));
            var values = GetRequiredService<IRepository<FirmParameterValue, Guid>>();
            foreach (var tenantId in new[] { first, second })
            {
                await values.InsertAsync(new FirmParameterValue(Guid.NewGuid(), tenantId, definition,
                    new FirmParameterInput(Number: 5), FirmParameterOrigin.UserEntry, DateTime.Now), autoSave: true);
            }
            await uow.CompleteAsync();
        }

        await Should.NotThrowAsync(() => GetRequiredService<IGrantApplicationDetailAppService>().GetAsync(applicationId!.Value));
    }

    [Fact]
    public async Task Baslik_Ve_Bes_Sekme_Dosyanin_Butun_Sayfalarinda_Ayni()
    {
        var (_, _, id) = await SetupAsync();

        foreach (var (url, active) in new[]
                 {
                     ($"/Grants/DetailHost?id={id}", "Ozet"),
                     ($"/Grants/File?id={id}&section=FikirVeGorusme", "BasvuruKaydi"),
                     ($"/Grants/File?id={id}&section=BasvuruKaydi", "BasvuruKaydi"),
                     ($"/Grants/Appeal?id={id}", "BasvuruKaydi"),
                     ($"/Grants/Documents?id={id}", "Belgeler"),
                     ($"/Grants/File?id={id}&section=ProjePlani", "ProjePlani"),
                     ($"/Grants/Implementation?id={id}", "Raporlar")
                 })
        {
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(await GetResponseAsStringAsync(url));

            doc.DocumentNode.SelectNodes("//ol[contains(@class,'apya-gf-steps')]/li")!.Count.ShouldBe(6, url);
            var tabs = doc.DocumentNode.SelectNodes("//nav[@class='apya-gf-tabs']/a")!;
            tabs.Count.ShouldBe(5, url);
            tabs.ShouldAllBe(t => t.GetAttributeValue("href", "").Contains(id!.Value.ToString()));
            tabs.Single(t => t.GetAttributeValue("aria-current", "") == "page")
                .GetAttributeValue("data-gf-section", "").ShouldBe(active, url);
            doc.DocumentNode.SelectNodes("//script[contains(@src,'GrantFileHeader')]").ShouldNotBeNull(url);
        }
    }

    [Fact]
    public async Task Ilgi_Asamasinda_Her_Bolum_Okunur_Ve_Duzenleme_Ogesi_Tasimaz()
    {
        var (_, interestId, _) = await SetupAsync(withApplication: false);

        foreach (var section in Enum.GetNames<GrantFileSection>())
        {
            var html = await GetResponseAsStringAsync($"/Grants/File?interestId={interestId}&section={section}");

            html.ShouldContain("apya-gf-tabs");
            html.ShouldNotContain("DeclareForm");
            html.ShouldNotContain("/Grants/Convert");
        }
    }

    [Fact]
    public async Task Olmayan_Dosya_Bulunamadi_Doner()
    {
        // Uygulama durum kodunu hata sayfasına yönlendirir.
        var response = await GetResponseAsync($"/Grants/File?id={Guid.NewGuid()}", HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldContain("404");
    }

    // ── Metinler ─────────────────────────────────────────────────────────────

    /// <summary>Betik anahtarı enum adından kurar; eksik metin ekranda ham anahtar olarak görünürdü.</summary>
    [Theory]
    [InlineData("tr")]
    [InlineData("en")]
    public void Basligin_Kurdugu_Her_Anahtarin_Metni_Var(string culture)
    {
        var keys = new List<string>();
        keys.AddRange(Enum.GetNames<GrantFilePhaseDetail>().Select(n => "Detail:" + n));
        keys.AddRange(Enum.GetNames<GrantFileUnlockEvent>().Select(n => "Unlock:" + n));
        keys.AddRange(Enum.GetNames<GrantPartyRole>().Append("Siz").Select(n => "Party:" + n));
        keys.AddRange(Enum.GetNames<GrantFileSection>().Select(n => "Section:" + n));
        keys.AddRange(Enum.GetNames<GrantFileSection>().Where(n => n != "Ozet").Select(n => "Section:" + n + ":Hint"));
        foreach (var phase in Enum.GetNames<GrantFilePhase>())
        {
            keys.Add("Phase:" + phase);
            foreach (var role in new[] { "Firma", "Danisman" })
            {
                keys.Add($"Guide:{role}:{phase}");
                keys.Add($"Guide:{role}:{phase}:Steps");
            }
        }

        // Dosyanın üretebildiği işler (GrantNextActionResolver.ResolveAll); kendi tarafı ve karşı taraf.
        var bothSides = new[]
        {
            "ReviewInterest", "UploadDocuments", "WaitingOnConsultant", "DeclareSubmission", "RecordDecision",
            "PrepareProjectPlan", "InProject", "SubmitReport", "SubmitReport:Subject"
        };
        keys.AddRange(bothSides.SelectMany(a => new[] { "Action:" + a, "Action:" + a + ":Other" }));
        keys.AddRange(new[] { "WaitingOnInstitution", "WaitingOnInstitution:Subject", "SubmitAppeal", "CloseFile", "Done" }
            .Select(a => "Action:" + a));

        var path = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "..",
            "src", "Apya.Platform.Domain.Shared", "Localization", "Platform", culture + ".json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var texts = json.RootElement.GetProperty("texts");

        keys.Where(k => !texts.TryGetProperty("Grants:File:" + k, out _)).ShouldBeEmpty();
    }
}
