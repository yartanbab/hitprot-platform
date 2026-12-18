/* Rapor kuralları: künyenin Yapılacaklar ve raporlar sekmesi (_GrantReportRules). */
$(function () {
    var service = apya.platform.grants.grantReportRule;
    var l = abp.localization.getResource('Platform');
    var grantId = $('#GrantProgram').data('id');
    var $root = $('#GrantReportRules');
    var anchors = ['ProjeBaslangici', 'ProjeBitisi'];
    var editedId = null;

    function run($button, promise, done) {
        $button.prop('disabled', true);
        promise.then(done, function () { $button.prop('disabled', false); });
    }

    function reload() { location.href = '/Grants/Program?id=' + grantId + '&tab=tasks'; }

    function input() {
        var repeat = $('#ReportRuleRepeat').val();
        var template = $('#ReportRuleTemplate').val();
        return {
            name: $('#ReportRuleName').val(),
            anchor: Number($('#ReportRuleAnchor').val()),
            offsetMonths: Number($('#ReportRuleMonths').val() || 0),
            offsetDays: Number($('#ReportRuleDays').val() || 0),
            repeatMonths: repeat === '' ? null : Number(repeat),
            templateFileSeriesId: template === '' ? null : template
        };
    }

    // _GrantReportRules.cshtml'deki Sentence ile aynı cümle.
    function preview() {
        var rule = input();
        var parts = [];
        if (rule.offsetMonths > 0) { parts.push(l('Grants:Program:Reports:Months', rule.offsetMonths)); }
        if (rule.offsetDays > 0) { parts.push(l('Grants:Program:Reports:Days', rule.offsetDays)); }
        var text = parts.length === 0
            ? l('Grants:Program:Reports:OffsetRequired')
            : l('Grants:Program:Reports:Anchor:' + anchors[rule.anchor], parts.join(' '));
        if (parts.length > 0 && rule.repeatMonths) { text += l('Grants:Program:Reports:Repeat', rule.repeatMonths); }
        $('#ReportRulePreview').text(text);
    }

    // Tekrar yalnız proje başlangıcına göre sayılır.
    function syncRepeat() {
        var fromEnd = $('#ReportRuleAnchor').val() === '1';
        if (fromEnd) { $('#ReportRuleRepeat').val(''); }
        $('#ReportRuleRepeat').prop('disabled', fromEnd);
    }

    function setEdited(id) {
        editedId = id;
        $('#ReportRuleSubmit').text(l(id ? 'Grants:Program:Fields:Save' : 'Grants:Program:Reports:Add'));
        $('#ReportRuleCancel').toggleClass('d-none', !id);
    }

    $('#ReportRuleForm').on('input change', function () { syncRepeat(); preview(); });

    $('#ReportRuleForm').on('submit', function (e) {
        e.preventDefault();
        var rule = input();
        run($('#ReportRuleSubmit'), editedId ? service.update(grantId, editedId, rule) : service.add(grantId, rule), reload);
    });

    $('#ReportRuleCancel').on('click', function () {
        $('#ReportRuleForm')[0].reset();
        setEdited(null);
        syncRepeat();
        preview();
    });

    $root.on('click', '[data-edit-rule]', function () {
        var rule = $(this).parent().data();
        var repeat = rule.repeat === undefined || rule.repeat === '' ? '' : String(rule.repeat);
        // API'den 3/6/12 dışında bir tekrar girilmişse seçenek kaybolmasın.
        if (repeat !== '' && $('#ReportRuleRepeat option[value="' + repeat + '"]').length === 0) {
            $('#ReportRuleRepeat').append($('<option>').val(repeat).text(l('Grants:Program:Reports:RepeatOption', repeat)));
        }
        $('#ReportRuleName').val(rule.name);
        $('#ReportRuleAnchor').val(rule.anchor);
        $('#ReportRuleMonths').val(rule.months);
        $('#ReportRuleDays').val(rule.days);
        $('#ReportRuleRepeat').val(repeat);
        $('#ReportRuleTemplate').val(rule.template || '');
        setEdited(rule.rule);
        syncRepeat();
        preview();
        $('#ReportRuleName').trigger('focus');
    });

    $root.on('click', '[data-move-rule]', function () {
        var $button = $(this);
        run($button, service.move(grantId, $button.parent().data('rule'), $button.data('move-rule') === 'up'), reload);
    });

    $root.on('click', '[data-remove-rule]', function () {
        var $button = $(this);
        var rule = $button.parent().data();
        abp.message.confirm(l('Grants:Program:Tasks:RemoveConfirm', rule.name)).then(function (confirmed) {
            if (confirmed) { run($button, service.remove(grantId, rule.rule), reload); }
        });
    });

    if ($('#ReportRuleForm').length) { syncRepeat(); preview(); }
});
