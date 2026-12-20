$(function () {
    var service = apya.platform.grants.grantRecommendation;
    var interestSvc = apya.platform.grants.grantInterest;
    var l = abp.localization.getResource('Platform');
    // Salt-okur kullanıcı (yalnız görme izni) yazma denetimlerini görmez; sunucu yazmayı zaten
    // reddeder. Firma: ManageApplications, danışman: Edit — ikisi taraf-özeldir, biri yeter.
    var canWrite = abp.auth.isGranted('Platform.Grants.ManageApplications') || abp.auth.isGranted('Platform.Grants.Edit');
    var callId = $('.apya-page').data('call-id');
    var interestModal = new bootstrap.Modal(document.getElementById('InterestModal'));

    // Enum sıraları sunucudakiyle birebir.
    // Enum adları ve rozet tonları sunucudan gelir (GrantStatusCatalog → _StatusMap).
    var bucketKeys = apyaGrantStatus.bucket.keys;
    var bucketTone = apyaGrantStatus.bucket.tones;
    var ruleKeys = ['CompanySize', 'CompanyAge', 'Trl', 'StaffCount', 'RdStaffCount', 'Revenue', 'Consortium', 'Region', 'OrganizationType', 'CountryParticipation'];
    var outcomeIcon = ['fa-circle-check is-passed', 'fa-circle-xmark is-failed', 'fa-circle-exclamation is-unknown'];
    var costKeys = ['Personel', 'MakineTechizat', 'Danismanlik', 'YazilimLisans', 'Seyahat', 'SarfMalzeme'];
    var partyKeys = ['Firma', 'Danisman', 'Ortak', 'Kurum'];
    var obligationKeys = ['Zorunlu', 'Kosullu'];
    var difficultyKeys = ['ManyDocuments', 'ESignature', 'Consortium', 'ComplexProcess', 'DeadlinePressure'];

    var detail = null;

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    // Programın tutar para birimi (GrantCurrencies); bilinmeyen kod ₺ sayılır.
    var CUR = { TRY: '₺', EUR: '€', USD: '$', GBP: '£' };
    function sym(cur) { return CUR[cur] || cur || '₺'; }
    function money(v, cur) { return v ? Math.round(v).toLocaleString('tr-TR') + ' ' + sym(cur) : '—'; }
    function fmtDate(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : '—'; }
    function fmtDateTime(v) {
        return v ? new Date(v).toLocaleString('tr-TR', {
            day: 'numeric', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit'
        }) : '';
    }

    // ---------- Başlık + metrikler ----------
    function paintHead(d) {
        $('#CallTitle').text(d.grantName);
        $('#CallIssuer').text(d.issuer + ' · ' + d.period);
        // Afiş düzenine göre kurum ile dönem ayrı da durur; basılmayan kimlik sessizce atlanır.
        $('#CallIssuerName').text(d.issuer);
        $('#CallPeriod').text(d.period);
        $('#CallIssuerMark').text(issuerMark(d.issuer));
        // Görsel yoksa fırsat kartlarındaki kuruma özel zemin (Poster.js).
        $('#CallPoster').attr('style', apyaGrantPoster.style(d.issuer, d.posterFileName));
        paintDescription(d.description);

        $('#BucketChip')
            .attr('class', 'apya-chip apya-chip-' + bucketTone[d.bucket])
            .text(l('Grants:Bucket:' + bucketKeys[d.bucket]));

        $('#DaysChip').toggleClass('d-none', d.daysRemaining == null)
            .text(d.daysRemaining == null ? ''
                : d.daysRemaining < 0 ? l('Grants:Feed:Card:Closed')
                : l('Grants:Feed:Card:DaysLeft', d.daysRemaining));
        $('#CallIcsLink').toggleClass('d-none', d.daysRemaining == null || d.daysRemaining < 0);
        $('#ProgramLink').removeClass('d-none').attr('href', '/Grants/Program?id=' + d.grantId);

        var metrics = [
            d.minAmount
                ? [l('Grants:Parameters:AmountRange'), amountRange(d.minAmount, d.maxAmount, d.currency)]
                : [l('Grants:Parameters:MaxAmount'), money(d.maxAmount, d.currency)],
            [l('Grants:Parameters:SupportRate'), d.supportRatePercent != null ? '%' + d.supportRatePercent : '—'],
            [l('Grants:Parameters:Duration'), d.projectDurationMonths != null ? d.projectDurationMonths : '—'],
            [l('Grants:Field:Deadline'), fmtDate(d.deadline)]
        ];
        $('#CallMetrics').html(metrics.map(function (m) {
            return '<div class="apya-detail-metric"><span class="apya-overline">' + esc(m[0]) +
                '</span><span class="apya-detail-metric-value">' + esc(m[1]) + '</span></div>';
        }).join(''));

        paintAbout(d);
        paintInterest(d);
        paintBookmark(d.isBookmarked);
    }

    // Kurum karosu küçük: kısa ad (KOSGEB) olduğu gibi, uzun ad baş harfleriyle yazılır.
    function issuerMark(name) {
        name = (name || '').trim();
        if (name.length <= 8) { return name; }
        return name.split(/\s+/).map(function (w) { return w.charAt(0); }).join('')
            .toLocaleUpperCase('tr-TR').slice(0, 5);
    }

    // Özet CSS'te birkaç satıra kırpılır; düğme yalnız metin gerçekten taşıyorsa görünür.
    function paintDescription(text) {
        var $text = $('#CallDescription').removeClass('is-open').text(text || '');
        var clipped = $text[0].scrollHeight > $text[0].clientHeight + 1;
        $('#CallDescriptionToggle').toggleClass('d-none', !clipped)
            .attr('aria-expanded', 'false').text(l('Grants:Detail:ShowMore'));
    }

    $('#CallDescriptionToggle').on('click', function () {
        var open = !$('#CallDescription').hasClass('is-open');
        $('#CallDescription').toggleClass('is-open', open);
        $(this).attr('aria-expanded', String(open))
            .text(l(open ? 'Grants:Detail:ShowLess' : 'Grants:Detail:ShowMore'));
    });

    // Azami 0 = üst limit yok; açık uçlu aralık "5.000.000+ ₺" yazılır.
    function amountRange(min, max, cur) {
        var from = Math.round(min).toLocaleString('tr-TR');
        return max ? from + ' – ' + money(max, cur) : from + '+ ' + sym(cur);
    }

    // ---------- Program hakkında ----------
    function lines(text) {
        return (text || '').split('\n')
            .map(function (s) { return s.trim(); })
            .filter(function (s) { return s.length > 0; });
    }

    function paintList($block, $list, text) {
        var items = lines(text);
        $list.html(items.map(function (s) { return '<li>' + esc(s) + '</li>'; }).join(''));
        $block.toggleClass('d-none', items.length === 0);
        return items.length > 0;
    }

    function paintAbout(d) {
        var objective = (d.objective || '').trim();
        $('#AboutObjectiveText').text(objective);
        $('#AboutObjective').toggleClass('d-none', !objective);

        var hasPriorities = paintList($('#AboutPriorities'), $('#AboutPrioritiesList'), d.priorities);
        var hasApplicants = paintList($('#AboutApplicants'), $('#AboutApplicantsList'), d.eligibleApplicants);
        $('#AboutCard').toggleClass('d-none', !objective && !hasPriorities && !hasApplicants);
    }

    // ---------- İlgi talebi (tur 14) ----------
    // Enum değerleri sunucudakiyle birebir (GrantInterestStatus).
    var IST = { Yeni: 0, Inceleniyor: 1, BasvuruAcildi: 2, UygunDegil: 3, GeriCekildi: 4, Kacirildi: 5 };

    function paintInterest(d) {
        var st = d.interestStatus;
        // Kaçırılan talep (çağrı kapanıp yeniden açıldıysa) kapıyı kapatmaz: yeni talep açılır.
        var closed = st === IST.UygunDegil || st === IST.GeriCekildi || st === IST.Kacirildi;
        var pending = st === IST.Yeni || st === IST.Inceleniyor;

        // Yeni talep ancak süren talep ya da açılmış başvuru yokken bırakılabilir. Kapanan
        // talep (reddedilen ya da geri çekilen) kapıyı kapatmaz: yeni kayıt açılır.
        var canExpress = !d.alreadyApplied && (st == null || closed);
        // İlgi bir firmanındır: host bağlamında düğme yok (sunucu da reddeder).
        var isTenant = !!(abp.currentTenant && abp.currentTenant.id);
        $('#InterestBtn').toggleClass('d-none', !canExpress || !canWrite || !isTenant).prop('disabled', false);
        $('#InterestBtnText').text(l(closed ? 'Grants:Interest:ExpressAgain' : 'Grants:Interest:Express'));

        // Talep kaydı olmayan ESKİ başvurular (bu akıştan önce açılanlar) yalnız rozet görür;
        // talebi olanların durumu aşağıdaki şeritte anlatılır — başlıkta ikinci sinyal yok.
        var legacy = st == null && d.alreadyApplied;
        $('#InterestChip')
            .attr('class', 'apya-chip apya-chip-positive' + (legacy ? '' : ' d-none'))
            .text(legacy ? l('Grants:Interest:Status:BasvuruAcildi') : '');

        $('#InterestAppLink').toggleClass('d-none', !d.interestApplicationId)
            .attr('href', '/Grants/Wizard?id=' + d.interestApplicationId);

        $('#InterestFeedback').toggleClass('d-none', !(st === IST.UygunDegil && d.interestFeedback));
        $('#InterestFeedbackText').text(d.interestFeedback || '');

        $('#InterestWithdrawn').toggleClass('d-none', st !== IST.GeriCekildi);
        $('#InterestWithdrawnText').text(st === IST.GeriCekildi
            ? l('Grants:Interest:Withdrawn', fmtDate(d.interestWithdrawnAt)) : '');

        paintInterestState(d, st, pending);
    }

    var stepDone = '<i class="fa fa-check apya-interest-step-check" aria-hidden="true"></i>';

    function stepRow(state, title, sub, tail) {
        return '<li class="apya-interest-step is-' + state + '">' +
            '<span class="apya-interest-dot" aria-hidden="true"></span>' +
            '<span class="apya-interest-step-text">' +
            '<span class="apya-interest-step-title">' + esc(title) + '</span>' +
            '<span class="apya-interest-step-sub">' + esc(sub) + '</span></span>' +
            (tail || '') + '</li>';
    }

    /// "İlginiz iletildi" şeridi + dört adım. Proje fikri onay adımıyla BİRLİKTE
    /// gönderildiği için ilk iki adım aynı anda tamamlanır.
    function paintInterestState(d, st, pending) {
        var started = st === IST.BasvuruAcildi;
        $('#InterestState').toggleClass('d-none', !pending && !started);
        if (!pending && !started) { return; }

        $('#InterestSent').toggleClass('d-none', !pending);
        $('#InterestSentText').text(l('Grants:Interest:Sent:Text', fmtDateTime(d.interestCreationTime)));

        var reviewing = st === IST.Inceleniyor;
        $('#InterestSteps').html([
            stepRow('done', l('Grants:Interest:Step:Expressed'), fmtDateTime(d.interestCreationTime), stepDone),
            stepRow('done', l('Grants:Interest:Step:Idea'), l('Grants:Interest:Step:IdeaSent'), stepDone),
            started
                ? stepRow('done', l('Grants:Interest:Step:Review'), l('Grants:Interest:Step:ReviewDone'), stepDone)
                : stepRow('current', l('Grants:Interest:Step:Review'),
                    l(reviewing ? 'Grants:Interest:Step:ReviewActive' : 'Grants:Interest:Step:ReviewWaiting'),
                    reviewing ? '<span class="apya-chip apya-chip-accent">' + esc(l('Grants:Interest:Step:ReviewChip')) + '</span>' : ''),
            started
                ? stepRow('done', l('Grants:Interest:Step:Decision'), l('Grants:Interest:Step:DecisionStarted'), stepDone)
                : stepRow('pending', l('Grants:Interest:Step:Decision'), l('Grants:Interest:Step:DecisionHint'))
        ].join(''));

        // Başvuruya dönmüş talepte eylem yok; boş kap flex boşluğu bırakmasın diye kapla birlikte gizlenir.
        $('#InterestWithdrawBtn').closest('.apya-interest-actions').toggleClass('d-none', !pending || !canWrite);
        $('#InterestWithdrawBtn').toggleClass('d-none', !pending || !canWrite);
    }

    function paintBookmark(on) {
        // İşaretlemede gizli: yer imi sunucuya yazar, veri gelmeden basılamasın (GRT-07).
        // Takip firmanın ortak kaydıdır: yazma izni olmayana düğme yok (sunucu da reddeder).
        $('#BookmarkBtn').toggleClass('d-none', !canWrite).toggleClass('btn-primary', on).toggleClass('btn-outline-secondary', !on);
        $('#BookmarkText').text(l(on ? 'Grants:Catalog:Unbookmark' : 'Grants:Catalog:Bookmark'));
    }

    // Kurum türü şartı değerleri tür adlarıdır (virgülle); "Closed" = platforma kapalı.
    function orgTypeText(v) {
        return v.split(',').map(function (t) { return l('Grants:OrgType:' + t); }).join(', ');
    }

    // ---------- Uygunluk tablosu ----------
    function paintRules(d) {
        var $rows = $('#RuleRows').empty();
        (d.rules || []).forEach(function (r) {
            var cls = r.outcome === 1 ? ' is-failed' : r.outcome === 2 ? ' is-unknown' : '';
            var isOrgType = ruleKeys[r.rule] === 'OrganizationType';
            var firm = r.firmValue == null ? l('Grants:Detail:NotEntered') : isOrgType ? orgTypeText(r.firmValue) : r.firmValue;
            var note = r.grantValue == null || r.grantValue === '' ? '—' : isOrgType ? orgTypeText(r.grantValue) : r.grantValue;
            $rows.append(
                '<div class="apya-check-row' + cls + '">' +
                '<i class="fa ' + outcomeIcon[r.outcome] + '"></i>' +
                '<span>' + esc(l('Grants:Rule:' + ruleKeys[r.rule])) +
                ' <span class="apya-cat-sub">· ' + esc(firm) + '</span></span>' +
                '<span class="apya-check-note" data-label="' + esc(l('Grants:Detail:Col:Note')) + '">' +
                esc(note) + '</span>' +
                '</div>');
        });
        // Kurum parametrelerine bağlı şartlar aynı tabloda, kendi satırlarıyla.
        (d.parameterRules || []).forEach(function (r) {
            var failed = r.outcome === 1;
            var cls = failed && r.isEliminating ? ' is-failed' : (failed || r.outcome === 2) ? ' is-unknown' : '';
            var firm = r.firmValue == null ? l('Grants:Detail:NotEntered')
                : r.dataType === 7 ? l(r.firmValue === 'true' ? 'FirmData:Yes' : 'FirmData:No')
                : r.firmValue;
            if (r.isStale) { firm += ' · ' + l('Grants:DataGap:Stale'); }
            var wanted = r.dataType === 7 ? l(r.grantValue === 'true' ? 'FirmData:Yes' : 'FirmData:No') : r.grantValue;
            var note = r.operator == null
                ? l('Grants:ParamRule:Cofinancing', d.coFinancingRatePercent)
                : l('Grants:ParamRule:Op.' + r.operator, wanted);
            if (!r.isEliminating) { note += ' · ' + l('Grants:ParamRule:Advisory'); }
            $rows.append(
                '<div class="apya-check-row' + cls + '" data-param-rule="' + esc(r.code) + '">' +
                '<i class="fa ' + outcomeIcon[r.outcome] + '"></i>' +
                '<span>' + esc(r.name) + ' <span class="apya-cat-sub">· ' + esc(firm) + '</span></span>' +
                '<span class="apya-check-note" data-label="' + esc(l('Grants:Detail:Col:Note')) + '">' + esc(note) + '</span>' +
                '</div>');
        });
        $('#RuleEmpty').toggleClass('d-none', (d.rules || []).length + (d.parameterRules || []).length > 0);
        $('#NotBlockingNote').toggleClass('d-none', !d.missingRulesAreNotBlocking);
    }

    // Program bütçenin bir bölümünü kurumdan bekliyorsa ve kurumun eş finansman kapasitesi
    // girilmemişse (ya da süresi dolmuşsa) bunun NEDEN gerektiği söylenir. Okuma düşerse not çıkmaz.
    function paintCofinancingGap(d) {
        $('#CofinancingGapNote').addClass('d-none');
        if (!(d.coFinancingRatePercent > 0)) { return; }
        Promise.resolve(apya.platform.grants.firmData.getMyGaps({ abpHandleError: false })).then(function (gaps) {
            var gap = (gaps || []).filter(function (g) { return g.code === 'cofinancing_capacity'; })[0];
            if (!gap) { return; }
            $('#CofinancingGapText').text(
                l(gap.isStale ? 'Grants:DataGap:CofinancingStale' : 'Grants:DataGap:Cofinancing', d.coFinancingRatePercent) + ' ');
            $('#CofinancingGapLink').attr('href', gap.url);
            $('#CofinancingGapNote').removeClass('d-none');
        }, function () { });
    }

    // ---------- Bütçe hesaplayıcı ----------
    function paintBudget(d) {
        var $rows = $('#BudgetRows').empty();
        (d.costItems || []).forEach(function (c, i) {
            var limit = c.limitPercent != null
                ? '<span class="apya-chip apya-chip-warning">' + esc(l('Grants:Detail:Budget:Limit', c.limitPercent)) + '</span>'
                : '';
            $rows.append(
                '<div class="apya-budget-row" data-index="' + i + '">' +
                '<span>' + esc(l('Grants:CostItem:' + costKeys[c.kind])) + ' ' + limit + '</span>' +
                '<span data-label="' + esc(l('Grants:Detail:Budget:Yours')) + '">' +
                '<input type="number" min="0" step="0.01" class="form-control form-control-sm apya-budget-input" /></span>' +
                '<span class="apya-cat-num text-end" data-label="' + esc(l('Grants:Detail:Budget:Rate')) + '">' +
                (d.supportRatePercent != null ? '%' + d.supportRatePercent : '—') + '</span>' +
                '<span class="apya-cat-num text-end apya-budget-support" data-label="' +
                esc(l('Grants:Detail:Budget:Support')) + '">—</span>' +
                '</div>');
        });
        $('#BudgetEmpty').toggleClass('d-none', (d.costItems || []).length > 0);
        recalcBudget();
    }

    var budgetTimer = null;
    var budgetSeq = 0;
    $('#BudgetRows').on('input', '.apya-budget-input', function () {
        clearTimeout(budgetTimer);
        budgetTimer = setTimeout(recalcBudget, 250);
    });

    /// Hesap sunucuda, başvuru sihirbazıyla AYNI hesaplayıcıyla yapılır (oran, kalem limiti ve
    /// tavan katalogdan); hiçbir şey kaydedilmez. Burada ayrı bir formül tutmak iki ekranın farklı
    /// destek rakamı göstermesine yol açmıştı. Geç gelen eski yanıt yenisini ezmesin diye sıra tutulur.
    function recalcBudget() {
        if (!detail) { return; }
        var lines = [];
        $('#BudgetRows .apya-budget-row').each(function () {
            var own = Number($(this).find('.apya-budget-input').val()) || 0;
            if (own > 0) {
                lines.push({ kind: detail.costItems[Number($(this).data('index'))].kind, amount: own });
            }
        });

        var seq = ++budgetSeq;
        if (!lines.length) { paintEstimate(null); return; }
        service.estimateBudget({ grantCallId: callId, lines: lines }).then(function (r) {
            if (seq === budgetSeq) { paintEstimate(r); }
        });
    }

    function paintEstimate(r) {
        var byKind = {};
        (r ? r.lines : []).forEach(function (x) { byKind[x.kind] = x; });
        $('#BudgetRows .apya-budget-row').each(function () {
            var line = byKind[detail.costItems[Number($(this).data('index'))].kind];
            var own = Number($(this).find('.apya-budget-input').val()) || 0;
            $(this).find('.apya-budget-support').text(own > 0 && line ? money(line.supportAmount) : '—');
        });

        $('#BudgetSupport').text(r ? money(r.totalSupport) : '—');
        $('#BudgetShare').text(r ? money(r.ownContribution) : '—');
        $('#BudgetNote').text(r && r.capApplied ? l('Grants:Detail:Budget:Capped') : '');
    }

    // ---------- Süreç + evrak ----------
    function paintProcess(d) {
        var $strip = $('#StepStrip').empty();
        (d.stageSteps || []).forEach(function (s, i) {
            if (i > 0) { $strip.append('<i class="fa fa-angle-right text-muted"></i>'); }
            $strip.append('<span class="apya-step"><span>' + esc(s.name) + '</span>' +
                '<span class="apya-step-owner">' + esc(l('Grants:Party:' + partyKeys[s.owner])) + '</span></span>');
        });
        $('#StepEmpty').toggleClass('d-none', (d.stageSteps || []).length > 0);

        var $docs = $('#DocumentList').empty();
        (d.documents || []).forEach(function (doc) {
            $docs.append('<div class="apya-dim-row"><span>' + esc(doc.name) +
                (doc.requiresESignature
                    ? ' <span class="apya-chip apya-chip-warning">' + esc(l('Grants:Parameters:Documents:ESignature')) + '</span>'
                    : '') +
                '</span><span class="d-flex gap-1">' +
                '<span class="apya-chip apya-chip-neutral">' + esc(l('Grants:Obligation:' + obligationKeys[doc.obligation])) + '</span>' +
                '<span class="apya-chip apya-chip-accent">' + esc(l('Grants:Party:' + partyKeys[doc.uploaderParty])) + '</span>' +
                '</span></div>');
        });
        $('#DocumentEmpty').toggleClass('d-none', (d.documents || []).length > 0);
    }

    // ---------- Sağ panel ----------
    function paintSide(d) {
        $('#ScoreValue').text('%' + d.score);
        // Akış kartının "Neden?" penceresiyle aynı metin (MatchWhy.js).
        $('#ScoreDimensions').html(apya.grantWhy.html(apya.grantWhy.fromDetail(d)));

        $('#DifficultyLabel').text(l('Grants:Difficulty:' + d.difficulty));
        var $bar = $('#DifficultyBar').empty().toggleClass('is-hard', !!d.isHard);
        for (var i = 1; i <= 5; i++) {
            $bar.append('<span class="' + (i <= d.difficulty ? 'is-on' : '') + '"></span>');
        }
        $('#DifficultyReasons').html((d.difficultyReasons || []).map(function (r) {
            return '<span class="apya-feed-reason is-missing"><i class="fa fa-circle-exclamation"></i>' +
                esc(l('Grants:DifficultyReason:' + difficultyKeys[r])) + '</span>';
        }).join(''));
        $('#HardWarning').toggleClass('d-none', !d.isHard);

        var $sim = $('#SimilarList').empty();
        (d.similar || []).forEach(function (s) {
            $sim.append('<div class="apya-dim-row"><a class="text-decoration-none" href="/Grants/Detail?id=' +
                s.grantCallId + '">' + esc(s.grantName) + '</a>' +
                '<span class="apya-cat-num">%' + s.score + '</span></div>');
        });
        $('#SimilarEmpty').toggleClass('d-none', (d.similar || []).length > 0);
    }

    // ---------- Kimler kazandı? ----------
    // GrantHistoryEvidence enum sırasıyla birebir.
    var evidenceKeys = ['TamListe', 'Istatistik', 'YalnizKural', 'Sinirli'];

    function paintWinners(d) {
        var h = d.winnerHistory;
        $('#WinnerCard').toggleClass('d-none', !h);
        if (!h) { return; }

        var count = h.winnerCount.toLocaleString('tr-TR');
        var years = h.firstYear === h.lastYear ? h.firstYear : h.firstYear + '–' + h.lastYear;
        $('#WinnerIntro').text(h.firstYear
            ? l('Grants:Winners:Intro', years, count)
            : l('Grants:Winners:IntroNoYear', count));

        // Tek türün başvurabildiği programda %100 pay kuralın sonucudur; çubuk başarı gibi okunurdu.
        $('#WinnerShares').html(h.isSingleTypeRule
            ? '<div class="small">' + esc(l('Grants:Winners:SingleType', l('Grants:History:Group:' + h.shares[0].group))) + '</div>'
            : h.shares.map(function (s) {
                return '<div><div class="apya-dim-row"><span>' + esc(l('Grants:History:Group:' + s.group)) +
                    '</span><span class="apya-cat-num">%' + s.percent + '</span></div>' +
                    '<div class="apya-winner-bar" aria-hidden="true"><span style="width:' + s.percent + '%"></span></div></div>';
            }).join(''));

        $('#WinnerAmount').toggleClass('d-none', !h.averageAmount)
            .text(h.averageAmount ? l('Grants:Winners:Average', money(h.averageAmount, h.currency)) : '');
        $('#WinnerEvidence').text(l('Grants:History:Evidence:' + evidenceKeys[h.evidence]) + '.');
        $('#WinnerSources').empty().append(h.sourceUrls.slice(0, 3).map(function (url) {
            return $('<a target="_blank" rel="noopener noreferrer" class="me-2">').attr('href', url).text(new URL(url).hostname);
        }));
    }

    // ---------- Eylemler ----------
    $('#BookmarkBtn').on('click', function () {
        var $btn = $(this).prop('disabled', true);
        service.toggleBookmark(callId)
            .then(function (on) { detail.isBookmarked = on; paintBookmark(on); })
            .always(function () { $btn.prop('disabled', false); });
    });

    // ---------- İlgi onayı + proje fikri ----------
    function showPane(name) {
        $('#InterestModal .apya-interest-pane').each(function () {
            $(this).toggleClass('d-none', $(this).data('pane') !== name);
        });
    }

    // Dokuz soru, bütçe ve başlangıç IdeaForm.js'te (havuz formuyla ortak); burada çağrı ve ortak.
    function partnerChoice() { return $('input[name=InterestPartner]:checked').val() || null; }

    function paintPartner() {
        var c = partnerChoice();
        $('#InterestPartnerName').toggleClass('d-none', c !== 'has');
        $('#InterestPartnerHint').toggleClass('d-none', c !== 'needs');
    }

    function resetInterestForm() {
        document.getElementById('InterestForm').reset();
        apya.grantIdeaForm.reset();
        $('#InterestPartnerError').removeClass('d-block');
        $('#InterestCallName').text(detail ? detail.grantName : '');
        $('#InterestPartnerBlock').toggleClass('d-none', !(detail && detail.requiresConsortium));
        paintPartner();
        showPane('confirm');
    }

    $('#InterestBtn').on('click', function () {
        resetInterestForm();
        interestModal.show();
    });

    $('#InterestContinue').on('click', function () {
        showPane('form');
        $('#InterestNote').trigger('focus');
    });

    $('#InterestBack').on('click', function () { showPane('confirm'); });

    $('#InterestModal').on('change', 'input[name=InterestPartner]', function () {
        $('#InterestPartnerError').removeClass('d-block');
        paintPartner();
    });

    $('#InterestForm').on('submit', function (e) {
        e.preventDefault();

        var askPartner = !!(detail && detail.requiresConsortium);
        var choice = partnerChoice();
        var valid = apya.grantIdeaForm.validate();
        if (askPartner && !choice) { $('#InterestPartnerError').addClass('d-block'); valid = false; }
        if (!valid) {
            // Form uzun; gönder düğmesine basıldığında boş kalan zorunlu soru ekranın dışında olabilir.
            $('#InterestForm .is-invalid').first().trigger('focus');
            return;
        }

        var input = $.extend(apya.grantIdeaForm.read(), {
            grantCallId: callId,
            needsPartner: askPartner ? choice === 'needs' : null,
            partnerName: askPartner && choice === 'has' ? (($('#InterestPartnerName').val() || '').trim() || null) : null
        });

        var $submit = $(this).find('button[type=submit]').prop('disabled', true);
        interestSvc.express(input)
            .then(function () {
                interestModal.hide();
                // Durum sunucudan geri okunur: şerit, düğme ve takip işareti tek yerden boyanır.
                return service.getCallDetail(callId).then(function (d) {
                    detail = d;
                    paintInterest(d);
                    paintBookmark(d.isBookmarked);
                    var state = document.getElementById('InterestState');
                    if (state && state.scrollIntoView) { state.scrollIntoView({ behavior: 'smooth', block: 'start' }); }
                });
            })
            .always(function () { $submit.prop('disabled', false); });
    });

    $('#InterestWithdrawBtn').on('click', function () {
        if (!detail || !detail.interestId) { return; }
        var $btn = $(this);
        abp.message.confirm(l('Grants:Interest:Withdraw:Confirm'), l('Grants:Interest:Withdraw:Title')).then(function (ok) {
            if (!ok) { return; }
            $btn.prop('disabled', true);
            interestSvc.withdraw(detail.interestId)
                .then(function () { return service.getCallDetail(callId); })
                .then(function (d) { detail = d; paintInterest(d); paintDismissal(d); })
                .always(function () { $btn.prop('disabled', false); });
        });
    });

    // H-07 · Danışmanın önerisi: not firmaya görünür; ayrıntıyı açmak öneriyi "Görüldü" yapar
    // (danışman gönderim ekranında görür), "İlgilenmiyorum" öneriyi kapatır.
    function paintHostRecommendation(d) {
        $('#HostRecNote').toggleClass('d-none', !d.isHostRecommended);
        $('#HostRecNoteText').text(d.hostRecommendationNote || '');
        if (d.isHostRecommended) {
            // İkincil işaret: düşerse ekranı bölmez, bir sonraki açılışta yeniden denenir.
            service.markRecommendationSeen(callId, { abpHandleError: false }).catch(function () { });
        }
    }

    // Öneri tepkisi firmanındır: host bağlamında (danışman ön izlemesi) sunulmaz.
    function paintDismissal(d) {
        var inTenant = !!(abp.currentTenant && abp.currentTenant.id);
        var st = d.interestStatus;
        var busy = d.alreadyApplied || st === 0 || st === 1 || st === 2;
        $('#CallDismissBtn').toggleClass('d-none', !inTenant || !canWrite || d.isDismissed || busy);
        $('#CallDismissed').toggleClass('d-none', !d.isDismissed);
        $('#CallRestoreBtn').toggleClass('d-none', !inTenant || !canWrite);
        $('#CallDismissedText').text(d.isDismissed
            ? l('Grants:Dismiss:State', l('Grants:Dismiss:Reason:' + d.dismissReason)) : '');
    }

    function reloadDismissal() {
        return service.getCallDetail(callId).then(function (d) {
            detail = d;
            paintHostRecommendation(d);
            paintDismissal(d);
        });
    }

    $('#CallDismissBtn').on('click', function () {
        apya.grantDismiss.ask().then(function (answer) {
            if (!answer) { return; }
            service.dismissRecommendation({ grantCallId: callId, reason: answer.reason, note: answer.note }).then(function () {
                abp.notify.success(l('Grants:Today:Opportunity:Dismissed'));
                reloadDismissal();
            });
        });
    });

    $('#CallRestoreBtn').on('click', function () {
        var $btn = $(this).prop('disabled', true);
        service.restoreRecommendation(callId).then(function () {
            abp.notify.success(l('Grants:Dismiss:Restored'));
            return reloadDismissal();
        }).always(function () { $btn.prop('disabled', false); });
    });

    // Yalnız açılışta ve Tekrar dene ile çağrılır (ilgi/geri çekme kendi okumasını yapar).
    // Yükleme hatası ABP penceresi değil satır içi kart (Faz 4 kararı 2).
    function load() {
        return Promise.resolve(service.getCallDetail(callId, { abpHandleError: false })).then(function (d) {
            detail = d;
            $('#DetailLoadState').empty();
            $('.apya-detail-head, .apya-detail-layout').removeClass('d-none');
            paintHead(d);
            paintRules(d);
            paintCofinancingGap(d);
            paintBudget(d);
            paintProcess(d);
            paintSide(d);
            paintWinners(d);
            paintHostRecommendation(d);
            paintDismissal(d);
        }, function (err) {
            // Boş başlık kartı ve "—" metrikli kart yığını kartın altında kalmasın.
            $('.apya-detail-head, .apya-detail-layout').addClass('d-none');
            $('#DetailLoadState').html(apya.loadState.errorHtml(l('Grants:Detail:LoadFailed'), 'js-detail-retry', err));
        });
    }

    $('#DetailLoadState').on('click', '.js-detail-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    load();
});
