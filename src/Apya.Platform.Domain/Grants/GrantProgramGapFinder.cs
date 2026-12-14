using System.Collections.Generic;
using System.Linq;

namespace Apya.Platform.Grants;

/// <summary>Bir künye eksiği; <see cref="Field"/>, <see cref="Phase"/> ve <see cref="Purpose"/> yalnız ilgili türde dolu.</summary>
public record GrantProgramGap(
    GrantProgramGapKind Kind, string? Field = null, GrantFilePhase? Phase = null, GrantSystemPurpose? Purpose = null);

/// <summary>
/// Program künyesinin eksikleri. Programlar listesi ve künyenin kendisi bu TEK kuralı kullanır;
/// iki ekran farklı sayı göstermesin.
/// </summary>
public static class GrantProgramGapFinder
{
    /// <summary>
    /// Yapılacak beklenen aşamalar. Değerlendirme yok: o aşamada danışandan iş beklenmez. Raporlama ve
    /// Kapanış yok: şablon adımı bugün o aşamalara bağlanamıyor.
    /// </summary>
    private static readonly GrantFilePhase[] PhasesWithTasks =
    {
        GrantFilePhase.Basvuru, GrantFilePhase.Sozlesme, GrantFilePhase.Uygulama
    };

    /// <summary>Danışanın iş yaptığı sistemler. Duyuru adresi programın resmî kaynağıdır, ayrıca aranmaz.</summary>
    private static readonly GrantSystemPurpose[] RequiredSystems =
    {
        GrantSystemPurpose.Basvuru, GrantSystemPurpose.Yurutme, GrantSystemPurpose.Raporlama
    };

    /// <summary>Şablon adımının dört değerli aşaması, dosyanın altı aşamasından hangisine düşer.</summary>
    public static GrantFilePhase? PhaseOf(GrantApplicationStage? stage) => stage switch
    {
        GrantApplicationStage.Basvuru => GrantFilePhase.Basvuru,
        GrantApplicationStage.Degerlendirme => GrantFilePhase.Degerlendirme,
        GrantApplicationStage.Onay => GrantFilePhase.Sozlesme,
        GrantApplicationStage.Odeme => GrantFilePhase.Uygulama,
        _ => null
    };

    public static List<GrantProgramGap> Find(
        Grant grant, int criteriaTagCount, IEnumerable<GrantApplicationStage?> stepStages, int documentCount, int costItemCount,
        IEnumerable<GrantSystemPurpose> systemPurposes)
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
            var filled = stepStages.Select(PhaseOf).ToHashSet();
            gaps.AddRange(PhasesWithTasks.Where(p => !filled.Contains(p))
                .Select(p => new GrantProgramGap(GrantProgramGapKind.NoTasksInPhase, Phase: p)));
        }

        if (documentCount == 0) { gaps.Add(new GrantProgramGap(GrantProgramGapKind.NoDocuments)); }
        if (costItemCount == 0) { gaps.Add(new GrantProgramGap(GrantProgramGapKind.NoCostItems)); }
        gaps.AddRange(RequiredSystems.Except(systemPurposes)
            .Select(p => new GrantProgramGap(GrantProgramGapKind.NoSystem, Purpose: p)));
        return gaps;
    }
}
