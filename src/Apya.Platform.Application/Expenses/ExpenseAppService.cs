using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Apya.Platform.Permissions;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;
using Apya.Platform.Tasks;

namespace Apya.Platform.Expenses;

[Authorize(PlatformPermissions.Expenses.Default)]
public class ExpenseAppService :
    CrudAppService<
        Expense,
        ExpenseDto,
        Guid,
        GetExpensesInput,
        CreateUpdateExpenseDto>,
    IExpenseAppService
{
    private readonly IRepository<CashMovement, Guid> _cashMovementRepository;
    private readonly IRepository<CashAccount, Guid> _cashAccountRepository;
    private readonly IRepository<TaskItem, Guid> _taskRepository;
    private readonly IRepository<Project, Guid> _projectRepository;
    private readonly ProjectBudgetManager _budgetManager;
    private readonly FxLedgerStamper _fxStamper;
    private readonly BudgetRiskEvaluator _budgetRiskEvaluator;
    private readonly CashMovementAmountResolver _cashAmountResolver;
    private readonly IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid> _matchRepository;
    private readonly IRepository<Apya.Platform.Documents.DocumentFile, Guid> _documentFileRepository;

    public ExpenseAppService(
        IRepository<Expense, Guid> repository,
        IRepository<CashMovement, Guid> cashMovementRepository,
        IRepository<CashAccount, Guid> cashAccountRepository,
        IRepository<TaskItem, Guid> taskRepository,
        IRepository<Project, Guid> projectRepository,
        ProjectBudgetManager budgetManager,
        FxLedgerStamper fxStamper,
        BudgetRiskEvaluator budgetRiskEvaluator,
        CashMovementAmountResolver cashAmountResolver,
        IRepository<Apya.Platform.Documents.DocumentExpenseMatch, Guid> matchRepository,
        IRepository<Apya.Platform.Documents.DocumentFile, Guid> documentFileRepository)
        : base(repository)
    {
        _matchRepository = matchRepository;
        _documentFileRepository = documentFileRepository;
        _cashMovementRepository = cashMovementRepository;
        _cashAccountRepository = cashAccountRepository;
        _taskRepository = taskRepository;
        _projectRepository = projectRepository;
        _budgetManager = budgetManager;
        _fxStamper = fxStamper;
        _budgetRiskEvaluator = budgetRiskEvaluator;
        _cashAmountResolver = cashAmountResolver;
        GetPolicyName = PlatformPermissions.Expenses.Default;
        GetListPolicyName = PlatformPermissions.Expenses.Default;
        CreatePolicyName = PlatformPermissions.Expenses.Create;
        UpdatePolicyName = PlatformPermissions.Expenses.Edit;
        DeletePolicyName = PlatformPermissions.Expenses.Delete;
    }

    protected override async Task<IQueryable<Expense>> CreateFilteredQueryAsync(GetExpensesInput input)
    {
        var query = await ReadOnlyRepository.GetQueryableAsync();

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var f = input.Filter.Trim().ToLower();
            query = query.Where(x => x.Title.ToLower().Contains(f)
                || (x.Description != null && x.Description.ToLower().Contains(f)));
        }
        if (input.Category.HasValue)
            query = query.Where(x => x.Category == input.Category.Value);
        if (input.CashAccountId.HasValue)
            query = query.Where(x => x.CashAccountId == input.CashAccountId.Value);
        if (input.ProjectId.HasValue)
            query = query.Where(x => x.ProjectId == input.ProjectId.Value);
        if (input.TaskId.HasValue)
            query = query.Where(x => x.TaskId == input.TaskId.Value);
        if (input.CustomerId.HasValue)
            query = query.Where(x => x.CustomerId == input.CustomerId.Value);
        if (input.FromDate.HasValue)
            query = query.Where(x => x.ExpenseDate >= input.FromDate.Value);
        if (input.ToDate.HasValue)
            query = query.Where(x => x.ExpenseDate <= input.ToDate.Value);

        return query;
    }

    protected override IQueryable<Expense> ApplyDefaultSorting(IQueryable<Expense> query)
    {
        return query.OrderByDescending(x => x.ExpenseDate);
    }

    /* --- ÜÇ DEFTER DAMGASI ---
       Kaydın ₺ ve donör karşılığı, entity DB'ye gitmeden ÖNCE yazılır. Ayrı bir
       "kaydet sonra güncelle" turu yapılmıyor: iki yazma arasında kalan kayıt,
       raporlarda bir an için ₺ defterde 0 görünürdü.

       GÜNCELLEMEDE DE YENİDEN DAMGALANIR. "Kilit" politika değişiminden korur,
       kaydın kendisinin değişmesinden değil: tutarı ya da tarihi değiştirilen bir
       kaydın eski donör karşılığını korumak, sessizce yanlış rakam üretirdi. */

    protected override async Task<Expense> MapToEntityAsync(CreateUpdateExpenseDto createInput)
    {
        var entity = await base.MapToEntityAsync(createInput);
        // Kapsam kuralı DAMGADAN ÖNCE: donör defteri, türetilmiş projenin
        // para birimine göre basılmalı.
        await ApplyScopeRuleAsync(entity);
        await ApplyFxStampAsync(entity);
        return entity;
    }

    protected override async Task MapToEntityAsync(CreateUpdateExpenseDto updateInput, Expense entity)
    {
        await base.MapToEntityAsync(updateInput, entity);
        await ApplyScopeRuleAsync(entity);
        await ApplyFxStampAsync(entity);
    }

    /* --- KAPSAM TUTARLILIĞI (birleşik sekme sistemi PR-3a) ---
       TaskId dolu kayıtta ProjectId GÖREVDEN türetilir; istemcinin gönderdiği
       değer yok sayılır. Aksi halde "görev A projesinde, harcaması B projesinin
       bütçesinde" gibi ikili kayıt oluşur ve proje toplamları görev kırılımıyla
       çelişirdi. Görev projesizse harcama da projesiz kalır (Genel gider).
       İkisi de boş = bağımsız kayıt; hiçbir proje bütçesine sayılmaz. */
    private async Task ApplyScopeRuleAsync(Expense entity)
    {
        if (entity.TaskId.HasValue)
        {
            var task = await _taskRepository.GetAsync(entity.TaskId.Value); // tenant süzgeçli
            entity.ProjectId = task.ProjectId;
        }
    }

    private async Task ApplyFxStampAsync(Expense entity)
    {
        // entity.ProjectId kullanılır (girdi değil): kapsam kuralı projeyi
        // türetmiş olabilir, damga gerçek projeye göre basılmalı.
        var stamp = await _fxStamper.StampAsync(entity.ProjectId, entity.Currency, entity.Amount, entity.ExpenseDate);
        entity.BookAmount = stamp.BookAmount;
        entity.BookRate = stamp.BookRate;
        entity.DonorAmount = stamp.DonorAmount;
        entity.DonorRate = stamp.DonorRate;
        // Kur bulunamadıysa kilitlemiyoruz: kilit "bu rakam kesinleşti" demek,
        // boş bir donör karşılığı kesinleşmiş sayılmaz.
        entity.RateLocked = stamp.DonorAmount != null;
    }

    private Task EnsureProjectOpenAsync(Guid? projectId)
        => LazyServiceProvider.LazyGetRequiredService<ProjectManager>().EnsureOpenAsync(projectId);

    /// <summary>Kalem doğrulaması türetilmiş projeye göre yapılır — TaskId dolu
    /// girdide istemcinin ProjectId'si bağlayıcı değildir (kapsam kuralı).</summary>
    private async Task<Guid?> ResolveEffectiveProjectIdAsync(CreateUpdateExpenseDto input)
        => input.TaskId.HasValue
            ? (await _taskRepository.GetAsync(input.TaskId.Value)).ProjectId
            : input.ProjectId;

    /// <summary>
    /// Görevsiz kayıtta proje doğrudan istekten gelir ve hiç okunmuyordu: kayıt başka kiracının
    /// (ya da var olmayan) bir projesini gösterebiliyor, host'un kiracılar üstü bütçe özetinde o
    /// projenin toplamına sayılıyordu. Süzgeçli okuma yabancı projeyi "bulunamadı" sayar.
    /// Güncellemede yalnız DEĞİŞEN proje doğrulanır — projesi silinmiş kayıt düzenlenebilir kalır.
    /// </summary>
    private async Task EnsureProjectIsValidAsync(CreateUpdateExpenseDto input, Guid? currentProjectId)
    {
        if (!input.TaskId.HasValue && input.ProjectId.HasValue && input.ProjectId != currentProjectId)
        {
            await _projectRepository.GetAsync(input.ProjectId.Value);
        }
    }

    public override async Task<ExpenseDto> CreateAsync(CreateUpdateExpenseDto input)
    {
        await EnsureProjectIsValidAsync(input, currentProjectId: null);
        await EnsureProjectOpenAsync(await ResolveEffectiveProjectIdAsync(input)); // Faz 3
        // Kalem kuralı DTO attribute'uyla ifade edilemez (projeye bağlı koşullu
        // zorunluluk) — kaydetmeden önce burada doğrulanır.
        await _budgetManager.EnsureBudgetLineIsValidAsync(
            await ResolveEffectiveProjectIdAsync(input), input.BudgetLineId);

        var dto = await base.CreateAsync(input);

        // Kasa isteğe bağlı (kullanıcı kararı 2026-11-14): kasasız gider kasa hareketi
        // üretmez — gelirdeki kural. Bütçe ve raporlar gider kaydından toplanır, etkilenmez.
        if (input.CashAccountId.HasValue)
        {
            // FIN-01: Kasa hareketinde para birimi alanı yok; tutar kasanın para biriminde
            // sayılır. Kaydın para birimi farklıysa ham tutar yazmak bakiyeyi bozardı.
            // Kasasız giderde çözümleme HİÇ çalışmaz — kur aranmaz.
            var cashAmount = await _cashAmountResolver.ResolveAsync(
                input.CashAccountId.Value, input.Currency, input.Amount, input.ExpenseDate);

            // Otomatik kasa çıkış hareketi
            await _cashMovementRepository.InsertAsync(new CashMovement(
                GuidGenerator.Create(),
                input.CashAccountId.Value,
                CashMovementDirection.Out,
                cashAmount.Amount,
                input.ExpenseDate,
                "Gider: " + input.Title + cashAmount.DescribeRate(input.Currency),
                CashMovementSource.Expense,
                dto.Id,
                CurrentTenant.Id), autoSave: true);
        }

        await EvaluateBudgetRiskAsync(input);

        return dto;
    }

    public override async Task<ExpenseDto> UpdateAsync(Guid id, CreateUpdateExpenseDto input)
    {
        var currentProjectId = (await Repository.GetAsync(id)).ProjectId;
        await EnsureProjectIsValidAsync(input, currentProjectId);
        // Faz 3 · Kapalı projenin kaydı değişmez, kapalı projeye de taşınmaz.
        await EnsureProjectOpenAsync(currentProjectId);
        await EnsureProjectOpenAsync(await ResolveEffectiveProjectIdAsync(input));
        await _budgetManager.EnsureBudgetLineIsValidAsync(
            await ResolveEffectiveProjectIdAsync(input), input.BudgetLineId);

        var dto = await base.UpdateAsync(id, input);

        // Bağlı kasa hareketini senkronla: kasa sonradan seçildiyse hareket açılır,
        // kaldırıldıysa silinir (gelirdeki kural).
        var linked = await _cashMovementRepository.FirstOrDefaultAsync(
            x => x.ReferenceId == id && x.Source == CashMovementSource.Expense);
        if (input.CashAccountId.HasValue)
        {
            var cashAmount = await _cashAmountResolver.ResolveAsync(
                input.CashAccountId.Value, input.Currency, input.Amount, input.ExpenseDate);
            var description = "Gider: " + input.Title + cashAmount.DescribeRate(input.Currency);

            if (linked == null)
            {
                await _cashMovementRepository.InsertAsync(new CashMovement(
                    GuidGenerator.Create(), input.CashAccountId.Value, CashMovementDirection.Out,
                    cashAmount.Amount, input.ExpenseDate, description,
                    CashMovementSource.Expense, id, CurrentTenant.Id), autoSave: true);
            }
            else
            {
                linked.CashAccountId = input.CashAccountId.Value;
                linked.SetAmount(cashAmount.Amount);
                linked.MovementDate = input.ExpenseDate;
                linked.Description = description;
                await _cashMovementRepository.UpdateAsync(linked, autoSave: true);
            }
        }
        else if (linked != null)
        {
            await _cashMovementRepository.DeleteAsync(linked);
        }

        await EvaluateBudgetRiskAsync(input);

        return dto;
    }

    /// <summary>
    /// Harcama bütçe kalemine işlendikten sonra riski ölçer: eşik aşımı ertesi
    /// günün worker turuna bırakılsaydı uyarı geç kalırdı.
    /// <para>Kalemsiz gider bütçeye dokunmaz; ölçülecek bir şey yok.</para>
    /// </summary>
    private async Task EvaluateBudgetRiskAsync(CreateUpdateExpenseDto input)
    {
        if (input.BudgetLineId == null)
        {
            return;
        }

        var projectId = await ResolveEffectiveProjectIdAsync(input);
        if (projectId.HasValue)
        {
            await _budgetRiskEvaluator.EvaluateProjectAsync(projectId.Value);
        }
    }

    public override async Task DeleteAsync(Guid id)
    {
        await EnsureProjectOpenAsync((await Repository.GetAsync(id)).ProjectId); // Faz 3
        // ARCH-014: Önceki kod tüm linked CashMovement'leri belleğe yüklüyor sonra
        // foreach ile siliyor. Predicate overload'u tek aksiyonda halleder; audit
        // history korunur (change tracker üzerinden, DeleteDirectAsync DEĞİL).
        await _cashMovementRepository.DeleteAsync(
            x => x.ReferenceId == id && x.Source == CashMovementSource.Expense);

        await base.DeleteAsync(id);
    }

    /// <summary>
    /// "İlişkiyi değiştir…" — kaydın kapsamını taşır (görev / yalnız proje /
    /// bağımsız). Tam-DTO UpdateAsync yerine granüler uç: round-trip'te düşen
    /// bir alan kaydı sessizce silerdi (bkz. görev-form DTO tuzağı) ve taşıma
    /// tutar/kasa alanlarına hiç dokunmamalı.
    ///
    /// Yetki (handoff matrisi): taşıma bütçe toplamlarını değiştirir → finans
    /// yetkisi (Expenses.Edit) TEK BAŞINA yetmez, Tasks.Edit de aranır.
    /// Audit: değişiklik change-tracker'dan geçer; Expense entity-history
    /// seçicisinde olduğundan eski/yeni değerler otomatik audit'e düşer.
    /// </summary>
    public async Task<ExpenseDto> SetScopeAsync(Guid id, SetExpenseScopeDto input)
    {
        await CheckPolicyAsync(PlatformPermissions.Expenses.Edit);
        await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);

        var expense = await Repository.GetAsync(id);
        var oldProjectId = expense.ProjectId;
        await EnsureProjectOpenAsync(oldProjectId); // Faz 3

        if (input.TaskId.HasValue)
        {
            var task = await _taskRepository.GetAsync(input.TaskId.Value); // varlık + tenant
            expense.TaskId = task.Id;
            expense.ProjectId = task.ProjectId; // türetilir — girdideki ProjectId yok sayılır
        }
        else if (input.ProjectId.HasValue)
        {
            await _projectRepository.GetAsync(input.ProjectId.Value); // varlık + tenant
            expense.TaskId = null;
            expense.ProjectId = input.ProjectId;
        }
        else
        {
            expense.TaskId = null;
            expense.ProjectId = null; // bağımsız → Genel gider havuzu
        }

        await EnsureProjectOpenAsync(expense.ProjectId); // Faz 3 · kapalı projeye taşınmaz

        if (expense.ProjectId != oldProjectId)
        {
            // Bütçe kalemi projeye özgü: kayıt başka projeye (ya da havuza)
            // taşınınca eski kalem bağı geçersizleşir. Sessizce yanlış kaleme
            // yazmaktansa bağ düşürülür; kullanıcı yeni kalemi panelden seçer.
            expense.BudgetLineId = null;

            // Donör defteri projeye bağlı — taşınan kayıt yeni projenin
            // parasına göre yeniden damgalanır (güncellemedeki kuralla aynı).
            await ApplyFxStampAsync(expense);
        }

        await Repository.UpdateAsync(expense, autoSave: true);
        return await MapToGetOutputDtoAsync(expense);
    }

    /// <summary>
    /// /Tasks Finans paneli (PR-3b, tasarım 2b/3c). İki sorgu: (1) ara
    /// toplamlar DB'de GROUP BY (proje × para birimi) — kabul kriteri:
    /// istemcide toplama yok; (2) satırlar en yeni RowLimit kayıt, görev
    /// başlığı GİZLİLİK süzgeçli left join'den. Grupta görünen satır sayısı
    /// TotalCount'tan az olabilir; toplamlar yine tüm kümedendir.
    /// Genel gider (ProjectId boş) ayrı grup ve EN SONDA.
    /// </summary>
    /// <inheritdoc />
    public async Task<Apya.Platform.Invoices.Dtos.FinanceCrossCheckDto> GetInvoiceCrossCheckAsync(Guid id)
    {
        var result = new Apya.Platform.Invoices.Dtos.FinanceCrossCheckDto();

        // Fatura görme izni olmayana "fatura yok" bilgisi de verilmez.
        if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Invoices.Default))
        {
            return result;
        }

        var expense = await Repository.GetAsync(id);
        var check = LazyServiceProvider.LazyGetRequiredService<Apya.Platform.Invoices.FinanceCrossCheck>();
        result.ShouldWarn = await check.ExpenseLacksInvoiceAsync(expense);
        return result;
    }

    public async Task<ListResultDto<CashAccountLookupDto>> GetCashAccountLookupAsync()
    {
        var q = await _cashAccountRepository.GetQueryableAsync();
        var accounts = await AsyncExecuter.ToListAsync(q
            .Where(a => a.IsActive)
            .OrderBy(a => a.Name)
            .Select(a => new CashAccountLookupDto { Id = a.Id, Name = a.Name, Currency = a.Currency }));
        return new ListResultDto<CashAccountLookupDto>(accounts);
    }

    public async Task<ExpenseProjectGroupsDto> GetProjectGroupedAsync(GetExpensesInput input)
    {
        const int RowLimit = 500;

        var query = await CreateFilteredQueryAsync(input);

        var totals = await AsyncExecuter.ToListAsync(
            query.GroupBy(e => new { e.ProjectId, e.Currency })
                 .Select(g => new
                 {
                     g.Key.ProjectId,
                     g.Key.Currency,
                     Total = g.Sum(x => x.Amount),
                     Count = g.Count()
                 }));

        bool isImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
        bool canManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);
        var taskQuery = Apya.Platform.Tasks.TaskPrivacyQueryFilter.Apply(
            await _taskRepository.GetQueryableAsync(), isImpersonated, canManageTeam, CurrentUser.Id);

        var rows = await AsyncExecuter.ToListAsync(
            (from e in query
             join t in taskQuery on e.TaskId equals (Guid?)t.Id into tt
             from t in tt.DefaultIfEmpty()
             orderby e.ExpenseDate descending
             select new
             {
                 e.Id, e.Title, e.Amount, e.Currency, e.ExpenseDate, e.Category,
                 e.ProjectId, e.TaskId,
                 TaskTitle = t != null ? t.Title : null
             }).Take(RowLimit));

        var projectIds = totals.Where(x => x.ProjectId.HasValue)
            .Select(x => x.ProjectId!.Value).Distinct().ToList();
        var projects = projectIds.Count > 0
            ? await _projectRepository.GetListAsync(p => projectIds.Contains(p.Id))
            : new System.Collections.Generic.List<Project>();
        var projectMap = projects.ToDictionary(p => p.Id);

        var rowsByProject = rows.GroupBy(r => r.ProjectId)
            .ToDictionary(g => g.Key ?? Guid.Empty, g => g.ToList());

        ExpenseProjectGroupDto BuildGroup(Guid? projectId, string name, string? code)
        {
            var groupTotals = totals.Where(x => x.ProjectId == projectId).ToList();
            return new ExpenseProjectGroupDto
            {
                ProjectId = projectId,
                ProjectName = name,
                ProjectCode = code,
                TotalCount = groupTotals.Sum(x => x.Count),
                Totals = groupTotals
                    .GroupBy(x => x.Currency)
                    .Select(g => new ExpenseCurrencyTotalDto
                    {
                        Currency = g.Key,
                        Total = g.Sum(x => x.Total),
                        Count = g.Sum(x => x.Count)
                    })
                    .OrderBy(x => x.Currency)
                    .ToList(),
                Rows = rowsByProject.TryGetValue(projectId ?? Guid.Empty, out var list)
                    ? list.Select(r => new ExpenseGroupRowDto
                    {
                        Id = r.Id,
                        Title = r.Title,
                        Amount = r.Amount,
                        Currency = r.Currency,
                        ExpenseDate = r.ExpenseDate,
                        Category = r.Category,
                        TaskId = r.TaskId,
                        TaskTitle = r.TaskTitle
                    }).ToList()
                    : new System.Collections.Generic.List<ExpenseGroupRowDto>()
            };
        }

        var groups = projectMap.Values
            .OrderBy(p => p.Name)
            .Select(p => BuildGroup(p.Id, p.Name, p.Code))
            .ToList();

        // Genel gider EN SONDA (README toplama kuralı: "Bağımsız grubu en altta").
        if (totals.Any(x => x.ProjectId == null))
        {
            groups.Add(BuildGroup(null, "Genel gider", null));
        }

        return new ExpenseProjectGroupsDto
        {
            Groups = groups,
            GrandTotals = totals
                .GroupBy(x => x.Currency)
                .Select(g => new ExpenseCurrencyTotalDto
                {
                    Currency = g.Key,
                    Total = g.Sum(x => x.Total),
                    Count = g.Sum(x => x.Count)
                })
                .OrderBy(x => x.Currency)
                .ToList(),
            RowsTruncated = rows.Count >= RowLimit
        };
    }

    public override async Task<PagedResultDto<ExpenseDto>> GetListAsync(GetExpensesInput input)
    {
        var result = await base.GetListAsync(input);

        var accountIds = result.Items
            .Where(x => x.CashAccountId.HasValue)
            .Select(x => x.CashAccountId!.Value).Distinct().ToList();
        if (accountIds.Count > 0)
        {
            var accounts = await _cashAccountRepository.GetListAsync(a => accountIds.Contains(a.Id));
            var nameMap = accounts.ToDictionary(a => a.Id, a => a.Name);
            foreach (var dto in result.Items)
                if (dto.CashAccountId.HasValue && nameMap.TryGetValue(dto.CashAccountId.Value, out var name))
                    dto.CashAccountName = name;
        }

        // DOC-12 · Finans Merkezi'nin Gelir-Gider tablosunda gider satırından belgeye
        // gidilemiyordu. Belge yalnız DÖNEN satırlar için okunur (görünürlük listeden miras
        // kalır) ve yalnız belge izni olana verilir — bağlantı belge merkezinin indirme ucuna
        // gider, o uç aynı izni ister (proje konsolundaki kalıp: ProjectBudgetAppService).
        var expenseIds = result.Items.Select(x => x.Id).ToList();
        if (expenseIds.Count > 0
            && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Documents.Default))
        {
            var matchQ = await _matchRepository.GetQueryableAsync();
            var fileQ = await _documentFileRepository.GetQueryableAsync();
            var documents = await AsyncExecuter.ToListAsync(
                from m in matchQ
                join f in fileQ on m.DocumentFileId equals f.Id
                where expenseIds.Contains(m.ExpenseId) && f.LatestAttachmentId != null
                orderby m.CreationTime, m.Id
                select new { m.ExpenseId, AttachmentId = f.LatestAttachmentId!.Value, f.DisplayName });

            var byExpense = documents.ToLookup(d => d.ExpenseId);
            foreach (var dto in result.Items)
            {
                dto.Documents = byExpense[dto.Id]
                    .Select(d => new Apya.Platform.ProjectBudgets.Dtos.ProjectExpenseDocumentDto
                    {
                        AttachmentId = d.AttachmentId,
                        Name = d.DisplayName,
                        DownloadUrl = "/Documents?handler=DownloadAttachment&attachmentId=" + d.AttachmentId
                    })
                    .ToList();
            }
        }

        return result;
    }
}
