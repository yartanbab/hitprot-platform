using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Web.Export;
using Apya.Platform.Web.Import;
using ClosedXML.Excel;
using Microsoft.Extensions.Localization;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>Dosyanın alınmasını durduran sorun; <c>Row</c> boşsa bütün sayfa (ya da dosya) için geçerlidir.</summary>
public sealed record GrantPlanWorkbookError(string? Sheet, int? Row, string Message);

/// <summary>
/// Proje planı taslağının Excel karşılığı: bütçe kalemleri, iş adımları ve görevler ayrı sayfalarda.
/// Satırlar birbirine "No" ya da adla bağlanır; aynı ad iki kez geçiyorsa No gerekir. Okunan plan hiçbir
/// şey yazmaz: taslağa kaydetmek çağıranın işidir.
/// </summary>
internal sealed class GrantPlanWorkbook
{
    private const decimal MaxAmount = 999_999_999_999.99m;

    private readonly IStringLocalizer _l;
    private readonly ImportColumn _no, _line, _parent, _amount, _grant;
    private readonly ImportColumn _step, _start, _end;
    private readonly ImportColumn _task, _taskStep, _due, _taskLine;

    public GrantPlanWorkbook(IStringLocalizer l)
    {
        _l = l;
        _no = new(l["Grants:Plan:Excel:Col:No"]);
        _line = new(l["Grants:Plan:Col:Line"], Required: true);
        _parent = new(l["Grants:Plan:Excel:Col:Parent"]);
        _amount = new(l["Grants:Plan:Col:Total"]);
        _grant = new(l["Grants:Plan:Col:Grant"]);
        _step = new(l["Grants:Plan:Col:Step"], Required: true);
        _start = new(l["Grants:Plan:Col:Start"]);
        _end = new(l["Grants:Plan:Col:End"]);
        _task = new(l["Grants:Plan:Col:Task"], Required: true);
        _taskStep = new(l["Grants:Plan:Col:Step"]);
        _due = new(l["Grants:Plan:Col:End"]);
        _taskLine = new(l["Grants:Plan:Col:Line"]);
    }

    private string LineSheet => _l["Grants:Plan:Step:Budget"];
    private string StepSheet => _l["Grants:Plan:WorkSteps"];
    private string TaskSheet => _l["Grants:Plan:Tasks"];

    // ── Yazma ──

    /// <summary>Planın satırlarıyla dolu kitap; boş plan boş şablondur.</summary>
    public byte[] Build(GrantContractPlanDto plan)
    {
        var lines = TreeOrder(plan.BudgetLines, null).ToList();
        var lineLabels = Labels(lines, l => l.Key, l => l.Name);
        var stepLabels = Labels(plan.WorkSteps, s => s.Key, s => s.Name);

        using var wb = new XLWorkbook();
        var lineSheet = AddSheet(wb, LineSheet, [_no, _line, _parent, _amount, _grant], lines.Select((l, i) => new object?[]
        {
            i + 1, l.Name, Label(lineLabels, l.ParentKey), l.Amount == 0 ? null : l.Amount, l.GrantAmount
        }));
        var stepSheet = AddSheet(wb, StepSheet, [_no, _step, _start, _end], plan.WorkSteps.Select((s, i) => new object?[]
        {
            i + 1, s.Name, s.StartDate, s.EndDate
        }));
        var taskSheet = AddSheet(wb, TaskSheet, [_task, _taskStep, _due, _taskLine], plan.Tasks.Select(t => new object?[]
        {
            t.Title, Label(stepLabels, t.WorkStepKey), t.DueDate, Label(lineLabels, t.BudgetLineKey)
        }));

        // Seçenekler doldurulan adların kendisidir: yeni yazılan kalem hemen seçilebilir.
        Pick(lineSheet, 3, lineSheet, GrantContractConsts.MaxBudgetLines, GrantContractConsts.MaxBudgetLines);
        Pick(taskSheet, 2, stepSheet, GrantContractConsts.MaxTasks, GrantContractConsts.MaxWorkSteps);
        Pick(taskSheet, 4, lineSheet, GrantContractConsts.MaxTasks, GrantContractConsts.MaxBudgetLines);

        lineSheet.Range(2, 4, GrantContractConsts.MaxBudgetLines + 1, 5).Style.NumberFormat.Format = "#,##0.00";
        stepSheet.Range(2, 3, GrantContractConsts.MaxWorkSteps + 1, 4).Style.DateFormat.Format = "dd.MM.yyyy";
        taskSheet.Range(2, 3, GrantContractConsts.MaxTasks + 1, 3).Style.DateFormat.Format = "dd.MM.yyyy";

        ParameterSheet<GrantContractPlanDto, GrantContractPlanDto>.WriteGuide(wb, _l,
        [
            Guide(LineSheet, _no, "LineNo"), Guide(LineSheet, _line, "Line"), Guide(LineSheet, _parent, "Parent"),
            Guide(LineSheet, _amount, "Amount"), Guide(LineSheet, _grant, "GrantShare"),
            Guide(StepSheet, _no, "StepNo"), Guide(StepSheet, _step, "Step"), Guide(StepSheet, _start, "Date"), Guide(StepSheet, _end, "Date"),
            Guide(TaskSheet, _task, "Task"), Guide(TaskSheet, _taskStep, "TaskStep"), Guide(TaskSheet, _due, "Date"), Guide(TaskSheet, _taskLine, "TaskLine")
        ]);

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    private static IXLWorksheet AddSheet(XLWorkbook wb, string name, ImportColumn[] columns, IEnumerable<object?[]> rows)
    {
        var ws = wb.AddWorksheet(name);
        for (var c = 0; c < columns.Length; c++)
        {
            var cell = ws.Cell(1, c + 1);
            cell.Value = columns[c].Required ? columns[c].Header + " *" : columns[c].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            ws.Column(c + 1).Width = columns[c].Required ? 44 : 22;
        }

        ws.SheetView.FreezeRows(1);
        var row = 2;
        foreach (var values in rows)
        {
            for (var c = 0; c < values.Length; c++)
            {
                ExcelTable.Write(ws.Cell(row, c + 1), values[c], null);
            }
            row++;
        }

        return ws;
    }

    /// <summary>Açılır liste, kaynak sayfanın ad sütunu. No da yazılabildiği için listede olmayan değer engellenmez.</summary>
    private static void Pick(IXLWorksheet ws, int column, IXLWorksheet source, int rows, int sourceRows)
    {
        var validation = ws.Range(2, column, rows + 1, column).CreateDataValidation();
        validation.List(source.Range(2, 2, sourceRows + 1, 2), true);
        validation.ShowErrorMessage = false;
    }

    private GuideRow Guide(string sheet, ImportColumn column, string hint)
        => new($"{sheet} › {column.Header}", column.Required, _l["Grants:Plan:Excel:Guide:" + hint], null);

    private static IEnumerable<GrantContractPlanBudgetLineDto> TreeOrder(List<GrantContractPlanBudgetLineDto> lines, string? parentKey)
        => lines.Where(l => l.ParentKey == parentKey).SelectMany(l => TreeOrder(lines, l.Key).Prepend(l));

    /// <summary>Bağ hücresindeki değer: ad tekse ad, değilse (ya da boşsa) sayfadaki No.</summary>
    private static Dictionary<string, object?> Labels<T>(IReadOnlyList<T> items, Func<T, string> key, Func<T, string?> name)
    {
        // No ile aynı yazılmış ad ("1") da No sayılırdı.
        var taken = items.Select((_, i) => (i + 1).ToString())
            .Concat(items.Select(x => ExcelImport.Normalize(name(x) ?? string.Empty)))
            .GroupBy(n => n).Where(g => g.Count() > 1 || g.Key.Length == 0).Select(g => g.Key).ToHashSet();
        return items.Select((x, i) => (Key: key(x), Label: taken.Contains(ExcelImport.Normalize(name(x) ?? string.Empty)) ? i + 1 : (object?)name(x)))
            .ToDictionary(x => x.Key, x => x.Label);
    }

    private static object? Label(Dictionary<string, object?> labels, string? key) => key == null ? null : labels[key];

    // ── Okuma ──

    /// <summary>Dosyayı plana çevirir. Tek hata bile varsa plan alınmaz; hatalar satır numarasıyla döner.</summary>
    public (GrantContractPlanDto Plan, int Rows, List<GrantPlanWorkbookError> Errors) Read(Stream stream)
    {
        var plan = new GrantContractPlanDto();
        var errors = new List<GrantPlanWorkbookError>();
        XLWorkbook workbook;
        try
        {
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            copy.Position = 0;
            workbook = new XLWorkbook(copy);
        }
        catch (Exception)
        {
            errors.Add(new(null, null, _l["Grants:Plan:Excel:Error:NotXlsx"]));
            return (plan, 0, errors);
        }

        using (workbook)
        {
            var lines = ReadSheet(workbook, LineSheet, [_no, _line, _parent, _amount, _grant], GrantContractConsts.MaxBudgetLines, errors);
            var steps = ReadSheet(workbook, StepSheet, [_no, _step, _start, _end], GrantContractConsts.MaxWorkSteps, errors);
            var tasks = ReadSheet(workbook, TaskSheet, [_task, _taskStep, _due, _taskLine], GrantContractConsts.MaxTasks, errors);
            var count = lines.Count + steps.Count + tasks.Count;
            if (errors.Count > 0)
            {
                return (plan, count, errors);
            }
            if (count == 0)
            {
                errors.Add(new(null, null, _l["Import:Error:NoRows"]));
                return (plan, 0, errors);
            }

            var lineIndex = new Reference(this, lines, _line);
            var stepIndex = new Reference(this, steps, _step);
            plan.BudgetLines = lines.Select((row, i) => new GrantContractPlanBudgetLineDto
            {
                Key = Key(i),
                Name = Name(row, _line, ProjectBudgetConsts.MaxNameLength),
                ParentKey = lineIndex.Find(row, _parent),
                Amount = Amount(row, _amount) ?? 0,
                GrantAmount = Amount(row, _grant)
            }).ToList();
            CheckLines(lines, plan.BudgetLines);

            plan.WorkSteps = steps.Select((row, i) => new GrantContractPlanWorkStepDto
            {
                Key = Key(i),
                Name = Name(row, _step, ProjectWorkStepConsts.MaxNameLength),
                StartDate = Date(row, _start),
                EndDate = Date(row, _end)
            }).ToList();
            for (var i = 0; i < steps.Count; i++)
            {
                if (plan.WorkSteps[i].EndDate < plan.WorkSteps[i].StartDate)
                {
                    steps[i].Errors.Add(_l["Import:Error:DueBeforeStart", _end.Header, _start.Header]);
                }
            }

            plan.Tasks = tasks.Select((row, i) => new GrantContractPlanTaskDto
            {
                Key = Key(i),
                Title = Name(row, _task, GrantContractConsts.MaxTaskTitleLength),
                WorkStepKey = stepIndex.Find(row, _taskStep),
                DueDate = Date(row, _due),
                BudgetLineKey = lineIndex.Find(row, _taskLine)
            }).ToList();

            foreach (var (sheet, rows) in new[] { (LineSheet, lines), (StepSheet, steps), (TaskSheet, tasks) })
            {
                errors.AddRange(rows.SelectMany(r => r.Errors.Select(e => new GrantPlanWorkbookError(sheet, r.Number, e))));
            }

            return (plan, count, errors);
        }
    }

    private List<ImportRow> ReadSheet(XLWorkbook workbook, string name, ImportColumn[] columns, int max, List<GrantPlanWorkbookError> errors)
    {
        if (!workbook.TryGetWorksheet(name, out var ws))
        {
            errors.Add(new(null, null, _l["Grants:Plan:Excel:Error:SheetMissing", name]));
            return [];
        }

        // Kitabı çağıran kapatır: tablo burada kapatılırsa öteki sayfalar okunamaz.
        var sheet = ExcelImport.Read(ImportTable.Of(ws), columns, _l);
        errors.AddRange(sheet.Errors.Select(e => new GrantPlanWorkbookError(name, null, e)));
        if (sheet.Rows.Count > max)
        {
            errors.Add(new(name, null, _l["Import:Error:TooManyRows", max]));
        }

        return sheet.Rows;
    }

    private static string Key(int index) => "x" + (index + 1);

    private string Name(ImportRow row, ImportColumn column, int max)
    {
        var text = row.Text(column.Header);
        if (text.Length == 0) row.Errors.Add(_l["Import:Error:Required", column.Header]);
        else if (text.Length > max) row.Errors.Add(_l["Import:Error:TooLong", column.Header, max]);
        return text;
    }

    private decimal? Amount(ImportRow row, ImportColumn column)
    {
        if (row.Text(column.Header).Length == 0) return null;
        var value = ExcelImport.Decimal(row.Value(column.Header));
        if (value == null) row.Errors.Add(_l["Import:Error:Number", column.Header]);
        else if (value < 0) row.Errors.Add(_l["Import:Error:Negative", column.Header]);
        else if (value > MaxAmount) row.Errors.Add(_l["Import:Error:Range", column.Header, 0, MaxAmount.ToString("N2")]);
        return value == null ? null : Math.Round(value.Value, 2, MidpointRounding.AwayFromZero);
    }

    private DateTime? Date(ImportRow row, ImportColumn column)
    {
        if (row.Text(column.Header).Length == 0) return null;
        var date = ExcelImport.Date(row.Value(column.Header));
        if (date == null) row.Errors.Add(_l["Import:Error:Date", column.Header]);
        return date;
    }

    /// <summary>Plan kurallarının (pay tutarı aşmaz, ağaç derinliği) satır numarası gösterilebilen karşılığı.</summary>
    private void CheckLines(List<ImportRow> rows, List<GrantContractPlanBudgetLineDto> lines)
    {
        var byKey = lines.ToDictionary(l => l.Key);
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Errors.Count == 0 && lines[i].GrantAmount > lines[i].Amount)
            {
                rows[i].Errors.Add(_l["Grants:Plan:Excel:Error:GrantShare", _grant.Header, _amount.Header]);
            }

            var depth = 1;
            for (var key = lines[i].ParentKey; key != null && depth <= ProjectBudgetConsts.MaxLineDepth; key = byKey[key].ParentKey)
            {
                depth++;
            }
            if (depth > ProjectBudgetConsts.MaxLineDepth)
            {
                rows[i].Errors.Add(_l["Grants:Plan:Excel:Error:Depth", _parent.Header, ProjectBudgetConsts.MaxLineDepth]);
            }
        }
    }

    /// <summary>Bağ hücresini sayfanın satırına çevirir: önce No, sonra ad. Aynı No iki satırda olamaz.</summary>
    private sealed class Reference
    {
        private readonly GrantPlanWorkbook _owner;
        private readonly Dictionary<string, string> _byNo = [];
        private readonly ILookup<string, string> _byName;

        public Reference(GrantPlanWorkbook owner, List<ImportRow> rows, ImportColumn name)
        {
            _owner = owner;
            for (var i = 0; i < rows.Count; i++)
            {
                var no = rows[i].Text(owner._no.Header);
                if (no.Length > 0 && !_byNo.TryAdd(ExcelImport.Normalize(no), Key(i)))
                {
                    rows[i].Errors.Add(owner._l["Import:Error:Duplicate", owner._no.Header, no]);
                }
            }

            _byName = rows.Select((r, i) => (Name: ExcelImport.Normalize(r.Text(name.Header)), Key: Key(i))).ToLookup(x => x.Name, x => x.Key);
        }

        public string? Find(ImportRow row, ImportColumn column)
        {
            var text = row.Text(column.Header);
            if (text.Length == 0) return null;

            var wanted = ExcelImport.Normalize(text);
            if (_byNo.TryGetValue(wanted, out var key)) return key;

            var found = _byName[wanted].ToList();
            if (found.Count == 1) return found[0];
            row.Errors.Add(_owner._l[found.Count == 0 ? "Import:Error:NotFound" : "Grants:Plan:Excel:Error:Ambiguous", column.Header, text]);
            return null;
        }
    }
}
