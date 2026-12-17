using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets.Dtos;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.ProjectBudgets;

/// <summary>
/// Proje bütçesinin okuma/yazma yüzeyi. İş kuralları
/// <see cref="ProjectBudgetManager"/>'da; burası orkestrasyon.
///
/// HOST BAĞLAMI: her okuma <c>CurrentTenant.Id == null</c> iken tenant filtresini
/// kapatır. Bu, /Finance'in proje seçicisiyle (ProjectAppService) AYNI davranıştır —
/// aksi halde host admin bir kiracı projesi seçtiğinde bütçe dolu, kalemler boş
/// görünürdü.
/// </summary>
[Authorize(PlatformPermissions.Projects.ViewBudget)]
public class ProjectBudgetAppService : ApplicationService, IProjectBudgetAppService
{
    private readonly IRepository<ProjectBudgetLine, Guid> _lineRepository;
    private readonly IRepository<FundingTranche, Guid> _trancheRepository;
    private readonly IRepository<TrancheDeduction, Guid> _deductionRepository;
    private readonly IRepository<BudgetRevision, Guid> _revisionRepository;
    private readonly IRepository<Project, Guid> _projectRepository;
    private readonly IRepository<ProjectCategoryDefinition, Guid> _categoryRepository;
    private readonly IRepository<Expense, Guid> _expenseRepository;
    private readonly IRepository<IncomeEntry, Guid> _incomeRepository;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid> _matchRepository;
    private readonly IRepository<Apya.Platform.Documents.DocumentFile, Guid> _documentFileRepository;
    private readonly ProjectBudgetManager _budgetManager;
    private readonly IFinanceNotificationPublisher _financeNotifications;
    private readonly IRepository<Apya.Platform.Grants.Grant, Guid> _grantRepository;

    public ProjectBudgetAppService(
        IRepository<ProjectBudgetLine, Guid> lineRepository,
        IRepository<FundingTranche, Guid> trancheRepository,
        IRepository<TrancheDeduction, Guid> deductionRepository,
        IRepository<BudgetRevision, Guid> revisionRepository,
        IRepository<Project, Guid> projectRepository,
        IRepository<ProjectCategoryDefinition, Guid> categoryRepository,
        IRepository<Expense, Guid> expenseRepository,
        IRepository<IncomeEntry, Guid> incomeRepository,
        IRepository<TaskItem, Guid> taskRepository,
        IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid> matchRepository,
        IRepository<Apya.Platform.Documents.DocumentFile, Guid> documentFileRepository,
        ProjectBudgetManager budgetManager,
        IFinanceNotificationPublisher financeNotifications,
        IRepository<Apya.Platform.Grants.Grant, Guid> grantRepository)
    {
        _lineRepository = lineRepository;
        _trancheRepository = trancheRepository;
        _deductionRepository = deductionRepository;
        _revisionRepository = revisionRepository;
        _projectRepository = projectRepository;
        _categoryRepository = categoryRepository;
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
        _taskRepository = taskRepository;
        _matchRepository = matchRepository;
        _documentFileRepository = documentFileRepository;
        _budgetManager = budgetManager;
        _financeNotifications = financeNotifications;
        _grantRepository = grantRepository;
    }

    /// <summary>Host bağlamında kiracı filtresini kapatır; kiracı bağlamında dokunmaz.</summary>
    private IDisposable? HostScope()
        => CurrentTenant.Id == null ? DataFilter.Disable<IMultiTenant>() : null;

    // ─────────────────────────── ÖZET ───────────────────────────

    public async Task<ProjectBudgetOverviewDto> GetOverviewAsync(Guid projectId)
    {
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);
        var lines = await LoadLinesAsync(projectId);
        var tranches = await _trancheRepository.GetListAsync(x => x.ProjectId == projectId, includeDetails: true);

        var expenses = await _expenseRepository.GetListAsync(x => x.ProjectId == projectId);
        var incomes = await _incomeRepository.GetListAsync(x => x.ProjectId == projectId);
        var deductions = await LoadDeductionsAsync(tranches);

        var hasLines = lines.Count > 0;
        var totalSpent = expenses.Sum(x => x.Amount);
        var (supportRate, rateFromProgram) = await ResolveSupportRateAsync(projectId);

        var dto = new ProjectBudgetOverviewDto
        {
            ProjectId = projectId,
            ProjectName = project.Name,
            Currency = string.IsNullOrWhiteSpace(project.Currency) ? "TRY" : project.Currency,
            HasBudgetLines = hasLines,

            // Kalem yoksa proje bütçesi tek tutardır; ekran boş kalmasın diye ona düşülür.
            ContractBudget = hasLines ? lines.Sum(x => x.PlannedAmount) : project.TotalBudget,
            ApprovedBudget = hasLines ? lines.Sum(x => x.ApprovedAmount) : project.TotalBudget,

            SupportRatePercent = supportRate,
            SupportRateFromProgram = rateFromProgram,
            VatExemptionCertificateNo = project.VatExemptionCertificateNo,
            VatExemptionValidUntil = project.VatExemptionValidUntil,
            // Kalemlerin KENDİ payları toplanır (alt ağaç toplamı değil) — çift sayım olmaz.
            GrantShareTotal = !hasLines
                ? (supportRate.HasValue ? Math.Round(project.TotalBudget * supportRate.Value / 100m, 2, MidpointRounding.AwayFromZero) : null)
                : lines.All(x => x.GrantShare.HasValue) ? lines.Sum(x => x.GrantShare!.Value) : null,

            PlannedFunding = tranches.Sum(x => x.PlannedAmount),
            ReceivedFunding = tranches.Sum(x => x.ReceivedAmount),
            DeductionTotal = deductions.Sum(x => x.Amount),
            UnfundedTotal = deductions.Where(x => x.Resolution == DeductionResolution.Unfunded).Sum(x => x.Amount),
            IncomeRecordTotal = incomes.Sum(x => x.Amount),

            SpentAmount = totalSpent,
            UnassignedSpentAmount = expenses.Where(x => x.BudgetLineId == null).Sum(x => x.Amount),

            TrancheCount = tranches.Count,
            CollectedTrancheCount = tranches.Count(x => x.Status == FundingTrancheStatus.Collected),

            LatestRevisionNo = await LatestRevisionNoAsync(projectId),
            Lines = lines
        };

        dto.TaskBreakdown = await BuildTaskBreakdownAsync(expenses, incomes);

        return dto;
    }

    /// <summary>
    /// Finans panelinin "Görev harcamaları" bölümü (PR-3b, tasarım 2a). Satırlar
    /// tek sorguda: görev başlığı GİZLİLİK süzgeçli left join'den (gizli görevin
    /// başlığı finans kullanıcısına sızmaz — TaskTitle boş kalır, satır kalır),
    /// belge durumu DocumentExpenseMatch EXISTS'inden. Toplamlar dönen satırlar
    /// üzerinden sunucuda; SpentAmount semantiğiyle bire bir (Amount toplamı).
    /// </summary>
    public async Task<ProjectExpensePanelDto> GetExpensePanelAsync(Guid projectId)
    {
        using var _ = HostScope();

        var expQ = await _expenseRepository.GetQueryableAsync();
        var taskQ = await ApplyTaskPrivacyFilterAsync(await _taskRepository.GetQueryableAsync());
        var matchQ = await _matchRepository.GetQueryableAsync();

        var rows = await AsyncExecuter.ToListAsync(
            from e in expQ
            where e.ProjectId == projectId
            join t in taskQ on e.TaskId equals (Guid?)t.Id into tt
            from t in tt.DefaultIfEmpty()
            orderby e.ExpenseDate descending
            select new ProjectExpenseRowDto
            {
                Id = e.Id,
                Title = e.Title,
                Amount = e.Amount,
                Currency = e.Currency,
                ExpenseDate = e.ExpenseDate,
                Category = e.Category,
                TaskId = e.TaskId,
                TaskTitle = t != null ? t.Title : null,
                HasDocument = matchQ.Any(m => m.ExpenseId == e.Id)
            });

        // DOC-12 · Satır belgenin VARLIĞINI biliyordu ama kimliğini taşımıyordu; ekrandaki
        // ikon bu yüzden tıklanamıyordu. Bağlantı belge merkezinin indirme ucuna gider ve o
        // uç belge iznini ister — izni olmayana bağlantı da verilmez (yasak sayfaya çıkan
        // bağlantı basılmaz).
        if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Documents.Default))
        {
            var fileQ = await _documentFileRepository.GetQueryableAsync();
            var documents = await AsyncExecuter.ToListAsync(
                from m in matchQ
                join e in expQ on m.ExpenseId equals e.Id
                join f in fileQ on m.DocumentFileId equals f.Id
                where e.ProjectId == projectId && f.LatestAttachmentId != null
                orderby m.CreationTime, m.Id
                select new { m.ExpenseId, AttachmentId = f.LatestAttachmentId!.Value, f.DisplayName });

            var byExpense = documents.ToLookup(d => d.ExpenseId);
            foreach (var row in rows)
            {
                row.Documents = byExpense[row.Id]
                    .Select(d => new ProjectExpenseDocumentDto
                    {
                        AttachmentId = d.AttachmentId,
                        Name = d.DisplayName,
                        DownloadUrl = "/Documents?handler=DownloadAttachment&attachmentId=" + d.AttachmentId
                    })
                    .ToList();
            }
        }

        var taskLinked = rows.Where(r => r.TaskId != null).ToList();
        var undocumented = rows.Where(r => !r.HasDocument).ToList();

        return new ProjectExpensePanelDto
        {
            Rows = rows,
            Total = rows.Sum(r => r.Amount),
            TaskLinkedTotal = taskLinked.Sum(r => r.Amount),
            TaskLinkedCount = taskLinked.Count,
            TaskLinkedTaskCount = taskLinked.Select(r => r.TaskId).Distinct().Count(),
            UndocumentedTotal = undocumented.Sum(r => r.Amount),
            UndocumentedCount = undocumented.Count
        };
    }

    /// <summary>Görev gizlilik süzgeci — kural tek kaynakta (TaskPrivacyQueryFilter),
    /// bayraklar burada hesaplanır.</summary>
    private async Task<IQueryable<TaskItem>> ApplyTaskPrivacyFilterAsync(IQueryable<TaskItem> query)
    {
        bool isImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
        bool canManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);

        return TaskPrivacyQueryFilter.Apply(query, isImpersonated, canManageTeam, CurrentUser.Id);
    }

    /// <summary>
    /// Zaten belleğe alınmış görev listesinden çağıranın göremeyeceği gizli görevleri ayıklar.
    /// Gizli görev yoksa yetki sorgusu da atılmaz (olağan durum).
    /// </summary>
    private async Task<List<TaskItem>> OnlyVisibleAsync(List<TaskItem> tasks)
    {
        if (!tasks.Any(t => t.IsPrivate))
        {
            return tasks;
        }

        return (await ApplyTaskPrivacyFilterAsync(tasks.AsQueryable())).ToList();
    }

    /// <summary>
    /// Gider/gelirin görev kırılımı. Görev adları TEK sorguda çekilir; görev
    /// etiketi hiç yoksa sorgu açılmaz.
    /// </summary>
    private async Task<List<ProjectBudgetTaskLineDto>> BuildTaskBreakdownAsync(
        List<Expense> expenses,
        List<IncomeEntry> incomes)
    {
        var taskKeys = expenses.Select(e => e.TaskId)
            .Concat(incomes.Select(i => i.TaskId))
            .Distinct()
            .ToList();

        var taskIds = taskKeys.Where(x => x.HasValue).Select(x => x!.Value).ToList();
        // Gizli görevin ADI dönmez (tutarı satırda kalır; ekran adı olmayan görevi kısa
        // kimlikle basar — silinmiş görevle aynı görünüm).
        var tasks = taskIds.Count > 0
            ? await OnlyVisibleAsync(await _taskRepository.GetListAsync(t => taskIds.Contains(t.Id)))
            : new List<TaskItem>();

        return taskKeys
            .Select(tk => new ProjectBudgetTaskLineDto
            {
                TaskId = tk,
                TaskName = tk.HasValue ? tasks.FirstOrDefault(t => t.Id == tk.Value)?.Title : null,
                Expense = expenses.Where(e => e.TaskId == tk).Sum(e => e.Amount),
                Income = incomes.Where(i => i.TaskId == tk).Sum(i => i.Amount)
            })
            .ToList();
    }

    /// <summary>
    /// Portföy: her projenin özeti TEK geçişte. Proje başına GetOverviewAsync
    /// çağırmak proje sayısı kadar sorgu üretirdi; burada her kaynak bir kez, proje
    /// başına toplanmış olarak okunur.
    ///
    /// PARA BİRİMİ: toplamlar para birimi BAŞINA hesaplanır. Farklı para birimindeki
    /// projeleri toplamak kur olmadan yanlış bir rakam üretirdi; ekran çapraz kur
    /// yerine "karışık PB" der.
    ///
    /// Bütçesi de kaydı da olmayan projeler tabloya ALINMAZ (sayısı ayrıca döner) —
    /// yüzlerce sıfır satırı riskli projeleri görünmez kılardı.
    /// </summary>
    public async Task<ProjectPortfolioDto> GetPortfolioAsync()
    {
        using var scope = HostScope();

        // Kalem, gider ve gelir tutarları VERİTABANINDA toplanır: kayıtların kendisi (açıklama,
        // not, denetim kolonları) belleğe alınmaz. Dilimde itiraz durumu da gerektiği için satır
        // başına yalnız okunan alanlar çekilir.
        var projects = await AsyncExecuter.ToListAsync(
            (await _projectRepository.GetQueryableAsync())
                .Select(p => new { p.Id, p.Name, p.Currency, p.CategoryId, p.TotalBudget }));

        var approvedByProject = (await AsyncExecuter.ToListAsync(
                (await _lineRepository.GetQueryableAsync())
                    .GroupBy(x => x.ProjectId)
                    .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.ApprovedAmount) })))
            .ToDictionary(x => x.ProjectId, x => x.Total);

        var tranchesByProject = (await AsyncExecuter.ToListAsync(
                (await _trancheRepository.GetQueryableAsync())
                    .Select(x => new { x.Id, x.ProjectId, x.ReceivedAmount, x.Status })))
            .ToLookup(x => x.ProjectId);

        var spentByProject = (await AsyncExecuter.ToListAsync(
                (await _expenseRepository.GetQueryableAsync())
                    .Where(x => x.ProjectId != null)
                    .GroupBy(x => x.ProjectId!.Value)
                    .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.Amount) })))
            .ToDictionary(x => x.ProjectId, x => x.Total);

        var incomeByProject = (await AsyncExecuter.ToListAsync(
                (await _incomeRepository.GetQueryableAsync())
                    .Where(x => x.ProjectId != null)
                    .GroupBy(x => x.ProjectId!.Value)
                    .Select(g => new { ProjectId = g.Key, Total = g.Sum(x => x.Amount) })))
            .ToDictionary(x => x.ProjectId, x => x.Total);

        var unfundedByTranche = (await AsyncExecuter.ToListAsync(
                (await _deductionRepository.GetQueryableAsync())
                    .Where(x => x.Resolution == DeductionResolution.Unfunded)
                    .GroupBy(x => x.TrancheId)
                    .Select(g => new { TrancheId = g.Key, Total = g.Sum(x => x.Amount) })))
            .ToDictionary(x => x.TrancheId, x => x.Total);

        // Sablon chip'i kategorinin davranis anahtarindan turer; kiracinin kendi
        // kategorisinde SystemKey null'dir ve chip basilmaz.
        var categoryKeys = (await AsyncExecuter.ToListAsync(
                (await _categoryRepository.GetQueryableAsync())
                    .Select(c => new { c.Id, c.SystemKey })))
            .ToDictionary(c => c.Id, c => c.SystemKey);

        var dto = new ProjectPortfolioDto();

        foreach (var project in projects)
        {
            var projectTranches = tranchesByProject[project.Id].ToList();

            // Kalem varsa onaylanan kalemlerden, yoksa proje alanından gelir.
            var approved = approvedByProject.TryGetValue(project.Id, out var lineTotal)
                ? lineTotal
                : project.TotalBudget;
            var spent = spentByProject.GetValueOrDefault(project.Id);

            // Tek proje özetiyle AYNI kural: dilim varsa gelen para tahsilattır,
            // yoksa gelir kayıtlarıdır. İkisi toplanmaz — aynı para iki kez sayılırdı.
            var moneyIn = projectTranches.Count > 0
                ? projectTranches.Sum(x => x.ReceivedAmount)
                : incomeByProject.GetValueOrDefault(project.Id);

            if (approved <= 0 && spent <= 0 && moneyIn <= 0)
            {
                dto.SkippedProjectCount++;
                continue;
            }

            dto.Rows.Add(new ProjectPortfolioRowDto
            {
                ProjectId = project.Id,
                Name = project.Name,
                Currency = string.IsNullOrWhiteSpace(project.Currency) ? "TRY" : project.Currency,
                CategorySystemKey = categoryKeys.GetValueOrDefault(project.CategoryId),
                ApprovedBudget = approved,
                MoneyIn = moneyIn,
                SpentAmount = spent,
                UnfundedTotal = projectTranches.Sum(t => unfundedByTranche.GetValueOrDefault(t.Id)),
                HasDisputedTranche = projectTranches.Any(t => t.Status == FundingTrancheStatus.Disputed)
            });
        }

        dto.Totals = dto.Rows
            .GroupBy(r => r.Currency)
            .Select(g => new PortfolioCurrencyTotalDto
            {
                Currency = g.Key,
                ProjectCount = g.Count(),
                ApprovedBudget = g.Sum(r => r.ApprovedBudget),
                MoneyIn = g.Sum(r => r.MoneyIn),
                SpentAmount = g.Sum(r => r.SpentAmount),
                UnfundedTotal = g.Sum(r => r.UnfundedTotal)
            })
            .OrderByDescending(t => t.ProjectCount)
            .ToList();

        // Riskli projeler ÜSTTE: nakit riski > bütçe aşımı > itiraz > kullanım.
        dto.Rows = dto.Rows
            .OrderByDescending(r => r.HasCashRisk)
            .ThenByDescending(r => r.IsOverBudget)
            .ThenByDescending(r => r.HasDisputedTranche)
            .ThenByDescending(r => r.UsagePercent)
            .ThenBy(r => r.Name)
            .ToList();

        return dto;
    }

    // ─────────────────────────── KALEMLER ───────────────────────────

    /// <summary>
    /// Kalem ↔ görev matrisi. Üç liste bir kez okunur; görev başına sorgu yok.
    ///
    /// PLAN ve GERÇEKLEŞEN AYRI KAYNAKLARDAN gelir:
    ///   plan       → görevin bütçe bağı (TaskItem.BudgetLineId + PlannedAmount)
    ///   gerçekleşen→ HARCAMANIN kalemi (Expense.BudgetLineId + TaskId)
    /// Bir görevin harcaması, görevin bağlı olduğu kalemden başka bir kaleme
    /// yazılmış olabilir (kalem kaydın üzerinde seçilir). Bu yüzden "planı yok
    /// ama harcaması var" satırı hatadan değil, meşru kullanımdan doğar.
    /// </summary>
    public async Task<BudgetLineTaskMatrixDto> GetLineTaskMatrixAsync(Guid projectId)
    {
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);
        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        // Gizli görev satır ÜRETMEZ (aşağıda "bulunamayan görev" gibi atlanır); harcaması
        // kalem toplamında kalır.
        var tasks = await OnlyVisibleAsync(await _taskRepository.GetListAsync(x => x.ProjectId == projectId));
        var expenses = await _expenseRepository.GetListAsync(x => x.ProjectId == projectId);

        var taskTitles = tasks.ToDictionary(t => t.Id, t => t);

        var dto = new BudgetLineTaskMatrixDto
        {
            ProjectId = projectId,
            Currency = string.IsNullOrWhiteSpace(project.Currency) ? "TRY" : project.Currency,
            UnassignedToLineAmount = expenses.Where(e => e.BudgetLineId == null).Sum(e => e.Amount)
        };

        foreach (var line in lines.OrderBy(x => x.Code, BudgetLineCodeComparer.Instance).ThenBy(x => x.Order))
        {
            var lineExpenses = expenses.Where(e => e.BudgetLineId == line.Id).ToList();

            var row = new BudgetLineMatrixRowDto
            {
                BudgetLineId = line.Id,
                Code = line.Code,
                Name = line.Name,
                ApprovedAmount = line.ApprovedAmount,
                SpentAmount = lineExpenses.Sum(e => e.Amount),
                UnassignedSpentAmount = lineExpenses.Where(e => e.TaskId == null).Sum(e => e.Amount)
            };

            // Satır üreten iki küme: kaleme BAĞLI görevler + bu kaleme harcaması
            // olan görevler. Birleşimleri alınır, hiçbiri diğerini gizlemez.
            var taskIds = tasks.Where(t => t.BudgetLineId == line.Id).Select(t => t.Id)
                .Union(lineExpenses.Where(e => e.TaskId != null).Select(e => e.TaskId!.Value))
                .ToList();

            foreach (var taskId in taskIds)
            {
                if (!taskTitles.TryGetValue(taskId, out var task))
                {
                    continue; // başka projeye taşınmış ya da silinmiş görev
                }

                row.Tasks.Add(new BudgetLineTaskRowDto
                {
                    TaskId = task.Id,
                    Title = task.Title,
                    Code = task.Number > 0 ? "GRV-" + task.Number : null,
                    PlannedAmount = task.BudgetLineId == line.Id ? task.PlannedAmount : null,
                    SpentAmount = lineExpenses.Where(e => e.TaskId == taskId).Sum(e => e.Amount)
                });
            }

            row.Tasks = row.Tasks
                .OrderByDescending(t => t.PlannedAmount ?? 0m)
                .ThenByDescending(t => t.SpentAmount)
                .ThenBy(t => t.Title)
                .ToList();

            dto.Lines.Add(row);
        }

        return dto;
    }

    public async Task<List<ProjectBudgetLineDto>> GetLinesAsync(Guid projectId)
    {
        using var scope = HostScope();
        return await LoadLinesAsync(projectId);
    }

    public async Task<ProjectRecordFormLookupDto> GetRecordFormLookupAsync(Guid projectId)
    {
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);
        var lines = await LoadLinesAsync(projectId);

        var dto = new ProjectRecordFormLookupDto
        {
            ProjectId = projectId,
            Currency = string.IsNullOrWhiteSpace(project.Currency) ? "TRY" : project.Currency,
            Lines = lines.Select(l => new BudgetLineLookupDto
            {
                Id = l.Id,
                Code = l.Code,
                Name = l.Name,
                ApprovedAmount = l.ApprovedAmount,
                SpentAmount = l.SpentAmount,
                RemainingAmount = l.RemainingAmount
            }).ToList()
        };

        // Görev listesi AYRI bir izne bağlı. Repository doğrudan okunduğu için
        // izin kontrolü burada AÇIKÇA yapılır — app service çağrısındaki örtük
        // kontrol yok, olmadığını varsaymak sessiz bir sızıntı olurdu.
        // Yetki yoksa liste boş döner ve seçici hiç basılmaz.
        if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Tasks.Default))
        {
            var tasks = await OnlyVisibleAsync(await _taskRepository.GetListAsync(x => x.ProjectId == projectId));
            dto.Tasks = tasks
                .OrderBy(t => t.Title)
                .Select(t => new ProjectTaskLookupDto { Id = t.Id, Title = t.Title })
                .ToList();
        }

        return dto;
    }

    public async Task<ProjectBudgetLineDto> CreateLineAsync(Guid projectId, CreateUpdateBudgetLineDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        // Proje gerçekten var mı — olmayan projeye kalem açılmasın.
        var project = await _projectRepository.GetAsync(projectId);

        var line = await _budgetManager.CreateLineAsync(
            project.TenantId,
            projectId,
            input.Code ?? string.Empty,
            input.Name,
            input.PlannedAmount,
            input.ApprovedAmount,
            input.TransferLimitPercent,
            input.ParentId,
            input.GrantAmount);

        await _lineRepository.InsertAsync(line, autoSave: true);
        return await MapLineAsync(line);
    }

    public async Task<ProjectBudgetLineDto> UpdateLineAsync(Guid id, CreateUpdateBudgetLineDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var line = await _lineRepository.GetAsync(id);

        await _budgetManager.UpdateLineAsync(
            line,
            input.Code ?? string.Empty,
            input.Name,
            input.PlannedAmount,
            input.ApprovedAmount ?? line.ApprovedAmount,
            input.TransferLimitPercent,
            input.ParentId,
            input.GrantAmount);

        await _lineRepository.UpdateAsync(line, autoSave: true);
        return await MapLineAsync(line);
    }

    public async Task DeleteLineAsync(Guid id)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var line = await _lineRepository.GetAsync(id);
        await _budgetManager.DeleteLineAsync(line);
    }

    public async Task UpdateSupportRateAsync(Guid projectId, UpdateSupportRateDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);
        project.SetSupportRate(input.SupportRatePercent);
        await _projectRepository.UpdateAsync(project, autoSave: true);
    }

    public async Task UpdateVatExemptionAsync(Guid projectId, UpdateVatExemptionDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);
        project.SetVatExemption(input.VatExemptionCertificateNo, input.VatExemptionValidUntil);
        await _projectRepository.UpdateAsync(project, autoSave: true);
    }

    // ─────────────────────────── DİLİMLER ───────────────────────────

    public async Task<List<FundingTrancheDto>> GetTranchesAsync(Guid projectId)
    {
        using var scope = HostScope();

        var tranches = await _trancheRepository.GetListAsync(x => x.ProjectId == projectId, includeDetails: true);
        return await MapTranchesAsync(tranches.OrderBy(x => x.SequenceNo).ToList());
    }

    public async Task<FundingTrancheDto> CreateTrancheAsync(Guid projectId, CreateUpdateTrancheDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var project = await _projectRepository.GetAsync(projectId);

        var tranche = await _budgetManager.CreateTrancheAsync(
            project.TenantId, projectId, input.PlannedAmount, input.PlannedDate, input.Title, input.Note);

        await _trancheRepository.InsertAsync(tranche, autoSave: true);
        return await MapTrancheAsync(tranche);
    }

    public async Task<FundingTrancheDto> UpdateTrancheAsync(Guid id, CreateUpdateTrancheDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var tranche = await _trancheRepository.GetAsync(id, includeDetails: true);
        tranche.SetPlan(input.PlannedAmount, input.PlannedDate);
        tranche.SetTitle(input.Title);
        tranche.SetNote(input.Note);

        await _trancheRepository.UpdateAsync(tranche, autoSave: true);
        return await MapTrancheAsync(tranche);
    }

    public async Task DeleteTrancheAsync(Guid id)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();
        await _trancheRepository.DeleteAsync(id);
    }

    public async Task<FundingTrancheDto> RegisterCollectionAsync(Guid trancheId, RegisterCollectionDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var tranche = await _trancheRepository.GetAsync(trancheId, includeDetails: true);

        // FIN-06: önce doğrula, sonra değiştir — ABP denetimi istisnada da SaveChanges
        // çağırdığı için sıra tersine dönerse yarım tahsilat yazılabilirdi.
        await _budgetManager.EnsureIncomeEntryIsLinkableAsync(tranche, input.IncomeEntryId, input.ReceivedAmount);

        tranche.RegisterCollection(input.ReceivedAmount, input.ReceivedDate, input.IncomeEntryId);

        await _trancheRepository.UpdateAsync(tranche, autoSave: true);

        await _financeNotifications.TrancheCollectedAsync(
            tranche.ProjectId, tranche.SequenceNo, tranche.ReceivedAmount, tranche.ExpectedAmount);

        return await MapTrancheAsync(tranche);
    }

    public async Task<FundingTrancheDto> SetDisputedAsync(Guid trancheId, bool disputed)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var tranche = await _trancheRepository.GetAsync(trancheId, includeDetails: true);
        tranche.SetDisputed(disputed);

        await _trancheRepository.UpdateAsync(tranche, autoSave: true);

        // Yalnız itiraz AÇILIRKEN bildirilir; işaretin kaldırılması haber değeri taşımaz.
        if (disputed)
        {
            await _financeNotifications.TrancheDisputedAsync(
                tranche.ProjectId, tranche.SequenceNo, tranche.ExpectedAmount);
        }

        return await MapTrancheAsync(tranche);
    }

    // ─────────────────────────── KESİNTİLER ───────────────────────────

    public async Task<FundingTrancheDto> AddDeductionAsync(Guid trancheId, CreateDeductionDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var tranche = await _trancheRepository.GetAsync(trancheId, includeDetails: true);
        await _budgetManager.AddDeductionAsync(tranche, input.Amount, input.Reason, input.DeductionDate);

        await _trancheRepository.UpdateAsync(tranche, autoSave: true);

        await _financeNotifications.DeductionAddedAsync(
            tranche.ProjectId, tranche.SequenceNo, input.Amount, input.Reason);

        return await MapTrancheAsync(tranche);
    }

    public async Task<FundingTrancheDto> RemoveDeductionAsync(Guid deductionId)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        var deduction = await _deductionRepository.GetAsync(deductionId);
        var tranche = await _trancheRepository.GetAsync(deduction.TrancheId, includeDetails: true);

        tranche.RemoveDeduction(deductionId);
        await _trancheRepository.UpdateAsync(tranche, autoSave: true);
        return await MapTrancheAsync(tranche);
    }

    public async Task<FundingTrancheDto> MarkDeductionUnfundedAsync(Guid deductionId)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        return await ChangeDeductionResolutionAsync(deductionId, d => d.MarkUnfunded());
    }

    public async Task<FundingTrancheDto> ReopenDeductionAsync(Guid deductionId)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        return await ChangeDeductionResolutionAsync(deductionId, d => d.Reopen());
    }

    private async Task<FundingTrancheDto> ChangeDeductionResolutionAsync(Guid deductionId, Action<TrancheDeduction> change)
    {
        using var scope = HostScope();

        var deduction = await _deductionRepository.GetAsync(deductionId);
        change(deduction);
        await _deductionRepository.UpdateAsync(deduction, autoSave: true);

        var tranche = await _trancheRepository.GetAsync(deduction.TrancheId, includeDetails: true);
        return await MapTrancheAsync(tranche);
    }

    // ─────────────────────────── REVİZYONLAR ───────────────────────────

    public async Task<List<BudgetRevisionDto>> GetRevisionsAsync(Guid projectId)
    {
        using var scope = HostScope();

        var revisions = await _revisionRepository.GetListAsync(x => x.ProjectId == projectId, includeDetails: true);
        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        var lineNames = lines.ToDictionary(x => x.Id, x => x.Name);

        return revisions
            .OrderByDescending(x => x.RevisionNo)
            .Select(r =>
            {
                var dto = ObjectMapper.Map<BudgetRevision, BudgetRevisionDto>(r);
                dto.NetDelta = r.NetDelta;
                foreach (var lineDto in dto.Lines)
                {
                    // Kalem silinmiş olabilir — geçmiş kaydı yine de okunabilmeli.
                    lineDto.BudgetLineName = lineNames.TryGetValue(lineDto.BudgetLineId, out var name)
                        ? name
                        : "(silinmiş kalem)";
                }
                return dto;
            })
            .ToList();
    }

    public async Task<BudgetRevisionDto> ApplyRevisionAsync(Guid projectId, ApplyBudgetRevisionDto input)
    {
        await BudgetWritePermission.CheckAsync(AuthorizationService);
        using var scope = HostScope();

        TrancheDeduction? sourceDeduction = null;
        if (input.SourceDeductionId.HasValue)
        {
            sourceDeduction = await _deductionRepository.GetAsync(input.SourceDeductionId.Value);

            // Kesinti BU projenin bir dilimine ait olmalı. Denetlenmediğinde başka projenin
            // kesintisi bu projenin revizyonuyla "bütçeye işlendi" diye kapanıyordu.
            var trancheId = sourceDeduction.TrancheId;
            if (!await _trancheRepository.AnyAsync(t => t.Id == trancheId && t.ProjectId == projectId))
            {
                throw new Volo.Abp.Domain.Entities.EntityNotFoundException(
                    typeof(TrancheDeduction), input.SourceDeductionId.Value);
            }
        }

        var project = await _projectRepository.GetAsync(projectId);
        var revision = await _budgetManager.ApplyRevisionAsync(
            project.TenantId,
            projectId,
            input.Reason,
            input.EffectiveDate == default ? Clock.Now : input.EffectiveDate,
            input.Changes,
            sourceDeduction);

        if (sourceDeduction != null)
        {
            await _deductionRepository.UpdateAsync(sourceDeduction, autoSave: true);
        }

        await _financeNotifications.RevisionAppliedAsync(
            projectId, revision.RevisionNo, revision.Reason, revision.TotalApprovedAmount);

        var dto = ObjectMapper.Map<BudgetRevision, BudgetRevisionDto>(revision);
        dto.NetDelta = revision.NetDelta;
        return dto;
    }

    // ─────────────────────────── YARDIMCILAR ───────────────────────────

    /// <summary>
    /// Kalemleri gerçekleşme tutarlarıyla birlikte döner. Gider/gelir tek sorguda
    /// çekilip bellekte gruplanır — kalem başına sorgu açmak N+1 üretirdi.
    /// </summary>
    private async Task<List<ProjectBudgetLineDto>> LoadLinesAsync(Guid projectId)
    {
        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        if (lines.Count == 0)
        {
            return new List<ProjectBudgetLineDto>();
        }

        var expenses = await _expenseRepository.GetListAsync(x => x.ProjectId == projectId && x.BudgetLineId != null);
        var incomes = await _incomeRepository.GetListAsync(x => x.ProjectId == projectId && x.BudgetLineId != null);

        var spentByLine = expenses
            .GroupBy(x => x.BudgetLineId!.Value)
            .ToDictionary(g => g.Key, g => new { Total = g.Sum(x => x.Amount), Count = g.Count() });
        var incomeByLine = incomes
            .GroupBy(x => x.BudgetLineId!.Value)
            .ToDictionary(g => g.Key, g => new { Total = g.Sum(x => x.Amount), Count = g.Count() });

        var (supportRate, _) = await ResolveSupportRateAsync(projectId);

        var dtos = lines.Select(line =>
        {
            var dto = ObjectMapper.Map<ProjectBudgetLine, ProjectBudgetLineDto>(line);
            var spent = spentByLine.GetValueOrDefault(line.Id);
            var income = incomeByLine.GetValueOrDefault(line.Id);
            dto.SpentAmount = spent?.Total ?? 0m;
            dto.IncomeAmount = income?.Total ?? 0m;
            dto.LinkedRecordCount = (spent?.Count ?? 0) + (income?.Count ?? 0);
            dto.GrantShare = line.GetGrantShare(supportRate);
            return dto;
        }).ToList();

        return OrderAsTree(dtos);
    }

    /// <summary>
    /// Kalemleri ağaç sırasıyla düzleştirir: her kalemin hemen ardından alt kalemleri gelir;
    /// kardeşler kod SAYI sırasıyla (1, 2, 2.1, 2.2, 10), kodsuzlar en sonda tablo sırasıyla.
    /// Derinlik ve alt ağaç toplamları da burada doldurulur.
    /// </summary>
    private static List<ProjectBudgetLineDto> OrderAsTree(List<ProjectBudgetLineDto> lines)
    {
        var ids = lines.Select(x => x.Id).ToHashSet();
        // Üstü bu listede olmayan kalem (beklenmez; veri bozuksa) ana kalem sayılır — kaybolmaz.
        var children = lines
            .GroupBy(x => x.ParentId.HasValue && ids.Contains(x.ParentId.Value) ? x.ParentId : null)
            .ToDictionary(g => g.Key ?? Guid.Empty, g => g
                .OrderBy(x => x.Code, BudgetLineCodeComparer.Instance)
                .ThenBy(x => x.Order)
                .ToList());

        var result = new List<ProjectBudgetLineDto>(lines.Count);
        var visited = new HashSet<Guid>();

        void Visit(ProjectBudgetLineDto line, int depth)
        {
            if (!visited.Add(line.Id))
            {
                return; // döngü koruması — manager zaten engelliyor
            }

            line.Depth = depth;
            result.Add(line);

            line.TotalPlannedAmount = line.PlannedAmount;
            line.TotalApprovedAmount = line.ApprovedAmount;
            line.TotalSpentAmount = line.SpentAmount;
            line.TotalGrantShare = line.GrantShare;

            foreach (var child in children.GetValueOrDefault(line.Id) ?? new List<ProjectBudgetLineDto>())
            {
                line.HasChildren = true;
                Visit(child, depth + 1);
                line.TotalPlannedAmount += child.TotalPlannedAmount;
                line.TotalApprovedAmount += child.TotalApprovedAmount;
                line.TotalSpentAmount += child.TotalSpentAmount;
                // Payı bilinmeyen tek alt kalem toplamı da bilinmez yapar — eksik toplam yanıltır.
                line.TotalGrantShare = line.TotalGrantShare.HasValue && child.TotalGrantShare.HasValue
                    ? line.TotalGrantShare + child.TotalGrantShare
                    : null;
            }
        }

        foreach (var root in children.GetValueOrDefault(Guid.Empty) ?? new List<ProjectBudgetLineDto>())
        {
            Visit(root, 0);
        }

        return result;
    }

    /// <summary>
    /// Geçerli destek oranı: projeye girilmişse o, değilse projenin doğduğu hibe
    /// programınınki. Program kataloğu host'a ait olabildiği için yalnız bu tek kayıt
    /// okunurken kiracı süzgeci kapatılır (kimliği projenin kendi bağından gelir).
    /// </summary>
    private async Task<(decimal? Rate, bool FromProgram)> ResolveSupportRateAsync(Guid projectId)
    {
        var project = await _projectRepository.GetAsync(projectId);
        if (project.SupportRatePercent.HasValue)
        {
            return (project.SupportRatePercent, false);
        }

        if (project.GrantId == null)
        {
            return (null, false);
        }

        using (DataFilter.Disable<IMultiTenant>())
        {
            var grant = await _grantRepository.FindAsync(project.GrantId.Value);
            return grant?.SupportRatePercent is int rate ? (rate, true) : (null, false);
        }
    }

    private async Task<ProjectBudgetLineDto> MapLineAsync(ProjectBudgetLine line)
    {
        var all = await LoadLinesAsync(line.ProjectId);
        return all.First(x => x.Id == line.Id);
    }

    private async Task<List<TrancheDeduction>> LoadDeductionsAsync(IEnumerable<FundingTranche> tranches)
    {
        var ids = tranches.Select(x => x.Id).ToList();
        if (ids.Count == 0)
        {
            return new List<TrancheDeduction>();
        }

        return await _deductionRepository.GetListAsync(x => ids.Contains(x.TrancheId));
    }

    private async Task<FundingTrancheDto> MapTrancheAsync(FundingTranche tranche)
        => (await MapTranchesAsync(new List<FundingTranche> { tranche })).Single();

    private async Task<List<FundingTrancheDto>> MapTranchesAsync(List<FundingTranche> tranches)
    {
        // Kesintinin bağlı olduğu revizyonun NUMARASI başka bir aggregate'te —
        // rozet ("Bütçeye işlendi · Rev.2") için tek sorguda çözülür.
        var revisionIds = tranches
            .SelectMany(t => t.Deductions)
            .Where(d => d.BudgetRevisionId.HasValue)
            .Select(d => d.BudgetRevisionId!.Value)
            .Distinct()
            .ToList();

        var revisionNos = new Dictionary<Guid, int>();
        if (revisionIds.Count > 0)
        {
            var revisions = await _revisionRepository.GetListAsync(x => revisionIds.Contains(x.Id));
            revisionNos = revisions.ToDictionary(x => x.Id, x => x.RevisionNo);
        }

        return tranches.Select(t =>
        {
            var dto = ObjectMapper.Map<FundingTranche, FundingTrancheDto>(t);
            dto.Deductions = t.Deductions
                .OrderBy(d => d.DeductionDate)
                .Select(d =>
                {
                    var deductionDto = ObjectMapper.Map<TrancheDeduction, TrancheDeductionDto>(d);
                    if (d.BudgetRevisionId.HasValue && revisionNos.TryGetValue(d.BudgetRevisionId.Value, out var no))
                    {
                        deductionDto.BudgetRevisionNo = no;
                    }
                    return deductionDto;
                })
                .ToList();
            return dto;
        }).ToList();
    }

    private async Task<int> LatestRevisionNoAsync(Guid projectId)
    {
        var revisions = await _revisionRepository.GetListAsync(x => x.ProjectId == projectId);
        return revisions.Count == 0 ? 0 : revisions.Max(x => x.RevisionNo);
    }
}
