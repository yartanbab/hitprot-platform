$(function () {
    var service = apya.platform.grants.grantApplicationDocument;
    var l = abp.localization.getResource('Platform');
    var appId = $('.apya-page').data('application-id');

    // Enum sıraları sunucudakiyle birebir.
    // Enum adları ve rozet tonları sunucudan gelir (GrantStatusCatalog → _StatusMap).
    var statusKeys = apyaGrantStatus.document.keys;
    var statusTone = apyaGrantStatus.document.tones;
    var partyKeys = ['Firma', 'Danisman', 'Ortak', 'Kurum'];

    var model = null;
    var filter = 'all';
    var selectedId = null;
    // Yükleme ve onay sonrası yeniden yüklenir: yalnız son istek çizer.
    var nextLoad = apya.latest();

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    function size(bytes) {
        if (!bytes) { return ''; }
        var kb = bytes / 1024;
        return kb < 1024 ? Math.round(kb) + ' KB' : (kb / 1024).toFixed(1) + ' MB';
    }
    function date(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : ''; }

    // Yükleme ön kontrolü (ıslak imza/kaşe, e-imza, boş alan) — sunucu uyarı adlarını verir.
    function preCheckTexts(v) {
        return ((v && v.preCheckWarnings) || []).map(function (w) {
            return l('Grants:Documents:PreCheck:' + w, v.emptyFieldCount);
        });
    }
    function preCheckHtml(v) {
        return preCheckTexts(v).map(function (t) {
            return '<span class="apya-doc-note d-block"><i class="fa fa-triangle-exclamation me-1"></i>' + esc(t) + '</span>';
        }).join('');
    }

    // Dosya adı pencerede açılır (GrantFileViewer.js).
    function fileLink(v, css) {
        return '<a data-file-view data-version-id="' + v.id + '" class="' + css + '" href="/Grants/Documents?handler=Download&versionId=' +
            v.id + '&inline=true">' + esc(v.originalFileName) + '</a>';
    }

    // Başvuru gönderilmiş (sonradan eklenen ek evrak hariç) ya da görüntüleyenin yazma izni yok.
    function isLocked(d) { return (!!model.isReadOnly && !d.addedAfterSubmission) || model.canWrite === false; }
    function canReview(d) { return model.canReview && !isLocked(d) && d.latestVersionNo > 0 && d.status !== 2; }

    function tagsHtml(d) {
        var tags = [];
        if (d.obligation !== 0) { tags.push(['neutral', 'Grants:Documents:Optional']); }
        if (d.requiresESignature) { tags.push(['accent', 'Grants:Documents:NeedsESignature']); }
        if (d.requiresWetSignature) { tags.push(['accent', 'Grants:Documents:NeedsWetSignature']); }
        if (d.requiresStamp) { tags.push(['accent', 'Grants:Documents:NeedsStamp']); }
        if (!tags.length) { return ''; }
        return '<span class="apya-doc-tags">' + tags.map(function (t) {
            return '<span class="apya-chip apya-chip-' + t[0] + '">' + esc(l(t[1])) + '</span>';
        }).join('') + '</span>';
    }

    // ---------- Süzgeç ----------
    $('.apya-choice-row').on('click', '.apya-choice', function () {
        // Yükleme düştüyse süzülecek model yok (hata kartı kalır).
        if (!model) { return; }
        $('.apya-choice-row .apya-choice').removeClass('is-on');
        $(this).addClass('is-on');
        filter = $(this).data('filter');
        paintRows();
    });

    // ---------- Satır ----------
    function documentRow(d) {
        var icon = d.status === 2 ? 'fa-circle-check text-success'
            : d.status === 3 ? 'fa-circle-xmark text-danger'
            : d.status === 1 ? 'fa-clock text-warning'
            : 'fa-circle-dot text-muted';

        var actions = '';
        if (!isLocked(d)) {
            actions += '<button type="button" class="btn btn-sm btn-outline-secondary apya-doc-upload" ' +
                'data-id="' + d.id + '" title="' + esc(l('Grants:Documents:Upload')) + '">' +
                '<i class="fa fa-upload"></i></button>';
        }
        if (d.latestVersion) {
            actions += '<a class="btn btn-sm btn-outline-secondary" title="' + esc(l('Grants:Documents:Download')) +
                '" href="?handler=Download&versionId=' + d.latestVersion.id + '"><i class="fa fa-download"></i></a>';
        }
        if (canReview(d)) {
            actions += '<button type="button" class="btn btn-sm btn-outline-success apya-doc-approve" data-id="' + d.id +
                '" title="' + esc(l('Grants:Documents:Approve')) + '"><i class="fa fa-check"></i></button>' +
                '<button type="button" class="btn btn-sm btn-outline-warning apya-doc-revise" data-id="' + d.id +
                '" title="' + esc(l('Grants:Documents:RequestRevision')) + '"><i class="fa fa-rotate-left"></i></button>';
        }

        return '<div class="apya-doc-row' + (d.id === selectedId ? ' is-selected' : '') + '" data-id="' + d.id + '">' +
            '<span><i class="fa ' + icon + '"></i></span>' +
            '<span class="apya-doc-name">' +
            '<span class="apya-doc-name-text">' + esc(d.name) + '</span>' +
            // Etiketler adın dışında: ad tek satırda kesildiğinde onlar da kesiliyordu
            // (katalogdaki evrak adları uzun; "ıslak imza / kaşe" hiç görünmüyordu).
            tagsHtml(d) +
            (d.latestVersion
                ? '<span class="apya-doc-file">' + fileLink(d.latestVersion, '') + ' · ' +
                  size(d.latestVersion.sizeBytes) + '</span>'
                : '') +
            // Onaylanmış evrakta uyarı gürültüdür: danışman bakıp kabul etmiş.
            (d.status !== 2 ? preCheckHtml(d.latestVersion) : '') +
            (d.reviewNote ? '<span class="apya-doc-note">' + esc(d.reviewNote) + '</span>' : '') +
            '</span>' +
            '<span class="apya-cat-sub" data-label="' + esc(l('Grants:Documents:Col:Party')) + '">' +
            esc(l('Grants:Party:' + partyKeys[d.uploaderParty])) + '</span>' +
            '<span><span class="apya-chip apya-chip-' + statusTone[d.status] + '">' +
            esc(l('Grants:DocStatus:' + statusKeys[d.status])) + '</span></span>' +
            '<span class="apya-doc-version" data-label="' + esc(l('Grants:Documents:Col:Version')) + '">' +
            (d.latestVersionNo > 0 ? 'v' + d.latestVersionNo : '—') + '</span>' +
            '<span class="apya-doc-actions">' + actions + '</span>' +
            '</div>';
    }

    function visibleDocuments() {
        var all = model.documents || [];
        return filter === 'mine' ? all.filter(function (d) { return d.isOnViewer; }) : all;
    }

    // Gönderilmiş başvuruda iki küme: önce yüklenebilen ek evrak, sonra kilitli başvuru evrakı.
    function groupHtml(key, icon, rows) {
        if (!rows.length) { return ''; }
        return '<div class="apya-doc-group"><span class="fw-semibold"><i class="fa ' + icon + ' me-1"></i>' +
            esc(l('Grants:Documents:Group:' + key)) + '</span>' +
            '<span class="apya-doc-hint">' + esc(l('Grants:Documents:Group:' + key + 'Hint')) + '</span></div>' +
            rows.map(documentRow).join('');
    }

    function rowsHtml(rows) {
        if (!model.isReadOnly) { return rows.map(documentRow).join(''); }
        return groupHtml('Additional', 'fa-folder-plus', rows.filter(function (d) { return d.addedAfterSubmission; })) +
            groupHtml('Submitted', 'fa-lock', rows.filter(function (d) { return !d.addedAfterSubmission; }));
    }

    function paintRows() {
        var rows = visibleDocuments();
        $('#DocumentRows').removeClass('apya-skel-rows').html(rowsHtml(rows));
        $('#DocumentEmpty').toggleClass('d-none', rows.length > 0);
    }

    // ---------- Sürüm geçmişi ----------
    $('#DocumentRows').on('click', '.apya-doc-row', function (e) {
        if ($(e.target).closest('button, a').length) { return; }
        selectedId = $(this).data('id');
        paintRows();
        paintHistory();
    });

    function paintHistory() {
        var doc = (model.documents || []).filter(function (d) { return d.id === selectedId; })[0];
        if (!doc) {
            $('#HistoryTitle').text('');
            $('#HistoryList').html('<div class="apya-doc-hint">' + esc(l('Grants:Documents:HistoryHint')) + '</div>');
            return;
        }

        $('#HistoryTitle').text(doc.name);
        $('#HistoryList').html(doc.versions.length
            ? doc.versions.map(function (v, i) {
                return '<div class="apya-doc-history">' +
                    '<span class="apya-doc-history-no">v' + v.versionNo + '</span>' +
                    '<span class="flex-fill">' + fileLink(v, '') + (v.note ? '<br />' + esc(v.note) : '') +
                    '<br /><span class="apya-doc-history-meta">' + esc(date(v.creationTime)) + ' · ' +
                    esc(v.uploaderName) + (i === 0 ? ' · ' + esc(l('Grants:Documents:Current')) : '') +
                    '</span>' + preCheckHtml(v) + '</span>' +
                    '<a class="btn btn-sm btn-outline-secondary" href="?handler=Download&versionId=' + v.id + '">' +
                    '<i class="fa fa-download"></i></a></div>';
            }).join('')
            : '<div class="apya-doc-hint">' + esc(l('Grants:Documents:NoVersion')) + '</div>');
    }

    // ---------- Yükleme ----------
    // Dosya seçici gizli formda; satırdaki düğme onu açar. Yükleme sayfa
    // işleyicisine gider (dosya baytları AppService'e girmez).
    $('#DocumentRows').on('click', '.apya-doc-upload', function () {
        $('#UploadDocumentId').val($(this).data('id'));
        $('#UploadFile').val('').trigger('click');
    });

    $('#UploadFile').on('change', function () {
        if (!this.files || !this.files.length) { return; }

        var form = new FormData();
        form.append('documentId', $('#UploadDocumentId').val());
        form.append('file', this.files[0]);
        form.append('__RequestVerificationToken', $('input[name="__RequestVerificationToken"]').val());

        $.ajax({
            url: '?handler=Upload',
            type: 'POST',
            data: form,
            processData: false,
            contentType: false
        }).done(function (r) {
            var warnings = preCheckTexts(r);
            if (warnings.length) {
                abp.message.warn(warnings.join(' ') + ' ' + l('Grants:Documents:PreCheck:Hint'),
                    l('Grants:Documents:PreCheck:Title'));
            } else {
                abp.notify.success(l('Grants:Documents:Uploaded'));
            }
            load();
        }).fail(function (x) {
            // Ham gövde (JSON zarfı / HTML) basılmaz; oturum hatasında merkezi pencere (null).
            var m = apya.ajaxErrors.message(x, l('Grants:Documents:UploadFailed'));
            if (m) { abp.message.error(m); }
        });
    });

    // ---------- İnceleme ----------
    $('#DocumentRows').on('click', '.apya-doc-approve', function () {
        service.approve({ documentId: $(this).data('id') }).then(function (dto) {
            model = dto; paint();
            abp.notify.success(l('Grants:Documents:Approved'));
        });
    });

    $('#DocumentRows').on('click', '.apya-doc-revise', function () {
        var id = $(this).data('id');
        abp.message.prompt(l('Grants:Documents:RevisionPrompt')).then(function (note) {
            if (!note) { return; }
            service.requestRevision({ documentId: id, note: note }).then(function (dto) {
                model = dto; paint();
                abp.notify.success(l('Grants:Documents:RevisionRequested'));
            });
        });
    });

    // Pencerede inceleme: danışman belgeyi okurken karar verir, sıradaki incelenecek evrak açılır.
    // Karar en yeni sürüme verilir; eski sürüm açıkken düğme çıkmaz.
    $(document).on('apya:file-view', function (e, link, $actions) {
        var id = $(link).data('version-id');
        var doc = ((model && model.documents) || []).filter(function (d) { return d.latestVersion && d.latestVersion.id === id; })[0];
        if (!doc) { return; }
        $('#FileViewerMeta').text(doc.name + ' · v' + doc.latestVersionNo);
        if (!canReview(doc)) { return; }

        var $note = $('<textarea class="form-control apya-fv-note d-none" rows="2" maxlength="512">')
            .attr({ 'aria-label': l('Grants:Documents:RevisionPrompt'), placeholder: l('Grants:Documents:RevisionPrompt') });
        var $revise = $('<button type="button" class="btn btn-outline-warning">').text(l('Grants:Documents:RequestRevision'));
        var $approve = $('<button type="button" class="btn btn-primary">').text(l('Grants:Documents:Approve'));

        function decide(request, done) {
            $revise.add($approve).prop('disabled', true);
            request.then(function (dto) {
                model = dto; paint();
                abp.notify.success(l(done));
                openNext(doc.id);
            }, function () { $revise.add($approve).prop('disabled', false); });
        }

        $approve.on('click', function () { decide(service.approve({ documentId: doc.id }), 'Grants:Documents:Approved'); });
        // İlk tık not alanını açar, ikincisi gönderir: notsuz revizyon isteği firmaya bir şey söylemez.
        $revise.on('click', function () {
            var note = ($note.val() || '').trim();
            if (!note) { $note.removeClass('d-none').trigger('focus'); return; }
            decide(service.requestRevision({ documentId: doc.id, note: note }), 'Grants:Documents:RevisionRequested');
        });
        $actions.append($('<div class="apya-fv-review">').append($note, $revise, $approve)).removeClass('d-none');
    });

    function openNext(currentId) {
        var next = model.documents.filter(function (d) { return d.id !== currentId && d.status === 1 && canReview(d); })[0];
        if (next) { apyaFileViewer.open($(fileLink(next.latestVersion, ''))[0]); } else { apyaFileViewer.close(); }
    }

    // ---------- Evrak ekle / hatırlat ----------
    $('#AddDocBtn').on('click', function () {
        // Gönderilmiş başvuruda yumuşak uyarı: ekleme açık, ama gönderilen pakete girmez.
        abp.message.prompt(l(model.isReadOnly ? 'Grants:Documents:AddAdditionalPrompt' : 'Grants:Documents:AddPrompt')).then(function (name) {
            if (!name) { return; }
            service.add({
                applicationId: appId,
                name: name,
                // Ekleyen taraf sorumluluğu da üstlenir; karşı tarafa iş yazmak
                // için evrakın sahibi ayrıca değiştirilmeli (2d).
                uploaderParty: model.viewerRole
            }).then(function (dto) { model = dto; paint(); });
        });
    });

    $('#RemindBtn').on('click', function () {
        service.sendReminder(appId).then(function (r) {
            if (r.missingCount === 0) {
                abp.message.info(l('Grants:Documents:NothingMissing'));
                return;
            }
            abp.notify.success(l('Grants:Documents:ReminderSent', r.missingCount, r.notifiedUserCount));
        });
    });

    // ---------- Paket ----------
    $('#CreatePackageBtn').on('click', function () {
        if (!model.hasPackage) { createPackage(); return; }
        // Elle yüklenmiş başvuru dosyası olabilir; paket onun yerine geçer.
        abp.message.confirm(l('Grants:Documents:PackageReplaceConfirm')).then(function (confirmed) {
            if (confirmed) { createPackage(); }
        });
    });

    function createPackage() {
        var $btn = $('#CreatePackageBtn').prop('disabled', true);
        $.ajax({
            url: '?handler=CreatePackage',
            type: 'POST',
            data: {
                applicationId: appId,
                __RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val()
            }
        }).done(function (r) {
            abp.notify.success(l('Grants:Documents:PackageCreated', r.entryCount));
            load();
        }).fail(function (x) {
            var m = apya.ajaxErrors.message(x, l('Grants:Documents:PackageFailed'));
            if (m) { abp.message.error(m); }
        }).always(function () { $btn.prop('disabled', false); });
    }

    // ---------- Çizim ----------
    function paint() {
        $('#KpiTotal').text(model.totalCount);
        $('#KpiApproved').text(model.approvedCount);
        $('#KpiOnYou').text(model.waitingOnViewerCount);
        $('#KpiOnOther').text(model.waitingOnOtherCount);
        $('#KpiReady').text('%' + model.readyPercent);
        $('#ReadyBar').css('width', model.readyPercent + '%');
        $('#KpiReadySub').text(model.mandatoryApprovedCount + ' / ' + model.mandatoryCount);

        paintRows();
        paintHistory();

        $('#ESignList').html((model.eSignatureItems || []).length
            ? model.eSignatureItems.map(function (e) {
                return '<div class="apya-doc-history"><i class="fa fa-signature mt-1"></i>' +
                    '<span class="flex-fill">' + esc(e.name) +
                    '<br /><span class="apya-doc-history-meta">' +
                    esc(l('Grants:DocStatus:' + statusKeys[e.status])) + '</span></span></div>';
            }).join('')
            : '<div class="apya-doc-hint">' + esc(l('Grants:Documents:NoESignature')) + '</div>');

        var missing = model.mandatoryCount - model.mandatoryApprovedCount;
        $('#PackageReady').text(l('Grants:Documents:PackageReady',
            model.mandatoryApprovedCount, model.mandatoryCount));
        $('#PackageWarning').toggleClass('d-none', missing <= 0);
        $('#PackageWarningText').text(l('Grants:Documents:PackageMissing', missing));
        $('#CreatePackageBtn').prop('disabled', model.approvedCount === 0 || model.canWrite === false);
        $('#DownloadPackageBtn, #PackageFileLink').toggleClass('d-none', !model.hasPackage);

        $('#LastActivity').text(model.lastActivityAt
            ? l('Grants:Documents:LastActivity', date(model.lastActivityAt)) : '');
        var writeLocked = !!model.isReadOnly || model.canWrite === false;
        $('#RemindBtn').toggleClass('d-none', writeLocked);
        // Gönderimden sonra da açık: kurum ek belge isteyebilir.
        $('#AddDocBtn').toggleClass('d-none', model.canWrite === false);
        $('#AddDocText').text(l(model.isReadOnly ? 'Grants:Documents:AddAdditional' : 'Grants:Documents:Add'));
    }

    // İlk yükleme düşerse satır içi kart + Tekrar dene, ABP penceresi açılmaz (Faz 4 kararı 2).
    // Veri ekrandayken (yükleme/onay sonrası) yenileme düşerse ekran korunur: kart basılmaz,
    // tek kanal ABP penceresidir. Veri gelmeden evrak ekle / hatırlat / paket kapalı kalır.
    function load() {
        var isLatest = nextLoad();
        var initial = !model;
        return Promise.resolve(service.get(appId, { abpHandleError: !initial })).then(function (dto) {
            if (!isLatest()) { return; }
            model = dto;
            paint();
        }, function (err) {
            if (!isLatest() || !initial || model) { return; }
            $('#DocumentRows').removeClass('apya-skel-rows')
                .html(apya.loadState.errorHtml(l('Grants:Documents:LoadFailed'), 'js-docs-retry', err));
            $('#DocumentEmpty').addClass('d-none');
            $('#KpiTotal, #KpiApproved, #KpiOnYou, #KpiOnOther, #KpiReady').text('—');
            $('#AddDocBtn, #RemindBtn').addClass('d-none');
            $('#CreatePackageBtn').prop('disabled', true);
        });
    }

    $('#DocumentRows').on('click', '.js-docs-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    load();
});
