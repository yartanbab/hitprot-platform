using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Tenants;

namespace Apya.Platform.Grants;

/// <summary>
/// Program künyesi. Katalog host verisidir: firma okurken kiracı süzgeci kapatılır ve
/// <c>TenantId == null</c> koşulu elle konur; firmanın KENDİ kayıtları süzgeç açıkken okunur.
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantProgramProfileAppService : PlatformAppService, IGrantProgramProfileAppService
{
    private static readonly StringComparer TurkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly IRepository<GrantEligibleCostItem, Guid> _costItemRepo;
    private readonly IRepository<GrantDocumentRequirement, Guid> _documentRepo;
    private readonly IRepository<GrantStageTemplate, Guid> _templateRepo;
    private readonly IRepository<GrantStageTemplateStep, Guid> _stepRepo;
    private readonly IRepository<GrantApplication, Guid> _applicationRepo;
    private readonly IRepository<GrantInterest, Guid> _interestRepo;
    private readonly IRepository<GrantIssuerSystem, Guid> _issuerSystemRepo;
    private readonly IRepository<GrantProgramSystem, Guid> _programSystemRepo;
    private readonly IRepository<GrantProgramFile, Guid> _programFileRepo;
    private readonly IRepository<GrantReportRule, Guid> _reportRuleRepo;
    private readonly TenantDisplayNameResolver _displayNames;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantProgramProfileAppService(
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        IRepository<GrantEligibleCostItem, Guid> costItemRepo,
        IRepository<GrantDocumentRequirement, Guid> documentRepo,
        IRepository<GrantStageTemplate, Guid> templateRepo,
        IRepository<GrantStageTemplateStep, Guid> stepRepo,
        IRepository<GrantApplication, Guid> applicationRepo,
        IRepository<GrantInterest, Guid> interestRepo,
        IRepository<GrantIssuerSystem, Guid> issuerSystemRepo,
        IRepository<GrantProgramSystem, Guid> programSystemRepo,
        IRepository<GrantProgramFile, Guid> programFileRepo,
        IRepository<GrantReportRule, Guid> reportRuleRepo,
        TenantDisplayNameResolver displayNames,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _grantRepo = grantRepo;
        _callRepo = callRepo;
        _criteriaRepo = criteriaRepo;
        _costItemRepo = costItemRepo;
        _documentRepo = documentRepo;
        _templateRepo = templateRepo;
        _stepRepo = stepRepo;
        _applicationRepo = applicationRepo;
        _interestRepo = interestRepo;
        _issuerSystemRepo = issuerSystemRepo;
        _programSystemRepo = programSystemRepo;
        _programFileRepo = programFileRepo;
        _reportRuleRepo = reportRuleRepo;
        _displayNames = displayNames;
        _mtFilter = mtFilter;
    }

    public async Task<GrantProgramProfileDto> GetAsync(Guid id)
    {
        var isHost = CurrentTenant.Id == null;
        var canEdit = isHost
                      && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Edit)
                      && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.ManageCatalog);

        Grant grant;
        List<GrantCall> calls;
        using (_mtFilter.Disable())
        {
            grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == id && g.TenantId == null)
                    ?? throw new EntityNotFoundException(typeof(Grant), id);
            calls = await _callRepo.GetListAsync(c => c.GrantId == id && c.TenantId == null);
        }

        var open = calls.Where(c => c.IsOpenOn(Clock.Now)).OrderBy(c => c.Deadline ?? DateTime.MaxValue).FirstOrDefault();
        if (!isHost)
        {
            // Kapanmış dönemin dosyası sürerken danışan künyeyi okumaya devam eder; taslak dönemi hiç görmez.
            if (open == null && !await HasOwnFileAsync(calls.Select(c => c.Id).ToList()))
            {
                throw new EntityNotFoundException(typeof(Grant), id);
            }
            calls.RemoveAll(c => c.Status == GrantCallStatus.Taslak);
        }

        var dto = new GrantProgramProfileDto
        {
            GrantId = grant.Id,
            Name = grant.Name,
            Issuer = grant.Issuer,
            IssuerId = isHost ? grant.IssuerId : null,
            Description = grant.Description,
            SourceUrl = grant.SourceUrl,
            OpenPeriod = open?.Period,
            CanEdit = canEdit,
            SupportRatePercent = grant.SupportRatePercent,
            SupportRateUnspecified = grant.SupportRateUnspecified,
            MinAmount = grant.MinAmount,
            MaxAmount = grant.MaxAmount,
            Currency = grant.Currency,
            ProjectDurationMonths = grant.ProjectDurationMonths,
            ProjectDurationUnspecified = grant.ProjectDurationUnspecified,
            HasAdvancePayment = grant.HasAdvancePayment,
            RequiresGuaranteeLetter = grant.RequiresGuaranteeLetter,
            EligibleApplicantTypes = grant.EligibleApplicantTypes,
            ClosedToPlatformApplicants = grant.ClosedToPlatformApplicants,
            GeographicScope = grant.GeographicScope,
            Periods = calls
                .OrderByDescending(c => c.Deadline ?? c.OpenDate ?? c.CreationTime)
                .Select(c => new GrantProgramPeriodDto
                {
                    GrantCallId = c.Id,
                    Period = c.Period,
                    Status = c.Status,
                    OpenDate = c.OpenDate,
                    Deadline = c.Deadline
                }).ToList()
        };

        using (_mtFilter.Disable())
        {
            var tags = await _criteriaRepo.GetListAsync(t => t.GrantId == id && t.TenantId == null);
            dto.Provinces = ValuesOf(tags, GrantCriteriaKind.Bolge);
            dto.Sectors = ValuesOf(tags, GrantCriteriaKind.Sektor);

            dto.Documents = (await _documentRepo.GetListAsync(d => d.GrantId == id && d.TenantId == null))
                .OrderBy(d => d.Order)
                .Select(d => new GrantDocumentRequirementDto
                {
                    Order = d.Order,
                    Name = d.Name,
                    Obligation = d.Obligation,
                    UploaderParty = d.UploaderParty,
                    RequiresESignature = d.RequiresESignature,
                    RequiresWetSignature = d.RequiresWetSignature,
                    RequiresStamp = d.RequiresStamp
                }).ToList();
            dto.CostItems = ObjectMapper.Map<List<GrantEligibleCostItem>, List<GrantEligibleCostItemDto>>(
                (await _costItemRepo.GetListAsync(c => c.GrantId == id && c.TenantId == null))
                    .OrderBy(c => c.Kind).ToList());

            var systems = GrantSystemResolver.Resolve(
                await _issuerSystemRepo.GetListAsync(s => s.IssuerId == grant.IssuerId && s.TenantId == null),
                await _programSystemRepo.GetListAsync(s => s.GrantId == id && s.TenantId == null));
            dto.Systems = ObjectMapper.Map<List<GrantSystem>, List<GrantSystemDto>>(systems);

            dto.Files = ObjectMapper.Map<List<GrantProgramFile>, List<GrantProgramFileDto>>(
                (await _programFileRepo.GetListAsync(f => f.GrantId == id && f.TenantId == null && f.IsCurrent))
                    .OrderBy(f => f.Phase).ThenBy(f => f.Name, TurkishOrder).ToList());

            var fileBySeries = dto.Files.ToDictionary(f => f.SeriesId);
            dto.ReportRules = (await _reportRuleRepo.GetListAsync(r => r.GrantId == id && r.TenantId == null))
                .OrderBy(r => r.Order)
                .Select(r =>
                {
                    var template = r.TemplateFileSeriesId is { } series ? fileBySeries.GetValueOrDefault(series) : null;
                    return new GrantReportRuleDto
                    {
                        Id = r.Id,
                        Name = r.Name,
                        Anchor = r.Anchor,
                        OffsetMonths = r.OffsetMonths,
                        OffsetDays = r.OffsetDays,
                        RepeatMonths = r.RepeatMonths,
                        TemplateFileSeriesId = r.TemplateFileSeriesId,
                        TemplateFileId = template?.Id,
                        TemplateName = template?.Name
                    };
                }).ToList();

            var steps = new List<GrantStageTemplateStep>();
            if (grant.StageTemplateId is { } templateId)
            {
                dto.StageTemplateName = (await _templateRepo.FindAsync(templateId))?.Name;
                steps = (await _stepRepo.GetListAsync(s => s.StageTemplateId == templateId)).OrderBy(s => s.Order).ToList();
                dto.Steps = steps.Select(s =>
                {
                    var system = s.SystemPurpose == null ? null : systems.FirstOrDefault(x => x.Purpose == s.SystemPurpose);
                    return new GrantProgramStepDto
                    {
                        Id = s.Id,
                        Phase = s.FilePhase,
                        Name = s.Name,
                        Note = s.Note,
                        Owner = s.Owner,
                        SystemPurpose = s.SystemPurpose,
                        SystemName = system?.Name,
                        SystemUrl = system?.Url,
                        RequiresEvidence = s.RequiresEvidence,
                        RequiredDocumentsNote = s.RequiredDocumentsNote,
                        CompletionCondition = s.CompletionCondition
                    };
                }).ToList();
                if (isHost)
                {
                    dto.StageTemplateProgramCount = await _grantRepo.CountAsync(g => g.StageTemplateId == templateId && g.TenantId == null);
                }
            }

            if (isHost)
            {
                dto.Gaps = GrantProgramGapFinder
                    .Find(grant, tags.Count, steps.Select(s => s.FilePhase), dto.Documents.Count, dto.CostItems.Count,
                        systems.Select(s => s.Purpose), dto.ReportRules.Where(r => r.TemplateFileId == null).Select(r => r.Name))
                    .Select(g => new GrantProgramGapDto
                    {
                        Kind = g.Kind, Field = g.Field, Phase = g.Phase, Purpose = g.Purpose, ReportName = g.ReportName
                    })
                    .ToList();
            }
        }

        // Dosyalar kiracılara aittir; sayı, Hibe dosyaları listesini açabilen kullanıcıya gösterilir.
        if (isHost && await AuthorizationService.IsGrantedAsync(PlatformPermissions.Grants.Edit))
        {
            dto.FileCount = await CountFilesAsync(calls.Select(c => c.Id).ToList());
        }
        return dto;
    }

    public async Task<List<GrantProgramListItemDto>> GetListAsync()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Program listesi yalnızca host bağlamında okunabilir.");
        }

        var grants = await _grantRepo.GetListAsync(g => g.TenantId == null);
        var openByGrant = (await _callRepo.GetListAsync(c => c.TenantId == null && c.Status == GrantCallStatus.Acik))
            .Where(c => c.IsOpenOn(Clock.Now))
            .GroupBy(c => c.GrantId)
            .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Deadline ?? DateTime.MaxValue).First());
        var tagCounts = (await _criteriaRepo.GetListAsync(t => t.TenantId == null)).CountBy(t => t.GrantId).ToDictionary();
        var documentCounts = (await _documentRepo.GetListAsync(d => d.TenantId == null)).CountBy(d => d.GrantId).ToDictionary();
        var costCounts = (await _costItemRepo.GetListAsync(c => c.TenantId == null)).CountBy(c => c.GrantId).ToDictionary();
        var issuerSystems = (await _issuerSystemRepo.GetListAsync()).ToLookup(s => s.IssuerId, s => s.Purpose);
        var programSystems = (await _programSystemRepo.GetListAsync()).ToLookup(s => s.GrantId, s => s.Purpose);
        var phasesByTemplate = (await _stepRepo.GetListAsync()).ToLookup(s => s.StageTemplateId, s => s.FilePhase);
        var currentFiles = (await _programFileRepo.GetListAsync(f => f.TenantId == null && f.IsCurrent))
            .Select(f => (f.GrantId, f.SeriesId)).ToHashSet();
        var untemplatedReports = (await _reportRuleRepo.GetListAsync(r => r.TenantId == null))
            .Where(r => r.TemplateFileSeriesId is not { } series || !currentFiles.Contains((r.GrantId, series)))
            .ToLookup(r => r.GrantId, r => r.Name);

        return grants.Select(grant =>
            {
                var open = openByGrant.GetValueOrDefault(grant.Id);
                return new GrantProgramListItemDto
                {
                    GrantId = grant.Id,
                    Name = grant.Name,
                    Issuer = grant.Issuer.Trim(),
                    IssuerId = grant.IssuerId,
                    OpenPeriod = open?.Period,
                    Deadline = open?.Deadline,
                    GapCount = GrantProgramGapFinder.Find(
                        grant,
                        tagCounts.GetValueOrDefault(grant.Id),
                        phasesByTemplate[grant.StageTemplateId ?? Guid.Empty],
                        documentCounts.GetValueOrDefault(grant.Id),
                        costCounts.GetValueOrDefault(grant.Id),
                        issuerSystems[grant.IssuerId ?? Guid.Empty].Concat(programSystems[grant.Id]),
                        untemplatedReports[grant.Id]).Count
                };
            })
            .OrderBy(p => p.Issuer, TurkishOrder)
            .ThenBy(p => p.Name, TurkishOrder)
            .ToList();
    }

    private static List<string> ValuesOf(IEnumerable<GrantCriteriaTag> tags, GrantCriteriaKind kind) => tags
        .Where(t => t.Kind == kind).Select(t => t.Value).OrderBy(v => v, TurkishOrder).ToList();

    /// <summary>Kiracı süzgeci AÇIK: yalnız firmanın kendi başvurusu ve ilgisi sayılır.</summary>
    private async Task<bool> HasOwnFileAsync(List<Guid> callIds) =>
        await _applicationRepo.AnyAsync(a => callIds.Contains(a.GrantCallId))
        || await _interestRepo.AnyAsync(i => i.GrantCallId != null && callIds.Contains(i.GrantCallId.Value));

    /// <summary>Hibe dosyaları listesiyle aynı sayım: başvurular ve başvuruya dönmemiş ilgiler, silinmiş firma hariç.</summary>
    private async Task<int> CountFilesAsync(List<Guid> callIds)
    {
        using (_mtFilter.Disable())
        {
            var applications = (await _applicationRepo.GetListAsync(a => a.TenantId != null && callIds.Contains(a.GrantCallId)))
                .Select(a => (TenantId: a.TenantId!.Value, a.GrantCallId)).ToList();
            var covered = applications.ToHashSet();
            var interests = (await _interestRepo.GetListAsync(i => i.TenantId != null && i.GrantCallId != null
                    && i.GrantApplicationId == null && callIds.Contains(i.GrantCallId.Value)))
                .Select(i => (TenantId: i.TenantId!.Value, GrantCallId: i.GrantCallId!.Value))
                .Distinct().Where(i => !covered.Contains(i));

            var files = applications.Concat(interests).ToList();
            var firms = await _displayNames.GetManyAsync(files.Select(f => f.TenantId));
            return files.Count(f => firms.ContainsKey(f.TenantId));
        }
    }
}
