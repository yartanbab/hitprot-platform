using System;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe dosyasının aşama hesabı. Dosyanın bütün sayfaları ve listeler bu tek kuralı kullanır.
///
/// <para>🔴 EN İLERİ olgudan geriye denenir: proje → karar → gönderim → başvuru → ilgi. Gönderim
/// beyanı boş kalmış ama kararı ya da projesi olan eski dosya Başvuru'ya geri düşmemeli.</para>
/// </summary>
internal static class GrantFilePhaseResolver
{
    public static (GrantFilePhase Phase, GrantFilePhaseDetail Detail) Resolve(GrantFileFacts facts)
    {
        if (facts.HasProject) { return ResolveProject(facts); }
        if (facts.Decision != null) { return ResolveDecision(facts, facts.Decision); }

        if (facts.SubmittedAt.HasValue)
        {
            return (GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.KararBekleniyor);
        }

        return (GrantFilePhase.Basvuru, facts.HasApplication
            ? GrantFilePhaseDetail.Hazirlaniyor
            : ResolveInterest(facts.InterestStatus));
    }

    /// <summary>Listedeki süzgeç grubu.</summary>
    public static GrantFileListGroup GroupOf(GrantFilePhaseDetail detail) => detail switch
    {
        GrantFilePhaseDetail.IlgiIletildi or GrantFilePhaseDetail.IlgiInceleniyor => GrantFileListGroup.Ilgi,
        GrantFilePhaseDetail.Hazirlaniyor => GrantFileListGroup.Basvuru,
        GrantFilePhaseDetail.KararBekleniyor or GrantFilePhaseDetail.ItirazEdilebilir
            or GrantFilePhaseDetail.ItirazIncelemede => GrantFileListGroup.Degerlendirme,
        GrantFilePhaseDetail.SozlesmeBekleniyor or GrantFilePhaseDetail.Yurutuluyor
            or GrantFilePhaseDetail.NihaiRaporBekleniyor or GrantFilePhaseDetail.KapatilmayiBekliyor
            => GrantFileListGroup.Proje,
        _ => GrantFileListGroup.Kapanan
    };

    private static (GrantFilePhase, GrantFilePhaseDetail) ResolveProject(GrantFileFacts facts)
    {
        if (facts.IsProjectClosed) { return (GrantFilePhase.Kapanis, GrantFilePhaseDetail.Kapandi); }

        // Bitiş günü projenin son günüdür; Raporlama ertesi gün başlar.
        if (facts.ProjectEndDate == null || facts.ProjectEndDate.Value.Date >= facts.Today.Date)
        {
            return (GrantFilePhase.Uygulama, GrantFilePhaseDetail.Yurutuluyor);
        }

        // Hiç rapor kaydı yoksa nihai rapor hâlâ bekleniyordur.
        return facts.Reports.Count > 0 && facts.Reports.All(r => r.Status == GrantReportStatus.Onaylandi)
            ? (GrantFilePhase.Kapanis, GrantFilePhaseDetail.KapatilmayiBekliyor)
            : (GrantFilePhase.Raporlama, GrantFilePhaseDetail.NihaiRaporBekleniyor);
    }

    private static (GrantFilePhase, GrantFilePhaseDetail) ResolveDecision(GrantFileFacts facts, GrantDecision decision)
    {
        if (facts.HasPositiveDecision)
        {
            return (GrantFilePhase.Sozlesme, GrantFilePhaseDetail.SozlesmeBekleniyor);
        }

        if (decision.IsAppealPending)
        {
            return (GrantFilePhase.Degerlendirme, GrantFilePhaseDetail.ItirazIncelemede);
        }

        return (GrantFilePhase.Degerlendirme, decision.IsAppealWindowOpen(facts.Today)
            ? GrantFilePhaseDetail.ItirazEdilebilir
            : GrantFilePhaseDetail.Reddedildi);
    }

    private static GrantFilePhaseDetail ResolveInterest(GrantInterestStatus? status) => status switch
    {
        GrantInterestStatus.Yeni => GrantFilePhaseDetail.IlgiIletildi,
        GrantInterestStatus.Inceleniyor => GrantFilePhaseDetail.IlgiInceleniyor,
        GrantInterestStatus.UygunDegil => GrantFilePhaseDetail.IlgiUygunDegil,
        GrantInterestStatus.GeriCekildi => GrantFilePhaseDetail.IlgiGeriCekildi,
        GrantInterestStatus.Kacirildi => GrantFilePhaseDetail.IlgiKacirildi,
        GrantInterestStatus.BasvuruAcildi => GrantFilePhaseDetail.Hazirlaniyor,
        _ => throw new ArgumentException("Dosyanın ilgi ya da başvuru kaydı olmalı.", nameof(status))
    };
}
