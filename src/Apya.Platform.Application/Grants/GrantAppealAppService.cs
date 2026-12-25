using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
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
/// 6b · Red &amp; İtiraz.
///
/// <para>İKİ TARAF, TEK SERVİS: kararı iki taraf da girer; firmanın girdiğini danışman sonradan
/// onaylar ya da düzeltir (bkz. <see cref="GrantDecisionReview"/>). Görüşleri yalnız danışman yazar.
/// Rol <see cref="ICurrentTenant"/>'tan türetilir; istemciden gelmez.</para>
///
/// <para>🔴 İstatistik GERÇEK kararlardan hesaplanır ve örneklem küçükse
/// GÖSTERİLMEZ. Üç karardan çıkan "%28 kabul oranı" güven veriyormuş gibi durup
/// yanlış yönlendirir.</para>
/// </summary>
[Authorize(PlatformPermissions.Grants.Default)]
public class GrantAppealAppService : PlatformAppService, IGrantAppealAppService
{
    /// <summary>Bu sayıdan az karar varsa oran gösterilmez.</summary>
    public const int MinimumStatsSample = 5;

    private readonly IRepository<GrantApplication, Guid> _appRepo;
    private readonly IRepository<GrantDecision, Guid> _decisionRepo;
    private readonly IRepository<GrantAppealItem, Guid> _itemRepo;
    private readonly IRepository<GrantCall, Guid> _callRepo;
    private readonly IRepository<Grant, Guid> _grantRepo;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter<IMultiTenant> _mtFilter;
    private readonly GrantNotificationDispatcher _notifyDispatcher;
    private readonly GrantApplicationStepAligner _stepAligner;
    private readonly IRepository<GrantApplicationActivity, Guid> _activityRepo;
    private readonly GrantActivityRecorder _activity;
    private readonly TenantDisplayNameResolver _displayNames;

    public GrantAppealAppService(
        IRepository<GrantApplication, Guid> appRepo,
        IRepository<GrantDecision, Guid> decisionRepo,
        IRepository<GrantAppealItem, Guid> itemRepo,
        IRepository<GrantCall, Guid> callRepo,
        IRepository<Grant, Guid> grantRepo,
        ICurrentTenant currentTenant,
        IDataFilter<IMultiTenant> mtFilter,
        GrantNotificationDispatcher notifyDispatcher,
        GrantApplicationStepAligner stepAligner,
        IRepository<GrantApplicationActivity, Guid> activityRepo,
        GrantActivityRecorder activity,
        TenantDisplayNameResolver displayNames)
    {
        _appRepo = appRepo;
        _decisionRepo = decisionRepo;
        _itemRepo = itemRepo;
        _callRepo = callRepo;
        _grantRepo = grantRepo;
        _currentTenant = currentTenant;
        _mtFilter = mtFilter;
        _notifyDispatcher = notifyDispatcher;
        _stepAligner = stepAligner;
        _activityRepo = activityRepo;
        _activity = activity;
        _displayNames = displayNames;
    }

    private bool IsConsultant => _currentTenant.Id == null;

    private string ActorName =>
        CurrentUser.Name.IsNullOrWhiteSpace()
            ? (CurrentUser.UserName ?? "?")
            : $"{CurrentUser.Name} {CurrentUser.SurName}".Trim();

    public async Task<GrantAppealConsoleDto> GetAsync(Guid applicationId)
    {
        var application = await GetApplicationAsync(applicationId);
        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> SaveDecisionAsync(SaveGrantDecisionInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(input.ApplicationId);

        var decision = await FindDecisionAsync(application.Id);
        var review = await GetReviewAsync(application.Id);
        if (!CanEditDecision(application, decision, review))
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionLocked);
        }

        var previousOutcome = decision?.Outcome;
        bool notify, changed;
        if (decision == null)
        {
            // Kararı girilmiş eski kaydın gönderim tarihi boş olabilir; o kayıt düzeltilebilir kalır.
            application.EnsureCanReceiveDecision();
            decision = new GrantDecision(
                GuidGenerator.Create(), application.TenantId, application.Id,
                input.Outcome, input.DecidedOn, input.ReferenceNo, input.AppealDeadline);
            await _decisionRepo.InsertAsync(decision, autoSave: true);
            notify = changed = true;
        }
        else
        {
            // Karar no ya da tarih düzeltmesi firmaya ikinci bir "karar" bildirimi (zorunlu,
            // e-postalı) göndermez; yalnız firmanın hakkını değiştiren alanlar bildirilir.
            notify = decision.Outcome != input.Outcome
                     || decision.AppealDeadline?.Date != input.AppealDeadline?.Date;
            changed = notify || decision.DecidedOn.Date != input.DecidedOn.Date
                             || decision.ReferenceNo != input.ReferenceNo;
            decision.Update(input.Outcome, input.DecidedOn, input.ReferenceNo, input.AppealDeadline);
            await _decisionRepo.UpdateAsync(decision, autoSave: true);
        }

        var amountChanged = await ApplyDecisionAsync(application, decision.Outcome, input.ApprovedAmount);

        // Danışmanın kaydetmesi onay yerine de geçer; firmanın aynı bilgiyi yeniden kaydetmesi iz bırakmaz.
        if (changed || amountChanged || (IsConsultant && !IsConfirmed(decision, review)))
        {
            await RecordDecisionAsync(application, decision.Outcome);
        }

        // Öneri modeli verisi (Faz 6): sonucun kendisi ya da değişimi öğrenilir; no/tarih düzeltmesi değil.
        if (previousOutcome != decision.Outcome)
        {
            await LazyServiceProvider.LazyGetRequiredService<GrantLearningRecorder>().RecordAsync(
                application.TenantId, GrantLearningEventKind.DecisionRecorded, application.GrantCallId,
                decisionOutcome: decision.Outcome);
        }

        if (notify)
        {
            await NotifyDecisionAsync(application, decision);
        }
        if (!IsConsultant && (notify || amountChanged))
        {
            await NotifyConsultantAsync(application, decision);
        }

        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> ConfirmDecisionAsync(Guid applicationId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureConsultant();
        var application = await GetApplicationAsync(applicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        if (!IsConfirmed(decision, await GetReviewAsync(application.Id)))
        {
            await _activity.RecordAsync(application.TenantId, application.Id,
                GrantActivityKind.DecisionConfirmed, OutcomeText(decision.Outcome));
        }

        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> RequestDecisionConfirmationAsync(Guid applicationId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        if (IsConsultant) { throw new AbpAuthorizationException(); }
        var application = await GetApplicationAsync(applicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        var review = await GetReviewAsync(application.Id);
        if (!IsConfirmed(decision, review) && review.Request == null)
        {
            await _activity.RecordAsync(application.TenantId, application.Id,
                GrantActivityKind.DecisionConfirmationRequested, OutcomeText(decision.Outcome), GrantPartyRole.Firma);
            await NotifyConsultantAsync(application, decision);
        }

        return await BuildAsync(application);
    }

    /// <summary>İtirazın sonucunu yalnız danışman işler; sonuçlanmış itirazın kararı onaylı sayılır.</summary>
    private static bool IsConfirmed(GrantDecision decision, GrantDecisionReview review)
        => review.IsConfirmed || decision.AppealAccepted.HasValue;

    /// <summary>
    /// Firma kararı girer ve danışman onaylayana kadar düzeltir. Gönderilmiş itirazın kararını
    /// değiştiremez: itirazın sonucu ayrı işlenir. Projeye dönüşmüş başvurunun bütçesi karardaki tutara dayanır.
    /// </summary>
    private bool CanEditDecision(GrantApplication application, GrantDecision? decision, GrantDecisionReview review)
        => IsConsultant || decision == null
           || (!IsConfirmed(decision, review) && decision.AppealSubmittedAt == null && application.ProjectId == null);

    private async Task<GrantDecisionReview> GetReviewAsync(Guid applicationId)
    {
        using (IsConsultant ? _mtFilter.Disable() : null)
        {
            return GrantDecisionReview.From(
                await _activityRepo.GetListAsync(a => a.GrantApplicationId == applicationId));
        }
    }

    private string OutcomeText(GrantDecisionOutcome outcome) => L["Grants:Decision:Outcome:" + outcome].Value;

    private Task RecordDecisionAsync(GrantApplication application, GrantDecisionOutcome outcome)
        => _activity.RecordAsync(application.TenantId, application.Id,
            outcome == GrantDecisionOutcome.Reddedildi
                ? GrantActivityKind.DecisionRejected
                : GrantActivityKind.DecisionAccepted,
            OutcomeText(outcome),
            IsConsultant ? GrantPartyRole.Danisman : GrantPartyRole.Firma);

    /// <summary>Firmanın girdiği karar danışmana haber verilir; aşama bunu beklemez.</summary>
    private async Task NotifyConsultantAsync(GrantApplication application, GrantDecision decision)
        => await _notifyDispatcher.DispatchToPartyAsync(application, GrantPartyRole.Danisman,
            GrantNotificationTrigger.DecisionRecorded,
            new Dictionary<string, string?>
            {
                ["{firma_adı}"] = application.TenantId is { } tid ? await _displayNames.GetAsync(tid) : null,
                ["{çağrı_adı}"] = await GetGrantNameAsync(application.GrantCallId),
                ["{karar}"] = L[$"Grants:Notify:Decision:{decision.Outcome}"].Value
            });

    private async Task<string?> GetGrantNameAsync(Guid callId)
    {
        using (_mtFilter.Disable())
        {
            var call = await _callRepo.FirstOrDefaultAsync(c => c.Id == callId && c.TenantId == null);
            return call == null
                ? null
                : (await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null))?.Name;
        }
    }

    /// <summary>
    /// 🔴 DOM-01: Karar kaydı aşamayı ilerletmiyordu. Kurum onayı girilse bile huninin
    /// onay sayacı 0 kalıyor, firma "Başvurularım"da satırın kapandığını görmüyordu.
    ///
    /// <para>Yalnız İLERİ taşır: aşaması zaten Onay ya da Ödeme olan başvuru
    /// (ör. dilimi ödenmiş) karar numarası düzeltildi diye geri çekilmez.</para>
    ///
    /// <para>RET aşamayı DEĞİŞTİRMEZ: <see cref="GrantApplicationStage"/>'de "reddedildi"
    /// değeri yok ve uydurmak enum'u okuyan 16 yeri (huni, pano, rozetler, JS sözlüğü)
    /// sessizce bozardı. Ret zaten kararın kendisinde duruyor ve ekranlar oradan okuyor.</para>
    /// </summary>
    /// <returns>Onaylanan tutar değiştiyse <c>true</c>.</returns>
    private async Task<bool> ApplyDecisionAsync(
        GrantApplication application, GrantDecisionOutcome outcome, decimal? approvedAmount)
    {
        var previousAmount = application.ApprovedAmount;
        if (outcome == GrantDecisionOutcome.Reddedildi)
        {
            application.ClearApprovedAmountOnRejection();
        }
        else
        {
            var entersApproval = application.Stage < GrantApplicationStage.Onay;
            application.AdvanceStage(entersApproval ? GrantApplicationStage.Onay : application.Stage, approvedAmount);
            if (entersApproval) { await _stepAligner.AlignToStageAsync(application); }
        }
        await _appRepo.UpdateAsync(application, autoSave: true);

        if (application.ApprovedAmount == previousAmount) { return false; }

        var currency = await _activity.GetCurrencyAsync(application.Id);
        await _activity.RecordAsync(application.TenantId, application.Id, GrantActivityKind.ApprovedAmountChanged,
            $"{GrantActivityRecorder.Money(previousAmount, currency)} → {GrantActivityRecorder.Money(application.ApprovedAmount, currency)}",
            IsConsultant ? GrantPartyRole.Danisman : GrantPartyRole.Firma);
        return true;
    }

    /// <summary>
    /// 6d · Kurum kararını firmaya duyurur. Bu tetikleyici ZORUNLUDUR: kullanıcı
    /// hibe bildirimlerini kapatmış olsa bile üretilir, çünkü kaçırılması doğrudan
    /// itiraz hakkının kaybı demektir (bkz. <c>NotificationTypeInfo.Mandatory</c>).
    /// </summary>
    private async Task NotifyDecisionAsync(GrantApplication application, GrantDecision decision)
    {
        var grantName = await GetGrantNameAsync(application.GrantCallId);

        // İtiraz penceresi TEK cümle olarak taşınır: onay kararında pencere yoktur ve
        // ayrı tarih/gün değişkenleri kalsaydı gövde yarım cümleyle giderdi.
        var appealInfo = decision.Outcome == GrantDecisionOutcome.Reddedildi && decision.AppealDeadline.HasValue
            ? L["Grants:Notify:AppealWindow",
                decision.AppealDeadline!.Value.ToString("dd.MM.yyyy"),
                Math.Max(0, (decision.AppealDeadline.Value.Date - Clock.Now.Date).Days)].Value
            : null;

        await _notifyDispatcher.DispatchToTenantAsync(
            GrantNotificationTrigger.DecisionIssued,
            application.TenantId,
            new Dictionary<string, string?>
            {
                ["{çağrı_adı}"] = grantName,
                ["{karar}"] = L[$"Grants:Notify:Decision:{decision.Outcome}"].Value,
                ["{itiraz_bilgisi}"] = appealInfo
            },
            nameof(GrantApplication), application.Id);
    }

    public async Task<GrantAppealConsoleDto> AddItemAsync(AddGrantAppealItemInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureConsultant();
        var application = await GetApplicationAsync(input.ApplicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        var existing = await GetItemsAsync(decision.Id);
        await _itemRepo.InsertAsync(new GrantAppealItem(
            GuidGenerator.Create(), application.TenantId, decision.Id,
            existing.Count == 0 ? 1 : existing.Max(i => i.Order) + 1,
            input.Title, input.InstitutionText), autoSave: true);

        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> SaveOpinionAsync(SaveGrantAppealOpinionInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureConsultant();
        var item = await GetItemAsync(input.ItemId);
        var decision = await GetDecisionAsync(item.DecisionId);
        var application = await GetApplicationAsync(decision.GrantApplicationId);

        item.SetOpinion(input.Stance, input.Summary, input.Detail, ActorName);
        await _itemRepo.UpdateAsync(item, autoSave: true);

        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> SubmitAppealAsync(Guid applicationId)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        var application = await GetApplicationAsync(applicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        var items = await GetItemsAsync(decision.Id);
        if (items.All(i => i.Stance != GrantAppealStance.Itiraz))
        {
            // İtiraza konu tek madde yoksa dosya boş gider; kurum nezdinde
            // güvenilirliği zedeler.
            throw new BusinessException(PlatformDomainErrorCodes.GrantAppealNoItems);
        }

        decision.SubmitAppeal(Clock.Now);
        await _decisionRepo.UpdateAsync(decision, autoSave: true);

        return await BuildAsync(application);
    }

    /// <summary>
    /// 🔴 LIF-10: Kabul edilen itiraz yalnız <c>AppealAccepted</c> bayrağını yazıyordu. Karar
    /// "Reddedildi", başvuru kapalı kalıyor; projeye dönüşüm de ret kapısına takılıyordu. Kabul
    /// artık kararı (Onaylandı / Kısmi onay), aşamayı ve onaylanan tutarı BİRLİKTE günceller.
    /// </summary>
    public async Task<GrantAppealConsoleDto> AcceptAppealAsync(AcceptGrantAppealInput input)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureConsultant();
        if (input.Outcome == GrantDecisionOutcome.Reddedildi)
        {
            throw new BusinessException(PlatformDomainErrorCodes.GrantAppealAcceptedOutcomeInvalid);
        }

        var application = await GetApplicationAsync(input.ApplicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        var previous = decision.AppealAccepted;

        decision.ResolveAppeal(true);
        decision.Update(input.Outcome, decision.DecidedOn, decision.ReferenceNo, decision.AppealDeadline);
        await _decisionRepo.UpdateAsync(decision, autoSave: true);

        await ApplyDecisionAsync(application, input.Outcome, input.ApprovedAmount);
        await RecordDecisionAsync(application, input.Outcome);

        if (previous != true)
        {
            await NotifyAppealResolvedAsync(application, accepted: true);
        }

        return await BuildAsync(application);
    }

    public async Task<GrantAppealConsoleDto> ResolveAppealAsync(Guid applicationId, bool accepted)
    {
        await GrantWritePermission.CheckAsync(AuthorizationService, CurrentTenant);
        EnsureConsultant();

        // Kabul, ayrıntı verilmeden kaydedilse de başvuruyu canlandırır (sonuç: Onaylandı).
        if (accepted)
        {
            return await AcceptAppealAsync(new AcceptGrantAppealInput { ApplicationId = applicationId });
        }

        var application = await GetApplicationAsync(applicationId);
        var decision = await FindDecisionAsync(application.Id)
                       ?? throw new BusinessException(PlatformDomainErrorCodes.GrantDecisionNotFound);

        var previous = decision.AppealAccepted;

        decision.ResolveAppeal(accepted);
        // Daha önce kabul diye işlenmiş itiraz ret olarak düzeltiliyorsa karar da ret'e döner.
        // Aşama geri alınmaz (yalnız ileri kuralı); gerekirse danışman aşamayı elle düzeltir.
        if (decision.Outcome != GrantDecisionOutcome.Reddedildi)
        {
            decision.Update(GrantDecisionOutcome.Reddedildi, decision.DecidedOn, decision.ReferenceNo, decision.AppealDeadline);
            await RecordDecisionAsync(application, GrantDecisionOutcome.Reddedildi);
        }
        await _decisionRepo.UpdateAsync(decision, autoSave: true);

        // 🔴 LIF-11: İtirazın sonucu firmaya hiç bildirilmiyordu. Aynı sonucun yeniden
        // kaydedilmesi (yanlışlıkla ikinci tıklama) yeniden bildirilmez; sonuç değişirse bildirilir.
        if (previous != accepted)
        {
            await NotifyAppealResolvedAsync(application, accepted);
        }

        return await BuildAsync(application);
    }

    private async Task NotifyAppealResolvedAsync(GrantApplication application, bool accepted)
    {
        var grantName = await GetGrantNameAsync(application.GrantCallId);

        await _notifyDispatcher.DispatchToTenantAsync(
            GrantNotificationTrigger.AppealResolved,
            application.TenantId,
            new Dictionary<string, string?>
            {
                ["{çağrı_adı}"] = grantName,
                ["{sonuç}"] = L[accepted ? "Grants:Notify:AppealResult:Accepted" : "Grants:Notify:AppealResult:Rejected"].Value
            },
            nameof(GrantApplication), application.Id);
    }

    // ------------------------------------------------------------------ yardımcılar

    private void EnsureConsultant()
    {
        if (!IsConsultant)
        {
            // Görüş yazmak, kararı onaylamak ve itirazın sonucunu işlemek danışmanın işi.
            throw new AbpAuthorizationException();
        }
    }

    private async Task<GrantApplication> GetApplicationAsync(Guid id)
    {
        if (IsConsultant)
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

    private async Task<GrantDecision?> FindDecisionAsync(Guid applicationId)
    {
        if (IsConsultant)
        {
            using (_mtFilter.Disable())
            {
                return await _decisionRepo.FirstOrDefaultAsync(d => d.GrantApplicationId == applicationId);
            }
        }
        return await _decisionRepo.FirstOrDefaultAsync(d => d.GrantApplicationId == applicationId);
    }

    private async Task<GrantDecision> GetDecisionAsync(Guid id)
    {
        using (_mtFilter.Disable())
        {
            return await _decisionRepo.FirstOrDefaultAsync(d => d.Id == id)
                   ?? throw new EntityNotFoundException(typeof(GrantDecision), id);
        }
    }

    private async Task<GrantAppealItem> GetItemAsync(Guid id)
    {
        using (_mtFilter.Disable())
        {
            return await _itemRepo.FirstOrDefaultAsync(i => i.Id == id)
                   ?? throw new EntityNotFoundException(typeof(GrantAppealItem), id);
        }
    }

    private async Task<List<GrantAppealItem>> GetItemsAsync(Guid decisionId)
    {
        if (IsConsultant)
        {
            using (_mtFilter.Disable())
            {
                return (await _itemRepo.GetListAsync(i => i.DecisionId == decisionId))
                    .OrderBy(i => i.Order).ToList();
            }
        }
        return (await _itemRepo.GetListAsync(i => i.DecisionId == decisionId))
            .OrderBy(i => i.Order).ToList();
    }

    private async Task<GrantAppealConsoleDto> BuildAsync(GrantApplication application)
    {
        var today = Clock.Now.Date;
        var canWrite = await GrantWritePermission.IsGrantedAsync(AuthorizationService, _currentTenant);
        var dto = new GrantAppealConsoleDto
        {
            ApplicationId = application.Id,
            CanWrite = canWrite,
            // Danışman olmak yetmez: yazma izni olmayan danışman görüş kalemini, madde eklemeyi,
            // sonuç kutusunu ve karar girişi bağlantısını görmez.
            CanEditOpinion = IsConsultant && canWrite,
            CanEditDecision = canWrite && application.SubmittedAt.HasValue,
            SubmittedAt = application.SubmittedAt,
            ApprovedAmount = application.ApprovedAmount
        };

        GrantCall call;
        Grant grant;
        using (_mtFilter.Disable())
        {
            call = await _callRepo.FirstOrDefaultAsync(
                       c => c.Id == application.GrantCallId && c.TenantId == null)
                   ?? throw new EntityNotFoundException(typeof(GrantCall), application.GrantCallId);
            grant = await _grantRepo.FirstOrDefaultAsync(g => g.Id == call.GrantId && g.TenantId == null)
                    ?? throw new EntityNotFoundException(typeof(Grant), call.GrantId);

            // "Bir daha denemek için": aynı programın AÇIK bir sonraki çağrısı.
            var next = (await _callRepo.GetListAsync(
                    c => c.GrantId == grant.Id && c.TenantId == null
                         && c.Id != call.Id && c.Status == GrantCallStatus.Acik))
                // Tarihi geçmiş çağrı durumu "Açık" kalsa da önerilmez; tarihe göre sıralandığı
                // için önerilen tam da o olurdu.
                .Where(c => c.IsOpenOn(Clock.Now))
                .OrderBy(c => c.Deadline ?? DateTime.MaxValue)
                .FirstOrDefault();
            if (next != null)
            {
                dto.NextCallId = next.Id;
                dto.NextCallPeriod = next.Period;
                dto.NextCallDeadline = next.Deadline;
            }
        }

        dto.GrantName = grant.Name;
        dto.Issuer = grant.Issuer;
        dto.Period = call.Period;
        dto.Currency = grant.Currency;

        var decision = await FindDecisionAsync(application.Id);
        if (decision == null)
        {
            dto.Stats = await BuildStatsAsync(grant.Id);
            return dto;
        }

        var review = await GetReviewAsync(application.Id);
        var confirmed = IsConfirmed(decision, review);
        dto.RecordedByName = review.Record?.ActorName;
        dto.RecordedByRole = review.Record?.ActorRole;
        dto.RecordedAt = review.Record?.CreationTime;
        dto.IsConfirmed = confirmed;
        dto.ConfirmedByName = review.Confirmation?.ActorName;
        dto.ConfirmedAt = review.Confirmation?.CreationTime;
        dto.ConfirmationRequestedAt = review.Request?.CreationTime;
        dto.CanEditDecision = canWrite && CanEditDecision(application, decision, review);
        dto.CanConfirmDecision = canWrite && IsConsultant && !confirmed;
        dto.CanRequestConfirmation = canWrite && !IsConsultant && !confirmed && review.Request == null;

        dto.DecisionId = decision.Id;
        dto.Outcome = decision.Outcome;
        dto.DecidedOn = decision.DecidedOn;
        dto.ReferenceNo = decision.ReferenceNo;
        dto.AppealDeadline = decision.AppealDeadline;
        dto.AppealSubmittedAt = decision.AppealSubmittedAt;
        dto.AppealAccepted = decision.AppealAccepted;
        dto.IsAppealWindowOpen = decision.IsAppealWindowOpen(today);
        dto.AppealDaysLeft = decision.AppealDeadline.HasValue && dto.IsAppealWindowOpen
            ? (int)(decision.AppealDeadline.Value.Date - today).TotalDays
            : null;

        var items = await GetItemsAsync(decision.Id);
        dto.Items = items.Select(i => new GrantAppealItemDto
        {
            Id = i.Id,
            Order = i.Order,
            Title = i.Title,
            InstitutionText = i.InstitutionText,
            OpinionSummary = i.OpinionSummary,
            OpinionDetail = i.OpinionDetail,
            Stance = i.Stance,
            OpinionByName = i.OpinionByName
        }).ToList();

        dto.AppealedCount = items.Count(i => i.Stance == GrantAppealStance.Itiraz);
        dto.AcceptedCount = items.Count(i => i.Stance == GrantAppealStance.Kabul);
        dto.Stats = await BuildStatsAsync(grant.Id);

        return dto;
    }

    /// <summary>
    /// Programın itiraz istatistiği — kiracılar arası GERÇEK kararlardan. Örneklem
    /// <see cref="MinimumStatsSample"/> altındaysa oran döndürülmez.
    /// </summary>
    private async Task<GrantAppealStatsDto> BuildStatsAsync(Guid grantId)
    {
        var stats = new GrantAppealStatsDto();

        using (_mtFilter.Disable())
        {
            var callIds = (await _callRepo.GetListAsync(c => c.GrantId == grantId && c.TenantId == null))
                .Select(c => c.Id).ToList();
            if (callIds.Count == 0) { return stats; }

            var applicationIds = (await _appRepo.GetListAsync(a => callIds.Contains(a.GrantCallId)))
                .Select(a => a.Id).ToList();
            if (applicationIds.Count == 0) { return stats; }

            // Örneklem = ASLINDA red olan kararlar. Kabul edilen itiraz kararı Onaylandı / Kısmi
            // onay'a çevirir (LIF-10); onlar da sayılmazsa kabul oranı hep %0 çıkar. İtiraz yalnız
            // red kararına gönderilebildiği için "gönderilmiş + kabul edilmiş" = aslen red.
            var decisions = (await _decisionRepo.GetListAsync(d => applicationIds.Contains(d.GrantApplicationId)))
                .Where(d => d.Outcome == GrantDecisionOutcome.Reddedildi
                            || (d.AppealSubmittedAt.HasValue && d.AppealAccepted == true))
                .ToList();

            stats.SampleSize = decisions.Count;
            if (decisions.Count < MinimumStatsSample) { return stats; }

            var appealed = decisions.Where(d => d.AppealSubmittedAt.HasValue).ToList();
            stats.HasEnoughData = true;
            stats.AppealRatePercent = (int)Math.Round(appealed.Count * 100.0 / decisions.Count);

            var resolved = appealed.Where(d => d.AppealAccepted.HasValue).ToList();
            stats.AcceptanceRatePercent = resolved.Count == 0
                ? null
                : (int)Math.Round(resolved.Count(d => d.AppealAccepted!.Value) * 100.0 / resolved.Count);
        }

        return stats;
    }
}
