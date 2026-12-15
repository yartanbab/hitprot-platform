using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Localization;
using Apya.Platform.Web.Pages.Grants;
using ClosedXML.Excel;
using Microsoft.Extensions.Localization;
using Shouldly;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>Proje planının Excel şablonu: indir, doldur, taslağa al. Yalnız danışman hesabında çalışır.</summary>
public class GrantPlanExcel_Tests : PlatformWebTestBase
{
    private const string Lines = "Bütçe kalemleri", Steps = "İş adımları", Tasks = "Görevler";
    private static readonly DateTime Start = new(2027, 1, 4);

    private readonly IGrantContractAppService _contracts;
    private readonly ICurrentTenant _currentTenant;
    private readonly GrantPlanWorkbook _workbook;

    public GrantPlanExcel_Tests()
    {
        _contracts = GetRequiredService<IGrantContractAppService>();
        _currentTenant = GetRequiredService<ICurrentTenant>();
        _workbook = new GrantPlanWorkbook(GetRequiredService<IStringLocalizer<PlatformResource>>());
    }

    /// <summary>Aynı adlı iki kalem ve üst kalemi kendinden sonra gelen bir satır içerir.</summary>
    private static GrantContractPlanDto Plan() => new()
    {
        BudgetLines =
        [
            new() { Key = "b2", ParentKey = "b1", Name = "Yurt içi", Amount = 1_500.25m, GrantAmount = 1_000m },
            new() { Key = "b1", Name = "Seyahat", Amount = 0m },
            new() { Key = "b3", Name = "Eğitim", Amount = 20_000m, GrantAmount = 0m },
            new() { Key = "b4", ParentKey = "b3", Name = "Yurt içi", Amount = 300m }
        ],
        WorkSteps = [new() { Key = "s1", Name = "Hazırlık", StartDate = Start, EndDate = Start.AddMonths(3) }, new() { Key = "s2", Name = "2" }],
        Tasks =
        [
            new() { Key = "t1", Title = "=Bilet al", DueDate = Start.AddDays(9), WorkStepKey = "s1", BudgetLineKey = "b4" },
            new() { Key = "t2", Title = "Açılış", WorkStepKey = "s2", BudgetLineKey = "b3" },
            new() { Key = "t3", Title = "Bağsız görev" }
        ]
    };

    /// <summary>Anahtarlar dosyada taşınmaz: bağlar adla karşılaştırılır.</summary>
    private static string Describe(GrantContractPlanDto plan)
    {
        string? Line(string? key) => plan.BudgetLines.FirstOrDefault(l => l.Key == key) is { } l ? $"{Line(l.ParentKey)}/{l.Name}" : null;
        return string.Join("\n",
            plan.BudgetLines.Select(l => FormattableString.Invariant($"{Line(l.Key)} {l.Amount:0.00} {l.GrantAmount:0.00}")).Order(StringComparer.Ordinal)
                .Concat(plan.WorkSteps.Select(s => $"{s.Name} {s.StartDate:yyyyMMdd} {s.EndDate:yyyyMMdd}"))
                .Concat(plan.Tasks.Select(t =>
                    $"{t.Title} {t.DueDate:yyyyMMdd} [{plan.WorkSteps.FirstOrDefault(s => s.Key == t.WorkStepKey)?.Name}] [{Line(t.BudgetLineKey)}]")));
    }

    private static byte[] Edit(byte[] file, Action<XLWorkbook> change)
    {
        using var workbook = new XLWorkbook(new MemoryStream(file));
        change(workbook);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void Fill(XLWorkbook workbook, string sheet, int row, params object?[] cells)
    {
        for (var c = 0; c < cells.Length; c++)
        {
            workbook.Worksheet(sheet).Cell(row, c + 1).Value = XLCellValue.FromObject(cells[c]);
        }
    }

    private string[] ErrorsOf(Action<XLWorkbook> fill)
    {
        var (_, _, errors) = _workbook.Read(new MemoryStream(Edit(_workbook.Build(new GrantContractPlanDto()), fill)));
        return errors.Select(e => $"{e.Sheet}|{e.Row}|{e.Message}").ToArray();
    }

    [Fact]
    public void Dolu_sablon_geri_alininca_ayni_satirlar_gelir()
    {
        var (plan, rows, errors) = _workbook.Read(new MemoryStream(_workbook.Build(Plan())));

        errors.ShouldBeEmpty();
        rows.ShouldBe(9);
        Describe(plan).ShouldBe(Describe(Plan()));
    }

    /// <summary>Danışmanın elle doldurduğu dosya: No yazmadan, metin olarak tutar ve tarihle.</summary>
    [Fact]
    public void Bos_sablon_elle_doldurulur()
    {
        var file = Edit(_workbook.Build(new GrantContractPlanDto()), wb =>
        {
            Fill(wb, Lines, 2, null, "Personel", null, "1.500,50", null);
            Fill(wb, Lines, 4, null, "Araştırmacı", "personel", 2000, 500.005);
            Fill(wb, Steps, 2, null, "Uygulama", "04.01.2027", Start.AddMonths(1));
            Fill(wb, Tasks, 2, "Rapor", "Uygulama", "5.2.2027", "Araştırmacı");
        });
        var (plan, rows, errors) = _workbook.Read(new MemoryStream(file));

        errors.ShouldBeEmpty();
        rows.ShouldBe(4);
        plan.BudgetLines.Select(l => (l.Name, l.Amount, l.GrantAmount)).ShouldBe([("Personel", 1500.50m, null), ("Araştırmacı", 2000m, 500.01m)]);
        plan.BudgetLines[1].ParentKey.ShouldBe(plan.BudgetLines[0].Key);
        (plan.WorkSteps[0].StartDate, plan.WorkSteps[0].EndDate).ShouldBe((Start, Start.AddMonths(1)));
        plan.Tasks[0].DueDate.ShouldBe(new DateTime(2027, 2, 5));
        plan.Tasks[0].WorkStepKey.ShouldBe(plan.WorkSteps[0].Key);
        plan.Tasks[0].BudgetLineKey.ShouldBe(plan.BudgetLines[1].Key);
    }

    [Fact]
    public void Hatali_satirin_sayfasi_numarasi_ve_nedeni_doner()
    {
        var errors = ErrorsOf(wb =>
        {
            Fill(wb, Lines, 2, 1, "Seyahat", null, "çok", null);
            Fill(wb, Lines, 3, 1, "Seyahat", null, 100, 150);
            Fill(wb, Lines, 4, 3, null, "Olmayan", -5, null);
            Fill(wb, Lines, 6, 4, "Döngü", 4, 1, null);
            Fill(wb, Lines, 7, 5, new string('a', 129), "Seyahat", 1, null);
            Fill(wb, Steps, 2, null, "Hazırlık", "05.02.2027", "04.02.2027");
            Fill(wb, Tasks, 2, "Görev", "Yok", "32.01.2027", null);
        });

        errors.ShouldBe(
        [
            $"{Lines}|2|Toplam sayı olmalı.",
            $"{Lines}|3|No: \"1\" zaten kullanılıyor.",
            $"{Lines}|4|Bütçe kalemi boş olamaz.",
            $"{Lines}|4|Üst kalem: \"Olmayan\" bulunamadı.",
            $"{Lines}|4|Toplam negatif olamaz.",
            $"{Lines}|6|Üst kalem: kalem kendi altına bağlanamaz ve ağaç en fazla 4 düzey olabilir.",
            $"{Lines}|7|Bütçe kalemi en fazla 128 karakter olabilir.",
            $"{Lines}|7|Üst kalem: “Seyahat” adıyla birden fazla satır var. Adın yerine o satırın No değerini yazın.",
            $"{Steps}|2|Bitiş, Başlangıç tarihinden önce olamaz.",
            $"{Tasks}|2|İş adımı: \"Yok\" bulunamadı.",
            $"{Tasks}|2|Bitiş geçerli bir tarih değil (gg.aa.yyyy)."
        ]);

        ErrorsOf(wb => Fill(wb, Lines, 2, null, "Makine", null, 100, 150))
            .ShouldBe([$"{Lines}|2|Hibe payı, Toplam tutarından büyük olamaz."]);
    }

    [Fact]
    public void Bos_bozuk_ya_da_sayfasi_eksik_dosya_alinmaz()
    {
        ErrorsOf(_ => { }).ShouldBe(["||Dosyada içe aktarılacak satır yok."]);
        ErrorsOf(wb => wb.Worksheet(Tasks).Delete()).Single().ShouldContain("“Görevler” sayfası bulunamadı");
        ErrorsOf(wb => wb.Worksheet(Lines).Cell(1, 2).Value = "Ad").Single().ShouldStartWith($"{Lines}||\"Bütçe kalemi\" sütunu bulunamadı");
        _workbook.Read(new MemoryStream([1, 2, 3])).Errors.Single().Message.ShouldContain(".xlsx");
    }

    [Fact]
    public async Task Danisman_indirir_doldurur_taslaga_alir_projeye_bir_sey_yazilmaz()
    {
        var (tenantId, applicationId) = await GrantContractPlan_Tests.SetupAsync(Services);
        var saved = await _contracts.SaveAsync(new SaveGrantContractInput
        {
            ApplicationId = applicationId, ContractNo = "2026-417", Currency = "EUR", TotalBudget = 21_800.25m, CurrentStep = 2, Plan = Plan()
        });
        var url = $"/Grants/File?id={applicationId}&section=ProjePlani";
        var page = await GetResponseAsStringAsync(url);
        page.ShouldContain("id=\"GplExcelExport\"");
        page.ShouldContain("id=\"GplExcelPick\"");

        (await Client.GetAsync("/Grants/File?handler=PlanTemplate")).StatusCode.ShouldBe(HttpStatusCode.OK);
        var download = await Client.GetAsync($"/Grants/File?handler=PlanExcel&id={applicationId}");
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        var filled = await download.Content.ReadAsByteArrayAsync();

        // Hatalı dosya taslağa dokunmaz.
        var token = await GrantProgramFile_Tests.TokenAsync(Client);
        var bad = await ImportAsync(Client, applicationId, token, Edit(filled, wb => wb.Worksheet(Tasks).Cell(3, 1).Value = Blank.Value), saved.ConcurrencyStamp);
        bad.GetProperty("ok").GetBoolean().ShouldBeFalse();
        var error = bad.GetProperty("errors")[0];
        (error.GetProperty("sheet").GetString(), error.GetProperty("row").GetInt32()).ShouldBe((Tasks, 3));
        (await _contracts.GetAsync(applicationId)).ConcurrencyStamp.ShouldBe(saved.ConcurrencyStamp);

        var good = await ImportAsync(Client, applicationId, token, Edit(filled, wb => Fill(wb, Tasks, 5, "Kapanış")), saved.ConcurrencyStamp);
        good.GetProperty("ok").GetBoolean().ShouldBeTrue(good.ToString());
        good.GetProperty("contract").GetProperty("plan").GetProperty("tasks").GetArrayLength().ShouldBe(4);

        var dto = await _contracts.GetAsync(applicationId);
        (dto.ContractNo, dto.Currency, dto.TotalBudget, dto.CurrentStep).ShouldBe(("2026-417", "EUR", 21_800.25m, 2));
        dto.Plan.Tasks.Count.ShouldBe(4);
        dto.ProjectId.ShouldBeNull();

        // Eski damgayla gelen dosya, arada yazılanı ezmez.
        (await PostAsync(Client, applicationId, token, filled, saved.ConcurrencyStamp)).IsSuccessStatusCode.ShouldBeFalse();
        (await _contracts.GetAsync(applicationId)).Plan.Tasks.Count.ShouldBe(4);

        // Firma kendi taslağında da Excel'i kullanamaz: düğme yok, uçlar kapalı (2026-12-14 kararı).
        await WithTenantClientAsync(tenantId, async client =>
        {
            var html = await client.GetStringAsync(url);
            html.ShouldContain("id=\"GrantPlan\"");
            html.ShouldNotContain("GplExcel");
            (await client.GetAsync("/Grants/File?handler=PlanTemplate")).IsSuccessStatusCode.ShouldBeFalse();
            (await client.GetAsync($"/Grants/File?handler=PlanExcel&id={applicationId}")).IsSuccessStatusCode.ShouldBeFalse();
            (await PostAsync(client, applicationId, await GrantProgramFile_Tests.TokenAsync(client), filled, dto.ConcurrencyStamp))
                .IsSuccessStatusCode.ShouldBeFalse();
        });
        (await _contracts.GetAsync(applicationId)).ConcurrencyStamp.ShouldBe(dto.ConcurrencyStamp);
    }

    private static async Task<JsonElement> ImportAsync(HttpClient client, Guid applicationId, string token, byte[] file, string? stamp)
    {
        var response = await PostAsync(client, applicationId, token, file, stamp);
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        return JsonDocument.Parse(body).RootElement;
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, Guid applicationId, string token, byte[] file, string? stamp)
    {
        using var content = new MultipartFormDataContent
        {
            { new StringContent(token), "__RequestVerificationToken" },
            { new StringContent(stamp ?? string.Empty), "concurrencyStamp" },
            { new ByteArrayContent(file), "file", "plan.xlsx" }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/Grants/File?handler=ImportPlan&id={applicationId}") { Content = content };
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        return await client.SendAsync(request);
    }
}
