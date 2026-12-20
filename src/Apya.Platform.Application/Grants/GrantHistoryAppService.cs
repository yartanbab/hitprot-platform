using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>Program geçmişi. Kural <see cref="GrantHistoryManager"/> ve <see cref="GrantHistorySuggestions"/>'tadır.</summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class GrantHistoryAppService : PlatformAppService, IGrantHistoryAppService
{
    private static readonly StringComparer TurkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), ignoreCase: true);

    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantHistoryImport, Guid> _importRepo;
    private readonly IRepository<GrantHistoryProgram, Guid> _programRepo;
    private readonly IRepository<GrantHistoryPeriod, Guid> _periodRepo;
    private readonly IRepository<GrantHistoryTypeCount, Guid> _countRepo;
    private readonly IRepository<GrantHistoryLink, Guid> _linkRepo;
    private readonly GrantHistoryManager _history;

    public GrantHistoryAppService(
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantHistoryImport, Guid> importRepo,
        IRepository<GrantHistoryProgram, Guid> programRepo,
        IRepository<GrantHistoryPeriod, Guid> periodRepo,
        IRepository<GrantHistoryTypeCount, Guid> countRepo,
        IRepository<GrantHistoryLink, Guid> linkRepo,
        GrantHistoryManager history)
    {
        _grantRepo = grantRepo;
        _importRepo = importRepo;
        _programRepo = programRepo;
        _periodRepo = periodRepo;
        _countRepo = countRepo;
        _linkRepo = linkRepo;
        _history = history;
    }

    public async Task<GrantHistoryBoardDto> GetBoardAsync()
    {
        EnsureHostContext();

        var programs = (await _programRepo.GetListAsync(p => p.IsCurrent)).ToDictionary(p => p.Id);
        var links = (await _linkRepo.GetListAsync()).ToDictionary(l => l.GrantId);
        var grants = await _grantRepo.GetListAsync(g => g.TenantId == null);
        var matcher = new GrantHistoryNameMatcher(programs.Values);

        var programByPeriod = (await _periodRepo.GetListAsync(p => p.CountsInTotal)).ToDictionary(p => p.Id, p => p.ProgramId);
        var winners = (await _countRepo.GetListAsync()).Where(c => programByPeriod.ContainsKey(c.PeriodId))
            .GroupBy(c => programByPeriod[c.PeriodId]).ToDictionary(g => g.Key, g => g.Sum(c => c.Count));

        return new GrantHistoryBoardDto
        {
            Imports = ObjectMapper.Map<List<GrantHistoryImport>, List<GrantHistoryImportDto>>(
                (await _importRepo.GetListAsync()).OrderByDescending(i => i.CreationTime).ToList()),
            Programs = programs.Values
                .OrderBy(p => p.Name, TurkishOrder)
                .Select(p => new GrantHistoryProgramDto
                {
                    Id = p.Id, Name = p.Name, Funder = p.Funder, Evidence = p.Evidence, WinnerCount = winners.GetValueOrDefault(p.Id)
                }).ToList(),
            Matches = grants
                .OrderBy(g => g.Issuer, TurkishOrder).ThenBy(g => g.Name, TurkishOrder)
                .Select(grant =>
                {
                    var link = links.GetValueOrDefault(grant.Id);
                    var source = link?.HistoryProgramId is { } id ? programs.GetValueOrDefault(id) : null;
                    return new GrantHistoryMatchDto
                    {
                        GrantId = grant.Id,
                        Name = grant.Name,
                        Issuer = grant.Issuer,
                        State = link == null ? GrantHistoryLinkState.Bekliyor
                            : link.HistoryProgramId == null ? GrantHistoryLinkState.KarsiligiYok
                            : source == null ? GrantHistoryLinkState.KaynakCikti
                            : GrantHistoryLinkState.Eslendi,
                        HistoryProgramId = link == null ? matcher.FindBest(grant.Name, grant.Issuer)?.Id : source?.Id,
                        SuggestionCount = source == null ? 0 : OpenSuggestions(grant, source, link!).Count
                    };
                }).ToList()
        };
    }

    public async Task<GrantProgramHistoryDto?> FindForProgramAsync(Guid grantId)
    {
        EnsureHostContext();
        if (await _history.FindSummaryAsync(grantId) is not { } summary) { return null; }

        var grant = await _grantRepo.GetAsync(grantId);
        var link = await _linkRepo.GetAsync(l => l.GrantId == grantId);
        return new GrantProgramHistoryDto
        {
            ProgramName = summary.Program.Name,
            Funder = summary.Program.Funder,
            IsShownToFirms = summary.IsPresentable,
            Summary = ToDto(summary),
            Suggestions = OpenSuggestions(grant, summary.Program, link).Select(s => new GrantHistorySuggestionDto
            {
                Field = s.Field,
                Number = s.Number,
                Currency = s.Currency,
                Note = s.Field == GrantHistoryField.Consortium ? summary.Program.PartnershipNote : null,
                TypeKeys = s.Field switch
                {
                    GrantHistoryField.ApplicantTypes =>
                        OrganizationTypeExtensions.TypesIn(s.Mask).Select(t => "Grants:OrgType:" + t).ToList(),
                    GrantHistoryField.ExternalApplicantTypes => Enum.GetValues<ExternalApplicantType>()
                        .Where(t => (s.Mask & t.ToMaskBit()) != 0).Select(t => "Grants:ExternalApplicant:" + t).ToList(),
                    _ => new List<string>()
                }
            }).ToList()
        };
    }

    // Dosyayı eşleme sayfasının işleyicisi okur; birkaç MB'lık gövde için ayrı API ucu açılmaz.
    [RemoteService(false)]
    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantHistoryImportDto> ImportAsync(ImportGrantHistoryInput input)
    {
        EnsureHostContext();
        return ObjectMapper.Map<GrantHistoryImport, GrantHistoryImportDto>(await _history.ImportAsync(input.FileName, input.Json));
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task LinkAsync(Guid grantId, Guid historyProgramId)
    {
        EnsureHostContext();
        await _grantRepo.GetAsync(grantId);
        await _history.LinkAsync(grantId, historyProgramId);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task MarkNoMatchAsync(Guid grantId)
    {
        EnsureHostContext();
        await _grantRepo.GetAsync(grantId);
        await _history.LinkAsync(grantId, null);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task UnlinkAsync(Guid grantId)
    {
        EnsureHostContext();
        await _linkRepo.DeleteAsync(l => l.GrantId == grantId);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task ApplySuggestionAsync(Guid grantId, GrantHistoryField field)
    {
        EnsureHostContext();
        var (grant, link, source) = await GetLinkedAsync(grantId);
        if (OpenSuggestions(grant, source, link).FirstOrDefault(s => s.Field == field) is not { } suggestion) { return; }

        GrantHistorySuggestions.Apply(grant, suggestion);
        await _grantRepo.UpdateAsync(grant);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task DismissSuggestionAsync(Guid grantId, GrantHistoryField field)
    {
        EnsureHostContext();
        var link = await _linkRepo.GetAsync(l => l.GrantId == grantId);
        link.Dismiss(field);
        await _linkRepo.UpdateAsync(link);
    }

    internal static GrantWinnerHistoryDto ToDto(GrantHistorySummary summary) => new()
    {
        WinnerCount = summary.WinnerCount,
        PeriodCount = summary.PeriodCount,
        FirstYear = summary.FirstYear,
        LastYear = summary.LastYear,
        Evidence = summary.Program.Evidence,
        IsSingleTypeRule = summary.Program.IsSingleTypeRule,
        Shares = summary.Shares
            .Select(s => new GrantHistoryShareDto { Group = s.Group, Count = s.Count, Percent = s.Percent }).ToList(),
        AverageAmount = summary.AverageAmount,
        Currency = summary.Program.Currency,
        SourceUrls = summary.SourceUrls
    };

    private async Task<(Grant Grant, GrantHistoryLink Link, GrantHistoryProgram Source)> GetLinkedAsync(Guid grantId)
    {
        var link = await _linkRepo.GetAsync(l => l.GrantId == grantId);
        if (link.HistoryProgramId is not { } sourceId)
        {
            throw new EntityNotFoundException(typeof(GrantHistoryProgram));
        }
        return (await _grantRepo.GetAsync(grantId), link, await _programRepo.GetAsync(sourceId));
    }

    private static List<GrantHistorySuggestion> OpenSuggestions(Grant grant, GrantHistoryProgram source, GrantHistoryLink link)
    {
        var dismissed = link.GetDismissed();
        return GrantHistorySuggestions.Find(grant, source).Where(s => !dismissed.Contains(s.Field)).ToList();
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Program geçmişine yalnızca host bağlamında erişilebilir.");
        }
    }
}
