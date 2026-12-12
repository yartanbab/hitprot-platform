using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Apya.Platform.ProjectBudgets;

/// <summary>
/// Proje bütçesinin birden fazla varlığa dokunan kuralları. AppService bunları
/// yeniden yazmaz.
///
/// Buraya taşınmasının sebebi tek tek kuralların karmaşıklığı değil, hepsinin
/// AYNI ANDA doğru olması gerekmesi: bir revizyon hem kalem tutarlarını
/// değiştirir, hem geçmiş kaydı üretir, hem kesintiyi o kayda bağlar. Üçü ayrı
/// yerlerde yapılırsa biri atlandığında kimse fark etmez.
/// </summary>
public class ProjectBudgetManager : DomainService
{
    private readonly IRepository<ProjectBudgetLine, Guid> _lineRepository;
    private readonly IRepository<FundingTranche, Guid> _trancheRepository;
    private readonly IRepository<BudgetRevision, Guid> _revisionRepository;
    private readonly IRepository<Expense, Guid> _expenseRepository;
    private readonly IRepository<IncomeEntry, Guid> _incomeRepository;
    private readonly IRepository<TaskItem, Guid> _taskRepository;

    public ProjectBudgetManager(
        IRepository<ProjectBudgetLine, Guid> lineRepository,
        IRepository<FundingTranche, Guid> trancheRepository,
        IRepository<BudgetRevision, Guid> revisionRepository,
        IRepository<Expense, Guid> expenseRepository,
        IRepository<IncomeEntry, Guid> incomeRepository,
        IRepository<TaskItem, Guid> taskRepository)
    {
        _lineRepository = lineRepository;
        _trancheRepository = trancheRepository;
        _revisionRepository = revisionRepository;
        _expenseRepository = expenseRepository;
        _incomeRepository = incomeRepository;
        _taskRepository = taskRepository;
    }

    /// <summary>
    /// Kalem oluşturur. Kod proje içinde tekildir; boş kod serbesttir (kodsuz
    /// çalışan kiracılar var) ama doluysa çakışamaz.
    /// </summary>
    /// <param name="tenantId">PROJENİN kiracısı. Oturumunki değil: host, kiracının projesine kalem
    /// açınca kayıt kiracısız doğuyor ve kiracı kendi bütçesinde onu göremiyordu.</param>
    public async Task<ProjectBudgetLine> CreateLineAsync(
        Guid? tenantId,
        Guid projectId,
        string code,
        string name,
        decimal plannedAmount,
        decimal? approvedAmount = null,
        decimal? transferLimitPercent = null,
        Guid? parentId = null,
        decimal? grantAmount = null)
    {
        await EnsureCodeIsFreeAsync(projectId, code, excludedLineId: null);
        await EnsureParentIsValidAsync(projectId, lineId: null, parentId);

        var order = await NextLineOrderAsync(projectId);

        var line = new ProjectBudgetLine(
            GuidGenerator.Create(),
            tenantId,
            projectId,
            code,
            name,
            plannedAmount,
            approvedAmount ?? plannedAmount,
            order,
            transferLimitPercent);

        line.SetParent(parentId);
        line.SetGrantAmount(grantAmount);
        return line;
    }

    /// <summary>Kalemi günceller. Tutar değişimi revizyon DEĞİLDİR — bkz. <see cref="ApplyRevisionAsync"/>.</summary>
    public async Task UpdateLineAsync(
        ProjectBudgetLine line,
        string code,
        string name,
        decimal plannedAmount,
        decimal approvedAmount,
        decimal? transferLimitPercent,
        Guid? parentId = null,
        decimal? grantAmount = null)
    {
        await EnsureCodeIsFreeAsync(line.ProjectId, code, excludedLineId: line.Id);
        await EnsureParentIsValidAsync(line.ProjectId, line.Id, parentId);

        line.SetCode(code);
        line.SetName(name);
        line.SetAmounts(plannedAmount, approvedAmount);
        line.SetTransferLimit(transferLimitPercent);
        line.SetParent(parentId);
        // Tutardan SONRA: pay yeni onaylanan tutara göre doğrulanır.
        line.SetGrantAmount(grantAmount);
    }

    /// <summary>
    /// Kalemi siler. Bağlı gider/gelir kaydı varsa REDDEDER: kaydı sessizce
    /// kalemsiz bırakmak, harcamayı bütçeden görünmez yapar.
    /// </summary>
    public async Task DeleteLineAsync(ProjectBudgetLine line)
    {
        var expenseCount = await _expenseRepository.CountAsync(x => x.BudgetLineId == line.Id);
        var incomeCount = await _incomeRepository.CountAsync(x => x.BudgetLineId == line.Id);

        if (expenseCount + incomeCount > 0)
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineInUse)
                .WithData("LineName", line.Name)
                .WithData("RecordCount", expenseCount + incomeCount);

        // Alt kalemler sessizce yetim (ana kalem) bırakılmaz — ağaç kullanıcının haberi olmadan değişirdi.
        if (await _lineRepository.CountAsync(x => x.ParentId == line.Id) > 0)
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineHasChildren)
                .WithData("LineName", line.Name);

        await _lineRepository.DeleteAsync(line);
    }

    /// <summary>
    /// Bir gelir/gider kaydının kalem seçimini doğrular. Kural (kullanıcı kararı
    /// 2026-09-01): kalem, PROJENİN KALEMİ VARSA zorunludur.
    ///
    /// "Proje seçilince koşulsuz zorunlu" DEĞİL: bugün hiçbir projede kalem yok,
    /// o kural mevcut kullanıcıların gider girişini anında kilitlerdi. Kalem
    /// tanımlayan takım otomatik olarak disipline girer, tanımlamayan engellenmez.
    /// </summary>
    public async Task EnsureBudgetLineIsValidAsync(Guid? projectId, Guid? budgetLineId)
    {
        if (projectId == null)
        {
            // Projesiz kayıtta kalem anlamsız — sessizce yok saymak yerine reddedilir,
            // aksi halde ekranda seçili görünen kalem kaydedilmemiş olurdu.
            if (budgetLineId != null)
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineProjectMismatch)
                    .WithData("BudgetLineId", budgetLineId);

            return;
        }

        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId.Value);

        if (lines.Count == 0)
        {
            if (budgetLineId != null)
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineProjectMismatch)
                    .WithData("BudgetLineId", budgetLineId);

            return;
        }

        if (budgetLineId == null)
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineRequired);

        if (lines.All(x => x.Id != budgetLineId.Value))
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineProjectMismatch)
                .WithData("BudgetLineId", budgetLineId)
                .WithData("ProjectId", projectId);
    }

    /// <summary>
    /// 🔴 FIN-06 · Tahsilatın bağlanacağı gelir kaydını doğrular.
    ///
    /// <para>Tahsilat, gönderilen gelir kaydı kimliğini HİÇ doğrulamadan yazıyordu. Üç şey
    /// mümkündü: var olmayan bir kimlik, başka projenin (hatta başka kiracının) geliri, ve
    /// aynı gelirin iki dilime birden bağlanması — o zaman aynı para iki dilimin tahsilatı
    /// sayılır.</para>
    ///
    /// <para>Tahsilat sıfırlanıyorsa doğrulanacak bir şey yoktur: dilim bağı zaten temizler
    /// (<see cref="FundingTranche.RegisterCollection"/>).</para>
    /// </summary>
    public async Task EnsureIncomeEntryIsLinkableAsync(
        FundingTranche tranche, Guid? incomeEntryId, decimal receivedAmount)
    {
        if (incomeEntryId == null || receivedAmount <= 0)
        {
            return;
        }

        var income = await _incomeRepository.FindAsync(incomeEntryId.Value);

        // Başka kiracının kaydı "yok" sayılır: var olduğunu söylemek bile sızıntıdır.
        if (income == null || income.TenantId != tranche.TenantId)
            throw new BusinessException(PlatformDomainErrorCodes.TrancheIncomeEntryNotFound)
                .WithData("IncomeEntryId", incomeEntryId);

        if (income.ProjectId != tranche.ProjectId)
            throw new BusinessException(PlatformDomainErrorCodes.TrancheIncomeEntryProjectMismatch)
                .WithData("IncomeEntryId", incomeEntryId)
                .WithData("ProjectId", tranche.ProjectId);

        // Kendi bağını yeniden kaydeden dilim kendisiyle çakışmaz.
        var other = await _trancheRepository.FirstOrDefaultAsync(
            t => t.IncomeEntryId == incomeEntryId && t.Id != tranche.Id);

        if (other != null)
            throw new BusinessException(PlatformDomainErrorCodes.TrancheIncomeEntryAlreadyLinked)
                .WithData("SequenceNo", other.SequenceNo);
    }

    /// <summary>
    /// 🔴 FIN-06 · Bir fon diliminin tahsilatına bağlı gelir kaydı silinemez ve başka
    /// projeye taşınamaz.
    ///
    /// <para>Aynı sınıftaki <see cref="DeleteLineAsync"/> ile AYNI ilke: bağlı kaydı sessizce
    /// koparmak yerine REDDET. Gelir silinince dilim "tahsil edildi" + var olmayan bir
    /// kimlikle kalıyordu; bağı sessizce temizlemek de tahsilatı gelir kayıtlarından
    /// görünmez yapardı. Kullanıcı önce tahsilattaki bağı kaldırır, sonra siler.</para>
    /// </summary>
    public async Task EnsureIncomeEntryCanBeDeletedAsync(Guid incomeEntryId)
    {
        var tranche = await _trancheRepository.FirstOrDefaultAsync(t => t.IncomeEntryId == incomeEntryId);

        if (tranche != null)
            throw new BusinessException(PlatformDomainErrorCodes.IncomeEntryLinkedToTranche)
                .WithData("SequenceNo", tranche.SequenceNo);
    }

    /// <summary>
    /// FIN-06 · Bağlı gelir yalnız dilimin projesinde kalabilir. Proje DEĞİŞMİYORSA
    /// güncelleme serbesttir (başlık, tutar, tarih düzeltilebilir); "projesiz" yapmak da
    /// bir taşımadır ve reddedilir.
    /// </summary>
    public async Task EnsureIncomeEntryCanMoveToProjectAsync(Guid incomeEntryId, Guid? newProjectId)
    {
        var tranche = await _trancheRepository.FirstOrDefaultAsync(t => t.IncomeEntryId == incomeEntryId);

        if (tranche != null && tranche.ProjectId != newProjectId)
            throw new BusinessException(PlatformDomainErrorCodes.IncomeEntryLinkedToTranche)
                .WithData("SequenceNo", tranche.SequenceNo);
    }

    /// <summary>
    /// Görevin bütçe bağını doğrular. İki kural:
    ///   1) Kalem, görevin projesine ait olmalı.
    ///   2) Aynı kalemdeki görev planlarının TOPLAMI kalemin onaylanan tutarını
    ///      aşamaz — aksi halde kalem bütçesi kâğıt üstünde iki kez dağıtılırdı.
    ///
    /// <paramref name="excludeTaskId"/> güncellemede kendi eski tutarını hesaba
    /// katmamak için: yoksa görev kendi planını "başka bir görevin planı" sanıp
    /// kendini bloke ederdi.
    /// </summary>
    public async Task EnsureTaskBudgetIsValidAsync(
        Guid? projectId,
        Guid? budgetLineId,
        decimal? plannedAmount,
        Guid? excludeTaskId = null)
    {
        if (budgetLineId == null)
        {
            return;
        }

        var line = await _lineRepository.FindAsync(x => x.Id == budgetLineId.Value);
        if (line == null || projectId == null || line.ProjectId != projectId.Value)
            throw new BusinessException(PlatformDomainErrorCodes.TaskBudgetLineProjectMismatch)
                .WithData("BudgetLineId", budgetLineId);

        if (plannedAmount is null or <= 0)
        {
            return;
        }

        var siblings = await _taskRepository.GetListAsync(x =>
            x.BudgetLineId == budgetLineId.Value
            && x.PlannedAmount != null
            && (excludeTaskId == null || x.Id != excludeTaskId.Value));

        var total = siblings.Sum(x => x.PlannedAmount!.Value) + plannedAmount.Value;

        if (total > line.ApprovedAmount)
            throw new BusinessException(PlatformDomainErrorCodes.TaskBudgetExceedsLine)
                .WithData("LineName", line.Name)
                .WithData("LineAmount", line.ApprovedAmount)
                .WithData("RequestedTotal", total);
    }

    /// <summary>Projedeki bir sonraki dilim sırası.</summary>
    public async Task<int> NextTrancheSequenceAsync(Guid projectId)
    {
        var tranches = await _trancheRepository.GetListAsync(x => x.ProjectId == projectId);
        return tranches.Count == 0 ? 1 : tranches.Max(x => x.SequenceNo) + 1;
    }

    /// <param name="tenantId">Projenin kiracısı — bkz. <see cref="CreateLineAsync"/>.</param>
    public async Task<FundingTranche> CreateTrancheAsync(
        Guid? tenantId,
        Guid projectId,
        decimal plannedAmount,
        DateTime? plannedDate,
        string? title,
        string? note)
    {
        var sequenceNo = await NextTrancheSequenceAsync(projectId);

        return new FundingTranche(
            GuidGenerator.Create(),
            tenantId,
            projectId,
            sequenceNo,
            plannedAmount,
            plannedDate,
            title,
            note);
    }

    public Task<TrancheDeduction> AddDeductionAsync(
        FundingTranche tranche,
        decimal amount,
        string reason,
        DateTime deductionDate)
        => Task.FromResult(tranche.AddDeduction(GuidGenerator.Create(), amount, reason, deductionDate));

    /// <summary>
    /// Bütçe revizyonu uygular: geçmiş kaydını üretir, kalem tutarlarını değiştirir
    /// ve isteğe bağlı olarak bunu tetikleyen kesintiyi kayda bağlar. Üçü tek
    /// işlemdedir; hiçbiri tek başına anlamlı değil.
    /// </summary>
    /// <param name="tenantId">Projenin kiracısı — bkz. <see cref="CreateLineAsync"/>.</param>
    /// <param name="changes">Kalem id → yeni onaylanan tutar. Değişmeyen kalem verilmez.</param>
    public async Task<BudgetRevision> ApplyRevisionAsync(
        Guid? tenantId,
        Guid projectId,
        string reason,
        DateTime effectiveDate,
        IReadOnlyDictionary<Guid, decimal> changes,
        TrancheDeduction? sourceDeduction = null)
    {
        if (changes == null || changes.Count == 0)
            throw new BusinessException(PlatformDomainErrorCodes.BudgetRevisionEmpty);

        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        var byId = lines.ToDictionary(x => x.Id);

        // Önce DOĞRULA, sonra yaz: yarısı uygulanmış bir revizyon, hiç uygulanmamış
        // olandan çok daha kötüdür.
        foreach (var (lineId, newAmount) in changes)
        {
            if (!byId.ContainsKey(lineId))
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineProjectMismatch)
                    .WithData("BudgetLineId", lineId)
                    .WithData("ProjectId", projectId);

            if (newAmount < 0)
                throw new BusinessException(PlatformDomainErrorCodes.BudgetRevisionAmountInvalid)
                    .WithData("BudgetLineId", lineId)
                    .WithData("NewAmount", newAmount);
        }

        var revisionNo = await NextRevisionNoAsync(projectId);
        var revision = new BudgetRevision(
            GuidGenerator.Create(),
            tenantId,
            projectId,
            revisionNo,
            reason,
            effectiveDate);

        foreach (var (lineId, newAmount) in changes)
        {
            var line = byId[lineId];
            revision.AddLine(GuidGenerator.Create(), lineId, line.ApprovedAmount, newAmount);
            line.ApplyRevisedAmount(newAmount);
            await _lineRepository.UpdateAsync(line);
        }

        revision.SealTotal(lines.Sum(x => x.ApprovedAmount));
        await _revisionRepository.InsertAsync(revision);

        sourceDeduction?.MarkAppliedToBudget(revision.Id);

        return revision;
    }

    public async Task<int> NextRevisionNoAsync(Guid projectId)
    {
        var revisions = await _revisionRepository.GetListAsync(x => x.ProjectId == projectId);
        return revisions.Count == 0 ? 1 : revisions.Max(x => x.RevisionNo) + 1;
    }

    private async Task EnsureCodeIsFreeAsync(Guid projectId, string? code, Guid? excludedLineId)
    {
        var clean = (code ?? string.Empty).Trim();
        if (clean.Length == 0)
        {
            return;
        }

        var existing = await _lineRepository.FindAsync(x =>
            x.ProjectId == projectId && x.Code == clean && (excludedLineId == null || x.Id != excludedLineId));

        if (existing != null)
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineCodeAlreadyExists)
                .WithData("Code", clean);
    }

    private async Task<int> NextLineOrderAsync(Guid projectId)
    {
        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        return lines.Count == 0 ? 1 : lines.Max(x => x.Order) + 1;
    }

    /// <summary>
    /// Üst kalem seçimini doğrular: aynı projede olmalı, kalem kendisinin ya da kendi
    /// alt kaleminin altına giremez (döngü) ve ağaç <see cref="ProjectBudgetConsts.MaxLineDepth"/>
    /// düzeyi aşamaz — taşınan kalemin kendi alt ağacı da hesaba katılır.
    /// </summary>
    private async Task EnsureParentIsValidAsync(Guid projectId, Guid? lineId, Guid? parentId)
    {
        if (parentId == null)
        {
            return;
        }

        var lines = await _lineRepository.GetListAsync(x => x.ProjectId == projectId);
        var byId = lines.ToDictionary(x => x.Id);

        if (parentId == lineId || !byId.ContainsKey(parentId.Value))
            throw ParentInvalid();

        // Üst kalemin derinliği (ana kalem = 1); yolda kalemin kendisi çıkarsa döngüdür.
        var parentDepth = 0;
        for (Guid? cursor = parentId; cursor != null; cursor = byId.TryGetValue(cursor.Value, out var l) ? l.ParentId : null)
        {
            if (cursor == lineId || ++parentDepth > ProjectBudgetConsts.MaxLineDepth)
                throw ParentInvalid();
        }

        var subtreeHeight = lineId == null ? 1 : SubtreeHeight(lineId.Value, lines);
        if (parentDepth + subtreeHeight > ProjectBudgetConsts.MaxLineDepth)
            throw ParentInvalid();
    }

    private static int SubtreeHeight(Guid lineId, List<ProjectBudgetLine> lines)
    {
        var children = lines.Where(x => x.ParentId == lineId).ToList();
        return children.Count == 0 ? 1 : 1 + children.Max(c => SubtreeHeight(c.Id, lines));
    }

    private static BusinessException ParentInvalid()
        => new BusinessException(PlatformDomainErrorCodes.BudgetLineParentInvalid)
            .WithData("MaxDepth", ProjectBudgetConsts.MaxLineDepth);
}
