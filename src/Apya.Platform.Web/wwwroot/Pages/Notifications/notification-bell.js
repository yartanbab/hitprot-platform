(function($) {
    var notificationService = null;
    function getService() {
        if (!notificationService && window.apya && apya.platform && apya.platform.notifications) {
            notificationService = apya.platform.notifications.notification;
        }
        return notificationService;
    }

    var $badge = $('#notification-unread-badge');
    var $container = $('#notification-items-list');
    var isListOpen = false;
    // Panel kapsamı: 'unread' (varsayılan, rozetle aynı şeyi gösterir) ya da 'all'.
    // Okunan bildirim silinmez; 'all' onu geçmiş olarak gösterir.
    var scope = 'unread';

    // Aciliyet: sunucudaki NotificationSeverity ile aynı sıra (Info<Normal<High<Critical).
    var SEVERITY = { INFO: 1, NORMAL: 2, HIGH: 3, CRITICAL: 4 };

    // ─── Masaüstü bildirimi ────────────────────────────────────────────────────
    // Faz 1 kapsamı: SAYFA AÇIKKEN gelen SignalR olayını işletim sistemi
    // bildirimine çevirmek. Bunun için Web Push GEREKMEZ — abonelik, VAPID ve
    // sunucu tarafı gönderici yalnız tarayıcı KAPALIYKEN bildirim için gerekli
    // ve o Faz 2'nin işi (bkz. docs/design/bildirim-sistemi/02-coklu-kanal-plan.md).
    // Modül dışarıya açılıyor: /Notifications tercihler ekranı aynı durumu okuyup
    // yazıyor, izin mantığı iki yere kopyalanmasın diye.
    var DESKTOP = (function() {
        var LS_ENABLED = 'apya.notif.desktop.enabled';
        var LS_PROMPT  = 'apya.notif.desktop.promptDismissed';

        // localStorage gizli sekmede ve site verisi kapalıyken ERİŞİMDE HATA ATAR;
        // bildirim akışı buna takılmasın diye her okuma/yazma sarmalanıyor.
        function read(key) {
            try { return window.localStorage.getItem(key); } catch (e) { return null; }
        }
        function write(key, value) {
            try { window.localStorage.setItem(key, value); } catch (e) { /* yoksay */ }
        }

        function supported() { return typeof window.Notification === 'function'; }

        // Cihaz anahtarı yerelde tutuluyor, sunucuda değil: "bu ekranda bildirim
        // göster" kararı cihaza aittir — ofis bilgisayarında kapatmak kullanıcının
        // dizüstünü etkilememeli. İzin verilmiş olması niyet beyanı sayılır,
        // bu yüzden varsayılan AÇIK.
        function enabledHere() { return read(LS_ENABLED) !== '0'; }

        // Tarayıcı izni + cihaz anahtarı tek duruma indirgenir. Ekran bu durumu
        // gösterir; "açık" yazıp aslında kapalı olma hâli böyle engelleniyor.
        // Faz 2'de 'PermissionGranted' ikiye ayrılacak: sunucuda abonelik varsa
        // 'Subscribed' (tarayıcı kapalıyken de gelir), yoksa yalnız bu oturum.
        function state() {
            if (!supported())                          { return 'NotSupported'; }
            if (Notification.permission === 'denied')   { return 'PermissionDenied'; }
            if (Notification.permission === 'default')  { return 'NotRequested'; }
            return enabledHere() ? 'PermissionGranted' : 'DisabledOnThisDevice';
        }

        function request() {
            if (!supported()) { return Promise.resolve('NotSupported'); }

            // 'denied' iken TEKRAR SORULMAZ: tarayıcı çağrıyı sessizce reddeder,
            // kullanıcı hiçbir diyalog görmez ama "açılmadı" hissiyle kalır.
            // Bu durumda yapılacak şey tarayıcı ayarına yönlendirmek (tercih ekranı).
            if (Notification.permission !== 'default') { return Promise.resolve(state()); }

            // Promise.resolve sarmalı eski Safari için: orada requestPermission
            // geri çağırma alır ve undefined döner; izni yine de sonradan okuyoruz.
            return Promise.resolve(Notification.requestPermission()).then(function() {
                if (Notification.permission === 'granted') { write(LS_ENABLED, '1'); }
                return state();
            });
        }

        function setEnabledHere(on) { write(LS_ENABLED, on ? '1' : '0'); }

        function promptDismissed() { return read(LS_PROMPT) === '1'; }
        function dismissPrompt()   { write(LS_PROMPT, '1'); }

        // force: yalnız kullanıcının "bu cihazda dene" düğmesi için.
        function show(payload, force) {
            if (state() !== 'PermissionGranted') { return false; }

            // Kural: uygulama gözün önündeyse işletim sistemi bildirimi GÖSTERİLMEZ.
            // Zil rozeti ve anlık uyarı aynı şeyi zaten söylüyor; ikisi birden
            // aynı olay için iki kez rahatsız etmek olur. Değer, uygulama arka
            // plandayken ortaya çıkıyor.
            if (!force && document.visibilityState === 'visible') { return false; }

            try {
                var options = {
                    body: payload.body || '',
                    icon: '/brand/icon-192.png',
                    // Aynı kullanıcının birden çok sekmesi açıkken her sekme
                    // göstermeye çalışır; aynı `tag` işletim sisteminde bunları
                    // TEK bildirimde toplar (sunucu artık satır kimliğini yolluyor).
                    tag: payload.id ? 'apya-' + payload.id : undefined,
                    requireInteraction: (payload.severity || 0) >= SEVERITY.CRITICAL
                };

                var notification = new Notification(payload.title || 'APYA', options);
                notification.onclick = function() {
                    window.focus();
                    notification.close();
                    // Derin link sunucuda türetiliyor (NotificationTypeRegistry);
                    // istemci adres kurmaya çalışmaz.
                    if (payload.deepLinkUrl) { window.location.href = payload.deepLinkUrl; }
                };
                return true;
            } catch (e) {
                // Android Chrome sayfa bağlamında `new Notification`'ı reddeder ve
                // service worker üzerinden gösterim ister; hata akışı kesmesin.
                console.warn('[NotificationBell] masaüstü bildirimi gösterilemedi', e);
                return false;
            }
        }

        return {
            supported: supported,
            state: state,
            request: request,
            setEnabledHere: setEnabledHere,
            promptDismissed: promptDismissed,
            dismissPrompt: dismissPrompt,
            show: show
        };
    })();

    // ─── Web push aboneliği (NTF-08 Faz 2) ────────────────────────────────────
    // Sayfa KAPALIYKEN bildirim: tarayıcı, bildirim servisine abone olur; sunucu o
    // aboneliğe şifreli mesaj yollar; mesajı service worker (/sw.js) gösterir.
    // Abonelik yalnız kullanıcı masaüstü bildirimine İZİN VERMİŞ ve bu cihazda
    // AÇIK bırakmışsa kurulur — ayrı bir izin sorusu yoktur.
    var PUSH = (function() {
        // Sunucuya bildirilen son abonelik adresi. Oturum deposunda: her sayfa
        // yüklemesinde sunucuya gidilmesin, ama tarayıcı aboneliği yenilerse
        // (adres değişir) fark edilip yeniden bildirilsin.
        var SS_SYNCED = 'apya.notif.push.endpoint';
        // Kanal bu kurulumda kapalıysa (VAPID anahtarı tanımlı değil) oturum boyunca
        // bir daha sorulmaz ve service worker KAYDEDİLMEZ: kapalı kurulumda davranış değişmez.
        var SS_OFF = 'apya.notif.push.off';
        var QUIET = { abpHandleError: false };

        function readSynced() {
            try { return window.sessionStorage.getItem(SS_SYNCED); } catch (e) { return null; }
        }
        function writeSynced(value) {
            try {
                if (value) { window.sessionStorage.setItem(SS_SYNCED, value); }
                else { window.sessionStorage.removeItem(SS_SYNCED); }
            } catch (e) { /* yoksay */ }
        }

        function supported() {
            return 'serviceWorker' in navigator && 'PushManager' in window;
        }

        function knownOff() {
            try { return window.sessionStorage.getItem(SS_OFF) === '1'; } catch (e) { return false; }
        }
        function markOff() {
            try { window.sessionStorage.setItem(SS_OFF, '1'); } catch (e) { /* yoksay */ }
        }

        // Proxy çağrı anında aranır: zil betiği proxy betiğinden önce yüklenebilir.
        function deviceService() {
            return window.apya && apya.platform && apya.platform.notifications
                && apya.platform.notifications.notificationDevice;
        }

        function toBytes(base64Url) {
            var padded = (base64Url + '==='.slice((base64Url.length + 3) % 4)).replace(/-/g, '+').replace(/_/g, '/');
            var raw = window.atob(padded);
            var bytes = new Uint8Array(raw.length);
            for (var i = 0; i < raw.length; i++) { bytes[i] = raw.charCodeAt(i); }
            return bytes;
        }

        function sameKey(subscription, keyBytes) {
            var current = subscription.options && subscription.options.applicationServerKey;
            if (!current) { return true; } // tarayıcı anahtarı göstermiyor: aynı varsay
            var a = new Uint8Array(current);
            if (a.length !== keyBytes.length) { return false; }
            for (var i = 0; i < a.length; i++) { if (a[i] !== keyBytes[i]) { return false; } }
            return true;
        }

        function registration() {
            return navigator.serviceWorker.register('/sw.js', { scope: '/' })
                .then(function() { return navigator.serviceWorker.ready; });
        }

        // Aboneliği kurar ve sunucuya bildirir. Tekrarlanabilir: abonelik zaten
        // bildirilmişse sunucuya hiç gidilmez. Hata bildirim akışını KESMEZ.
        function sync() {
            var service = deviceService();
            if (!supported() || !service || DESKTOP.state() !== 'PermissionGranted') {
                return Promise.resolve(false);
            }

            if (knownOff()) { return Promise.resolve(false); }

            // Daha önce bildirilmiş abonelik varsa yapılandırma sorulmaz (ağ isteği yok).
            var config = readSynced()
                ? Promise.resolve(null)
                : Promise.resolve(service.getWebPushConfig(QUIET));

            return config.then(function(known) {
                if (known && (!known.enabled || !known.publicKey)) {
                    markOff();
                    return false;
                }

                return registration().then(function(reg) {
                  return reg.pushManager.getSubscription().then(function(existing) {
                    if (existing && readSynced() === existing.endpoint) { return true; }

                    return Promise.resolve(known || service.getWebPushConfig(QUIET)).then(function(config) {
                        if (!config || !config.enabled || !config.publicKey) { markOff(); return false; }

                        var key = toBytes(config.publicKey);
                        // Sunucu anahtarı değiştiyse eski abonelik artık işe yaramaz.
                        var fresh = existing && !sameKey(existing, key)
                            ? existing.unsubscribe().then(function() { return null; })
                            : Promise.resolve(existing);

                        return fresh.then(function(sub) {
                            return sub || reg.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: key });
                        }).then(function(sub) {
                            var json = sub.toJSON();
                            return Promise.resolve(service.subscribeWebPush({
                                endpoint: sub.endpoint,
                                p256dh: json.keys.p256dh,
                                auth: json.keys.auth,
                                userAgent: navigator.userAgent
                            }, QUIET)).then(function() {
                                writeSynced(sub.endpoint);
                                return true;
                            });
                        });
                    });
                  });
                });
            }).catch(function(e) {
                console.warn('[NotificationBell] web push aboneliği kurulamadı', e);
                return false;
            });
        }

        // Çıkışta ve "bu cihazda kapat"ta: abonelik hem sunucudan hem tarayıcıdan
        // kaldırılır. Ortak bilgisayarda sonraki kişi öncekinin bildirimini görmesin.
        function unsubscribe() {
            writeSynced(null);
            if (!supported()) { return Promise.resolve(false); }

            return navigator.serviceWorker.getRegistration('/').then(function(reg) {
                return reg ? reg.pushManager.getSubscription() : null;
            }).then(function(sub) {
                if (!sub) { return false; }
                var service = deviceService();
                var tell = service
                    ? Promise.resolve(service.unsubscribeWebPush({ endpoint: sub.endpoint }, QUIET)).catch(function() { })
                    : Promise.resolve();
                return tell.then(function() { return sub.unsubscribe(); }).then(function() { return true; });
            }).catch(function(e) {
                console.warn('[NotificationBell] web push aboneliği kaldırılamadı', e);
                return false;
            });
        }

        // Tercih ekranı için: 'Unsupported' | 'Subscribed' | 'NotSubscribed'.
        function status() {
            if (!supported()) { return Promise.resolve('Unsupported'); }
            return navigator.serviceWorker.getRegistration('/').then(function(reg) {
                return reg ? reg.pushManager.getSubscription() : null;
            }).then(function(sub) { return sub ? 'Subscribed' : 'NotSubscribed'; })
              .catch(function() { return 'NotSubscribed'; });
        }

        // Bu sekme, sunucuya bildirilmiş bir abonelik biliyor mu (çıkışta kaldırılacak bir şey var mı).
        function hasSynced() { return !!readSynced(); }

        return { supported: supported, sync: sync, unsubscribe: unsubscribe, status: status, hasSynced: hasSynced };
    })();

    // İzin verilince ve cihaz anahtarı açılınca abonelik kurulur; kapatılınca kaldırılır.
    var requestPermission = DESKTOP.request;
    DESKTOP.request = function() {
        return requestPermission().then(function(state) {
            if (state === 'PermissionGranted') { PUSH.sync(); }
            return state;
        });
    };
    var setEnabledHere = DESKTOP.setEnabledHere;
    DESKTOP.setEnabledHere = function(on) {
        setEnabledHere(on);
        return on ? PUSH.sync() : PUSH.unsubscribe();
    };
    DESKTOP.push = PUSH;

    // Çıkış: önce abonelikten çık, sonra çıkış adresine git. Abonelik kaldırma
    // takılırsa çıkış ENGELLENMEZ (1,5 sn sonra yine gidilir).
    document.addEventListener('click', function(e) {
        var link = e.target && e.target.closest ? e.target.closest('a[href]') : null;
        if (!link || !/\/Account\/Logout(\?|$)/i.test(link.getAttribute('href') || '')) { return; }
        // Abonelik yoksa (kanal kapalı, izin verilmemiş) çıkışa HİÇ dokunulmaz.
        if (link.getAttribute('data-push-done') === '1' || !PUSH.supported() || !PUSH.hasSynced()) { return; }

        e.preventDefault();
        e.stopPropagation();
        var go = function() {
            link.setAttribute('data-push-done', '1');
            link.click();
        };
        var timer = window.setTimeout(go, 1500);
        PUSH.unsubscribe().then(function() {
            window.clearTimeout(timer);
            go();
        });
    }, true);

    window.apyaDesktopNotifications = DESKTOP;

    // N-01 · Anlık kanal (SignalR) bağlı mı? Değilse sayaç yedek tazelemeyle güncel tutulur.
    var live = false;

    function init() {
        // İzin önceden verilmişse abonelik sessizce kurulur / tazelenir.
        PUSH.sync();

        // Uygulama açılışında okunmamışlar sağ üstte kart olarak (oturumda bir kez).
        CARDS.startup();

        // --- SignalR Bağlantısı ---
        if (typeof signalR !== "undefined") {
            var connection = new signalR.HubConnectionBuilder()
                .withUrl("/notification-hub")
                .withAutomaticReconnect()
                .build();

            connection.on("ReceiveNotification", function(notificationDto) {
                live = true;
                refreshBadge();
                CARDS.show(notificationDto);
                DESKTOP.show(notificationDto);
                if (isListOpen) {
                    fetchNotifications();
                }
            });

            // Bildirim okundu/silindi — bu kullanıcının diğer sekmeleri de eşitlensin.
            connection.on("NotificationCountChanged", function() {
                refreshBadge();
                if (isListOpen) {
                    fetchNotifications();
                }
            });

            // N-01 · Bağlantı artık HER sayfada kurulur. Geçici kopmalar (uyku, ağ değişimi, sunucu
            // yeniden başlatma) eskiden her sayfada balon üretirdi; şimdi sessizce yeniden bağlanılır,
            // kopukken sayaç aşağıdaki yedek tazelemeyle güncel tutulur. Bağlantı tamamen düşerse
            // kullanıcıya bir kez, kalıcı olmayan bir uyarı gösterilir.
            var l = abp.localization.getResource('Platform');
            var lostNotified = false;

            connection.onreconnecting(function(error) {
                live = false;
                console.warn('[NotificationHub] reconnecting:', error);
            });

            connection.onreconnected(function() {
                live = true;
                lostNotified = false;
                refreshBadge(); // kopukken kaçan bildirimler sayaca yansısın
            });

            connection.onclose(function(error) {
                live = false;
                console.warn('[NotificationHub] connection closed:', error);
                if (!lostNotified && document.visibilityState === 'visible') {
                    lostNotified = true;
                    abp.notify.warn(l('Connection:Lost'), l('Connection:Title'));
                }
                setTimeout(start, 30000);
            });

            var start = function () {
                connection.start()
                    .then(function () { live = true; refreshBadge(); })
                    .catch(function (err) {
                        live = false;
                        console.warn('[NotificationHub] bağlanılamadı: ' + err);
                        setTimeout(start, 30000);
                    });
            };
            start();
        }

        // N-01 · Yedek tazeleme: anlık kanal kurulamadıysa ya da koptuysa zil sayacı sekmeye
        // dönüşte ve sekme görünürken dakikada bir sunucudan okunur.
        document.addEventListener('visibilitychange', function () {
            if (document.visibilityState === 'visible') { refreshBadge(); }
        });
        setInterval(function () {
            if (!live && document.visibilityState === 'visible') { refreshBadge(); }
        }, 60000);

        // --- Event Handlers ---
        $('#notificationDropdown').on('show.bs.dropdown', function () {
            isListOpen = true;
            fetchNotifications();
            // Şerit her açılışta yeniden değerlendirilir: izin başka sekmede
            // verilmiş ya da tarayıcı ayarından geri alınmış olabilir.
            renderDesktopPrompt();
        });

        $('#notificationDropdown').on('hide.bs.dropdown', function () {
            isListOpen = false;
        });

        // Kapsam düğmeleri panelin içinde: tıklama belgeye ulaşırsa Bootstrap paneli kapatır.
        $(document).on('click', '#notification-list .apya-notif-scope-btn', function(e) {
            e.preventDefault();
            e.stopPropagation();
            scope = $(this).data('scope');
            $('#notification-list .apya-notif-scope-btn').each(function() {
                var on = $(this).data('scope') === scope;
                $(this).toggleClass('active', on).attr('aria-pressed', on ? 'true' : 'false');
            });
            fetchNotifications();
        });

        $(document).on('click', '#notification-items-list .notification-item', function() {
            var id = $(this).data('id');
            var url = $(this).data('url');
            var service = getService();
            // Zaten okunmuşsa yeniden işaretlemeye gerek yok; doğrudan kayda git.
            if ($(this).hasClass('is-read')) {
                if (url && url !== '#') { window.location.href = url; }
                return;
            }
            if (service) {
                service.markAsRead(id).then(function() {
                    if (url && url !== '#') {
                        window.location.href = url;
                    } else {
                        fetchNotifications();
                        refreshBadge();
                    }
                });
            }
        });

        $('#mark-all-as-read').click(function(e) {
            e.preventDefault();
            var service = getService();
            if (service) {
                service.markAllAsRead().then(function() {
                    setBadge(0);
                    fetchNotifications();
                    abp.notify.success("Tüm bildirimler okundu işaretlendi.");
                });
            }
        });

        // Şerit DOM'a sonradan giriyor: dinleyiciler delege ediliyor.
        $(document).on('click', '#notif-desktop-prompt [data-act="enable"]', function() {
            var l = abp.localization.getResource('Platform');
            DESKTOP.request().then(function(state) {
                $('#notif-desktop-prompt').remove();
                if (state === 'PermissionGranted') {
                    abp.notify.success(l('Notifications:Desktop:Enabled'));
                } else if (state === 'PermissionDenied') {
                    // Zorlama yok: ne olduğu söylenir, çözüm tercih ekranında.
                    abp.notify.info(l('Notifications:Desktop:StatusDenied'));
                }
            });
        });

        $(document).on('click', '#notif-desktop-prompt [data-act="dismiss"]', function() {
            DESKTOP.dismissPrompt();
            $('#notif-desktop-prompt').remove();
        });
    }

    // İzin şeridi. YALNIZ izin hiç istenmemişken ve kullanıcı kapatmamışken çıkar:
    // ilk girişte kimseye sorulmaz (kullanıcı zile bakmışsa bildirimle zaten
    // ilgileniyordur), reddedenin karşısına bir daha çıkmaz.
    function renderDesktopPrompt() {
        $('#notif-desktop-prompt').remove();

        if (DESKTOP.state() !== 'NotRequested' || DESKTOP.promptDismissed()) {
            return;
        }

        var l = abp.localization.getResource('Platform');
        var $cta = $('<li id="notif-desktop-prompt" class="apya-notif-cta"></li>');

        $cta.append($('<i class="fa fa-bell" aria-hidden="true"></i>'));
        $cta.append($('<span class="apya-notif-cta-text"></span>')
            .text(l('Notifications:Desktop:Prompt')));
        $cta.append($('<button type="button" class="btn btn-sm btn-primary" data-act="enable"></button>')
            .text(l('Notifications:Desktop:Enable')));
        $cta.append($('<button type="button" class="btn btn-sm btn-link apya-notif-cta-dismiss" data-act="dismiss"></button>')
            .text(l('Notifications:Desktop:DismissPrompt')));

        $cta.insertBefore('#notification-items-list');
    }

    // ─── Bildirim kartları (sağ üst, alt alta) ─────────────────────────────────
    // Bildirimler sistem balonlarından (abp.notify — "kaydedildi" vb., sağ alt) ayrı bir yığında,
    // zilin hemen altında görünür: bildirim zile aittir. İki kaynak var:
    //  1) Açılış: okunmamışların en önemlileri, oturumda BİR KEZ (MVC her sayfada yeniden yüklenir;
    //     işaret sessionStorage'da, sekme kapanınca sıfırlanır → bir sonraki açılışta yine gösterilir).
    //  2) Anlık (SignalR) gelen bildirim.
    // Kartı kapatmak bildirimi OKUNDU YAPMAZ; okundu yalnız karta tıklayıp kayda gidince işaretlenir.
    // Aciliyet: kritik kendiliğinden kapanmaz; yüksek 12 sn, diğerleri 8 sn (fare üstündeyken durur).
    var CARDS = (function() {
        var SS_SHOWN = 'apya.notif.startupShown';
        var STARTUP_MAX = 3;     // açılışta en fazla bu kadar kart; fazlası tek "+N" kartında
        var VISIBLE_MAX = 4;     // yığın bundan uzarsa en eski (kritik olmayan) kart düşer
        var $stack = null;

        function stack() {
            if ($stack && $stack.closest('body').length) { return $stack; }
            $stack = $('<div id="apya-notif-cards" class="apya-ncards" role="region" aria-live="polite"></div>')
                .attr('aria-label', 'Yeni bildirimler')
                .appendTo(document.body);
            position();
            return $stack;
        }

        // Yığın zilin altına hizalanır; başlık yüksekliği temaya/ekrana göre değişiyor.
        function position() {
            if (!$stack) { return; }
            var bell = document.getElementById('notification-bell-container');
            var top = bell ? Math.round(bell.getBoundingClientRect().bottom) + 8 : 72;
            $stack.css('top', Math.max(top, 8) + 'px');
        }
        $(window).on('resize', position);

        function lifetime(severity) {
            if (severity >= SEVERITY.CRITICAL) { return 0; }
            return severity >= SEVERITY.HIGH ? 12000 : 8000;
        }

        function dismiss($card) {
            window.clearTimeout($card.data('timer'));
            $card.addClass('is-leaving');
            window.setTimeout(function() { $card.remove(); }, 200);
        }

        function arm($card, ms) {
            if (!ms) { return; }
            var start = function() { $card.data('timer', window.setTimeout(function() { dismiss($card); }, ms)); };
            $card.on('mouseenter focusin', function() { window.clearTimeout($card.data('timer')); });
            $card.on('mouseleave focusout', start);
            start();
        }

        function trim() {
            var $cards = stack().children('.apya-ncard:not(.is-leaving)');
            var extra = $cards.length - VISIBLE_MAX;
            $cards.not('.sev-critical').slice(0, Math.max(extra, 0)).each(function() { dismiss($(this)); });
        }

        // Metin .text() ile basılır: başlık/gövde kullanıcı içeriği (yorum, görev adı) taşır.
        function show(dto) {
            var severity = dto.severity || 0;
            var body = (dto.body || '').length > 160 ? dto.body.substring(0, 157) + '…' : (dto.body || '');
            var $card = $('<div class="apya-ncard" role="article"></div>').addClass(severityClass(severity));

            var $main = $('<button type="button" class="apya-ncard-main"></button>');
            $main.append($('<span class="apya-ncard-icon" aria-hidden="true"></span>')
                .append($('<i></i>').addClass(dto.icon || 'fa fa-bell')));
            var $text = $('<span class="apya-ncard-text"></span>');
            $text.append($('<span class="apya-ncard-title"></span>').text(dto.title || 'Yeni bildirim'));
            if (body) { $text.append($('<span class="apya-ncard-body"></span>').text(body)); }
            var when = dto.lastOccurredAt || dto.creationTime;
            if (when && window.moment) {
                $text.append($('<span class="apya-ncard-time"></span>').text(moment(when).fromNow()));
            }
            $main.append($text);

            $main.on('click', function() {
                var go = function() {
                    if (dto.deepLinkUrl) { window.location.href = dto.deepLinkUrl; }
                    else { window.location.href = '/Notifications'; }
                };
                var service = getService();
                if (service && dto.id) { service.markAsRead(dto.id).then(go, go); } else { go(); }
            });

            var $close = $('<button type="button" class="apya-ncard-close" aria-label="Kapat"><i class="fa fa-xmark" aria-hidden="true"></i></button>');
            $close.on('click', function() { dismiss($card); });

            $card.append($main, $close).appendTo(stack());
            arm($card, lifetime(severity));
            trim();
        }

        function showMore(count) {
            var $card = $('<div class="apya-ncard apya-ncard-more" role="article"></div>');
            var $main = $('<a class="apya-ncard-main" href="/Notifications"></a>');
            $main.append($('<span class="apya-ncard-icon" aria-hidden="true"><i class="fa fa-layer-group"></i></span>'));
            $main.append($('<span class="apya-ncard-text"></span>')
                .append($('<span class="apya-ncard-title"></span>').text('+' + count + ' bildirim daha'))
                .append($('<span class="apya-ncard-body"></span>').text('Tümünü görmek için tıklayın')));
            var $close = $('<button type="button" class="apya-ncard-close" aria-label="Kapat"><i class="fa fa-xmark" aria-hidden="true"></i></button>');
            $close.on('click', function() { dismiss($card); });
            $card.append($main, $close).appendTo(stack());
            arm($card, 10000);
        }

        function shownThisSession() {
            try { return window.sessionStorage.getItem(SS_SHOWN) === '1'; } catch (e) { return true; }
        }
        function markShown() {
            try { window.sessionStorage.setItem(SS_SHOWN, '1'); } catch (e) { /* yoksay */ }
        }

        // Oturumun ilk sayfası: en önemli okunmamışlar, önem sırasıyla yukarıdan aşağı.
        function startup() {
            if (shownThisSession()) { return; }
            var service = getService();
            if (!service) { return; }
            markShown(); // istek başarısız olsa da her sayfada yeniden denenmez

            service.getMyNotifications({ maxResultCount: STARTUP_MAX, isRead: false, sort: 1 /* Importance */ })
                .then(function(result) {
                    var items = result.items || [];
                    items.forEach(function(item, i) {
                        // Kademeli giriş: kartlar sırayla, yukarıdan aşağı belirir.
                        window.setTimeout(function() { show(item); }, i * 150);
                    });
                    var rest = (result.totalCount || 0) - items.length;
                    if (rest > 0) {
                        window.setTimeout(function() { showMore(rest); }, items.length * 150);
                    }
                })
                .catch(function(err) { console.warn('[NotificationBell] açılış kartları alınamadı', err); });
        }

        return { show: show, startup: startup };
    })();

    // --- Badge Güncelleme ---
    // Rozet her zaman sunucudaki gerçek sayıyı gösterir. (Önceden yerel +1/-1
    // aritmetiğiyle takip ediliyordu; ikinci sekme veya başka cihazda sapıyordu.)
    function setBadge(count) {
        if (!count || count <= 0) {
            $badge.addClass('d-none').text('0');
        } else {
            $badge.removeClass('d-none').text(count > 99 ? '99+' : count);
        }
        setIconBadge(count);
    }

    // Ana ekran ikonundaki sayı — yalnız yüklü uygulamada görünür; desteklemeyen tarayıcıda sessiz geçer.
    // Uygulama kapalıyken sayıyı service worker push gövdesinden (unreadCount) yazar.
    function setIconBadge(count) {
        if (!('setAppBadge' in navigator)) { return; }
        var done = count > 0 ? navigator.setAppBadge(count) : navigator.clearAppBadge();
        Promise.resolve(done).catch(function() { /* rozet izni yok */ });
    }

    function refreshBadge() {
        var service = getService();
        if (!service) return;
        service.getUnreadCount()
            .then(setBadge)
            .catch(function(err) { console.error('[NotificationBell] sayaç alınamadı', err); });
    }

    // --- Bildirimleri Getir ---
    function fetchNotifications() {
        var service = getService();
        if (!service) {
            console.warn("Bildirim servisi henüz hazır değil...");
            return;
        }

        // Aciliyet sıralı çekiliyor: kritik olan, daha yeni ama önemsiz olanın
        // altında kalmasın. Bölümlere ayırmayı istemci yapıyor.
        // 'Tümü' kapsamında ise geçmiş akışı: en son olay üstte, okunmuşlar dahil.
        var all = scope === 'all';
        var input = { maxResultCount: all ? 15 : 8, sort: all ? 0 /* Recent */ : 1 /* Importance */ };
        if (!all) { input.isRead = false; }

        service.getMyNotifications(input).then(function(result) {
            $container.empty();

            if (result.items.length === 0) {
                $container.append($('<div class="apya-notif-empty"></div>')
                    .text(all ? 'Henüz bildiriminiz yok.' : 'Okunmamış bildiriminiz yok.'));
                return;
            }

            if (all) {
                appendItems(result.items);
                return;
            }

            var important = result.items.filter(function(i) { return i.severity >= SEVERITY.HIGH; });
            var others    = result.items.filter(function(i) { return i.severity <  SEVERITY.HIGH; });

            // Hiyerarşi: önce "Önemli", sonra geri kalanı. Tek bölüm varsa
            // başlık gösterilmiyor — tek başlıklı liste gürültüden ibaret.
            if (important.length && others.length) {
                appendSection('Önemli', important);
                appendSection('Diğer', others);
            } else {
                appendItems(result.items);
            }
        }).catch(function(err) {
            $container.empty().append('<div class="apya-notif-empty text-danger">Bildirimler yüklenirken bir hata oluştu.</div>');
            console.error(err);
        });
    }

    function appendSection(label, items) {
        $container.append($('<div class="apya-notif-section"></div>').text(label));
        appendItems(items);
    }

    function appendItems(items) {
        items.forEach(function(item) {
            $container.append(buildItem(item));
        });
    }

    function severityClass(severity) {
        if (severity >= SEVERITY.CRITICAL) return 'sev-critical';
        if (severity >= SEVERITY.HIGH)     return 'sev-high';
        return '';
    }

    // jQuery ile kurulup .text() kullanılıyor: başlık/gövde kullanıcı içeriği
    // (yorum metni, görev adı) taşıyor, şablon dizesine gömülmemeli.
    function buildItem(item) {
        var $row = $('<div class="notification-item"></div>')
            .addClass(item.isRead ? 'is-read' : 'unread')
            .addClass(severityClass(item.severity))
            .attr('data-id', item.id)
            .attr('data-url', item.deepLinkUrl || '#');

        $row.append($('<div class="apya-notif-icon"></div>')
            .append($('<i></i>').addClass(item.icon || 'fa fa-bell')));

        var $body = $('<div class="apya-notif-body"></div>');
        var $title = $('<div class="apya-notif-title"></div>').append($('<span></span>').text(item.title));

        if (item.occurrenceCount > 1) {
            $title.append($('<span class="apya-notif-count"></span>').text(item.occurrenceCount));
        }

        $body.append($title);
        $body.append($('<div class="notification-text"></div>').text(item.body));
        $body.append($('<div class="notification-time"></div>')
            .append('<i class="fa fa-clock me-1"></i>')
            .append(document.createTextNode(moment(item.lastOccurredAt || item.creationTime).fromNow())));

        return $row.append($body);
    }

    // ABP ve DOM hazır olduğunda başlat. Betik global demette: giriş/kayıt sayfalarında oturum yok,
    // hub müzakeresi ve sayaç isteği 401 dönüp konsola hata basıyordu — oturumsuz hiç başlamaz.
    $(function() {
        if (!(window.abp && abp.currentUser && abp.currentUser.isAuthenticated)) { return; }
        init();
    });

})(jQuery);
