using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;
using Apya.Platform.Grants.Dtos;
using Apya.Platform.Permissions;
using Apya.Platform.Tenants;

namespace Apya.Platform.Grants;

/// <summary>
/// 2a · Başvuru sihirbazı — canlı birlikte düzenleme.
///
/// <para>İKİ TARAF TEK SERVİS: kiracı kullanıcısı <see cref="GrantPartyRole.Firma"/>,
/// host kullanıcısı <see cref="GrantPartyRole.Danisman"/> olarak görülür. Rol
/// <see cref="ICurrentTenant"/>'tan türetilir; istemciden GELMEZ — gelseydi kiracı
/// kendini danışman ilan edip devralma kurallarını atlardı.</para>
///
/// <para>KİLİT DB'DE: bellekte tutulsaydı uygulama yeniden başladığında ya da ikinci
/// sunucuda kilitler kaybolur, iki taraf aynı alanı yazardı. 2 dakika dokunulmayan
/// kilit ilk isteyene açılır (<see cref="GrantApplicationFieldLock.IdleMinutes"/>).</para>
///
/// <para>Katalog (Grant/GrantCall) host'ta TenantId=null durur; okurken IMultiTenant
/// filtresi kapatılır ve 🔴 TenantId koşulu ELLE konur.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantApplicationWizardAppService : PlatformAppService, IGrantApplicationWizardAppService
{
    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantApplicationBudgetLine, Guid> _budgetRepo;
    private readonly IRepository<GrantApplicationFieldLock, Guid> _lockRepo;
    private readonly IRepository<GrantApplicationMessage, Guid> _messageRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly IRepository<GrantEligibleCostItem, Guid> _costItemRepo;
    private readonly IRepository<FirmProfile, Guid> _profileRepo;
    private readonly IRepository<FirmProfileTag, Guid> _profileTagRepo;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly IRepository<GrantApplicationDocument, Guid> _docRepo;
    private readonly GrantNotificationDispatcher _notifyDispatcher;
    private readonly GrantActivityRecorder _activityRecorder;
    private readonly TenantDisplayNameResolver _displayNames;
    private readonly GrantApplicationStepAligner _stepAligner;

    public GrantApplicationWizardAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantApplicationBudgetLine, Guid> budgetRepo,
        IRepository<GrantApplicationFieldLock, Guid> lockRepo,
        IRepository<GrantApplicationMessage, Guid> messageRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        IRepository<GrantEligibleCostItem, Guid> costItemRepo,
        IRepository<FirmProfile, Guid> profileRepo,
        IRepository<FirmProfileTag, Guid> profileTagRepo,
        IDataFilter<IMultiTenant> mtFilter,
        IRepository<GrantApplicationDocument, Guid> docRepo,
        GrantNotificationDispatcher notifyDispatcher,
        GrantActivityRecorder activityRecorder,
        TenantDisplayNameResolver displayNames,
        GrantApplicationStepAligner stepAligner)
    {
        _appRepo = appRepo;
        _budgetRepo = budgetRepo;
        _lockRepo = lockRepo;
        _messageRepo = messageRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _costItemRepo = costItemRepo;
        _profileRepo = profileRepo;
        _profileTagRepo = profileTagRepo;
        _mtFilter = mtFilter;
        _docRepo = docRepo;
        _notifyDispatcher = notifyDispatcher;
        _activityRecorder = activityRecorder;
        _displayNames = displayNames;
        _stepAligner = stepAligner;
    }

    /// <summary>Alan anahtarları — istemci ile sunucu aynı sözlüğü konuşur.</summary>
    public static string BudgetFieldKey(GrantCostItemKind kind) => "budget:" + kind;
    public const string FieldSummaryTitle = "summary:Title";
    public const string FieldSummaryBody = "summary:Body";
    public const string FieldSummaryDuration = "summary:Duration";

    private GrantPartyRole ViewerRole =>
        CurrentTenant.Id == null ? GrantPartyRole.Danisman : GrantPartyRole.Firma;

    private Guid ViewerUserId => CurrentUser.GetId();

    private string ViewerName =>
        CurrentUser.Name.IsNullOrWhiteSpace()
            ? (CurrentUser.UserName ?? "?")
            : $"{CurrentUser.Name} {CurrentUser.SurName}".Trim();

    public async Task<GrantApplicationWizardDto> GetAsync(Guid applicationId)
    {
        var application = await GetApplicationAsync(applicationId);
        return await BuildAsync(application);
    }

    // ------------------------------------------------------------------ yazma

    public async Task<GrantApplicationWizardDto> SaveBudgetLineAsync(SaveWizardBudgetLineInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(input.ApplicationId);
        var fieldKey = BudgetFieldKey(input.Kind);
        await EnsureNotLockedByOtherAsync(application.Id, fieldKey);

        var (_, costItems) = await GetCatalogAsync(application);
        if (costItems.All(c => c.Kind != input.Kind))
        {
            // Program bu kalemi desteklemiyor — ekranda satır girilemez durumda, ama
            // uç doğrudan çağrılabildiği için sunucu da reddeder.
            throw new BusinessException(PlatformDomainErrorCodes.GrantBudgetCostItemNotEligible);
        }

        var line = await InHostScopeAsync(() => _budgetRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == application.Id && l.Kind == input.Kind));

        if (line == null)
        {
            line = new GrantApplicationBudgetLine(
                GuidGenerator.Create(), application.TenantId, application.Id, input.Kind);
            line.SetAmount(input.Amount);
            line.SetJustification(input.Justification);
            await _budgetRepo.InsertAsync(line, autoSave: true);
        }
        else
        {
            line.SetAmount(input.Amount);
            line.SetJustification(input.Justification);
            await _budgetRepo.UpdateAsync(line, autoSave: true);
        }

        await TouchLockAsync(application.Id, fieldKey);
        return await BuildAsync(application);
    }

    public async Task<GrantApplicationWizardDto> SaveSummaryAsync(SaveWizardSummaryInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(input.ApplicationId);
        // Üç alan ayrı kilitlenir ama tek istekle yazılır. Yalnız başlığın kilidine bakılıyordu:
        // başlığı yazan kişi, o sırada başkasının kilidi altındaki özet metnini ya da süreyi eski
        // değerle ezebiliyordu. Bir alan ancak DEĞİŞİYORSA kilidi denetlenir — dokunulmayan alan
        // başkasında kilitli diye kendi alanınızı kaydetmeniz engellenmez.
        if (!SameText(input.ProjectTitle, application.ProjectTitle))
        {
            await EnsureNotLockedByOtherAsync(application.Id, FieldSummaryTitle);
        }
        if (!SameText(input.ProjectSummary, application.ProjectSummary))
        {
            await EnsureNotLockedByOtherAsync(application.Id, FieldSummaryBody);
        }
        if (input.ProjectDurationMonths != application.ProjectDurationMonths)
        {
            await EnsureNotLockedByOtherAsync(application.Id, FieldSummaryDuration);
        }

        application.SetProjectSummary(input.ProjectTitle, input.ProjectSummary, input.ProjectDurationMonths);
        await _appRepo.UpdateAsync(application, autoSave: true);

        await TouchLockAsync(application.Id, FieldSummaryTitle);
        await TouchLockAsync(application.Id, FieldSummaryBody);
        await TouchLockAsync(application.Id, FieldSummaryDuration);
        return await BuildAsync(application);
    }

    private IRepository<GrantApplicationTarget, Guid> TargetRepo
        => LazyServiceProvider.LazyGetRequiredService<IRepository<GrantApplicationTarget, Guid>>();

    /// <summary>
    /// Hedefler serbest satırlardır (bütçe gibi sabit kalem değil): alan kilidi kullanılmaz,
    /// ekleme ve silme tek istekte biter. Kiracı satırı başvurunun kiracısıyla yazılır.
    /// </summary>
    public async Task<GrantApplicationWizardDto> AddTargetAsync(SaveWizardTargetInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(input.ApplicationId);

        var target = new GrantApplicationTarget(
            GuidGenerator.Create(), application.TenantId, application.Id,
            input.Name, input.Unit, input.BaselineValue, input.TargetValue, input.TargetDate);
        await TargetRepo.InsertAsync(target, autoSave: true);

        return await BuildAsync(application);
    }

    public async Task<GrantApplicationWizardDto> DeleteTargetAsync(Guid applicationId, Guid targetId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(applicationId);

        // Hedef BU başvurunun olmalı: başka başvurunun satırı kimliğiyle silinemez.
        var target = await InHostScopeAsync(() => TargetRepo.FirstOrDefaultAsync(
                         t => t.Id == targetId && t.GrantApplicationId == application.Id))
                     ?? throw new EntityNotFoundException(typeof(GrantApplicationTarget), targetId);
        await TargetRepo.DeleteAsync(target, autoSave: true);

        return await BuildAsync(application);
    }

    /// <summary>
    /// Bulunulan adım başvurunun ORTAK durumudur (iki taraf aynı adımı görür): değiştirmek yazma
    /// izni ister. Yazma izni olmayan kullanıcı adımlar arasında yalnız kendi ekranında gezer
    /// (Wizard.js), bu uca gelmez.
    /// </summary>
    public async Task<GrantApplicationWizardDto> SetStepAsync(Guid applicationId, int step)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(applicationId);
        application.SetStep(step);
        await _appRepo.UpdateAsync(application, autoSave: true);
        return await BuildAsync(application);
    }

    public async Task<GrantApplicationWizardDto> HandOverAsync(Guid applicationId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(applicationId);

        // Sıra karşı tarafa geçer. Devreden kişinin kilitleri bırakılır ki karşı taraf
        // devralma isteği göndermek zorunda kalmasın.
        var target = ViewerRole == GrantPartyRole.Firma ? GrantPartyRole.Danisman : GrantPartyRole.Firma;
        application.HandOverTo(target);
        await _appRepo.UpdateAsync(application, autoSave: true);

        // 🔴 LIF-05: `GrantActivityKind.HandedOver` enum'da tanımlıydı, ekranda etiketi
        // vardı ama kod tabanında HİÇBİR yerde yazılmıyordu — süreç akışı devretmeyi
        // hiç göstermiyordu. Hedef taraf bağlama yazılır: "kime devretti" akıştaki tek
        // ayırt edici bilgidir.
        await _activityRecorder.RecordAsync(
            application.TenantId, application.Id, GrantActivityKind.HandedOver,
            L[$"Grants:Party:{target}"].Value, ViewerRole);

        // H-03 · Devralan taraf haberdar olur; eskiden sıra sessizce el değiştiriyordu.
        await NotifyCounterpartyAsync(application, target, GrantNotificationTrigger.HandedOver,
            new Dictionary<string, string?>
            {
                ["{devreden}"] = ViewerName,
                ["{çağrı_adı}"] = await GetGrantNameAsync(application)
            });

        var mine = await InHostScopeAsync(() => _lockRepo.GetListAsync(
            l => l.GrantApplicationId == application.Id && l.OwnerUserId == ViewerUserId));
        if (mine.Count > 0)
        {
            await _lockRepo.DeleteManyAsync(mine, autoSave: true);
        }

        return await BuildAsync(application);
    }

    public async Task<GrantApplicationWizardDto> SubmitAsync(Guid applicationId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(applicationId);

        // 🔴 LIF-05: Kapanmış çağrıya gönderim kapısı. Kapanış zinciri (18b) firmaya
        // "çağrı kapandı, başvurunuz gönderilmeden kaldı" bildirimini ZATEN gönderiyor;
        // sonrasında gönderime izin vermek o bildirimi yalanlardı.
        //
        // Kapı yalnız ÇAĞRI DURUMUNA bakar — eksik evraka ya da tamamlanma yüzdesine
        // DEĞİL: ekran bunları bilerek uyarı olarak gösterip düğmeyi açık bırakıyor
        // (bkz. Wizard.js paintSubmit), sunucuda bloklamak ürün kararını sessizce
        // değiştirirdi. Eksik evrak sayısı gönderim bildiriminde danışmana taşınıyor.
        await EnsureCallOpenAsync(application);

        await SubmitCoreAsync(application, Clock.Now);
        return await BuildAsync(application);
    }

    /// <summary>
    /// "Kuruma gönderdim" beyanı: kurumun sisteminde OLMUŞ bir başvuruyu kaydeder. Bu yüzden çağrı
    /// sonradan kapansa da kabul edilir; yeter ki başvuru tarihi son başvuru tarihini geçmesin.
    /// Eksik evrak engel değildir, ekranda uyarılır (K26).
    /// </summary>
    public async Task DeclareSubmissionAsync(DeclareGrantSubmissionInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(input.ApplicationId);

        var now = Clock.Now;
        var appliedOn = input.AppliedOn!.Value.Date;
        if (appliedOn > now.Date)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantSubmissionDateInFuture);
        }

        var (call, _) = await GetCatalogAsync(application);
        if (appliedOn > call.Deadline?.Date)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantSubmissionAfterDeadline)
                .WithData("Deadline", call.Deadline!.Value.ToString("dd.MM.yyyy"));
        }

        await SubmitCoreAsync(application, appliedOn == now.Date ? now : appliedOn);
    }

    private async Task SubmitCoreAsync(GrantApplication application, DateTime submittedAt)
    {
        application.Submit(submittedAt);
        await _stepAligner.AlignToStageAsync(application);
        await _appRepo.UpdateAsync(application, autoSave: true);

        // Gönderilen başvuruda kilit tutmanın anlamı yok.
        var locks = await InHostScopeAsync(() => _lockRepo.GetListAsync(l => l.GrantApplicationId == application.Id));
        if (locks.Count > 0)
        {
            await _lockRepo.DeleteManyAsync(locks, autoSave: true);
        }

        await AnnounceSubmissionAsync(application);
    }

    public async Task<GrantWizardSubmitReviewDto> GetSubmitReviewAsync(Guid applicationId)
    {
        var application = await GetApplicationAsync(applicationId);
        var dto = await BuildAsync(application);
        var locks = await InHostScopeAsync(() => _lockRepo.GetListAsync(l => l.GrantApplicationId == application.Id));

        return new GrantWizardSubmitReviewDto
        {
            CompletionPercent = dto.CompletionPercent,
            MissingFields = BuildPendingFields(application, dto, locks, FillableSteps),
            MissingDocuments = await GetMissingRequiredDocumentNamesAsync(application.Id)
        };
    }

    /// <summary>
    /// 🔴 Gönderim huninin en kritik anıydı ve HİÇBİR iz bırakmıyordu: ne akış kaydı,
    /// ne bildirim. Danışman firmanın gönderdiğini ancak listeyi elle açarsa görüyordu
    /// ve <c>GrantActivityKind.Submitted</c> tüm kod tabanında hiç yazılmıyordu
    /// (denetim bulguları NTF-01, LIF-05).
    ///
    /// <para>Akışı KIRMAZ: bildirim şablonu kapalıysa dispatcher sessizce false döner,
    /// başvuru yine gönderilmiş olur. Aktivite kaydı da bildirimden önce yazılır ki
    /// bildirim gitmese bile iz kalsın.</para>
    /// </summary>
    /// <summary>
    /// Başvurunun bağlı olduğu çağrı hâlâ gönderim kabul ediyor mu?
    /// Çağrı okuması host kataloğundan yapılır; kiracı bağlamında çalışırken
    /// filtre kapatılmazsa host satırı görünmez ve kapı sessizce açık kalırdı.
    /// </summary>
    private async Task EnsureCallOpenAsync(GrantApplication application)
    {
        GrantCall? call;
        using (_mtFilter.Disable())
        {
            call = await _callRepo.FirstOrDefaultAsync(c => c.Id == application.GrantCallId);
        }

        // Son başvuru tarihi geçmiş çağrı da kapalı sayılır: otomatik kapanış işçisi çalışana
        // kadar durum "Açık" kalır ve o aralıkta gönderim kabul ediliyordu. İşçi çalıştığında
        // firmaya giden "başvurunuz gönderilmeden kaldı" bildirimi o gönderimi yalanlardı.
        if (call != null && IsClosedForSubmission(call))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantApplicationCallClosed);
        }
    }

    /// <summary>Gönderim kapısı ile ekrana giden <c>IsCallClosed</c> bayrağı aynı koşulu okur.</summary>
    private bool IsClosedForSubmission(GrantCall call)
        => call.Status == GrantCallStatus.Kapandi || call.IsPastDeadline(Clock.Now);

    private async Task AnnounceSubmissionAsync(GrantApplication application)
    {
        var missing = (await GetMissingRequiredDocumentNamesAsync(application.Id)).Count;
        var documentState = missing == 0
            ? L["Grants:Notify:Trigger:ApplicationSubmitted:DocumentsComplete"].Value
            : L["Grants:Notify:Trigger:ApplicationSubmitted:DocumentsMissing", missing].Value;

        await _activityRecorder.RecordAsync(
            application.TenantId, application.Id, GrantActivityKind.Submitted, documentState, ViewerRole);

        // Çağrı ve program HOST kataloğundadır; firma kendi bağlamında gönderir. Süzgeç açıkken
        // satırlar görünmüyor, bildirimdeki çağrı adı boş çıkıyordu (EnsureCallOpenAsync ile aynı okuma).
        GrantCall? call;
        Grant? grant;
        using (_mtFilter.Disable())
        {
            call = await _callRepo.FirstOrDefaultAsync(c => c.Id == application.GrantCallId);
            grant = call == null ? null : await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId);
        }

        await _notifyDispatcher.DispatchToTenantAsync(
            GrantNotificationTrigger.ApplicationSubmitted,
            tenantId: null,
            new Dictionary<string, string?>
            {
                ["{firma_adı}"] = application.TenantId is { } tid
                    ? await _displayNames.GetAsync(tid)
                    : string.Empty,
                ["{çağrı_adı}"] = grant?.Name ?? string.Empty,
                ["{evrak_durumu}"] = documentState
            },
            nameof(GrantApplication), application.Id);
    }

    /// <summary>Zorunlu olup onaylanmamış evrak — sayısı gönderim bildirimine, adları gönderim
    /// öncesi özete (H-04) girer.</summary>
    private async Task<List<string>> GetMissingRequiredDocumentNamesAsync(Guid applicationId)
    {
        var documents = await InHostScopeAsync(() => _docRepo.GetListAsync(d => d.GrantApplicationId == applicationId));
        return documents
            .Where(d => d.Obligation == GrantDocumentObligation.Zorunlu && d.Status != GrantDocumentStatus.Onaylandi)
            .OrderBy(d => d.Order)
            .Select(d => d.Name)
            .ToList();
    }

    // ------------------------------------------------------------------ kilit

    public async Task<GrantFieldLockResultDto> AcquireLockAsync(GrantFieldLockInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetEditableApplicationAsync(input.ApplicationId);
        var now = Clock.Now;

        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == application.Id && l.FieldKey == input.FieldKey));

        if (existing != null)
        {
            if (existing.OwnerUserId == ViewerUserId)
            {
                existing.Touch(now);
                await _lockRepo.UpdateAsync(existing, autoSave: true);
                return new GrantFieldLockResultDto { Acquired = true, Lock = ToDto(existing) };
            }

            if (!existing.IsStale(now))
            {
                // Karşı taraf hâlâ yazıyor: alan alınmaz, kimde olduğu döner.
                return new GrantFieldLockResultDto { Acquired = false, Lock = ToDto(existing) };
            }

            // Boşta kalmış kilit ilk isteyene geçer.
            existing.TransferTo(ViewerUserId, ViewerName, now);
            await _lockRepo.UpdateAsync(existing, autoSave: true);
            return new GrantFieldLockResultDto { Acquired = true, Lock = ToDto(existing) };
        }

        var created = new GrantApplicationFieldLock(
            GuidGenerator.Create(), application.TenantId, application.Id,
            input.FieldKey, ViewerUserId, ViewerName, now);
        await _lockRepo.InsertAsync(created, autoSave: true);
        return new GrantFieldLockResultDto { Acquired = true, Lock = ToDto(created) };
    }

    public async Task ReleaseLockAsync(GrantFieldLockInput input)
    {
        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == input.ApplicationId
                 && l.FieldKey == input.FieldKey
                 && l.OwnerUserId == ViewerUserId));
        if (existing != null)
        {
            await _lockRepo.DeleteAsync(existing, autoSave: true);
        }
    }

    public async Task HeartbeatAsync(GrantFieldLockInput input)
    {
        await TouchLockAsync(input.ApplicationId, input.FieldKey);
    }

    public async Task RequestTakeoverAsync(GrantFieldLockInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == input.ApplicationId && l.FieldKey == input.FieldKey));
        if (existing == null || existing.OwnerUserId == ViewerUserId)
        {
            return;
        }

        existing.RequestTakeover(ViewerUserId, ViewerName);
        await _lockRepo.UpdateAsync(existing, autoSave: true);
    }

    public async Task<GrantFieldLockResultDto> ApproveTakeoverAsync(GrantFieldLockInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == input.ApplicationId && l.FieldKey == input.FieldKey));

        if (existing == null || existing.OwnerUserId != ViewerUserId
            || existing.TakeoverRequestedByUserId == null)
        {
            // Onaylayacak bir istek yok; çağrı sessizce sonuçsuz kalır.
            return new GrantFieldLockResultDto { Acquired = false, Lock = existing == null ? null : ToDto(existing) };
        }

        existing.TransferTo(
            existing.TakeoverRequestedByUserId.Value,
            existing.TakeoverRequestedByName ?? "?",
            Clock.Now);
        await _lockRepo.UpdateAsync(existing, autoSave: true);
        return new GrantFieldLockResultDto { Acquired = true, Lock = ToDto(existing) };
    }

    // ------------------------------------------------------------------ mesaj

    public async Task<GrantApplicationMessageDto> SendMessageAsync(SendWizardMessageInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(input.ApplicationId);

        var message = new GrantApplicationMessage(
            GuidGenerator.Create(), application.TenantId, application.Id,
            ViewerUserId, ViewerName, ViewerRole, input.Body.Trim());
        await _messageRepo.InsertAsync(message, autoSave: true);

        // H-03 · Mesaj karşı tarafa ulaşır (zil + e-posta). Eskiden yalnız sihirbazı açık tutan görüyordu.
        await NotifyCounterpartyAsync(application,
            ViewerRole == GrantPartyRole.Firma ? GrantPartyRole.Danisman : GrantPartyRole.Firma,
            GrantNotificationTrigger.MessageReceived,
            new Dictionary<string, string?>
            {
                ["{gönderen}"] = ViewerName,
                ["{çağrı_adı}"] = await GetGrantNameAsync(application),
                ["{mesaj}"] = message.Body.Length > 200 ? message.Body[..200] + "…" : message.Body
            });

        return new GrantApplicationMessageDto
        {
            Id = message.Id,
            SenderUserId = message.SenderUserId,
            SenderName = message.SenderName,
            SenderRole = message.SenderRole,
            Body = message.Body,
            CreationTime = message.CreationTime
        };
    }

    // ------------------------------------------------------------------ yardımcılar

    /// <summary>
    /// H-03 · Başvurudaki karşı tarafa bildirim. Danışman tarafı: başvuruya atanan danışman, atama
    /// yoksa host ekibi. Firma tarafı: kiracının etkin kullanıcıları. Host'un kendi (kiracısız)
    /// başvurusunda karşı taraf yoktur.
    /// </summary>
    private async Task NotifyCounterpartyAsync(
        GrantApplication application, GrantPartyRole recipientSide,
        GrantNotificationTrigger trigger, IReadOnlyDictionary<string, string?> values)
        => await _notifyDispatcher.DispatchToPartyAsync(application, recipientSide, trigger, values);

    /// <summary>Programın adı — çağrı ve program host kataloğundadır (EnsureCallOpenAsync ile aynı okuma).</summary>
    private async Task<string> GetGrantNameAsync(GrantApplication application)
    {
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(c => c.Id == application.GrantCallId);
            var grant = call == null ? null : await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId);
            return grant?.Name ?? string.Empty;
        }
    }

    /// <summary>
    /// Host (danışman) kiracının başvurusunda çalışır. Başvurunun kendisi süzgeç kapatılarak
    /// okunuyordu ama alt satırları (alan kilitleri, bütçe satırları, mesajlar) kiracıya aittir ve
    /// süzgeç açıkken host'a HİÇ görünmüyordu: danışman firmanın kilidini görmeden üstüne yazıyor,
    /// bütçeyi boş görüyor, var olan satırı bulamayıp ikincisini eklemeye çalışıyordu. Alt
    /// sorguların hepsi başvuru kimliğiyle sınırlıdır; kapsam yalnız host bağlamında ve yalnız o
    /// okuma süresince açılır (bildirim dağıtıcısı gibi süzgece güvenen çağrılar dışarıda kalır).
    /// </summary>
    private async Task<T> InHostScopeAsync<T>(Func<Task<T>> read)
    {
        using (CurrentTenant.Id == null ? _mtFilter.Disable() : null)
        {
            return await read();
        }
    }

    private async Task<GrantApplication> GetApplicationAsync(Guid id)
    {
        // Host (danışman) kiracının başvurusuna bakar: filtre kapatılır. Kiracı
        // bağlamında filtre zaten kendi satırlarını sınırlar.
        if (CurrentTenant.Id == null)
        {
            using (_mtFilter.Disable())
            {
                return await _appRepo.FirstOrDefaultAsync(a => a.Id == id)
                       ?? throw new EntityNotFoundException(typeof(GrantApplication), id);
            }
        }

        return await _appRepo.FirstOrDefaultAsync(a => a.Id == id)
               ?? throw new EntityNotFoundException(typeof(GrantApplication), id);
    }

    internal static GrantApplicationTargetDto ToTargetDto(GrantApplicationTarget t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        Unit = t.Unit,
        BaselineValue = t.BaselineValue,
        TargetValue = t.TargetValue,
        TargetDate = t.TargetDate
    };

    private async Task<GrantApplication> GetEditableApplicationAsync(Guid id)
    {
        var application = await GetApplicationAsync(id);
        if (application.SubmittedAt.HasValue)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantApplicationLocked);
        }
        return application;
    }

    private async Task<(GrantCall Call, List<GrantEligibleCostItem> CostItems)> GetCatalogAsync(
        GrantApplication application)
    {
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(
                           c => c.Id == application.GrantCallId && c.TenantId == null)
                       ?? throw new EntityNotFoundException(typeof(GrantCall), application.GrantCallId);
            var items = await _costItemRepo.GetListAsync(c => c.GrantId == call.GrantId && c.TenantId == null);
            return (call, items);
        }
    }

    private static bool SameText(string? a, string? b) => (a ?? string.Empty).Trim() == (b ?? string.Empty).Trim();

    private async Task EnsureNotLockedByOtherAsync(Guid applicationId, string fieldKey)
    {
        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == applicationId && l.FieldKey == fieldKey));

        if (existing != null && existing.OwnerUserId != ViewerUserId && !existing.IsStale(Clock.Now))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantFieldLockedByOther)
                .WithData("Owner", existing.OwnerName);
        }
    }

    private async Task TouchLockAsync(Guid applicationId, string fieldKey)
    {
        var existing = await InHostScopeAsync(() => _lockRepo.FirstOrDefaultAsync(
            l => l.GrantApplicationId == applicationId
                 && l.FieldKey == fieldKey
                 && l.OwnerUserId == ViewerUserId));
        if (existing != null)
        {
            existing.Touch(Clock.Now);
            await _lockRepo.UpdateAsync(existing, autoSave: true);
        }
    }

    private static GrantFieldLockDto ToDto(GrantApplicationFieldLock l) => new()
    {
        FieldKey = l.FieldKey,
        OwnerUserId = l.OwnerUserId,
        OwnerName = l.OwnerName,
        // Kilit sahibinin rolü: kiracı satırında TenantId dolu olur, host kullanıcısı
        // kiracı bağlamında da yazabildiği için rol kilidin kendi kaydından türetilemez;
        // bu yüzden sahibin adı ekranda esas gösterimdir. Rol yalnız renk seçer.
        OwnerRole = GrantPartyRole.Ortak,
        LastActivityAt = l.LastActivityAt,
        TakeoverRequestedByUserId = l.TakeoverRequestedByUserId,
        TakeoverRequestedByName = l.TakeoverRequestedByName
    };

    private async Task<GrantApplicationWizardDto> BuildAsync(GrantApplication application)
    {
        var (call, costItems) = await GetCatalogAsync(application);

        Grant grant;
        using (_mtFilter.Disable())
        {
            grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                    ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);
        }

        var lines = await InHostScopeAsync(() => _budgetRepo.GetListAsync(l => l.GrantApplicationId == application.Id));
        var locks = await InHostScopeAsync(() => _lockRepo.GetListAsync(l => l.GrantApplicationId == application.Id));
        var messages = await InHostScopeAsync(() => _messageRepo.GetListAsync(m => m.GrantApplicationId == application.Id));

        var byKind = lines.ToDictionary(l => l.Kind);
        var calcInput = costItems.Select(c => new GrantBudgetCalculator.LineInput(
            c.Kind,
            byKind.TryGetValue(c.Kind, out var l) ? l.Amount : 0m,
            c.LimitPercent));
        var budget = GrantBudgetCalculator.Calculate(calcInput, grant.SupportRatePercent, grant.TryMaxAmount);

        var dto = new GrantApplicationWizardDto
        {
            Id = application.Id,
            GrantCallId = call.Id,
            GrantId = grant.Id,
            GrantName = grant.Name,
            Issuer = grant.Issuer,
            Period = call.Period,
            Deadline = call.Deadline,
            DaysRemaining = call.Deadline.HasValue
                ? (int)(call.Deadline.Value.Date - Clock.Now.Date).TotalDays
                : null,
            IsCallClosed = IsClosedForSubmission(call),
            // Tavan notu TL bütçeye göre okunur; döviz tavanda gösterilmez.
            MaxAmount = grant.TryMaxAmount,
            SupportRatePercent = grant.SupportRatePercent,
            CurrentStep = application.CurrentStep,
            StepCount = GrantApplication.StepCount,
            PendingParty = application.PendingParty,
            SubmittedAt = application.SubmittedAt,
            IsReadOnly = application.SubmittedAt.HasValue,
            CanWrite = await GrantWritePermission.IsGrantedAsync(AuthorizationService, CurrentTenant),
            ViewerRole = ViewerRole,
            ViewerUserId = ViewerUserId,
            ProjectTitle = application.ProjectTitle,
            ProjectSummary = application.ProjectSummary,
            ProjectDurationMonths = application.ProjectDurationMonths,
            TotalProject = budget.TotalProject,
            TotalSupport = budget.TotalSupport,
            OwnContribution = budget.OwnContribution,
            CapApplied = budget.CapApplied,
            SupportShareOfCapPercent = budget.SupportShareOfCapPercent
        };

        // Bütçe satırları: programın AÇIK kalemleri + tasarım gereği kapalı kalemler de
        // "desteklenmiyor" satırı olarak görünür (2a).
        foreach (var result in budget.Lines)
        {
            byKind.TryGetValue(result.Kind, out var line);
            dto.BudgetLines.Add(new GrantWizardBudgetLineDto
            {
                Kind = result.Kind,
                Amount = result.Amount,
                Justification = line?.Justification,
                LimitPercent = result.LimitPercent,
                SupportAmount = result.SupportAmount,
                LimitApplied = result.LimitApplied,
                IsEligible = true
            });
        }

        foreach (var kind in Enum.GetValues<GrantCostItemKind>())
        {
            if (costItems.All(c => c.Kind != kind))
            {
                dto.BudgetLines.Add(new GrantWizardBudgetLineDto { Kind = kind, IsEligible = false });
            }
        }

        dto.Targets = (await InHostScopeAsync(() => TargetRepo.GetListAsync(t => t.GrantApplicationId == application.Id)))
            .OrderBy(t => t.CreationTime)
            .Select(ToTargetDto)
            .ToList();

        dto.Locks = locks.Select(ToDto).ToList();
        dto.Messages = messages
            .OrderBy(m => m.CreationTime)
            .Select(m => new GrantApplicationMessageDto
            {
                Id = m.Id,
                SenderUserId = m.SenderUserId,
                SenderName = m.SenderName,
                SenderRole = m.SenderRole,
                Body = m.Body,
                CreationTime = m.CreationTime
            })
            .ToList();

        // Gönder adımında "kalanlar" BÜTÜN doldurulabilir adımlardır: eskiden bulunulan adıma
        // bakıldığı için 4. adımda liste boş, "N alan hâlâ boş" uyarısı hep "0" diyordu.
        dto.PendingFields = BuildPendingFields(application, dto, locks,
            application.CurrentStep == GrantApplication.StepCount ? FillableSteps : new[] { application.CurrentStep });
        dto.IncompleteSteps = FillableSteps
            .Where(step => BuildPendingFields(application, dto, locks, new[] { step }).Count > 0)
            .ToList();
        dto.CompletionPercent = CalculateCompletion(application, dto);
        dto.Firm = await BuildFirmSummaryAsync(application);

        return dto;
    }

    /// <summary>Alan girilen adımlar: 2 (proje özeti) ve 3 (bütçe).</summary>
    private static readonly int[] FillableSteps = { 2, 3 };

    /// <summary>Sağ panel · "Bu Adımda Kalanlar" — verilen adımların eksikleri.</summary>
    private static List<GrantWizardPendingFieldDto> BuildPendingFields(
        GrantApplication application,
        GrantApplicationWizardDto dto,
        List<GrantApplicationFieldLock> locks,
        int[] steps)
    {
        var pending = new List<GrantWizardPendingFieldDto>();

        void Add(string key, string label)
        {
            var held = locks.FirstOrDefault(l => l.FieldKey == key);
            pending.Add(new GrantWizardPendingFieldDto
            {
                FieldKey = key,
                Label = label,
                LockedByRole = held == null ? null : GrantPartyRole.Ortak
            });
        }

        foreach (var step in steps)
        switch (step)
        {
            case 2:
                if (application.ProjectTitle.IsNullOrWhiteSpace()) { Add(FieldSummaryTitle, "ProjectTitle"); }
                if (application.ProjectSummary.IsNullOrWhiteSpace()) { Add(FieldSummaryBody, "ProjectSummary"); }
                if (application.ProjectDurationMonths == null) { Add(FieldSummaryDuration, "ProjectDuration"); }
                break;

            case 3:
                foreach (var line in dto.BudgetLines.Where(b => b.IsEligible))
                {
                    if (line.Amount <= 0)
                    {
                        Add(BudgetFieldKey(line.Kind), line.Kind.ToString());
                    }
                    else if (line.Justification.IsNullOrWhiteSpace())
                    {
                        Add(BudgetFieldKey(line.Kind) + ":note", line.Kind.ToString());
                    }
                }
                break;
        }

        return pending;
    }

    /// <summary>
    /// Tamamlanma: proje özeti 3 alan + açık kalem başına 1 alan üzerinden.
    /// Firma bilgileri adımı sayılmaz — profil ayrı ekranda doldurulur, sihirbazın
    /// ilerlemesini firma profiline bağlamak yanıltıcı olurdu.
    /// </summary>
    private static int CalculateCompletion(GrantApplication application, GrantApplicationWizardDto dto)
    {
        var total = 3 + dto.BudgetLines.Count(b => b.IsEligible);
        if (total == 0) { return 0; }

        var filled = 0;
        if (!application.ProjectTitle.IsNullOrWhiteSpace()) { filled++; }
        if (!application.ProjectSummary.IsNullOrWhiteSpace()) { filled++; }
        if (application.ProjectDurationMonths != null) { filled++; }
        filled += dto.BudgetLines.Count(b => b.IsEligible && b.Amount > 0);

        return (int)Math.Round(filled * 100.0 / total);
    }

    private async Task<GrantWizardFirmSummaryDto?> BuildFirmSummaryAsync(GrantApplication application)
    {
        FirmProfile? profile;
        List<FirmProfileTag> tags;
        using (_mtFilter.Disable())
        {
            profile = await _profileRepo.FirstOrDefaultAsync(p => p.TenantId == application.TenantId);
            if (profile == null) { return null; }
            tags = await _profileTagRepo.GetListAsync(t => t.FirmProfileId == profile.Id);
        }

        // Doluluk 1d ile AYNI dokuz alan üzerinden — iki ekran farklı yüzde gösterirse
        // kullanıcı hangisine güveneceğini bilemez.
        var filled = new[]
        {
            profile.Size.HasValue, profile.FoundedOn.HasValue, profile.StaffCount.HasValue,
            profile.RdStaffCount.HasValue, profile.AnnualRevenue.HasValue, profile.Trl.HasValue,
            profile.HasConsortiumPartner.HasValue,
            tags.Any(t => t.Kind == GrantCriteriaKind.NaceKodu),
            tags.Any(t => t.Kind == GrantCriteriaKind.Sektor)
        };

        return new GrantWizardFirmSummaryDto
        {
            Size = profile.Size,
            StaffCount = profile.StaffCount,
            RdStaffCount = profile.RdStaffCount,
            Trl = profile.Trl,
            HasConsortiumPartner = profile.HasConsortiumPartner,
            CompletionPercent = (int)Math.Round(filled.Count(f => f) * 100.0 / filled.Length)
        };
    }
}
