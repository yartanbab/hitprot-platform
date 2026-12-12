using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using Apya.Platform.Expenses;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;

namespace Apya.Platform.Web.Pages.Expenses;

/// <summary>APYA-135: Expense modal'larının ortak dropdown doldurma yardımcısı.</summary>
public static class ExpenseLookups
{
    /// <remarks>
    /// Cari ve kasa listesi çekilmez: form ikisini de sormuyor, eski kaydın değeri gizli alanla taşınır.
    /// </remarks>
    public static async Task<(List<SelectListItem> projects, List<SelectListItem> categories, string projectDatesJson)>
        LoadAsync(IProjectAppService projectSvc)
    {
        var projectItems = (await projectSvc.GetListAsync(new PagedAndSortedResultRequestDto { MaxResultCount = 1000 })).Items;
        var projects = projectItems.Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
        var projectDatesJson = FinanceLookupShared.BuildProjectDatesJson(projectItems);

        var categories = new List<SelectListItem>
        {
            new("Genel / Diğer", ((int)ExpenseCategory.Other).ToString()),
            new("Ofis / Kira", ((int)ExpenseCategory.Office).ToString()),
            new("Seyahat / Ulaşım", ((int)ExpenseCategory.Travel).ToString()),
            new("Personel / Maaş", ((int)ExpenseCategory.Personnel).ToString()),
            new("Malzeme / Sarf", ((int)ExpenseCategory.Material).ToString()),
            new("Hizmet / Danışmanlık", ((int)ExpenseCategory.Service).ToString()),
            new("Vergi / Harç", ((int)ExpenseCategory.Tax).ToString())
        };

        return (projects, categories, projectDatesJson);
    }

}
