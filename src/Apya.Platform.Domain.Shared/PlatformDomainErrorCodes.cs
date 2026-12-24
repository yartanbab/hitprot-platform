namespace Apya.Platform;

/// <summary>
/// REV-006: Tüm iş mantığı hata kodları burada merkezi olarak tanımlanır.
/// ABP, "Platform:" prefix'ini otomatik olarak lokalizasyon kaynağına eşler
/// (PlatformDomainSharedModule → MapCodeNamespace("Platform", ...)).
/// </summary>
public static class PlatformDomainErrorCodes
{
    // --- Görev (Task) Modülü ---
    public const string TaskTitleRequired = "Platform:Task:TitleRequired";
    public const string TaskViewPrivateDenied = "Platform:Task:ViewPrivateDenied";
    public const string TaskViewImpersonationDenied = "Platform:Task:ViewImpersonationDenied";
    public const string TaskUpdateDenied = "Platform:Task:UpdateDenied";
    public const string TaskDeleteDenied = "Platform:Task:DeleteDenied";
    public const string TaskEstimateNegative = "Platform:Task:EstimateNegative";
    public const string TaskParentNotFound = "Platform:Task:ParentNotFound";
    public const string TaskParentProjectMismatch = "Platform:Task:ParentProjectMismatch";
    public const string TaskParentTooDeep = "Platform:Task:ParentTooDeep";
    public const string TaskWorkStepProjectMismatch = "Platform:Task:WorkStepProjectMismatch";
    public const string TaskAssigneeNotFound = "Platform:Task:AssigneeNotFound";
    public const string TaskTransferNoTarget = "Platform:Task:TransferNoTarget";
    public const string TaskTransferSameProject = "Platform:Task:TransferSameProject";
    public const string TaskCancelReasonRequired = "Platform:Task:CancelReasonRequired";
    public const string TaskCancelOnlyWithReason = "Platform:Task:CancelOnlyWithReason";
    public const string TaskCancelledRestoreFirst = "Platform:Task:CancelledRestoreFirst";

    // --- Görev dış paylaşım linki (misafir erişimi) ---
    public const string TaskShareLinkExpired = "Platform:Task:ShareLinkExpired";
    public const string TaskShareLinkRevoked = "Platform:Task:ShareLinkRevoked";
    public const string TaskShareCommentNotAllowed = "Platform:Task:ShareCommentNotAllowed";
    public const string TaskShareUploadNotAllowed = "Platform:Task:ShareUploadNotAllowed";
    public const string TaskShareDownloadNotAllowed = "Platform:Task:ShareDownloadNotAllowed";
    public const string TaskShareUploadLimitExceeded = "Platform:Task:ShareUploadLimitExceeded";
    public const string TaskShareRecipientNameRequired = "Platform:Task:ShareRecipientNameRequired";
    public const string TaskDependencySelf = "Platform:Task:DependencySelf";
    public const string TaskDependencyCycle = "Platform:Task:DependencyCycle";
    public const string TaskShareLifetimeInvalid = "Platform:Task:ShareLifetimeInvalid";

    // --- Cari (Customer) Modülü ---
    public const string CustomerNameRequired = "Platform:Customer:NameRequired";
    public const string CustomerFieldTooLong = "Platform:Customer:FieldTooLong";

    // --- Cari Hareket (CustomerLedger) Modülü — APYA-142 ---
    public const string CustomerLedgerCustomerRequired = "Platform:CustomerLedger:CustomerRequired";
    public const string CustomerLedgerAmountInvalid = "Platform:CustomerLedger:AmountInvalid";

    // --- Gelir (Income) Modülü — APYA-142d ---
    public const string IncomeTitleRequired = "Platform:Income:TitleRequired";
    public const string IncomeFieldTooLong = "Platform:Income:FieldTooLong";
    public const string IncomeAmountInvalid = "Platform:Income:AmountInvalid";

    // --- Kasa (CashAccount) Modülü — APYA-133 ---
    public const string CashAccountNameRequired = "Platform:CashAccount:NameRequired";
    public const string CashAccountFieldTooLong = "Platform:CashAccount:FieldTooLong";
    public const string CashAccountCurrencyInvalid = "Platform:CashAccount:CurrencyInvalid";

    // --- Kur (ExchangeRate) Modülü — APYA-137 ---
    public const string ExchangeRateCurrencyInvalid = "Platform:ExchangeRate:CurrencyInvalid";
    public const string ExchangeRateSameCurrency = "Platform:ExchangeRate:SameCurrency";
    public const string ExchangeRateInvalid = "Platform:ExchangeRate:RateInvalid";

    // --- Kasa Hareketi (CashMovement) Modülü — APYA-134 ---
    public const string CashMovementAccountRequired = "Platform:CashMovement:AccountRequired";
    public const string CashMovementAmountInvalid = "Platform:CashMovement:AmountInvalid";

    // --- Gider (Expense) Modülü — APYA-135 ---
    public const string ExpenseTitleRequired = "Platform:Expense:TitleRequired";
    public const string ExpenseFieldTooLong = "Platform:Expense:FieldTooLong";
    public const string ExpenseAmountInvalid = "Platform:Expense:AmountInvalid";
    public const string IncomeDocumentProjectMismatch = "Platform:Income:DocumentProjectMismatch";

    // --- Fatura (Invoice) Modülü ---
    public const string InvoiceNumberRequired = "Platform:Invoice:NumberRequired";
    public const string InvoiceNotEditable = "Platform:Invoice:NotEditable";
    public const string InvoicePartyLockedByPayment = "Platform:Invoice:PartyLockedByPayment";
    public const string InvoiceTaxRateInvalid = "Platform:Invoice:TaxRateInvalid";
    public const string InvoiceCurrencyInvalid = "Platform:Invoice:CurrencyInvalid";
    public const string InvoiceItemAmountInvalid = "Platform:Invoice:ItemAmountInvalid";
    public const string InvoiceSortingInvalid = "Platform:Invoice:SortingInvalid";
    public const string InvoiceCancelReasonRequired = "Platform:Invoice:CancelReasonRequired";
    public const string InvoiceHasPayments = "Platform:Invoice:HasPayments";

    // --- Fatura Tahsilatı → Kasa (APYA-136) ---
    public const string PaymentAmountInvalid = "Platform:Payment:AmountInvalid";
    public const string PaymentDateInFuture = "Platform:Payment:DateInFuture";

    // --- Proje (Project) Modülü ---
    public const string ProjectNotFound = "Platform:Project:NotFound";
    public const string ProjectCodeAlreadyExists = "Platform:Project:CodeAlreadyExists";
    public const string ProjectNameRequired = "Platform:Project:NameRequired";
    public const string ProjectBudgetInvalid = "Platform:Project:BudgetInvalid";
    public const string ProjectScheduleInvalid = "Platform:Project:ScheduleInvalid";
    public const string ProjectClosed = "Platform:Project:Closed";
    public const string ProjectReopenReasonRequired = "Platform:Project:ReopenReasonRequired";

    // PRJ-08 · Proje göstergeleri
    public const string ProjectIndicatorNameRequired = "Platform:Project:IndicatorNameRequired";
    public const string ProjectIndicatorTargetInvalid = "Platform:Project:IndicatorTargetInvalid";
    public const string ProjectIndicatorWorkStepMismatch = "Platform:Project:IndicatorWorkStepMismatch";
    public const string ProjectIndicatorDocumentMismatch = "Platform:Project:IndicatorDocumentMismatch";
    public const string ProjectCategoryNameRequired = "Platform:ProjectCategory:NameRequired";
    public const string ProjectCategoryNameAlreadyExists = "Platform:ProjectCategory:NameAlreadyExists";
    public const string ProjectCategorySystemReadOnly = "Platform:ProjectCategory:SystemReadOnly";
    public const string ProjectCategoryInUse = "Platform:ProjectCategory:InUse";
    public const string ProjectCategoryNotFound = "Platform:ProjectCategory:NotFound";

    // --- Hibe (Grant) Modülü ---
    public const string GrantCallScheduleInvalid = "Platform:Grant:CallScheduleInvalid";
    public const string GrantCallClosureReasonNeedsClosed = "Platform:Grant:CallClosureReasonNeedsClosed";
    public const string GrantCostLimitPercentInvalid = "Platform:Grant:CostLimitPercentInvalid";
    public const string GrantPublishRequiredFieldsMissing = "Platform:Grant:PublishRequiredFieldsMissing";
    public const string GrantStageTemplateInUse = "Platform:Grant:StageTemplateInUse";
    public const string GrantStageTemplateStepInUse = "Platform:Grant:StageTemplateStepInUse";
    public const string GrantCallInUse = "Platform:Grant:CallInUse";
    public const string GrantProgramInUse = "Platform:Grant:ProgramInUse";
    public const string GrantDraftIdentityRequired = "Platform:Grant:DraftIdentityRequired";
    public const string GrantParameterNoSourceValue = "Platform:Grant:ParameterNoSourceValue";
    public const string GrantIssuerNameDuplicate = "Platform:Grant:IssuerNameDuplicate";
    public const string GrantIssuerHasPrograms = "Platform:Grant:IssuerHasPrograms";
    public const string GrantIssuerMergeSelf = "Platform:Grant:IssuerMergeSelf";
    public const string GrantHistoryFileInvalid = "Platform:Grant:HistoryFileInvalid";
    public const string GrantHistoryFileUnchanged = "Platform:Grant:HistoryFileUnchanged";
    public const string GrantSystemUrlInvalid = "Platform:Grant:SystemUrlInvalid";
    public const string GrantProgramFileUnchanged = "Platform:Grant:ProgramFileUnchanged";
    public const string GrantProgramFileNotCurrent = "Platform:Grant:ProgramFileNotCurrent";
    public const string GrantReportRuleAnchorInvalid = "Platform:Grant:ReportRuleAnchorInvalid";
    public const string GrantReportRuleOffsetInvalid = "Platform:Grant:ReportRuleOffsetInvalid";
    public const string GrantReportRuleRepeatInvalid = "Platform:Grant:ReportRuleRepeatInvalid";

    // 2a · Başvuru sihirbazı
    public const string GrantBudgetAmountNegative = "Platform:Grant:BudgetAmountNegative";
    public const string GrantBudgetCostItemNotEligible = "Platform:Grant:BudgetCostItemNotEligible";
    public const string GrantWizardStepInvalid = "Platform:Grant:WizardStepInvalid";
    public const string GrantWizardDurationInvalid = "Platform:Grant:WizardDurationInvalid";
    public const string GrantApplicationAlreadySubmitted = "Platform:Grant:ApplicationAlreadySubmitted";

    /// <summary>🔴 LIF-05: Çağrı KAPANMIŞ; kapanış zinciri firmaya zaten haber verdi.</summary>
    public const string GrantApplicationCallClosed = "Platform:Grant:ApplicationCallClosed";

    /// <summary>🔴 CNV-05: İstemci, başvuruda karşılığı olmayan bir bütçe kalemi gönderdi.</summary>
    public const string GrantConversionBudgetLineUnknown = "Platform:Grant:ConversionBudgetLineUnknown";
    public const string GrantFieldLockedByOther = "Platform:Grant:FieldLockedByOther";
    public const string GrantApplicationLocked = "Platform:Grant:ApplicationLocked";

    // Hibe başvurusu hedefleri (dönüşümde proje göstergesine kopyalanır)
    public const string GrantTargetNameRequired = "Platform:Grant:TargetNameRequired";
    public const string GrantTargetValueInvalid = "Platform:Grant:TargetValueInvalid";

    // Hibe dosyası
    /// <summary>Bölüm henüz etkin değil: müdahaleyi açan olay gerçekleşmedi.</summary>
    public const string GrantFileSectionNotEnabled = "Platform:Grant:FileSectionNotEnabled";
    public const string GrantSubmissionDateInFuture = "Platform:Grant:SubmissionDateInFuture";
    public const string GrantSubmissionAfterDeadline = "Platform:Grant:SubmissionAfterDeadline";
    /// <summary>Kuruma gönderim tarihi yokken karar girilemez.</summary>
    public const string GrantDecisionBeforeSubmission = "Platform:Grant:DecisionBeforeSubmission";
    /// <summary>Danışmanın girdiği ya da onayladığı, yahut itirazı gönderilmiş kararı firma değiştiremez.</summary>
    public const string GrantDecisionLocked = "Platform:Grant:DecisionLocked";

    // 2b · Evrak takibi
    public const string GrantDocumentNotUploaded = "Platform:Grant:DocumentNotUploaded";
    public const string GrantDocumentPackageIncomplete = "Platform:Grant:DocumentPackageIncomplete";

    // 2c · Pipeline konsolu
    public const string GrantPipelineStepNotInTemplate = "Platform:Grant:PipelineStepNotInTemplate";
    public const string GrantPipelineAssigneeNotHost = "Platform:Grant:PipelineAssigneeNotHost";

    // 2d · Başvuru detayı
    public const string GrantConsultingHoursInvalid = "Platform:Grant:ConsultingHoursInvalid";
    public const string GrantSuccessFeeInvalid = "Platform:Grant:SuccessFeeInvalid";
    public const string GrantPipelineNoNextStep = "Platform:Grant:PipelineNoNextStep";

    // 2e · Projeye dönüştürme
    public const string GrantApplicationAlreadyConverted = "Platform:Grant:ApplicationAlreadyConverted";
    public const string GrantConversionNotApproved = "Platform:Grant:ConversionNotApproved";
    public const string GrantConversionDecisionMissing = "Platform:Grant:ConversionDecisionMissing";
    public const string GrantConversionRejected = "Platform:Grant:ConversionRejected";
    public const string GrantConversionMappingMissing = "Platform:Grant:ConversionMappingMissing";

    // Sözleşmeden proje planı
    /// <summary>Kurumun kabul kararı yokken sözleşme kaydı açılamaz, plan onaylanamaz.</summary>
    public const string GrantContractDecisionRequired = "Platform:Grant:ContractDecisionRequired";
    /// <summary>Onaylanmış plan değişmez.</summary>
    public const string GrantContractLocked = "Platform:Grant:ContractLocked";
    public const string GrantContractScheduleInvalid = "Platform:Grant:ContractScheduleInvalid";
    public const string GrantContractAmountInvalid = "Platform:Grant:ContractAmountInvalid";
    public const string GrantContractFileRequired = "Platform:Grant:ContractFileRequired";
    public const string GrantContractTermsRequired = "Platform:Grant:ContractTermsRequired";
    public const string GrantContractBudgetRequired = "Platform:Grant:ContractBudgetRequired";
    /// <summary>Kalem toplamı sözleşme toplamından farklı: onay gerekçe ister.</summary>
    public const string GrantContractDifferenceReasonRequired = "Platform:Grant:ContractDifferenceReasonRequired";
    /// <summary>Taslakta satır anahtarı yineleniyor ya da bağ olmayan bir satırı gösteriyor.</summary>
    public const string GrantContractPlanInvalid = "Platform:Grant:ContractPlanInvalid";
    public const string GrantContractTooManyRows = "Platform:Grant:ContractTooManyRows";

    // Sözleşmenin yapay zekâyla okunması.
    public const string GrantContractReadUnavailable = "Platform:Grant:ContractReadUnavailable";
    public const string GrantContractReadNotAllowed = "Platform:Grant:ContractReadNotAllowed";
    public const string GrantContractReadFileType = "Platform:Grant:ContractReadFileType";
    public const string GrantContractReadNoText = "Platform:Grant:ContractReadNoText";
    public const string GrantContractReadFailed = "Platform:Grant:ContractReadFailed";
    public const string GrantContractProposalDecided = "Platform:Grant:ContractProposalDecided";
    /// <summary>Görev önerileri, bekleyen bütçe kalemi önerileri karara bağlanmadan onaylanamaz.</summary>
    public const string GrantContractBudgetProposalFirst = "Platform:Grant:ContractBudgetProposalFirst";

    // 6b · Red ve itiraz
    public const string GrantAppealOnlyForRejection = "Platform:Grant:AppealOnlyForRejection";
    public const string GrantAppealAlreadySubmitted = "Platform:Grant:AppealAlreadySubmitted";
    public const string GrantAppealWindowClosed = "Platform:Grant:AppealWindowClosed";
    public const string GrantAppealNotSubmitted = "Platform:Grant:AppealNotSubmitted";
    public const string GrantAppealAcceptedOutcomeInvalid = "Platform:Grant:AppealAcceptedOutcomeInvalid";
    public const string GrantAppealNoItems = "Platform:Grant:AppealNoItems";
    public const string GrantDecisionNotFound = "Platform:Grant:DecisionNotFound";

    // 6c · Uygulama ve tahsilat
    public const string GrantTranchePaymentBlockedByReport = "Platform:Grant:TranchePaymentBlockedByReport";
    public const string GrantRangeCompanyAgeInverted = "Platform:Grant:RangeCompanyAgeInverted";
    public const string GrantRangeTrlInverted = "Platform:Grant:RangeTrlInverted";
    public const string GrantRangeRevenueInverted = "Platform:Grant:RangeRevenueInverted";
    public const string GrantRangeAmountInverted = "Platform:Grant:RangeAmountInverted";
    public const string GrantTrancheAmountInvalid = "Platform:Grant:TrancheAmountInvalid";
    public const string GrantApprovedAmountInvalid = "Platform:Grant:ApprovedAmountInvalid";

    // 6d · Bildirim şablonları
    public const string GrantNotificationTemplateNeedsChannel = "Platform:Grant:NotificationTemplateNeedsChannel";
    public const string GrantNotificationTemplateMandatory = "Platform:Grant:NotificationTemplateMandatory";
    public const string GrantNotificationTemplateNotFound = "Platform:Grant:NotificationTemplateNotFound";
    public const string GrantNotificationTemplateAudienceNotReached = "Platform:Grant:NotificationTemplateAudienceNotReached";
    public const string GrantNotificationTemplateAudienceExists = "Platform:Grant:NotificationTemplateAudienceExists";
    public const string GrantNotificationTemplateGeneralNotDeletable = "Platform:Grant:NotificationTemplateGeneralNotDeletable";
    public const string NotificationTemplateNotFound = "Platform:Notification:TemplateNotFound";
    public const string GrantNotificationEscalationNotAllowed = "Platform:Grant:NotificationEscalationNotAllowed";
    public const string GrantNotificationEscalationDaysInvalid = "Platform:Grant:NotificationEscalationDaysInvalid";

    // 5a / 1g · Ön değerlendirme talepleri
    public const string GrantLeadAlreadyConverted = "Platform:Grant:LeadAlreadyConverted";
    public const string GrantLeadCallNotOpen = "Platform:Grant:LeadCallNotOpen";
    public const string GrantLeadNotFound = "Platform:Grant:LeadNotFound";
    public const string GrantLeadRateLimitExceeded = "Platform:Grant:LeadRateLimitExceeded";

    // İlgi talepleri · kiracı bildirir, host karara bağlar
    public const string GrantInterestAlreadyOpen = "Platform:Grant:InterestAlreadyOpen";

    /// <summary>🔴 LIF-04: Çağrı ilgi bildirmeye AÇIK değil (taslak, planlanmış ya da kapanmış).</summary>
    public const string GrantInterestCallNotOpen = "Platform:Grant:InterestCallNotOpen";
    public const string GrantInterestNotFound = "Platform:Grant:InterestNotFound";
    public const string GrantInterestAlreadyAnswered = "Platform:Grant:InterestAlreadyAnswered";
    public const string GrantInterestReasonRequired = "Platform:Grant:InterestReasonRequired";
    public const string GrantInterestNotWithdrawable = "Platform:Grant:InterestNotWithdrawable";
    public const string GrantInterestPartnerAnswerRequired = "Platform:Grant:InterestPartnerAnswerRequired";
    public const string GrantInterestAssigneeNotFound = "Platform:Grant:InterestAssigneeNotFound";
    public const string GrantInterestIdeaNotLinked = "Platform:Grant:InterestIdeaNotLinked";
    public const string GrantInterestAlreadyLinked = "Platform:Grant:InterestAlreadyLinked";
    public const string GrantIdeaCallNotOpen = "Platform:Grant:IdeaCallNotOpen";
    public const string GrantDispatchCallNotOpen = "Platform:Grant:DispatchCallNotOpen";
    public const string GrantInvitationCallNotOpen = "Platform:Grant:InvitationCallNotOpen";
    public const string GrantInvitationNoRecipients = "Platform:Grant:InvitationNoRecipients";
    public const string GrantInvitationMessageRequired = "Platform:Grant:InvitationMessageRequired";
    public const string GrantInvitationReminderInvalid = "Platform:Grant:InvitationReminderInvalid";
    public const string GrantMeetingSlotsInvalid = "Platform:Grant:MeetingSlotsInvalid";
    public const string GrantMeetingAlreadyOpen = "Platform:Grant:MeetingAlreadyOpen";
    public const string GrantMeetingNotPending = "Platform:Grant:MeetingNotPending";
    public const string GrantMeetingNoteRequired = "Platform:Grant:MeetingNoteRequired";
    public const string GrantMeetingInterestClosed = "Platform:Grant:MeetingInterestClosed";
    public const string GrantUnknownProvince = "Platform:Grant:UnknownProvince";

    // --- Dosya (File) Modülü ---
    public const string FileUnsupportedExtension = "Platform:File:UnsupportedExtension";
    public const string FileSizeExceeded = "Platform:File:SizeExceeded";

    // --- Doküman (Documents) Modülü — belge/meta şema ---
    public const string DocumentFolderNotEmpty = "Platform:Documents:FolderNotEmpty";
    public const string DocumentFolderParentInvalid = "Platform:Documents:FolderParentInvalid";
    public const string DocumentFileNameRequired = "Platform:Documents:FileNameRequired";
    public const string DocumentFileLocked = "Platform:Documents:FileLocked";
    public const string DocumentFileAmountInvalid = "Platform:Documents:FileAmountInvalid";
    public const string DocumentTypeNameRequired = "Platform:Documents:TypeNameRequired";
    public const string DocumentTypeCodeRequired = "Platform:Documents:TypeCodeRequired";
    public const string DocumentFieldKeyRequired = "Platform:Documents:FieldKeyRequired";
    public const string DocumentTagNameRequired = "Platform:Documents:TagNameRequired";
    public const string DocumentWorkStepMismatch = "Platform:Documents:WorkStepMismatch";
    public const string CompliancePackageNameRequired = "Platform:Documents:CompliancePackageNameRequired";
    public const string ComplianceRequirementTitleRequired = "Platform:Documents:ComplianceRequirementTitleRequired";
    public const string ComplianceWaiveReasonRequired = "Platform:Documents:ComplianceWaiveReasonRequired";
    public const string CompliancePackageAlreadyApplied = "Platform:Documents:CompliancePackageAlreadyApplied";
    public const string CompliancePackageReadOnly = "Platform:Documents:CompliancePackageReadOnly";
    public const string CompliancePackageInUse = "Platform:Documents:CompliancePackageInUse";
    public const string ComplianceTaskSourceRequiresTask = "Platform:Documents:ComplianceTaskSourceRequiresTask";

    // --- Rapor / teslim paketi (Faz C) ---
    public const string ReportTemplateNameRequired = "Platform:Documents:ReportTemplateNameRequired";
    public const string ReportTemplateIsSystem = "Platform:Documents:ReportTemplateIsSystem";
    public const string DeliveryPackageNameRequired = "Platform:Documents:DeliveryPackageNameRequired";
    public const string DeliveryPackageBlocked = "Platform:Documents:DeliveryPackageBlocked";
    public const string DeliveryPackageNotEditable = "Platform:Documents:DeliveryPackageNotEditable";
    public const string DeliveryPackageItemLimit = "Platform:Documents:DeliveryPackageItemLimit";
    public const string ShareLinkExpired = "Platform:Documents:ShareLinkExpired";
    public const string ShareLinkRevoked = "Platform:Documents:ShareLinkRevoked";
    public const string ShareLinkDownloadNotAllowed = "Platform:Documents:ShareLinkDownloadNotAllowed";
    public const string ReportSubscriberEmailInvalid = "Platform:Documents:ReportSubscriberEmailInvalid";

    // --- Yönetim: kural motoru + alan bazlı izinler (Faz D) ---
    public const string DocumentRuleNameRequired = "Platform:Documents:RuleNameRequired";
    public const string DocumentRuleConditionLimit = "Platform:Documents:RuleConditionLimit";
    public const string DocumentRuleActionLimit = "Platform:Documents:RuleActionLimit";
    public const string DocumentRuleNoActions = "Platform:Documents:RuleNoActions";
    public const string DocumentRuleDisabled = "Platform:Documents:RuleDisabled";
    public const string DocumentRuleAffectedLimit = "Platform:Documents:RuleAffectedLimit";
    public const string DocumentTypeIsSystem = "Platform:Documents:TypeIsSystem";
    public const string DocumentTypeInUse = "Platform:Documents:TypeInUse";
    public const string DocumentIntegrationNameRequired = "Platform:Documents:IntegrationNameRequired";

    // --- Eşleştirme + risk kütüğü (Faz E) ---
    public const string ProjectRiskTitleRequired = "Platform:Projects:RiskTitleRequired";
    public const string DocumentExpenseAlreadyMatched = "Platform:Documents:ExpenseAlreadyMatched";
    public const string WorkStepNameRequired = "Platform:Documents:WorkStepNameRequired";
    public const string WorkStepScheduleInvalid = "Platform:Documents:WorkStepScheduleInvalid";

    // --- Dinamik Varlıklar (DynamicAssets) Modülü ---
    public const string DocumentSlugAlreadyExists = "Platform:DynamicAssets:SlugAlreadyExists";
    public const string DocumentBlockNotFound = "Platform:DynamicAssets:BlockNotFound";
    public const string DocumentTitleRequired = "Platform:DynamicAssets:TitleRequired";
    public const string DocumentNotATemplate = "Platform:DynamicAssets:DocumentNotATemplate";
    public const string AiFormGenerationFailed = "Platform:DynamicAssets:AiFormGenerationFailed";
    public const string AiFormParseFailed = "Platform:DynamicAssets:AiFormParseFailed";
    public const string ResponseCommentNotFound = "Platform:DynamicAssets:ResponseCommentNotFound";
    public const string FormNotFound = "Platform:DynamicAssets:FormNotFound";
    public const string FormCategoryNameRequired = "Platform:DynamicAssets:FormCategoryNameRequired";
    public const string FormNotPublished = "Platform:DynamicAssets:FormNotPublished";
    public const string FormNotStarted = "Platform:DynamicAssets:FormNotStarted";
    public const string FormExpired = "Platform:DynamicAssets:FormExpired";
    public const string FormKvkkConsentRequired = "Platform:DynamicAssets:FormKvkkConsentRequired";
    public const string FormCaptchaFailed = "Platform:DynamicAssets:FormCaptchaFailed";
    public const string FormAnswersTooLarge = "Platform:DynamicAssets:FormAnswersTooLarge";
    public const string FormAnswersInvalid = "Platform:DynamicAssets:FormAnswersInvalid";
    public const string FormRequiredAnswerMissing = "Platform:DynamicAssets:FormRequiredAnswerMissing";
    public const string FormBlocksOutOfDate = "Platform:DynamicAssets:FormBlocksOutOfDate";
    public const string WebhookTargetUrlNotAllowed = "Platform:DynamicAssets:WebhookTargetUrlNotAllowed";

    // --- Takvim (Calendars) Modülü ---
    /// <summary>
    /// iCal abonelik adresi http/https değil ya da yerel/özel ağa çıkıyor. SSRF denetimi
    /// <c>WebhookUrlGuard</c> ile ortak; kullanıcıya dönen metin takvimin kendi metni.
    /// </summary>
    public const string CalendarIcalUrlNotAllowed = "Platform:Calendar:IcalUrlNotAllowed";

    // --- AI Modülü ---
    public const string AiProviderUnavailable = "Platform:Ai:ProviderUnavailable";
    public const string AiResponseInvalid = "Platform:Ai:ResponseInvalid";
    public const string AiQuotaExceeded = "Platform:Ai:QuotaExceeded";
    /// <summary>
    /// Kurumun yapay zekâ aktarım izni (<c>ConsentType.AiTransfer</c>) yok: istek sağlayıcıya gitmez.
    /// Kurum yöneticisi Kurumsal Veriler ekranından verir.
    /// </summary>
    public const string AiTransferConsentRequired = "Platform:Ai:TransferConsentRequired";
    /// <summary>
    /// Kiracı AI ayarında kayıtlı olmayan sağlayıcı adı gönderildi; geçerli adlar kayıtlı
    /// <c>INamedAiProvider.Name</c> değerleridir.
    /// </summary>
    public const string AiProviderUnknown = "Platform:Ai:ProviderUnknown";

    // --- AI Değerlendirme Merkezi (AI Evaluation Center) ---
    public const string PromptCodeAlreadyExists = "Platform:Ai:PromptCodeAlreadyExists";
    public const string PromptVersionNotFound = "Platform:Ai:PromptVersionNotFound";
    public const string PromptNoPublishedVersion = "Platform:Ai:PromptNoPublishedVersion";
    public const string PromptCategorySelfReference = "Platform:Ai:PromptCategorySelfReference";
    public const string AiEvaluationResultInvalidSchema = "Platform:Ai:EvaluationResultInvalidSchema";
    public const string AiProviderNotConfigured = "Platform:Ai:ProviderNotConfigured";
    /// <summary>"Kendi modelimiz" (OpenAI uyumlu uç) yalnız host'ta tanımlanır: sunucu iç ağa istek atar.</summary>
    public const string AiProviderHostOnly = "Platform:Ai:ProviderHostOnly";
    public const string AiProviderEndpointInvalid = "Platform:Ai:ProviderEndpointInvalid";

    // --- Geri Bildirim (Feedback) Modülü ---
    public const string FeedbackSubjectRequired = "Platform:Feedback:SubjectRequired";
    public const string FeedbackBodyRequired = "Platform:Feedback:BodyRequired";
    public const string FeedbackCommentRequired = "Platform:Feedback:CommentRequired";
    public const string FeedbackRateLimitExceeded = "Platform:Feedback:RateLimitExceeded";
    public const string FeedbackUploadNotFound = "Platform:Feedback:UploadNotFound";
    public const string FeedbackInvalidStatusTransition = "Platform:Feedback:InvalidStatusTransition";

    // --- Telemetri (Telemetry) Modülü ---
    public const string TelemetryDisabled = "Platform:Telemetry:Disabled";

    // --- Sinyalden göreve (IssueTasks) Modülü ---
    public const string IssueTaskAlreadyLinked = "Platform:IssueTask:AlreadyLinked";
    public const string IssueTaskTargetProjectNotSet = "Platform:IssueTask:TargetProjectNotSet";
    public const string IssueTaskTargetProjectNotFound = "Platform:IssueTask:TargetProjectNotFound";
    public const string IssueTaskSourceNotFound = "Platform:IssueTask:SourceNotFound";

    // --- Dashboard ---
    public const string DashboardLayoutTooLarge = "Platform:Dashboard:LayoutTooLarge";

    // --- Proje bütçesi (ProjectBudget) — kalem, dilim, kesinti, revizyon ---
    public const string BudgetLineNameRequired = "Platform:ProjectBudget:LineNameRequired";
    public const string BudgetLineCodeAlreadyExists = "Platform:ProjectBudget:LineCodeAlreadyExists";
    public const string BudgetLineAmountInvalid = "Platform:ProjectBudget:LineAmountInvalid";
    public const string BudgetLineInUse = "Platform:ProjectBudget:LineInUse";
    public const string BudgetLineRequired = "Platform:ProjectBudget:LineRequired";
    public const string BudgetLineProjectMismatch = "Platform:ProjectBudget:LineProjectMismatch";
    public const string BudgetTransferLimitInvalid = "Platform:ProjectBudget:TransferLimitInvalid";
    public const string BudgetLineParentInvalid = "Platform:ProjectBudget:LineParentInvalid";
    public const string BudgetLineHasChildren = "Platform:ProjectBudget:LineHasChildren";
    public const string BudgetLineGrantAmountInvalid = "Platform:ProjectBudget:LineGrantAmountInvalid";
    public const string ProjectSupportRateInvalid = "Platform:ProjectBudget:SupportRateInvalid";

    public const string TrancheAmountInvalid = "Platform:ProjectBudget:TrancheAmountInvalid";
    public const string TrancheCollectionInvalid = "Platform:ProjectBudget:TrancheCollectionInvalid";

    // FIN-06 · Tahsilatın gelir kaydı bağı
    public const string TrancheIncomeEntryNotFound = "Platform:ProjectBudget:TrancheIncomeEntryNotFound";
    public const string TrancheIncomeEntryProjectMismatch = "Platform:ProjectBudget:TrancheIncomeEntryProjectMismatch";
    public const string TrancheIncomeEntryAlreadyLinked = "Platform:ProjectBudget:TrancheIncomeEntryAlreadyLinked";
    public const string IncomeEntryLinkedToTranche = "Platform:ProjectBudget:IncomeEntryLinkedToTranche";
    public const string TaskTransferIncomeLinkedToTranche = "Platform:Task:TransferIncomeLinkedToTranche";

    public const string DeductionAmountInvalid = "Platform:ProjectBudget:DeductionAmountInvalid";
    public const string DeductionReasonRequired = "Platform:ProjectBudget:DeductionReasonRequired";
    public const string DeductionExceedsTranche = "Platform:ProjectBudget:DeductionExceedsTranche";

    public const string TaskBudgetAmountInvalid = "Platform:ProjectBudget:TaskBudgetAmountInvalid";
    public const string TaskBudgetExceedsLine = "Platform:ProjectBudget:TaskBudgetExceedsLine";
    public const string TaskBudgetLineProjectMismatch = "Platform:ProjectBudget:TaskBudgetLineProjectMismatch";

    public const string FxDonorCurrencySameAsProject = "Platform:ProjectBudget:FxDonorCurrencySameAsProject";
    public const string FxFixedRateRequired = "Platform:ProjectBudget:FxFixedRateRequired";
    public const string FxRateMissing = "Platform:ProjectBudget:FxRateMissing";

    public const string BudgetRevisionEmpty = "Platform:ProjectBudget:RevisionEmpty";
    public const string BudgetRevisionAmountInvalid = "Platform:ProjectBudget:RevisionAmountInvalid";

    // --- Kayıt Talebi (RegistrationRequests) Modülü ---
    public const string RegistrationRequestRateLimitExceeded = "Platform:RegistrationRequest:RateLimitExceeded";
    public const string RegistrationRequestOfferAmountInvalid = "Platform:RegistrationRequest:OfferAmountInvalid";
    public const string RegistrationRequestNotApproved = "Platform:RegistrationRequest:NotApproved";
    public const string RegistrationRequestAlreadyProvisioned = "Platform:RegistrationRequest:AlreadyProvisioned";

    /// <summary>
    /// Aday formda aynı e-postayla ikinci kez ilerlemeye çalıştı. HEM var olan bir hesabı
    /// HEM de işlenmekte olan bir talebi kapsar: oturumsuz form iki durumu AYIRT ETMEZ,
    /// aksi halde yanıt farkından "bu e-posta sistemde var mı" sorusu okunabilirdi.
    /// </summary>
    public const string RegistrationRequestEmailAlreadyRegistered = "Platform:RegistrationRequest:EmailAlreadyRegistered";

    // --- Faturalama (Billing) Modülü ---
    public const string BillingAmountInvalid = "Platform:Billing:AmountInvalid";
    public const string BillingInvoiceCancelled = "Platform:Billing:InvoiceCancelled";
    public const string BillingInvoiceHasPayment = "Platform:Billing:InvoiceHasPayment";
    public const string BillingPaymentNotFound = "Platform:Billing:PaymentNotFound";
    public const string BillingFileRequired = "Platform:Billing:FileRequired";
    public const string BillingFileTooLarge = "Platform:Billing:FileTooLarge";
    public const string BillingFileTypeNotAllowed = "Platform:Billing:FileTypeNotAllowed";

    // --- Kiracı Kurulumu (Tenants) Modülü ---
    /// <summary>Bu e-posta zaten bir kiracıda kullanıcıya tanımlı; ikinci hesap açılamaz.</summary>
    public const string TenantAdminEmailAlreadyInUse = "Platform:Tenant:AdminEmailAlreadyInUse";

    // --- Hizmet Protokolü (Agreements) Modülü ---
    public const string AgreementInviteInvalid = "Platform:Agreement:InviteInvalid";
    public const string AgreementInviteExpired = "Platform:Agreement:InviteExpired";
    public const string AgreementConsentRequired = "Platform:Agreement:ConsentRequired";
    public const string AgreementTenantNameTaken = "Platform:Agreement:TenantNameTaken";

    // --- Uygulama Kabuğu (Shell) ---
    /// <summary>
    /// Sekme düzeni tanınmayan bir yüzey (scope) anahtarıyla yazılmak istendi.
    /// Sessizce varsayılana düşmek başka yüzeyin düzenini ezerdi; açık hata doğru.
    /// </summary>
    public const string ShellBoardTabsScopeInvalid = "Platform:Shell:BoardTabsScopeInvalid";

    // NTF-08 · Web push aboneliği
    public const string NotificationDeviceEndpointInvalid = "Platform:Notification:DeviceEndpointInvalid";
    public const string NotificationWebPushDisabled = "Platform:Notification:WebPushDisabled";

    // --- Kurum parametreleri (veri zenginleştirme) ---
    public const string FirmParameterCodeInvalid = "Platform:FirmParameter:CodeInvalid";
    public const string FirmParameterCodeExists = "Platform:FirmParameter:CodeExists";
    public const string FirmParameterNameRequired = "Platform:FirmParameter:NameRequired";
    public const string FirmParameterLimitInvalid = "Platform:FirmParameter:LimitInvalid";
    /// <summary>Sistem parametresinin kodda yaşayan özelliği (tip, eşleştirmedeki rol, etkinlik) değiştirilmek ya da tanım silinmek istendi.</summary>
    public const string FirmParameterSystemLocked = "Platform:FirmParameter:SystemLocked";
    public const string FirmParameterHasValues = "Platform:FirmParameter:HasValues";
    public const string FirmParameterRangeInverted = "Platform:FirmParameter:RangeInverted";
    public const string FirmParameterOptionsRequired = "Platform:FirmParameter:OptionsRequired";
    public const string FirmParameterValueRequired = "Platform:FirmParameter:ValueRequired";
    public const string FirmParameterValueInvalid = "Platform:FirmParameter:ValueInvalid";
    public const string FirmParameterValueTooLong = "Platform:FirmParameter:ValueTooLong";
    public const string FirmParameterValueBelowMin = "Platform:FirmParameter:ValueBelowMin";
    public const string FirmParameterValueAboveMax = "Platform:FirmParameter:ValueAboveMax";
    public const string FirmParameterOptionNotAllowed = "Platform:FirmParameter:OptionNotAllowed";
    public const string FirmParameterSourceNotAllowed = "Platform:FirmParameter:SourceNotAllowed";
    /// <summary>Değeri platformun başka bir alanında yaşayan parametreye bu tablodan değer yazılmak istendi.</summary>
    public const string FirmParameterSystemReadOnly = "Platform:FirmParameter:SystemReadOnly";
    public const string FirmParameterInactive = "Platform:FirmParameter:Inactive";
    /// <summary>Değer kuruma aittir; host bağlamında hangi kurum için yazıldığı belli değildir.</summary>
    public const string FirmParameterTenantRequired = "Platform:FirmParameter:TenantRequired";

    // --- Kayıt listesi (sütunlar host'un, satırlar kurumun) ---
    public const string FirmParameterColumnsRequired = "Platform:FirmParameter:ColumnsRequired";
    public const string FirmParameterColumnInvalid = "Platform:FirmParameter:ColumnInvalid";
    public const string FirmParameterColumnDuplicate = "Platform:FirmParameter:ColumnDuplicate";
    /// <summary>Değer girilmiş listede bir sütun kaldırılmak ya da tipi değiştirilmek istendi.</summary>
    public const string FirmParameterColumnLocked = "Platform:FirmParameter:ColumnLocked";
    public const string FirmParameterRecordLimit = "Platform:FirmParameter:RecordLimit";
    public const string FirmParameterRecordCellRequired = "Platform:FirmParameter:RecordCellRequired";
    public const string FirmParameterRecordCellInvalid = "Platform:FirmParameter:RecordCellInvalid";
    public const string FirmParameterRecordCellTooLong = "Platform:FirmParameter:RecordCellTooLong";
    public const string FirmParameterRecordOptionNotAllowed = "Platform:FirmParameter:RecordOptionNotAllowed";

    // --- Belgeden kurum verisi okuma ---
    /// <summary>Belge yapay zekâyla okunmadan önce kişisel veri aydınlatma metni onaylanmadı.</summary>
    public const string FirmDataExtractionConsentRequired = "Platform:FirmDataExtraction:ConsentRequired";
    public const string FirmDataExtractionFileTypeNotSupported = "Platform:FirmDataExtraction:FileTypeNotSupported";
    /// <summary>Yapay zekâ modülü yüklü değil ya da kurumun paketinde yapay zekâ yok.</summary>
    public const string FirmDataExtractionUnavailable = "Platform:FirmDataExtraction:Unavailable";
    public const string FirmDataSuggestionAlreadyDecided = "Platform:FirmDataExtraction:SuggestionAlreadyDecided";
    /// <summary>Yalnız yapay zekâ hatasıyla biten okuma yeniden denenir.</summary>
    public const string FirmDataExtractionNotRetryable = "Platform:FirmDataExtraction:NotRetryable";
    /// <summary>Yeniden denenecek belge Belge Merkezi'nden silinmiş ya da dosyası yok.</summary>
    public const string FirmDataExtractionDocumentMissing = "Platform:FirmDataExtraction:DocumentMissing";

    // --- İçe / dışa aktarma şablonları ---
    public const string DataTransferTemplateIsSystem = "Platform:DataTransfer:TemplateIsSystem";
    public const string DataTransferTemplateModuleUnknown = "Platform:DataTransfer:TemplateModuleUnknown";
    public const string DataTransferTemplateColumnsInvalid = "Platform:DataTransfer:TemplateColumnsInvalid";

    // --- Programın kurum parametresine koyduğu ölçüt ---
    public const string GrantCriterionNotSupported = "Platform:GrantCriterion:NotSupported";
    public const string GrantCriterionOperatorInvalid = "Platform:GrantCriterion:OperatorInvalid";
    public const string GrantCriterionValueRequired = "Platform:GrantCriterion:ValueRequired";
    public const string GrantCriterionDuplicate = "Platform:GrantCriterion:Duplicate";

    // Süreli deneme (ücretsiz hesap tasarımı Faz 1).
    public const string TrialDaysOutOfRange = "Platform:Subscription:TrialDaysOutOfRange";
    public const string SubscriptionReadOnly = "Platform:Subscription:ReadOnly";

    // Paket izin tavanı: boş liste "tavan yok" sayılır, kaydedilemez.
    public const string PackagePermissionsEmpty = "Platform:Package:PermissionsEmpty";
}
