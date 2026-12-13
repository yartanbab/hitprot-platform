using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Apya.Platform.CustomerLedger;
using Apya.Platform.Customers;
using Apya.Platform.Invoices;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Projects;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Validation;
using Xunit;

namespace Apya.Platform.EntityFrameworkCore.Finance;

/// <summary>
/// Faz 2 · Fatura iptali ve ödeme geri alma. Eskiden ikisinin de yolu yoktu: İptal durumu hiçbir
/// yerden atanmıyordu, yanlış girilen ödeme fatura "Ödendi"de kalacak şekilde kalıcıydı.
/// </summary>
public class InvoiceCancel_Tests : PlatformEntityFrameworkCoreTestBase
{
    private readonly IInvoiceAppService _invoices;

    public InvoiceCancel_Tests()
    {
        _invoices = GetRequiredService<IInvoiceAppService>();
    }

    private async Task<(InvoiceDto Invoice, Guid CashId)> SeedAsync()
    {
        var project = await GetRequiredService<IRepository<Project, Guid>>().InsertAsync(
            new Project(Guid.NewGuid(), null, null, "İptal projesi", "FIP-" + Guid.NewGuid().ToString("N")[..8], ""),
            autoSave: true);
        var customer = await GetRequiredService<IRepository<Customer, Guid>>()
            .InsertAsync(new Customer(Guid.NewGuid(), "Tedarikçi"), autoSave: true);
        var cash = await GetRequiredService<IRepository<CashAccount, Guid>>()
            .InsertAsync(new CashAccount(Guid.NewGuid(), "İptal kasası", currency: "TRY"), autoSave: true);

        var invoice = await _invoices.CreateAsync(new CreateInvoiceDto
        {
            ProjectId = project.Id,
            CustomerId = customer.Id,
            Direction = InvoiceDirection.Purchase,
            InvoiceNumber = "FIP-" + Guid.NewGuid().ToString("N")[..8],
            InvoiceDate = new DateTime(2026, 10, 17),
            DueDate = new DateTime(2026, 11, 20),
            TaxRate = 0,
            Items = new List<CreateInvoiceItemDto> { new() { Description = "Hizmet", Quantity = 1, UnitPrice = 1000m } }
        });
        return (invoice, cash.Id);
    }

    private async Task<List<CashMovement>> MovementsAsync(Guid cashId)
        => await GetRequiredService<IRepository<CashMovement, Guid>>().GetListAsync(m => m.CashAccountId == cashId);

    private async Task<List<CustomerLedgerEntry>> LedgerAsync(Guid referenceId, CustomerLedgerSource source)
        => await GetRequiredService<IRepository<CustomerLedgerEntry, Guid>>()
            .GetListAsync(e => e.ReferenceId == referenceId && e.Source == source);

    /// <summary>
    /// Faz 6a'dan beri cari defterine ve kasaya yazılmıyor; Faz 6a öncesinden kalan kayıtlar ise
    /// iptal ve geri almada yine temizlenmeli. Eski kayıtları test kendisi açar.
    /// </summary>
    private Task LegacyLedgerAsync(InvoiceDto invoice, Guid referenceId, CustomerLedgerSource source)
        => GetRequiredService<IRepository<CustomerLedgerEntry, Guid>>().InsertAsync(new CustomerLedgerEntry(
            Guid.NewGuid(), invoice.CustomerId!.Value, CustomerLedgerDirection.Credit, 1000m, invoice.InvoiceDate,
            source, invoice.Currency, referenceId, invoice.ProjectId), autoSave: true);

    private Task LegacyMovementAsync(Guid cashId, PaymentDto payment)
        => GetRequiredService<IRepository<CashMovement, Guid>>().InsertAsync(new CashMovement(
            Guid.NewGuid(), cashId, CashMovementDirection.Out, payment.Amount, payment.PaymentDate,
            source: CashMovementSource.Invoice, referenceId: payment.Id), autoSave: true);

    [Fact]
    public async Task Odeme_geri_alininca_kasa_ve_cari_kaydi_da_kalkar_ayni_dekont_yeniden_girilebilir()
    {
        var (invoice, cashId) = await SeedAsync();
        (await LedgerAsync(invoice.Id, CustomerLedgerSource.Invoice)).ShouldBeEmpty(); // Faz 6a: tahakkuk yazılmaz
        await _invoices.AddPaymentAsync(invoice.Id, 1000m, "Havale", "dk-1", new DateTime(2026, 10, 25));
        (await _invoices.GetAsync(invoice.Id)).Status.ShouldBe(InvoiceStatus.Paid);
        var payment = (await _invoices.GetPaymentsAsync(invoice.Id)).ShouldHaveSingleItem();
        (await GetRequiredService<IRepository<CashMovement, Guid>>().GetListAsync(m => m.ReferenceId == payment.Id))
            .ShouldBeEmpty(); // Faz 6a: kasa hareketi yazılmaz
        await LegacyMovementAsync(cashId, payment);
        (await MovementsAsync(cashId)).ShouldHaveSingleItem();
        (await LedgerAsync(payment.Id, CustomerLedgerSource.Payment)).ShouldBeEmpty(); // Faz 6a: ödeme de yazılmaz
        await LegacyLedgerAsync(invoice, payment.Id, CustomerLedgerSource.Payment);

        await _invoices.ReversePaymentAsync(payment.Id);

        (await _invoices.GetPaymentsAsync(invoice.Id)).ShouldBeEmpty();
        (await MovementsAsync(cashId)).ShouldBeEmpty();
        (await LedgerAsync(payment.Id, CustomerLedgerSource.Payment)).ShouldBeEmpty();
        var after = await _invoices.GetAsync(invoice.Id);
        after.Status.ShouldBe(InvoiceStatus.Sent);
        after.PaidAmount.ShouldBe(0m);

        // Tekil indeks silinmiş satırı da sayar: referans boşa çıkarılmasaydı burada patlardı.
        await _invoices.AddPaymentAsync(invoice.Id, 400m, "Havale", "dk-1", new DateTime(2026, 10, 26));
        (await _invoices.GetPaymentsAsync(invoice.Id)).ShouldHaveSingleItem().Amount.ShouldBe(400m);
    }

    [Fact]
    public async Task Odemeli_fatura_iptal_edilemez_odemeler_geri_alininca_gerekceyle_iptal_edilir()
    {
        var (invoice, _) = await SeedAsync();
        await _invoices.AddPaymentAsync(invoice.Id, 300m, "Havale", "", new DateTime(2026, 10, 25));

        (await Should.ThrowAsync<BusinessException>(() =>
                _invoices.CancelAsync(invoice.Id, new CancelInvoiceDto { Reason = "Yanlış kesildi" })))
            .Code.ShouldBe(PlatformDomainErrorCodes.InvoiceHasPayments);

        await _invoices.ReversePaymentAsync((await _invoices.GetPaymentsAsync(invoice.Id)).Single().Id);

        await Should.ThrowAsync<AbpValidationException>(() =>
            _invoices.CancelAsync(invoice.Id, new CancelInvoiceDto { Reason = "  " }));

        await LegacyLedgerAsync(invoice, invoice.Id, CustomerLedgerSource.Invoice);
        var cancelled = await _invoices.CancelAsync(invoice.Id, new CancelInvoiceDto { Reason = "Yanlış kesildi" });
        cancelled.Status.ShouldBe(InvoiceStatus.Cancelled);
        cancelled.Notes.ShouldNotBeNull();
        cancelled.Notes!.ShouldContain("İptal (");
        cancelled.Notes.ShouldContain("Yanlış kesildi");
        (await LedgerAsync(invoice.Id, CustomerLedgerSource.Invoice)).ShouldBeEmpty();

        // İptal fatura ödeme alamaz (eskiden ödeme yine yazılıyordu).
        (await Should.ThrowAsync<BusinessException>(() =>
                _invoices.AddPaymentAsync(invoice.Id, 100m, "Havale", "", new DateTime(2026, 10, 27))))
            .Code.ShouldBe(PlatformDomainErrorCodes.InvoiceNotEditable);
        (await _invoices.GetPaymentsAsync(invoice.Id)).ShouldBeEmpty();

        (await Should.ThrowAsync<BusinessException>(() =>
                _invoices.CancelAsync(invoice.Id, new CancelInvoiceDto { Reason = "İkinci kez" })))
            .Code.ShouldBe(PlatformDomainErrorCodes.InvoiceNotEditable);
    }
}
