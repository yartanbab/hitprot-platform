using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Apya.Platform.Web.Pages.Reports;

/// <summary>
/// "Proje Bütçe Raporu" ekranı KALDIRILDI (Faz 6a) — rapor Finans Merkezi'nin bütçe kalemleri
/// sekmesinde, Excel/PDF çıktısı da oradan (handler=BudgetExcel|BudgetPdf) iner. Geriye yalnız bu
/// yönlendirme kaldı: önceden gönderilmiş bildirimler ve yer imleri bu adresi taşıyor, 404 görmesin.
/// İzin kapısı hedef sayfada (aynı gerekçe /Reports yönlendirmesinde yazılı).
/// </summary>
[Authorize]
public class ProjectBudgetModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid? ProjectId { get; set; }

    public IActionResult OnGet() => RedirectToPagePermanent("/Finance/Index", new { projectId = ProjectId, tab = Finance.FinanceContext.TabBudgetLines });
}
