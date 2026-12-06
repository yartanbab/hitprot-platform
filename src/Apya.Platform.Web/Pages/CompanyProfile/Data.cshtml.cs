using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace Apya.Platform.Web.Pages.CompanyProfile;

/// <summary>
/// "Kurumsal Veriler" — kurumun hibe eşleştirmesinde kullanılan, başka hiçbir ekranda
/// girilmeyen bilgileri (stratejik hedefler, kapasite, eş finansman…). Form katalogdaki
/// tanımlardan çizilir: yeni parametre eklemek bu sayfada kod değişikliği gerektirmez.
///
/// <para>🔴 Boş bırakılan alan "bilinmiyor"dur, sıfır değil. Bu yüzden evet/hayır alanı
/// onay kutusu DEĞİL üç seçenekli listedir: işaretsiz kutu "hayır" ile "bilmiyorum"u ayıramaz.</para>
/// </summary>
[Authorize]
public class DataModel : AbpPageModel
{
    private readonly IFirmDataAppService _firmDataAppService;
    private readonly IFirmDataExtractionAppService _extractions;
    private readonly IAiTrainingConsentAppService _aiTraining;
    private readonly IAiTransferConsentAppService _aiTransfer;

    public DataModel(
        IFirmDataAppService firmDataAppService,
        IFirmDataExtractionAppService extractions,
        IAiTrainingConsentAppService aiTraining,
        IAiTransferConsentAppService aiTransfer)
    {
        _firmDataAppService = firmDataAppService;
        _extractions = extractions;
        _aiTraining = aiTraining;
        _aiTransfer = aiTransfer;
    }

    /// <summary>Yapay zekâ geliştirme izni; yalnız kurum verisini değiştirebilene gösterilir.</summary>
    public AiTrainingConsentDto AiTraining { get; private set; } = new();

    /// <summary>Yapay zekâ aktarım izni (Faz 5); kapalıyken kurumun yapay zekâ özellikleri çalışmaz.</summary>
    public AiTransferConsentDto AiTransfer { get; private set; } = new();

    public bool IsHost { get; private set; }

    public bool CanEdit { get; private set; }

    /// <summary>"Belgeden doldur" açık mı (paketin yapay zekâ özelliği + belge yükleme izni).</summary>
    public bool CanExtract { get; private set; }

    /// <summary>Okutulan belgelerden gelip kurumun kararını bekleyen öneri sayısı.</summary>
    public int PendingSuggestionCount { get; private set; }

    /// <summary>
    /// Hibe profili (kurum türü, iller, tematik alan…) bu sayfanın başında düzenlenir; /Grants'taki
    /// katlanır editörün yerini aldı. Hibe ekranını göremeyen kullanıcıya bölüm basılmaz.
    /// </summary>
    public bool ShowGrantProfile { get; private set; }

    /// <summary>Hibe profilini değiştirebilir mi (hibe yazma izni; kurumsal veri izninden AYRI).</summary>
    public bool CanEditProfile { get; private set; }

    public FirmDataDto Data { get; private set; } = new();

    /// <summary>
    /// Ekran bölümleri (12-06 kararı): yedi parametre grubu kurumun sorduğu üç soruya toplanır. Gruplar
    /// veride aynen kalır (eşleştirme, Excel, eğitim verisi onları okur); yalnız ekranda birleşir.
    /// Bölüm içindeki grup sırası buradaki sıradır.
    /// </summary>
    public static readonly IReadOnlyList<(string Key, FirmParameterGroup[] Groups)> Sections = new[]
    {
        ("Identity", new[] { FirmParameterGroup.Kimlik }),
        ("Goals", new[] { FirmParameterGroup.Strateji, FirmParameterGroup.Tercih }),
        ("Capacity", new[] { FirmParameterGroup.Deneyim, FirmParameterGroup.Ortaklik, FirmParameterGroup.Kapasite, FirmParameterGroup.Finans })
    };

    /// <summary>Bölümün ekranda olan grupları, <see cref="Sections"/> sırasıyla.</summary>
    public List<FirmDataGroupDto> GroupsOf(FirmParameterGroup[] groups) =>
        groups.Select(g => Data.Groups.FirstOrDefault(d => d.Group == g)).OfType<FirmDataGroupDto>().ToList();

    /// <summary>"Kaydet ve hibelere dön": kayıt başarılıysa güncel eşleşmeyle /Grants açılır.</summary>
    [BindProperty]
    public bool ReturnToGrants { get; set; }

    public string? ErrorMessage { get; private set; }

    [BindProperty]
    public List<SaveFirmDataItemDto> Items { get; set; } = new();

    public async Task OnGetAsync()
    {
        if (CurrentTenant.Id == null)
        {
            IsHost = true;
            return;
        }

        await LoadAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (CurrentTenant.Id == null)
        {
            return RedirectToPage();
        }

        CanEdit = await AuthorizationService.IsGrantedAsync(PlatformPermissions.TenantSettings.Default);
        if (!CanEdit)
        {
            return Forbid();
        }

        try
        {
            await _firmDataAppService.SaveMineAsync(new SaveFirmDataDto { Items = Items });
        }
        catch (BusinessException ex) when (ex.Code?.StartsWith("Platform:FirmParameter:") == true)
        {
            // Hata sayfada gösterilir ve kullanıcının yazdıkları formda kalır.
            ErrorMessage = Localize(ex);
            await LoadAsync();
            KeepPostedValues();
            return Page();
        }

        if (ReturnToGrants)
        {
            return Redirect("/Grants");
        }
        TempData["FirmDataSaved"] = L["FirmData:Saved"].Value;
        return RedirectToPage();
    }

    /// <summary>Süresi dolan değer değişmeden "hâlâ güncel" teyit edilir; formdaki diğer alanlar kaydedilmez.</summary>
    public async Task<IActionResult> OnPostConfirmAsync(Guid definitionId)
    {
        if (CurrentTenant.Id == null)
        {
            return RedirectToPage();
        }
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.TenantSettings.Default))
        {
            return Forbid();
        }

        await _firmDataAppService.ConfirmMineAsync(definitionId);
        TempData["FirmDataSaved"] = L["FirmData:Confirmed"].Value;
        return RedirectToPage();
    }

    /// <summary>Yapay zekâ geliştirme iznini açar/kapatır. IP ve tarayıcı rıza delili olarak sunucuda yakalanır.</summary>
    public async Task<IActionResult> OnPostAiTrainingAsync(bool granted)
    {
        if (CurrentTenant.Id == null)
        {
            return RedirectToPage();
        }
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.TenantSettings.Default))
        {
            return Forbid();
        }

        await _aiTraining.SetMineAsync(new SetAiTrainingConsentInput
        {
            Granted = granted,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        });
        TempData["FirmDataSaved"] = L[granted ? "FirmData:AiTraining.Granted" : "FirmData:AiTraining.Withdrawn"].Value;
        return RedirectToPage();
    }

    /// <summary>Yapay zekâ aktarım iznini açar/kapatır. IP ve tarayıcı rıza delili olarak sunucuda yakalanır.</summary>
    public async Task<IActionResult> OnPostAiTransferAsync(bool granted)
    {
        if (CurrentTenant.Id == null)
        {
            return RedirectToPage();
        }
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.TenantSettings.Default))
        {
            return Forbid();
        }

        await _aiTransfer.SetMineAsync(new SetAiTransferConsentInput
        {
            Granted = granted,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        });
        TempData["FirmDataSaved"] = L[granted ? "FirmData:AiTransfer.Granted" : "FirmData:AiTransfer.Withdrawn"].Value;
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Data = await _firmDataAppService.GetMineAsync();
        ShowGrantProfile = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Default);
        CanEdit = await AuthorizationService.IsGrantedAsync(PlatformPermissions.TenantSettings.Default);
        // GrantProfile.js'teki canWrite ile aynı kural: firma ManageApplications, danışman Edit.
        CanEditProfile = ShowGrantProfile &&
            (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.ManageApplications) ||
             await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Edit));
        if (CanEdit)
        {
            CanExtract = await _extractions.CanExtractAsync();
            // Paket sonradan düşse de bekleyen öneriler kaybolmaz: sayı yine gösterilir.
            PendingSuggestionCount = (await _extractions.GetListAsync()).Sum(e => e.PendingCount);
            AiTraining = await _aiTraining.GetMineAsync();
            AiTransfer = await _aiTransfer.GetMineAsync();
        }
    }

    private void KeepPostedValues()
    {
        var posted = Items.ToDictionary(i => i.DefinitionId);
        foreach (var item in Data.Groups.SelectMany(g => g.Items))
        {
            if (posted.TryGetValue(item.DefinitionId, out var value))
            {
                item.RawValue = value.RawValue;
                item.Choices = value.Choices;
                // Kayıt listesinde de yazılan satırlar formda kalır (kaynak bilgisi yeni satırda yoktur).
                item.Records = value.Records.Select(cells => new FirmDataRecordDto { Cells = cells }).ToList();
            }
        }
    }

    /// <summary>Hata kodunun metnini, istisnanın taşıdığı değerlerle ({Name}, {Max}…) doldurur.</summary>
    private string Localize(BusinessException ex)
    {
        var text = L[ex.Code!].Value;
        foreach (var key in ex.Data.Keys)
        {
            text = text.Replace("{" + key + "}", ex.Data[key]?.ToString());
        }
        return text;
    }
}
