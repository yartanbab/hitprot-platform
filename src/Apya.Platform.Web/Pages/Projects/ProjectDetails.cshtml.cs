using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using TaskDto = Apya.Platform.Tasks.TaskDto;
using Microsoft.AspNetCore.Authorization;
using Apya.Platform.Permissions;
using Apya.Platform.Settings;
using Apya.Platform.Shell;
using Volo.Abp.Settings;

namespace Apya.Platform.Web.Pages.Projects;

/// <summary>
/// ARCH-W-002: Tüm hesaplama mantığı IProjectAppService.GetDetailAsync'e taşındı.
/// Bu PageModel artık yalnızca DTO bağlar — business logic yok.
/// View ile geriye dönük uyum için scalar shim property'leri korunuyor.
/// </summary>
[Authorize(PlatformPermissions.Projects.Default)]
public class ProjectDetailsModel : PlatformPageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid Id { get; set; }

    public ProjectDto? Project { get; set; }
    public List<TaskDto> Tasks { get; set; } = new();

    public int AiRiskScore { get; set; }
    public string AiRiskMessage { get; set; } = string.Empty;
    public string AiRiskColor { get; set; } = "success";

    public string TenantName { get; set; } = string.Empty;
    public bool IsInternalProject { get; set; } = true;
    public string CurrencySymbol { get; set; } = "₺";

    public int RemainingDays { get; set; }
    public int TotalProjectDays { get; set; }
    public int TimeUsagePercent { get; set; }
    public string TimeHealthColor { get; set; } = "success";
    public string TimeHealthLabel { get; set; } = "Saglam";
    public bool TimeNotStarted { get; set; }

    /// <summary>
    /// Konsolun "Finans" sekmesi. Finans çatısıyla AYNI servisten beslenir —
    /// iki ekranın rakamı ayrışmasın. Bütçe yetkisi yoksa null kalır ve sekme
    /// hiç basılmaz.
    /// </summary>
    public Apya.Platform.ProjectBudgets.Dtos.ProjectBudgetOverviewDto? Budget { get; set; }

    /// <summary>Finans panelinin "Görev harcamaları" bölümü (PR-3b) — Budget ile
    /// aynı yetki kapısından geçer; Budget null ise hiç istenmez.</summary>
    public Apya.Platform.ProjectBudgets.Dtos.ProjectExpensePanelDto? ExpensePanel { get; set; }

    public decimal BudgetSpent { get; set; }
    public int BudgetPercent { get; set; }

    /// <summary>Konsol 8. adım: proje ekibi. Şeritteki facepile artık bunu gösterir.</summary>
    public List<ProjectMemberDto> Members { get; set; } = new();

    /// <summary>
    /// DOC-02 · Proje hibeden doğduysa kaynağı başvuru. Hibe yetkisi (ya da modülü)
    /// olmayan kullanıcıda null kalır ve şeritte hiçbir şey basılmaz.
    /// </summary>
    public Apya.Platform.Grants.Dtos.GrantProjectOriginDto? GrantOrigin { get; set; }

    /// <summary>Kaynak başvurunun evrakı; Belgeler sekmesinde salt okunur listelenir.</summary>
    public List<Apya.Platform.Grants.Dtos.GrantProjectDocumentDto> GrantDocuments { get; set; } = new();

    /// <summary>
    /// PRJ-09 · Kapanmamış risk sayısı; kimlik şeridindeki rozet risk kütüğüne (zaman çizelgesi
    /// sayfası) götürür. Kütüğü açamayacak kullanıcıda ya da açık risk yokken null/0 kalır, rozet basılmaz.
    /// </summary>
    public int? OpenRiskCount { get; set; }

    /// <summary>PRJ-08 · Göstergeler sekmesi. Görme izni yoksa null kalır ve sekme basılmaz.</summary>
    public System.Collections.Generic.List<Apya.Platform.Projects.ProjectIndicatorDto>? Indicators { get; set; }
    public bool CanManageIndicators { get; set; }

    /// <summary>
    /// Host bir kurumun projesini kiracılar üstü görünümle açtı: görev yazma uçları kurum filtresinden
    /// geçtiği için proje "bulunamadı" sayılır. Sayfa bu durumda görevler için salt okunurdur (karar 2026-12-05).
    /// </summary>
    public bool IsHostViewingTenantProject => CurrentTenant.Id == null && Project?.TenantId != null;

    /// <summary>
    /// Kullanıcının BU PROJE için açık sekmeleri ("project:{id}" scope'u) —
    /// HAM JSON, sayfaya olduğu gibi basılır ve ProjectDetails.js ayrıştırır.
    /// Sekmeler sayfayla gelir (ayrı istek yok) — gerekçe Tasks/Index.cshtml.cs.
    /// BOŞ = kullanıcı düzene hiç dokunmamış → istemci varsayılanı kurar.
    /// </summary>
    public string BoardTabsJson { get; private set; } = string.Empty;

    private readonly IProjectAppService _projectAppService;
    private readonly Apya.Platform.ProjectBudgets.IProjectBudgetAppService _projectBudgetAppService;
    private readonly IProjectMemberAppService _projectMemberAppService;
    private readonly ISettingProvider _settingProvider;
    private readonly Apya.Platform.Grants.IGrantProjectOriginAppService _grantProjectOrigin;

    public ProjectDetailsModel(
        IProjectAppService projectAppService,
        IProjectMemberAppService projectMemberAppService,
        Apya.Platform.ProjectBudgets.IProjectBudgetAppService projectBudgetAppService,
        ISettingProvider settingProvider,
        Apya.Platform.Grants.IGrantProjectOriginAppService grantProjectOrigin)
    {
        _projectAppService = projectAppService;
        _projectMemberAppService = projectMemberAppService;
        _projectBudgetAppService = projectBudgetAppService;
        _settingProvider = settingProvider;
        _grantProjectOrigin = grantProjectOrigin;
    }

    public async Task OnGetAsync()
    {
        var detail = await _projectAppService.GetDetailAsync(Id);

        Project = detail;
        Tasks = detail.Tasks;

        AiRiskScore = detail.AiRiskScore;
        AiRiskMessage = detail.AiRiskMessage;
        AiRiskColor = detail.AiRiskColor;

        TenantName = detail.TenantDisplayName;
        IsInternalProject = detail.IsInternalProject;
        CurrencySymbol = detail.CurrencySymbol;

        RemainingDays = detail.RemainingDays;
        TotalProjectDays = detail.TotalProjectDays;
        TimeUsagePercent = detail.TimeUsagePercent;
        TimeHealthColor = detail.TimeHealthColor;
        TimeHealthLabel = detail.TimeHealthLabel;
        TimeNotStarted = detail.TimeNotStarted;

        // Yetkisi olmayan kullanıcıda sessizce atlanır; sekme ve bütçe çubuğu basılmaz.
        try { Budget = await _projectBudgetAppService.GetOverviewAsync(Id); }
        catch (Volo.Abp.Authorization.AbpAuthorizationException) { Budget = null; }

        if (Budget != null)
        {
            // Aynı yetki kapısı (ViewBudget) — Budget geldiyse bu da gelir.
            ExpensePanel = await _projectBudgetAppService.GetExpensePanelAsync(Id);
        }

        // Şeritteki "Bütçe" çubuğu, Bütçe Durumu modalı ve Finans çatısı AYNI
        // hesaptan beslensin: onaylanan bütçe (kalem + revizyon), Project.TotalBudget
        // değil. Çubuk zaten yüklü olan özeti kullanır, ek sorgu açmaz.
        BudgetSpent = Budget?.SpentAmount ?? 0m;
        BudgetPercent = Budget?.BudgetUsagePercent ?? 0;

        Members = await _projectMemberAppService.GetListByProjectAsync(Id);

        // Bütçe ile aynı desen: yetkisi olmayan kullanıcıda sessizce atlanır.
        try { GrantOrigin = await _grantProjectOrigin.GetByProjectAsync(Id); }
        catch (Volo.Abp.Authorization.AbpAuthorizationException) { GrantOrigin = null; }

        // Evrak listesi yalnız evrakı olan hibe projesinde çekilir; aynı hibe izniyle okunur.
        if (GrantOrigin is { DocumentCount: > 0 })
        {
            GrantDocuments = await _grantProjectOrigin.GetDocumentsByProjectAsync(Id);
        }

        // Rozetin hedefi (zaman çizelgesi sayfası) belge izni ister: izni olmayana köprü de basılmaz.
        // Host bağlamında kiracı projesi bu servisten görünmez (EntityNotFound): sayfa düşmez, rozet çıkmaz.
        if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Documents.Default))
        {
            try
            {
                OpenRiskCount = await LazyServiceProvider
                    .LazyGetRequiredService<Apya.Platform.Documents.IProjectTimelineAppService>()
                    .GetOpenRiskCountAsync(Id);
            }
            catch (Volo.Abp.Authorization.AbpAuthorizationException) { OpenRiskCount = null; }
            catch (Volo.Abp.Domain.Entities.EntityNotFoundException) { OpenRiskCount = null; }
        }

        // Bütçe ile aynı desen: görme izni yoksa sessizce atlanır, sekme basılmaz.
        try
        {
            Indicators = await LazyServiceProvider
                .LazyGetRequiredService<Apya.Platform.Projects.IProjectIndicatorAppService>()
                .GetListAsync(Id);
        }
        catch (Volo.Abp.Authorization.AbpAuthorizationException) { Indicators = null; }

        CanManageIndicators = Indicators != null
            && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageIndicators);

        BoardTabsJson = ShellBoardTabsSetting.ExtractScopeJson(
            await _settingProvider.GetOrNullAsync(PlatformSettings.Shell.BoardTabs),
            ShellBoardTabsSetting.ProjectScope(Id));
    }
}
