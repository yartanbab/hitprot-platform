using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apya.Platform.Consents;
using Volo.Abp.Data;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.MultiTenancy;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modeli eğitim verisinin dışa aktarımı (Faz 6b): her öğrenme olayı bir JSONL satırıdır —
/// kurumun o anki (anonim) profili, sistemin o anki görüşü, kurumun tepkisi ve programın açık katalog bilgisi.
///
/// <para>🔴 Yalnız izni ŞU AN açık kurumlar yazılır (izin kapatılınca kayıtlar zaten silinir; bu ikinci
/// kapıdır). Kurum kimliği takma kimliktir ve anahtarı her dışa aktarımda YENİDEN üretilir: iki dosyadaki
/// takma kimlikler birbirine bağlanamaz. Dosya her seferinde bütün geçmişi taşıdığı için bağlamaya gerek
/// yoktur.</para>
/// </summary>
public class GrantTrainingDataExporter : DomainService
{
    /// <summary>Satır biçiminin sürümü; alan eklenir ya da anlamı değişirse artırılır (veri sözlüğü de yazar).</summary>
    public const int LineSchemaVersion = 1;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = false,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IRepository<GrantLearningEvent, Guid> _eventRepo;
    private readonly IRepository<FirmProfileSnapshot, Guid> _snapshotRepo;
    private readonly IRepository<ConsentRecord, Guid> _consentRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantCriteriaTag, Guid> _tagRepo;
    private readonly IRepository<FirmParameterDefinition, Guid> _definitionRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;

    public GrantTrainingDataExporter(
        IRepository<GrantLearningEvent, Guid> eventRepo,
        IRepository<FirmProfileSnapshot, Guid> snapshotRepo,
        IRepository<ConsentRecord, Guid> consentRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantCriteriaTag, Guid> tagRepo,
        IRepository<FirmParameterDefinition, Guid> definitionRepo,
        IDataFilter<IMultiTenant> mtFilter)
    {
        _eventRepo = eventRepo;
        _snapshotRepo = snapshotRepo;
        _consentRepo = consentRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _tagRepo = tagRepo;
        _definitionRepo = definitionRepo;
        _mtFilter = mtFilter;
    }

    /// <summary>Yapay zekâ geliştirme izni şu an açık olan kurumlar (her kurumun SON rıza kaydı).</summary>
    public async Task<List<Guid>> GetConsentingTenantIdsAsync()
    {
        using (_mtFilter.Disable())
        {
            return (await _consentRepo.GetListAsync(c => c.Type == ConsentType.AiTraining && c.TenantId != null))
                .GroupBy(c => c.TenantId!.Value)
                .Where(g => g.OrderByDescending(c => c.OccurredAt).First().Granted)
                .Select(g => g.Key)
                .ToList();
        }
    }

    /// <summary>İzni açık kurumların öğrenme olayları, eskiden yeniye.</summary>
    public async Task<List<GrantLearningEvent>> GetEventsAsync()
    {
        var tenantIds = await GetConsentingTenantIdsAsync();
        if (tenantIds.Count == 0)
        {
            return new List<GrantLearningEvent>();
        }
        using (_mtFilter.Disable())
        {
            return (await _eventRepo.GetListAsync(e => e.TenantId != null && tenantIds.Contains(e.TenantId.Value)))
                .OrderBy(e => e.CreationTime)
                .ToList();
        }
    }

    public async Task<string> WriteJsonlAsync()
    {
        var events = await GetEventsAsync();
        var key = RandomNumberGenerator.GetBytes(32);
        var output = new StringBuilder();
        if (events.Count == 0)
        {
            return string.Empty;
        }

        Dictionary<Guid, FirmProfileSnapshot> snapshots;
        Dictionary<Guid, GrantCall> calls;
        Dictionary<Guid, Grant> grants;
        ILookup<Guid, GrantCriteriaTag> tags;
        var snapshotIds = events.Select(e => e.ProfileSnapshotId).Distinct().ToList();
        var callIds = events.Select(e => e.GrantCallId).Distinct().ToList();
        var grantIds = events.Select(e => e.GrantId).Distinct().ToList();
        using (_mtFilter.Disable())
        {
            snapshots = (await _snapshotRepo.GetListAsync(s => snapshotIds.Contains(s.Id))).ToDictionary(s => s.Id);
            // Katalog HOST verisidir: süzgeç kapatılınca kapsam genişler, TenantId == null elle konur.
            calls = (await _callRepo.GetListAsync(c => callIds.Contains(c.Id) && c.TenantId == null)).ToDictionary(c => c.Id);
            grants = (await _grantRepo.GetListAsync(g => grantIds.Contains(g.Id) && g.TenantId == null)).ToDictionary(g => g.Id);
            tags = (await _tagRepo.GetListAsync(t => grantIds.Contains(t.GrantId) && t.TenantId == null)).ToLookup(t => t.GrantId);
        }
        var parameterTypes = (await _definitionRepo.GetListAsync())
            .GroupBy(d => d.Code, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().DataType, StringComparer.Ordinal);

        foreach (var learningEvent in events)
        {
            if (!snapshots.TryGetValue(learningEvent.ProfileSnapshotId, out var snapshot)
                || !grants.TryGetValue(learningEvent.GrantId, out var grant)
                || JsonNode.Parse(snapshot.PayloadJson) is not JsonObject payload)
            {
                continue;
            }
            calls.TryGetValue(learningEvent.GrantCallId, out var call);
            var date = learningEvent.CreationTime.Date;

            var line = new JsonObject
            {
                ["schema"] = LineSchemaVersion,
                ["org"] = GrantTrainingAnonymizer.Pseudonym(key, learningEvent.TenantId!.Value),
                ["date"] = date.ToString("yyyy-MM-dd"),
                ["kind"] = learningEvent.Kind.ToString(),
                ["dismissReason"] = learningEvent.DismissReason?.ToString(),
                ["decisionOutcome"] = learningEvent.DecisionOutcome?.ToString(),
                ["system"] = new JsonObject
                {
                    ["matchScore"] = learningEvent.MatchScore,
                    ["bucket"] = learningEvent.Bucket.ToString(),
                    ["desiredProgram"] = learningEvent.IsDesiredProgram,
                    ["preferenceExclusion"] = learningEvent.PreferenceExclusion.ToString()
                },
                ["profile"] = GrantTrainingAnonymizer.Profile(payload, parameterTypes, date),
                ["program"] = Program(grant, tags[grant.Id]),
                ["call"] = call == null ? null : new JsonObject
                {
                    ["id"] = call.Id.ToString(),
                    ["period"] = call.Period,
                    ["deadline"] = call.Deadline?.ToString("yyyy-MM-dd")
                }
            };
            output.Append(line.ToJsonString(Json)).Append('\n');
        }
        return output.ToString();
    }

    /// <summary>Programın açık katalog bilgisi (herkese açık veri; anonimleştirme gerekmez).</summary>
    private static JsonObject Program(Grant grant, IEnumerable<GrantCriteriaTag> tags)
    {
        var byKind = new JsonObject();
        foreach (var group in tags.GroupBy(t => t.Kind).OrderBy(g => g.Key))
        {
            byKind[group.Key.ToString()] = new JsonArray(group.Select(t => t.Value).Distinct(StringComparer.Ordinal)
                .OrderBy(v => v, StringComparer.Ordinal).Select(v => (JsonNode?)JsonValue.Create(v)).ToArray());
        }
        return new JsonObject
        {
            ["id"] = grant.Id.ToString(),
            ["name"] = grant.Name,
            ["issuer"] = grant.Issuer,
            ["supportType"] = grant.SupportType.ToString(),
            ["repaymentType"] = grant.RepaymentType.ToString(),
            ["supportRatePercent"] = grant.SupportRatePercent,
            ["maxAmount"] = grant.MaxAmount,
            ["currency"] = grant.Currency,
            ["tags"] = byKind
        };
    }
}
