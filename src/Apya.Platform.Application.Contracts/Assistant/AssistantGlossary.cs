using System.Collections.Generic;

namespace Apya.Platform.Assistant;

/// <summary>
/// Terim sözlüğünün bir maddesi: "eş finansman ne demek" (APL-1271). Metinler tr.json'da durur:
/// <see cref="TitleKey"/> (terim) ve <see cref="MeaningKey"/> (açıklama, satır satır).
/// </summary>
public sealed class AssistantTerm
{
    public const string TitlePrefix = "Assistant:T:";
    public const string MeaningPrefix = "Assistant:D:";

    public required string Key { get; init; }

    /// <summary>Terimin yazılışları: katlanmış kelime kökleri ("es finansman"). Ekler yazılmaz.</summary>
    public required IReadOnlyList<string> Names { get; init; }

    /// <summary>
    /// Yalnız anlamı sorulunca ("hibe ne demek") açıklanır: tek başına yazılan "hibe" bir iş isteğidir.
    /// </summary>
    public bool OnlyWhenAsked { get; init; }

    /// <summary>Açıklamanın altında önerilen sorular (<see cref="AssistantCatalog"/> anahtarı).</summary>
    public required IReadOnlyList<string> Related { get; init; }

    public string TitleKey => TitlePrefix + Key;
    public string MeaningKey => MeaningPrefix + Key;
}

/// <summary>Uygulamada ve hibe metinlerinde geçen terimler.</summary>
public static class AssistantGlossary
{
    public static IReadOnlyList<AssistantTerm> All { get; } = new List<AssistantTerm>
    {
        // Hibe
        OnlyWhenAsked("Grant", "hibe", "GrantsFind", "GrantsSuitable"),
        OnlyWhenAsked("Call", "cagri|hibe cagrisi", "GrantsFind", "GrantDeadlines"),
        Term("CoFinancing", "es finansman|oz kaynak|ozkaynak|katki payi", "GrantsFind", "CompanyData"),
        Term("SupportRate", "destek orani|hibe orani", "GrantsFind", "ProjectBudget"),
        Term("GrantShare", "hibe payi", "BudgetLine", "ProjectBudget"),
        Term("EligibleCost", "uygun maliyet|uygun harcama|uygun gider", "GrantsFind", "BudgetLine"),
        Term("Consortium", "konsorsiyum", "GrantInterest", "CompanyData"),
        Term("Guarantee", "teminat mektub|teminat", "GrantsFind", "ConsultantMessage"),
        Term("Trl", "trl|teknoloji hazirlik|teknoloji olgunluk", "CompanyData", "GrantScore"),
        Term("Nace", "nace", "CompanyData", "GrantsSuitable"),
        Term("Sme", "kobi", "CompanyData", "GrantsSuitable"),
        Term("ResearchDevelopment", "ar ge|arge", "CompanyData", "GrantsFind"),
        Term("Technopark", "teknopark|teknokent", "CompanyData", "GrantsFind"),
        OnlyWhenAsked("Appeal", "itiraz", "GrantAppeal", "GrantDecision"),

        // Proje ve bütçe
        OnlyWhenAsked("BudgetLine", "butce kalem", "BudgetLine", "ExpenseCreate"),
        Term("BudgetRevision", "butce revizyon|revizyon", "BudgetLine", "ProjectBudget"),
        Term("Tranche", "fon dilim|odeme dilim|dilim|trans", "ProjectBudget", "IncomeCreate"),
        Term("Donor", "donor|fon saglayici", "ProjectBudget", "ReportCreate"),
        Term("WorkStep", "is adim|is paket", "ProjectEdit", "TaskCreate"),
        Term("Milestone", "kilometre tasi", "TaskCreate", "Calendar"),
        Term("Indicator", "gosterge", "ProjectEdit", "ReportCreate"),
        Term("Predecessor", "oncul|onculu", "TaskEdit", "SubtaskAdd"),
        OnlyWhenAsked("RiskyProject", "riskli proje|proje riskli", "ProjectsAtRisk", "OverdueTasks"),
        OnlyWhenAsked("Subtask", "alt gorev", "SubtaskAdd", "TaskCreate"),
        OnlyWhenAsked("Kanban", "kanban|kart pano", "BoardKanban", "TaskComplete"),

        // Finans ve belge
        Term("DueDate", "vade", "InvoiceCreate", "InvoicePayment"),
        Term("Vat", "kdv", "InvoiceCreate", "InvoiceEdit"),
        Term("CompliancePackage", "uygunluk paket", "DocumentUpload", "DocumentShare"),
        OnlyWhenAsked("DeliveryPackage", "teslim paket", "DocumentShare", "ReportCreate"),
        Term("ReadOnlyAccount", "salt okunur", "PackageUpgrade", "UserLimit")
    };

    private static AssistantTerm Term(string key, string names, params string[] related)
        => new() { Key = key, Names = names.Split('|'), Related = related };

    private static AssistantTerm OnlyWhenAsked(string key, string names, params string[] related)
        => new() { Key = key, Names = names.Split('|'), Related = related, OnlyWhenAsked = true };
}
