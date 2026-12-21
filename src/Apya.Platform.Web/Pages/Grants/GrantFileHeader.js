/* Hibe dosyasının ortak başlığı (_GrantFileHeader). Dosyanın her sayfasında yüklenir.
   Veriyi isteyen bölümler 'apya:grant-file' olayını dinler ya da apyaGrantFile.model'i okur. */
$(function () {
    var $root = $('#GrantFileHeader');
    if (!$root.length) { return; }

    var service = apya.platform.grants.grantFile;
    var l = abp.localization.getResource('Platform');
    var keys = $root.data('keys');
    var current = $root.data('section');
    // Şeritten ya da sekmeden bakılan aşama; hiçbirine özel olmayan bölümde -1.
    var viewed = keys.phase.indexOf($root.data('viewed-phase'));
    var fileKey = {
        applicationId: $root.data('application-id') || null,
        interestId: $root.data('interest-id') || null
    };
    var nextLoad = apya.latest();
    var model = null;
    var text = null;

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    function date(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : ''; }

    function nextRow(a, isFirst) {
        return '<div class="apya-gf-next' + (isFirst ? ' is-first' : '') + '">' +
            '<span class="apya-gf-next-cell apya-gf-next-what"><span class="apya-field-label">' +
            esc(l('Grants:File:Next')) + '</span><span>' + esc(text.actionText(a)) + '</span></span>' +
            '<span class="apya-gf-next-cell"><span class="apya-field-label">' + esc(l('Grants:File:Who')) +
            '</span><span>' + esc(text.partyText(a)) + '</span></span>' +
            '<span class="apya-gf-next-cell"><span class="apya-field-label">' + esc(l('Grants:File:Due')) +
            '</span><span class="apya-numeric">' + esc(date(a.dueDate) || '—') + '</span></span></div>';
    }

    function paintNext() {
        var items = model.actions || [];
        $('#GfNext').html(nextRow(items[0], true) + (items.length > 1
            ? '<details class="apya-gf-more"><summary>' + esc(l('Grants:File:More', items.length - 1)) + '</summary>' +
              items.slice(1).map(function (a) { return nextRow(a, false); }).join('') + '</details>'
            : ''));
    }

    function paintSteps() {
        $root.find('.apya-gf-step').each(function () {
            var index = $(this).data('phase');
            var state = index < model.phase ? 'Done' : (index === model.phase ? 'Current' : 'Upcoming');
            $(this).toggleClass('is-done', state === 'Done').toggleClass('is-current', state === 'Current')
                .toggleClass('is-viewed', index === viewed && index !== model.phase)
                .attr('aria-current', state === 'Current' ? 'step' : null);
            $(this).find('.apya-gf-step-dot').html(state === 'Done'
                ? '<i class="fa fa-check"></i>' : String(index + 1));
            $(this).find('[data-step-state]').text(l('Grants:File:Step:' + state) +
                (index === viewed ? ', ' + l('Grants:File:Step:Viewed') : ''));
        });
    }

    function phaseName(index) { return l('Grants:File:Phase:' + keys.phase[index]); }

    // Başka aşamaya bakılıyorsa söyler ve dosyanın aşamasına dönüş verir; hiçbir işlemi kapatmaz.
    function paintViewed() {
        var isOther = viewed >= 0 && viewed !== model.phase;
        $('#GfViewedNote').toggleClass('d-none', !isOther);
        if (!isOther) { return; }

        var isPast = viewed < model.phase;
        $('#GfViewedText').text(l('Grants:File:Viewed:' + (isPast ? 'Past' : 'Upcoming'),
            phaseName(viewed), phaseName(model.phase)) +
            (isPast ? ' ' + l('Grants:File:Viewed:Past:' + keys.phase[viewed]) : ''));
        var documentsUrl = $root.data('documents-url');
        $('#GfViewedDocuments').attr('href', documentsUrl || '#')
            .toggleClass('d-none', !(isPast && documentsUrl && keys.phase[viewed] === 'Basvuru' && current !== 'Belgeler'));
        $('#GfViewedBack').text(l('Grants:File:Viewed:Back', phaseName(model.phase)))
            .attr('href', $root.find('.apya-gf-step[data-phase="' + model.phase + '"] a').attr('href'));
    }

    function paintGuide() {
        // Adımlar bakılan aşamanındır; giriş cümlesi "şimdi" diye konuştuğu için yalnız dosyanın aşamasında yazılır.
        var phase = viewed >= 0 ? viewed : model.phase;
        var key = 'Grants:File:Guide:' + text.role + ':' + keys.phase[phase];
        $('#GfGuideText').text(phase === model.phase ? l(key) : l('Grants:File:Guide:Viewed', phaseName(phase)));
        // Adımlar tek metinde satır sonuyla ayrılır.
        $('#GfGuideSteps').html(l(key + ':Steps').split('\n').map(function (s) {
            return '<li>' + esc(s) + '</li>';
        }).join(''));
        $('#GfGuide').removeClass('d-none');
    }

    function paintSections() {
        (model.sections || []).forEach(function (s) {
            var name = keys.section[s.section];
            var unlock = l('Grants:File:Unlock:' + keys.unlock[s.unlockEvent]);

            $root.find('[data-gf-section="' + name + '"]').each(function () {
                $(this).toggleClass('is-inactive', !s.isEnabled).attr('title', s.isEnabled ? null : unlock)
                    .find('.apya-gf-tab-state').remove();
                if (!s.isEnabled) {
                    // Renk tek başına bırakılmaz: simge ve ekran okuyucu metni de vardır.
                    $(this).append('<span class="apya-gf-tab-state"><i class="fa fa-eye" aria-hidden="true"></i>' +
                        '<span class="visually-hidden">' + esc(l('Grants:File:Inactive')) + '</span></span>');
                }
            });

            if (name === current) {
                $('#GfInactiveNote').toggleClass('d-none', s.isEnabled);
                $('#GfInactiveText').text(s.isEnabled ? '' : l('Grants:File:InactiveNote', unlock));
            }
        });
    }

    function paint() {
        $('#GfLoadState').empty();
        $('#GfBody').removeClass('d-none').attr('aria-busy', 'false');
        $('#GfTitle').text([model.firmName, model.grantName].filter(Boolean).join(' · '));
        $('#GfMeta').text([model.issuer, model.period,
            model.callDeadline ? l('Grants:File:Deadline', date(model.callDeadline)) : null]
            .filter(Boolean).join(' · '));
        $('#GfProgram').removeClass('d-none').attr('href', '/Grants/Program?id=' + model.grantId);
        $('#GfDetail').removeClass('d-none').text(l('Grants:File:Detail:' + keys.detail[model.detail]));

        paintSteps();
        paintNext();
        paintViewed();
        paintGuide();
        paintSections();
        $(document).trigger('apya:grant-file', [model]);
    }

    // Başlık düşse de sayfanın kendisi çalışır: hata kartı yalnız başlığın yerinde durur.
    function load() {
        var isLatest = nextLoad();
        return Promise.resolve(service.getHeader(fileKey, { abpHandleError: false })).then(function (dto) {
            if (!isLatest()) { return; }
            model = window.apyaGrantFile.model = dto;
            text = window.apyaGrantFile.text = window.apyaGrantFileText(keys, dto.isConsultant);
            paint();
        }, function (err) {
            if (!isLatest() || model) { return; }
            $('#GfBody').addClass('d-none');
            $('#GfLoadState').html(apya.loadState.errorHtml(l('Grants:File:LoadFailed'), 'js-grant-file-retry', err));
        });
    }

    $('#GfLoadState').on('click', '.js-grant-file-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    // Sayfadaki her hibe yazımı (karar, evrak, rapor, beyan) aşamayı ya da sıradaki işi
    // değiştirebilir; sayfa betiklerine tek tek çağrı eklemek yerine başlık kendini yeniler.
    $(document).ajaxSuccess(function (e, xhr, options) {
        var isWrite = String(options.type || 'GET').toUpperCase() !== 'GET';
        if (isWrite && /\/api\/app\/grant|[?&]handler=/i.test(options.url || '')) { load(); }
    });

    window.apyaGrantFile = { model: null, text: null, key: fileKey, keys: keys };
    load();
});
