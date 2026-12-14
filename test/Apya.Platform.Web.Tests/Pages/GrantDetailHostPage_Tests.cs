using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// 2d · Başvuru detayı (danışman görünümü). Test host'u host bağlamında koşar;
/// servis zaten host-only.
/// </summary>
public class GrantDetailHostPage_Tests : PlatformWebTestBase
{
    private readonly IGrantApplicationDetailAppService _detail;

    public GrantDetailHostPage_Tests()
    {
        _detail = GetRequiredService<IGrantApplicationDetailAppService>();
    }

    private async Task<Guid> SetupAsync(bool withTemplate = true)
    {
        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(requiresNew: true);

        var callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();
        var grantRepo = GetRequiredService<IRepository<Grant, Guid>>();
        var templateRepo = GetRequiredService<IRepository<GrantStageTemplate, Guid>>();
        var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();

        var call = (await callRepo.GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
        var grant = await grantRepo.GetAsync(call.GrantId);
        grant.StageTemplateId = withTemplate
            ? (await templateRepo.GetListAsync()).First().Id
            : null;
        await grantRepo.UpdateAsync(grant, autoSave: true);

        var application = await appRepo.FirstOrDefaultAsync(a => a.GrantCallId == call.Id);
        if (application == null)
        {
            application = new GrantApplication(Guid.NewGuid(), null, call.Id);
            await appRepo.InsertAsync(application, autoSave: true);
        }

        await uow.CompleteAsync();
        return application.Id;
    }

    [Fact]
    public async Task Detay_Sayfasi_Render_Oluyor()
    {
        var id = await SetupAsync();

        var html = await GetResponseAsStringAsync($"/Grants/DetailHost?id={id}");

        html.ShouldContain("apya-dh-layout");
        html.ShouldContain("Danışmanlık kaydı");
        System.Text.RegularExpressions.Regex.IsMatch(html, @"DetailHost[^""]*\.js")
            .ShouldBeTrue("sayfa demeti DetailHost.js içermeli");
    }

    /// <summary>
    /// H-02 · Kurum kararını giren uç (SaveDecisionAsync) vardı ama hiçbir ekranda düğmesi yoktu;
    /// karar, itiraz ve zorunlu "karar" bildirimi hiç oluşmuyordu. Giriş bu ekranın sağ panelinde.
    /// </summary>
    [Fact]
    public async Task Kurum_Karari_Karti_Ve_Penceresi_Render_Olur()
    {
        var id = await SetupAsync();

        var html = await GetResponseAsStringAsync($"/Grants/DetailHost?id={id}");

        html.ShouldContain("id=\"decision\"");
        html.ShouldContain("DecisionModal");
        html.ShouldContain("Kurum kararını gir");
        // Varsayılan seçim yok: yanlışlıkla red kaydedilmesin.
        html.ShouldContain("<option value=\"\" disabled selected>");
        html.ShouldContain("abp-data-datepicker=\"false\"");
    }

    [Fact]
    public async Task Id_Verilmezse_Listeye_Yonlendirir()
    {
        var response = await Client.GetAsync("/Grants/DetailHost");

        ((int)response.StatusCode).ShouldBe(302);
        response.Headers.Location!.ToString().ShouldContain("/Grants/Applications");
    }

    /// <summary>
    /// K21 · Aşamayı olaylar ilerletir, düğme gizlidir. Danışman ataması yalnız panodaydı; pano
    /// menüden kalktığı için bu ekrana taşındı.
    /// </summary>
    [Fact]
    public async Task Ilerlet_Gizli_Danisman_Atamasi_Gorunur()
    {
        var id = await SetupAsync();

        var html = await GetResponseAsStringAsync($"/Grants/DetailHost?id={id}");

        html.ShouldContain("d-none\" id=\"AdvanceBtn\"");
        html.ShouldContain("id=\"AssignBtn\"");
    }

    /// <summary>
    /// K21 · Adımı hiç yazılmamış başvuruda hizalama çalışmıyordu; ilerlet düğmesi gizlenince
    /// şablonlu programda adım sonsuza dek ilk sırada kalırdı.
    /// </summary>
    [Fact]
    public async Task Gonderim_Sablon_Adimini_Da_Ilerletir()
    {
        await SetupAsync();
        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();
        var stepRepo = GetRequiredService<IRepository<GrantStageTemplateStep, Guid>>();
        Guid id;
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var grant = (await GetRequiredService<IRepository<Grant, Guid>>().GetListAsync(g => g.StageTemplateId != null)).First();
            var call = new GrantCall(Guid.NewGuid(), grant.Id, "2099/1", GrantCallStatus.Acik);
            await GetRequiredService<IRepository<GrantCall, Guid>>().InsertAsync(call, autoSave: true);
            var application = new GrantApplication(Guid.NewGuid(), null, call.Id);
            await appRepo.InsertAsync(application, autoSave: true);
            id = application.Id;
            await uow.CompleteAsync();
        }

        await GetRequiredService<IGrantApplicationWizardAppService>().SubmitAsync(id);

        using var readUow = uowManager.Begin(requiresNew: true);
        var submitted = await appRepo.GetAsync(id);
        submitted.Stage.ShouldBe(GrantApplicationStage.Degerlendirme);
        (await stepRepo.GetAsync(submitted.CurrentStepId!.Value)).Stage.ShouldBe(GrantApplicationStage.Degerlendirme);
    }

    [Fact]
    public async Task Kunye_Ve_Adimlar_Doner()
    {
        var id = await SetupAsync();

        var dto = await _detail.GetAsync(id);

        dto.Reference.ShouldStartWith("GA-");
        dto.GrantName.ShouldNotBeNullOrWhiteSpace();
        dto.Steps.ShouldNotBeEmpty();
        dto.Steps.Count(s => s.IsCurrent).ShouldBe(1, "her zaman tek bir güncel adım olmalı");
        dto.Sections.ShouldContain(s => s.Key == GrantApplicationDetailAppService.SectionBudget);
    }

    [Fact]
    public async Task Asama_Ilerletilir_Ve_Akisa_Yazilir()
    {
        var id = await SetupAsync();
        var before = await _detail.GetAsync(id);
        var currentIndex = before.Steps.FindIndex(s => s.IsCurrent);

        var after = await _detail.AdvanceToNextStepAsync(id);

        after.Steps.FindIndex(s => s.IsCurrent).ShouldBe(currentIndex + 1);
        after.Activities.ShouldContain(a => a.Channel == GrantDetailActivityChannel.Stage
                                            && a.Kind == GrantActivityKind.StageMoved);
    }

    [Fact]
    public async Task Son_Adimdan_Sonra_Ilerletilemez()
    {
        var id = await SetupAsync();
        var dto = await _detail.GetAsync(id);

        // Son adıma kadar ilerlet.
        for (var i = dto.Steps.FindIndex(s => s.IsCurrent); i < dto.Steps.Count - 1; i++)
        {
            dto = await _detail.AdvanceToNextStepAsync(id);
        }

        await Should.ThrowAsync<BusinessException>(async () => await _detail.AdvanceToNextStepAsync(id));
    }

    [Fact]
    public async Task Sablonsuz_Programda_Ilerletme_Reddedilir()
    {
        var id = await SetupAsync(withTemplate: false);

        await Should.ThrowAsync<BusinessException>(async () => await _detail.AdvanceToNextStepAsync(id));
    }

    [Fact]
    public async Task Danismanlik_Suresi_Toplanir()
    {
        var id = await SetupAsync();

        await _detail.AddConsultingLogAsync(new AddGrantConsultingLogInput
        {
            ApplicationId = id, Hours = 2.5m, Note = "Kick-off görüşmesi"
        });
        var dto = await _detail.AddConsultingLogAsync(new AddGrantConsultingLogInput
        {
            ApplicationId = id, Hours = 1.25m
        });

        dto.TotalHours.ShouldBe(3.75m);
        dto.ConsultingLogs.Count.ShouldBe(2);
        dto.ConsultingLogs.ShouldContain(x => x.Note == "Kick-off görüşmesi");
    }

    [Fact]
    public async Task Gecersiz_Sure_Reddedilir()
    {
        var id = await SetupAsync();

        // Tek kayıtta bir günden fazla süre veri hatasıdır. Sınır DTO'daki [Range] ile
        // domain guard'ından ÖNCE yakalanır; entity guard doğrudan kullanımı korur.
        await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
            await _detail.AddConsultingLogAsync(new AddGrantConsultingLogInput
            {
                ApplicationId = id, Hours = 25m
            }));
    }

    [Fact]
    public async Task Basari_Primi_Tahmini_Geliri_Uretir()
    {
        var id = await SetupAsync();
        var wizard = GetRequiredService<IGrantApplicationWizardAppService>();

        // Bütçe girilmemişse gelir hesaplanamaz.
        var withoutBudget = await _detail.SetSuccessFeeAsync(new SetGrantSuccessFeeInput
        {
            ApplicationId = id, Percent = 4m
        });
        withoutBudget.SuccessFeePercent.ShouldBe(4m);

        // Bütçe girilince talep edilen destek üzerinden hesaplanır.
        var costItemRepo = GetRequiredService<IRepository<GrantEligibleCostItem, Guid>>();
        var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();
        var grantRepo = GetRequiredService<IRepository<Grant, Guid>>();
        var callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();

        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var application = await appRepo.GetAsync(id);
            var call = await callRepo.GetAsync(application.GrantCallId);
            var grant = await grantRepo.GetAsync(call.GrantId);
            grant.SupportRatePercent = 50;
            grant.MaxAmount = 10_000_000m;
            await grantRepo.UpdateAsync(grant, autoSave: true);

            if ((await costItemRepo.GetListAsync(c => c.GrantId == grant.Id))
                .All(c => c.Kind != GrantCostItemKind.Personel))
            {
                await costItemRepo.InsertAsync(
                    new GrantEligibleCostItem(Guid.NewGuid(), grant.Id, GrantCostItemKind.Personel, null),
                    autoSave: true);
            }
            await uow.CompleteAsync();
        }

        await wizard.SaveBudgetLineAsync(new SaveWizardBudgetLineInput
        {
            ApplicationId = id, Kind = GrantCostItemKind.Personel, Amount = 1_000_000m
        });

        var dto = await _detail.GetAsync(id);
        // 1.000.000 × %50 destek = 500.000 → %4 prim = 20.000
        dto.EstimatedRevenue.ShouldBe(20_000m);
    }

    [Fact]
    public async Task Akis_Uc_Kaynagi_Birlestirir()
    {
        var id = await SetupAsync();
        var wizard = GetRequiredService<IGrantApplicationWizardAppService>();
        var documents = GetRequiredService<IGrantApplicationDocumentAppService>();

        await wizard.SendMessageAsync(new SendWizardMessageInput
        {
            ApplicationId = id, Body = "Bütçe kalemlerini bugün kapatalım."
        });

        var console = await documents.GetAsync(id);
        if (console.Documents.Count > 0)
        {
            await documents.RegisterVersionAsync(new RegisterGrantDocumentVersionInput
            {
                DocumentId = console.Documents[0].Id,
                StoredFileName = Guid.NewGuid() + ".pdf",
                OriginalFileName = "form.pdf",
                SizeBytes = 512
            });
        }

        await _detail.AdvanceToNextStepAsync(id);

        var dto = await _detail.GetAsync(id);
        dto.Activities.ShouldContain(a => a.Channel == GrantDetailActivityChannel.Message);
        dto.Activities.ShouldContain(a => a.Channel == GrantDetailActivityChannel.Stage);
        if (console.Documents.Count > 0)
        {
            dto.Activities.ShouldContain(a => a.Channel == GrantDetailActivityChannel.Document
                                              && a.VersionNo == 1);
        }

        // En yeni hareket başta döner.
        dto.Activities.Select(a => a.At).ShouldBe(dto.Activities.Select(a => a.At).OrderByDescending(x => x));
    }

    [Fact]
    public async Task Gonderim_Bolumu_Zorunlu_Evrak_Tamamlanana_Kadar_Kilitli()
    {
        var id = await SetupAsync();
        var documents = GetRequiredService<IGrantApplicationDocumentAppService>();
        var console = await documents.GetAsync(id);

        var dto = await _detail.GetAsync(id);
        var submit = dto.Sections.Single(s => s.Key == GrantApplicationDetailAppService.SectionSubmit);

        if (console.Documents.Any(d => d.Obligation == GrantDocumentObligation.Zorunlu
                                       && d.Status != GrantDocumentStatus.Onaylandi))
        {
            submit.State.ShouldBe(GrantDetailSectionState.Locked);
        }
    }

    [Fact]
    public async Task Evrak_Bolumu_Evrak_Takibi_Acilmadan_Sablondan_Sayilir()
    {
        var id = await SetupAsync();
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var application = await GetRequiredService<IRepository<GrantApplication, Guid>>().GetAsync(id);
            var call = await GetRequiredService<IRepository<GrantCall, Guid>>().GetAsync(application.GrantCallId);
            await GetRequiredService<IRepository<GrantDocumentRequirement, Guid>>().InsertAsync(
                new GrantDocumentRequirement(Guid.NewGuid(), call.GrantId, 0, "Proje öneri formu")
                {
                    Obligation = GrantDocumentObligation.Zorunlu,
                    UploaderParty = GrantPartyRole.Firma
                }, autoSave: true);
            await uow.CompleteAsync();
        }

        // Evrak takibi (IGrantApplicationDocumentAppService.GetAsync) HİÇ çağrılmadı.
        await _detail.GetAsync(id);
        var dto = await _detail.GetAsync(id);

        var documents = dto.Sections.Single(s => s.Key == GrantApplicationDetailAppService.SectionDocuments);
        documents.Total.ShouldBe(1);
        documents.State.ShouldBe(GrantDetailSectionState.InProgress);
        documents.Party.ShouldBe(GrantPartyRole.Firma);

        // İki ekran da listeyi türetir; ikinci açılış satırı çoğaltmamalı.
        var console = await GetRequiredService<IGrantApplicationDocumentAppService>().GetAsync(id);
        console.Documents.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Evraksiz_Basvuruda_Gonderim_Kilitli()
    {
        // Şablonda evrak yok: zorunlu sayısı 0, gönderilecek paket de yok.
        var id = await SetupAsync();

        var dto = await _detail.GetAsync(id);

        dto.Sections.Single(s => s.Key == GrantApplicationDetailAppService.SectionDocuments)
            .Total.ShouldBe(0);
        dto.Sections.Single(s => s.Key == GrantApplicationDetailAppService.SectionSubmit)
            .State.ShouldBe(GrantDetailSectionState.Locked);
    }
}
