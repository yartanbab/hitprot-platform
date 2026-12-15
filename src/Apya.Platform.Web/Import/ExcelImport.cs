using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Apya.Platform.Web.Export;
using ClosedXML.Excel;
using Microsoft.Extensions.Localization;

namespace Apya.Platform.Web.Import;

/// <summary>Şablon sütunu. <see cref="Options"/> doluysa şablonda açılır liste olur.</summary>
public sealed record ImportColumn(string Header, bool Required = false, IReadOnlyList<string>? Options = null);

/// <summary>Dosyadan okunan tek satır: hücre değerleri başlığa göre, hatalar satıra göre.</summary>
public sealed class ImportRow
{
    private readonly Dictionary<string, object?> _cells;

    public ImportRow(int number, Dictionary<string, object?> cells)
    {
        Number = number;
        _cells = cells;
    }

    /// <summary>Excel'deki satır numarası (başlık 1. satır).</summary>
    public int Number { get; }

    public List<string> Errors { get; } = new();

    /// <summary>Eşleşmeyen değerler için önizlemede seçilebilecek öneriler.</summary>
    public List<ImportSuggestion> Suggestions { get; } = new();

    /// <summary>Kullanıcının seçtiği düzeltme: sütundaki değer düzeltmenin kaynağıysa yerine hedef okunur.</summary>
    public void Apply(ImportFix fix)
    {
        var text = Text(fix.Header);
        if (text.Length > 0 && ExcelImport.Normalize(text) == ExcelImport.Normalize(fix.From))
        {
            _cells[fix.Header] = fix.To;
        }
    }

    public object? Value(string header) => _cells.TryGetValue(header, out var v) ? v : null;

    /// <summary>Sütun dosyada var mı? Boş hücreyi, dosyadan silinmiş sütundan ayırır.</summary>
    public bool Has(string header) => _cells.ContainsKey(header);

    public string Text(string header) => Value(header) switch
    {
        null => string.Empty,
        DateTime d => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture),
        double n => n.ToString(CultureInfo.InvariantCulture),
        var v => v.ToString()!.Trim()
    };
}

/// <summary>Okunan sayfa. <see cref="Headers"/> şablonun sütun sırasıdır (önizleme tablosu bunu basar).</summary>
public sealed record ImportSheet(List<string> Headers, List<ImportRow> Rows, List<string> Errors);

/// <summary>Pencerenin okuduğu JSON: önizleme, kayıt hatası ya da tamamlandı.</summary>
internal static class ImportResponse
{
    /// <param name="summary">Hatasız dosyada "hazır" iletisine eklenen özet (ör. kaç yeni, kaç güncelleme).</param>
    public static object Preview(ImportSheet sheet, IStringLocalizer l, string? summary = null)
    {
        var failed = sheet.Rows.Count(r => r.Errors.Count > 0);
        var ok = sheet.Errors.Count == 0 && failed == 0;
        var message = sheet.Errors.Count > 0 ? string.Join(" ", sheet.Errors)
            : ok ? $"{l["Import:Ready", sheet.Rows.Count].Value} {summary}".TrimEnd()
            : l["Import:HasErrors", sheet.Rows.Count, failed].Value;
        if (!ok && sheet.Errors.Count == 0 && sheet.Rows.Any(r => r.Suggestions.Count > 0))
        {
            message += " " + l["Import:Suggest:Hint"].Value;
        }

        return new
        {
            ok,
            done = false,
            message,
            headers = sheet.Headers,
            rows = sheet.Rows.Select(r => new
            {
                number = r.Number, values = sheet.Headers.Select(r.Text), errors = r.Errors,
                suggestions = r.Suggestions.Select(s => new { header = s.Header, value = s.Value, candidates = s.Candidates })
            })
        };
    }

    public static object Failed(string message) => new { ok = false, done = false, message };

    public static object Done(string message) => new { ok = true, done = true, message };
}

/// <summary>
/// Liste ekranlarının "Excel'den içe aktar" akışı: şablon üretimi ve dosya okuma. Kayıt kuralları
/// burada DEĞİL — her ekran satırı kendi DTO'suna çevirir ve mevcut oluşturma servisinden geçirir.
/// </summary>
internal static class ExcelImport
{
    /// <summary>Tek dosyada içe aktarılacak en fazla satır; hepsi tek işlemde yazılır.</summary>
    public const int MaxRows = 1000;

    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    /// <param name="finish">Kaydetmeden önce kitaba ek sayfa yazar (ör. alan rehberi).</param>
    public static byte[] Template(string sheetName, string optionsSheetName, IReadOnlyList<ImportColumn> columns,
        Action<XLWorkbook>? finish = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(SafeSheetName(sheetName));

        for (var c = 0; c < columns.Count; c++)
        {
            var column = columns[c];
            var cell = ws.Cell(1, c + 1);
            cell.Value = column.Required ? column.Header + " *" : column.Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        ws.SheetView.FreezeRows(1);
        ws.Columns(1, columns.Count).Width = 20;
        AddOptions(wb, ws, optionsSheetName, columns);
        finish?.Invoke(wb);

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    /// <summary>
    /// Seçenekli sütunlara açılır liste kurar; liste ayrı sayfada durur. Sütun başlıkla bulunur:
    /// dolu dışa aktarma dosyasında da aynı listeler çalışır, dosyada olmayan sütun atlanır.
    /// </summary>
    public static void AddOptions(XLWorkbook wb, IXLWorksheet ws, string optionsSheetName, IReadOnlyList<ImportColumn> columns)
    {
        IXLWorksheet? options = null;
        var lastColumn = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        foreach (var column in columns.Where(c => c.Options is { Count: > 0 }))
        {
            var position = Enumerable.Range(1, lastColumn)
                .FirstOrDefault(c => Normalize(ws.Cell(1, c).GetString()) == Normalize(column.Header));
            if (position == 0)
            {
                continue;
            }

            options ??= wb.AddWorksheet(SafeSheetName(optionsSheetName));
            var oc = options.LastColumnUsed()?.ColumnNumber() + 1 ?? 1;
            options.Cell(1, oc).Value = column.Header;
            options.Cell(1, oc).Style.Font.Bold = true;
            for (var i = 0; i < column.Options!.Count; i++)
            {
                options.Cell(i + 2, oc).Value = column.Options[i];
            }

            var list = options.Range(2, oc, column.Options.Count + 1, oc);
            ws.Range(2, position, MaxRows + 1, position).CreateDataValidation().List(list, true);
        }

        options?.Columns().AdjustToContents();
    }

    /// <summary>Boş CSV şablonu: yalnız başlık satırı (zorunlu sütunlar yıldızlı). Seçenek listesi taşımaz.</summary>
    public static byte[] TemplateCsv(IReadOnlyList<ImportColumn> columns)
        => ExcelTable.BuildCsv(
            columns.Select(c => new ExcelColumn<object>(c.Required ? c.Header + " *" : c.Header, _ => null)).ToList(), []);

    /// <summary>
    /// Excel'in ilk sayfasını ya da CSV dosyasını okur. Başlıklar şablondaki adla eşleşir ("*" ve
    /// büyük/küçük harf yok sayılır); zorunlu olmayan sütun dosyada hiç olmayabilir. Tamamen boş
    /// satırlar atlanır.
    /// </summary>
    public static ImportSheet Read(Stream stream, IReadOnlyList<ImportColumn> columns, IStringLocalizer l,
        IReadOnlyDictionary<string, string>? aliases = null)
    {
        using var table = ImportTable.Open(stream);
        if (table == null)
        {
            return new ImportSheet(columns.Select(c => c.Header).ToList(), [], [l["Import:Error:NotExcel"]]);
        }

        var sheet = Read(table, columns, l, aliases);
        if (sheet.Errors.Count == 0 && sheet.Rows.Count == 0)
        {
            sheet.Errors.Add(l["Import:Error:NoRows"]);
        }

        return sheet;
    }

    /// <summary>Açılmış tabloyu okur; satırsız tablo hata değildir.</summary>
    public static ImportSheet Read(ImportTable table, IReadOnlyList<ImportColumn> columns, IStringLocalizer l,
        IReadOnlyDictionary<string, string>? aliases = null)
    {
        var headers = columns.Select(c => c.Header).ToList();
        var rows = new List<ImportRow>();
        var errors = new List<string>();

        // Şablon seçildiyse sütun dosyada şablondaki başlığıyla aranır; bulunamazsa standart başlığıyla.
        string FileHeader(ImportColumn column) => aliases != null && aliases.TryGetValue(column.Header, out var alias) ? alias : column.Header;

        var positions = new Dictionary<string, int>();
        for (var c = 1; c <= table.LastColumn; c++)
        {
            var header = Normalize(table.Text(1, c));
            var match = columns.FirstOrDefault(x => Normalize(FileHeader(x)) == header)
                ?? columns.FirstOrDefault(x => Normalize(x.Header) == header);
            if (match != null && !positions.ContainsKey(match.Header))
            {
                positions[match.Header] = c;
            }
        }

        foreach (var missing in columns.Where(x => x.Required && !positions.ContainsKey(x.Header)))
        {
            errors.Add(l["Import:Error:MissingColumn", FileHeader(missing)]);
        }

        if (errors.Count > 0)
        {
            return new ImportSheet(headers, rows, errors);
        }

        for (var r = 2; r <= table.LastRow; r++)
        {
            var cells = positions.ToDictionary(p => p.Key, p => table.Value(r, p.Value));
            if (cells.Values.All(v => v == null))
            {
                continue;
            }

            if (rows.Count == MaxRows)
            {
                errors.Add(l["Import:Error:TooManyRows", MaxRows]);
                return new ImportSheet(headers, new List<ImportRow>(), errors);
            }

            rows.Add(new ImportRow(r, cells));
        }

        return new ImportSheet(headers, rows, errors);
    }

    /// <summary>
    /// Sayı hücresi ya da metin. Virgüllü ("1.234,56") ve yalnız binlik noktalı ("1.500") metin
    /// Türkçe okunur — "1.500" 1,5 değil bin beş yüzdür; diğerleri ("1234.56") noktalı ondalık.
    /// </summary>
    public static decimal? Decimal(object? value)
    {
        switch (value)
        {
            case double d:
                return (decimal)d;
            case string s:
                s = s.Replace(" ", string.Empty);
                var style = NumberStyles.Number;
                var turkish = s.Contains(',') || Regex.IsMatch(s, @"^-?\d{1,3}(\.\d{3})+$");
                return decimal.TryParse(s, style, turkish ? Tr : CultureInfo.InvariantCulture, out var n) ? n : null;
            default:
                return null;
        }
    }

    /// <summary>Tarih hücresi ya da metin (gg.aa.yyyy veya yyyy-aa-gg).</summary>
    public static DateTime? Date(object? value) => value switch
    {
        DateTime d => d.Date,
        string s when DateTime.TryParseExact(s, new[] { "d.M.yyyy", "yyyy-M-d", "d/M/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) => d,
        _ => null
    };

    /// <summary>Ad eşleşmesinde büyük/küçük harf Türkçe kurala göre yok sayılır.</summary>
    public static string Normalize(string text) => text.Replace("*", string.Empty).Trim().ToUpper(Tr);

    private static string SafeSheetName(string name)
    {
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var safe = new string(name.Select(ch => invalid.Contains(ch) ? ' ' : ch).ToArray()).Trim();
        return safe.Length > 31 ? safe[..31] : safe;
    }
}
