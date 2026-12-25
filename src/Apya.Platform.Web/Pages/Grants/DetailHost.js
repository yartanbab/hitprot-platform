$(function () {
    var service = apya.platform.grants.grantApplicationDetail;
    var wizard = apya.platform.grants.grantApplicationWizard;
    var pipeline = apya.platform.grants.grantPipeline;
    var l = abp.localization.getResource('Platform');
    var appId = $('.apya-page').data('application-id');

    // Enum sıraları sunucudakiyle birebir.
    var partyKeys = ['Firma', 'Danisman', 'Ortak', 'Kurum'];
    // Enum adları ve rozet tonları sunucudan gelir (GrantStatusCatalog → _StatusMap).
    var stateKeys = apyaGrantStatus.sectionState.keys;
    var stateTone = apyaGrantStatus.sectionState.tones;
    // Akış olayı adları da sözlükten: para olayları (H-07) eklendiğinde elle dizi "undefined" basardı.
    var activityKinds = apyaGrantStatus.activity.keys;
    // Dilim durumu da sunucudan: dizi bir kaymıştı ve ödenmiş dilim "İptal" görünüyordu.
    // Ton da sözlükten: elle yazılmış `status === 1 ? 'positive'` talep edileni yeşil, ödeneni gri boyuyordu.
    var trancheStatus = apyaGrantStatus.tranche.keys;
    var trancheTone = apyaGrantStatus.tranche.tones;
    var decisionKeys = apyaGrantStatus.decision.keys;
    var decisionTone = apyaGrantStatus.decision.tones;
    var REJECTED = decisionKeys.indexOf('Reddedildi');
    var appeal = apya.platform.grants.grantAppeal;
    var decisionModal = window.apyaGrantDecision(appId, function (dto) { decision = dto; paintDecision(); });

    var model = null;
    var decision = null;
    var channel = 'all';

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    function money(v) { return (v || 0).toLocaleString('tr-TR', { maximumFractionDigits: 0 }); }
    function hours(v) { return (v || 0).toLocaleString('tr-TR', { maximumFractionDigits: 1 }); }
    function date(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : '—'; }
    function initials(n) {
        return (n || '?').trim().split(/\s+/).slice(0, 2)
            .map(function (w) { return w[0]; }).join('').toUpperCase();
    }

    // ---------- Süreç adımları ----------
    function paintSteps() {
        var steps = model.steps || [];
        $('#NoTemplate').toggleClass('d-none', steps.length > 0);
        $('#StepsHint').toggleClass('d-none', steps.length === 0);
        $('#Steps').html(steps.map(function (s, i) {
            return '<div class="apya-dh-step' + (s.isCurrent ? ' is-current' : (s.isDone ? ' is-done' : '')) + '">' +
                '<span class="apya-dh-step-no">' + (i + 1) + (s.isDone ? ' ✓' : '') + '</span>' +
                '<span class="apya-dh-step-name">' + esc(s.name) + '</span>' +
                '<span class="apya-dh-step-no">' + esc(l('Grants:Party:' + partyKeys[s.owner])) + '</span>' +
                '</div>';
        }).join(''));
        // Şablon yoksa ilerletilecek adım da yoktur.
        $('#AdvanceBtn').prop('disabled', steps.length === 0);
    }

    // ---------- Form durumu ----------
    // Cümle İSTEMCİDE kurulur: sunucu bölüm anahtarı + sayıları döner.
    function sectionNote(s) {
        if (s.state === 3) { return l('Grants:DetailHost:Section:Complete'); }
        if (s.state === 4) { return l('Grants:DetailHost:Section:Locked'); }
        if (s.total > 0) { return l('Grants:DetailHost:Section:Progress', s.value, s.total); }
        return l('Grants:DetailHost:Section:Empty');
    }

    // Bölüm kartta yalnız durum; iş, bölümün düzenlendiği ekranda yapılır.
    // Sihirbaza adım parametresi GEÇİLMEZ: adım sunucuda iki tarafa ortak tutulur,
    // bağlantı açınca firmanın ekranı da kayardı.
    var sectionPages = {
        Summary: '/Grants/Wizard?id=',
        Budget: '/Grants/Wizard?id=',
        Documents: '/Grants/Documents?id=',
        Submit: '/Grants/Documents?id='
    };

    function paintSections() {
        $('#Sections').html((model.sections || []).map(function (s) {
            var href = sectionPages[s.key] ? sectionPages[s.key] + appId : null;
            return (href ? '<a class="apya-dh-section is-link" href="' + href + '">' : '<div class="apya-dh-section">') +
                '<span><i class="fa ' + (s.state === 3 ? 'fa-circle-check text-success'
                    : s.state === 4 ? 'fa-lock text-muted' : 'fa-circle-dot text-warning') + '"></i></span>' +
                '<span>' + esc(l('Grants:DetailHost:Section:' + s.key)) +
                (href ? ' <i class="fa fa-chevron-right apya-dh-section-go"></i>' : '') +
                '<br /><span class="apya-dh-section-note">' + esc(sectionNote(s)) + '</span></span>' +
                '<span><span class="apya-chip apya-chip-' + stateTone[s.state] + '">' +
                esc(l('Grants:DetailHost:State:' + stateKeys[s.state])) + '</span></span>' +
                '<span class="apya-dh-section-note">' +
                (s.party != null ? esc(l('Grants:DetailHost:OnParty', l('Grants:Party:' + partyKeys[s.party]))) : '') +
                '</span>' + (href ? '</a>' : '</div>');
        }).join(''));
    }

    // ---------- Akış ----------
    $('.apya-choice-row').on('click', '.apya-choice', function () {
        $('.apya-choice-row .apya-choice').removeClass('is-on');
        $(this).addClass('is-on');
        channel = $(this).data('channel');
        paintFeed();
    });

    function activityText(a) {
        if (a.channel === 0) { return a.text; }
        if (a.channel === 1) {
            return l('Grants:DetailHost:Activity:Version', a.documentName || '', a.versionNo) +
                (a.text ? ' · ' + a.text : '');
        }
        return l('Grants:DetailHost:Activity:' + activityKinds[a.kind], a.text || '');
    }

    function paintFeed() {
        var items = (model.activities || []).filter(function (a) {
            return channel === 'all' || a.channel === Number(channel);
        });

        $('#Feed').html(items.length
            ? items.map(function (a) {
                return '<div class="apya-dh-item">' +
                    '<span class="apya-dh-item-avatar">' + esc(initials(a.actorName)) + '</span>' +
                    '<span><span class="apya-dh-item-head">' +
                    '<span class="fw-semibold">' + esc(a.actorName) + '</span>' +
                    '<span class="apya-chip apya-chip-neutral">' +
                    esc(l('Grants:Party:' + partyKeys[a.actorRole])) + '</span>' +
                    '<span class="apya-dh-item-time">' + esc(date(a.at)) + '</span></span>' +
                    '<span class="apya-dh-item-text">' + esc(activityText(a)) + '</span></span></div>';
            }).join('')
            : '<div class="apya-dh-hint">' + esc(l('Grants:DetailHost:Feed:Empty')) + '</div>');
    }

    // ---------- Sağ panel ----------
    function paintSide() {
        $('#Tranches').html((model.tranches || []).length
            ? model.tranches.map(function (t) {
                return '<div class="apya-dh-row"><span class="apya-numeric">#' + t.sequenceNo + '</span>' +
                    '<span class="apya-numeric fw-semibold">' + money(t.amount) + ' ' + apya.money.symbol(model.currency) + '</span>' +
                    '<span class="apya-chip apya-chip-' + trancheTone[t.status] + '">' +
                    esc(l('Grants:Tranche:' + trancheStatus[t.status])) + '</span>' +
                    '<span class="apya-dh-item-time">' + esc(date(t.dueDate)) + '</span></div>';
            }).join('')
            : '<div class="apya-dh-hint">' + esc(l('Grants:DetailHost:NoTranche')) + '</div>');

        $('#Milestones').html((model.milestones || []).length
            ? model.milestones.map(function (m) {
                return '<div class="apya-dh-row"><span><i class="fa ' +
                    (m.isCompleted ? 'fa-circle-check text-success' : 'fa-circle-dot text-muted') +
                    ' me-1"></i>' + esc(m.title) + '</span>' +
                    '<span class="apya-dh-item-time">' + esc(date(m.dueDate)) + '</span></div>';
            }).join('')
            : '<div class="apya-dh-hint">' + esc(l('Grants:DetailHost:NoMilestone')) + '</div>');

        $('#Targets').html((model.targets || []).length
            ? model.targets.map(function (t) {
                var unit = t.unit ? ' ' + t.unit : '';
                return '<div class="apya-dh-row"><span>' + esc(t.name) + '</span>' +
                    '<span class="apya-dh-item-time">' +
                    esc(Number(t.baselineValue).toLocaleString('tr-TR', { maximumFractionDigits: 4 }) + unit + ' → ' +
                        Number(t.targetValue).toLocaleString('tr-TR', { maximumFractionDigits: 4 }) + unit) +
                    '</span></div>';
            }).join('')
            : '<div class="apya-dh-hint">' + esc(l('Grants:DetailHost:NoTarget')) + '</div>');

        $('#TotalHours').text(hours(model.totalHours) + ' sa');
        $('#SuccessFee').text(model.successFeePercent != null ? '%' + model.successFeePercent : '—');
        $('#Revenue').text(model.estimatedRevenue != null
            ? money(model.estimatedRevenue) + ' ' + apya.money.symbol(model.estimatedRevenueCurrency) : '—');

        $('#Logs').html((model.consultingLogs || []).slice(0, 6).map(function (g) {
            return '<div class="apya-dh-row"><span class="apya-dh-section-note">' +
                esc(date(g.workDate)) + ' · ' + esc(g.userName) + (g.note ? ' · ' + esc(g.note) : '') + '</span>' +
                '<span class="apya-numeric">' + hours(g.hours) + ' sa</span></div>';
        }).join(''));
    }

    // ---------- Eylemler ----------
    $('#AdvanceBtn').on('click', function () {
        service.advanceToNextStep(appId).then(function (dto) {
            model = dto; paint();
            abp.notify.success(l('Grants:DetailHost:Advanced', dto.currentStageName || ''));
        });
    });

    // Danışman ataması: danışman listesi ve kayıt pano servisinden, tıklanınca okunur.
    $('#AssignBtn').on('click', function () {
        var $btn = $(this).prop('disabled', true);
        pipeline.getBoard(model.grantCallId, null).then(function (board) {
            var options = { '': l('Grants:Dispatch:ConsultantNone') };
            (board.consultants || []).forEach(function (u) { options[u.userId] = u.name; });
            return abp.message.prompt(l('Grants:Pipeline:AssignPrompt'), {
                input: 'select', inputOptions: options, inputValue: model.assignedUserId || ''
            });
        }).then(function (userId) {
            if (userId === null || userId === (model.assignedUserId || '')) { return; }
            return pipeline.assign({ applicationId: appId, userId: userId || null }).then(function () {
                abp.notify.success(l(userId ? 'Grants:Pipeline:Assigned' : 'Grants:Pipeline:Unassigned'));
                return load();
            });
        }).always(function () { $btn.prop('disabled', false); });
    });

    $('#SendMessageBtn').on('click', sendMessage);
    $('#MessageBody').on('keydown', function (e) { if (e.key === 'Enter') { sendMessage(); } });

    function sendMessage() {
        var body = ($('#MessageBody').val() || '').trim();
        if (!body) { return; }
        // Mesaj 2a'daki yazışmayla AYNI kayda gider; firma sihirbazda görür.
        wizard.sendMessage({ applicationId: appId, body: body }).then(function () {
            $('#MessageBody').val('');
            load();
        });
    }

    $('#AddHoursBtn').on('click', function () {
        abp.message.prompt(l('Grants:DetailHost:HoursPrompt')).then(function (input) {
            if (input === null) { return; }
            var value = Number((input || '').replace(',', '.'));
            if (!value) { return; }
            service.addConsultingLog({ applicationId: appId, hours: value }).then(function (dto) {
                model = dto; paint();
            });
        });
    });

    $('#SetFeeBtn').on('click', function () {
        abp.message.prompt(l('Grants:DetailHost:FeePrompt')).then(function (input) {
            if (input === null) { return; }
            var value = (input || '').replace(',', '.');
            service.setSuccessFee({
                applicationId: appId,
                percent: value === '' ? null : Number(value)
            }).then(function (dto) { model = dto; paint(); });
        });
    });

    // ---------- Kurum kararı ----------
    function paintDecision() {
        var has = !!decision.decisionId;
        var rejected = has && decision.outcome === REJECTED;
        $('#DecisionNone').toggleClass('d-none', has)
            .text(l(decision.submittedAt ? 'Grants:Decision:None' : 'Grants:Decision:NeedsSubmission'));
        $('#DecisionChip')
            .attr('class', 'apya-chip' + (has ? ' apya-chip-' + decisionTone[decision.outcome] : ' d-none'))
            .text(has ? l('Grants:Decision:Outcome:' + decisionKeys[decision.outcome]) : '');
        $('#DecisionMeta').toggleClass('d-none', !has).text(has ? [
            l('Grants:Decision:Meta:DecidedOn', date(decision.decidedOn)),
            decision.referenceNo ? l('Grants:Appeal:Reference', decision.referenceNo) : null,
            !rejected && decision.approvedAmount != null
                ? l('Grants:Decision:Meta:ApprovedAmount', money(decision.approvedAmount) + ' ' + apya.money.symbol(decision.currency)) : null,
            rejected && decision.appealDeadline
                ? l('Grants:Decision:Meta:AppealUntil', date(decision.appealDeadline)) : null
        ].filter(Boolean).join(' · ') : '');
        $('#DecisionBtnText').text(l(has ? 'Grants:Decision:Edit' : 'Grants:Decision:Enter'));
        $('#DecisionBtn').prop('disabled', !decision.canEditDecision);
        // Onay ve itiraz Karar bölümünde yapılır.
        $('#DecisionAppealLink').toggleClass('d-none', !(rejected || decision.canConfirmDecision))
            .text(l(decision.canConfirmDecision ? 'Grants:Decision:Confirm' : 'Grants:Decision:OpenAppeal'));
    }

    $('#DecisionBtn').on('click', function () { decisionModal.open(decision); });

    function loadDecision() {
        return appeal.get(appId).then(function (dto) {
            decision = dto;
            paintDecision();
        });
    }

    // ---------- Çizim ----------
    function paint() {
        $('#HeaderMeta').text([model.reference,
            l('Grants:DetailHost:OpenedOn', date(model.openedAt))].filter(Boolean).join(' · '));
        $('#ScoreChip').toggleClass('d-none', model.matchScore == null)
            .text(l('Grants:DetailHost:Match', model.matchScore));
        $('#AssignBtn').prop('disabled', false);
        $('#AssignBtnText').text(model.assignedUserName
            ? l('Grants:DetailHost:Consultant', model.assignedUserName) : l('Grants:Pipeline:Assign'));

        paintSteps();
        paintSections();
        paintFeed();
        paintSide();
    }

    function load() {
        return service.get(appId).then(function (dto) { model = dto; paint(); });
    }

    load();
    loadDecision();
});
