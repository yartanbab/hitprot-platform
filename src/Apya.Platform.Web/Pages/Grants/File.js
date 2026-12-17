/* Hibe dosyası · Özet'teki yapılacaklar ve mesaj, "Kuruma gönderdim" beyanı. */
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
