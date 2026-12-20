using Microsoft.EntityFrameworkCore;
using Volo.Abp.AuditLogging;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.FeatureManagement;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Authorizations;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.OpenIddict.Tokens;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;

using Apya.Platform.Customers;
using Apya.Platform.CustomerLedger;
using Apya.Platform.CashAccounts;
using Apya.Platform.CashMovements;
using Apya.Platform.Expenses;
using Apya.Platform.Incomes;
using Apya.Platform.ExchangeRates;
using Apya.Platform.FxRevaluations;
using Apya.Platform.Projects;
using Apya.Platform.ProjectBudgets;
using Apya.Platform.Grants;
using Apya.Platform.Tasks;
using Apya.Platform.Notifications;
using Apya.Platform.Macros;
using Apya.Platform.Feedbacks;
using Apya.Platform.Telemetry;
using Apya.Platform.IssueTasks;
using Apya.Platform.Calendars;
using Apya.Platform.Invoices;
using Apya.Platform.DynamicAssets;
using Apya.Platform.DynamicAssets.Webhooks;
using Apya.Platform.AssetRelations;

using Apya.Platform.Ai.Drafts;
using Apya.Platform.EntityFrameworkCore.Configuration;
using Apya.Platform.Ai;

namespace Apya.Platform.EntityFrameworkCore
{
    [ReplaceDbContext(typeof(IIdentityDbContext))]
    [ReplaceDbContext(typeof(ITenantManagementDbContext))]
    [ReplaceDbContext(typeof(IPermissionManagementDbContext))]
    [ReplaceDbContext(typeof(ISettingManagementDbContext))]
    [ReplaceDbContext(typeof(IFeatureManagementDbContext))]
    [ReplaceDbContext(typeof(IBackgroundJobsDbContext))]
    [ReplaceDbContext(typeof(IAuditLoggingDbContext))]
    [ReplaceDbContext(typeof(IOpenIddictDbContext))]
    [ConnectionStringName("Default")]
    public class PlatformDbContext :
        AbpDbContext<PlatformDbContext>,
        IIdentityDbContext,
        ITenantManagementDbContext,
        IPermissionManagementDbContext,
        ISettingManagementDbContext,
        IFeatureManagementDbContext,
        IBackgroundJobsDbContext,
        IAuditLoggingDbContext,
        IOpenIddictDbContext
    {
        // --- ABP Permission Management (IPermissionManagementDbContext) ---
        public DbSet<PermissionGroupDefinitionRecord> PermissionGroups { get; set; }
        public DbSet<PermissionDefinitionRecord> Permissions { get; set; }
        public DbSet<PermissionGrant> PermissionGrants { get; set; }

        // --- ABP Setting Management (ISettingManagementDbContext) ---
        public DbSet<Setting> Settings { get; set; }
        public DbSet<SettingDefinitionRecord> SettingDefinitionRecords { get; set; }

        // --- ABP Feature Management (IFeatureManagementDbContext) ---
        public DbSet<FeatureGroupDefinitionRecord> FeatureGroups { get; set; }
        public DbSet<FeatureDefinitionRecord> Features { get; set; }
        public DbSet<FeatureValue> FeatureValues { get; set; }

        // --- ABP Background Jobs (IBackgroundJobsDbContext) ---
        public DbSet<BackgroundJobRecord> BackgroundJobs { get; set; }

        // --- ABP Audit Logging (IAuditLoggingDbContext) ---
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<AuditLogExcelFile> AuditLogExcelFiles { get; set; }

        // --- ABP OpenIddict (IOpenIddictDbContext) ---
        public DbSet<OpenIddictApplication> Applications { get; set; }
        public DbSet<OpenIddictAuthorization> Authorizations { get; set; }
        public DbSet<OpenIddictScope> Scopes { get; set; }
        public DbSet<OpenIddictToken> Tokens { get; set; }

        /* --- CARİ (MÜŞTERİ) MODÜLÜ TABLOLARI --- */
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerLedgerEntry> CustomerLedgerEntries { get; set; }
        public DbSet<CashAccount> CashAccounts { get; set; }
        public DbSet<ExchangeRate> ExchangeRates { get; set; }
        public DbSet<CashMovement> CashMovements { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<IncomeEntry> IncomeEntries { get; set; }
        public DbSet<FxRevaluationSnapshot> FxRevaluationSnapshots { get; set; }

        /* --- PROJE MODÜLÜ TABLOLARI --- */
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectCategoryDefinition> ProjectCategories { get; set; }

        /* Proje bütçesi — kalem kırılımı, fonlama dilimleri, kesinti ve revizyon geçmişi */
        public DbSet<ProjectBudgetLine> ProjectBudgetLines { get; set; }
        public DbSet<FundingTranche> FundingTranches { get; set; }
        public DbSet<TrancheDeduction> TrancheDeductions { get; set; }
        public DbSet<BudgetRevision> BudgetRevisions { get; set; }
        public DbSet<BudgetRevisionLine> BudgetRevisionLines { get; set; }
        // (BUG-001) ProjectTask, ProjectSubTasks, ProjectTaskComments kaldırıldı.
        public DbSet<Grant> Grants { get; set; }
        public DbSet<GrantCall> GrantCalls { get; set; }
        public DbSet<GrantIssuer> GrantIssuers { get; set; }
        public DbSet<GrantIssuerSystem> GrantIssuerSystems { get; set; }
        public DbSet<GrantProgramSystem> GrantProgramSystems { get; set; }
        public DbSet<GrantProgramFile> GrantProgramFiles { get; set; }
        public DbSet<GrantReportRule> GrantReportRules { get; set; }
        public DbSet<GrantHistoryImport> GrantHistoryImports { get; set; }
        public DbSet<GrantHistoryProgram> GrantHistoryPrograms { get; set; }
        public DbSet<GrantHistoryPeriod> GrantHistoryPeriods { get; set; }
        public DbSet<GrantHistoryTypeCount> GrantHistoryTypeCounts { get; set; }
        public DbSet<GrantHistoryLink> GrantHistoryLinks { get; set; }
        public DbSet<GrantCriteriaTag> GrantCriteriaTags { get; set; }
        public DbSet<GrantEligibleCostItem> GrantEligibleCostItems { get; set; }
        public DbSet<GrantDocumentRequirement> GrantDocumentRequirements { get; set; }
        public DbSet<GrantStageTemplate> GrantStageTemplates { get; set; }
        public DbSet<GrantStageTemplateStep> GrantStageTemplateSteps { get; set; }
        public DbSet<GrantMatchWeight> GrantMatchWeights { get; set; }
        public DbSet<GrantSource> GrantSources { get; set; }
        public DbSet<GrantScrapeRun> GrantScrapeRuns { get; set; }
        public DbSet<GrantSourceItem> GrantSourceItems { get; set; }
        public DbSet<GrantDraftField> GrantDraftFields { get; set; }
        public DbSet<GrantBookmark> GrantBookmarks { get; set; }
        public DbSet<FirmProfile> FirmProfiles { get; set; }
        public DbSet<FirmProfileTag> FirmProfileTags { get; set; }
        public DbSet<FirmParameterDefinition> FirmParameterDefinitions { get; set; }
        public DbSet<FirmParameterValue> FirmParameterValues { get; set; }
        public DbSet<FirmParameterRecord> FirmParameterRecords { get; set; }
        public DbSet<GrantParameterCriterion> GrantParameterCriteria { get; set; }
        public DbSet<FirmDataExtraction> FirmDataExtractions { get; set; }
        public DbSet<FirmDataSuggestion> FirmDataSuggestions { get; set; }
        public DbSet<GrantApplication> GrantApplications { get; set; }
        public DbSet<GrantApplicationBudgetLine> GrantApplicationBudgetLines { get; set; }
        public DbSet<GrantApplicationFieldLock> GrantApplicationFieldLocks { get; set; }
        public DbSet<GrantApplicationMessage> GrantApplicationMessages { get; set; }
        public DbSet<GrantContract> GrantContracts { get; set; }
        public DbSet<GrantContractFile> GrantContractFiles { get; set; }
        public DbSet<GrantApplicationDocument> GrantApplicationDocuments { get; set; }
        public DbSet<GrantApplicationDocumentVersion> GrantApplicationDocumentVersions { get; set; }
        public DbSet<GrantApplicationActivity> GrantApplicationActivities { get; set; }
        public DbSet<GrantConsultingLog> GrantConsultingLogs { get; set; }
        public DbSet<GrantDecision> GrantDecisions { get; set; }
        public DbSet<GrantAppealItem> GrantAppealItems { get; set; }
        public DbSet<GrantReport> GrantReports { get; set; }
        public DbSet<GrantReportSection> GrantReportSections { get; set; }
        public DbSet<GrantNotificationTemplate> GrantNotificationTemplates { get; set; }
        public DbSet<GrantNotificationLog> GrantNotificationLogs { get; set; }
        public DbSet<GrantIdeaInvitation> GrantIdeaInvitations { get; set; }
        public DbSet<GrantIdeaInvitationRecipient> GrantIdeaInvitationRecipients { get; set; }
        public DbSet<GrantCallDailyStat> GrantCallDailyStats { get; set; }
        public DbSet<GrantLead> GrantLeads { get; set; }
        public DbSet<GrantInterest> GrantInterests { get; set; }
        public DbSet<GrantMeetingProposal> GrantMeetingProposals { get; set; }
        public DbSet<GrantRecommendation> GrantRecommendations { get; set; }
        public DbSet<GrantRecommendationEvent> GrantRecommendationEvents { get; set; }
        public DbSet<FirmProfileSnapshot> FirmProfileSnapshots { get; set; }
        public DbSet<GrantLearningEvent> GrantLearningEvents { get; set; }
        public DbSet<GrantDisbursementTranche> GrantDisbursementTranches { get; set; }
        public DbSet<GrantMilestone> GrantMilestones { get; set; }
        public DbSet<GrantApplicationTarget> GrantApplicationTargets { get; set; }


        /* --- ESKİ/DİĞER TASK MODÜLÜ TABLOLARI --- */
        public DbSet<TaskItem> Tasks { get; set; }
        // DİKKAT: Eski Task modülündeki yorumlar (Açık Adresiyle!)
        public DbSet<Apya.Platform.Tasks.TaskComment> TaskComments { get; set; }
        public DbSet<TaskAttachment> TaskAttachments { get; set; }
        public DbSet<TaskShareLink> TaskShareLinks { get; set; }
        public DbSet<TaskShareAccessLog> TaskShareAccessLogs { get; set; }
        public DbSet<TaskDependency> TaskDependencies { get; set; }
        public DbSet<TaskTimeLog> TaskTimeLogs { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<TaskTagAssignment> TaskTagAssignments { get; set; }
        public DbSet<TaskFeatureAssignment> TaskFeatureAssignments { get; set; }
        public DbSet<TaskChecklistItem> TaskChecklistItems { get; set; }
        public DbSet<TaskDocument> TaskDocuments { get; set; }
        public DbSet<TaskFormLink> TaskFormLinks { get; set; }
        public DbSet<TaskFavorite> TaskFavorites { get; set; }
        public DbSet<TaskWatcher> TaskWatchers { get; set; }
        public DbSet<TaskTemplate> TaskTemplates { get; set; }
        public DbSet<TaskTemplateItem> TaskTemplateItems { get; set; }
        public DbSet<TaskTemplateFeature> TaskTemplateFeatures { get; set; }
        public DbSet<TaskTemplateTag> TaskTemplateTags { get; set; }
        public DbSet<Apya.Platform.Projects.BoardColumn> BoardColumns { get; set; } // Faz 2: configure edilebilir kanban
        public DbSet<Apya.Platform.Projects.ProjectMember> ProjectMembers { get; set; } // Konsol 8. adım: ekip yönetimi
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<InvoiceItem> InvoiceItems { get; set; }
        public DbSet<Payment> Payments { get; set; }

        /* --- BİLDİRİM MODÜLÜ --- */
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationPreference> NotificationPreferences { get; set; }
        public DbSet<NotificationDevice> NotificationDevices { get; set; }
        public DbSet<NotificationTemplate> NotificationTemplates { get; set; }

        /* --- MAKRO EKRAN --- */
        public DbSet<MacroUsageDaily> MacroUsageDaily { get; set; }
        public DbSet<MacroSetting> MacroSettings { get; set; }

        /* --- GERİ BİLDİRİM MODÜLÜ --- */
        public DbSet<Feedback> Feedbacks { get; set; }
        public DbSet<FeedbackComment> FeedbackComments { get; set; }
        public DbSet<FeedbackAttachment> FeedbackAttachments { get; set; }
        public DbSet<FeedbackUpload> FeedbackUploads { get; set; }
        public DbSet<FeedbackActivity> FeedbackActivities { get; set; }

        /* --- İSTEMCİ HATA TELEMETRİSİ --- */
        public DbSet<ClientError> ClientErrors { get; set; }

        /* --- SİNYALDEN GÖREVE KÖPRÜSÜ --- */
        public DbSet<IssueTaskLink> IssueTaskLinks { get; set; }

        /* --- RIZA / KVKK OMURGASI --- */
        public DbSet<Apya.Platform.Consents.ConsentRecord> ConsentRecords { get; set; }

        /* --- KAYIT TALEPLERİ (giriş ekranı) --- */
        public DbSet<Apya.Platform.RegistrationRequests.RegistrationRequest> RegistrationRequests { get; set; }

        /* --- HİZMET PROTOKOLLERİ (host ↔ kiracı sözleşmesi) --- */
        public DbSet<Apya.Platform.Agreements.ServiceAgreement> ServiceAgreements { get; set; }

        /* --- FATURALAMA (host → kiracı) --- */
        public DbSet<Apya.Platform.Billing.SubscriptionInvoice> SubscriptionInvoices { get; set; }
        public DbSet<Apya.Platform.Billing.SubscriptionPayment> SubscriptionPayments { get; set; }

        /* --- SÜRÜM NOTU YAYIN KARARLARI (host) --- */
        public DbSet<Apya.Platform.ReleaseNotes.ReleaseNotePublication> ReleaseNotePublications { get; set; }

        /* --- DASHBOARD --- */
        public DbSet<Apya.Platform.Dashboard.DashboardLayout> DashboardLayouts { get; set; }

        /* --- TAKVİM MODÜLÜ --- */
        public DbSet<ExternalCalendarAccount> ExternalCalendarAccounts { get; set; }
        public DbSet<CalendarSyncMapping> CalendarSyncMappings { get; set; }
        public DbSet<CalendarSyncLogEntry> CalendarSyncLogEntries { get; set; }
        public DbSet<CalendarFeedToken> CalendarFeedTokens { get; set; }
        public DbSet<IcalSubscription> IcalSubscriptions { get; set; }

        /* --- DOKÜMAN (WIKI) MODÜLÜ --- */
        public DbSet<Apya.Platform.Documents.Document> Documents { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentAttachment> DocumentAttachments { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentAccessLog> DocumentAccessLogs { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentFile> DocumentFiles { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentType> DocumentTypes { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentTypeField> DocumentTypeFields { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentFieldValue> DocumentFieldValues { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentTag> DocumentTags { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentFileTag> DocumentFileTags { get; set; }
        public DbSet<ProjectWorkStep> ProjectWorkSteps { get; set; }
        public DbSet<ProjectIndicator> ProjectIndicators { get; set; }
        public DbSet<ProjectIndicatorEntry> ProjectIndicatorEntries { get; set; }
        public DbSet<Apya.Platform.Documents.CompliancePackage> CompliancePackages { get; set; }
        public DbSet<Apya.Platform.Documents.ComplianceRequirement> ComplianceRequirements { get; set; }
        public DbSet<Apya.Platform.Documents.ComplianceAssignment> ComplianceAssignments { get; set; }
        public DbSet<Apya.Platform.Documents.ComplianceItemState> ComplianceItemStates { get; set; }
        public DbSet<Apya.Platform.Documents.ReportTemplate> ReportTemplates { get; set; }
        public DbSet<Apya.Platform.Documents.ReportSection> ReportSections { get; set; }
        public DbSet<Apya.Platform.Documents.ReportRun> ReportRuns { get; set; }
        public DbSet<Apya.Platform.Documents.DeliveryPackage> DeliveryPackages { get; set; }
        public DbSet<Apya.Platform.Documents.DeliveryPackageItem> DeliveryPackageItems { get; set; }
        public DbSet<Apya.Platform.Documents.ExternalShareLink> ExternalShareLinks { get; set; }
        public DbSet<Apya.Platform.Documents.ExternalShareAccessLog> ExternalShareAccessLogs { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentRule> DocumentRules { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentRuleCondition> DocumentRuleConditions { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentRuleAction> DocumentRuleActions { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentRuleRun> DocumentRuleRuns { get; set; }
        public DbSet<Apya.Platform.DataTransfers.DataTransferTemplate> DataTransferTemplates { get; set; }
        public DbSet<Apya.Platform.DataTransfers.DataTransferTemplateVersion> DataTransferTemplateVersions { get; set; }
        public DbSet<Apya.Platform.DataTransfers.DataTransferRun> DataTransferRuns { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentSuggestionDismissal> DocumentSuggestionDismissals { get; set; }
        public DbSet<Apya.Platform.Documents.ReportSchedule> ReportSchedules { get; set; }
        public DbSet<Apya.Platform.Documents.ReportSubscriber> ReportSubscribers { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentFieldPermission> DocumentFieldPermissions { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentIntegration> DocumentIntegrations { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentExpenseMatch> DocumentExpenseMatches { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentIncomeLink> DocumentIncomeLinks { get; set; }
        public DbSet<Apya.Platform.Documents.DocumentInvoiceLink> DocumentInvoiceLinks { get; set; }
        public DbSet<ProjectRisk> ProjectRisks { get; set; }

        /* --- AI MODÜLÜ --- */
        public DbSet<DraftBatch> DraftBatches { get; set; }
        public DbSet<DraftTaskItem> DraftTasks { get; set; }
        public DbSet<AiRequest> AiRequests { get; set; }
        public DbSet<AiDecisionTrace> AiDecisionTraces { get; set; }
        public DbSet<Apya.Platform.Ai.Tenants.TenantAiSettings> TenantAiSettings { get; set; }

        /* --- AI DEĞERLENDİRME MERKEZİ — PROMPT YÖNETİMİ (S1) --- */
        public DbSet<Apya.Platform.Ai.Prompts.PromptCategory> AiPromptCategories { get; set; }
        public DbSet<Apya.Platform.Ai.Prompts.Prompt> AiPrompts { get; set; }
        public DbSet<Apya.Platform.Ai.Prompts.PromptVersion> AiPromptVersions { get; set; }

        /* --- AI DEĞERLENDİRME MERKEZİ — PROVIDER YAPILANDIRMASI (S2) --- */
        public DbSet<Apya.Platform.Ai.Providers.AiProviderConfig> AiProviderConfigs { get; set; }

        /* --- AI DEĞERLENDİRME MERKEZİ — DEĞERLENDİRME PIPELINE (S3) --- */
        public DbSet<Apya.Platform.Ai.Bindings.AiFormBinding> AiFormBindings { get; set; }
        public DbSet<Apya.Platform.Ai.Evaluations.AiEvaluation> AiEvaluations { get; set; }
        public DbSet<Apya.Platform.Ai.Evaluations.AiEvaluationResult> AiEvaluationResults { get; set; }

        /* --- AI DEĞERLENDİRME MERKEZİ — WORKFLOW (S4) --- */
        public DbSet<Apya.Platform.Ai.Workflows.AiWorkflow> AiWorkflows { get; set; }
        public DbSet<Apya.Platform.Ai.Workflows.AiWorkflowRule> AiWorkflowRules { get; set; }

        /* --- DİNAMİK VARLIKLAR (DYNAMIC ASSETS) MODÜLÜ --- */
        public DbSet<AppDocument> AppDocuments { get; set; }
        public DbSet<AppBlock> AppBlocks { get; set; }
        public DbSet<AppResponse> AppResponses { get; set; }
        public DbSet<FormCategory> FormCategories { get; set; }
        public DbSet<ResponseComment> ResponseComments { get; set; }

        /* --- POLİMORFİK BAĞLANTI (ASSET RELATIONS) MODÜLÜ --- */
        public DbSet<EntityLink> EntityLinks { get; set; }

        /* --- WEBHOOK (DYNAMIC ASSETS WEBHOOKS) MODÜLÜ --- */
        public DbSet<WebhookSubscription> WebhookSubscriptions { get; set; }
        public DbSet<WebhookDeliveryLog> WebhookDeliveryLogs { get; set; }


        #region Entities from the Modules

        //Identity
        public DbSet<IdentityUser> Users { get; set; }
        public DbSet<IdentityRole> Roles { get; set; }
        public DbSet<IdentityClaimType> ClaimTypes { get; set; }
        public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
        public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
        public DbSet<IdentityLinkUser> LinkUsers { get; set; }
        public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
        public DbSet<IdentitySession> Sessions { get; set; }

        public DbSet<ProjectAttachment> ProjectAttachments { get; set; }

        // Tenant Management
        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<TenantConnectionString> TenantConnectionStrings { get; set; }

        public DbSet<Apya.Platform.Tenants.TenantProfile> TenantProfiles { get; set; }

        public DbSet<Apya.Platform.Tenants.TenantSubscription> TenantSubscriptions { get; set; }

        public DbSet<Apya.Platform.Tenants.PlatformPackage> PlatformPackages { get; set; }
        public DbSet<Apya.Platform.Tenants.PlatformPackageFeature> PlatformPackageFeatures { get; set; }
        public DbSet<Apya.Platform.Tenants.PlatformPackagePermission> PlatformPackagePermissions { get; set; }

        #endregion

        public PlatformDbContext(DbContextOptions<PlatformDbContext> options)
            : base(options)
        {

        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Provider-özel SQL parçaları için (filtered index WHERE, kolon tipi remap).
            var isSqlServer = Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer";

            /* Include modules to your migration db context */
            builder.ConfigurePermissionManagement();
            builder.ConfigureSettingManagement();
            builder.ConfigureBackgroundJobs();
            builder.ConfigureAuditLogging();
            builder.ConfigureIdentity();
            builder.ConfigureOpenIddict();
            builder.ConfigureFeatureManagement();
            builder.ConfigureTenantManagement();

            /* AI bounded context — entity mappings come in 109.3 */
            builder.ConfigureAi();

            /* --- TENANT PROFILE YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.Tenants.TenantProfile>(b => 
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TenantProfiles", PlatformConsts.DbSchema);
                b.ConfigureByConvention(); // Auto configure for the base class props
                // 1:1 ilişki. Tekillik yalnız CANLI satırlar arasında: ABP soft-delete satırı
                // tabloda bırakır, filtresiz UNIQUE onun anahtarını kalıcı rezerve ediyordu —
                // silinen profilin yerine yenisi açılamıyordu (duplicate key → 500).
                b.HasIndex(x => x.TenantId).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.Property(x => x.TaxNumber).HasMaxLength(50);
                b.Property(x => x.CorporateEmail).HasMaxLength(256);
                // Kayıt talebinden birebir taşınır: uzunluklar talepteki sınırla aynı,
                // yoksa taşıma sırasında kırpma ya da taşma hatası olurdu.
                b.Property(x => x.LegalName).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxCompanyNameLength);
                b.Property(x => x.LegalRepresentativeTitle).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxAuthorizedTitleLength);
                b.Property(x => x.LegalRepresentativeEmail).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxEmailLength);
                // Paket (edition): mevcut profiller migration'da Basic'e düşsün (enum 0 değil).
                b.Property(x => x.PackageCode).HasDefaultValue(Apya.Platform.Tenants.PackageCode.Basic);
            });

            /* --- ABONELİK (PAKET SÜRESİ) — host-side, TenantProfile ile aynı ray --- */
            builder.Entity<Apya.Platform.Tenants.TenantSubscription>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TenantSubscriptions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ExternalReference).HasMaxLength(128);
                // Yürürlükteki aboneliği bulma sorgusu: süre işleyicisi her turda, kiracı
                // listesi her sayfada sorar. TenantId tek başına yetmez — geçmiş satırlar
                // (Superseded/Expired) zamanla birikir.
                b.HasIndex(x => new { x.TenantId, x.Status });
                // Süre işleyicisinin tarama sorgusu: bitişi gelmiş satırlar.
                b.HasIndex(x => x.EndDate);
            });

            /* --- PAKET (EDITION) — Faz 2: host-side, düzenlenebilir --- */
            builder.Entity<Apya.Platform.Tenants.PlatformPackage>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "PlatformPackages", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(64);
                b.Property(x => x.Description).HasMaxLength(256);
                // Silinen paketin kodu yeniden kullanılabilmeli: soft-delete satırı anahtarı
                // rezerve etmesin.
                b.HasIndex(x => x.Code).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasMany(x => x.Features).WithOne().HasForeignKey(f => f.PackageId).IsRequired();
                b.HasMany(x => x.Permissions).WithOne().HasForeignKey(p => p.PackageId).IsRequired();
            });
            builder.Entity<Apya.Platform.Tenants.PlatformPackageFeature>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "PlatformPackageFeatures", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FeatureName).IsRequired().HasMaxLength(128);
                b.Property(x => x.Value).IsRequired().HasMaxLength(64);
                b.HasIndex(x => new { x.PackageId, x.FeatureName }).IsUnique();
            });
            builder.Entity<Apya.Platform.Tenants.PlatformPackagePermission>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "PlatformPackagePermissions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.PermissionName).IsRequired().HasMaxLength(128);
                // Soft-delete YOK (Entity<Guid>) → filtresiz tekil indeks güvenli:
                // çıkarılan izin satırı gerçekten silinir, tekrar eklenebilir.
                b.HasIndex(x => new { x.PackageId, x.PermissionName }).IsUnique();
            });

            /* --- CARİ (MÜŞTERİ) MODÜLÜ YAPILANDIRMASI --- */
            builder.Entity<Customer>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Customers", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(CustomerConsts.MaxNameLength);
                b.Property(x => x.TaxNumber).HasMaxLength(CustomerConsts.MaxTaxNumberLength);
                b.Property(x => x.TaxOffice).HasMaxLength(CustomerConsts.MaxTaxOfficeLength);
                b.Property(x => x.Address).HasMaxLength(CustomerConsts.MaxAddressLength);
                b.Property(x => x.Phone).HasMaxLength(CustomerConsts.MaxPhoneLength);
                b.Property(x => x.Email).HasMaxLength(CustomerConsts.MaxEmailLength);
                b.Property(x => x.Notes).HasMaxLength(CustomerConsts.MaxNotesLength);
                b.HasIndex(x => new { x.TenantId, x.Name });
                b.HasIndex(x => new { x.TenantId, x.IsActive });
            });

            /* --- CARİ HAREKET (CUSTOMER LEDGER) MODÜLÜ YAPILANDIRMASI — APYA-142 --- */
            builder.Entity<CustomerLedgerEntry>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CustomerLedgerEntries", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.Property(x => x.Currency).IsRequired().HasMaxLength(CustomerLedgerConsts.CurrencyLength);
                b.Property(x => x.Description).HasMaxLength(CustomerLedgerConsts.MaxDescriptionLength);
                b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
                b.HasIndex(x => new { x.TenantId, x.CustomerId, x.EntryDate });
                b.HasIndex(x => x.ReferenceId);
            });

            /* --- KASA MODÜLÜ YAPILANDIRMASI — APYA-133 --- */
            builder.Entity<CashAccount>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CashAccounts", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(CashAccountConsts.MaxNameLength);
                b.Property(x => x.Currency).IsRequired().HasMaxLength(CashAccountConsts.CurrencyLength);
                b.Property(x => x.Description).HasMaxLength(CashAccountConsts.MaxDescriptionLength);
                b.Property(x => x.BankName).HasMaxLength(CashAccountConsts.MaxBankNameLength);
                b.Property(x => x.Branch).HasMaxLength(CashAccountConsts.MaxBranchLength);
                b.Property(x => x.Iban).HasMaxLength(CashAccountConsts.MaxIbanLength);
                b.Property(x => x.OpeningBalance).HasColumnType("decimal(18,2)");
                b.HasIndex(x => new { x.TenantId, x.Name });
                b.HasIndex(x => new { x.TenantId, x.Type });
            });

            /* --- YIL SONU DEĞERLEME MODÜLÜ YAPILANDIRMASI — APYA-138 --- */
            builder.Entity<FxRevaluationSnapshot>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FxRevaluationSnapshots", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.TotalTryValue).HasColumnType("decimal(18,2)");
                b.Property(x => x.Notes).HasMaxLength(500);
                b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SnapshotId).IsRequired();
                b.HasIndex(x => new { x.TenantId, x.AsOfDate });
            });
            builder.Entity<FxRevaluationLine>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FxRevaluationLines", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.CashAccountName).IsRequired().HasMaxLength(200);
                b.Property(x => x.Currency).IsRequired().HasMaxLength(3);
                b.Property(x => x.Balance).HasColumnType("decimal(18,2)");
                b.Property(x => x.Rate).HasColumnType("decimal(18,6)");
                b.Property(x => x.TryValue).HasColumnType("decimal(18,2)");
            });

            /* --- GİDER MODÜLÜ YAPILANDIRMASI — APYA-135 --- */
            builder.Entity<Expense>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Expenses", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(ExpenseConsts.MaxTitleLength);
                b.Property(x => x.Description).HasMaxLength(ExpenseConsts.MaxDescriptionLength);
                b.Property(x => x.Currency).IsRequired().HasMaxLength(ExpenseConsts.CurrencyLength);
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.HasOne<CashAccount>().WithMany().HasForeignKey(x => x.CashAccountId).OnDelete(DeleteBehavior.Restrict);
                // Gösterge paneli aylık gelir-gider grafiği ve dönem istatistikleri:
                // TenantId eşitlik + ExpenseDate aralığı → SUM(Amount) / COUNT, isteğe bağlı
                // ProjectId süzgeci. ProjectId/Amount/IsDeleted INCLUDE'da → toplama indekste biter.
                b.HasIndex(x => new { x.TenantId, x.ExpenseDate })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(Expense.ProjectId), nameof(Expense.Amount), "IsDeleted" });
                b.HasIndex(x => new { x.TenantId, x.Category });
                b.HasIndex(x => x.ProjectId);
                // PR-3a: proje Finans paneli — projenin harcamaları tarih sıralı
                // listelenir (handoff veri kuralı: Expense(ProjectId, Date)).
                b.HasIndex(x => new { x.ProjectId, x.ExpenseDate });
                b.HasIndex(x => x.TaskId);
                b.HasIndex(x => x.CustomerId);
                // Kalem tablosundaki "Harcanan" kolonu bu indeks üzerinden toplanır.
                // FK KURULMADI: kalem silinince gideri de silmek ya da güncellemek
                // istemiyoruz — silme zaten ProjectBudgetManager'da bağlı kayıt varsa
                // reddediliyor, ikinci bir kaskad davranışı yalnız sürpriz üretir.
                b.HasIndex(x => x.BudgetLineId);
                b.Property(x => x.BookAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.BookRate).HasColumnType("decimal(18,6)");
                b.Property(x => x.DonorAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.DonorRate).HasColumnType("decimal(18,6)");
            });

            /* --- GELİR MODÜLÜ YAPILANDIRMASI — APYA-142d --- */
            builder.Entity<IncomeEntry>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "IncomeEntries", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(IncomeConsts.MaxTitleLength);
                b.Property(x => x.Description).HasMaxLength(IncomeConsts.MaxDescriptionLength);
                b.Property(x => x.Currency).IsRequired().HasMaxLength(IncomeConsts.CurrencyLength);
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                // Gider tarafındaki notla aynı: aylık net ve dönem toplamları için kapsayıcı.
                b.HasIndex(x => new { x.TenantId, x.IncomeDate })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(IncomeEntry.ProjectId), nameof(IncomeEntry.Amount), "IsDeleted" });
                b.HasIndex(x => new { x.TenantId, x.Category });
                b.HasIndex(x => x.ProjectId);
                b.HasIndex(x => x.TaskId);
                b.HasIndex(x => x.CustomerId);
                b.HasIndex(x => x.BudgetLineId); // gerekçe: Expense tarafındaki notla aynı
                b.Property(x => x.BookAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.BookRate).HasColumnType("decimal(18,6)");
                b.Property(x => x.DonorAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.DonorRate).HasColumnType("decimal(18,6)");
            });

            /* --- PROJE BÜTÇESİ — kalem / dilim / kesinti / revizyon --- */
            builder.Entity<ProjectBudgetLine>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectBudgetLines", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Code).HasMaxLength(ProjectBudgetConsts.MaxCodeLength);
                b.Property(x => x.Name).IsRequired().HasMaxLength(ProjectBudgetConsts.MaxNameLength);
                b.Property(x => x.Justification).HasMaxLength(ProjectBudgetConsts.MaxJustificationLength);
                b.Property(x => x.PlannedAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.ApprovedAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.TransferLimitPercent).HasColumnType("decimal(5,2)");
                b.Property(x => x.GrantAmount).HasColumnType("decimal(18,2)");
                b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.ProjectId, x.Order });
                // Üst kalem bağı FK DEĞİL (soft-delete'i engellemez); alt kalemi olan
                // kalemin silinmesini ProjectBudgetManager reddeder. İndeks o sorgu için.
                b.HasIndex(x => x.ParentId);
                // Kod tekilliği VERİTABANINDA zorlanmaz: boş kod serbest ve soft-delete
                // ile silinmiş bir kalemin kodu yeniden kullanılabilmeli. Kural
                // ProjectBudgetManager.EnsureCodeIsFreeAsync'te (silinmişleri saymaz).
                b.HasIndex(x => new { x.ProjectId, x.Code });
                // FIN-04: kaynak başvuru satırına FK KURULMADI (satır silinse de proje
                // bütçesi durmalı); indeks "bu başvuru satırından doğan kalem hangisi" sorgusu için.
                b.HasIndex(x => x.SourceGrantLineId);
            });

            builder.Entity<FundingTranche>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FundingTranches", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).HasMaxLength(ProjectBudgetConsts.MaxNameLength);
                b.Property(x => x.Note).HasMaxLength(ProjectBudgetConsts.MaxNoteLength);
                b.Property(x => x.PlannedAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.ReceivedAmount).HasColumnType("decimal(18,2)");
                b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.ProjectId, x.SequenceNo });
                b.HasIndex(x => x.IncomeEntryId);
                // CNV-01: kaynak hibe dilimine FK KURULMADI; indeks iki defteri eşlemek için.
                b.HasIndex(x => x.SourceGrantTrancheId);
                b.HasMany(x => x.Deductions).WithOne().HasForeignKey(x => x.TrancheId).IsRequired();
            });

            builder.Entity<TrancheDeduction>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TrancheDeductions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Reason).IsRequired().HasMaxLength(ProjectBudgetConsts.MaxReasonLength);
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.HasIndex(x => x.TrancheId);
                b.HasIndex(x => x.BudgetRevisionId);
            });

            builder.Entity<BudgetRevision>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "BudgetRevisions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Reason).HasMaxLength(ProjectBudgetConsts.MaxReasonLength);
                b.Property(x => x.TotalApprovedAmount).HasColumnType("decimal(18,2)");
                b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.ProjectId, x.RevisionNo });
                b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.BudgetRevisionId).IsRequired();
            });

            builder.Entity<BudgetRevisionLine>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "BudgetRevisionLines", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.PreviousAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.NewAmount).HasColumnType("decimal(18,2)");
                b.HasIndex(x => x.BudgetLineId);
            });

            /* --- KASA HAREKETİ MODÜLÜ YAPILANDIRMASI — APYA-134 --- */
            builder.Entity<CashMovement>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CashMovements", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.Property(x => x.Description).HasMaxLength(CashMovementConsts.MaxDescriptionLength);
                b.HasOne<CashAccount>().WithMany().HasForeignKey(x => x.CashAccountId).OnDelete(DeleteBehavior.Cascade);
                // Kasa bakiyesi (Kasalar + Finans Merkezi, aktif hesap BAŞINA çağrılıyor):
                // TenantId + CashAccountId seek, ardından Direction'a göre iki ayrı SUM.
                // Direction/Amount/IsDeleted INCLUDE'a alınınca toplama tamamen indekste
                // biter — hesabın her hareketi için kümelenmiş indekse dönmek kalkar.
                // IsDeleted filtreye DEĞİL INCLUDE'a kondu: bu indeks tarih sıralı hareket
                // listesini de besliyor ve soft-delete süzgeci kapalı okumaları bozmamalı.
                b.HasIndex(x => new { x.TenantId, x.CashAccountId, x.MovementDate })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(CashMovement.Direction), nameof(CashMovement.Amount), "IsDeleted" });

                // Hesap süzgeci OLMADAN tarih sıralı hareket listesi ve gösterge panelinin
                // nakit akışı toplamı: mevcut indekste MovementDate 3. anahtar olduğu için
                // seek edilemiyordu. Eşitlik (TenantId) önce, aralık/sıralama (MovementDate) sonra.
                b.HasIndex(x => new { x.TenantId, x.MovementDate })
                    .HasDatabaseName("IX_AppCashMovements_TenantId_MovementDate")
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(CashMovement.CashAccountId), nameof(CashMovement.Direction), nameof(CashMovement.Amount) })
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");

                b.HasIndex(x => x.ReferenceId);
            });

            /* --- KUR MODÜLÜ YAPILANDIRMASI — APYA-137 --- */
            builder.Entity<ExchangeRate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ExchangeRates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FromCurrency).IsRequired().HasMaxLength(ExchangeRateConsts.CurrencyLength);
                b.Property(x => x.ToCurrency).IsRequired().HasMaxLength(ExchangeRateConsts.CurrencyLength);
                b.Property(x => x.Rate).HasColumnType("decimal(18,6)");
                b.HasIndex(x => new { x.TenantId, x.FromCurrency, x.ToCurrency, x.RateDate });
            });

            /* --- PROJE MODÜLÜ YAPILANDIRMASI --- */

            builder.Entity<Project>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Projects", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.Code).IsRequired().HasMaxLength(32);
                b.Property(x => x.CoverImageFileName).HasMaxLength(256);
                // Faz 3 · Durum int saklanır; mevcut satırlar göçte Active (1) olur. Modelde varsayılan
                // YOK: Planned (0) CLR varsayılanı olduğundan EF onu "atanmamış" sayıp DB varsayılanını yazardı.
                b.Property(x => x.StatusReason).HasMaxLength(Project.MaxStatusReasonLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId);
                // APYA-132: Customer ilişkisi + Type filtreleme
                b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.SetNull);
                b.HasIndex(x => x.CustomerId);
                b.HasOne<ProjectCategoryDefinition>().WithMany()
                    .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
                b.HasIndex(x => new { x.TenantId, x.CategoryId });
                // Kur köprüsü: donör PB'si boşsa proje tek defterlidir.
                b.Property(x => x.DonorCurrency).HasMaxLength(3);
                b.Property(x => x.FixedDonorRate).HasColumnType("decimal(18,6)");
                b.Property(x => x.SupportRatePercent).HasColumnType("decimal(5,2)");
                b.Property(x => x.VatExemptionCertificateNo).HasMaxLength(VatExemptionConsts.MaxCertificateNoLength);
                // FIN-07: Açık hassasiyet yoktu — SQL Server varsayılanı (18,2), PostgreSQL ise
                // sınırsız numeric kullanıyordu; aynı tutar iki veritabanında farklı saklanabiliyordu.
                b.Property(x => x.TotalBudget).HasColumnType("decimal(18,2)");
                b.Property(x => x.HourlyRate).HasColumnType("decimal(18,2)");

                // CNV-07: Proje kodu KİRACI BAZINDA tekildir. Kod "oku + artır" ile üretiliyor;
                // eşzamanlı iki oluşturma aynı kodu alabiliyordu ve bunu durduran bir şey yoktu.
                // Silinmiş projenin kodu yeniden kullanılabilsin diye indeks yalnız canlı satırlarda.
                b.HasIndex(x => new { x.TenantId, x.Code })
                    .IsUnique()
                    .HasDatabaseName("IX_AppProjects_TenantId_Code")
                    .HasFilter(isSqlServer
                        ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0"
                        : "\"TenantId\" IS NOT NULL AND \"IsDeleted\" = false");
                // Host (TenantId NULL) projeleri: PostgreSQL'de NULL'lar birbirinden farklı
                // sayıldığı için yukarıdaki indeks orada tekilliği korumaz (bkz. Invoice).
                b.HasIndex(x => x.Code)
                    .IsUnique()
                    .HasDatabaseName("IX_AppProjects_Code_Host")
                    .HasFilter(isSqlServer
                        ? "[TenantId] IS NULL AND [IsDeleted] = 0"
                        : "\"TenantId\" IS NULL AND \"IsDeleted\" = false");
            });

            /* --- PROJE KATEGORİSİ TANIMLARI --- */
            builder.Entity<ProjectCategoryDefinition>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectCategories", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(ProjectCategoryConsts.MaxNameLength);
                b.Property(x => x.Icon).IsRequired().HasMaxLength(ProjectCategoryConsts.MaxIconLength);
                b.Property(x => x.Tone).IsRequired().HasMaxLength(ProjectCategoryConsts.MaxToneLength);
                // Sistem kayıtları TenantId = null ile global tutulur; aynı ad kiracı
                // içinde tekrarlanamaz ama farklı kiracılar aynı adı kullanabilir.
                // Tekillik yalnız CANLI satırlar arasında: ABP soft-delete satırı tabloda
                // bırakır, filtresiz UNIQUE onun anahtarını kalıcı rezerve ediyordu —
                // silinen kategori aynı adla yeniden açılamıyordu (SQL 2601, canlı
                // doğrulandı 2026-09-04). NULL kiracı satırları da kapsanır: SQL Server
                // NULL'ları eşit saydığı için sistem kayıtları kendi içinde tekil kalır
                // (üretim indeksi zaten böyle; migration'daki tanım filtresizdi).
                b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.SystemKey);
            });

            builder.Entity<Grant>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Grants", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.Issuer).IsRequired().HasMaxLength(64);
                b.Property(x => x.MinMatchScore).IsRequired();
                b.Property(x => x.MaxAmount).IsRequired();
                b.Property(x => x.EligibleCompanySizes).IsRequired().HasDefaultValue(0);
                b.Property(x => x.EligibleApplicantTypes).IsRequired().HasDefaultValue(0);
                b.Property(x => x.ClosedToPlatformApplicants).IsRequired().HasDefaultValue(false);
                b.Property(x => x.ExternalApplicantTypes).IsRequired().HasDefaultValue(0);
                b.Property(x => x.TurkeyParticipation).IsRequired().HasDefaultValue(GrantTurkeyParticipation.Belirtilmemis);
                b.Property(x => x.GeographicScope).IsRequired().HasDefaultValue(GrantGeographicScope.Belirtilmemis);
                b.Property(x => x.CallCycle).IsRequired().HasDefaultValue(GrantCallCycle.Belirtilmemis);
                b.Property(x => x.SupportType).IsRequired().HasDefaultValue(GrantSupportType.Belirtilmemis);
                b.Property(x => x.SourceUrl).HasMaxLength(512);
                b.Property(x => x.LogoUrl).HasMaxLength(512);
                b.Property(x => x.Objective).HasMaxLength(2000);
                b.Property(x => x.Priorities).HasMaxLength(4000);
                b.Property(x => x.EligibleApplicants).HasMaxLength(2000);
                b.Property(x => x.MinAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.Currency).IsRequired().HasMaxLength(GrantCurrencies.MaxLength).HasDefaultValue(GrantCurrencies.Try);
                b.Ignore(x => x.HasTryAmounts);
                b.Ignore(x => x.TryMaxAmount);
                b.Ignore(x => x.TryMinAmount);
                b.Property(x => x.PosterFileName).HasMaxLength(256);
                b.Property(x => x.MinRevenue).HasColumnType("decimal(18,2)");
                b.Property(x => x.MaxRevenue).HasColumnType("decimal(18,2)");
                b.HasOne<GrantStageTemplate>().WithMany().HasForeignKey(x => x.StageTemplateId).OnDelete(DeleteBehavior.SetNull);
                b.HasOne<GrantIssuer>().WithMany().HasForeignKey(x => x.IssuerId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<GrantIssuer>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantIssuers", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantIssuerConsts.MaxNameLength);
                b.Property(x => x.NormalizedName).IsRequired().HasMaxLength(GrantIssuerConsts.MaxNameLength);
                // Yalnız ad: TenantId hep null ve PostgreSQL tekil indekste NULL'ları farklı sayar.
                b.HasIndex(x => x.NormalizedName).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantIssuerSystem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantIssuerSystems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantIssuerConsts.MaxSystemNameLength);
                b.Property(x => x.Url).HasMaxLength(GrantIssuerConsts.MaxSystemUrlLength);
                b.HasOne<GrantIssuer>().WithMany(i => i.Systems).HasForeignKey(x => x.IssuerId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.IssuerId, x.Purpose });
            });

            builder.Entity<GrantProgramSystem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantProgramSystems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantIssuerConsts.MaxSystemNameLength);
                b.Property(x => x.Url).HasMaxLength(GrantIssuerConsts.MaxSystemUrlLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantId, x.Purpose });
            });

            builder.Entity<GrantProgramFile>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantProgramFiles", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantProgramFileConsts.MaxNameLength);
                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(GrantProgramFileConsts.MaxStoredFileNameLength);
                b.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(GrantProgramFileConsts.MaxOriginalFileNameLength);
                b.Property(x => x.ContentHash).IsRequired().HasMaxLength(GrantProgramFileConsts.ContentHashLength);
                b.Property(x => x.SourceUrl).HasMaxLength(GrantProgramFileConsts.MaxSourceUrlLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                // Aynı anda yüklenen iki yeni sürümden biri burada düşer; serinin tek güncel satırı kalır.
                b.HasIndex(x => new { x.GrantId, x.SeriesId, x.VersionNo }).IsUnique();
            });

            builder.Entity<GrantReportRule>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantReportRules", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantReportRuleConsts.MaxNameLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantId, x.Order });
            });

            builder.Entity<GrantHistoryImport>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantHistoryImports", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FileName).IsRequired().HasMaxLength(GrantHistoryConsts.MaxFileNameLength);
                b.Property(x => x.ContentHash).IsRequired().HasMaxLength(GrantHistoryConsts.SourceKeyLength);
            });

            builder.Entity<GrantHistoryProgram>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantHistoryPrograms", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.SourceKey).IsRequired().HasMaxLength(GrantHistoryConsts.SourceKeyLength);
                b.Property(x => x.Funder).IsRequired().HasMaxLength(GrantHistoryConsts.MaxFunderLength);
                b.Property(x => x.Name).IsRequired().HasMaxLength(GrantHistoryConsts.MaxNameLength);
                b.Property(x => x.PartnershipNote).HasMaxLength(GrantHistoryConsts.MaxPartnershipNoteLength);
                b.Property(x => x.MinAmount).HasPrecision(18, 2);
                b.Property(x => x.MaxAmount).HasPrecision(18, 2);
                b.Property(x => x.Currency).HasMaxLength(GrantCurrencies.MaxLength);
                b.Property(x => x.SourceUrl).HasMaxLength(GrantHistoryConsts.MaxUrlLength);
                // Yeni sürüm aynı programı bu anahtarla bulur; iki satır eşlemeyi belirsizleştirirdi.
                b.HasIndex(x => x.SourceKey).IsUnique();
            });

            builder.Entity<GrantHistoryPeriod>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantHistoryPeriods", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Label).IsRequired().HasMaxLength(GrantHistoryConsts.MaxPeriodLabelLength);
                b.Property(x => x.AwardedAmount).HasPrecision(18, 2);
                b.Property(x => x.SourceUrl).HasMaxLength(GrantHistoryConsts.MaxUrlLength);
                b.HasOne<GrantHistoryProgram>().WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<GrantHistoryTypeCount>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantHistoryTypeCounts", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<GrantHistoryPeriod>().WithMany().HasForeignKey(x => x.PeriodId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.PeriodId, x.Type }).IsUnique();
            });

            builder.Entity<GrantHistoryLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantHistoryLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.DismissedFields).IsRequired().HasMaxLength(GrantHistoryConsts.MaxDismissedFieldsLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasOne<GrantHistoryProgram>().WithMany().HasForeignKey(x => x.HistoryProgramId).OnDelete(DeleteBehavior.Restrict);
                b.HasIndex(x => x.GrantId).IsUnique();
            });

            builder.Entity<GrantCall>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantCalls", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Period).IsRequired().HasMaxLength(32);
                b.Property(x => x.Reference).HasMaxLength(64);
                b.Property(x => x.SourceUrl).HasMaxLength(512);
                b.Property(x => x.ClosureReason).IsRequired().HasDefaultValue(GrantCallClosureReason.Belirtilmemis);
                b.Property(x => x.VerificationStatus).IsRequired().HasDefaultValue(GrantCallVerificationStatus.Dogrulanmadi);
                b.Property(x => x.AnnouncementImageUrl).HasMaxLength(512);
                b.Property(x => x.ImageSourceUrl).HasMaxLength(512);
                b.Property(x => x.ImageLicense).IsRequired().HasDefaultValue(GrantImageLicense.Belirsiz);
                b.Property(x => x.ImageStatus).IsRequired().HasDefaultValue(GrantImageStatus.Belirtilmemis);
                b.HasOne<Grant>().WithMany(g => g.Calls).HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantId);
                b.HasIndex(x => x.Deadline);
                // Kaynak silinirse çağrı kalır, yalnız bağı kopar (elle girilmiş gibi davranır).
                b.HasOne<GrantSource>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<GrantCriteriaTag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantCriteriaTags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Value).IsRequired().HasMaxLength(64);
                b.HasOne<Grant>().WithMany(g => g.CriteriaTags).HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantId);
            });

            builder.Entity<GrantEligibleCostItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantEligibleCostItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<Grant>().WithMany(g => g.EligibleCostItems).HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                // Bir kalem bir programda en fazla bir kez açılabilir — CANLI satırlar
                // arasında: parametre kaydı "sil → yeniden ekle" desenini aynı UoW'da
                // kullanıyor, filtresiz UNIQUE bunu duplicate key ile düşürüyordu.
                b.HasIndex(x => new { x.GrantId, x.Kind }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantBookmark>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantBookmarks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Note).HasMaxLength(500);
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Kiracı bir çağrıyı en fazla bir kez takip eder.
                b.HasIndex(x => new { x.TenantId, x.GrantCallId }).IsUnique();
            });

            builder.Entity<GrantSource>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantSources", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(96);
                b.Property(x => x.Url).HasMaxLength(512);
                b.Property(x => x.ListFingerprint).HasMaxLength(64);
            });

            builder.Entity<GrantSourceItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantSourceItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.UrlHash).IsRequired().HasMaxLength(64);
                b.Property(x => x.Url).IsRequired().HasMaxLength(GrantSourceItem.MaxUrlLength);
                b.Property(x => x.Title).IsRequired().HasMaxLength(GrantSourceItem.MaxTitleLength);
                b.Property(x => x.Note).HasMaxLength(GrantSourceItem.MaxNoteLength);
                b.HasOne<GrantSource>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
                // Aynı kaynakta aynı bağlantı bir kez görülür.
                b.HasIndex(x => new { x.SourceId, x.UrlHash }).IsUnique();
                b.HasIndex(x => new { x.SourceId, x.State });
            });

            builder.Entity<GrantScrapeRun>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantScrapeRuns", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Message).HasMaxLength(512);
                b.HasOne<GrantSource>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.SourceId, x.StartedAt });
            });

            builder.Entity<GrantDraftField>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantDraftFields", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FieldKey).IsRequired().HasMaxLength(64);
                b.Property(x => x.RawValue).HasMaxLength(512);
                b.Property(x => x.SourceExcerpt).HasMaxLength(512);
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Benzersiz DEĞİL: alanlar sil-yeniden ekle ile yazılıyor.
                b.HasIndex(x => new { x.GrantCallId, x.FieldKey });
            });

            builder.Entity<GrantMatchWeight>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantMatchWeights", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                // Kapsam başına tek satır. Benzersiz indeksin NULL davranışı sağlayıcılar
                // arasında ayrışır (MSSQL tek NULL'a izin verir, Postgres çoğuna) — bu
                // yüzden asıl güvence AppService'teki upsert; indeks yalnız okuma içindir.
                // Tekillik yalnız CANLI satırlar arasında ("Sıfırla" sonrası aynı programa
                // yeniden ağırlık verilebilmeli). EF'in nullable kolon için eklediği
                // "IS NOT NULL" korunur — HasFilter onu ezdiği için açıkça yazıldı.
                b.HasIndex(x => x.GrantId).IsUnique()
                    .HasFilter(isSqlServer ? "[GrantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
                // Sonradan eklenen boyut: mevcut satırlar 0 ("kapalı") değil 1,0 ile açılsın.
                // Sentinel şart: yoksa EF 0'ı "girilmemiş" sayar, yeni satırda host'un
                // kapattığı boyut veritabanı varsayılanıyla (1,0) yeniden açılırdı.
                b.Property(x => x.PriorityGroupMultiplier).HasDefaultValue(1.0).HasSentinel(-1.0);
                b.Property(x => x.PriorityTopicMultiplier).HasDefaultValue(1.0).HasSentinel(-1.0);
                b.Property(x => x.DesiredProgramMultiplier).HasDefaultValue(1.0).HasSentinel(-1.0);
            });

            builder.Entity<GrantDocumentRequirement>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantDocumentRequirements", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.HasOne<Grant>().WithMany(g => g.DocumentRequirements).HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantId, x.Order });
            });

            builder.Entity<GrantStageTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantStageTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(96);
                b.Property(x => x.Description).HasMaxLength(256);
            });

            builder.Entity<GrantStageTemplateStep>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantStageTemplateSteps", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(96);
                b.Property(x => x.Note).HasMaxLength(128);
                b.Property(x => x.RequiredDocumentsNote).HasMaxLength(128);
                b.Property(x => x.CompletionCondition).HasMaxLength(128);
                b.HasOne<GrantStageTemplate>().WithMany(t => t.Steps).HasForeignKey(x => x.StageTemplateId).OnDelete(DeleteBehavior.Cascade);
                // Sıra benzersiz DEĞİL: kaydetme sil-ve-yeniden-ekle yapıyor, tek
                // SaveChanges içinde geçici çakışma benzersiz indekste patlardı.
                b.HasIndex(x => new { x.StageTemplateId, x.Order });
            });

            builder.Entity<FirmProfile>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmProfiles", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Tenant başına tekil profil — CANLI satırlar arasında (silinen profil
                // yenisini engellemesin). EF'in nullable TenantId için eklediği
                // "IS NOT NULL" korunur — HasFilter onu ezdiği için açıkça yazıldı.
                b.HasIndex(x => x.TenantId).IsUnique()
                    .HasFilter(isSqlServer ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.Property(x => x.AnnualRevenue).HasColumnType("decimal(18,2)");
                b.Property(x => x.RegistryNumber).HasMaxLength(64);
                b.Property(x => x.TaxNumber).HasMaxLength(16);
                b.Property(x => x.TaxOffice).HasMaxLength(128);
            });

            builder.Entity<FirmProfileTag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmProfileTags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Value).IsRequired().HasMaxLength(64);
                b.HasOne<FirmProfile>().WithMany(p => p.Tags).HasForeignKey(x => x.FirmProfileId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.FirmProfileId);
            });

            builder.Entity<FirmParameterDefinition>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmParameterDefinitions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Code).IsRequired().HasMaxLength(FirmParameterConsts.MaxCodeLength);
                b.Property(x => x.Name).IsRequired().HasMaxLength(FirmParameterConsts.MaxNameLength);
                b.Property(x => x.Description).HasMaxLength(FirmParameterConsts.MaxDescriptionLength);
                b.Property(x => x.Guidance).HasMaxLength(FirmParameterConsts.MaxGuidanceLength);
                b.Property(x => x.Example).HasMaxLength(FirmParameterConsts.MaxExampleLength);
                b.Property(x => x.Placeholder).HasMaxLength(FirmParameterConsts.MaxPlaceholderLength);
                b.Property(x => x.OptionsJson).HasMaxLength(FirmParameterConsts.MaxOptionsJsonLength);
                b.Property(x => x.ColumnsJson).HasMaxLength(FirmParameterConsts.MaxColumnsJsonLength);
                b.Property(x => x.MinNumber).HasColumnType("decimal(18,2)");
                b.Property(x => x.MaxNumber).HasColumnType("decimal(18,2)");
                // Kod CANLI tanımlar arasında benzersiz: silinen tanımın kodu yeniden kullanılabilsin.
                b.HasIndex(x => x.Code).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantParameterCriterion>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantParameterCriteria", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ValueNumber).HasColumnType("decimal(18,2)");
                b.Property(x => x.ValueText).HasMaxLength(FirmParameterConsts.MaxTextLength);
                b.HasOne<Grant>().WithMany().HasForeignKey(x => x.GrantId).OnDelete(DeleteBehavior.Cascade);
                // Ölçütü olan tanım fiziksel olarak silinemez (tanım zaten yumuşak silinir).
                b.HasOne<FirmParameterDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
                b.HasIndex(x => x.GrantId);
            });

            builder.Entity<FirmParameterValue>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmParameterValues", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ValueText).HasMaxLength(FirmParameterConsts.MaxLongTextLength);
                b.Property(x => x.ValueNumber).HasColumnType("decimal(18,2)");
                b.Property(x => x.SourceExcerpt).HasMaxLength(FirmParameterConsts.MaxSourceExcerptLength);
                // Değeri olan tanım fiziksel olarak silinemez (tanım zaten yumuşak silinir).
                b.HasOne<FirmParameterDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
                // Kurum başına parametre başına TEK satır. Satırlar gerçekten silindiği için süzgeç gerekmez.
                b.HasIndex(x => new { x.TenantId, x.DefinitionId }).IsUnique();
                // Kayıt listesinin satırları: değer "bilinmiyor"a dönünce (satır silinir) onlar da gider.
                b.HasMany(x => x.Records).WithOne().HasForeignKey(x => x.ValueId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<FirmParameterRecord>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmParameterRecords", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.CellsJson).IsRequired().HasMaxLength(FirmParameterConsts.MaxCellsJsonLength);
                b.Property(x => x.SourceExcerpt).HasMaxLength(FirmParameterConsts.MaxSourceExcerptLength);
                b.HasIndex(x => x.ValueId);
            });

            builder.Entity<FirmDataExtraction>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmDataExtractions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FileName).IsRequired().HasMaxLength(FirmDataExtractionConsts.MaxFileNameLength);
                b.Property(x => x.Error).HasMaxLength(FirmDataExtractionConsts.MaxErrorLength);
                // Belgeye FK yok: belge silinse de okuma ve KVKK onayı izi kalmalı.
                b.HasMany(x => x.Suggestions).WithOne().HasForeignKey(x => x.ExtractionId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.TenantId, x.CreationTime });
            });

            builder.Entity<FirmDataSuggestion>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmDataSuggestions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.RawValue).IsRequired().HasMaxLength(FirmParameterConsts.MaxLongTextLength);
                b.Property(x => x.AcceptedRawValue).HasMaxLength(FirmParameterConsts.MaxLongTextLength);
                b.Property(x => x.Excerpt).HasMaxLength(FirmParameterConsts.MaxSourceExcerptLength);
                // Öneri duran tanım fiziksel olarak silinemez (tanım zaten yumuşak silinir).
                b.HasOne<FirmParameterDefinition>().WithMany().HasForeignKey(x => x.DefinitionId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<GrantApplication>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplications", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Şablon adımına FK KURULMADI: adım silindiğinde başvuru silinmemeli
                // ve geçmiş kayıt adımsız kalabilmeli. Çözümleme uygulama katmanında.
                b.HasIndex(x => x.CurrentStepId);
                b.Property(x => x.ProjectTitle).HasMaxLength(200);
                b.Property(x => x.ProjectSummary).HasMaxLength(2000);
                b.Property(x => x.SuccessFeePercent).HasColumnType("decimal(5,2)");
                // Projeye FK KURULMADI: proje silinse bile başvurunun kendisi durmalı,
                // dönüştürüldüğü bilgisi denetim izidir.
                b.HasIndex(x => x.ProjectId);
                // Aynı tenant + çağrı için tek CANLI başvuru; silinen başvuru aynı çağrıya
                // yeniden başvurmayı engellemesin. EF'in "IS NOT NULL" filtresi korunur.
                b.HasIndex(x => new { x.TenantId, x.GrantCallId }).IsUnique()
                    .HasFilter(isSqlServer ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            // --- 2a · Başvuru sihirbazı ---

            builder.Entity<GrantApplicationBudgetLine>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationBudgetLines", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.Property(x => x.Justification).HasMaxLength(512);
                b.HasOne<GrantApplication>().WithMany(a => a.BudgetLines).HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                // Başvuru başına kalem başına tek CANLI satır; soft-delete süzgeçli upsert
                // ilk silme yolunda duplicate key'e düşmesin.
                b.HasIndex(x => new { x.GrantApplicationId, x.Kind }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantApplicationFieldLock>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationFieldLocks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FieldKey).IsRequired().HasMaxLength(64);
                b.Property(x => x.OwnerName).IsRequired().HasMaxLength(96);
                b.Property(x => x.TakeoverRequestedByName).HasMaxLength(96);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                // Bir alanın tek kilidi olur. Soft delete OLMADIĞI için (BasicAggregateRoot)
                // bu tekil indeks silinmiş satırlarla dolmaz.
                b.HasIndex(x => new { x.GrantApplicationId, x.FieldKey }).IsUnique();
            });

            builder.Entity<GrantApplicationMessage>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationMessages", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.SenderName).IsRequired().HasMaxLength(96);
                b.Property(x => x.Body).IsRequired().HasMaxLength(1000);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantApplicationId, x.CreationTime });
                // İlgiye FK yok: çağrıdan mesaja ikinci bir silme yolu açılır, SQL Server bunu reddeder.
                b.HasIndex(x => x.GrantInterestId);
            });

            // --- Sözleşmeden proje planı ---

            builder.Entity<GrantContract>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantContracts", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ContractNo).HasMaxLength(GrantContractConsts.MaxContractNoLength);
                b.Property(x => x.Currency).IsRequired().HasMaxLength(GrantCurrencies.MaxLength);
                b.Property(x => x.TotalBudget).HasPrecision(18, 2);
                b.Property(x => x.GrantAmount).HasPrecision(18, 2);
                b.Property(x => x.SupportRatePercent).HasPrecision(5, 2);
                b.Property(x => x.DifferenceReason).HasMaxLength(GrantContractConsts.MaxDifferenceReasonLength);
                b.Property(x => x.ApprovedByName).HasMaxLength(GrantContractConsts.MaxUserNameLength);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantApplicationId).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantContractFile>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantContractFiles", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(GrantContractConsts.MaxFileNameLength);
                b.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(GrantContractConsts.MaxFileNameLength);
                b.Property(x => x.UploaderName).IsRequired().HasMaxLength(GrantContractConsts.MaxUserNameLength);
                b.Property(x => x.ReadError).HasMaxLength(GrantContractConsts.MaxReadErrorLength);
                b.HasOne<GrantContract>().WithMany(c => c.Files).HasForeignKey(x => x.GrantContractId).OnDelete(DeleteBehavior.Cascade);
            });

            // --- 2b · İki taraflı evrak takibi ---

            builder.Entity<GrantApplicationDocument>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationDocuments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(128);
                b.Property(x => x.ReviewNote).HasMaxLength(512);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                // Şablondan türetme idempotent olsun diye (başvuru, şablon satırı) tekil.
                // Elle eklenen evrakta RequirementId null; NULL davranışı sağlayıcılar
                // arasında ayrıştığı için asıl güvence AppService tarafındaki upsert.
                b.HasIndex(x => new { x.GrantApplicationId, x.RequirementId });
            });

            builder.Entity<GrantApplicationDocumentVersion>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationDocumentVersions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(256);
                b.Property(x => x.OriginalFileName).IsRequired().HasMaxLength(256);
                b.Property(x => x.UploaderName).IsRequired().HasMaxLength(96);
                b.Property(x => x.Note).HasMaxLength(256);
                b.HasOne<GrantApplicationDocument>().WithMany(d => d.Versions).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.DocumentId, x.VersionNo }).IsUnique();
            });

            // --- 2d · Başvuru detayı (danışman görünümü) ---

            builder.Entity<GrantApplicationActivity>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationActivities", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ActorName).IsRequired().HasMaxLength(96);
                b.Property(x => x.Context).HasMaxLength(128);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantApplicationId, x.CreationTime });
            });

            builder.Entity<GrantConsultingLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantConsultingLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.UserName).IsRequired().HasMaxLength(96);
                b.Property(x => x.Note).HasMaxLength(256);
                b.Property(x => x.Hours).HasColumnType("decimal(5,2)");
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.GrantApplicationId, x.WorkDate });
            });

            // --- 6b · Red ve itiraz ---

            builder.Entity<GrantDecision>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantDecisions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ReferenceNo).HasMaxLength(64);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                // Başvuru başına tek CANLI karar; silinen karar yeni karar verilmesini
                // engellemesin.
                b.HasIndex(x => x.GrantApplicationId).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantAppealItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantAppealItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(256);
                b.Property(x => x.InstitutionText).HasMaxLength(2000);
                b.Property(x => x.OpinionSummary).HasMaxLength(128);
                b.Property(x => x.OpinionDetail).HasMaxLength(2000);
                b.Property(x => x.OpinionByName).HasMaxLength(96);
                b.HasOne<GrantDecision>().WithMany(d => d.Items).HasForeignKey(x => x.DecisionId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.DecisionId, x.Order });
            });

            // --- 6c · Uygulama ve tahsilat ---

            builder.Entity<GrantReport>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantReports", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(128);
                b.Property(x => x.Note).HasMaxLength(256);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                // Dilime FK KURULMADI: dilim silinse bile rapor durmalı, bağ yalnız
                // ödeme kapısını kurar.
                b.HasIndex(x => new { x.GrantApplicationId, x.Order });
            });

            builder.Entity<GrantReportSection>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantReportSections", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(96);
                b.Property(x => x.Note).HasMaxLength(256);
                b.HasOne<GrantReport>().WithMany(r => r.Sections).HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => new { x.ReportId, x.Order });
            });

            // --- 5a · Ön değerlendirme talepleri ---

            builder.Entity<GrantLead>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantLeads", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FirmName).IsRequired().HasMaxLength(160);
                b.Property(x => x.ContactName).IsRequired().HasMaxLength(120);
                b.Property(x => x.ContactTitle).HasMaxLength(96);
                b.Property(x => x.Email).IsRequired().HasMaxLength(160);
                b.Property(x => x.Phone).HasMaxLength(32);
                b.Property(x => x.Sector).HasMaxLength(96);
                b.Property(x => x.SignalCodes).HasMaxLength(64);
                b.Property(x => x.Note).HasMaxLength(1000);
                b.Property(x => x.IpAddress).HasMaxLength(64);
                b.Property(x => x.UserAgent).HasMaxLength(512);
                b.Property(x => x.AnnualRevenue).HasPrecision(18, 2);
                b.Property(x => x.EstimatedSupport).HasPrecision(18, 2);
                // Çağrıya FK KURULMADI: çağrı arşivlense bile talep durmalı,
                // 5a kutusu geçmişi anlatır.
                b.HasIndex(x => new { x.Status, x.HeatScore });
                b.HasIndex(x => x.GrantCallId);
                b.HasIndex(x => new { x.IpAddress, x.CreationTime });
            });

            // --- İlgi talepleri · kiracı bildirir, host karara bağlar ---

            builder.Entity<GrantInterest>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantInterests", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Note).HasMaxLength(1000);
                b.Property(x => x.HostFeedback).HasMaxLength(1000);
                b.Property(x => x.EstimatedBudget).HasPrecision(18, 2);
                b.Property(x => x.PartnerName).HasMaxLength(200);
                b.Property(x => x.ConsultantNote).HasMaxLength(2000);
                // Proje fikri formu 2-9. sorular (tur 19); hepsi isteğe bağlı serbest metin.
                b.Property(x => x.ProblemStatement).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.TargetAudience).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.PlannedActivities).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.DurationAndPartners).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.SupportNeeds).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.PriorExperience).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.TeamStructure).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                b.Property(x => x.Stakeholders).HasMaxLength(GrantInterestConsts.MaxAnswerLength);
                // Çağrıya FK: emsali GrantApplication — ikisi de kiracıya ait ve çağrıya
                // bağlı. Başvuruya FK KURULMADI: başvuru silinse bile talebin kendisi
                // ve host'un kararı durmalı.
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Kiracının açık talebi var mı sorgusu (mükerrer talep kapısı).
                b.HasIndex(x => new { x.TenantId, x.GrantCallId, x.Status });
                // Host kutusunun sıralaması: bekleyenler önce, tarihe göre.
                b.HasIndex(x => new { x.Status, x.CreationTime });
            });

            builder.Entity<GrantMeetingProposal>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantMeetingProposals", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.HostNote).HasMaxLength(GrantMeetingConsts.MaxHostNoteLength);
                // 18e · Öneri talebe aittir; talep silinirse önerisi de gider.
                b.HasOne<GrantInterest>().WithMany().HasForeignKey(x => x.GrantInterestId).OnDelete(DeleteBehavior.Cascade);
                // Talebin son önerisi ve "açık öneri var mı" kapısı.
                b.HasIndex(x => new { x.GrantInterestId, x.Status });
            });

            // --- 6d · Bildirim şablonları ---

            builder.Entity<GrantNotificationTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantNotificationTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Subject).IsRequired().HasMaxLength(200);
                b.Property(x => x.Body).IsRequired().HasMaxLength(2000);
                // Host katalogunda tetikleyici, rol ve tür (ilk bildirim / yükseltme) başına tek CANLI şablon.
                // EF'in nullable TenantId için eklediği "IS NOT NULL" korunur (davranış değişmesin).
                b.HasIndex(x => new { x.TenantId, x.Trigger, x.Audience, x.IsEscalation }).IsUnique()
                    .HasFilter(isSqlServer ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            // --- 19b · Fikir daveti ---
            builder.Entity<GrantIdeaInvitation>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantIdeaInvitations", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Message).IsRequired().HasMaxLength(GrantIdeaInvitationConsts.MaxMessageLength);
                // Hatırlatma işi yalnız hatırlatmalı davetleri tarar; "son davet" şeridi en yeniyi okur.
                b.HasIndex(x => new { x.RemindAfterDays, x.SentAt });
                // DOM-04: Davetler çağrıya göre aranıyor. Yabancı anahtar bilerek YOK: çağrı host
                // kataloğundadır, davet silinen çağrıdan sonra da kayıt olarak kalır.
                b.HasIndex(x => x.GrantCallId);
            });

            builder.Entity<GrantIdeaInvitationRecipient>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantIdeaInvitationRecipients", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<GrantIdeaInvitation>().WithMany(i => i.Recipients).HasForeignKey(x => x.InvitationId).OnDelete(DeleteBehavior.Cascade);
                // Aynı davette firma bir kez (AddRecipient da korur); kiracı başına davet geçmişi sorgusu için ikinci indeks.
                b.HasIndex(x => new { x.InvitationId, x.FirmTenantId }).IsUnique();
                b.HasIndex(x => x.FirmTenantId);
            });

            builder.Entity<GrantNotificationLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantNotificationLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Aynı eşik iki kez gönderilemesin. Soft delete olmadığı için
                // indeks silinmiş satırlarla dolmaz.
                b.HasIndex(x => new { x.Trigger, x.EntityId, x.DayMark }).IsUnique();
            });

            builder.Entity<GrantCallDailyStat>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantCallDailyStats", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // 18c · Gün + kanal başına tek satır; huni sorgusu çağrı + gün aralığıyla okur, tekil indeks onu da taşır.
                b.HasIndex(x => new { x.GrantCallId, x.Day, x.Kind }).IsUnique();
            });

            builder.Entity<GrantDisbursementTranche>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantDisbursementTranches", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantApplicationId);
            });

            builder.Entity<GrantApplicationTarget>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantApplicationTargets", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(ProjectIndicatorConsts.MaxNameLength);
                b.Property(x => x.Unit).HasMaxLength(ProjectIndicatorConsts.MaxUnitLength);
                b.Property(x => x.BaselineValue).HasColumnType("decimal(18,4)");
                b.Property(x => x.TargetValue).HasColumnType("decimal(18,4)");
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantApplicationId);
            });

            builder.Entity<GrantMilestone>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantMilestones", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(128);
                b.HasOne<GrantApplication>().WithMany().HasForeignKey(x => x.GrantApplicationId).OnDelete(DeleteBehavior.Cascade);
                b.HasIndex(x => x.GrantApplicationId);
            });

            builder.Entity<GrantRecommendation>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantRecommendations", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Note).HasMaxLength(256);
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Aynı tenant + çağrı için tek (host-push) öneri kaydı — tekrar gönderim idempotent.
                // Tekillik yalnız CANLI satırlar arasında; EF'in "IS NOT NULL" filtresi korunur.
                b.HasIndex(x => new { x.TenantId, x.GrantCallId }).IsUnique()
                    .HasFilter(isSqlServer ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<GrantRecommendationEvent>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantRecommendationEvents", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Note).HasMaxLength(GrantRecommendationEventConsts.MaxNoteLength);
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Akış, kiracının çağrı başına SON olayını okur.
                b.HasIndex(x => new { x.TenantId, x.GrantCallId, x.CreationTime });
            });

            // Öneri modeli verisi (Faz 6): yalnız AiTraining izni açık kurumda yazılır, izin geri alınınca silinir.
            builder.Entity<FirmProfileSnapshot>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FirmProfileSnapshots", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ContentHash).IsRequired().HasMaxLength(GrantLearningConsts.ContentHashLength);
                b.Property(x => x.PayloadJson).IsRequired();
                // Aynı profil tekrar yazılmasın diye özetle aranır. Tekil DEĞİL: aynı anda iki olay aynı yeni
                // profili yazarsa ikinci fotoğraf zararsızdır, tekil indeks ise olayı düşürürdü.
                b.HasIndex(x => new { x.TenantId, x.ContentHash });
            });

            builder.Entity<GrantLearningEvent>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "GrantLearningEvents", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasOne<GrantCall>().WithMany().HasForeignKey(x => x.GrantCallId).OnDelete(DeleteBehavior.Cascade);
                // Fotoğraf olaydan önce silinmez (izin geri alınınca önce olaylar silinir).
                b.HasOne<FirmProfileSnapshot>().WithMany().HasForeignKey(x => x.ProfileSnapshotId).OnDelete(DeleteBehavior.Restrict);
                // Gösterimin günde bir yazılması bu üçlüyle aranır.
                b.HasIndex(x => new { x.TenantId, x.GrantCallId, x.Kind, x.CreationTime });
            });

            // (BUG-001) ProjectTask, SubTask, ProjectTaskComment konfigürasyonları kaldırıldı.

            builder.Entity<ProjectAttachment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectAttachments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FileName).IsRequired().HasMaxLength(256);
                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(256);
                b.Property(x => x.ContentType).HasMaxLength(128);
                b.Property(x => x.Title).HasMaxLength(256);
                // Ek listesi daima proje bağlamında okunur (düzenleme ekranı, detay).
                b.HasIndex(x => x.ProjectId);
            });


            /* --- ESKİ / DİĞER TASK MODÜLÜ YAPILANDIRMASI --- */

            builder.Entity<TaskItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Tasks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                // Bütçe bağı — FK KURULMADI, Expense/IncomeEntry ile aynı gerekçe:
                // kalem silme zaten ProjectBudgetManager'da bağlı kayıt varsa
                // reddediliyor; ikinci bir kaskad davranışı sürpriz üretir.
                b.Property(t => t.PlannedAmount).HasColumnType("decimal(18,2)");
                b.HasIndex(t => t.BudgetLineId);
                // İş adımı bağı (PRJ-04) — FK yok, bkz. TaskItem.WorkStepId.
                b.HasIndex(t => t.WorkStepId);

                b.HasOne(t => t.Assignee)
                 .WithMany()
                 .HasForeignKey(t => t.AssigneeId)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasOne(t => t.ParentTask)
                 .WithMany(t => t.SubTasks)
                 .HasForeignKey(t => t.ParentTaskId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasMany(t => t.Comments)
                 .WithOne()
                 .HasForeignKey(c => c.TaskId)
                 .IsRequired();

                b.HasMany(t => t.Attachments)
                 .WithOne()
                 .HasForeignKey(a => a.TaskId)
                 .IsRequired();

                b.Property(x => x.TaskType).HasMaxLength(64);
                b.Property(x => x.Sprint).HasMaxLength(32);
                b.Property(x => x.EstimatedHours).HasPrecision(9, 2);
                b.Property(x => x.CancelReason).HasMaxLength(256); // Faz 4b: iptal nedeni

                // REV-004: Performans indeksleri
                // Proje başına açık görev sayacı (kabuk alt listesi HER sayfa açılışında,
                // proje kartları) ProjectId ile arayıp Status/IsPrivate/TenantId/IsDeleted'ı
                // satır başına kümelenmiş indekse dönerek okuyordu. INCLUDE ile kapsayıcı:
                // seek + sayım tamamen indekste biter. Filtresiz bırakıldı ki soft-delete
                // süzgeci kapalı okumalar da aynı indeksi kullanabilsin. (IncludeProperties
                // uzantısı iki sağlayıcıda aynı adla tanımlı olduğu için annotation kullanıldı.)
                b.HasIndex(x => x.ProjectId)
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(TaskItem.TenantId), nameof(TaskItem.Status), nameof(TaskItem.IsPrivate), nameof(TaskItem.IsDeleted) });
                // TenantId öneki: liste sorguları hep "TenantId + ParentTaskId IS NULL" (kök
                // görevler) ya da "TenantId + Status IN (...)" gelir; öneksiz hâlde SQL Server
                // diğer kiracıların satırlarını okuyup ayıklıyordu — maliyet kiracı sayısıyla
                // büyür. GUID kolonlu indeksler (ProjectId vb.) zaten seçici, önek gerekmez.
                b.HasIndex(x => new { x.TenantId, x.ParentTaskId });

                // Konsol liste/kanban/sayaç sorguları "TenantId + Status IN (...)" ile başlar;
                // gizlilik süzgeci (IsPrivate/CreatorId/AssigneeId), proje kapsamı ve vade
                // sayaçları için gereken kolonlar INCLUDE'da → satır başına key lookup biter.
                b.HasIndex(x => new { x.TenantId, x.Status, x.AssigneeId })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(TaskItem.ProjectId), nameof(TaskItem.DueDate), nameof(TaskItem.IsPrivate), nameof(TaskItem.CreatorId) });

                // Kabuğun "geciken görev" rozeti HER sayfa açılışında koşar (cache yok):
                // TenantId + AssigneeId eşitlik, DueDate aralık; Status NOT IN anahtara
                // giremez (eşitlik değil) → INCLUDE'da artık predikat. Tam kapsayıcı sayım.
                // ABP soft-delete süzgeci SQL'e literal iner (ölçüldü 2026-09-06), filtreli
                // indeks eşleşir.
                b.HasIndex(x => new { x.TenantId, x.AssigneeId, x.DueDate })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(TaskItem.Status) })
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");

                // Takvim akışı, teslimler ve konsolun vade sayaçları: TenantId + DueDate
                // aralığı, ORDER BY DueDate. DueDate hiçbir AppTasks indeksinde yoktu →
                // her açılış tarama + sıralama. INCLUDE gizlilik süzgecini ve proje
                // kapsamını kapsar.
                b.HasIndex(x => new { x.TenantId, x.DueDate })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(TaskItem.Status), nameof(TaskItem.AssigneeId), nameof(TaskItem.ProjectId), nameof(TaskItem.IsPrivate), nameof(TaskItem.CreatorId) })
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");

                /* Görev kodu (GRV-N) kurum içinde TEKİL — SİLİNMİŞLER DAHİL (12-11 kararı, APL-1172).
                   Eskiden tekil değildi; tek istekte çok görev açan akışlar ve silinen numaranın
                   yeniden verilmesi çakışma üretmişti (#1037 kaynağı kapattı). Mevcut çakışmalar
                   Fix_TaskNumberUnique migration'ı indeksten ÖNCE onarır.
                   Number = 0 (henüz numara almamış) süzgeç dışı: testlerin numarasız tohumları
                   birbirini kilitlemesin. SQL Server'da açık süzgeç TenantId'nin otomatik
                   "IS NOT NULL" süzgecini ezer → host görevleri (TenantId NULL) de tekildir;
                   Postgres NULL'ları ayrık sayar. MAX sorgusunun hızı için de bu indeks. */
                b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique()
                    .HasFilter(isSqlServer ? "[Number] > 0" : "\"Number\" > 0");
            });

            builder.Entity<Apya.Platform.Tasks.TaskComment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskComments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => x.TaskId); // REV-004
                b.HasIndex(x => x.ParentCommentId); // Instagram tarzı yanıt sorgusu
                b.HasIndex(x => x.ShareLinkId); // misafir thread'i: linke bağlı yorumlar
            });

            builder.Entity<Apya.Platform.Projects.BoardColumn>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "BoardColumns", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(64);
                b.Property(x => x.ColorClass).HasMaxLength(32);
                b.HasIndex(x => x.ProjectId); // Faz 2: proje bazında kolon sorgusu
            });

            builder.Entity<Apya.Platform.Projects.ProjectMember>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectMembers", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Aynı kullanıcı bir projeye iki kez eklenemez. IsDeleted filtreli DEĞİL:
                // ABP soft-delete kullandığı için silinmiş bir üyeyi yeniden eklemek
                // ihlal yaratırdı — AppService silinmiş kaydı yeniden canlandırıyor.
                b.HasIndex(x => new { x.ProjectId, x.UserId }).IsUnique();
            });

            builder.Entity<TaskAttachment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskAttachments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => x.TaskId); // REV-004
                b.HasIndex(x => x.ShareLinkId); // misafirin yüklediklerini linke göre listeleme
            });

            builder.Entity<TaskShareLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskShareLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.TokenHash).IsRequired().HasMaxLength(TaskShareConsts.TokenHashLength);
                b.Property(x => x.RecipientName).IsRequired().HasMaxLength(TaskShareConsts.MaxRecipientNameLength);
                b.Property(x => x.RecipientEmail).HasMaxLength(TaskShareConsts.MaxRecipientEmailLength);

                // Anonim çözümleme yalnız bu indeksle çalışır; token'ın kendisi saklanmaz.
                b.HasIndex(x => x.TokenHash).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.TaskId);
            });

            builder.Entity<TaskShareAccessLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskShareAccessLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.IpHash).HasMaxLength(64);
                b.Property(x => x.UserAgent).HasMaxLength(400);

                b.HasOne<TaskShareLink>()
                 .WithMany()
                 .HasForeignKey(x => x.ShareLinkId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.ShareLinkId, x.CreationTime });
            });

            // APYA-30: TaskDependency
            builder.Entity<TaskDependency>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskDependencies", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.TaskId, x.PredecessorTaskId }).IsUnique();
                // PR-3a: ters yön ("bu görevi kim önceler") — bağımlılık panelleri
                // ve bloke uyarıları öncül tarafından da sorguluyor; unique indeks
                // yalnız TaskId önekini kapsıyordu.
                b.HasIndex(x => x.PredecessorTaskId);
            });

            builder.Entity<Tag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Tags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(64);
                b.HasIndex(x => new { x.TenantId, x.Name }); // tenant-bazlı isim araması/get-or-create
            });

            builder.Entity<TaskTagAssignment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTagAssignments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.TaskId, x.TagId }).IsUnique();
            });

            builder.Entity<TaskFeatureAssignment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskFeatureAssignments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FeatureCode).IsRequired().HasMaxLength(64);
                b.HasIndex(x => new { x.TaskId, x.FeatureCode }).IsUnique();
            });

            builder.Entity<TaskFavorite>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskFavorites", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.UserId, x.TaskId }).IsUnique();
            });

            // ── Görev şablonları ──
            builder.Entity<TaskTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(TaskTemplateConsts.MaxNameLength);
                b.Property(x => x.Description).HasMaxLength(TaskTemplateConsts.MaxDescriptionLength);
                b.Property(x => x.TaskTitle).IsRequired().HasMaxLength(TaskTemplateConsts.MaxTitleLength);
                b.Property(x => x.TaskType).HasMaxLength(TaskTemplateConsts.MaxTaskTypeLength);
                // Aynı tenant'ta aynı adlı iki şablon kafa karıştırır; UNIQUE DEĞİL çünkü
                // TenantId NULL (host) satırları bileşik index'te tekrar edebilir — bkz.
                // (TenantId, Number) kararı. Yalnız listeleme/arama için index.
                b.HasIndex(x => new { x.TenantId, x.Name });

                b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.TaskTemplateId).OnDelete(DeleteBehavior.Cascade);
                b.HasMany(x => x.Features).WithOne().HasForeignKey(x => x.TaskTemplateId).OnDelete(DeleteBehavior.Cascade);
                b.HasMany(x => x.Tags).WithOne().HasForeignKey(x => x.TaskTemplateId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<TaskTemplateItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTemplateItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(TaskTemplateConsts.MaxTitleLength);
                b.HasIndex(x => new { x.TaskTemplateId, x.Order });
            });

            builder.Entity<TaskTemplateFeature>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTemplateFeatures", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FeatureCode).IsRequired().HasMaxLength(TaskTemplateConsts.MaxFeatureCodeLength);
                b.HasIndex(x => new { x.TaskTemplateId, x.FeatureCode }).IsUnique();
            });

            builder.Entity<TaskTemplateTag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTemplateTags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.TagName).IsRequired().HasMaxLength(TaskTemplateConsts.MaxTagNameLength);
                b.HasIndex(x => new { x.TaskTemplateId, x.TagName }).IsUnique();
            });

            builder.Entity<TaskWatcher>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskWatchers", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.UserId, x.TaskId }).IsUnique();
                b.HasIndex(x => x.TaskId);
            });

            builder.Entity<TaskChecklistItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskChecklistItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Text).IsRequired().HasMaxLength(500);
                b.HasIndex(x => x.TaskId);
                // PR-3a hiyerarşik kapsam: proje-seviyesi maddeler (TaskId boş)
                // proje panelinde bu indeksle süzülür.
                b.HasIndex(x => x.ProjectId);
            });

            builder.Entity<TaskDocument>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskDocuments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(200);
                // Content uzunluk SINIRI YOK: zengin metin gövdesi (nvarchar(max) /
                // text). HasMaxLength verilirse uzun bir belge kaydederken sessizce
                // kesilir ya da patlar.
                b.HasIndex(x => x.TaskId);
            });

            builder.Entity<TaskFormLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskFormLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Aynı form aynı göreve iki kez bağlanamaz — sekmede mükerrer satır
                // ve yanıt sayımında çift hesap olurdu.
                b.HasIndex(x => new { x.TaskId, x.DocumentId }).IsUnique();
                b.HasIndex(x => x.DocumentId);
            });

            builder.Entity<TaskTimeLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "TaskTimeLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.TaskId, x.UserId });
            });

            builder.Entity<Invoice>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Invoices", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Fatura numarası KİRACI BAZINDA tekildir. Önceden tekillik yalnız
                // InvoiceNumber üzerindeydi, yani numara tüm kurulumda global tekil oluyordu:
                // iki farklı kiracı "FTR-2026-0001" numarasını kullanamıyor, ikincisi
                // "duplicate key" ile patlıyordu. (Soft-delete not: indeks IsDeleted'a
                // bakmaz — silinmiş bir faturanın numarası aynı kiracıda yeniden kullanılamaz;
                // bu davranış eskisiyle aynı, değiştirilmedi.)
                b.HasIndex(x => new { x.TenantId, x.InvoiceNumber }).IsUnique();
                // FIN-05: fatura bütçe kalemi — FK yok (gider/gelir/görevdeki kalem bağıyla aynı gerekçe).
                b.HasIndex(x => x.BudgetLineId);

                // Host (TenantId NULL) faturaları yukarıdaki indeksin KAPSAMI DIŞINDA kalır:
                // SQL Server nullable kolonlu tekil indekse otomatik "[TenantId] IS NOT NULL"
                // filtresi ekler, Postgres'te ise NULL'lar birbirinden farklı sayılır — iki
                // yolda da host tarafında tekillik kaybolurdu. Bu filtreli ikinci indeks
                // host bağlamındaki tekilliği korur.
                // (.HasFilter içeren HER indeks provider-özeldir: köşeli parantez vs çift tırnak.)
                b.HasIndex(x => x.InvoiceNumber)
                    .IsUnique()
                    .HasDatabaseName("IX_AppInvoices_InvoiceNumber_Host")
                    .HasFilter(isSqlServer ? "[TenantId] IS NULL" : "\"TenantId\" IS NULL");
                b.HasIndex(x => x.ProjectId);
                // TenantId öneki: Status düşük seçicilikli — TaskItem indekslerindeki gerekçeyle aynı.
                // Gösterge panelinin "onay bekleyen tutar" toplamı (Status = Draft → SUM)
                // TotalAmount'ı indekste bulsun diye INCLUDE eklendi.
                b.HasIndex(x => new { x.TenantId, x.Status })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(Invoice.TotalAmount), nameof(Invoice.ProjectId), "IsDeleted" });

                // Fatura listesinin VARSAYILAN sıralaması "InvoiceDate desc" (InvoiceAppService:50)
                // ama InvoiceDate hiçbir indekste yoktu → her açılış kiracının tüm faturalarını
                // sıralıyordu. INCLUDE bilinçli olarak YOK: sayfa başına ~20 satır için anahtar
                // araması ucuz, geniş INCLUDE ise her fatura yazımını pahalılaştırırdı.
                b.HasIndex(x => new { x.TenantId, x.InvoiceDate })
                    .HasDatabaseName("IX_AppInvoices_TenantId_InvoiceDate")
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.CustomerId); // APYA-142c
                b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.InvoiceId).IsRequired();
                // FIN-07 (bkz. Project): hassasiyet iki sağlayıcıda aynı olsun.
                b.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.TaxRate).HasColumnType("decimal(18,2)");
                b.Property(x => x.VatExemptionReference).HasMaxLength(VatExemptionConsts.MaxReferenceLength);
            });

            builder.Entity<InvoiceItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "InvoiceItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Quantity).HasColumnType("decimal(18,2)");
                b.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            });

            builder.Entity<Payment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Payments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.HasIndex(x => x.InvoiceId);
                b.HasIndex(x => x.CashAccountId); // APYA-136
                // ARCH-009: Payment idempotency — aynı (TenantId, InvoiceId, ReferenceNumber)
                // ile retry'da duplicate önlenir. Empty string referansı dışlamak için
                // partial unique (boş ref = manuel giriş, idempotency beklenmez).
                b.HasIndex(x => new { x.TenantId, x.InvoiceId, x.ReferenceNumber })
                    .IsUnique()
                    .HasFilter(isSqlServer ? "[ReferenceNumber] <> ''" : "\"ReferenceNumber\" <> ''");
            });

            /* --- BİLDİRİM MODÜLÜ YAPILANDIRMASI --- */
            // Faz 4 · Host kataloğu: tür + hâl başına tek CANLI metin (GrantNotificationTemplate ile aynı desen).
            builder.Entity<NotificationTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "NotificationTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Variant).IsRequired().HasMaxLength(NotificationTemplate.MaxVariantLength);
                b.Property(x => x.Subject).IsRequired().HasMaxLength(NotificationTemplate.MaxSubjectLength);
                b.Property(x => x.Body).IsRequired().HasMaxLength(NotificationTemplate.MaxBodyLength);
                b.HasIndex(x => new { x.TenantId, x.Type, x.Variant }).IsUnique()
                    .HasFilter(isSqlServer ? "[TenantId] IS NOT NULL AND [IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Notification>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Notifications", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Title).IsRequired().HasMaxLength(NotificationConsts.MaxTitleLength);
                b.Property(x => x.Body).HasMaxLength(NotificationConsts.MaxBodyLength);
                b.Property(x => x.EntityType).HasMaxLength(NotificationConsts.MaxEntityType);
                b.Property(x => x.GroupKey).HasMaxLength(NotificationConsts.MaxGroupKey);
                b.Property(x => x.ActorName).HasMaxLength(NotificationConsts.MaxActorName);
                // Zil rozeti HER SAYFA RENDER'INDA sayılıyor (NotificationToolbarContributor →
                // NotificationBellViewComponent → GetUnreadCountAsync, cache yok). ABP sorguya
                // TenantId ve IsDeleted ekliyor; ikisi de indekste olmadığı için okunmamış her
                // satır için kümelenmiş indekse dönülüyordu. INCLUDE ile sayım tamamen indekste
                // biter. Filtre DEĞİL INCLUDE: temizlik işçisi IsDeleted=1 satırları da okuyor.
                b.HasIndex(x => new { x.UserId, x.IsRead })
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(Notification.TenantId), "IsDeleted" });

                // Liste sıralamasının ve temizlik işçisinin TEK ölçütü LastOccurredAt
                // (NotificationAppService:66 — gruplanan bildirim yeni olayla yukarı çıkmalı;
                // NotificationCleanupWorker:53 — LastOccurredAt < eşik). Kolon hiçbir indekste
                // yoktu → her /Notifications açılışı kullanıcının tüm bildirimlerini sırala-
                // sonra-sayfala yapıyordu. DESC yazıldı: liste en yeniden başlar.
                b.HasIndex(x => new { x.UserId, x.LastOccurredAt })
                    .IsDescending(false, true)
                    .HasDatabaseName("IX_AppNotifications_UserId_LastOccurredAt")
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { nameof(Notification.TenantId), "IsDeleted", nameof(Notification.IsRead), nameof(Notification.Severity) });

                // IX_AppNotifications_CreationTime KALDIRILDI: Notification.CreationTime kod
                // tabanında yalnız DTO ataması olarak geçiyor (NotificationAppService:258) —
                // hiçbir Where/OrderBy onu kullanmıyor. Her bildirim yazımında karşılıksız
                // bakım maliyeti üretiyordu; temizlik işçisinin ihtiyacı LastOccurredAt'tir.
                // Kategori sekmeleri ve önem sıralaması bu index üzerinden okunur
                b.HasIndex(x => new { x.UserId, x.Category, x.IsRead });
                // Gruplama: aynı kayda ait okunmamış bildirimin aranması
                b.HasIndex(x => new { x.UserId, x.GroupKey, x.IsRead });
            });

            builder.Entity<NotificationPreference>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "NotificationPreferences", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                // Kullanıcı başına kategori başına tek CANLI satır; her bildirimde okunuyor.
                // Soft-delete satırı anahtarı rezerve etmesin.
                b.HasIndex(x => new { x.UserId, x.Category }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                // NTF-08: mevcut satırlar da "açık" doğar (abonelik yoksa zaten gönderim olmaz).
                b.Property(x => x.Push).HasDefaultValue(true);
            });

            /* --- BİLDİRİM CİHAZI (NTF-08 · web push aboneliği) --- */
            builder.Entity<NotificationDevice>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "NotificationDevices", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Endpoint).IsRequired().HasMaxLength(NotificationDeviceConsts.MaxEndpointLength);
                b.Property(x => x.EndpointHash).IsRequired().HasMaxLength(NotificationDeviceConsts.EndpointHashLength);
                b.Property(x => x.P256dh).HasMaxLength(NotificationDeviceConsts.MaxKeyLength);
                b.Property(x => x.Auth).HasMaxLength(NotificationDeviceConsts.MaxKeyLength);
                b.Property(x => x.DeviceLabel).HasMaxLength(NotificationDeviceConsts.MaxDeviceLabelLength);
                b.Property(x => x.UserAgent).HasMaxLength(NotificationDeviceConsts.MaxUserAgentLength);
                b.Property(x => x.DeactivationReason).HasMaxLength(NotificationDeviceConsts.MaxDeactivationReasonLength);
                // Kullanıcı başına adres başına tek CANLI satır; soft-delete satırı anahtarı rezerve etmesin.
                b.HasIndex(x => new { x.UserId, x.EndpointHash }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                // Gönderim sorgusu: kullanıcının etkin cihazları.
                b.HasIndex(x => new { x.UserId, x.IsActive });
                // Aynı adresin başka kullanıcıdaki kaydını bulmak için (ortak tarayıcı).
                b.HasIndex(x => x.EndpointHash);
            });

            /* --- MAKRO EKRAN · KULLANIM SAYACI (günlük toplanmış) --- */
            builder.Entity<MacroUsageDaily>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "MacroUsageDaily", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.MacroKey).IsRequired().HasMaxLength(MacroUsageConsts.MaxKeyLength);
                // Kullanıcı başına makro başına GÜN başına tek satır; okuma da bu sırayla süzer.
                // Host satırı (TenantId NULL) iki sağlayıcıda da benzersizlik dışında kalır (SQL Server
                // EF'in eklediği "IS NOT NULL" süzgeciyle, PostgreSQL NULL'ları ayrı saydığı için);
                // eşzamanlı ilk tıklama ikinci satır doğurabilir — okuma topladığı için sonuç değişmez.
                b.HasIndex(x => new { x.TenantId, x.UserId, x.MacroKey, x.Day }).IsUnique();
                // Temizlik işçisi: pencere dışı günler.
                b.HasIndex(x => x.Day);
            });

            /* --- MAKRO EKRAN · HOST AYARI (varsayılan açık model; satır yoksa katalog hâli) --- */
            builder.Entity<MacroSetting>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "MacroSettings", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.MacroKey).IsRequired().HasMaxLength(MacroUsageConsts.MaxKeyLength);
                b.Property(x => x.DisplayName).HasMaxLength(MacroSettingConsts.MaxDisplayNameLength);
                b.Property(x => x.Icon).HasMaxLength(MacroSettingConsts.MaxIconLength);
                b.Property(x => x.Packages).IsRequired().HasMaxLength(MacroSettingConsts.MaxPackagesLength);
                b.Property(x => x.Roles).IsRequired().HasMaxLength(MacroSettingConsts.MaxRolesLength);
                // Makro başına tek ayar satırı.
                b.HasIndex(x => x.MacroKey).IsUnique();
            });

            /* --- TAKVİM MODÜLÜ YAPILANDIRMASI --- */
            builder.Entity<ExternalCalendarAccount>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ExternalCalendarAccounts", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ExternalEmail).IsRequired().HasMaxLength(256);
                b.Property(x => x.AccessToken).IsRequired();
                // Kaynak listesi "1,2,6" gibi kısa; proje listesi Guid CSV'si (36+1 karakter).
                b.Property(x => x.SyncSources).HasMaxLength(64);
                b.Property(x => x.SyncProjectIds).HasMaxLength(2048);
                b.HasIndex(x => new { x.UserId, x.Provider });
            });

            builder.Entity<CalendarFeedToken>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CalendarFeedTokens", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.TokenHash).IsRequired().HasMaxLength(64);
                b.Property(x => x.TokenProtected).IsRequired().HasMaxLength(1024);
                // Anonim uc token ile ARAR: benzersiz indeks hem hiz hem cakisma korumasi.
                b.HasIndex(x => x.TokenHash).IsUnique();
                b.HasIndex(x => x.UserId);
            });

            builder.Entity<IcalSubscription>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "IcalSubscriptions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Url).IsRequired().HasMaxLength(2048);
                b.Property(x => x.DisplayName).IsRequired().HasMaxLength(128);
                b.Property(x => x.Color).HasMaxLength(32);
                b.Property(x => x.LastError).HasMaxLength(512);
                b.HasIndex(x => x.UserId);
            });

            builder.Entity<CalendarSyncLogEntry>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CalendarSyncLogEntries", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Message).IsRequired().HasMaxLength(512);
                // Drawer "hesabın son N satırı"nı sorar — sorgu deseni bu indekse oturur.
                b.HasIndex(x => new { x.ExternalCalendarAccountId, x.CreationTime });
            });

            builder.Entity<CalendarSyncMapping>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CalendarSyncMappings", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.HasIndex(x => new { x.TaskId, x.ExternalCalendarAccountId });
                b.HasIndex(x => x.ExternalEventId);
            });

            /* --- DOKÜMAN (WIKI) YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.Documents.Document>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Documents", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                
                b.Property(x => x.Title).IsRequired().HasMaxLength(255);
                b.Property(x => x.Content).HasColumnType("text"); // Uzun metin / Markdown desteği
                b.Property(x => x.Icon).HasMaxLength(16);

                // Hierarchy relation (Self-referencing)
                b.HasOne<Apya.Platform.Documents.Document>()
                 .WithMany()
                 .HasForeignKey(x => x.ParentDocumentId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Project relation
                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasIndex(x => x.ProjectId);
                b.HasIndex(x => x.ParentDocumentId);
            });

            builder.Entity<Apya.Platform.Documents.DocumentAttachment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentAttachments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ContentHash).HasMaxLength(Apya.Platform.Documents.DocumentConsts.ContentHashLength);
                b.Property(x => x.OcrText).HasColumnType("text");
                b.HasIndex(x => x.DocumentId);
                b.HasIndex(x => new { x.DocumentId, x.VersionGroupId });
                b.HasIndex(x => x.DocumentFileId);
                b.HasIndex(x => x.ContentHash); // çift kayıt tespiti (Faz E)
            });

            builder.Entity<Apya.Platform.Documents.DocumentAccessLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentAccessLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Detail).HasMaxLength(500);
                b.Property(x => x.ActorRole).HasMaxLength(64);
                b.HasIndex(x => x.DocumentId);
                // Etkinlik sekmesi belge bazında ve daima tarihe göre azalan okur.
                b.HasIndex(x => new { x.DocumentFileId, x.CreationTime });
                b.HasIndex(x => new { x.TenantId, x.CreationTime });
            });

            /* --- KURUM UYGUNLUĞU (COMPLIANCE) --- */
            builder.Entity<Apya.Platform.Documents.CompliancePackage>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "CompliancePackages", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired().HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxPackageNameLength);
                b.Property(x => x.Issuer).IsRequired().HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxIssuerLength);
                b.Property(x => x.Code).IsRequired().HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxPackageCodeLength);
                b.Property(x => x.Description).HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxDescriptionLength);

                b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.ComplianceRequirement>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ComplianceRequirements", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Title).IsRequired().HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxRequirementTitleLength);

                b.HasOne<Apya.Platform.Documents.CompliancePackage>()
                 .WithMany()
                 .HasForeignKey(x => x.PackageId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne<Apya.Platform.Documents.DocumentType>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentTypeId)
                 .OnDelete(DeleteBehavior.SetNull);

                // Varsayılan AÇIKÇA InstitutionPackage(1): enum 1'den başlıyor,
                // kolon varsayılanı 0 kalsaydı MEVCUT satırlar geçersiz bir
                // kaynakla doğar ve listede "bilinmeyen kaynak" görünürdü.
                b.Property(x => x.Source)
                 .HasDefaultValue(Apya.Platform.Documents.ComplianceRequirementSource.InstitutionPackage);

                // SourceEntityId'ye FK YOK: göreve bağlı kalem, görev silinse de
                // yaşamalı — kurumun istediği belge görev silindi diye kalkmaz.
                b.HasIndex(x => new { x.PackageId, x.Order });
                b.HasIndex(x => x.SourceEntityId);
            });

            builder.Entity<Apya.Platform.Documents.ComplianceAssignment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ComplianceAssignments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.PeriodCode).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxPeriodCodeLength);

                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Paket host'ta da olabildiği için FK YOK — silme kontrolü servis katmanında.
                b.HasIndex(x => new { x.ProjectId, x.PackageId, x.PeriodCode }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.ComplianceItemState>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ComplianceItemStates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.PeriodCode).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxPeriodCodeLength);
                b.Property(x => x.WaiveReason).HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxWaiveReasonLength);

                b.HasOne<Apya.Platform.Documents.ComplianceAssignment>()
                 .WithMany()
                 .HasForeignKey(x => x.AssignmentId)
                 .OnDelete(DeleteBehavior.Cascade);

                // DocumentFile'a FK YOK: belge silinince karar satırı da anlamsızlaşır ama
                // cascade zinciri (Project → Assignment → State) ile çakışırdı.
                b.HasIndex(x => new { x.AssignmentId, x.RequirementId, x.WorkStepId, x.PeriodCode }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            /* --- RAPOR / TESLİM PAKETİ (FAZ C) --- */
            builder.Entity<Apya.Platform.Documents.ReportTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReportTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxTemplateNameLength);
                b.Property(x => x.Issuer).HasMaxLength(Apya.Platform.Documents.ComplianceConsts.MaxIssuerLength);

                b.HasIndex(x => new { x.TenantId, x.Order });
            });

            builder.Entity<Apya.Platform.Documents.ReportSection>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReportSections", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.HasOne<Apya.Platform.Documents.ReportTemplate>()
                 .WithMany()
                 .HasForeignKey(x => x.TemplateId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.TemplateId, x.SectionKey }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DeliveryPackage>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DeliveryPackages", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxPackageNameLength);
                b.Property(x => x.PeriodCode).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxPeriodCodeLength);
                b.Property(x => x.StoredFileName)
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxStoredFileNameLength);

                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Şablon host'ta da olabilir → FK yok; ad çözümlemesi servis katmanında.
                b.HasIndex(x => new { x.TenantId, x.ProjectId });
                b.HasIndex(x => x.Status);
            });

            builder.Entity<Apya.Platform.Documents.DeliveryPackageItem>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DeliveryPackageItems", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.AnnexNumber)
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxAnnexNumberLength);

                b.HasOne<Apya.Platform.Documents.DeliveryPackage>()
                 .WithMany()
                 .HasForeignKey(x => x.PackageId)
                 .OnDelete(DeleteBehavior.Cascade);

                // DocumentFile'a FK YOK: Project → Package → Item ile Project → DocumentFile
                // iki cascade yolu oluşturur, SQL Server bunu reddeder (bkz. A1 migration notu).
                b.HasIndex(x => new { x.PackageId, x.Order });
                b.HasIndex(x => x.DocumentFileId);
            });

            builder.Entity<Apya.Platform.Documents.ReportRun>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReportRuns", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.StoredFileName).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxStoredFileNameLength);
                b.Property(x => x.PeriodCode).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxPeriodCodeLength);

                b.HasIndex(x => new { x.TenantId, x.ProjectId, x.Version });
            });

            builder.Entity<Apya.Platform.Documents.ExternalShareLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ExternalShareLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.TokenHash).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.ShareTokenHashLength);
                b.Property(x => x.Watermark).HasMaxLength(120);

                // Anonim çözümleme yalnız bu indeksle çalışır; token'ın kendisi saklanmaz.
                b.HasIndex(x => x.TokenHash).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => new { x.TargetType, x.TargetId });
            });

            builder.Entity<Apya.Platform.Documents.ExternalShareAccessLog>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ExternalShareAccessLogs", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.IpHash).HasMaxLength(64);
                b.Property(x => x.UserAgent).HasMaxLength(400);

                b.HasOne<Apya.Platform.Documents.ExternalShareLink>()
                 .WithMany()
                 .HasForeignKey(x => x.ShareLinkId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.ShareLinkId, x.CreationTime });
            });

            /* --- YÖNETİM: KURAL MOTORU + ALAN İZİNLERİ + ENTEGRASYONLAR (FAZ D) --- */
            builder.Entity<Apya.Platform.Documents.DocumentRule>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentRules", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired().HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxRuleNameLength);
                b.Property(x => x.Description).HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxDescriptionLength);

                b.HasIndex(x => new { x.TenantId, x.IsEnabled, x.Order });
            });

            builder.Entity<Apya.Platform.Documents.DocumentRuleCondition>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentRuleConditions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.CompareValue).HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxCompareValueLength);

                b.HasOne<Apya.Platform.Documents.DocumentRule>()
                 .WithMany()
                 .HasForeignKey(x => x.RuleId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.RuleId, x.Order });
            });

            builder.Entity<Apya.Platform.Documents.DocumentRuleAction>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentRuleActions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Payload).HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxActionPayloadLength);

                b.HasOne<Apya.Platform.Documents.DocumentRule>()
                 .WithMany()
                 .HasForeignKey(x => x.RuleId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.RuleId, x.Order });
            });

            builder.Entity<Apya.Platform.Documents.DocumentRuleRun>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentRuleRuns", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.SampleJson).HasColumnType("text");

                // Kural silinse bile çalıştırma izi kalır → FK YOK (append-only kayıt).
                b.HasIndex(x => new { x.RuleId, x.CreationTime });
            });

            // İçe / dışa aktarma: şablon (host satırı = sistem şablonu), sürüm anlık görüntüleri, işlem geçmişi.
            builder.Entity<Apya.Platform.DataTransfers.DataTransferTemplate>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DataTransferTemplates", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ModuleKey).IsRequired().HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxModuleKeyLength);
                b.Property(x => x.Name).IsRequired().HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxTemplateNameLength);
                b.Property(x => x.Description).HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxTemplateDescriptionLength);
                b.Property(x => x.DefinitionJson).IsRequired();
                b.HasIndex(x => new { x.TenantId, x.ModuleKey, x.Direction });
                b.HasMany(x => x.Versions).WithOne().HasForeignKey(x => x.TemplateId).OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Apya.Platform.DataTransfers.DataTransferTemplateVersion>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DataTransferTemplateVersions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxTemplateNameLength);
                b.Property(x => x.DefinitionJson).IsRequired();
                b.HasIndex(x => new { x.TemplateId, x.Version }).IsUnique();
            });

            builder.Entity<Apya.Platform.DataTransfers.DataTransferRun>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DataTransferRuns", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.ModuleKey).IsRequired().HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxModuleKeyLength);
                b.Property(x => x.Format).HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxFormatLength);
                b.Property(x => x.FileName).HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxFileNameLength);
                b.Property(x => x.Message).HasMaxLength(Apya.Platform.DataTransfers.DataTransferConsts.MaxMessageLength);
                // Şablon silinse bile işlem izi kalır → FK YOK (yalnız eklenen kayıt).
                b.HasIndex(x => new { x.TenantId, x.CreationTime });
            });

            builder.Entity<Apya.Platform.Documents.ReportSchedule>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReportSchedules", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.LastError)
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxScheduleErrorLength);

                b.HasOne<Apya.Platform.Documents.DeliveryPackage>()
                 .WithMany()
                 .HasForeignKey(x => x.DeliveryPackageId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Worker "vadesi gelenleri" bu indeksten okur.
                b.HasIndex(x => new { x.IsEnabled, x.NextRunAt });
            });

            builder.Entity<Apya.Platform.Documents.ReportSubscriber>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReportSubscribers", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxSubscriberNameLength);
                b.Property(x => x.Email).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.ReportingConsts.MaxSubscriberEmailLength);

                b.HasOne<Apya.Platform.Documents.ReportSchedule>()
                 .WithMany()
                 .HasForeignKey(x => x.ScheduleId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.ScheduleId, x.Email }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentSuggestionDismissal>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentSuggestionDismissals", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.SuggestionKey).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxSuggestionKeyLength);

                // Belge silinince reddetme kararı da anlamsızlaşır.
                b.HasOne<Apya.Platform.Documents.DocumentFile>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentFileId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Aynı öneri iki kez reddedilemez; okuma da bu indeksten gider.
                b.HasIndex(x => new { x.DocumentFileId, x.SuggestionKey }).IsUnique();
            });

            builder.Entity<Apya.Platform.Documents.DocumentFieldPermission>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentFieldPermissions", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.RoleName).IsRequired().HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxRoleNameLength);

                b.HasOne<Apya.Platform.Documents.DocumentType>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentTypeId)
                 .OnDelete(DeleteBehavior.Cascade);

                // FieldId için FK YOK: DocumentType → DocumentTypeField → buraya ve
                // DocumentType → buraya iki cascade yolu olur, SQL Server reddeder.
                b.HasIndex(x => new { x.DocumentTypeId, x.FieldId, x.RoleName }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentIntegration>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentIntegrations", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired().HasMaxLength(Apya.Platform.Documents.RuleConsts.MaxRuleNameLength);
                b.Property(x => x.Target).HasMaxLength(300);
                b.Property(x => x.SettingsJson).HasColumnType("text");

                b.HasIndex(x => new { x.TenantId, x.Kind });
            });

            /* --- EŞLEŞTİRME + RİSK KÜTÜĞÜ (FAZ E) --- */
            builder.Entity<Apya.Platform.Documents.DocumentIncomeLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentIncomeLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                // Aynı belge aynı gelire bir kez bağlanır.
                b.HasIndex(x => new { x.IncomeEntryId, x.DocumentFileId }).IsUnique();
                b.HasIndex(x => x.DocumentFileId);
            });

            builder.Entity<Apya.Platform.Documents.DocumentInvoiceLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentInvoiceLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                // Aynı belge aynı faturaya bir kez bağlanır.
                b.HasIndex(x => new { x.InvoiceId, x.DocumentFileId }).IsUnique();
                b.HasIndex(x => x.DocumentFileId);
            });

            builder.Entity<Apya.Platform.Documents.DocumentExpenseMatch>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentExpenseMatches", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.AnnexNumber)
                    .HasMaxLength(Apya.Platform.Documents.MatchingConsts.MaxAnnexNumberLength);

                // DocumentFile ve Expense'e FK YOK: her ikisi de Project'ten cascade
                // aldığı için iki yol oluşur ve SQL Server reddeder (bkz. A1 notu).
                // Bütünlük servis katmanında korunur.
                b.HasIndex(x => new { x.DocumentFileId, x.ExpenseId }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.ExpenseId);
            });

            builder.Entity<ProjectRisk>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectRisks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Title).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.MatchingConsts.MaxRiskTitleLength);
                b.Property(x => x.Mitigation)
                    .HasMaxLength(Apya.Platform.Documents.MatchingConsts.MaxRiskTextLength);

                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.Cascade);

                // WorkStep'e FK YOK — Project'ten ikinci cascade yolu olurdu.
                b.HasIndex(x => new { x.ProjectId, x.IsClosed });
            });

            /* --- BELGE (DOCUMENT FILE) + META ŞEMA --- */
            builder.Entity<Apya.Platform.Documents.DocumentFile>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentFiles", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.DisplayName).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxDisplayNameLength);
                b.Property(x => x.Currency).HasMaxLength(Apya.Platform.Documents.DocumentConsts.CurrencyLength);
                b.Property(x => x.PeriodCode).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxPeriodCodeLength);
                b.Property(x => x.ExternalRef).HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxExternalRefLength);
                // Tutar alanı çift provider'da aynı davransın (Postgres numeric ↔ SqlServer decimal(18,2) farkı).
                b.Property(x => x.Amount).HasPrecision(18, 2);

                b.HasOne<Apya.Platform.Documents.Document>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasOne<Apya.Platform.Documents.DocumentType>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentTypeId)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.SetNull);

                b.HasOne<ProjectWorkStep>()
                 .WithMany()
                 .HasForeignKey(x => x.WorkStepId)
                 .OnDelete(DeleteBehavior.SetNull);

                // Liste sorgusu daima klasör (+kiracı) kapsamında çalışır.
                // Belge listesinin baskın süzgeci klasördür (DocumentFileAppService
                // ApplyFiltersAsync — DocumentId) ve VARSAYILAN sıralaması CreationTime desc
                // (ApplySorting:684). CreationTime hiçbir indekste yoktu → her klasör açılışı
                // süzülmüş kümeyi baştan sıralıyordu. Üçüncü anahtar olarak eklendi: eşitlikler
                // (TenantId, DocumentId) önce, sıralama kolonu sonra.
                // IsDeleted filtreye DEĞİL INCLUDE'a kondu — /Documents'ın ÇÖP KUTUSU kipi
                // (QueryPageAsync: Where(f => f.IsDeleted)) aynı indeksi kullanabilmeli.
                b.HasIndex(x => new { x.TenantId, x.DocumentId, x.CreationTime })
                    .IsDescending(false, false, true)
                    .HasAnnotation(isSqlServer ? "SqlServer:Include" : "Npgsql:IndexInclude",
                        new[] { "IsDeleted" });
                b.HasIndex(x => new { x.TenantId, x.ProjectId });
                b.HasIndex(x => x.WorkStepId);
                b.HasIndex(x => x.DocumentTypeId);
                b.HasIndex(x => new { x.TenantId, x.PeriodCode });
                b.HasIndex(x => x.ExpiryDate); // "süresi dolanlar" akıllı klasörü
            });

            builder.Entity<Apya.Platform.Documents.DocumentType>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentTypes", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxTypeNameLength);
                b.Property(x => x.Code).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxTypeCodeLength);
                b.Property(x => x.Icon).HasMaxLength(64);
                b.Property(x => x.FileNamePattern)
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxFileNamePatternLength);

                // Sistem tipleri TenantId = null; kod kiracı içinde benzersiz olmalı.
                // Soft-delete olduğu için filtresiz unique, silinmiş kaydın kodunu kalıcı bloke ederdi.
                b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentTypeField>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentTypeFields", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Key).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxFieldKeyLength);
                b.Property(x => x.Label).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxFieldLabelLength);
                b.Property(x => x.OptionsJson).HasColumnType("text");

                b.HasOne<Apya.Platform.Documents.DocumentType>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentTypeId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => new { x.DocumentTypeId, x.Key }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentFieldValue>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentFieldValues", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.ValueText)
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxFieldValueTextLength);
                b.Property(x => x.ValueNumber).HasPrecision(18, 2);

                b.HasOne<Apya.Platform.Documents.DocumentFile>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentFileId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne<Apya.Platform.Documents.DocumentTypeField>()
                 .WithMany()
                 .HasForeignKey(x => x.FieldId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Bir belgede bir alan yalnız bir kez değer taşır.
                b.HasIndex(x => new { x.DocumentFileId, x.FieldId }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentTag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentTags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired()
                    .HasMaxLength(Apya.Platform.Documents.DocumentConsts.MaxTagNameLength);

                b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
            });

            builder.Entity<Apya.Platform.Documents.DocumentFileTag>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DocumentFileTags", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.HasOne<Apya.Platform.Documents.DocumentFile>()
                 .WithMany()
                 .HasForeignKey(x => x.DocumentFileId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasOne<Apya.Platform.Documents.DocumentTag>()
                 .WithMany()
                 .HasForeignKey(x => x.TagId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Bağlantı artık SOFT-DELETE. Filtre olmasaydı çöp kutusundaki bir
                // belgenin etiketi, aynı etiketin yeniden eklenmesini engellerdi.
                b.HasIndex(x => new { x.DocumentFileId, x.TagId }).IsUnique()
                    .HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.TagId);
            });

            /* --- PROJE GÖSTERGESİ (PRJ-08) --- */
            builder.Entity<ProjectIndicator>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectIndicators", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Name).IsRequired().HasMaxLength(ProjectIndicatorConsts.MaxNameLength);
                b.Property(x => x.Unit).HasMaxLength(ProjectIndicatorConsts.MaxUnitLength);
                b.Property(x => x.BaselineValue).HasColumnType("decimal(18,4)");
                b.Property(x => x.TargetValue).HasColumnType("decimal(18,4)");
                // Restrict: iş adımıyla aynı gerekçe (SQL Server "multiple cascade paths").
                b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
                // İş adımı bağı için FK yok (görevdeki WorkStepId ile aynı): bağı servis koparır.
                b.HasIndex(x => x.ProjectId);
                b.HasIndex(x => x.WorkStepId);
            });

            builder.Entity<ProjectIndicatorEntry>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectIndicatorEntries", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.Value).HasColumnType("decimal(18,4)");
                b.Property(x => x.Note).HasMaxLength(ProjectIndicatorConsts.MaxEntryNoteLength);
                b.HasOne<ProjectIndicator>().WithMany().HasForeignKey(x => x.IndicatorId).OnDelete(DeleteBehavior.Cascade);
                // Kanıt belgesi için FK yok (gelir/gider belge bağlarıyla aynı gerekçe).
                b.HasIndex(x => new { x.IndicatorId, x.EntryDate });
                b.HasIndex(x => x.DocumentFileId);
            });

            /* --- PROJE İŞ ADIMI (WORK STEP) --- */
            builder.Entity<ProjectWorkStep>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ProjectWorkSteps", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Name).IsRequired().HasMaxLength(ProjectWorkStepConsts.MaxNameLength);

                // Restrict (Cascade DEĞİL): SQL Server, Project'ten hem WorkStep'e (cascade)
                // hem DocumentFile'a (set null) giden iki yolu "multiple cascade paths" sayıp
                // FK oluşturmayı reddediyor. Project zaten soft-delete olduğu için gerçek
                // cascade pratikte tetiklenmiyor; kısıt güvenli taraf.
                b.HasOne<Project>()
                 .WithMany()
                 .HasForeignKey(x => x.ProjectId)
                 .OnDelete(DeleteBehavior.Restrict);

                b.HasIndex(x => new { x.ProjectId, x.Order });
            });

            /* --- DİNAMİK VARLIKLAR (DYNAMIC ASSETS) YAPILANDIRMASI --- */
            builder.ApplyConfiguration(new AppDocumentConfiguration(isSqlServer));
            builder.ApplyConfiguration(new AppBlockConfiguration());
            builder.ApplyConfiguration(new AppResponseConfiguration());
            builder.ApplyConfiguration(new FormCategoryConfiguration());
            builder.ApplyConfiguration(new ResponseCommentConfiguration());

            /* --- POLİMORFİK BAĞLANTI (ASSET RELATIONS) YAPILANDIRMASI --- */
            builder.ApplyConfiguration(new EntityLinkConfiguration());

            /* --- WEBHOOK (DYNAMIC ASSETS WEBHOOKS) YAPILANDIRMASI --- */
            builder.ApplyConfiguration(new WebhookSubscriptionConfiguration());
            builder.ApplyConfiguration(new WebhookDeliveryLogConfiguration());

            /* --- GERİ BİLDİRİM (FEEDBACK) YAPILANDIRMASI --- */

            // FB-2026-000123 numaraları için sayaç (FeedbackNumberGenerator kullanır).
            // Yalnızca Npgsql: SQLite (test altyapısı) sequence desteklemez, model'e
            // girerse test DB'si hiç oluşamıyor. Testlerde IFeedbackNumberGenerator
            // zaten sahte implementasyonla değiştirilmeli.
            if (Database.ProviderName?.Contains("Npgsql") == true)
            {
                // NOT: Sequence bilinçli olarak EF MODELİNDE TANIMLI DEĞİL.
                // Yalnızca FeedbackNumberGenerator'daki raw SQL (nextval) kullanıyor;
                // modele eklenirse SQLite tabanlı testler "SQLite does not support
                // sequences" ile şema oluşturamıyor. Sequence'ı DB'de oluşturan yer
                // ExtendFeedbackManagement migration'ındaki CreateSequence çağrısıdır.
            }

            builder.Entity<Feedback>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "Feedbacks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.FeedbackNumber).IsRequired().HasMaxLength(FeedbackConsts.MaxFeedbackNumberLength);
                b.Property(x => x.Subject).IsRequired().HasMaxLength(FeedbackConsts.MaxSubjectLength);
                b.Property(x => x.Body).IsRequired().HasMaxLength(FeedbackConsts.MaxBodyLength);
                b.Property(x => x.PageUrl).HasMaxLength(FeedbackConsts.MaxPageUrlLength);
                b.Property(x => x.PageTitle).HasMaxLength(FeedbackConsts.MaxPageTitleLength);
                b.Property(x => x.UserAgent).HasMaxLength(FeedbackConsts.MaxUserAgentLength);
                b.Property(x => x.ScreenResolution).HasMaxLength(FeedbackConsts.MaxScreenSizeLength);
                b.Property(x => x.AppVersion).HasMaxLength(FeedbackConsts.MaxAppVersionLength);
                b.Property(x => x.SubmittedByUserName).HasMaxLength(FeedbackConsts.MaxUserNameLength);
                b.Property(x => x.ScreenshotFileName).HasMaxLength(FeedbackConsts.MaxFileNameLength);
                b.Property(x => x.AdminTags).HasMaxLength(FeedbackConsts.MaxTagsLength);
                b.Property(x => x.BreadcrumbJson).HasMaxLength(FeedbackConsts.MaxBreadcrumbLength);
                b.Property(x => x.DetailsJson).HasMaxLength(FeedbackConsts.MaxDetailsJsonLength);
                b.Property(x => x.ModuleCode).HasMaxLength(FeedbackConsts.MaxModuleCodeLength);
                b.Property(x => x.ComponentCode).HasMaxLength(FeedbackConsts.MaxComponentCodeLength);
                b.Property(x => x.ActionCode).HasMaxLength(FeedbackConsts.MaxActionCodeLength);
                b.Property(x => x.RelatedEntityType).HasMaxLength(FeedbackConsts.MaxEntityTypeLength);
                b.Property(x => x.AssignedUserName).HasMaxLength(FeedbackConsts.MaxUserNameLength);

                b.HasMany(x => x.Comments)
                 .WithOne()
                 .HasForeignKey(x => x.FeedbackId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Yönetici panelinin ana filtreleri
                b.HasIndex(x => new { x.TenantId, x.Status });
                b.HasIndex(x => x.CreationTime);
                // Sayfa bazlı ısı haritası: "hangi ekran en çok geri bildirim alıyor"
                b.HasIndex(x => x.PageUrl);
                // FB-no ile arama; soft-delete olduğundan filter'lı unique
                b.HasIndex(x => x.FeedbackNumber).IsUnique().HasFilter(isSqlServer ? "[IsDeleted] = 0" : "\"IsDeleted\" = false");
                b.HasIndex(x => x.AssignedUserId);
                b.HasIndex(x => x.ModuleCode);
            });

            builder.Entity<FeedbackUpload>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FeedbackUploads", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(FeedbackConsts.MaxFileNameLength);

                // Saklanan ad sunucuda üretilir ve rastgeledir; tekillik sahiplik kaydının kendisidir.
                b.HasIndex(x => x.StoredFileName).IsUnique();
                b.HasIndex(x => x.UserId);
            });

            builder.Entity<FeedbackAttachment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FeedbackAttachments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.FileName).IsRequired().HasMaxLength(FeedbackConsts.MaxFileNameLength);
                b.Property(x => x.StoredFileName).IsRequired().HasMaxLength(FeedbackConsts.MaxFileNameLength);
                b.Property(x => x.ContentType).HasMaxLength(FeedbackConsts.MaxContentTypeLength);

                b.HasOne<Feedback>()
                 .WithMany()
                 .HasForeignKey(x => x.FeedbackId)
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasIndex(x => x.FeedbackId);
            });

            builder.Entity<FeedbackActivity>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FeedbackActivities", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.OldValue).HasMaxLength(FeedbackConsts.MaxActivityValueLength);
                b.Property(x => x.NewValue).HasMaxLength(FeedbackConsts.MaxActivityValueLength);
                b.Property(x => x.Note).HasMaxLength(FeedbackConsts.MaxActivityNoteLength);
                b.Property(x => x.ActorName).HasMaxLength(FeedbackConsts.MaxUserNameLength);

                b.HasOne<Feedback>()
                 .WithMany()
                 .HasForeignKey(x => x.FeedbackId)
                 .OnDelete(DeleteBehavior.Cascade);

                // Zaman çizelgesi hep (FeedbackId, CreationTime) sırasıyla okunur
                b.HasIndex(x => new { x.FeedbackId, x.CreationTime });
            });

            builder.Entity<FeedbackComment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "FeedbackComments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Text).IsRequired().HasMaxLength(FeedbackConsts.MaxCommentLength);
                b.Property(x => x.AuthorName).HasMaxLength(FeedbackConsts.MaxUserNameLength);

                b.HasIndex(x => x.FeedbackId);
            });

            /* --- İSTEMCİ HATA TELEMETRİSİ YAPILANDIRMASI --- */
            builder.Entity<ClientError>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ClientErrors", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Fingerprint).IsRequired().HasMaxLength(ClientErrorConsts.FingerprintLength);
                b.Property(x => x.Message).IsRequired().HasMaxLength(ClientErrorConsts.MaxMessageLength);
                b.Property(x => x.StackTrace).HasMaxLength(ClientErrorConsts.MaxStackTraceLength);
                b.Property(x => x.PageUrl).HasMaxLength(ClientErrorConsts.MaxPageUrlLength);
                b.Property(x => x.UserAgent).HasMaxLength(ClientErrorConsts.MaxUserAgentLength);
                b.Property(x => x.ScreenResolution).HasMaxLength(ClientErrorConsts.MaxScreenSizeLength);
                b.Property(x => x.AppVersion).HasMaxLength(ClientErrorConsts.MaxAppVersionLength);
                b.Property(x => x.BreadcrumbJson).HasMaxLength(ClientErrorConsts.MaxBreadcrumbLength);

                // Tekilleştirme: aynı imzalı hata aynı tenant'ta ikinci satır AÇMAZ.
                // ClientError soft-delete değil, bu yüzden filtreye gerek yok.
                b.HasIndex(x => new { x.TenantId, x.Fingerprint }).IsUnique();

                // Panel sıralamaları + saklama worker'ının tarama sorgusu
                b.HasIndex(x => x.LastSeenAt);
                b.HasIndex(x => new { x.IsResolved, x.OccurrenceCount });
            });

            /* --- SİNYALDEN GÖREVE KÖPRÜSÜ --- */
            builder.Entity<IssueTaskLink>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "IssueTaskLinks", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.SourceKey).IsRequired().HasMaxLength(IssueTaskConsts.MaxSourceKeyLength);
                b.Property(x => x.SourceLabel).HasMaxLength(IssueTaskConsts.MaxSourceLabelLength);

                // Bir kaynak yalnızca BİR görev açar; otomatik kural da bu index'e çarpar.
                // Bağ soft-delete değil, bu yüzden filtreye gerek yok.
                b.HasIndex(x => new { x.SourceType, x.SourceKey }).IsUnique();

                // Görev tarafından bağa gitmek (geri bağ + görev silinince temizlik).
                b.HasIndex(x => x.TaskId);
            });

            /* --- RIZA / KVKK OMURGASI YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.Consents.ConsentRecord>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ConsentRecords", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.SubjectId).HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxSubjectIdLength);
                b.Property(x => x.PolicyVersion).IsRequired().HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxPolicyVersionLength);
                b.Property(x => x.AcceptedCategories).HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxAcceptedCategoriesLength);
                b.Property(x => x.IpAddress).HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxIpAddressLength);
                b.Property(x => x.UserAgent).HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxUserAgentLength);
                b.Property(x => x.SourceRef).HasMaxLength(Apya.Platform.Consents.ConsentConsts.MaxSourceRefLength);
                // Analiz sorguları: tenant + tür + zaman penceresi.
                b.HasIndex(x => new { x.TenantId, x.Type, x.OccurredAt });
                // Aynı öznenin belirli bir türde son rızasını bulmak için.
                b.HasIndex(x => new { x.TenantId, x.Type, x.SubjectId });
            });

            /* --- KAYIT TALEPLERİ YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.RegistrationRequests.RegistrationRequest>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "RegistrationRequests", PlatformConsts.DbSchema);
                b.ConfigureByConvention();
                b.Property(x => x.FullName).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxFullNameLength);
                b.Property(x => x.AuthorizedTitle).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxAuthorizedTitleLength);
                b.Property(x => x.Email).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxEmailLength);
                b.Property(x => x.Phone).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxPhoneLength);
                b.Property(x => x.CompanyName).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxCompanyNameLength);
                b.Property(x => x.TaxNumber).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxTaxNumberLength);
                b.Property(x => x.TaxOffice).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxTaxOfficeLength);
                b.Property(x => x.Address).IsRequired().HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxAddressLength);
                b.Property(x => x.CorporateEmail).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxCorporateEmailLength);
                b.Property(x => x.OperationalContactName).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxOperationalContactNameLength);
                b.Property(x => x.OperationalContactPhone).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxOperationalContactPhoneLength);
                b.Property(x => x.Message).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxMessageLength);
                b.Property(x => x.AdminNote).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxAdminNoteLength);
                b.Property(x => x.IpAddress).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxIpAddressLength);
                b.Property(x => x.UserAgent).HasMaxLength(Apya.Platform.RegistrationRequests.RegistrationRequestConsts.MaxUserAgentLength);
                // Para alanı: teklif edilen yıllık bedel (TL). Kuruş hassasiyeti yeter.
                b.Property(x => x.OfferedAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.InviteTokenHash).HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.InviteTokenHashLength);
                // Panelin varsayılan sorgusu: duruma göre süz, en yeniden eskiye sırala.
                b.HasIndex(x => new { x.Status, x.CreationTime });
                // Kötüye kullanım sayacı: aynı IP adresinin son bir saatteki talepleri.
                b.HasIndex(x => new { x.IpAddress, x.CreationTime });
                // Davet bağlantısının tek sorgusu: gelen jetonun özetini bul. Tekil DEĞİL —
                // host yeni bağlantı üretince eski hash yerini yenisine bırakır, ama iki
                // farklı talebin aynı özeti taşıması pratikte imkânsız olduğu için tekillik
                // kısıtı eklemek yalnızca gereksiz bir kilitlenme noktası olurdu.
                b.HasIndex(x => x.InviteTokenHash);
            });

            /* --- HİZMET PROTOKOLÜ YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.Agreements.ServiceAgreement>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ServiceAgreements", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Number).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxNumberLength);
                b.Property(x => x.TemplateVersion).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxTemplateVersionLength);
                // Onaylanan metnin tamamı: uzunluk sınırı YOK, belge kırpılamaz.
                b.Property(x => x.RenderedHtml).IsRequired();
                b.Property(x => x.ContentHash).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxContentHashLength);
                b.Property(x => x.ApproverName).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxApproverNameLength);
                b.Property(x => x.ApproverTitle).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxApproverTitleLength);
                b.Property(x => x.ApproverEmail).IsRequired().HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxApproverEmailLength);
                b.Property(x => x.ApprovedIp).HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxIpAddressLength);
                b.Property(x => x.ApprovedUserAgent).HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxUserAgentLength);
                b.Property(x => x.TerminationReason).HasMaxLength(Apya.Platform.Agreements.ServiceAgreementConsts.MaxTerminationReasonLength);
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                b.Property(x => x.SuccessFeePercent).HasColumnType("decimal(5,2)");

                // Sözleşme numarası benzersiz. Kayıt soft-delete DEĞİL (AuditedAggregateRoot),
                // bu yüzden filtresiz tekil indeks güvenli: silinen bir numara rezerve kalmaz.
                b.HasIndex(x => x.Number).IsUnique();
                // Kiracının "sözleşmem" sorgusu.
                b.HasIndex(x => x.TenantId);
                // Yeniden deneme yolu: bu talebin sözleşmesi zaten var mı?
                b.HasIndex(x => x.RegistrationRequestId).IsUnique();
            });

            /* --- FATURALAMA YAPILANDIRMASI --- */
            builder.Entity<Apya.Platform.Billing.SubscriptionInvoice>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "SubscriptionInvoices", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Number).IsRequired().HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxNumberLength);
                b.Property(x => x.OfficialNumber).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxOfficialNumberLength);
                b.Property(x => x.Notes).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxNotesLength);
                b.Property(x => x.FileName).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxFileNameLength);
                b.Property(x => x.StoredFileName).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxStoredFileNameLength);
                b.Property(x => x.NetAmount).HasColumnType("decimal(18,2)");
                b.Property(x => x.VatRate).HasColumnType("decimal(5,2)");

                // Tahsilatlar faturanın parçası: fatura silinirse birlikte gider.
                b.HasMany(x => x.Payments)
                 .WithOne()
                 .HasForeignKey(p => p.InvoiceId)
                 .OnDelete(DeleteBehavior.Cascade);

                // İç takip numarası benzersiz. Kayıt soft-delete DEĞİL (fatura silinmez,
                // iptal edilir) → filtresiz tekil indeks güvenli.
                b.HasIndex(x => x.Number).IsUnique();

                // Kiracının "faturalarım" sorgusu ve host listesinin varsayılan sıralaması.
                b.HasIndex(x => new { x.TenantId, x.IssueDate });
                // Vadesi geçenler taraması.
                b.HasIndex(x => new { x.Status, x.DueDate });
            });

            builder.Entity<Apya.Platform.Billing.SubscriptionPayment>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "SubscriptionPayments", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Reference).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxReferenceLength);
                b.Property(x => x.FileName).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxFileNameLength);
                b.Property(x => x.StoredFileName).HasMaxLength(Apya.Platform.Billing.BillingConsts.MaxStoredFileNameLength);
                b.Property(x => x.Amount).HasColumnType("decimal(18,2)");

                b.HasIndex(x => x.InvoiceId);
            });

            /* --- SÜRÜM NOTU YAYIN KARARLARI --- */
            builder.Entity<Apya.Platform.ReleaseNotes.ReleaseNotePublication>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "ReleaseNotePublications", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.Version).IsRequired()
                    .HasMaxLength(Apya.Platform.ReleaseNotes.ReleaseNotePublicationConsts.MaxVersionLength);
                b.Property(x => x.ItemKey).IsRequired()
                    .HasMaxLength(Apya.Platform.ReleaseNotes.ReleaseNotePublicationConsts.MaxItemKeyLength);
                b.Property(x => x.Packages).IsRequired()
                    .HasMaxLength(Apya.Platform.ReleaseNotes.ReleaseNotePublicationConsts.MaxPackagesLength);

                // Madde başına tek karar. Kayıt host seviyesindedir (IMultiTenant yok) ve
                // soft-delete DEĞİL → filtresiz tekil indeks güvenli.
                b.HasIndex(x => new { x.Version, x.ItemKey }).IsUnique();
            });

            builder.Entity<Apya.Platform.Dashboard.DashboardLayout>(b =>
            {
                b.ToTable(PlatformConsts.DbTablePrefix + "DashboardLayouts", PlatformConsts.DbSchema);
                b.ConfigureByConvention();

                b.Property(x => x.ViewKey).IsRequired()
                    .HasMaxLength(Apya.Platform.Dashboard.DashboardConsts.MaxViewKeyLength);
                b.Property(x => x.CardsJson).IsRequired()
                    .HasMaxLength(Apya.Platform.Dashboard.DashboardConsts.MaxCardsJsonLength);

                // Kullanıcı başına görünüm başına tek düzen. DashboardLayout soft-delete
                // DEĞİL (bkz entity notu) → filtresiz tekil indeks güvenli.
                b.HasIndex(x => new { x.UserId, x.ViewKey }).IsUnique();
            });

            // 'text' tipi PostgreSQL'de doğaldır; SQL Server'da kullanımdan kalkmıştır.
            // Postgres modeline (ve snapshot'ına) dokunmadan, YALNIZCA SQL Server modeli
            // inşa edilirken tüm 'text' kolonlarını 'nvarchar(max)'a çeviririz.
            if (isSqlServer)
            {
                foreach (var entityType in builder.Model.GetEntityTypes())
                {
                    foreach (var property in entityType.GetProperties())
                    {
                        if (string.Equals(property.GetColumnType(), "text", System.StringComparison.OrdinalIgnoreCase))
                        {
                            property.SetColumnType("nvarchar(max)");
                        }
                    }
                }
            }
        }
    }
}