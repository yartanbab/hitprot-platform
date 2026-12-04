using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Apya.Platform.Customers;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;

namespace Apya.Platform.Invoices;

// SEC-007: Çıplak [Authorize] otomatik API'de (/api/app/invoice) rol iznini atlıyordu —
// izin sayfada uygulanıyor ama serviste değildi. Sayfayla hizalandı (Invoices.Default).
[Authorize(PlatformPermissions.Invoices.Default)]
public class InvoiceAppService : ApplicationService, IInvoiceAppService
{
    private readonly IRepository<Invoice, Guid> _invoiceRepository;
    private readonly IRepository<InvoiceItem, Guid> _invoiceItemRepository;
    private readonly IRepository<Payment, Guid> _paymentRepository;
    private readonly IRepository<Project, Guid> _projectRepository;
    private readonly IRepository<Customer, Guid> _customerRepository;
    private readonly InvoiceManager _invoiceManager;

    public InvoiceAppService(
        IRepository<Invoice, Guid> invoiceRepository,
        IRepository<InvoiceItem, Guid> invoiceItemRepository,
        IRepository<Payment, Guid> paymentRepository,
        IRepository<Project, Guid> projectRepository,
        IRepository<Customer, Guid> customerRepository,
        InvoiceManager invoiceManager)
    {
        _invoiceRepository = invoiceRepository;
        _invoiceItemRepository = invoiceItemRepository;
        _paymentRepository = paymentRepository;
        _projectRepository = projectRepository;
        _customerRepository = customerRepository;
        _invoiceManager = invoiceManager;
    }

    public async Task<PagedResultDto<InvoiceDto>> GetListAsync(GetInvoicesInput input)
    {
        var query = await _invoiceRepository.GetQueryableAsync();
        if (input.ProjectId.HasValue)
        {
            query = query.Where(x => x.ProjectId == input.ProjectId.Value);
        }
        var totalCount = await AsyncExecuter.CountAsync(query);

        var items = await AsyncExecuter.ToListAsync(
            ApplySorting(query, input.Sorting).PageBy(input.SkipCount, input.MaxResultCount)
        );

        if (!items.Any())
            return new PagedResultDto<InvoiceDto>(totalCount, new List<InvoiceDto>());

        var invoiceIds = items.Select(x => x.Id).ToList();
        var projectIds = items.Select(x => x.ProjectId).Distinct().ToList();

        var customerIds = items.Select(x => x.CustomerId).Where(c => c.HasValue).Select(c => c!.Value).Distinct().ToList();

        var projects     = await _projectRepository.GetListAsync(p => projectIds.Contains(p.Id));
        var customers    = customerIds.Any() ? await _customerRepository.GetListAsync(c => customerIds.Contains(c.Id)) : new List<Customer>();
        var payments     = await _paymentRepository.GetListAsync(p => invoiceIds.Contains(p.InvoiceId));
        var invoiceItems = await _invoiceItemRepository.GetListAsync(i => invoiceIds.Contains(i.InvoiceId));
        var itemsByInvoice = invoiceItems.GroupBy(i => i.InvoiceId).ToDictionary(g => g.Key, g => (IEnumerable<InvoiceItem>)g);

        var dtos = items.Select(x =>
        {
            itemsByInvoice.TryGetValue(x.Id, out var lineItems);
            var dto = MapToDto(x, projects.FirstOrDefault(p => p.Id == x.ProjectId), lineItems);
            dto.CustomerName = x.CustomerId.HasValue ? customers.FirstOrDefault(c => c.Id == x.CustomerId)?.Name : null;
            dto.PaidAmount = payments.Where(p => p.InvoiceId == x.Id).Sum(p => p.Amount);
            return dto;
        }).ToList();

        return new PagedResultDto<InvoiceDto>(totalCount, dtos);
    }

    public async Task<InvoiceDto> GetAsync(Guid id)
    {
        var invoice  = await _invoiceRepository.GetAsync(id);
        var project  = await _projectRepository.FindAsync(invoice.ProjectId);
        var customer = invoice.CustomerId.HasValue ? await _customerRepository.FindAsync(invoice.CustomerId.Value) : null;
        var payments = await _paymentRepository.GetListAsync(p => p.InvoiceId == id);
        var items    = await _invoiceItemRepository.GetListAsync(i => i.InvoiceId == id);

        var dto = MapToDto(invoice, project, items);
        dto.CustomerName = customer?.Name;
        dto.PaidAmount = payments.Sum(p => p.Amount);
        if (invoice.BudgetLineId.HasValue)
        {
            var line = await BudgetLineRepository.FindAsync(invoice.BudgetLineId.Value);
            dto.BudgetLineName = line == null ? null
                : string.IsNullOrWhiteSpace(line.Code) ? line.Name : line.Code + " · " + line.Name;
        }
        return dto;
    }

    // SEC-01: Sınıf seviyesi Invoices.Default yalnız GÖRÜNTÜLEME yetkisidir. Fatura açmak ve
    // ödeme kaydetmek (kasa hareketi + cari tahakkuk yazar) mutasyondur; diğer tüm finans
    // servisleri gibi alt izin ister. UI zaten bu izinlere göre gizleniyordu (Invoices/Index.cshtml:15,
    // Finance/_PanelInvoices.cshtml:24, Invoices/index.js:124) — sunucu şimdi o sözleşmeyle hizalandı.
    [Authorize(PlatformPermissions.Invoices.Create)]
    public async Task<InvoiceDto> CreateAsync(CreateInvoiceDto input)
    {
        // Proje ve cari çağırandan gelir ve hiç okunmuyordu: fatura başka kiracının projesini
        // gösterebiliyor, cari tahakkuku da başka kiracının carisine yazılabiliyordu.
        await _projectRepository.GetAsync(input.ProjectId);
        if (input.CustomerId.HasValue)
        {
            await _customerRepository.GetAsync(input.CustomerId.Value);
        }

        await EnsureBudgetLineBelongsToProjectAsync(input.BudgetLineId, input.ProjectId);

        var items = ToItemDescriptors(input.Items, input.TaxRate, input.PricesIncludeTax, input.VatExemptionReference);

        var invoice = await _invoiceManager.CreateAsync(
            input.ProjectId,
            input.InvoiceNumber,
            input.InvoiceDate,
            input.DueDate,
            input.TaxRate,
            input.Currency,
            input.Direction,
            input.CustomerId,
            input.TaskId,
            items,
            input.Notes,
            input.BudgetLineId,
            input.VatExemptionReference);

        return await GetAsync(invoice.Id);
    }

    [Authorize(PlatformPermissions.Invoices.Edit)]
    public async Task<InvoiceDto> UpdateAsync(Guid id, UpdateInvoiceDto input)
    {
        var invoice = await _invoiceRepository.GetAsync(id, includeDetails: false);
        if (input.CustomerId.HasValue)
        {
            await _customerRepository.GetAsync(input.CustomerId.Value);
        }
        await EnsureBudgetLineBelongsToProjectAsync(input.BudgetLineId, invoice.ProjectId);

        await _invoiceManager.UpdateAsync(
            id,
            input.InvoiceNumber,
            input.InvoiceDate,
            input.DueDate,
            input.TaxRate,
            input.Direction,
            input.CustomerId,
            ToItemDescriptors(input.Items, input.TaxRate, input.PricesIncludeTax, input.VatExemptionReference),
            input.Notes,
            input.BudgetLineId,
            input.VatExemptionReference);

        return await GetAsync(id);
    }

    // KDV dahil girilen fiyatlar KDV hariç saklanır; çevirme kuralı domain'de. İstisnalı faturada
    // KDV yoktur: girilen fiyat zaten nettir, arındırılmaz.
    private static List<InvoiceItemDescriptor> ToItemDescriptors(
        IEnumerable<CreateInvoiceItemDto> items, decimal taxRate, bool pricesIncludeTax, string? vatExemptionReference) =>
        items.Select(i => new InvoiceItemDescriptor(i.Description, i.Quantity, i.UnitPrice))
            .Select(d => pricesIncludeTax && string.IsNullOrWhiteSpace(vatExemptionReference) ? d.WithoutTax(taxRate) : d)
            .ToList();

    [Authorize(PlatformPermissions.Invoices.Edit)]
    public async Task<InvoiceDto> UpdateDetailsAsync(Guid id, UpdateInvoiceDetailsDto input)
    {
        var invoice = await _invoiceRepository.GetAsync(id, includeDetails: false);
        await LazyServiceProvider.LazyGetRequiredService<Apya.Platform.Projects.ProjectManager>().EnsureOpenAsync(invoice.ProjectId); // Faz 3
        await EnsureBudgetLineBelongsToProjectAsync(input.BudgetLineId, invoice.ProjectId);

        invoice.SetDueDate(input.DueDate);
        invoice.SetNotes(input.Notes);
        invoice.SetBudgetLine(input.BudgetLineId);
        await _invoiceRepository.UpdateAsync(invoice, autoSave: true);

        return await GetAsync(id);
    }

    /// <summary>FIN-05: kalem isteğe bağlıdır; verilmişse faturanın PROJESİNE ait olmalıdır.</summary>
    private async Task EnsureBudgetLineBelongsToProjectAsync(Guid? budgetLineId, Guid projectId)
    {
        if (!budgetLineId.HasValue)
        {
            return;
        }

        var lineId = budgetLineId.Value;
        if (!await BudgetLineRepository.AnyAsync(l => l.Id == lineId && l.ProjectId == projectId))
        {
            throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.BudgetLineProjectMismatch)
                .WithData("BudgetLineId", lineId)
                .WithData("ProjectId", projectId);
        }
    }

    private IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid> BudgetLineRepository
        => LazyServiceProvider.LazyGetRequiredService<IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid>>();

    [Authorize(PlatformPermissions.Invoices.Edit)]
    public async Task AddPaymentAsync(Guid invoiceId, decimal amount, string method, string reference, Guid? cashAccountId = null, DateTime? paymentDate = null)
    {
        await _invoiceManager.RecordPaymentAsync(invoiceId, amount, method, reference, cashAccountId, paymentDate);
    }

    // İptal faturayı kalıcı olarak salt okunur yapar: silme izniyle aynı ağırlıkta sayılır.
    [Authorize(PlatformPermissions.Invoices.Delete)]
    public async Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto input)
    {
        await _invoiceManager.CancelAsync(id, input.Reason);
        return await GetAsync(id);
    }

    // Ödeme eklemenin tersi: ödeme ekleyebilen yanlış girdiği ödemeyi geri alabilir.
    [Authorize(PlatformPermissions.Invoices.Edit)]
    public async Task ReversePaymentAsync(Guid paymentId)
    {
        await _invoiceManager.ReversePaymentAsync(paymentId);
    }

    /// <inheritdoc />
    public async Task<FinanceCrossCheckDto> GetExpenseCrossCheckAsync(Guid id)
    {
        // Gider görme izni olmayana "gider yok" bilgisi de verilmez.
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Expenses.Default))
        {
            return new FinanceCrossCheckDto();
        }

        var invoice = await _invoiceRepository.GetAsync(id);
        var check = LazyServiceProvider.LazyGetRequiredService<FinanceCrossCheck>();
        return new FinanceCrossCheckDto { ShouldWarn = await check.InvoiceLacksExpenseAsync(invoice) };
    }

    public async Task<List<PaymentDto>> GetPaymentsAsync(Guid invoiceId)
    {
        var payments = await _paymentRepository.GetListAsync(p => p.InvoiceId == invoiceId);
        return payments.Select(x => new PaymentDto
        {
            Id = x.Id,
            InvoiceId = x.InvoiceId,
            Amount = x.Amount,
            PaymentDate = x.PaymentDate,
            PaymentMethod = x.PaymentMethod,
            ReferenceNumber = x.ReferenceNumber,
            CashAccountId = x.CashAccountId,
            CreationTime = x.CreationTime
        }).ToList();
    }

    public async Task<ListResultDto<ProjectLookupDto>> GetProjectLookupAsync()
    {
        // Fatura izni proje görme izni değildir: izin yoksa liste BOŞ döner (hata değil — Finans
        // Merkezi bu ucu ad sözlüğü için çağırır ve düşmemeli).
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.Default))
        {
            return new ListResultDto<ProjectLookupDto>(new List<ProjectLookupDto>());
        }

        var q = await _projectRepository.GetQueryableAsync();
        var projects = await AsyncExecuter.ToListAsync(q.OrderBy(p => p.Name).Take(1000));
        return new ListResultDto<ProjectLookupDto>(projects.Select(p => new ProjectLookupDto
        {
            Id = p.Id,
            Name = p.Name,
            VatExemptionCertificateNo = p.VatExemptionCertificateNo,
            VatExemptionValidUntil = p.VatExemptionValidUntil
        }).ToList());
    }

    public async Task<ListResultDto<CustomerLookupDto>> GetCustomerLookupAsync()
    {
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Customers.Default))
        {
            return new ListResultDto<CustomerLookupDto>(new List<CustomerLookupDto>());
        }

        var q = await _customerRepository.GetQueryableAsync();
        var customers = await AsyncExecuter.ToListAsync(q.OrderBy(c => c.Name).Take(1000));
        return new ListResultDto<CustomerLookupDto>(customers.Select(c => new CustomerLookupDto
        {
            Id = c.Id,
            Name = c.Name
        }).ToList());
    }

    private InvoiceDto MapToDto(Invoice x, Project? project, IEnumerable<InvoiceItem>? lineItems = null)
    {
        return new InvoiceDto
        {
            Id = x.Id,
            ProjectId = x.ProjectId,
            ProjectName = project?.Name ?? "Bilinmeyen Proje",
            CustomerId = x.CustomerId,
            Direction = x.Direction,
            TaskId = x.TaskId,
            BudgetLineId = x.BudgetLineId,
            InvoiceNumber = x.InvoiceNumber,
            InvoiceDate = x.InvoiceDate,
            DueDate = x.DueDate,
            TotalAmount = x.TotalAmount,
            TaxRate = x.TaxRate,
            Currency = x.Currency,
            Status = x.Status,
            IsOverdue = x.Status != InvoiceStatus.Cancelled
                        && x.Status != InvoiceStatus.Paid
                        && x.DueDate < Clock.Now,
            Notes = x.Notes,
            VatExemptionReference = x.VatExemptionReference,
            CreationTime = x.CreationTime,
            Items = (lineItems ?? x.Items).Select(i => new InvoiceItemDto
            {
                Description = i.Description,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                TotalPrice = i.TotalPrice
            }).ToList()
        };
    }

    /// <summary>Veritabanında sıralanabilen <see cref="Invoice"/> sütunları (küçük harfle).</summary>
    private static readonly HashSet<string> SortableFields = new()
    {
        "invoicedate", "duedate", "invoicenumber", "totalamount", "currency", "status", "direction", "creationtime"
    };

    /// <summary>DTO'da hesaplanan alanlar: istenirse varsayılan sıralamaya düşülür.</summary>
    private static readonly HashSet<string> ComputedSortFields = new() { "projectname", "paidamount" };

    /// <summary>
    /// Liste sıralaması açık bir eşlemeyle yapılır (dinamik LINQ yok): <c>"Alan [asc|desc], …"</c>,
    /// alan adı büyük/küçük harf duyarsız. Boşsa <c>InvoiceDate desc</c>. <c>projectName</c> ve
    /// <c>paidAmount</c> DTO'da hesaplanır, veritabanında sıralanamaz: bunlardan biri istenirse
    /// <c>InvoiceDate desc</c>'e düşülür. Bilinmeyen alan ya da yön hata verir.
    /// </summary>
    private static IQueryable<Invoice> ApplySorting(IQueryable<Invoice> query, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderByDescending(x => x.InvoiceDate);
        }

        var clauses = new List<(string Field, bool Descending)>();
        foreach (var part in sorting.Split(','))
        {
            var tokens = part.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length is 0 or > 2)
            {
                throw InvalidSorting(sorting);
            }

            var descending = false;
            if (tokens.Length == 2)
            {
                var direction = tokens[1];
                if (direction.Equals("desc", StringComparison.OrdinalIgnoreCase)
                    || direction.Equals("descending", StringComparison.OrdinalIgnoreCase))
                {
                    descending = true;
                }
                else if (!direction.Equals("asc", StringComparison.OrdinalIgnoreCase)
                         && !direction.Equals("ascending", StringComparison.OrdinalIgnoreCase))
                {
                    throw InvalidSorting(sorting);
                }
            }

            var field = tokens[0].ToLowerInvariant();
            if (!SortableFields.Contains(field) && !ComputedSortFields.Contains(field))
            {
                throw InvalidSorting(sorting);
            }

            clauses.Add((field, descending));
        }

        if (clauses.Any(c => ComputedSortFields.Contains(c.Field)))
        {
            return query.OrderByDescending(x => x.InvoiceDate);
        }

        IOrderedQueryable<Invoice>? ordered = null;
        foreach (var (field, descending) in clauses)
        {
            ordered = field switch
            {
                "invoicedate" => SortBy(query, ordered, x => x.InvoiceDate, descending),
                "duedate" => SortBy(query, ordered, x => x.DueDate, descending),
                "invoicenumber" => SortBy(query, ordered, x => x.InvoiceNumber, descending),
                "totalamount" => SortBy(query, ordered, x => x.TotalAmount, descending),
                "currency" => SortBy(query, ordered, x => x.Currency, descending),
                "status" => SortBy(query, ordered, x => x.Status, descending),
                "direction" => SortBy(query, ordered, x => x.Direction, descending),
                "creationtime" => SortBy(query, ordered, x => x.CreationTime, descending),
                _ => throw InvalidSorting(sorting)
            };
        }

        return ordered!;
    }

    private static IOrderedQueryable<Invoice> SortBy<TKey>(
        IQueryable<Invoice> query,
        IOrderedQueryable<Invoice>? ordered,
        Expression<Func<Invoice, TKey>> key,
        bool descending)
    {
        if (ordered == null)
        {
            return descending ? query.OrderByDescending(key) : query.OrderBy(key);
        }
        return descending ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
    }

    private static BusinessException InvalidSorting(string sorting) =>
        new BusinessException(PlatformDomainErrorCodes.InvoiceSortingInvalid).WithData("Sorting", sorting);
}
