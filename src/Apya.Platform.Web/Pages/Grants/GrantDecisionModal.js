/* Kurum kararı penceresi (_GrantDecisionModal). Firma ve danışman aynı pencereyi kullanır.
   model = GrantAppealConsoleDto; kayıt sonrası güncel model onSaved'e verilir. */
window.apyaGrantDecision = function (appId, onSaved) {
    var l = abp.localization.getResource('Platform');
    var REJECTED = apyaGrantStatus.decision.keys.indexOf('Reddedildi');
    var modal = new bootstrap.Modal(document.getElementById('DecisionModal'));
    var amount = document.getElementById('DecisionAmount');

    function pad(n) { return ('0' + n).slice(-2); }
    // toISOString() TZ+03'te günü bir geri kaydırır; <input type=date> için gün elle kurulur.
    function today() { var d = new Date(); return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()); }
    function day(v) { return v ? String(v).substring(0, 10) : ''; }

    // Number('') 0'dır, 0 da "Reddedildi" — boş seçim ayrıca denetlenir.
    function selectedOutcome() {
        var v = $('#DecisionOutcome').val();
        return v === '' || v == null ? null : Number(v);
    }

    function toggleFields() {
        var outcome = selectedOutcome();
        $('#DecisionAppealField').toggleClass('d-none', outcome !== REJECTED);
        $('#DecisionAmountField').toggleClass('d-none', outcome === null || outcome === REJECTED);
    }

    $('#DecisionOutcome').on('change', toggleFields);

    $('#DecisionForm').on('submit', function (e) {
        e.preventDefault();
        var outcome = selectedOutcome();
        if (outcome === null) { return; }
        var $save = $('#DecisionSaveBtn').prop('disabled', true);
        apya.platform.grants.grantAppeal.saveDecision({
            applicationId: appId,
            outcome: outcome,
            decidedOn: $('#DecisionDecidedOn').val(),
            referenceNo: ($('#DecisionReference').val() || '').trim() || null,
            appealDeadline: outcome === REJECTED ? ($('#DecisionAppealDeadline').val() || null) : null,
            approvedAmount: outcome === REJECTED ? null : apya.moneyInput.getValue(amount)
        }).then(function (dto) {
            modal.hide();
            abp.notify.success(l('Grants:Decision:Saved'));
            onSaved(dto);
        }).always(function () { $save.prop('disabled', false); });
    });

    return {
        open: function (model) {
            var has = !!model.decisionId;
            $('#DecisionOutcome').val(has ? String(model.outcome) : '');
            $('#DecisionDecidedOn').attr('max', today()).val(has ? day(model.decidedOn) : today());
            $('#DecisionReference').val(has ? (model.referenceNo || '') : '');
            $('#DecisionAppealDeadline').val(has ? day(model.appealDeadline) : '');
            apya.moneyInput.setValue(amount, model.approvedAmount);
            // Tutar programın para biriminde girilir; etiket onu söyler.
            $('label[for="DecisionAmount"]').text(l('Grants:Decision:ApprovedAmount', apya.money.symbol(model.currency)));
            toggleFields();
            modal.show();
        }
    };
};
