/* Kurumsal Veriler — katalogdan gelen ya da uzun çoklu seçimler aranabilir seçicidir (select2).
   Seçicinin altındaki <select multiple> formu gönderir; select2 yalnız görünümdür. select2 yüklenemezse
   düz çoklu seçim kutusu çalışmaya devam eder. */
(function () {
    if (!window.jQuery || !jQuery.fn.select2) { return; }

    jQuery('[data-firm-param-searchable]').each(function () {
        var $select = jQuery(this);
        $select.select2({
            width: '100%',
            placeholder: $select.data('placeholder') || '',
            closeOnSelect: false
        });
    });
})();

/* Metin kutusunda Enter, formun İLK gönder düğmesini çalıştırır: o da bir bilginin "Hâlâ güncel" teyit
   düğmesi (formaction) olabilir. Enter her zaman sayfanın Kaydet'ine gider. Etiket kutuları (hibe profili)
   Enter'ı kendisi yakalar; ondan önce davranılmaz. */
(function () {
    var form = document.getElementById('firm-data-form');
    var save = form && form.querySelector('[data-firm-data-save]');
    if (!save) { return; }
    form.addEventListener('keydown', function (e) {
        var el = e.target;
        if (e.key !== 'Enter' || e.defaultPrevented || el.tagName !== 'INPUT') { return; }
        if (/^(button|submit|checkbox|radio|file)$/i.test(el.type) || el.classList.contains('select2-search__field')) { return; }
        e.preventDefault();
        if (form.requestSubmit) { form.requestSubmit(save); } else { save.click(); }
    });
})();
