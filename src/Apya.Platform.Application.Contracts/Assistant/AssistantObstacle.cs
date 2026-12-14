using System;
using System.Collections.Generic;
using Apya.Platform.Permissions;

namespace Apya.Platform.Assistant;

/// <summary>
/// "Neden yapamıyorum" sorusunun bilgisi (APL-1271): işi yapmak için gereken izin ve işi durduran bilinen kurallar.
/// </summary>
public sealed class AssistantObstacle
{
    /// <summary>İşlemin istediği izinler; biri yeterlidir. Boşsa sorunun kendi izni geçerlidir.</summary>
    public IReadOnlyList<string> Permissions { get; init; } = Array.Empty<string>();

    /// <summary>Salt okunur hesapta kapalı bir kayıt işlemi (hibe ve kurum bilgisi o hesapta da açıktır).</summary>
    public bool ClosedWhenReadOnly { get; init; }

    public AssistantQuota Quota { get; init; }

    /// <summary>Kurumun yapay zekâ aktarım iznini ister.</summary>
    public bool NeedsAiConsent { get; init; }

    /// <summary>
    /// İşlemi durduran kuralların metin anahtarları. Çoğu sunucunun o durumda verdiği hata metnidir: kullanıcı
    /// ekranda ve asistanda aynı cümleyi görür.
    /// </summary>
    public IReadOnlyList<string> Rules { get; init; } = Array.Empty<string>();
}

/// <summary>Dolunca işlemi durduran paket hakkı.</summary>
public enum AssistantQuota
{
    None,
    Projects,
    Users
}

/// <summary>Soru anahtarı → engel. Burada olmayan sorunun yalnız kendi izni denetlenir.</summary>
public static class AssistantObstacles
{
    public const string RulePrefix = "Assistant:W:";

    private const string ProjectClosed = RulePrefix + "ProjectClosed";
    private const string DocumentLocked = RulePrefix + "DocumentLocked";
    private const string Notifications = RulePrefix + "Notifications";

    public static IReadOnlyDictionary<string, AssistantObstacle> All { get; } = new Dictionary<string, AssistantObstacle>
    {
        // Görevler
        ["TaskCreate"] = Write(null, ProjectClosed, PlatformDomainErrorCodes.TaskTitleRequired, PlatformDomainErrorCodes.TaskAssigneeNotFound),
        ["TaskAssign"] = Write(PlatformPermissions.Tasks.Assign, PlatformDomainErrorCodes.TaskUpdateDenied, PlatformDomainErrorCodes.TaskAssigneeNotFound, ProjectClosed),
        ["TaskEdit"] = Write(null, PlatformDomainErrorCodes.TaskUpdateDenied, PlatformDomainErrorCodes.TaskCancelledRestoreFirst, ProjectClosed),
        ["TaskComplete"] = Write(null, PlatformDomainErrorCodes.TaskUpdateDenied, PlatformDomainErrorCodes.TaskCancelledRestoreFirst, ProjectClosed),
        ["TaskDelete"] = Write(PlatformPermissions.Tasks.Delete, PlatformDomainErrorCodes.TaskDeleteDenied, ProjectClosed),
        ["TaskComment"] = Write(null, ProjectClosed),
        ["SubtaskAdd"] = Write(null, PlatformDomainErrorCodes.TaskParentProjectMismatch, ProjectClosed),
        ["TaskCopy"] = Write(null, PlatformDomainErrorCodes.TaskUpdateDenied, PlatformDomainErrorCodes.TaskTransferSameProject, ProjectClosed),
        ["TaskShare"] = Write(null, ProjectClosed),

        // Projeler
        ["ProjectCreate"] = new()
        {
            ClosedWhenReadOnly = true, Quota = AssistantQuota.Projects,
            Rules = new[] { PlatformDomainErrorCodes.ProjectCodeAlreadyExists, PlatformDomainErrorCodes.ProjectScheduleInvalid }
        },
        ["ProjectEdit"] = Write(null, PlatformDomainErrorCodes.ProjectCodeAlreadyExists, PlatformDomainErrorCodes.ProjectScheduleInvalid),
        ["ProjectStatus"] = Write(null, PlatformDomainErrorCodes.ProjectReopenReasonRequired),
        ["ProjectDelete"] = Write(null),
        ["ProjectMember"] = Write(null),
        ["BudgetLine"] = new()
        {
            Permissions = new[] { PlatformPermissions.Projects.ManageBudget, PlatformPermissions.Projects.Edit },
            ClosedWhenReadOnly = true,
            Rules = new[]
            {
                PlatformDomainErrorCodes.BudgetLineCodeAlreadyExists, PlatformDomainErrorCodes.BudgetLineInUse,
                PlatformDomainErrorCodes.BudgetLineHasChildren
            }
        },

        // Finans
        ["ExpenseCreate"] = Write(null, PlatformDomainErrorCodes.BudgetLineRequired, PlatformDomainErrorCodes.ExpenseAmountInvalid, ProjectClosed),
        ["ExpenseCapture"] = Write(null, PlatformDomainErrorCodes.BudgetLineRequired, ProjectClosed),
        ["ExpenseEdit"] = Write(null, PlatformDomainErrorCodes.BudgetLineRequired, ProjectClosed),
        ["ExpenseDelete"] = Write(null, ProjectClosed),
        ["IncomeCreate"] = Write(null, PlatformDomainErrorCodes.BudgetLineRequired, PlatformDomainErrorCodes.IncomeAmountInvalid, ProjectClosed),
        ["IncomeEdit"] = Write(null, RulePrefix + "IncomeLinked", ProjectClosed),
        ["IncomeDelete"] = Write(null, RulePrefix + "IncomeLinked", ProjectClosed),
        ["InvoiceCreate"] = Write(null, PlatformDomainErrorCodes.InvoiceItemAmountInvalid, ProjectClosed),
        ["InvoiceEdit"] = Write(null, PlatformDomainErrorCodes.InvoiceNotEditable, PlatformDomainErrorCodes.InvoicePartyLockedByPayment, ProjectClosed),
        ["InvoiceCancel"] = Write(null, PlatformDomainErrorCodes.InvoiceHasPayments, PlatformDomainErrorCodes.InvoiceCancelReasonRequired, ProjectClosed),
        ["InvoicePayment"] = Write(null, ProjectClosed),
        ["ExchangeRates"] = Write(PlatformPermissions.ExchangeRates.Create),

        // Belgeler ve takvim
        ["DocumentUpload"] = Write(null),
        ["DocumentEdit"] = Write(null, DocumentLocked),
        ["DocumentDelete"] = Write(null, DocumentLocked),
        ["DocumentMove"] = Write(null, DocumentLocked),
        ["DocumentShare"] = Write(null),
        ["UndoDelete"] = Write(PlatformPermissions.Documents.Delete),
        ["ReportCreate"] = Write(null),
        ["CalendarEvent"] = Write(null),
        ["CalendarSync"] = Write(null, PlatformDomainErrorCodes.CalendarIcalUrlNotAllowed, RulePrefix + "CalendarConnect"),

        // Hibe: salt okunur hesapta da açık
        ["GrantInterest"] = Grant(PlatformDomainErrorCodes.GrantInterestAlreadyOpen, PlatformDomainErrorCodes.GrantInterestCallNotOpen, PlatformDomainErrorCodes.GrantInterestPartnerAnswerRequired),
        ["GrantEvidence"] = Grant(),
        ["GrantSubmit"] = Grant(PlatformDomainErrorCodes.GrantApplicationAlreadySubmitted, PlatformDomainErrorCodes.GrantApplicationCallClosed),
        ["GrantDecision"] = Grant(PlatformDomainErrorCodes.GrantDecisionBeforeSubmission, PlatformDomainErrorCodes.GrantDecisionLocked),
        ["GrantAppeal"] = Grant(PlatformDomainErrorCodes.GrantAppealOnlyForRejection, PlatformDomainErrorCodes.GrantAppealWindowClosed, PlatformDomainErrorCodes.GrantAppealNoItems, PlatformDomainErrorCodes.GrantAppealAlreadySubmitted),
        ["GrantWithdraw"] = Grant(PlatformDomainErrorCodes.GrantInterestNotWithdrawable),
        ["ConsultantMessage"] = Grant(),
        ["GrantDismiss"] = Grant(),
        ["GrantIdea"] = Grant(),

        // Kurum ve kullanıcılar
        ["CompanyData"] = new() { Permissions = new[] { PlatformPermissions.TenantSettings.Default } },
        ["CompanyFromDocument"] = new() { ClosedWhenReadOnly = true, NeedsAiConsent = true },
        ["UserCreate"] = new() { ClosedWhenReadOnly = true, Quota = AssistantQuota.Users },
        ["UserRole"] = Write(null),
        ["UserDeactivate"] = Write(null),
        ["RoleCreate"] = Write(null),

        // Formlar ve yapay zekâ
        ["FormCreate"] = Write(null),
        ["FormPublish"] = Write(null),
        ["FormResponses"] = new() { Rules = new[] { RulePrefix + "FormNotOpen" } },
        ["FormEdit"] = Write(null),
        ["FormDelete"] = Write(null),
        ["AiTasks"] = new()
        {
            Permissions = new[] { PlatformPermissions.Projects.UseAiFeatures }, ClosedWhenReadOnly = true, NeedsAiConsent = true,
            Rules = new[] { PlatformDomainErrorCodes.AiQuotaExceeded, ProjectClosed }
        },
        ["AiPermission"] = new() { NeedsAiConsent = true, Rules = new[] { PlatformDomainErrorCodes.AiQuotaExceeded } },

        ["NotificationPreferences"] = new() { Rules = new[] { Notifications } },
        ["NotificationPush"] = new() { Rules = new[] { Notifications } }
    };

    private static readonly AssistantObstacle Plain = new();

    public static AssistantObstacle Of(string questionKey) => All.GetValueOrDefault(questionKey, Plain);

    private static AssistantObstacle Write(string? permission, params string[] rules) => new()
    {
        Permissions = permission == null ? Array.Empty<string>() : new[] { permission }, ClosedWhenReadOnly = true, Rules = rules
    };

    private static AssistantObstacle Grant(params string[] rules) => new()
    {
        Permissions = new[] { PlatformPermissions.Grants.ManageApplications }, Rules = rules
    };
}
