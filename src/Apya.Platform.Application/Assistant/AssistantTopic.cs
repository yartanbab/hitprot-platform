using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Permissions;

namespace Apya.Platform.Assistant;

/// <summary>Bir konunun adı, sayfası ve hangi sayfalarda varsayılan konu olduğu.</summary>
public sealed record AssistantTopic(
    AssistantConcept Concept, string TitleKey, string Url, string? Permission, params string[] Pages)
{
    public static IReadOnlyList<AssistantTopic> All { get; } = new List<AssistantTopic>
    {
        new(AssistantConcept.Task, "Menu:Tasks", "/Tasks", PlatformPermissions.Tasks.Default, "/Tasks", "/Board"),
        new(AssistantConcept.Calendar, "Menu:Calendar", "/Calendars", PlatformPermissions.Calendars.Default, "/Calendars"),
        new(AssistantConcept.Project, "Menu:Projects", "/Projects", PlatformPermissions.Projects.Default, "/Projects"),
        new(AssistantConcept.Budget, "Menu:FinanceHub", "/Finance", PlatformPermissions.Projects.ViewBudget, "/Finance"),
        new(AssistantConcept.Application, "Menu:Grants:MyApplications", "/Grants/MyApplications", PlatformPermissions.Grants.Default,
            "/Grants/MyApplications", "/Grants/Wizard", "/Grants/Documents"),
        new(AssistantConcept.Grant, "Menu:Grants", "/Grants", PlatformPermissions.Grants.Default, "/Grants"),
        new(AssistantConcept.Score, "Menu:Grants", "/Grants", PlatformPermissions.Grants.Default),
        new(AssistantConcept.Company, "FirmData:Title", "/CompanyProfile/Data", null, "/CompanyProfile"),
        new(AssistantConcept.Expense, "Menu:Expenses", "/Expenses", PlatformPermissions.Expenses.Default, "/Expenses"),
        new(AssistantConcept.Receipt, "Menu:Expenses", "/Expenses", PlatformPermissions.Expenses.Default, "/Expenses/Capture"),
        new(AssistantConcept.Invoice, "Menu:Invoices", "/Invoices", PlatformPermissions.Invoices.Default, "/Invoices"),
        new(AssistantConcept.Income, "Menu:Incomes", "/Incomes", PlatformPermissions.Incomes.Default, "/Incomes"),
        new(AssistantConcept.Document, "Menu:Documents", "/Documents", PlatformPermissions.Documents.Default, "/Documents"),
        new(AssistantConcept.Notification, "Menu:Notifications", "/Notifications", null, "/Notifications"),
        new(AssistantConcept.Package, "Menu:Subscription", "/Subscription", PlatformPermissions.TenantSettings.Default, "/Subscription")
    };

    public static AssistantTopic Of(AssistantConcept concept) => All.First(t => t.Concept == concept);

    /// <summary>Sayfanın konusu; en uzun yol parçası kazanır (<c>/Grants/MyApplications</c> "Hibeler" değil "Başvurularım").</summary>
    public static AssistantTopic? OfPage(string? path)
    {
        if (string.IsNullOrEmpty(path)) { return null; }

        return All
            .SelectMany(t => t.Pages.Select(p => (Topic: t, Page: p)))
            .Where(x => path.Equals(x.Page, StringComparison.OrdinalIgnoreCase)
                        || path.StartsWith(x.Page + "/", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.Page.Length)
            .Select(x => x.Topic)
            .FirstOrDefault();
    }
}
