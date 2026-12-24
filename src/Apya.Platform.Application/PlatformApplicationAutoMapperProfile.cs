using System.Linq;
using AutoMapper;
using Apya.Platform.Projects;
using Apya.Platform.Projects.Dtos;
using Apya.Platform.Grants;
using Apya.Platform.Grants.Dtos;

namespace Apya.Platform
{
    public class ApyaPlatformApplicationAutoMapperProfile : Profile
    {
        public ApyaPlatformApplicationAutoMapperProfile()
        {
            // --- MEVCUT PROJE (PROJECTS) MODÜLÜ ---
            // Mevcut satırı şununla değiştir:
            // Hata veren satırı şununla değiştirin:
            CreateMap<Apya.Platform.DataTransfers.DataTransferRun, Apya.Platform.DataTransfers.Dtos.DataTransferRunDto>()
                .ForMember(d => d.CreatorName, o => o.Ignore());

            CreateMap<Project, ProjectDto>();
            CreateMap<ProjectCategoryDefinition, ProjectCategoryDto>();
            CreateMap<Project, ProjectDetailDto>().IncludeBase<Project, ProjectDto>();

            // Hibe (Grant) — CallCount/CriteriaTags DTO'da elle doldurulur (MapToGetOutputDtoAsync).
            CreateMap<Grant, GrantDto>()
                .ForMember(d => d.CallCount, o => o.Ignore())
                .ForMember(d => d.CriteriaTags, o => o.Ignore());
            CreateMap<CreateUpdateGrantDto, Grant>()
                .ForMember(d => d.CriteriaTags, o => o.Ignore())
                .ForMember(d => d.EligibleCostItems, o => o.Ignore())
                .ForMember(d => d.DocumentRequirements, o => o.Ignore())
                .ForMember(d => d.Calls, o => o.Ignore());

            // 1b · Parametre formu — türetilmiş alanlar (eş finansman) ve form durumu
            // (tamamlanma, eksik zorunlu alanlar, yayına uygunluk) AppService'te doldurulur.
            CreateMap<Grant, GrantParameterDto>()
                .ForMember(d => d.CriteriaTags, o => o.Ignore())
                .ForMember(d => d.EligibleCostItems, o => o.Ignore())
                .ForMember(d => d.DocumentRequirements, o => o.Ignore())
                .ForMember(d => d.StageTemplateName, o => o.Ignore())
                .ForMember(d => d.StageStepCount, o => o.Ignore())
                .ForMember(d => d.CoFinancingRatePercent, o => o.Ignore())
                .ForMember(d => d.CompletionPercent, o => o.Ignore())
                .ForMember(d => d.MissingRequiredFields, o => o.Ignore())
                .ForMember(d => d.DraftCallCount, o => o.Ignore())
                .ForMember(d => d.CanPublish, o => o.Ignore());
            CreateMap<UpdateGrantParameterDto, Grant>()
                .ForMember(d => d.CriteriaTags, o => o.Ignore())
                .ForMember(d => d.EligibleCostItems, o => o.Ignore())
                .ForMember(d => d.DocumentRequirements, o => o.Ignore())
                .ForMember(d => d.Calls, o => o.Ignore());
            CreateMap<GrantEligibleCostItem, GrantEligibleCostItemDto>();

            CreateMap<GrantIssuer, GrantIssuerDto>();
            // Adresler, programlar ve izin GrantIssuerAppService'te doldurulur.
            CreateMap<GrantIssuer, GrantIssuerDetailDto>()
                .ForMember(d => d.CanEdit, o => o.Ignore())
                .ForMember(d => d.Systems, o => o.Ignore())
                .ForMember(d => d.Programs, o => o.Ignore());
            CreateMap<GrantSystem, GrantSystemDto>()
                .ForMember(d => d.IsProgramSpecific, o => o.MapFrom(s => s is GrantProgramSystem));
            CreateMap<GrantIssuerSystem, GrantSystemDto>().IncludeBase<GrantSystem, GrantSystemDto>();
            CreateMap<GrantProgramSystem, GrantSystemDto>().IncludeBase<GrantSystem, GrantSystemDto>();
            CreateMap<GrantProgramFile, GrantProgramFileDto>();
            CreateMap<GrantHistoryImport, GrantHistoryImportDto>();

            // Sözleşme ve proje planı taslağı
            CreateMap<GrantContract, GrantContractDto>()
                .ForMember(d => d.Plan, o => o.MapFrom(s => s.GetPlan()))
                .ForMember(d => d.Files, o => o.MapFrom(s => s.Files.OrderBy(f => f.CreationTime)))
                .ForMember(d => d.ProjectId, o => o.Ignore())
                .ForMember(d => d.SuggestedProjectName, o => o.Ignore())
                .ForMember(d => d.ApprovedAmount, o => o.Ignore())
                .ForMember(d => d.ApprovedCurrency, o => o.Ignore())
                .ForMember(d => d.CanWrite, o => o.Ignore())
                .ForMember(d => d.AiUnavailableReason, o => o.Ignore());
            CreateMap<GrantContractFile, GrantContractFileDto>()
                .ForMember(d => d.Proposal, o => o.MapFrom(s => s.GetProposal()))
                .ForMember(d => d.CanRequestRead, o => o.Ignore());
            CreateMap<GrantContractProposal, GrantContractProposalDto>();
            CreateMap<GrantContractProposalTerms, GrantContractProposalTermsDto>();
            CreateMap<GrantContractPlan, GrantContractPlanDto>().ReverseMap();
            CreateMap<GrantContractPlanBudgetLine, GrantContractPlanBudgetLineDto>().ReverseMap();
            CreateMap<GrantContractPlanWorkStep, GrantContractPlanWorkStepDto>().ReverseMap();
            CreateMap<GrantContractPlanTask, GrantContractPlanTaskDto>().ReverseMap();
            CreateMap<GrantContractPlanSource, GrantContractPlanSourceDto>().ReverseMap();

            // Hibe Çağrısı (GrantCall) — GrantName MapToGetOutputDtoAsync'te doldurulur.
            // (Girdi→entity dönüşümü AppService'te MapToEntityAsync ile yapılır, AutoMapper değil.)
            CreateMap<GrantCall, GrantCallDto>()
                .ForMember(d => d.GrantName, o => o.Ignore())
                .ForMember(d => d.ClosingSummary, o => o.Ignore());

            // Hibe Başvurusu (B1) — Period/GrantName/Currency AppService'te (filtre-kapalı) doldurulur.
            // TenantName/Tranches/Milestones (Faz C) da AppService'te elle doldurulur.
            CreateMap<GrantApplication, GrantApplicationDto>()
                .ForMember(d => d.Period, o => o.Ignore())
                .ForMember(d => d.GrantName, o => o.Ignore())
                .ForMember(d => d.Currency, o => o.Ignore())
                .ForMember(d => d.TenantName, o => o.Ignore())
                .ForMember(d => d.Tranches, o => o.Ignore())
                .ForMember(d => d.Milestones, o => o.Ignore());

            // Tahsilat dilimi / milestone (Faz C) — salt okuma map'leri.
            CreateMap<GrantDisbursementTranche, GrantDisbursementTrancheDto>();
            CreateMap<GrantMilestone, GrantMilestoneDto>();

            // (BUG-001) Eski ProjectTask eşlemeleri kaldırıldı — Artık yalnızca Tasks.TaskItem kullanılıyor.


            // Görev, yorum, ek ve kontrol listesi eşlemeleri Mapperly'de: Tasks/TaskMappers.cs

            // --- WIKI / DOKÜMAN (DOCUMENTS) MODÜLÜ ---
            CreateMap<Apya.Platform.Documents.Document, Apya.Platform.Documents.DocumentDto>();
            CreateMap<Apya.Platform.Documents.CreateUpdateDocumentDto, Apya.Platform.Documents.Document>();
            CreateMap<Apya.Platform.Documents.DocumentAttachment, Apya.Platform.Documents.DocumentAttachmentDto>();

            // Belge (DocumentFile) — ad/proje/tip gibi ilişkili adlar AppService'te toplu doldurulur,
            // AutoMapper yalnız düz alanları taşır (N+1 sorgu üretmemek için Ignore).
            CreateMap<Apya.Platform.Documents.DocumentFile, Apya.Platform.Documents.DocumentFileDto>()
                .ForMember(d => d.FolderName, o => o.Ignore())
                .ForMember(d => d.DocumentTypeName, o => o.Ignore())
                .ForMember(d => d.DocumentTypeCode, o => o.Ignore())
                .ForMember(d => d.DocumentTypeIcon, o => o.Ignore())
                .ForMember(d => d.ProjectName, o => o.Ignore())
                .ForMember(d => d.WorkStepName, o => o.Ignore())
                .ForMember(d => d.WorkStepOrder, o => o.Ignore())
                .ForMember(d => d.FileName, o => o.Ignore())
                .ForMember(d => d.ContentType, o => o.Ignore())
                .ForMember(d => d.FileSize, o => o.Ignore())
                .ForMember(d => d.DownloadUrl, o => o.Ignore())
                .ForMember(d => d.UploaderName, o => o.Ignore())
                .ForMember(d => d.Tags, o => o.Ignore());
            CreateMap<Apya.Platform.Documents.DocumentFile, Apya.Platform.Documents.DocumentFileDetailDto>()
                .IncludeBase<Apya.Platform.Documents.DocumentFile, Apya.Platform.Documents.DocumentFileDto>()
                .ForMember(d => d.Fields, o => o.Ignore())
                .ForMember(d => d.Versions, o => o.Ignore());
            CreateMap<Apya.Platform.Documents.DocumentType, Apya.Platform.Documents.DocumentTypeDto>()
                .ForMember(d => d.Fields, o => o.Ignore());
            CreateMap<Apya.Platform.Documents.DocumentTypeField, Apya.Platform.Documents.DocumentTypeFieldDto>();

            // --- PROJE İŞ ADIMI (WORK STEP) ---
            CreateMap<ProjectWorkStep, ProjectWorkStepDto>()
                .ForMember(d => d.ProjectName, o => o.Ignore())
                .ForMember(d => d.DocumentCount, o => o.Ignore());

            // --- PROJE GÖSTERGESİ (PRJ-08) --- hesaplanan alanlar serviste doldurulur.
            CreateMap<ProjectIndicator, ProjectIndicatorDto>()
                .ForMember(d => d.WorkStepName, o => o.Ignore())
                .ForMember(d => d.CurrentValue, o => o.Ignore())
                .ForMember(d => d.LastEntryDate, o => o.Ignore())
                .ForMember(d => d.EntryCount, o => o.Ignore())
                .ForMember(d => d.ProgressPercent, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore());
            CreateMap<ProjectIndicatorEntry, ProjectIndicatorEntryDto>()
                .ForMember(d => d.DocumentName, o => o.Ignore());

            // Cari, kasa, kur, kasa hareketi, gider ve gelir eşlemeleri Mapperly'de:
            // her alanın kendi klasöründeki *Mappers.cs (MapperlyFirstAutoObjectMappingProvider'a bakın).

            // --- TENANT PROFILE MODÜLÜ ---
            CreateMap<Apya.Platform.Tenants.TenantProfile, Apya.Platform.Tenants.TenantProfileDto>();
            // Hesap özeti alanları (paket, sözleşme, kullanıcı sayısı) servis tarafında doldurulur.
            CreateMap<Apya.Platform.Tenants.TenantProfile, Apya.Platform.Tenants.MyCompanyProfileDto>();

            // --- GERİ BİLDİRİM (FEEDBACK) MODÜLÜ ---
            // HasScreenshot/CommentCount/TenantName/UserStatus AppService'te elle doldurulur (ham entity'de yok).
            CreateMap<Apya.Platform.Feedbacks.Feedback, Apya.Platform.Feedbacks.Dtos.FeedbackDto>()
                .ForMember(d => d.TenantName, o => o.Ignore())
                .ForMember(d => d.HasScreenshot, o => o.Ignore())
                .ForMember(d => d.CommentCount, o => o.Ignore())
                .ForMember(d => d.UserStatus, o => o.Ignore());
            CreateMap<Apya.Platform.Feedbacks.Feedback, Apya.Platform.Feedbacks.Dtos.FeedbackDetailDto>()
                .IncludeBase<Apya.Platform.Feedbacks.Feedback, Apya.Platform.Feedbacks.Dtos.FeedbackDto>()
                .ForMember(d => d.Comments, o => o.Ignore());
            CreateMap<Apya.Platform.Feedbacks.FeedbackComment, Apya.Platform.Feedbacks.Dtos.FeedbackCommentDto>();
            CreateMap<Apya.Platform.Feedbacks.FeedbackAttachment, Apya.Platform.Feedbacks.Dtos.FeedbackAttachmentDto>();
            CreateMap<Apya.Platform.Feedbacks.FeedbackActivity, Apya.Platform.Feedbacks.Dtos.FeedbackActivityDto>();

            // --- KAYIT TALEBİ (REGISTRATION REQUESTS) MODÜLÜ ---
            // EffectivePlan entity'de hesaplanır (ApprovedPlan ?? RequestedPlan); DTO'da
            // düz alan olarak taşınır ki panel ve sözleşme aynı değeri okusun.
            CreateMap<Apya.Platform.RegistrationRequests.RegistrationRequest, Apya.Platform.RegistrationRequests.Dtos.RegistrationRequestDto>()
                .ForMember(d => d.TaxNumberInUse, o => o.Ignore())
                .ForMember(d => d.EmailInUse, o => o.Ignore());
        }
    }
}