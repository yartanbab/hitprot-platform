using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;
using Apya.Platform.Projects;
using Apya.Platform.Tenants;

namespace Apya.Platform.Grants;

/// <summary>
/// Belirli bir tenant için <see cref="FirmSignals"/> toplar (profil + proje geçmişi).
/// Hem tenant kendi önerisini hesaplarken (GrantRecommendationAppService, kendi CurrentTenant.Id'si)
/// hem host toplu hedeflemede (GrantHostDispatchAppService, sırayla her tenantId için) kullanılır —
/// <see cref="ICurrentTenant.Change"/> ile bağlam geçici değiştirilir (idiom: TenantUserLimitHandler).
/// </summary>
public class FirmSignalsBuilder : DomainService
{
    private readonly IRepository<FirmProfile, Guid> _profileRepo;
    private readonly IRepository<FirmProfileTag, Guid> _profileTagRepo;
    private readonly IRepository<Project, Guid> _projectRepo;
    private readonly IRepository<ProjectCategoryDefinition, Guid> _categoryRepo;
    private readonly IRepository<FirmParameterDefinition, Guid> _parameterDefinitionRepo;
    private readonly IRepository<FirmParameterValue, Guid> _parameterValueRepo;
    private readonly IRepository<TenantProfile, Guid> _tenantProfileRepo;
    private readonly IRepository<GrantRecommendationEvent, Guid> _recommendationEventRepo;
    private readonly IRepository<GrantInterest, Guid> _interestRepo;
    private readonly IRepository<GrantBookmark, Guid> _bookmarkRepo;
    private readonly IRepository<GrantApplication, Guid> _applicationRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentTenant _currentTenant;

    public FirmSignalsBuilder(
        IRepository<FirmProfile, Guid> profileRepo,
        IRepository<FirmProfileTag, Guid> profileTagRepo,
        IRepository<Project, Guid> projectRepo,
        IRepository<ProjectCategoryDefinition, Guid> categoryRepo,
        IRepository<FirmParameterDefinition, Guid> parameterDefinitionRepo,
        IRepository<FirmParameterValue, Guid> parameterValueRepo,
        IRepository<TenantProfile, Guid> tenantProfileRepo,
        IRepository<GrantRecommendationEvent, Guid> recommendationEventRepo,
        IRepository<GrantInterest, Guid> interestRepo,
        IRepository<GrantBookmark, Guid> bookmarkRepo,
        IRepository<GrantApplication, Guid> applicationRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        IDataFilter dataFilter,
        ICurrentTenant currentTenant)
    {
        _tenantProfileRepo = tenantProfileRepo;
        _recommendationEventRepo = recommendationEventRepo;
        _interestRepo = interestRepo;
        _bookmarkRepo = bookmarkRepo;
        _applicationRepo = applicationRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _criteriaRepo = criteriaRepo;
        _profileRepo = profileRepo;
        _profileTagRepo = profileTagRepo;
        _projectRepo = projectRepo;
        _categoryRepo = categoryRepo;
        _parameterDefinitionRepo = parameterDefinitionRepo;
        _parameterValueRepo = parameterValueRepo;
        _dataFilter = dataFilter;
        _currentTenant = currentTenant;
    }

    public async Task<FirmSignals> BuildAsync(Guid? tenantId)
    {
        var signals = new FirmSignals();
        // Danışman uçları süzgeci kapatmış olabilir; kapalı kalırsa bütün firmaların verisi karışır.
        using (_dataFilter.Enable<IMultiTenant>())
        using (_currentTenant.Change(tenantId))
        {
            var profile = await _profileRepo.FirstOrDefaultAsync();
            if (profile != null)
            {
                signals.Type = profile.Type;
                signals.Size = profile.Size;
                signals.FoundedOn = profile.FoundedOn;
                signals.StaffCount = profile.EffectiveStaffCount;
                signals.RdStaffCount = profile.RdStaffCount;
                signals.AnnualRevenue = profile.AnnualRevenue;
                signals.Trl = profile.Trl;
                signals.HasConsortiumPartner = profile.HasConsortiumPartner;
                var ptags = await _profileTagRepo.GetListAsync(t => t.FirmProfileId == profile.Id);
                signals.Tags = ptags.Select(t => new FirmSignalTag(t.Kind, t.Value)).ToList();
            }
            else
            {
                // Hibe profili kaydedilmemiş kurum sessizce Şirket sayılmasın: tür kurum
                // profilinden çözülür; karşılığı yoksa (kamu, "Diğer", profil yok) bilinmiyor.
                var tenantProfile = tenantId == null
                    ? null
                    : await _tenantProfileRepo.FirstOrDefaultAsync(p => p.TenantId == tenantId.Value);
                var resolved = tenantProfile?.CompanyType.TryToOrganizationType();
                signals.Type = resolved ?? OrganizationType.Sirket;
                signals.IsTypeKnown = resolved.HasValue;
            }

            // Elle girilen parametreler: yalnız bu kurumun satırları (kiracı süzgeci açık).
            var parameterValues = await _parameterValueRepo.GetListAsync();
            if (parameterValues.Count > 0)
            {
                var definitionIds = parameterValues.Select(v => v.DefinitionId).ToList();
                var definitions = (await _parameterDefinitionRepo.GetListAsync(d => definitionIds.Contains(d.Id)))
                    .ToDictionary(d => d.Id);
                var today = Clock.Now.Date;
                signals.Parameters = parameterValues
                    .Where(v => definitions.ContainsKey(v.DefinitionId))
                    .ToDictionary(
                        v => v.DefinitionId,
                        v => new FirmSignalParameter(
                            v.ValueNumber,
                            definitions[v.DefinitionId].DataType == FirmParameterDataType.MultiSelect ? null : v.ValueText,
                            v.ValueBool,
                            v.GetChoices(definitions[v.DefinitionId]),
                            v.IsStale(definitions[v.DefinitionId], today)));
            }

            var projects = await _projectRepo.GetListAsync();
            var budgeted = projects.Where(p => p.TotalBudget > 0).ToList();
            // APYA'da bütçeli proje yoksa kurumun APYA dışında yürüttüğü destekli projelerin ortalaması
            // (kayıt listesinden hesaplanır). Süresi dolmuş değer kullanılmaz.
            signals.TypicalProjectBudget = budgeted.Count > 0
                ? budgeted.Average(p => p.TotalBudget)
                : signals.Parameters.TryGetValue(FirmParameterCatalog.AverageSupportedProjectBudgetId, out var external)
                  && !external.IsStale && external.Number > 0
                    ? external.Number
                    : null;
            // Davranış ekseni kategori TANIMINDAKİ SystemKey'dir; kullanıcının kendi
            // eklediği kategorilerde null olur ve baskın kategori hesabına girmez.
            // Sistem kayıtları global (TenantId null) — kiracı bağlamında ABP'nin
            // filtresi onları eler, bu yüzden filtre kapatılarak okunur.
            Dictionary<Guid, ProjectCategory> systemKeys;
            using (_dataFilter.Disable<IMultiTenant>())
            {
                systemKeys = (await _categoryRepo.GetListAsync(c => c.SystemKey != null))
                    .ToDictionary(c => c.Id, c => c.SystemKey!.Value);
            }
            var keyed = projects.Where(p => systemKeys.ContainsKey(p.CategoryId)).ToList();
            signals.DominantCategory = keyed.Count == 0
                ? null
                : keyed.GroupBy(p => systemKeys[p.CategoryId])
                    .OrderByDescending(g => g.Count())
                    .ThenBy(g => g.Key)
                    .First().Key;
            signals.ActiveProjectCount = projects.Count(p => p.EndDate == null || p.EndDate.Value.Date >= DateTime.Now.Date);
            signals.Reactions = await ReactionsAsync();
        }
        return signals;
    }

    /// <summary>Tepkilerin sayıldığı süre: eski ilgi ya da kapatma bugünkü önerileri oynatmaz.</summary>
    public const int ReactionWindowDays = 180;

    /// <summary>
    /// Kurumun (kiracı süzgeci açık) son <see cref="ReactionWindowDays"/> gündeki tepkileri, yeniden eskiye:
    /// geri çekilmemiş ilgi talebi, firmanın kendi açtığı takip ve başvuru olumlu; çağrının SON olayı "alan dışı" gerekçeli
    /// kapatmaysa olumsuz ("Geri al" etkiyi kaldırır). Diğer kapatma gerekçeleri çağrıya özgüdür
    /// (süre, kapasite, bütçe, uygunluk) ve konu hakkında bir şey söylemez.
    /// </summary>
    private async Task<IReadOnlyList<FirmReaction>> ReactionsAsync()
    {
        var since = Clock.Now.AddDays(-ReactionWindowDays);
        var reacted = new List<(Guid CallId, bool Liked, DateTime At)>();

        reacted.AddRange((await _interestRepo.GetListAsync(i => i.GrantCallId != null && i.WithdrawnAt == null && i.CreationTime >= since))
            .Select(i => (i.GrantCallId!.Value, true, i.CreationTime)));
        // Danışmanın "Firmalara gönder" ile firma adına açtığı takip firmanın tepkisi değildir.
        reacted.AddRange((await _bookmarkRepo.GetListAsync(b => b.MarkedByUserId == null && b.CreationTime >= since))
            .Select(b => (b.GrantCallId, true, b.CreationTime)));
        reacted.AddRange((await _applicationRepo.GetListAsync(a => a.CreationTime >= since))
            .Select(a => (a.GrantCallId, true, a.CreationTime)));
        reacted.AddRange((await _recommendationEventRepo.GetListAsync())
            .GroupBy(e => e.GrantCallId)
            .Select(g => g.OrderByDescending(e => e.CreationTime).First())
            .Where(e => e.Kind == GrantRecommendationEventKind.Dismissed
                        && e.Reason == GrantDismissReason.OutOfScope
                        && e.CreationTime >= since)
            .Select(e => (e.GrantCallId, false, e.CreationTime)));

        if (reacted.Count == 0)
        {
            return new List<FirmReaction>();
        }

        // Çağrı, program ve etiketler host kataloğudur (TenantId null).
        var callIds = reacted.Select(r => r.CallId).Distinct().ToList();
        Dictionary<Guid, Guid> grantOfCall;
        Dictionary<Guid, string> grantNames;
        ILookup<Guid, string> topicsOfGrant;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            grantOfCall = (await _callRepo.GetListAsync(c => callIds.Contains(c.Id) && c.TenantId == null))
                .ToDictionary(c => c.Id, c => c.GrantId);
            var grantIds = grantOfCall.Values.Distinct().ToList();
            grantNames = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null))
                .ToDictionary(g => g.Id, g => g.Name);
            topicsOfGrant = (await _criteriaRepo.GetListAsync(t => grantIds.Contains(t.GrantId) && t.TenantId == null
                    && (t.Kind == GrantCriteriaKind.Sektor || t.Kind == GrantCriteriaKind.TematikAlan)))
                .ToLookup(t => t.GrantId, t => t.Value);
        }

        return reacted
            .Where(r => grantOfCall.TryGetValue(r.CallId, out var grantId) && grantNames.ContainsKey(grantId))
            .OrderByDescending(r => r.At)
            .Select(r => (GrantId: grantOfCall[r.CallId], r.Liked))
            .Distinct()
            .Select(r => new FirmReaction(r.Liked, r.GrantId, grantNames[r.GrantId], topicsOfGrant[r.GrantId].ToList()))
            .ToList();
    }
}
