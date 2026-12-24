using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Tasks;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;

namespace Apya.Platform.Web.Pages;

/// <summary>
/// Gelir/Gider modallarının ortak yardımcısı: proje → {başlangıç, bitiş} tarih aralığı
/// JSON'u üretir. Client (apya-finance-modal.js) bu sözlükle tarih girişini projenin
/// aralığına sınırlar. Tarihler 'yyyy-MM-dd' (ISO) — date input min/max ile birebir.
/// </summary>
public static class FinanceLookupShared
{
    public static string BuildProjectDatesJson(IEnumerable<ProjectDto> projects)
    {
        var map = projects.ToDictionary(
            p => p.Id.ToString(),
            p => new ProjectDateRange
            {
                s = p.StartDate?.ToString("yyyy-MM-dd"),
                e = p.EndDate?.ToString("yyyy-MM-dd"),
                c = p.Currency
            });
        return JsonSerializer.Serialize(map);
    }


    /// <summary>
    /// Görev panelinden açılan kayıt modalı için görevin projesini çözer.
    /// Görevi görme yetkisi yoksa null döner — modal projesiz açılır, akış
    /// bozulmaz (kullanıcı projeyi elle seçer).
    /// </summary>
    public static async Task<Guid?> ResolveTaskProjectAsync(ITaskAppService taskSvc, Guid taskId)
        => (await ResolveTaskLinkAsync(taskSvc, taskId)).ProjectId;

    /// <summary>
    /// Görevin projesi ve "Bütçe bağı"ndaki kalemi. Fatura/gider penceresi kalemi bununla
    /// ÖNDEN seçer (kullanıcı değiştirebilir) — aynı soruyu ikinci kez sormamak için.
    /// </summary>
    public static async Task<(Guid? ProjectId, Guid? BudgetLineId)> ResolveTaskLinkAsync(ITaskAppService taskSvc, Guid taskId)
    {
        try
        {
            var task = await taskSvc.GetAsync(taskId);
            return (task.ProjectId, task.BudgetLineId);
        }
        catch (AbpAuthorizationException)
        {
            return (null, null);
        }
        catch (EntityNotFoundException)
        {
            return (null, null);
        }
    }

    /// <summary>
    /// Gelir/gider formlarının para birimi seçeneği. Liste, Kurlar sayfasındaki
    /// (<c>ExchangeRates/CreateModal</c>) seçeneklerle AYNI tutulur — bir kayıt
    /// ancak kuru girilebilen bir para biriminde açılabilmeli.
    /// </summary>
    public static List<SelectListItem> Currencies() => new()
    {
        new("TRY (₺)", "TRY"),
        new("EUR (€)", "EUR"),
        new("USD ($)", "USD"),
        new("GBP (£)", "GBP")
    };

    // JSON anahtarları kasıtlı kısa (s/e) — client 'i.s' / 'i.e' okur.
    private sealed class ProjectDateRange
    {
        public string? s { get; set; }
        public string? e { get; set; }

        /// <summary>Projenin para birimi; gider penceresi bunu varsayılan yapar (apya-finance-modal.js).</summary>
        public string? c { get; set; }
    }
}
