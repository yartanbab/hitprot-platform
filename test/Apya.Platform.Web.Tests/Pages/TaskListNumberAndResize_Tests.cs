using System.IO;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// Görev listeleri (/Tasks ve Proje Detayı) Jira gibi görev kodunu (GRV-17) ayrı bir "No"
/// kolonunda gösterir ve kolon genişlikleri başlık kenarından sürüklenerek ayarlanır.
/// Tablo `table-layout:fixed` + yüzde genişlikli olduğu için yüzdeler %100'e tamamlanmalı;
/// aksi hâlde boşluk seçim kutusu kolonuna gider (12-06 ölçümü).
/// </summary>
public class TaskListNumberAndResize_Tests
{
    private static string Read(params string[] parts)
        => File.ReadAllText(Path.Combine(WebSourceFiles.RepoRoot(), Path.Combine(parts)));

    public static TheoryData<string, string, string> Pages => new()
    {
        { "Tasks/index.js", "apya.tasks.columnWidths", "colResize.attach(dataTable);" },
        { "Projects/ProjectDetails.js", "apya.project.columnWidths", "if (dataTable) { colResize.attach(dataTable); }" },
    };

    [Theory]
    [MemberData(nameof(Pages))]
    public void Liste_No_kolonu_gosterir_ve_genislik_ayari_baglidir(string page, string storageKey, string attach)
    {
        var js = Read("src", "Apya.Platform.Web", "Pages", page);

        js.ShouldContain("name: 'no',");
        js.ShouldContain("data: 'number',"); // sorting=number → TaskItem.Number
        js.ShouldContain("apyaTask.esc(row.code)");
        js.ShouldContain("storageKey: '" + storageKey + "'");
        js.ShouldContain("console_.applyColumnVisibility(dataTable, prefs, colResize.widths());");
        js.ShouldContain(attach);
    }

    [Theory]
    [InlineData("Tasks/index.js")]
    [InlineData("Projects/ProjectDetails.js")]
    public void Yuzde_genislikler_yuzde_yuze_tamamlanir(string page)
    {
        var js = Read("src", "Apya.Platform.Web", "Pages", page).Replace("\r\n", "\n");
        var start = js.IndexOf("function buildColumns()");
        var body = js.Substring(start, js.IndexOf("\n    }\n", start) - start);

        var total = 0;
        foreach (Match m in Regex.Matches(body, @"width: '(\d+)%'"))
        {
            total += int.Parse(m.Groups[1].Value);
        }

        total.ShouldBe(100);
    }

    [Fact]
    public void Konsol_genislik_tutamacini_ve_mobil_gizlemeyi_tanimlar()
    {
        var console = Read("src", "Apya.Platform.Web", "wwwroot", "js", "apya-task-console.js");
        console.ShouldContain("createColumnResize: createColumnResize,");
        console.ShouldContain("function applyColumnVisibility(dataTable, prefs, widths)");

        var css = Read("src", "Apya.Platform.Web", "wwwroot", "css", "apya-shell.css");
        css.ShouldContain(".apya-col-resizer {");
        css.ShouldContain(".apya-console-views td.apya-c-no,");
    }
}
