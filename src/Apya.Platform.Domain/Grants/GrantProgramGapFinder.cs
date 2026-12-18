using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>Bir künye eksiği; <see cref="Field"/>, <see cref="Phase"/>, <see cref="Purpose"/> ve <see cref="ReportName"/> yalnız ilgili türde dolu.</summary>
public record GrantProgramGap(
    GrantProgramGapKind Kind, string? Field = null, GrantFilePhase? Phase = null, GrantSystemPurpose? Purpose = null,
    string? ReportName = null);

/// <summary>
/// Program künyesinin eksikleri. Programlar listesi ve künyenin kendisi bu TEK kuralı kullanır;
/// iki ekran farklı sayı göstermesin.
/// </summary>
public static class GrantProgramGapFinder
{
    /// <summary>Yapılacak beklenen aşamalar. Değerlendirme yok: o aşamada danışandan iş beklenmez.</summary>
    private static readonly GrantFilePhase[] PhasesWithTasks =
    {
        GrantFilePhase.Basvuru, GrantFilePhase.Sozlesme, GrantFilePhase.Uygulama,
        GrantFilePhase.Raporlama, GrantFilePhase.Kapanis
    };

    /// <summary>Danışanın iş yaptığı sistemler. Duyuru adresi programın resmî kaynağıdır, ayrıca aranmaz.</summary>
    private static readonly GrantSystemPurpose[] RequiredSystems =
    {
        GrantSystemPurpose.Basvuru, GrantSystemPurpose.Yurutme, GrantSystemPurpose.Raporlama
    };

    public static List<GrantProgramGap> Find(
        Grant grant, int criteriaTagCount, IEnumerable<GrantFilePhase?> stepPhases, int documentCount, int costItemCount,
        IEnumerable<GrantSystemPurpose> systemPurposes, IEnumerable<string> reportsWithoutTemplate)
    {
        var gaps = GrantPublishRequirements.FindMissing(grant, criteriaTagCount)
            .Select(field => new GrantProgramGap(GrantProgramGapKind.MissingField, Field: field))
            .ToList();

        if (grant.StageTemplateId == null)
        {
            gaps.Add(new GrantProgramGap(GrantProgramGapKind.NoStageTemplate));
        }
        else
        {
            var filled = stepPhases.ToHashSet();
            gaps.AddRange(PhasesWithTasks.Where(p => !filled.Contains(p))
                .Select(p => new GrantProgramGap(GrantProgramGapKind.NoTasksInPhase, Phase: p)));
        }

        if (documentCount == 0) { gaps.Add(new GrantProgramGap(GrantProgramGapKind.NoDocuments)); }
        if (costItemCount == 0) { gaps.Add(new GrantProgramGap(GrantProgramGapKind.NoCostItems)); }
        gaps.AddRange(RequiredSystems.Except(systemPurposes)
            .Select(p => new GrantProgramGap(GrantProgramGapKind.NoSystem, Purpose: p)));
        gaps.AddRange(reportsWithoutTemplate
            .Select(name => new GrantProgramGap(GrantProgramGapKind.NoReportTemplate, ReportName: name)));
        return gaps;
    }
}
