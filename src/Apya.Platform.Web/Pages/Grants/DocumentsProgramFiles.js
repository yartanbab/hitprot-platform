/* Hibe dosyası · Belgeler: programın resmî dosyaları. İçinde bulunulan aşamanın dosyaları önde durur. */
$(function () {
    var l = abp.localization.getResource('Platform');
    var loadedFor = null;

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    // Dosya adı öznitelik içine de yazılır; jQuery'nin html() kaçışı tırnağı kapsamaz.
    function attr(t) { return esc(t).replace(/"/g, '&quot;'); }

    function row(file, isNow, phaseKeys) {
        var phase = file.phase == null
            ? l('Grants:ProgramFiles:AnyPhase') : l('Grants:File:Phase:' + phaseKeys[file.phase]);
        return '<div class="d-flex align-items-center gap-2"><span class="flex-fill">' +
            '<a class="apya-doc-program-file" data-file-view href="/Grants/Program?handler=File&fileId=' + file.id +
            '&inline=true">' + esc(file.name) + '</a>' +
            '<span class="apya-doc-hint">' + esc(phase) +
            (isNow ? ' · ' + esc(l('Grants:ProgramFiles:Now')) : '') + '</span></span>' +
            '<a class="btn btn-sm btn-outline-secondary" href="/Grants/Program?handler=File&fileId=' + file.id +
            '" title="' + attr(l('Grants:ProgramFiles:Download')) + '" aria-label="' +
            attr(l('Grants:ProgramFiles:DownloadLabel', file.name)) + '">' +
            '<i class="fa fa-download" aria-hidden="true"></i></a></div>';
    }

    function paint(files, header) {
        function isNow(file) { return file.phase === header.phase; }
        var sorted = files.filter(isNow).concat(files.filter(function (f) { return !isNow(f); }));
        $('#ProgramFileList').html(sorted.map(function (f) {
            return row(f, isNow(f), window.apyaGrantFile.keys.phase);
        }).join(''));
        $('#ProgramFiles').toggleClass('d-none', files.length === 0);
    }

    // Başlık her yazımdan sonra yenilenir; dosyalar yalnız aşama değişince yeniden okunur.
    function load(header) {
        var key = header.grantId + ':' + header.phase;
        if (loadedFor === key) { return; }
        loadedFor = key;
        // Künye okunamazsa Belgeler çalışmaya devam eder; kart gizli kalır.
        apya.platform.grants.grantProgramProfile.get(header.grantId, { abpHandleError: false })
            .then(function (program) { paint(program.files, header); }, function () { loadedFor = null; });
    }

    $(document).on('apya:grant-file', function (e, header) { load(header); });
    if (window.apyaGrantFile && window.apyaGrantFile.model) { load(window.apyaGrantFile.model); }
});
