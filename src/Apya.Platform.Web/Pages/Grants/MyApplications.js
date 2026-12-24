/* Danışanın hibe dosyaları: satırları GrantFileList.js çizer; burada özet cümlesi, tutar,
   yanıt bekleyen mesaj rozeti ve havuzdaki fikirler eklenir. */
$(function () {
    var service = apya.platform.grants.grantMyApplications;
    var fileService = apya.platform.grants.grantFile;
    var interestService = apya.platform.grants.grantInterest;
    var l = abp.localization.getResource('Platform');
    // Salt-okur kullanıcı (yalnız görme izni) yazma denetimlerini görmez; sunucu yazmayı zaten reddeder.
    var canWrite = abp.auth.isGranted('Platform.Grants.ManageApplications') || abp.auth.isGranted('Platform.Grants.Edit');
    if (!canWrite) { $('a[href="/Grants/Idea"]').addClass('d-none'); }

    var CLOSED = $('#GrantFileList').data('keys').group.indexOf('Kapanan');
    var IDEA_TITLE_MAX = 160;
    var applications = {};

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    function shortMoney(v, currency) {
        var sym = apya.money.symbol(currency);
        return v >= 1000000
            ? (v / 1000000).toLocaleString('tr-TR', { maximumFractionDigits: 1 }) + 'M ' + sym
            : (v || 0).toLocaleString('tr-TR', { maximumFractionDigits: 0 }) + ' ' + sym;
    }

    // Farklı para birimleri toplanmaz (kur çevrimi yok): "60.000 € + 20.000 ₺". Tahsilatı olmayan
    // birim yazılmaz; hiç tahsilat yoksa tek sıfır kalır.
    function collectedText(amounts) {
        var paid = (amounts || []).filter(function (a) { return a.amount > 0; });
        return (paid.length ? paid : (amounts || []).slice(0, 1))
            .map(function (a) { return shortMoney(a.amount, a.currency); }).join(' + ') || shortMoney(0);
    }

    var list = window.apyaGrantFileList(function (i) {
        var r = applications[i.applicationId];
        if (!r) { return {}; }
        return {
            amount: r.amount != null ? shortMoney(r.amount, r.amountCurrency) : null,
            strong: r.isApprovedAmount,
            // H-03 · Danışmanın mesajı yanıt bekliyor: rozet dosyanın mesaj kutusuna götürür.
            badge: (r.awaitingReply
                ? '<a class="apya-chip apya-chip-warning text-decoration-none" href="/Grants/File?id=' + r.id + '">' +
                  '<i class="fa fa-comments me-1" aria-hidden="true"></i>' + esc(l('Grants:Mine:AwaitingReply')) + '</a>'
                : '')
        };
    });

    // Cümle ekrandaki satırlardan kurulur: "sizden beklenen" sayısı satırlardaki "Sizde" ile aynıdır.
    function paintSummary(model, files) {
        var open = files.filter(function (i) { return i.group !== CLOSED; });
        $('#MineSummary').removeClass('apya-skel-num').text(model.approvedCount > 0
            ? l('Grants:Mine:Summary:Won', model.approvedCount, collectedText(model.collectedAmounts))
            : open.length ? l('Grants:Mine:Summary:Open', open.length) : l('Grants:Mine:Summary:None'));

        var mine = open.filter(function (i) { return list.text.isMine(i.next); });
        var days = mine.map(function (i) { return i.daysRemaining; }).filter(function (d) { return d != null && d >= 0; });
        var nearest = days.length ? Math.min.apply(null, days) : null;
        $('#MineOnYou').toggleClass('d-none', !mine.length).text(nearest === null
            ? l('Grants:Mine:Summary:OnYou', mine.length)
            : nearest === 0
                ? l('Grants:Mine:Summary:OnYouToday', mine.length)
                : l('Grants:Mine:Summary:OnYouNearest', mine.length, nearest));
    }

    // Yalnız açılışta ve Tekrar dene ile çağrılır (düğme basılınca pasifleşir): bilet gerekmez.
    // Yükleme hatası ABP penceresi değil satır içi kart (Faz 4 kararı 2).
    function load() {
        return Promise.all([
            Promise.resolve(service.get({ abpHandleError: false })),
            Promise.resolve(fileService.getList({ abpHandleError: false }))
        ]).then(function (results) {
            applications = {};
            (results[0].items || []).forEach(function (r) { applications[r.id] = r; });
            list.paint(results[1]);
            paintSummary(results[0], results[1]);
        }, function (err) {
            list.fail(apya.loadState.errorHtml(l('Grants:Mine:LoadFailed'), 'js-mine-retry', err));
            $('#MineSummary').removeClass('apya-skel-num').text('');
        });
    }

    $('#GflRows').on('click', '.js-mine-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    // ---------- Havuzdaki fikirler ----------
    function ideaRow(i) {
        var idea = i.note || l('Grants:Journey:IdeaLabel');
        var short = idea.length > IDEA_TITLE_MAX ? idea.slice(0, IDEA_TITLE_MAX).trim() + '…' : idea;
        return '<div class="apya-my-idea"><span class="apya-my-idea-text" title="' + esc(idea) + '">' + esc(short) + '</span>' +
            '<span class="apya-numeric small text-muted">' + esc(new Date(i.creationTime).toLocaleDateString('tr-TR')) + '</span>' +
            (canWrite ? '<button type="button" class="btn btn-sm btn-outline-danger" data-withdraw-idea="' + i.id + '">' +
                esc(l('Grants:Journey:Action:WithdrawIdea')) + '</button>' : '') + '</div>';
    }

    function loadIdeas() {
        return Promise.resolve(interestService.getMyIdeas({ abpHandleError: false })).then(function (items) {
            $('#IdeaRows').html((items || []).map(ideaRow).join(''));
            $('#IdeaCard').toggleClass('d-none', !(items || []).length);
        }, function (err) {
            $('#IdeaRows').html(apya.loadState.errorHtml(l('Grants:Mine:Ideas:LoadFailed'), 'js-mine-ideas-retry', err));
            $('#IdeaCard').removeClass('d-none');
        });
    }

    $('#IdeaRows').on('click', '.js-mine-ideas-retry', function () {
        $(this).prop('disabled', true);
        loadIdeas();
    });

    $(document).on('apya:grant-interest-changed', loadIdeas);

    load();
    loadIdeas();
});
