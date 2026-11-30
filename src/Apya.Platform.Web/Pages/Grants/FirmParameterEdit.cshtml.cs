using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Apya.Platform.Web.Pages.Grants;

/// <summary>
/// Kurum parametresi oluşturma ve düzenleme. <c>id</c> yoksa yeni parametre.
/// Kod ve veri tipi yalnız oluştururken seçilir; sistem parametresinde kilitli alanlar basılmaz.
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class FirmParameterEditModel : AbpPageModel
{
    private readonly IFirmParameterAdminAppService _service;

    public FirmParameterEditModel(IFirmParameterAdminAppService service)
    {
        _service = service;
    }

    [BindProperty(SupportsGet = true)]
    public Guid? Id { get; set; }

    [BindProperty]
    public SaveFirmParameterDefinitionDto Input { get; set; } = new();

    /// <summary>
    /// Sayı sınırları METİN olarak bağlanır ve kültürden bağımsız okunur: tarayıcı "0.5"
    /// gönderir, Türkçe kültürde ondalık bağlama bunu 5 diye okurdu.
    /// </summary>
    [BindProperty]
    public string? MinText { get; set; }

    [BindProperty]
    public string? MaxText { get; set; }

    /// <summary>
    /// Kayıt listesi sütunlarının seçenekleri, sütunla AYNI sırada, her satıra bir seçenek.
    /// Sütun DTO'su seçenekleri liste olarak taşır; metin kutusu buradan bölünür.
    /// </summary>
    [BindProperty]
    public List<string?> ColumnOptions { get; set; } = new();

    public bool IsNew => Id == null;

    /// <summary>Düzenlenen tanımın değişmeyen bilgileri (kod, tip, sistem mi, sürüm).</summary>
    public FirmParameterDefinitionDto? Existing { get; private set; }

    public bool IsSystem => Existing?.IsSystem == true;

    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync()
    {
        if (Id is not { } id)
        {
            return;
        }

        Existing = await _service.GetAsync(id);
        // 🔴 Formdaki her alan burada doldurulmalı: eksik kalan alan boş gönderilir ve kayıtta silinir.
        Input = new SaveFirmParameterDefinitionDto
        {
            Code = Existing.Code,
            Name = Existing.Name,
            Description = Existing.Description,
            Guidance = Existing.Guidance,
            Example = Existing.Example,
            Placeholder = Existing.Placeholder,
            DataType = Existing.DataType,
            Group = Existing.Group,
            Requirement = Existing.Requirement,
            Audience = Existing.Audience,
            AllowDocumentSource = Existing.AllowDocumentSource,
            ValidityMonths = Existing.ValidityMonths,
            MinNumber = Existing.MinNumber,
            MaxNumber = Existing.MaxNumber,
            MaxLength = Existing.MaxLength,
            OptionsText = string.Join("\n", Existing.Options),
            OptionsSource = Existing.OptionsSource,
            // Sütun düzenleyicisi yalnız kayıt listesinde basılır; diğer tiplerde null = şemaya dokunma.
            Columns = Existing.DataType == FirmParameterDataType.RecordList ? Existing.Columns : null,
            MatchUsage = Existing.MatchUsage,
            IsActive = Existing.IsActive,
            Order = Existing.Order
        };
        ColumnOptions = Existing.Columns.Select(c => (string?)string.Join("\n", c.Options)).ToList();
        MinText = Existing.MinNumber?.ToString(CultureInfo.InvariantCulture);
        MaxText = Existing.MaxNumber?.ToString(CultureInfo.InvariantCulture);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Id is { } existingId)
        {
            Existing = await _service.GetAsync(existingId);
            if (Existing.IsSystem)
            {
                // Sistem parametresinin formunda bu alanlar yoktur; gönderilmeyen alan
                // varsayılana düşüp "değiştirilmek istendi" sayılmasın.
                Input.MatchUsage = Existing.MatchUsage;
                Input.IsActive = Existing.IsActive;
            }
        }

        if (!TryParseLimit(MinText, out var min) || !TryParseLimit(MaxText, out var max))
        {
            ErrorMessage = L[PlatformDomainErrorCodes.FirmParameterLimitInvalid].Value;
            return Page();
        }
        Input.MinNumber = min;
        Input.MaxNumber = max;

        if (Input.Columns != null)
        {
            for (var c = 0; c < Input.Columns.Count; c++)
            {
                var text = c < ColumnOptions.Count ? ColumnOptions[c] : null;
                Input.Columns[c].Options = (text ?? string.Empty).Split('\n')
                    .Select(o => o.Trim('\r', ' ', '\t'))
                    .Where(o => o.Length > 0)
                    .ToList();
            }
            // "+ Sütun ekle" ile açılıp boş bırakılan satır sütun sayılmaz. Seçenekler yeniden
            // hizalanır: hata olursa form bu ikisinden yeniden çizilir.
            Input.Columns = Input.Columns
                .Where(c => !string.IsNullOrWhiteSpace(c.Key) || !string.IsNullOrWhiteSpace(c.Label))
                .ToList();
            ColumnOptions = Input.Columns.Select(c => (string?)string.Join("\n", c.Options)).ToList();
        }

        try
        {
            if (Id is { } id)
            {
                await _service.UpdateAsync(id, Input);
            }
            else
            {
                await _service.CreateAsync(Input);
            }
        }
        catch (BusinessException ex) when (ex.Code?.StartsWith("Platform:FirmParameter:") == true)
        {
            ErrorMessage = FirmParameterErrors.Localize(L, ex);
            return Page();
        }

        TempData["FirmParamsMessage"] = L["FirmParams:Saved"].Value;
        return RedirectToPage("/Grants/FirmParameters");
    }

    private static bool TryParseLimit(string? text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }
        if (decimal.TryParse(text.Trim(), NumberStyles.Number & ~NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }
        return false;
    }
}
