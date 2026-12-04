using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;
using Apya.Platform.Invoices;

namespace Apya.Platform.Invoices.Dtos;

public class InvoiceDto : FullAuditedEntityDto<Guid>
{
    public Guid ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public InvoiceDirection Direction { get; set; }
    public Guid? TaskId { get; set; }
    public Guid? BudgetLineId { get; set; }

    /// <summary>Bütçe kaleminin "kod · ad" gösterimi; yalnız tek fatura okunurken (GetAsync) dolar.</summary>
    public string? BudgetLineName { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TaxRate { get; set; }
    public string Currency { get; set; } = "TRY";
    public InvoiceStatus Status { get; set; }

    /// <summary>
    /// FIN-10 · Vadesi geçmiş ve tamamı ödenmemiş (iptal edilmemiş) fatura. Saklanmaz, okunurken
    /// hesaplanır: "Gecikmiş" durumu hiçbir yerde atanmadığı için Faturalar ekranındaki süzgeç
    /// boş kalıyordu. Kural cari ekstresindeki gecikmiş tutarla aynı: hiç ödeme almamış (hâlâ
    /// Taslak görünen) fatura da sayılır.
    /// </summary>
    public bool IsOverdue { get; set; }
    public string? Notes { get; set; }

    /// <summary>KDV istisnasının dayanağı (belge no); doluysa fatura KDV'sizdir.</summary>
    public string? VatExemptionReference { get; set; }
    public List<InvoiceItemDto> Items { get; set; } = new();
    public decimal PaidAmount { get; set; }
    public decimal Balance => TotalAmount - PaidAmount;
}

/// <summary>
/// F-05 · Fatura listesi süzgeci. Proje süzgeci sunucuda: uç eskiden süzgeç almıyordu, çağıranlar son
/// sayfayı bellekte projeye süzüyordu ve çok faturalı kiracıda projenin eski faturaları hiç görünmüyordu.
/// </summary>
public class GetInvoicesInput : PagedAndSortedResultRequestDto
{
    public Guid? ProjectId { get; set; }
}

public class InvoiceItemDto : EntityDto<Guid>
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}

public class CreateInvoiceDto
{
    public Guid ProjectId { get; set; }
    public Guid? CustomerId { get; set; }
    public InvoiceDirection Direction { get; set; } = InvoiceDirection.Sales;
    public Guid? TaskId { get; set; }

    /// <summary>FIN-05 · İsteğe bağlı bütçe kalemi; verilirse faturanın projesine ait olmalıdır.</summary>
    public Guid? BudgetLineId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TaxRate { get; set; } = 20;

    /// <summary>Kalem fiyatları KDV dahil girildiyse true; KDV hariç fiyata çevrilip saklanır.</summary>
    public bool PricesIncludeTax { get; set; }

    /// <summary>KDV istisnasının dayanağı (belge no). Doluysa KDV oranı 0'a çekilir.</summary>
    [StringLength(VatExemptionConsts.MaxReferenceLength)]
    public string? VatExemptionReference { get; set; }
    public string Currency { get; set; } = "TRY";
    public string? Notes { get; set; }
    public List<CreateInvoiceItemDto> Items { get; set; } = new();
}

public class CreateInvoiceItemDto
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

/// <summary>Faturanın tam düzenlemesi. Proje, görev ve para birimi değişmez.</summary>
public class UpdateInvoiceDto
{
    public Guid? CustomerId { get; set; }
    public InvoiceDirection Direction { get; set; }

    /// <summary>FIN-05 · İsteğe bağlı bütçe kalemi; verilirse faturanın projesine ait olmalıdır.</summary>
    public Guid? BudgetLineId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TaxRate { get; set; }

    /// <summary>Kalem fiyatları KDV dahil girildiyse true; KDV hariç fiyata çevrilip saklanır.</summary>
    public bool PricesIncludeTax { get; set; }

    /// <summary>KDV istisnasının dayanağı (belge no). Doluysa KDV oranı 0'a çekilir; boşsa kaldırılır.</summary>
    [StringLength(VatExemptionConsts.MaxReferenceLength)]
    public string? VatExemptionReference { get; set; }
    public string? Notes { get; set; }
    public List<CreateInvoiceItemDto> Items { get; set; } = new();
}

/// <summary>Ödeme alınmış faturada da değişebilen alanlar: tutarı, cariyi ve kasayı etkilemezler.</summary>
public class UpdateInvoiceDetailsDto
{
    public Guid? BudgetLineId { get; set; }
    public DateTime DueDate { get; set; }
    public string? Notes { get; set; }
}

public class ProjectLookupDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Yeni fatura penceresi bunlarla KDV istisnasını varsayılan olarak işaretler.</summary>
    public string? VatExemptionCertificateNo { get; set; }
    public DateTime? VatExemptionValidUntil { get; set; }
}

public class CustomerLookupDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>Fatura iptali: gerekçe zorunlu, faturanın notlarına eklenir.</summary>
public class CancelInvoiceDto
{
    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = null!;
}
