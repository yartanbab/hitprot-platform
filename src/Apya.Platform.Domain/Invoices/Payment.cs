using System;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Invoices;

public class Payment : FullAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; set; }
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = null!; // Örn: Havale, Kredi Kartı
    public string? ReferenceNumber { get; set; }

    /// <summary>APYA-136: Tahsilatın girdiği kasa. Faz 6a'dan beri doldurulmaz; kolon 6b'de düşer.</summary>
    public Guid? CashAccountId { get; set; }

    public Payment() { }

    public Payment(Guid id, Guid invoiceId, decimal amount, DateTime paymentDate, string method) : base(id)
    {
        InvoiceId = invoiceId;
        Amount = amount;
        PaymentDate = paymentDate;
        PaymentMethod = method;
    }
}
