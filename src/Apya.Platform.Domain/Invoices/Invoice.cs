using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Invoices;

public class Invoice : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ProjectId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public InvoiceDirection Direction { get; private set; } = InvoiceDirection.Sales;
    public Guid? TaskId { get; private set; }

    /// <summary>
    /// FIN-05 · Faturanın yazıldığı bütçe kalemi (isteğe bağlı). Fatura bütçe toplamına SAYILMAZ —
    /// "harcanan" yalnız gider kayıtlarından hesaplanır; kalem, faturanın hangi kaleme ait olduğunu
    /// ve karşılığındaki gider kaydının hangi kalemde aranacağını söyler.
    /// </summary>
    public Guid? BudgetLineId { get; private set; }

    public void SetBudgetLine(Guid? budgetLineId) => BudgetLineId = budgetLineId;

    public string InvoiceNumber { get; private set; } = null!;
    public DateTime InvoiceDate { get; private set; }
    public DateTime DueDate { get; private set; }

    public decimal TotalAmount { get; private set; }
    public decimal TaxRate { get; private set; } = 20;
    public string Currency { get; private set; } = "TRY";
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Draft;
    public string? Notes { get; private set; }

    /// <summary>
    /// KDV istisnasının dayandığı belge (ör. projenin istisna belgesi numarası). Doluysa fatura
    /// KDV'siz kesilmiştir: oran 0'a çekilir, yazdırmada istisna satırı basılır.
    /// </summary>
    public string? VatExemptionReference { get; private set; }

    public ICollection<InvoiceItem> Items { get; private set; } = new List<InvoiceItem>();

    /// <summary>EF Core için.</summary>
    protected Invoice() { }

    public Invoice(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        decimal taxRate,
        string currency,
        InvoiceDirection direction,
        Guid? customerId,
        Guid? taskId) : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        SetInvoiceNumber(invoiceNumber);
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        SetTaxRate(taxRate);
        SetCurrency(currency);
        Direction = direction;
        CustomerId = customerId;
        TaskId = taskId;
        Status = InvoiceStatus.Draft;
        Items = new List<InvoiceItem>();
    }

    // ======================== Domain Methods ========================

    /// <summary>
    /// Faturaya kalem ekler. İptal edilmiş faturaya ekleme yapılamaz.
    /// Ekleme sonrası TotalAmount otomatik yeniden hesaplanır; ödeme alınmış faturada durum
    /// çağıran tarafından (<see cref="UpdateStatus"/>) yeniden hesaplanır.
    /// </summary>
    public void AddItem(Guid itemId, string description, decimal quantity, decimal unitPrice)
    {
        EnsureNotCancelled();

        // Sıfır ya da eksi kalem eksi/sıfır toplamlı fatura üretiyordu: cari tahakkuku atlanıyor,
        // ilk ödemede fatura "ödendi" oluyordu.
        if (quantity <= 0 || unitPrice < 0)
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceItemAmountInvalid)
                .WithData("Quantity", quantity)
                .WithData("UnitPrice", unitPrice);

        Items.Add(new InvoiceItem(itemId, Id, TenantId, description, quantity, unitPrice));
        RecalculateTotal();
    }

    /// <summary>
    /// Faturanın başlığını düzenler ve kalemlerini boşaltır; yeni kalemler <see cref="AddItem"/>
    /// ile eklenir. Proje ve para birimi değişmez.
    /// <para>
    /// Ödeme alınmış faturada da tutar, kalemler ve KDV düzeltilebilir (yanlış girilen KDV dahil
    /// tutar gibi): fatura tahakkuku yeni tutara hizalanır, durum ödemelerden yeniden hesaplanır.
    /// Cari ve yön ise kilitlidir — ödemenin kasa hareketi ve cari kaydı o cariye ve o yöne
    /// yazılmıştır; değişirse o kayıtlar boşta kalır.
    /// </para>
    /// </summary>
    public void Update(
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        decimal taxRate,
        InvoiceDirection direction,
        Guid? customerId)
    {
        EnsureNotCancelled();
        if (Status != InvoiceStatus.Draft && (direction != Direction || customerId != CustomerId))
            throw new BusinessException(PlatformDomainErrorCodes.InvoicePartyLockedByPayment)
                .WithData("Status", Status);
        SetInvoiceNumber(invoiceNumber);
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        SetTaxRate(taxRate);
        Direction = direction;
        CustomerId = customerId;
        Items.Clear();
        RecalculateTotal();
    }

    /// <summary>Vade tutarı etkilemez: ödeme alınmış faturada da değişir.</summary>
    public void SetDueDate(DateTime dueDate)
    {
        if (Status == InvoiceStatus.Cancelled)
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceNotEditable)
                .WithData("Status", Status);
        DueDate = dueDate;
    }

    private void EnsureNotCancelled()
    {
        if (Status == InvoiceStatus.Cancelled)
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceNotEditable)
                .WithData("Status", Status);
    }

    /// <summary>
    /// Faturayı iptal eder; fatura bundan sonra salt okunurdur. Gerekçe zorunludur ve notlara
    /// "İptal (gg.aa.yyyy): gerekçe" satırı olarak eklenir (ayrı kolon yok, kullanıcı kararı).
    /// Ödemesi olan fatura burada değil <see cref="InvoiceManager.CancelAsync"/>'te reddedilir.
    /// </summary>
    public void Cancel(string reason, DateTime now)
    {
        EnsureNotCancelled();
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceCancelReasonRequired);

        var line = $"İptal ({now:dd.MM.yyyy}): {reason.Trim()}";
        Notes = string.IsNullOrWhiteSpace(Notes) ? line : Notes + Environment.NewLine + line;
        Status = InvoiceStatus.Cancelled;
    }

    /// <summary>
    /// Toplam ödemeye göre fatura durumunu günceller.
    /// İptal edilmiş faturalar bu çağrıdan etkilenmez.
    /// </summary>
    public void UpdateStatus(decimal totalPaid)
    {
        if (Status == InvoiceStatus.Cancelled) return;
        Status = totalPaid >= TotalAmount ? InvoiceStatus.Paid : InvoiceStatus.Sent;
    }

    // ======================== Private Guards ========================

    private void SetInvoiceNumber(string invoiceNumber)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceNumberRequired);
        InvoiceNumber = invoiceNumber.Trim();
    }

    private void SetTaxRate(decimal taxRate)
    {
        if (taxRate < 0)
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceTaxRateInvalid)
                .WithData("TaxRate", taxRate);
        TaxRate = taxRate;
    }

    private void SetCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceCurrencyInvalid)
                .WithData("Currency", currency ?? "<null>");
        Currency = currency.Trim().ToUpperInvariant();
    }

    public void SetNotes(string? notes) => Notes = notes?.Trim();

    /// <summary>
    /// İstisna dayanağını yazar; doluysa KDV oranı 0 olur (abonelik faturasındaki Teknopark
    /// istisnasıyla aynı kural). Kalemler eklendikten sonra çağrılır, toplam yeniden hesaplanır.
    /// </summary>
    public void SetVatExemption(string? reference)
    {
        EnsureNotCancelled();
        VatExemptionReference = string.IsNullOrWhiteSpace(reference)
            ? null
            : Check.Length(reference.Trim(), nameof(reference), VatExemptionConsts.MaxReferenceLength);
        if (VatExemptionReference != null)
        {
            TaxRate = 0;
        }
        RecalculateTotal();
    }

    private void RecalculateTotal()
        => TotalAmount = Items.Sum(x => x.TotalPrice) * (1 + TaxRate / 100);
}

public class InvoiceItem : Entity<Guid>, IMultiTenant
{
    /// <summary>Faturanın kiracısı; kalem yalnız faturası üzerinden doğar ve onunkini taşır.</summary>
    public Guid? TenantId { get; private set; }

    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public decimal TotalPrice => Quantity * UnitPrice;

    /// <summary>EF Core için.</summary>
    protected InvoiceItem() { }

    public InvoiceItem(Guid id, Guid invoiceId, Guid? tenantId, string description, decimal quantity, decimal unitPrice)
        : base(id)
    {
        InvoiceId = invoiceId;
        TenantId = tenantId;
        Description = description;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}
