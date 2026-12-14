/* Adres tablosu (_GrantSystems) — kurum sayfası ve program künyesi. */
$(function () {
    var $root = $('#GrantSystems');
    var owner = $root.data('owner');
    var isProgram = $root.data('program') === true;
    var service = apya.platform.grants.grantIssuer;
    var l = abp.localization.getResource('Platform');

    $('#GrantSystemForm').on('submit', function (e) {
        e.preventDefault();
        var $button = $(this).find('[type="submit"]').prop('disabled', true);
        var input = {
            purpose: Number($('#SystemPurpose').val()),
            name: $('#SystemName').val(),
            url: $('#SystemUrl').val() || null
        };
        (isProgram ? service.addProgramSystem(owner, input) : service.addSystem(owner, input))
            .then(function () { location.reload(); }, function () { $button.prop('disabled', false); });
    });

    $root.on('click', '[data-remove-system]', function () {
        var $button = $(this);
        var id = $button.data('remove-system');
        abp.message.confirm(l('Grants:Systems:RemoveConfirm')).then(function (confirmed) {
            if (!confirmed) { return; }
            $button.prop('disabled', true);
            (isProgram ? service.removeProgramSystem(id) : service.removeSystem(id))
                .then(function () { location.reload(); }, function () { $button.prop('disabled', false); });
        });
    });
});
