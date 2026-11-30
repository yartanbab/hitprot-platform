using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using ClosedXML.Excel;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace Apya.Platform.Import;

/// <summary>
/// Kurumsal Veriler'in tüm parametreli Excel'i (Faz 5b, kararlar 2026-11-30): yalnız sistem yöneticisi; kurum başına bir
/// satır, kayıt listeleri kendi sayfalarında. Çıktı aynen yüklenince hiçbir şey değişmez; değişen hücre ve liste satırı
/// kurumun KENDİ bağlamında Kurumsal Veriler'in kurallarıyla yazılır; hatalı dosya hiçbir şey yazmaz.
/// </summary>
public class FirmDataFullImport_Tests : FullImportTestBase
{
    protected override string Url => "/Grants/FirmDataImportModal";

    private static readonly Guid Cofinancing = FirmParameterCatalog.CofinancingCapacityId;
    private static readonly Guid Partnerships = FirmParameterCatalog.IdOf(38);
    private const string CofinancingHeader = "Eş finansman kapasitesi (TL)";

    /// <summary>Ortaklıklar sayfasının adı: tanımın adı, Excel'in 31 karakter sınırına kırpılmış.</summary>
    private static string ListSheet
    {
        get
        {
            var name = FirmParameterCatalog.Build().Single(d => d.Id == Partnerships).Name;
            return name.Length > 31 ? name[..31].TrimEnd() : name;
        }
    }

    private async Task<Guid> SeedFirmAsync()
    {
        var tenantId = await SeedTenantAsync();
        await InTenantAsync(tenantId, async () =>
        {
            var manager = GetRequiredService<FirmParameterManager>();
            await manager.SetValueAsync(Cofinancing, new FirmParameterInput(Number: 250000m), FirmParameterOrigin.UserEntry);
            await manager.SetValueAsync(Partnerships, new FirmParameterInput(Records: new[]
            {
                new FirmParameterRecordInput(new Dictionary<string, string?>
                {
                    ["organization"] = "Ankara Üniversitesi", ["scope"] = "Yurt içi", ["start_year"] = "2021", ["has_agreement"] = "true"
                })
            }), FirmParameterOrigin.UserEntry);
        });
        return tenantId;
    }

    private static byte[] EditBook(byte[] file, Action<XLWorkbook> edit)
    {
        using var wb = new XLWorkbook(new MemoryStream(file));
        edit(wb);
        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        return stream.ToArray();
    }

    private async Task<List<FirmParameterValue>> ValuesAsync(Guid tenantId)
    {
        List<FirmParameterValue> values = [];
        await InTenantAsync(tenantId, async () =>
            values = await GetRequiredService<IRepository<FirmParameterValue, Guid>>().GetListAsync(includeDetails: true));
        return values;
    }

    [Fact]
    public async Task Cikti_kurumu_ve_listesini_tasir_aynen_yuklenince_hicbir_sey_degismez()
    {
        var tenantId = await SeedFirmAsync();

        var file = await ExportAsync();

        using (var wb = new XLWorkbook(new MemoryStream(file)))
        {
            var ws = wb.Worksheet(1);
            ws.Cell(RowOf(ws, tenantId), ColumnOf(ws, CofinancingHeader)).GetValue<decimal>().ShouldBe(250000m);
            wb.TryGetWorksheet(ListSheet, out var list).ShouldBeTrue("kayıt listesi kendi sayfasında");
            list.CellsUsed().ShouldContain(c => c.GetString() == "Ankara Üniversitesi");
            list.CellsUsed().ShouldContain(c => c.GetString() == "Evet", "evet/hayır okunur yazılır");
            wb.Worksheets.ShouldContain(s => s.Name == "Alan rehberi");
        }
        ShouldBeDone(await PostAsync("Import", file), "Yeni: 0 · Güncellenen: 0");
    }

    [Fact]
    public async Task Degisen_hucre_ve_liste_satiri_yazilir_degismeyen_satir_kokenini_korur()
    {
        var tenantId = await SeedFirmAsync();
        var seeded = (await ValuesAsync(tenantId)).Single(v => v.DefinitionId == Partnerships).GetRecords().Single().Id;
        var file = EditBook(await ExportAsync(), wb =>
        {
            var ws = wb.Worksheet(1);
            ws.Cell(RowOf(ws, tenantId), ColumnOf(ws, CofinancingHeader)).Value = 300000;
            var list = wb.Worksheet(ListSheet);
            var next = NextRow(list);
            list.Cell(next, ColumnOf(list, "Kiracı")).Value = TenantName;
            list.Cell(next, ColumnOf(list, "Kurum")).Value = "ODTÜ";
            list.Cell(next, ColumnOf(list, "Nereden")).Value = "Yurt içi";
        });

        ShouldBeDone(await PostAsync("Import", file), "Güncellenen: 1");

        var values = await ValuesAsync(tenantId);
        values.Single(v => v.DefinitionId == Cofinancing).ValueNumber.ShouldBe(300000m);
        var records = values.Single(v => v.DefinitionId == Partnerships).GetRecords();
        records.Count.ShouldBe(2);
        records[0].Id.ShouldBe(seeded, "değişmeyen satır yerinde kalır, kökenini korur");
        records[1].Id.ShouldNotBe(seeded);
    }

    [Fact]
    public async Task Bosaltilan_hucre_bilinmiyordur_liste_sayfasindaki_satiri_silinen_kurumun_listesi_bosalir()
    {
        var tenantId = await SeedFirmAsync();
        var file = EditBook(await ExportAsync(), wb =>
        {
            var ws = wb.Worksheet(1);
            ws.Cell(RowOf(ws, tenantId), ColumnOf(ws, CofinancingHeader)).Clear();
            var list = wb.Worksheet(ListSheet);
            list.Row(list.CellsUsed().First(c => c.GetString() == "Ankara Üniversitesi").Address.RowNumber).Delete();
        });

        ShouldBeDone(await PostAsync("Import", file), "Güncellenen: 1");

        var values = await ValuesAsync(tenantId);
        values.ShouldNotContain(v => v.DefinitionId == Cofinancing, "boş hücre sıfır değil, bilinmiyor");
        values.ShouldNotContain(v => v.DefinitionId == Partnerships);
    }

    [Fact]
    public async Task Hatali_hucre_ve_bilinmeyen_kiracili_liste_satiri_dosyayi_durdurur()
    {
        var tenantId = await SeedFirmAsync();
        var file = EditBook(await ExportAsync(), wb =>
        {
            var ws = wb.Worksheet(1);
            ws.Cell(RowOf(ws, tenantId), ColumnOf(ws, CofinancingHeader)).Value = "on bin";
            var list = wb.Worksheet(ListSheet);
            var next = NextRow(list);
            list.Cell(next, ColumnOf(list, "Kiracı")).Value = "olmayan-kurum-" + Code;
            list.Cell(next, ColumnOf(list, "Kurum")).Value = "X Vakfı";
            list.Cell(next, ColumnOf(list, "Nereden")).Value = "Yurt içi";
        });

        var result = await PostAsync("Import", file);

        result.GetProperty("done").GetBoolean().ShouldBeFalse();
        Describe(result).ShouldContain("olmayan-kurum-" + Code);
        (await ValuesAsync(tenantId)).Single(v => v.DefinitionId == Cofinancing).ValueNumber.ShouldBe(250000m, "hatalı dosya hiçbir şey yazmaz");
    }

    [Fact]
    public async Task Liste_sayfasi_dosyadan_silinirse_listeler_aynen_kalir()
    {
        var tenantId = await SeedFirmAsync();
        var file = EditBook(await ExportAsync(), wb =>
        {
            wb.Worksheet(ListSheet).Delete();
            var ws = wb.Worksheet(1);
            ws.Cell(RowOf(ws, tenantId), ColumnOf(ws, CofinancingHeader)).Value = 275000;
        });

        ShouldBeDone(await PostAsync("Import", file), "Güncellenen: 1");

        var values = await ValuesAsync(tenantId);
        values.Single(v => v.DefinitionId == Partnerships).GetRecords().ShouldHaveSingleItem();
        values.Single(v => v.DefinitionId == Cofinancing).ValueNumber.ShouldBe(275000m);
    }
}
