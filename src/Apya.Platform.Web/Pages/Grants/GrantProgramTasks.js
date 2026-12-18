/* Aşama yapılacakları: künyenin sekmesi (_GrantProgramTasks) ve kurum sayfasındaki toplu bağlama. */
$(function () {
    var service = apya.platform.grants.grantProgramTask;
    var l = abp.localization.getResource('Platform');
    var grantId = $('#GrantProgram').data('id');
    var $root = $('#GrantProgramTasks');
    var editedId = null;

    function run($button, promise, done) {
        $button.prop('disabled', true);
        promise.then(done, function () { $button.prop('disabled', false); });
    }

    function reload() { location.href = '/Grants/Program?id=' + grantId + '&tab=tasks'; }

    function setEdited(id) {
        editedId = id;
        $('#TaskSubmit').text(l(id ? 'Grants:Program:Fields:Save' : 'Grants:Program:Tasks:Add'));
        $('#TaskCancel').toggleClass('d-none', !id);
    }

    $('#TaskForm').on('submit', function (e) {
        e.preventDefault();
        var system = $('#TaskSystem').val();
        var input = {
            name: $('#TaskName').val(),
            phase: Number($('#TaskPhase').val()),
            owner: Number($('#TaskOwner').val()),
            systemPurpose: system === '' ? null : Number(system),
            requiresEvidence: $('#TaskClose').val() === '1'
        };
        run($('#TaskSubmit'), editedId ? service.update(grantId, editedId, input) : service.add(grantId, input), reload);
    });

    // K6c: danışman onayı varsayılan değil; seçilince iş yükü uyarısı görünür.
    function syncClose() { $('#TaskCloseWarning').prop('hidden', $('#TaskClose').val() !== '1'); }
    $('#TaskClose').on('change', syncClose);

    $('#TaskCancel').on('click', function () {
        $('#TaskForm')[0].reset();
        syncClose();
        setEdited(null);
    });

    $root.on('click', '[data-edit-step]', function () {
        var step = $(this).parent().data();
        $('#TaskName').val(step.name);
        // Aşaması seçilmemiş eski iş Başvuru'ya düşer; kaydetmeden önce kullanıcı görür.
        $('#TaskPhase').val(step.phase === undefined ? 0 : step.phase);
        $('#TaskOwner').val(step.owner);
        $('#TaskSystem').val(step.system === undefined ? '' : step.system);
        $('#TaskClose').val(step.evidence ? '1' : '0');
        syncClose();
        setEdited(step.step);
        $('#TaskName').trigger('focus');
    });

    $root.on('click', '[data-move-step]', function () {
        var $button = $(this);
        run($button, service.move(grantId, $button.parent().data('step'), $button.data('move-step') === 'up'), reload);
    });

    $root.on('click', '[data-remove-step]', function () {
        var $button = $(this);
        var step = $button.parent().data();
        abp.message.confirm(l('Grants:Program:Tasks:RemoveConfirm', step.name)).then(function (confirmed) {
            if (confirmed) { run($button, service.remove(grantId, step.step), reload); }
        });
    });

    $('#TaskTemplateForm').on('submit', function (e) {
        e.preventDefault();
        run($(this).find('[type="submit"]'), service.useTemplate(grantId, $('#TaskTemplate').val()), reload);
    });

    $('#TaskCopyTemplate').on('click', function () {
        run($(this), service.copyTemplate(grantId), reload);
    });

    $('#IssuerTemplateForm').on('submit', function (e) {
        e.preventDefault();
        var $form = $(this);
        var $button = $form.find('[type="submit"]');
        var name = $('#IssuerTemplate option:selected').data('name');
        abp.message.confirm(l('Grants:Issuer:Tasks:Confirm', name, $form.data('count'))).then(function (confirmed) {
            if (!confirmed) { return; }
            run($button, service.useTemplateForIssuer($('#GrantIssuer').data('id'), $('#IssuerTemplate').val()), function () {
                location.reload();
            });
        });
    });
});
