using System;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.TenantManagement;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// 2b · İki taraflı evrak takibi. Test host'u HOST bağlamında koşar, yani çağıran
/// danışman rolündedir — inceleme yolları burada doğrulanabilir.
/// </summary>
public class GrantDocumentsPage_Tests : PlatformWebTestBase
{
    private readonly IGrantApplicationDocumentAppService _documents;

    public GrantDocumentsPage_Tests()
    {
        _documents = GetRequiredService<IGrantApplicationDocumentAppService>();
    }

    /// <summary>Programa iki evrak şartı + açık çağrıya başvuru kurar.</summary>
    private async Task<Guid> CreateApplicationAsync()
    {
        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(requiresNew: true);

        var callRepo = GetRequiredService<IRepository<GrantCall, Guid>>();
        var reqRepo = GetRequiredService<IRepository<GrantDocumentRequirement, Guid>>();
        var appRepo = GetRequiredService<IRepository<GrantApplication, Guid>>();

        var call = (await callRepo.GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();

        // "Açık çağrı" tarihiyle birlikte açık olmalı: tohumlanan çağrıların son başvuru tarihi
        // takvimle birlikte geçer ve gönderim kapısı tarihe de bakar (LIF-05).
        if (call.IsPastDeadline(DateTime.Now))
        {
            call.SetSchedule(call.OpenDate, DateTime.Now.Date.AddDays(30));
            await callRepo.UpdateAsync(call, autoSave: true);
        }
        var existing = await reqRepo.GetListAsync(r => r.GrantId == call.GrantId);

        if (existing.All(r => r.Name != "Proje öneri formu"))
        {
            await reqRepo.InsertAsync(
                new GrantDocumentRequirement(Guid.NewGuid(), call.GrantId, 0, "Proje öneri formu")
                {
                    Obligation = GrantDocumentObligation.Zorunlu,
                    UploaderParty = GrantPartyRole.Firma
                }, autoSave: true);
        }
        if (existing.All(r => r.Name != "Ortaklık protokolü"))
        {
            await reqRepo.InsertAsync(
                new GrantDocumentRequirement(Guid.NewGuid(), call.GrantId, 1, "Ortaklık protokolü")
                {
                    Obligation = GrantDocumentObligation.Kosullu,
                    UploaderParty = GrantPartyRole.Danisman,
                    RequiresESignature = true
                }, autoSave: true);
        }

        var application = await appRepo.FirstOrDefaultAsync(a => a.GrantCallId == call.Id);
        if (application == null)
        {
            application = new GrantApplication(Guid.NewGuid(), null, call.Id);
            await appRepo.InsertAsync(application, autoSave: true);
        }

        await uow.CompleteAsync();
        return application.Id;
    }

    /// <summary>
    /// Kiracıya ait başvuru — canlıdaki gerçek durum: firma kiracıdadır, danışman
    /// host'tan bakar. <see cref="CreateApplicationAsync"/> başvuruyu host'a kurar.
    /// </summary>
    private async Task<Guid> CreateTenantApplicationAsync()
    {
        await CreateApplicationAsync(); // çağrının evrak şartlarını kurar

        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using var uow = uowManager.Begin(requiresNew: true);

        var tenant = await GetRequiredService<ITenantManager>().CreateAsync("Evrak-" + Guid.NewGuid().ToString("N")[..6]);
        await GetRequiredService<ITenantRepository>().InsertAsync(tenant, autoSave: true);

        var call = (await GetRequiredService<IRepository<GrantCall, Guid>>()
            .GetListAsync(c => c.Status == GrantCallStatus.Acik)).First();
        var application = new GrantApplication(Guid.NewGuid(), tenant.Id, call.Id);
        await GetRequiredService<IRepository<GrantApplication, Guid>>().InsertAsync(application, autoSave: true);

        await uow.CompleteAsync();
        return application.Id;
    }

    private async Task<Guid> UploadAsync(Guid documentId, string fileName = "form-v1.pdf")
    {
        var dto = await _documents.RegisterVersionAsync(new RegisterGrantDocumentVersionInput
        {
            DocumentId = documentId,
            StoredFileName = Guid.NewGuid() + ".pdf",
            OriginalFileName = fileName,
            SizeBytes = 1024,
            Note = "şablondan oluşturuldu"
        });
        return dto.Documents.Single(d => d.Id == documentId).LatestVersion!.Id;
    }

    [Fact]
    public async Task Evrak_Sayfasi_Render_Oluyor()
    {
        var id = await CreateApplicationAsync();

        var html = await GetResponseAsStringAsync($"/Grants/Documents?id={id}");

        html.ShouldContain("apya-doc-layout");
        html.ShouldContain("Kuruma gönderim paketi");
        System.Text.RegularExpressions.Regex.IsMatch(html, @"Documents[^""]*\.js")
            .ShouldBeTrue("sayfa demeti Documents.js içermeli");
    }

    [Fact]
    public async Task Id_Verilmezse_Listeye_Yonlendirir()
    {
        var response = await Client.GetAsync("/Grants/Documents");

        ((int)response.StatusCode).ShouldBe(302);
        response.Headers.Location!.ToString().ShouldContain("/Grants");
    }

    [Fact]
    public async Task Kontrol_Listesi_Cagri_Sablonundan_Turetilir()
    {
        var id = await CreateApplicationAsync();

        var dto = await _documents.GetAsync(id);

        dto.Documents.ShouldContain(d => d.Name == "Proje öneri formu"
                                         && d.Obligation == GrantDocumentObligation.Zorunlu);
        dto.Documents.ShouldContain(d => d.Name == "Ortaklık protokolü" && d.RequiresESignature);
        dto.ESignatureItems.ShouldContain(e => e.Name == "Ortaklık protokolü");
    }

    [Fact]
    public async Task Turetme_Idempotent_Ikinci_Okumada_Cogalmaz()
    {
        var id = await CreateApplicationAsync();

        var first = await _documents.GetAsync(id);
        var second = await _documents.GetAsync(id);

        second.Documents.Count.ShouldBe(first.Documents.Count);
    }

    /// <summary>
    /// 🔴 Program bilgileri her kaydedildiğinde şartlar yeni kimlikle yazılıyordu; liste şartı kimliğiyle
    /// tanıdığı için hiçbir şart değişmese bile her başvuruda aynı evrak yeniden ekleniyordu (2 → 4).
    /// </summary>
    [Fact]
    public async Task Program_Kaydedilince_Evrak_Listesi_Cogalmaz_Yalniz_Yeni_Sart_Eklenir()
    {
        var id = await CreateApplicationAsync();
        var before = (await _documents.GetAsync(id)).Documents.Select(d => d.Id).ToList();
        var grantId = await GetGrantIdAsync(id);

        await SaveProgramAsync(grantId, _ => { });
        await SaveProgramAsync(grantId, input => input.DocumentRequirements.Reverse());
        (await _documents.GetAsync(id)).Documents.Select(d => d.Id).ShouldBe(before, ignoreOrder: true);

        await SaveProgramAsync(grantId, input =>
        {
            input.DocumentRequirements.RemoveAll(d => d.Name == "Ortaklık protokolü");
            input.DocumentRequirements.Single(d => d.Name == "Proje öneri formu").RequiresStamp = true;
            input.DocumentRequirements.Add(new GrantDocumentRequirementDto { Name = "Taahhütname" });
        });

        var after = (await _documents.GetAsync(id)).Documents;
        after.Count.ShouldBe(before.Count + 1);
        after.ShouldContain(d => d.Name == "Taahhütname");
        after.ShouldContain(d => d.Name == "Ortaklık protokolü", "şablondan çıkan evrak başvuruda kalır");

        // Şartın kendisi güncellenir: çıkarılan gider, kalanın alanı ve sırası yazılır.
        var requirements = (await GetRequiredService<IGrantParameterAppService>().GetAsync(grantId)).DocumentRequirements;
        requirements.ShouldNotContain(d => d.Name == "Ortaklık protokolü");
        requirements.Single(d => d.Name == "Proje öneri formu").RequiresStamp.ShouldBeTrue();
        requirements.Last().Name.ShouldBe("Taahhütname");
    }

    private async Task<Guid> GetGrantIdAsync(Guid applicationId)
    {
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var application = await GetRequiredService<IRepository<GrantApplication, Guid>>().GetAsync(applicationId);
        var call = await GetRequiredService<IRepository<GrantCall, Guid>>().GetAsync(application.GrantCallId);
        await uow.CompleteAsync();
        return call.GrantId;
    }

    /// <summary>Parametre ekranının yaptığı gibi: okunan bilgiler değiştirilip tümüyle geri yazılır.</summary>
    private async Task SaveProgramAsync(Guid grantId, Action<UpdateGrantParameterDto> change)
    {
        var service = GetRequiredService<IGrantParameterAppService>();
        var input = System.Text.Json.JsonSerializer.Deserialize<UpdateGrantParameterDto>(
            System.Text.Json.JsonSerializer.Serialize(await service.GetAsync(grantId)))!;
        change(input);
        await service.UpdateAsync(grantId, input);
    }

    [Fact]
    public async Task Yuklenen_Evrak_Incelemeye_Duser_Ve_Surum_Artar()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();

        await UploadAsync(document.Id);
        var afterFirst = (await _documents.GetAsync(id)).Documents.Single(d => d.Id == document.Id);
        afterFirst.Status.ShouldBe(GrantDocumentStatus.Incelemede);
        afterFirst.LatestVersionNo.ShouldBe(1);

        await UploadAsync(document.Id, "form-v2.pdf");
        var afterSecond = (await _documents.GetAsync(id)).Documents.Single(d => d.Id == document.Id);
        afterSecond.LatestVersionNo.ShouldBe(2);
        afterSecond.Versions.Count.ShouldBe(2, "sürümler silinmez, geçmiş denetim izidir");
        afterSecond.Versions.First().VersionNo.ShouldBe(2, "en yeni sürüm başta döner");
    }

    /// <summary>
    /// Yükleme ön kontrolü sürümle saklanır ve evrakın şartıyla karşılaştırılır:
    /// e-imza istenen evrakta imzasız dosya uyarı alır, e-imzalı dosya almaz.
    /// </summary>
    [Fact]
    public async Task On_kontrol_surumle_saklanir_ve_e_imza_sartiyla_karsilastirilir()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First(d => d.RequiresESignature);

        await _documents.RegisterVersionAsync(new RegisterGrantDocumentVersionInput
        {
            DocumentId = document.Id,
            StoredFileName = Guid.NewGuid() + ".pdf",
            OriginalFileName = "protokol.pdf",
            SizeBytes = 1024,
            Inspection = new GrantDocumentFileInspection(HasDigitalSignature: false, LooksScanned: true, EmptyFieldCount: 2)
        });
        var unsigned = (await _documents.GetAsync(id)).Documents.Single(d => d.Id == document.Id).LatestVersion!;
        unsigned.PreCheckWarnings.ShouldBe([nameof(GrantDocumentPreCheckWarning.ESignatureMissing), nameof(GrantDocumentPreCheckWarning.EmptyFields)]);
        unsigned.EmptyFieldCount.ShouldBe(2);

        await _documents.RegisterVersionAsync(new RegisterGrantDocumentVersionInput
        {
            DocumentId = document.Id,
            StoredFileName = Guid.NewGuid() + ".pdf",
            OriginalFileName = "protokol-imzali.pdf",
            SizeBytes = 1024,
            Inspection = new GrantDocumentFileInspection(HasDigitalSignature: true, LooksScanned: false, EmptyFieldCount: 0)
        });
        var signed = (await _documents.GetAsync(id)).Documents.Single(d => d.Id == document.Id);
        signed.LatestVersion!.PreCheckWarnings.ShouldBeEmpty();
        signed.Versions.Last().PreCheckWarnings.Count.ShouldBe(2, "eski sürümün uyarısı geçmişte kalır");
    }

    /// <summary>
    /// 🔴 Sürüm satırı KİRACIYA aittir. Liste sürümleri filtre kapalı okuyup "İndir"
    /// düğmesini gösteriyordu, indirme ise aynı satırı filtre açık arıyordu → host'taki
    /// danışman için her indirme 404 "GrantApplicationDocumentVersion bulunamadı".
    /// Diğer testler başvuruyu host'a kurduğu için bu yol hiç denenmemişti.
    /// </summary>
    [Fact]
    public async Task Danisman_Kiracinin_Evrak_Surumunu_Indirebilir()
    {
        var id = await CreateTenantApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();
        var versionId = await UploadAsync(document.Id, "taslak.docx");

        var reference = await _documents.GetFileRefAsync(versionId);

        reference.OriginalFileName.ShouldBe("taslak.docx");
    }

    [Fact]
    public async Task Yuklenmemis_Evrak_Onaylanamaz()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();

        await Should.ThrowAsync<BusinessException>(async () =>
            await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = document.Id }));
    }

    [Fact]
    public async Task Onay_Ve_Revizyon_Durumu_Degistirir()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();
        await UploadAsync(document.Id);

        var approved = await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = document.Id });
        approved.Documents.Single(d => d.Id == document.Id).Status.ShouldBe(GrantDocumentStatus.Onaylandi);

        var revised = await _documents.RequestRevisionAsync(new RequestGrantDocumentRevisionInput
        {
            DocumentId = document.Id,
            Note = "Teknik özet eksik."
        });
        var row = revised.Documents.Single(d => d.Id == document.Id);
        row.Status.ShouldBe(GrantDocumentStatus.RevizyonIstendi);
        row.ReviewNote.ShouldBe("Teknik özet eksik.");
    }

    [Fact]
    public async Task Yeni_Surum_Revizyon_Notunu_Temizler()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();
        await UploadAsync(document.Id);
        await _documents.RequestRevisionAsync(new RequestGrantDocumentRevisionInput
        {
            DocumentId = document.Id,
            Note = "Teknik özet eksik."
        });

        await UploadAsync(document.Id, "form-v2.pdf");

        var row = (await _documents.GetAsync(id)).Documents.Single(d => d.Id == document.Id);
        row.Status.ShouldBe(GrantDocumentStatus.Incelemede);
        row.ReviewNote.ShouldBeNull("düzeltme yüklendi, eski gerekçe ekranda kalmamalı");
    }

    [Fact]
    public async Task Hazirlik_Yalniz_Zorunlu_Evrak_Uzerinden_Olculur()
    {
        var id = await CreateApplicationAsync();
        var console = await _documents.GetAsync(id);
        var mandatory = console.Documents.First(d => d.Obligation == GrantDocumentObligation.Zorunlu);

        await UploadAsync(mandatory.Id);
        var after = await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = mandatory.Id });

        after.MandatoryApprovedCount.ShouldBe(after.MandatoryCount);
        after.ReadyPercent.ShouldBe(100, "koşullu evrak eksikken de kuruma hazır sayılır");
    }

    [Fact]
    public async Task Pakete_Yalniz_Onayli_Evrakin_Son_Surumu_Girer()
    {
        var id = await CreateApplicationAsync();
        var console = await _documents.GetAsync(id);
        var first = console.Documents[0];
        var second = console.Documents[1];

        await UploadAsync(first.Id);
        await UploadAsync(first.Id, "form-v2.pdf");
        await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = first.Id });
        await UploadAsync(second.Id, "protokol.pdf"); // onaylanmadı

        var content = await _documents.GetPackageContentAsync(id);

        content.Entries.Count.ShouldBe(1, "yalnız onaylı evrak paketlenir");
        content.Entries[0].EntryName.ShouldStartWith("01-");
        content.Entries[0].EntryName.ShouldEndWith(".pdf");
    }

    [Fact]
    public async Task Elle_Eklenen_Evrak_Kosullu_Sayilir()
    {
        var id = await CreateApplicationAsync();

        var dto = await _documents.AddAsync(new AddGrantDocumentInput
        {
            ApplicationId = id,
            Name = "Kurumun ek talebi",
            UploaderParty = GrantPartyRole.Firma
        });

        var added = dto.Documents.Single(d => d.Name == "Kurumun ek talebi");
        added.Obligation.ShouldBe(GrantDocumentObligation.Kosullu,
            "şablon dışı evrak gönderim paketini bloke etmemeli");
    }

    [Fact]
    public async Task Hatirlatma_Karsi_Tarafin_Eksigini_Sayar()
    {
        var id = await CreateApplicationAsync();
        await _documents.GetAsync(id);

        // Çağıran host (danışman); karşı taraf firma → firmadan beklenen zorunlu evrak sayılır.
        var result = await _documents.SendReminderAsync(id);

        result.MissingCount.ShouldBeGreaterThan(0);
        result.NotifiedUserCount.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Gonderilen_Basvuruda_Evrak_Degistirilemez()
    {
        var id = await CreateApplicationAsync();
        var document = (await _documents.GetAsync(id)).Documents.First();

        var wizard = GetRequiredService<IGrantApplicationWizardAppService>();
        await wizard.SubmitAsync(id);

        var error = await Should.ThrowAsync<BusinessException>(async () => await UploadAsync(document.Id));
        error.Code.ShouldBe(PlatformDomainErrorCodes.GrantApplicationLocked);
    }

    /// <summary>
    /// K23 · Kurumun değerlendirmede istediği ek belge: eklenir, yüklenir, incelenir. Başvurunun
    /// kendi evrakı kilitli kalır ve gönderim paketi değişmez.
    /// </summary>
    [Fact]
    public async Task Gonderimden_Sonra_Eklenen_Evrak_Yuklenir_Ve_Onaylanir_Pakete_Girmez()
    {
        var id = await CreateApplicationAsync();
        var original = (await _documents.GetAsync(id)).Documents.First();
        await UploadAsync(original.Id);
        await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = original.Id });
        var early = (await _documents.AddAsync(new AddGrantDocumentInput { ApplicationId = id, Name = "Önceden eklenen" }))
            .Documents.Single(d => d.Name == "Önceden eklenen");
        early.AddedAfterSubmission.ShouldBeFalse();
        await GetRequiredService<IGrantApplicationWizardAppService>().SubmitAsync(id);

        var added = (await _documents.AddAsync(new AddGrantDocumentInput { ApplicationId = id, Name = "Kurumun istediği ek belge" }))
            .Documents.Single(d => d.Name == "Kurumun istediği ek belge");
        added.AddedAfterSubmission.ShouldBeTrue();
        await UploadAsync(added.Id, "ek-belge.pdf");
        await _documents.RequestRevisionAsync(new RequestGrantDocumentRevisionInput { DocumentId = added.Id, Note = "İmza eksik." });
        await UploadAsync(added.Id, "ek-belge-v2.pdf");

        // Kilitli evrak kimseden beklenmez; tek bekleyen, danışmanın inceleyeceği ek belgedir.
        var console = await _documents.GetAsync(id);
        console.IsReadOnly.ShouldBeTrue();
        console.WaitingOnViewerCount.ShouldBe(1);
        console.WaitingOnOtherCount.ShouldBe(0);
        console.Documents.Where(d => d.IsOnViewer).ShouldHaveSingleItem().Id.ShouldBe(added.Id);
        console.Documents.Where(d => d.AddedAfterSubmission).ShouldHaveSingleItem().Id.ShouldBe(added.Id);

        var after = await _documents.ApproveAsync(new ReviewGrantDocumentInput { DocumentId = added.Id });
        after.Documents.Single(d => d.Id == added.Id).Status.ShouldBe(GrantDocumentStatus.Onaylandi);

        (await Should.ThrowAsync<BusinessException>(async () => await UploadAsync(early.Id)))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantApplicationLocked);
        (await Should.ThrowAsync<BusinessException>(async () => await _documents.RequestRevisionAsync(
                new RequestGrantDocumentRevisionInput { DocumentId = original.Id, Note = "Geç istek" })))
            .Code.ShouldBe(PlatformDomainErrorCodes.GrantApplicationLocked);
        (await _documents.GetPackageContentAsync(id)).Entries
            .ShouldHaveSingleItem("başvuru paketi gönderildiği hâliyle kalır");
    }

    /// <summary>Küme başlıkları ve ekleme düğmesi gönderim durumuna göre çizilir.</summary>
    [Fact]
    public async Task Betik_Ek_Evraki_Ayri_Kumede_Cizer()
    {
        var script = await GetResponseAsStringAsync("/Pages/Grants/Documents.js");

        script.ShouldContain("if (!model.isReadOnly) { return rows.map(documentRow).join(''); }");
        script.ShouldContain("groupHtml('Additional'");
        script.ShouldContain("groupHtml('Submitted'");
    }
}
