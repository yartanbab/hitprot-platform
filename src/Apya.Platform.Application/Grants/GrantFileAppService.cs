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
        _displayNames = displayNames;
        _mtFilter = mtFilter;
    }

    private bool IsConsultant => CurrentTenant.Id == null;

    private IDisposable? ConsultantScope() => IsConsultant ? _mtFilter.Disable() : null;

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
        return new GrantFileRecordDto
        {
            SubmittedAt = application.SubmittedAt,
            CallDeadline = call.Deadline,
            HasPackage = !application.PackageStoredFileName.IsNullOrWhiteSpace(),
            PackageCreatedAt = application.PackageCreatedAt,
            MissingDocumentCount = documents.Count(d => d.Status != GrantDocumentStatus.Onaylandi),
            CanDeclare = application.SubmittedAt == null
                         && await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant)
        };
    }

    public async Task<List<GrantFileRequirementDto>> GetRequirementsAsync(GrantFileKeyInput input)
    {
        var (application, interest) = await GetFileAsync(input);
        var (_, grant) = await GetCatalogAsync(application, interest);

        return (await GetRequirementsAsync(grant.Id))
            .Select(r => new GrantFileRequirementDto
            {
                Name = r.Name, Obligation = r.Obligation, UploaderParty = r.UploaderParty
            }).ToList();
    }

    // ------------------------------------------------------------------ yardımcılar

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
    {
        var facts = new GrantFileFacts
        {
            Today = Clock.Now.Date,
            InterestStatus = interest?.Status,
            CallDeadline = call.Deadline
        };
        if (application == null) { return facts; }

        var documents = await GetMandatoryDocumentsAsync(application.Id, call.GrantId);
        using (ConsultantScope())
        {
            Project? project = null;
            if (application.ProjectId is { } projectId)
            {
                project = await _projectRepo.FirstOrDefaultAsync(p => p.Id == projectId);
                if (project == null)
                {
                    Logger.LogWarning("Hibe başvurusunun projesi bulunamadı: {ApplicationId} → {ProjectId}",
                        application.Id, projectId);
                }
            }

            return facts with
            {
                HasApplication = true,
                SubmittedAt = application.SubmittedAt,
                Decision = await _decisionRepo.FirstOrDefaultAsync(d => d.GrantApplicationId == application.Id),
                HasProject = application.ProjectId.HasValue,
                IsProjectClosed = project?.Status == ProjectStatus.Closed,
                ProjectEndDate = project?.EndDate,
                Reports = await _reportRepo.GetListAsync(r => r.GrantApplicationId == application.Id),
                MissingFirmDocuments = documents.Count(d => IsWaitingOnFirm(d.Party, d.Status)),
                MissingConsultantDocuments = documents.Count(d =>
                    d.Status != GrantDocumentStatus.Onaylandi && !IsWaitingOnFirm(d.Party, d.Status))
            };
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

        var known = documents.Where(d => d.RequirementId.HasValue).Select(d => d.RequirementId!.Value).ToHashSet();
        return documents
            .Where(d => d.Obligation == GrantDocumentObligation.Zorunlu)
            .Select(d => (d.UploaderParty, d.Status))
            .Concat((await GetRequirementsAsync(grantId))
                .Where(r => r.Obligation == GrantDocumentObligation.Zorunlu && !known.Contains(r.Id))
                .Select(r => (r.UploaderParty, GrantDocumentStatus.Bekleniyor)))
            .ToList();
    }

    private async Task<List<GrantDocumentRequirement>> GetRequirementsAsync(Guid grantId)
    {
        using (_mtFilter.Disable())
        {
            return (await _requirementRepo.GetListAsync(r => r.GrantId == grantId && r.TenantId == null))
                .OrderBy(r => r.Order).ToList();
        }
    }
}
