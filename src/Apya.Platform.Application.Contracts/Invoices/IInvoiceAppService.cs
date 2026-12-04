using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Apya.Platform.Invoices.Dtos;

namespace Apya.Platform.Invoices;

public interface IInvoiceAppService : IApplicationService
{
    Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input);
    Task<InvoiceDto> GetAsync(Guid id);
    Task<InvoiceDto> CreateAsync(CreateInvoiceDto input);

    /// <summary>Taslak (ödemesi olmayan) faturayı baştan düzenler; başka durumda reddeder.</summary>
    Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto input);

    /// <summary>Vade, not ve bütçe kalemi — ödeme alınmış faturada da değişir.</summary>
    Task<InvoiceDto> UpdateDetailsAsync(Guid id, UpdateInvoiceDetailsDto input);
    Task AddPaymentAsync(Guid invoiceId, decimal amount, string method, string reference, Guid? cashAccountId = null, DateTime? paymentDate = null);
    Task<List<PaymentDto>> GetPaymentsAsync(Guid invoiceId);
    Task<ListResultDto<ProjectLookupDto>> GetProjectLookupAsync();
    Task<ListResultDto<CustomerLookupDto>> GetCustomerLookupAsync();

    /// <summary>
    /// FIN-05 · Alış faturasının karşılığı olan gider kaydı var mı? Satış faturasında ve gider
    /// görme izni olmayan kullanıcıda uyarı çıkmaz.
    /// </summary>
    Task<FinanceCrossCheckDto> GetExpenseCrossCheckAsync(Guid id);

    /// <summary>Faturayı gerekçeyle iptal eder; ödemesi olan fatura iptal edilemez.</summary>
    Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto input);

    /// <summary>Ödemeyi, kasa hareketi ve cari kaydıyla birlikte geri alır.</summary>
    Task ReversePaymentAsync(Guid paymentId);
}

public class PaymentDto : FullAuditedEntityDto<Guid>
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string? ReferenceNumber { get; set; }
    public Guid? CashAccountId { get; set; }
}
