using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;

namespace Apya.Platform.Grants;

/// <summary>
/// 1b · Hibe Parametre Formu. Programın uygunluk/finansal parametrelerini yönetir,
/// kaydedilmemiş değerlerle canlı eşleşme önizlemesi üretir ve taslak çağrıları yayına alır.
/// Katalog host verisidir — yalnız host bağlamında çalışır.
/// </summary>
[Authorize(PlatformPermissions.Grants.Edit)]
public class GrantParameterAppService : ApplicationService, IGrantParameterAppService
{
    /// <summary>Yayın için doldurulması ZORUNLU alanların anahtarları — metinleri istemci yerelleştirir.</summary>
    public const string FieldIssuer = GrantPublishRequirements.FieldIssuer;
    public const string FieldSupportRate = GrantPublishRequirements.FieldSupportRate;
    public const string FieldProjectDuration = GrantPublishRequirements.FieldProjectDuration;
    public const string FieldCriteriaTags = GrantPublishRequirements.FieldCriteriaTags;

    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _criteriaRepo;
    private readonly IRepository<GrantEligibleCostItem, Guid> _costItemRepo;
    private readonly IRepository<GrantDocumentRequirement, Guid> _documentRepo;
    private readonly IRepository<GrantStageTemplate, Guid> _templateRepo;
    private readonly IRepository<GrantStageTemplateStep, Guid> _templateStepRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<GrantDraftField, Guid> _draftFieldRepo;
    private readonly IRepository<FirmProfile, Guid> _profileRepo;
    private readonly IRepository<FirmProfileTag, Guid> _profileTagRepo;
    private readonly ITenantRepository _tenantRepo;
    private readonly GrantMatchManager _matcher;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly GrantCallAnnouncer _announcer;
    private readonly GrantIssuerManager _issuers;

    public GrantParameterAppService(
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCriteriaTag, Guid> criteriaRepo,
        IRepository<GrantEligibleCostItem, Guid> costItemRepo,
        IRepository<GrantDocumentRequirement, Guid> documentRepo,
        IRepository<GrantStageTemplate, Guid> templateRepo,
        IRepository<GrantStageTemplateStep, Guid> templateStepRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<GrantDraftField, Guid> draftFieldRepo,
        IRepository<FirmProfile, Guid> profileRepo,
        IRepository<FirmProfileTag, Guid> profileTagRepo,
        ITenantRepository tenantRepo,
        GrantMatchManager matcher,
        IDataFilter<IMultiTenant> mtFilter,
        GrantCallAnnouncer announcer,
        GrantIssuerManager issuers)
    {
        _grantRepo = grantRepo;
        _criteriaRepo = criteriaRepo;
        _costItemRepo = costItemRepo;
        _documentRepo = documentRepo;
        _templateRepo = templateRepo;
        _templateStepRepo = templateStepRepo;
        _callRepo = callRepo;
        _draftFieldRepo = draftFieldRepo;
        _profileRepo = profileRepo;
        _profileTagRepo = profileTagRepo;
        _tenantRepo = tenantRepo;
        _matcher = matcher;
        _mtFilter = mtFilter;
        _announcer = announcer;
        _issuers = issuers;
    }

    public async Task<GrantParameterDto> GetAsync(Guid id)
    {
        EnsureHostContext();
        var grant = await _grantRepo.GetAsync(id);
        return await MapAsync(grant);
    }

    // Saklanan dosya adını çağırandan alır: yalnız süreç içinden (dosyayı yazan sayfa) çağrılır.
    [RemoteService(IsEnabled = false)]
    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<string?> SetPosterAsync(Guid id, string storedFileName)
    {
        EnsureHostContext();
        var grant = await _grantRepo.GetAsync(id);
        var previous = grant.PosterFileName;

        grant.SetPoster(storedFileName);
        await _grantRepo.UpdateAsync(grant, autoSave: true);

        // Aynı dosya yeniden bağlandıysa çağıran diski silmesin.
        return string.Equals(previous, grant.PosterFileName, StringComparison.OrdinalIgnoreCase) ? null : previous;
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<string?> RemovePosterAsync(Guid id)
    {
        EnsureHostContext();
        var grant = await _grantRepo.GetAsync(id);
        var previous = grant.PosterFileName;

        grant.SetPoster(null);
        await _grantRepo.UpdateAsync(grant, autoSave: true);

        return previous;
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantParameterDto> UpdateAsync(Guid id, UpdateGrantParameterDto input)
    {
        EnsureHostContext();

        // Ters aralık entity'ye yazılmadan reddedilir (önce doğrula, sonra değiştir).
        Grant.EnsureRangesValid(
            input.MinCompanyAgeYears, input.MaxCompanyAgeYears, input.MinTrl, input.MaxTrl,
            input.MinRevenue, input.MaxRevenue, input.MinAmount, input.MaxAmount);

        var grant = await _grantRepo.GetAsync(id);
        ObjectMapper.Map(input, grant);
        grant.ClearUnspecifiedWhenValued();

        // MaxAmount kolonu NOT NULL; 0 = "üst limit yok" (ErasmusYouthCatalog seed sözleşmesi).
        // Description da NOT NULL — boş metne düşürülür.
        grant.MaxAmount ??= 0m;
        grant.Description ??= string.Empty;
        // Yeni kurum kaydı açılırsa program da veritabanına iner: zorunlu alanlar önce tamamlanır.
        await _issuers.LinkAsync(grant);

        await _grantRepo.UpdateAsync(grant, autoSave: true);
        await SyncCriteriaTagsAsync(id, input.CriteriaTags);
        await SyncCostItemsAsync(id, input.EligibleCostItems);
        await SyncDocumentRequirementsAsync(id, input.DocumentRequirements);

        return await MapAsync(grant, input.CriteriaTags, input.EligibleCostItems, input.DocumentRequirements);
    }

    public async Task<GrantMatchPreviewDto> PreviewMatchAsync(Guid id, UpdateGrantParameterDto input)
    {
        EnsureHostContext();

        // Kalıcı olmayan program: yalnız uygunluk kurallarını taşır, kaydedilmez.
        var draft = ObjectMapper.Map<UpdateGrantParameterDto, Grant>(input);

        var tenants = await _tenantRepo.GetListAsync();

        // 🔴 Filtre burada BİLEREK tüm kiracılara açılıyor: host, kataloğun kaç firmaya
        // ulaştığını sayıyor. Okunan veri kiracıya ait olduğu için TenantId == null koşulu
        // KONMAZ — konursa yalnız host satırları gelir ve sayaç daima 0 çıkar.
        List<FirmProfile> profiles;
        List<FirmProfileTag> profileTags;
        using (_mtFilter.Disable())
        {
            profiles = await _profileRepo.GetListAsync();
            profileTags = await _profileTagRepo.GetListAsync();
        }
        var profileByTenant = profiles
            .Where(p => p.TenantId.HasValue)
            .GroupBy(p => p.TenantId!.Value)
            .ToDictionary(g => g.Key, g => g.First());
        var tagsByProfile = profileTags.ToLookup(t => t.FirmProfileId);

        // Formdaki (kaydedilmemiş) il etiketleri: bölge şartı canlı önizlemeye girsin. Yalnız
        // tanınan il alınır — kural başka türü okumaz, serbest metin de varlık sınırına takılmaz.
        var draftTags = input.CriteriaTags
            .Where(t => t.Kind == GrantCriteriaKind.Bolge && TurkeyProvinces.Find(t.Value) != null)
            .Select(t => new GrantCriteriaTag(Guid.Empty, id, t.Kind, t.Value))
            .ToList();

        var today = Clock.Now.Date; // ARCH-049: tarihi eşleştiriciye çağıran geçirir.
        var evaluations = new List<GrantEligibilityResult>();
        var confirmedSizes = new List<CompanySize>();
        foreach (var tenant in tenants)
        {
            var profile = profileByTenant.GetValueOrDefault(tenant.Id);
            var signals = ToSignals(profile, tagsByProfile[profile?.Id ?? Guid.Empty]);
            var result = _matcher.Evaluate(signals, draft, draftTags, today);
            evaluations.Add(result);
            if (result.IsConfirmed && signals.Size.HasValue)
            {
                confirmedSizes.Add(signals.Size.Value);
            }
        }

        var impacts = evaluations
            .SelectMany(e => e.Rules)
            .GroupBy(r => r.Rule)
            .Select(g => new GrantRuleImpactDto
            {
                Rule = g.Key,
                EliminatedCount = g.Count(r => r.Outcome == GrantRuleOutcome.Failed),
                MissingDataCount = g.Count(r => r.Outcome == GrantRuleOutcome.Unknown)
            })
            .OrderBy(i => i.Rule)
            .ToList();

        // Tamamlanma ve yayın kapısı da buradan döner: formdaki güncel (kaydedilmemiş)
        // değerlerle hesaplanır ki sol navdaki yüzde ve Yayınla düğmesi canlı kalsın —
        // aynı kural iki yerde (sunucu + istemci) tekrarlanmasın diye.
        var draftCallCount = (int)await _callRepo.CountAsync(
            c => c.GrantId == id && c.Status == GrantCallStatus.Taslak);
        var missing = FindMissingRequiredFields(draft, input.CriteriaTags.Count(t => !string.IsNullOrWhiteSpace(t.Value)));

        return new GrantMatchPreviewDto
        {
            CompletionPercent = CalculateCompletionPercent(
                draft,
                input.CriteriaTags.Count(t => !string.IsNullOrWhiteSpace(t.Value)),
                input.EligibleCostItems.Count,
                input.DocumentRequirements.Count(d => !string.IsNullOrWhiteSpace(d.Name))),
            MissingRequiredFields = missing,
            DraftCallCount = draftCallCount,
            CanPublish = missing.Count == 0 && draftCallCount > 0,
            TotalFirms = tenants.Count,
            MatchingFirms = evaluations.Count(e => e.IsConfirmed),
            SizeBreakdown = confirmedSizes
                .GroupBy(s => s)
                .Select(g => new GrantSizeBreakdownDto { Size = g.Key, Count = g.Count() })
                .OrderBy(s => s.Size)
                .ToList(),
            RuleImpacts = impacts,
            TopEliminatingRule = impacts
                .Where(i => i.EliminatedCount > 0)
                .OrderByDescending(i => i.EliminatedCount)
                .ThenBy(i => i.Rule)
                .Select(i => (GrantEligibilityRule?)i.Rule)
                .FirstOrDefault()
        };
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantParameterDto> PublishAsync(Guid id)
    {
        EnsureHostContext();

        var grant = await _grantRepo.GetAsync(id);
        var tags = await _criteriaRepo.GetListAsync(t => t.GrantId == id);

        var missing = FindMissingRequiredFields(grant, tags.Count);
        if (missing.Count > 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantPublishRequiredFieldsMissing)
                .WithData("Fields", string.Join(", ", missing));
        }

        // Yayın = taslak çağrıları açığa almak. Açılış tarihi ileri olan çağrıyı host
        // bugün olduğu gibi elle Planlandı'ya çeker; burada zamanlayıcı YOK.
        var drafts = await _callRepo.GetListAsync(c => c.GrantId == id && c.Status == GrantCallStatus.Taslak);
        foreach (var call in drafts)
        {
            call.Publish();
            await _callRepo.UpdateAsync(call, autoSave: true);
        }

        await AnnouncePublishedCallsAsync(grant, drafts);

        return await MapAsync(grant);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantParameterDto> ApplySourceValueAsync(Guid id, GrantEligibilityRule rule)
    {
        EnsureHostContext();

        var grant = await _grantRepo.GetAsync(id);
        var field = await FindSourceFieldAsync(grant.Id, rule);
        if (field == null || !GrantDraftValueParser.TryApply(grant, field.FieldKey, field.RawValue))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantParameterNoSourceValue);
        }
        // Metinden gelen değer de mevcut sınırla ters aralık kurabilir.
        grant.EnsureRangesValid();

        field.Status = GrantDraftFieldStatus.Kabul;
        await _draftFieldRepo.UpdateAsync(field, autoSave: true);
        await _grantRepo.UpdateAsync(grant, autoSave: true);

        return await MapAsync(grant);
    }

    [Authorize(PlatformPermissions.Grants.ManageCatalog)]
    public async Task<GrantParameterDto> KeepOwnValueAsync(Guid id, GrantEligibilityRule rule)
    {
        EnsureHostContext();

        var grant = await _grantRepo.GetAsync(id);
        var field = await FindSourceFieldAsync(grant.Id, rule)
                    ?? throw new BusinessException(PlatformDomainErrorCodes.GrantParameterNoSourceValue);

        // Program değerine DOKUNULMAZ; yalnız metin önerisi reddedilir. Karşılaştırma bir daha
        // bu alanı kaynak saymaz, şart "elle" görünür ve çelişki uyarısı kapanır.
        field.Status = GrantDraftFieldStatus.Red;
        await _draftFieldRepo.UpdateAsync(field, autoSave: true);

        return await MapAsync(grant);
    }

    // ---------- 10b · Nereden geldi ----------

    /// <summary>
    /// Eleme şartı → metin çıkarıcısının alan anahtarı. Personel ve ciroyu çıkarıcı hiç
    /// okumuyor: anahtarları YOK, kaynakları daima "elle".
    /// </summary>
    private static readonly IReadOnlyDictionary<GrantEligibilityRule, string?> RuleFieldKeys =
        new Dictionary<GrantEligibilityRule, string?>
        {
            [GrantEligibilityRule.CompanySize] = GrantTextExtractor.FieldCompanySizes,
            [GrantEligibilityRule.CompanyAge] = GrantTextExtractor.FieldCompanyAge,
            [GrantEligibilityRule.Trl] = GrantTextExtractor.FieldTrl,
            [GrantEligibilityRule.StaffCount] = null,
            [GrantEligibilityRule.RdStaffCount] = GrantTextExtractor.FieldRdStaff,
            [GrantEligibilityRule.Revenue] = null,
            [GrantEligibilityRule.Consortium] = GrantTextExtractor.FieldConsortium
        };

    /// <summary>
    /// Programın metinden değer okunmuş SON taslak çağrısının alanları. Kaynak karşılaştırması
    /// tek çağrıya bakar: eski dönemin metni bugünkü değerle çelişki üretmemeli.
    /// </summary>
    private async Task<List<GrantDraftField>> LatestDraftFieldsAsync(Guid grantId)
    {
        var calls = (await _callRepo.GetListAsync(c => c.GrantId == grantId))
            .OrderByDescending(c => c.CreationTime)
            .ToList();
        if (calls.Count == 0)
        {
            return new List<GrantDraftField>();
        }

        var callIds = calls.Select(c => c.Id).ToList();
        var fields = (await _draftFieldRepo.GetListAsync(f => callIds.Contains(f.GrantCallId)))
            .Where(f => !string.IsNullOrWhiteSpace(f.RawValue))
            .ToList();

        foreach (var call in calls)
        {
            var own = fields.Where(f => f.GrantCallId == call.Id).ToList();
            if (own.Count > 0)
            {
                return own;
            }
        }

        return new List<GrantDraftField>();
    }

    private async Task<GrantDraftField?> FindSourceFieldAsync(Guid grantId, GrantEligibilityRule rule)
    {
        var key = RuleFieldKeys.GetValueOrDefault(rule);
        return key == null
            ? null
            : (await LatestDraftFieldsAsync(grantId)).FirstOrDefault(f => f.FieldKey == key);
    }

    private static GrantRuleSourceDto BuildRuleSource(Grant grant, GrantEligibilityRule rule, List<GrantDraftField> fields)
    {
        var dto = new GrantRuleSourceDto { Rule = rule, Source = GrantParameterSource.Elle };

        var key = RuleFieldKeys.GetValueOrDefault(rule);
        var field = key == null ? null : fields.FirstOrDefault(f => f.FieldKey == key);
        if (field == null || field.Status == GrantDraftFieldStatus.Red)
        {
            return dto;
        }

        // Metin değeri boş bir programa uygulanır; ayrıştırılamıyorsa kaynak bilinmiyor sayılır.
        var fromText = new Grant(Guid.Empty, "-", "-", 0m, 0);
        if (!GrantDraftValueParser.TryApply(fromText, field.FieldKey, field.RawValue))
        {
            return dto;
        }

        if (!SameRuleValue(rule, grant, fromText))
        {
            dto.Source = GrantParameterSource.MetindenFarkli;
            dto.SourceValues = new GrantRuleValuesDto
            {
                EligibleCompanySizes = fromText.EligibleCompanySizes,
                MinCompanyAgeYears = fromText.MinCompanyAgeYears,
                MinTrl = fromText.MinTrl,
                MaxTrl = fromText.MaxTrl,
                MinRdStaffCount = fromText.MinRdStaffCount,
                RequiresConsortium = fromText.RequiresConsortium
            };
            return dto;
        }

        dto.Source = field.Status == GrantDraftFieldStatus.Kabul
            ? GrantParameterSource.Metinden
            : GrantParameterSource.OnayBekliyor;
        return dto;
    }

    private static bool SameRuleValue(GrantEligibilityRule rule, Grant current, Grant fromText) => rule switch
    {
        GrantEligibilityRule.CompanySize => current.EligibleCompanySizes == fromText.EligibleCompanySizes,
        GrantEligibilityRule.CompanyAge => current.MinCompanyAgeYears == fromText.MinCompanyAgeYears,
        GrantEligibilityRule.Trl => current.MinTrl == fromText.MinTrl && current.MaxTrl == fromText.MaxTrl,
        GrantEligibilityRule.RdStaffCount => current.MinRdStaffCount == fromText.MinRdStaffCount,
        GrantEligibilityRule.Consortium => current.RequiresConsortium == fromText.RequiresConsortium,
        _ => true
    };

    /// <summary>
    /// 6d · Yayına alınan çağrıyı UYGUNLUK EŞİĞİNİ GEÇEN firmalara duyurur. Kural ve
    /// işaretleme <see cref="GrantCallAnnouncer"/>'da: çağrı başka yoldan açılmışsa aynı
    /// duyuruyu saatlik tarama yapar; iki yol tek işaretle çakışmaz.
    /// </summary>
    private async Task AnnouncePublishedCallsAsync(Grant grant, List<GrantCall> published)
    {
        if (published.Count == 0)
        {
            return;
        }

        // Birden çok taslak aynı anda açıldıysa duyuru en yakın son tarihli çağrıyı
        // anlatır; firmaya aynı program için üst üste bildirim göndermek gürültüdür.
        // Diğerleri işlenmiş sayılır ki tarama onları ikinci bir duyuru olarak yakalamasın.
        var ordered = published.OrderBy(c => c.Deadline ?? DateTime.MaxValue).ToList();
        await _announcer.AnnounceAsync(grant, ordered[0], Clock.Now);
        foreach (var sibling in ordered.Skip(1))
        {
            await _announcer.MarkProcessedAsync(sibling.Id, Clock.Now);
        }
    }

    private async Task<GrantParameterDto> MapAsync(
        Grant grant,
        List<GrantCriteriaTagDto>? knownTags = null,
        List<GrantEligibleCostItemDto>? knownCostItems = null,
        List<GrantDocumentRequirementDto>? knownDocuments = null)
    {
        var dto = ObjectMapper.Map<Grant, GrantParameterDto>(grant);

        // Aynı UoW içinde henüz flush edilmemiş satırlar yeniden okunamaz; yazma yolunda
        // kaydedilen girdi doğrudan geri verilir (FirmProfileAppService ile aynı gerekçe).
        dto.CriteriaTags = knownTags ?? (await _criteriaRepo.GetListAsync(t => t.GrantId == grant.Id))
            .Select(t => new GrantCriteriaTagDto { Kind = t.Kind, Value = t.Value })
            .ToList();
        dto.EligibleCostItems = knownCostItems ?? (await _costItemRepo.GetListAsync(c => c.GrantId == grant.Id))
            .Select(c => new GrantEligibleCostItemDto { Kind = c.Kind, LimitPercent = c.LimitPercent })
            .ToList();

        dto.DocumentRequirements = knownDocuments ?? (await _documentRepo.GetListAsync(d => d.GrantId == grant.Id))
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
            })
            .ToList();

        if (grant.StageTemplateId.HasValue)
        {
            var template = await _templateRepo.FindAsync(grant.StageTemplateId.Value);
            dto.StageTemplateName = template?.Name;
            dto.StageStepCount = template == null
                ? 0
                : (int)await _templateStepRepo.CountAsync(x => x.StageTemplateId == template.Id);
        }

        dto.CoFinancingRatePercent = grant.SupportRatePercent.HasValue
            ? 100 - grant.SupportRatePercent.Value
            : null;

        dto.MissingRequiredFields = FindMissingRequiredFields(grant, dto.CriteriaTags.Count);
        dto.CompletionPercent = CalculateCompletionPercent(
            grant, dto.CriteriaTags.Count, dto.EligibleCostItems.Count, dto.DocumentRequirements.Count);
        dto.DraftCallCount = (int)await _callRepo.CountAsync(
            c => c.GrantId == grant.Id && c.Status == GrantCallStatus.Taslak);
        dto.CanPublish = dto.MissingRequiredFields.Count == 0 && dto.DraftCallCount > 0;

        var draftFields = await LatestDraftFieldsAsync(grant.Id);
        dto.DraftFieldCount = draftFields.Count;
        dto.DraftPendingCount = draftFields.Count(f => f.Status == GrantDraftFieldStatus.Beklemede);
        dto.RuleSources = RuleFieldKeys.Keys
            .Select(rule => BuildRuleSource(grant, rule, draftFields))
            .ToList();

        return dto;
    }

    internal static List<string> FindMissingRequiredFields(Grant grant, int criteriaTagCount)
        => GrantPublishRequirements.FindMissing(grant, criteriaTagCount);

    /// <summary>
    /// Sol navdaki tamamlanma yüzdesi. Saf bool parametreler (ön ödeme, teminat, öncelikler)
    /// hesaba GİRMEZ — "false" onlarda geçerli bir cevaptır, eksiklik değil. MaxAmount da
    /// girmez: kolonu NOT NULL ve 0 ("üst limit yok") geçerli bir değerdir.
    /// </summary>
    internal static int CalculateCompletionPercent(Grant grant, int criteriaTagCount, int costItemCount, int documentCount)
    {
        var filled = new List<bool>
        {
            !string.IsNullOrWhiteSpace(grant.Name),
            !string.IsNullOrWhiteSpace(grant.Issuer),
            !string.IsNullOrWhiteSpace(grant.Description),
            !string.IsNullOrWhiteSpace(grant.SourceUrl),
            grant.EligibleCompanySizes != 0,
            grant.MinCompanyAgeYears.HasValue || grant.MaxCompanyAgeYears.HasValue,
            grant.MinTrl.HasValue || grant.MaxTrl.HasValue,
            grant.MinStaffCount.HasValue,
            grant.MinRdStaffCount.HasValue,
            grant.MinRevenue.HasValue || grant.MaxRevenue.HasValue,
            grant.SupportRatePercent.HasValue || grant.SupportRateUnspecified,
            grant.ProjectDurationMonths.HasValue || grant.ProjectDurationUnspecified,
            criteriaTagCount > 0,
            costItemCount > 0,
            documentCount > 0,
            grant.StageTemplateId.HasValue
        };
        if (grant.RequiresConsortium)
        {
            filled.Add(grant.MinConsortiumPartners.HasValue);
        }
        return (int)Math.Round(filled.Count(f => f) * 100.0 / filled.Count);
    }

    internal static FirmSignals ToSignals(FirmProfile? profile, IEnumerable<FirmProfileTag> tags)
    {
        if (profile == null)
        {
            // Hibe profili olmayan kurumun türü bilinmiyor: tür şartında Koşullu kalır.
            return new FirmSignals { IsTypeKnown = false };
        }
        return new FirmSignals
        {
            Type = profile.Type,
            Size = profile.Size,
            FoundedOn = profile.FoundedOn,
            StaffCount = profile.EffectiveStaffCount,
            RdStaffCount = profile.RdStaffCount,
            AnnualRevenue = profile.AnnualRevenue,
            Trl = profile.Trl,
            HasConsortiumPartner = profile.HasConsortiumPartner,
            Tags = tags.Select(t => new FirmSignalTag(t.Kind, t.Value)).ToList()
        };
    }

    private async Task SyncCriteriaTagsAsync(Guid grantId, List<GrantCriteriaTagDto> tags)
    {
        ProvinceTagGuard.EnsureKnown(tags.Select(t => (t.Kind, t.Value)));

        var existing = await _criteriaRepo.GetListAsync(t => t.GrantId == grantId);
        await _criteriaRepo.DeleteManyAsync(existing);

        foreach (var tag in tags.Where(t => !string.IsNullOrWhiteSpace(t.Value)))
        {
            await _criteriaRepo.InsertAsync(
                new GrantCriteriaTag(GuidGenerator.Create(), grantId, tag.Kind, tag.Value));
        }
    }

    /// <summary>
    /// 🔴 Şart silinip yeniden EKLENMEZ, adıyla eşlenip yerinde güncellenir: başvuruların evrak listesi
    /// şartı kimliğiyle tanır (<see cref="GrantDocumentChecklistManager"/>). Kimlik her kayıtta değişince
    /// hiçbir şart değişmese bile bütün başvurularda aynı evrak yeniden ekleniyordu.
    /// </summary>
    private async Task SyncDocumentRequirementsAsync(Guid grantId, List<GrantDocumentRequirementDto> documents)
    {
        var unmatched = (await _documentRepo.GetListAsync(d => d.GrantId == grantId)).OrderBy(d => d.Order).ToList();

        var order = 0;
        foreach (var doc in documents.Where(d => !string.IsNullOrWhiteSpace(d.Name)))
        {
            var requirement = unmatched.Find(r => r.Name == doc.Name.Trim());
            var isNew = requirement == null;
            requirement ??= new GrantDocumentRequirement(GuidGenerator.Create(), grantId, order, doc.Name);

            requirement.Order = order;
            requirement.Obligation = doc.Obligation;
            requirement.UploaderParty = doc.UploaderParty;
            requirement.RequiresESignature = doc.RequiresESignature;
            requirement.RequiresWetSignature = doc.RequiresWetSignature;
            requirement.RequiresStamp = doc.RequiresStamp;

            if (isNew)
            {
                await _documentRepo.InsertAsync(requirement);
            }
            else
            {
                unmatched.Remove(requirement);
                await _documentRepo.UpdateAsync(requirement);
            }
            order++;
        }

        await _documentRepo.DeleteManyAsync(unmatched);
    }

    private async Task SyncCostItemsAsync(Guid grantId, List<GrantEligibleCostItemDto> items)
    {
        var existing = await _costItemRepo.GetListAsync(c => c.GrantId == grantId);
        await _costItemRepo.DeleteManyAsync(existing);

        foreach (var item in items.DistinctBy(i => i.Kind))
        {
            await _costItemRepo.InsertAsync(
                new GrantEligibleCostItem(GuidGenerator.Create(), grantId, item.Kind, item.LimitPercent));
        }
    }

    private void EnsureHostContext()
    {
        if (CurrentTenant.Id != null)
        {
            throw new AbpAuthorizationException("Hibe parametreleri yalnızca host bağlamında yönetilebilir.");
        }
    }
}
