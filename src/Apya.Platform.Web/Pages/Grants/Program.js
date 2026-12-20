$(function () {
    var grantId = $('#GrantProgram').data('id');
    var service = apya.platform.grants.grantParameter;

    // Bölümler sayfayla birlikte gelir; sekme yalnız adresi günceller ki bağlantı paylaşılabilsin.
    $('#GrantProgram').on('shown.bs.tab', '[data-tab]', function () {
        history.replaceState(null, '', this.href);
    });

    $('#GrantProgramHistory').on('click', '[data-apply], [data-dismiss-suggestion]', function () {
        var $row = $(this).closest('[data-suggestion]');
        var $buttons = $row.find('button').prop('disabled', true);
        var winnerHistory = apya.platform.grants.grantHistory;
        var call = $(this).is('[data-apply]') ? winnerHistory.applySuggestion : winnerHistory.dismissSuggestion;
        call(grantId, $row.data('suggestion')).then(function () {
            location.reload();
        }, function () {
            $buttons.prop('disabled', false);
        });
    });

    function toggle($field, editing) {
        $field.find('[data-view]').toggleClass('d-none', editing);
        $field.find('[data-form]').toggleClass('d-none', !editing);
    }

    $('.apya-gp-field').on('click', '[data-edit]', function () {
        var $field = $(this).closest('.apya-gp-field');
        toggle($field, true);
        $field.find('[data-name]').first().trigger('focus');
    }).on('click', '[data-cancel]', function () {
        var $field = $(this).closest('.apya-gp-field');
        $field.find('form')[0].reset();
        toggle($field, false);
        $field.find('[data-edit]').trigger('focus');
    }).on('input', 'input[type="number"]', function () {
        // "Duyuruda belirtilmemiş" ile değer birlikte olamaz.
        if (this.value !== '') { $(this).closest('form').find('[type="checkbox"]').prop('checked', false); }
    }).on('change', '[type="checkbox"]', function () {
        if (this.checked) { $(this).closest('form').find('input[type="number"]').val(''); }
    }).on('submit', 'form', function (e) {
        e.preventDefault();
        if (!this.reportValidity()) { return; }

        var changes = {};
        $(this).find('[data-name]').each(function () {
            changes[$(this).data('name')] = this.type === 'checkbox' ? this.checked
                : this.tagName === 'SELECT' ? this.value === 'true'
                : this.value === '' ? null : Number(this.value);
        });

        var $buttons = $(this).find('button').prop('disabled', true);
        // Güncelleme ucu kaydın tamamını ister: son hâli okunur, yalnız bu alan değişir.
        service.get(grantId).then(function (dto) {
            return service.update(grantId, $.extend({}, dto, changes));
        }).then(function () {
            location.reload();
        }, function () {
            $buttons.prop('disabled', false);
        });
    });
});
