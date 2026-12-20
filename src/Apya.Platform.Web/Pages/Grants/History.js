$(function () {
    var service = apya.platform.grants.grantHistory;
    var l = abp.localization.getResource('Platform');

    // Seçenek metni tekildir (program + kurum); kimlik buradan bulunur.
    var idByLabel = {};
    $('#HistoryPrograms option').each(function () { idByLabel[this.value] = this.dataset.id; });

    $('#HistoryImportForm').on('submit', function (e) {
        e.preventDefault();
        var $button = $(this).find('[type="submit"]').prop('disabled', true);
        var form = new FormData();
        form.append('file', $('#HistoryFile')[0].files[0]);
        form.append('__RequestVerificationToken', $(this).find('input[name="__RequestVerificationToken"]').val());
        $.ajax({ url: '/Grants/History?handler=Import', type: 'POST', data: form, processData: false, contentType: false })
            .done(function (r) {
                abp.message.success(l('Grants:History:Import:Done', r.programCount, r.addedCount, r.removedCount))
                    .then(function () { location.reload(); });
            })
            .fail(function (xhr) {
                $button.prop('disabled', false);
                // Ham gövde basılmaz; oturum hatasında merkezi pencere (null).
                var message = apya.ajaxErrors.message(xhr, l('Grants:ProgramFiles:UploadFailed'));
                if (message) { abp.message.error(message); }
            });
    });

    function fold(text) { return String(text || '').toLocaleLowerCase('tr-TR'); }

    function filter() {
        var term = fold($('#ProgramSearch').val()).trim();
        var state = $('#HistoryStateFilter').val();
        $('#HistoryMatches tr').each(function () {
            $(this).toggleClass('d-none', !fold(this.dataset.search).includes(term) || (state !== '' && this.dataset.state !== state));
        });
        $('#HistoryEmpty').toggleClass('d-none', $('#HistoryMatches tr').not('.d-none').length > 0);
    }
    $('#ProgramSearch').on('input', filter);
    $('#HistoryStateFilter').on('change', filter);

    // Satır yerinde güncellenir: 160+ programda sayfayı yenilemek yeri kaybettirirdi.
    function decide($row, promise, state, tone) {
        var $buttons = $row.find('button').prop('disabled', true);
        promise.then(function () {
            $row.attr('data-state', state);
            $row.find('[data-chip]').attr('class', 'apya-chip apya-chip-' + tone).text(l('Grants:History:State:' + state));
            $row.find('[data-unlink]').toggleClass('d-none', state === 'Bekliyor');
            $row.find('[data-chip]').siblings('.apya-gf-hint').remove();
        }).always(function () { $buttons.prop('disabled', false); });
    }

    $('#HistoryMatches').on('submit', '[data-link]', function (e) {
        e.preventDefault();
        var $row = $(this).closest('tr');
        var id = idByLabel[$(this).find('input').val()];
        if (!id) { abp.notify.warn(l('Grants:History:PickFromList')); return; }
        decide($row, service.link($row.data('grant'), id), 'Eslendi', 'positive');
    }).on('click', '[data-no-match]', function () {
        var $row = $(this).closest('tr');
        $row.find('input').val('');
        decide($row, service.markNoMatch($row.data('grant')), 'KarsiligiYok', 'neutral');
    }).on('click', '[data-unlink]', function () {
        var $row = $(this).closest('tr');
        decide($row, service.unlink($row.data('grant')), 'Bekliyor', 'warning');
    });
});
