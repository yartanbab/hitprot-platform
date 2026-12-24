/* Dosya penceresi: data-file-view taşıyan bağlantıya tıklanınca dosya pencerede açılır.
   Bağlantının adresi görüntüleme adresidir; Ctrl/Cmd+tık ve orta tık tarayıcının kendi yeni sekmesine kalır.
   Sayfa, açılan dosyaya eylem eklemek için "apya:file-view" olayını dinler (Documents.js). */
$(function () {
    var el = document.getElementById('FileViewer');
    if (!el) { return; }
    var l = abp.localization.getResource('Platform');
    var modal = new bootstrap.Modal(el);
    var $body = $('#FileViewerBody');
    var $actions = $('#FileViewerActions');
    // Hızlı art arda açmada eski dosyanın yanıtı yenisinin üstüne çizilmesin.
    var nextOpen = apya.latest();

    function message(icon, key) {
        $body.empty().append($('<div class="apya-src-empty">').append(
            $('<i aria-hidden="true">').addClass('fa ' + icon + ' fa-2x mb-2'),
            $('<div>').text(l(key))));
    }

    function draw(url, name, type) {
        if (type.indexOf('image/') === 0) {
            $body.empty().append($('<img class="apya-fv-image">').attr({ src: url, alt: name }));
        } else if (type.indexOf('application/pdf') === 0 || type.indexOf('text/plain') === 0) {
            $body.empty().append($('<iframe class="apya-fv-frame">').attr({ src: url + '#navpanes=0', title: name }));
        } else {
            message('fa-file-arrow-down', 'Grants:FileViewer:NoPreview');
        }
    }

    function open(link) {
        var $link = $(link);
        var url = link.href;
        var name = $link.text().trim();
        var isLatest = nextOpen();

        $('#FileViewerTitle').text(name);
        $('#FileViewerMeta').text($link.data('file-meta') || '');
        $('#FileViewerTab').attr('href', url);
        $('#FileViewerDownload').attr('href', url.replace('&inline=true', ''));
        $actions.empty().addClass('d-none');
        message('fa-spinner fa-spin', 'Grants:FileViewer:Loading');
        modal.show();
        $(document).trigger('apya:file-view', [link, $actions]);

        // Türü sunucu söyler: hangi dosyanın tarayıcıda açılabildiği tek yerde (StoredFileResults) durur.
        fetch(url, { method: 'HEAD', credentials: 'same-origin' }).then(function (r) {
            if (!isLatest()) { return; }
            // Oturum düştüyse giriş sayfasına yönlenir; onu dosya sanıp gösterme.
            if (!r.ok || r.redirected) { message('fa-triangle-exclamation', 'Grants:FileViewer:Failed'); return; }
            draw(url, name, r.headers.get('content-type') || '');
        }, function () {
            if (isLatest()) { message('fa-triangle-exclamation', 'Grants:FileViewer:Failed'); }
        });
    }

    $(document).on('click', 'a[data-file-view]', function (e) {
        if (e.ctrlKey || e.metaKey || e.shiftKey || e.which > 1) { return; }
        e.preventDefault();
        open(this);
    });

    // Kapanınca PDF bellekte kalmasın; açılmakta olan yanıt da çizilmesin.
    el.addEventListener('hidden.bs.modal', function () {
        nextOpen();
        $body.empty();
        $actions.empty().addClass('d-none');
    });

    window.apyaFileViewer = { open: open, close: function () { modal.hide(); } };
});
