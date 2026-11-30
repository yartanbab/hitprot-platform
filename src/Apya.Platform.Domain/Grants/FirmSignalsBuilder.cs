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
        IDataFilter dataFilter,
        ICurrentTenant currentTenant)
    {
        _tenantProfileRepo = tenantProfileRepo;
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
        }
        return signals;
    }
}
