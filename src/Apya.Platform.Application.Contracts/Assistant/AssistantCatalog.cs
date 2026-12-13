using System;
using System.Collections.Generic;
using System.Linq;
using Apya.Platform.Permissions;

namespace Apya.Platform.Assistant;

/// <summary>
/// Apya Asistan'ın hazır soruları (APL-1223). Adres ve izin KODDA durur (makro kataloğuyla aynı gerekçe:
/// yanlış yazılmış bir izin cevabı herkese açardı); AssistantCatalog_Tests kırık adresi, eksik metni ve
/// tanımsız izni yakalar.
///
/// <para>Son sekiz soru canlı bilgi sorar ("geciken görevim var mı"). Rakamı AssistantLiveAnswers söyler;
/// düğme aynı rakamın durduğu ekranı açar.</para>
/// </summary>
public static class AssistantCatalog
{
    public static IReadOnlyList<AssistantQuestion> All { get; } = new List<AssistantQuestion>
    {
        // --- Nasıl yapılır ---
        Modal("TaskCreate", "/Tasks/CreateModal", PlatformPermissions.Tasks.Create,
            "görev nasıl oluştururum|yeni görev ekle|görev aç",
            "TaskAssign", "OverdueTasks", "Calendar"),
        Page("TaskAssign", "/Tasks", PlatformPermissions.Tasks.Default,
            "görevi birine nasıl atarım|görev sorumlusu değiştir|görev ata",
            "TaskCreate", "MyTasks"),
        Page("Calendar", "/Calendars", PlatformPermissions.Calendars.Default,
            "takvimi nerede görürüm|takvim",
            "WeekTasks", "TaskCreate"),
        Modal("ProjectCreate", "/Projects/CreateModal", PlatformPermissions.Projects.Create,
            "yeni proje nasıl açarım|proje oluştur",
            "ProjectBudget", "TaskCreate"),
        Page("ProjectBudget", "/Finance", PlatformPermissions.Projects.ViewBudget,
            "proje bütçesini nereden görürüm|bütçe nerede|bütçe",
            "ExpenseCreate", "ProjectsAtRisk"),
        Page("GrantsFind", "/Grants", PlatformPermissions.Grants.Default,
            "bana uygun hibeleri nerede görürüm|hibe çağrıları nerede|hibe bul",
            "GrantInterest", "GrantScore", "CompanyData"),
        Page("GrantInterest", "/Grants", PlatformPermissions.Grants.Default,
            "bir hibeye nasıl ilgi bildiririm|hibeyle ilgileniyorum|hibeye başvurmak",
            "MyApplications", "GrantScore"),
        Page("GrantScore", "/Grants", PlatformPermissions.Grants.Default,
            "uyum puanı ne demek|hibe puanı nedir|uyum puanı",
            "CompanyData", "GrantsFind"),
        Page("CompanyData", "/CompanyProfile/Data", null,
            "kurumsal verileri nasıl doldururum|kurum bilgilerini güncelle|firma bilgisi gir|kurum bilgileri nerede",
            "CompanyGaps", "GrantsFind"),
        Modal("ExpenseCreate", "/Expenses/CreateModal", PlatformPermissions.Expenses.Create,
            "gider nasıl eklerim|masraf gir|yeni gider|masraf",
            "ExpenseCapture", "ProjectBudget"),
        Page("ExpenseCapture", "/Expenses/Capture", PlatformPermissions.Expenses.Create,
            "fişi fotoğrafla nasıl girerim|fiş yükle|makbuz ekle|fiş",
            "ExpenseCreate", "ProjectBudget"),
        Modal("InvoiceCreate", "/Invoices/CreateModal", PlatformPermissions.Invoices.Create,
            "fatura nasıl eklerim|fatura kaydet|yeni fatura",
            "IncomeCreate", "ExpenseCreate"),
        Modal("IncomeCreate", "/Incomes/CreateModal", PlatformPermissions.Incomes.Create,
            "gelir nasıl eklerim|tahsilat gir",
            "InvoiceCreate", "ProjectBudget"),
        Page("DocumentUpload", "/Documents", PlatformPermissions.Documents.Create,
            "belge nasıl yüklerim|dosya ekle|evrak yükle",
            "CompanyData", "ExpenseCapture"),
        Page("NotificationPreferences", "/Notifications?tercihler=1", null,
            "bildirim tercihlerimi nasıl değiştiririm|bildirimleri kapat|uyarı ayarla",
            "OverdueTasks", "GrantDeadlines"),
        Page("PackageUpgrade", "/Subscription", PlatformPermissions.TenantSettings.Default,
            "paketimi nasıl yükseltirim|abonelik yenile|paket değiştir",
            "GrantsFind"),

        // --- Canlı bilgi (AssistantLiveAnswers) ---
        Page("OverdueTasks", "/Tasks?overdue=1&mine=1", PlatformPermissions.Tasks.Default,
            "geciken görevim var mı|süresi geçmiş görevler|geciken",
            "WeekTasks", "MyTasks"),
        Page("WeekTasks", "/Tasks?due7=1&mine=1", PlatformPermissions.Tasks.Default,
            "bu hafta ne bitmeli|bugün görevlerim|bu hafta görevlerim|bu hafta",
            "OverdueTasks", "Calendar"),
        Page("MyTasks", "/Tasks?mine=1&open=1", PlatformPermissions.Tasks.Default,
            "bana kaç görev atanmış|benim görevlerim|görev sayısı kaç",
            "OverdueTasks", "TaskAssign"),
        Page("ProjectsAtRisk", "/Projects", PlatformPermissions.Projects.Default,
            "kaç projem riskte|riskli projeler|proje durumu",
            "ProjectBudget", "OverdueTasks"),
        Page("GrantsSuitable", "/Grants", PlatformPermissions.Grants.Default,
            "bana uygun açık hibe var mı|uygun hibe|yeni hibe var mı",
            "GrantScore", "GrantInterest"),
        Page("MyApplications", "/Grants/MyApplications", PlatformPermissions.Grants.Default,
            "başvurularım ne durumda|başvuru sonucu|başvurum nerede|başvurularım",
            "GrantDeadlines", "GrantInterest"),
        Page("GrantDeadlines", "/Grants/MyApplications", PlatformPermissions.Grants.Default,
            "en yakın son başvuru ne zaman|son başvuru tarihi|hibe bitiş tarihi|hibe son gün",
            "MyApplications", "GrantsFind"),
        Page("CompanyGaps", "/CompanyProfile/Data", null,
            "hangi bilgilerim eksik|eksik kurum bilgisi",
            "CompanyData", "GrantScore")
    };

    /// <summary>Panel ilk açıldığında ve hiçbir şey anlaşılmadığında önerilen sorular.</summary>
    public static IReadOnlyList<string> Starters { get; } = new[]
    {
        "GrantsFind", "TaskCreate", "ExpenseCapture", "CompanyData", "MyApplications", "DocumentUpload"
    };

    public static AssistantQuestion? Find(string? key)
        => All.FirstOrDefault(q => string.Equals(q.Key, key, StringComparison.Ordinal));

    private static AssistantQuestion Page(string key, string url, string? permission, string phrases, params string[] related)
        => Create(key, url, false, permission, phrases, related);

    private static AssistantQuestion Modal(string key, string url, string permission, string phrases, params string[] related)
        => Create(key, url, true, permission, phrases, related);

    private static AssistantQuestion Create(string key, string url, bool isModal, string? permission, string phrases, string[] related)
        => new()
        {
            Key = key, Url = url, IsModal = isModal, Permission = permission,
            Phrases = phrases.Split('|'), Related = related
        };
}
