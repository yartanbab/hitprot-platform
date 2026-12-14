using System;
using System.Collections.Generic;
using Apya.Platform.Grants.Dtos;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>_GrantSystems: aynı adres tablosu kurum sayfasında ve program künyesinde kullanılır.</summary>
public record GrantSystemsViewModel(IReadOnlyList<GrantSystemDto> Systems, bool CanEdit, Guid OwnerId, bool IsProgram);
