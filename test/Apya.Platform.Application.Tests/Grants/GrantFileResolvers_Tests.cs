using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Shouldly;
using Xunit;

namespace Apya.Platform.Tests.Application.Grants;

/// <summary>
/// Hibe dosyasının aşaması, bölüm durumu ve sıradaki işi TEK olgu kümesinden hesaplanır.
/// Üçü ayrı yerden okunsaydı aşama çubuğu "Uygulama" derken başlık "karar bekleniyor" diyebilirdi.
/// </summary>
public class GrantFileResolvers_Tests
{
    private static readonly DateTime Today = new(2026, 12, 13, 15, 30, 0);

    private static GrantFileFacts Facts() => new() { Today = Today };
    private static GrantFileFacts Application() => Facts() with { HasApplication = true };
    private static GrantFileFacts Project(DateTime? end, params GrantReport[] reports) =>
        Application() with { HasProject = true, ProjectEndDate = end, Reports = reports };

    private static GrantDecision Decision(GrantDecisionOutcome outcome, DateTime? appealDeadline = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), outcome, Today.AddDays(-5), null, appealDeadline);

    private static GrantReport Report(GrantReportStatus status, int order = 1, DateTime? due = null)
    {
        var report = new GrantReport(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, order, $"Rapor {order}", due);
        report.SetStatus(status);
        return report;
    }

    private static void ShouldBe(GrantFileFacts facts, GrantFilePhase phase, GrantFilePhaseDetail detail) =>
        GrantFilePhaseResolver.Resolve(facts).ShouldBe((phase, detail));

    // ------------------------------------------------------------------ aşama

    [Theory]
    [InlineData(GrantInterestStatus.Yeni, GrantFilePhaseDetail.IlgiIletildi)]
    [InlineData(GrantInterestStatus.Inceleniyor, GrantFilePhaseDetail.IlgiInceleniyor)]
    [InlineData(GrantInterestStatus.UygunDegil, GrantFilePhaseDetail.IlgiUygunDegil)]
    [InlineData(GrantInterestStatus.GeriCekildi, GrantFilePhaseDetail.IlgiGeriCekildi)]
    [InlineData(GrantInterestStatus.Kacirildi, GrantFilePhaseDetail.IlgiKacirildi)]
    public void Basvuru_Yokken_Alt_Durum_Ilgiden_Gelir(GrantInterestStatus status, GrantFilePhaseDetail detail) =>
        ShouldBe(Facts() with { InterestStatus = status }, GrantFilePhase.Basvuru, detail);

    [Fact]
    public void Her_Alt_Durumun_Liste_Grubu_Var()
    {
        var expected = new Dictionary<GrantFilePhaseDetail, GrantFileListGroup>
        {
            [GrantFilePhaseDetail.IlgiIletildi] = GrantFileListGroup.Ilgi,
            [GrantFilePhaseDetail.IlgiInceleniyor] = GrantFileListGroup.Ilgi,
            [GrantFilePhaseDetail.IlgiUygunDegil] = GrantFileListGroup.Kapanan,
            [GrantFilePhaseDetail.IlgiGeriCekildi] = GrantFileListGroup.Kapanan,
            [GrantFilePhaseDetail.IlgiKacirildi] = GrantFileListGroup.Kapanan,
            [GrantFilePhaseDetail.Hazirlaniyor] = GrantFileListGroup.Basvuru,
            [GrantFilePhaseDetail.KararBekleniyor] = GrantFileListGroup.Degerlendirme,
            [GrantFilePhaseDetail.ItirazEdilebilir] = GrantFileListGroup.Degerlendirme,
            [GrantFilePhaseDetail.ItirazIncelemede] = GrantFileListGroup.Degerlendirme,
            [GrantFilePhaseDetail.Reddedildi] = GrantFileListGroup.Kapanan,
            [GrantFilePhaseDetail.SozlesmeBekleniyor] = GrantFileListGroup.Proje,
            [GrantFilePhaseDetail.Yurutuluyor] = GrantFileListGroup.Proje,
            [GrantFilePhaseDetail.NihaiRaporBekleniyor] = GrantFileListGroup.Proje,
            [GrantFilePhaseDetail.KapatilmayiBekliyor] = GrantFileListGroup.Proje,
            [GrantFilePhaseDetail.Kapandi] = GrantFileListGroup.Kapanan
        };

        Enum.GetValues<GrantFilePhaseDetail>().ToDictionary(d => d, GrantFilePhaseResolver.GroupOf).ShouldBe(expected);
    }

    [Fact]
    public void Ilgi_De_Basvuru_Da_Yoksa_Dosya_Yoktur() =>
        Should.Throw<ArgumentException>(() => GrantFilePhaseResolver.Resolve(Facts()));

    [Fact]
    public void Gonderilmemis_Basvuru_Hazirlaniyor() =>
        ShouldBe(Application() with { InterestStatus = GrantInterestStatus.BasvuruAcildi },
            GrantFilePhase.Basvuru, GrantFilePhaseDetail.Hazirlaniyor);

    [Fact]
    public void Gonderilmis_Basvuru_Karar_Bekler() =>
        ShouldBe(Application() with { SubmittedAt = Today.AddDays(-1) },
            GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.KararBekleniyor);

    [Fact]
    public void Ret_Itiraz_Penceresi_Acikken_Itiraz_Edilebilir()
    {
        // Son gün dahil.
        ShouldBe(Application() with { Decision = Decision(GrantDecisionOutcome.Reddedildi, Today.Date) },
            GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.ItirazEdilebilir);
        ShouldBe(Application() with { Decision = Decision(GrantDecisionOutcome.Reddedildi, Today.Date.AddDays(-1)) },
            GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.Reddedildi);
    }

    [Fact]
    public void Itiraz_Gonderilince_Incelemede_Sonuclaninca_Reddedildi_Ya_Da_Sozlesme()
    {
        var decision = Decision(GrantDecisionOutcome.Reddedildi, Today.AddDays(3));
        decision.SubmitAppeal(Today);
        var facts = Application() with { Decision = decision };
        ShouldBe(facts, GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.ItirazIncelemede);

        decision.ResolveAppeal(false);
        ShouldBe(facts, GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.Reddedildi);

        // Karar sonucu "Reddedildi" kalmış eski kabul kaydı da sözleşmeye geçer.
        decision.ResolveAppeal(true);
        ShouldBe(facts, GrantFilePhase.Sozlesme, GrantFilePhaseDetail.SozlesmeBekleniyor);
    }

    [Theory]
    [InlineData(GrantDecisionOutcome.Onaylandi)]
    [InlineData(GrantDecisionOutcome.KismiOnay)]
    public void Kabul_Gonderim_Beyani_Bos_Olsa_Da_Sozlesmeye_Gecer(GrantDecisionOutcome outcome) =>
        ShouldBe(Application() with { Decision = Decision(outcome) },
            GrantFilePhase.Sozlesme, GrantFilePhaseDetail.SozlesmeBekleniyor);

    [Fact]
    public void Bitisi_Gelmemis_Ya_Da_Bos_Proje_Uygulamada()
    {
        ShouldBe(Project(null), GrantFilePhase.Uygulama, GrantFilePhaseDetail.Yurutuluyor);
        // Bitiş günü henüz Uygulama'dır; saat farkı aşamayı değiştirmez.
        ShouldBe(Project(Today.Date), GrantFilePhase.Uygulama, GrantFilePhaseDetail.Yurutuluyor);
        // Ara rapor beklemek Raporlama demek değildir.
        ShouldBe(Project(Today.AddDays(30), Report(GrantReportStatus.Gonderildi)),
            GrantFilePhase.Uygulama, GrantFilePhaseDetail.Yurutuluyor);
    }

    [Fact]
    public void Bitisi_Gecmis_Proje_Raporlar_Kabul_Edilene_Kadar_Raporlamada()
    {
        var ended = Today.AddDays(-1);
        ShouldBe(Project(ended), GrantFilePhase.Raporlama, GrantFilePhaseDetail.NihaiRaporBekleniyor);
        ShouldBe(Project(ended, Report(GrantReportStatus.Onaylandi), Report(GrantReportStatus.RevizyonIstendi, 2)),
            GrantFilePhase.Raporlama, GrantFilePhaseDetail.NihaiRaporBekleniyor);
        ShouldBe(Project(ended, Report(GrantReportStatus.Onaylandi)),
            GrantFilePhase.Kapanis, GrantFilePhaseDetail.KapatilmayiBekliyor);
    }

    [Fact]
    public void Kapali_Proje_Bitis_Tarihine_Bakmadan_Kapanista() =>
        ShouldBe(Project(Today.AddDays(90)) with { IsProjectClosed = true },
            GrantFilePhase.Kapanis, GrantFilePhaseDetail.Kapandi);

    [Fact]
    public void Projesi_Olan_Dosya_Karardan_Ve_Gonderimden_Bagimsiz_Uygulamada() =>
        ShouldBe(Project(null) with { Decision = Decision(GrantDecisionOutcome.Reddedildi) },
            GrantFilePhase.Uygulama, GrantFilePhaseDetail.Yurutuluyor);

    // ------------------------------------------------------------------ bölümler

    private static GrantFileSection[] Enabled(GrantFileFacts facts) =>
        Enum.GetValues<GrantFileSection>().Where(s => GrantFileSectionResolver.IsEnabled(s, facts)).ToArray();

    private static readonly GrantFileSection[] AfterInterest = [GrantFileSection.Ozet, GrantFileSection.FikirVeGorusme];
    private static readonly GrantFileSection[] AfterOpening =
        [.. AfterInterest, GrantFileSection.BasvuruKaydi, GrantFileSection.Karar, GrantFileSection.Belgeler];
    private static readonly GrantFileSection[] AfterApproval = [.. AfterOpening, GrantFileSection.ProjePlani];

    [Fact]
    public void Bolumler_Olaylarla_Kademeli_Acilir()
    {
        Enabled(Facts() with { InterestStatus = GrantInterestStatus.Yeni }).ShouldBe(AfterInterest);
        Enabled(Application()).ShouldBe(AfterOpening);
        Enabled(Application() with { Decision = Decision(GrantDecisionOutcome.Reddedildi) }).ShouldBe(AfterOpening);
        Enabled(Application() with { Decision = Decision(GrantDecisionOutcome.KismiOnay) }).ShouldBe(AfterApproval);
        Enabled(Project(null)).ShouldBe(Enum.GetValues<GrantFileSection>());
    }

    [Fact]
    public void Kabul_Sonradan_Rete_Duzeltilse_De_Proje_Plani_Etkin_Kalir()
    {
        var facts = Application() with
        {
            Decision = Decision(GrantDecisionOutcome.Reddedildi),
            HadPositiveDecision = true
        };

        GrantFilePhaseResolver.Resolve(facts).Phase.ShouldBe(GrantFilePhase.Degerlendirme);
        Enabled(facts).ShouldBe(AfterApproval);
    }

    // ------------------------------------------------------------------ sıradaki iş

    /// <summary>Özet'teki iş satırı bu bölüme bağlanır; kurum beklenirken rapor ile karar ayrılır.</summary>
    [Fact]
    public void Siradaki_Is_Yapildigi_Bolumu_Soyler()
    {
        static GrantFileSection First(GrantFileFacts facts) => GrantNextActionResolver.ResolveAll(facts)[0].Section;

        First(Facts() with { InterestStatus = GrantInterestStatus.Yeni }).ShouldBe(GrantFileSection.FikirVeGorusme);
        First(Application() with { MissingFirmDocuments = 1 }).ShouldBe(GrantFileSection.Belgeler);
        First(Application()).ShouldBe(GrantFileSection.BasvuruKaydi);
        First(Application() with { SubmittedAt = Today }).ShouldBe(GrantFileSection.Karar);
        First(Application() with { Decision = Decision(GrantDecisionOutcome.Onaylandi) }).ShouldBe(GrantFileSection.ProjePlani);
        First(Project(Today.AddDays(90), Report(GrantReportStatus.Gonderildi))).ShouldBe(GrantFileSection.Raporlar);
    }

    private static (GrantNextAction, GrantPartyRole)[] Actions(GrantFileFacts facts) =>
        GrantNextActionResolver.ResolveAll(facts).Select(a => (a.Action, a.Party)).ToArray();

    [Fact]
    public void Hazirlikta_Eksik_Evrak_Beyani_Engellemez()
    {
        var deadline = Today.AddDays(10);
        var items = GrantNextActionResolver.ResolveAll(Application() with
        {
            CallDeadline = deadline, MissingFirmDocuments = 3, MissingConsultantDocuments = 1
        });

        items.Select(i => (i.Action, i.Party, i.Value)).ShouldBe(
        [
            (GrantNextAction.UploadDocuments, GrantPartyRole.Firma, 3),
            (GrantNextAction.WaitingOnConsultant, GrantPartyRole.Danisman, 1),
            (GrantNextAction.DeclareSubmission, GrantPartyRole.Firma, 0)
        ]);
        items.ShouldAllBe(i => i.DueDate == deadline);

        Actions(Application()).ShouldBe([(GrantNextAction.DeclareSubmission, GrantPartyRole.Firma)]);
    }

    [Fact]
    public void Degerlendirmede_Kurum_Beklenir_Karari_Danisan_Girer()
    {
        Actions(Application() with { SubmittedAt = Today }).ShouldBe(
        [
            (GrantNextAction.WaitingOnInstitution, GrantPartyRole.Kurum),
            (GrantNextAction.RecordDecision, GrantPartyRole.Firma)
        ]);

        var appeal = GrantNextActionResolver.ResolveAll(Application() with
        {
            Decision = Decision(GrantDecisionOutcome.Reddedildi, Today.AddDays(4))
        }).ShouldHaveSingleItem();
        appeal.Action.ShouldBe(GrantNextAction.SubmitAppeal);
        appeal.DueDate.ShouldBe(Today.AddDays(4));
    }

    [Fact]
    public void Uygulamada_Raporlar_Termine_Gore_Siralanir_Onaylanan_Dusmez()
    {
        var items = GrantNextActionResolver.ResolveAll(Project(Today.AddDays(200),
            Report(GrantReportStatus.Onaylandi, 1, Today.AddDays(-60)),
            Report(GrantReportStatus.Planlandi, 4),
            Report(GrantReportStatus.Planlandi, 3, Today.AddDays(60)),
            Report(GrantReportStatus.Gonderildi, 2, Today.AddDays(5))));

        items.Select(i => (i.Action, i.Party, i.Subject)).ShouldBe(
        [
            (GrantNextAction.WaitingOnInstitution, GrantPartyRole.Kurum, "Rapor 2"),
            (GrantNextAction.SubmitReport, GrantPartyRole.Firma, "Rapor 3"),
            (GrantNextAction.SubmitReport, GrantPartyRole.Firma, "Rapor 4")
        ]);
    }

    [Fact]
    public void Her_Durumda_En_Az_Bir_Satir_Vardir()
    {
        var pending = Decision(GrantDecisionOutcome.Reddedildi, Today.AddDays(3));
        pending.SubmitAppeal(Today);

        Actions(Facts() with { InterestStatus = GrantInterestStatus.Yeni })
            .ShouldBe([(GrantNextAction.ReviewInterest, GrantPartyRole.Danisman)]);
        Actions(Facts() with { InterestStatus = GrantInterestStatus.UygunDegil }).Single().Item1.ShouldBe(GrantNextAction.Done);
        Actions(Application() with { Decision = pending }).Single().Item1.ShouldBe(GrantNextAction.WaitingOnInstitution);
        Actions(Application() with { Decision = Decision(GrantDecisionOutcome.Onaylandi) })
            .ShouldBe([(GrantNextAction.PrepareProjectPlan, GrantPartyRole.Danisman)]);
        Actions(Project(null)).Single().Item1.ShouldBe(GrantNextAction.InProject);
        Actions(Project(Today.AddDays(-1))).Single().Item1.ShouldBe(GrantNextAction.SubmitReport);
        Actions(Project(Today.AddDays(-1), Report(GrantReportStatus.Onaylandi))).Single().Item1.ShouldBe(GrantNextAction.CloseFile);
        Actions(Project(null) with { IsProjectClosed = true }).Single().Item1.ShouldBe(GrantNextAction.Done);
    }

    // ------------------------------------------------------------------ mevcut tekil cevap

    /// <summary>Başvurularım ve Bugün ekranlarının okuduğu cevap bu işle DEĞİŞMEDİ.</summary>
    [Fact]
    public void Mevcut_Tekil_Cevap_Ayni_Kalir()
    {
        var application = new GrantApplication(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Today);

        GrantNextActionResolver.Resolve(application, 2, 1).ShouldBe((GrantNextAction.UploadDocuments, 2));
        GrantNextActionResolver.Resolve(application, 0, 1).ShouldBe((GrantNextAction.CompleteForm, 1));
        GrantNextActionResolver.Resolve(application, 0, 0).ShouldBe((GrantNextAction.WaitingOnConsultant, 0));

        application.HandOverTo(GrantPartyRole.Danisman);
        GrantNextActionResolver.Resolve(application, 2, 1).ShouldBe((GrantNextAction.WaitingOnConsultant, 2));

        application.Submit(Today);
        GrantNextActionResolver.Resolve(application, 2, 1).ShouldBe((GrantNextAction.WaitingOnInstitution, 0));

        application.AdvanceStage(GrantApplicationStage.Odeme);
        GrantNextActionResolver.Resolve(application, 0, 0).ShouldBe((GrantNextAction.Done, 0));

        application.LinkToProject(Guid.NewGuid());
        GrantNextActionResolver.Resolve(application, 0, 0).ShouldBe((GrantNextAction.InProject, 0));
    }

    // ------------------------------------------------------------------ metinler

    [Theory]
    [InlineData("tr")]
    [InlineData("en")]
    public void Her_Asama_Ve_Alt_Durumun_Metni_Vardir(string culture)
    {
        using var stream = typeof(GrantFilePhase).Assembly
            .GetManifestResourceStream($"Apya.Platform.Localization.Platform.{culture}.json");
        stream.ShouldNotBeNull();
        using var json = JsonDocument.Parse(new StreamReader(stream).ReadToEnd());
        var texts = json.RootElement.GetProperty("texts");

        var keys = Enum.GetNames<GrantFilePhase>().Select(n => $"Grants:File:Phase:{n}")
            .Concat(Enum.GetNames<GrantFilePhaseDetail>().Select(n => $"Grants:File:Detail:{n}"));

        keys.Where(k => !texts.TryGetProperty(k, out _)).ShouldBeEmpty();
    }
}
