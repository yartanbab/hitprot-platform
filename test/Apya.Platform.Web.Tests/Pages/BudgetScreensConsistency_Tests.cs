using System;
using System.Net;
using System.Threading.Tasks;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Projects;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Xunit;

namespace Apya.Platform.Pages;

/// <summary>
/// SÖZLEŞME: bütçeyi gösteren ekranlar AYNI rakamı basar.
///
/// <para>Önceden proje detayındaki "Bütçe Durumu" modalı ile Finans → Genel sekmesi
/// iki ayrı servisten besleniyordu: modal <c>Project.TotalBudget</c>'ı okuyordu,
/// Finans çatısı ise kalem toplamını + revizyonu. Kalem tanımlı bir projede aynı
/// proje iki ekranda iki farklı bütçe gösteriyordu.</para>
///
/// <para>Bu test üç sayfayı da (modal, Finans çatısı, Raporlar) GERÇEKTEN çağırır ve
/// çıktılarını karşılaştırır — servis testi tek başına markup'ın hangi alanı
/// bastığını kanıtlamaz.</para>
/// </summary>
public class BudgetScreensConsistency_Tests : PlatformWebTestBase
{
    /// <summary>
    /// Proje bütçesi 1.000.000 ama kalem 500.000, revizyonla 400.000'e iner.
    /// Doğru cevap: sözleşme 500.000, onaylanan 400.000 — 1.000.000 DEĞİL.
    /// </summary>
    private async Task<Guid> CreateProjectWithRevisedLineAsync(string code)
    {
        var projectId = Guid.NewGuid();

        var uowManager = GetRequiredService<IUnitOfWorkManager>();
        using (var uow = uowManager.Begin(requiresNew: true))
        {
            var repository = GetRequiredService<IRepository<Project, Guid>>();
            await repository.InsertAsync(
                new Project(projectId, null, null, "Bütçe Tutarlılığı " + code, code,
                    "İki ekran senkron testi", 1_000_000m, 0m, "TRY"),
                autoSave: true);

            await uow.CompleteAsync();
        }

        var budgetAppService = GetRequiredService<IProjectBudgetAppService>();

        var line = await budgetAppService.CreateLineAsync(projectId, new CreateUpdateBudgetLineDto
        {
            Code = "1", Name = "Personel", PlannedAmount = 500_000m,
        });

        await budgetAppService.ApplyRevisionAsync(projectId, new ApplyBudgetRevisionDto
        {
            Reason = "Kesinti sonrası",
            EffectiveDate = new DateTime(2026, 8, 15),
            Changes = { [line.Id] = 400_000m },
        });

        return projectId;
    }

    [Fact]
    public async Task Butce_ekranlari_ayni_tutarlari_basar()
    {
        var projectId = await CreateProjectWithRevisedLineAsync("BSC-1");

        // Razor ASCII dışı her karakteri kaçırır (₺ → &#x20BA;); çözmeden aranmaz.
        var modal = WebUtility.HtmlDecode(
            await GetResponseAsStringAsync($"/Projects/BudgetSummaryModal?projectId={projectId}"));
        var hub = WebUtility.HtmlDecode(
            await GetResponseAsStringAsync($"/Finance?projectId={projectId}&tab=genel"));

        foreach (var html in new[] { modal, hub })
        {
            html.ShouldContain("Sözleşme bütçesi");
            html.ShouldContain("Onaylanan bütçe");
            html.ShouldContain("₺500.000");   // sözleşme tutarı, revizyondan etkilenmez
            html.ShouldContain("₺400.000");   // yürürlükteki tutar
            html.ShouldContain("Rev.1");

            // Eski hesabın rakamı: modal bunu basıyordu, hub basmıyordu.
            html.ShouldNotContain("₺1.000.000");
        }
    }

    /// <summary>
    /// Bütçesi olan projeden bütçe · finans · belge ekranlarına giden bağlantılar
    /// üç giriş noktasında da basılır ve AYNI adreslere gider. Adresler iki yerde
    /// yazılıyor (Razor partial + Index.js) — bu test ikisinin ayrışmasını yakalar.
    /// </summary>
    [Fact]
    public async Task Projeden_butce_finans_ve_belge_ekranlarina_gidilebilir()
    {
        var projectId = await CreateProjectWithRevisedLineAsync("BSC-2");

        var detail = WebUtility.HtmlDecode(
            await GetResponseAsStringAsync($"/Projects/ProjectDetails/{projectId}"));

        // Şeritteki Bütçe çubuğu artık menü açıyor (eskiden doğrudan modal).
        detail.ShouldContain("id=\"btn-budget-summary\"");
        detail.ShouldContain("data-bs-toggle=\"dropdown\"");

        // Üçlü: bütçe kalemleri · finans çatısı · belgeler. Şerit menüsü ve ⋯
        // menüsü aynı partial'ı bastığı için her adres en az iki kez geçer.
        detail.ShouldContain($"/Finance?projectId={projectId}&tab=kalemler");
        detail.ShouldContain($"/Finance?projectId={projectId}&tab=genel");
        detail.ShouldContain($"/Documents/Scope?projectId={projectId}");
        detail.ShouldContain("Bütçe durumu");

        // Bütçe raporu Excel/PDF artık Finans Merkezi'nden iner (eski /Reports/ProjectBudget kaldırıldı).
        detail.ShouldContain($"/Finance?projectId={projectId}&handler=BudgetExcel");
        detail.ShouldContain($"/Finance?projectId={projectId}&handler=BudgetPdf");

        // Proje listesi: menü kabuğu sayfa KÖKÜNDE durur (kart overflow:hidden
        // taşıdığı için içeride kırpılırdı); adresleri Index.js yazar.
        var list = WebUtility.HtmlDecode(await GetResponseAsStringAsync("/Projects"));

        list.ShouldContain("id=\"ProjectMoneyMenu\"");
        list.ShouldContain("data-link=\"budget\"");
        list.ShouldContain("data-link=\"finance\"");
        list.ShouldContain("data-link=\"documents\"");
    }

    /// <summary>Faz 6a · Bütçe raporu Excel/PDF olarak Finans Merkezi'nden iner; proje seçilmeden istenemez.</summary>
    [Fact]
    public async Task Butce_raporu_Finans_Merkezinden_iner()
    {
        var projectId = await CreateProjectWithRevisedLineAsync("BSC-3");

        var excel = await GetResponseAsync($"/Finance?projectId={projectId}&handler=BudgetExcel");
        excel.Content.Headers.ContentType!.MediaType.ShouldBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        (await excel.Content.ReadAsByteArrayAsync()).Length.ShouldBeGreaterThan(0);

        var pdf = await GetResponseAsync($"/Finance?projectId={projectId}&handler=BudgetPdf");
        pdf.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");

        // Proje seçilmeden dosya inmez.
        var none = await Client.GetAsync("/Finance?handler=BudgetExcel");
        none.StatusCode.ShouldNotBe(HttpStatusCode.OK);
        none.Content.Headers.ContentType?.MediaType.ShouldNotBe("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        // Önceden gönderilmiş bildirimler eski adresi taşır: Finans Merkezi'ne yönlenir, 404 vermez.
        var old = await Client.GetAsync($"/Reports/ProjectBudget?ProjectId={projectId}");
        old.StatusCode.ShouldBe(HttpStatusCode.MovedPermanently);
        old.Headers.Location!.OriginalString.ShouldBe($"/Finance?projectId={projectId}&tab=kalemler");
    }
}
