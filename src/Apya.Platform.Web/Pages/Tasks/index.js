// Görevler konsolu — Proje Detay konsolunun tasarım/etkileşim dili tüm projelere
// uyarlanmış hâli. Jenerik parçalar /js/apya-task-console.js'te; burada yalnız
// bu sayfaya özel olan var: proje filtresi + PROJE kolonu, alt görev hiyerarşisi,
// kanban/gantt bağlantısı ve AI taslak akışı.
$(function () {
    var taskService = apya.platform.tasks.task;
    var console_ = apya.taskConsole;

    var createModal = new abp.ModalManager(abp.appPath + 'Tasks/CreateModal');
    var importModal = new abp.ModalManager(abp.appPath + 'Tasks/ImportModal');
    // editModal: apya.taskDetail kuyruk köprüsü sayesinde her zaman hazır.
    var _oldModal = new abp.ModalManager(abp.appPath + 'Tasks/EditModal');
    var editModal = {
        open: function (arg) {
            if (window.apya && window.apya.taskDetail) {
                window.apya.taskDetail.open(arg);
            } else {
                _oldModal.open(arg);
            }
        },
        onResult: function (fn) {
            _oldModal.onResult(fn);
            if (window.apya && window.apya.taskDetail && window.apya.taskDetail.onResult) {
                window.apya.taskDetail.onResult(fn);
            }
        }
    };

    // Yetkiler sunucuda karara bağlanıp kök elemana yazılıyor (bkz. Index.cshtml).
    var $root = $('.apya-task-console');
    var canChangeStatus = $root.data('can-change-status') === true;
    var canDeleteTasks = $root.data('can-delete-tasks') === true;
    var canEditTasks = $root.data('can-edit-tasks') === true;
    var canBulk = $root.data('can-bulk') === true;

    var OPEN_STATUSES = [1, 2, 3]; // Todo/InProgress/InReview — Done(4) ve Cancelled(0) hariç
    var CURRENT_USER_ID = (abp.currentUser && abp.currentUser.id) || '';

    // Sözcükler tr.json'daki Tasks:Status:* ile birebir — durum çipi, filtre
    // chip'i ve toplu işlem menüsü aynı durumu aynı adla anmalı.
    var STATUS_LABELS = { '': 'tümü', '0': 'İptal', '1': 'Yapılacak', '2': 'Sürüyor', '3': 'Testte', '4': 'Tamamlandı' };
    var PRIORITY_LABELS = { '': 'tümü', '1': 'Düşük', '2': 'Orta', '3': 'Yüksek', '4': 'Kritik' };

    // ─── Filtre state'i ────────────────────────────────────────────────────
    // Şerit barları ve chip'ler AYNI state'i okur/yazar — iki ayrı mekanizma yok.
    var state = console_.createState({
        status: '', assignee: '', project: '', priority: '',
        minDue: '', maxDue: '',
        overdue: false, due7: false, mine: false, open: false
    });
    state.readUrl();

    var currentView = 'list';

    // Görünüm kaydı: sekme, panel ve o görünümün yükleyicisi TEK yerde.
    // Yükleyiciler kb/gantt/calendar/... değişkenlerine kapanış üzerinden
    // erişir; bunlar aşağıda kuruluyor ama çağrı ancak kullanıcı sekmeye
    // bastığında olur, o an hepsi hazırdır. Kayıt BURADA duruyor çünkü
    // applyFilters() ilk süzgeç uygulamasında VIEWS'u okuyor.
    var VIEWS = {
        list:      { panel: '#view-list',      btn: '#btn-view-list',      load: null },
        kanban:    { panel: '#view-kanban',    btn: '#btn-view-kanban',    load: function () { kb.load(); } },
        gantt:     { panel: '#view-gantt',     btn: '#btn-view-gantt',     load: function () { loadGantt(); } },
        calendar:  { panel: '#view-calendar',  btn: '#btn-view-calendar',  load: function () { calendar.load(); } },
        dashboard: { panel: '#view-dashboard', btn: '#btn-view-dashboard', load: function () { dashboard.load(); } },
        gallery:   { panel: '#view-gallery',   btn: '#btn-view-gallery',   load: function () { gallery.load(); } },
        // Finans yetkiye bağlı basılır (PR-3b) — panel yoksa yükleyici sessiz.
        finance:   { panel: '#view-finance',   btn: '#btn-view-finance',   load: function () { if (finance) { finance.load(); } } }
    };

    // Belge / Form / Kontrol Listesi / Bağımlılıklar — Proje Detayı'ndaki
    // project-panels island'ının ÇAPRAZ-PROJE kipi (kapta data-scope="all").
    // İçerik React'te; buradaki yükleyici yalnız tembel yükleme olayını
    // yayınlar (usePanelShown ilk olayda veri çeker, sonrakiler yüklenmiş paneli
    // arka planda tazeler (usePanelRefresh); reloadAll aynı tick'te data-changed
    // da yayınlar, tek isteğe iner).
    // Görev filtreleri bu panellerde süzmez → şerit switchView'da gizlenir.
    var ISLAND_VIEWS = ['documents', 'forms', 'checklist', 'dependencies'];
    ISLAND_VIEWS.forEach(function (kind) {
        VIEWS[kind] = {
            panel: '#view-' + kind,
            btn: '#btn-view-' + kind,
            load: function () {
                document.dispatchEvent(new CustomEvent('apya:project-panel-shown', {
                    detail: { kind: kind }
                }));
            }
        };
    });

    // Gün sınırı: dueDate saat taşıyabildiği için gün SONU kullanılır.
    function dayBound(offsetDays, endOfDay) {
        var m = moment().startOf('day').add(offsetDays, 'days');
        if (endOfDay) { m.endOf('day'); }
        return m.format('YYYY-MM-DDTHH:mm:ss');
    }

    function fmtHours(n) {
        return Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 1 });
    }

    // state → GetTasksInput. DataTable, Kanban ve Gantt hepsi bunu kullanır.
    // NOT: dizi alanları ABP proxy'sine DİZİ olarak verilmeli.
    function buildInput() {
        var input = {};

        if (state.get('project')) { input.projectId = state.get('project'); }

        if (state.get('status') !== '') {
            input.statuses = [parseInt(state.get('status'), 10)];
        } else if (state.get('open') || state.get('overdue') || state.get('due7')) {
            // "Tamamlanmamış" ve tarih barları yalnız AÇIK görevleri kapsar
            input.statuses = OPEN_STATUSES.slice();
        }

        // Backend'de tek AssigneeId alanı var → "Bana atanan" ile kişi seçimi
        // birbirini dışlar.
        var assigneeId = state.get('mine') ? CURRENT_USER_ID : state.get('assignee');
        if (assigneeId) { input.assigneeId = assigneeId; }

        if (state.get('priority') !== '') { input.priorities = [parseInt(state.get('priority'), 10)]; }

        // Bar tarih aralıkları, elle girilen aralığın ÖNÜNDE gelir (bara basmak
        // açık bir niyettir; iki aralık birleşseydi sonuç boş çıkardı).
        if (state.get('overdue')) {
            input.maxDueDate = dayBound(-1, true);
        } else if (state.get('due7')) {
            input.minDueDate = dayBound(0, false);
            input.maxDueDate = dayBound(7, true);
        } else {
            if (state.get('minDue')) { input.minDueDate = state.get('minDue'); }
            if (state.get('maxDue')) { input.maxDueDate = state.get('maxDue'); }
        }
        return input;
    }

    // ─── Alt görev hiyerarşisi ─────────────────────────────────────────────
    // Mekanizma ortak modülde (createSubtaskHierarchy). Burada yalnız "hangi
    // durumda hiyerarşik" kararı var: filtre veya arama aktifken DÜZ kipe
    // dönülür — aksi halde filtreye uyan bir alt görev, üstü uymadığı için
    // listeden tamamen düşerdi. Proje seçimi bir kapsam (scope), filtre değil
    // → hiyerarşiyi bozmaz.
    function hasActiveFilter() {
        // Proje HARİÇ: kapsam sayılır, hiyerarşiyi bozmaz.
        return !!(state.get('status') || state.get('assignee') || state.get('priority') ||
                  state.get('minDue') || state.get('maxDue') ||
                  state.get('overdue') || state.get('due7') || state.get('mine') || state.get('open') ||
                  (dataTable && dataTable.search()));
    }

    function isHierarchical() { return !hasActiveFilter(); }

    function listFilter() {
        var input = buildInput();
        if (isHierarchical()) { input.rootOnly = true; }
        return input;
    }

    // ─── Filtre arayüzü ────────────────────────────────────────────────────
    function assigneeLabel() {
        if (state.get('mine')) { return 'ben'; }
        if (!state.get('assignee')) { return 'tümü'; }
        var label = $('[data-filter="assignee"][data-value="' + state.get('assignee') + '"]').data('label');
        return label || 'seçili';
    }

    function projectLabel() {
        if (!state.get('project')) { return 'tümü'; }
        var label = $('[data-filter="project"][data-value="' + state.get('project') + '"]').data('label');
        return label || 'seçili';
    }

    function dateRangeLabel() {
        var min = state.get('minDue'), max = state.get('maxDue');
        if (!min && !max) { return 'tümü'; }
        if (min && max) { return moment(min).format('DD MMM') + ' – ' + moment(max).format('DD MMM'); }
        return min ? moment(min).format('DD MMM') + ' sonrası' : moment(max).format('DD MMM') + ' öncesi';
    }

    // Mobilde chip'ler katlıyken etkin filtre sayısı düğmedeki rozetten okunur.
    // BOYUT sayılır, chip değil: "Bana atanan" hem Atanan chip'ini hem kendi
    // chip'ini etkiliyor, iki kez sayılmamalı. Proje bir kapsam ama kullanıcı
    // açısından yine daraltma → sayılır.
    function activeFilterCount() {
        var n = 0;
        if (state.get('status') !== '') { n++; }
        if (state.get('mine') || state.get('assignee') !== '') { n++; }
        if (state.get('project') !== '') { n++; }
        if (state.get('priority') !== '') { n++; }
        if (state.get('minDue') || state.get('maxDue')) { n++; }
        if (state.get('overdue')) { n++; }
        if (state.get('due7')) { n++; }
        if (state.get('open')) { n++; }
        return n;
    }

    // Kanban v2 filtre modeli: pasif "X: tümü" chip'i GİZLENİR; yeni filtre
    // "＋ Filtre" menüsünden seçilir. Menüden seçilen kategori chip'i, değer
    // seçilene kadar görünür tutulur (revealedChip) — dropdown değer seçilmeden
    // kapanırsa chip yeniden gizlenir.
    var revealedChip = null;

    function syncFilterChip(id, active) {
        var $chip = $('#' + id);
        $chip.toggleClass('is-active', active);
        $chip.find('[data-chip-clear]').toggleClass('d-none', !active);
        $chip.closest('.dropdown').toggleClass('d-none', !(active || revealedChip === id));
    }

    function renderFilterUi() {
        $('#chip-status [data-chip-text]').text('Durum: ' + STATUS_LABELS[state.get('status')]);
        $('#chip-priority [data-chip-text]').text('Öncelik: ' + PRIORITY_LABELS[state.get('priority')]);
        $('#chip-assignee [data-chip-text]').text('Atanan: ' + assigneeLabel());
        $('#chip-project [data-chip-text]').text('Proje: ' + projectLabel());
        $('#chip-daterange [data-chip-text]').text('Son Tarih: ' + dateRangeLabel());

        syncFilterChip('chip-status', state.get('status') !== '');
        syncFilterChip('chip-priority', state.get('priority') !== '');
        // "Bana atanan"ın kendi chip'i var; Atanan chip'i yalnız kişi seçiminde açılır.
        syncFilterChip('chip-assignee', state.get('assignee') !== '');
        syncFilterChip('chip-project', state.get('project') !== '');
        syncFilterChip('chip-daterange', !!(state.get('minDue') || state.get('maxDue')));

        $('#chip-overdue').attr('aria-pressed', String(state.get('overdue')));
        $('#chip-mine').attr('aria-pressed', String(state.get('mine')));
        $('#bar-progress').attr('aria-pressed', String(state.get('open')));
        $('#bar-overdue').attr('aria-pressed', String(state.get('overdue')));
        $('#bar-due7').attr('aria-pressed', String(state.get('due7')));
        $('#bar-mine').attr('aria-pressed', String(state.get('mine')));

        $('#btn-clear-filters').toggleClass('d-none', !state.hasActive());

        var activeCount = activeFilterCount();
        $('#filters-active-count').text(activeCount).toggleClass('d-none', activeCount === 0);
        $('#btn-filters-toggle').toggleClass('is-active', activeCount > 0);
    }

    function applyFilters(resetSubtasks) {
        if (resetSubtasks !== false) { hierarchy.reset(); }
        renderFilterUi();
        state.writeUrl({ view: currentView === 'list' ? '' : currentView });
        if (dataTable) { dataTable.ajax.reload(); }
        reloadActiveView();
    }

    // Yalnız AÇIK görünüm yeniden yüklenir; gizli paneller sekmeye basılınca
    // zaten kendi load'ını çağırır. VIEWS kaydı tek doğruluk kaynağıdır.
    function reloadActiveView() {
        var def = VIEWS[currentView];
        if (def && def.load) { def.load(); }
    }

    // ─── Şerit sayaçları ───────────────────────────────────────────────────
    // Barlar kapsam sayaçlarıdır: yalnız proje kapsamını izler, chip
    // filtrelerinden etkilenmez (sunucu tarafı da böyle davranır).
    // Yan yükleme (Faz 4 kararı 2): düşerse ABP penceresi açılmaz, sayaçlar "—" olur (eski
    // kapsamın sayısı kalmaz). Bilet: geç düşen eski istek yeni kapsamın sayılarını ezmez.
    var nextSummary = apya.latest();
    function loadSummary() {
        var scope = {};
        if (state.get('project')) { scope.projectId = state.get('project'); }

        var isLatest = nextSummary();
        Promise.resolve(taskService.getSummary(scope, { abpHandleError: false })).then(function (s) {
            if (!isLatest()) { return; }
            var pct = s.total > 0 ? Math.round(s.done * 100 / s.total) : 0;
            $('#sum-progress-pct').text('%' + pct);
            $('#sum-progress-ratio').text('· ' + s.done + '/' + s.total);
            $('#sum-progress-bar').toggleClass('is-positive', pct === 100)
                                  .toggleClass('is-progress', pct !== 100)
                                  .find('span').css('width', pct + '%');

            $('#sum-overdue').text(s.overdue);
            $('#sum-overdue-bar').find('span').css('width', (s.total > 0 ? s.overdue * 100 / s.total : 0) + '%');
            // v2 chip'i sayıyı taşır: "5 gecikmiş". Sıfırda düz etikete döner.
            $('#chip-overdue-text').text(s.overdue > 0 ? s.overdue + ' gecikmiş' : 'Gecikmiş');

            $('#sum-due7').text(s.dueIn7Days);
            $('#sum-due7-bar').find('span').css('width', (s.total > 0 ? s.dueIn7Days * 100 / s.total : 0) + '%');

            $('#sum-mine').text(s.assignedToMe);
            $('#sum-mine-bar').find('span').css('width', (s.total > 0 ? s.assignedToMe * 100 / s.total : 0) + '%');
        }, function () {
            if (!isLatest()) { return; }
            $('#sum-progress-pct, #sum-overdue, #sum-due7, #sum-mine').text('—');
            $('#sum-progress-ratio').text('');
            $('#sum-progress-bar, #sum-overdue-bar, #sum-due7-bar, #sum-mine-bar').find('span').css('width', '0%');
            $('#chip-overdue-text').text('Gecikmiş');
        });
    }

    // ─── DataTable ─────────────────────────────────────────────────────────
    // QA-27 · Varsayılan sıra son tarih (yakın olan önce; son tarihsiz görevler sonda — sunucu kuralı).
    // Eskiden başlığa göre alfabetikti.
    var columns = buildColumns();
    var dueColumn = columns.map(function (c) { return c.data; }).indexOf('dueDate');
    var dataTable = $('#TasksTable').DataTable(abp.libs.datatables.normalizeConfiguration({
        serverSide: true,
        paging: true,
        order: [[dueColumn >= 0 ? dueColumn : (canBulk ? 1 : 0), 'asc']],
        searching: true,
        ajax: abp.libs.datatables.createAjax(taskService.getList, listFilter),
        // Satıra data-id — klavye kısayolları (j/k gezinme, ↵, x, 1-4) satırları
        // bununla buluyor. Konsolda da aynı desen var.
        createdRow: function (row, data) {
            // apya-prio-* / apya-st-*: mobil kartın öncelik şeridi ve kapalı görev görünümü.
            $(row).attr('data-id', data.id).addClass('apya-prio-' + data.priority + ' apya-st-' + data.status);
        },
        columnDefs: columns
    }));

    var hierarchy = console_.createSubtaskHierarchy({
        table: '#TasksTable',
        getTable: function () { return dataTable; },
        service: taskService,
        isEnabled: isHierarchical,
        openTask: function (id) { editModal.open(id); }
    });

    // Tamamla kısayolu kime açık — sunucu kuralıyla aynı: oluşturan/atanan ya da ekip yöneticisi.
    function canComplete(row) {
        var closed = row.status === 4 || row.status === 0;
        var owns = abp.auth.isGranted('Platform.Projects.ManageTeam') ||
            row.creatorId === abp.currentUser.id || row.assigneeId === abp.currentUser.id;
        return canChangeStatus && !closed && owns;
    }

    function buildColumns() {
        var cols = [];
        if (canBulk) {
            cols.push({
                title: '<input type="checkbox" class="apya-row-check" id="check-all" aria-label="Sayfadaki görevleri seç">',
                data: 'id',
                orderable: false,
                width: '34px',
                // apya-c-* sınıfları: mobil kart düzeni (apya-shell.css §21) hücreleri
                // bunlarla hedefler — nth-child güvenilmez, kolonlar gizlenebiliyor.
                className: 'apya-console-check-cell apya-c-check',
                render: function (data) {
                    return '<input type="checkbox" class="apya-row-check" data-task-id="' + data + '" aria-label="Görevi seç">';
                }
            });
        }
        return cols.concat([
            {
                // Görev kodu (GRV-17) — Jira'daki anahtar gibi sırayı gösterir; tıklayınca
                // numaraya göre sıralanır (sorting=number → TaskItem.Number).
                title: 'No',
                name: 'no',
                className: 'apya-c-no',
                width: '6%',
                data: 'number',
                render: function (data, type, row) {
                    return '<span class="apya-numeric text-muted small">' + apyaTask.esc(row.code) + '</span>';
                }
            },
            {
                title: 'Başlık',
                name: 'title', // console_.applyColumnVisibility boşalan genişliği buna verir
                className: 'apya-c-title',
                width: '26%',
                data: 'title',
                render: function (data, type, row) {
                    var head = '<span class="fw-bold">' + apyaTask.esc(data) + '</span>' +
                        apyaTask.commentCount(row.comments) + apyaTask.subtaskCountBadge(row);
                    // Üst görev bağlamı yalnız DÜZ kipte gerekli.
                    if (!isHierarchical() && row.parentTaskTitle) {
                        head += '<div class="text-muted small"><i class="fa fa-level-up-alt fa-rotate-90 me-1"></i>' + apyaTask.esc(row.parentTaskTitle) + '</div>';
                    }
                    return '<div class="apya-task-title-cell">' +
                        (isHierarchical() ? apyaTask.subtaskToggle(row) : '') +
                        '<div class="apya-task-title-main">' + head + apyaTask.tagChips(row.tags) +
                        apyaTask.mobileMeta(row) + '</div>' +
                        '</div>';
                }
            },
            {
                // Konsolda yok — burada TÜM projeler listelendiği için sabit.
                title: 'Proje',
                name: 'project',
                className: 'apya-c-project',
                width: '10%',
                data: 'projectName',
                render: function (data) {
                    return data ? '<span class="small">' + apyaTask.esc(data) + '</span>'
                                : '<span class="text-muted small">—</span>';
                }
            },
            {
                title: 'Atanan',
                name: 'assignee',
                className: 'apya-c-assignee',
                width: '10%',
                data: 'assigneeName',
                render: function (data) { return apyaTask.assigneeAvatar(data, true); }
            },
            {
                title: 'Durum',
                name: 'status',
                className: 'apya-c-status',
                width: '10%',
                data: 'status',
                // Mobil kartta çip yerine durum halkası (aynı zamanda Tamamla düğmesi).
                render: function (data, type, row) {
                    return apyaTask.statusRing(row, canComplete(row)) +
                        '<span class="apya-d-only">' + apyaTask.statusChip(data, row.boardColumnName) + '</span>';
                }
            },
            {
                title: 'Öncelik',
                name: 'priority',
                className: 'apya-c-priority',
                width: '9%',
                data: 'priority',
                render: function (data) { return apyaTask.priorityBadge(data); }
            },
            {
                // SpentHours türetilmiş alan → SIRALANAMAZ (ApplySorting entity kolonu bekler).
                title: 'Efor',
                name: 'effort',
                className: 'apya-c-effort',
                width: '9%',
                data: 'spentHours',
                orderable: false,
                render: function (data, type, row) {
                    var spent = Number(row.spentHours || 0);
                    var est = (row.estimatedHours === null || row.estimatedHours === undefined)
                        ? null : Number(row.estimatedHours);
                    if (!spent && est === null) { return '<span class="text-muted small">—</span>'; }

                    var text = est === null ? fmtHours(spent) + 's'
                                            : fmtHours(spent) + 's / ' + fmtHours(est) + 's';
                    var over = est !== null && spent > est;
                    var html = '<span class="apya-console-effort' + (over ? ' is-over' : '') + '">' +
                               '<span class="apya-numeric">' + text + '</span>';
                    if (est !== null && est > 0) {
                        var pct = Math.min(100, Math.round(spent / est * 100));
                        html += '<span class="apya-mini-progress ' + (over ? 'is-negative' : 'is-progress') + '">' +
                                '<span style="width:' + pct + '%"></span></span>';
                    }
                    return html + '</span>';
                }
            },
            {
                title: 'Başlangıç',
                name: 'start',
                className: 'apya-c-start',
                width: '10%',
                data: 'startDate',
                // Bitiş çipiyle (apyaTask.dueDateChip) aynı biçim: yan yana "14.10.2026" ve
                // "16 Eki 2026" okunmuyordu (QA-09).
                render: function (data) { return data ? moment(data).format('DD MMM YYYY') : ''; }
            },
            {
                title: 'Bitiş',
                name: 'due',
                className: 'apya-c-due',
                width: '10%',
                data: 'dueDate',
                render: function (data, type, row) {
                    var chip = apyaTask.dueDateChip(data, row.status, row.completedDate);
                    // Mobil kartta göreli tarih ("3 gün gecikti"); ✓ yerine halka var.
                    var mobile = apyaTask.dueRelative(data, row.status, row.completedDate);
                    // Satır üstüne gelince hızlı aksiyon. Yalnız "Tamamla" var:
                    // Ata/Tarih tam DTO ile UpdateAsync gerektiriyor.
                    if (!canComplete(row)) { return '<span class="apya-d-only">' + chip + '</span>' + mobile; }
                    return '<span class="apya-console-due apya-d-only">' + chip +
                        '<span class="apya-row-actions apya-console-row-actions">' +
                        '<button type="button" class="apya-console-row-action" data-complete-id="' + row.id +
                        '" data-prev-status="' + row.status +
                        '" title="Tamamla" aria-label="Görevi tamamla"><i class="fa fa-check"></i></button>' +
                        '</span></span>' + mobile;
                }
            }
        ]);
    }

    // Yükleniyor: spinner değil, tablo hizasında iskelet satırlar. İlk yüklemede
    // ve her filtre değişiminde tabloyu iskeletle değiştirir.
    dataTable.on('preXhr', function () {
        // Hata kartı dururken (Tekrar dene) takas yok: kart meşgul düğmesiyle kalır. Tablo gizlenseydi
        // klavyeyle basılan odaklı düğme de gizlenir, odak sayfa başına (body) düşerdi.
        if (apya.loadState.tableFailed(dataTable)) { return; }
        $('#state-loading').removeClass('d-none');
        $('#TasksTable_wrapper').addClass('d-none');
    });
    dataTable.on('xhr', function () {
        $('#state-loading').addClass('d-none');
        $('#TasksTable_wrapper').removeClass('d-none');
    });

    // Sekme sayacı + boş hâl + seçim senkronu
    dataTable.on('draw', function () {
        // Yükleme hatası "0 görev" ya da "Henüz görev yok" DEĞİLDİR: boş hücreyi
        // apya.loadState hata kartıyla (Tekrar dene) doldurur.
        var failed = apya.loadState.tableFailed(dataTable);
        var info = dataTable.page.info();
        $('#console-task-count').text(failed ? '—'
            : info.recordsDisplay === info.recordsTotal
                ? info.recordsTotal + ' görev'
                : info.recordsDisplay + ' / ' + info.recordsTotal + ' görev');

        // "Hiç görev yok" ile "filtreye uyan yok" ayrı metinler.
        if (!failed) {
            console_.renderEmptyState({
                table: '#TasksTable',
                hasFilters: state.hasActive() || !!dataTable.search(),
                emptyTemplate: 'tpl-state-empty',
                nomatchTemplate: 'tpl-state-nomatch'
            });
        }

        if (bulk) { bulk.syncRowChecks(); }

        // Açık alt görev satırlarını geri aç (child satırlar her draw'da kaybolur).
        hierarchy.restore();
    });

    // ─── Şerit araması → DataTables ────────────────────────────────────────
    var searchTimer = null;
    $('#console-search').on('input', function () {
        var term = this.value;
        clearTimeout(searchTimer);
        searchTimer = setTimeout(function () {
            hierarchy.reset();
            dataTable.search(term).draw();
            renderFilterUi();
        }, 300);
    });

    // ─── Chip + bar kablolaması ────────────────────────────────────────────
    $(document).on('click', '[data-filter]', function () {
        var key = String($(this).data('filter'));
        var value = String($(this).data('value') || '');
        if (key === 'assignee' && value) { state.set('mine', false); }
        state.set(key === 'assignee' ? 'assignee' : key, value);
        applyFilters();
        if (key === 'project') { loadSummary(); syncKanbanScope(); }
    });

    $('#chip-overdue, #bar-overdue').on('click', function () {
        var next = !state.get('overdue');
        state.set('overdue', next);
        if (next) { state.set('due7', false); } // iki tarih barı birbirini dışlar
        applyFilters();
    });

    $('#bar-due7').on('click', function () {
        var next = !state.get('due7');
        state.set('due7', next);
        if (next) { state.set('overdue', false); }
        applyFilters();
    });

    $('#chip-mine, #bar-mine').on('click', function () {
        var next = !state.get('mine');
        state.set('mine', next);
        if (next) { state.set('assignee', ''); }
        applyFilters();
    });

    $('#bar-progress').on('click', function () {
        state.set('open', !state.get('open'));
        applyFilters();
    });

    $('#btn-apply-daterange').on('click', function () {
        state.set('minDue', $('#Filter_MinDueDate').val() || '');
        state.set('maxDue', $('#Filter_MaxDueDate').val() || '');
        if (state.get('minDue') || state.get('maxDue')) {
            state.set('overdue', false).set('due7', false); // bar aralıkları elle aralığı eziyordu
        }
        applyFilters();
        $('#chip-daterange').dropdown('hide');
    });

    // ── v2: "＋ Filtre" + chip ✕ ───────────────────────────────────────────
    // Menüden kategori seçilince o chip görünür olur ve kendi menüsü açılır;
    // değer seçilmeden kapanırsa renderFilterUi chip'i yeniden gizler.
    $(document).on('click', '[data-open-chip]', function () {
        var id = String($(this).data('open-chip'));
        revealedChip = id;
        renderFilterUi();
        // Bootstrap "＋ Filtre" menüsünü kapatırken açıyoruz — sıradaki tick'te.
        setTimeout(function () { $('#' + id).dropdown('show'); }, 0);
    });
    $(document).on('hidden.bs.dropdown', '#console-filter-set .dropdown', function () {
        if (!revealedChip) { return; }
        revealedChip = null;
        renderFilterUi();
    });
    // ✕ chip'in (dropdown tetikleyicisinin) İÇİNDE: Bootstrap'ın data-api'si
    // menüyü açmadan yakalamak için CAPTURE aşamasında dinlenir.
    document.addEventListener('click', function (e) {
        if (!(e.target instanceof Element)) { return; }
        var x = e.target.closest('[data-chip-clear]');
        if (!x) { return; }
        e.preventDefault();
        e.stopPropagation();
        var key = x.getAttribute('data-chip-clear');
        if (key === 'daterange') {
            state.set('minDue', '').set('maxDue', '');
            $('#Filter_MinDueDate').val('');
            $('#Filter_MaxDueDate').val('');
        } else {
            state.set(key, '');
        }
        applyFilters();
        if (key === 'project') { loadSummary(); syncKanbanScope(); }
    }, true);

    // Filtreleri katla/aç — düğme yalnız mobilde görünür, sınıfı taşıyan
    // .apya-console-filters'tır (chip kümesi CSS'te ona bağlı).
    $('#btn-filters-toggle').on('click', function () {
        var open = !$('#console-filters').hasClass('is-filters-open');
        $('#console-filters').toggleClass('is-filters-open', open);
        $(this).attr('aria-expanded', String(open));
    });

    $('#btn-clear-filters').on('click', function () { clearAllFilters(); });
    $(document).on('click', '[data-state-action="clear"]', function () { clearAllFilters(); });
    $(document).on('click', '[data-state-action="create"]', function () { createModal.open({}); });

    function clearAllFilters() {
        state.reset();
        $('#Filter_MinDueDate').val('');
        $('#Filter_MaxDueDate').val('');
        $('#console-search').val('');
        if (dataTable) { dataTable.search(''); }
        syncKanbanScope();
        applyFilters();
        loadSummary();
    }

    // ─── Lookup'lar: Atanan + Proje chip menüleri ──────────────────────────
    // Yan yüklemeler (Faz 4 kararı 2): düşerse ABP penceresi açılmaz, menü boş kalır.
    taskService.getUsersLookup({ abpHandleError: false }).then(function (res) {
        var $menu = $('#chip-assignee-menu');
        (res.items || []).forEach(function (u) {
            // Etiket ad+soyad; ikisi de boşsa kullanıcı adına düşülür — listedeki
            // "atanan" sütunu da aynı kuralı uyguluyor (AssigneeName eşlemesi).
            var full = [u.name, u.surname]
                .filter(function (s) { return s && String(s).trim(); })
                .join(' ')
                .trim();
            var name = full || u.userName;

            // Baş harfler: ad ve soyadın ilk harfi — kural apya-task-render.js'te tek yerde.
            var initials = apyaTask.personInitials(name);

            $menu.append(
                $('<button type="button" class="apya-console-menu-item">')
                    .attr('data-filter', 'assignee').attr('data-value', u.id).attr('data-label', name)
                    .append($('<span class="apya-avatar apya-avatar-brand">')
                        .text(initials))
                    .append(document.createTextNode(name))
            );
        });
        renderFilterUi();
    }, function () { });

    // Hafif seçici ucu: yalnız id/ad/kod döner. Önce project.getList({maxResultCount:1000})
    // çağrılıyordu — 1000 TAM proje DTO'su (bütçe, tarihler, açıklama…) yalnız bu açılır
    // listeyi doldurmak için indiriliyor ve görev listesi isteğiyle yarışıyordu.
    taskService.getProjectsLookup({ abpHandleError: false }).then(function (items) {
        // Aynı liste "＋ Pano ekle" menüsünün "Proje panoları" bölümünü de
        // besler — ikinci bir istek atmıyoruz.
        projectLookup = items || [];
        var $menu = $('#chip-project-menu');
        (items || []).forEach(function (p) {
            var label = p.name + (p.code ? ' (' + p.code + ')' : '');
            $menu.append(
                $('<button type="button" class="apya-console-menu-item">')
                    .attr('data-filter', 'project').attr('data-value', p.id).attr('data-label', label)
                    .text(label)
            );
        });
        renderFilterUi();
    }, function () { });

    // ─── Toplu seçim ───────────────────────────────────────────────────────
    var bulk = !canBulk ? null : console_.createBulkSelection({
        table: '#TasksTable',
        checkAll: '#check-all',
        bar: '#bulk-bar',
        count: '#bulk-count'
    });
    $('#menu-select-tasks').on('click', function () { if (bulk) { bulk.startSelecting(); } });

    if (bulk) {
        $('#bulk-clear').on('click', function () { bulk.clear(); });

        // Özet başarısız görevi KODUYLA söyler; satır bu sayfada yoksa kısa kimlik yazılır.
        function taskLabel(id) {
            var d = dataTable.row('tr[data-id="' + id + '"]').data();
            return d && d.code ? d.code : String(id).substring(0, 8);
        }

        // Kalem başına ABP penceresi yerine tek özet (abpHandleError:false); hata
        // olsa da seçim temizlenir ve liste yenilenir.
        $(document).on('click', '[data-bulk-status]', function () {
            var status = parseInt($(this).data('bulk-status'), 10);
            var ids = bulk.ids();
            if (!ids.length) { return; }
            console_.runSequential(ids, function (id) {
                return Promise.resolve(taskService.updateStatus(id, status, { abpHandleError: false }));
            }).then(function (result) {
                console_.notifyBulkResult(ids, result, 'görevin durumu güncellendi.', taskLabel);
                bulk.clear();
                reloadAll();
            });
        });

        // QA-33 · Panodaki toplu çubukla aynı eylemler (proje sayfası P-04 ile aynı uçlar);
        // her biri var olan tekil uca SIRAYLA gider, sonunda tek özet.
        function runBulk(call, doneMsg) {
            var ids = bulk.ids();
            if (!ids.length) { return; }
            console_.runSequential(ids, function (id) { return Promise.resolve(call(id)); })
                .then(function (result) {
                    console_.notifyBulkResult(ids, result, doneMsg, taskLabel);
                    bulk.clear();
                    reloadAll();
                });
        }

        $('#bulk-cancel').on('click', function () {
            var ids = bulk.ids();
            if (!ids.length) { return; }
            Swal.fire({
                title: ids.length + ' görev iptal edilecek',
                input: 'text',
                inputLabel: 'İptal nedeni',
                inputAttributes: { maxlength: 256 },
                inputValidator: function (value) { return (value || '').trim() ? undefined : 'İptal nedeni yazılmalı.'; },
                showCancelButton: true,
                confirmButtonText: 'İptal et',
                cancelButtonText: 'Vazgeç'
            }).then(function (result) {
                if (!result.isConfirmed) { return; }
                var reason = (result.value || '').trim();
                runBulk(function (id) { return taskService.cancel(id, reason, { abpHandleError: false }); }, 'görev iptal edildi.');
            });
        });

        $('#bulk-bar').on('click', '[data-bulk-defer]', function () {
            var days = parseInt($(this).data('bulk-defer'), 10);
            runBulk(function (id) { return taskService.defer(id, days, { abpHandleError: false }); }, 'görev ' + days + ' gün ertelendi.');
        });

        $('#bulk-bar').on('click', '[data-bulk-priority]', function () {
            var priority = parseInt($(this).data('bulk-priority'), 10);
            var label = $(this).text().trim();
            runBulk(function (id) { return taskService.setPriority(id, priority, { abpHandleError: false }); },
                'görevin önceliği "' + label + '" yapıldı.');
        });

        // Atama menüsü ilk açılışta BİR KEZ doldurulur; yükleme düşerse sonraki açılışta yeniden denenir.
        var $assignMenu = $('[data-bulk-assign-menu]');
        $assignMenu.closest('.dropdown').on('show.bs.dropdown', function () {
            if ($assignMenu.data('filled')) { return; }
            $assignMenu.data('filled', true);
            taskService.getUsersLookup({ abpHandleError: false }).then(function (res) {
                $assignMenu.empty().append(
                    $('<button type="button" class="apya-console-menu-item" data-bulk-assign="">').text('Atamayı kaldır'));
                ((res && res.items) || []).forEach(function (u) {
                    $assignMenu.append($('<button type="button" class="apya-console-menu-item">')
                        .attr('data-bulk-assign', u.id).text(apyaTask.personLabel(u)));
                });
            }, function () { $assignMenu.data('filled', false); });
        });
        $assignMenu.on('click', '[data-bulk-assign]', function () {
            var userId = $(this).attr('data-bulk-assign') || null;
            var who = $(this).text().trim();
            runBulk(function (id) { return taskService.setAssignee(id, userId, { abpHandleError: false }); },
                userId ? 'görev "' + who + '" kişisine atandı.' : 'görevin ataması kaldırıldı.');
        });

        $('#bulk-delete').on('click', function () {
            var ids = bulk.ids();
            if (!ids.length) { return; }
            abp.message.confirm(
                'Seçili görevler kalıcı olarak silinecek.',
                ids.length + ' görev silinecek',
                function (confirmed) {
                    if (!confirmed) { return; }
                    console_.runSequential(ids, function (id) {
                        return Promise.resolve(taskService.delete(id, { abpHandleError: false }));
                    }).then(function (result) {
                        console_.notifyBulkResult(ids, result, 'görev silindi.', taskLabel);
                        bulk.clear();
                        reloadAll();
                    });
                }
            );
        });
    }

    // Satır hover hızlı aksiyon: Tamamla
    $(document).on('click', '[data-complete-id]', function (e) {
        e.stopPropagation();
        var $btn = $(this).prop('disabled', true);
        console_.completeWithUndo({
            service: taskService,
            id: $btn.data('complete-id'),
            prevStatus: $btn.attr('data-prev-status'),
            onChanged: reloadAll
        }).always(function () { $btn.prop('disabled', false); });
    });

    // ─── Yoğunluk + kolon seçici ───────────────────────────────────────────
    // Yoğunluk UYGULAMA GENELİ ayardır — topbar düğmesiyle aynı değeri yazar.
    // (Önceden sayfaya özel bir kopyaydı; ikisi birbirini görmüyordu.)
    console_.bindDensitySegment();

    // Sürüklenerek ayarlanan genişlikler; gizleme ile birlikte colPrefs.apply() hesaplar.
    var colResize = console_.createColumnResize({
        storageKey: 'apya.tasks.columnWidths',
        onChange: function () { colPrefs.apply(); }
    });

    var colPrefs = console_.createColumnPrefs({
        storageKey: 'apya.tasks.columns',
        codes: ['project', 'effort', 'start', 'due'],
        // Mobil kart ızgarasında yalnız Başlık/Atanan/Durum/Öncelik/Bitiş'in
        // hücresi var; kalanlar dar kapta otomatik düşer.
        autoDrop: ['project', 'effort', 'start'],
        observe: '.apya-task-console',
        onApply: function (prefs) {
            if (!dataTable) { return; }
            // Gizlenen kolonun payı Başlık'a gider (seçim kutusuna değil).
            console_.applyColumnVisibility(dataTable, prefs, colResize.widths());
        }
    });
    colPrefs.apply();
    colResize.attach(dataTable);

    // ─── Kanban (ortak çekirdek) ───────────────────────────────────────────
    var kb = apya.kanban.create({
        projectId: state.get('project') || null,
        editModal: editModal,
        createModal: createModal,   // kolon başlığındaki ＋ (o kolon ön seçili açar)
        showProjectName: true,
        enableLanes: true,          // genel pano: Grupla → Proje / Atanan kulvarları
        enableTimer: false,
        enableCustomColumns: true,
        getFilter: buildInput,
        onChanged: function () {
            hierarchy.reset();
            dataTable.ajax.reload(null, false);
            loadSummary();
            if (currentView === 'gantt') { loadGantt(); }
            apya.dataChanged.emit({ entity: 'task' });
        }
    });

    // ─── Satıra tıklayınca görev detayı ────────────────────────────────────
    $(document).on('click', '#TasksTable tbody tr', function (e) {
        if ($(e.target).closest('a, button, .form-check-input, input, select, .dropdown').length) { return; }
        var $tr = $(this).closest('tr');
        var row = dataTable ? dataTable.row($tr) : null;
        var rowData = row ? row.data() : null;
        var id = (rowData && rowData.id) ? rowData.id : $tr.attr('data-id');
        if (id) { editModal.open(id); }
    });

    // ─── Yeni Görev ────────────────────────────────────────────────────────
    // Mobil FAB (#btn-new-task-fab) aynı girişi kullanır — ikinci bir akış yok.
    $('#NewTaskButton, #btn-new-task-fab').click(function (e) {
        e.preventDefault();
        createModal.open(state.get('project') ? { projectId: state.get('project') } : {});
    });

    // ─── Pano sekmeleri ────────────────────────────────────────────────────
    // Şerit + "＋" menüsü + kalıcılık ORTAK modülde (apya-task-console.js →
    // createTabs; ProjectDetails konsolu da aynısını kullanır). Burada yalnız
    // bu yüzeye özgü olanlar var: görünüş kaydı (VIEWS), kayıtlı görünüm ve
    // proje panosu sekmeleri, kanban kapsam senkronu.
    //
    // Sekme bir görünüş DEĞİL, görünüşün bir ÖRNEĞİdir: "kanban" tek sekmedir
    // ama "project" türünden aynı anda birkaç sekme açık olabilir — her biri
    // başka projenin panosu. Kimlik bu yüzden tür+referans çiftidir.
    // SABİT sekmeler (PR-3b, birleşik model): Liste · Kart Panosu · Finans —
    // ✕'siz, kayıtlı düzen onları içermese bile requiredTabs onarımıyla açılır.
    // Finans yetkiye bağlı basılmayabilir; varlığı DOM'dan okunur.
    var FIXED_TABS = ['list', 'kanban'];
    if ($('#btn-view-finance').length) { FIXED_TABS.push('finance'); }

    var DEFAULT_TABS = FIXED_TABS.map(function (k) { return { kind: k }; })
        .concat([{ kind: 'calendar' }, { kind: 'gantt' }]);

    var projectLookup = [];   // "＋" menüsündeki proje panoları (aşağıda dolar)

    // Sekmenin kullandığı PANEL. Proje panosunun kendi paneli yok, kanban
    // panelini kullanır: tek kanban örneği projeye yeniden kapsanır
    // (kb.setProject). İkinci bir örnek açsaydık kolon id'leri (kanban-todo…)
    // ikizlenir ve sürükleme kırılırdı.
    function tabMode(t) {
        if (!t) { return 'list'; }
        if (t.kind === 'project') { return 'kanban'; }
        if (t.kind === 'view') {
            var v = savedViewByName(t.ref);
            return v && VIEWS[v.view] ? v.view : 'list';
        }
        return VIEWS[t.kind] ? t.kind : 'list';
    }

    var tabsApi = console_.createTabs({
        scope: 'tasks',
        strip: '#console-tabs',
        menu: '#tab-add-menu',
        addButton: '#btn-tab-add',
        // Sunucudaki üst sınırla (PlatformSettingDefaults.ShellBoardTabsMax) aynı
        // olmalı: burada durdurmazsak kullanıcı 20 sekme açar, sunucu 16'sını
        // saklar ve yenilemede dördü sessizce kaybolur.
        maxTabs: 16,
        defaultTabs: DEFAULT_TABS,
        requiredTabs: FIXED_TABS,
        isValidTab: function (t) {
            if (t.kind === 'view' || t.kind === 'project') { return true; }
            // Sabit görünüş DOM'da da olmalı: Finans yetkiye bağlı basılmayabilir,
            // kayıtlı düzendeki izi panelsiz sekmeye dönüşmesin.
            return !!(VIEWS[t.kind] && document.querySelector('#console-tabs > [data-tab="' + t.kind + '"]'));
        },
        dynamicIcon: function (t) {
            return t.kind === 'project' ? 'fa fa-diagram-project' : 'fa fa-bookmark';
        },
        onActivate: onTabActivate,
        populateMenu: populateAddMenu
    });

    // Kanban'ın KAPSAMI iki yerden gelebilir: proje panosu sekmesi (sekmenin
    // kendi projesi) ya da proje süzgeci (genel panoda). SEKME KAZANIR — proje
    // panosuna bakarken süzgeci değiştirmek panoyu başka projeye kaydırmamalı.
    function syncKanbanScope() {
        var t = tabsApi.findTab(tabsApi.activeId());
        kb.setProject(t && t.kind === 'project' ? t.ref : (state.get('project') || null));
    }

    function onTabActivate(t, id) {
        // Parametreli sekmeler ?view= ile anlatılamaz (hangi proje?) → ?tab=.
        // Düz panolarda silinir; onları ?view= zaten tarif ediyor.
        state.writeUrl({ tab: t.ref ? id : '' });

        if (t.kind === 'view') { applyViewTab(t); return; }

        syncKanbanScope();
        var mode = tabMode(t);
        switchView(mode);
        if (VIEWS[mode] && VIEWS[mode].load) { VIEWS[mode].load(); }
    }

    // "＋" menüsünün bu yüzeye özgü bölümleri — kapalı sabit panoları ("Panolar")
    // modül kendisi basar; buraya kayıtlı görünümler (localStorage) ve proje
    // panoları (lookup) eklenir. AÇIK olanları ctx.open süzer.
    function populateAddMenu(ctx) {
        var views = (savedViews ? savedViews.read() : []).filter(function (v) {
            return !ctx.open['view:' + v.name];
        });
        if (views.length) {
            ctx.section('Kaydedilmiş görünümler');
            views.forEach(function (v) {
                ctx.row('fa fa-bookmark', v.name, function () {
                    ctx.openTab({ kind: 'view', ref: v.name, title: v.name });
                });
            });
        }

        var projects = projectLookup.filter(function (p) { return !ctx.open['project:' + p.id]; });
        if (projects.length) {
            ctx.section('Proje panoları');
            projects.forEach(function (p) {
                ctx.row('fa fa-diagram-project', p.name, function () {
                    ctx.openTab({ kind: 'project', ref: p.id, title: p.name });
                });
            });
        }
    }

    function applyViewTab(t) {
        var v = savedViewByName(t.ref);
        if (!v) {
            // Kayıtlı görünümler TARAYICIDA saklanıyor (localStorage), sekme
            // düzeni ise sunucuda: başka cihazda bu sekmenin hedefi yok.
            // Sekmeyi SİLMİYORUZ — kullanıcı kendi cihazına dönünce çalışsın.
            abp.notify.warn('"' + t.ref + '" görünümü bu cihazda kayıtlı değil; filtresiz açıldı.');
            switchView('list');
            return;
        }
        applySavedView(v);
    }

    // Şerit tıklamaları (etkinleştir/kapat) modülün kendi delegasyonunda.

    // Kaydedilmemiş Gantt sürüklemesi varken sayfadan ayrılma uyarısı (konsoldaki gibi).
    $(window).on('beforeunload', function () {
        if (gantt && gantt.hasPending()) { return 'Kaydedilmemiş tarih değişiklikleriniz var.'; }
    });

    // Panel takası — sekme kimliğinden DAR bir iş: yalnız hangi panelin görünür
    // olduğunu ve ?view='i belirler. Aktif SEKME activateTab'in işi.
    function switchView(mode) {
        var def = VIEWS[mode] || VIEWS.list;
        currentView = VIEWS[mode] ? mode : 'list';

        $('.view-panel').addClass('d-none');
        $(def.panel).removeClass('d-none');

        // Görev filtreleri Finans ve island panellerinde süzmez (proje kapsamı
        // HARİÇ — o, Finans panelinin kendi ayırıcı çubuğunda); şerit gizlenir
        // ki "filtre çalışmıyor" yanılgısı doğmasın (proje konsoluyla aynı).
        $('#console-filters').toggleClass('d-none',
            currentView === 'finance' || ISLAND_VIEWS.indexOf(currentView) > -1);

        // Kanban araçları (Grupla · Kolonlar · Görünüm) yalnız Kart Panosu'nda
        // anlamlı — slot diğer görünümlerde kapanır; içindeki düğmelerin kendi
        // d-none'ları /js/apya-kanban.js'e aittir.
        $('#kanban-tools-slot').toggleClass('d-none', currentView !== 'kanban');

        // Şerit ile panel ayrışmasın. Buraya activateTab dışından da geliniyor
        // (kebap menüsünden kayıtlı görünüm uygulamak gibi) ve o yol hangi
        // sekmede olduğumuzu bilmiyor: gösterilen panelin sekmesi kapalıysa
        // açılır, açıksa yalnız işaretlenir. Aksi halde kanban görünürken
        // şeritte "Görevler" vurgulu kalırdı.
        var active = tabsApi.findTab(tabsApi.activeId());
        if (!active || tabMode(active) !== currentView) {
            tabsApi.ensure({ kind: currentView });
            tabsApi.markActive(currentView);
        }

        // Filtre çubuğu her görünümde geçerli; yalnız kolon seçici listeye özel.
        state.writeUrl({ view: currentView === 'list' ? '' : currentView });
    }

    // ─── Zaman Çizelgesi (paylaşılan bileşen: /js/apya-gantt.js) ───────────
    // Proje konsoluyla AYNI bileşen; kapsamı getFilter belirler. frappe-gantt
    // kaldırıldı — hiyerarşi, çeyrek zoom, gruplama, kritik yol ve kapasite
    // uyarısı onda yoktu.
    var gantt = apya.projectGantt.create({
        mount: '#view-gantt',
        getFilter: buildInput,
        editModal: editModal,
        canEdit: canEditTasks,
        onSaved: function () {
            hierarchy.reset();
            dataTable.ajax.reload(null, false);
            loadSummary();
            apya.dataChanged.emit({ entity: 'task' });
        }
    });

    function loadGantt() { gantt.load(); }

    // ─── Takvim / Gösterge Paneli / Dosya Galerisi ─────────────────────────
    // Gantt ile aynı sözleşme: kapsamı `getFilter` belirler, bileşende sabit
    // proje YOK. Üçü de salt okuma (galeri kendi ucundan, diğer ikisi getList'ten).
    var calendar = apya.taskCalendar.create({
        mount: '#view-calendar', getFilter: buildInput, editModal: editModal
    });
    var dashboard = apya.taskDashboard.create({
        mount: '#view-dashboard', getFilter: buildInput
    });
    var gallery = apya.taskGallery.create({
        mount: '#view-gallery', getFilter: buildInput, editModal: editModal
    });

    // ─── Finans (çapraz proje — PR-3b) ─────────────────────────────────────
    // Proje ayırıcı çubuğu KONSOLUN state'ine yazar (ikinci filtre mekanizması
    // yok): seçim applyFilters'tan geçer, reloadActiveView paneli tazeler.
    var finance = $('#view-finance').length ? apya.taskFinance.create({
        mount: '#view-finance',
        getProject: function () { return state.get('project') || ''; },
        setProject: function (id) {
            state.set('project', id || '');
            applyFilters();
        },
        getProjects: function () { return projectLookup; },
        openTask: function (id) { editModal.open(id); }
    }) : null;

    // ─── Yenileme ──────────────────────────────────────────────────────────
    // Çağıranların hepsi bir görev yazmasından sonra gelir → React adalarına
    // (proje panelleri) ve sayfalar arası damgaya duyurulur.
    function reloadAll() {
        hierarchy.reset();
        dataTable.ajax.reload(null, false);
        loadSummary();
        reloadActiveView();
        apya.dataChanged.emit({ entity: 'task' });
    }

    createModal.onResult(function () { reloadAll(); });

    // İçe aktarma pencereyi kendisi kapatmaz; kapanınca liste ve görünümler yenilenir.
    $('#menu-import-excel').on('click', function () { importModal.open(); });
    importModal.onClose(function () { reloadAll(); });
    abp.event.on('app.task.updated', function () { reloadAll(); });

    // ─── Kaydedilmiş görünümler ────────────────────────────────────────────
    // Konsolda proje başına saklanır (atanan filtresi proje-özgü); burada
    // proje YOK — tüm projelerin görevleri listeleniyor — o yüzden düz liste.
    function viewSummary(s) {
        var parts = [];
        if (s.status) { parts.push(STATUS_LABELS[s.status]); }
        if (s.priority) { parts.push(PRIORITY_LABELS[s.priority]); }
        if (s.project) { parts.push(projectLabel()); }
        if (s.mine) { parts.push('bana atanan'); }
        else if (s.assignee) { parts.push($('[data-filter="assignee"][data-value="' + s.assignee + '"]').data('label') || 'kişi'); }
        if (s.overdue) { parts.push('gecikmiş'); }
        if (s.due7) { parts.push('7 gün'); }
        if (s.open) { parts.push('tamamlanmamış'); }
        return parts.length ? parts.join(' · ') : 'filtresiz';
    }

    // Kayıtlı görünümü uygulamak İKİ yerden isteniyor: kebap menüsündeki liste
    // ve "＋ Pano ekle"den açılan görünüm sekmesi. Tek gövde, iki çağıran.
    function applySavedView(v) {
        // Yerinde sıfırla + kayıtlı değerleri aynı nesneye yaz (modülün
        // state nesnesini yeniden atamak senkron bağını koparır).
        state.reset();
        $.extend(state.values, v.state);
        currentView = VIEWS[v.view] ? v.view : 'list';
        if (dataTable) { dataTable.search(v.q || ''); }
        $('#console-search').val(v.q || '');
        // Kanban görünüm tercihi de kayda dâhil (v2): eski kayıtlarda alan yok,
        // o zaman mevcut tercihe dokunulmaz.
        if (v.kanban) { kb.setViewPrefs(v.kanban); }
        syncKanbanScope();
        switchView(currentView);
        applyFilters();
        loadSummary();
    }

    function savedViewByName(name) {
        return (savedViews ? savedViews.read() : []).filter(function (v) {
            return v.name === name;
        })[0] || null;
    }

    var savedViews = console_.createSavedViews({
        storageKey: 'apya.tasks.views',
        scope: null,               // düz liste
        list: '#saved-views-list',
        saveButton: '#btn-save-view',
        summarize: viewSummary,
        getSnapshot: function () {
            return {
                state: $.extend({}, state.values),
                view: currentView,
                q: dataTable ? dataTable.search() : '',
                // Kanban yoğunluk/alan/anahtar tercihi de kayda girer (v2).
                kanban: kb.getViewPrefs()
            };
        },
        onApply: applySavedView
    });

    // "＋" menüsünün her açılışta yeniden çizilmesi modülde (createTabs).

    // ─── Excel'e aktar ─────────────────────────────────────────────────────
    // Ekrandaki filtre, arama ve sıralama sunucuya aynen gider; hiyerarşi düzleşir
    // (alt görevler "Üst görev" sütunuyla gelir).
    $('#menu-export-excel').on('click', function () {
        var input = buildInput();
        var params = new URLSearchParams({ handler: 'Excel' });
        if (window.apyaExportFormat) { params.append('format', window.apyaExportFormat); }
        Object.keys(input).forEach(function (key) {
            [].concat(input[key]).forEach(function (v) { params.append(key, v); });
        });
        if (dataTable.search()) { params.append('filter', dataTable.search()); }
        var order = dataTable.order()[0];
        var sortColumn = order && columns[order[0]];
        if (sortColumn && typeof sortColumn.data === 'string') {
            params.append('sorting', sortColumn.data + ' ' + order[1]);
        }
        window.location.href = abp.appPath + 'Tasks?' + params.toString();
    });

    // ─── Klavye kısayolları ────────────────────────────────────────────────
    var shortcuts = console_.bindShortcuts({
        table: '#TasksTable',
        modal: '#shortcuts-modal',
        menuButton: '#menu-shortcuts',
        searchInput: '#console-search',
        newButton: '#NewTaskButton',
        canBulk: canBulk,
        canChangeStatus: canChangeStatus,
        getView: function () { return currentView; },
        // Kısayol kapalı bir panoya götürebilir; open yoksa açar, varsa
        // yalnız etkinleştirir. Düz switchView paneli açardı ama sekme şeridi
        // onu göstermezdi — kullanıcı nerede olduğunu göremezdi.
        switchView: function (mode) { tabsApi.open({ kind: mode }); },
        openTask: function (id) { editModal.open(id); },
        onStatusKey: function (id, status) {
            taskService.updateStatus(id, status).then(function () {
                abp.notify.success('Görev durumu güncellendi.');
                reloadAll();
            });
        }
    });

    // Yeniden çizimde odak satırı kaybolmasın.
    dataTable.on('draw', shortcuts.renderFocusedRow);

    // ─── AI taslak inceleme (batch sonrası event-driven) ───────────────────
    // APYA-122: tetikleyici buton bu sayfada YOK; yalnız modal açılışı korunuyor.
    var reviewModal = new abp.ModalManager(abp.appPath + 'Tasks/Drafts/ReviewModal');

    $(document).on('ai.drafts.batchStarted', function (e, batchId) {
        var checkLimit = 0;
        var checkInterval = setInterval(function () {
            checkLimit++;
            if (checkLimit > 20) {
                clearInterval(checkInterval);
                // N-09 · İş sürüyor olabilir: hazır olunca bildirim gelir (bağlantısı bu pencereyi açar).
                abp.notify.info("Taslaklar hazırlanmaya devam ediyor; hazır olunca bildirim alacaksınız.");
                return;
            }
            abp.ajax({ type: 'GET', url: '/api/app/draft-task/pending-drafts/' + batchId, cache: false })
                .done(function (result) {
                    if (result && result.length > 0) {
                        clearInterval(checkInterval);
                        setTimeout(function () { reviewModal.open({ BatchId: batchId }); }, 500);
                    }
                });
        }, 3000);
    });

    // N-09 · "Görev taslakları hazır" bildiriminden gelindiyse (?drafts={batchId}) inceleme açılır.
    var draftsBatchId = new URLSearchParams(window.location.search).get('drafts');
    if (draftsBatchId) {
        reviewModal.open({ BatchId: draftsBatchId });
    }

    // ─── Açılış sekmesi (?tab= / ?view=) ───────────────────────────────────
    // İki parametre var çünkü iki soru var: ?view= HANGİ GÖRÜNÜŞ (list/kanban/…),
    // ?tab= ise HANGİ SEKME. Parametreli sekmeler ?view= ile anlatılamıyor —
    // "kanban" hangi projenin panosu olduğunu söylemiyor.
    //
    // ?view= korunuyor: /Board'dan kalan kalıcı yönlendirme (?view=kanban) ve
    // kullanıcıların eski derin bağlantıları hâlâ onu kullanıyor.
    //
    // BURADA duruyor çünkü yükleyiciler kb/gantt/calendar/... kapanış
    // değişkenlerine bakıyor; hepsi ancak bu noktada kurulmuş olur.
    tabsApi.render();

    var qs = new URLSearchParams(window.location.search);
    var wanted = qs.get('tab') || qs.get('view') || '';

    if (tabsApi.findTab(wanted)) {
        tabsApi.activate(wanted);
    } else if (VIEWS[wanted]) {
        // Derin bağlantı KAPALI bir panoya işaret ediyor (kullanıcı o sekmeyi
        // kapatmış). Panoyu açıyoruz: bağlantı sessizce listeye düşseydi
        // kullanıcı istediğinden başka ekrana bakardı.
        tabsApi.open({ kind: wanted });
    } else {
        tabsApi.activate(tabsApi.firstId());
    }

    // ─── İlk render ────────────────────────────────────────────────────────
    renderFilterUi();
    loadSummary();
    $('#Filter_MinDueDate').val(state.get('minDue'));
    $('#Filter_MaxDueDate').val(state.get('maxDue'));
});
