using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Web.Export;
using Apya.Platform.Web.Import;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.TenantManagement;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Dosya satırı: bir kurum ve dosyada değişen alanları (kayıt listeleri dahil).</summary>
public sealed class FirmDataImportRow : IFullParameterRow
{
    /// <summary>Kurumun kimliği; kurum bulunamadıysa null (satır hatalıdır, yeni kurum AÇILMAZ).</summary>
    public Guid? Id { get; init; }

    public FirmDataSheetInput Input { get; init; } = new();

    public bool Unchanged { get; init; }
}

/// <summary>Kurumsal Veriler aktarımının istek boyu seçenekleri.</summary>
public sealed class FirmDataImportLookups
{
    internal FirmDataSheet Sheet { get; init; } = null!;

    internal List<FirmDataListSheet> ListSheets { get; init; } = [];

    /// <summary>Kurum kimliği → kurum adı (kiracı anahtarı).</summary>
    internal Dictionary<Guid, string> Tenants { get; init; } = [];

    internal Dictionary<Guid, IReadOnlyList<FirmDataChoice>> Choices { get; init; } = [];

    /// <summary>Kurumların bugünkü Kurumsal Veriler'i; ihtiyaç oldukça okunur.</summary>
    internal Dictionary<Guid, FirmDataTenant> Data { get; } = [];

    internal HashSet<Guid> SeenIds { get; } = [];

    /// <summary>Dosyada bulunan liste sayfaları: yalnız bunların listeleri değişebilir.</summary>
    internal HashSet<Guid> ListsPresent { get; } = [];

    /// <summary>(liste tanımı, kurum) → dosyadaki satırlar, sayfadaki sırayla.</summary>
    internal Dictionary<(Guid Definition, Guid Tenant), List<Dictionary<string, string?>>> Lists { get; } = [];

    /// <summary>Kurum → liste sayfalarındaki satır hataları (ana sayfadaki satırında gösterilir).</summary>
    internal Dictionary<Guid, List<string>> ListErrors { get; } = [];
}

/// <summary>
/// Sistem yöneticisine özel toplu aktarım (Faz 5b, kararlar 2026-11-30): kurumların Kurumsal Veriler'i, kurum başına bir
/// satır; kayıt listeleri (ortaklıklar, projeler, hedefler) kendi sayfalarında. Dolu çıktı düzenlenip geri yüklenir.
/// Her kurum KENDİ bağlamında, Kurumsal Veriler formunun servisinden (<see cref="IFirmDataAppService.SaveMineAsync"/>)
/// yazılır: aynı doğrulama, değişmeyen değer yeniden yazılmaz (kaynağı korunur). Yeni kurum açılmaz.
/// </summary>
public class FirmDataImportModalModel : FullParameterImportPageModel<FirmDataImportLookups, FirmDataImportRow>
{
    private readonly IFirmDataAppService _firmData;
    private readonly ITenantRepository _tenantRepository;
    private readonly IRepository<FirmParameterDefinition, Guid> _definitionRepository;
    private readonly FirmParameterOptionsProvider _optionsProvider;

    public FirmDataImportModalModel(
        IFirmDataAppService firmData,
        ITenantRepository tenantRepository,
        IRepository<FirmParameterDefinition, Guid> definitionRepository,
        FirmParameterOptionsProvider optionsProvider)
    {
        _firmData = firmData;
        _tenantRepository = tenantRepository;
        _definitionRepository = definitionRepository;
        _optionsProvider = optionsProvider;
    }

    protected override string NameKey => "DataTransfer:Module:FirmDataFull";

    protected override IReadOnlyList<ImportColumn> Columns(FirmDataImportLookups lookups) => lookups.Sheet.Columns;

    /// <summary>Şablon: ana sayfa + boş liste sayfaları + alan rehberi.</summary>
    protected override void CompleteTemplate(XLWorkbook workbook, FirmDataImportLookups lookups)
        => Complete(workbook, lookups, Array.Empty<FirmDataTenant>());

    /// <summary>Bütün kurumların Kurumsal Veriler'i, içe aktarmanın sütunlarıyla: dosya düzenlenip aynen geri yüklenir.</summary>
    public async Task<IActionResult> OnGetExportAsync()
    {
        var lookups = await LoadLookupsAsync();
        var tenants = new List<FirmDataTenant>();
        if (!Request.Query.ContainsKey(TableExport.ColumnsQueryKey))
        {
            foreach (var tenantId in lookups.Tenants.OrderBy(t => t.Value, StringComparer.CurrentCulture).Select(t => t.Key))
            {
                tenants.Add(await DataAsync(lookups, tenantId));
            }
        }

        return this.TableFile(L[NameKey].Value, lookups.Sheet.ExportColumns, tenants, finish: workbook =>
        {
            ExcelImport.AddOptions(workbook, workbook.Worksheet(1), L["Import:OptionsSheet"], lookups.Sheet.Columns);
            Complete(workbook, lookups, tenants);
        });
    }

    private void Complete(XLWorkbook workbook, FirmDataImportLookups lookups, IReadOnlyList<FirmDataTenant> tenants)
    {
        var yes = L["Import:Value:Yes"].Value;
        var no = L["Import:Value:No"].Value;
        foreach (var list in lookups.ListSheets)
        {
            list.Write(workbook, lookups.Sheet.IdHeader, lookups.Sheet.TenantHeader, yes, no, tenants);
        }

        // Rehber: ana sayfanın sütunları, ardından her liste sayfasının sütunları ("Sayfa › Sütun").
        var guide = lookups.Sheet.GuideRows.ToList();
        foreach (var list in lookups.ListSheets)
        {
            guide.Add(new GuideRow(list.SheetName, false, L["Import:Guide:FirmDataList"].Value, null));
            guide.AddRange(list.Columns.Select(c => new GuideRow($"{list.SheetName} › {c.Label}", c.Required, Guide(c), c.Options)));
        }
        FirmDataSheet.WriteGuide(workbook, L, guide);
    }

    private string Guide(FirmParameterColumn column) => column.Type switch
    {
        FirmParameterColumnType.Number or FirmParameterColumnType.Money => L["Import:Guide:Amount"].Value,
        FirmParameterColumnType.Year => L["Import:Guide:Whole"].Value,
        FirmParameterColumnType.Boolean => L["Import:Guide:FirmDataYesNo"].Value,
        FirmParameterColumnType.Select => L["Import:Guide:Pick"].Value,
        _ => L["Import:Guide:Text"].Value
    };

    protected override async Task<FirmDataImportLookups> LoadLookupsAsync()
    {
        // Kurumsal Veriler formunun sorduğu tanımlar: canlı, sistem dışı, kurumun elle girebildiği (host kataloğu).
        var definitions = (await _definitionRepository.GetListAsync(d => d.IsActive && d.SystemKey == null))
            .Where(d => d.AllowedSources.HasFlag(FirmParameterSource.Kullanici))
            .OrderBy(d => d.Group).ThenBy(d => d.Order).ThenBy(d => d.Name)
            .ToList();
        var options = await _optionsProvider.GetManyAsync(definitions);
        var choices = options.ToDictionary(
            o => o.Key,
            o => (IReadOnlyList<FirmDataChoice>)o.Value
                .Select(c => new FirmDataChoice(c.Value, c.LabelKey != null ? L[c.LabelKey].Value : c.Label ?? c.Value))
                .ToList());

        var usedNames = new HashSet<string>(StringComparer.Ordinal)
        {
            L[NameKey].Value.ToUpperInvariant(), L["Import:OptionsSheet"].Value.ToUpperInvariant(), L["Import:Guide:Sheet"].Value.ToUpperInvariant()
        };
        return new FirmDataImportLookups
        {
            Sheet = new FirmDataSheet(L, definitions.Where(d => d.DataType != FirmParameterDataType.RecordList).ToList(), choices),
            ListSheets = definitions.Where(d => d.DataType == FirmParameterDataType.RecordList)
                .Select(d => new FirmDataListSheet(d, usedNames)).ToList(),
            Tenants = (await _tenantRepository.GetListAsync()).ToDictionary(t => t.Id, t => t.Name),
            Choices = choices
        };
    }

    /// <summary>Liste sayfaları: ana sayfa okunduktan sonra, satırlar eşlenmeden önce.</summary>
    protected override async Task<IReadOnlyList<string>> ReadAttachedSheetsAsync(IFormFile file, ImportSheet sheet, FirmDataImportLookups lookups)
    {
        var errors = new List<string>();
        XLWorkbook workbook;
        try
        {
            await using var stream = file.OpenReadStream();
            using var copy = new System.IO.MemoryStream();
            await stream.CopyToAsync(copy);
            copy.Position = 0;
            workbook = new XLWorkbook(copy);
        }
        catch (Exception)
        {
            return errors; // CSV ya da okunamayan dosya: liste sayfası yok, listeler değişmez
        }

        using (workbook)
        {
            // Ana sayfada adı geçen kurumlar: liste satırı ancak onlardan birine ait olabilir.
            var mainTenants = sheet.Rows.Select(r => ResolveTenant(lookups, r.Text(lookups.Sheet.IdHeader), r.Text(lookups.Sheet.TenantHeader)))
                .Where(t => t != null).Select(t => t!.Value).ToHashSet();
            var yes = L["Import:Value:Yes"].Value;
            var no = L["Import:Value:No"].Value;

            foreach (var list in lookups.ListSheets)
            {
                if (!workbook.TryGetWorksheet(list.SheetName, out var ws))
                {
                    continue; // sayfa silinmiş: bu liste aynen kalır
                }
                lookups.ListsPresent.Add(list.Definition.Id);

                var positions = new Dictionary<string, int>(StringComparer.Ordinal);
                var lastColumn = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
                for (var c = 1; c <= lastColumn; c++)
                {
                    positions.TryAdd(ExcelImport.Normalize(ws.Cell(1, c).GetString()), c);
                }
                int? Position(string header) => positions.TryGetValue(ExcelImport.Normalize(header), out var p) ? p : null;
                var idColumn = Position(lookups.Sheet.IdHeader);
                var tenantColumn = Position(lookups.Sheet.TenantHeader);
                if (idColumn == null && tenantColumn == null)
                {
                    errors.Add(L["Import:Error:MissingColumn", $"{list.SheetName} › {lookups.Sheet.TenantHeader}"]);
                    continue;
                }

                var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;
                for (var r = 2; r <= lastRow; r++)
                {
                    if (ws.Row(r).CellsUsed().All(c => c.GetString().Trim().Length == 0))
                    {
                        continue;
                    }

                    var idText = idColumn is { } ic ? ws.Cell(r, ic).GetString().Trim() : string.Empty;
                    var nameText = tenantColumn is { } tc ? ws.Cell(r, tc).GetString().Trim() : string.Empty;
                    var tenantId = ResolveTenant(lookups, idText, nameText);
                    if (tenantId == null || !mainTenants.Contains(tenantId.Value))
                    {
                        errors.Add(L["Import:Full:FirmData:ListTenant", list.SheetName, r, idText.Length > 0 ? idText : nameText].Value);
                        continue;
                    }

                    var cells = new Dictionary<string, string?>(StringComparer.Ordinal);
                    foreach (var column in list.Columns)
                    {
                        cells[column.Key] = Position(column.Label) is { } cp
                            ? FirmDataListSheet.ReadCell(ws.Cell(r, cp), column, yes, no)
                            : null;
                    }

                    // Satır kendi başına doğrulanır; hata, kurumun ana sayfadaki satırında gösterilir.
                    try
                    {
                        FirmParameterRecords.Validate(list.Definition, [new FirmParameterRecordInput(cells)]);
                    }
                    catch (BusinessException ex)
                    {
                        Errors(lookups, tenantId.Value).Add(L["Import:Full:FirmData:ListRow", list.SheetName, r, this.UserMessage(ex)].Value);
                        continue;
                    }

                    var key = (list.Definition.Id, tenantId.Value);
                    if (!lookups.Lists.TryGetValue(key, out var rows))
                    {
                        lookups.Lists[key] = rows = [];
                    }
                    rows.Add(cells);
                }
            }
        }

        return errors;
    }

    protected override async Task<FirmDataImportRow> MapAsync(ImportRow row, FirmDataImportLookups lookups)
    {
        var sheet = lookups.Sheet;
        var idText = row.Text(sheet.IdHeader);
        var nameText = row.Text(sheet.TenantHeader);
        var tenantId = ResolveTenant(lookups, idText, nameText);
        if (tenantId == null)
        {
            row.Errors.Add(idText.Length == 0 && nameText.Length == 0
                ? L["Import:Error:Required", sheet.TenantHeader]
                : L["Import:Error:NotFound", idText.Length > 0 ? sheet.IdHeader : sheet.TenantHeader, idText.Length > 0 ? idText : nameText]);
            return new FirmDataImportRow { Unchanged = true };
        }
        if (!lookups.SeenIds.Add(tenantId.Value))
        {
            row.Errors.Add(L["Import:Error:Duplicate", sheet.TenantHeader, lookups.Tenants[tenantId.Value]]);
        }

        var current = await DataAsync(lookups, tenantId.Value);
        var (input, unchanged) = sheet.Read(row, current);

        // Değişen tek değerli alanlar formun kurallarıyla sınanır (yazmadan önce, satırda gösterilsin).
        foreach (var item in input.Items.Values.ToList())
        {
            var definition = sheet.Definitions.Single(d => d.Id == item.DefinitionId);
            if (!current.Items.ContainsKey(definition.Id))
            {
                input.Items.Remove(definition.Id);
                if (!string.IsNullOrEmpty(item.RawValue) || item.Choices.Count > 0)
                {
                    row.Errors.Add(L["Import:Full:FirmData:NotApplicable", definition.Name].Value);
                }
                continue;
            }
            Probe(row, tenantId.Value, definition, item, lookups);
        }

        // Kayıt listeleri: sayfası dosyada olan listenin satırları kurumun listesiyle karşılaştırılır.
        foreach (var list in lookups.ListSheets.Where(l => lookups.ListsPresent.Contains(l.Definition.Id)))
        {
            var rows = lookups.Lists.GetValueOrDefault((list.Definition.Id, tenantId.Value)) ?? [];
            if (!current.Items.TryGetValue(list.Definition.Id, out var item))
            {
                if (rows.Count > 0)
                {
                    row.Errors.Add(L["Import:Full:FirmData:NotApplicable", list.Definition.Name].Value);
                }
                continue;
            }
            if (!SameRecords(list.Definition, item.Records.Select(r => r.Cells), rows))
            {
                input.Items[list.Definition.Id] = new SaveFirmDataItemDto { DefinitionId = list.Definition.Id, Records = rows };
                unchanged = false;
            }
        }

        row.Errors.AddRange(lookups.ListErrors.GetValueOrDefault(tenantId.Value) ?? []);
        return new FirmDataImportRow { Id = tenantId, Input = input, Unchanged = unchanged && input.Items.Count == 0 };
    }

    protected override async Task SaveAsync(FirmDataImportRow row)
    {
        // Kurumun kendi bağlamında, Kurumsal Veriler formunun servisiyle: aynı doğrulama ve köken kuralları.
        using (CurrentTenant.Change(row.Id))
        {
            await _firmData.SaveMineAsync(new SaveFirmDataDto { Items = row.Input.Items.Values.ToList() });
        }
    }

    /// <summary>Değeri yazmadan, tanımın kurallarıyla (tip, sınır, seçenek) sınar; hatayı satıra yazar.</summary>
    private void Probe(ImportRow row, Guid tenantId, FirmParameterDefinition definition, SaveFirmDataItemDto item, FirmDataImportLookups lookups)
    {
        try
        {
            var input = definition.DataType == FirmParameterDataType.MultiSelect
                ? item.Choices.Count == 0 ? null : new FirmParameterInput(Choices: item.Choices)
                : FirmParameterRawValue.Parse(definition, item.RawValue);
            if (input == null)
            {
                return; // boş: "bilinmiyor", sınanacak değer yok
            }
            var options = definition.OptionsSource == FirmParameterOptionsSource.Sabit
                ? null
                : lookups.Choices.GetValueOrDefault(definition.Id)?.Select(c => c.Value).ToHashSet(StringComparer.Ordinal);
            _ = new FirmParameterValue(Guid.Empty, tenantId, definition, input, FirmParameterOrigin.UserEntry, Clock.Now, options);
        }
        catch (BusinessException ex)
        {
            row.Errors.Add(this.UserMessage(ex));
        }
    }

    private static bool SameRecords(
        FirmParameterDefinition definition,
        IEnumerable<IReadOnlyDictionary<string, string?>> current,
        IReadOnlyList<Dictionary<string, string?>> file)
    {
        try
        {
            var before = FirmParameterRecords.Validate(definition, current.Select(c => new FirmParameterRecordInput(c)).ToList()).Select(r => r.CellsJson);
            var after = FirmParameterRecords.Validate(definition, file.Select(c => new FirmParameterRecordInput(c)).ToList()).Select(r => r.CellsJson);
            return before.SequenceEqual(after);
        }
        catch (BusinessException)
        {
            return false; // hatası satırda zaten yazılı
        }
    }

    private static Guid? ResolveTenant(FirmDataImportLookups lookups, string idText, string nameText)
    {
        if (idText.Length > 0)
        {
            return Guid.TryParse(idText, out var id) && lookups.Tenants.ContainsKey(id) ? id : null;
        }
        if (nameText.Length == 0)
        {
            return null;
        }
        var matches = lookups.Tenants.Where(t => Same(t.Value, nameText)).Select(t => t.Key).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    private static List<string> Errors(FirmDataImportLookups lookups, Guid tenantId)
    {
        if (!lookups.ListErrors.TryGetValue(tenantId, out var errors))
        {
            lookups.ListErrors[tenantId] = errors = [];
        }
        return errors;
    }

    /// <summary>Kurumun bugünkü Kurumsal Veriler'i, kendi bağlamında okunur (formun gördüğü tanımlar, türüne göre).</summary>
    private async Task<FirmDataTenant> DataAsync(FirmDataImportLookups lookups, Guid tenantId)
    {
        if (!lookups.Data.TryGetValue(tenantId, out var data))
        {
            FirmDataDto dto;
            using (CurrentTenant.Change(tenantId))
            {
                dto = await _firmData.GetMineAsync();
            }
            lookups.Data[tenantId] = data = new FirmDataTenant
            {
                TenantId = tenantId,
                Name = lookups.Tenants[tenantId],
                Items = dto.Groups.SelectMany(g => g.Items).ToDictionary(i => i.DefinitionId)
            };
        }
        return data;
    }
}
