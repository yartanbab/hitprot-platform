/* Hibe dosyaları listesi (_GrantFileList). Danışan ve danışman sayfası aynı satırı çizer;
   sayfaya özgü tutar, rozet ve düğmeyi `extra(item)` ekler:
   { amount, strong, badge, actions, panel } — hepsi isteğe bağlı, son üçü HTML. */
window.apyaGrantFileList = function (extra) {
    var $root = $('#GrantFileList');
    var l = abp.localization.getResource('Platform');
    var keys = $root.data('keys');
    var isConsultant = $root.data('consultant') === true;
    var text = window.apyaGrantFileText(keys, isConsultant);
    var items = [];
    var filter = 'all';

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }

    // Süreci açılmamış dosya ilgi kimliğiyle açılır; özet danışmanda kendi sayfasına yönlenir.
    function url(i) {
        return '/Grants/File?' + (i.applicationId ? 'id=' + i.applicationId : 'interestId=' + i.interestId);
    }

    function phaseBar(i) {
        var dots = keys.phase.map(function (_, index) {
            return '<span class="' + (index < i.phase ? 'is-done' : index === i.phase ? 'is-current' : '') + '"></span>';
        }).join('');
        return '<span class="apya-gfl-bar" aria-hidden="true">' + dots + '</span>';
    }

    function dueText(i) {
        if (!i.next.dueDate) { return '—'; }
        var days = i.daysRemaining;
        var rest = days < 0 ? l('Grants:File:List:Overdue', -days)
            : days === 0 ? l('Grants:File:List:Today') : l('Grants:Feed:Card:DaysLeft', days);
        return '<span>' + esc(new Date(i.next.dueDate).toLocaleDateString('tr-TR')) + '</span>' +
            '<span class="apya-gfl-meta' + (days <= 14 ? ' is-near' : '') + '">' + esc(rest) + '</span>';
    }

    function cell(name, labelKey, html) {
        return '<div class="apya-gfl-cell apya-gfl-' + name + '" data-label="' + esc(l(labelKey)) + '">' + html + '</div>';
    }

    function row(i) {
        var x = extra ? extra(i) : {};
        var group = keys.group[i.group];
        var detail = keys.detail[i.detail];
        var title = isConsultant ? i.firmName : i.grantName;
        var meta = (isConsultant ? [i.grantName, i.period] : [i.issuer, i.period]).filter(Boolean).join(' · ');
        var mine = text.isMine(i.next);

        return '<div class="apya-gfl-item' + (group === 'Kapanan' ? ' is-closed' : '') + '" data-id="' +
            esc(i.applicationId || i.interestId) + '"><div class="apya-gfl-row">' +
            '<div class="apya-gfl-cell apya-gfl-file">' +
            '<a class="apya-gfl-name" href="' + url(i) + '">' + esc(title) + '</a>' +
            '<span class="apya-gfl-meta">' + esc(meta) + '</span>' + (x.badge || '') + '</div>' +

            cell('phase', 'Grants:Mine:Col:Stage',
                '<span class="apya-gfl-phase-name">' + (!i.applicationId
                    ? '<span class="apya-chip apya-chip-accent">' + esc(l('Grants:File:Group:Ilgi')) + '</span>'
                    : esc(l('Grants:File:Phase:' + keys.phase[i.phase]))) +
                '<span class="apya-gfl-meta apya-numeric">' + (i.phase + 1) + ' / ' + keys.phase.length + '</span></span>' +
                phaseBar(i) + '<span class="apya-gfl-meta">' + esc(l('Grants:File:Detail:' + detail)) + '</span>') +

            cell('next', 'Grants:Mine:Col:NextAction',
                (keys.action[i.next.action] === 'Done' ? '' :
                    '<span class="apya-chip apya-chip-' + (mine ? 'warning' : 'neutral') + '">' + esc(text.partyText(i.next)) + '</span>') +
                '<span class="apya-gfl-next-text">' + esc(text.actionText(i.next)) + '</span>') +

            cell('due apya-numeric', 'Grants:Mine:Col:Deadline', dueText(i)) +
            cell('amount apya-numeric' + (x.strong ? ' fw-semibold' : ''), 'Grants:Mine:Col:Amount', esc(x.amount || '—')) +

            '<div class="apya-gfl-cell apya-gfl-actions">' +
            '<a class="btn btn-sm btn-outline-primary" href="' + url(i) + '" aria-label="' +
            esc(l('Grants:File:List:OpenLabel', title)) + '">' + esc(l('Grants:File:List:Open')) + '</a>' +
            (x.actions || '') + '</div></div>' + (x.panel || '') + '</div>';
    }

    function paintFilters() {
        var counts = {};
        items.forEach(function (i) { var g = keys.group[i.group]; counts[g] = (counts[g] || 0) + 1; });
        $('#GflFilters').html(['all'].concat(keys.group).map(function (g) {
            return '<button type="button" class="apya-choice' + (g === filter ? ' is-on' : '') + '" data-filter="' + g +
                '" aria-pressed="' + (g === filter) + '">' +
                esc(l('Grants:File:Group:' + (g === 'all' ? 'All' : g)) + ' · ' + (g === 'all' ? items.length : counts[g] || 0)) +
                '</button>';
        }).join(''));
    }

    function paintRows() {
        var visible = items.filter(function (i) { return filter === 'all' || keys.group[i.group] === filter; });
        $('#GflRows').removeClass('apya-skel-rows').html(visible.map(row).join(''));
        $('#GflEmpty').toggleClass('d-none', visible.length > 0);
    }

    $('#GflFilters').on('click', '.apya-choice', function () {
        filter = $(this).data('filter');
        // Dışa aktarma ekranda süzülen satırları verir.
        $('#GflExport').attr('href', function (_, href) {
            return href.replace(/&filter=.*$/, '') + '&filter=' + encodeURIComponent(filter);
        });
        paintFilters();
        paintRows();
        $('#GflFilters [data-filter="' + filter + '"]').trigger('focus');
    });

    return {
        text: text,
        paint: function (list) {
            items = list || [];
            paintFilters();
            paintRows();
        },
        fail: function (html) {
            items = [];
            $('#GflFilters').empty();
            $('#GflRows').removeClass('apya-skel-rows').html(html);
            $('#GflEmpty').addClass('d-none');
        }
    };
};
