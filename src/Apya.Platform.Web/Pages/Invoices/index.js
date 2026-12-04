$(function () {
    // Faturalar — master-detail (apya-shell.css §11 deseni, AiCenter/Workflows ile aynı iskelet).
    var service = apya.platform.invoices.invoice;
    var l = abp.localization.getResource('Platform');

    var createModal = new abp.ModalManager(abp.appPath + 'Invoices/CreateModal');
    var paymentModal = new abp.ModalManager(abp.appPath + 'Invoices/PaymentModal');
    var editModal = new abp.ModalManager(abp.appPath + 'Invoices/EditModal');
    var cancelModal = new abp.ModalManager(abp.appPath + 'Invoices/CancelModal');
    // FIN-05 · Fatura bütçe harcamasına sayılmaz; kaleme harcama, karşılığı olan gider kaydıyla düşer.
    var expenseModal = new abp.ModalManager({ viewUrl: abp.appPath + 'Expenses/CreateModal' });

    var state = { all: [], filtered: [], selectedId: null, status: '', loading: false, loadFailed: false, total: 0 };
    // F-05 · Sunucu sayfa sayfa verir; "Daha fazla yükle" sonraki sayfayı ekler (liste sessizce kesilmez).
    var PAGE_SIZE = 200;
    var nextList = apya.latest();
    var nextDetail = apya.latest();

    var $md = $('#InvoicesMd');
    var $list = $('#InvoicesList');
    var $empty = $('#InvoicesListEmpty');
    var $detail = $('#InvoiceDetail');
    // Boş/hata durumu markup'ı iki cshtml'de kopya; eylemler JS'ten basılır. Hata bloğu listbox'ın DIŞINDA durur.
    var $clearFilters = $('<button type="button" class="btn btn-sm btn-outline-secondary" hidden>Filtreleri temizle</button>')
        .appendTo($empty)
        .on('click', function () {
            $('#InvoiceFilter').val('');
            $('#InvoiceStatusPills button[data-status=""]').trigger('click');
        });
    // Yükleme hatası kartı (Faz 4 kararları 2, 10): kanonik apya.loadState.errorHtml, load() reddinde basılır.
    var $loadError = $('<div hidden></div>')
        .on('click', '.js-invoices-retry', function () { $(this).prop('disabled', true); load(); })
        .insertAfter($empty);
    var $loadMore = $('<button type="button" class="btn btn-sm btn-outline-secondary mt-2" hidden>Daha fazla yükle</button>')
        .on('click', loadMore)
        .insertAfter($loadError);

    // Finans sekmesine gomuldugunde liste O PROJEYLE sinirlanir. /Invoices
    // sayfasinda oznitelik yoktur -> null -> davranis eskisiyle birebir ayni.
    var scopeProjectId = $md.data('project-id') || null;

    var STATUS = {
        0: { text: 'Taslak', chip: 'apya-chip-neutral' },
        1: { text: 'Gönderildi', chip: 'apya-chip-brand' },
        2: { text: 'Ödendi', chip: 'apya-chip-positive' },
        3: { text: 'İptal', chip: 'apya-chip-negative' },
        4: { text: 'Gecikmiş', chip: 'apya-chip-warning' }
    };

    function esc(s) {
        return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    }

    function fmt(n) {
        return Number(n || 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function fmtDate(iso) {
        return iso ? luxon.DateTime.fromISO(iso).toLocaleString() : '—';
    }

    // "Gecikmiş" saklanan bir durum değil, sunucunun hesapladığı bayraktır (isOverdue).
    function statusChip(status, isOverdue) {
        var s = isOverdue ? STATUS[4] : (STATUS[status] || STATUS[0]);
        return '<span class="apya-chip ' + s.chip + '">' + s.text + '</span>';
    }

    function applyFilter() {
        var q = ($('#InvoiceFilter').val() || '').toLocaleLowerCase('tr-TR').trim();
        state.filtered = state.all.filter(function (x) {
            if (scopeProjectId && x.projectId !== scopeProjectId) { return false; }
            if (state.status === '4') {
                if (!x.isOverdue) { return false; }
            } else if (state.status !== '' && String(x.status) !== state.status) {
                return false;
            }
            if (!q) { return true; }
            return ((x.invoiceNumber || '').toLocaleLowerCase('tr-TR').indexOf(q) !== -1)
                || ((x.customerName || '').toLocaleLowerCase('tr-TR').indexOf(q) !== -1);
        });
        // Seçili fatura süzgeç dışına düştüyse panel onu göstermeye (ve "Ödeme Ekle"yi sunmaya) devam etmesin.
        if (state.selectedId && !state.filtered.some(function (x) { return x.id === state.selectedId; })) {
            state.selectedId = null;
            renderDetailEmpty();
        }
        renderList();
    }

    function renderList() {
        // Yükleniyor ve hata durumu state'te: süzgece yazmak ya da çipe basmak onları "bulunamadı" ile ezmez.
        var waiting = !state.all.length && state.loading;
        var failed = !state.all.length && !state.loading && state.loadFailed;
        $list.empty();
        $list.attr('aria-busy', waiting ? 'true' : null);
        $loadError.prop('hidden', !failed);
        $loadMore.prop('hidden', waiting || failed || state.total <= state.all.length);
        $empty.prop('hidden', waiting || failed || state.filtered.length > 0);
        $clearFilters.prop('hidden', !(($('#InvoiceFilter').val() || '').trim() || state.status !== ''));
        if (waiting) {
            for (var i = 0; i < 6; i++) {
                $list.append('<li aria-hidden="true"><div class="apya-md-item"><span class="apya-skeleton d-block" style="height:12px;width:70%"></span></div></li>');
            }
            $('#InvoicesPagerInfo').text('Yükleniyor…');
            return;
        }
        if (failed) {
            $('#InvoicesPagerInfo').text('—');
            return;
        }
        state.filtered.forEach(function (x) {
            var directionIcon = x.direction === 1 ? 'fa-arrow-down-long text-warning' : 'fa-arrow-up-long text-primary';
            var li = $(
                '<li><button type="button" class="apya-md-item" role="option">' +
                '  <i class="fa ' + directionIcon + '" style="width:14px" aria-hidden="true"></i>' +
                '  <span class="apya-md-item-body">' +
                '    <span class="apya-md-item-title d-block">' + esc(x.invoiceNumber || '(numarasız)') + '</span>' +
                '    <span class="apya-md-item-sub d-block">' + (x.direction === 1 ? 'Alış' : 'Satış') + ' · ' +
                esc(x.customerName || x.projectName || '—') + ' · ' + fmtDate(x.invoiceDate) + '</span>' +
                '  </span>' +
                '  <span class="apya-md-item-side">' +
                '    <span class="d-block apya-numeric fw-bold" style="font-size:12.5px">' + fmt(x.totalAmount) + ' ' + esc(x.currency) + '</span>' +
                '    ' + statusChip(x.status, x.isOverdue) +
                '  </span>' +
                '</button></li>'
            );
            var btn = li.find('button');
            btn.toggleClass('selected', x.id === state.selectedId)
               .attr('aria-selected', x.id === state.selectedId ? 'true' : 'false')
               .on('click', function () { select(x.id); });
            $list.append(li);
        });
        $('#InvoicesPagerInfo').text(state.filtered.length + ' fatura' +
            (state.total > state.all.length ? ' · ' + state.all.length + ' / ' + state.total + ' yüklendi' : ''));
    }

    function renderDetailEmpty() {
        nextDetail(); // yoldaki detay yanıtı artık çizilmez
        $detail.removeAttr('data-invoice-id');
        $md.removeClass('has-selection');
        $detail.html(
            '<div class="apya-md-empty">' +
            '  <i class="fa fa-file-invoice-dollar" aria-hidden="true"></i>' +
            '  <span>Detaylarını görmek için soldaki listeden bir fatura seçin.</span>' +
            '</div>'
        );
    }

    function itemRow(item) {
        return '<tr>' +
            '<td>' + esc(item.description) + '</td>' +
            '<td class="text-end apya-numeric">' + fmt(item.quantity) + '</td>' +
            '<td class="text-end apya-numeric">' + fmt(item.unitPrice) + '</td>' +
            '<td class="text-end apya-numeric fw-semibold">' + fmt(item.totalPrice) + '</td>' +
            '</tr>';
    }

    function renderDetail(d) {
        var items = d.items || [];
        var subtotal = items.reduce(function (s, it) { return s + (it.totalPrice || 0); }, 0);
        var tax = d.totalAmount - subtotal;
        var isSales = d.direction === 0;

        var html =
            '<button type="button" class="apya-md-back" id="InvoiceDetailBack">' +
            '  <i class="fa fa-arrow-left" aria-hidden="true"></i> Listeye dön' +
            '</button>' +

            '<div class="d-flex align-items-start justify-content-between flex-wrap gap-2 mb-3">' +
            '  <div class="min-w-0">' +
            '    <div class="d-flex align-items-center gap-2 flex-wrap">' +
            '      <span class="h6 mb-0">' + esc(d.invoiceNumber || '(numarasız)') + '</span>' + statusChip(d.status, d.isOverdue) +
            '    </div>' +
            '    <div class="text-muted mt-1" style="font-size:12.5px">' + esc(d.customerName || d.projectName || '—') + '</div>' +
            '  </div>' +
            '  <div class="d-flex gap-1 flex-wrap" id="InvoiceDetailActions">' +
            (d.status !== 3 && abp.auth.isGranted('Platform.Invoices.Edit')
                ? '<button type="button" class="btn btn-sm btn-outline-secondary" id="InvoiceDetailEdit"><i class="fa fa-pen me-1"></i>Düzenle</button>'
                : '') +
            (d.status !== 2 && d.status !== 3 && abp.auth.isGranted('Platform.Invoices.Edit')
                ? '<button type="button" class="btn btn-sm btn-outline-secondary" id="InvoiceDetailPay"><i class="fa fa-hand-holding-dollar me-1"></i>Ödeme Ekle</button>' +
                  apya.hint('Faturaya kısmi ya da tam tahsilat kaydı ekler. Ödenen tutar genel toplamı karşılayınca fatura Ödendi durumuna geçer.', 'bottom')
                : '') +
            (d.status !== 3 && abp.auth.isGranted('Platform.Invoices.Delete')
                ? '<button type="button" class="btn btn-sm btn-outline-danger" id="InvoiceDetailCancel"><i class="fa fa-ban me-1"></i>İptal Et</button>' +
                  apya.hint('Faturayı gerekçeyle iptal eder; iptal edilen fatura düzenlenemez ve ödeme alamaz. Ödemesi olan fatura iptal edilemez: önce aşağıdaki ödemeleri geri alın.', 'bottom')
                : '') +
            '    <button type="button" class="btn btn-sm btn-outline-secondary" id="InvoiceDetailPrint"><i class="fa fa-print me-1"></i>Yazdır</button>' +
            '    <a class="btn btn-sm btn-outline-secondary" id="InvoiceDetailPdf" href="' + abp.appPath + 'Invoices/Print/' + d.id + '?handler=Pdf"><i class="fa fa-file-pdf me-1"></i>' + esc(l('Invoice:Pdf:Download')) + '</a>' +
            '  </div>' +
            '</div>' +

            '<div class="row g-3 mb-3">' +
            '  <div class="col-sm-3"><div class="apya-md-overline">Düzenleme</div><div style="font-size:12.5px">' + fmtDate(d.invoiceDate) + '</div></div>' +
            '  <div class="col-sm-3"><div class="apya-md-overline">Vade</div><div style="font-size:12.5px">' + fmtDate(d.dueDate) + '</div></div>' +
            '  <div class="col-sm-3"><div class="apya-md-overline">Yön' +
            apya.hint('Satış = sizin kestiğiniz fatura; sizin için alacak doğurur. Alış = size kesilen fatura; borcunuzu oluşturur.') +
            '</div><div style="font-size:12.5px">' + (isSales ? 'Satış' : 'Alış') + '</div></div>' +
            '  <div class="col-sm-3"><div class="apya-md-overline">Ödenen</div><div class="apya-numeric" style="font-size:12.5px">' + fmt(d.paidAmount) + ' ' + esc(d.currency) + '</div></div>' +
            '</div>' +

            '<div class="mb-3"><div class="apya-md-overline">Bütçe kalemi</div><div style="font-size:12.5px">' +
            (d.budgetLineId ? esc(d.budgetLineName || '—') : '<span class="text-muted">Bağlı değil</span>') + '</div></div>' +

            '<div id="InvoiceDetailPayments" class="mb-3"></div>' +

            '<div class="table-responsive mb-3">' +
            '  <table class="table table-sm mb-0">' +
            '    <thead><tr><th>Kalem</th><th class="text-end">Adet</th><th class="text-end">Birim</th><th class="text-end">Tutar</th></tr></thead>' +
            '    <tbody>' + (items.length ? items.map(itemRow).join('') : '<tr><td colspan="4" class="text-muted text-center py-3">Kalem yok</td></tr>') + '</tbody>' +
            '  </table>' +
            '</div>' +

            '<div class="ms-auto" style="max-width:280px">' +
            '  <div class="d-flex justify-content-between" style="font-size:12.5px"><span class="text-muted">Ara toplam</span><span class="apya-numeric">' + fmt(subtotal) + ' ' + esc(d.currency) + '</span></div>' +
            '  <div class="d-flex justify-content-between mt-1" style="font-size:12.5px"><span class="text-muted">KDV (%' + fmt(d.taxRate) + ')' + (d.vatExemptionReference ? ' · istisna: ' + esc(d.vatExemptionReference) : '') + '</span><span class="apya-numeric">' + fmt(tax) + ' ' + esc(d.currency) + '</span></div>' +
            '  <div class="d-flex justify-content-between mt-2 pt-2 border-top fw-bold"><span>Genel Toplam</span><span class="apya-numeric">' + fmt(d.totalAmount) + ' ' + esc(d.currency) + '</span></div>' +
            '</div>' +

            (d.notes ? '<div class="mt-3"><div class="apya-md-overline mb-1">Notlar</div><div style="font-size:12.5px">' + esc(d.notes) + '</div></div>' : '');

        $detail.html(html).attr('data-invoice-id', d.id);
        $md.addClass('has-selection');

        $('#InvoiceDetailBack').on('click', function () {
            state.selectedId = null;
            renderList();
            renderDetailEmpty();
        });
        $('#InvoiceDetailPrint').on('click', function () {
            window.open(abp.appPath + 'Invoices/Print/' + d.id, '_blank');
        });
        $('#InvoiceDetailPay').on('click', function () {
            paymentModal.open({ invoiceId: d.id });
        });
        $('#InvoiceDetailEdit').on('click', function () {
            editModal.open({ id: d.id });
        });
        $('#InvoiceDetailCancel').on('click', function () {
            cancelModal.open({ invoiceId: d.id });
        });
        renderPayments(d);
        offerExpense(d);
    }

    // Ödemeler ayrı uçtan gelir; yanlış girilen ödeme buradan geri alınır (kasa ve cari kaydıyla
    // birlikte). Geç dönen yanıt başka bir faturanın paneline yazılmaz.
    function renderPayments(d) {
        if (!(d.paidAmount > 0)) { return; }
        var canReverse = d.status !== 3 && abp.auth.isGranted('Platform.Invoices.Edit');
        Promise.resolve(service.getPayments(d.id)).then(function (payments) {
            if ($detail.attr('data-invoice-id') !== String(d.id) || !payments || !payments.length) { return; }
            var rows = payments.map(function (p) {
                return '<tr>' +
                    '<td>' + fmtDate(p.paymentDate) + '</td>' +
                    '<td>' + esc(p.paymentMethod || '—') + (p.referenceNumber ? ' · ' + esc(p.referenceNumber) : '') + '</td>' +
                    '<td class="text-end apya-numeric">' + fmt(p.amount) + ' ' + esc(d.currency) + '</td>' +
                    '<td class="text-end">' + (canReverse
                        ? '<button type="button" class="btn btn-sm btn-link text-danger p-0 js-payment-reverse" data-id="' + esc(p.id) + '">Geri al</button>'
                        : '') + '</td>' +
                    '</tr>';
            }).join('');
            $('#InvoiceDetailPayments').html(
                '<div class="apya-md-overline mb-1">Ödemeler</div>' +
                '<div class="table-responsive"><table class="table table-sm mb-0"><tbody>' + rows + '</tbody></table></div>');
        }, function () { /* liste gelmezse panel ödemesiz kalır; detay etkilenmez */ });
    }

    $detail.on('click', '.js-payment-reverse', function () {
        var paymentId = $(this).data('id');
        abp.message.confirm(
            'Ödeme, kasa hareketi ve cari kaydıyla birlikte silinir; fatura durumu kalan ödemelere göre yeniden hesaplanır.',
            'Ödeme geri alınsın mı?',
            function (ok) {
                if (!ok) { return; }
                service.reversePayment(paymentId).then(function () {
                    abp.notify.success(l('Notify:Invoice:PaymentReversed'));
                    load(true);
                });
            });
    });

    // Alış faturasının karşılığı olan gider yoksa (ölçüt FinanceCrossCheck'te) gider penceresi
    // faturanın bilgileriyle dolu açılır. Gider izni olmayana sunucu uyarı döndürmez.
    function offerExpense(d) {
        if (d.direction !== 1 || d.status === 3 || !abp.auth.isGranted('Platform.Expenses.Create')) { return; }
        Promise.resolve(service.getExpenseCrossCheck(d.id, { abpHandleError: false })).then(function (r) {
            if (!r || !r.shouldWarn || $detail.attr('data-invoice-id') !== String(d.id)) { return; }
            $('<button type="button" class="btn btn-sm btn-outline-primary" id="InvoiceDetailExpense"><i class="fa fa-receipt me-1"></i>Gider kaydı oluştur</button>')
                .on('click', function () { expenseModal.open({ FromInvoiceId: d.id }); })
                .prependTo('#InvoiceDetailActions')
                .after(apya.hint('Fatura bütçe harcamasına sayılmaz; tutarın bütçe kalemine harcama olarak düşmesi için karşılığı olan gider kaydı girilir. Pencere faturanın bilgileriyle dolu açılır.', 'bottom'));
        }, function () { /* uç düşerse buton çıkmaz; detay etkilenmez */ });
    }

    // Seçim işareti ile panel aynı faturayı gösterir: yüklenirken önceki faturanın eylemleri durmaz,
    // geç dönen eski yanıt yeni seçimi ezmez, hata olursa seçim geri alınır.
    function renderDetailLoading() {
        $detail.removeAttr('data-invoice-id').html(
            '<div class="apya-md-empty" role="status">' +
            '  <i class="fa fa-spinner fa-spin" aria-hidden="true"></i>' +
            '  <span>Fatura yükleniyor…</span>' +
            '</div>'
        );
    }

    function select(id) {
        var isLatest = nextDetail();
        state.selectedId = id;
        renderList();
        // Ödeme sonrası aynı fatura yenilenirken panel titremesin.
        if ($detail.attr('data-invoice-id') !== String(id)) { renderDetailLoading(); }
        Promise.resolve(service.get(id)).then(function (d) {
            if (isLatest()) { renderDetail(d); }
        }, function () {
            if (!isLatest()) { return; }
            state.selectedId = null;
            renderList();
            renderDetailEmpty();
        });
    }

    // Liste hiç gelmemişken (açılış, Tekrar dene) yükleme hatası ABP penceresi açmaz, liste yerine
    // kart basılır (Faz 4 kararı 2). Veri ekrandayken (oluştur/ödeme sonrası) yenileme düşerse liste
    // korunur ve tek kanal ABP penceresidir — sessiz kalsaydı yeni fatura "kayboldu" sanılırdı.
    // Sonraki sayfa listeye eklenir; seçim ve süzgeç korunur.
    function loadMore() {
        $loadMore.prop('disabled', true);
        Promise.resolve(service.getList({ skipCount: state.all.length, maxResultCount: PAGE_SIZE, sorting: 'invoiceDate desc', projectId: scopeProjectId || undefined }))
            .then(function (result) {
                state.total = result.totalCount || state.total;
                state.all = state.all.concat(result.items || []);
                applyFilter();
            })
            .finally(function () { $loadMore.prop('disabled', false); });
    }

    function load(keepSelection) {
        var isLatest = nextList();
        var initial = !state.all.length;
        state.loading = true;
        state.loadFailed = false;
        if (!state.all.length) { renderList(); }
        Promise.resolve(service.getList({ maxResultCount: PAGE_SIZE, sorting: 'invoiceDate desc', projectId: scopeProjectId || undefined }, { abpHandleError: !initial })).then(function (result) {
            if (!isLatest()) { return; }
            state.loading = false;
            state.loadFailed = false;
            state.all = result.items || [];
            state.total = result.totalCount || state.all.length;
            if (!keepSelection) { state.selectedId = null; }
            applyFilter();
            // FUX-05 · Adresteki fatura (yalnız ilk yüklemede, bir kez) seçili açılır.
            var focusing = false;
            if (focusInvoiceId) {
                focusing = state.filtered.some(function (x) { return x.id === focusInvoiceId; });
                if (focusing) { state.selectedId = focusInvoiceId; }
                focusInvoiceId = null;
            }
            var stillThere = state.filtered.some(function (x) { return x.id === state.selectedId; });
            if (!stillThere) {
                state.selectedId = null;
                var isDesktop = window.matchMedia('(min-width: 992px)').matches;
                if (isDesktop && state.filtered.length > 0) {
                    select(state.filtered[0].id);
                } else {
                    renderList();
                    renderDetailEmpty();
                }
                return;
            }
            renderList();
            if (state.selectedId) { select(state.selectedId); }
            // select() listeyi yeniden çizer: kaydırma onun ardından, güncel öğede.
            if (focusing) {
                var selectedItem = $list.find('.apya-md-item.selected')[0];
                if (selectedItem) { selectedItem.scrollIntoView({ block: 'nearest' }); }
            }
        }, function (err) {
            if (!isLatest()) { return; }
            state.loading = false;
            state.loadFailed = true;
            if (!state.all.length) {
                $loadError.html(apya.loadState.errorHtml('Faturalar yüklenemedi.', 'js-invoices-retry', err));
                renderList();
            }
        });
    }

    // ── Olaylar ──
    var filterDebounce;
    $('#InvoiceFilter').on('keyup', function () {
        clearTimeout(filterDebounce);
        filterDebounce = setTimeout(applyFilter, 250);
    });

    $('#InvoiceStatusPills').on('click', 'button[data-status]', function () {
        $('#InvoiceStatusPills button').removeClass('btn-primary').addClass('btn-outline-secondary');
        $(this).removeClass('btn-outline-secondary').addClass('btn-primary');
        state.status = $(this).data('status').toString();
        applyFilter();
    });

    createModal.onResult(function () { abp.notify.success(l('Notify:Invoice:Created')); load(true); });
    paymentModal.onResult(function () { abp.notify.success(l('Notify:Invoice:PaymentRecorded')); load(true); });
    editModal.onResult(function () { abp.notify.success(l('Notify:Invoice:Updated')); load(true); });
    cancelModal.onResult(function () { abp.notify.success(l('Notify:Invoice:Cancelled')); load(true); });
    expenseModal.onResult(function () { abp.notify.success(l('Notify:Invoice:ExpenseCreated')); load(true); });

    $('#NewInvoiceButton').click(function (e) { e.preventDefault(); createModal.open(); });

    // İçe aktarma pencereyi kendisi kapatmaz; kayıt olduysa kapanınca liste yeniden yüklenir.
    var importModal = new abp.ModalManager(abp.appPath + 'Invoices/ImportModal');
    var invoicesImported = false;
    importModal.onOpen(function () { invoicesImported = false; });
    importModal.onClose(function () { if (invoicesImported) { load(true); } });
    $(document).on('apya:excel-imported', function () { invoicesImported = true; });
    $('#InvoicesImportExcel').on('click', function () { importModal.open(); });

    // Süzgeç istemcide; sunucu aynı süzgeci (proje, durum, arama) dosyada yeniden uygular.
    $('<button type="button" class="btn btn-sm btn-outline-secondary ms-auto" data-transfer-export><i class="fa fa-file-excel me-1" aria-hidden="true"></i></button>')
        .append(document.createTextNode(l('Export:ExcelButton')))
        .appendTo('#InvoiceStatusPills')
        .on('click', function () {
            var params = new URLSearchParams({ handler: 'Excel' });
            if (window.apyaExportFormat) { params.append('format', window.apyaExportFormat); }
            if (scopeProjectId) { params.append('projectId', scopeProjectId); }
            if (state.status !== '') { params.append('status', state.status); }
            var q = ($('#InvoiceFilter').val() || '').trim();
            if (q) { params.append('q', q); }
            window.location.href = abp.appPath + 'Invoices?' + params.toString();
        });

    // Cariler'deki "+ Yeni Fatura" ile ?customerId=... üzerinden gelindiyse
    // formu o cari ön-dolu şekilde otomatik aç.
    // Yalniz /Invoices sayfasinda: Finans sekmesinde ?customerId yok, ama
    // olsaydi bile orada fatura formunu kendiliginden acmak istemiyoruz.
    var presetCustomerId = scopeProjectId
        ? null
        : new URLSearchParams(window.location.search).get('customerId');
    if (presetCustomerId) {
        createModal.open({ customerId: presetCustomerId });
    }

    // FUX-05 · Finans Merkezi "Son İşlemler" satırı ?invoiceId=... ile gelir: liste ilk kez
    // yüklenince o fatura seçili açılır (süzgeçte değilse ya da görülemiyorsa sessizce geçilir).
    var focusInvoiceId = new URLSearchParams(window.location.search).get('invoiceId');

    load();
});
