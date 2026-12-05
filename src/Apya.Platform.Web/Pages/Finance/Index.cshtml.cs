using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Apya.Platform.Expenses;
using Apya.Platform.ExchangeRates;
using Apya.Platform.Incomes;
using Apya.Platform.Invoices;
using Apya.Platform.Invoices.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Web.Pages.Shared;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Apya.Platform.Web.Pages.Finance;

/// <summary>
/// Finans tek çatısı — proje bağlamı + bağlam şablonuna göre değişen sekme seti.
///
/// Sayfanın omurgası sunucu taraflıdır: proje ve sekme seçimi query string'te
/// taşınır (<c>?projectId=…&amp;tab=…</c>), her sekme kendi verisini YALNIZ aktifken
/// yükler. Böylece bağlantı paylaşılabilir, geri tuşu çalışır ve pasif sekmelerin
/// sorgusu hiç koşmaz.
///
/// Her kaynak kendi app service'i üzerinden çekilir (yetki/tenant filtresi
/// korunur); yetkisi olmayan kaynak atlanır AMA panel onu "kayıt yok" değil
/// "görme yetkiniz yok" diye çizer (…Locked bayrakları); hiçbir finans izni
/// yoksa sayfa 403 (<see cref="FinanceContext.PageAnyOfPermissions"/>).
/// </summary>
[Authorize]
public class IndexModel : AbpPageModel
{
    private const int MaxPerSource = 100;
    /// <summary>F-05 · Excel çıktısında kaynak başına okunan kayıt (ABP sayfa üst sınırı).</summary>
    private const int ExportMaxPerSource = 1000;
    private const int MaxTransactionsShown = 12;
    private const int MaxProjects = 1000;

    private readonly IExpenseAppService _expenseAppService;
    private readonly IIncomeEntryAppService _incomeAppService;
    private readonly IInvoiceAppService _invoiceAppService;
    private readonly ICashAccountAppService _cashAccountAppService;
    private readonly ICashMovementAppService _cashMovementAppService;
    private readonly IExchangeRateAppService _exchangeRateAppService;
    private readonly IProjectAppService _projectAppService;
    private readonly IProjectBudgetAppService _projectBudgetAppService;
    private readonly IProjectFxAppService _projectFxAppService;
    private readonly Apya.Platform.Documents.IDocumentMatchingAppService _matchingAppService;
    private readonly Apya.Platform.Documents.IComplianceAppService _complianceAppService;
    private readonly Apya.Platform.Documents.IDeliveryPackageAppService _deliveryPackageAppService;

    /// <summary>Seçili proje; boş = "Tüm projeler" (portföy).</summary>
    [BindProperty(SupportsGet = true)]
    public Guid? ProjectId { get; set; }

    /// <summary>Aktif sekmenin kodu; geçersiz/boşsa şablonun ilk sekmesine düşer.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    public List<ProjectDto> Projects { get; private set; } = new();
    public ProjectDto? SelectedProject { get; private set; }
    public FinanceContextTemplate Template { get; private set; } = FinanceContextTemplate.Corporate;
    public List<FinanceTabDefinition> Tabs { get; private set; } = new();
    public string ActiveTab { get; private set; } = FinanceContext.TabOverview;

    /// <summary>
    /// Proje seçiliyken bütçe/fonlama özeti — "Genel", "Bütçe kalemleri" ve
    /// "Dilimler" sekmelerinin ortak kaynağı. Portföyde ya da bütçe görme yetkisi
    /// yoksa null.
    /// </summary>
    public ProjectBudgetOverviewDto? Budget { get; private set; }

    /// <summary>
    /// "Tüm projeler" seçiliyken portföy tablosu (tasarım 2d). Proje seçiliyken
    /// ya da bütçe görme yetkisi yokken null — panel hiç basılmaz.
    /// </summary>
    public ProjectPortfolioDto? Portfolio { get; private set; }

    /// <summary>
    /// "Bütçe kalemleri" sekmesinin kırılımı (tasarım 4b): boş = düz kalem listesi,
    /// "kalem-gorev" / "gorev-kalem" = matris. URL'de taşınır, kayıtlı bağlantı kırılmasın.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? Breakdown { get; set; }

    /// <summary>Matris verisi; yalnız kırılım seçiliyken yüklenir.</summary>
    public BudgetLineTaskMatrixDto? Matrix { get; private set; }

    /// <summary>"Dilimler &amp; kesintiler" sekmesinin verisi.</summary>
    public List<FundingTrancheDto> Tranches { get; private set; } = new();

    /// <summary>"Kur köprüsü" sekmesinin verisi; yetki/donör yoksa null.</summary>
    public ProjectFxBridgeDto? FxBridge { get; private set; }

    /// <summary>"Gelir-Gider" sekmesinin birleşik kayıt listesi.</summary>
    public List<LedgerRow> LedgerRows { get; private set; } = new();

    /// <summary>Gelir-Gider süzgeçlerinin seçenekleri (kalem/kasa adları).</summary>
    public List<(Guid Id, string Name)> LedgerLineOptions { get; private set; } = new();
    public List<(Guid Id, string Name)> LedgerAccountOptions { get; private set; } = new();

    /// <summary>Gelir-Gider tablosundaki donör kolonu; proje donörsüzse null (kolon basılmaz).</summary>
    public string? LedgerDonorCurrency { get; private set; }

    /// <summary>
    /// FUX-01 · Gelir-Gider sekmesinde kayıt penceresi doğrudan açılabilir mi. Pencere oluşturma
    /// iznini ister; yalnız okuma izni olan kullanıcıya düğme değil eski bağlantı basılır
    /// (yasak pencereye açılan düğme olmasın).
    /// </summary>
    public bool CanCreateIncome { get; private set; }

    /// <inheritdoc cref="CanCreateIncome"/>
    public bool CanCreateExpense { get; private set; }

    /// <summary>
    /// DOC-08 · Gelir satırına belge bağlanabilir mi: gelir düzenleme + belge görme izni ve seçili
    /// proje (belgeler projeden seçilir).
    /// </summary>
    public bool CanLinkIncomeDocuments { get; private set; }

    /// <summary>DOC-08 · Belge izni var mı — "belgesiz tahsilat" notu yalnız o zaman anlamlıdır.</summary>
    public bool CanSeeDocuments { get; private set; }

    /// <summary>Gelir-Gider süzgeci: "gelir" | "gider" | boş.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Kind { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? LineId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? AccountId { get; set; }

    /// <summary>
    /// F-05 · Gelir-Gider dönemi: "bu-ay" | "gecen-ay" | "bu-ceyrek" | "bu-yil" | "proje" | "ozel" | boş
    /// (tüm zamanlar). "ozel" aralığı <see cref="From"/>/<see cref="To"/> ile gelir. Süzgeç gelir ve
    /// gider servislerine iletilir; dip toplam yalnız dönem seçiliyken "dönem toplamı" der.
    /// </summary>
    [BindProperty(SupportsGet = true)]
    public string? Period { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    /// <summary>Çözülmüş dönemin ilk günü; dönem yoksa ya da başı açıksa null.</summary>
    public DateTime? PeriodStart { get; private set; }

    /// <summary>Çözülmüş dönemin son günü (dahil); dönem yoksa ya da sonu açıksa null.</summary>
    public DateTime? PeriodEnd { get; private set; }

    /// <summary>Dönem süzgeci etkin mi: dip toplam "dönem toplamı" der, donör tarih denetimi kısmi sayılır.</summary>
    public bool LedgerPeriodActive => PeriodStart.HasValue || PeriodEnd.HasValue;

    /// <summary>Kırılım anahtarı matris yönlerinden birinde mi.</summary>
    public bool IsMatrixBreakdown
        => Breakdown == "kalem-gorev" || Breakdown == "gorev-kalem";

    /// <summary>Bütçe yazma yetkisi — ekleme/düzenleme düğmeleri buna bakar.</summary>
    public bool CanEditBudget { get; private set; }

    /// <summary>Proje düzenleme ekranına bağlantı basılır mı (o sayfa Projects.Edit ister).</summary>
    public bool CanEditProject { get; private set; }

    /* ─── "Belgeler" sekmesi (5a/5b/5c) ────────────────────────────────
       Belge deposu KURULMAZ: veri mevcut doküman modülünün servislerinden
       gelir, ekran yalnız finans bağlamıyla süzülmüş özeti gösterir. */

    /// <summary>Belgesiz harcama / harcamasız belge tahtası; yetki yoksa null.</summary>
    public Apya.Platform.Documents.MatchingBoardDto? DocumentBoard { get; private set; }

    /// <summary>Belgesiz harcamanın bütçe kalemi bazında kırılımı — finansın kendi sorusu.</summary>
    public List<UndocumentedByLine> UndocumentedLines { get; private set; } = new();

    /// <summary>Kontrol listesi özeti (kurum uygunluğu); paket uygulanmamışsa boş.</summary>
    public Apya.Platform.Documents.ComplianceOverviewDto? Compliance { get; private set; }

    /// <summary>Projenin teslim paketleri ve her birinin son kontrol sonucu.</summary>
    public List<DeliveryRow> DeliveryPackages { get; private set; } = new();

    /* ─── "Donör & raporlama" sekmesi (tasarım 2a) ───────────────────── */

    /// <summary>
    /// Uygunluk denetiminin bulguları; her satır GERÇEK bir sayıya dayanır ya da denetlenemeyen
    /// başlıktır (<see cref="EligibilityFinding.Unverified"/>). Boşsa üç başlık da GERÇEKTEN temizdir.
    /// </summary>
    public List<EligibilityFinding> EligibilityFindings { get; private set; } = new();

    /// <summary>Donör raporunun teslim paketleri (dönem + durum).</summary>
    public List<Apya.Platform.Documents.DeliveryPackageDto> DonorPackages { get; private set; } = new();

    /// <summary>Teslim paketleri okunamadı: "paket yok" denmez, Teslimler (403) bağlantısı çıkmaz.</summary>
    public bool DonorPackagesLocked { get; private set; }

    /// <summary>Gelir-Gider kaynaklarından biri <see cref="MaxPerSource"/> kesiğine takıldı (TotalCount &gt; okunan).</summary>
    public bool LedgerTruncated { get; private set; }

    public class EligibilityFinding
    {
        public string Tone { get; set; } = "neutral";
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
        public string? Url { get; set; }

        /// <summary>
        /// Denetlenemeyen başlık (FIN-07): sayı ve tutar YOK, çünkü sayılmadı.
        /// <see cref="EligibilityFindings"/>'e girdiği için panelin olumlu özeti yapısal olarak basılamaz.
        /// </summary>
        public bool Unverified { get; set; }
    }

    public List<TransactionRow> Transactions { get; private set; } = new();
    public List<AccountSummary> Accounts { get; private set; } = new();
    public decimal TotalBalanceTry { get; private set; }
    public int DistinctCurrencyCount { get; private set; }

    /* ─── "Okunamadı" ≠ "yok" (ROL-06) ────────────────────────────────
       Yetkisi (rol izni, paket tavanı ya da kapalı özellik) olmayan kaynak
       boş gelir; panel bunu "kayıt yok" diye ÇİZEMEZ. Bayrak panel başına:
       her panelin sorusu farklı (liste mi, toplam mı). */

    /// <summary>"Son İşlemler"in denenen kaynaklarının HEPSİ okunamadı.</summary>
    public bool TransactionsLocked { get; private set; }

    /// <summary>Bir kısmı okunamadı: boş liste yalnız "görebildiklerinizde yok" diyebilir.</summary>
    public bool TransactionsPartiallyLocked { get; private set; }

    /// <summary>Kasa/banka listesi ya da bakiyesi okunamadı (hesaplar ve toplam gösterilmez).</summary>
    public bool AccountsLocked { get; private set; }

    /// <summary>Kurlar okunamadı: ₺ dışındaki hesaplar toplama katılamadı.</summary>
    public bool RatesLocked { get; private set; }

    /// <summary>Gelir-Gider: gelir kaynağı denendi ve okunamadı (denenmeyen taraf kilitli sayılmaz).</summary>
    public bool IncomesLocked { get; private set; }

    /// <summary>Gelir-Gider: gider kaynağı denendi ve okunamadı.</summary>
    public bool ExpensesLocked { get; private set; }

    /// <summary>
    /// Host hesabıyla ("Hesabına Gir" kullanılmadan) bir KİRACININ projesi seçili. Proje seçici ile
    /// bütçe/kur servisleri kiracı süzgecini kapatır; gelir, gider, fatura, kasa ve belge servisleri
    /// kapatmaz — kiracının kayıtları bu bağlamda boş küme gelir (hesap listesi host'un kendi hesapları
    /// olurdu, uygunluk servisi projeyi bulamayıp sayfayı hataya düşürürdü). Boş küme "kayıt yok" diye
    /// ÇİZİLEMEZ (FIN-07): işlem ve hesap panelleri ile Gelir-Gider, Faturalar, Kasa ve Belgeler
    /// sekmeleri sorgu atmadan <see cref="HostScopeState"/> basar; donör denetimi aynı bayrakla
    /// denetlenemedi satırı üretir.
    /// </summary>
    public bool HostScope { get; private set; }

    /// <summary>
    /// Host kapsamında panelin yerine basılan durum — tek kaynak: metin ve kültürden bağımsız
    /// <c>data-apya-state="host-scope"</c> kancası (test ve canlı doğrulama anahtarı).
    /// </summary>
    public EmptyStateModel HostScopeState => new()
    {
        Variant = EmptyStateVariant.Locked,
        Kind = "host-scope",
        Title = L["Finance:Locked:HostScope"].Value
    };

    public IndexModel(
        IExpenseAppService expenseAppService,
        IIncomeEntryAppService incomeAppService,
        IInvoiceAppService invoiceAppService,
        ICashAccountAppService cashAccountAppService,
        ICashMovementAppService cashMovementAppService,
        IExchangeRateAppService exchangeRateAppService,
        IProjectAppService projectAppService,
        IProjectBudgetAppService projectBudgetAppService,
        IProjectFxAppService projectFxAppService,
        Apya.Platform.Documents.IDocumentMatchingAppService matchingAppService,
        Apya.Platform.Documents.IComplianceAppService complianceAppService,
        Apya.Platform.Documents.IDeliveryPackageAppService deliveryPackageAppService)
    {
        _expenseAppService = expenseAppService;
        _incomeAppService = incomeAppService;
        _invoiceAppService = invoiceAppService;
        _cashAccountAppService = cashAccountAppService;
        _cashMovementAppService = cashMovementAppService;
        _exchangeRateAppService = exchangeRateAppService;
        _projectAppService = projectAppService;
        _projectBudgetAppService = projectBudgetAppService;
        _projectFxAppService = projectFxAppService;
        _matchingAppService = matchingAppService;
        _complianceAppService = complianceAppService;
        _deliveryPackageAppService = deliveryPackageAppService;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        // Hiçbir finans izni yoksa sayfa anlamsız bir kilit panosuna döner → 403 (tam sayfa
        // gezinmesinde erişim reddi sayfası). POST işleyicileri kendi servis izinleriyle kalır.
        if (!await AuthorizationService.IsGrantedAnyAsync(FinanceContext.PageAnyOfPermissions))
        {
            return Forbid();
        }

        await LoadProjectContextAsync();
        await LoadTabsAsync();

        // FIN-15: bütçe yazma = ManageBudget ya da Projects.Edit (tek kaynak: BudgetWritePermission).
        CanEditBudget = await Apya.Platform.ProjectBudgets.BudgetWritePermission.IsGrantedAsync(AuthorizationService);
        CanEditProject = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.Edit);
        CanCreateIncome = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Incomes.Create);
        CanCreateExpense = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Expenses.Create);
        CanSeeDocuments = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Documents.Default);
        CanLinkIncomeDocuments = CanSeeDocuments
            && ProjectId.HasValue
            && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Incomes.Edit);

        // Sekme başına yükleme: pasif sekmenin sorgusu hiç koşmaz.
        if (ActiveTab == FinanceContext.TabOverview)
        {
            await LoadAccountsAsync();
            await LoadTransactionsAsync();
            await LoadBudgetAsync();

            // Portföy YALNIZ proje seçilmemişken: tek proje bağlamında zaten
            // o projenin özeti var, tüm projeleri okumak boşuna sorgu olurdu.
            if (SelectedProject == null)
            {
                await TryAddAsync(async () => Portfolio = await _projectBudgetAppService.GetPortfolioAsync());
            }
        }
        else if (ActiveTab == FinanceContext.TabCash)
        {
            await LoadAccountsAsync();
        }
        else if (ActiveTab == FinanceContext.TabBudgetLines)
        {
            await LoadBudgetAsync();

            // Matris yalnız istendiğinde okunur; düz listede üç sorgu boşuna koşmasın.
            if (SelectedProject != null && IsMatrixBreakdown)
            {
                await TryAddAsync(async () =>
                    Matrix = await _projectBudgetAppService.GetLineTaskMatrixAsync(SelectedProject.Id));
            }
        }
        else if (ActiveTab == FinanceContext.TabTranches)
        {
            await LoadBudgetAsync();
            if (SelectedProject != null)
            {
                await TryAddAsync(async () =>
                    Tranches = await _projectBudgetAppService.GetTranchesAsync(SelectedProject.Id));
            }
        }
        else if (ActiveTab == FinanceContext.TabLedger)
        {
            await LoadLedgerAsync();
        }
        else if (ActiveTab == FinanceContext.TabFxBridge && SelectedProject != null)
        {
            await TryAddAsync(async () =>
                FxBridge = await _projectFxAppService.GetBridgeAsync(SelectedProject.Id));
        }
        else if (ActiveTab == FinanceContext.TabDocuments && SelectedProject != null)
        {
            await LoadDocumentsAsync();
        }
        else if (ActiveTab == FinanceContext.TabDonor && SelectedProject != null)
        {
            await LoadBudgetAsync();
            await LoadLedgerAsync();
            await TryAddAsync(async () =>
                FxBridge = await _projectFxAppService.GetBridgeAsync(SelectedProject.Id));
            await LoadDonorReportingAsync();
        }

        return Page();
    }

    /// <summary>
    /// "Gelir-Gider": gelir ve gider kayıtları TEK tabloda. Fatura buraya
    /// GİRMEZ — kendi sekmesi var ve iki yerde göstermek aynı parayı iki kez
    /// saydırırdı (Genel'deki "Son İşlemler" listesindeki çift sayım kuralıyla aynı).
    /// </summary>
    private async Task LoadLedgerAsync(int maxPerSource = MaxPerSource)
    {
        // Host kapsamı: kiracının gelir/gider kayıtları bu bağlamda boş küme gelir — sorgu atılmaz
        // (Gelir-Gider sekmesi HostScopeState basar; donör tarih denetimi denetlenemedi satırı üretir).
        if (HostScope)
        {
            return;
        }

        (PeriodStart, PeriodEnd) = ResolveLedgerPeriod();
        // Servis bitişi "<=" ile karşılaştırır: saatli kayıt son günden düşmesin diye günün sonu verilir.
        var periodEndInclusive = PeriodEnd?.AddDays(1).AddTicks(-1);

        var accountNames = new Dictionary<Guid, string>();
        await TryAddAsync(async () =>
        {
            var accounts = await _cashAccountAppService.GetListAsync(
                new GetCashAccountsInput { MaxResultCount = 1000 });
            foreach (var a in accounts.Items)
            {
                accountNames[a.Id] = $"{a.Name} ({a.Currency})";
            }
        });

        var lineNames = new Dictionary<Guid, string>();
        if (SelectedProject != null)
        {
            await TryAddAsync(async () =>
            {
                var lines = await _projectBudgetAppService.GetLinesAsync(SelectedProject.Id);
                foreach (var l in lines)
                {
                    lineNames[l.Id] = string.IsNullOrWhiteSpace(l.Code) ? l.Name : $"{l.Code} · {l.Name}";
                }
            });
        }

        // Donör kolonu yalnız projenin donör defteri varsa basılır.
        if (SelectedProject != null)
        {
            await TryAddAsync(async () =>
                LedgerDonorCurrency = (await _projectFxAppService.GetPolicyAsync(SelectedProject.Id)).DonorCurrency);
        }

        var rows = new List<LedgerRow>();

        if (Kind != "gider")
        {
            IncomesLocked = !await TryAddAsync(async () =>
            {
                var page = await _incomeAppService.GetListAsync(new GetIncomeEntriesInput
                {
                    MaxResultCount = maxPerSource,
                    ProjectId = ProjectId,
                    CashAccountId = AccountId,
                    FromDate = PeriodStart,
                    ToDate = periodEndInclusive,
                    Sorting = "IncomeDate desc"
                });
                if (page.TotalCount > page.Items.Count)
                {
                    LedgerTruncated = true;
                }

                foreach (var x in page.Items)
                {
                    rows.Add(new LedgerRow
                    {
                        Id = x.Id,
                        IsInflow = true,
                        Date = x.IncomeDate,
                        Title = x.Title,
                        CategoryLabel = CategoryLabels.ForIncome(x.Category),
                        BudgetLineId = x.BudgetLineId,
                        BudgetLineName = NameOf(lineNames, x.BudgetLineId),
                        CashAccountName = NameOf(accountNames, x.CashAccountId),
                        Amount = x.Amount,
                        Currency = x.Currency,
                        BookAmount = x.BookAmount,
                        DonorAmount = x.DonorAmount,
                        RateLocked = x.RateLocked,
                        Url = "/Incomes",
                        Documents = x.Documents
                    });
                }
            });
        }

        if (Kind != "gelir")
        {
            ExpensesLocked = !await TryAddAsync(async () =>
            {
                var page = await _expenseAppService.GetListAsync(new GetExpensesInput
                {
                    MaxResultCount = maxPerSource,
                    ProjectId = ProjectId,
                    CashAccountId = AccountId,
                    FromDate = PeriodStart,
                    ToDate = periodEndInclusive,
                    Sorting = "ExpenseDate desc"
                });
                if (page.TotalCount > page.Items.Count)
                {
                    LedgerTruncated = true;
                }

                foreach (var x in page.Items)
                {
                    rows.Add(new LedgerRow
                    {
                        Id = x.Id,
                        IsInflow = false,
                        Date = x.ExpenseDate,
                        Title = x.Title,
                        CategoryLabel = CategoryLabels.ForExpense(x.Category),
                        BudgetLineId = x.BudgetLineId,
                        BudgetLineName = NameOf(lineNames, x.BudgetLineId),
                        CashAccountName = NameOf(accountNames, x.CashAccountId),
                        Amount = x.Amount,
                        Currency = x.Currency,
                        BookAmount = x.BookAmount,
                        DonorAmount = x.DonorAmount,
                        RateLocked = x.RateLocked,
                        Url = "/Expenses",
                        Documents = x.Documents
                    });
                }
            });
        }

        // Kalem süzgeci bellekte: gelir/gider uçlarında BudgetLineId filtresi yok
        // ve sırf bunun için iki app service sözleşmesini genişletmek, sayfalı
        // sonuç üzerinde çalışan bir süzgeç için gereğinden fazla olurdu.
        if (LineId.HasValue)
        {
            rows = rows.Where(r => r.BudgetLineId == LineId.Value).ToList();
        }

        LedgerRows = rows.OrderByDescending(r => r.Date).ToList();
        LedgerLineOptions = lineNames.Select(kv => (kv.Key, kv.Value)).OrderBy(x => x.Value).ToList();
        LedgerAccountOptions = accountNames.Select(kv => (kv.Key, kv.Value)).OrderBy(x => x.Value).ToList();
    }

    /// <summary>
    /// Bütçe özeti. Yetkisi olmayan kullanıcıda sessizce atlanır (TryAddAsync) —
    /// "Genel" sekmesi bütçe bloğu olmadan da anlamlıdır.
    /// </summary>
    private async Task LoadBudgetAsync()
    {
        if (SelectedProject == null)
        {
            return;
        }

        await TryAddAsync(async () =>
            Budget = await _projectBudgetAppService.GetOverviewAsync(SelectedProject.Id));
    }

    /// <summary>
    /// Proje listesi + seçili proje + şablon. Projeleri görme yetkisi yoksa
    /// seçici hiç basılmaz; sayfa portföy (proje bağlamsız) kipinde açılır.
    /// </summary>
    private async Task LoadProjectContextAsync()
    {
        await TryAddAsync(async () =>
        {
            var result = await _projectAppService.GetListAsync(
                new PagedAndSortedResultRequestDto { MaxResultCount = MaxProjects, Sorting = "Name asc" });
            Projects = result.Items.ToList();
        });

        if (ProjectId.HasValue)
        {
            SelectedProject = Projects.FirstOrDefault(p => p.Id == ProjectId.Value);

            // Listede yoksa (silinmiş/yetkisiz) seçim düşürülür — 404 yerine portföy.
            if (SelectedProject == null)
            {
                ProjectId = null;
            }
        }

        Template = FinanceContext.Resolve(SelectedProject?.CategorySystemKey);
        HostScope = CurrentTenant.Id == null && SelectedProject?.TenantId != null;
    }

    /// <summary>
    /// Şablonun sekme setini izne göre süzer ve aktif sekmeyi çözer.
    /// Gelen <see cref="Tab"/> süzülmüş sette yoksa ilk sekmeye düşülür — böylece
    /// yetkisi olmayan sekmeye bağlantıyla girilemez.
    /// </summary>
    private async Task LoadTabsAsync()
    {
        var tabs = new List<FinanceTabDefinition>();
        foreach (var tab in FinanceContext.TabsFor(Template))
        {
            if (await IsTabGrantedAsync(tab))
            {
                tabs.Add(tab);
            }
        }

        Tabs = tabs;
        ActiveTab = tabs.Any(t => string.Equals(t.Code, Tab, StringComparison.Ordinal))
            ? Tab!
            : tabs.FirstOrDefault()?.Code ?? FinanceContext.TabOverview;
    }

    private async Task<bool> IsTabGrantedAsync(FinanceTabDefinition tab)
    {
        if (tab.AnyOfPermissions.Length == 0)
        {
            return true;
        }

        foreach (var permission in tab.AnyOfPermissions)
        {
            if (await AuthorizationService.IsGrantedAsync(permission))
            {
                return true;
            }
        }

        return false;
    }

    private async Task LoadTransactionsAsync()
    {
        // Host kapsamı: kiracının işlemleri bu bağlamda boş küme gelir — sorgu atılmaz, panel
        // "Henüz işlem yok" yerine HostScopeState basar.
        if (HostScope)
        {
            return;
        }

        var projects = await SafeLookupAsync(async () =>
            (await _invoiceAppService.GetProjectLookupAsync()).Items.ToDictionary(x => x.Id, x => x.Name));
        var customers = await SafeLookupAsync(async () =>
            (await _invoiceAppService.GetCustomerLookupAsync()).Items.ToDictionary(x => x.Id, x => x.Name));

        var rows = new List<TransactionRow>();
        // Kaynak başına okundu mu: hepsi okunamadıysa liste kilitli, bir kısmıysa kısmi.
        var readable = new List<bool>();

        readable.Add(await TryAddAsync(async () =>
        {
            var page = await _incomeAppService.GetListAsync(
                new GetIncomeEntriesInput { MaxResultCount = MaxPerSource, ProjectId = ProjectId });
            foreach (var x in page.Items)
            {
                rows.Add(new TransactionRow
                {
                    Type = TxType.Income,
                    IsInflow = true,
                    Date = x.IncomeDate,
                    Title = x.Title,
                    Amount = x.Amount,
                    Currency = x.Currency,
                    CategoryLabel = CategoryLabels.ForIncome(x.Category),
                    ProjectName = NameOf(projects, x.ProjectId),
                    CustomerName = NameOf(customers, x.CustomerId),
                    Url = TransactionUrl("/Incomes", FinanceContext.TabLedger, x.Id, "gelir")
                });
            }
        }));

        readable.Add(await TryAddAsync(async () =>
        {
            var page = await _expenseAppService.GetListAsync(
                new GetExpensesInput { MaxResultCount = MaxPerSource, ProjectId = ProjectId });
            foreach (var x in page.Items)
            {
                rows.Add(new TransactionRow
                {
                    Type = TxType.Expense,
                    IsInflow = false,
                    Date = x.ExpenseDate,
                    Title = x.Title,
                    Amount = x.Amount,
                    Currency = x.Currency,
                    CategoryLabel = CategoryLabels.ForExpense(x.Category),
                    ProjectName = NameOf(projects, x.ProjectId),
                    CustomerName = NameOf(customers, x.CustomerId),
                    Url = TransactionUrl("/Expenses", FinanceContext.TabLedger, x.Id, "gider")
                });
            }
        }));

        readable.Add(await TryAddAsync(async () =>
        {
            // F-05 · Proje süzgeci sunucuda: son sayfayı bellekte süzmek projenin eski faturalarını düşürüyordu.
            var page = await _invoiceAppService.GetListAsync(new GetInvoicesInput { MaxResultCount = MaxPerSource, ProjectId = ProjectId });
            foreach (var x in page.Items)
            {
                var isSales = x.Direction == InvoiceDirection.Sales;
                rows.Add(new TransactionRow
                {
                    Type = TxType.Invoice,
                    IsInflow = isSales,
                    Date = x.InvoiceDate,
                    Title = string.IsNullOrWhiteSpace(x.InvoiceNumber) ? x.ProjectName : x.InvoiceNumber,
                    Amount = x.TotalAmount,
                    Currency = x.Currency,
                    CategoryLabel = isSales ? "Satış geliri" : "Alış gideri",
                    ProjectName = x.ProjectName,
                    CustomerName = x.CustomerName,
                    Url = TransactionUrl("/Invoices", FinanceContext.TabInvoices, x.Id)
                });
            }
        }));

        // Transferin projesi yoktur — proje seçiliyken listeye hiç girmez.
        if (!ProjectId.HasValue)
        {
            readable.Add(await TryAddAsync(async () =>
            {
                // Yalnızca Transfer kaynaklı hareketler eklenir — Invoice/Expense/Income
                // kaynaklı hareketler zaten kendi listelerinden geldi (çift sayım olmasın).
                var page = await _cashMovementAppService.GetListAsync(new GetCashMovementsInput { MaxResultCount = MaxPerSource });
                foreach (var x in page.Items.Where(m => m.Source == CashMovementSource.Transfer))
                {
                    rows.Add(new TransactionRow
                    {
                        Type = TxType.Transfer,
                        IsInflow = x.Direction == CashMovementDirection.In,
                        Date = x.MovementDate,
                        Title = x.Description ?? "Hesaplar arası transfer",
                        Amount = x.Amount,
                        Currency = "TRY",
                        CategoryLabel = "Transfer",
                        Url = "/CashAccounts"
                    });
                }
            }));
        }

        Transactions = rows.OrderByDescending(r => r.Date).Take(MaxTransactionsShown).ToList();
        TransactionsLocked = readable.All(ok => !ok);
        TransactionsPartiallyLocked = !TransactionsLocked && readable.Any(ok => !ok);
    }

    private async Task LoadAccountsAsync()
    {
        // Host kapsamı: okunacak liste kiracının değil host'un kendi hesapları olurdu — sorgu atılmaz,
        // hesap paneli ve Kasa sekmesi HostScopeState basar ("henüz hesap yok" / "₺0" değil).
        if (HostScope)
        {
            return;
        }

        var accounts = new List<AccountSummary>();

        // Liste (CashAccounts) ve bakiye (CashMovements) FARKLI izin; bakiye izni ilk hesapta
        // düştüğü için kısmi liste birikmez — ikisinden biri yoksa hesaplar kilitli.
        AccountsLocked = !await TryAddAsync(async () =>
        {
            var rows = await CashAccountBalanceLoader.LoadActiveAsync(_cashAccountAppService, _cashMovementAppService);

            accounts.AddRange(rows.Select(r => new AccountSummary
            {
                Id = r.Account.Id,
                Name = r.Account.Name,
                Type = r.Account.Type,
                Currency = r.Account.Currency,
                Iban = r.Account.Iban,
                Balance = r.Balance
            }));
        });

        Accounts = accounts.OrderByDescending(a => a.Balance).ToList();
        DistinctCurrencyCount = accounts.Select(a => a.Currency).Distinct().Count();

        // Toplam try DIŞINDA: kurlar okunamasa da ₺ hesaplar toplanır (ToTry kur bulamayanı 0
        // sayar); panel bunu "yalnız ₺ hesaplar" diye açıkça yazar — sahte ₺0 yok.
        var ratesToTry = new Dictionary<string, decimal>();
        RatesLocked = !await TryAddAsync(async () =>
            ratesToTry = await CurrencyConversionHelper.LoadRatesToTryAsync(_exchangeRateAppService));
        TotalBalanceTry = accounts.Sum(a => CurrencyConversionHelper.ToTry(a.Balance, a.Currency, ratesToTry));
    }

    // ─── Tek tıklık işlemler ───
    // Bunlar için ayrı modal/AJAX katmanı kurulmadı: hepsi tek bir id alıp tek bir
    // çağrı yapıyor ve sonuç sayfanın yeniden render edilmesi. Form POST + redirect
    // en az hareketli eden yol; JS'e bağımlılık da doğurmuyor.

    public async Task<IActionResult> OnPostDeleteLineAsync(Guid lineId)
    {
        await _projectBudgetAppService.DeleteLineAsync(lineId);
        return RedirectToActiveTab();
    }

    public async Task<IActionResult> OnPostDeleteTrancheAsync(Guid trancheId)
    {
        await _projectBudgetAppService.DeleteTrancheAsync(trancheId);
        return RedirectToActiveTab();
    }

    /// <summary>FIN-14: "itiraz sürecinde" işaretini koyar ya da kaldırır.</summary>
    public async Task<IActionResult> OnPostSetTrancheDisputedAsync(Guid trancheId, bool disputed)
    {
        await _projectBudgetAppService.SetDisputedAsync(trancheId, disputed);
        return RedirectToActiveTab();
    }

    public async Task<IActionResult> OnPostRemoveDeductionAsync(Guid deductionId)
    {
        await _projectBudgetAppService.RemoveDeductionAsync(deductionId);
        return RedirectToActiveTab();
    }

    public async Task<IActionResult> OnPostMarkDeductionUnfundedAsync(Guid deductionId)
    {
        await _projectBudgetAppService.MarkDeductionUnfundedAsync(deductionId);
        return RedirectToActiveTab();
    }

    public async Task<IActionResult> OnPostReopenDeductionAsync(Guid deductionId)
    {
        await _projectBudgetAppService.ReopenDeductionAsync(deductionId);
        return RedirectToActiveTab();
    }

    public async Task<IActionResult> OnPostRecalculateFxAsync()
    {
        if (ProjectId.HasValue)
        {
            await _projectFxAppService.RecalculateAsync(ProjectId.Value);
        }

        return RedirectToActiveTab();
    }

    /// <summary>POST sonrası aynı proje + aynı sekmeye döner (PRG).</summary>
    private IActionResult RedirectToActiveTab()
        => RedirectToPage(new { projectId = ProjectId, tab = Tab });

    /// <summary>Sekme bağlantısı — seçili proje korunarak sekme değiştirir.</summary>
    public string TabUrl(string tabCode)
        => ProjectId.HasValue ? $"/Finance?projectId={ProjectId.Value}&tab={tabCode}" : $"/Finance?tab={tabCode}";

    /// <summary>
    /// FUX-05 · "Son İşlemler" satırının gideceği yer. Proje seçiliyken satır modülün
    /// PROJESİZ liste sayfasına gidiyordu: kullanıcı bir projenin son gelirine basıyor,
    /// bütün gelirlerin listesine düşüyor ve aynı kaydı yeniden arıyordu.
    ///
    /// <para>Proje seçiliyse satır bu sayfanın kendi proje bağlamlı sekmesine gider. Sekme bu
    /// kullanıcıya ya da bu şablona kapalıysa (ör. etkinlik şablonunda Fonlama yok) modül
    /// sayfasına düşülür — yasak ya da var olmayan sekmeye bağlantı basılmaz. Proje seçili
    /// değilken korunacak bağlam yoktur; davranış eskisi gibidir.</para>
    ///
    /// <para>Bağlantı kaydın kendisini de taşır: Gelir-Gider tablosunda satırın çapası
    /// (<see cref="LedgerRowAnchor"/>; satır vurgulanır), faturada <c>invoiceId</c> (liste o
    /// faturayı seçili açar — /Invoices sayfası da aynı betiği kullanır). Projesiz gelir ve gider
    /// sayfaları kayda odaklanmayı bilmez; onlara yalın adres gider.</para>
    /// </summary>
    private string TransactionUrl(string moduleUrl, string tabCode, Guid recordId, string? ledgerKind = null)
    {
        var isInvoice = tabCode == FinanceContext.TabInvoices;
        if (!ProjectId.HasValue || Tabs.All(t => t.Code != tabCode))
        {
            return isInvoice ? $"{moduleUrl}?invoiceId={recordId}" : moduleUrl;
        }

        return isInvoice
            ? $"{TabUrl(tabCode)}&invoiceId={recordId}"
            : $"{LedgerUrl(ledgerKind, null, null)}#{LedgerRowAnchor(recordId)}";
    }

    /// <summary>Gelir-Gider satırının çapası; "Son İşlemler" bağlantısı satıra bununla gelir.</summary>
    public static string LedgerRowAnchor(Guid id) => "fin-ledger-" + id;

    /// <summary>
    /// Gelir-Gider süzgeç bağlantısı. Çağıran, süzgecin TAMAMINI verir (kısmi
    /// güncelleme yok) — böylece "şu çipe basınca hangi hâle geçilecek" bağlantıya
    /// bakınca okunur, sayfada gizli durum birikmez.
    /// </summary>
    /// <para>F-05 · Seçili dönem korunur (<paramref name="keepPeriod"/>); "Filtreleri temizle" onu da bırakır.</para>
    public string LedgerUrl(string? kind, Guid? lineId, Guid? accountId, bool keepPeriod = true)
    {
        var q = new List<string> { $"tab={FinanceContext.TabLedger}" };
        if (ProjectId.HasValue) q.Insert(0, $"projectId={ProjectId.Value}");
        if (!string.IsNullOrEmpty(kind)) q.Add($"kind={kind}");
        if (lineId.HasValue) q.Add($"lineId={lineId.Value}");
        if (accountId.HasValue) q.Add($"accountId={accountId.Value}");
        if (keepPeriod && !string.IsNullOrEmpty(Period))
        {
            q.Add($"period={Uri.EscapeDataString(Period)}");
            if (Period == "ozel")
            {
                if (From.HasValue) q.Add($"from={From.Value:yyyy-MM-dd}");
                if (To.HasValue) q.Add($"to={To.Value:yyyy-MM-dd}");
            }
        }
        return "/Finance?" + string.Join("&", q);
    }

    /// <summary>F-05 · Ekrandaki Gelir-Gider süzgeçleriyle (tür, kalem, kasa, dönem) Excel çıktısı.</summary>
    public string LedgerExcelUrl => LedgerUrl(Kind, LineId, AccountId) + "&handler=LedgerExcel";

    /// <summary>
    /// F-05 · Gelir-Gider tablosunun Excel çıktısı: ekrandaki süzgeçler aynen uygulanır, satırlar ve ₺ defter
    /// toplamları ekrandakinin aynısıdır. Kaynak başına en fazla <see cref="ExportMaxPerSource"/> kayıt okunur;
    /// kesilirse, ya da bir kaynağı görme yetkisi yoksa, dosyanın sonuna yazılır.
    /// </summary>
    public async Task<IActionResult> OnGetLedgerExcelAsync()
    {
        if (!await AuthorizationService.IsGrantedAnyAsync(FinanceContext.PageAnyOfPermissions))
        {
            return Forbid();
        }

        await LoadProjectContextAsync();
        CanSeeDocuments = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Documents.Default);
        await LoadLedgerAsync(ExportMaxPerSource);

        string Day(DateTime? d) => d?.ToString("dd.MM.yyyy") ?? "…";
        var scope = SelectedProject?.Name ?? "Tüm projeler";
        var period = LedgerPeriodActive ? $"{Day(PeriodStart)} – {Day(PeriodEnd)}" : "tüm zamanlar";
        var filters = new List<string>();
        if (Kind == "gelir") filters.Add("yalnız gelir");
        if (Kind == "gider") filters.Add("yalnız gider");
        if (LineId.HasValue) filters.Add("kalem: " + LedgerLineOptions.FirstOrDefault(o => o.Id == LineId).Name);
        if (AccountId.HasValue) filters.Add("kasa: " + LedgerAccountOptions.FirstOrDefault(o => o.Id == AccountId).Name);
        var title = $"Gelir-Gider — {scope} — {period}" + (filters.Count > 0 ? " — " + string.Join(", ", filters) : "");

        var notes = new List<string>();
        if (LedgerTruncated)
        {
            notes.Add($"Kaynak başına en fazla {ExportMaxPerSource} kayıt alındı; tüm kayıtlar için dönemi daraltın.");
        }
        if (IncomesLocked)
        {
            notes.Add("Gelir kayıtlarını görme yetkiniz yok; dosyada yer almıyor.");
        }
        if (ExpensesLocked)
        {
            notes.Add("Gider kayıtlarını görme yetkiniz yok; dosyada yer almıyor.");
        }

        var bytes = LedgerExcelExporter.Build(LedgerRows, title, notes, LedgerDonorCurrency, CanSeeDocuments);
        var code = new string((SelectedProject?.Code ?? "tum-projeler").Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Gelir-Gider-{code}.xlsx");
    }

    /// <summary>Seçili projenin bütçe raporu (Excel). Eski /Reports/ProjectBudget sayfasının yerini aldı.</summary>
    public async Task<IActionResult> OnGetBudgetExcelAsync()
    {
        if (!ProjectId.HasValue) return BadRequest();
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget)) return Forbid();

        var s = await _projectBudgetAppService.GetOverviewAsync(ProjectId.Value);
        var bytes = Reports.ReportExporter.ProjectBudgetToExcel(s);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Butce_{s.ProjectName.Replace(" ", "_")}.xlsx");
    }

    /// <summary>Seçili projenin bütçe raporu (PDF).</summary>
    public async Task<IActionResult> OnGetBudgetPdfAsync()
    {
        if (!ProjectId.HasValue) return BadRequest();
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget)) return Forbid();

        var s = await _projectBudgetAppService.GetOverviewAsync(ProjectId.Value);
        var bytes = Reports.ReportExporter.ProjectBudgetToPdf(s, Clock.Now);
        return File(bytes, "application/pdf", $"Butce_{s.ProjectName.Replace(" ", "_")}.pdf");
    }

    /// <summary>F-05 · Dönem seçeneği: öbür süzgeçler korunur, yalnız dönem değişir (boş = tüm zamanlar).</summary>
    public string LedgerPeriodUrl(string? period)
    {
        var url = LedgerUrl(Kind, LineId, AccountId, keepPeriod: false);
        return string.IsNullOrEmpty(period) ? url : $"{url}&period={Uri.EscapeDataString(period)}";
    }

    /// <summary>
    /// F-05 · Dönem anahtarını takvim aralığına çevirir. Bilinmeyen anahtar ve tarihsiz projede "proje"
    /// süzgeç kurmaz; özel aralıkta uçlar ters girildiyse yer değiştirir.
    /// </summary>
    private (DateTime? Start, DateTime? End) ResolveLedgerPeriod()
    {
        if (string.IsNullOrEmpty(Period))
        {
            return (null, null);
        }

        if (Period == "proje")
        {
            return (SelectedProject?.StartDate?.Date, SelectedProject?.EndDate?.Date);
        }

        if (Period == "ozel")
        {
            var from = From?.Date;
            var to = To?.Date;
            return from > to ? (to, from) : (from, to);
        }

        var today = Clock.Now.Date;
        var month = new DateTime(today.Year, today.Month, 1);
        var quarter = new DateTime(today.Year, (today.Month - 1) / 3 * 3 + 1, 1);
        return Period switch
        {
            "bu-ay" => (month, month.AddMonths(1).AddDays(-1)),
            "gecen-ay" => (month.AddMonths(-1), month.AddDays(-1)),
            "bu-ceyrek" => (quarter, quarter.AddMonths(3).AddDays(-1)),
            "bu-yil" => (new DateTime(today.Year, 1, 1), new DateTime(today.Year, 12, 31)),
            _ => (null, null)
        };
    }

    private static string? NameOf(Dictionary<Guid, string> map, Guid? id)
        => id.HasValue && map.TryGetValue(id.Value, out var name) ? name : null;

    private static async Task<Dictionary<Guid, string>> SafeLookupAsync(Func<Task<Dictionary<Guid, string>>> fetch)
    {
        try { return await fetch(); }
        catch (AbpAuthorizationException) { return new Dictionary<Guid, string>(); }
    }

    /// <summary>
    /// "Belgeler" sekmesi: üç servisten üç soru. Her biri ayrı yetkiye bağlı ve
    /// ayrı ayrı atlanabilir — birinin yetkisi yokken sekmenin tamamı boş kalmasın.
    ///
    /// Preflight paket BAŞINA çağrılır; liste kısa (bir projede birkaç paket) ve
    /// "dışa aktarılabilir mi" sorusunun cevabı yalnız orada var.
    /// </summary>
    private async Task LoadDocumentsAsync()
    {
        // Host kapsamı: belge servisleri kiracı süzgecini kapatmaz — tahta boş küme gelir ("Açık yok: her
        // harcamanın belgesi…" olumlu cümlesi basılırdı), uygunluk servisi projeyi bulamayıp
        // EntityNotFound atar (TryAddAsync yutmaz, sayfa hataya düşerdi). Hiçbiri çağrılmaz; sekme
        // HostScopeState basar.
        if (HostScope)
        {
            return;
        }

        var projectId = SelectedProject!.Id;

        await TryAddAsync(async () => DocumentBoard = await _matchingAppService.GetBoardAsync(projectId));
        await TryAddAsync(async () => Compliance = await _complianceAppService.GetOverviewAsync(projectId));

        await TryAddAsync(async () =>
        {
            foreach (var package in await _deliveryPackageAppService.GetListAsync(projectId))
            {
                var row = new DeliveryRow { Package = package };
                // Preflight yetkisi paket listesiyle aynı; yine de tek tek sarmalanır:
                // biri patlarsa diğer paketler listede kalsın.
                await TryAddAsync(async () =>
                    row.Preflight = await _deliveryPackageAppService.PreflightAsync(package.Id));
                DeliveryPackages.Add(row);
            }
        });

        BuildUndocumentedByLine();
    }

    /// <summary>
    /// Belgesiz harcamayı bütçe kalemine göre gruplar. Kalemi olmayan harcamalar
    /// "kalemsiz" satırında toplanır — gizlenirse toplam tutmaz.
    /// </summary>
    private void BuildUndocumentedByLine()
    {
        if (DocumentBoard == null)
        {
            return;
        }

        UndocumentedLines = DocumentBoard.Expenses
            .GroupBy(e => e.BudgetLineId)
            .Select(g => new UndocumentedByLine
            {
                BudgetLineId = g.Key,
                Name = g.First().BudgetLineName ?? "Kaleme yazılmamış",
                Count = g.Count(),
                Amount = g.Sum(e => e.Amount)
            })
            .OrderByDescending(x => x.Amount)
            .ToList();
    }

    public class UndocumentedByLine
    {
        public Guid? BudgetLineId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public class DeliveryRow
    {
        public Apya.Platform.Documents.DeliveryPackageDto Package { get; set; } = null!;

        /// <summary>Yetki/hata durumunda null kalır; ekran "kontrol edilemedi" der.</summary>
        public Apya.Platform.Documents.PreflightResultDto? Preflight { get; set; }
    }

    /// <summary>
    /// Donör raporlaması: uygunluk bulguları + teslim paketleri.
    ///
    /// TASARIMDAN BİLİNÇLİ SAPMA — "uygun olmayan tutar" satırı YOK. Kayıtta
    /// uygunluk (eligible/ineligible) diye bir alan şemada bulunmuyor; olmayan
    /// bir kavramı ekrana yazmak, kullanıcının denetlediğini sandığı ama hiç
    /// denetlenmeyen bir rakam üretirdi. Buradaki üç bulgunun üçü de sayılabilir
    /// gerçeklere dayanıyor.
    ///
    /// Her başlık ÜÇ durumlu (FIN-07): bulgu / temiz / denetlenemedi. Kaynak okunamadıysa,
    /// eksik okunduysa ya da proje tarihsizse başlık "bulgu yok" sayılmaz, denetlenemedi
    /// satırı üretir; panelin olumlu özeti yalnız liste boşken basıldığı için yapısal olarak
    /// engellenir.
    /// </summary>
    private async Task LoadDonorReportingAsync()
    {
        var projectId = SelectedProject!.Id;

        // Host bağlamında ("Hesabına Gir" kullanılmadan) kiracının projesi: proje seçici ile bütçe/kur
        // servisleri kiracı süzgecini kapatır (HostScope), belge tahtası, gelir/gider ve teslim paketleri
        // kapatmaz → boş küme "temiz" sayılırdı. Belge ve tarih başlıkları denetlenemedi, paketler kilitli.
        // Bayrak sayfanın tek kaynağından (işlem/hesap/Gelir-Gider panelleriyle aynı).
        var hostScope = HostScope;

        // 1) Belgesiz harcama — donör denetiminin ilk sorduğu şey. Tahta okunamazsa (Belgeler
        //    izni yok ya da paket kapsamı dışında — Basic) belgesiz harcama olup olmadığı bilinmez.
        if (hostScope)
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Documents:Title",
                "Finance:Donor:Unverified:HostScope"));
        }
        else if (!await TryAddAsync(async () =>
        {
            var board = await _matchingAppService.GetBoardAsync(projectId);
            if (board.Expenses.Count > 0)
            {
                EligibilityFindings.Add(new EligibilityFinding
                {
                    Tone = "negative",
                    Title = "Belgesiz harcama",
                    Detail = "Donöre belgesiz harcama sunulamaz.",
                    Count = board.Expenses.Count,
                    Amount = board.UndocumentedTotal,
                    Url = $"/Documents/Matching?projectId={projectId}"
                });
            }
        }))
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Documents:Title",
                "Finance:Donor:Unverified:Documents:Detail"));
        }

        // 2) Donör karşılığı hesaplanamayan kayıt — kur eksikse rapor tutmaz.
        if (FxBridge is { MissingDonorRateCount: > 0 })
        {
            EligibilityFindings.Add(new EligibilityFinding
            {
                Tone = "warning",
                Title = "Donör karşılığı hesaplanamadı",
                Detail = "Kur kaydı eksik; bu kayıtlar donör raporunda tutar taşımaz.",
                Count = FxBridge.MissingDonorRateCount,
                Url = TabUrl(FinanceContext.TabFxBridge)
            });
        }

        // 3) Proje tarih aralığı dışındaki kayıt. Donör "uygun dönem" der; bizde
        //    dönem varlığı yok, en yakın GERÇEK sınır projenin kendi tarihleri.
        var start = SelectedProject.StartDate?.Date;
        var end = SelectedProject.EndDate?.Date;
        if (start != null || end != null)
        {
            var outside = LedgerRows
                .Where(r => (start != null && r.Date.Date < start) || (end != null && r.Date.Date > end))
                .ToList();

            if (outside.Count > 0)
            {
                EligibilityFindings.Add(new EligibilityFinding
                {
                    Tone = "warning",
                    Title = "Proje tarihleri dışında kayıt",
                    Detail = $"Proje aralığı: {start?.ToString("dd.MM.yyyy") ?? "—"} – {end?.ToString("dd.MM.yyyy") ?? "—"}",
                    Count = outside.Count,
                    Amount = outside.Sum(r => r.BookAmount),
                    Url = TabUrl(FinanceContext.TabLedger)
                });
            }
        }

        // Okunabilen kümedeki gerçek ihlal yukarıda yine gösterilir; ama tarih yoksa başlık hiç
        // koşmadı, küme eksikse (izin yok, kaynak başına 100 kayıt kesiği — en eski kayıtlar tam
        // da kesilen kısım — ya da URL süzgeci) aralık dışı kayıt görünmeden kalmış olabilir.
        // Host bağlamında küme kiracı süzgecinden dolayı boştur.
        if (hostScope)
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Dates:Title",
                "Finance:Donor:Unverified:HostScope"));
        }
        else if (start == null && end == null)
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Dates:Title",
                "Finance:Donor:Unverified:Dates:NoProjectDates",
                CanEditProject ? $"/Projects/Edit/{projectId}" : null));
        }
        else if (IncomesLocked || ExpensesLocked)
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Dates:Title",
                "Finance:Donor:Unverified:Dates:NoAccess"));
        }
        else if (LedgerTruncated || !string.IsNullOrEmpty(Kind) || LineId.HasValue || AccountId.HasValue || LedgerPeriodActive)
        {
            EligibilityFindings.Add(Unverified(
                "Finance:Donor:Unverified:Dates:PartialTitle",
                "Finance:Donor:Unverified:Dates:Partial"));
        }

        DonorPackagesLocked = hostScope || !await TryAddAsync(async () =>
            DonorPackages = await _deliveryPackageAppService.GetListAsync(projectId));
    }

    /// <summary>Denetlenemeyen başlık satırı: sayı ve tutar yok (sayılmadı), uyarı tonu.</summary>
    private EligibilityFinding Unverified(string titleKey, string detailKey, string? url = null) => new()
    {
        Tone = "warning",
        Unverified = true,
        Title = L[titleKey].Value,
        Detail = L[detailKey].Value,
        Url = url
    };

    /// <summary>
    /// Kaynağı okur; false = okunamadı (rol izni, paket tavanı ya da kapalı özellik —
    /// Volo.Abp.Features da aynı istisnayı atar). Çağıran false'u "kayıt yok" diye
    /// GÖSTEREMEZ; panel bayrağına yazar (…Locked).
    /// </summary>
    private static async Task<bool> TryAddAsync(Func<Task> fetch)
    {
        try
        {
            await fetch();
            return true;
        }
        catch (AbpAuthorizationException)
        {
            return false;
        }
    }

    public enum TxType { Income, Expense, Invoice, Transfer }

    public class TransactionRow
    {
        public TxType Type { get; set; }
        public bool IsInflow { get; set; }
        public DateTime Date { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "TRY";
        public string CategoryLabel { get; set; } = string.Empty;
        public string? ProjectName { get; set; }
        public string? CustomerName { get; set; }
        public string Url { get; set; } = "#";
    }

    /// <summary>"Gelir-Gider" tablosunun tek satırı — gelir ve gider ortak biçimde.</summary>
    public class LedgerRow
    {
        public Guid Id { get; set; }
        public bool IsInflow { get; set; }
        public DateTime Date { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryLabel { get; set; } = string.Empty;
        public Guid? BudgetLineId { get; set; }
        public string? BudgetLineName { get; set; }
        public string? CashAccountName { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "TRY";

        /* Üç defter — kayıt oluşurken damgalandı, burada yalnız gösterilir. */
        public decimal BookAmount { get; set; }

        /// <summary>
        /// FIN-08 · ₺ defter damgası YOK: kayıt anında kur bulunamayınca defter tutarı 0 yazılır ve
        /// hiçbir bayrakla işaretlenmez. Tutarı olan DÖVİZLİ bir kaydın ₺ karşılığı 0 olamaz; ekranda
        /// "0,00 ₺" basmak onu gerçek sıfırla karıştırırdı.
        /// </summary>
        public bool IsBookMissing => BookAmount == 0 && Amount != 0 && Currency != "TRY";

        public decimal? DonorAmount { get; set; }
        public bool RateLocked { get; set; }

        public string Url { get; set; } = "#";

        /// <summary>DOC-12 · Gidere eşleştirilmiş, DOC-08 · gelire bağlanmış belgeler.</summary>
        public List<Apya.Platform.ProjectBudgets.Dtos.ProjectExpenseDocumentDto> Documents { get; set; } = new();
    }

    public class AccountSummary
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public CashAccountType Type { get; set; }
        public string Currency { get; set; } = "TRY";
        public string? Iban { get; set; }
        public decimal Balance { get; set; }
    }
}

/// <summary>Enum kategorilerini Türkçe, kısa chip metnine çevirir (Finans akışı).</summary>
internal static class CategoryLabels
{
    public static string ForExpense(ExpenseCategory category) => category switch
    {
        ExpenseCategory.Office => "Ofis",
        ExpenseCategory.Travel => "Seyahat",
        ExpenseCategory.Personnel => "Personel",
        ExpenseCategory.Material => "Malzeme",
        ExpenseCategory.Service => "Hizmet",
        ExpenseCategory.Tax => "Vergi",
        _ => "Diğer"
    };

    public static string ForIncome(IncomeCategory category) => category switch
    {
        IncomeCategory.Grant => "Hibe",
        IncomeCategory.Donation => "Bağış",
        IncomeCategory.CashSale => "Nakit Satış",
        IncomeCategory.Financial => "Finansal",
        _ => "Diğer"
    };
}
