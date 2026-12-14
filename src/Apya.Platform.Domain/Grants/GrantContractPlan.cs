using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Volo.Abp;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Projects;

namespace Apya.Platform.Grants;

/// <summary>Satırın sözleşmede okunduğu yer; elle ya da şablonla girilen satırda null.</summary>
public sealed record GrantContractPlanSource(Guid FileId, int? Page, int Confidence, string? Excerpt);

public sealed record GrantContractPlanBudgetLine
{
    public required string Key { get; init; }

    /// <summary>Üst kalemin anahtarı; ana kalemde null.</summary>
    public string? ParentKey { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>Kalemin KENDİ tutarı; proje bütçesinde olduğu gibi alt kalemlerin toplamı değildir.</summary>
    public decimal Amount { get; init; }

    /// <summary>Elle girilen hibe payı; boşsa destek oranından hesaplanır.</summary>
    public decimal? GrantAmount { get; init; }

    public GrantContractPlanSource? Source { get; init; }
}

public sealed record GrantContractPlanWorkStep
{
    public required string Key { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTime? StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public GrantContractPlanSource? Source { get; init; }
}

public sealed record GrantContractPlanTask
{
    public required string Key { get; init; }
    public string Title { get; init; } = string.Empty;
    public DateTime? DueDate { get; init; }
    public string? WorkStepKey { get; init; }
    public string? BudgetLineKey { get; init; }
    public GrantContractPlanSource? Source { get; init; }
}

/// <summary>
/// Sözleşmeden kurulacak projenin taslağı. Hep bütün olarak okunup yazıldığı için
/// <see cref="GrantContract"/>'ta tek parça JSON durur; onaydan sonra gerçek kayıtlar projede yaşar.
///
/// <para>Taslak YARIM olabilir: adı boş satır kaydedilir, onayda reddedilir
/// (<see cref="EnsureComplete"/>). Bağı kopuk ya da tutarı eksi taslak ise hiç kaydedilmez
/// (<see cref="EnsureConsistent"/>).</para>
/// </summary>
public sealed record GrantContractPlan
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public IReadOnlyList<GrantContractPlanBudgetLine> BudgetLines { get; init; } = [];
    public IReadOnlyList<GrantContractPlanWorkStep> WorkSteps { get; init; } = [];
    public IReadOnlyList<GrantContractPlanTask> Tasks { get; init; } = [];

    [JsonIgnore]
    public decimal BudgetTotal => BudgetLines.Sum(l => l.Amount);

    public static GrantContractPlan Parse(string? json)
        => string.IsNullOrEmpty(json) ? new GrantContractPlan() : JsonSerializer.Deserialize<GrantContractPlan>(json, Json)!;

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Boşlukları kırpar, tutarı kuruşa ve tarihi güne indirir, metni projedeki kolon sınırına keser.</summary>
    public GrantContractPlan Normalize() => new()
    {
        BudgetLines = BudgetLines.Select(l => l with
        {
            ParentKey = BlankToNull(l.ParentKey),
            Name = Cut(l.Name, ProjectBudgetConsts.MaxNameLength),
            Amount = Money(l.Amount),
            GrantAmount = l.GrantAmount.HasValue ? Money(l.GrantAmount.Value) : null,
            Source = Normalize(l.Source)
        }).ToList(),
        WorkSteps = WorkSteps.Select(s => s with
        {
            Name = Cut(s.Name, ProjectWorkStepConsts.MaxNameLength),
            StartDate = s.StartDate?.Date,
            EndDate = s.EndDate?.Date,
            Source = Normalize(s.Source)
        }).ToList(),
        Tasks = Tasks.Select(t => t with
        {
            Title = Cut(t.Title, GrantContractConsts.MaxTaskTitleLength),
            DueDate = t.DueDate?.Date,
            WorkStepKey = BlankToNull(t.WorkStepKey),
            BudgetLineKey = BlankToNull(t.BudgetLineKey),
            Source = Normalize(t.Source)
        }).ToList()
    };

    /// <summary>Kaydedilebilir mi: satır sayısı, anahtarlar, bağlar, tutarlar ve tarihler tutarlı mı.</summary>
    public void EnsureConsistent()
    {
        EnsureCount(BudgetLines.Count, GrantContractConsts.MaxBudgetLines);
        EnsureCount(WorkSteps.Count, GrantContractConsts.MaxWorkSteps);
        EnsureCount(Tasks.Count, GrantContractConsts.MaxTasks);

        EnsureKeys(BudgetLines.Select(l => l.Key));
        EnsureKeys(WorkSteps.Select(s => s.Key));
        EnsureKeys(Tasks.Select(t => t.Key));

        var lines = BudgetLines.ToDictionary(l => l.Key);
        foreach (var line in BudgetLines)
        {
            if (line.Amount < 0)
            {
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineAmountInvalid);
            }
            if (line.GrantAmount is { } share && (share < 0 || share > line.Amount))
            {
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineGrantAmountInvalid)
                    .WithData("ApprovedAmount", line.Amount.ToString("N2"))
                    .WithData("GrantAmount", share.ToString("N2"));
            }
            EnsureParent(line, lines);
        }

        if (WorkSteps.Any(s => s.EndDate < s.StartDate))
        {
            throw new BusinessException(PlatformDomainErrorCodes.WorkStepScheduleInvalid);
        }

        var steps = WorkSteps.Select(s => s.Key).ToHashSet();
        if (Tasks.Any(t => (t.WorkStepKey != null && !steps.Contains(t.WorkStepKey))
                           || (t.BudgetLineKey != null && !lines.ContainsKey(t.BudgetLineKey))))
        {
            throw Broken();
        }
    }

    /// <summary>Projeye yazılabilir mi: en az bir kalem var, hiçbir satırın adı boş değil.</summary>
    public void EnsureComplete()
    {
        if (BudgetLines.Count == 0)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractBudgetRequired);
        }
        if (BudgetLines.Any(l => l.Name.Length == 0))
        {
            throw new BusinessException(PlatformDomainErrorCodes.BudgetLineNameRequired);
        }
        if (WorkSteps.Any(s => s.Name.Length == 0))
        {
            throw new BusinessException(PlatformDomainErrorCodes.WorkStepNameRequired);
        }
        if (Tasks.Any(t => t.Title.Length == 0))
        {
            throw new BusinessException(PlatformDomainErrorCodes.TaskTitleRequired);
        }
    }

    /// <summary>Üst kalem listede olmalı; ağaç proje bütçesinin derinliğini aşamaz (kendine dönen ağaç da aşar).</summary>
    private static void EnsureParent(
        GrantContractPlanBudgetLine line, Dictionary<string, GrantContractPlanBudgetLine> lines)
    {
        var depth = 1;
        for (var parentKey = line.ParentKey; parentKey != null;)
        {
            if (!lines.TryGetValue(parentKey, out var parent))
            {
                throw Broken();
            }
            if (++depth > ProjectBudgetConsts.MaxLineDepth)
            {
                throw new BusinessException(PlatformDomainErrorCodes.BudgetLineParentInvalid)
                    .WithData("MaxDepth", ProjectBudgetConsts.MaxLineDepth);
            }
            parentKey = parent.ParentKey;
        }
    }

    private static void EnsureKeys(IEnumerable<string> keys)
    {
        var seen = new HashSet<string>();
        if (keys.Any(k => string.IsNullOrWhiteSpace(k) || k.Length > GrantContractConsts.MaxKeyLength || !seen.Add(k)))
        {
            throw Broken();
        }
    }

    private static void EnsureCount(int count, int max)
    {
        if (count > max)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantContractTooManyRows).WithData("Max", max);
        }
    }

    private static BusinessException Broken() => new(PlatformDomainErrorCodes.GrantContractPlanInvalid);

    private static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? BlankToNull(string? key) => string.IsNullOrWhiteSpace(key) ? null : key;

    private static string Cut(string? text, int max)
    {
        var clean = (text ?? string.Empty).Trim();
        return clean.Length > max ? clean[..max].TrimEnd() : clean;
    }

    private static GrantContractPlanSource? Normalize(GrantContractPlanSource? source) => source == null
        ? null
        : source with
        {
            Confidence = Math.Clamp(source.Confidence, 0, 100),
            Excerpt = source.Excerpt == null ? null : Cut(source.Excerpt, GrantContractConsts.MaxExcerptLength)
        };
}
