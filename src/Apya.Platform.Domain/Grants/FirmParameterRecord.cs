using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Kayıt listesine yazılmak istenen bir satır. Hücreler kültürden bağımsız metindir (sayı "250000.5",
/// yıl "2024", evet/hayır "true"); tipe çevirme <see cref="FirmParameterRecords"/>'ta yapılır.
/// <para><see cref="Id"/> kalıcı yazımda dolu olmalıdır (<see cref="FirmParameterManager"/> atar);
/// yalnız doğrulama denemesinde boş kalabilir. <see cref="Origin"/> boşsa değerin kökeni kullanılır.</para>
/// </summary>
public sealed record FirmParameterRecordInput(
    IReadOnlyDictionary<string, string?> Cells,
    FirmParameterOrigin? Origin = null,
    Guid Id = default);

/// <summary>
/// Kayıt listesinin bir satırı (ortaklık, geçmiş proje…). <see cref="FirmParameterValue"/>'nun
/// alt kaydıdır: değer satırı listenin başlığıdır (satır sayısı, güncellik), satırlar burada.
///
/// <para>Her satır kendi kökenini taşır: belgeden okunan bir satırla elle eklenen satır aynı
/// listede durabilir. Eşleştirme ve kendi modelimizin eğitim verisi bu ayrıma dayanır.</para>
/// </summary>
public class FirmParameterRecord : CreationAuditedEntity<Guid>, IMultiTenant
{
    /// <summary>Alt kayıt da kiracı süzgecinden geçer: doğrudan sorgulandığında başka kurumun satırı görünmesin.</summary>
    public Guid? TenantId { get; private set; }

    public Guid ValueId { get; private set; }

    /// <summary>Kurumun girdiği sıra (0'dan).</summary>
    public int Order { get; private set; }

    /// <summary>Hücreler, sütun anahtarıyla ve sütun tipinde (sayı sayı, yıl tamsayı). Boş isteğe bağlı hücre yazılmaz.</summary>
    public string CellsJson { get; private set; } = null!;

    public FirmParameterSource Source { get; private set; }
    public FirmParameterVerification Verification { get; private set; }
    public int? Confidence { get; private set; }
    public Guid? SourceDocumentFileId { get; private set; }
    public int? SourcePage { get; private set; }
    public string? SourceExcerpt { get; private set; }

    protected FirmParameterRecord() { }

    internal FirmParameterRecord(Guid id, Guid? tenantId, Guid valueId, int order, string cellsJson, FirmParameterOrigin origin)
        : base(id)
    {
        TenantId = tenantId;
        ValueId = valueId;
        Order = order;
        CellsJson = cellsJson;
        Source = origin.Source;
        Verification = origin.Verified ? FirmParameterVerification.Dogrulandi : FirmParameterVerification.Dogrulanmadi;
        Confidence = origin.Confidence.HasValue ? Math.Clamp(origin.Confidence.Value, 0, 100) : null;
        SourceDocumentFileId = origin.DocumentFileId;
        SourcePage = origin.Page is > 0 ? origin.Page : null;
        var excerpt = origin.Excerpt?.Trim();
        SourceExcerpt = string.IsNullOrEmpty(excerpt)
            ? null
            : excerpt.Length > FirmParameterConsts.MaxSourceExcerptLength ? excerpt[..FirmParameterConsts.MaxSourceExcerptLength] : excerpt;
    }

    internal void MoveTo(int order) => Order = order;
}

/// <summary>Kayıt listesi satırlarının doğrulanması ve hücre JSON'unun yazımı/okunması.</summary>
public static class FirmParameterRecords
{
    /// <summary>
    /// Satırları sütun tanımına göre doğrular ve her biri için hücre JSON'unu üretir. Bütün hücreleri
    /// boş satır atlanır (ekrandaki "+ Ekle" ile açılıp doldurulmamış satır). Hata mesajındaki satır
    /// numarası kurumun gördüğü sıradır.
    /// </summary>
    public static IReadOnlyList<(string CellsJson, FirmParameterRecordInput Input)> Validate(
        FirmParameterDefinition definition,
        IReadOnlyList<FirmParameterRecordInput>? records)
    {
        var columns = definition.GetColumns();
        var result = new List<(string, FirmParameterRecordInput)>();
        var rowNumber = 0;
        foreach (var record in records ?? Array.Empty<FirmParameterRecordInput>())
        {
            rowNumber++;
            if (columns.All(c => string.IsNullOrWhiteSpace(Cell(record, c.Key))))
            {
                continue;
            }
            result.Add((WriteCells(definition, columns, record, rowNumber), record));
        }

        if (result.Count > FirmParameterConsts.MaxRecordCount)
        {
            throw new BusinessException(PlatformDomainErrorCodes.FirmParameterRecordLimit)
                .WithData("Name", definition.Name)
                .WithData("Max", FirmParameterConsts.MaxRecordCount);
        }
        return result;
    }

    /// <summary>Hücre JSON'unu ekrana ve dışa aktarıma giden kültürden bağımsız metne çevirir.</summary>
    public static Dictionary<string, string?> ReadCells(FirmParameterDefinition definition, string cellsJson)
    {
        using var document = JsonDocument.Parse(cellsJson);
        var cells = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var column in definition.GetColumns())
        {
            if (!document.RootElement.TryGetProperty(column.Key, out var element) || element.ValueKind == JsonValueKind.Null)
            {
                cells[column.Key] = null;
                continue;
            }
            cells[column.Key] = column.Type switch
            {
                FirmParameterColumnType.Number or FirmParameterColumnType.Money
                    => element.GetDecimal().ToString("0.############", CultureInfo.InvariantCulture),
                FirmParameterColumnType.Year => element.GetInt32().ToString(CultureInfo.InvariantCulture),
                FirmParameterColumnType.Boolean => element.GetBoolean() ? "true" : "false",
                _ => element.GetString()
            };
        }
        return cells;
    }

    private static string WriteCells(
        FirmParameterDefinition definition,
        IReadOnlyList<FirmParameterColumn> columns,
        FirmParameterRecordInput record,
        int row)
    {
        // Sütun sırasıyla yazılır: aynı içerik her zaman aynı JSON'a döner, değişmeyen satır
        // metin karşılaştırmasıyla tanınır (bkz. FirmParameterValue — köken korunur).
        // Tanımda olmayan anahtar yok sayılır.
        using var buffer = new System.IO.MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions
               {
                   Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
               }))
        {
            writer.WriteStartObject();
            foreach (var column in columns)
            {
                var raw = Cell(record, column.Key)?.Trim();
                if (string.IsNullOrEmpty(raw))
                {
                    if (column.Required)
                    {
                        throw CellError(PlatformDomainErrorCodes.FirmParameterRecordCellRequired, definition, column, row);
                    }
                    continue;
                }

                switch (column.Type)
                {
                    case FirmParameterColumnType.Number:
                    case FirmParameterColumnType.Money:
                        // Tutar eksi olamaz; düz sayı sütununun alt sınırı yok.
                        if (!decimal.TryParse(raw, NumberStyles.Number & ~NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var number)
                            || (column.Type == FirmParameterColumnType.Money && number < 0))
                        {
                            throw CellError(PlatformDomainErrorCodes.FirmParameterRecordCellInvalid, definition, column, row).WithData("Value", raw);
                        }
                        // Sondaki sıfırlar atılır: "250000.50" ile "250000.5" aynı JSON'a dönmeli.
                        writer.WriteNumber(column.Key, number / 1.0000000000000000000000000000m);
                        break;
                    case FirmParameterColumnType.Year:
                        if (!int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var year)
                            || year is < FirmParameterConsts.MinYear or > FirmParameterConsts.MaxYear)
                        {
                            throw CellError(PlatformDomainErrorCodes.FirmParameterRecordCellInvalid, definition, column, row).WithData("Value", raw);
                        }
                        writer.WriteNumber(column.Key, year);
                        break;
                    case FirmParameterColumnType.Boolean:
                        if (!bool.TryParse(raw, out var flag))
                        {
                            throw CellError(PlatformDomainErrorCodes.FirmParameterRecordCellInvalid, definition, column, row).WithData("Value", raw);
                        }
                        writer.WriteBoolean(column.Key, flag);
                        break;
                    case FirmParameterColumnType.Select:
                        if (!(column.Options ?? Array.Empty<string>()).Contains(raw, StringComparer.Ordinal))
                        {
                            throw CellError(PlatformDomainErrorCodes.FirmParameterRecordOptionNotAllowed, definition, column, row).WithData("Value", raw);
                        }
                        writer.WriteString(column.Key, raw);
                        break;
                    default:
                        if (raw.Length > FirmParameterConsts.MaxCellTextLength)
                        {
                            throw CellError(PlatformDomainErrorCodes.FirmParameterRecordCellTooLong, definition, column, row)
                                .WithData("MaxLength", FirmParameterConsts.MaxCellTextLength);
                        }
                        writer.WriteString(column.Key, raw);
                        break;
                }
            }
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Belgeden okunan satırı (sütun anahtarlı JSON nesnesi) hücre JSON'una çevirir. Hoşgörülüdür: geçersiz
    /// isteğe bağlı hücre (model seçenek yerine "Türkiye" yazdı, tutara nokta koydu) atılır, satır kalır;
    /// zorunlu hücre yoksa ya da geçersizse satır yoktur (null).
    /// </summary>
    public static string? TryNormalize(FirmParameterDefinition definition, string rawJson)
    {
        var cells = ParseObject(rawJson);
        if (cells == null)
        {
            return null;
        }

        var columns = definition.GetColumns();
        var kept = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var column in columns.Where(c => c.Required))
        {
            kept[column.Key] = cells.GetValueOrDefault(column.Key);
        }
        if (TryWrite(definition, columns, kept) == null)
        {
            return null;
        }
        foreach (var column in columns.Where(c => !c.Required))
        {
            if (!cells.TryGetValue(column.Key, out var raw) || string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }
            kept[column.Key] = raw;
            if (TryWrite(definition, columns, kept) == null)
            {
                kept.Remove(column.Key);
            }
        }
        return TryWrite(definition, columns, kept);
    }

    /// <summary>
    /// Aynı satırı tanıma anahtarı: ilk sütun (kurum, program) ve varsa ilk yıl sütunu. Büyük/küçük harf ve
    /// boşluk farkı sayılmaz. Belgeden onaylanan satır, listede bu anahtarla bir satır varsa eklenmez.
    /// </summary>
    public static string DuplicateKey(FirmParameterDefinition definition, IReadOnlyDictionary<string, string?> cells)
    {
        var columns = definition.GetColumns();
        string Part(FirmParameterColumn? column)
            => column == null ? string.Empty
                : string.Join(' ', (cells.GetValueOrDefault(column.Key) ?? string.Empty)
                    .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLower(CultureInfo.GetCultureInfo("tr-TR"));
        return Part(columns.FirstOrDefault()) + "|" + Part(columns.FirstOrDefault(c => c.Type == FirmParameterColumnType.Year));
    }

    private static string? TryWrite(FirmParameterDefinition definition, IReadOnlyList<FirmParameterColumn> columns, Dictionary<string, string?> cells)
    {
        try
        {
            return WriteCells(definition, columns, new FirmParameterRecordInput(cells), 1);
        }
        catch (BusinessException)
        {
            return null;
        }
    }

    /// <summary>JSON nesnesinin düz değerleri metin olarak; anahtar büyük/küçük harf duyarsız. Nesne değilse null.</summary>
    private static Dictionary<string, string?>? ParseObject(string rawJson)
    {
        try
        {
            using var document = JsonDocument.Parse(rawJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            var cells = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                cells[property.Name] = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null
                };
            }
            return cells;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Cell(FirmParameterRecordInput record, string key)
        => record.Cells.TryGetValue(key, out var value) ? value : null;

    private static BusinessException CellError(string code, FirmParameterDefinition definition, FirmParameterColumn column, int row)
        => new BusinessException(code)
            .WithData("Name", definition.Name)
            .WithData("Column", column.Label)
            .WithData("Row", row);
}
