using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Grants;

/// <summary>Künyeden yönetilen aşama işleri: sıra, paylaşılan şablon ve açık başvuruların yeri.</summary>
[Collection(PlatformTestConsts.CollectionDefinitionName)]
public class GrantStageTemplateManager_Tests : PlatformEntityFrameworkCoreTestBase
{
    private IRepository<Grant, Guid> Grants => GetRequiredService<IRepository<Grant, Guid>>();

    private Task<Guid> InsertGrantAsync(Guid? templateId = null) => WithUnitOfWorkAsync(async () =>
        (await Grants.InsertAsync(new Grant(Guid.NewGuid(), "Isli program", "Kurum", 0m, 0) { StageTemplateId = templateId })).Id);

    private Task RunAsync(Guid grantId, Func<GrantStageTemplateManager, Grant, Task> action) => WithUnitOfWorkAsync(async () =>
        await action(GetRequiredService<GrantStageTemplateManager>(), await Grants.GetAsync(grantId)));

    private Task AddAsync(Guid grantId, string name, GrantFilePhase phase) =>
        RunAsync(grantId, (m, g) => m.AddStepAsync(g, name, phase, GrantPartyRole.Firma, null, requiresEvidence: false));

    private Task<List<GrantStageTemplateStep>> StepsAsync(Guid grantId) => WithUnitOfWorkAsync(async () =>
    {
        var templateId = (await Grants.GetAsync(grantId)).StageTemplateId;
        return (await GetRequiredService<IRepository<GrantStageTemplateStep, Guid>>()
            .GetListAsync(s => s.StageTemplateId == templateId)).OrderBy(s => s.Order).ToList();
    });

    private async Task<Guid> StepIdAsync(Guid grantId, string name) => (await StepsAsync(grantId)).Single(s => s.Name == name).Id;

    /// <summary>Başvuru firmaya aittir; hizalama merkez bağlamından kiracı satırını yazabilmelidir.</summary>
    private Task<Guid> ApplyAsync(Guid grantId, GrantApplicationStage stage, Guid? stepId = null) => WithUnitOfWorkAsync(async () =>
    {
        var call = await GetRequiredService<IRepository<GrantCall, Guid>>()
            .InsertAsync(new GrantCall(Guid.NewGuid(), grantId, "Donem", GrantCallStatus.Acik), autoSave: true);
        var application = new GrantApplication(Guid.NewGuid(), Guid.NewGuid(), call.Id);
        application.AdvanceStage(stage);
        if (stepId.HasValue) { application.MoveToStep(stepId.Value); }
        return (await GetRequiredService<IRepository<GrantApplication, Guid>>().InsertAsync(application)).Id;
    });

    private Task<GrantApplication> ApplicationAsync(Guid id) => WithUnitOfWorkAsync(async () =>
    {
        using (GetRequiredService<IDataFilter<IMultiTenant>>().Disable())
        {
            return await GetRequiredService<IRepository<GrantApplication, Guid>>().GetAsync(id);
        }
    });

    [Fact]
    public async Task Ilk_is_programa_ozel_liste_acar_isler_asama_sirasina_girer()
    {
        var grantId = await InsertGrantAsync();

        await AddAsync(grantId, "Ara rapor ver", GrantFilePhase.Uygulama);
        await AddAsync(grantId, "e-imza al", GrantFilePhase.Basvuru);
        await AddAsync(grantId, "Son rapor ver", GrantFilePhase.Raporlama);
        await AddAsync(grantId, "Basvuruyu gonder", GrantFilePhase.Basvuru);

        var steps = await StepsAsync(grantId);
        steps.Select(s => s.Name).ShouldBe(["e-imza al", "Basvuruyu gonder", "Ara rapor ver", "Son rapor ver"]);
        steps.Select(s => s.Order).ShouldBe([0, 1, 2, 3]);
        // Raporlama dört değerli aşamada yoktur; Ödeme'ye düşer, dosyadaki aşaması korunur.
        steps[3].ShouldSatisfyAllConditions(
            s => s.Stage.ShouldBe(GrantApplicationStage.Odeme), s => s.FilePhase.ShouldBe(GrantFilePhase.Raporlama));
    }

    [Fact]
    public async Task Is_yalniz_kendi_asamasi_icinde_yer_degistirir()
    {
        var grantId = await InsertGrantAsync();
        await AddAsync(grantId, "A", GrantFilePhase.Basvuru);
        await AddAsync(grantId, "B", GrantFilePhase.Basvuru);
        await AddAsync(grantId, "C", GrantFilePhase.Sozlesme);

        await RunAsync(grantId, async (m, g) => await m.MoveStepAsync(g, await StepIdAsync(grantId, "B"), up: true));
        (await StepsAsync(grantId)).Select(s => s.Name).ShouldBe(["B", "A", "C"]);

        await RunAsync(grantId, async (m, g) => await m.MoveStepAsync(g, await StepIdAsync(grantId, "A"), up: false));
        (await StepsAsync(grantId)).Select(s => s.Name).ShouldBe(["B", "A", "C"], "aşamanın sonundaki iş komşu aşamaya geçmez");
    }

    [Fact]
    public async Task Kopya_diger_programi_degistirmez_basvuru_ayni_iste_kalir()
    {
        var first = await InsertGrantAsync();
        await AddAsync(first, "Hazirla", GrantFilePhase.Basvuru);
        await AddAsync(first, "Gonder", GrantFilePhase.Basvuru);
        await RunAsync(first, async (m, g) => await m.UpdateStepAsync(
            g, await StepIdAsync(first, "Gonder"), "Gonder", GrantFilePhase.Basvuru, GrantPartyRole.Firma, null, requiresEvidence: true));
        var templateId = (await WithUnitOfWorkAsync(() => Grants.GetAsync(first))).StageTemplateId;
        var second = await InsertGrantAsync(templateId);
        var sharedStepId = await StepIdAsync(second, "Gonder");
        var ownApplication = await ApplyAsync(second, GrantApplicationStage.Basvuru, sharedStepId);
        var otherApplication = await ApplyAsync(first, GrantApplicationStage.Basvuru, sharedStepId);

        await RunAsync(second, (m, g) => m.CopyTemplateAsync(g));
        await AddAsync(second, "Yalniz ikinci program", GrantFilePhase.Kapanis);

        (await StepsAsync(first)).Select(s => s.Name).ShouldBe(["Hazirla", "Gonder"]);
        (await StepsAsync(second)).Select(s => s.Name).ShouldBe(["Hazirla", "Gonder", "Yalniz ikinci program"]);
        (await StepsAsync(second)).Select(s => s.RequiresEvidence).ShouldBe([false, true, false], "kopya danışman onayını da taşır");
        (await ApplicationAsync(ownApplication)).CurrentStepId.ShouldBe(await StepIdAsync(second, "Gonder"));
        (await ApplicationAsync(otherApplication)).CurrentStepId.ShouldBe(sharedStepId);
    }

    [Fact]
    public async Task Kaldirilan_isteki_basvuru_kendi_asamasinin_ilk_isine_alinir()
    {
        var grantId = await InsertGrantAsync();
        await AddAsync(grantId, "Hazirla", GrantFilePhase.Basvuru);
        await AddAsync(grantId, "Gonder", GrantFilePhase.Basvuru);
        await AddAsync(grantId, "Imzala", GrantFilePhase.Sozlesme);
        var applicationId = await ApplyAsync(grantId, GrantApplicationStage.Basvuru, await StepIdAsync(grantId, "Gonder"));

        await RunAsync(grantId, async (m, g) => await m.RemoveStepAsync(g, await StepIdAsync(grantId, "Gonder")));
        (await ApplicationAsync(applicationId)).CurrentStepId.ShouldBe(await StepIdAsync(grantId, "Hazirla"));

        // Başvuru aşamasında iş kalmayınca yetim kimlik de kalmaz; aşama değişmez.
        var lastId = await StepIdAsync(grantId, "Hazirla");
        await RunAsync(grantId, (m, g) => m.UpdateStepAsync(
            g, lastId, "Kapanis yazisi", GrantFilePhase.Kapanis, GrantPartyRole.Danisman, GrantSystemPurpose.Raporlama, requiresEvidence: true));
        var application = await ApplicationAsync(applicationId);
        application.CurrentStepId.ShouldBeNull();
        application.Stage.ShouldBe(GrantApplicationStage.Basvuru);
        (await StepsAsync(grantId)).Select(s => s.Name).ShouldBe(["Imzala", "Kapanis yazisi"]);
        (await StepsAsync(grantId)).Select(s => s.RequiresEvidence).ShouldBe([false, true]);
    }

    [Fact]
    public async Task Hazir_sablon_baglanan_programin_basvurusu_bulundugu_asamanin_isine_gider()
    {
        var source = await InsertGrantAsync();
        await AddAsync(source, "Hazirla", GrantFilePhase.Basvuru);
        await AddAsync(source, "Rapor ver", GrantFilePhase.Uygulama);
        var templateId = (await WithUnitOfWorkAsync(() => Grants.GetAsync(source))).StageTemplateId!.Value;
        var grantId = await InsertGrantAsync();
        var applicationId = await ApplyAsync(grantId, GrantApplicationStage.Odeme);

        await RunAsync(grantId, (m, g) => m.UseTemplateAsync([g], templateId));

        var application = await ApplicationAsync(applicationId);
        application.CurrentStepId.ShouldBe(await StepIdAsync(grantId, "Rapor ver"));
        application.Stage.ShouldBe(GrantApplicationStage.Odeme);

        await RunAsync(grantId, (m, g) =>
            Should.ThrowAsync<EntityNotFoundException>(() => m.UseTemplateAsync([g], Guid.NewGuid())));
    }
}
