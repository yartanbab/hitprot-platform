// KOTA DUVARI → YÜKSELTME YÖNLENDİRMESİ
//
// Paket kotası dolduğunda sunucu BusinessException atıyor ("en fazla N proje…, paketinizi
// yükseltin") ve ABP bunu düz bir hata kutusunda gösteriyordu: metin yükseltmeyi söylüyor
// ama kullanıcının gidebileceği bir yer yok. Kotanın dolduğu an, kullanıcının tam da
// yapmak istediği işi yapamadığı andır — yönlendirme için en değerli nokta burasıdır.
//
// Yöntem: abp.ajax.showError override'ı. Yalnız iki kota koduna dokunur, geri kalan TÜM
// hatalar ABP'nin kendi kutusuna gider — davranış değişmez. Ek popup AÇMAZ, ABP'ninkinin
// YERİNE geçer.
(function () {
    // Sunucudaki hata kodları. Tek kaynak: PackageQuotaErrorCodes (Domain.Shared);
    // ayrışmayı QuotaUpsell_Tests ölçüyor.
    var QUOTA_ERROR_CODES = {
        'Platform:Error:MaxProjectsReached': true,
        'Platform:Error:MaxUsersReached': true
    };

    var SUBSCRIPTION_URL = '/Subscription';

    // SALT OKUNUR HESAP (deneme bitti). Tek kaynak: PlatformDomainErrorCodes.SubscriptionReadOnly
    // ve PlatformFeatures.ReadOnly; ayrışmayı QuotaUpsell_Tests ölçüyor.
    var READ_ONLY_ERROR_CODE = 'Platform:Subscription:ReadOnly';
    var READ_ONLY_FEATURE = 'Platform.ReadOnly';

    // Açılmadan durdurulan pencereler: oluştur / düzenle / içe aktar. Diğerleri (ayrıntı, özet)
    // açılır; içlerinden bir kayıt denenirse sunucu kapısı yine durdurur.
    var BLOCKED_MODAL = /(Create|Edit|Import)Modal$/;

    // Salt okunur hesapta da çalışan alanlar (ReadOnlyAllowedWrites ile aynı kökler).
    var ALLOWED_MODAL_ROOTS = ['/grants/', '/companyprofile/', '/account/', '/subscription/'];

    function isReadOnlyError(error) {
        return !!(error && error.code === READ_ONLY_ERROR_CODE);
    }

    // Bürünen host kapıdan muaf (sunucuyla aynı kural). Bayrağı ABP'nin istemci yapılandırması
    // taşır; host'ta HostFeatureValueProvider onu hiçbir zaman "true" saymaz.
    function isReadOnlyActive() {
        try {
            if (abp.currentUser && abp.currentUser.impersonatorUserId) { return false; }
            return !!(abp.features && abp.features.isEnabled && abp.features.isEnabled(READ_ONLY_FEATURE));
        } catch (e) {
            return false;
        }
    }

    function shouldBlockModal(viewUrl) {
        if (!viewUrl || !isReadOnlyActive()) { return false; }

        var path = String(viewUrl).split('?')[0];
        if (path.charAt(0) !== '/') { path = '/' + path; }

        var lower = path.toLowerCase();
        for (var i = 0; i < ALLOWED_MODAL_ROOTS.length; i++) {
            if (lower.indexOf(ALLOWED_MODAL_ROOTS[i]) === 0) { return false; }
        }
        return BLOCKED_MODAL.test(path);
    }

    function canRenderModal() {
        return typeof $ !== 'undefined' && typeof bootstrap !== 'undefined' && !!bootstrap.Modal;
    }

    function t(key) {
        try {
            return abp.localization.getResource('Platform')(key);
        } catch (e) {
            return key;
        }
    }

    function isQuotaError(error) {
        return !!(error && error.code && QUOTA_ERROR_CODES[error.code]);
    }

    // "Paketim" ekranı TenantSettings iznine bağlı. İzni olmayan kullanıcıyı oraya
    // göndermek 403'e sürüklerdi; ona yalnız kime başvuracağı söylenir.
    function canViewSubscription() {
        try {
            return !!(abp.auth && abp.auth.isGranted && abp.auth.isGranted('Platform.TenantSettings'));
        } catch (e) {
            return false;
        }
    }

    // Testten erişilebilir yüzey. Modal'ın kendisi jQuery + Bootstrap istiyor (repoda
    // jQuery devDependency yok) — karar mantığı burada, DOM canlı QA ile doğrulanır.
    window.apya = window.apya || {};
    window.apya.quotaUpsell = {
        isQuotaError: isQuotaError,
        canViewSubscription: canViewSubscription,
        subscriptionUrl: SUBSCRIPTION_URL,
        isReadOnlyError: isReadOnlyError,
        isReadOnlyActive: isReadOnlyActive,
        shouldBlockModal: shouldBlockModal
    };

    if (typeof abp === 'undefined' || !abp.ajax || !abp.ajax.showError) {
        return;
    }

    var originalShowError = abp.ajax.showError;

    abp.ajax.showError = function (error) {
        var readOnly = isReadOnlyError(error);
        if (!readOnly && !isQuotaError(error)) {
            return originalShowError.apply(this, arguments);
        }

        // Bootstrap/jQuery beklenmedik şekilde yoksa sessiz kalma — ABP'nin kutusuna dön.
        if (!canRenderModal()) {
            return originalShowError.apply(this, arguments);
        }

        if (readOnly) {
            showReadOnly(error.message || '');
        } else {
            showUpsell(error.message || '');
        }
        // ABP dönen değeri yalnız zincirlemek için kullanıyor; modal kendi yaşam
        // döngüsünü yönetiyor.
        return null;
    };

    function showUpsell(message) {
        var showLink = canViewSubscription();

        // Modal her seferinde yeniden kurulur ve kapanınca DOM'dan silinir: ekranda
        // birikmemesi ve bayat metin göstermemesi için.
        var $modal = $(
            '<div class="modal fade" tabindex="-1" role="dialog"' +
            '     aria-labelledby="ApyaQuotaUpsellTitle">' +
            '  <div class="modal-dialog modal-dialog-centered" role="document">' +
            '    <div class="modal-content">' +
            '      <div class="modal-header">' +
            '        <h5 class="modal-title" id="ApyaQuotaUpsellTitle">' +
            '          <i class="fa fa-arrow-up-right-dots text-primary me-2"></i>Paket sınırınıza ulaştınız' +
            '        </h5>' +
            '        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Kapat"></button>' +
            '      </div>' +
            '      <div class="modal-body">' +
            '        <p class="mb-2 js-quota-upsell-message"></p>' +
            '        <p class="text-muted small mb-0">' +
            (showLink
                ? 'Üst paketin neler getirdiğini "Paketim" ekranından görebilirsiniz. Mevcut verileriniz etkilenmez.'
                : 'Paket yükseltmesi için kurumunuzun sistem yöneticisiyle görüşün.') +
            '        </p>' +
            '      </div>' +
            '      <div class="modal-footer">' +
            '        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Kapat</button>' +
            (showLink
                ? '        <a class="btn btn-primary" href="' + SUBSCRIPTION_URL + '">' +
                  '          <i class="fa fa-gem me-1"></i>Paketimi görüntüle</a>'
                : '') +
            '      </div>' +
            '    </div>' +
            '  </div>' +
            '</div>');

        // Metin .text() ile basılır: sunucu mesajı HTML olarak yorumlanmamalı.
        $modal.find('.js-quota-upsell-message').text(message);

        // Düğüm doğrudan body'ye takılır. Bir araç çubuğunun/kartın içine basılırsa
        // yığın bağlamı yüzünden backdrop'un ALTINDA kalır.
        $modal.appendTo(document.body);
        $modal.on('hidden.bs.modal', function () { $modal.remove(); });

        bootstrap.Modal.getOrCreateInstance($modal[0]).show();
    }

    // Salt okunur paket penceresi. Metinler tr.json'dan (ReadOnly:Modal.*); sunucu mesajı
    // geldiyse o basılır. Düğme Paketim'e gider; izni olmayana yalnız yöneticisine başvurması söylenir.
    function showReadOnly(message) {
        var showLink = canViewSubscription();

        var $modal = $(
            '<div class="modal fade" tabindex="-1" role="dialog" aria-labelledby="ApyaReadOnlyTitle">' +
            '  <div class="modal-dialog modal-dialog-centered" role="document">' +
            '    <div class="modal-content">' +
            '      <div class="modal-header">' +
            '        <h5 class="modal-title" id="ApyaReadOnlyTitle">' +
            '          <i class="fa fa-lock text-primary me-2"></i><span class="js-readonly-title"></span>' +
            '        </h5>' +
            '        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>' +
            '      </div>' +
            '      <div class="modal-body">' +
            '        <p class="mb-2 js-readonly-message"></p>' +
            '        <p class="text-muted small mb-0 js-readonly-hint"></p>' +
            '      </div>' +
            '      <div class="modal-footer">' +
            '        <button type="button" class="btn btn-outline-secondary js-readonly-close" data-bs-dismiss="modal"></button>' +
            (showLink
                ? '        <a class="btn btn-primary js-readonly-cta" href="' + SUBSCRIPTION_URL + '">' +
                  '          <i class="fa fa-gem me-1"></i><span></span></a>'
                : '') +
            '      </div>' +
            '    </div>' +
            '  </div>' +
            '</div>');

        // Metinler .text() ile basılır: sunucu mesajı HTML olarak yorumlanmamalı.
        $modal.find('.js-readonly-title').text(t('ReadOnly:Modal.Title'));
        $modal.find('.js-readonly-message').text(message || t('ReadOnly:Modal.Message'));
        $modal.find('.js-readonly-hint').text(t(showLink ? 'ReadOnly:Modal.HintAdmin' : 'ReadOnly:Modal.HintMember'));
        $modal.find('.js-readonly-close').text(t('ReadOnly:Modal.Close'));
        $modal.find('.btn-close').attr('aria-label', t('ReadOnly:Modal.Close'));
        $modal.find('.js-readonly-cta span').text(t('ReadOnly:Modal.Cta'));

        $modal.appendTo(document.body);
        $modal.on('hidden.bs.modal', function () { $modal.remove(); });

        bootstrap.Modal.getOrCreateInstance($modal[0]).show();
    }

    // Oluştur/düzenle penceresi salt okunur hesapta HİÇ açılmaz: kullanıcı formu doldurup
    // kaydette duvara çarpmasın. Sarmalayıcı yalnız open'a dokunur; karar shouldBlockModal'da.
    // Sayfa betikleri yöneticilerini DOM hazır olunca kurar; bu betik genel demette onlardan önce yüklenir.
    if (abp.ModalManager) {
        var OriginalModalManager = abp.ModalManager;

        abp.ModalManager = function (options) {
            var manager = new OriginalModalManager(options);
            var viewUrl = typeof options === 'string' ? options : (options && options.viewUrl);
            var originalOpen = manager.open;

            manager.open = function () {
                if (shouldBlockModal(viewUrl) && canRenderModal()) {
                    showReadOnly('');
                    return;
                }
                return originalOpen.apply(manager, arguments);
            };

            return manager;
        };
        abp.ModalManager.prototype = OriginalModalManager.prototype;
    }
})();
