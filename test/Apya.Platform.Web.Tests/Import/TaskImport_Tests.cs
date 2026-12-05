using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using ClosedXML.Excel;
using HtmlAgilityPack;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;
using TaskStatus = Apya.Platform.Tasks.TaskStatus;

namespace Apya.Platform.Import;

/// <summary>
/// Görevleri Excel'den içe aktarma: ortak gövde (ExcelImportPageModel) görev penceresinin
/// servisine bağlanır. Proje adla/kodla, durum ve öncelik metinle, atanan kişi kullanıcı adıyla eşleşir.
/// </summary>
public class TaskImport_Tests : PlatformWebTestBase
{
    private const string Url = "/Tasks/ImportModal";

    // Şablonun sütun sırası: Başlık, Proje, Başlangıç, Son tarih, Durum, Öncelik, Atanan, Etiketler, Açıklama
    private const int TitleCol = 1, ProjectCol = 2, StartCol = 3, DueCol = 4, StatusCol = 5, PriorityCol = 6,
        AssigneeCol = 7, TagsCol = 8;

    private readonly string _code = Guid.NewGuid().ToString("N")[..6];

    private async Task<Project> SeedProjectAsync()
    {
        var project = new Project(Guid.NewGuid(), null, null, "İçe aktarma projesi " + _code, "IMP-" + _code, "");
        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(project, autoSave: true);
        await uow.CompleteAsync();
        return project;
    }

    private async Task<byte[]> FilledTemplateAsync(params string?[][] rows)
    {
        var response = await GetResponseAsync(Url + "?handler=Template");
        using var wb = new XLWorkbook(new MemoryStream(await response.Content.ReadAsByteArrayAsync()));
        var ws = wb.Worksheet(1);
        ws.Cell(1, TitleCol).GetString().ShouldEndWith(" *");
        for (var i = 0; i < rows.Length; i++)
        {
            for (var c = 0; c < rows[i].Length; c++)
            {
                if (rows[i][c] != null) ws.Cell(i + 2, c + 1).Value = rows[i][c]!;
            }
        }

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    private async Task<JsonElement> PostAsync(string handler, byte[] file, string query = "", string? fixes = null)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(await GetResponseAsStringAsync(Url + query));
        var token = doc.DocumentNode.SelectSingleNode("//input[@name='__RequestVerificationToken']");
        token.ShouldNotBeNull("pencerede antiforgery jetonu yok");

        using var content = new MultipartFormDataContent();
        var part = new ByteArrayContent(file);
        part.Headers.ContentType = new MediaTypeHeaderValue("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        content.Add(part, "file", "gorevler.xlsx");
        content.Add(new StringContent(token.GetAttributeValue("value", "")), "__RequestVerificationToken");
        if (fixes != null) content.Add(new StringContent(fixes), "fixes");

        using var request = new HttpRequestMessage(HttpMethod.Post, Url + (query.Length > 0 ? query + "&" : "?") + "handler=" + handler) { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var response = await Client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.ShouldBeTrue(body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    [Fact]
    public async Task Gecerli_satirlar_proje_durum_oncelik_atanan_ve_etiketle_kaydedilir()
    {
        var project = await SeedProjectAsync();
        var user = (await GetRequiredService<ITaskAppService>().GetUsersLookupAsync()).Items.First();

        var file = await FilledTemplateAsync(
            ["Görev " + _code + " 1", project.Code, "10.11.2026", "20.11.2026", "InProgress", "High", user.UserName, "aktarım, " + _code],
            ["Görev " + _code + " 2", project.Name, null, null, null, null, null, null]);

        var import = await PostAsync("Import", file);
        import.GetProperty("done").GetBoolean().ShouldBeTrue(import.GetProperty("message").GetString());

        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var prefix = "Görev " + _code;
        var saved = (await GetRequiredService<IRepository<TaskItem, Guid>>().GetListAsync(t => t.Title.StartsWith(prefix)))
            .OrderBy(t => t.Title).ToList();
        saved.Count.ShouldBe(2);
        saved.ShouldAllBe(t => t.ProjectId == project.Id);
        saved[0].Status.ShouldBe(TaskStatus.InProgress);
        saved[0].Priority.ShouldBe(TaskPriority.High);
        saved[0].AssigneeId.ShouldBe(user.Id);
        saved[0].DueDate.ShouldBe(new DateTime(2026, 11, 20));
        saved[1].Status.ShouldBe(TaskStatus.Todo);
        saved[1].Priority.ShouldBe(TaskPriority.Medium);
        saved[1].DueDate.ShouldBeNull();
    }

    [Fact]
    public async Task Onizleme_bilinmeyen_kisiyi_ve_baslangictan_onceki_son_tarihi_satirda_gosterir()
    {
        var file = await FilledTemplateAsync(
            ["Görev " + _code + " a", null, "10.11.2026", "01.11.2026", null, null, null, null],
            ["Görev " + _code + " b", null, null, null, null, null, "olmayan-kisi-" + _code, null]);

        var preview = await PostAsync("Preview", file);
        preview.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var rows = preview.GetProperty("rows");
        rows[0].GetProperty("errors").GetArrayLength().ShouldBe(1);
        rows[1].GetProperty("errors").GetArrayLength().ShouldBe(1);

        (await PostAsync("Import", file)).GetProperty("done").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Bulunamayan_proje_icin_oneri_gelir_ve_secilen_oneri_butun_satirlara_uygulanir()
    {
        // Uzun tire (–) ile kayıtlı proje, dosyada kısa tireyle (-) yazılmış: birebir eşleşmez.
        var project = new Project(Guid.NewGuid(), null, null, "Öneri – projesi " + _code, "SUG-" + _code, "");
        using (var seed = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(project, autoSave: true);
            await seed.CompleteAsync();
        }

        var typed = "Öneri - projesi " + _code;
        var file = await FilledTemplateAsync(
            ["Görev " + _code + " o1", typed, null, null, null, null, null, null],
            ["Görev " + _code + " o2", typed, null, null, null, null, null, null]);

        var preview = await PostAsync("Preview", file);
        preview.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var suggestion = preview.GetProperty("rows")[0].GetProperty("suggestions")[0];
        suggestion.GetProperty("value").GetString().ShouldBe(typed);
        suggestion.GetProperty("candidates")[0].GetString().ShouldBe(project.Name);

        var fixes = JsonSerializer.Serialize(new[]
        {
            new { header = suggestion.GetProperty("header").GetString(), from = typed, to = project.Name }
        });
        (await PostAsync("Preview", file, fixes: fixes)).GetProperty("ok").GetBoolean().ShouldBeTrue();

        var import = await PostAsync("Import", file, fixes: fixes);
        import.GetProperty("done").GetBoolean().ShouldBeTrue(import.GetProperty("message").GetString());

        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var prefix = "Görev " + _code + " o";
        var saved = await GetRequiredService<IRepository<TaskItem, Guid>>().GetListAsync(t => t.Title.StartsWith(prefix));
        saved.Count.ShouldBe(2);
        saved.ShouldAllBe(t => t.ProjectId == project.Id);
    }

    [Fact]
    public async Task Proje_sayfasindan_acilinca_proje_hucresi_bos_satir_o_projeye_eklenir()
    {
        var project = await SeedProjectAsync();
        var other = new Project(Guid.NewGuid(), null, null, "Diğer proje " + _code, "OTH-" + _code, "");
        using (var seed = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(other, autoSave: true);
            await seed.CompleteAsync();
        }

        var query = "?projectId=" + project.Id;
        var modal = HtmlEntity.DeEntitize(await GetResponseAsStringAsync(Url + query));
        modal.ShouldContain("Proje sütunu boş satırlar bu projeye eklenir.");

        var file = await FilledTemplateAsync(
            ["Görev " + _code + " bos", null, null, null, null, null, null, null],
            ["Görev " + _code + " dolu", other.Code, null, null, null, null, null, null]);

        var import = await PostAsync("Import", file, query);
        import.GetProperty("done").GetBoolean().ShouldBeTrue(import.GetProperty("message").GetString());

        using var uow = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        var repo = GetRequiredService<IRepository<TaskItem, Guid>>();
        (await repo.SingleAsync(t => t.Title == "Görev " + _code + " bos")).ProjectId.ShouldBe(project.Id);
        (await repo.SingleAsync(t => t.Title == "Görev " + _code + " dolu")).ProjectId.ShouldBe(other.Id);
    }

    [Fact]
    public async Task Host_kurum_projesinden_acinca_proje_hucresi_bos_satir_acik_nedenle_reddedilir()
    {
        // Test istemcisi host bağlamında: kurumun projesi yazma filtresinde görünmez, oluşturma "bulunamadı" ile düşerdi.
        var tenantProject = new Project(Guid.NewGuid(), Guid.NewGuid(), null, "Kurum projesi " + _code, "TNT-" + _code, "");
        using (var seed = GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true))
        {
            await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(tenantProject, autoSave: true);
            await seed.CompleteAsync();
        }

        var file = await FilledTemplateAsync(["Görev " + _code + " kurum", null, null, null, null, null, null, null]);
        var query = "?projectId=" + tenantProject.Id;

        var preview = await PostAsync("Preview", file, query);
        preview.GetProperty("ok").GetBoolean().ShouldBeFalse();
        preview.GetProperty("rows")[0].GetProperty("errors")[0].GetString()
            .ShouldBe("Bu projeye bu hesaptan görev eklenemez. Kurumun projesine görev eklemek için o kurumun hesabıyla giriş yapın.");

        (await PostAsync("Import", file, query)).GetProperty("done").GetBoolean().ShouldBeFalse();
    }
}
