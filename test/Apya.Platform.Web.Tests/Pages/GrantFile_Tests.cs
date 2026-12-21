using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Notifications;
using Apya.Platform.Storage;
using Apya.Platform.Web.Pages.Grants;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Data;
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
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetSummaryAsync(App(applicationId)));
            await Should.ThrowAsync<EntityNotFoundException>(() => _files.GetSummaryAsync(Interest(interestId)));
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

        var names = new[] { typeof(GrantFileHeaderDto), typeof(GrantFileSummaryDto), typeof(GrantFileIdeaDto), typeof(GrantFileRecordDto), typeof(GrantMeetingDto) }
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

    // ── Aşama şeridinde gezinme ──────────────────────────────────────────────

    [Fact]
    public async Task Seritteki_Her_Asama_Kendi_Bolumune_Baglanir()
    {
        var (_, interestId, id) = await SetupAsync();
        var html = WebUtility.HtmlDecode(await GetResponseAsStringAsync($"/Grants/File?id={id}&section=ProjePlani&phase=Sozlesme"));

        html.ShouldContain($"/Grants/File?id={id}&section=BasvuruKaydi&phase=Basvuru");
        html.ShouldContain($"/Grants/Appeal?id={id}&phase=Degerlendirme");
        html.ShouldContain($"/Grants/File?id={id}&section=ProjePlani&phase=Sozlesme");
        html.ShouldContain($"/Grants/Implementation?id={id}&phase=Uygulama");
        html.ShouldContain($"/Grants/Implementation?id={id}&phase=Kapanis");
        html.ShouldContain("data-viewed-phase=\"Sozlesme\"");

        GrantFileHeaderViewModel.UrlOf(GrantFilePhase.Basvuru, null, interestId)
            .ShouldBe($"/Grants/File?interestId={interestId}&section=FikirVeGorusme&phase=Basvuru");
    }

    [Theory]
    [InlineData(GrantFileSection.Belgeler, "Basvuru", GrantFilePhase.Basvuru)]
    [InlineData(GrantFileSection.Karar, null, GrantFilePhase.Degerlendirme)]
    [InlineData(GrantFileSection.BasvuruKaydi, "olmayan", GrantFilePhase.Basvuru)]
    [InlineData(GrantFileSection.Raporlar, "99", null)]
    [InlineData(GrantFileSection.Ozet, null, null)]
    public void Bakilan_Asama_Adresten_Yoksa_Bolumden_Bulunur(
        GrantFileSection section, string? requested, GrantFilePhase? expected)
        => new GrantFileHeaderViewModel(Guid.NewGuid(), null, section).ViewedPhase(requested).ShouldBe(expected);

    // ── Liste ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Liste_Ilgiyi_Ayri_Grupta_Surecini_Acilani_Tek_Satirda_Gosterir()
    {
        var (first, interestId, _) = await SetupAsync(withApplication: false);
        var (second, _, applicationId) = await SetupAsync();

        using (_currentTenant.Change(first))
        {
            var row = (await _files.GetListAsync()).Single();

            row.InterestId.ShouldBe(interestId);
            row.ApplicationId.ShouldBeNull();
            row.Group.ShouldBe(GrantFileListGroup.Ilgi);
            row.Next.Action.ShouldBe(GrantNextAction.ReviewInterest);
            row.FirmName.ShouldBeNull("firma kendi adını listede görmez");
        }

        using (_currentTenant.Change(second))
        {
            // Başvurusu açılmış ilgi ikinci bir dosya sayılmaz; başka firmanın dosyası gelmez.
            var row = (await _files.GetListAsync()).Single();
            var header = await _files.GetHeaderAsync(App(applicationId));

            row.ApplicationId.ShouldBe(applicationId);
            row.Group.ShouldBe(GrantFileListGroup.Basvuru);
            (row.Phase, row.Detail).ShouldBe((header.Phase, header.Detail));
            row.Next.ShouldBeEquivalentTo(header.Actions[0], "satır ile dosya aynı işi söyler");
            row.DaysRemaining.ShouldBe(30);
        }

        var all = await _files.GetListAsync();
        all.Single(i => i.InterestId == interestId).FirmName.ShouldNotBeNullOrWhiteSpace();
        all.Single(i => i.ApplicationId == applicationId).FirmName.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Geri_Cekilen_Ilgi_Kapanana_Duser_Yeni_Ilgi_Tek_Satir_Kalir()
    {
        var (tenantId, interestId, _) = await SetupAsync(withApplication: false);
        var interests = GetRequiredService<IGrantInterestAppService>();

        using (_currentTenant.Change(tenantId))
        {
            var old = await interests.WithdrawAsync(interestId);
            (await _files.GetListAsync()).Single().Group.ShouldBe(GrantFileListGroup.Kapanan);

            using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
            {
                await GetRequiredService<IRepository<GrantInterest, Guid>>().InsertAsync(
                    new GrantInterest(Guid.NewGuid(), tenantId, old.GrantCallId, null, "Yeniden"), autoSave: true);
                await uow.CompleteAsync();
            }

            var row = (await _files.GetListAsync()).Single();
            row.Group.ShouldBe(GrantFileListGroup.Ilgi);
            row.InterestId.ShouldNotBe(interestId);
        }
    }

    /// <summary>Çağrısız fikrin dosyası yoktur: listeye girmez, firmanın fikirleri arasında durur.</summary>
    [Fact]
    public async Task Havuz_Fikri_Dosya_Sayilmaz()
    {
        var (tenantId, _, _) = await SetupAsync(withApplication: false);
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<GrantInterest, Guid>>().InsertAsync(
                new GrantInterest(Guid.NewGuid(), tenantId, null, null, "Çağrısız fikir"), autoSave: true);
            await uow.CompleteAsync();
        }

        using (_currentTenant.Change(tenantId))
        {
            (await _files.GetListAsync()).Count.ShouldBe(1);
            (await GetRequiredService<IGrantInterestAppService>().GetMyIdeasAsync())
                .Single().Note.ShouldBe("Çağrısız fikir");
        }
    }

    [Fact]
    public async Task Liste_Exceli_Ekrandaki_Suzgeci_Uygular()
    {
        var (tenantId, _, _) = await SetupAsync(withApplication: false);

        var interest = await GetResponseAsStringAsync("/Grants/Applications?handler=Excel&format=csv&filter=Ilgi");
        var closed = await GetResponseAsStringAsync("/Grants/Applications?handler=Excel&format=csv&filter=Kapanan");

        interest.ShouldContain("İlgi iletildi");
        closed.ShouldNotContain("İlgi iletildi");

        // Aktarım yalnız host'ta (2026-12-07): kurumun listesinde düğme yok, uç reddedilir.
        await WithTenantClientAsync(tenantId, async client =>
        {
            (await client.GetStringAsync("/Grants/MyApplications")).ShouldNotContain("GflExport");
            (await client.GetAsync("/Grants/MyApplications?handler=Excel&format=csv&filter=Ilgi")).IsSuccessStatusCode.ShouldBeFalse();
        });
    }

    /// <summary>Görüşme saati ve geri çekme artık dosyanın içinde; süreç açılınca düğmeler kalkar.</summary>
    [Fact]
    public async Task Firma_Ilgisini_Dosyadan_Yonetir()
    {
        var (first, interestId, _) = await SetupAsync(withApplication: false);
        await WithTenantClientAsync(first, async client =>
        {
            var html = await client.GetStringAsync($"/Grants/File?interestId={interestId}");
            html.ShouldContain($"data-meeting=\"{interestId}\"");
            html.ShouldContain($"data-withdraw=\"{interestId}\"");
            html.ShouldContain("MeetingModal");
            html.ShouldNotContain("/Grants/Journey");
        });

        var (second, _, applicationId) = await SetupAsync();
        await WithTenantClientAsync(second, async client =>
            (await client.GetStringAsync($"/Grants/File?id={applicationId}&section=FikirVeGorusme"))
                .ShouldNotContain("data-withdraw="));
    }

    // ── Özet ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Ozet_Firmaya_Acik_Tarihleri_Ve_Hareketleri_Verir_Ic_Atamayi_Vermez()
    {
        var (tenantId, _, id) = await SetupAsync(deadlineInDays: 10);
        var today = DateTime.Now.Date;
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var milestones = GetRequiredService<IRepository<GrantMilestone, Guid>>();
            await milestones.InsertAsync(new GrantMilestone(Guid.NewGuid(), tenantId, id!.Value, "Geciken iş", today.AddDays(-3)));
            var done = new GrantMilestone(Guid.NewGuid(), tenantId, id.Value, "Biten iş", today.AddDays(5));
            done.Update(done.Title, done.DueDate, isCompleted: true);
            await milestones.InsertAsync(done);
            await GetRequiredService<IRepository<GrantDisbursementTranche, Guid>>()
                .InsertAsync(new GrantDisbursementTranche(Guid.NewGuid(), tenantId, id.Value, 1, 1000, today.AddDays(40)));

            var activities = GetRequiredService<IRepository<GrantApplicationActivity, Guid>>();
            foreach (var kind in new[] { GrantActivityKind.AssignmentChanged, GrantActivityKind.StageMoved })
            {
                await activities.InsertAsync(new GrantApplicationActivity(
                    Guid.NewGuid(), tenantId, id.Value, kind, Guid.NewGuid(), "Danışman", GrantPartyRole.Danisman, "x"));
            }
            await GetRequiredService<IRepository<GrantApplicationMessage, Guid>>().InsertAsync(new GrantApplicationMessage(
                Guid.NewGuid(), tenantId, id.Value, Guid.NewGuid(), "Danışman", GrantPartyRole.Danisman, "Merhaba"));
            await uow.CompleteAsync();
        }

        (await _files.GetSummaryAsync(App(id))).Activities
            .ShouldContain(a => a.Kind == GrantActivityKind.AssignmentChanged, "danışman kendi atamasını görür");

        using (_currentTenant.Change(tenantId))
        {
            var summary = await _files.GetSummaryAsync(App(id));

            summary.Dates.Select(d => (d.Kind, d.IsOverdue)).ShouldBe([
                (GrantFileDateKind.Milestone, true), (GrantFileDateKind.CallDeadline, false), (GrantFileDateKind.Payment, false)]);
            summary.Activities.ShouldContain(a => a.Text == "Merhaba");
            summary.Activities.ShouldContain(a => a.Kind == GrantActivityKind.StageMoved);
            summary.Activities.ShouldNotContain(a => a.Kind == GrantActivityKind.AssignmentChanged);
        }
    }

    [Fact]
    public async Task Ozet_Sayfasi_Surec_Acilmadan_Gorusmeyi_Ve_Mesaji_Gosterir()
    {
        var (_, interestId, _) = await SetupAsync(withApplication: false);
        var html = await GetResponseAsStringAsync($"/Grants/File?interestId={interestId}&section=Ozet");
        html.ShouldContain("GfTasks");
        html.ShouldContain("/Grants/InterestReview?id=" + interestId);
        html.ShouldContain($"data-interest-id=\"{interestId}\"");

        var (_, _, id) = await SetupAsync();
        // Düzenleme izni olan danışman kendi Özet'ine yönlenir; firma sayfası kiracı başlığıyla açılır.
        (await GetResponseAsync($"/Grants/File?id={id}&section=Ozet", HttpStatusCode.Redirect))
            .Headers.Location!.ToString().ShouldContain("/Grants/DetailHost");
    }

    // ── İlgi aşamasında mesaj (K16b) ─────────────────────────────────────────

    private Task SendAsync(Guid interestId, string body)
        => _files.SendInterestMessageAsync(new SendGrantInterestMessageInput { InterestId = interestId, Body = body });

    private async Task<List<Notification>> MessageNotificationsAsync(Guid interestId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        using (GetRequiredService<IDataFilter>().Disable<IMultiTenant>())
        {
            return await GetRequiredService<IRepository<Notification, Guid>>()
                .GetListAsync(n => n.EntityId == interestId && n.Type == NotificationType.GrantInterestMessageReceived);
        }
    }

    [Fact]
    public async Task Ilgi_Asamasinda_Iki_Taraf_Yazisir_Surec_Acilinca_Dosyada_Kalir()
    {
        var (tenantId, interestId, _) = await SetupAsync(withApplication: false);
        using (_currentTenant.Change(tenantId)) { await SendAsync(interestId, "  Bütçe üst sınırı nedir?  "); }
        await SendAsync(interestId, "En fazla 3 milyon.");

        using (_currentTenant.Change(tenantId))
        {
            var summary = await _files.GetSummaryAsync(Interest(interestId));
            summary.CanSendMessage.ShouldBeTrue();
            summary.Activities.Select(a => (a.ActorRole, a.Text)).ShouldBe([
                (GrantPartyRole.Danisman, "En fazla 3 milyon."), (GrantPartyRole.Firma, "Bütçe üst sınırı nedir?")]);
        }

        await GetRequiredService<IGrantInterestHostAppService>().StartApplicationAsync(interestId);

        // Bildirim bağlantısı ilgi kimliğini taşır; aynı mesajlar artık başvurunun dosyasındadır.
        var header = await _files.GetHeaderAsync(Interest(interestId));
        header.ApplicationId.ShouldNotBeNull();
        using (_currentTenant.Change(tenantId))
        {
            (await _files.GetSummaryAsync(App(header.ApplicationId))).Activities
                .Count(a => a.Channel == GrantDetailActivityChannel.Message).ShouldBe(2);

            // Sayfası açık kalan firma yazarsa mesaj kaybolmaz.
            await SendAsync(interestId, "Teşekkürler.");
            (await _wizard.GetAsync(header.ApplicationId!.Value)).Messages.Select(m => m.Body)
                .ShouldBe(["Bütçe üst sınırı nedir?", "En fazla 3 milyon.", "Teşekkürler."], ignoreOrder: true);
        }
    }

    [Fact]
    public async Task Ilgi_Asamasindaki_Mesaj_Karsi_Tarafa_Bildirilir()
    {
        var (tenantId, interestId, _) = await SetupAsync(withApplication: false);
        using (_currentTenant.Change(tenantId)) { await SendAsync(interestId, "Merhaba"); }

        var toConsultant = await MessageNotificationsAsync(interestId);
        toConsultant.ShouldNotBeEmpty("atama yokken danışman ekibine gider");
        toConsultant.ShouldAllBe(n => n.TenantId == null && n.Body.Contains("Merhaba"));
        NotificationTypeRegistry.BuildDeepLink(NotificationType.GrantInterestMessageReceived, interestId)
            .ShouldBe($"/Grants/File?interestId={interestId}");
    }

    [Fact]
    public async Task Baska_Firma_Ve_Kapanan_Ilgi_Mesaj_Alamaz()
    {
        var (tenantId, interestId, _) = await SetupAsync(withApplication: false);
        var (otherTenantId, _, _) = await SetupAsync(withApplication: false);

        using (_currentTenant.Change(otherTenantId))
        {
            await Should.ThrowAsync<EntityNotFoundException>(() => SendAsync(interestId, "x"));
        }

        using (_currentTenant.Change(tenantId)) { await SendAsync(interestId, "Kapanmadan önce"); }
        await GetRequiredService<IGrantInterestHostAppService>().RejectAsync(
            new RejectGrantInterestInput { InterestId = interestId, Reason = "Ölçek uygun değil" });

        using (_currentTenant.Change(tenantId))
        {
            (await Should.ThrowAsync<BusinessException>(() => SendAsync(interestId, "x")))
                .Code.ShouldBe(PlatformDomainErrorCodes.GrantInterestAlreadyAnswered);
            var summary = await _files.GetSummaryAsync(Interest(interestId));
            summary.CanSendMessage.ShouldBeFalse();
            summary.Activities.ShouldHaveSingleItem("yazılmış mesaj okunur kalır").Text.ShouldBe("Kapanmadan önce");
        }
    }

    /// <summary>Sayfa firma gözüyle çizilir; değer alan metinlerde "{0}" ham kalmaz.</summary>
    [Fact]
    public async Task Ozet_Sayfasi_Firmaya_Acilir_Ve_Metinlerin_Degeri_Yerine_Konur()
    {
        var (tenantId, _, id) = await SetupAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            GrantApplication application;
            using (_currentTenant.Change(tenantId))
            {
                application = await GetRequiredService<IRepository<GrantApplication, Guid>>().GetAsync(id!.Value);
            }
            var call = await GetRequiredService<IRepository<GrantCall, Guid>>().GetAsync(application.GrantCallId);
            var grants = GetRequiredService<IRepository<Grant, Guid>>();
            var grant = await grants.GetAsync(call.GrantId);
            grant.ProjectDurationMonths = 18;
            await grants.UpdateAsync(grant);

            var document = new GrantApplicationDocument(Guid.NewGuid(), tenantId, id.Value, null,
                "Vergi levhasi", GrantDocumentObligation.Zorunlu, GrantPartyRole.Firma, false, 1);
            await GetRequiredService<IRepository<GrantApplicationDocument, Guid>>().InsertAsync(document);
            await GetRequiredService<IRepository<GrantApplicationDocumentVersion, Guid>>().InsertAsync(
                new GrantApplicationDocumentVersion(Guid.NewGuid(), tenantId, document.Id, 3, "x.pdf", "x.pdf", 10,
                    Guid.NewGuid(), "Firma", GrantPartyRole.Firma, null));
            await uow.CompleteAsync();
        }

        await WithTenantClientAsync(tenantId, async client =>
        {
            var response = await client.GetAsync($"/Grants/File?id={id}");
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(await response.Content.ReadAsStringAsync());
            var layout = doc.DocumentNode.SelectSingleNode("//div[@class='apya-gf-layout']")!;

            var text = HtmlAgilityPack.HtmlEntity.DeEntitize(layout.InnerText);

            layout.InnerHtml.ShouldContain("GfMessageForm");
            text.ShouldContain("Vergi levhasi · v3");
            text.ShouldContain("18 ");
            text.ShouldNotContain("{0}");
            text.ShouldNotContain("Grants:");
        });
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

    /// <summary>Başvuru dosyası evrak listesine uğramadan yüklenir; tek dosya tutulur, gönderimden sonra da değişir.</summary>
    [Fact]
    public async Task Basvuru_Dosyasi_Dogrudan_Yuklenir_Indirilir_Degistirilir()
    {
        var (tenantId, _, id) = await SetupAsync();
        var (otherTenant, _, _) = await SetupAsync(withApplication: false);
        var uploads = Path.GetDirectoryName(GetRequiredService<IUploadedFileRootFolderProvider>().ResolveSafePath("x.pdf"))!;
        int Count() => Directory.Exists(uploads) ? Directory.GetFiles(uploads).Length : 0;
        var before = Count();
        var url = $"/Grants/File?id={id}&section=BasvuruKaydi";
        var download = $"/Grants/Documents?handler=DownloadPackage&applicationId={id}";

        await WithTenantClientAsync(tenantId, async client =>
        {
            var empty = await client.GetStringAsync(url);
            empty.ShouldContain("id=\"PackageUploadBtn\"");
            empty.ShouldContain("data-replace=\"false\"");
            empty.ShouldNotContain("PackageBuildBtn", customMessage: "onaylı evrak yokken evraklardan oluşturulamaz");
            empty.ShouldNotContain("Grants:File:");

            (await UploadPackageAsync(client, id!.Value, "form.pdf", [1, 2, 3])).StatusCode.ShouldBe(HttpStatusCode.OK);
            Count().ShouldBe(before + 1);

            var saved = await client.GetAsync(download);
            saved.Content.Headers.ContentDisposition!.ToString().ShouldContain("basvuru-dosyasi.pdf");
            (await saved.Content.ReadAsByteArrayAsync()).ShouldBe([1, 2, 3]);

            // Pencere türü HEAD ile sorar, sonra aynı adresi çizer.
            var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, download + "&inline=true"));
            head.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
            var shown = await client.GetAsync(download + "&inline=true");
            shown.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("inline");
            (await shown.Content.ReadAsByteArrayAsync()).ShouldBe([1, 2, 3]);

            var filled = await client.GetStringAsync(url);
            filled.ShouldContain("handler=DownloadPackage");
            filled.ShouldContain("data-replace=\"true\"");
            filled.ShouldContain("data-file-view");
            filled.ShouldContain("id=\"FileViewer\"");
        });

        // Kurumun verdiği çıktı gönderimden sonra alınır: beyan yüklemeyi kapatmaz.
        await DeclareAsync(tenantId, id!.Value, DateTime.Now.Date);
        await WithTenantClientAsync(tenantId, async client =>
        {
            (await client.GetStringAsync(url)).ShouldContain("id=\"PackageUploadBtn\"");
            (await UploadPackageAsync(client, id.Value, "cikti.docx", [4, 5])).StatusCode.ShouldBe(HttpStatusCode.OK);
            Count().ShouldBe(before + 1, "yerini yenisine bırakan dosya diskte kalmaz");

            var saved = await client.GetAsync(download);
            saved.Content.Headers.ContentDisposition!.ToString().ShouldContain("basvuru-dosyasi.docx");
            (await saved.Content.ReadAsByteArrayAsync()).ShouldBe([4, 5]);

            // Tarayıcının açamadığı tür görüntüleme istense de indirilir.
            var word = await client.GetAsync(download + "&inline=true");
            word.Content.Headers.ContentType!.MediaType.ShouldBe("application/octet-stream");
            word.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        });

        await WithTenantClientAsync(otherTenant, async client =>
        {
            (await UploadPackageAsync(client, id.Value, "baska.pdf", [9])).IsSuccessStatusCode.ShouldBeFalse();
            (await client.GetAsync(download)).IsSuccessStatusCode.ShouldBeFalse();
            Count().ShouldBe(before + 1, "bağlanamayan yükleme sahipsiz dosya bırakmaz");
        });
    }

    [Fact]
    public async Task Onayli_Evrak_Varsa_Dosya_Evraklardan_Da_Olusturulur()
    {
        var (tenantId, _, id) = await SetupAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var document = new GrantApplicationDocument(Guid.NewGuid(), tenantId, id!.Value, null, "Bütçe",
                GrantDocumentObligation.Kosullu, GrantPartyRole.Firma, requiresESignature: false, order: 0);
            document.RegisterUpload(DateTime.Now);
            document.Approve(null, DateTime.Now);
            await GetRequiredService<IRepository<GrantApplicationDocument, Guid>>().InsertAsync(document, autoSave: true);
            await uow.CompleteAsync();
        }

        (await GetResponseAsStringAsync($"/Grants/File?id={id}&section=BasvuruKaydi")).ShouldContain("id=\"PackageBuildBtn\"");
    }

    private static async Task<HttpResponseMessage> UploadPackageAsync(
        HttpClient client, Guid applicationId, string fileName, byte[] bytes)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(applicationId.ToString()), "applicationId" },
            { new StringContent(await GrantProgramFile_Tests.TokenAsync(client)), "__RequestVerificationToken" },
            { new ByteArrayContent(bytes), "file", fileName }
        };
        return await client.PostAsync("/Grants/Documents?handler=UploadPackage", form);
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
            doc.DocumentNode.SelectNodes("//script[contains(@src,'GrantFileText')]").ShouldNotBeNull(url);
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
        keys.AddRange(Enum.GetNames<GrantFileDateKind>().Select(n => "Date:" + n));
        keys.AddRange(Enum.GetNames<GrantFileListGroup>().Append("All").Select(n => "Group:" + n));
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
