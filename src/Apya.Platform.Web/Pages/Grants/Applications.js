$(function () {
    var hostSvc = apya.platform.grants.grantApplicationHost;
    var fileSvc = apya.platform.grants.grantFile;
    var pipelineSvc = apya.platform.grants.grantPipeline;

    var l = abp.localization.getResource('Platform');

    // Aşama ve dilim: adlar sunucudan (GrantStatusCatalog → _StatusMap), etiketler
    // yerelleştirmeden. Eskiden ikisi de elle Türkçe yazılıydı ve "Ödeme" aşaması
    // "ai" tonundaydı — o ton platformda yapay zekâ yüzeylerine ayrılmış.
    var trancheStatusLabels = apyaGrantStatus.tranche.keys.map(function (k) { return l('Grants:Tranche:' + k); });

    var advanceModal = new bootstrap.Modal(document.getElementById('AdvanceStageModal'));
    var assignModal = new bootstrap.Modal(document.getElementById('AssignModal'));
    var trancheModal = new bootstrap.Modal(document.getElementById('TrancheModal'));
    var milestoneModal = new bootstrap.Modal(document.getElementById('MilestoneModal'));

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    // Onaylanan tutar ve dilimler programın para birimindedir.
    function money(v, currency) { return v != null ? Math.round(v).toLocaleString('tr-TR') + ' ' + apya.money.symbol(currency) : '—'; }
    function fmtDate(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : '—'; }

    var apps = {};
    var consultants = null;   // null = atamalar yüklenemedi; düğme çizilmez
    var assignments = {};

    function assignButton(i) {
        if (!consultants) { return ''; }
        var current = assignments[i.applicationId];
        var label = current ? l('Grants:DetailHost:Consultant', current.userName) : l('Grants:Pipeline:Assign');
        return '<button type="button" class="btn btn-sm btn-link p-0 text-start apya-assign-btn" aria-label="' +
            esc(i.firmName + ' · ' + label) + '"><i class="fa ' + (current ? 'fa-user' : 'fa-user-plus') +
            ' me-1" aria-hidden="true"></i>' + esc(label) + '</button>';
    }

    function trancheRow(a, t) {
        return '<div class="d-flex align-items-center justify-content-between gap-2 py-1 border-top small" data-tranche-id="' + t.id + '">' +
            '<span>#' + t.sequenceNo + ' · ' + money(t.amount, a.currency) + ' · <span class="apya-chip apya-chip-neutral">' + trancheStatusLabels[t.status] + '</span> · ' + fmtDate(t.dueDate) + '</span>' +
            '<span class="apya-touch-actions"><button type="button" class="btn btn-sm btn-link apya-tranche-edit" title="Düzenle" aria-label="Dilimi düzenle"><i class="fa fa-pen"></i></button>' +
            '<button type="button" class="btn btn-sm btn-link text-danger apya-tranche-del" title="Sil" aria-label="Dilimi sil"><i class="fa fa-trash"></i></button></span>' +
            '</div>';
    }
    function milestoneRow(a, m) {
        var tone = m.isCompleted ? 'positive' : 'neutral';
        return '<div class="d-flex align-items-center justify-content-between gap-2 py-1 border-top small" data-milestone-id="' + m.id + '">' +
            '<span>' + esc(m.title) + ' · <span class="apya-chip apya-chip-' + tone + '">' + (m.isCompleted ? 'Tamamlandı' : 'Bekliyor') + '</span> · ' + fmtDate(m.dueDate) + '</span>' +
            '<span class="apya-touch-actions"><button type="button" class="btn btn-sm btn-link apya-milestone-edit" title="Düzenle" aria-label="Kilometre taşını düzenle"><i class="fa fa-pen"></i></button>' +
            '<button type="button" class="btn btn-sm btn-link text-danger apya-milestone-del" title="Sil" aria-label="Kilometre taşını sil"><i class="fa fa-trash"></i></button></span>' +
            '</div>';
    }

    // Satırın ortak bölümü (aşama, sıradaki iş, son tarih) GrantFileList.js'tedir. Dilim ve kilometre
    // taşı yalnız başvuru kaydı olan dosyada vardır; ilgi aşamasındaki satır düğmesizdir.
    var list = window.apyaGrantFileList(function (i) {
        var a = apps[i.applicationId];
        if (!a) { return {}; }
        return {
            amount: a.approvedAmount != null ? money(a.approvedAmount, a.currency) : null,
            strong: true,
            badge: assignButton(i),
            actions: '<button type="button" class="btn btn-sm btn-link apya-toggle-detail" aria-expanded="false">Detay ' +
                '<i class="fa fa-chevron-down apya-expand-chevron ms-1" aria-hidden="true"></i></button>',
            panel:
                '<div class="apya-gfl-panel apya-detail-panel d-none">' +
                '  <div class="row g-3">' +
                '    <div class="col-md-6">' +
                '      <div class="d-flex justify-content-between align-items-center mb-1"><span class="fw-semibold small">Tahsilat Dilimleri</span>' +
                '        <button type="button" class="btn btn-sm btn-link apya-tranche-add">+ Dilim Ekle</button></div>' +
                '      <div class="apya-tranche-list"></div>' +
                '    </div>' +
                '    <div class="col-md-6">' +
                '      <div class="d-flex justify-content-between align-items-center mb-1"><span class="fw-semibold small">Kilometre Taşları</span>' +
                '        <button type="button" class="btn btn-sm btn-link apya-milestone-add">+ Kilometre Taşı Ekle</button></div>' +
                '      <div class="apya-milestone-list"></div>' +
                '    </div>' +
                '  </div>' +
                '</div>'
        };
    });

    function appOf($row) { return apps[$row.data('id')]; }

    function renderDetail($row, a) {
        var $t = $row.find('.apya-tranche-list').empty();
        (a.tranches || []).forEach(function (t) { $t.append(trancheRow(a, t)); });
        if (!(a.tranches || []).length) { $t.append('<div class="text-muted small py-1">Dilim yok.</div>'); }
        var $m = $row.find('.apya-milestone-list').empty();
        (a.milestones || []).forEach(function (m) { $m.append(milestoneRow(a, m)); });
        if (!(a.milestones || []).length) { $m.append('<div class="text-muted small py-1">Kilometre taşı yok.</div>'); }
    }

    // Beş eylemden sonra yeniden yüklenir: yalnız son istek çizer. Yükleme hatası ABP penceresi
    // değil satır içi kart (Faz 4 kararı 2).
    var nextList = apya.latest();

    function loadList() {
        var isLatest = nextList();
        return Promise.all([
            Promise.resolve(hostSvc.getList({ abpHandleError: false })),
            Promise.resolve(fileSvc.getList({ abpHandleError: false })),
            // Atamalar düşerse liste yine açılır, yalnız danışman düğmesi çıkmaz.
            Promise.resolve(pipelineSvc.getAssignments({ abpHandleError: false })).then(null, function () { return null; })
        ]).then(function (results) {
            if (!isLatest()) { return; }
            apps = {};
            results[0].forEach(function (a) { apps[a.id] = a; });
            assignments = {};
            consultants = results[2] && results[2].consultants;
            ((results[2] && results[2].assignments) || []).forEach(function (a) { assignments[a.applicationId] = a; });
            list.paint(results[1]);
        }, function (err) {
            if (!isLatest()) { return; }
            list.fail(apya.loadState.errorHtml(l('Grants:Applications:LoadFailed'), 'js-apps-retry', err));
        });
    }

    $('#AppList').on('click', '.js-apps-retry', function () {
        $(this).prop('disabled', true);
        loadList();
    });

    $('#AppList').on('click', '.apya-toggle-detail', function (e) {
        e.preventDefault();
        var $row = $(this).closest('.apya-gfl-item');
        var $panel = $row.find('.apya-detail-panel');
        var opening = $panel.hasClass('d-none');
        $panel.toggleClass('d-none', !opening);
        $(this).attr('aria-expanded', opening).find('.apya-expand-chevron').toggleClass('is-open', opening);
        if (opening) { renderDetail($row, appOf($row)); }
    });

    // ---------- Aşama İlerlet (K21: satırdaki düğmesi kaldırıldı) ----------
    $('#AppList').on('click', '.apya-advance-btn', function () {
        var a = appOf($(this).closest('.apya-gfl-item'));
        $('#StageAppId').val(a.id);
        $('#StageSelect').val(a.stage);
        apya.moneyInput.setValue($('#StageApprovedAmount')[0], a.approvedAmount);
        advanceModal.show();
    });
    $('#AdvanceStageForm').on('submit', function (e) {
        e.preventDefault();
        var approvedAmount = apya.moneyInput.getValue($('#StageApprovedAmount')[0]);
        hostSvc.advanceStage({
            applicationId: $('#StageAppId').val(),
            stage: parseInt($('#StageSelect').val(), 10),
            approvedAmount: approvedAmount
        }).then(function () {
            advanceModal.hide();
            abp.notify.success('Aşama güncellendi.');
            loadList();
        });
    });

    // ---------- Danışman ata ----------
    $('#AppList').on('click', '.apya-assign-btn', function () {
        var a = appOf($(this).closest('.apya-gfl-item'));
        var current = assignments[a.id];
        var $select = $('#AssignSelect').empty()
            .append($('<option>').val('').text(l('Grants:Dispatch:ConsultantNone')));
        consultants.forEach(function (u) {
            $select.append($('<option>').val(u.userId)
                .text(u.name + ' · ' + l('Grants:File:List:ConsultantLoad', u.assignedCount)));
        });
        // Pasife alınmış danışman listede yoktur; seçili görünmezse kaydetmek atamayı sessizce silerdi.
        if (current && !consultants.some(function (u) { return u.userId === current.userId; })) {
            $select.append($('<option>').val(current.userId).text(current.userName));
        }
        $select.val(current ? current.userId : '');
        $('#AssignAppId').val(a.id);
        $('#AssignFile').text([a.tenantName, a.grantName, a.period].filter(Boolean).join(' · '));
        assignModal.show();
    });
    $('#AssignForm').on('submit', function (e) {
        e.preventDefault();
        var id = $('#AssignAppId').val();
        var userId = $('#AssignSelect').val() || null;
        var current = assignments[id];
        // Değişiklik yoksa süreç akışına boş kayıt düşmesin.
        if (userId === (current ? current.userId : null)) { assignModal.hide(); return; }
        var $submit = $(this).find('[type=submit]').prop('disabled', true);
        pipelineSvc.assign({ applicationId: id, userId: userId }).then(function () {
            assignModal.hide();
            abp.notify.success(l(userId ? 'Grants:Pipeline:Assigned' : 'Grants:Pipeline:Unassigned'));
            loadList();
        }).always(function () { $submit.prop('disabled', false); });
    });

    // ---------- Dilim ----------
    $('#AppList').on('click', '.apya-tranche-add', function () {
        var $row = $(this).closest('.apya-gfl-item');
        var a = appOf($row);
        $('#TrancheForm')[0].reset();
        $('#TrancheId').val('');
        $('#TrancheAppId').val(a.id);
        $('#TrancheSeq').val(((a.tranches || []).length) + 1);
        $('#TrancheCurrency').text(apya.money.symbol(a.currency));
        $('#TrancheModalTitle').text('Yeni Dilim');
        trancheModal.show();
    });
    $('#AppList').on('click', '.apya-tranche-edit', function () {
        var $row = $(this).closest('.apya-gfl-item');
        var a = appOf($row);
        var trancheId = $(this).closest('[data-tranche-id]').data('tranche-id');
        var t = (a.tranches || []).filter(function (x) { return x.id === trancheId; })[0];
        $('#TrancheId').val(t.id);
        $('#TrancheAppId').val(a.id);
        $('#TrancheSeq').val(t.sequenceNo);
        apya.moneyInput.setValue($('#TrancheAmount')[0], t.amount);
        $('#TrancheStatus').val(t.status);
        $('#TrancheDueDate').val(t.dueDate ? t.dueDate.substring(0, 10) : '');
        $('#TrancheCurrency').text(apya.money.symbol(a.currency));
        $('#TrancheModalTitle').text('Dilim Düzenle');
        trancheModal.show();
    });
    $('#TrancheForm').on('submit', function (e) {
        e.preventDefault();
        var dto = {
            sequenceNo: parseInt($('#TrancheSeq').val(), 10),
            amount: apya.moneyInput.getValue($('#TrancheAmount')[0]),
            status: parseInt($('#TrancheStatus').val(), 10),
            dueDate: $('#TrancheDueDate').val() || null
        };
        var id = $('#TrancheId').val();
        var op = id ? hostSvc.updateTranche(id, dto) : hostSvc.addTranche($('#TrancheAppId').val(), dto);
        op.then(function () {
            trancheModal.hide();
            abp.notify.success('Dilim kaydedildi.');
            loadList();
        });
    });
    $('#AppList').on('click', '.apya-tranche-del', function () {
        var trancheId = $(this).closest('[data-tranche-id]').data('tranche-id');
        Swal.fire({
            title: 'Dilim Silinecek', icon: 'warning', showCancelButton: true,
            confirmButtonText: 'Evet, Sil', cancelButtonText: 'İptal', confirmButtonColor: '#dc3545'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            hostSvc.deleteTranche(trancheId).then(function () {
                abp.notify.success('Dilim silindi.');
                loadList();
            });
        });
    });

    // ---------- Milestone ----------
    $('#AppList').on('click', '.apya-milestone-add', function () {
        var $row = $(this).closest('.apya-gfl-item');
        var a = appOf($row);
        $('#MilestoneForm')[0].reset();
        $('#MilestoneId').val('');
        $('#MilestoneAppId').val(a.id);
        $('#MilestoneModalTitle').text('Yeni Kilometre Taşı');
        milestoneModal.show();
    });
    $('#AppList').on('click', '.apya-milestone-edit', function () {
        var $row = $(this).closest('.apya-gfl-item');
        var a = appOf($row);
        var milestoneId = $(this).closest('[data-milestone-id]').data('milestone-id');
        var m = (a.milestones || []).filter(function (x) { return x.id === milestoneId; })[0];
        $('#MilestoneId').val(m.id);
        $('#MilestoneAppId').val(a.id);
        $('#MilestoneTitle').val(m.title);
        $('#MilestoneDueDate').val(m.dueDate ? m.dueDate.substring(0, 10) : '');
        $('#MilestoneCompleted').prop('checked', m.isCompleted);
        $('#MilestoneModalTitle').text('Kilometre Taşını Düzenle');
        milestoneModal.show();
    });
    $('#MilestoneForm').on('submit', function (e) {
        e.preventDefault();
        var dto = {
            title: $('#MilestoneTitle').val().trim(),
            dueDate: $('#MilestoneDueDate').val() || null,
            isCompleted: $('#MilestoneCompleted').is(':checked')
        };
        var id = $('#MilestoneId').val();
        var op = id ? hostSvc.updateMilestone(id, dto) : hostSvc.addMilestone($('#MilestoneAppId').val(), dto);
        op.then(function () {
            milestoneModal.hide();
            abp.notify.success('Kilometre taşı kaydedildi.');
            loadList();
        });
    });
    $('#AppList').on('click', '.apya-milestone-del', function () {
        var milestoneId = $(this).closest('[data-milestone-id]').data('milestone-id');
        Swal.fire({
            title: 'Kilometre Taşı Silinecek', icon: 'warning', showCancelButton: true,
            confirmButtonText: 'Evet, Sil', cancelButtonText: 'İptal', confirmButtonColor: '#dc3545'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            hostSvc.deleteMilestone(milestoneId).then(function () {
                abp.notify.success('Kilometre taşı silindi.');
                loadList();
            });
        });
    });

    loadList();
});
