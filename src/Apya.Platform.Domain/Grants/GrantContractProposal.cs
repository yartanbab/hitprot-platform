using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apya.Platform.Grants;

/// <summary>Belgede yazan sözleşme bilgileri; belgede olmayan alan null.</summary>
public sealed record GrantContractProposalTerms
{
    public string? ContractNo { get; init; }
    public DateTime? SignedOn { get; init; }
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public string? Currency { get; init; }
    public decimal? TotalBudget { get; init; }
    public decimal? GrantAmount { get; init; }
    public decimal? SupportRatePercent { get; init; }

    [JsonIgnore]
    public bool IsEmpty => this == new GrantContractProposalTerms();
}

/// <summary>
/// Bir belgeden yapay zekânın çıkardığı öneriler. Taslağa kendiliğinden GEÇMEZ: her bölümü kullanıcı
/// karara bağlar (<see cref="GrantContract.DecideProposal"/>). Yanıt
/// <see cref="GrantContractProposalCleaner"/>'dan geçmeden saklanmaz.
/// </summary>
public sealed record GrantContractProposal
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public GrantContractProposalTerms Terms { get; init; } = new();
    public IReadOnlyList<GrantContractPlanBudgetLine> BudgetLines { get; init; } = [];
    public IReadOnlyList<GrantContractPlanWorkStep> WorkSteps { get; init; } = [];
    public IReadOnlyList<GrantContractPlanTask> Tasks { get; init; } = [];

    /// <summary>Kullanıcının karar verdiği bölümler.</summary>
    public IReadOnlyList<GrantContractProposalSection> Decided { get; init; } = [];

    public static GrantContractProposal? Parse(string? json)
        => string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<GrantContractProposal>(json, Json);

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public bool IsDecided(GrantContractProposalSection section) => Decided.Contains(section);

    /// <summary>Bölümde öneri var ve kullanıcı henüz karar vermedi.</summary>
    public bool IsPending(GrantContractProposalSection section) => !IsDecided(section) && section switch
    {
        GrantContractProposalSection.Bilgiler => !Terms.IsEmpty,
        GrantContractProposalSection.Butce => BudgetLines.Count > 0,
        _ => WorkSteps.Count + Tasks.Count > 0
    };

    [JsonIgnore]
    public IReadOnlyList<GrantContractProposalSection> Pending
        => Enum.GetValues<GrantContractProposalSection>().Where(IsPending).ToList();

    public GrantContractProposal Decide(GrantContractProposalSection section)
        => this with { Decided = [.. Decided, section] };

    /// <summary>
    /// Seçilen satırları taslağın sonuna ekler. Alınmayan üst kalemin yerine alınan en yakın üstü geçer;
    /// alınmayan iş adımına ya da taslakta olmayan kaleme bağ kurulmaz.
    /// </summary>
    public GrantContractPlan AddTo(
        GrantContractPlan plan, GrantContractProposalSection section, IReadOnlyCollection<string> acceptedKeys)
    {
        var accepted = acceptedKeys.ToHashSet();
        if (section == GrantContractProposalSection.Butce)
        {
            var parents = BudgetLines.ToDictionary(l => l.Key, l => l.ParentKey);
            return plan with
            {
                BudgetLines =
                [
                    .. plan.BudgetLines,
                    .. BudgetLines.Where(l => accepted.Contains(l.Key)).Select(l => l with { ParentKey = AcceptedParent(l.ParentKey) })
                ]
            };

            string? AcceptedParent(string? key)
            {
                while (key != null && !accepted.Contains(key))
                {
                    key = parents[key];
                }
                return key;
            }
        }

        var lines = plan.BudgetLines.Select(l => l.Key).ToHashSet();
        return plan with
        {
            WorkSteps = [.. plan.WorkSteps, .. WorkSteps.Where(s => accepted.Contains(s.Key))],
            Tasks =
            [
                .. plan.Tasks,
                .. Tasks.Where(t => accepted.Contains(t.Key)).Select(t => t with
                {
                    WorkStepKey = t.WorkStepKey != null && accepted.Contains(t.WorkStepKey) ? t.WorkStepKey : null,
                    BudgetLineKey = t.BudgetLineKey != null && lines.Contains(t.BudgetLineKey) ? t.BudgetLineKey : null
                })
            ]
        };
    }
}
