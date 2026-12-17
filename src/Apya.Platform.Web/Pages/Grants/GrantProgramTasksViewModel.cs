using System.Collections.Generic;
using Apya.Platform.Grants.Dtos;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Künyenin Yapılacaklar sekmesi (_GrantProgramTasks).</summary>
/// <param name="Templates">Programı bağlamak için seçilebilecek hazır şablonlar.</param>
public record GrantProgramTasksViewModel(GrantProgramProfileDto Program, IReadOnlyList<GrantStageTemplateDto> Templates);
