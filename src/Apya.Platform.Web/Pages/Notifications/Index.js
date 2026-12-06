$(function () {
    var notificationService = apya.platform.notifications.notification;
    var l = abp.localization.getResource('Platform');

    var $list = $('#notifications-full-list');
    var $categories = $('#notif-categories');

    var PAGE_SIZE = 15;
    var SEVERITY = { INFO: 1, NORMAL: 2, HIGH: 3, CRITICAL: 4 };

    // Sunucudaki NotificationCategory ile aynı sıra. İkonlar kategori başlıklarında
    // kullanılıyor; satır ikonu türe özeldir ve DTO ile gelir.
    var CATEGORIES = [
        { value: null, key: 'All',       icon: 'fa fa-inbox' },
        { value: 1,    key: 'Tasks',     icon: 'fa fa-list-check' },
        { value: 2,    key: 'Projects',  icon: 'fa fa-diagram-project' },
        { value: 3,    key: 'Documents', icon: 'fa fa-folder-open' },
        { value: 4,    key: 'Grants',    icon: 'fa fa-award' },
        { value: 5,    key: 'Ai',        icon: 'apya-ai-icon' },
        { value: 6,    key: 'Feedback',  icon: 'fa fa-comment-dots' },
        { value: 7,    key: 'System',    icon: 'fa fa-gear' },
        { value: 8,    key: 'Finance',   icon: 'fa fa-wallet' }
    ];

    var state = {
        skipCount: 0,
        category: null,
        isRead: null, // Tümü — okunanlar geçmiş olarak görünür kalır
        minSeverity: null,
        sort: 0,
        filter: ''
    };

    // ── Kategori ağacı ────────────────────────────────────────────────────────

    function renderCategories(summary) {
        var counts = {};
        (summary.categories || []).forEach(function (c) { counts[c.category] = c.unreadCount; });

        $categories.empty();

        CATEGORIES.forEach(function (cat) {
            // Boş kategoriler gizlenir; "Tümü" ve seçili olan her zaman durur.
            var count = cat.value === null ? summary.totalUnread : (counts[cat.value] || 0);
            if (cat.value !== null && count === 0 && state.category !== cat.value) return;

            var $btn = $('<button type="button" class="apya-notif-cat"></button>')
                .attr('data-category', cat.value === null ? '' : cat.value)
                .toggleClass('active', state.category === cat.value)
                .attr('aria-current', state.category === cat.value ? 'true' : null);

            $btn.append($('<i></i>').addClass(cat.icon));
            $btn.append($('<span></span>').text(l('Notification:Category:' + cat.key)));

            if (count > 0) {
                $btn.append($('<span class="apya-cat-count"></span>').text(count > 99 ? '99+' : count));
            }

            $categories.append($btn);
        });
    }

    var nextSummary = apya.latest();

    // Yan yükleme (Faz 4 kararı 2): düşerse ABP penceresi açılmaz, kategori ağacı olduğu gibi
    // kalır — yükleme hatasını listenin kartı söyler.
    function refreshSummary() {
        var isLatest = nextSummary();
        return Promise.resolve(notificationService.getSummary({ abpHandleError: false })).then(function (summary) {
            if (isLatest()) { renderCategories(summary); }
        }, function () { });
    }

    // ── Liste ─────────────────────────────────────────────────────────────────

    function buildInput() {
        var input = {
            skipCount: state.skipCount,
            maxResultCount: PAGE_SIZE,
            sort: state.sort
        };
        if (state.category !== null)    input.category = state.category;
        if (state.isRead !== null)      input.isRead = state.isRead;
        if (state.minSeverity !== null) input.minSeverity = state.minSeverity;
        if (state.filter)               input.filter = state.filter;
        return input;
    }

    function severityClass(severity) {
        if (severity >= SEVERITY.CRITICAL) return 'sev-critical';
        if (severity >= SEVERITY.HIGH)     return 'sev-high';
        return '';
    }

    // Kullanıcı içeriği (görev adı, yorum metni) taşıdığı için satır jQuery ile
    // kurulup .text() ile yazılıyor — şablon dizesine gömülmüyor.
    function buildRow(item) {
        var $row = $('<div class="notif-page-item"></div>')
            .addClass(item.isRead ? '' : 'unread')
            .addClass(severityClass(item.severity))
            .attr('data-id', item.id)
            .attr('data-url', item.deepLinkUrl || '#');

        $row.append($('<div class="apya-notif-icon"></div>')
            .append($('<i></i>').addClass(item.icon || 'fa fa-bell')));

        var $head = $('<div class="apya-notif-head"></div>')
            .append($('<strong></strong>').text(item.title));

        if (item.occurrenceCount > 1) {
            $head.append($('<span class="apya-notif-count"></span>').text(item.occurrenceCount));
        }
        if (item.severity >= SEVERITY.CRITICAL) {
            $head.append($('<span class="badge bg-danger"></span>').text(l('Notification:Severity:Critical')));
        }

        var $time = $('<div class="notification-time"></div>')
            .append('<i class="fa fa-clock me-1"></i>')
            .append(document.createTextNode(moment(item.lastOccurredAt || item.creationTime).format('LLL')));

        if (item.actorName) {
            $time.append(document.createTextNode(' · ')).append($('<span></span>').text(item.actorName));
        }

        var $body = $('<div class="apya-notif-body"></div>')
            .append($head)
            .append($('<div class="notification-text"></div>').text(item.body))
            .append($time);

        var $actions = $('<div class="apya-notif-actions"></div>')
            .append($('<button class="btn btn-sm btn-link text-danger delete-notif"></button>')
                .attr({ 'data-id': item.id, title: 'Sil', 'aria-label': 'Bildirimi sil' })
                .append('<i class="fa fa-trash"></i>'));

        return $row.append($body).append($actions);
    }

    var nextList = apya.latest();
    var isListLatest = function () { return true; };

    function loadNotifications(append) {
        // 'Daha fazla' son yeniden yüklemenin devamıdır, onu bayatlatmaz; yeni yeniden yükleme ise hem eski listeyi hem eski 'daha fazla'yı bayatlatır.
        var isLatest = append ? isListLatest : (isListLatest = nextList());
        // Yükleme hatası ABP penceresi değil satır içi kart (Faz 4 kararı 2).
        return Promise.resolve(notificationService.getMyNotifications(buildInput(), { abpHandleError: false })).then(function (result) {
            if (!isLatest()) { return; }
            if (!append) $list.empty();

            if (result.items.length === 0 && !append) {
                $list.append($('<div class="apya-notif-empty"></div>')
                    .text(state.filter ? 'Aramanızla eşleşen bildirim yok.' : 'Gösterilecek bildirim yok.'));
                $('#load-more-btn').addClass('d-none');
                $('#no-more-notif').addClass('d-none');
                return;
            }

            result.items.forEach(function (item) { $list.append(buildRow(item)); });

            var shown = state.skipCount + result.items.length;
            var hasMore = shown < result.totalCount;
            $('#load-more-btn').toggleClass('d-none', !hasMore);
            $('#no-more-notif').toggleClass('d-none', hasMore);
        }, function (err) {
            if (!isLatest()) { return; }
            if (append) {
                // 'Daha fazla' düştü: eldeki liste korunur, ofset geri alınır (tekrar deneme aynı
                // sayfayı ister, 15 kayıt atlanmaz); kart listenin sonuna, düğmenin yerine basılır.
                state.skipCount = Math.max(0, state.skipCount - PAGE_SIZE);
                $list.append(apya.loadState.errorHtml(l('Notification:List:LoadFailed'), 'js-notif-more-retry', err));
                $('#load-more-btn').addClass('d-none');
                return;
            }
            // Spinner ya da eski liste kalkar: süzgeç değiştiyse eski liste yeni süzgeçle uyuşmaz.
            $list.html(apya.loadState.errorHtml(l('Notification:List:LoadFailed'), 'js-notif-retry', err));
            $('#load-more-btn, #no-more-notif').addClass('d-none');
        });
    }

    function reload() {
        state.skipCount = 0;
        return $.when(loadNotifications(false), refreshSummary());
    }

    // ── Etkileşim ─────────────────────────────────────────────────────────────

    $categories.on('click', '.apya-notif-cat', function () {
        var raw = $(this).attr('data-category');
        state.category = raw === '' ? null : parseInt(raw, 10);
        $categories.find('.apya-notif-cat').removeClass('active').removeAttr('aria-current');
        $(this).addClass('active').attr('aria-current', 'true');
        reload();
    });

    $('#notif-read-filter').change(function () {
        var v = $(this).val();
        state.isRead = v === '' ? null : (v === 'true');
        reload();
    });

    $('#notif-severity-filter').change(function () {
        var v = $(this).val();
        state.minSeverity = v === '' ? null : parseInt(v, 10);
        reload();
    });

    $('#notif-sort').change(function () {
        state.sort = parseInt($(this).val(), 10);
        reload();
    });

    // Aramada her tuşta istek atmamak için kısa bekleme.
    var searchTimer = null;
    $('#notif-search').on('input', function () {
        var value = $(this).val();
        clearTimeout(searchTimer);
        searchTimer = setTimeout(function () {
            state.filter = value;
            reload();
        }, 300);
    });

    $('#load-more-btn').click(function () {
        // İstek sürerken pasif: çift tıklamada ilk istek düşerse ofset geri alma yanlış sayfaya çekerdi.
        var $btn = $(this).prop('disabled', true);
        state.skipCount += PAGE_SIZE;
        loadNotifications(true).then(function () { $btn.prop('disabled', false); });
    });

    $list.on('click', '.js-notif-retry', function () {
        $(this).prop('disabled', true);
        reload();
    });
    // 'Daha fazla' kartı: kart kalkar (yeni satırlar onun altına düşmesin), aynı sayfa yeniden istenir.
    $list.on('click', '.js-notif-more-retry', function () {
        $(this).closest('.apya-console-state').remove();
        $('#load-more-btn').trigger('click');
    });

    $('#btn-mark-all-page').click(function () {
        // Bir kategori seçiliyse yalnız onu okundu yap — "tümü" beklentisi
        // ekranda görünen listeyle uyuşmalı.
        var action = state.category === null
            ? notificationService.markAllAsRead()
            : notificationService.markCategoryAsRead(state.category);

        action.then(function () {
            abp.notify.success('Bildirimler okundu işaretlendi.');
            reload();
        });
    });

    $('#btn-clear-read').click(function () {
        abp.message.confirm('Okunmuş bildirimler silinsin mi?', function (confirmed) {
            if (!confirmed) return;
            notificationService.deleteRead().then(function (count) {
                abp.notify.info(count > 0 ? count + ' bildirim silindi.' : 'Silinecek okunmuş bildirim yok.');
                reload();
            });
        });
    });

    $list.on('click', '.notif-page-item', function (e) {
        if ($(e.target).closest('.delete-notif').length) return;

        var id = $(this).data('id');
        var url = $(this).data('url');
        var isRead = !$(this).hasClass('unread');

        // Okunmuş satıra tekrar tıklamak yalnızca yönlendirir.
        var action = isRead ? $.Deferred().resolve() : notificationService.markAsRead(id);

        $.when(action).then(function () {
            if (url && url !== '#') window.location.href = url;
            else reload();
        });
    });

    // ── Kanal tercihleri ──────────────────────────────────────────────────────

    var CATEGORY_KEY = {};
    CATEGORIES.forEach(function (c) { if (c.value !== null) CATEGORY_KEY[c.value] = c.key; });

    function renderPreferences(items) {
        var $body = $('#notif-pref-body').empty();

        items.forEach(function (p) {
            var key = CATEGORY_KEY[p.category];
            if (!key) return; // kaydı olmayan kategori — tabloda yeri yok

            var $row = $('<tr></tr>').attr('data-category', p.category);
            $row.append($('<td></td>').text(l('Notification:Category:' + key)));

            ['inApp', 'email', 'digest', 'push'].forEach(function (channel) {
                var id = 'pref-' + channel + '-' + p.category;
                var $cell = $('<td class="text-center"></td>');
                $cell.append($('<input type="checkbox" class="form-check-input notif-pref-toggle">')
                    .attr({ id: id, 'data-channel': channel })
                    .prop('checked', !!p[channel]));
                $row.append($cell);
            });

            $body.append($row);
        });
    }

    // ─── Bu cihaz: masaüstü bildirimi ─────────────────────────────────────────
    // Durum TARAYICIDAN okunuyor (window.apyaDesktopNotifications — genel demetteki
    // notification-bell.js kuruyor). Sunucuda "masaüstü açık" diye bir alan yok:
    // olsaydı izin tarayıcı ayarından geri alındığında ekran açık gösterip
    // kullanıcıyı yanıltırdı.
    function renderDevicePanel() {
        var desktop = window.apyaDesktopNotifications;
        var $block = $('#notif-device-block');

        // Zil betiği yüklenmediyse (ör. demet sırası değişti) blok hiç çıkmasın —
        // yarım çalışan bir anahtar göstermek hiç göstermemekten kötü.
        if (!desktop) { $block.addClass('d-none'); return; }

        var state = desktop.state();

        $('#notif-device-title').text(l('Notifications:Desktop:Title'));
        $('#notif-device-hint').text(l('Notifications:Desktop:BackgroundOnlyHint'));
        $('#notif-device-enable').text(l('Notifications:Desktop:Enable'));
        $('#notif-device-test').text(l('Notifications:Desktop:Test'));
        $('#notif-device-help').text(l('Notifications:Desktop:HowTo'));
        $('#notif-device-help-text').text(l('Notifications:Desktop:HowToHelp'));

        // B-14 · iPhone/iPad Safari sekmesinde bildirim API'si yoktur; ana ekrana eklenen uygulamada vardır.
        var iosNotInstalled = (/iPhone|iPad|iPod/.test(navigator.userAgent || '')
                || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1))
            && !((window.matchMedia && window.matchMedia('(display-mode: standalone)').matches) || navigator.standalone === true);

        var statusText = {
            NotSupported:         l(iosNotInstalled ? 'Notifications:Desktop:StatusIosInstall' : 'Notifications:Desktop:StatusUnsupported'),
            NotRequested:         l('Notifications:Desktop:StatusNotRequested'),
            PermissionDenied:     l('Notifications:Desktop:StatusDenied'),
            PermissionGranted:    l('Notifications:Desktop:StatusOn'),
            DisabledOnThisDevice: l('Notifications:Desktop:StatusOff')
        };
        $('#notif-device-status').text(statusText[state] || '');

        // Anahtar yalnız izin verilmişken anlamlı. İzin istenmemişse "Aç" düğmesi,
        // reddedilmişse yalnız yönlendirme görünür — reddedilmiş izinde tarayıcı
        // API'si yeniden çağrılmaz (sessizce reddeder, kullanıcı hiçbir şey görmez).
        var granted = (state === 'PermissionGranted' || state === 'DisabledOnThisDevice');

        $('#notif-device-switch').toggleClass('d-none', !granted);
        $('#notif-device-toggle').prop('checked', state === 'PermissionGranted');
        $('#notif-device-enable').toggleClass('d-none', state !== 'NotRequested');
        $('#notif-device-test').toggleClass('d-none', state !== 'PermissionGranted');
        $('#notif-device-help').toggleClass('d-none', state !== 'PermissionDenied');
        $('#notif-device-hint').toggleClass('d-none', !granted);

        if (state !== 'PermissionDenied') { $('#notif-device-help-text').addClass('d-none'); }

        // Uygulama KAPALIYKEN bildirim (web push): yalnız bu cihazda açıkken anlamlı.
        var $push = $('#notif-device-push').addClass('d-none');
        if (state === 'PermissionGranted' && desktop.push) {
            desktop.push.status().then(function (status) {
                var text = {
                    Subscribed: l('Notifications:Push:Subscribed'),
                    NotSubscribed: l('Notifications:Push:NotSubscribed'),
                    Unsupported: l('Notifications:Push:Unsupported')
                }[status];
                $push.text(text || '').toggleClass('d-none', !text);
            });
        }
    }

    // ─── Kayıtlı cihazlar (web push abonelikleri) ────────────────────────────
    // Kullanıcı bildirim alan diğer cihazlarını görür ve kaldırır. "Bu cihaz"
    // satırı, tarayıcının kendi abonelik adresinin özeti sunucudaki özetle
    // eşleşince işaretlenir; adresin kendisi sunucudan dönmez.
    var deviceService = apya.platform.notifications.notificationDevice;

    function currentEndpointHash() {
        if (!('serviceWorker' in navigator) || !window.crypto || !window.crypto.subtle) {
            return Promise.resolve(null);
        }
        return navigator.serviceWorker.getRegistration('/').then(function (reg) {
            return reg ? reg.pushManager.getSubscription() : null;
        }).then(function (sub) {
            if (!sub) { return null; }
            return window.crypto.subtle.digest('SHA-256', new TextEncoder().encode(sub.endpoint)).then(function (buffer) {
                return Array.prototype.map.call(new Uint8Array(buffer), function (b) {
                    return ('0' + b.toString(16)).slice(-2);
                }).join('');
            });
        }).catch(function () { return null; });
    }

    function renderDevices() {
        var $block = $('#notif-devices').addClass('d-none');
        if (!deviceService) { return; }

        Promise.all([
            Promise.resolve(deviceService.getList({ abpHandleError: false })).catch(function () { return []; }),
            currentEndpointHash()
        ]).then(function (results) {
            var devices = results[0] || [];
            var currentHash = results[1];
            var $list = $('#notif-devices-list').empty();
            if (!devices.length) { return; }

            $('#notif-devices-title').text(l('Notifications:Devices:Title'));
            devices.forEach(function (d) {
                var isCurrent = !!currentHash && d.endpointHash === currentHash;
                var $row = $('<li class="d-flex align-items-center gap-2 py-1"></li>');
                var $text = $('<span class="flex-grow-1 text-sm"></span>')
                    .text(d.deviceLabel || l('Notifications:Devices:Unknown'));
                if (isCurrent) {
                    $text.append(' ').append($('<span class="badge text-bg-secondary"></span>').text(l('Notifications:Devices:ThisDevice')));
                }
                if (!d.isActive) {
                    $text.append(' ').append($('<span class="text-muted"></span>').text(l('Notifications:Devices:Inactive')));
                }
                if (d.lastSeenAt) {
                    $text.append($('<span class="text-muted"></span>')
                        .text(' · ' + new Date(d.lastSeenAt).toLocaleDateString('tr-TR')));
                }
                $row.append($text);
                $row.append($('<button type="button" class="btn btn-sm btn-outline-secondary notif-device-remove"></button>')
                    .attr({ 'data-id': d.id, 'data-current': isCurrent ? '1' : '0' })
                    .text(l('Notifications:Devices:Remove')));
                $list.append($row);
            });
            $block.removeClass('d-none');
        });
    }

    $('#notif-pref-modal').on('click', '.notif-device-remove', function () {
        var $btn = $(this).prop('disabled', true);
        var done = function () { renderDevicePanel(); renderDevices(); };

        // Bu cihazı kaldırmak = bu cihazda kapatmak: yoksa sayfa yenilenince abonelik
        // sessizce yeniden kurulurdu.
        if ($btn.attr('data-current') === '1') {
            $.when(window.apyaDesktopNotifications.setEnabledHere(false)).then(done, done);
            return;
        }

        Promise.resolve(deviceService.delete($btn.attr('data-id'))).then(done, done);
    });

    $('#notif-device-toggle').on('change', function () {
        // Abonelik kurulması / kaldırılması bitince durum satırı doğru yazılsın.
        var refresh = function () { renderDevicePanel(); renderDevices(); };
        $.when(window.apyaDesktopNotifications.setEnabledHere($(this).prop('checked')))
            .then(refresh, refresh);
        renderDevicePanel();
    });

    $('#notif-device-enable').on('click', function () {
        window.apyaDesktopNotifications.request().then(function (state) {
            renderDevicePanel();
            if (state === 'PermissionGranted') {
                abp.notify.success(l('Notifications:Desktop:Enabled'));
            }
        });
    });

    $('#notif-device-test').on('click', function () {
        // force=true: normalde sayfa gözün önündeyken işletim sistemi bildirimi
        // gösterilmez, ama kullanıcı burada bilerek "göster" diyor.
        var shown = window.apyaDesktopNotifications.show({
            title: 'Apya',
            body: l('Notifications:Desktop:TestBody'),
            severity: SEVERITY.NORMAL
        }, true);

        if (!shown) { abp.notify.warn(l('Notifications:Desktop:StatusUnsupported')); }
    });

    $('#notif-device-help').on('click', function () {
        $('#notif-device-help-text').toggleClass('d-none');
    });

    // Sessiz saatler (kullanıcı kararı 2026-10-19): yalnız tarayıcı bildirimini pencere sonuna erteler.
    function renderQuietHours(quiet) {
        $('#notif-quiet-toggle').prop('checked', quiet.enabled);
        $('#notif-quiet-start').val(quiet.start);
        $('#notif-quiet-end').val(quiet.end);
        $('#notif-quiet-times').toggleClass('d-none', !quiet.enabled);
    }

    $('#notif-pref-modal').on('show.bs.modal', function () {
        renderDevicePanel();
        renderDevices();
        notificationService.getPreferences().then(renderPreferences);
        notificationService.getQuietHours().then(renderQuietHours);
        notificationService.getLockScreen().then(function (lock) {
            $('#notif-lock-toggle').prop('checked', lock.titleOnly);
        });
    });

    // Kilit ekranı içeriği (kullanıcı kararı 2026-10-19).
    $('#notif-pref-modal').on('change', '#notif-lock-toggle', function () {
        var $toggle = $(this);
        notificationService.updateLockScreen({ titleOnly: $toggle.prop('checked') })
            .then(function () { abp.notify.success('Kilit ekranı tercihi kaydedildi.'); })
            .catch(function () { $toggle.prop('checked', !$toggle.prop('checked')); });
    });

    $('#notif-pref-modal').on('change', '#notif-quiet-toggle, #notif-quiet-start, #notif-quiet-end', function () {
        var input = {
            enabled: $('#notif-quiet-toggle').prop('checked'),
            start: $('#notif-quiet-start').val(),
            end: $('#notif-quiet-end').val()
        };
        $('#notif-quiet-times').toggleClass('d-none', !input.enabled);

        notificationService.updateQuietHours(input)
            .then(function () { abp.notify.success('Sessiz saatler kaydedildi.'); })
            .catch(function () {
                // Sunucu reddettiyse (ör. başlangıç = bitiş) ekran kayıtlı değeri göstersin.
                notificationService.getQuietHours().then(renderQuietHours);
            });
    });

    $('#notif-pref-modal').on('change', '.notif-pref-toggle', function () {
        var $row = $(this).closest('tr');
        var category = parseInt($row.attr('data-category'), 10);
        var inApp = $row.find('[data-channel="inApp"]').prop('checked');
        var email = $row.find('[data-channel="email"]').prop('checked');
        var digest = $row.find('[data-channel="digest"]').prop('checked');
        var push = $row.find('[data-channel="push"]').prop('checked');

        notificationService.updatePreference({ category: category, inApp: inApp, email: email, digest: digest, push: push })
            .then(function () { abp.notify.success('Tercih kaydedildi.'); })
            .catch(function () {
                // Sunucu reddettiyse kutuyu geri al — ekran gerçeği yansıtsın.
                $(this).prop('checked', !$(this).prop('checked'));
            }.bind(this));
    });

    $list.on('click', '.delete-notif', function () {
        var id = $(this).data('id');
        abp.message.confirm('Bildirim silinsin mi?', function (confirmed) {
            if (!confirmed) return;
            notificationService.delete(id).then(function () {
                abp.notify.info('Bildirim silindi.');
                reload();
            });
        });
    });

    // Avatar menüsü "Bildirim tercihleri" derin bağlantısı (Avatar Profil
    // Menüsü handoff, 2026-09-06) — ProductTour'un `?tur=1` deseniyle AYNI:
    // modal açılır, adres yenilemede tekrar açılmasın diye temizlenir.
    if (/[?&]tercihler=1(&|$)/.test(location.search)) {
        new bootstrap.Modal(document.getElementById('notif-pref-modal')).show();
        if (window.history && history.replaceState) {
            var q = location.search.replace(/([?&])tercihler=1(&|$)/, '$1').replace(/[?&]$/, '');
            history.replaceState(null, '', location.pathname + q + location.hash);
        }
    }

    reload();
});
