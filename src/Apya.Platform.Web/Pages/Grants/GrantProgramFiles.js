/* Program dosyaları (_GrantProgramFiles). Dosya sayfa işleyicisine gider; baytlar servise girmez. */
$(function () {
    var $root = $('#GrantProgramFiles');
    var grantId = $('#GrantProgram').data('id');
    var service = apya.platform.grants.grantProgramFile;
    var l = abp.localization.getResource('Platform');
    var replacedId = null;

    function reload() { location.href = '/Grants/Program?id=' + grantId + '&tab=files'; }

    function upload(fields, file, $button) {
        var form = new FormData();
        $.each(fields, function (name, value) {
            if (value !== null && value !== '') { form.append(name, value); }
        });
        form.append('file', file);
        form.append('__RequestVerificationToken', $root.find('input[name="__RequestVerificationToken"]').val());

        $button.prop('disabled', true);
        $.ajax({
            url: '/Grants/Program?handler=UploadFile&id=' + grantId,
            type: 'POST',
            data: form,
            processData: false,
            contentType: false
        }).done(reload).fail(function (xhr) {
            $button.prop('disabled', false);
            // Ham gövde basılmaz; oturum hatasında merkezi pencere (null).
            var message = apya.ajaxErrors.message(xhr, l('Grants:ProgramFiles:UploadFailed'));
            if (message) { abp.message.error(message); }
        });
    }

    $('#ProgramFileForm').on('submit', function (e) {
        e.preventDefault();
        upload({
            name: $('#ProgramFileName').val(),
            kind: $('#ProgramFileKind').val(),
            phase: $('#ProgramFilePhase').val(),
            sourceUrl: $('#ProgramFileSource').val()
        }, $('#ProgramFileContent')[0].files[0], $(this).find('[type="submit"]'));
    });

    $root.on('click', '[data-replace-file]', function () {
        replacedId = $(this).data('replace-file');
        $('#ProgramFileReplacement').val('').trigger('click');
    });

    $('#ProgramFileReplacement').on('change', function () {
        if (!this.files.length) { return; }
        upload({ replacesFileId: replacedId }, this.files[0], $root.find('[data-replace-file="' + replacedId + '"]'));
    });

    $root.on('click', '[data-remove-file]', function () {
        var $button = $(this);
        abp.message.confirm(l('Grants:ProgramFiles:RemoveConfirm')).then(function (confirmed) {
            if (!confirmed) { return; }
            $button.prop('disabled', true);
            service.remove($button.data('remove-file')).then(reload, function () { $button.prop('disabled', false); });
        });
    });
});
