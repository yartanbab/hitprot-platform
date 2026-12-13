using Volo.Abp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Identity;
using Apya.Platform.Permissions;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;

namespace Apya.Platform.Tasks
{
    // SEC-013: Çıplak [Authorize] otomatik API'de (/api/app/task) Tasks.Default'ı atlıyordu.
    [Authorize(PlatformPermissions.Tasks.Default)]
    public class TaskAppService :
        CrudAppService<
            TaskItem,
            TaskDto,
            Guid,
            GetTasksInput, // 1. KİLİT NOKTA: PagedAndSorted... yerine kendi filtre DTO'muzu koyduk!
            CreateUpdateTaskDto>,
        ITaskAppService
    {
        private readonly IIdentityUserRepository _userRepository;
        private readonly IRepository<TaskComment, Guid> _commentRepository;
        private readonly IRepository<TaskAttachment, Guid> _attachmentRepository;
        private readonly IRepository<TaskDependency, Guid> _dependencyRepository;
        private readonly IRepository<TaskTimeLog, Guid> _timeLogRepository;
        private readonly IRepository<IdentityUser, Guid> _identityRepository;
        private readonly IRepository<Apya.Platform.Projects.BoardColumn, Guid> _boardColumnRepository;
        private readonly IRepository<Tag, Guid> _tagRepository;
        private readonly IRepository<TaskTagAssignment, Guid> _taskTagRepository;
        private readonly IRepository<TaskFeatureAssignment, Guid> _featureAssignmentRepository;
        private readonly IRepository<TaskChecklistItem, Guid> _checklistRepository;
        private readonly IRepository<TaskDocument, Guid> _documentRepository;
        private readonly IRepository<TaskFormLink, Guid> _formLinkRepository;
        private readonly IRepository<Apya.Platform.DynamicAssets.AppDocument, Guid> _appDocumentRepository;
        private readonly IRepository<Apya.Platform.DynamicAssets.AppResponse, Guid> _appResponseRepository;
        private readonly IRepository<TaskFavorite, Guid> _favoriteRepository;
        private readonly IRepository<TaskWatcher, Guid> _watcherRepository;
        private readonly TaskManager _taskManager;
        private readonly Apya.Platform.IssueTasks.IssueTaskManager _issueTaskManager;
        private readonly IRepository<Expense, Guid> _expenseRepository;
        private readonly IRepository<IncomeEntry, Guid> _incomeRepository;
        private readonly IRepository<Apya.Platform.Invoices.Invoice, Guid> _invoiceRepository;
        private readonly IRepository<Apya.Platform.Projects.Project, Guid> _projectLookupRepository;
        private readonly IRepository<TaskShareLink, Guid> _shareLinkRepository;
        private readonly ILocalEventBus _localEventBus;
        private readonly Apya.Platform.ProjectBudgets.ProjectBudgetManager _budgetManager;
        private readonly IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid> _budgetLineRepository;

        public TaskAppService(
            IRepository<TaskItem, Guid> repository,
            IIdentityUserRepository userRepository,
            IRepository<TaskComment, Guid> commentRepository,
            IRepository<TaskAttachment, Guid> attachmentRepository,
            IRepository<TaskDependency, Guid> dependencyRepository,
            IRepository<TaskTimeLog, Guid> timeLogRepository,
            IRepository<IdentityUser, Guid> identityRepository,
            IRepository<Apya.Platform.Projects.BoardColumn, Guid> boardColumnRepository,
            IRepository<Tag, Guid> tagRepository,
            IRepository<TaskTagAssignment, Guid> taskTagRepository,
            IRepository<TaskFeatureAssignment, Guid> featureAssignmentRepository,
            IRepository<TaskChecklistItem, Guid> checklistRepository,
            IRepository<TaskDocument, Guid> documentRepository,
            IRepository<TaskFormLink, Guid> formLinkRepository,
            IRepository<Apya.Platform.DynamicAssets.AppDocument, Guid> appDocumentRepository,
            IRepository<Apya.Platform.DynamicAssets.AppResponse, Guid> appResponseRepository,
            IRepository<TaskFavorite, Guid> favoriteRepository,
            IRepository<TaskWatcher, Guid> watcherRepository,
            TaskManager taskManager,
            Apya.Platform.IssueTasks.IssueTaskManager issueTaskManager,
            IRepository<Expense, Guid> expenseRepository,
            IRepository<IncomeEntry, Guid> incomeRepository,
            IRepository<Apya.Platform.Invoices.Invoice, Guid> invoiceRepository,
            IRepository<Apya.Platform.Projects.Project, Guid> projectLookupRepository,
            IRepository<TaskShareLink, Guid> shareLinkRepository,
            ILocalEventBus localEventBus,
            Apya.Platform.ProjectBudgets.ProjectBudgetManager budgetManager,
            IRepository<Apya.Platform.ProjectBudgets.ProjectBudgetLine, Guid> budgetLineRepository)
            : base(repository)
        {
            _budgetManager         = budgetManager;
            _budgetLineRepository  = budgetLineRepository;
            _userRepository        = userRepository;
            _commentRepository     = commentRepository;
            _attachmentRepository  = attachmentRepository;
            _dependencyRepository  = dependencyRepository;
            _timeLogRepository     = timeLogRepository;
            _identityRepository    = identityRepository;
            _boardColumnRepository = boardColumnRepository;
            _tagRepository         = tagRepository;
            _taskTagRepository     = taskTagRepository;
            _featureAssignmentRepository = featureAssignmentRepository;
            _checklistRepository   = checklistRepository;
            _documentRepository    = documentRepository;
            _formLinkRepository    = formLinkRepository;
            _appDocumentRepository = appDocumentRepository;
            _appResponseRepository = appResponseRepository;
            _favoriteRepository    = favoriteRepository;
            _watcherRepository     = watcherRepository;
            _taskManager           = taskManager;
            _issueTaskManager      = issueTaskManager;
            _expenseRepository     = expenseRepository;
            _incomeRepository      = incomeRepository;
            _invoiceRepository     = invoiceRepository;
            _projectLookupRepository = projectLookupRepository;
            _shareLinkRepository   = shareLinkRepository;
            _localEventBus         = localEventBus;

            CreatePolicyName = PlatformPermissions.Tasks.Create;
            UpdatePolicyName = PlatformPermissions.Tasks.Edit;
            DeletePolicyName = PlatformPermissions.Tasks.Delete;
        }

        // --- 1. GET (Tek Kayıt) ---
        public override async Task<TaskDto> GetAsync(Guid id)
        {
            var query = await Repository.GetQueryableAsync();
            var task = await query
                .Include(x => x.Assignee)
                .Include(x => x.SubTasks)
                .Include(x => x.Comments)
                .Include(x => x.Attachments)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (task == null) throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(TaskItem), id);

            // Kapsamlı Rol ve Gizlilik Kontrolü (APYA-22)
            await EnsureTaskPrivacyAllowedAsync(task);

            var taskDto = ObjectMapper.Map<TaskItem, TaskDto>(task);
            if (task.Assignee != null)
            {
                // Sorumlu adını atama seçicisiyle (name+surname) tutarlı göster; boşsa kullanıcı adına düş
                var assigneeFull = string.Join(" ", new[] { task.Assignee.Name, task.Assignee.Surname }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                taskDto.AssigneeName = string.IsNullOrWhiteSpace(assigneeFull) ? task.Assignee.UserName : assigneeFull;
            }

            // Bütçe bağının GÖSTERİM bilgisi: kalem adı ve kalemde kalan yer.
            // "Kalan", görev planı girilirken "ne kadar yer var" sorusunun cevabı;
            // kalemin onaylanan tutarından DİĞER görevlerin planları düşülür.
            if (task.BudgetLineId.HasValue
                && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ViewBudget))
            {
                var line = await _budgetLineRepository.FindAsync(x => x.Id == task.BudgetLineId.Value);
                if (line != null)
                {
                    taskDto.BudgetLineName = string.IsNullOrWhiteSpace(line.Code)
                        ? line.Name
                        : $"{line.Code} · {line.Name}";

                    var siblings = await Repository.GetListAsync(x =>
                        x.BudgetLineId == line.Id && x.PlannedAmount != null && x.Id != task.Id);
                    taskDto.BudgetLineRemaining = line.ApprovedAmount - siblings.Sum(x => x.PlannedAmount!.Value);
                }
            }

            // Üst görev görünür olsa da alt görevler KENDİ gizlilik kuralına tabi (APYA-22) —
            // aksi halde gizli bir alt görevin başlığı, onu görme yetkisi olmayan bir
            // kullanıcıya (aynı paylaşılan üst görevi görebilen biri) sızardı.
            if (taskDto.SubTasks != null && taskDto.SubTasks.Count > 0)
            {
                bool subIsImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
                bool subCanManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);
                var visibleSubtaskIds = task.SubTasks
                    .Where(sub => IsTaskVisible(sub, subIsImpersonated, subCanManageTeam))
                    .Select(sub => sub.Id)
                    .ToHashSet();
                taskDto.SubTasks = taskDto.SubTasks.Where(s => visibleSubtaskIds.Contains(s.Id)).ToList();
            }

            // Populate usernames for comments
            if (taskDto.Comments != null && taskDto.Comments.Any())
            {
                var commentUserIds = task.Comments.Select(c => c.CreatorId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
                var commentUsers = await _identityRepository.GetListAsync(u => commentUserIds.Contains(u.Id));
                var userMap = commentUsers.ToDictionary(u => u.Id, u => TaskPersonName.Of(u.Name, u.Surname, u.UserName));
                
                foreach (var c in taskDto.Comments)
                {
                    var entityComment = task.Comments.FirstOrDefault(x => x.Id == c.Id);
                    c.AuthorName = (entityComment?.CreatorId.HasValue == true && userMap.ContainsKey(entityComment.CreatorId.Value)) ? userMap[entityComment.CreatorId.Value] : "Bilinmeyen Kullanıcı";
                    c.AuthorId = entityComment?.CreatorId;
                    c.IsOwn = entityComment?.CreatorId == CurrentUser.Id;
                }
            }

            // Populate usernames for attachments
            if (taskDto.Attachments != null && taskDto.Attachments.Any())
            {
                var attUserIds = task.Attachments.Select(a => a.CreatorId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
                var attUsers = await _identityRepository.GetListAsync(u => attUserIds.Contains(u.Id));
                var userMap = attUsers.ToDictionary(u => u.Id, u => TaskPersonName.Of(u.Name, u.Surname, u.UserName));
                
                foreach (var a in taskDto.Attachments)
                {
                    var entityAtt = task.Attachments.FirstOrDefault(x => x.Id == a.Id);
                    a.UploaderName = (entityAtt?.CreatorId.HasValue == true && userMap.ContainsKey(entityAtt.CreatorId.Value)) ? userMap[entityAtt.CreatorId.Value] : "Sistem";
                    a.DownloadUrl = "/file/get/" + entityAtt?.StoredFileName;
                }
            }

            // --- BAĞIMLILIKLARIN EKLENMESİ (APYA-30) ---
            var dependencies = await _dependencyRepository.GetListAsync(x => x.TaskId == id);
            taskDto.PredecessorIds = dependencies.Select(d => d.PredecessorTaskId).ToList();

            await PopulateTagsAsync(new List<TaskDto> { taskDto });
            await HideInvisibleParentTitlesAsync(new List<TaskDto> { taskDto });

            // Mevcut kullanıcının favorisi / takibi mi (TaskFavorite + TaskWatcher join)
            var favUserId = CurrentUser.Id;
            if (favUserId != null)
            {
                taskDto.IsFavorite = await _favoriteRepository.FindAsync(f => f.TaskId == id && f.UserId == favUserId.Value) != null;
                taskDto.IsWatched = await _watcherRepository.FindAsync(w => w.TaskId == id && w.UserId == favUserId.Value) != null;
            }

            // B-15 · İzleyenler görünür (bildirim kime gidiyor).
            var watcherIds = (await _watcherRepository.GetListAsync(w => w.TaskId == id)).Select(w => w.UserId).ToList();
            if (watcherIds.Count > 0)
            {
                taskDto.WatcherNames = (await _identityRepository.GetListAsync(u => watcherIds.Contains(u.Id)))
                    .Select(u => TaskPersonName.Of(u.Name, u.Surname, u.UserName))
                    .OrderBy(n => n, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), true))
                    .ToList();
            }

            // Harcanan süre: kapanmış zaman kayıtlarının toplamı (detay ekranındaki
            // "Harcanan / tahmin" hücresi ve tahmin kullanım çubuğu bunu kullanır).
            var logs = await _timeLogRepository.GetListAsync(l => l.TaskId == id);
            var totalSeconds = logs
                .Where(l => l.EndTime.HasValue)
                .Sum(l => l.SecondsSpent ?? (long)(l.EndTime!.Value - l.StartTime).TotalSeconds);
            taskDto.SpentHours = Math.Round(totalSeconds / 3600m, 2);

            // Göreve bağlı finans — izinle gate'lenir (finansal veri sızıntısını önler)
            if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Expenses.Default))
            {
                var taskExpenses = await _expenseRepository.GetListAsync(e => e.TaskId == id);
                taskDto.Expenses = taskExpenses
                    .Select(e => new TaskFinanceLineDto { Id = e.Id, Title = e.Title, Amount = e.Amount, Currency = e.Currency, Date = e.ExpenseDate })
                    .ToList();
            }
            if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Incomes.Default))
            {
                var taskIncomes = await _incomeRepository.GetListAsync(i => i.TaskId == id);
                taskDto.Incomes = taskIncomes
                    .Select(i => new TaskFinanceLineDto { Id = i.Id, Title = i.Title, Amount = i.Amount, Currency = i.Currency, Date = i.IncomeDate })
                    .ToList();
            }
            if (await AuthorizationService.IsGrantedAsync(PlatformPermissions.Invoices.Default))
            {
                var taskInvoices = await _invoiceRepository.GetListAsync(x => x.TaskId == id);
                taskDto.Invoices = taskInvoices
                    .OrderByDescending(x => x.InvoiceDate)
                    .Select(x => new TaskInvoiceLineDto
                    {
                        Id = x.Id,
                        InvoiceNumber = x.InvoiceNumber,
                        InvoiceDate = x.InvoiceDate,
                        DueDate = x.DueDate,
                        TotalAmount = x.TotalAmount,
                        Currency = x.Currency,
                        Status = x.Status,
                        Direction = x.Direction,
                    })
                    .ToList();
            }

            // Özel kanban kolonu adı (liste "Durum" sütunu + modal dropdown)
            if (task.BoardColumnId.HasValue)
            {
                var col = await _boardColumnRepository.FindAsync(task.BoardColumnId.Value);
                taskDto.BoardColumnName = col?.Name;
            }

            return taskDto;
        }

        // --- 1b. GET LIST (özel kolon adlarını batch doldurur) ---
        /// <summary>
        /// QA-27 · Son tarihe göre sıralamada son tarihsiz görevler HER sağlayıcıda sona gider (SQL Server artan
        /// sırada NULL'u başa koyar, PostgreSQL sona). Diğer sütunlar ABP'nin dinamik sıralamasıyla.
        /// </summary>
        protected override IQueryable<TaskItem> ApplySorting(IQueryable<TaskItem> query, GetTasksInput input)
        {
            var sorting = input.Sorting?.Trim();
            if (sorting != null && sorting.StartsWith("dueDate", StringComparison.OrdinalIgnoreCase))
            {
                var nullsLast = query.OrderBy(t => t.DueDate == null);
                return sorting.EndsWith("desc", StringComparison.OrdinalIgnoreCase)
                    ? nullsLast.ThenByDescending(t => t.DueDate).ThenBy(t => t.Title)
                    : nullsLast.ThenBy(t => t.DueDate).ThenBy(t => t.Title);
            }

            return base.ApplySorting(query, input);
        }

        public override async Task<PagedResultDto<TaskDto>> GetListAsync(GetTasksInput input)
        {
            var result = await base.GetListAsync(input);
            await PopulateBoardColumnNamesAsync(result.Items);
            await PopulateTagsAsync(result.Items);
            await PopulateFavoritesAsync(result.Items);
            await PopulateSubTaskCountsAsync(result.Items);
            await PopulateProjectNamesAsync(result.Items);
            await PopulateCardMetaAsync(result.Items);   // Faz 7: yorum/ek sayısı + engelli
            await HideInvisibleParentTitlesAsync(result.Items);
            return result;
        }

        /// <summary>
        /// Gizli üst görevin BAŞLIĞI, o görevi göremeyen kullanıcıya gitmez (APYA-22). Alt görev gizli
        /// olmayabilir; liste satırı, pano kartı ve detay üst görevin adını basıyordu.
        /// </summary>
        private async Task HideInvisibleParentTitlesAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            var parentIds = items.Where(i => i.ParentTaskId.HasValue && i.ParentTaskTitle != null)
                .Select(i => i.ParentTaskId!.Value).Distinct().ToList();
            if (parentIds.Count == 0) return;

            var parents = (await Repository.GetQueryableAsync()).Where(t => parentIds.Contains(t.Id));
            var visible = (await AsyncExecuter.ToListAsync(
                (await ApplyPrivacyFilterAsync(parents)).Select(t => t.Id))).ToHashSet();

            foreach (var item in items)
            {
                if (item.ParentTaskId.HasValue && !visible.Contains(item.ParentTaskId.Value))
                {
                    item.ParentTaskTitle = null;
                }
            }
        }

        // Bir görevin bu kullanıcıya gizlilik kuralına göre görünür olup olmadığı —
        // hem EnsureTaskPrivacyAllowedAsync'in fırlatma kararı hem de GetAsync'in
        // alt görev listesi filtresi (Faz 4) BUNU kullanır, kural tek yerde yaşar.
        private bool IsTaskVisible(TaskItem task, bool isImpersonated, bool canManageTeam)
        {
            if (!task.IsPrivate) return true;
            if (isImpersonated) return false;
            return canManageTeam || task.CreatorId == CurrentUser.Id || task.AssigneeId == CurrentUser.Id;
        }

        // Kapsamlı Rol ve Gizlilik Kontrolü (APYA-22) — GetAsync ile paylaşılan tek kopya.
        // Gizli bir görev; oluşturan, atanan veya Projects.ManageTeam yetkisi olmayan
        // kullanıcıya kapalıdır. Impersonation ile açılan oturumlar hiçbir gizli görevi göremez.
        private async Task EnsureTaskPrivacyAllowedAsync(TaskItem task)
        {
            bool isImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
            bool canManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);

            if (!IsTaskVisible(task, isImpersonated, canManageTeam))
            {
                if (isImpersonated)
                {
                    throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskViewImpersonationDenied);
                }

                throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskViewPrivateDenied);
            }
        }

        /// <summary>
        /// Görevi DEĞİŞTİREN her ucun ortak kapısı: gizli görev kontrolü + sahiplik kuralı
        /// (oluşturan ya da atanan; değilse Projects.ManageTeam). Uca özgü izin (Edit,
        /// ChangeStatus, Assign) metot özniteliğindedir. Tam güncelleme bu kuralı
        /// uyguluyordu ama durum, öncelik, erteleme, iptal, atama ve kontrol listesi uçları
        /// atlıyordu: salt-okur stajyer takvimden görev tamamlayıp erteleyebiliyor, çalışan
        /// başkasının görevinin önceliğini değiştirebiliyordu.
        /// </summary>
        /// <summary>
        /// QA 10-22 · Başkasını atamak ya da başkasının atamasını kaldırmak Tasks.Assign ister — "Ata" ucuyla
        /// (SetAssigneeAsync) aynı kapı; form yolundan atlatılıyordu. Kişi kendini atayabilir, kendi atamasını kaldırabilir.
        /// </summary>
        private async Task EnsureCanAssignAsync(Guid? previousAssigneeId, Guid? newAssigneeId)
        {
            if (previousAssigneeId == newAssigneeId) return;

            var me = CurrentUser.Id;
            var touchesOthers = (newAssigneeId.HasValue && newAssigneeId != me)
                                || (previousAssigneeId.HasValue && previousAssigneeId != me);
            if (touchesOthers)
            {
                await CheckPolicyAsync(PlatformPermissions.Tasks.Assign);
            }
        }

        private async Task EnsureCanMutateTaskAsync(TaskItem task)
        {
            await EnsureTaskPrivacyAllowedAsync(task);

            if (!task.IsOwnedBy(CurrentUser.Id)
                && !await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam))
            {
                throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskUpdateDenied);
            }

            // Faz 3 · Kapalı projenin görevi değiştirilemez (okuma serbest).
            await EnsureProjectOpenAsync(task.ProjectId);
        }

        private Task EnsureProjectOpenAsync(Guid? projectId)
            => LazyServiceProvider.LazyGetRequiredService<Apya.Platform.Projects.ProjectManager>().EnsureOpenAsync(projectId);

        // APL-1188 · Yorum yazmak sahiplik istemez (görevi gören yazar) ama görev yazımıdır:
        // kapalı projede ekleme, yanıt, düzenleme ve silme kilitlidir, okuma serbesttir.
        private async Task EnsureCommentWriteAllowedAsync(Guid taskId)
        {
            var task = await Repository.GetAsync(taskId);
            await EnsureTaskPrivacyAllowedAsync(task);
            await EnsureProjectOpenAsync(task.ProjectId);
        }

        // Yorum/dosya entity'leri IMultiTenant DEĞİL (TaskComment: FullAuditedEntity,
        // TaskAttachment: CreationAuditedEntity) → üzerlerinde global tenant filtresi
        // YOK. TaskId ile doğrudan sorgulamak çapraz-tenant okuma açığı yaratıyordu.
        // TaskItem IMultiTenant olduğu için Repository.GetAsync filtreli çalışır:
        // başka tenant'ın görevi EntityNotFoundException verir. Ayrıca GetAsync'teki APYA-22
        // gizlilik kuralını da uygular — aksi halde aynı tenant'taki bir kullanıcı, göremediği
        // gizli bir görevin yorum/dosya uçlarını doğrudan taskId ile çağırıp erişebilirdi.
        private async Task EnsureTaskAccessAllowedAsync(Guid taskId)
        {
            var task = await Repository.GetAsync(taskId);
            await EnsureTaskPrivacyAllowedAsync(task);
        }

        // Görev etiketlerini tek toplu sorguda iliştirir (N+1 yok) — PopulateBoardColumnNamesAsync ile aynı desen.
        private async Task PopulateTagsAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            if (items.Count == 0) return;
            var taskIds = items.Select(i => i.Id).ToList();

            // Atama + etiket TEK sorguda (önce iki ardışık tur atılıyordu). INNER JOIN,
            // eskiden elle yapılan "tagMap.ContainsKey" elemesinin aynısını yapar:
            // karşılığı silinmiş bir atama yine listeye girmez.
            var assignmentQuery = await _taskTagRepository.GetQueryableAsync();
            var tagQuery = await _tagRepository.GetQueryableAsync();

            var rows = await AsyncExecuter.ToListAsync(
                from assignment in assignmentQuery.Where(x => taskIds.Contains(x.TaskId))
                join tag in tagQuery on assignment.TagId equals tag.Id
                select new { assignment.TaskId, tag.Id, tag.Name });

            if (rows.Count == 0) return;

            var tagsByTask = rows
                .GroupBy(r => r.TaskId)
                .ToDictionary(g => g.Key,
                              g => g.Select(r => new TagDto { Id = r.Id, Name = r.Name }).ToList());

            foreach (var item in items)
            {
                if (tagsByTask.TryGetValue(item.Id, out var taskTags))
                {
                    item.Tags = taskTags;
                }
            }
        }

        // Mevcut kullanıcının favorilerini tek toplu sorguda iliştirir (N+1 yok) — PopulateTagsAsync ile aynı desen.
        private async Task PopulateFavoritesAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            if (items.Count == 0) return;
            var userId = CurrentUser.Id;
            if (userId == null) return;

            var taskIds = items.Select(i => i.Id).ToList();
            var favorites = await _favoriteRepository.GetListAsync(f => f.UserId == userId.Value && taskIds.Contains(f.TaskId));
            if (favorites.Count == 0) return;

            var favSet = favorites.Select(f => f.TaskId).ToHashSet();
            foreach (var item in items)
            {
                item.IsFavorite = favSet.Contains(item.Id);
            }
        }

        // Proje adlarını tek toplu sorguda iliştirir — PopulateBoardColumnNamesAsync ile aynı desen.
        // TaskItem'da Project NAVİGASYONU YOK (yalnız ProjectId) ve TaskDto.ProjectName için
        // AutoMapper eşlemesi de yoktu → alan bugüne kadar HER ZAMAN null dönüyordu: görev
        // listesindeki "Proje" kolonu hep "—" gösteriyor, çapraz-proje kanban'daki
        // showProjectName ise sessizce ölüydü. Include mümkün olmadığı için batch lookup.
        private async Task PopulateProjectNamesAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            if (items.Count == 0) return;

            var projectIds = items.Where(i => i.ProjectId.HasValue)
                                  .Select(i => i.ProjectId!.Value).Distinct().ToList();
            if (projectIds.Count == 0) return;

            // IMultiTenant → repository tenant'a göre zaten süzer.
            var projects = await _projectLookupRepository.GetListAsync(p => projectIds.Contains(p.Id));
            var map = projects.ToDictionary(p => p.Id, p => p.Name);

            foreach (var item in items)
            {
                if (item.ProjectId.HasValue && map.TryGetValue(item.ProjectId.Value, out var name))
                {
                    item.ProjectName = name;
                }
            }
        }

        // APYA-22 gizlilik süzgeci — liste sorgusu ve alt görev sayaçları AYNI kuralı
        // paylaşmak zorunda. Ayrışırlarsa sayaç, kullanıcının göremediği gizli bir alt
        // görevin varlığını chevron/rozet üzerinden ele verir.
        private async Task<IQueryable<TaskItem>> ApplyPrivacyFilterAsync(IQueryable<TaskItem> query)
        {
            // Kuralın kendisi TEK kaynakta: TaskPrivacyQueryFilter (finans
            // yüzeyleri de aynı süzgeci kullanıyor — PR-3b).
            bool isImpersonated = CurrentUser.FindClaim(Volo.Abp.Security.Claims.AbpClaimTypes.ImpersonatorUserId) != null;
            bool canManageTeam = await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam);

            return TaskPrivacyQueryFilter.Apply(query, isImpersonated, canManageTeam, CurrentUser.Id);
        }

        // Alt görev sayaçlarını tek toplu GroupBy sorgusuyla iliştirir (N+1 yok) —
        // PopulateTagsAsync ile aynı desen. Liste satırındaki aç/kapa chevron'u ve
        // "2/5" rozeti bunu kullanır.
        /// <summary>
        /// Faz 7: kanban kartındaki yorum/ek rozetleri ve "engelli" bilgisi.
        /// Comments/Attachments/PredecessorIds YALNIZ GetAsync'te doluyordu; kart
        /// bunları listede gösterebilsin diye sayılar burada TEK sorguda toplanır
        /// (PopulateSubTaskCountsAsync ile aynı desen — N+1 yok).
        /// </summary>
        private async Task PopulateCardMetaAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            if (items.Count == 0) return;
            var taskIds = items.Select(i => i.Id).ToList();

            // Yorum ve ek sayısı TEK sorguda: iki ayrı GroupBy turu yerine görevin
            // kendi navigasyonları üzerinden ilintili alt sorgu. Sayılan görevler
            // zaten liste sorgusundan geliyor, ek bir görünürlük kuralı GEREKMEZ.
            var taskCountQuery = await Repository.GetQueryableAsync();
            var counts = await AsyncExecuter.ToListAsync(
                taskCountQuery.Where(t => taskIds.Contains(t.Id))
                              .Select(t => new
                              {
                                  t.Id,
                                  Comments = t.Comments.Count(),
                                  Attachments = t.Attachments.Count()
                              }));

            var commentMap = counts.ToDictionary(x => x.Id, x => x.Comments);
            var attachmentMap = counts.ToDictionary(x => x.Id, x => x.Attachments);

            // Engelli: AÇIK bir öncülü olan görev. Kapanmış (Done/Cancelled) öncül
            // engel sayılmaz — yoksa biten her iş kartı sonsuza dek engelli görünürdü.
            // Bağımlılık + AÇIK öncül TEK sorguda (önce "önce bağımlılıklar, sonra
            // öncüller" diye iki ardışık tur atılıyordu). INNER JOIN + durum süzgeci,
            // eskiden elle yapılan "openMap'te yoksa atla" elemesinin aynısı.
            var depQuery = await _dependencyRepository.GetQueryableAsync();
            var predecessorQuery = await Repository.GetQueryableAsync();

            var openBlockers = await AsyncExecuter.ToListAsync(
                from dependency in depQuery.Where(d => taskIds.Contains(d.TaskId))
                join predecessor in predecessorQuery
                    on dependency.PredecessorTaskId equals predecessor.Id
                where predecessor.Status != Apya.Platform.Tasks.TaskStatus.Done
                      && predecessor.Status != Apya.Platform.Tasks.TaskStatus.Cancelled
                select new { dependency.TaskId, predecessor.Number });

            var blockedCodes = new Dictionary<Guid, List<string>>();
            foreach (var blocker in openBlockers)
            {
                if (!blockedCodes.TryGetValue(blocker.TaskId, out var list))
                {
                    list = new List<string>();
                    blockedCodes[blocker.TaskId] = list;
                }
                list.Add($"GRV-{blocker.Number}");
            }

            foreach (var item in items)
            {
                item.CommentCount = commentMap.TryGetValue(item.Id, out var cN) ? cN : 0;
                item.AttachmentCount = attachmentMap.TryGetValue(item.Id, out var aN) ? aN : 0;
                if (blockedCodes.TryGetValue(item.Id, out var codes)) { item.BlockedByCodes = codes; }
            }
        }

        private async Task PopulateSubTaskCountsAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            if (items.Count == 0) return;
            var taskIds = items.Select(i => i.Id).ToList();

            var queryable = await Repository.GetQueryableAsync();
            var subtasks = await ApplyPrivacyFilterAsync(
                queryable.Where(t => t.ParentTaskId != null && taskIds.Contains(t.ParentTaskId!.Value)));

            var counts = await AsyncExecuter.ToListAsync(
                subtasks
                    .GroupBy(t => t.ParentTaskId!.Value)
                    .Select(g => new
                    {
                        ParentId = g.Key,
                        Total = g.Count(),
                        Done = g.Count(x => x.Status == Apya.Platform.Tasks.TaskStatus.Done)
                    }));

            var map = counts.ToDictionary(c => c.ParentId);
            foreach (var item in items)
            {
                if (map.TryGetValue(item.Id, out var c))
                {
                    item.SubTaskCount = c.Total;
                    item.CompletedSubTaskCount = c.Done;
                }
            }
        }

        // Mevcut kullanıcı için görev favorisini aç/kapat (TaskTagAssignment ile aynı bare-join deseni).
        public async Task<bool> ToggleFavoriteAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);
            var userId = CurrentUser.Id!.Value; // [Authorize] → null değil

            var existing = await _favoriteRepository.FindAsync(f => f.TaskId == taskId && f.UserId == userId);
            if (existing != null)
            {
                await _favoriteRepository.DeleteAsync(existing, autoSave: true);
                return false;
            }

            await _favoriteRepository.InsertAsync(new TaskFavorite(GuidGenerator.Create(), taskId, userId), autoSave: true);
            return true;
        }

        // Mevcut kullanıcı için görev takibini aç/kapat (ToggleFavoriteAsync ile aynı desen).
        public async Task<bool> ToggleWatchAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);
            var userId = CurrentUser.Id!.Value; // [Authorize] → null değil

            var existing = await _watcherRepository.FindAsync(w => w.TaskId == taskId && w.UserId == userId);
            if (existing != null)
            {
                await _watcherRepository.DeleteAsync(existing, autoSave: true);
                return false;
            }

            await _watcherRepository.InsertAsync(new TaskWatcher(GuidGenerator.Create(), taskId, userId), autoSave: true);
            return true;
        }

        /// <summary>Görevi bir veya birden çok projeye taşır/kopyalar. Yetki kontrolü
        /// UpdateAsync ile aynı kuralı uygular; asıl iş TaskManager'da.</summary>
        public async Task<Dtos.TransferTaskResultDto> TransferAsync(Guid id, Dtos.TransferTaskDto input)
        {
            await CheckUpdatePolicyAsync();

            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);

            var options = new TaskTransferOptions
            {
                Subtasks     = input.Include.Subtasks,
                Checklist    = input.Include.Checklist,
                Comments     = input.Include.Comments,
                Files        = input.Include.Files,
                KeepAssignee = input.Include.KeepAssignee,
                KeepLinks    = input.Include.KeepLinks,
                ShiftDates   = input.Include.ShiftDates,
            };

            // Kopyalanan alt görevler çağıranın olur: yalnız GÖREBİLDİKLERİ kopyalanır (APYA-22).
            if (options.Subtasks)
            {
                var children = (await Repository.GetQueryableAsync()).Where(t => t.ParentTaskId == id);
                options.VisibleSubtaskIds = (await AsyncExecuter.ToListAsync(
                    (await ApplyPrivacyFilterAsync(children)).Select(t => t.Id))).ToHashSet();
            }

            // Hedef proje çağırandan gelen bir kimliktir ve hiç doğrulanmıyordu: görev, bu
            // kullanıcının göremediği (başka kiracının ya da var olmayan) bir projeye
            // taşınabiliyor ya da oraya kopyalanabiliyordu.
            foreach (var targetProjectId in (input.TargetProjectIds ?? new List<Guid>()).Distinct())
            {
                await EnsureProjectAccessAllowedAsync(targetProjectId);
                await EnsureProjectOpenAsync(targetProjectId);
            }

            var createdIds = await _taskManager.TransferAsync(
                task, input.TargetProjectIds, input.Mode, options, Clock.Now);

            return new Dtos.TransferTaskResultDto
            {
                MovedToProjectId = input.Mode == TaskTransferMode.Move ? task.ProjectId : null,
                CreatedTaskIds = createdIds,
            };
        }

        // Görev "Proje" seçici — tenant'ın projeleri (IMultiTenant → sorgu tenant'a göre süzülür).
        // Projeksiyon SQL'DE yapılır: seçici üç alan kullanıyor, projenin tamamını
        // (bütçe, tarihler, açıklama…) çekip bellekte atmanın anlamı yok.
        public async Task<List<ProjectLookupDto>> GetProjectsLookupAsync()
        {
            var query = await _projectLookupRepository.GetQueryableAsync();
            return await AsyncExecuter.ToListAsync(
                query.OrderBy(p => p.Name)
                     .Select(p => new ProjectLookupDto
                     {
                         Id = p.Id,
                         Name = p.Name,
                         Code = p.Code
                     }));
        }

        // Liste şeridindeki sayaç barları. Barlar aynı zamanda filtre düğmesi olduğu
        // için sayılar, bara basınca listede çıkacak adetle AYNI olmalı — eşikler bu
        // yüzden istemcideki tanımı birebir yansıtır (açık = Todo/InProgress/InReview,
        // gecikmiş = dün 23:59:59 ve öncesi, 7 gün = bugün 00:00 → +7g 23:59:59).
        public async Task<TaskListSummaryDto> GetSummaryAsync(GetTasksInput input)
        {
            // Chip filtreleri BİLEREK uygulanmaz; barlar kapsam sayaçlarıdır.
            // Yalnız proje kapsamı + tenant/gizlilik süzgeci geçerli.
            var queryable = await Repository.GetQueryableAsync();
            var scoped = await ApplyPrivacyFilterAsync(queryable);
            scoped = scoped.WhereIf(input.ProjectId.HasValue, t => t.ProjectId == input.ProjectId);

            var openStatuses = new[]
            {
                Apya.Platform.Tasks.TaskStatus.Todo,
                Apya.Platform.Tasks.TaskStatus.InProgress,
                Apya.Platform.Tasks.TaskStatus.InReview
            };

            var todayStart = Clock.Now.Date;
            var overdueBound = todayStart.AddSeconds(-1);      // dün 23:59:59
            var due7Bound = todayStart.AddDays(8).AddSeconds(-1); // +7 gün 23:59:59
            var userId = CurrentUser.Id;

            var open = scoped.Where(t => openStatuses.Contains(t.Status));

            return new TaskListSummaryDto
            {
                Total = await AsyncExecuter.CountAsync(scoped),
                Done = await AsyncExecuter.CountAsync(
                    scoped.Where(t => t.Status == Apya.Platform.Tasks.TaskStatus.Done)),
                Overdue = await AsyncExecuter.CountAsync(
                    open.Where(t => t.DueDate != null && t.DueDate <= overdueBound)),
                DueIn7Days = await AsyncExecuter.CountAsync(
                    open.Where(t => t.DueDate != null && t.DueDate >= todayStart && t.DueDate <= due7Bound)),
                AssignedToMe = userId == null
                    ? 0
                    : await AsyncExecuter.CountAsync(open.Where(t => t.AssigneeId == userId.Value))
            };
        }

        /// <summary>
        /// Takvim ve Gösterge Paneli görünümlerinin veri kaynağı — YALIN projeksiyon.
        ///
        /// <see cref="GetListAsync"/> kullanılmıyor çünkü o, her çağrıda altı ek tur
        /// koşuyor (pano kolonu adı, etiketler, favoriler, alt görev sayaçları, proje
        /// adları, kart meta'sı) ve AutoMapper ile tam TaskDto üretiyor. Bu iki görünüm
        /// yalnız başlık, durum, öncelik, tarihler ve atanan adını okuyor; gerisi 1000
        /// satırda boşa harcanan saniyeler.
        ///
        /// AssigneeName alt sorgu DEĞİL: temel sorgu Assignee'yi zaten Include ediyor,
        /// projeksiyonda `t.Assignee.UserName` tek LEFT JOIN'e çevriliyor (N+1 yok).
        /// </summary>
        public async Task<List<TaskPointDto>> GetPointsAsync(GetTasksInput input)
        {
            input.RootOnly = false;
            var query = await CreateFilteredQueryAsync(input);

            // MaxResultCount istemciden geliyor; 0/negatif gelirse ABP varsayılanına düş.
            var limit = input.MaxResultCount > 0 ? input.MaxResultCount : 1000;

            return await AsyncExecuter.ToListAsync(
                query.OrderBy(t => t.StartDate)
                     .Take(limit)
                     .Select(t => new TaskPointDto
                     {
                         Id = t.Id,
                         Title = t.Title,
                         Number = t.Number,
                         Status = t.Status,
                         Priority = t.Priority,
                         StartDate = t.StartDate,
                         DueDate = t.DueDate,
                         AssigneeName = t.Assignee != null ? t.Assignee.UserName : null
                     }));
        }

        /// <summary>
        /// Konsolun "Dosya galerisi" görünümü. Süzülmüş görevlerin GÖRSEL eklerini
        /// TEK sorguda düzleştirir — liste DTO'su yalnız ek sayısını taşıdığı için
        /// galeriyi besleyemez, görev başına <see cref="GetAttachmentsAsync"/> çağırmak
        /// ise N+1 olurdu.
        ///
        /// RootOnly BİLEREK kapatılır: liste hiyerarşik kipte yalnız kök görevleri
        /// sayfalar, ama alt göreve yüklenmiş bir görselin galeriden düşmesi için
        /// bir sebep yok.
        ///
        /// Görsel süzgeci uzantı üzerinden yapılır ve VERİTABANINDA çalışır; dosya
        /// içeriğine bakılmaz (ContentType tüm ekler için "application/octet-stream"
        /// yazılıyor, ona güvenilemez).
        /// </summary>
        public async Task<List<TaskGalleryItemDto>> GetGalleryAsync(GetTasksInput input)
        {
            input.RootOnly = false;
            var taskQuery = await CreateFilteredQueryAsync(input);

            var attachmentQuery = await _attachmentRepository.GetQueryableAsync();

            // Uzantı süzgeci VERİTABANINDA çalışsın diye açık OR zinciri; bir dizi
            // üzerinde `Any(ext => FileName.EndsWith(ext))` EF Core'da çevrilemez ve
            // sorgu istemciye düşerdi. Küme istemcideki isImageFile ile AYNI olmalı;
            // ayrışırsa galeride eksik görsel ya da boş kare çıkar.
            //
            // ToLower() şart: MSSQL varsayılan harmanlaması harf duyarsızdır ama
            // Postgres DEĞİLDİR — onsuz "FOTO.PNG" yalnız SQL Server'da görünürdü.
            var rows = await AsyncExecuter.ToListAsync(
                from a in attachmentQuery
                join t in taskQuery on a.TaskId equals t.Id
                where a.FileName.ToLower().EndsWith(".png")
                   || a.FileName.ToLower().EndsWith(".jpg")
                   || a.FileName.ToLower().EndsWith(".jpeg")
                   || a.FileName.ToLower().EndsWith(".gif")
                   || a.FileName.ToLower().EndsWith(".webp")
                   || a.FileName.ToLower().EndsWith(".svg")
                   || a.FileName.ToLower().EndsWith(".bmp")
                orderby a.CreationTime descending
                select new
                {
                    t.Id,
                    t.Title,
                    t.Number,
                    Attachment = a
                });

            var userIds = rows.Select(r => r.Attachment.CreatorId)
                .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
            var userQueryable = await _identityRepository.GetQueryableAsync();
            var users = await AsyncExecuter.ToListAsync(userQueryable.Where(u => userIds.Contains(u.Id)));
            var userDict = users.ToDictionary(k => k.Id, v => TaskPersonName.Of(v.Name, v.Surname, v.UserName));

            // Misafir yüklemesinde CreatorId yoktur; ad paylaşım linkinden çözülür
            // (GetAttachmentsAsync ile aynı kural — orada "Sistem" görünmesi hataydı).
            var shareLinkIds = rows.Where(r => r.Attachment.ShareLinkId.HasValue)
                .Select(r => r.Attachment.ShareLinkId!.Value).Distinct().ToList();
            var recipientNames = shareLinkIds.Count == 0
                ? new Dictionary<Guid, string>()
                : (await _shareLinkRepository.GetListAsync(l => shareLinkIds.Contains(l.Id)))
                    .ToDictionary(l => l.Id, l => l.RecipientName);

            return rows.Select(r => new TaskGalleryItemDto
            {
                TaskId = r.Id,
                TaskTitle = r.Title,
                TaskCode = r.Number > 0 ? $"GRV-{r.Number}" : "GRV-—",
                AttachmentId = r.Attachment.Id,
                FileName = r.Attachment.FileName,
                FileSize = r.Attachment.FileSize,
                DownloadUrl = "/file/get/" + r.Attachment.StoredFileName,
                CreationTime = r.Attachment.CreationTime,
                UploaderName = r.Attachment.ShareLinkId.HasValue
                    ? recipientNames.GetValueOrDefault(r.Attachment.ShareLinkId.Value, "Dış katılımcı")
                    : (r.Attachment.CreatorId.HasValue && userDict.ContainsKey(r.Attachment.CreatorId.Value))
                        ? userDict[r.Attachment.CreatorId.Value]
                        : "Sistem"
            }).ToList();
        }

        // Create/Update ortak: TagNames'i get-or-create edip TaskTagAssignment'ları senkronlar
        // (PredecessorIds senkronuyla aynı sil-sonra-yeniden-ekle deseni).
        private async Task<List<TagDto>> SyncTagsAsync(Guid taskId, List<string>? tagNames)
        {
            await _taskTagRepository.DeleteDirectAsync(x => x.TaskId == taskId);

            var names = (tagNames ?? new())
                .Select(n => n?.Trim())
                .Where(n => !string.IsNullOrEmpty(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (names.Count == 0) return new List<TagDto>();

            // Tenant'ın TÜM etiketleri (küçük bir lookup tablosu) — case-insensitive eşleşme
            // in-memory yapılmalı, aksi halde Postgres'in case-sensitive '=' karşılaştırması
            // farklı harf büyüklüğüyle yazılan aynı etiketi kaçırıp yinelenen Tag oluşturur.
            var existingTags = await _tagRepository.GetListAsync();

            var result = new List<TagDto>();
            foreach (var name in names)
            {
                var tag = existingTags.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
                if (tag == null)
                {
                    tag = new Tag(GuidGenerator.Create(), name!, CurrentTenant.Id);
                    await _tagRepository.InsertAsync(tag);
                    existingTags.Add(tag);
                }
                await _taskTagRepository.InsertAsync(new TaskTagAssignment(GuidGenerator.Create(), taskId, tag.Id));
                result.Add(new TagDto { Id = tag.Id, Name = tag.Name });
            }
            return result;
        }

        /// <summary>Select2 tag girişinin başlangıç seçenek listesi için tenant'ın tüm etiketleri.</summary>
        public async Task<List<TagDto>> GetAllTagsAsync()
        {
            var q = await _tagRepository.GetQueryableAsync();
            var tags = await AsyncExecuter.ToListAsync(q.OrderBy(t => t.Name).Take(1000));
            return tags.Select(t => new TagDto { Id = t.Id, Name = t.Name }).ToList();
        }

        // Özel kolondaki görevlere kolon adını tek sorguda iliştirir (liste "Durum" sütunu).
        private async Task PopulateBoardColumnNamesAsync(System.Collections.Generic.IReadOnlyList<TaskDto> items)
        {
            var colIds = items.Where(i => i.BoardColumnId.HasValue)
                              .Select(i => i.BoardColumnId!.Value).Distinct().ToList();
            if (colIds.Count == 0) return;

            var cols = await _boardColumnRepository.GetListAsync(c => colIds.Contains(c.Id));
            var map = cols.ToDictionary(c => c.Id, c => c.Name);
            foreach (var item in items)
            {
                if (item.BoardColumnId.HasValue && map.TryGetValue(item.BoardColumnId.Value, out var name))
                {
                    item.BoardColumnName = name;
                }
            }
        }

        // Modal / görev detayı "Durum" seçiminden gelen kolonu uzlaştırır (kanban taşımasıyla
        // aynı kural): Status kolonun temel durumuna çekilir; sistem kolonunda bağ temizlenir,
        // özel kolonda korunur.
        private async Task ApplyColumnSelectionAsync(TaskItem task, Guid? boardColumnId)
        {
            if (!boardColumnId.HasValue) { task.MoveToColumn(null); return; }

            var col = await _boardColumnRepository.FindAsync(boardColumnId.Value);
            if (col == null || col.ProjectId != task.ProjectId) { task.MoveToColumn(null); return; } // güvenlik: proje uyuşmazsa yok say

            task.ChangeStatus((Apya.Platform.Tasks.TaskStatus)col.GetEffectiveStatusValue(), Clock.Now);
            task.MoveToColumn(col.IsSystem ? (Guid?)null : col.Id);
        }

        // --- 2. CREATE (Ekleme) - REV-001: Rich Domain Model ---
        public override async Task<TaskDto> CreateAsync(CreateUpdateTaskDto input)
        {
            // Bu geçersiz kılma base.CreateAsync'i çağırmaz; CreatePolicyName (Tasks.Create) o yüzden
            // hiç işlemiyordu ve görev yalnız görüntüleme izniyle (Tasks.Default) oluşturulabiliyordu.
            await CheckCreatePolicyAsync();

            // PRJ-07: önce doğrula — üst görev var mı, projeyle çelişiyor mu.
            await _taskManager.EnsureParentTaskIsValidAsync(input.ParentTaskId, input.ProjectId);
            // Üst görev yalnız kiracıya göre doğrulanıyordu: kullanıcı göremediği gizli bir görevin
            // altına alt görev açabiliyor, yanıtta o görevin başlığını geri alıyordu.
            if (input.ParentTaskId.HasValue)
            {
                await EnsureTaskAccessAllowedAsync(input.ParentTaskId.Value);
            }
            await _taskManager.EnsureAssigneeIsValidAsync(input.AssigneeId);
            await EnsureCanAssignAsync(null, input.AssigneeId);

            // Proje çağırandan gelen bir kimliktir ve üst görev verilmediğinde hiç doğrulanmıyordu:
            // görev başka kiracının (ya da var olmayan) bir projesine yazılabiliyor, host'un
            // kiracılar üstü proje görünümünde o projenin görevi gibi sayılıyordu.
            if (input.ProjectId.HasValue)
            {
                await EnsureProjectAccessAllowedAsync(input.ProjectId.Value);
                await EnsureProjectOpenAsync(input.ProjectId);
            }

            var newTask = new TaskItem(
                GuidGenerator.Create(),
                input.Title,
                projectId: input.ProjectId,
                parentTaskId: input.ParentTaskId,
                description: input.Description,
                startDate: input.StartDate,
                dueDate: input.DueDate,
                priority: input.Priority,
                assigneeId: input.AssigneeId,
                isPrivate: input.IsPrivate,
                tenantId: CurrentTenant.Id,
                now: Clock.Now
            );

            // Kullanıcıya gösterilen kodun (GRV-N) kaynağı — tenant içinde artan sıra.
            newTask.AssignNumber(await _taskManager.GetNextNumberAsync());
            newTask.SetPlanningInfo(input.EstimatedHours, input.TaskType, input.Sprint);

            // Bütçe bağı: kalem projeye ait olmalı ve aynı kalemdeki görev
            // planlarının toplamı kalemi aşmamalı. Kural ProjectBudgetManager'da.
            await _budgetManager.EnsureTaskBudgetIsValidAsync(
                input.ProjectId, input.BudgetLineId, input.PlannedAmount);
            newTask.SetBudgetLink(input.BudgetLineId, input.PlannedAmount);

            // Durum varsayılandan farklıysa set et
            if (input.Status != Apya.Platform.Tasks.TaskStatus.Todo)
            {
                newTask.ChangeStatus(input.Status, Clock.Now);
            }

            // Modal'dan özel kolon seçildiyse uzlaştır (Status/BoardColumnId)
            await ApplyColumnSelectionAsync(newTask, input.BoardColumnId);

            await Repository.InsertAsync(newTask);

            // --- BAĞIMLILIKLARIN KAYDEDILMESI (APYA-30) ---
            if (input.PredecessorIds != null && input.PredecessorIds.Any())
            {
                await EnsurePredecessorsVisibleAsync(input.PredecessorIds);
                foreach (var predId in input.PredecessorIds.Distinct())
                {
                    await _dependencyRepository.InsertAsync(new TaskDependency(GuidGenerator.Create(), newTask.Id, predId));
                }
            }

            // BİLDİRİM: Görev atandı etkinliği yayınla
            if (input.AssigneeId.HasValue)
            {
                await _localEventBus.PublishAsync(new TaskAssignedEto
                {
                    TaskId         = newTask.Id,
                    TaskTitle      = newTask.Title,
                    AssigneeId     = input.AssigneeId.Value,
                    ModifierUserId = CurrentUser.Id,
                    AssignerName   = ActorName("Sistem")
                });
            }

            var tagDtos = await SyncTagsAsync(newTask.Id, input.TagNames);

            // REV-002: Manuel DTO yerine AutoMapper
            var taskDto = ObjectMapper.Map<TaskItem, TaskDto>(newTask);
            taskDto.PredecessorIds = input.PredecessorIds ?? new();
            taskDto.Tags = tagDtos;

            if (input.AssigneeId.HasValue)
            {
                var user = await _userRepository.FindAsync(input.AssigneeId.Value);
                taskDto.AssigneeName = FormatAssigneeName(user);
            }

            return taskDto;
        }

        /// <summary>
        /// Sorumlu adını "Ad Soyad" olarak biçimlendirir; ikisi de boşsa kullanıcı adına düşer.
        /// Listede AutoMapper profili, oluşturma/güncelleme dönüşünde burası aynı sonucu üretsin
        /// diye tek yerde toplandı (önceden bu yollar ham UserName yazıyordu).
        /// </summary>
        private static string? FormatAssigneeName(Volo.Abp.Identity.IdentityUser? user)
        {
            if (user == null) return null;

            var full = string.Join(" ", new[] { user.Name, user.Surname }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

            return string.IsNullOrWhiteSpace(full) ? user.UserName : full;
        }

        // --- 3. UPDATE (Güncelleme) - REV-001: Rich Domain Model ---
        public override async Task<TaskDto> UpdateAsync(Guid id, CreateUpdateTaskDto input)
        {
            await CheckUpdatePolicyAsync();

            var task = await Repository.GetAsync(id);

            // Özel Yetki Kuralı (gizlilik + oluşturan/atanan ya da ekip yöneticisi)
            await EnsureCanMutateTaskAsync(task);

            // Yalnız DEĞİŞEN atama doğrulanır: eski kayıtta kalmış bir atama başka alanların
            // düzenlenmesini engellemesin.
            if (input.AssigneeId != task.AssigneeId)
            {
                await _taskManager.EnsureAssigneeIsValidAsync(input.AssigneeId);
                await EnsureCanAssignAsync(task.AssigneeId, input.AssigneeId);
            }

            var before = TaskChangeSnapshot.Of(task); // N-03

            // Durumu değiştiren her uç Tasks.ChangeStatus ister (UpdateStatus, Cancel, kanban
            // taşıma); form yolu yalnız Edit istediği için bu izin atlatılıyordu. Kontrol görev
            // DEĞİŞMEDEN yapılır: sonradan atılırsa arada kaydedilen değişiklik geri alınmayabilir.
            if (input.Status != task.Status)
            {
                await CheckPolicyAsync(PlatformPermissions.Tasks.ChangeStatus);
            }

            // Rich Domain: tüm alanları tek metotta güncelle
            var previousAssigneeId = task.Update(
                input.Title,
                input.Description,
                input.StartDate,
                input.DueDate,
                input.Priority,
                input.Status,
                input.AssigneeId,
                input.IsPrivate,
                Clock.Now
            );

            task.SetPlanningInfo(input.EstimatedHours, input.TaskType, input.Sprint);

            // excludeTaskId ŞART: görevin kendi eski planı "başka görevin planı"
            // sayılırsa görev kendi tutarını güncelleyemez hale gelir.
            await _budgetManager.EnsureTaskBudgetIsValidAsync(
                input.ProjectId, input.BudgetLineId, input.PlannedAmount, excludeTaskId: id);
            task.SetBudgetLink(input.BudgetLineId, input.PlannedAmount);

            // Proje değişimi (task.Update projeyi kapsamaz). Board kolonu proje-kapsamlı
            // olduğundan MoveToProject proje değişince kolonu temizler.
            var projectChanged = task.ProjectId != input.ProjectId;
            // Yalnız DEĞİŞEN proje doğrulanır: kayıtlı (belki silinmiş) projesiyle gelen görev
            // düzenlenebilir kalmalı; yeni hedef ise bu kullanıcının görebildiği bir proje olmalı.
            if (projectChanged && input.ProjectId.HasValue)
            {
                await EnsureProjectAccessAllowedAsync(input.ProjectId.Value);
                await EnsureProjectOpenAsync(input.ProjectId);
            }
            task.MoveToProject(input.ProjectId);

            // Özel kolon seçimi yalnız proje DEĞİŞMEDİYSE uzlaştırılır — proje değiştiyse
            // gelen boardColumnId eski projeye ait (bayat), uygulanmamalı.
            if (!projectChanged)
            {
                await ApplyColumnSelectionAsync(task, input.BoardColumnId);
            }

            // Kolon seçimi de durumu çekebilir (form durumu aynı bıraksa bile).
            if (task.Status != before.Status)
            {
                await CheckPolicyAsync(PlatformPermissions.Tasks.ChangeStatus);
            }

            await Repository.UpdateAsync(task);

            // --- BAĞIMLILIKLARIN GÜNCELLENMESI (APYA-30) ---
            if (input.PredecessorIds != null && input.PredecessorIds.Any())
            {
                // Yalnız YENİ eklenenler doğrulanır: form var olan bağları olduğu gibi geri
                // gönderir ve aralarında bu kullanıcının göremediği gizli bir görev olabilir —
                // onu doğrulamaya sokmak, dokunmadığı bir bağ yüzünden kaydı düşürürdü.
                var existing = (await _dependencyRepository.GetListAsync(x => x.TaskId == id))
                    .Select(x => x.PredecessorTaskId)
                    .ToHashSet();
                await EnsurePredecessorsVisibleAsync(input.PredecessorIds.Where(x => !existing.Contains(x)));
                // D-1 · Öz-bağ ve döngü reddedilir (arayüz sunmuyor ama doğrudan istek kurabiliyordu).
                await _taskManager.EnsureNoDependencyCycleAsync(id, input.PredecessorIds);
            }

            await _dependencyRepository.DeleteDirectAsync(x => x.TaskId == id);
            if (input.PredecessorIds != null && input.PredecessorIds.Any())
            {
                foreach (var predId in input.PredecessorIds.Distinct())
                {
                    await _dependencyRepository.InsertAsync(new TaskDependency(GuidGenerator.Create(), id, predId));
                }
            }

            await _taskManager.KeepPreviousAssigneeWatchingAsync(task.Id, previousAssigneeId, task.AssigneeId);

            // BİLDİRİM: Atanan kişi değiştiyse event yayınla
            if (task.AssigneeId.HasValue && task.AssigneeId != previousAssigneeId)
            {
                await _localEventBus.PublishAsync(new TaskAssignedEto
                {
                    TaskId         = task.Id,
                    TaskTitle      = task.Title,
                    AssigneeId     = task.AssigneeId.Value,
                    ModifierUserId = CurrentUser.Id,
                    AssignerName   = ActorName("Sistem")
                });
            }

            // N-03 · Formdan yapılan durum / son tarih / öncelik değişikliği ve alınan atama da bildirilir.
            await _taskManager.PublishChangesAsync(task, before, CurrentUser.Id, ActorName("Bilinmeyen"));

            var tagsBefore = (await _taskTagRepository.GetListAsync(x => x.TaskId == task.Id))
                .Select(x => x.TagId).ToHashSet();
            var tagDtos = await SyncTagsAsync(task.Id, input.TagNames);

            // QA-38 · Etiketler ayrı tabloda: yalnız etiket değişen kayıtta görev satırı değişmediği için
            // "Son kayıt" saati eski kalıyordu. Etiket kümesi değiştiyse görev de değişmiş sayılır.
            if (!tagsBefore.SetEquals(tagDtos.Select(t => t.Id)))
            {
                task.LastModificationTime = Clock.Now;
                await Repository.UpdateAsync(task);
            }

            // REV-002: Manuel DTO yerine AutoMapper
            var taskDto = ObjectMapper.Map<TaskItem, TaskDto>(task);
            taskDto.PredecessorIds = input.PredecessorIds ?? new();
            taskDto.Tags = tagDtos;

            if (task.AssigneeId.HasValue)
            {
                var user = await _userRepository.FindAsync(task.AssigneeId.Value);
                taskDto.AssigneeName = FormatAssigneeName(user);
            }

            return taskDto;
        }

        // --- 4. DELETE (Silme) ---
        public override async Task DeleteAsync(Guid id)
        {
            await CheckDeletePolicyAsync();

            var task = await Repository.GetAsync(id);
            // Sahiplik kuralı gizli görev kuralını kapsamıyordu: bürünme oturumu, göremediği gizli
            // görevi kimliğiyle silebiliyordu.
            await EnsureTaskPrivacyAllowedAsync(task);
            await EnsureProjectOpenAsync(task.ProjectId); // Faz 3 · kapalı projede görev silinmez

            // Özel Yetki Kuralı: Görevi sadece oluşturan veya atanan kişi (ya da projelere yönetim yetkisi olan) silebilir.
            if (task.CreatorId != CurrentUser.Id && task.AssigneeId != CurrentUser.Id)
            {
                if (!await AuthorizationService.IsGrantedAsync(PlatformPermissions.Projects.ManageTeam))
                {
                    throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskDeleteDenied);
                }
            }

            // Alt görevler de gider — onay metni "bu görev ve tüm alt görevleri" diyor.
            // Bağımlılık (APYA-30) ve sinyal köprüsü bağı temizliği ağacın tamamı için
            // TaskManager'da: bağ soft-delete DEĞİL ve (SourceType, SourceKey) unique —
            // kalırsa kaynak bir daha göreve dönüştürülemezdi.
            await _taskManager.DeleteWithSubtasksAsync(id);
        }

        // --- 5. LIST (Listeleme & Filtreleme) ---
        // 2. KİLİT NOKTA: Artık PagedAndSortedResultRequestDto değil, GetTasksInput alıyor.
        protected override async Task<IQueryable<TaskItem>> CreateFilteredQueryAsync(GetTasksInput input)
        {
            var query = await base.CreateFilteredQueryAsync(input);

            // Gelişmiş Gizlilik Filtresi (APYA-22) — alt görev sayaçlarıyla paylaşılan tek kopya.
            query = await ApplyPrivacyFilterAsync(query);

            return query
                // Hiyerarşik liste kipi: sayfalama kök görevler üzerinden yürür, alt görevler
                // chevron açılınca ParentTaskId ile ayrıca istenir. Filtre/arama aktifken
                // istemci RootOnly göndermez → eşleşen alt görev listeden düşmez.
                .WhereIf(input.RootOnly, t => t.ParentTaskId == null)
                .WhereIf(input.ParentTaskId.HasValue, t => t.ParentTaskId == input.ParentTaskId)
                .WhereIf(input.ProjectId.HasValue, t => t.ProjectId == input.ProjectId)
                .WhereIf(input.AssigneeId.HasValue, t => t.AssigneeId == input.AssigneeId)
                .WhereIf(input.Statuses != null && input.Statuses.Any(), t => input.Statuses!.Contains(t.Status))
                .WhereIf(input.Priorities != null && input.Priorities.Any(), t => input.Priorities!.Contains(t.Priority))
                .WhereIf(input.MinDueDate.HasValue, t => t.DueDate >= input.MinDueDate!.Value)
                .WhereIf(input.MaxDueDate.HasValue, t => t.DueDate <= input.MaxDueDate!.Value)
                .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), t =>
                    t.Title.Contains(input.Filter!) || (t.Description != null && t.Description.Contains(input.Filter!)))
                .Include(t => t.Assignee)
                .Include(t => t.ParentTask)
                // Liste yalnız DTO'ya map'lenir, entity değiştirilmez — tracking gereksiz.
                .AsNoTracking();
        }

        /// <summary>QA-39 · Bildirim metinlerindeki "yapan" adı: ad soyad, yoksa kullanıcı adı (TaskPersonName
        /// kuralı). Eskiden kullanıcı adı gidiyordu: "admin, ... görevinde sizden bahsetti".</summary>
        private string ActorName(string fallback)
        {
            var name = TaskPersonName.Of(CurrentUser.Name, CurrentUser.SurName, CurrentUser.UserName);
            return name.Length > 0 ? name : fallback;
        }

        // --- 5. USER LOOKUP (Kullanıcı Listesi) ---
        public async Task<ListResultDto<IdentityUserDto>> GetUsersLookupAsync()
        {
            var users = await _userRepository.GetListAsync(maxResultCount: 500, sorting: "UserName");
            // QA-26 · Seçiciler yalnız kimlik ve ad okur: e-posta ve telefon görev ekranına gönderilmez
            // (eskiden ekipteki herkesin iletişim bilgisi her görev sayfasında tarayıcıya iniyordu).
            var userDtos = users.Select(u => new IdentityUserDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Name = u.Name,
                Surname = u.Surname,
                IsActive = u.IsActive
            }).ToList();

            return new ListResultDto<IdentityUserDto>(userDtos);
        }

        /// <summary>
        /// QA-23 · Alan bazında değişiklik geçmişi. Görev değişiklikleri AbpEntityChanges'e zaten yazılıyor
        /// (PlatformWebModule EntityHistorySelectors); burada okunur ve Türkçe biçimlenir. Görme kuralı görevin
        /// kendisiyle aynı (gizli görev). Oluşturma kaydı alanları listelemez (ilk değerler zaten görevde).
        /// </summary>
        public async Task<List<TaskHistoryEntryDto>> GetHistoryAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var changes = await LazyServiceProvider.LazyGetRequiredService<Volo.Abp.AuditLogging.IAuditLogRepository>()
                .GetEntityChangesWithUsernameAsync(taskId.ToString(), typeof(TaskItem).FullName!);
            if (changes.Count == 0)
            {
                return new List<TaskHistoryEntryDto>();
            }

            // Kişi ve proje adları: değişiklikte geçen kimlikler + değişikliği yapanların kullanıcı adları.
            var ids = changes.SelectMany(c => c.EntityChange.PropertyChanges)
                .Where(p => p.PropertyName is "AssigneeId" or "ProjectId" or "ParentTaskId")
                .SelectMany(p => new[] { TaskHistoryFormatter.Raw(p.OriginalValue), TaskHistoryFormatter.Raw(p.NewValue) })
                .Select(v => Guid.TryParse(v, out var g) ? g : (Guid?)null)
                .Where(g => g.HasValue).Select(g => g!.Value).Distinct().ToList();
            var userNames = changes.Select(c => c.UserName).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList();

            var names = new Dictionary<Guid, string>();
            var displayByUserName = new Dictionary<string, string>();
            var people = await _identityRepository.GetListAsync(u => ids.Contains(u.Id) || userNames.Contains(u.UserName));
            foreach (var u in people)
            {
                names[u.Id] = TaskPersonName.Of(u.Name, u.Surname, u.UserName);
                displayByUserName.TryAdd(u.UserName, names[u.Id]);
            }
            foreach (var p in await _projectLookupRepository.GetListAsync(p => ids.Contains(p.Id))) { names[p.Id] = p.Name; }
            foreach (var t in await Repository.GetListAsync(t => ids.Contains(t.Id))) { names[t.Id] = t.Title; }

            return changes
                .OrderByDescending(c => c.EntityChange.ChangeTime)
                .Select(c => new TaskHistoryEntryDto
                {
                    ChangeTime = c.EntityChange.ChangeTime,
                    ChangedBy = string.IsNullOrEmpty(c.UserName) ? null : displayByUserName.GetValueOrDefault(c.UserName, c.UserName),
                    Kind = c.EntityChange.ChangeType switch
                    {
                        Volo.Abp.Auditing.EntityChangeType.Created => "Oluşturuldu",
                        Volo.Abp.Auditing.EntityChangeType.Deleted => "Silindi",
                        _ => "Güncellendi"
                    },
                    Changes = c.EntityChange.ChangeType == Volo.Abp.Auditing.EntityChangeType.Updated
                        ? c.EntityChange.PropertyChanges
                            .Select(p => TaskHistoryFormatter.Format(p.PropertyName, p.OriginalValue, p.NewValue, names))
                            .Where(x => x != null).Select(x => x!).ToList()
                        : new List<TaskHistoryChangeDto>()
                })
                // Yalnız teknik alanı değişen güncelleme (ör. uyarı bayrağı) gösterilmez.
                .Where(e => e.Kind != "Güncellendi" || e.Changes.Count > 0)
                .Take(100)
                .ToList();
        }

        // --- 6. YORUM METODLARI ---
        public async Task<Guid> AddCommentAsync(Guid taskId, string text, List<Guid>? mentionedUserIds = null)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new Volo.Abp.UserFriendlyException("Yorum içeriği boş olamaz.", "Platform:Task:CommentRequired");
            }

            await EnsureCommentWriteAllowedAsync(taskId);

            var task = await Repository.GetAsync(taskId);
            var comment = await _commentRepository.InsertAsync(
                new TaskComment(taskId, task.TenantId, text.Trim()), autoSave: true);

            // BİLDİRİM: Yorum yapıldı event'ini yayınla
            await _localEventBus.PublishAsync(new TaskCommentAddedEto
            {
                TaskId        = taskId,
                TaskTitle     = task.Title,
                AssigneeId    = task.AssigneeId,
                CreatorId     = task.CreatorId,
                CommentUserId = CurrentUser.Id ?? Guid.Empty,
                CommenterName = ActorName("Bilinmeyen"),
                CommentText   = text,
                MentionedUserIds = await ResolveMentionsAsync(task, mentionedUserIds)
            });

            return comment.Id;
        }

        /// <summary>
        /// P-09 · Bahsedilen kişiler: kimlik istekten gelir, bu yüzden yalnız çağıranın bağlamındaki
        /// kullanıcılar kalır (kiracı süzgeci açık okunur) ve yorumu yazan çıkar. Gizli görevde
        /// yalnız görevi zaten gören sahipler (açan, atanan) kalır — bahsetme görevi başkasına açmaz.
        /// </summary>
        private async Task<List<Guid>> ResolveMentionsAsync(TaskItem task, List<Guid>? mentionedUserIds)
        {
            var ids = (mentionedUserIds ?? new List<Guid>())
                .Where(id => id != Guid.Empty && id != CurrentUser.Id)
                .Distinct()
                .Take(20)
                .ToList();
            if (task.IsPrivate)
            {
                ids = ids.Where(id => id == task.CreatorId || id == task.AssigneeId).ToList();
            }
            if (!ids.Any())
            {
                return ids;
            }

            return (await _userRepository.GetListByIdsAsync(ids)).Select(u => u.Id).ToList();
        }

        // Instagram tarzı yanıt: bir yoruma cevap. Tek seviye thread tutarız —
        // bir yanıta yanıt verilirse kök yoruma bağlanır.
        public async Task<Guid> ReplyToCommentAsync(Guid parentCommentId, string text, List<Guid>? mentionedUserIds = null)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new Volo.Abp.UserFriendlyException("Yorum içeriği boş olamaz.", "Platform:Task:CommentRequired");
            }

            var parent = await _commentRepository.GetAsync(parentCommentId);
            await EnsureCommentWriteAllowedAsync(parent.TaskId);

            var rootId = parent.ParentCommentId ?? parent.Id; // tek seviye: yanıtın yanıtı köke gider
            var task = await Repository.GetAsync(parent.TaskId);
            var reply = await _commentRepository.InsertAsync(
                new TaskComment(parent.TaskId, task.TenantId, text.Trim(), rootId), autoSave: true);

            await _localEventBus.PublishAsync(new TaskCommentAddedEto
            {
                TaskId        = parent.TaskId,
                ReplyToUserId = parent.CreatorId, // N-03 · yanıtlanan yorumun yazarı
                TaskTitle     = task.Title,
                AssigneeId    = task.AssigneeId,
                CreatorId     = task.CreatorId,
                CommentUserId = CurrentUser.Id ?? Guid.Empty,
                CommenterName = ActorName("Bilinmeyen"),
                CommentText   = text,
                // B-17 · Yanıtta bahsedilenler de yorumdaki kuralla (görevi görebilenler) bildirim alır.
                MentionedUserIds = await ResolveMentionsAsync(task, mentionedUserIds)
            });

            return reply.Id;
        }

        // Yorum düzenleme — yalnızca yorumu yazan kişi.
        public async Task UpdateCommentAsync(Guid commentId, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new Volo.Abp.UserFriendlyException("Yorum içeriği boş olamaz.", "Platform:Task:CommentRequired");
            }

            var comment = await _commentRepository.GetAsync(commentId);
            await EnsureCommentWriteAllowedAsync(comment.TaskId);
            if (comment.CreatorId != CurrentUser.Id)
            {
                throw new Volo.Abp.UserFriendlyException("Yalnızca kendi yorumunuzu düzenleyebilirsiniz.");
            }

            comment.SetText(text);
            await _commentRepository.UpdateAsync(comment, autoSave: true);
        }

        // Yorum silme — yalnızca yorumu yazan kişi.
        public async Task DeleteCommentAsync(Guid commentId)
        {
            var comment = await _commentRepository.GetAsync(commentId);
            await EnsureCommentWriteAllowedAsync(comment.TaskId);
            if (comment.CreatorId != CurrentUser.Id)
            {
                throw new Volo.Abp.UserFriendlyException("Yalnızca kendi yorumunuzu silebilirsiniz.");
            }

            // Kök yorum siliniyorsa yanıtlarını da sil; aksi halde yanıtlar öksüz kalıp
            // (ParentCommentId silinmiş köke işaret eder) GetCommentsAsync'te UI'dan kaybolur.
            if (comment.ParentCommentId == null)
            {
                var replies = await _commentRepository.GetListAsync(c => c.ParentCommentId == comment.Id);
                foreach (var reply in replies)
                {
                    await _commentRepository.DeleteAsync(reply);
                }
            }

            await _commentRepository.DeleteAsync(comment, autoSave: true);
        }


        public async Task<List<TaskCommentDto>> GetCommentsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var comments = await _commentRepository.GetListAsync(x => x.TaskId == taskId);

            var userIds = comments
                .Select(c => c.CreatorId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            var userQueryable = await _identityRepository.GetQueryableAsync();
            var users = await userQueryable.Where(u => userIds.Contains(u.Id)).ToListAsync();
            var userDictionary = users.ToDictionary(u => u.Id, u => TaskPersonName.Of(u.Name, u.Surname, u.UserName));

            var allDtos = comments.Select(c => new TaskCommentDto
            {
                Id = c.Id,
                Text = c.Text,
                CreationTime = c.CreationTime,
                AuthorId = c.CreatorId,
                ParentCommentId = c.ParentCommentId,
                IsOwn = c.CreatorId == CurrentUser.Id,
                AuthorName = (c.CreatorId.HasValue && userDictionary.ContainsKey(c.CreatorId.Value))
                             ? userDictionary[c.CreatorId.Value]
                             : "Bilinmeyen Kullanıcı"
            }).ToList();

            // Tek seviye thread: kök yorumlar (en yeni üstte) + altlarında yanıtlar (kronolojik).
            var roots = allDtos.Where(c => c.ParentCommentId == null)
                               .OrderByDescending(x => x.CreationTime).ToList();
            foreach (var root in roots)
            {
                root.Replies = allDtos.Where(r => r.ParentCommentId == root.Id)
                                      .OrderBy(r => r.CreationTime).ToList();
            }
            return roots;
        }

        // --- 7. DOSYA METODLARI ---

        /// <summary>
        /// DOC-11 · Dosya diske yazılmadan ÖNCE çağrılır. AddAttachmentAsync aynı kapıyı
        /// kendi içinde de uygular, ama o noktada dosya çoktan yazılmıştır: reddedilen istek
        /// hata alsa bile dosya yükleme klasöründe hiçbir kayda bağlı olmadan kalıyordu.
        /// </summary>
        public async Task EnsureAttachmentUploadAllowedAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);
        }

        // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
        [RemoteService(IsEnabled = false)]
        public async Task AddAttachmentAsync(Guid taskId, string fileName, string storedFileName, long fileSize)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            await _attachmentRepository.InsertAsync(new TaskAttachment
            {
                TaskId = taskId,
                TenantId = (await Repository.GetAsync(taskId)).TenantId,
                FileName = fileName,
                StoredFileName = storedFileName,
                FileSize = fileSize,
                ContentType = "application/octet-stream"
            });
        }

        public async Task<List<TaskAttachmentDto>> GetAttachmentsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var attachments = await _attachmentRepository.GetListAsync(x => x.TaskId == taskId);

            var userIds = attachments.Select(x => x.CreatorId).Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
            var userQueryable = await _identityRepository.GetQueryableAsync();
            var users = await userQueryable.Where(u => userIds.Contains(u.Id)).ToListAsync();
            var userDict = users.ToDictionary(k => k.Id, v => TaskPersonName.Of(v.Name, v.Surname, v.UserName));

            // Misafirin yüklediği dosyanın CreatorId'si YOKTUR (kullanıcı kaydı yok) — yükleyen
            // adı paylaşım linkinin alıcısından çözülür. Bu olmadan dış katkılar listede
            // "Sistem" görünür ve ekip dosyanın nereden geldiğini anlayamaz.
            var shareLinkIds = attachments.Where(x => x.ShareLinkId.HasValue)
                .Select(x => x.ShareLinkId!.Value).Distinct().ToList();
            var recipientNames = shareLinkIds.Count == 0
                ? new Dictionary<Guid, string>()
                : (await _shareLinkRepository.GetListAsync(l => shareLinkIds.Contains(l.Id)))
                    .ToDictionary(l => l.Id, l => l.RecipientName);

            return attachments.Select(x => new TaskAttachmentDto
            {
                Id = x.Id,
                CreationTime = x.CreationTime,
                FileName = x.FileName,
                FileSize = x.FileSize,
                DownloadUrl = "/file/get/" + x.StoredFileName,
                IsGuestUpload = x.ShareLinkId.HasValue,
                IsVisibleToGuests = x.IsVisibleToGuests,
                UploaderName = x.ShareLinkId.HasValue
                    ? recipientNames.GetValueOrDefault(x.ShareLinkId.Value, "Dış katılımcı")
                    : (x.CreatorId.HasValue && userDict.ContainsKey(x.CreatorId.Value)) ? userDict[x.CreatorId.Value] : "Sistem"
            }).ToList();
        }

        // Görevi görebilmek yetmez: ek silmek ve özellik sekmesi açıp kapatmak görevi DEĞİŞTİRİR.
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task DeleteAttachmentAsync(Guid attachmentId)
        {
            var attachment = await _attachmentRepository.GetAsync(attachmentId);
            var task = await Repository.GetAsync(attachment.TaskId);
            // Yükleyen kendi dosyasını kaldırabilir; başkasınınkini yalnız görevi değiştirebilen (oluşturan,
            // atanan, ekip yöneticisi). Ek soft-delete DEĞİL: silinen dosya geri gelmez.
            if (CurrentUser.Id.HasValue && attachment.CreatorId == CurrentUser.Id)
            {
                await EnsureTaskPrivacyAllowedAsync(task);
            }
            else
            {
                await EnsureCanMutateTaskAsync(task);
            }

            await _attachmentRepository.DeleteAsync(attachment, autoSave: true);
        }

        // --- 8. FEATURE REGISTRY METODLARI (Faz 3) ---
        public async Task<List<string>> GetFeatureAssignmentsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var assignments = await _featureAssignmentRepository.GetListAsync(x => x.TaskId == taskId);
            return assignments.Select(x => x.FeatureCode).ToList();
        }

        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task AddFeatureAsync(Guid taskId, string featureCode)
        {
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(taskId));

            if (string.IsNullOrWhiteSpace(featureCode) || featureCode.Length > 64)
            {
                throw new Volo.Abp.UserFriendlyException("Geçersiz feature kodu.");
            }
            featureCode = featureCode.Trim();

            var existing = await _featureAssignmentRepository.FirstOrDefaultAsync(
                x => x.TaskId == taskId && x.FeatureCode == featureCode);
            if (existing != null)
            {
                return; // idempotent — aynı feature'ı iki kez eklemek hata vermemeli
            }

            await _featureAssignmentRepository.InsertAsync(
                new TaskFeatureAssignment(GuidGenerator.Create(), taskId, featureCode),
                autoSave: true);
        }

        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task RemoveFeatureAsync(Guid taskId, string featureCode)
        {
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(taskId));

            if (string.IsNullOrWhiteSpace(featureCode) || featureCode.Length > 64)
            {
                throw new Volo.Abp.UserFriendlyException("Geçersiz feature kodu.");
            }
            featureCode = featureCode.Trim();

            var assignment = await _featureAssignmentRepository.FirstOrDefaultAsync(
                x => x.TaskId == taskId && x.FeatureCode == featureCode);
            if (assignment != null)
            {
                await _featureAssignmentRepository.DeleteAsync(assignment, autoSave: true);
            }
        }

        // --- FORMLAR (TaskFormLink → DynamicAssets.AppDocument) ---
        // Form kopyalanmaz, BAĞ kurulur: aynı form birden çok göreve bağlanabilir.
        // Yetki kapısı görevin kendisi (EnsureTaskAccessAllowedAsync = tenant +
        // gizlilik); yazma uçları ayrıca Tasks.Edit ister.

        public async Task<List<TaskFormLinkDto>> GetLinkedFormsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var links = (await _formLinkRepository.GetListAsync(x => x.TaskId == taskId))
                .OrderBy(x => x.CreationTime)
                .ToList();
            if (links.Count == 0) { return new List<TaskFormLinkDto>(); }

            var docIds = links.Select(l => l.DocumentId).Distinct().ToList();

            var docQuery = await _appDocumentRepository.GetQueryableAsync();
            var docs = (await AsyncExecuter.ToListAsync(
                    docQuery.Where(d => docIds.Contains(d.Id))
                            .Select(d => new { d.Id, d.Title, d.Slug, d.Status })))
                .ToDictionary(d => d.Id);

            // Yanıt sayısı TEK GroupBy ile — form başına ayrı sorgu N+1 olurdu.
            // Süzgeç (TaskId, DocumentId) bileşik indeksini kullanır.
            var respQuery = await _appResponseRepository.GetQueryableAsync();
            var counts = (await AsyncExecuter.ToListAsync(
                    respQuery.Where(r => r.TaskId == taskId && docIds.Contains(r.DocumentId))
                             .GroupBy(r => r.DocumentId)
                             .Select(g => new { DocumentId = g.Key, Count = g.Count() })))
                .ToDictionary(x => x.DocumentId, x => x.Count);

            return links.Select(l =>
            {
                var doc = docs.GetValueOrDefault(l.DocumentId);
                var yayinda = doc?.Status == Apya.Platform.DynamicAssets.FormStatus.Published;
                return new TaskFormLinkDto
                {
                    Id = l.Id,
                    TaskId = l.TaskId,
                    DocumentId = l.DocumentId,
                    // Form silinmişse bağ ortada kalır; adını uydurmak yerine durumu söyle.
                    Title = doc?.Title ?? "(form silinmiş)",
                    Slug = yayinda ? doc?.Slug : null,
                    IsPublished = yayinda,
                    IsGuestFillable = l.IsGuestFillable,
                    ResponseCount = counts.GetValueOrDefault(l.DocumentId, 0),
                    CreationTime = l.CreationTime
                };
            }).ToList();
        }

        public async Task<List<TaskFormOptionDto>> GetFormOptionsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var linked = (await _formLinkRepository.GetListAsync(x => x.TaskId == taskId))
                .Select(x => x.DocumentId).ToHashSet();

            // Şablonlar seçicide çıkmaz: şablon doldurulacak bir form değil, form üretme kalıbıdır.
            var docQuery = await _appDocumentRepository.GetQueryableAsync();
            var docs = await AsyncExecuter.ToListAsync(
                docQuery.Where(d => !d.IsTemplate
                                 && d.Status != Apya.Platform.DynamicAssets.FormStatus.Archived)
                        .OrderBy(d => d.Title)
                        .Select(d => new { d.Id, d.Title, d.Status }));

            return docs.Select(d => new TaskFormOptionDto
            {
                DocumentId = d.Id,
                Title = d.Title,
                IsPublished = d.Status == Apya.Platform.DynamicAssets.FormStatus.Published,
                IsLinked = linked.Contains(d.Id)
            }).ToList();
        }

        public async Task<TaskFormLinkDto> LinkFormAsync(Guid taskId, Guid documentId)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(taskId));

            // Formun VARLIĞI ve kiracıya aitliği burada doğrulanır; GetAsync tenant
            // süzgecinden geçer, başka kiracının formu bulunamaz.
            var doc = await _appDocumentRepository.GetAsync(documentId);

            if (await _formLinkRepository.AnyAsync(x => x.TaskId == taskId && x.DocumentId == documentId))
            {
                throw new Volo.Abp.UserFriendlyException(
                    "Bu form göreve zaten bağlı.", "Platform:Task:FormAlreadyLinked");
            }

            await _formLinkRepository.InsertAsync(
                new TaskFormLink(GuidGenerator.Create(), taskId, doc.Id), autoSave: true);

            // Tek kaynaktan dön: sayaç/başlık/yayın durumu aynı kuralla hesaplansın.
            return (await GetLinkedFormsAsync(taskId)).First(x => x.DocumentId == documentId);
        }

        public async Task UnlinkFormAsync(Guid linkId)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);

            var link = await _formLinkRepository.GetAsync(linkId);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(link.TaskId));

            // YALNIZ bağ silinir. Form da, toplanmış yanıtlar da yerinde kalır —
            // bağı kaldırmak "bu formu artık bu görevde kullanmıyoruz" demektir,
            // toplanmış veriyi silmek değil.
            await _formLinkRepository.DeleteAsync(link, autoSave: true);
        }

        public async Task SetFormGuestFillableAsync(Guid linkId, bool isGuestFillable)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);

            var link = await _formLinkRepository.GetAsync(linkId);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(link.TaskId));

            // Ekip dışına açmak ayrı bir yetki: paylaşım linki üretmekle aynı kapı.
            if (isGuestFillable)
            {
                await CheckPolicyAsync(PlatformPermissions.Tasks.ShareExternally);
            }

            link.SetGuestFillable(isGuestFillable);
            await _formLinkRepository.UpdateAsync(link, autoSave: true);
        }

        public async Task<List<TaskFormResponseDto>> GetFormResponsesAsync(Guid taskId, Guid documentId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var respQuery = await _appResponseRepository.GetQueryableAsync();
            var rows = await AsyncExecuter.ToListAsync(
                respQuery.Where(r => r.TaskId == taskId && r.DocumentId == documentId)
                         .OrderByDescending(r => r.CreationTime)
                         .Select(r => new
                         {
                             r.Id, r.DocumentId, r.CreationTime, r.Status,
                             r.RespondentId, r.TaskShareLinkId
                         }));
            if (rows.Count == 0) { return new List<TaskFormResponseDto>(); }

            var userNames = await ResolveUserNamesAsync(rows.Select(r => r.RespondentId));

            // Misafirin kullanıcı kaydı YOKTUR; adı paylaşım linkinin alıcısından
            // çözülür (GetAttachmentsAsync ile aynı kural).
            var linkIds = rows.Where(r => r.TaskShareLinkId.HasValue)
                              .Select(r => r.TaskShareLinkId!.Value).Distinct().ToList();
            var recipients = linkIds.Count == 0
                ? new Dictionary<Guid, string>()
                : (await _shareLinkRepository.GetListAsync(l => linkIds.Contains(l.Id)))
                    .ToDictionary(l => l.Id, l => l.RecipientName);

            return rows.Select(r => new TaskFormResponseDto
            {
                Id = r.Id,
                DocumentId = r.DocumentId,
                CreationTime = r.CreationTime,
                Status = r.Status,
                IsGuestSubmission = r.TaskShareLinkId.HasValue,
                RespondentName = r.TaskShareLinkId.HasValue
                    ? recipients.GetValueOrDefault(r.TaskShareLinkId.Value, "Dış katılımcı")
                    : NameOf(userNames, r.RespondentId)
            }).ToList();
        }

        // --- BELGELER (TaskDocument) ---
        // Yetki kapısı görevin KENDİSİ: EnsureTaskAccessAllowedAsync tenant + gizlilik
        // süzgecini uygular, yazma uçları ayrıca Tasks.Edit ister. Ayrı bir belge izni
        // TANIMLANMADI — feature kapısı olmayan izin kiracıya ulaşmıyor, o zincire
        // girmeye değecek bir ayrım yok.

        /// <summary>
        /// Görevin belgeleri. Content BİLEREK boş bırakılır: gövdeler uzun olabiliyor
        /// ve liste satırı yalnız başlık/tarih/yazar gösteriyor. Tam gövde için
        /// <see cref="GetDocumentAsync"/>.
        /// </summary>
        public async Task<List<TaskDocumentDto>> GetDocumentsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var query = await _documentRepository.GetQueryableAsync();
            var rows = await AsyncExecuter.ToListAsync(
                query.Where(d => d.TaskId == taskId)
                     .OrderByDescending(d => d.LastModificationTime ?? d.CreationTime)
                     .Select(d => new
                     {
                         d.Id, d.TaskId, d.Title,
                         d.CreationTime, d.CreatorId,
                         d.LastModificationTime, d.LastModifierId,
                         // Gövdeyi ÇEKMEDEN uzunluğunu al — "boş belge" ayrımı için yeterli.
                         Length = d.Content == null ? 0 : d.Content.Length
                     }));

            var names = await ResolveUserNamesAsync(
                rows.SelectMany(r => new[] { r.LastModifierId, r.CreatorId }));

            return rows.Select(r => new TaskDocumentDto
            {
                Id = r.Id,
                TaskId = r.TaskId,
                Title = r.Title,
                Content = null,
                ContentLength = r.Length,
                CreationTime = r.CreationTime,
                CreatorId = r.CreatorId,
                LastModificationTime = r.LastModificationTime,
                LastModifierId = r.LastModifierId,
                EditorName = NameOf(names, r.LastModifierId ?? r.CreatorId)
            }).ToList();
        }

        public async Task<TaskDocumentDto> GetDocumentAsync(Guid documentId)
        {
            var doc = await _documentRepository.GetAsync(documentId);
            await EnsureTaskAccessAllowedAsync(doc.TaskId);

            var names = await ResolveUserNamesAsync(new[] { doc.LastModifierId, doc.CreatorId });
            return MapDocument(doc, NameOf(names, doc.LastModifierId ?? doc.CreatorId));
        }

        public async Task<TaskDocumentDto> CreateDocumentAsync(Guid taskId, string title)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(taskId));

            if (string.IsNullOrWhiteSpace(title))
            {
                throw new Volo.Abp.UserFriendlyException("Belge başlığı boş olamaz.", "Platform:Task:DocumentTitleRequired");
            }

            // autoSave: aynı UoW içinde geri okunacak bir alan yok, ama dönen DTO'nun
            // CreationTime/CreatorId'si dolu olmalı — kaydetmeden bunlar boş gelir.
            var doc = await _documentRepository.InsertAsync(
                new TaskDocument(GuidGenerator.Create(), taskId, title.Trim()), autoSave: true);

            var names = await ResolveUserNamesAsync(new[] { doc.CreatorId });
            return MapDocument(doc, NameOf(names, doc.CreatorId));
        }

        public async Task<TaskDocumentDto> UpdateDocumentAsync(Guid documentId, UpdateTaskDocumentDto input)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);

            var doc = await _documentRepository.GetAsync(documentId);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(doc.TaskId));

            if (string.IsNullOrWhiteSpace(input.Title))
            {
                throw new Volo.Abp.UserFriendlyException("Belge başlığı boş olamaz.", "Platform:Task:DocumentTitleRequired");
            }

            doc.Title = input.Title.Trim();
            doc.Content = input.Content;
            await _documentRepository.UpdateAsync(doc, autoSave: true);

            var names = await ResolveUserNamesAsync(new[] { doc.LastModifierId, doc.CreatorId });
            return MapDocument(doc, NameOf(names, doc.LastModifierId ?? doc.CreatorId));
        }

        public async Task DeleteDocumentAsync(Guid documentId)
        {
            await CheckPolicyAsync(PlatformPermissions.Tasks.Edit);

            var doc = await _documentRepository.GetAsync(documentId);
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(doc.TaskId));

            // FullAuditedEntity → SOFT delete. Kullanıcı yazısı, geri alınabilir kalsın.
            await _documentRepository.DeleteAsync(doc, autoSave: true);
        }

        private static TaskDocumentDto MapDocument(TaskDocument doc, string editorName) => new TaskDocumentDto
        {
            Id = doc.Id,
            TaskId = doc.TaskId,
            Title = doc.Title,
            Content = doc.Content,
            ContentLength = doc.Content?.Length ?? 0,
            CreationTime = doc.CreationTime,
            CreatorId = doc.CreatorId,
            LastModificationTime = doc.LastModificationTime,
            LastModifierId = doc.LastModifierId,
            EditorName = editorName
        };

        /// <summary>Kullanıcı id'lerini görünen ada çözer (tek sorgu, null'lar elenir).</summary>
        private async Task<Dictionary<Guid, string>> ResolveUserNamesAsync(IEnumerable<Guid?> ids)
        {
            var list = ids.Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
            if (list.Count == 0) { return new Dictionary<Guid, string>(); }

            var queryable = await _identityRepository.GetQueryableAsync();
            var users = await AsyncExecuter.ToListAsync(queryable.Where(u => list.Contains(u.Id)));
            return users.ToDictionary(u => u.Id, u => TaskPersonName.Of(u.Name, u.Surname, u.UserName));
        }

        private static string NameOf(Dictionary<Guid, string> names, Guid? id)
            => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : "Sistem";

        public async Task<List<TaskChecklistItemDto>> GetChecklistItemsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var items = await _checklistRepository.GetListAsync(x => x.TaskId == taskId);
            return items
                .OrderBy(x => x.CreationTime)
                .Select(x => new TaskChecklistItemDto
                {
                    Id = x.Id,
                    TaskId = x.TaskId,
                    CreationTime = x.CreationTime,
                    Text = x.Text,
                    IsDone = x.IsDone,
                })
                .ToList();
        }

        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task<Guid> AddChecklistItemAsync(Guid taskId, string text)
        {
            await EnsureCanMutateTaskAsync(await Repository.GetAsync(taskId));

            var item = await _checklistRepository.InsertAsync(new TaskChecklistItem
            {
                // ProjectId BİLEREK boş: görev-bağlı maddenin projesi görevden
                // türetilir (join), senkron kopya gizli görevi join'siz sorguya
                // sızdırırdı — bkz. TaskChecklistItem sınıf notu.
                TaskId = taskId,
                Text = NormalizeChecklistText(text),
            }, autoSave: true);

            return item.Id;
        }

        /// <summary>PR-3a hiyerarşik kapsam: doğrudan PROJEYE bağlı madde
        /// (TaskId boş). Görev maddeleriyle aynı doğrulama ve aynı toggle/delete
        /// uçları; erişim proje üzerinden denetlenir.</summary>
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task<Guid> AddProjectChecklistItemAsync(Guid projectId, string text)
        {
            await EnsureProjectAccessAllowedAsync(projectId);

            var item = await _checklistRepository.InsertAsync(new TaskChecklistItem
            {
                ProjectId = projectId,
                Text = NormalizeChecklistText(text),
            }, autoSave: true);

            return item.Id;
        }

        private static string NormalizeChecklistText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new Volo.Abp.UserFriendlyException("Kontrol listesi maddesi boş olamaz.");
            }
            text = text.Trim();
            if (text.Length > 500)
            {
                throw new Volo.Abp.UserFriendlyException("Kontrol listesi maddesi 500 karakterden uzun olamaz.");
            }
            return text;
        }

        /// <summary>Madde iki kapsamdan birinde yaşar: görev (gizlilik+tenant
        /// görev guard'ından) ya da proje (tenant, IMultiTenant proje
        /// repository'sinden). İkisi de boşsa kayıt bozuktur — yok sayılmaz,
        /// bulunamadı gibi davranılır.</summary>
        private async Task EnsureChecklistScopeAccessAsync(TaskChecklistItem item)
        {
            if (item.TaskId.HasValue)
            {
                await EnsureTaskAccessAllowedAsync(item.TaskId.Value);
            }
            else if (item.ProjectId.HasValue)
            {
                await EnsureProjectAccessAllowedAsync(item.ProjectId.Value);
            }
            else
            {
                throw new Volo.Abp.Domain.Entities.EntityNotFoundException(
                    typeof(TaskChecklistItem), item.Id);
            }
        }

        /// <summary>Yazma için kapsam kapısı: görev maddesinde görevin sahiplik kuralı,
        /// proje maddesinde proje erişimi (maddenin sahibi yok).</summary>
        private async Task EnsureChecklistScopeCanMutateAsync(TaskChecklistItem item)
        {
            if (item.TaskId.HasValue)
            {
                await EnsureCanMutateTaskAsync(await Repository.GetAsync(item.TaskId.Value));
                return;
            }

            await EnsureChecklistScopeAccessAsync(item);
        }

        /// <summary>Projenin varlığını ve kiracıya aitliğini doğrular —
        /// IMultiTenant süzgeçli GetAsync başka kiracının projesini getiremez.</summary>
        private async Task EnsureProjectAccessAllowedAsync(Guid projectId)
        {
            await _projectLookupRepository.GetAsync(projectId);
        }

        /// <summary>
        /// Önkoşul görev çağırandan gelen bir kimliktir. Doğrulanmadığında başka kiracının ya da
        /// kullanıcının göremediği gizli bir görevin kimliği bağımlılık satırına yazılabiliyordu;
        /// satır okuma tarafında süzülse de o görev silinince bu görevin bağı da siliniyordu.
        /// Görünmeyen kimlik "bulunamadı" sayılır.
        /// </summary>
        private async Task EnsurePredecessorsVisibleAsync(IEnumerable<Guid> predecessorIds)
        {
            var ids = predecessorIds.Distinct().ToList();
            if (ids.Count == 0)
            {
                return;
            }

            var visible = await ApplyPrivacyFilterAsync(await Repository.GetQueryableAsync());
            var found = await AsyncExecuter.ToListAsync(visible.Where(t => ids.Contains(t.Id)).Select(t => t.Id));

            var missing = ids.Except(found).FirstOrDefault();
            if (missing != default)
            {
                throw new Volo.Abp.Domain.Entities.EntityNotFoundException(typeof(TaskItem), missing);
            }
        }

        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task ToggleChecklistItemAsync(Guid itemId)
        {
            var item = await _checklistRepository.GetAsync(itemId);
            await EnsureChecklistScopeCanMutateAsync(item);

            item.IsDone = !item.IsDone;
            await _checklistRepository.UpdateAsync(item, autoSave: true);
        }

        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task DeleteChecklistItemAsync(Guid itemId)
        {
            var item = await _checklistRepository.GetAsync(itemId);
            await EnsureChecklistScopeCanMutateAsync(item);

            await _checklistRepository.DeleteAsync(item, autoSave: true);
        }

        // --- PROJE KAPSAMI (birleşik sekme sistemi PR-2b) ---
        // Dört uç da GetGalleryAsync ile AYNI deseni izler: çocuk tablo,
        // CreateFilteredQueryAsync'in görev sorgusuna JOIN'lenir. Böylece
        // tenant + gizlilik süzgeci TEK yerden miras alınır — gizli görevin
        // belgesi/maddesi/bağı proje panelinden sızmaz. RootOnly kapatılır:
        // alt görevlerin kayıtları da projenin toplamıdır.
        // projectId NULL = ÇAPRAZ PROJE (/Tasks Panolar yüzeyi): proje filtresi
        // düşer, görev sorgusunun tenant + gizlilik süzgeci aynen kalır.

        private Task<IQueryable<TaskItem>> CreateProjectScopeQueryAsync(Guid? projectId)
            => CreateFilteredQueryAsync(new GetTasksInput { ProjectId = projectId, RootOnly = false });

        public async Task<List<TaskDocumentDto>> GetProjectDocumentsAsync(Guid? projectId = null)
        {
            var taskQuery = await CreateProjectScopeQueryAsync(projectId);
            var docQuery = await _documentRepository.GetQueryableAsync();

            // Content BİLEREK çekilmez — GetDocumentsAsync ile aynı gerekçe:
            // liste satırı gövde göstermiyor, tam gövde GetDocumentAsync'te.
            var rows = await AsyncExecuter.ToListAsync(
                from d in docQuery
                join t in taskQuery on d.TaskId equals t.Id
                orderby (d.LastModificationTime ?? d.CreationTime) descending
                select new
                {
                    d.Id, d.TaskId, d.Title,
                    d.CreationTime, d.CreatorId,
                    d.LastModificationTime, d.LastModifierId,
                    Length = d.Content == null ? 0 : d.Content.Length
                });

            var names = await ResolveUserNamesAsync(
                rows.SelectMany(r => new[] { r.LastModifierId, r.CreatorId }));

            return rows.Select(r => new TaskDocumentDto
            {
                Id = r.Id,
                TaskId = r.TaskId,
                Title = r.Title,
                Content = null,
                ContentLength = r.Length,
                CreationTime = r.CreationTime,
                CreatorId = r.CreatorId,
                LastModificationTime = r.LastModificationTime,
                LastModifierId = r.LastModifierId,
                EditorName = NameOf(names, r.LastModifierId ?? r.CreatorId)
            }).ToList();
        }

        public async Task<List<TaskFormLinkDto>> GetProjectLinkedFormsAsync(Guid? projectId = null)
        {
            var taskQuery = await CreateProjectScopeQueryAsync(projectId);
            var linkQuery = await _formLinkRepository.GetQueryableAsync();

            var links = await AsyncExecuter.ToListAsync(
                from l in linkQuery
                join t in taskQuery on l.TaskId equals t.Id
                orderby l.CreationTime
                select l);
            if (links.Count == 0) { return new List<TaskFormLinkDto>(); }

            var docIds = links.Select(l => l.DocumentId).Distinct().ToList();

            var docQuery = await _appDocumentRepository.GetQueryableAsync();
            var docs = (await AsyncExecuter.ToListAsync(
                    docQuery.Where(d => docIds.Contains(d.Id))
                            .Select(d => new { d.Id, d.Title, d.Slug, d.Status })))
                .ToDictionary(d => d.Id);

            // Yanıt sayısı GÖREV bağlamında ve TEK GroupBy — görev sorgusuna
            // join'li ki görünmeyen görevin yanıtı da sayılmasın.
            var respQuery = await _appResponseRepository.GetQueryableAsync();
            var counts = (await AsyncExecuter.ToListAsync(
                    from r in respQuery
                    join t in taskQuery on r.TaskId equals (Guid?)t.Id
                    where docIds.Contains(r.DocumentId)
                    group r by new { r.TaskId, r.DocumentId } into g
                    select new { g.Key.TaskId, g.Key.DocumentId, Count = g.Count() }))
                .ToDictionary(x => (x.TaskId!.Value, x.DocumentId), x => x.Count);

            return links.Select(l =>
            {
                var doc = docs.GetValueOrDefault(l.DocumentId);
                var yayinda = doc?.Status == Apya.Platform.DynamicAssets.FormStatus.Published;
                return new TaskFormLinkDto
                {
                    Id = l.Id,
                    TaskId = l.TaskId,
                    DocumentId = l.DocumentId,
                    Title = doc?.Title ?? "(form silinmiş)",
                    Slug = yayinda ? doc?.Slug : null,
                    IsPublished = yayinda,
                    IsGuestFillable = l.IsGuestFillable,
                    ResponseCount = counts.GetValueOrDefault((l.TaskId, l.DocumentId), 0),
                    CreationTime = l.CreationTime
                };
            }).ToList();
        }

        public async Task<List<TaskChecklistItemDto>> GetProjectChecklistAsync(Guid? projectId = null)
        {
            // Proje-seviyesi maddeler görev join'inden geçmediği için projenin
            // kiracıya aitliği burada AYRICA doğrulanır (görev maddelerinde
            // taskQuery'nin tenant süzgeci zaten yeter).
            if (projectId.HasValue)
            {
                await EnsureProjectAccessAllowedAsync(projectId.Value);
            }

            var taskQuery = await CreateProjectScopeQueryAsync(projectId);
            var itemQuery = await _checklistRepository.GetQueryableAsync();

            // Görev maddeleri: gizlilik görev join'inden miras (PR-2b deseni).
            // ProjectId GÖREVİN projesi — çapraz-proje kip proje başına gruplarken
            // maddenin kendi (çoğunlukla boş) alanı değil bu kullanılır.
            var taskItems = await AsyncExecuter.ToListAsync(
                from x in itemQuery
                join t in taskQuery on x.TaskId equals (Guid?)t.Id
                select new TaskChecklistItemDto
                {
                    Id = x.Id,
                    TaskId = x.TaskId,
                    ProjectId = t.ProjectId,
                    CreationTime = x.CreationTime,
                    Text = x.Text,
                    IsDone = x.IsDone,
                });

            // Proje maddeleri (PR-3a): doğrudan projeye bağlı, TaskId boş.
            // Maddelerde tenant süzgeci YOK (yukarıdaki not) — çapraz-proje
            // kipte kiracı sınırı tenant süzgeçli proje sorgusuna join'lenerek
            // miras alınır; tek projede EnsureProjectAccessAllowedAsync yetti.
            var projectItemQuery = itemQuery.Where(x => x.TaskId == null);
            if (projectId.HasValue)
            {
                projectItemQuery = projectItemQuery.Where(x => x.ProjectId == projectId);
            }
            else
            {
                var projectQuery = await _projectLookupRepository.GetQueryableAsync();
                projectItemQuery =
                    from x in projectItemQuery
                    join p in projectQuery on x.ProjectId equals (Guid?)p.Id
                    select x;
            }

            var projectItems = await AsyncExecuter.ToListAsync(
                projectItemQuery
                    .Select(x => new TaskChecklistItemDto
                    {
                        Id = x.Id,
                        TaskId = x.TaskId,
                        ProjectId = x.ProjectId,
                        CreationTime = x.CreationTime,
                        Text = x.Text,
                        IsDone = x.IsDone,
                    }));

            return taskItems.Concat(projectItems)
                .OrderBy(x => x.CreationTime)
                .ToList();
        }

        public async Task<List<TaskDependencyEdgeDto>> GetProjectDependenciesAsync(Guid? projectId = null)
        {
            var taskQuery = await CreateProjectScopeQueryAsync(projectId);
            var depQuery = await _dependencyRepository.GetQueryableAsync();

            // İKİ uç da görünür görev kümesinde olmalı: harita proje İÇİ —
            // ve gizli görev, kenar üzerinden bile varlığını ele vermemeli.
            // Çapraz-proje kipte küme tüm görünür görevler: iki projeye yayılan
            // bir kenar tekil proje haritalarında elenirken burada görünür.
            return await AsyncExecuter.ToListAsync(
                from d in depQuery
                join s in taskQuery on d.TaskId equals s.Id
                join p in taskQuery on d.PredecessorTaskId equals p.Id
                select new TaskDependencyEdgeDto
                {
                    TaskId = d.TaskId,
                    PredecessorTaskId = d.PredecessorTaskId
                });
        }

        [Authorize(PlatformPermissions.Tasks.ChangeStatus)]
        public async Task UpdateStatusAsync(Guid id, Apya.Platform.Tasks.TaskStatus status)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);
            var oldStatus = task.Status;
            // REV-001: Rich Domain Model kullan
            task.ChangeStatus(status, Clock.Now);

            // Özel kolondaki kart, kolonun temel durumundan farklı bir duruma alındıysa
            // kolondan düşer; yoksa panoda eski kolonda kalır ama durumu başka görünürdü.
            if (task.BoardColumnId.HasValue)
            {
                var col = await _boardColumnRepository.FindAsync(task.BoardColumnId.Value);
                if (col == null || col.GetEffectiveStatusValue() != (int)status)
                {
                    task.MoveToColumn(null);
                }
            }

            await Repository.UpdateAsync(task);

            // BİLDİRİM: Durum değişikliğini yayınla
            await _localEventBus.PublishAsync(new TaskStatusChangedEto
            {
                TaskId         = id,
                TaskTitle      = task.Title,
                OldStatus      = oldStatus,
                NewStatus      = status,
                AssigneeId     = task.AssigneeId,
                CreatorId      = task.CreatorId,
                ModifierUserId = CurrentUser.Id,
                ChangedByName  = ActorName("Bilinmeyen")
            });
        }

        /// <summary>
        /// Yalnız atananı değiştirir (null = atamayı kaldır). Toplu işlem tüm görevi
        /// okuyup yazmasın diye granüler uç. Başkasına atamak ayrı yetki ister.
        /// </summary>
        [Authorize(PlatformPermissions.Tasks.Assign)]
        public async Task SetAssigneeAsync(Guid id, Guid? assigneeId)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);
            var previousAssigneeId = task.AssigneeId;

            if (assigneeId != previousAssigneeId)
            {
                await _taskManager.EnsureAssigneeIsValidAsync(assigneeId);
            }

            task.AssignTo(assigneeId);
            await Repository.UpdateAsync(task);
            await _taskManager.KeepPreviousAssigneeWatchingAsync(task.Id, previousAssigneeId, task.AssigneeId);
            // N-03 · Eski sorumlu "Görev sizden alındı" alır (yeni sorumlu aşağıda TaskAssigned).
            await _taskManager.PublishChangesAsync(task,
                new TaskChangeSnapshot(task.Status, task.DueDate, task.Priority, previousAssigneeId),
                CurrentUser.Id, ActorName("Sistem"));

            // BİLDİRİM: yalnız gerçekten DEĞİŞTİYSE ve biri atandıysa (atama
            // kaldırıldığında kimseye bildirim gitmez).
            if (task.AssigneeId.HasValue && task.AssigneeId != previousAssigneeId)
            {
                await _localEventBus.PublishAsync(new TaskAssignedEto
                {
                    TaskId         = task.Id,
                    TaskTitle      = task.Title,
                    AssigneeId     = task.AssigneeId.Value,
                    ModifierUserId = CurrentUser.Id,
                    AssignerName   = ActorName("Sistem")
                });
            }
        }

        /// <summary>
        /// PRJ-04 · Görevi bir iş adımına bağlar (null = bağı kaldır). Adım görevin PROJESİNE ait
        /// olmalıdır; kiracı süzgeçli okuma başka kiracının adımını "bulunamadı" sayar.
        /// </summary>
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task SetWorkStepAsync(Guid id, Guid? workStepId)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);

            if (workStepId.HasValue)
            {
                var steps = LazyServiceProvider.LazyGetRequiredService<IRepository<Apya.Platform.Projects.ProjectWorkStep, Guid>>();
                var step = await steps.GetAsync(workStepId.Value);
                if (step.ProjectId != task.ProjectId)
                {
                    throw new Volo.Abp.BusinessException(PlatformDomainErrorCodes.TaskWorkStepProjectMismatch);
                }
            }

            task.SetWorkStep(workStepId);
            await Repository.UpdateAsync(task);
        }

        /// <summary>Yalnız önceliği değiştirir. Toplu işlem için granüler uç.</summary>
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task SetPriorityAsync(Guid id, Apya.Platform.Tasks.TaskPriority priority)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);
            var before = TaskChangeSnapshot.Of(task); // N-03
            task.ChangePriority(priority);
            await Repository.UpdateAsync(task);
            await _taskManager.PublishChangesAsync(task, before, CurrentUser.Id, ActorName("Bilinmeyen"));
        }

        /// <summary>
        /// Faz 4b: görevi nedeniyle iptal eder. Durum muhasebesi (önceki durumu
        /// saklama, iptal tarihi) domain'de <see cref="TaskItem.ChangeStatus"/>
        /// içinde tutuluyor — hangi yoldan gelinirse gelinsin tutarlı.
        /// </summary>
        [Authorize(PlatformPermissions.Tasks.ChangeStatus)]
        public async Task CancelAsync(Guid id, string? reason)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);
            var oldStatus = task.Status;
            task.Cancel(reason, Clock.Now);
            await Repository.UpdateAsync(task);

            await _localEventBus.PublishAsync(new TaskStatusChangedEto
            {
                TaskId         = id,
                TaskTitle      = task.Title,
                OldStatus      = oldStatus,
                NewStatus      = Apya.Platform.Tasks.TaskStatus.Cancelled,
                AssigneeId     = task.AssigneeId,
                CreatorId      = task.CreatorId,
                ModifierUserId = CurrentUser.Id,
                ChangedByName  = ActorName("Bilinmeyen")
            });
        }

        /// <summary>Faz 4b: iptali geri alır — görev iptalden ÖNCEKİ durumuna döner.</summary>
        [Authorize(PlatformPermissions.Tasks.ChangeStatus)]
        public async Task RestoreFromCancelAsync(Guid id)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);
            if (task.Status != Apya.Platform.Tasks.TaskStatus.Cancelled) { return; }

            task.RestoreFromCancel(Clock.Now);
            await Repository.UpdateAsync(task);

            await _localEventBus.PublishAsync(new TaskStatusChangedEto
            {
                TaskId         = id,
                TaskTitle      = task.Title,
                OldStatus      = Apya.Platform.Tasks.TaskStatus.Cancelled,
                NewStatus      = task.Status,
                AssigneeId     = task.AssigneeId,
                CreatorId      = task.CreatorId,
                ModifierUserId = CurrentUser.Id,
                ChangedByName  = ActorName("Bilinmeyen")
            });
        }

        /// <summary>
        /// "Ötele" — son tarihi <paramref name="days"/> gün ileri alır. Son tarihi
        /// olmayan görevde bugün başlangıç kabul edilir. StartDate'e dokunulmaz;
        /// yalnız yeni son tarih başlangıcın gerisinde kalırsa başlangıç da kayar
        /// (aksi halde başlangıcı bitişinden sonra olan geçersiz görev oluşurdu).
        /// </summary>
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task<TaskDto> DeferAsync(Guid id, int days)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);

            var basis = task.DueDate ?? Clock.Now;
            var newDue = basis.AddDays(days);
            var newStart = newDue < task.StartDate ? newDue : task.StartDate;

            var before = TaskChangeSnapshot.Of(task); // N-03
            task.UpdateSchedule(newStart, newDue);
            await Repository.UpdateAsync(task);
            await _taskManager.PublishChangesAsync(task, before, CurrentUser.Id, ActorName("Bilinmeyen"));

            return ObjectMapper.Map<TaskItem, TaskDto>(task);
        }

        /// <summary>
        /// Gantt: yalnız tarih. UpdateAsync tam değiştirir; liste DTO'suyla beslenen Gantt
        /// öncülleri ve bütçe bağını siliyordu (STA-01). Yetki UpdateAsync ile aynı:
        /// Tasks.Edit + sahiplik.
        /// </summary>
        [Authorize(PlatformPermissions.Tasks.Edit)]
        public async Task UpdateScheduleAsync(Guid id, UpdateTaskScheduleDto input)
        {
            var task = await Repository.GetAsync(id);
            await EnsureCanMutateTaskAsync(task);

            var start = input.StartDate!.Value;
            var due = input.DueDate;

            // DeferAsync ile aynı tutarlılık kuralı: bitiş esas, başlangıç ona çekilir.
            if (due.HasValue && due.Value < start)
            {
                start = due.Value;
            }

            var before = TaskChangeSnapshot.Of(task); // N-03
            task.UpdateSchedule(start, due);
            await Repository.UpdateAsync(task);
            await _taskManager.PublishChangesAsync(task, before, CurrentUser.Id, ActorName("Bilinmeyen"));
        }

        // --- ZAMAN TAKİBİ ---
        public async Task StartTimeTrackingAsync(Guid taskId)
        {
            // Görev kimliği doğrulanmıyordu: kullanıcının göremediği gizli bir göreve (ya da
            // başka kiracının görevine) süre yazılabiliyor, o süre proje maliyetine sayılıyordu.
            await EnsureTaskAccessAllowedAsync(taskId);

            // Zaten açık bir log var mı? (Aynı anda sadece bir timer çalışabilir)
            var activeLog = await _timeLogRepository.FirstOrDefaultAsync(x => x.UserId == CurrentUser.Id && x.EndTime == null);
            if (activeLog != null) throw new Volo.Abp.UserFriendlyException("Zaten çalışan bir saymanınız var.");

            await _timeLogRepository.InsertAsync(new TaskTimeLog(GuidGenerator.Create(), taskId, CurrentUser.Id!.Value, Clock.Now));
        }

        public async Task StopTimeTrackingAsync(Guid taskId)
        {
            var log = await _timeLogRepository.FirstOrDefaultAsync(x => x.TaskId == taskId && x.UserId == CurrentUser.Id && x.EndTime == null);
            if (log == null) return;

            log.EndTime = Clock.Now;
            log.SecondsSpent = (long)(log.EndTime.Value - log.StartTime).TotalSeconds;
            
            await _timeLogRepository.UpdateAsync(log);

            // BÜTÇE: Proje saatlik maliyeti varsa bütçeden düşelim logic buraya gelebilir.
        }

        public async Task<List<TaskTimeLogDto>> GetTimeLogsAsync(Guid taskId)
        {
            await EnsureTaskAccessAllowedAsync(taskId);

            var logs = await _timeLogRepository.GetListAsync(x => x.TaskId == taskId);
            var userIds = logs.Select(x => x.UserId).Distinct().ToList();
            var users = await _identityRepository.GetListAsync(u => userIds.Contains(u.Id));
            var userMap = users.ToDictionary(u => u.Id, u => TaskPersonName.Of(u.Name, u.Surname, u.UserName));

            return logs.Select(x => new TaskTimeLogDto
            {
                Id = x.Id,
                TaskId = x.TaskId,
                UserId = x.UserId,
                UserName = userMap.ContainsKey(x.UserId) ? userMap[x.UserId] : "Bilinmeyen",
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                SecondsSpent = x.SecondsSpent,
                Note = x.Note
            }).ToList();
        }

        public async Task<TaskTimeLogDto?> GetActiveTimeLogAsync()
        {
            var log = await _timeLogRepository.FirstOrDefaultAsync(x => x.UserId == CurrentUser.Id && x.EndTime == null);
            if (log == null) return null;

            return new TaskTimeLogDto
            {
                Id = log.Id,
                TaskId = log.TaskId,
                UserId = log.UserId,
                StartTime = log.StartTime
            };
        }
    }
}

