using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Permissions;
using Volo.Abp.Identity;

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
        new(AssistantConcept.Package, "Menu:Subscription", "/Subscription", PlatformPermissions.TenantSettings.Default, "/Subscription"),
        new(AssistantConcept.Comment, "Menu:Boards", "/Tasks", PlatformPermissions.Tasks.Default),
        new(AssistantConcept.Subtask, "Menu:Boards", "/Tasks", PlatformPermissions.Tasks.Default),
        new(AssistantConcept.Board, "Menu:KanbanBoard", "/Tasks?view=kanban", PlatformPermissions.Tasks.Default),
        new(AssistantConcept.Team, "Menu:Projects", "/Projects", PlatformPermissions.Projects.Default),
        new(AssistantConcept.Rate, "Permission:ExchangeRates", "/ExchangeRates", PlatformPermissions.ExchangeRates.Default),
        new(AssistantConcept.Delivery, "Menu:Documents", "/Documents/Deliveries", PlatformPermissions.Documents.Default),
        new(AssistantConcept.Report, "Menu:Documents", "/Documents/ReportBuilder", PlatformPermissions.Documents.Default),
        new(AssistantConcept.Appeal, "Menu:Grants:MyApplications", "/Grants/MyApplications", PlatformPermissions.Grants.Default),
        new(AssistantConcept.Decision, "Menu:Grants:MyApplications", "/Grants/MyApplications", PlatformPermissions.Grants.Default),
        new(AssistantConcept.Consultant, "Menu:Grants:MyApplications", "/Grants/MyApplications", PlatformPermissions.Grants.Default),
        new(AssistantConcept.Idea, "Grants:Idea:Title", "/Grants/Idea", PlatformPermissions.Grants.Default),
        new(AssistantConcept.Address, "Menu:CompanyProfile", "/CompanyProfile", null),
        new(AssistantConcept.Logo, "Menu:CompanyProfile", "/CompanyProfile", null),
        new(AssistantConcept.User, "Menu:IdentityUsers", "/Identity/Users", IdentityPermissions.Users.Default, "/Identity/Users"),
        new(AssistantConcept.Role, "Menu:IdentityRoles", "/Identity/Roles", IdentityPermissions.Roles.Default, "/Identity/Roles"),
        new(AssistantConcept.Password, "Assistant:MyAccount", "/Account/Manage", null),
        new(AssistantConcept.Account, "Assistant:MyAccount", "/Account/Manage", null, "/Account/Manage"),
        new(AssistantConcept.Session, "Assistant:MyAccount", "/Account/Manage", null),
        new(AssistantConcept.Appearance, "Menu:Settings", "/Settings", null),
        new(AssistantConcept.Menu, "Menu:Settings", "/Settings/Menu", null, "/Settings/Menu"),
        new(AssistantConcept.Shortcut, "Menu:Settings", "/Settings", null),
        new(AssistantConcept.QuickAction, "Menu:Macros", "/Makro", null, "/Makro"),
        new(AssistantConcept.Help, "Menu:ProductTour", "/Dashboard?tur=1", null),
        new(AssistantConcept.ReleaseNote, "Menu:ReleaseNotes", "/ReleaseNotes", null, "/ReleaseNotes"),
        new(AssistantConcept.Feedback, "Menu:MyFeedback", "/Feedback", null, "/Feedback"),
        new(AssistantConcept.Privacy, "RegistrationRequest:KvkkLinkText", "/aydinlatma-metni", null),
        new(AssistantConcept.Form, "Menu:DynamicAssets", "/DynamicAssets", PlatformPermissions.DynamicAssets.Default, "/DynamicAssets"),
        new(AssistantConcept.Ai, "FirmData:Title", "/CompanyProfile/Data", null)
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
