namespace Apya.Platform.Invoices;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.CashMovements;
using Apya.Platform.CustomerLedger;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

/// <summary>
/// InvoiceManager — Fatura aggregate'i üzerindeki durum değiştiren işlemlerin TEK kapısı.
/// <para>
/// CreateAsync: Fatura + kalemleri oluşturur.
/// RecordPaymentAsync: Ödemeyi kaydeder, fatura durumunu (Sent/Paid) günceller.
/// Cari defterine (CustomerLedgerEntry) ve kasaya (CashMovement) Faz 6a'dan (2026-12-04 kararı)
/// beri YAZILMAZ; iptal ve ödeme geri almada eski kayıtlar yine temizlenir.
/// </para>
/// <para>
/// Bu sınıf domain service olarak tüm cross-aggregate koordinasyonu üstlenir;
/// InvoiceAppService sadece orchestration (okuma + devir) yapar.
/// </para>
/// </summary>
public class InvoiceManager : DomainService
{
    private readonly IRepository<Invoice, Guid> _invoiceRepository;
    private readonly IRepository<Payment, Guid> _paymentRepository;
    private readonly IRepository<CashMovement, Guid> _cashMovementRepository;
    private readonly IRepository<CustomerLedgerEntry, Guid> _customerLedgerRepository;

    public InvoiceManager(
        IRepository<Invoice, Guid> invoiceRepository,
        IRepository<Payment, Guid> paymentRepository,
        IRepository<CashMovement, Guid> cashMovementRepository,
        IRepository<CustomerLedgerEntry, Guid> customerLedgerRepository)
    {
        _invoiceRepository = invoiceRepository;
        _paymentRepository = paymentRepository;
        _cashMovementRepository = cashMovementRepository;
        _customerLedgerRepository = customerLedgerRepository;
    }

    // ======================== Commands ========================

    /// <summary>
    /// Yeni fatura ve kalemleri oluşturur.
    /// </summary>
    public async Task<Invoice> CreateAsync(
        Guid projectId,
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        decimal taxRate,
        string currency,
        InvoiceDirection direction,
        Guid? customerId,
        Guid? taskId,
        IReadOnlyList<InvoiceItemDescriptor> items,
        string? notes = null,
        Guid? budgetLineId = null,
        string? vatExemptionReference = null)
    {
        await EnsureProjectOpenAsync(projectId); // Faz 3 · kapalı projeye fatura kesilmez
        var invoice = new Invoice(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            projectId,
            invoiceNumber,
            invoiceDate,
            dueDate,
            taxRate,
            currency,
            direction,
            customerId,
            taskId);

        invoice.SetNotes(notes);
        invoice.SetBudgetLine(budgetLineId);

        foreach (var item in items)
        {
            invoice.AddItem(GuidGenerator.Create(), item.Description, item.Quantity, item.UnitPrice);
        }
        invoice.SetVatExemption(vatExemptionReference);

        await _invoiceRepository.InsertAsync(invoice, autoSave: true);

        return invoice;
    }

    /// <summary>
    /// Faturayı baştan yazar: başlık, kalemler, not ve bütçe kalemi. Faz 6a öncesinden kalan
    /// cari tahakkuku (CustomerLedgerEntry) artık hizalanmaz, olduğu gibi kalır. Ödeme alınmış faturada
    /// durum (Gönderildi/Ödendi) yeni tutara göre ödemelerden yeniden hesaplanır.
    /// </summary>
    public async Task<Invoice> UpdateAsync(
        Guid invoiceId,
        string invoiceNumber,
        DateTime invoiceDate,
        DateTime dueDate,
        decimal taxRate,
        InvoiceDirection direction,
        Guid? customerId,
        IReadOnlyList<InvoiceItemDescriptor> items,
        string? notes,
        Guid? budgetLineId,
        string? vatExemptionReference = null)
    {
        // Kalemler yüklenmeden boşaltılırsa eski satırlar veritabanında kalır.
        var query = await _invoiceRepository.WithDetailsAsync(x => x.Items);
        var invoice = await AsyncExecuter.FirstOrDefaultAsync(query.Where(x => x.Id == invoiceId))
            ?? throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(Invoice), invoiceId);
        await EnsureProjectOpenAsync(invoice.ProjectId); // Faz 3

        invoice.Update(invoiceNumber, invoiceDate, dueDate, taxRate, direction, customerId);
        foreach (var item in items)
        {
            invoice.AddItem(GuidGenerator.Create(), item.Description, item.Quantity, item.UnitPrice);
        }
        invoice.SetVatExemption(vatExemptionReference);
        invoice.SetNotes(notes);
        invoice.SetBudgetLine(budgetLineId);

        var payments = await _paymentRepository.GetListAsync(p => p.InvoiceId == invoiceId);
        if (payments.Count > 0)
        {
            invoice.UpdateStatus(payments.Sum(p => p.Amount));
        }

        await _invoiceRepository.UpdateAsync(invoice, autoSave: true);
        return invoice;
    }

    /// <summary>
    /// Fatura için ödeme kaydeder.
    /// Fatura durumu toplam ödemeye göre güncellenir (Sent → Paid).
    /// <para>
    /// ARCH-009: Idempotent. Boş olmayan <paramref name="reference"/> ile retry geldiğinde
    /// mevcut Payment'i bulup yeniden side-effect üretmeden döner. DB unique index (partial,
    /// reference &lt;&gt; '') belt-and-suspenders olarak race-window'u kapatır — nadir yarış
    /// durumunda <see cref="Microsoft.EntityFrameworkCore.DbUpdateException"/> UoW'u abort
    /// eder ve HTTP client retry edebilir (yeni pre-check duplicate'i yakalar).
    /// </para>
    /// </summary>
    public async Task RecordPaymentAsync(
        Guid invoiceId,
        decimal amount,
        string paymentMethod,
        string reference,
        DateTime? paymentDate = null)
    {
        // S03: tarih eskiden hep Clock.Now'dı — geçmiş tarihli tahsilat bugüne yazılıyordu.
        // Boş gelirse (eski çağıranlar) yine "şimdi".
        if (paymentDate.HasValue && paymentDate.Value.Date > Clock.Now.Date)
        {
            throw new BusinessException(PlatformDomainErrorCodes.PaymentDateInFuture);
        }

        // CORR-001: Sıfır/negatif ödeme tutarı geçersiz — yan etkiler zaten amount>0 ile korunuyordu
        // ama Payment satırı yine de oluşup payments.Sum'ı (fatura durumunu) kirletiyordu.
        // (Aşırı ödeme kasıtlı olabilir — avans/kısmi — o bilinçli olarak engellenmiyor.)
        if (amount <= 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.PaymentAmountInvalid);
        }

        var invoice = await _invoiceRepository.GetAsync(invoiceId);
        await EnsureProjectOpenAsync(invoice.ProjectId); // Faz 3

        // İptal faturada UpdateStatus sessizce dönüyordu ama ödeme yine yazılıyordu.
        if (invoice.Status == InvoiceStatus.Cancelled)
        {
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceNotEditable)
                .WithData("Status", invoice.Status);
        }

        // Idempotency pre-check. Original successful call'un side-effect'i (Invoice.Status) zaten persist
        // edilmiş — sessizce return ile caller'a aynı sonucu sunuyoruz. Boş reference = manuel giriş, idempotency dışı.
        // (GetListAsync kullanılır çünkü FirstOrDefaultAsync(predicate) bir extension method
        //  ve unit testlerde mock edilemiyor. Unique index sayesinde en fazla 1 row döner.)
        if (!string.IsNullOrWhiteSpace(reference))
        {
            var duplicates = await _paymentRepository.GetListAsync(
                p => p.InvoiceId == invoiceId && p.ReferenceNumber == reference);
            if (duplicates.Count > 0)
            {
                return;
            }
        }

        var payment = new Payment(GuidGenerator.Create(), invoiceId, amount, paymentDate ?? Clock.Now, paymentMethod)
        {
            ReferenceNumber = reference
        };
        await _paymentRepository.InsertAsync(payment, autoSave: true);

        var payments = await _paymentRepository.GetListAsync(p => p.InvoiceId == invoiceId);
        invoice.UpdateStatus(payments.Sum(p => p.Amount));
        await _invoiceRepository.UpdateAsync(invoice);
    }

    /// <summary>
    /// Faturayı iptal eder. Ödemesi olan fatura iptal edilemez: önce ödemeler
    /// <see cref="ReversePaymentAsync"/> ile geri alınır (eski kasa ve cari kayıtları ödemeyle
    /// birlikte gitsin diye). Faturanın cari tahakkuku silinir.
    /// </summary>
    public async Task<Invoice> CancelAsync(Guid invoiceId, string reason)
    {
        var invoice = await _invoiceRepository.GetAsync(invoiceId);
        await EnsureProjectOpenAsync(invoice.ProjectId); // Faz 3

        if (await _paymentRepository.AnyAsync(p => p.InvoiceId == invoiceId))
        {
            throw new BusinessException(PlatformDomainErrorCodes.InvoiceHasPayments)
                .WithData("InvoiceNumber", invoice.InvoiceNumber);
        }

        invoice.Cancel(reason, Clock.Now);
        await _invoiceRepository.UpdateAsync(invoice, autoSave: true);

        var accruals = await _customerLedgerRepository.GetListAsync(
            e => e.ReferenceId == invoiceId && e.Source == CustomerLedgerSource.Invoice);
        await _customerLedgerRepository.DeleteManyAsync(accruals, autoSave: true);
        return invoice;
    }

    /// <summary>
    /// Yanlış girilen ödemeyi geri alır: ödeme, varsa Faz 6a öncesinden kalan kasa hareketi
    /// ve cari kaydı birlikte (yumuşak) silinir — gider silmedeki kuralla aynı; kimin/ne zaman sildiği denetim
    /// alanlarında kalır. Fatura durumu kalan ödemelerden yeniden hesaplanır.
    /// <para>
    /// 🔑 Tekil indeks (TenantId, InvoiceId, ReferenceNumber) silinmiş satırları da sayar; referans
    /// olduğu gibi kalsa düzeltilmiş ödeme aynı dekont numarasıyla yeniden girilemezdi. Silinen
    /// satırın referansına ödeme kimliği eklenir: iz korunur, numara boşa çıkar.
    /// </para>
    /// </summary>
    public async Task ReversePaymentAsync(Guid paymentId)
    {
        var payment = await _paymentRepository.GetAsync(paymentId);
        var invoice = await _invoiceRepository.GetAsync(payment.InvoiceId);
        await EnsureProjectOpenAsync(invoice.ProjectId); // Faz 3

        var movements = await _cashMovementRepository.GetListAsync(
            m => m.ReferenceId == paymentId && m.Source == CashMovementSource.Invoice);
        await _cashMovementRepository.DeleteManyAsync(movements, autoSave: true);

        var ledger = await _customerLedgerRepository.GetListAsync(
            e => e.ReferenceId == paymentId && e.Source == CustomerLedgerSource.Payment);
        await _customerLedgerRepository.DeleteManyAsync(ledger, autoSave: true);

        if (!string.IsNullOrWhiteSpace(payment.ReferenceNumber))
        {
            payment.ReferenceNumber = payment.ReferenceNumber + "#" + payment.Id.ToString("N");
            await _paymentRepository.UpdateAsync(payment, autoSave: true);
        }
        await _paymentRepository.DeleteAsync(payment, autoSave: true);

        var remaining = await _paymentRepository.GetListAsync(p => p.InvoiceId == invoice.Id);
        invoice.UpdateStatus(remaining.Sum(p => p.Amount));
        await _invoiceRepository.UpdateAsync(invoice, autoSave: true);
    }

    // ======================== Private Helpers ========================

    private Task EnsureProjectOpenAsync(Guid projectId)
        => LazyServiceProvider.LazyGetRequiredService<Apya.Platform.Projects.ProjectManager>().EnsureOpenAsync(projectId);
}
