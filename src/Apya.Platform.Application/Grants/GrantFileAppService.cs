using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Projects;
using Apya.Platform.Tenants;

namespace Apya.Platform.Grants;

/// <summary>
/// Hibe dosyasının ortak başlığı ve kendi sayfası olmayan bölümleri.
///
/// <para>🔴 Firma da okur: kiracı süzgeci YALNIZ danışman (host) bağlamında kapatılır; başka
/// firmanın dosyası ya da ilgisi "bulunamadı" olur.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantFileAppService : PlatformAppService, IGrantFileAppService
{
    /// <summary>Özet'teki son hareket sayısı.</summary>
    private const int MaxActivityCount = 30;

    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantInterest, Guid> _interestRepo;
    private readonly IRepository<GrantMeetingProposal, Guid> _meetingRepo;
    private readonly IRepository<GrantDecision, Guid> _decisionRepo;
    private readonly IRepository<GrantReport, Guid> _reportRepo;
    private readonly IRepository<GrantApplicationDocument, Guid> _docRepo;
    private readonly IRepository<GrantDocumentRequirement, Guid> _requirementRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<Project, Guid> _projectRepo;
    private readonly IRepository<GrantMilestone, Guid> _milestoneRepo;
    private readonly IRepository<GrantDisbursementTranche, Guid> _trancheRepo;
    private readonly IRepository<GrantApplicationDocumentVersion, Guid> _versionRepo;
    private readonly IRepository<GrantApplicationMessage, Guid> _messageRepo;
    private readonly IRepository<GrantApplicationActivity, Guid> _activityRepo;
    private readonly TenantDisplayNameResolver _displayNames;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantFileAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantInterest, Guid> interestRepo,
        IRepository<GrantMeetingProposal, Guid> meetingRepo,
        IRepository<GrantDecision, Guid> decisionRepo,
        IRepository<GrantReport, Guid> reportRepo,
        IRepository<GrantApplicationDocument, Guid> docRepo,
        IRepository<GrantDocumentRequirement, Guid> requirementRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<Project, Guid> projectRepo,
        IRepository<GrantMilestone, Guid> milestoneRepo,
        IRepository<GrantDisbursementTranche, Guid> trancheRepo,
        IRepository<GrantApplicationDocumentVersion, Guid> versionRepo,
        IRepository<GrantApplicationMessage, Guid> messageRepo,
        IRepository<GrantApplicationActivity, Guid> activityRepo,
        TenantDisplayNameResolver displayNames,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _appRepo = appRepo;
        _interestRepo = interestRepo;
        _meetingRepo = meetingRepo;
        _decisionRepo = decisionRepo;
        _reportRepo = reportRepo;
        _docRepo = docRepo;
        _requirementRepo = requirementRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _projectRepo = projectRepo;
        _milestoneRepo = milestoneRepo;
        _trancheRepo = trancheRepo;
        _versionRepo = versionRepo;
        _messageRepo = messageRepo;
        _activityRepo = activityRepo;
        _displayNames = displayNames;
        _mtFilter = mtFilter;
    }

    private bool IsConsultant => CurrentTenant.Id == null;

    private IDisposable? ConsultantScope() => IsConsultant ? _mtFilter.Disable() : null;

    public async Task<List<GrantFileListItemDto>> GetListAsync()
    {
        // Danışman listesi bütün firmaları taşır; liste ekranıyla aynı izni ister.
        if (IsConsultant) { await AuthorizationService.CheckAsync(PlatformPermissions.Grants.Edit); }

        List<GrantApplication> applications;
        List<GrantInterest> interests;
        using (ConsultantScope())
        {
            applications = await _appRepo.GetListAsync(a => a.TenantId != null);
            interests = await _interestRepo.GetListAsync(i =>
                i.TenantId != null && i.GrantCallId != null && i.GrantApplicationId == null);
        }

        // Firma aynı çağrıya yeniden ilgi bildirebilir: başvurusu olan çağrının ilgisi ve eski ilgiler
        // ayrı dosya sayılmaz.
        var covered = applications.Select(a => (a.TenantId, a.GrantCallId)).ToHashSet();
        interests = interests
            .GroupBy(i => (i.TenantId, GrantCallId: i.GrantCallId!.Value))
            .Where(g => !covered.Contains(g.Key))
            .Select(g => g.OrderByDescending(i => i.CreationTime).First())
            .ToList();

        // Süzgeç kapalıyken silinmiş firmanın kaydı da gelir; adı bulunamayan firma listelenmez.
        var firms = IsConsultant
            ? await _displayNames.GetManyAsync(applications.Select(a => a.TenantId!.Value)
                .Concat(interests.Select(i => i.TenantId!.Value)))
            : null;
        if (firms != null)
        {
            applications.RemoveAll(a => !firms.ContainsKey(a.TenantId!.Value));
            interests.RemoveAll(i => !firms.ContainsKey(i.TenantId!.Value));
        }

        var callIds = applications.Select(a => a.GrantCallId)
            .Concat(interests.Select(i => i.GrantCallId!.Value)).Distinct().ToList();
        Dictionary<Guid, GrantCall> calls;
        Dictionary<Guid, Grant> grants;
        using (_mtFilter.Disable())
        {
            calls = (await _callRepo.GetListAsync(c => callIds.Contains(c.Id) && c.TenantId == null)).ToDictionary(c => c.Id);
            var grantIds = calls.Values.Select(c => c.GrantId).Distinct().ToList();
            grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null)).ToDictionary(g => g.Id);
        }
        bool InCatalog(Guid callId) => calls.TryGetValue(callId, out var call) && grants.ContainsKey(call.GrantId);
        applications.RemoveAll(a => !InCatalog(a.GrantCallId));
        interests.RemoveAll(i => !InCatalog(i.GrantCallId!.Value));

        GrantFileListItemDto Item(Guid tenantId, Guid callId, GrantFileFacts facts)
        {
            var call = calls[callId];
            var grant = grants[call.GrantId];
            var (phase, detail) = GrantFilePhaseResolver.Resolve(facts);
            var next = GrantNextActionResolver.ResolveAll(facts)[0];
            return new GrantFileListItemDto
            {
                FirmName = firms?[tenantId],
                GrantName = grant.Name,
                Issuer = grant.Issuer,
                Period = call.Period,
                Phase = phase,
                Detail = detail,
                Group = GrantFilePhaseResolver.GroupOf(detail),
                Next = next,
                DaysRemaining = next.DueDate == null ? null : (int)(next.DueDate.Value.Date - facts.Today).TotalDays
            };
        }

        var factsById = await GetApplicationFactsAsync(applications, calls);
        var items = applications.Select(a =>
        {
            var item = Item(a.TenantId!.Value, a.GrantCallId, factsById[a.Id]);
            item.ApplicationId = a.Id;
            item.AppliedDate = a.AppliedDate;
            item.SubmittedAt = a.SubmittedAt;
            item.ApprovedAmount = a.ApprovedAmount;
            return item;
        }).Concat(interests.Select(i =>
        {
            var item = Item(i.TenantId!.Value, i.GrantCallId!.Value, FactsOf(calls[i.GrantCallId.Value], i));
            item.InterestId = i.Id;
            return item;
        }));

        return items
            .OrderBy(i => i.Group == GrantFileListGroup.Kapanan)
            .ThenBy(i => i.Next.DueDate ?? DateTime.MaxValue)
            .ThenBy(i => i.FirmName).ThenBy(i => i.GrantName)
            .ToList();
    }

    public async Task<GrantFileHeaderDto> GetHeaderAsync(GrantFileKeyInput input)
    {
        var (application, interest) = await GetFileAsync(input);
        var (call, grant) = await GetCatalogAsync(application, interest);
        var facts = await GetFactsAsync(application, interest, call);
        var (phase, detail) = GrantFilePhaseResolver.Resolve(facts);
        var tenantId = application?.TenantId ?? interest?.TenantId;

        return new GrantFileHeaderDto
        {
            ApplicationId = application?.Id,
            InterestId = interest?.Id,
            ProjectId = application?.ProjectId,
            GrantId = grant.Id,
            FirmName = IsConsultant && tenantId.HasValue ? await _displayNames.GetAsync(tenantId.Value) : null,
            GrantName = grant.Name,
            Issuer = grant.Issuer,
            Period = call.Period,
            CallDeadline = call.Deadline,
            Phase = phase,
            Detail = detail,
            IsConsultant = IsConsultant,
            CanWrite = await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant),
            Sections = Enum.GetValues<GrantFileSection>().Select(section => new GrantFileSectionDto
            {
                Section = section,
                IsEnabled = GrantFileSectionResolver.IsEnabled(section, facts),
                UnlockEvent = GrantFileSectionResolver.UnlockEventOf(section)
            }).ToList(),
            Actions = GrantNextActionResolver.ResolveAll(facts)
        };
    }

    public async Task<GrantFileSummaryDto> GetSummaryAsync(GrantFileKeyInput input)
    {
        var (application, interest) = await GetFileAsync(input);
        var (call, grant) = await GetCatalogAsync(application, interest);
        var facts = await GetFactsAsync(application, interest, call);

        var dto = new GrantFileSummaryDto
        {
            SupportRatePercent = grant.SupportRatePercent,
            SupportRateUnspecified = grant.SupportRateUnspecified,
            MaxAmount = grant.MaxAmount ?? 0m,
            Currency = grant.Currency,
            ProjectDurationMonths = grant.ProjectDurationMonths,
            ProjectDurationUnspecified = grant.ProjectDurationUnspecified,
            InterestSentAt = interest?.CreationTime,
            SubmittedAt = application?.SubmittedAt,
            DecisionOutcome = facts.Decision?.Outcome,
            DecidedOn = facts.Decision?.DecidedOn,
            ApprovedAmount = application?.ApprovedAmount,
            Dates = await GetDatesAsync(application, interest, facts)
        };

        dto.Activities = await GetActivitiesAsync(application?.Id, interest?.Id);
        dto.CanSendMessage = (application != null || interest!.IsPending)
                             && await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant);
        return dto;
    }

    public async Task SendInterestMessageAsync(SendGrantInterestMessageInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var (application, interest) = await GetFileAsync(new GrantFileKeyInput { InterestId = input.InterestId });
        if (application != null)
        {
            // Sayfa açıkken süreç başladı: mesaj kaybolmaz, başvurunun yazışmasına yazılır.
            await LazyServiceProvider.LazyGetRequiredService<IGrantApplicationWizardAppService>()
                .SendMessageAsync(new SendWizardMessageInput { ApplicationId = application.Id, Body = input.Body });
            return;
        }

        interest!.EnsureOpenForMessages();
        var (_, grant) = await GetCatalogAsync(null, interest);
        var senderName = CurrentUser.Name.IsNullOrWhiteSpace()
            ? (CurrentUser.UserName ?? "?")
            : $"{CurrentUser.Name} {CurrentUser.SurName}".Trim();

        var message = GrantApplicationMessage.ForInterest(
            GuidGenerator.Create(), interest.TenantId, interest.Id, CurrentUser.GetId(), senderName,
            IsConsultant ? GrantPartyRole.Danisman : GrantPartyRole.Firma, input.Body.Trim());
        await _messageRepo.InsertAsync(message, autoSave: true);

        await LazyServiceProvider.LazyGetRequiredService<GrantNotificationDispatcher>().DispatchToPartyAsync(
            interest, IsConsultant ? GrantPartyRole.Firma : GrantPartyRole.Danisman,
            GrantNotificationTrigger.InterestMessageReceived,
            new Dictionary<string, string?>
            {
                ["{gönderen}"] = senderName,
                ["{çağrı_adı}"] = grant.Name,
                ["{mesaj}"] = message.Body.Length > 200 ? message.Body[..200] + "…" : message.Body
            });
    }

    public async Task<GrantFileIdeaDto> GetIdeaAsync(GrantFileKeyInput input)
    {
        var (_, interest) = await GetFileAsync(input);
        if (interest == null) { return new GrantFileIdeaDto(); }

        GrantMeetingProposal? meeting;
        using (ConsultantScope())
        {
            meeting = (await _meetingRepo.GetListAsync(m => m.GrantInterestId == interest.Id))
                .OrderByDescending(m => m.CreationTime).FirstOrDefault();
        }

        return new GrantFileIdeaDto
        {
            HasInterest = true,
            SentAt = interest.CreationTime,
            Status = interest.Status,
            HostFeedback = interest.HostFeedback,
            Note = interest.Note,
            ProblemStatement = interest.ProblemStatement,
            TargetAudience = interest.TargetAudience,
            PlannedActivities = interest.PlannedActivities,
            DurationAndPartners = interest.DurationAndPartners,
            SupportNeeds = interest.SupportNeeds,
            PriorExperience = interest.PriorExperience,
            TeamStructure = interest.TeamStructure,
            Stakeholders = interest.Stakeholders,
            EstimatedBudget = interest.EstimatedBudget,
            TargetStartDate = interest.TargetStartDate,
            Meeting = meeting == null ? null : GrantMeetingMapping.ToDto(meeting)
        };
    }

    public async Task<GrantFileRecordDto> GetRecordAsync(GrantFileKeyInput input)
    {
        var (application, interest) = await GetFileAsync(input);
        var (call, _) = await GetCatalogAsync(application, interest);
        if (application == null) { return new GrantFileRecordDto { CallDeadline = call.Deadline }; }

        var documents = await GetMandatoryDocumentsAsync(application.Id, call.GrantId);
        var canWrite = await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant);
        bool hasApprovedDocument;
        using (ConsultantScope())
        {
            hasApprovedDocument = await _docRepo.AnyAsync(d =>
                d.GrantApplicationId == application.Id && d.Status == GrantDocumentStatus.Onaylandi);
        }

        return new GrantFileRecordDto
        {
            SubmittedAt = application.SubmittedAt,
            CallDeadline = call.Deadline,
            HasPackage = !application.PackageStoredFileName.IsNullOrWhiteSpace(),
            PackageCreatedAt = application.PackageCreatedAt,
            MissingDocumentCount = documents.Count(d => d.Status != GrantDocumentStatus.Onaylandi),
            CanDeclare = application.SubmittedAt == null && canWrite,
            CanWrite = canWrite,
            HasApprovedDocument = hasApprovedDocument
        };
    }

    public async Task<List<GrantFileRequirementDto>> GetRequirementsAsync(GrantFileKeyInput input)
    {
        var (application, interest) = await GetFileAsync(input);
        var (_, grant) = await GetCatalogAsync(application, interest);

        return (await GetRequirementsAsync([grant.Id]))
            .Select(r => new GrantFileRequirementDto
            {
                Name = r.Name, Obligation = r.Obligation, UploaderParty = r.UploaderParty
            }).ToList();
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>Dosyada hâlâ açık olan tarihler, en yakını başta. Geçmiş olan gizlenmez, "gecikti" yazılır.</summary>
    private async Task<List<GrantFileDateDto>> GetDatesAsync(
        GrantApplication? application, GrantInterest? interest, GrantFileFacts facts)
    {
        var (_, detail) = GrantFilePhaseResolver.Resolve(facts);
        var dates = new List<GrantFileDateDto>();
        void Add(GrantFileDateKind kind, DateTime? date, string? subject = null)
        {
            if (date == null) { return; }
            dates.Add(new GrantFileDateDto
            {
                Kind = kind, Date = date.Value, Subject = subject, IsOverdue = date.Value.Date < facts.Today
            });
        }

        if (detail is GrantFilePhaseDetail.IlgiIletildi or GrantFilePhaseDetail.IlgiInceleniyor
            or GrantFilePhaseDetail.Hazirlaniyor)
        {
            Add(GrantFileDateKind.CallDeadline, facts.CallDeadline);
        }
        if (detail == GrantFilePhaseDetail.ItirazEdilebilir)
        {
            Add(GrantFileDateKind.AppealDeadline, facts.Decision!.AppealDeadline);
        }

        using (ConsultantScope())
        {
            if (interest != null)
            {
                // Yapılmış görüşme açık bir iş değildir; yalnız ilerideki saat yazılır.
                var slot = (await _meetingRepo.GetListAsync(m => m.GrantInterestId == interest.Id))
                    .OrderByDescending(m => m.CreationTime).FirstOrDefault()?.ConfirmedSlot;
                if (slot >= facts.Today) { Add(GrantFileDateKind.Meeting, slot); }
            }

            // Reddedilmiş ya da kapanmış dosyanın planı artık iş değildir.
            if (application != null && detail is not (GrantFilePhaseDetail.Reddedildi or GrantFilePhaseDetail.Kapandi))
            {
                foreach (var m in await _milestoneRepo.GetListAsync(m => m.GrantApplicationId == application.Id && !m.IsCompleted))
                {
                    Add(GrantFileDateKind.Milestone, m.DueDate, m.Title);
                }
                foreach (var t in await _trancheRepo.GetListAsync(t => t.GrantApplicationId == application.Id
                                                                       && t.Status != GrantDisbursementTrancheStatus.Odendi))
                {
                    Add(GrantFileDateKind.Payment, t.DueDate, t.SequenceNo.ToString());
                }
                foreach (var r in facts.Reports.Where(r => r.Status is not (GrantReportStatus.Gonderildi or GrantReportStatus.Onaylandi)))
                {
                    Add(GrantFileDateKind.Report, r.DueDate, r.Title);
                }
                if (facts.HasProject) { Add(GrantFileDateKind.ProjectEnd, facts.ProjectEndDate); }
            }
        }
        return dates.OrderBy(d => d.Date).ToList();
    }

    private async Task<List<GrantDetailActivityDto>> GetActivitiesAsync(Guid? applicationId, Guid? interestId)
    {
        using (ConsultantScope())
        {
            // Süreç açılmadan önce dosyadaki tek hareket yazışmadır.
            if (applicationId == null)
            {
                return GrantActivityFeed.Build([], [], await _messageRepo.GetListAsync(m => m.GrantInterestId == interestId), [])
                    .Take(MaxActivityCount).ToList();
            }

            var documents = await _docRepo.GetListAsync(d => d.GrantApplicationId == applicationId);
            var documentIds = documents.Select(d => d.Id).ToList();
            var versions = await _versionRepo.GetListAsync(v => documentIds.Contains(v.DocumentId));
            var messages = await _messageRepo.GetListAsync(m => m.GrantApplicationId == applicationId);
            var activities = await _activityRepo.GetListAsync(a => a.GrantApplicationId == applicationId);

            // Danışman ataması danışmanlık ofisinin iç işidir; firmaya gösterilmez.
            if (!IsConsultant) { activities.RemoveAll(a => a.Kind == GrantActivityKind.AssignmentChanged); }

            return GrantActivityFeed.Build(documents, versions, messages, activities)
                .Take(MaxActivityCount).ToList();
        }
    }

    private async Task<(GrantApplication? Application, GrantInterest? Interest)> GetFileAsync(GrantFileKeyInput input)
    {
        using (ConsultantScope())
        {
            GrantInterest? interest = null;
            var applicationId = input.ApplicationId;
            if (applicationId == null)
            {
                var interestId = input.InterestId ?? Guid.Empty;
                interest = await _interestRepo.FirstOrDefaultAsync(i => i.Id == interestId)
                           ?? throw new EntityNotFoundException(typeof(GrantInterest), interestId);

                // Çağrıya bağlanmamış havuz fikrinin dosyası yoktur (19a).
                interest.EnsureLinked();
                applicationId = interest.GrantApplicationId;
                if (applicationId == null) { return (null, interest); }
            }

            var application = await _appRepo.FirstOrDefaultAsync(a => a.Id == applicationId)
                              ?? throw new EntityNotFoundException(typeof(GrantApplication), applicationId);
            interest ??= await _interestRepo.FirstOrDefaultAsync(i => i.GrantApplicationId == application.Id);
            return (application, interest);
        }
    }

    /// <summary>Çağrı ve program HOST kataloğundadır; firma kendi bağlamında göremez, süzgeç kapatılır.</summary>
    private async Task<(GrantCall Call, Grant Grant)> GetCatalogAsync(GrantApplication? application, GrantInterest? interest)
    {
        var callId = application?.GrantCallId ?? interest!.GrantCallId!.Value;
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(c => c.Id == callId && c.TenantId == null)
                       ?? throw new EntityNotFoundException(typeof(GrantCall), callId);
            var grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                        ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
            return (call, grant);
        }
    }

    private async Task<GrantFileFacts> GetFactsAsync(
        GrantApplication? application, GrantInterest? interest, GrantCall call)
        => application == null
            ? FactsOf(call, interest)
            : (await GetApplicationFactsAsync([application], new Dictionary<Guid, GrantCall> { [call.Id] = call }))[application.Id];

    private GrantFileFacts FactsOf(GrantCall call, GrantInterest? interest = null) => new()
    {
        Today = Clock.Now.Date,
        InterestStatus = interest?.Status,
        CallDeadline = call.Deadline
    };

    /// <summary>Başvuruların olguları, toplu okunur. Başlık ve liste bu tek okumadan beslenir; ikisi çelişmez.</summary>
    private async Task<Dictionary<Guid, GrantFileFacts>> GetApplicationFactsAsync(
        List<GrantApplication> applications, Dictionary<Guid, GrantCall> calls)
    {
        var ids = applications.Select(a => a.Id).ToList();
        var projectIds = applications.Where(a => a.ProjectId.HasValue).Select(a => a.ProjectId!.Value).ToList();
        var requirements = (await GetRequirementsAsync(calls.Values.Select(c => c.GrantId).Distinct().ToList()))
            .ToLookup(r => r.GrantId);

        using (ConsultantScope())
        {
            var projects = projectIds.Count == 0
                ? new Dictionary<Guid, Project>()
                : (await _projectRepo.GetListAsync(p => projectIds.Contains(p.Id))).ToDictionary(p => p.Id);
            var decisions = (await _decisionRepo.GetListAsync(d => ids.Contains(d.GrantApplicationId)))
                .ToLookup(d => d.GrantApplicationId);
            var reports = (await _reportRepo.GetListAsync(r => ids.Contains(r.GrantApplicationId)))
                .ToLookup(r => r.GrantApplicationId);
            var documents = (await _docRepo.GetListAsync(d => ids.Contains(d.GrantApplicationId)))
                .ToLookup(d => d.GrantApplicationId);
            var accepted = (await _activityRepo.GetListAsync(a =>
                    ids.Contains(a.GrantApplicationId) && a.Kind == GrantActivityKind.DecisionAccepted))
                .Select(a => a.GrantApplicationId).ToHashSet();

            return applications.ToDictionary(a => a.Id, application =>
            {
                var call = calls[application.GrantCallId];
                var mandatory = MandatoryDocuments(documents[application.Id].ToList(), requirements[call.GrantId]);
                var project = application.ProjectId.HasValue ? projects.GetValueOrDefault(application.ProjectId.Value) : null;
                if (application.ProjectId.HasValue && project == null)
                {
                    Logger.LogWarning("Hibe başvurusunun projesi bulunamadı: {ApplicationId} → {ProjectId}",
                        application.Id, application.ProjectId);
                }

                return FactsOf(call) with
                {
                    HasApplication = true,
                    SubmittedAt = application.SubmittedAt,
                    Decision = decisions[application.Id].FirstOrDefault(),
                    HadPositiveDecision = accepted.Contains(application.Id),
                    HasProject = application.ProjectId.HasValue,
                    IsProjectClosed = project?.Status == ProjectStatus.Closed,
                    ProjectEndDate = project?.EndDate,
                    Reports = reports[application.Id].ToList(),
                    MissingFirmDocuments = mandatory.Count(d => IsWaitingOnFirm(d.Party, d.Status)),
                    MissingConsultantDocuments = mandatory.Count(d =>
                        d.Status != GrantDocumentStatus.Onaylandi && !IsWaitingOnFirm(d.Party, d.Status))
                };
            });
        }
    }

    /// <summary>Firma yükleyince sıra incelemeye, yani danışmana geçer.</summary>
    private static bool IsWaitingOnFirm(GrantPartyRole party, GrantDocumentStatus status) =>
        party != GrantPartyRole.Danisman
        && status is GrantDocumentStatus.Bekleniyor or GrantDocumentStatus.RevizyonIstendi;

    /// <summary>
    /// Zorunlu evrakın durumu. Kontrol listesi ilk açılışta doğar (GrantDocumentChecklistManager);
    /// burada YAZILMAZ: başlık, Belgeler sayfasıyla aynı anda okunur ve iki istek aynı satırı iki kez
    /// eklerdi. Listeye henüz girmemiş evrak "bekleniyor" sayılır.
    /// </summary>
    private async Task<List<(GrantPartyRole Party, GrantDocumentStatus Status)>> GetMandatoryDocumentsAsync(
        Guid applicationId, Guid grantId)
    {
        List<GrantApplicationDocument> documents;
        using (ConsultantScope())
        {
            documents = await _docRepo.GetListAsync(d => d.GrantApplicationId == applicationId);
        }

        return MandatoryDocuments(documents, await GetRequirementsAsync([grantId]));
    }

    private static List<(GrantPartyRole Party, GrantDocumentStatus Status)> MandatoryDocuments(
        List<GrantApplicationDocument> documents, IEnumerable<GrantDocumentRequirement> requirements)
    {
        return documents
            .Where(d => d.Obligation == GrantDocumentObligation.Zorunlu)
            .Select(d => (d.UploaderParty, d.Status))
            .Concat(GrantDocumentChecklistManager.FindMissing(documents, requirements.ToList())
                .Where(r => r.Obligation == GrantDocumentObligation.Zorunlu)
                .Select(r => (r.UploaderParty, GrantDocumentStatus.Bekleniyor)))
            .ToList();
    }

    private async Task<List<GrantDocumentRequirement>> GetRequirementsAsync(List<Guid> grantIds)
    {
        using (_mtFilter.Disable())
        {
            return (await _requirementRepo.GetListAsync(r => grantIds.Contains(r.GrantId) && r.TenantId == null))
                .OrderBy(r => r.Order).ToList();
        }
    }
}
