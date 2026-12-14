/* =============================================================================
   APYA ASİSTAN — sağdan açılan soru paneli (APL-1223)
   -----------------------------------------------------------------------------
   Tetikleyici: #ApyaAssistantTrigger (Theme/AssistantToggleViewComponent; yalnız
   kurum kullanıcısına basılır). Yoksa bu betik hiçbir şey yapmaz.

   Cevap: AssistantAppService → apya.platform.assistant.assistant. Soru sistem
   dışına çıkmaz, sunucuda kaydedilmez.

   • Panel kipsizdir (arka plan kapanmaz): adımlar okunurken ekran kullanılabilir.
     Bootstrap pencerelerinin ALTINDA durur; "Yeni görev aç" penceresi üstüne açılır.
   • Konuşma yalnız bu sekmede (sessionStorage) tutulur, sayfa değişince kalır;
     panel kendiliğinden yeniden açılmaz. Başka hesapla girilince silinir.
   ============================================================================= */
(function () {
    'use strict';

    var STORE_KEY = 'apya-assistant';
    var MAX_TURNS = 20;
    var FEEDBACK_QUESTION = 3; // FeedbackType.Question

    // AssistantOutcome (AssistantDtos.cs)
    var ANSWER = 1, CANDIDATES = 2, TOPIC = 3, UNKNOWN = 4, EXPLANATION = 7;

    $(function () {
        var trigger = document.getElementById('ApyaAssistantTrigger');
        if (!trigger) { return; }

        var l = abp.localization.getResource('Platform');
        var service = apya.platform.assistant.assistant;
        var user = abp.currentUser || {};
        var owner = [user.tenantId, user.id].join('/');
        var turns = load();
        var busy = false;
        var panel, log, form, input;

        function esc(value) { return $('<i>').text(value == null ? '' : value).html().replace(/"/g, '&quot;'); }

        // --- Konuşma ---------------------------------------------------------
        function load() {
            try {
                var saved = JSON.parse(sessionStorage.getItem(STORE_KEY) || 'null');
                if (saved && saved.owner === owner) { return saved.turns; }
                sessionStorage.removeItem(STORE_KEY);
            } catch (e) { /* bozuk ya da kapalı depo: boş konuşmayla başla */ }
            return [];
        }

        function save() {
            turns = turns.slice(-MAX_TURNS);
            try { sessionStorage.setItem(STORE_KEY, JSON.stringify({ owner: owner, turns: turns })); }
            catch (e) { /* depo dolu/kapalı: konuşma yalnız bu sayfada kalır */ }
        }

        function lastContext() {
            for (var i = turns.length - 1; i >= 0; i--) {
                if (turns[i].reply && turns[i].reply.context) { return turns[i].reply.context; }
            }
            return null;
        }

        // --- Sorma -----------------------------------------------------------
        function ask(text) {
            var context = lastContext();
            send({ text: text, typed: true }, function () {
                return service.ask({ text: text, context: context, page: location.pathname }, { abpHandleError: false });
            });
        }

        function choose(key, title) {
            send({ text: title }, function () { return service.getAnswer(key, { abpHandleError: false }); });
        }

        function send(turn, request) {
            if (busy) { return; }
            busy = true;
            turns.push(turn);
            render(true);
            request().done(function (reply) {
                turn.reply = reply;
                if (reply.isLive) { turn.at = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }); }
            })
                .fail(function () { turn.failed = true; })
                .always(function () {
                    busy = false;
                    save();
                    render();
                });
        }

        function retry() {
            var turn = turns.pop();
            if (turn.typed) { ask(turn.text); } else { render(); }
        }

        /// Cevabı olmayan soru: geri bildirim kaydı açılır; ekip yanıtlayınca bildirim gider.
        function notifyMe(turn) {
            if (turn.notified || busy) { return; }
            busy = true;
            apya.platform.feedbacks.feedback.submit({
                type: FEEDBACK_QUESTION,
                subject: l('Assistant:FeedbackSubject', turn.text).slice(0, 200),
                body: turn.text,
                pageUrl: location.pathname,
                moduleCode: 'assistant',
                allowContact: true
            }).done(function () { turn.notified = true; save(); })
                .always(function () { busy = false; render(); });
        }

        // --- Çizim -----------------------------------------------------------
        function optionsHtml(options) {
            if (!options || !options.length) { return ''; }
            return '<div class="apya-asst-options">' + options.map(function (o) {
                return '<button type="button" class="apya-asst-option" data-key="' + esc(o.key) + '">' + esc(o.title) + '</button>';
            }).join('') + '</div>';
        }

        function actionHtml(action, primary) {
            if (!action) { return ''; }
            var cls = 'btn btn-sm ' + (primary ? 'btn-primary' : 'btn-outline-secondary');
            return action.isModal
                ? '<button type="button" class="' + cls + '" data-modal="' + esc(action.url) + '">' + esc(action.label) + '</button>'
                : '<a class="' + cls + '" href="' + esc(action.url) + '">' + esc(action.label) + '</a>';
        }

        function recordsHtml(records, withTitle) {
            if (!records || !records.length) { return ''; }
            return (withTitle ? '<p class="apya-asst-sub">' + esc(l('Assistant:Records')) + '</p>' : '') +
                '<ul class="apya-asst-records">' + records.map(function (r) {
                    return '<li><a href="' + esc(r.url) + '">' + esc(r.title) +
                        (r.subtitle ? '<span>' + esc(r.subtitle) + '</span>' : '') + '</a></li>';
                }).join('') + '</ul>';
        }

        function notifyHtml(turn) {
            if (!turn.typed) { return ''; }
            return turn.notified
                ? '<p class="apya-asst-note" role="status">' + esc(l('Assistant:Notified')) + '</p>'
                : '<button type="button" class="btn btn-sm btn-link apya-asst-link" data-act="notify">' +
                  esc(l('Assistant:NotifyMe')) + '</button><p class="apya-asst-note">' + esc(l('Assistant:NotifyHint')) + '</p>';
        }

        /// Tek bir kayda giden satır bağlantıdır; `links` satırın sırasına göre adresi verir (eski konuşmada yoktur).
        function lineHtml(text, index, links) {
            var link = (links || []).filter(function (x) { return x.step === index; })[0];
            if (!link) { return esc(text); }
            return link.isModal
                ? '<button type="button" class="apya-asst-line" data-modal="' + esc(link.url) + '">' + esc(text) + '</button>'
                : '<a class="apya-asst-line" href="' + esc(link.url) + '">' + esc(text) + '</a>';
        }

        function itemsHtml(lines, links, from) {
            return lines.map(function (s, i) { return '<li>' + lineHtml(s, i + (from || 0), links) + '</li>'; }).join('');
        }

        function stepsHtml(steps) {
            return steps.length > 1 ? '<ol class="apya-asst-steps">' + itemsHtml(steps) + '</ol>' : '<p>' + esc(steps[0]) + '</p>';
        }

        /// Özet satırı ve altında sırasız ayrıntılar (canlı bilgi, neden, terim).
        function summaryHtml(lines, links) {
            return '<p>' + lineHtml(lines[0], 0, links) + '</p>' +
                (lines.length > 1 ? '<ul class="apya-asst-steps">' + itemsHtml(lines.slice(1), links, 1) + '</ul>' : '');
        }

        /// Canlı bilgi: rakamın alındığı saatle (konuşma sekmede kalır, rakam eskir).
        function liveHtml(turn) {
            return summaryHtml(turn.reply.steps, turn.reply.links) +
                '<p class="apya-asst-note">' + esc(l('Assistant:AsOf', turn.at)) + '</p>';
        }

        function replyHtml(turn) {
            var r = turn.reply;
            if (r.outcome === ANSWER || r.outcome === EXPLANATION) {
                return (r.corrected ? '<p class="apya-asst-sub">' + esc(l('Assistant:Understood')) + '</p>' : '') +
                    '<h3 class="apya-asst-title">' + esc(r.message) + '</h3>' +
                    (r.isLive ? liveHtml(turn) : r.outcome === EXPLANATION ? summaryHtml(r.steps) : stepsHtml(r.steps)) +
                    actionHtml(r.action, true) +
                    (r.options.length ? '<p class="apya-asst-sub">' + esc(l('Assistant:NextSteps')) + '</p>' + optionsHtml(r.options) : '') +
                    missedHtml(turn);
            }

            return '<p>' + esc(r.message) + '</p>' +
                (r.outcome === UNKNOWN ? recordsHtml(r.records) + optionsHtml(r.options)
                    : optionsHtml(r.options) + actionHtml(r.action) + recordsHtml(r.records, true)) +
                (r.outcome === CANDIDATES ? missedHtml(turn) : '') +
                (r.outcome === TOPIC || r.outcome === UNKNOWN ? notifyHtml(turn) : '');
        }

        /// "Aradığım bu değil": öteki adaylar ve haber ver. Yalnız yazılmış soruda; tıklanan soru zaten seçilmiştir.
        function missedHtml(turn) {
            if (!turn.typed) { return ''; }
            if (!turn.missed) {
                return '<button type="button" class="btn btn-sm btn-link apya-asst-link" data-act="missed">' + esc(l('Assistant:NotThis')) + '</button>';
            }
            var others = turn.reply.alternatives;
            return (others.length ? '<p class="apya-asst-sub">' + esc(l('Assistant:MaybeThese')) + '</p>' + optionsHtml(others) : '') + notifyHtml(turn);
        }

        function turnHtml(turn, i) {
            var body = turn.reply ? replyHtml(turn)
                : turn.failed ? '<p>' + esc(l('Assistant:Failed')) + '</p>' +
                    (turn.typed ? '<button type="button" class="btn btn-sm btn-outline-secondary" data-act="retry">' + esc(l('Assistant:Retry')) + '</button>' : '')
                : apya.mark({ size: 24, state: 'thinking' });
            return '<div class="apya-asst-turn" data-turn="' + i + '">' +
                (turn.text ? '<p class="apya-asst-q">' + esc(turn.text) + '</p>' : '') +
                '<div class="apya-asst-a">' + body + '</div></div>';
        }

        /// Yeni soru en alta; cevap gelince o turun BAŞI görünür kalır (uzun cevap sondan okunmasın).
        function render() {
            log.innerHTML = turns.map(turnHtml).join('');
            var last = log.lastElementChild;
            if (last) { log.scrollTop = last.offsetTop - log.offsetTop; }
            form.querySelector('button').disabled = busy;
        }

        // --- Panel -----------------------------------------------------------
        function build() {
            panel = document.createElement('section');
            panel.className = 'apya-asst';
            panel.hidden = true;
            panel.setAttribute('role', 'dialog');
            panel.setAttribute('aria-labelledby', 'ApyaAssistantTitle');
            panel.innerHTML =
                '<header class="apya-asst-head">' + apya.mark({ size: 24 }) +
                '<h2 id="ApyaAssistantTitle" tabindex="-1">' + esc(l('Assistant:Name')) + '</h2>' +
                iconButton('clear', 'fa-broom', l('Assistant:Clear')) + iconButton('close', 'fa-xmark', l('Assistant:Close')) +
                '</header>' +
                '<div class="apya-asst-log" role="log" aria-live="polite" tabindex="0" aria-label="' + esc(l('Assistant:Name')) + '"></div>' +
                '<form class="apya-asst-form" autocomplete="off">' +
                '<input type="text" class="form-control" maxlength="200" enterkeyhint="send" aria-label="' + esc(l('Assistant:InputLabel')) +
                '" placeholder="' + esc(l('Assistant:Placeholder')) + '" />' +
                '<button type="submit" class="btn btn-primary">' + esc(l('Assistant:Send')) + '</button>' +
                '<p class="apya-asst-note">' + esc(l('Assistant:Privacy')) + '</p></form>';
            document.body.appendChild(panel);
            log = panel.querySelector('.apya-asst-log');
            form = panel.querySelector('form');
            input = panel.querySelector('input');

            form.addEventListener('submit', function (e) {
                e.preventDefault();
                var text = input.value.trim();
                if (!text || busy) { return; }
                input.value = '';
                ask(text);
            });
            panel.addEventListener('keydown', function (e) { if (e.key === 'Escape') { close(); } });
            panel.addEventListener('click', onClick);
        }

        function iconButton(act, icon, label) {
            return '<button type="button" class="apya-asst-icon" data-act="' + act + '" title="' + esc(label) + '" aria-label="' + esc(label) + '">' +
                '<i class="fa ' + icon + '" aria-hidden="true"></i></button>';
        }

        function onClick(e) {
            var el = e.target.closest('[data-key], [data-modal], [data-act]');
            if (!el) { return; }
            if (el.dataset.key) { choose(el.dataset.key, el.textContent); return; }
            if (el.dataset.modal) { new abp.ModalManager(el.dataset.modal).open(); return; }

            var holder = el.closest('[data-turn]');
            var turn = holder && turns[+holder.dataset.turn];
            switch (el.dataset.act) {
                case 'close': close(); break;
                case 'clear': turns = []; save(); start(); break;
                case 'retry': retry(); break;
                case 'missed': turn.missed = true; save(); render(); break;
                case 'notify': notifyMe(turn); break;
            }
        }

        function start() {
            render();
            if (turns.length) { return; }
            service.getStart(location.pathname, { abpHandleError: false }).done(function (reply) {
                if (!turns.length) { turns.push({ reply: reply }); render(); }
            }).fail(function () {
                turns = [{ failed: true }];
                render();
                turns = []; // yeniden açılınca öneriler tekrar istensin
            });
        }

        function open() {
            if (!panel) { build(); }
            panel.hidden = false;
            trigger.setAttribute('aria-expanded', 'true');
            start();
            // Dokunmatikte alana odaklanmak klavyeyi açar ve önerileri örter.
            (matchMedia('(pointer: coarse)').matches ? panel.querySelector('h2') : input).focus();
        }

        function close() {
            panel.hidden = true;
            trigger.setAttribute('aria-expanded', 'false');
            (trigger.offsetParent ? trigger : mobileButton || trigger).focus();
        }

        function toggle() { if (panel && !panel.hidden) { close(); } else { open(); } }

        trigger.addEventListener('click', toggle);

        // Mobil bar toolbar'ı göstermez; aramayla aynı desende kendi düğmesi (sidebar-toggle.js).
        var mobileButton = null;
        var mobileSearch = document.querySelector('.lpx-mobile-navbar .apya-mshell-search');
        if (mobileSearch) {
            mobileButton = document.createElement('button');
            mobileButton.type = 'button';
            mobileButton.className = 'apya-mshell-btn apya-mshell-asst';
            mobileButton.title = trigger.title;
            mobileButton.setAttribute('aria-label', trigger.title);
            mobileButton.innerHTML = apya.mark({ size: 20 });
            mobileButton.addEventListener('click', toggle);
            mobileSearch.before(mobileButton);
        }
    });
})();
