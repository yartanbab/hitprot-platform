using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Apya.Platform.Documents;
using Apya.Platform.Invoices;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Web.Services;

namespace Apya.Platform.Web.Pages.Invoices;

[Authorize]
public class PaymentModalModel : AbpPageModel
{
    private readonly IInvoiceAppService _invoiceAppService;
    private readonly IFinanceDocumentAppService _financeDocuments;
    private readonly FinanceDocumentUploads _uploads;

    [HiddenInput]
    [BindProperty(SupportsGet = true)]
    public Guid InvoiceId { get; set; }

    [BindProperty]
    public decimal Amount { get; set; }

    [BindProperty]
    public string Method { get; set; } = "Havale";

    [BindProperty]
    public string? Reference { get; set; }

    /// <summary>Tahsilatın gerçekleştiği gün; kur da bu güne yazılır (S03).</summary>
    [BindProperty]
    public DateTime PaymentDate { get; set; } = DateTime.Today;

    /// <summary>"Belge ekle" alanından gelen dekont dosyaları; faturaya bağlanır.</summary>
    [BindProperty]
    public List<IFormFile> DocumentFiles { get; set; } = new();

    public bool CanAttachDocuments { get; set; }

    /// <summary>Tahsilat penceresi yalnız yeni dekont ekler; bağlı belgeler fatura düzenlemede listelenir.</summary>
    public IReadOnlyList<ProjectExpenseDocumentDto> LinkedDocuments { get; } = Array.Empty<ProjectExpenseDocumentDto>();

    public string InvoiceCurrency { get; set; } = "TRY";

    public PaymentModalModel(
        IInvoiceAppService invoiceAppService,
        IFinanceDocumentAppService financeDocuments,
        FinanceDocumentUploads uploads)
    {
        _invoiceAppService = invoiceAppService;
        _financeDocuments = financeDocuments;
        _uploads = uploads;
    }

    public virtual async Task<IActionResult> OnGetAsync()
    {
        var invoice = await _invoiceAppService.GetAsync(InvoiceId);
        InvoiceCurrency = invoice.Currency;
        Amount = invoice.TotalAmount;
        PaymentDate = Clock.Now.Date;

        CanAttachDocuments = await _financeDocuments.CanAttachAsync();

        return Page();
    }

    public virtual async Task<IActionResult> OnPostAsync()
    {
        ValidateModel();

        // Dosyalar tahsilattan ÖNCE doğrulanır: reddedilen dekont tahsilatı yarım bırakmaz.
        var uploads = await _uploads.StoreAsync(DocumentFiles);
        try
        {
            await _invoiceAppService.AddPaymentAsync(
                InvoiceId, Amount, Method, Reference ?? string.Empty, cashAccountId: null, PaymentDate);
            foreach (var upload in uploads)
            {
                await _financeDocuments.AttachToInvoiceAsync(
                    InvoiceId, upload.FileName, upload.StoredFileName, upload.ContentType, upload.FileSize);
            }
        }
        catch
        {
            _uploads.Discard(uploads);
            throw;
        }

        return NoContent();
    }
}
