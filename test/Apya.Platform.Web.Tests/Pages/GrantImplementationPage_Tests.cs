using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// 6c · Uygulama &amp; Tahsilat. Test host'u host bağlamında koşar (danışman);
/// firma tarafı <c>ICurrentTenant.Change</c> ile okunur.
/// </summary>
public class GrantImplementationPage_Tests : PlatformWebTestBase
{
    private readonly IGrantImplementationAppService _impl;
    private readonly ICurrentTenant _currentTenant;

    public GrantImplementationPage_Tests()
    {
        _impl = GetRequiredService<IGrantImplementationAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
    }

    private async Task<(Guid TenantId, Guid ApplicationId, Guid TrancheId)> SetupAsync(bool withProject = false)
    {
        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        var tenantManager = GetRequiredService<ITenantManager>();
        var tenantRepo = GetRequiredService<ITenantRepository>();

        Guid tenantId;
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var tenant = await tenantManager.CreateAsync("Uygulama-" + Guid.NewGuid().ToString("N")[..6]);
            await tenantRepo.InsertAsync(tenant, autoSave: true);
            tenantId = tenant.Id;
            await uow.CompleteAsync();
        }

        Guid applicationId, trancheId;
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();
            var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();
            var trancheRepo = GetRequiredService<IRepository<GrantDisbursementTranche, Guid>>();

            var call = (await callRepo.GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
            var application = new GrantApplication(Guid.NewGuid(), tenantId, call.Id);
            application.AdvanceStage(GrantApplicationStage.Odeme, 1_000_000m);
            if (withProject)
            {
                // Rapor yazımı proje başlayınca açılır.
                var project = new Apya.Platform.Projects.Project(
                    Guid.NewGuid(), tenantId, null, "Hibe projesi", "PRJ-" + Guid.NewGuid().ToString("N")[..8], string.Empty);
                await GetRequiredService<IRepository<Apya.Platform.Projects.Project, Guid>>().InsertAsync(project, autoSave: true);
                application.LinkToProject(project.Id);
            }
            await appRepo.InsertAsync(application, autoSave: true);
            applicationId = application.Id;

            var tranche = new GrantDisbursementTranche(
                Guid.NewGuid(), tenantId, application.Id, 1, 400_000m, DateTime.Now.AddDays(20));
            await trancheRepo.InsertAsync(tranche, autoSave: true);
            trancheId = tranche.Id;

            await uow.CompleteAsync();
        }

        return (tenantId, applicationId, trancheId);
    }

    [Fact]
    public async Task Sayfa_Render_Oluyor()
    {
        var (_, id, _) = await SetupAsync();

        var html = await GetResponseAsStringAsync($"/Grants/Implementation?id={id}");

        html.ShouldContain("apya-im-layout");
        html.ShouldContain("Rapor-dilim zinciri");
        System.Text.RegularExpressions.Regex.IsMatch(html, @"Implementation[^""]*\.js")
            .ShouldBeTrue("sayfa demeti Implementation.js içermeli");
    }

    [Fact]
    public async Task Tahsilat_Ozeti_Hesaplanir()
    {
        var (_, id, trancheId) = await SetupAsync();

        var before = await _impl.GetAsync(id);
        before.ApprovedAmount.ShouldBe(1_000_000m);
        before.CollectedAmount.ShouldBe(0m);
        before.RemainingAmount.ShouldBe(1_000_000m);
        before.CollectedPercent.ShouldBe(0);

        var after = await _impl.MarkTranchePaidAsync(trancheId);
        after.CollectedAmount.ShouldBe(400_000m);
        after.RemainingAmount.ShouldBe(600_000m);
        after.CollectedPercent.ShouldBe(40);
    }

    [Fact]
    public async Task Tutarlar_Programin_Para_Birimiyle_Doner()
    {
        var (_, id, _) = await SetupAsync();

        // SetupAsync'in seçtiği çağrı (ilk açık çağrı) döviz programına çevrilir.
        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            var call = (await GetRequiredService<IRepository<GrantCall, Guid>>()
                .GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
            var grantRepo = GetRequiredService<IRepository<Grant, Guid>>();
            var grant = await grantRepo.GetAsync(call.GrantId);
            grant.Currency = GrantCurrencies.Eur;
            await grantRepo.UpdateAsync(grant, autoSave: true);
            await uow.CompleteAsync();
        }

        (await _impl.GetAsync(id)).Currency.ShouldBe(GrantCurrencies.Eur,
            "onaylanan, tahsil edilen tutar ve dilimler programın para birimindedir");
        (await GetRequiredService<IGrantApplicationHostAppService>().GetListAsync()).Single(a => a.Id == id)
            .Currency.ShouldBe(GrantCurrencies.Eur, "danışman dilimi programın para birimiyle girer");
        (await GetRequiredService<IGrantFileAppService>().GetListAsync()).Single(f => f.ApplicationId == id)
            .Currency.ShouldBe(GrantCurrencies.Eur, "danışmanın Excel çıktısı");
    }

    [Fact]
    public async Task Rapora_Bagli_Dilim_Rapor_Onaylanmadan_Odenemez()
    {
        var (_, id, trancheId) = await SetupAsync(withProject: true);

        var withReport = await _impl.SaveReportAsync(new SaveGrantReportInput
        {
            ApplicationId = id,
            Title = "1. ara rapor",
            DueDate = DateTime.Now.AddDays(15),
            TrancheId = trancheId
        });

        var link = withReport.Chain.Single(c => c.TrancheId == trancheId);
        link.PaymentBlocked.ShouldBeTrue("rapor onaylanmadan ödeme kapalı");

        await Should.ThrowAsync<BusinessException>(async () => await _impl.MarkTranchePaidAsync(trancheId));

        // Rapor onaylanınca ödeme açılır.
        await _impl.SetReportStatusAsync(new SetGrantReportStatusInput
        {
            ReportId = link.ReportId,
            Status = GrantReportStatus.Onaylandi
        });

        var paid = await _impl.MarkTranchePaidAsync(trancheId);
        paid.CollectedAmount.ShouldBe(400_000m);
    }

    [Fact]
    public async Task Dilim_Penceresinden_Odendi_Rapor_Kapisini_Asamaz()
    {
        var (_, id, trancheId) = await SetupAsync(withProject: true);
        var host = GetRequiredService<IGrantApplicationHostAppService>();
        var withReport = await _impl.SaveReportAsync(new SaveGrantReportInput
        {
            ApplicationId = id, Title = "1. ara rapor", TrancheId = trancheId
        });
        var reportId = withReport.Chain.Single(c => c.TrancheId == trancheId).ReportId;

        // Ödemeye geçmeyen düzenleme kapıya takılmaz.
        await host.UpdateTrancheAsync(trancheId, new CreateUpdateTrancheDto
        {
            SequenceNo = 1, Amount = 450_000m, Status = GrantDisbursementTrancheStatus.TalepEdildi
        });

        var paid = new CreateUpdateTrancheDto
        {
            SequenceNo = 1, Amount = 450_000m, Status = GrantDisbursementTrancheStatus.Odendi
        };
        var ex = await Should.ThrowAsync<BusinessException>(async () => await host.UpdateTrancheAsync(trancheId, paid));
        ex.Code.ShouldBe(PlatformDomainErrorCodes.GrantTranchePaymentBlockedByReport);
        (await _impl.GetAsync(id)).CollectedAmount.ShouldBe(0m);

        await _impl.SetReportStatusAsync(new SetGrantReportStatusInput
        {
            ReportId = reportId, Status = GrantReportStatus.Onaylandi
        });
        await host.UpdateTrancheAsync(trancheId, paid);

        (await _impl.GetAsync(id)).CollectedAmount.ShouldBe(450_000m);
    }

    [Fact]
    public async Task Negatif_Tutarlar_Dogrulamada_Reddedilir()
    {
        var (_, id, trancheId) = await SetupAsync();
        var host = GetRequiredService<IGrantApplicationHostAppService>();
        var calls = GetRequiredService<IGrantCallAppService>();

        await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
            await host.UpdateTrancheAsync(trancheId, new CreateUpdateTrancheDto { SequenceNo = 1, Amount = -50_000m }));
        await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
            await host.AddTrancheAsync(id, new CreateUpdateTrancheDto { SequenceNo = 0, Amount = 100_000m }));
        await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
            await host.AdvanceStageAsync(new AdvanceApplicationStageInput
            {
                ApplicationId = id, Stage = GrantApplicationStage.Onay, ApprovedAmount = -1m
            }));
        await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(async () =>
            await calls.CreateAsync(new CreateUpdateGrantCallDto
            {
                GrantId = Guid.NewGuid(), Period = "2026/9", Budget = -1m
            }));

        (await _impl.GetAsync(id)).ApprovedAmount.ShouldBe(1_000_000m);
    }

    [Fact]
    public async Task Rapora_Bagli_Olmayan_Dilim_Dogrudan_Odenir()
    {
        var (_, id, trancheId) = await SetupAsync();

        var dto = await _impl.MarkTranchePaidAsync(trancheId);

        dto.Chain.ShouldContain(c => c.TrancheId == trancheId && c.TrancheStatus == GrantDisbursementTrancheStatus.Odendi);
    }

    [Fact]
    public async Task Rapor_Bolumleri_Ayri_Durum_Tasir()
    {
        var (_, id, _) = await SetupAsync(withProject: true);
        var withReport = await _impl.SaveReportAsync(new SaveGrantReportInput
        {
            ApplicationId = id, Title = "2. ara rapor"
        });
        var reportId = withReport.Chain.First(c => c.ReportId != Guid.Empty).ReportId;

        await _impl.AddSectionAsync(new AddGrantReportSectionInput { ReportId = reportId, Name = "Teknik" });
        var withSections = await _impl.AddSectionAsync(new AddGrantReportSectionInput
        {
            ReportId = reportId, Name = "Mali"
        });

        var sections = withSections.Chain.Single(c => c.ReportId == reportId).Sections;
        sections.Count.ShouldBe(2);

        var updated = await _impl.SetSectionStatusAsync(new SetGrantReportSectionStatusInput
        {
            SectionId = sections.Single(s => s.Name == "Mali").Id,
            Status = GrantReportStatus.Hazirlaniyor,
            Note = "3 fatura eksik"
        });

        var mali = updated.Chain.Single(c => c.ReportId == reportId).Sections.Single(s => s.Name == "Mali");
        mali.Status.ShouldBe(GrantReportStatus.Hazirlaniyor);
        mali.Note.ShouldBe("3 fatura eksik");
    }

    [Fact]
    public async Task Yaklasan_Yukumlulukler_Tarihe_Gore_Siralanir()
    {
        var (_, id, _) = await SetupAsync(withProject: true);
        await _impl.SaveReportAsync(new SaveGrantReportInput
        {
            ApplicationId = id, Title = "Sonuç raporu", DueDate = DateTime.Now.AddDays(45)
        });

        var dto = await _impl.GetAsync(id);

        dto.Obligations.ShouldNotBeEmpty();
        dto.Obligations.Select(o => o.DueDate)
            .ShouldBe(dto.Obligations.Select(o => o.DueDate).OrderBy(d => d));
        dto.Obligations.ShouldContain(o => o.Kind == GrantObligationKind.TrancheDue);
    }

    [Fact]
    public async Task Proje_Yoksa_Butce_Gerceklesmesi_Bos_Doner()
    {
        var (_, id, _) = await SetupAsync();

        var dto = await _impl.GetAsync(id);

        dto.HasProject.ShouldBeFalse();
        dto.Budget.ShouldBeEmpty("harcama kayıtları projede tutulur; proje yoksa gerçekleşme yok");
    }

    /// <summary>
    /// Raporlar bölümü proje başlayınca etkinleşir: öncesinde okunur, düğmeler kapalıdır ve yazma ucu
    /// sunucuda da reddedilir.
    /// </summary>
    [Fact]
    public async Task Proje_Baslamadan_Rapor_Yazilamaz()
    {
        var (_, id, _) = await SetupAsync();

        (await _impl.GetAsync(id)).CanManage.ShouldBeFalse();
        var ex = await Should.ThrowAsync<BusinessException>(() => _impl.SaveReportAsync(new SaveGrantReportInput
        {
            ApplicationId = id, Title = "Erken rapor"
        }));
        ex.Code.ShouldBe(PlatformDomainErrorCodes.GrantFileSectionNotEnabled);

        var (_, started, _) = await SetupAsync(withProject: true);
        (await _impl.GetAsync(started)).CanManage.ShouldBeTrue();
    }

    /// <summary>
    /// Kaleme bağlanmamış gider hibe gerçekleşmesinden SESSİZCE düşüyordu: kullanım oranları olduğundan
    /// düşük görünüyor, ekran bunu hiç söylemiyordu. Proje bütçe ekranının "kaleme atanmamış" rakamıyla
    /// aynı semantik (ham tutar toplamı) ayrıca döner.
    /// </summary>
    [Fact]
    public async Task Kaleme_Baglanmamis_Gider_Gerceklesmede_Ayrica_Gosterilir()
    {
        var (tenantId, id, _) = await SetupAsync();

        using (var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            using (_currentTenant.Change(tenantId))
            {
                var project = new Apya.Platform.Projects.Project(
                    Guid.NewGuid(), tenantId, null, "Hibe projesi", "PRJ-2026-901", string.Empty);
                await GetRequiredService<IRepository<Apya.Platform.Projects.Project, Guid>>().InsertAsync(project, autoSave: true);

                var line = new Apya.Platform.ProjectBudgets.ProjectBudgetLine(
                    Guid.NewGuid(), tenantId, project.Id, "Personnel", "Personel", 500_000m, 500_000m);
                await GetRequiredService<IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid>>()
                    .InsertAsync(line, autoSave: true);

                var cash = new Apya.Platform.CashAccounts.CashAccount(Guid.NewGuid(), "Banka", tenantId: tenantId);
                await GetRequiredService<IRepository<Apya.Platform.CashAccounts.CashAccount, Guid>>().InsertAsync(cash, autoSave: true);

                var expenses = GetRequiredService<IRepository<Apya.Platform.Expenses.Expense, Guid>>();
                Apya.Platform.Expenses.Expense Spend(string title, decimal amount) => new(
                    Guid.NewGuid(), title, amount, cash.Id, DateTime.Today, projectId: project.Id, tenantId: tenantId);
                var salary = Spend("Maaş", 100_000m);
                salary.BudgetLineId = line.Id;
                await expenses.InsertAsync(salary, autoSave: true);
                await expenses.InsertAsync(Spend("Ofis kirası", 30_000m), autoSave: true);
                await expenses.InsertAsync(Spend("Kargo", 2_500m), autoSave: true);

                var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();
                var application = await appRepo.GetAsync(id);
                application.LinkToProject(project.Id);
                await appRepo.UpdateAsync(application, autoSave: true);
            }
            await uow.CompleteAsync();
        }

        var dto = await _impl.GetAsync(id);

        dto.Budget.Single().SpentAmount.ShouldBe(100_000m);
        dto.UnassignedExpenseCount.ShouldBe(2);
        dto.UnassignedSpentAmount.ShouldBe(32_500m);
    }

    [Fact]
    public async Task Firma_Okur_Ama_Rapor_Durumu_Degistiremez()
    {
        var (tenantId, id, _) = await SetupAsync(withProject: true);

        using (_currentTenant.Change(tenantId))
        {
            var dto = await _impl.GetAsync(id);
            dto.ApprovedAmount.ShouldBe(1_000_000m);
            dto.CanManage.ShouldBeFalse("rapor ve tahsilat danışmanın işi");

            await Should.ThrowAsync<Volo.Abp.Authorization.AbpAuthorizationException>(async () =>
                await _impl.SaveReportAsync(new SaveGrantReportInput
                {
                    ApplicationId = id, Title = "Firma raporu"
                }));
        }
    }

    // ── Bölüm durumu tek pencerede ───────────────────────────────────────────

    /// <summary>
    /// Bölüm durumu iki ARDIŞIK istem kutusuyla giriliyordu: önce durum, sonra not. Not kutusunda
    /// vazgeçmek kaydı durdurmuyordu — durum yine yazılıyor, kutu boş açıldığı için bölümün mevcut
    /// notu da siliniyordu. Artık ikisi tek pencerede; not sınırı sunucudakiyle aynı.
    /// </summary>
    [Fact]
    public async Task Bolum_Durumu_Penceresi_Durumu_Ve_Notu_Birlikte_Sorar()
    {
        var (_, id, _) = await SetupAsync();

        var doc = new HtmlAgilityPack.HtmlDocument();
        doc.LoadHtml(await GetResponseAsStringAsync($"/Grants/Implementation?id={id}"));

        var modal = doc.DocumentNode.SelectSingleNode("//div[@id='SectionStatusModal']");
        modal.ShouldNotBeNull("bölüm durumu penceresi sayfada yok");

        // Seçenekler enum'un kendisinden: yeni bir durum eklenirse pencere onu da sunar.
        modal!.SelectNodes(".//select[@id='SectionStatus']/option")!
            .Select(o => o.GetAttributeValue("value", ""))
            .ShouldBe(Enum.GetValues<GrantReportStatus>().Select(s => ((int)s).ToString()));

        var note = modal.SelectSingleNode(".//input[@id='SectionNote']");
        note.ShouldNotBeNull("not alanı pencerede olmalı");
        note!.GetAttributeValue("maxlength", "").ShouldBe("256");

        modal.SelectSingleNode(".//button[@id='SectionStatusSaveBtn']").ShouldNotBeNull();
    }

    /// <summary>
    /// Betik tarafı: bölüm durumu için istem zinciri kalktı. Kalan üç istem kutusu tek alanlıdır
    /// (rapor ekle, rapor durumu, bölüm ekle) — zincir değil.
    /// </summary>
    [Fact]
    public void Bolum_Durumu_Icin_Ardisik_Istem_Kutusu_Kalmadi()
    {
        var script = System.IO.File.ReadAllText(
            System.IO.Path.Combine(WebProjectRoot(), "Pages", "Grants", "Implementation.js"));

        System.Text.RegularExpressions.Regex.Matches(script, @"abp\.message\.prompt\(").Count
            .ShouldBe(3, "bölüm durumu girişi istem kutusuna geri dönmüş");
        script.ShouldNotContain("Grants:Impl:SectionNotePrompt", Case.Sensitive);
        script.ShouldContain("#SectionStatusSaveBtn", Case.Sensitive);
    }

    private static string WebProjectRoot()
    {
        var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = System.IO.Path.Combine(dir.FullName, "src", "Apya.Platform.Web");
            if (System.IO.Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new System.IO.DirectoryNotFoundException("Apya.Platform.Web proje kökü bulunamadı.");
    }
}
