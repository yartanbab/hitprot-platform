using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apya.Platform.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace Apya.Platform.Grants;

/// <summary>
/// Öneri modeli eğitim verisi (Faz 6b). Yalnız host indirir (<see cref="PlatformPermissions.Grants.ExportTrainingData"/>);
/// HTTP API olarak açılmaz.
/// </summary>
[RemoteService(false)]
[Authorize(PlatformPermissions.Grants.ExportTrainingData)]
public class GrantTrainingDataAppService : PlatformAppService, IGrantTrainingDataAppService
{
    /// <summary>JSONL'in alanları (nokta ile iç içe yol) ve tipleri; açıklaması "TrainingData:Field:{yol}" anahtarında.</summary>
    public static readonly IReadOnlyList<(string Path, string Type)> Fields = new[]
    {
        ("schema", "integer"), ("org", "string"), ("date", "date"), ("kind", "enum:kind"),
        ("dismissReason", "enum:dismissReason?"), ("decisionOutcome", "enum:decisionOutcome?"),
        ("system.matchScore", "integer 0-100"), ("system.bucket", "enum:bucket"),
        ("system.desiredProgram", "boolean"), ("system.preferenceExclusion", "enum:preferenceExclusion"),
        ("profile.organizationType", "string?"), ("profile.companySize", "string?"),
        ("profile.companyAgeYears", "band:ageYears?"), ("profile.staffCount", "band:count?"),
        ("profile.rdStaffCount", "band:count?"), ("profile.annualRevenue", "band:money?"), ("profile.trl", "integer 1-9?"),
        ("profile.hasConsortiumPartner", "boolean?"), ("profile.typicalProjectBudget", "band:money?"),
        ("profile.dominantCategory", "string?"), ("profile.activeProjectCount", "band:count"),
        ("profile.tags", "object<string, string[]>"), ("profile.parameters", "object<code, parameter>"),
        ("program.id", "uuid"), ("program.name", "string"), ("program.issuer", "string"),
        ("program.supportType", "enum:supportType"), ("program.repaymentType", "enum:repaymentType"),
        ("program.supportRatePercent", "integer?"), ("program.maxAmount", "decimal?"), ("program.currency", "string"),
        ("program.tags", "object<string, string[]>"),
        ("call.id", "uuid"), ("call.period", "string"), ("call.deadline", "date?")
    };

    private static readonly JsonSerializerOptions Indented = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly GrantTrainingDataExporter _exporter;
    private readonly FirmParameterOptionsProvider _options;
    private readonly IRepository<FirmParameterDefinition, Guid> _definitionRepo;

    public GrantTrainingDataAppService(
        GrantTrainingDataExporter exporter,
        FirmParameterOptionsProvider options,
        IRepository<FirmParameterDefinition, Guid> definitionRepo)
    {
        _exporter = exporter;
        _options = options;
        _definitionRepo = definitionRepo;
    }

    public async Task<GrantTrainingDataSummaryDto> GetSummaryAsync()
    {
        var tenants = await _exporter.GetConsentingTenantIdsAsync();
        var events = await _exporter.GetEventsAsync();
        return new GrantTrainingDataSummaryDto
        {
            ConsentingTenantCount = tenants.Count,
            EventCount = events.Count,
            EventsByKind = events.GroupBy(e => e.Kind).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => g.Count()),
            FirstEventAt = events.FirstOrDefault()?.CreationTime,
            LastEventAt = events.LastOrDefault()?.CreationTime
        };
    }

    public Task<string> GetJsonlAsync() => _exporter.WriteJsonlAsync();

    public async Task<string> GetDictionaryAsync()
    {
        // Profil fotoğrafına giren parametreler: serbest metin hariç bütün tanımlar (pasifler dahil — eski
        // fotoğraflarda bulunabilirler).
        var definitions = (await _definitionRepo.GetListAsync(d =>
                d.DataType != FirmParameterDataType.Text && d.DataType != FirmParameterDataType.LongText))
            .OrderBy(d => d.Code, StringComparer.Ordinal)
            .ToList();
        var options = await _options.GetManyAsync(definitions);

        var parameters = new JsonArray();
        foreach (var definition in definitions)
        {
            parameters.Add(new JsonObject
            {
                ["code"] = definition.Code,
                ["name"] = definition.Name,
                ["description"] = definition.Description,
                ["dataType"] = definition.DataType.ToString(),
                ["active"] = definition.IsActive,
                ["band"] = definition.DataType switch
                {
                    FirmParameterDataType.Money => "money",
                    FirmParameterDataType.Percent => "percent",
                    FirmParameterDataType.Number or FirmParameterDataType.RecordList => "count",
                    _ => null
                },
                ["optionsSource"] = definition.DataType is FirmParameterDataType.Select or FirmParameterDataType.MultiSelect
                    ? definition.OptionsSource.ToString()
                    : null,
                ["values"] = options.TryGetValue(definition.Id, out var values)
                    ? Strings(values.Select(o => o.Value))
                    : null
            });
        }

        var dictionary = new JsonObject
        {
            ["schema"] = GrantTrainingDataExporter.LineSchemaVersion,
            ["snapshotSchema"] = GrantLearningConsts.SnapshotSchemaVersion,
            ["generatedAt"] = Clock.Now.ToString("yyyy-MM-dd"),
            ["format"] = L["TrainingData:Dictionary:Format"].Value,
            ["rules"] = Strings(new[] { "Consent", "Pseudonym", "Bands", "NoFreeText", "Dates", "Program" }
                .Select(r => L["TrainingData:Dictionary:Rule." + r].Value)),
            ["fields"] = new JsonArray(Fields.Select(f => (JsonNode?)new JsonObject
            {
                ["path"] = f.Path,
                ["type"] = f.Type,
                ["description"] = L["TrainingData:Field:" + f.Path].Value
            }).ToArray()),
            ["bands"] = new JsonObject
            {
                ["money"] = Strings(GrantTrainingAnonymizer.MoneyBands),
                ["count"] = Strings(GrantTrainingAnonymizer.CountBands),
                ["percent"] = Strings(GrantTrainingAnonymizer.PercentBands),
                ["ageYears"] = Strings(GrantTrainingAnonymizer.AgeBands)
            },
            ["enums"] = new JsonObject
            {
                ["kind"] = Names<GrantLearningEventKind>(),
                ["dismissReason"] = Names<GrantDismissReason>(),
                ["decisionOutcome"] = Names<GrantDecisionOutcome>(),
                ["bucket"] = Names<GrantEligibilityBucket>(),
                ["preferenceExclusion"] = Names<GrantPreferenceExclusion>(),
                ["supportType"] = Names<GrantSupportType>(),
                ["repaymentType"] = Names<GrantRepaymentType>()
            },
            ["parameters"] = parameters
        };
        return dictionary.ToJsonString(Indented);
    }

    private static JsonArray Strings(IEnumerable<string> values)
        => new(values.Select(v => (JsonNode?)JsonValue.Create(v)).ToArray());

    private static JsonArray Names<TEnum>() where TEnum : struct, Enum
        => Strings(Enum.GetNames<TEnum>());
}
