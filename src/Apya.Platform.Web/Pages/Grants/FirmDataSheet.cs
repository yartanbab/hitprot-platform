using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Web.Import;
using ClosedXML.Excel;
using Microsoft.Extensions.Localization;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Bir kurumun Kurumsal Veriler'i (çıktının kaynağı): türüne uyan elle doldurulabilir tanımların bugünkü değeri.</summary>
public sealed class FirmDataTenant
{
    public Guid TenantId { get; init; }

    public string Name { get; init; } = null!;

    /// <summary>Kurumun türüne uyan tanımlar → bugünkü değer (değersizse <c>HasValue</c> false). Uymayan tanım burada yoktur.</summary>
    public IReadOnlyDictionary<Guid, FirmDataItemDto> Items { get; init; } = new Dictionary<Guid, FirmDataItemDto>();
}

/// <summary>Dosyada DEĞİŞEN alanlar; yalnız bunlar Kurumsal Veriler servisine gönderilir.</summary>
public sealed class FirmDataSheetInput
{
    public Dictionary<Guid, SaveFirmDataItemDto> Items { get; } = new();
}

/// <summary>Seçimli tanımın bir seçeneği: saklanan anahtar ve hücrede görünen ad.</summary>
public sealed record FirmDataChoice(string Value, string Label);

/// <summary>
/// Kurumsal Veriler'in tüm parametreli Excel karşılığı (Faz 5b, kararlar 2026-11-30): kurum başına bir satır, sütunlar
/// katalogdaki elle doldurulabilir tanımlar. Değişmeyen hücre yorumlanmaz; BOŞ hücre "bilinmiyor"dur (değer silinir) —
/// Kurumsal Veriler formuyla aynı kural: evet/hayır da boş bırakılabilir, "hayır" sayılmaz.
/// Kayıt listeleri (ortaklıklar, projeler…) bu sayfada değil, kendi sayfalarındadır (<see cref="FirmDataListSheet"/>).
/// </summary>
internal sealed class FirmDataSheet : ParameterSheet<FirmDataTenant, FirmDataSheetInput>
{
    public FirmDataSheet(
        IStringLocalizer l,
        IReadOnlyList<FirmParameterDefinition> definitions,
        IReadOnlyDictionary<Guid, IReadOnlyList<FirmDataChoice>> choices)
        : base(l, "Import:Full:FirmData:")
    {
        TenantHeader = H("Tenant");
        Definitions = definitions;

        // Başlık tanımın adıdır; iki tanım aynı adı taşıyorsa ikincisine kodu eklenir (başlıklar tekil olmalı).
        var used = new HashSet<string>(StringComparer.Ordinal) { ExcelImport.Normalize(IdHeader), ExcelImport.Normalize(TenantHeader) };
        var headers = new Dictionary<Guid, string>();
        foreach (var definition in definitions)
        {
            var header = used.Add(ExcelImport.Normalize(definition.Name)) ? definition.Name : $"{definition.Name} ({definition.Code})";
            used.Add(ExcelImport.Normalize(header));
            headers[definition.Id] = header;
        }

        Fields =
        [
            new Field(TenantHeader, L["Import:Guide:FirmDataTenant"].Value, s => s.Name, (_, _) => { }, (_, _) => { }),
            .. definitions.Select(d => Parameter(d, headers[d.Id], choices.GetValueOrDefault(d.Id) ?? Array.Empty<FirmDataChoice>()))
        ];
    }

    public string TenantHeader { get; }

    public IReadOnlyList<FirmParameterDefinition> Definitions { get; }

    protected override Guid IdOf(FirmDataTenant source) => source.TenantId;

    protected override string IdHint => L["Import:Guide:FirmDataId"].Value;

    private Field Parameter(FirmParameterDefinition definition, string header, IReadOnlyList<FirmDataChoice> choices)
    {
        object? Export(FirmDataTenant tenant)
        {
            if (!tenant.Items.TryGetValue(definition.Id, out var item) || !item.HasValue)
            {
                return null;
            }

            return definition.DataType switch
            {
                FirmParameterDataType.Number or FirmParameterDataType.Money or FirmParameterDataType.Percent
                    => decimal.TryParse(item.RawValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : (object?)item.RawValue,
                FirmParameterDataType.Date
                    => DateTime.TryParseExact(item.RawValue, FirmParameterRawValue.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                        ? date
                        : (object?)item.RawValue,
                FirmParameterDataType.Boolean => item.RawValue == "true" ? Yes : No,
                FirmParameterDataType.MultiSelect => JoinEntries(item.Choices.Select(c => LabelOf(choices, c))),
                FirmParameterDataType.Select => item.RawValue == null ? null : LabelOf(choices, item.RawValue),
                _ => item.RawValue
            };
        }

        return new Field(header, HintOf(definition), Export, (_, _) => { },
            (row, input) => input.Items[definition.Id] = Read(row, header, definition, choices),
            Options: definition.DataType switch
            {
                FirmParameterDataType.Boolean => [Yes, No],
                FirmParameterDataType.Select when choices.Count is > 0 and <= 50 => choices.Select(c => c.Label).ToList(),
                _ => null
            },
            Allowed: definition.DataType == FirmParameterDataType.MultiSelect && choices.Count <= 60
                ? choices.Select(c => c.Label).ToList()
                : null);
    }

    private SaveFirmDataItemDto Read(ImportRow row, string header, FirmParameterDefinition definition, IReadOnlyList<FirmDataChoice> choices)
    {
        var item = new SaveFirmDataItemDto { DefinitionId = definition.Id };
        var text = row.Text(header);
        if (text.Length == 0)
        {
            return item; // boş = "bilinmiyor": kayıtlı değer silinir
        }

        switch (definition.DataType)
        {
            case FirmParameterDataType.Number:
            case FirmParameterDataType.Money:
            case FirmParameterDataType.Percent:
                item.RawValue = ReadNumber(row, header)?.ToString(CultureInfo.InvariantCulture);
                break;
            case FirmParameterDataType.Date:
                var date = ExcelImport.Date(row.Value(header));
                if (date == null)
                {
                    row.Errors.Add(L["Import:Error:Date", header]);
                }
                item.RawValue = date?.ToString(FirmParameterRawValue.DateFormat, CultureInfo.InvariantCulture);
                break;
            case FirmParameterDataType.Boolean:
                if (Same(text, Yes) || Same(text, bool.TrueString))
                {
                    item.RawValue = "true";
                }
                else if (Same(text, No) || Same(text, bool.FalseString))
                {
                    item.RawValue = "false";
                }
                else
                {
                    row.Errors.Add(L["Import:Error:YesNo", header, Yes, No]);
                }
                break;
            case FirmParameterDataType.Select:
                if (TryPick(row, header, text, choices, c => [c.Label, c.Value], out var picked))
                {
                    item.RawValue = picked.Value;
                }
                break;
            case FirmParameterDataType.MultiSelect:
                foreach (var entry in Entries(text).Select(Unescape))
                {
                    if (TryPick(row, header, entry, choices, c => [c.Label, c.Value], out var match))
                    {
                        item.Choices.Add(match.Value);
                    }
                }
                break;
            default:
                item.RawValue = text;
                break;
        }

        return item;
    }

    private string HintOf(FirmParameterDefinition definition)
    {
        var type = definition.DataType switch
        {
            FirmParameterDataType.Number or FirmParameterDataType.Money or FirmParameterDataType.Percent => Guide("Amount"),
            FirmParameterDataType.Date => Guide("Date"),
            FirmParameterDataType.Boolean => L["Import:Guide:FirmDataYesNo"].Value,
            FirmParameterDataType.Select => Guide("Pick"),
            FirmParameterDataType.MultiSelect => Guide("List"),
            _ => Guide("Text")
        };
        return string.IsNullOrWhiteSpace(definition.Description) ? type : $"{type} {definition.Description}";
    }

    internal static string LabelOf(IReadOnlyList<FirmDataChoice> choices, string value)
        => choices.FirstOrDefault(c => c.Value == value)?.Label ?? value;
}

/// <summary>
/// Bir kayıt listesinin sayfası: kurum başına birden çok satır, sütunlar listenin sütunları. Dosyada bu sayfa VARSA
/// ana sayfadaki her kurumun listesi buradaki satırlarıyla değiştirilir (satırı olmayan kurumun listesi boşalır);
/// sayfa dosyadan silinmişse listeler aynen kalır. İçeriği değişmeyen satır kökenini korur.
/// </summary>
internal sealed class FirmDataListSheet
{
    private const int MaxSheetNameLength = 31;

    public FirmDataListSheet(FirmParameterDefinition definition, ISet<string> usedNames)
    {
        Definition = definition;
        var name = new string(definition.Name.Where(ch => ch is not ('[' or ']' or ':' or '*' or '?' or '/' or '\\')).ToArray()).Trim();
        name = name.Length > MaxSheetNameLength ? name[..MaxSheetNameLength].TrimEnd() : name;
        var unique = name;
        for (var i = 2; !usedNames.Add(unique.ToUpperInvariant()); i++)
        {
            var suffix = $" {i}";
            unique = (name.Length + suffix.Length > MaxSheetNameLength ? name[..(MaxSheetNameLength - suffix.Length)] : name) + suffix;
        }
        SheetName = unique;
    }

    public FirmParameterDefinition Definition { get; }

    public string SheetName { get; }

    public IReadOnlyList<FirmParameterColumn> Columns => Definition.GetColumns();

    /// <summary>Sayfayı yazar: kimlik, kurum, listenin sütunları; satırlar kurumların bugünkü listesi (şablonda boş).</summary>
    public void Write(XLWorkbook workbook, string idHeader, string tenantHeader, string yes, string no, IEnumerable<FirmDataTenant> tenants)
    {
        var ws = workbook.AddWorksheet(SheetName);
        var headers = new[] { idHeader, tenantHeader }.Concat(Columns.Select(c => c.Label)).ToList();
        for (var c = 0; c < headers.Count; c++)
        {
            ws.Cell(1, c + 1).Value = headers[c];
        }
        ws.Row(1).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(1);

        var r = 2;
        foreach (var tenant in tenants)
        {
            if (!tenant.Items.TryGetValue(Definition.Id, out var item))
            {
                continue;
            }
            foreach (var record in item.Records)
            {
                ws.Cell(r, 1).Value = tenant.TenantId.ToString();
                ws.Cell(r, 2).Value = tenant.Name;
                for (var c = 0; c < Columns.Count; c++)
                {
                    var column = Columns[c];
                    var raw = record.Cells.GetValueOrDefault(column.Key);
                    if (string.IsNullOrWhiteSpace(raw))
                    {
                        continue;
                    }
                    var cell = ws.Cell(r, c + 3);
                    switch (column.Type)
                    {
                        case FirmParameterColumnType.Number:
                        case FirmParameterColumnType.Money:
                        case FirmParameterColumnType.Year:
                            if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
                            {
                                cell.Value = number;
                            }
                            else
                            {
                                cell.Value = raw;
                            }
                            break;
                        case FirmParameterColumnType.Boolean:
                            cell.Value = raw == "true" ? yes : no;
                            break;
                        default:
                            cell.Value = raw;
                            break;
                    }
                }
                r++;
            }
        }
        ws.Columns(1, headers.Count).AdjustToContents(1, Math.Min(r, 200));
    }

    /// <summary>Hücreyi listenin ham biçimine çevirir (sayı noktalı, evet/hayır true/false); boşsa null.</summary>
    public static string? ReadCell(IXLCell cell, FirmParameterColumn column, string yes, string no)
    {
        if (cell.IsEmpty())
        {
            return null;
        }
        var text = cell.GetFormattedString().Trim();
        switch (column.Type)
        {
            case FirmParameterColumnType.Number:
            case FirmParameterColumnType.Money:
            case FirmParameterColumnType.Year:
                return cell.DataType == XLDataType.Number
                    ? cell.GetValue<decimal>().ToString(CultureInfo.InvariantCulture)
                    : ExcelImport.Decimal(text)?.ToString(CultureInfo.InvariantCulture) ?? text;
            case FirmParameterColumnType.Boolean:
                return ExcelImport.Normalize(text) == ExcelImport.Normalize(yes) || ExcelImport.Normalize(text) == "TRUE" ? "true"
                    : ExcelImport.Normalize(text) == ExcelImport.Normalize(no) || ExcelImport.Normalize(text) == "FALSE" ? "false"
                    : text;
            default:
                return text.Length == 0 ? null : text;
        }
    }
}
