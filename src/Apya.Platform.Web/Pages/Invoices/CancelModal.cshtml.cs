using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Apya.Platform.Invoices;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Web.Pages.Invoices;

[Authorize(PlatformPermissions.Invoices.Delete)]
public class CancelModalModel : AbpPageModel
{
    private readonly IInvoiceAppService _invoiceAppService;

    [HiddenInput]
    [BindProperty(SupportsGet = true)]
    public Guid InvoiceId { get; set; }

    [BindProperty]
    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    public string InvoiceNumber { get; set; } = string.Empty;

    public CancelModalModel(IInvoiceAppService invoiceAppService)
    {
        _invoiceAppService = invoiceAppService;
    }

    public virtual async Task<IActionResult> OnGetAsync()
    {
        InvoiceNumber = (await _invoiceAppService.GetAsync(InvoiceId)).InvoiceNumber;
        return Page();
    }

    public virtual async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();
        await _invoiceAppService.CancelAsync(InvoiceId, new CancelInvoiceDto { Reason = Reason });
        return NoContent();
    }
}
