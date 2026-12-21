/* Hibe dosyası · Özet'teki yapılacaklar ve mesaj, başvuru dosyası, "Kuruma gönderdim" beyanı. */
$(function () {
    var wizard = apya.platform.grants.grantApplicationWizard;
    var l = abp.localization.getResource('Platform');

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }

    // Liste başlıktaki sıradaki işle aynı veriden çizilir; ikisi çelişmez.
    function taskRow(a) {
        var file = window.apyaGrantFile;
        var section = file.keys.section[a.section];
        var due = a.dueDate ? ' · ' + l('Grants:File:Due') + ': ' + new Date(a.dueDate).toLocaleDateString('tr-TR') : '';
        var query = file.key.applicationId ? 'id=' + file.key.applicationId : 'interestId=' + file.key.interestId;
        return '<div class="apya-gf-row"><span>' + esc(file.text.actionText(a)) +
            '<span class="d-block apya-gf-hint">' + esc(file.text.partyText(a) + due) + '</span></span>' +
            (section === 'Ozet' ? '' : '<a class="btn btn-sm btn-outline-secondary" href="/Grants/File?' + query +
                '&section=' + section + '">' + esc(l('Grants:File:Section:' + section)) + '</a>') + '</div>';
    }

    $(document).on('apya:grant-file', function (e, model) {
        $('#GfTasks').html((model.actions || []).map(taskRow).join(''));
    });

    $(document).on('apya:grant-interest-changed', function () { location.reload(); });

    $('#GfMessageForm').on('submit', function (e) {
        e.preventDefault();
        var body = ($('#GfMessageBody').val() || '').trim();
        if (!body) { return; }
        var $btn = $('#GfMessageSend').prop('disabled', true);
        var applicationId = $(this).data('application-id');
        // Süreç açılmadan önce mesaj ilgi kaydına yazılır; açılınca başvurunun yazışmasına katılır.
        (applicationId
            ? wizard.sendMessage({ applicationId: applicationId, body: body })
            : apya.platform.grants.grantFile.sendInterestMessage({ interestId: $(this).data('interest-id'), body: body }))
            .then(function () { location.reload(); }, function () { $btn.prop('disabled', false); });
    });

    // ---------- Başvuru dosyası ----------
    var $package = $('#PackageForm');

    function postPackage(handler, file, failText) {
        var form = new FormData();
        form.append('applicationId', $package.data('application-id'));
        if (file) { form.append('file', file); }
        form.append('__RequestVerificationToken', $package.find('input[name="__RequestVerificationToken"]').val());

        var $buttons = $('#PackageUploadBtn, #PackageBuildBtn').prop('disabled', true);
        $.ajax({
            url: '/Grants/Documents?handler=' + handler,
            type: 'POST', data: form, processData: false, contentType: false
        }).done(function () { location.reload(); }).fail(function (xhr) {
            $buttons.prop('disabled', false);
            // Ham gövde basılmaz; oturum hatasında merkezi pencere (null).
            var message = apya.ajaxErrors.message(xhr, l(failText));
            if (message) { abp.message.error(message); }
        });
    }

    $('#PackageUploadBtn').on('click', function () { $('#PackageFile').val('').trigger('click'); });
    $('#PackageBuildBtn').on('click', function () { postPackage('CreatePackage', null, 'Grants:Documents:PackageFailed'); });
    $('#PackageFile').on('change', function () {
        var file = this.files[0];
        if (!file) { return; }
        // Tek dosya tutulur; eskisi geri gelmez.
        ($package.data('replace')
            ? abp.message.confirm(l('Grants:File:Record:ReplaceConfirm', file.name))
            : Promise.resolve(true)).then(function (confirmed) {
            if (confirmed) { postPackage('UploadPackage', file, 'Grants:Documents:UploadFailed'); }
        });
    });

    // "Kuruma gönderdim" geri alınamadığı için onay ister.
    $('#DeclareForm').on('submit', function (e) {
        e.preventDefault();
        var $form = $(this);
        var value = $('#AppliedOn').val();
        var shown = value.split('-').reverse().join('.');

        abp.message.confirm(l('Grants:File:Declare:Confirm', shown)).then(function (confirmed) {
            if (!confirmed) { return; }
            var $btn = $('#DeclareBtn').prop('disabled', true);
            wizard.declareSubmission({ applicationId: $form.data('application-id'), appliedOn: value })
                .then(function () { location.reload(); }, function () { $btn.prop('disabled', false); });
        });
    });
});
