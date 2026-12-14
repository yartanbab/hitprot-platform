using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants.Dtos;

namespace Apya.Platform.Grants;

/// <summary>
/// "Sıradaki iş kimde" kuralı — Başvurularım (6a) ve Bugün (11a) aynı cevabı vermeli.
/// İki ekranda iki ayrı kural olsaydı firma aynı başvuru için iki farklı cümle görürdü.
/// </summary>
internal static class GrantNextActionResolver
{
    /// <summary>Proje özeti (3 alan) + açık harcama kalemleri üzerinden boş alan sayısı.</summary>
    public static int CountEmptyFields(
        GrantApplication application,
        List<GrantApplicationBudgetLine> lines,
        List<GrantEligibleCostItem> costItems)
    {
        var empty = 0;
        if (application.ProjectTitle.IsNullOrWhiteSpace()) { empty++; }
        if (application.ProjectSummary.IsNullOrWhiteSpace()) { empty++; }
        if (application.ProjectDurationMonths == null) { empty++; }

        var filled = lines.Count(l => l.Amount > 0);
        empty += System.Math.Max(0, costItems.Count - filled);
        return empty;
    }

    /// <summary>
    /// Sıradaki iş: önce kapanmış/proje durumları, sonra firmadan bekleneni,
    /// en sonda karşı tarafı söyler. Firma kendi işini en üstte görmeli.
    /// </summary>
    public static (GrantNextAction Action, int Value) Resolve(
        GrantApplication application, int missingDocuments, int emptyFields)
    {
        if (application.ProjectId.HasValue) { return (GrantNextAction.InProject, 0); }
        if (application.Stage == GrantApplicationStage.Odeme) { return (GrantNextAction.Done, 0); }

        if (application.SubmittedAt.HasValue)
        {
            // Gönderildikten sonra top kurumdadır; firmanın yapacağı bir şey yok.
            return (GrantNextAction.WaitingOnInstitution, 0);
        }

        if (application.PendingParty == GrantPartyRole.Danisman)
        {
            return (GrantNextAction.WaitingOnConsultant, missingDocuments);
        }

        if (missingDocuments > 0) { return (GrantNextAction.UploadDocuments, missingDocuments); }
        if (emptyFields > 0) { return (GrantNextAction.CompleteForm, emptyFields); }

        return (GrantNextAction.WaitingOnConsultant, 0);
    }

    /// <summary>
    /// Hibe dosyasının açık işleri, önce yapılacak olan başta. Aşama <see cref="GrantFilePhaseResolver"/>
    /// ile aynı olgulardan gelir; böylece aşama çubuğu ile sıradaki iş çelişmez. Liste hiç boş dönmez:
    /// yapılacak iş yoksa kimin beklendiği ya da dosyanın bittiği yazılır.
    /// </summary>
    public static List<GrantFileActionDto> ResolveAll(GrantFileFacts facts)
    {
        var (_, detail) = GrantFilePhaseResolver.Resolve(facts);

        return detail switch
        {
            GrantFilePhaseDetail.IlgiIletildi or GrantFilePhaseDetail.IlgiInceleniyor
                => [Item(GrantNextAction.ReviewInterest, GrantPartyRole.Danisman)],
            GrantFilePhaseDetail.Hazirlaniyor => ResolvePreparation(facts),
            GrantFilePhaseDetail.KararBekleniyor =>
            [
                Item(GrantNextAction.WaitingOnInstitution, GrantPartyRole.Kurum),
                Item(GrantNextAction.RecordDecision, GrantPartyRole.Firma)
            ],
            // İtiraz maddelerine görüşü danışman yazar, dosyayı iki taraf da gönderebilir.
            GrantFilePhaseDetail.ItirazEdilebilir
                => [Item(GrantNextAction.SubmitAppeal, GrantPartyRole.Ortak, facts.Decision!.AppealDeadline)],
            GrantFilePhaseDetail.ItirazIncelemede
                => [Item(GrantNextAction.WaitingOnInstitution, GrantPartyRole.Kurum)],
            // Sözleşme firmanın elindedir; danışman da yükleyip planı onaylayabilir.
            GrantFilePhaseDetail.SozlesmeBekleniyor
                => [Item(GrantNextAction.PrepareProjectPlan, GrantPartyRole.Firma)],
            GrantFilePhaseDetail.Yurutuluyor => ResolveReports(facts, isFinal: false),
            GrantFilePhaseDetail.NihaiRaporBekleniyor => ResolveReports(facts, isFinal: true),
            GrantFilePhaseDetail.KapatilmayiBekliyor
                => [Item(GrantNextAction.CloseFile, GrantPartyRole.Ortak)],
            _ => [Item(GrantNextAction.Done, GrantPartyRole.Ortak)]
        };
    }

    private static List<GrantFileActionDto> ResolvePreparation(GrantFileFacts facts)
    {
        var items = new List<GrantFileActionDto>();
        if (facts.MissingFirmDocuments > 0)
        {
            items.Add(Item(GrantNextAction.UploadDocuments, GrantPartyRole.Firma,
                facts.CallDeadline, facts.MissingFirmDocuments));
        }
        if (facts.MissingConsultantDocuments > 0)
        {
            items.Add(Item(GrantNextAction.WaitingOnConsultant, GrantPartyRole.Danisman,
                facts.CallDeadline, facts.MissingConsultantDocuments));
        }

        // Eksik evrak beyanı engellemez (K26): beyan, kurumun sisteminde zaten olmuş bir şeyi kaydeder.
        items.Add(Item(GrantNextAction.DeclareSubmission, GrantPartyRole.Firma, facts.CallDeadline));
        return items;
    }

    private static List<GrantFileActionDto> ResolveReports(GrantFileFacts facts, bool isFinal)
    {
        var items = facts.Reports
            .Where(r => r.Status != GrantReportStatus.Onaylandi)
            .OrderBy(r => r.DueDate ?? DateTime.MaxValue).ThenBy(r => r.Order)
            .Select(r => r.Status == GrantReportStatus.Gonderildi
                ? Item(GrantNextAction.WaitingOnInstitution, GrantPartyRole.Kurum, subject: r.Title)
                : Item(GrantNextAction.SubmitReport, GrantPartyRole.Firma, r.DueDate, subject: r.Title))
            .ToList();

        if (items.Count == 0)
        {
            items.Add(isFinal
                ? Item(GrantNextAction.SubmitReport, GrantPartyRole.Firma)
                : Item(GrantNextAction.InProject, GrantPartyRole.Firma));
        }
        return items;
    }

    private static GrantFileActionDto Item(
        GrantNextAction action, GrantPartyRole party, DateTime? dueDate = null, int value = 0, string? subject = null)
        => new()
        {
            Action = action, Party = party, DueDate = dueDate, Value = value, Subject = subject,
            Section = SectionOf(action, subject)
        };

    /// <summary>İşin yapıldığı bölüm. Kurum beklenirken konusu olan iş rapor, olmayan iş karardır.</summary>
    private static GrantFileSection SectionOf(GrantNextAction action, string? subject) => action switch
    {
        GrantNextAction.ReviewInterest => GrantFileSection.FikirVeGorusme,
        GrantNextAction.UploadDocuments or GrantNextAction.WaitingOnConsultant => GrantFileSection.Belgeler,
        GrantNextAction.DeclareSubmission => GrantFileSection.BasvuruKaydi,
        GrantNextAction.RecordDecision or GrantNextAction.SubmitAppeal => GrantFileSection.Karar,
        GrantNextAction.WaitingOnInstitution => subject == null ? GrantFileSection.Karar : GrantFileSection.Raporlar,
        GrantNextAction.SubmitReport => GrantFileSection.Raporlar,
        GrantNextAction.PrepareProjectPlan or GrantNextAction.InProject or GrantNextAction.CloseFile
            => GrantFileSection.ProjePlani,
        _ => GrantFileSection.Ozet
    };
}
