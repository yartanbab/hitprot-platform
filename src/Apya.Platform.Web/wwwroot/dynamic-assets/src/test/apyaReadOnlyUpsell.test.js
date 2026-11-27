import { describe, it, expect, beforeAll, beforeEach } from 'vitest';

// Salt okunur kip KARARLARI: hangi hata salt okunur sayılır, durum ne zaman etkin, hangi
// pencere açılmadan durur. Modal DOM'u jQuery + Bootstrap ister (repoda jQuery devDependency
// yok) — canlı QA ile doğrulanır.

let upsell;
let enabled;
let impersonator;
let opened;

beforeAll(async () => {
    enabled = {};
    impersonator = null;
    opened = [];

    global.abp = {
        ajax: { showError: function () { return 'abp-kutusu'; } },
        auth: { isGranted: function () { return false; } },
        features: { isEnabled: function (name) { return enabled[name] === true; } },
        currentUser: {},
        ModalManager: function (options) {
            return { open: function () { opened.push(options); } };
        }
    };
    Object.defineProperty(global.abp.currentUser, 'impersonatorUserId', { get: () => impersonator });

    await import('../../../js/apya-quota-upsell.js');
    upsell = window.apya.quotaUpsell;
});

beforeEach(() => {
    enabled = {};
    impersonator = null;
    opened = [];
});

describe('salt okunur hatası', () => {
    it('sunucunun salt okunur kodunu tanır', () => {
        expect(upsell.isReadOnlyError({ code: 'Platform:Subscription:ReadOnly' })).toBe(true);
    });

    it('kota kodunu ve başka hataları salt okunur saymaz', () => {
        expect(upsell.isReadOnlyError({ code: 'Platform:Error:MaxUsersReached' })).toBe(false);
        expect(upsell.isReadOnlyError(null)).toBe(false);
    });

    // jsdom'da Bootstrap yok → salt okunur hata da güvenli tarafa, ABP'nin kutusuna düşer.
    it('Bootstrap yokken salt okunur hatayı yutmaz', () => {
        expect(abp.ajax.showError({ code: 'Platform:Subscription:ReadOnly', message: 'x' })).toBe('abp-kutusu');
    });
});

describe('salt okunur durumu', () => {
    it('bayrak kapalıyken etkin değil', () => {
        expect(upsell.isReadOnlyActive()).toBe(false);
    });

    it('bayrak açıkken etkin', () => {
        enabled['Platform.ReadOnly'] = true;
        expect(upsell.isReadOnlyActive()).toBe(true);
    });

    // Sunucuyla aynı kural: bürünen host kapıdan muaf.
    it('bürünen host için etkin değil', () => {
        enabled['Platform.ReadOnly'] = true;
        impersonator = 'b2a1c3d4-0000-0000-0000-000000000001';
        expect(upsell.isReadOnlyActive()).toBe(false);
    });
});

describe('pencere kararı', () => {
    it('oluştur, düzenle ve içe aktar pencerelerini durdurur', () => {
        enabled['Platform.ReadOnly'] = true;
        expect(upsell.shouldBlockModal('/Tasks/CreateModal')).toBe(true);
        expect(upsell.shouldBlockModal('/Invoices/EditModal?id=1')).toBe(true);
        expect(upsell.shouldBlockModal('/Expenses/ImportModal')).toBe(true);
        // abp.appPath + 'Expenses/CreateModal' biçimi (baştaki / olmadan) da tanınır.
        expect(upsell.shouldBlockModal('Expenses/CreateModal')).toBe(true);
    });

    it('ayrıntı ve özet pencerelerini açar', () => {
        enabled['Platform.ReadOnly'] = true;
        expect(upsell.shouldBlockModal('/FxRevaluations/DetailModal')).toBe(false);
        expect(upsell.shouldBlockModal('/Projects/BudgetSummaryModal')).toBe(false);
    });

    it('ücretsiz zemindeki pencereleri açar', () => {
        enabled['Platform.ReadOnly'] = true;
        expect(upsell.shouldBlockModal('/Grants/CallImportModal')).toBe(false);
        expect(upsell.shouldBlockModal('/CompanyProfile/EditModal')).toBe(false);
    });

    it('bayrak kapalıyken hiçbir pencereyi durdurmaz', () => {
        expect(upsell.shouldBlockModal('/Tasks/CreateModal')).toBe(false);
    });
});

describe('ModalManager sarmalayıcısı', () => {
    it('açık hesapta pencereyi açar', () => {
        new abp.ModalManager({ viewUrl: '/Tasks/CreateModal' }).open();
        expect(opened).toHaveLength(1);
    });

    // Bootstrap yoksa paket penceresi çizilemez: pencere açılır, kayıt sunucuda yine durur.
    it('Bootstrap yokken salt okunur hesapta da pencereyi açar', () => {
        enabled['Platform.ReadOnly'] = true;
        new abp.ModalManager('/Tasks/CreateModal').open();
        expect(opened).toHaveLength(1);
    });
});
