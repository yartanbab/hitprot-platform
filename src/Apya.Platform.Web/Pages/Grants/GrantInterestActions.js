/* Firmanın ilgisi üzerindeki işler: görüşme saati önerme, ilgiyi ya da fikri geri çekme.
   Düğme hangi sayfadaysa (dosya, dosya listesi, Hibe Yolculuğum) aynı onay ve pencere açılır:
   [data-withdraw], [data-withdraw-idea], [data-meeting][data-grant]. Başarıda
   'apya:grant-interest-changed' yayınlanır; sayfa kendini yeniler. */
$(function () {
    var interestService = apya.platform.grants.grantInterest;
    var l = abp.localization.getResource('Platform');

    function changed() { $(document).trigger('apya:grant-interest-changed'); }

    function withdraw($btn, id, textKey, doneKey) {
        abp.message.confirm(l(textKey + ':Confirm'), l(textKey + ':Title')).then(function (ok) {
            if (!ok) { return; }
            $btn.prop('disabled', true);
            interestService.withdraw(id).then(function () {
                abp.notify.success(l(doneKey));
                changed();
            }).always(function () { $btn.prop('disabled', false); });
        });
    }

    $(document).on('click', '[data-withdraw]', function () {
        withdraw($(this), $(this).data('withdraw'), 'Grants:Interest:Withdraw', 'Grants:Journey:Withdrawn');
    });

    $(document).on('click', '[data-withdraw-idea]', function () {
        withdraw($(this), $(this).data('withdraw-idea'), 'Grants:Idea:Withdraw', 'Grants:Journey:IdeaWithdrawn');
    });

    // Görüşme penceresi yalnız saat önerilebilen sayfada basılır (_GrantMeetingModal).
    var modalElement = document.getElementById('MeetingModal');
    if (!modalElement) { return; }
    var meetingModal = new bootstrap.Modal(modalElement);

    /// datetime-local değeri yerel saattir ("2026-09-16T10:00"); en erken şu an, en geç 60 gün sonrası.
    function localValue(d) {
        var pad = function (n) { return (n < 10 ? '0' : '') + n; };
        return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()) + 'T' + pad(d.getHours()) + ':' + pad(d.getMinutes());
    }

    $(document).on('click', '[data-meeting]', function () {
        var now = new Date();
        var max = new Date(now.getTime() + 60 * 24 * 3600 * 1000);
        $('#MeetingForm').data('interest', $(this).data('meeting'));
        $('#MeetingTarget').text($(this).data('grant'));
        $('[data-meeting-slot]').val('').attr({ min: localValue(now), max: localValue(max) });
        $('#MeetingError').addClass('d-none');
        meetingModal.show();
    });

    $('#MeetingForm').on('submit', function (e) {
        e.preventDefault();
        var values = $('[data-meeting-slot]').map(function () { return this.value; }).get();
        var now = new Date();
        var valid = values.every(function (v) { return v && new Date(v) > now; })
            && new Set(values).size === values.length;
        $('#MeetingError').toggleClass('d-none', valid);
        if (!valid) { return; }

        var $submit = $(this).find('button[type=submit]').prop('disabled', true);
        // datetime-local saniyesiz gelir ("…T10:00"); tam ISO biçimiyle gönderilir.
        var slots = values.map(function (v) { return v.length === 16 ? v + ':00' : v; });
        interestService.proposeMeeting({ interestId: $(this).data('interest'), slots: slots }).then(function () {
            meetingModal.hide();
            abp.notify.success(l('Grants:Meeting:Propose:Sent'));
            changed();
        }).always(function () { $submit.prop('disabled', false); });
    });
});
