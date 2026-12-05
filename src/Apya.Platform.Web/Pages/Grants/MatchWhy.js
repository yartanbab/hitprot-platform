/* Hibe uyum gerekçesi — akış kartının "Neden?" penceresi ve çağrı ayrıntısının sağ paneli ORTAK.
   İki yüzey aynı metni göstersin diye cümleler YALNIZ burada kurulur:
     apya.grantWhy.fromFeed(r)   → akış satırından model
     apya.grantWhy.fromDetail(d) → ayrıntı DTO'sundan model
     apya.grantWhy.html(model)   → gerekçe gövdesi (HTML)
     apya.grantWhy.show(model, title) → pencere
   Boyut ve kural sıraları sunucudaki enum'larla birebir (GrantMatchDimension, GrantEligibilityRule). */
(function () {
    window.apya = window.apya || {};
    if (window.apya.grantWhy) { return; }

    var DIMENSIONS = ['Sector', 'TechnicalMaturity', 'RdStaff', 'Region', 'ProjectHistory', 'Keyword', 'PriorityGroup', 'PriorityTopic', 'DesiredProgram'];
    var RULES = ['CompanySize', 'CompanyAge', 'Trl', 'StaffCount', 'RdStaffCount', 'Revenue', 'Consortium', 'Region', 'OrganizationType', 'CountryParticipation'];

    function l() { var r = abp.localization.getResource('Platform'); return r.apply(null, arguments); }
    function esc(value) { return abp.utils.htmlEscape(value == null ? '' : String(value)); }

    // GrantPreferenceExclusion bayrakları (1 konu, 2 destek türü).
    function exclusionKey(flags) { return flags === 3 ? 'Both' : flags === 2 ? 'SupportType' : flags === 1 ? 'Topic' : null; }

    function fromFeed(r) {
        return {
            score: r.score,
            dimensions: r.scoreDimensions || [],
            missingFirmData: r.missingFirmData || [],
            passed: (r.passedRules || []).map(function (x) { return l('Grants:Rule:' + RULES[x]); }),
            unknown: (r.unknownRules || []).map(function (x) { return l('Grants:Rule:' + RULES[x]); }).concat(r.unknownParameters || []),
            failed: (r.failedRules || []).map(function (x) { return l('Grants:Rule:' + RULES[x]); }).concat(r.failedParameters || []),
            isDesired: !!r.isDesiredProgram,
            exclusion: r.preferenceExclusion,
            isHostRecommended: !!r.isHostRecommended,
            similarLiked: r.similarLikedProgram,
            similarOutOfScope: r.similarOutOfScopeProgram
        };
    }

    // Ayrıntıdaki tablo her kuralı sonucuyla taşır (0 geçti, 1 kaldı, 2 bilinmiyor — GrantRuleOutcome).
    function fromDetail(d) {
        function rulesWith(outcome) {
            return (d.rules || []).filter(function (x) { return x.outcome === outcome; })
                .map(function (x) { return l('Grants:Rule:' + RULES[x.rule]); });
        }
        function paramsWith(test) {
            return (d.parameterRules || []).filter(test).map(function (x) { return x.name; });
        }
        return {
            score: d.score,
            dimensions: d.scoreDimensions || [],
            missingFirmData: d.missingFirmData || [],
            passed: rulesWith(0),
            unknown: rulesWith(2).concat(paramsWith(function (x) { return x.outcome === 2; })),
            failed: rulesWith(1).concat(paramsWith(function (x) { return x.isEliminating && x.outcome === 1; })),
            isDesired: !!d.isDesiredProgram,
            exclusion: d.preferenceExclusion,
            isHostRecommended: !!d.isHostRecommended,
            similarLiked: d.similarLikedProgram,
            similarOutOfScope: d.similarOutOfScopeProgram
        };
    }

    // Skor yalnız ölçülebilen boyutların ortalamasıdır: tek boyut tam tutarsa %100 çıkar. Bu sınırın
    // altında yüzde, kaç ölçüte dayandığıyla birlikte gösterilir (kullanıcı kararı 2026-12-02).
    var RELIABLE_DIMENSION_COUNT = 3;

    /** Az ölçüte dayanan skorda ölçüt sayısı; yeterli ölçüt varsa ya da hiç yoksa null. */
    function thinBasis(dimensions) {
        var count = (dimensions || []).length;
        return count > 0 && count < RELIABLE_DIMENSION_COUNT ? count : null;
    }

    function list(titleKey, items, icon, tone) {
        if (!items.length) { return ''; }
        return '<div class="apya-why-group"><div class="apya-overline">' + esc(l(titleKey)) + '</div>' +
            items.map(function (name) {
                return '<div class="apya-why-item is-' + tone + '"><i class="fa ' + icon + '" aria-hidden="true"></i><span>' + esc(name) + '</span></div>';
            }).join('') + '</div>';
    }

    function html(m) {
        var dims = m.dimensions.length
            ? m.dimensions.map(function (dim) {
                return '<div class="apya-dim-row"><span>' + esc(l('Grants:Dimension:' + DIMENSIONS[dim.dimension])) +
                    '</span><span class="apya-cat-num">%' + dim.value + '</span></div>' +
                    '<div class="apya-mini-bar"><span style="width:' + dim.value + '%"></span></div>';
            }).join('')
            : '<p class="text-muted small mb-0">' + esc(l('Grants:Why:NoDimensions')) + '</p>';
        var excluded = exclusionKey(m.exclusion);
        var thin = thinBasis(m.dimensions);
        // Az ölçüt iki yerden gelir: kurumun verisi eksikse ne eklemesi gerektiği söylenir; değilse eksik
        // programın bilgisidir ve kurumu veri girmeye yönlendirmek yanıltır.
        var missing = (m.missingFirmData || []).map(function (x) { return l('Grants:Dimension:' + DIMENSIONS[x]); });
        var thinText = thin && (missing.length
            ? l('Grants:Why:ThinBasis:FirmMissing', thin, missing.join(', '))
            : l('Grants:Why:ThinBasis', thin));
        var notes = (thin ? '<div class="apya-why-item is-warning"><i class="fa fa-scale-unbalanced" aria-hidden="true"></i><span>' + esc(thinText) + '</span></div>' : '') +
            (m.isHostRecommended ? '<div class="apya-why-item is-accent"><i class="fa fa-star" aria-hidden="true"></i><span>' + esc(l('Grants:Why:HostRecommended')) + '</span></div>' : '') +
            (m.isDesired ? '<div class="apya-why-item is-accent"><i class="fa fa-bullseye" aria-hidden="true"></i><span>' + esc(l('Grants:Why:Desired')) + '</span></div>' : '') +
            (excluded ? '<div class="apya-why-item is-warning"><i class="fa fa-filter-circle-xmark" aria-hidden="true"></i><span>' + esc(l('Grants:Feed:Card:Excluded:' + excluded)) + '</span></div>' : '') +
            (m.similarLiked ? '<div class="apya-why-item is-accent"><i class="fa fa-thumbs-up" aria-hidden="true"></i><span>' + esc(l('Grants:Why:SimilarLiked', m.similarLiked)) + '</span></div>' : '') +
            (m.similarOutOfScope ? '<div class="apya-why-item is-warning"><i class="fa fa-thumbs-down" aria-hidden="true"></i><span>' + esc(l('Grants:Why:SimilarOutOfScope', m.similarOutOfScope)) + '</span></div>' : '');
        var noRules = !m.passed.length && !m.unknown.length && !m.failed.length;

        return '<div class="apya-why">' +
            '<div class="apya-why-group"><div class="apya-overline">' + esc(l('Grants:Why:Dimensions')) + '</div>' + dims + '</div>' +
            (notes ? '<div class="apya-why-group">' + notes + '</div>' : '') +
            list('Grants:Why:Passed', m.passed, 'fa-circle-check', 'positive') +
            list('Grants:Why:Unknown', m.unknown, 'fa-circle-question', 'warning') +
            list('Grants:Why:Failed', m.failed, 'fa-circle-xmark', 'negative') +
            (noRules ? '<p class="text-muted small mb-0">' + esc(l('Grants:Why:NoRules')) + '</p>' : '') +
            '<p class="apya-why-note">' + esc(l('Grants:Why:ScoreNote')) + '</p>' +
            '</div>';
    }

    function show(m, title) {
        if (!window.Swal || !Swal.fire) { return; }
        var config = (abp.libs && abp.libs.sweetAlert && abp.libs.sweetAlert.config) || {};
        var swal = Object.assign({}, config['default']);
        delete swal.title;
        delete swal.icon;
        swal.titleText = l('Grants:Why:Title', m.score);
        swal.html = (title ? '<p class="text-muted small mb-3 text-start">' + esc(title) + '</p>' : '') + html(m);
        swal.showCancelButton = false;
        swal.confirmButtonText = l('Grants:Why:Close');
        Swal.fire(swal);
    }

    window.apya.grantWhy = { fromFeed: fromFeed, fromDetail: fromDetail, html: html, show: show, thinBasis: thinBasis };
})();
