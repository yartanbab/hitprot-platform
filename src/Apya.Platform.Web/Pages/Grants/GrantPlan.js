/* Sözleşmeden proje planı sihirbazı (_GrantPlan).
   Taslak tek parçadır: ekranda `model` düzenlenir, "İleri" ve "Taslağı kaydet" bütününü yazar.
   Onaya kadar projeye hiçbir şey yazılmaz. */
$(function () {
    var $root = $('#GrantPlan');
    if (!$root.length) { return; }

    var service = apya.platform.grants.grantContract;
    var l = abp.localization.getResource('Platform');
    var applicationId = $root.data('application-id');
    var maxDepth = $root.data('max-depth');
    var STEP_COUNT = 4;
    var CONTRACT = 0; // GrantContractFileKind.Sozlesme

    var model = null;
    var step = 1;
    var saved = '';

    function esc(t) { return $('<div>').text(t == null ? '' : t).html().replace(/"/g, '&quot;'); }
    function day(v) { return v ? String(v).slice(0, 10) : ''; }
    function shownDay(v) { return day(v).split('-').reverse().join('.'); }
    function money(v) { return v == null ? '—' : apya.money.format(v, model.currency); }
    function cents(v) { return Math.round((v || 0) * 100); }
    function sum(list, pick) { return list.reduce(function (t, x) { return t + cents(pick(x)); }, 0) / 100; }
    function blank(t) { return !t || !String(t).trim(); }
    function find(list, key) { return list.filter(function (x) { return x.key === key; })[0]; }

    /* ---------- Taslak ---------- */
    // Ağaç sırası: her kalem üst kaleminin hemen altında durur.
    function treeOrder(lines, parentKey, depth) {
        return lines.filter(function (x) { return (x.parentKey || null) === parentKey; })
            .reduce(function (out, x) {
                x.depth = depth;
                return out.concat(x, treeOrder(lines, x.key, depth + 1));
            }, []);
    }

    function accept(dto) {
        model = dto;
        model.plan.budgetLines = treeOrder(model.plan.budgetLines, null, 0);
        saved = draft();
    }

    function withoutBlank(list, isBlank) { return list.filter(function (x) { return !isBlank(x); }); }

    // Hiç doldurulmamış satır kaydedilmez.
    function prune() {
        var plan = model.plan;
        plan.tasks = withoutBlank(plan.tasks, function (t) { return blank(t.title) && !t.dueDate && !t.workStepKey && !t.budgetLineKey; });
        plan.workSteps = withoutBlank(plan.workSteps, function (s) {
            return blank(s.name) && !s.startDate && !s.endDate && !plan.tasks.some(function (t) { return t.workStepKey === s.key; });
        });
        plan.budgetLines = withoutBlank(plan.budgetLines, function (x) {
            return blank(x.name) && !x.amount && x.grantAmount == null &&
                !plan.budgetLines.some(function (c) { return c.parentKey === x.key; }) &&
                !plan.tasks.some(function (t) { return t.budgetLineKey === x.key; });
        });
    }

    function input() {
        return {
            contractNo: model.contractNo, signedOn: model.signedOn, startDate: model.startDate, endDate: model.endDate,
            currency: model.currency, totalBudget: model.totalBudget, grantAmount: model.grantAmount,
            supportRatePercent: model.supportRatePercent,
            plan: { budgetLines: model.plan.budgetLines, workSteps: model.plan.workSteps, tasks: model.plan.tasks }
        };
    }

    function draft() { return JSON.stringify(input()); }

    /* ---------- Kayıt ---------- */
    function busy(isBusy) {
        $root.attr('aria-busy', isBusy ? 'true' : 'false').find('.apya-gpl-actions .btn, [data-go], [data-pick], [data-read-file], #GplExcel button, .apya-gpl-ai button').prop('disabled', isBusy);
        if (!isBusy) { paintActions(); paintExcel(); paintAi(); }
    }

    // Değişiklik yoksa yalnız kalınan adım yazılır; hiç açılmamış taslak boşuna açılmaz.
    function save(targetStep) {
        prune();
        var isDirty = draft() !== saved;
        if (!model.canWrite || (!isDirty && (!model.id || model.currentStep === targetStep))) { return Promise.resolve(false); }

        busy(true);
        return Promise.resolve(service.save($.extend(input(), {
            applicationId: applicationId, currentStep: targetStep, concurrencyStamp: model.concurrencyStamp
        }))).then(function (dto) {
            accept(dto);
            apya.dirtyGuard.reset($root[0]);
            busy(false);
            return true;
        }, function (err) {
            busy(false);
            throw err;
        });
    }

    // Kaydetme hatasının penceresini ABP açar; ekran bulunduğu adımda kalır.
    function ignore() { }

    function go(target) {
        save(target).then(function () {
            step = target;
            paint();
            $root.find('[data-step="' + step + '"] .apya-gpl-heading').trigger('focus');
        }, ignore);
    }

    /* ---------- Adım 1 · Sözleşme ---------- */
    function rate() {
        if (model.supportRatePercent != null) { return model.supportRatePercent; }
        return model.totalBudget > 0 && model.grantAmount != null ? model.grantAmount / model.totalBudget * 100 : null;
    }

    function paintFiles() {
        $root.find('[data-files]').each(function () {
            var kind = $(this).data('files');
            $(this).html(model.files.filter(function (f) { return f.kind === kind; }).map(function (f) {
                return '<span><span class="apya-gpl-file"><a data-file-view href="/Grants/File?handler=ContractFile&amp;fileId=' + f.id + '&amp;inline=true">' +
                    esc(f.originalFileName) + '</a>' + (model.canWrite
                        ? '<button type="button" class="btn btn-sm btn-link" data-remove-file="' + f.id + '" aria-label="' +
                          esc(l('Grants:Plan:RemoveLabel', f.originalFileName)) + '"><i class="fa fa-xmark"></i></button>' : '') + '</span>' +
                    readState(f) + '</span>';
            }).join('') || '<span class="apya-gf-hint">—</span>');
        });
    }

    /* ---------- Yapay zekâ önerileri ----------
       Yüklenen belge arka planda okunur. Öneri taslağa kendiliğinden geçmez; bölüm bölüm onaylanır:
       önce bütçe kalemleri (2. adım), sonra iş adımları ve görevler (3. adım). Sırayı sunucu da uygular. */
    var READING = 1, READ = 2; // GrantContractFileReadStatus
    var TERMS = 0, BUDGET = 1, WORK = 2; // GrantContractProposalSection
    var POLL_MS = 4000;
    var MIN_CONFIDENCE = 50;
    var TERM_LABELS = {
        contractNo: 'ContractNo', signedOn: 'SignedOn', startDate: 'StartDate', endDate: 'EndDate', currency: 'Currency',
        totalBudget: 'TotalBudget', grantAmount: 'GrantAmount', supportRatePercent: 'SupportRate'
    };
    var ticks = {}; // dosya + satır anahtarı → kullanıcının verdiği işaret

    function hint(text, cls) { return '<span class="d-block ' + (cls || 'apya-gf-hint') + '">' + text + '</span>'; }

    function readState(f) {
        var parts = [];
        if (f.readStatus === READING && !f.canRequestRead) {
            parts.push(hint('<i class="fa fa-spinner fa-spin me-1" aria-hidden="true"></i>' + esc(l('Grants:Plan:Ai:Reading'))));
        }
        if (f.readStatus === READ) {
            var p = f.proposal;
            parts.push(hint(esc(p.budgetLines.length + p.workSteps.length + p.tasks.length
                ? l('Grants:Plan:Ai:Found', p.budgetLines.length, p.workSteps.length, p.tasks.length) : l('Grants:Plan:Ai:NothingFound'))));
            if (f.isTruncated) { parts.push(hint(esc(l('Grants:Plan:Ai:Truncated')), 'apya-gpl-warn')); }
        }
        if (f.readError) { parts.push(hint(esc(f.readError), 'apya-gpl-warn')); }
        if (f.canRequestRead) {
            parts.push('<button type="button" class="btn btn-sm btn-outline-primary" data-read-file="' + f.id + '" aria-label="' +
                esc(l('Grants:Plan:Ai:ReadLabel', f.originalFileName)) + '"><i class="apya-ai-icon me-1" aria-hidden="true"></i>' +
                esc(l(f.readStatus ? 'Grants:Plan:Ai:Retry' : 'Grants:Plan:Ai:Read')) + '</button>');
        }
        return parts.join('');
    }

    function pendingFiles(section) {
        return model.canWrite ? model.files.filter(function (f) { return f.proposal && f.proposal.pending.indexOf(section) >= 0; }) : [];
    }

    function evidence(source) {
        if (!source || !source.excerpt) { return hint(esc(l('Grants:Plan:Ai:Unverified')), 'apya-gpl-warn'); }
        return hint((source.page ? esc(l('Grants:Plan:Ai:Page', source.page)) + ' · ' : '') + '“' + esc(source.excerpt) + '”');
    }

    function isTicked(f, x) {
        var chosen = ticks[f.id + x.key];
        return chosen === undefined ? !!x.source && x.source.confidence >= MIN_CONFIDENCE : chosen;
    }

    function aiRow(f, x, name, detail, depth) {
        return '<li class="apya-gpl-ai-row" style="--depth:' + (depth || 0) + '"><label><input type="checkbox" class="form-check-input" data-ai-key="' +
            esc(x.key) + '"' + (isTicked(f, x) ? ' checked' : '') + ' aria-label="' + esc(l('Grants:Plan:Ai:SelectLabel', name)) + '"><span>' +
            '<span class="fw-semibold">' + esc(name) + '</span>' + (detail ? hint(detail, 'apya-gpl-ai-detail') : '') + evidence(x.source) + '</span></label></li>';
    }

    function aiMoney(x, currency) {
        return apya.money.format(x, currency || model.currency);
    }

    function aiRows(f, section) {
        var p = f.proposal;
        if (section === BUDGET) {
            return treeOrder(p.budgetLines, null, 0).map(function (x) {
                var isGroup = !x.amount && p.budgetLines.some(function (c) { return c.parentKey === x.key; });
                return aiRow(f, x, x.name, esc(isGroup ? l('Grants:Plan:Ai:SubtotalOnly') : aiMoney(x.amount, p.terms.currency)) +
                    (x.grantAmount == null ? '' : ' · ' + esc(l('Grants:Plan:Col:Grant') + ': ' + aiMoney(x.grantAmount, p.terms.currency))), x.depth);
            });
        }
        return p.workSteps.map(function (x) {
            return aiRow(f, x, x.name, [esc(l('Grants:Plan:Ai:StepTag')), x.startDate || x.endDate
                ? (shownDay(x.startDate) || '—') + ' – ' + (shownDay(x.endDate) || '—') : null].filter(Boolean).join(' · '));
        }).concat(p.tasks.map(function (x) {
            var parent = find(p.workSteps, x.workStepKey);
            var line = find(model.plan.budgetLines, x.budgetLineKey);
            return aiRow(f, x, x.title, [l('Grants:Plan:Ai:TaskTag'), shownDay(x.dueDate), parent && parent.name, line && line.name]
                .filter(Boolean).map(esc).join(' · '));
        }));
    }

    function aiTerms(p) {
        return '<div class="apya-gpl-facts">' + Object.keys(TERM_LABELS).filter(function (k) { return p.terms[k] != null; }).map(function (k) {
            var v = p.terms[k];
            var shown = /On$|Date$/.test(k) ? shownDay(v) : k === 'totalBudget' || k === 'grantAmount' ? aiMoney(v, p.terms.currency)
                : k === 'supportRatePercent' ? '%' + v.toLocaleString('tr-TR') : v;
            return '<div class="apya-gf-fact"><span>' + esc(l('Grants:Plan:' + TERM_LABELS[k])) + '</span><span class="apya-numeric">' + esc(shown) + '</span></div>';
        }).join('') + '</div>';
    }

    function paintAi() {
        $('#GplAiLead').text(model.aiUnavailableReason || l('Grants:Plan:Ai:Lead'));
        $root.find('[data-ai]').each(function () {
            var section = $(this).data('ai');
            var files = pendingFiles(section);
            if (section === WORK && files.length && pendingFiles(BUDGET).length) {
                $(this).html('<div class="apya-gpl-ai"><p class="mb-2">' + esc(l('Grants:Plan:Ai:BudgetFirst')) +
                    '</p><button type="button" class="btn btn-sm btn-primary" data-go="2">' + esc(l('Grants:Plan:Ai:GoBudget')) + '</button></div>');
                return;
            }
            $(this).html(files.map(function (f) {
                var count = section === TERMS ? 0 : (section === BUDGET ? f.proposal.budgetLines : f.proposal.workSteps.concat(f.proposal.tasks))
                    .filter(function (x) { return isTicked(f, x); }).length;
                return '<div class="apya-gpl-ai" data-ai-file="' + f.id + '" data-ai-section="' + section + '">' +
                    '<h4 class="apya-overline mb-0"><i class="apya-ai-icon me-1" aria-hidden="true"></i>' + esc(l('Grants:Plan:Ai:Section:' + section)) + '</h4>' +
                    '<p class="apya-gf-hint mb-0">' + esc(f.originalFileName) + ' · ' + esc(l(section === TERMS ? 'Grants:Plan:Ai:TermsHint' : 'Grants:Plan:Ai:RowsHint')) + '</p>' +
                    (f.isTruncated ? '<p class="apya-gpl-warn mb-0">' + esc(l('Grants:Plan:Ai:Truncated')) + '</p>' : '') +
                    (section === TERMS ? aiTerms(f.proposal) : '<ul class="apya-gpl-ai-list">' + aiRows(f, section).join('') + '</ul>') +
                    '<div class="apya-gpl-ai-buttons"><button type="button" class="btn btn-sm btn-outline-secondary" data-ai-dismiss>' + esc(l('Grants:Plan:Ai:Dismiss')) +
                    '</button><button type="button" class="btn btn-sm btn-primary" data-ai-accept' + (section !== TERMS && !count ? ' disabled' : '') + '>' +
                    esc(section === TERMS ? l('Grants:Plan:Ai:Fill') : l('Grants:Plan:Ai:Accept', count)) + '</button></div></div>';
            }).join(''));
        });
    }

    // Öneri taslağın sunucudaki hâline eklenir: ekrandaki değişiklik önce kaydedilir.
    function decide($panel, keys) {
        var fileId = $panel.data('ai-file');
        var section = $panel.data('ai-section');
        save(step).then(function () {
            busy(true);
            return Promise.resolve(service.decideProposal({
                applicationId: applicationId, fileId: fileId, section: section, acceptedKeys: keys, concurrencyStamp: model.concurrencyStamp
            })).then(function (dto) {
                accept(dto);
                apya.dirtyGuard.reset($root[0]);
                busy(false);
                paint();
                if (section !== TERMS && keys.length) {
                    abp.notify.success([l('Grants:Plan:Ai:Accepted', keys.length),
                        section === BUDGET && !pendingFiles(BUDGET).length && pendingFiles(WORK).length ? l('Grants:Plan:Ai:WorkNext') : null].filter(Boolean).join(' '));
                }
                $root.find('[data-step="' + step + '"] .apya-gpl-heading').trigger('focus');
            }, function () { busy(false); });
        }).catch(ignore);
    }

    $root.on('change', '[data-ai-key]', function () {
        var $panel = $(this).closest('[data-ai-file]');
        ticks[$panel.data('ai-file') + $(this).attr('data-ai-key')] = this.checked;
        var count = $panel.find('[data-ai-key]:checked').length;
        $panel.find('[data-ai-accept]').prop('disabled', !count).text(l('Grants:Plan:Ai:Accept', count));
    }).on('click', '[data-ai-accept]', function () {
        var $panel = $(this).closest('[data-ai-file]');
        decide($panel, $panel.data('ai-section') === TERMS ? ['terms'] : $panel.find('[data-ai-key]:checked').map(function () {
            return $(this).attr('data-ai-key');
        }).get());
    }).on('click', '[data-ai-dismiss]', function () {
        var $panel = $(this).closest('[data-ai-file]');
        abp.message.confirm(l('Grants:Plan:Ai:DismissConfirm')).then(function (confirmed) { if (confirmed) { decide($panel, []); } });
    }).on('click', '[data-read-file]', function () {
        busy(true);
        Promise.resolve(service.requestRead({
            applicationId: applicationId, fileId: $(this).data('read-file'), concurrencyStamp: model.concurrencyStamp
        })).then(acceptFiles, ignore).then(function () { busy(false); });
    });

    // Okuma sözleşme kaydına dokunmaz: yalnız dosyalar yenilenir. Damga ALINMAZ, yoksa arada başkasının
    // kaydettiği taslak fark edilmeden ezilirdi.
    var pollTimer = null;
    function watchReads() {
        clearTimeout(pollTimer);
        if (!model.files.some(function (f) { return f.readStatus === READING && !f.canRequestRead; })) { return; }
        pollTimer = setTimeout(function () {
            Promise.resolve(service.get(applicationId, { abpHandleError: false })).then(function (dto) {
                var fresh = {};
                dto.files.forEach(function (f) { fresh[f.id] = f; });
                var isChanged = model.files.some(function (f) { return fresh[f.id] && fresh[f.id].readStatus !== f.readStatus; });
                model.files = model.files.map(function (f) { return fresh[f.id] || f; });
                if (isChanged) {
                    paintFiles();
                    paintAi();
                    if (step === STEP_COUNT) { paintReview(); }
                }
                watchReads();
            }, watchReads);
        }, POLL_MS);
    }

    function grantCheck() {
        if (model.grantAmount == null || model.approvedAmount == null || model.currency !== model.approvedCurrency) { return null; }
        return cents(model.grantAmount) === cents(model.approvedAmount);
    }

    function paintTerms() {
        var parts = [];
        if (model.totalBudget != null && model.grantAmount != null) {
            parts.push(l('Grants:Plan:OwnShare', money(model.totalBudget - model.grantAmount)));
        }
        if (model.supportRatePercent == null && rate() != null) {
            parts.push(l('Grants:Plan:RateComputed', rate().toLocaleString('tr-TR', { maximumFractionDigits: 2 })));
        }
        var check = grantCheck();
        if (check !== null) { parts.push(l(check ? 'Grants:Plan:GrantMatches' : 'Grants:Plan:GrantDiffers', money(model.approvedAmount))); }
        $('#GplTermsCheck').text(parts.join(' · ')).toggleClass('apya-gpl-warn', check === false);

        $('#GplCurrencyNote').toggleClass('d-none', model.currency === 'TRY')
            .find('span').text(l('Grants:Plan:CurrencyWarning', model.currency));
    }

    function fillTerms() {
        $root.find('[data-term]').each(function () {
            var value = model[$(this).data('term')];
            if (this.type === 'date') { this.value = day(value); }
            else if (this.hasAttribute('data-money-input')) { apya.moneyInput.setValue(this, value); }
            else { this.value = value == null ? '' : value; }
        });
    }

    function valueOf(el) {
        return el.hasAttribute('data-money-input') ? apya.moneyInput.getValue(el) : (el.value || null);
    }

    $root.on('input change', '[data-term]', function () {
        model[$(this).data('term')] = valueOf(this);
        paintTerms();
    });

    /* ---------- Dosyalar ---------- */
    // Kaydedilmemiş alanlar yerinde kalır: yalnız dosyalar ve damga yenilenir.
    function acceptFiles(dto) {
        model.id = dto.id;
        model.files = dto.files;
        model.concurrencyStamp = dto.concurrencyStamp;
        paintFiles();
        paintAi();
        watchReads();
    }

    function post(handler, fields, done, failText) {
        var form = new FormData();
        $.each(fields, function (name, value) { if (value != null) { form.append(name, value); } });
        if (model.concurrencyStamp) { form.append('concurrencyStamp', model.concurrencyStamp); }
        form.append('__RequestVerificationToken', $root.find('input[name="__RequestVerificationToken"]').val());

        busy(true);
        $.ajax({
            url: '/Grants/File?handler=' + handler + '&id=' + applicationId,
            type: 'POST', data: form, processData: false, contentType: false
        }).done(done).fail(function (xhr) {
            // Ham gövde basılmaz; oturum hatasında merkezi pencere (null).
            var message = apya.ajaxErrors.message(xhr, l(failText));
            if (message) { abp.message.error(message); }
        }).always(function () { busy(false); });
    }

    var pickedKind = null;
    $root.on('click', '[data-pick]', function () {
        pickedKind = $(this).data('pick');
        $('#GplFile').val('').trigger('click');
    }).on('click', '[data-remove-file]', function () {
        var fileId = $(this).data('remove-file');
        abp.message.confirm(l('Grants:Plan:RemoveFileConfirm')).then(function (confirmed) {
            if (confirmed) { post('RemoveContractFile', { fileId: fileId }, acceptFiles, 'Grants:ProgramFiles:UploadFailed'); }
        });
    });
    $('#GplFile').on('change', function () {
        if (this.files.length) {
            post('UploadContractFile', { kind: pickedKind, file: this.files[0] }, acceptFiles, 'Grants:ProgramFiles:UploadFailed');
        }
    });

    /* ---------- Excel (yalnız danışman hesabında basılır) ---------- */
    function rowCount() { return model.plan.budgetLines.length + model.plan.workSteps.length + model.plan.tasks.length; }

    function paintExcel() {
        $('#GplExcel').toggleClass('d-none', step !== 2 && step !== 3);
        $('#GplExcelExport').prop('disabled', !rowCount());
    }

    function paintExcelErrors(result) {
        $('#GplExcelErrors').toggleClass('d-none', !result).html(!result ? '' :
            '<p class="mb-1 fw-semibold">' + esc(result.message) + '</p><ul class="mb-0">' + result.errors.map(function (e) {
                var place = e.row ? l('Grants:Plan:Excel:RowLabel', e.sheet, e.row) : e.sheet;
                return '<li>' + (place ? '<span class="fw-semibold">' + esc(place) + ':</span> ' : '') + esc(e.message) + '</li>';
            }).join('') + '</ul>');
        if (result) { $('#GplExcelErrors').trigger('focus'); }
    }

    function importExcel(file) {
        post('ImportPlan', { file: file }, function (result) {
            paintExcelErrors(result.ok ? null : result);
            if (!result.ok) { return; }
            accept(result.contract);
            apya.dirtyGuard.reset($root[0]);
            paint();
            abp.notify.success(result.message);
        }, 'Grants:Plan:Excel:Failed');
    }

    // Dosya sunucudaki taslaktan üretilir: ekrandaki değişiklik önce kaydedilir.
    $('#GplExcelExport').on('click', function () {
        save(step).then(function () {
            paint();
            if (rowCount()) { location.href = '/Grants/File?handler=PlanExcel&id=' + applicationId; }
        }, ignore);
    });
    $('#GplExcelPick').on('click', function () { $('#GplExcelFile').val('').trigger('click'); });
    $('#GplExcelFile').on('change', function () {
        var file = this.files[0];
        if (!file) { return; }
        var plan = model.plan;
        (rowCount() ? abp.message.confirm(l('Grants:Plan:Excel:ReplaceConfirm',
            plan.budgetLines.length, plan.workSteps.length, plan.tasks.length, file.name)) : Promise.resolve(true))
            .then(function (confirmed) { if (confirmed) { importExcel(file); } });
    });

    /* ---------- Satırlar ---------- */
    function cell(label, html, cls) {
        return '<td' + (cls ? ' class="' + cls + '"' : '') + ' data-label="' + esc(l(label)) + '">' + html + '</td>';
    }
    function textField(field, value, label, max) {
        return '<input type="text" class="form-control form-control-sm" data-f="' + field + '" maxlength="' + max + '" aria-label="' +
            esc(l(label)) + '" value="' + esc(value) + '">';
    }
    function moneyField(field, value, label) {
        return '<input type="text" data-money-input min="0" class="form-control form-control-sm apya-numeric" data-f="' + field +
            '" aria-label="' + esc(l(label)) + '" value="' + (value == null ? '' : value) + '">';
    }
    function dateField(field, value, label) {
        return '<input type="date" abp-data-datepicker="false" class="form-control form-control-sm" data-f="' + field + '" aria-label="' +
            esc(l(label)) + '" value="' + day(value) + '">';
    }
    function optionText(text) { return blank(text) ? l('Grants:Plan:Unnamed') : text; }
    function selectField(field, value, label, list) {
        return '<select class="form-select form-select-sm" data-f="' + field + '" aria-label="' + esc(l(label)) + '"><option value="">—</option>' +
            list.map(function (x) {
                return '<option value="' + esc(x.key) + '"' + (x.key === value ? ' selected' : '') + '>' + esc(optionText(x.name)) + '</option>';
            }).join('') + '</select>';
    }
    function rowButton(attr, icon, label) {
        return '<button type="button" class="btn btn-sm btn-link" ' + attr + ' aria-label="' + esc(label) + '" title="' + esc(label) +
            '"><i class="fa ' + icon + '"></i></button>';
    }
    function removeButton(name) {
        return model.canWrite ? rowButton('data-remove', 'fa-trash-can', l('Grants:Plan:RemoveLabel', optionText(name))) : '';
    }

    function paintList(list, bodyId, html) {
        $('#Gpl' + bodyId + 'Empty').toggleClass('d-none', list.length > 0);
        $('#Gpl' + bodyId + 'Table').toggleClass('d-none', list.length === 0);
        $('#Gpl' + bodyId).html(list.map(function (x) {
            return '<tr data-key="' + esc(x.key) + '">' + html(x) + '</tr>';
        }).join(''));
        apya.moneyInput.scan($('#Gpl' + bodyId)[0]);
    }

    /* ---------- Adım 2 · Bütçe ---------- */
    function grantShare(line) {
        if (line.grantAmount != null) { return line.grantAmount; }
        return rate() == null ? null : cents(line.amount * rate() / 100) / 100;
    }

    function lineTotal() { return sum(model.plan.budgetLines, function (x) { return x.amount; }); }

    function paintLineTotals() {
        var lines = model.plan.budgetLines;
        $('#GplLines tr').each(function () {
            var line = find(lines, $(this).attr('data-key'));
            var share = grantShare(line);
            $(this).find('[data-f="grantAmount"]').attr('placeholder', share == null ? '' : apya.moneyInput.format(String(share).replace('.', ',')));
            $(this).find('[data-own]').text(share == null ? '—' : money((line.amount || 0) - share));
        });

        var total = lineTotal();
        var grant = rate() == null && lines.every(function (x) { return x.grantAmount == null; }) ? null : sum(lines, grantShare);
        function row(label, amount, share) {
            return '<tr><td>' + esc(l(label)) + '</td>' +
                cell('Grants:Plan:Col:Total', esc(money(amount)), 'apya-gpl-money apya-numeric') +
                cell('Grants:Plan:Col:Grant', esc(money(share)), 'apya-gpl-money apya-numeric') +
                cell('Grants:Plan:Col:Own', esc(amount == null || share == null ? '—' : money(amount - share)), 'apya-gpl-money apya-numeric') +
                '<td></td></tr>';
        }
        $('#GplLineTotals').html(row('Grants:Plan:LineTotal', total, grant) +
            row('Grants:Plan:ContractTotal', model.totalBudget, model.grantAmount));

        var text = lines.length ? differenceText() : null;
        $('#GplDifference').toggleClass('d-none', !text).find('span').text(text || '');
    }

    function difference() { return model.totalBudget == null ? 0 : (cents(lineTotal()) - cents(model.totalBudget)) / 100; }

    function differenceText() {
        var diff = difference();
        return diff === 0 ? null : l(diff > 0 ? 'Grants:Plan:LinesOver' : 'Grants:Plan:LinesUnder', money(Math.abs(diff)));
    }

    function paintLines() {
        paintList(model.plan.budgetLines, 'Lines', function (x) {
            return cell('Grants:Plan:Col:Line', '<div class="apya-gpl-line" style="--depth:' + x.depth + '">' +
                    textField('name', x.name, 'Grants:Plan:Col:Line', 128) + '</div>') +
                cell('Grants:Plan:Col:Total', moneyField('amount', x.amount || null, 'Grants:Plan:Col:Total'), 'apya-gpl-money') +
                cell('Grants:Plan:Col:Grant', moneyField('grantAmount', x.grantAmount, 'Grants:Plan:Col:Grant'), 'apya-gpl-money') +
                cell('Grants:Plan:Col:Own', '<span data-own></span>', 'apya-gpl-money apya-numeric') +
                '<td class="apya-gpl-row-actions">' + (model.canWrite && x.depth + 1 < maxDepth
                    ? rowButton('data-add-child', 'fa-arrow-turn-up fa-rotate-90', l('Grants:Plan:AddChild', optionText(x.name))) : '') +
                removeButton(x.name) + '</td>';
        });
        paintLineTotals();
    }

    /* ---------- Adım 3 · İş adımları ve görevler ---------- */
    function paintCounts() {
        $('#GplSteps tr').each(function () {
            var key = $(this).attr('data-key');
            $(this).find('[data-count]').text(model.plan.tasks.filter(function (t) { return t.workStepKey === key; }).length);
        });
    }

    function paintWork() {
        paintList(model.plan.workSteps, 'Steps', function (x) {
            return cell('Grants:Plan:Col:Step', textField('name', x.name, 'Grants:Plan:Col:Step', 128)) +
                cell('Grants:Plan:Col:Start', dateField('startDate', x.startDate, 'Grants:Plan:Col:Start')) +
                cell('Grants:Plan:Col:End', dateField('endDate', x.endDate, 'Grants:Plan:Col:End')) +
                cell('Grants:Plan:Col:TaskCount', '<span data-count></span>', 'apya-gpl-count apya-numeric') +
                '<td class="apya-gpl-row-actions">' + removeButton(x.name) + '</td>';
        });
        paintList(model.plan.tasks, 'Tasks', function (x) {
            return cell('Grants:Plan:Col:Task', textField('title', x.title, 'Grants:Plan:Col:Task', 256)) +
                cell('Grants:Plan:Col:Step', selectField('workStepKey', x.workStepKey, 'Grants:Plan:Col:Step', model.plan.workSteps)) +
                cell('Grants:Plan:Col:End', dateField('dueDate', x.dueDate, 'Grants:Plan:Col:End')) +
                cell('Grants:Plan:Col:Line', selectField('budgetLineKey', x.budgetLineKey, 'Grants:Plan:Col:Line', model.plan.budgetLines)) +
                '<td class="apya-gpl-row-actions">' + removeButton(x.title) + '</td>';
        });
        paintCounts();
    }

    var LISTS = { GplLines: 'budgetLines', GplSteps: 'workSteps', GplTasks: 'tasks' };
    function rowOf(el) {
        var list = LISTS[$(el).closest('tbody').attr('id')];
        return { list: list, item: find(model.plan[list], $(el).closest('tr').attr('data-key')) };
    }

    $root.on('input change', 'tr[data-key] [data-f]', function () {
        var row = rowOf(this);
        var field = $(this).data('f');
        var value = valueOf(this);
        row.item[field] = field === 'amount' ? value || 0 : value;

        if (row.list === 'budgetLines') { paintLineTotals(); }
        if (field === 'workStepKey') { paintCounts(); }
        // Görev satırları yeniden çizilmez: odak kaybolurdu. Yalnız seçenekteki ad güncellenir.
        if (row.list === 'workSteps' && field === 'name') {
            $('#GplTasks [data-f="workStepKey"] option').filter(function () { return this.value === row.item.key; }).text(optionText(value));
        }
    });

    function newKey(list) {
        var n = list.length + 1;
        while (find(list, 'n' + n)) { n++; }
        return 'n' + n;
    }

    function repaintStep() {
        (step === 2 ? paintLines : paintWork)();
        paintExcel();
    }
    function focusRow(key) {
        $root.find('tr[data-key]:visible').filter(function () { return $(this).attr('data-key') === key; }).last()
            .find('[data-f]').first().trigger('focus');
    }

    $root.on('click', '[data-add]', function () {
        var name = $(this).data('add');
        var list = model.plan[name];
        var item = { key: newKey(list) };
        if (name === 'budgetLines') { $.extend(item, { name: '', amount: 0, depth: 0, parentKey: null }); }
        // Yeni görev, son görevin iş adımıyla başlar: görevler adım adım girilir.
        if (name === 'tasks' && list.length) { item.workStepKey = list[list.length - 1].workStepKey; }
        list.push(item);
        repaintStep();
        focusRow(item.key);
    }).on('click', '[data-add-child]', function () {
        var lines = model.plan.budgetLines;
        var parent = rowOf(this).item;
        var at = lines.indexOf(parent) + 1;
        while (at < lines.length && lines[at].depth > parent.depth) { at++; }
        var item = { key: newKey(lines), name: '', amount: 0, depth: parent.depth + 1, parentKey: parent.key };
        lines.splice(at, 0, item);
        repaintStep();
        focusRow(item.key);
    }).on('click', '[data-remove]', function () {
        var row = rowOf(this);
        var removed = row.list === 'budgetLines'
            ? [row.item].concat(treeOrder(model.plan.budgetLines, row.item.key, row.item.depth + 1)) : [row.item];
        var keys = removed.map(function (x) { return x.key; });

        (removed.length > 1 ? abp.message.confirm(l('Grants:Plan:RemoveTreeConfirm', removed.length - 1)) : Promise.resolve(true))
            .then(function (confirmed) {
                if (!confirmed) { return; }
                model.plan[row.list] = model.plan[row.list].filter(function (x) { return keys.indexOf(x.key) < 0; });
                // Görev silinmez, yalnız çıkarılan kaleme ya da iş adımına bağı kalkar.
                var link = { budgetLines: 'budgetLineKey', workSteps: 'workStepKey' }[row.list];
                if (link) {
                    model.plan.tasks.forEach(function (t) { if (keys.indexOf(t[link]) >= 0) { t[link] = null; } });
                }
                repaintStep();
                apya.dirtyGuard.refresh($root[0]);
            });
    });

    /* ---------- Adım 4 · Onay ---------- */
    // Onayı durduran eksikler; sunucu da aynı kuralları uygular.
    function problems() {
        var plan = model.plan;
        var out = { 1: [], 2: [], 3: [] };
        if (!model.files.some(function (f) { return f.kind === CONTRACT; })) { out[1].push(l('Grants:Plan:Missing:File')); }
        if (!model.startDate || !model.endDate) { out[1].push(l('Grants:Plan:Missing:Dates')); }
        if (!model.totalBudget) { out[1].push(l('Grants:Plan:Missing:Total')); }
        if (!plan.budgetLines.length) { out[2].push(l('Grants:Plan:Missing:Lines')); }
        if (plan.budgetLines.some(function (x) { return blank(x.name); })) { out[2].push(l('Grants:Plan:Missing:LineName')); }
        if (plan.workSteps.some(function (x) { return blank(x.name); })) { out[3].push(l('Grants:Plan:Missing:StepName')); }
        if (plan.tasks.some(function (x) { return blank(x.title); })) { out[3].push(l('Grants:Plan:Missing:TaskName')); }
        return out;
    }

    function isReady() {
        var p = problems();
        return !p[1].length && !p[2].length && !p[3].length &&
            !blank($('#GplProjectName').val()) && (difference() === 0 || !blank($('#GplReason').val()));
    }

    function paintReview() {
        var p = problems();
        var plan = model.plan;
        var unlinked = plan.tasks.filter(function (t) { return !t.budgetLineKey; }).length;
        function row(target, title, summary, notes) {
            var bad = p[target];
            var lines = bad.map(function (t) { return '<span class="d-block apya-gpl-warn"><i class="fa fa-circle-xmark me-1"></i>' + esc(t) + '</span>'; })
                .concat(notes.filter(Boolean).map(function (t) { return '<span class="d-block apya-gf-hint">' + esc(t) + '</span>'; }));
            if (!bad.length) { lines.unshift('<span class="d-block apya-gpl-ok"><i class="fa fa-circle-check me-1"></i>' + esc(l('Grants:Plan:Complete')) + '</span>'); }
            return '<div class="apya-gf-row"><span><span class="fw-semibold">' + esc(title) + '</span><span class="d-block apya-gf-hint">' +
                esc(summary) + '</span></span><span>' + lines.join('') + '</span>' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" data-go="' + target + '" aria-label="' +
                esc(l('Grants:Plan:EditLabel', title)) + '">' + esc(l('Grants:Plan:Edit')) + '</button></div>';
        }
        var check = grantCheck();
        $('#GplReview').html(
            row(1, l('Grants:Plan:Step:Contract'),
                (shownDay(model.startDate) || '—') + ' – ' + (shownDay(model.endDate) || '—') + ' · ' + money(model.totalBudget),
                [check === null ? null : l(check ? 'Grants:Plan:GrantMatches' : 'Grants:Plan:GrantDiffers', money(model.approvedAmount)),
                    model.currency === 'TRY' ? null : l('Grants:Plan:CurrencyWarning', model.currency)]) +
            row(2, l('Grants:Plan:Step:Budget'), l('Grants:Plan:BudgetSummary', plan.budgetLines.length, money(lineTotal())),
                [plan.budgetLines.length ? differenceText() : null, pendingFiles(BUDGET).length ? l('Grants:Plan:Ai:Pending') : null]) +
            row(3, l('Grants:Plan:Step:Work'), l('Grants:Plan:WorkSummary', plan.workSteps.length, plan.tasks.length),
                [unlinked ? l('Grants:Plan:TasksWithoutLine', unlinked) : null, pendingFiles(WORK).length ? l('Grants:Plan:Ai:Pending') : null]));

        $('#GplReasonBox').toggleClass('d-none', difference() === 0);
        if (!$('#GplProjectName').val()) { $('#GplProjectName').val(model.suggestedProjectName); }
        paintActions();
    }

    $('#GplProjectName, #GplReason').on('input', function () { paintActions(); });

    $('#GplApprove').on('click', function () {
        var name = $('#GplProjectName').val().trim();
        abp.message.confirm(l('Grants:Plan:ApproveConfirm', name)).then(function (confirmed) {
            if (!confirmed) { return; }
            save(STEP_COUNT).then(function () {
                busy(true);
                return service.approve({
                    applicationId: applicationId, projectName: name, differenceReason: $('#GplReason').val().trim() || null,
                    concurrencyStamp: model.concurrencyStamp
                }).then(function () {
                    apya.dirtyGuard.allowUnload();
                    location.reload();
                }, function () { busy(false); });
            }, ignore);
        });
    });

    /* ---------- Çizim ---------- */
    function paintActions() {
        $('#GplBack').toggleClass('d-none', step === 1);
        $('#GplSave').toggleClass('d-none', !model.canWrite);
        $('#GplNext').toggleClass('d-none', step === STEP_COUNT).text(l('Grants:Plan:Next:' + step));
        $('#GplApprove').toggleClass('d-none', step !== STEP_COUNT || !model.canWrite).prop('disabled', step !== STEP_COUNT || !isReady());
    }

    function paint() {
        $root.find('[data-step]').each(function () { $(this).toggleClass('d-none', $(this).data('step') !== step); });
        $root.find('.apya-wiz-step-chip').each(function () {
            var isActive = $(this).data('go') === step;
            $(this).toggleClass('is-active', isActive).attr('aria-current', isActive ? 'step' : null);
        });
        $('#GplFields').prop('disabled', !model.canWrite);
        if (step === 1) { fillTerms(); paintTerms(); paintFiles(); }
        if (step === 2) { paintLines(); }
        if (step === 3) { paintWork(); }
        if (step === 4) { paintReview(); }
        paintAi();
        paintExcel();
        paintActions();
    }

    $root.on('click', '[data-go]', function () { go($(this).data('go')); });
    $('#GplBack').on('click', function () { go(step - 1); });
    $('#GplNext').on('click', function () { go(step + 1); });
    $('#GplSave').on('click', function () {
        save(step).then(function (isSaved) {
            paint();
            if (isSaved) { abp.notify.success(l('Grants:Plan:Saved')); }
        }, ignore);
    });

    function load() {
        $('#GplLoadState').html(apya.loadState.loadingHtml(l('Grants:Plan:Loading')));
        Promise.resolve(service.get(applicationId, { abpHandleError: false })).then(function (dto) {
            accept(dto);
            step = model.currentStep;
            $('#GplLoadState').empty();
            $root.removeClass('d-none');
            paint();
            watchReads();
            // Koruma taslağa bakar: proje adı ve gerekçe onay anının alanlarıdır.
            apya.dirtyGuard.watch($root[0], { snapshot: draft });
        }, function (err) {
            $('#GplLoadState').html(apya.loadState.errorHtml(l('Grants:Plan:LoadFailed'), 'js-grant-plan-retry', err));
        });
    }

    $('#GplLoadState').on('click', '.js-grant-plan-retry', load);
    load();
});
