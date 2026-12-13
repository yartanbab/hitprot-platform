using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Microsoft.Extensions.Localization;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Hibe dosyaları listesinin iki Excel'inde ortak olan süzgeç ve sütunlar; ekrandaki satırla aynı metni yazar.</summary>
internal static class GrantFileExport
{
    public static IEnumerable<GrantFileListItemDto> Filter(List<GrantFileListItemDto> files, string? filter) =>
        Enum.TryParse<GrantFileListGroup>(filter, out var group) ? files.Where(f => f.Group == group) : files;

    public static string Phase(GrantFileListItemDto file, IStringLocalizer l) =>
        file.ApplicationId == null ? l["Grants:File:Group:Ilgi"].Value : l[$"Grants:File:Phase:{file.Phase}"].Value;

    public static string Party(GrantFileListItemDto file, IStringLocalizer l) =>
        file.Next.Action == GrantNextAction.Done ? string.Empty : l[$"Grants:File:Party:{file.Next.Party}"].Value;
}
