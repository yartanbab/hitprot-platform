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
