/* Hibe dosyası · "Kuruma gönderdim" beyanı. Geri alınamadığı için onay ister. */
$(function () {
    var wizard = apya.platform.grants.grantApplicationWizard;
    var l = abp.localization.getResource('Platform');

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
