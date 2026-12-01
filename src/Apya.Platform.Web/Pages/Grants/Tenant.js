$(function () {
    var profileSvc = apya.platform.grants.firmProfile;
    var firmDataSvc = apya.platform.grants.firmData;
    var recoSvc = apya.platform.grants.grantRecommendation;
    var appSvc = apya.platform.grants.grantApplication;
    var l = abp.localization.getResource('Platform');
    // Salt-okur kullanıcı (yalnız görme izni) yazma denetimlerini görmez; sunucu yazmayı zaten
    // reddeder. Firma: ManageApplications, danışman: Edit — ikisi taraf-özeldir, biri yeter.
    var canWrite = abp.auth.isGranted('Platform.Grants.ManageApplications') || abp.auth.isGranted('Platform.Grants.Edit');
    if (!canWrite) {
        $('a[href="/Grants/Idea"]').addClass('d-none');
        $('#SaveProfileBtn').addClass('d-none');
    }


    // Aşama ve dilim: adlar sunucudan (GrantStatusCatalog → _StatusMap), etiketler
    // yerelleştirmeden. Eskiden ikisi de elle Türkçe yazılıydı ve "Ödeme" aşaması
    // "ai" tonundaydı — o ton platformda yapay zekâ yüzeylerine ayrılmış.
    var stageLabels = apyaGrantStatus.stage.keys.map(function (k) { return l('Grants:Stage:' + k); });
    var stageTone = apyaGrantStatus.stage.tones;
    var trancheStatusLabels = apyaGrantStatus.tranche.keys.map(function (k) { return l('Grants:Tranche:' + k); });

    // GrantEligibilityRule enum sırasıyla birebir.
    var ruleKeys = ['CompanySize', 'CompanyAge', 'Trl', 'StaffCount', 'RdStaffCount', 'Revenue', 'Consortium', 'Region', 'OrganizationType', 'CountryParticipation'];

    var feed = [];
    var feedFailed = false;
    // Ekranda son boyanan kartlar (sekme + gelişmiş filtre); Excel'e aktarma bunları gönderir.
    var paintedItems = [];
    // Son akış okuması başarıyla geldi mi. Okuma sürerken ya da düştüyse false: "N çağrı" cümlesi
    // eldeki boş ya da eski diziyi sayıp "0 çağrı" veya yeni profille uyuşmayan sayı basmasın.
    var feedLoaded = false;
    var activeTab = 'eligible';
    var nextLoad = apya.latest();
    // Akışın kendi bileti: akışın Tekrar dene'si profil yüklemesini bayatlatmaz.
    var nextFeed = apya.latest();
    // Son başarılı profil okuması; null = form henüz boyanmadı ya da okuma düştü.
    var profile = null;

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    // Programın tutar para birimi (GrantCurrencies); bilinmeyen kod ₺ sayılır.
    var CUR = { TRY: '₺', EUR: '€', USD: '$', GBP: '£' };
    function sym(cur) { return CUR[cur] || cur || '₺'; }
    function money(v, cur) { return v != null ? Math.round(v).toLocaleString('tr-TR') + ' ' + sym(cur) : '—'; }
    // Tavan belirtilmemiş program 0 ile saklanır (MaxAmount kolonu NOT NULL) — "0 ₺" yerine — göster.
    function ceiling(v, cur) { return v ? money(v, cur) : '—'; }
    function fmtDate(v) { return v ? new Date(v).toLocaleDateString('tr-TR') : '—'; }

    // ---------- Etiket (chip) girişi ----------
    // Bölge (data-kind=1) il sözlüğünden gelir (_ProvinceList): yazım resmi ada çevrilir.
    // TurkeyProvinces.Key ile aynı kural — sunucu da aynı adı kabul eder. Parameters.js'te eşi var.
    var PROVINCE_FOLD = { 'ı': 'i', 'ğ': 'g', 'ü': 'u', 'ş': 's', 'ö': 'o', 'ç': 'c', 'â': 'a', 'î': 'i', 'û': 'u' };
    function provinceKey(v) {
        return String(v || '').trim().toLocaleLowerCase('tr-TR')
            .replace(/[ığüşöçâîû]/g, function (c) { return PROVINCE_FOLD[c]; })
            .replace(/̇/g, '');
    }
    function provinceOf(v) {
        var key = provinceKey(v);
        var hit = null;
        $('#ApyaProvinceList option').each(function () {
            if (provinceKey(this.value) === key) { hit = this.value; return false; }
        });
        return hit;
    }

    // fromLoad: kayıttan gelen değer. Listede olmayan eski bölge metni silinmez, işaretlenir —
    // kayıt sunucuda reddedileceği için kurum onu görüp kaldırabilmeli.
    function addTag($input, value, fromLoad) {
        value = (value || '').trim();
        if (!value) { return; }
        var invalid = false;
        if (String($input.data('kind')) === '1') {
            var province = provinceOf(value);
            if (province) {
                value = province;
            } else if (!fromLoad) {
                abp.notify.warn(l('Grants:Region:NotProvince', value));
                return;
            } else {
                invalid = true;
            }
        }
        var $chips = $input.find('.apya-tag-chips');
        var dup = $chips.find('.apya-tag-chip').filter(function () {
            return $(this).contents().first().text().trim().toLowerCase() === value.toLowerCase();
        }).length;
        if (!dup) {
            $chips.append('<span class="apya-tag-chip' + (invalid ? ' is-invalid' : '') + '"' +
                (invalid ? ' title="' + esc(l('Grants:Region:NotProvince', value)) + '"' : '') + '>' + esc(value) +
                '<button type="button" class="apya-tag-remove" aria-label="&times;">&times;</button></span>');
        }
    }
    function getTags(kind) {
        return $('.apya-tag-input[data-kind="' + kind + '"] .apya-tag-chip')
            .map(function () { return $(this).contents().first().text().trim(); }).get();
    }
    function setTags(kind, values) {
        var $input = $('.apya-tag-input[data-kind="' + kind + '"]');
        $input.find('.apya-tag-chips').empty();
        (values || []).forEach(function (v) { addTag($input, v, true); });
    }

    $(document).on('keydown', '.apya-tag-entry', function (e) {
        if (e.key === 'Enter' || e.key === ',') {
            e.preventDefault();
            addTag($(this).closest('.apya-tag-input'), $(this).val());
            $(this).val('');
        }
    });
    $(document).on('blur', '.apya-tag-entry', function () {
        addTag($(this).closest('.apya-tag-input'), $(this).val());
        $(this).val('');
    });
    $(document).on('click', '.apya-tag-remove', function () {
        $(this).closest('.apya-tag-chip').remove();
    });

    // ---------- Profil ----------
    function num(sel) {
        // Maskeli tutar alanında .val() "1.234,56" döndürür; Number() NaN verir.
        var el = $(sel)[0];
        if (el && el.__apyaMoney) { return apya.moneyInput.getValue(el); }
        var v = $(sel).val(); return v === '' || v == null ? null : Number(v);
    }

    // Kurum türü formu ikiye ayırır: şirket alanları ile STK alanları asla birlikte
    // görünmez. Görünmeyen grubun değerini sunucu zaten temizler (FirmProfileAppService.Apply),
    // burada yalnız görünürlük yönetilir.
    function applyOrgType(type) {
        var isNgo = type !== 0;
        $('[data-org-group="company"]').toggleClass('d-none', isNgo);
        $('[data-org-group="ngo"]').toggleClass('d-none', !isNgo);
    }

    function setThematic(values) {
        $('#ProfileThematic .apya-choice').each(function () {
            $(this).toggleClass('is-on', values.indexOf(String($(this).data('area'))) >= 0);
        });
    }

    function getThematic() {
        return $('#ProfileThematic .apya-choice.is-on').map(function () {
            return String($(this).data('area'));
        }).get();
    }

    $('#ProfileThematic').on('click', '.apya-choice', function () {
        $(this).toggleClass('is-on');
    });

    $('#ProfileOrgType').on('change', function () {
        applyOrgType(Number($(this).val()));
    });

    // Eksik alan sayısı, "koşullu" kovadaki çağrı sayısıyla doğrudan ilişkili:
    // profil dolunca o çağrılar ölçülebilir hâle gelir. Akış profilden sonra gelirse de yenilenir.
    // Sayı akıştan gelir: akış henüz gelmediyse ya da düştüyse cümle boş kalır, akış gelince boyanır.
    function paintGain() {
        if (!profile) { return; }
        var conditional = feed.filter(function (r) { return r.bucket === 1; }).length;
        $('#ProfileGain').text(profile.missingFieldCount === 0
            ? l(profile.type ? 'Grants:Feed:Profile:FullNgo' : 'Grants:Feed:Profile:Full')
            : feedLoaded ? l('Grants:Feed:Profile:Gain', conditional) : '');
    }

    function paintProfile(p) {
        profile = p;
        $('#ProfileCompleteText').text(l('Grants:Feed:Profile:Complete', p.completionPercent));
        $('#ProfileToggleText').text(l(p.missingFieldCount === 0 ? 'Grants:Feed:Profile:Edit' : 'Grants:Feed:Profile:Cta'));
        $('#ProfileMissingChip')
            .toggleClass('d-none', p.missingFieldCount === 0)
            .text(l('Grants:Feed:Profile:Missing', p.missingFieldCount));
        paintGain();

        $('#ProfileSuggestedNote').toggleClass('d-none', !p.isSuggested);

        var type = p.type || 0;
        $('#ProfileOrgType').val(String(type));
        applyOrgType(type);

        $('#ProfileSize').val(p.size == null ? '' : String(p.size));
        $('#ProfileFoundedOn').val(p.foundedOn ? p.foundedOn.substring(0, 10) : '');
        $('#ProfileStaff').val(p.staffCount == null ? '' : p.staffCount);
        $('#ProfileRdStaff').val(p.rdStaffCount == null ? '' : p.rdStaffCount);
        apya.moneyInput.setValue($('#ProfileRevenue')[0], p.annualRevenue);
        $('#ProfileTrl').val(p.trl == null ? '' : p.trl);
        $('#ProfileConsortium').val(p.hasConsortiumPartner == null ? '' : String(p.hasConsortiumPartner));

        $('#ProfileRegistryNo').val(p.registryNumber || '');
        $('#ProfileTaxNo').val(p.taxNumber || '');
        $('#ProfileTaxOffice').val(p.taxOffice || '');
        // Bantlarda 0 geçerli bir değerdir (proje deneyimi "yok"), bu yüzden == null.
        $('#ProfileStaffBand').val(p.professionalStaffBand == null ? '' : String(p.professionalStaffBand));
        $('#ProfileExperience').val(p.projectExperience == null ? '' : String(p.projectExperience));

        [0, 1, 2, 3].forEach(function (kind) {
            setTags(kind, (p.tags || []).filter(function (t) { return t.kind === kind; })
                .map(function (t) { return t.value; }));
        });
        setThematic((p.tags || []).filter(function (t) { return t.kind === 4; })
            .map(function (t) { return t.value; }));
    }

    $('#ProfileToggleBtn').on('click', function () {
        $('#ProfileEditor').toggleClass('d-none');
    });

    // H-16 · Başvuru sihirbazının "Firma profilini düzenle" bağlantısı #profil ile gelir: düzenleyici
    // kapalı açılıp kullanıcı onu aramak zorunda kalmasın.
    if (location.hash === '#profil') {
        $('#ProfileEditor').removeClass('d-none')[0].scrollIntoView({ block: 'start' });
    }

    $('#SaveProfileBtn').on('click', function () {
        var $btn = $(this).prop('disabled', true);
        var consortium = $('#ProfileConsortium').val();
        var tags = [];
        [0, 1, 2, 3].forEach(function (kind) {
            getTags(kind).forEach(function (v) { tags.push({ kind: kind, value: v }); });
        });
        getThematic().forEach(function (v) { tags.push({ kind: 4, value: v }); });

        // İki grubun alanları da gönderilir; sunucu türe göre karşı grubu temizler.
        profileSvc.updateMyProfile({
            type: Number($('#ProfileOrgType').val()),
            size: num('#ProfileSize'),
            foundedOn: $('#ProfileFoundedOn').val() || null,
            staffCount: num('#ProfileStaff'),
            rdStaffCount: num('#ProfileRdStaff'),
            annualRevenue: num('#ProfileRevenue'),
            trl: num('#ProfileTrl'),
            hasConsortiumPartner: consortium === '' ? null : consortium === 'true',
            registryNumber: $('#ProfileRegistryNo').val() || null,
            taxNumber: $('#ProfileTaxNo').val() || null,
            taxOffice: $('#ProfileTaxOffice').val() || null,
            professionalStaffBand: num('#ProfileStaffBand'),
            projectExperience: num('#ProfileExperience'),
            tags: tags
        }).then(function () {
            abp.notify.success(l('Grants:Sources:Saved'));
            // Profil değişince eşleşme de değişir — akışı yeniden kur.
            return load();
        }).always(function () { $btn.prop('disabled', false); });
    });

    // ---------- Sekmeler ----------
    // Tablo görünümünün (/Grants/Catalog) "Kart görünümü" bağlantısı #all ile döner.
    if (location.hash === '#all') {
        activeTab = 'all';
        $('.apya-tenant-tab').removeClass('is-active').filter('[data-tab="all"]').addClass('is-active');
    }

    $('.apya-tenant-tab[data-tab]').on('click', function () {
        activeTab = $(this).data('tab');
        $('.apya-tenant-tab').removeClass('is-active');
        $(this).addClass('is-active');
        // Dar ekranda şerit yatay kayar; seçilen sekme görünür alana ortalanır.
        var strip = this.parentElement, r = this.getBoundingClientRect(), sr = strip.getBoundingClientRect();
        strip.scrollLeft += r.left - sr.left - (sr.width - r.width) / 2;
        paintFeed();
    });

    // ---------- Gelişmiş filtre ----------
    // Açık çağrıların hepsi akışta geldiği için süzme burada yapılır; üç sekmeye de uygulanır.
    function norm(s) { return (s || '').toLocaleLowerCase('tr-TR'); }
    function numVal(sel) { var v = $(sel).val(); return v === '' || v == null ? null : parseFloat(v); }

    function readFilters() {
        var f = {
            words: norm(($('#FilterText').val() || '').trim()).split(/\s+/).filter(Boolean),
            issuers: $('#FilterIssuer').val() || [],
            sectors: ($('#FilterSector').val() || []).map(norm),
            regions: ($('#FilterRegion').val() || []).map(norm),
            deadline: $('#FilterDeadline').val(),
            from: $('#FilterDeadlineFrom').val(),
            to: $('#FilterDeadlineTo').val(),
            currency: $('#FilterCurrency').val(),
            amountMin: numVal('#FilterAmountMin'),
            amountMax: numVal('#FilterAmountMax'),
            rate: numVal('#FilterRate'),
            repayment: $('#FilterRepayment').val(),
            consortium: $('#FilterConsortium').val(),
            female: $('#FilterFemale').prop('checked'),
            young: $('#FilterYoung').prop('checked')
        };
        // Döviz tutarı TL ile kıyaslanmaz (kur çevrimi yok): para birimi seçilmeden girilen tutar TL'dir.
        f.hasAmount = f.amountMin != null || f.amountMax != null;
        f.amountCurrency = f.currency || (f.hasAmount ? 'TRY' : '');
        return f;
    }

    function hasAny(values, wanted) {
        return (values || []).some(function (v) { return wanted.indexOf(norm(v)) >= 0; });
    }

    function matchesFilters(r, f) {
        if (f.words.length) {
            var hay = norm([r.grantName, r.issuer, r.period].concat(r.sectors || [], r.regions || [], r.keywords || []).join(' '));
            if (f.words.some(function (w) { return hay.indexOf(w) < 0; })) { return false; }
        }
        if (f.issuers.length && f.issuers.indexOf(r.issuer) < 0) { return false; }
        if (f.sectors.length && !hasAny(r.sectors, f.sectors)) { return false; }
        // Bölge etiketi olmayan program ülke geneline açıktır: her bölge seçiminde listelenir.
        if (f.regions.length && (r.regions || []).length && !hasAny(r.regions, f.regions)) { return false; }
        if (f.deadline === 'custom') {
            var d = r.deadline ? String(r.deadline).substring(0, 10) : null;
            if ((f.from || f.to) && !d) { return false; }
            if (f.from && d < f.from) { return false; }
            if (f.to && d > f.to) { return false; }
        } else if (f.deadline) {
            if (r.daysRemaining == null || r.daysRemaining > parseInt(f.deadline, 10)) { return false; }
        }
        if (f.amountCurrency && (r.currency || 'TRY') !== f.amountCurrency) { return false; }
        if (f.hasAmount) {
            // Tutarı belirtilmemiş program tutar süzgecinden geçmez; aralık programın [asgari, tavan] aralığıyla kesişmeli.
            if (!(r.maxAmount > 0)) { return false; }
            if (f.amountMin != null && r.maxAmount < f.amountMin) { return false; }
            if (f.amountMax != null && (r.minAmount || 0) > f.amountMax) { return false; }
        }
        if (f.rate != null && !(r.supportRatePercent != null && r.supportRatePercent >= f.rate)) { return false; }
        if (f.repayment !== '' && r.repaymentType !== parseInt(f.repayment, 10)) { return false; }
        if (f.consortium === 'yes' && !r.requiresConsortium) { return false; }
        if (f.consortium === 'no' && r.requiresConsortium) { return false; }
        if (f.female && !r.prefersFemaleEntrepreneur) { return false; }
        if (f.young && !r.prefersYoungEntrepreneur) { return false; }
        return true;
    }

    function applyFilters(rows) {
        var f = readFilters();
        return rows.filter(function (r) { return matchesFilters(r, f); });
    }

    // Etkin filtreler chip olarak: anahtar, temizlenecek denetimi söyler.
    function activeFilterChips() {
        var f = readFilters(), chips = [];
        function selText(sel) { return $(sel).find('option:selected').text(); }
        function add(key, label, value) { chips.push({ key: key, text: l(label) + ': ' + value }); }
        if (f.words.length) { add('text', 'Grants:Feed:Filter:Text', ($('#FilterText').val() || '').trim()); }
        if (f.issuers.length) { add('issuer', 'Grants:Feed:Filter:Issuer', f.issuers.join(', ')); }
        if (f.sectors.length) { add('sector', 'Grants:Feed:Filter:Sector', ($('#FilterSector').val() || []).join(', ')); }
        if (f.regions.length) { add('region', 'Grants:Feed:Filter:Region', ($('#FilterRegion').val() || []).join(', ')); }
        if (f.deadline === 'custom' && (f.from || f.to)) {
            add('deadline', 'Grants:Feed:Filter:Deadline', (f.from ? fmtDate(f.from) : '…') + ' – ' + (f.to ? fmtDate(f.to) : '…'));
        } else if (f.deadline && f.deadline !== 'custom') {
            add('deadline', 'Grants:Feed:Filter:Deadline', selText('#FilterDeadline'));
        }
        if (f.currency) { add('currency', 'Grants:Feed:Filter:Currency', selText('#FilterCurrency')); }
        if (f.hasAmount) {
            add('amount', 'Grants:Feed:Filter:Amount',
                (f.amountMin != null ? money(f.amountMin, f.amountCurrency) : '…') + ' – ' +
                (f.amountMax != null ? money(f.amountMax, f.amountCurrency) : '…'));
        }
        if (f.rate != null) { add('rate', 'Grants:Feed:Filter:Rate', '≥ ' + f.rate); }
        if (f.repayment !== '') { add('repayment', 'Grants:Feed:Filter:Repayment', selText('#FilterRepayment')); }
        if (f.consortium) { add('consortium', 'Grants:Feed:Filter:Consortium', selText('#FilterConsortium')); }
        if (f.female) { chips.push({ key: 'female', text: l('Grants:Feed:Filter:Female') }); }
        if (f.young) { chips.push({ key: 'young', text: l('Grants:Feed:Filter:Young') }); }
        return chips;
    }

    function clearFilter(key) {
        switch (key) {
            case 'text': $('#FilterText').val(''); break;
            case 'issuer': $('#FilterIssuer').val(null).trigger('change.select2'); break;
            case 'sector': $('#FilterSector').val(null).trigger('change.select2'); break;
            case 'region': $('#FilterRegion').val(null).trigger('change.select2'); break;
            case 'deadline':
                $('#FilterDeadline').val('');
                $('#FilterDeadlineFrom, #FilterDeadlineTo').val('');
                $('#FilterDeadlineRange').addClass('d-none');
                break;
            case 'currency': $('#FilterCurrency').val(''); break;
            case 'amount': $('#FilterAmountMin, #FilterAmountMax').val(''); break;
            case 'rate': $('#FilterRate').val(''); break;
            case 'repayment': $('#FilterRepayment').val(''); break;
            case 'consortium': $('#FilterConsortium').val(''); break;
            case 'female': $('#FilterFemale').prop('checked', false); break;
            case 'young': $('#FilterYoung').prop('checked', false); break;
        }
    }

    // Seçenekler akıştaki değerlerden; büyük/küçük harf farkı tek seçenek sayılır, seçim korunur.
    function fillOptions(sel, values) {
        var $s = $(sel), keep = $s.val() || [], seen = {}, list = [];
        values.concat(keep).forEach(function (v) {
            var k = norm(v);
            if (v && !seen[k]) { seen[k] = true; list.push(v); }
        });
        list.sort(function (a, b) { return a.localeCompare(b, 'tr'); });
        $s.empty().append(list.map(function (v) { return new Option(v, v, false, keep.indexOf(v) >= 0); }));
        $s.trigger('change.select2');
    }

    function fillFilterOptions() {
        function collect(pick) { return feed.reduce(function (acc, r) { return acc.concat(pick(r) || []); }, []); }
        fillOptions('#FilterIssuer', collect(function (r) { return [r.issuer]; }));
        fillOptions('#FilterSector', collect(function (r) { return r.sectors; }));
        fillOptions('#FilterRegion', collect(function (r) { return r.regions; }));
    }

    function paintFilterChips(shown, total) {
        var chips = activeFilterChips();
        $('#FilterActiveCount').toggleClass('d-none', chips.length === 0).text(chips.length);
        $('#FeedFilterChips').toggleClass('d-none', chips.length === 0).html(chips.length === 0 ? '' :
            chips.map(function (c) {
                return '<button type="button" class="apya-filter-chip is-active" data-clear="' + c.key + '" title="' + esc(c.text) +
                    '" aria-label="' + esc(l('Grants:Feed:Filter:Remove') + ': ' + c.text) + '"><span class="apya-feed-filter-chip-text">' + esc(c.text) +
                    '</span><span class="apya-filter-chip-x" aria-hidden="true"><i class="fa fa-xmark"></i></span></button>';
            }).join('') +
            '<span class="apya-feed-filter-result">' + esc(l('Grants:Feed:Filter:Result', shown, total)) + '</span>' +
            '<button type="button" class="apya-console-filter-clear" data-clear="all">' + esc(l('Grants:Feed:Filter:Clear')) + '</button>');
    }

    $('#FilterIssuer, #FilterSector, #FilterRegion').select2({
        width: '100%',
        placeholder: l('Grants:Feed:Filter:Any'),
        language: { noResults: function () { return l('Grants:Feed:Filter:NoMatch'); } }
    });

    $('#FilterToggleBtn').on('click', function () {
        var open = $('#FeedFilters').toggleClass('d-none').hasClass('d-none') === false;
        $(this).attr('aria-expanded', open ? 'true' : 'false');
        if (open) {
            // select2 gizli panelde kurulunca "Tümü" yazısının genişliği 0 kalır; görünürken yeniden çizdir.
            $('#FilterIssuer, #FilterSector, #FilterRegion').trigger('change.select2');
            $('#FilterText').trigger('focus');
        }
    });

    $('#FilterDeadline').on('change', function () {
        $('#FilterDeadlineRange').toggleClass('d-none', $(this).val() !== 'custom');
    });

    // Yazarken her tuşta yeniden çizmesin.
    var filterTimer = null;
    $('#FeedFilters').on('input change', 'input, select', function () {
        clearTimeout(filterTimer);
        filterTimer = setTimeout(repaintFiltered, 150);
    });

    // Akış gelmeden çizilirse iskelet düşer ve boş durum görünür: yalnız yüklü akış yeniden çizilir.
    function repaintFiltered() { if (feedLoaded) { paintFeed(); } }

    function clearAllFilters() {
        ['text', 'issuer', 'sector', 'region', 'deadline', 'currency', 'amount', 'rate', 'repayment', 'consortium', 'female', 'young']
            .forEach(clearFilter);
        repaintFiltered();
    }

    $('#FilterClear').on('click', clearAllFilters);
    $('#FeedFilterChips').on('click', '[data-clear]', function () {
        var key = $(this).data('clear');
        if (key === 'all') { clearAllFilters(); return; }
        clearFilter(key);
        repaintFiltered();
    });

    // ---------- Kart akışı ----------
    function ruleText(rule) { return l('Grants:Rule:' + ruleKeys[rule]); }

    // GrantInterestStatus enum değerleri sunucudakiyle birebir.
    var interestKeys = apyaGrantStatus.interest.keys;
    var interestTone = apyaGrantStatus.interest.tones;
    var bucketKeys = apyaGrantStatus.bucket.keys;
    var bucketTone = apyaGrantStatus.bucket.tones;

    var bookmarkNoteModal = new bootstrap.Modal(document.getElementById('BookmarkNoteModal'));
    var bookmarkNoteCallId = null;

    /// Kartın tek eylemi (tur 14): ilgi kartta DEĞİL detayda bildirilir, kart "İncele" der;
    /// şartları karşılamayan kartta "Neden uymuyor?". Süren talepte düğme yerine durum rozeti.
    function cardCta(r) {
        var st = r.interestStatus;
        if (r.alreadyApplied || st === 2) {
            return '<span class="apya-chip apya-chip-positive">' + esc(l('Grants:Interest:Status:BasvuruAcildi')) + '</span>';
        }
        if (st === 0 || st === 1) {
            return '<span class="apya-chip apya-chip-' + interestTone[st] + '">' + esc(l('Grants:Interest:Status:' + interestKeys[st])) + '</span>';
        }
        var unfit = r.bucket === 2;
        return '<a class="btn btn-sm ' + (unfit ? 'btn-outline-secondary' : 'btn-primary') + '" href="/Grants/Detail?id=' + r.grantCallId + '">' +
            esc(l(unfit ? 'Grants:Feed:Card:WhyNot' : 'Grants:Feed:Card:Review')) + '</a>';
    }

    /// 10c/12b · "Neden uygun" tek cümle: sağlanan şartların adları; koşulluda eksik veri;
    /// uymayanda eleyen şartın gerekçesi. Ek gerektiren kalıp yok.
    function whySentence(r) {
        if (r.bucket === 2 && r.failedRules && r.failedRules.length) {
            return reasonSentence(r, r.failedRules[0]);
        }
        // Kurumu yalnız bir parametre şartı eliyorsa (ör. eş finansman ayıramıyor) gerekçe odur.
        if (r.bucket === 2 && r.failedParameter) {
            return l('Grants:ParamRule:Failed', r.failedParameter);
        }
        var passed = (r.passedRules || []).slice(0, 3).map(ruleText);
        if (passed.length === 0) {
            // Ölçülecek şart hiç yoksa (program koymamış ya da kurum türüne uygulanmıyor) profil suçlanmaz.
            return l((r.unknownRules || []).length ? 'Grants:Feed:Card:WhyNone' : 'Grants:Feed:Card:WhyNoRules');
        }
        return l(r.bucket === 0 ? 'Grants:Feed:Card:WhyAll' : 'Grants:Feed:Card:WhySome', passed.join(', '));
    }

    function gapSentence(r) {
        if (r.bucket === 1 && r.unknownRules && r.unknownRules.length) {
            return l('Grants:RuleMissing', ruleText(r.unknownRules[0]));
        }
        if (r.bucket === 0 && r.unknownRules && r.unknownRules.length) {
            return l('Grants:Feed:Card:GapOptional', ruleText(r.unknownRules[0]));
        }
        if (r.bucket === 1 && r.unknownParameter) {
            return l('Grants:ParamRule:Missing', r.unknownParameter);
        }
        return '';
    }

    function difficultyWord(d) {
        return l(d >= 4 ? 'Grants:Feed:Card:Hard' : d >= 3 ? 'Grants:Feed:Card:Medium' : 'Grants:Feed:Card:Easy');
    }

    function daysChip(r) {
        if (r.daysRemaining == null) { return ''; }
        var d = r.daysRemaining;
        if (d < 0) { return '<span class="apya-feed-days is-closed">' + esc(l('Grants:Feed:Card:Closed')) + '</span>'; }
        return '<span class="apya-feed-days' + (d <= 20 ? ' is-urgent' : '') + '"><i class="fa fa-clock"></i>' +
            esc(l('Grants:Feed:Card:DaysLeft', d)) + '</span>';
    }

    /// 13b · Takip satırı: ne zaman, kim işaretledi, firmanın notu.
    function bookmarkLine(r) {
        if (!r.isBookmarked) { return ''; }
        var parts = [];
        if (r.bookmarkedAt) { parts.push(l('Grants:Feed:Bookmark:Since', fmtDate(r.bookmarkedAt))); }
        if (r.bookmarkedByName) { parts.push(l('Grants:Feed:Bookmark:MarkedBy', r.bookmarkedByName)); }
        var note = r.bookmarkNote ? esc(r.bookmarkNote) : '<span class="apya-feed-bookmark-empty">' + esc(l('Grants:Feed:Bookmark:NoNote')) + '</span>';
        return '<div class="apya-feed-bookmark"><i class="fa fa-bookmark"></i><span class="apya-feed-bookmark-text">' +
            '<span class="apya-feed-bookmark-meta">' + esc(parts.join(' · ')) + '</span>' + note + '</span>' +
            (canWrite ? '<button type="button" class="apya-feed-bookmark-edit" data-note="' + r.grantCallId + '" title="' + esc(l('Grants:Feed:Bookmark:EditNote')) + '"><i class="fa fa-pen"></i></button>' : '') + '</div>';
    }

    /// Kartın alt satırı: "İlgilenmiyorum" ya da kapatılmış çağrıda gerekçe + "Geri al".
    /// Başvurusu ya da süren ilgi talebi olan çağrıda kapatma sunulmaz.
    function dismissLine(r) {
        if (r.isDismissed) {
            return '<p class="apya-feed-gap"><i class="fa fa-ban" aria-hidden="true"></i><span>' +
                esc(l('Grants:Dismiss:State', l('Grants:Dismiss:Reason:' + r.dismissReason))) + '</span>' +
                (canWrite ? ' <button type="button" class="btn btn-link btn-sm p-0 ms-2" data-restore="' + r.grantCallId + '">' +
                    esc(l('Grants:Dismiss:Restore')) + '</button>' : '') + '</p>';
        }
        var st = r.interestStatus;
        if (!canWrite || r.alreadyApplied || st === 0 || st === 1 || st === 2) { return ''; }
        return '<button type="button" class="btn btn-link btn-sm p-0 text-muted text-decoration-none align-self-start" data-dismiss-call="' + r.grantCallId + '">' +
            '<i class="fa fa-xmark me-1" aria-hidden="true"></i>' + esc(l('Grants:Today:Opportunity:Dismiss')) + '</button>';
    }

    // GrantPreferenceExclusion bayrakları (1 konu, 2 destek türü) → "alan dışı dediniz" metninin anahtarı.
    function exclusionKey(flags) { return flags === 3 ? 'Both' : flags === 2 ? 'SupportType' : flags === 1 ? 'Topic' : null; }

    /// Afişin sol üstü: danışman önerisi ve kurumun başvurmak istediği program (Kurumsal Veriler).
    function posterBadges(r) {
        var badges = (r.isHostRecommended ? '<span class="apya-feed-badge"><i class="fa fa-star"></i>' + esc(l('Grants:Feed:Card:HostRecommended')) + '</span>' : '') +
            (r.isDesiredProgram ? '<span class="apya-feed-badge"><i class="fa fa-bullseye"></i>' + esc(l('Grants:Feed:Card:Desired')) + '</span>' : '');
        return '<span class="d-flex flex-wrap gap-1">' + badges + '</span>';
    }

    function feedCard(r) {
        var unfit = r.bucket === 2;
        var gap = gapSentence(r);
        var excluded = exclusionKey(r.preferenceExclusion);
        return '<article class="apya-feed-card' + (unfit ? ' is-unfit' : '') + '" data-call="' + r.grantCallId + '">' +
            '<a class="apya-feed-poster" style="' + apyaGrantPoster.style(r.issuer, r.posterFileName) + '" href="/Grants/Detail?id=' + r.grantCallId + '" aria-label="' + esc(r.grantName) + '">' +
            '<span class="apya-feed-poster-top">' + posterBadges(r) + daysChip(r) + '</span>' +
            '<span class="apya-feed-poster-bottom">' +
            '<span class="apya-feed-poster-issuer">' + esc(r.issuer) + ' · ' + esc(r.period) + '</span>' +
            '<span class="apya-feed-poster-name">' + esc(r.grantName) + '</span></span></a>' +
            // Takibe alma yazma izni ister (firmanın ortak kaydı); salt görüntüleyene düğme yok.
            (canWrite
                ? '<button type="button" class="apya-feed-mark' + (r.isBookmarked ? ' is-on' : '') + '" data-mark="' + r.grantCallId + '" ' +
                  'title="' + esc(l(r.isBookmarked ? 'Grants:Catalog:Unbookmark' : 'Grants:Catalog:Bookmark')) + '" aria-pressed="' + (r.isBookmarked ? 'true' : 'false') + '">' +
                  '<i class="fa' + (r.isBookmarked ? '' : '-regular') + ' fa-bookmark"></i></button>'
                : '') +
            '<div class="apya-feed-body">' +
            '<div class="apya-feed-amount-row"><span class="apya-feed-amount-value">' + esc(ceiling(r.maxAmount, r.currency)) + '</span>' +
            (r.supportRatePercent != null ? '<span class="apya-feed-rate">' + esc(l('Grants:Feed:Card:Rate', r.supportRatePercent)) + '</span>' : '') + '</div>' +
            // Uyum yüzdesi + gerekçe penceresi (MatchWhy.js; ayrıntı sayfasıyla aynı metin).
            '<div class="apya-feed-match"><span class="apya-feed-score">' + esc(l('Grants:Feed:Card:Fit', r.score)) + '</span>' +
            '<button type="button" class="btn btn-link btn-sm p-0" data-why="' + r.grantCallId + '">' +
            '<i class="fa fa-circle-info me-1" aria-hidden="true"></i>' + esc(l('Grants:Why:Button')) + '</button></div>' +
            '<p class="apya-feed-why">' + esc(whySentence(r)) + '</p>' +
            // H-07 · Danışmanın öneriyle gönderdiği not firmaya ulaşır.
            (r.hostRecommendationNote ? '<p class="apya-feed-host-note"><i class="fa fa-comment-dots" aria-hidden="true"></i><span><strong>' +
                esc(l('Grants:Feed:Card:HostNote')) + '</strong> ' + esc(r.hostRecommendationNote) + '</span></p>' : '') +
            (gap ? '<p class="apya-feed-gap"><i class="fa fa-circle-exclamation"></i>' + esc(gap) + '</p>' : '') +
            // Kurumun istemediğim dediği konu/destek türü: kart gizlenmez, nedeni söylenir.
            (excluded ? '<p class="apya-feed-gap"><i class="fa fa-filter-circle-xmark" aria-hidden="true"></i><span>' + esc(l('Grants:Feed:Card:Excluded:' + excluded)) + '</span></p>' : '') +
            (activeTab === 'bookmarked' ? bookmarkLine(r) : '') +
            '<div class="apya-feed-foot">' +
            '<span class="apya-feed-fit is-' + bucketTone[r.bucket] + '"><span class="apya-feed-fit-dot"></span>' + esc(l('Grants:Bucket:' + bucketKeys[r.bucket])) +
            '<span class="apya-feed-fit-sep">·</span>' + esc(difficultyWord(r.difficulty)) + '</span>' +
            cardCta(r) + '</div>' + dismissLine(r) + '</div></article>';
    }

    /// Eleyen şartın tek satırlık gerekçesi — değerler sunucudan, cümle burada kurulur.
    function reasonSentence(r, rule) {
        var firmValue = r.reasonRule === rule ? (r.reasonFirmValue || '—') : '—';
        var grantValue = r.reasonRule === rule ? (r.reasonGrantValue || '—') : '—';
        return l('Grants:RuleReason:' + ruleKeys[rule], firmValue, grantValue);
    }

    // Sıra: uygunluk kovası, kovada önce kurumun başvurmak istediği program, sonra uyum skoru — sunucunun
    // sırasıyla aynı. İstenen program daha iyi kovadakinin önüne geçmez; uygun olmayanlar soluk ama listede (12a).
    function sorted(items) {
        return items.slice().sort(function (a, b) {
            return a.bucket - b.bucket
                || (b.isDesiredProgram ? 1 : 0) - (a.isDesiredProgram ? 1 : 0)
                || b.score - a.score
                || (a.daysRemaining == null ? 1e9 : a.daysRemaining) - (b.daysRemaining == null ? 1e9 : b.daysRemaining);
        });
    }

    function isActiveRecommendation(r) { return r.isRecommended && !r.isDismissed; }

    function paintFeed() {
        // Akış yüklenemediyse sekme değişimi hata kutusunu "uygun çağrı yok" boş durumuyla ezmesin.
        if (feedFailed) { return; }
        // Sekmeler ve sayaçları gelişmiş filtreden geçmiş akışı sayar; başlık cümlesi süzülmez.
        var filtered = applyFilters(feed);
        var dismissedAll = feed.filter(function (r) { return r.isDismissed; });
        // Son kapatma geri alındıysa boş sekmede kalınmaz.
        if (activeTab === 'dismissed' && dismissedAll.length === 0) {
            activeTab = 'eligible';
            $('.apya-tenant-tab').removeClass('is-active').filter('[data-tab="eligible"]').addClass('is-active');
        }
        var eligible = sorted(filtered.filter(isActiveRecommendation));
        var bookmarked = filtered.filter(function (r) { return r.isBookmarked; });
        var dismissed = filtered.filter(function (r) { return r.isDismissed; });
        var items = activeTab === 'bookmarked' ? sorted(bookmarked)
            : activeTab === 'dismissed' ? sorted(dismissed)
            : activeTab === 'all' ? sorted(filtered)
            : eligible;
        var base = activeTab === 'bookmarked' ? feed.filter(function (r) { return r.isBookmarked; })
            : activeTab === 'dismissed' ? dismissedAll
            : activeTab === 'all' ? feed
            : feed.filter(isActiveRecommendation);
        // Filtre sonucu boşaldıysa "uygun çağrı yok" değil "filtreye uyan yok" denir.
        var filteredOut = items.length === 0 && base.length > 0;
        paintedItems = items;

        $('#TabCountEligible').text(eligible.length);
        $('#TabCountAll').text(filtered.length);
        $('#TabCountBookmarked').text(bookmarked.length);
        $('#TabCountDismissed').text(dismissed.length);
        $('#TabDismissed').toggleClass('d-none', dismissedAll.length === 0);
        paintFilterChips(items.length, base.length);

        $('#FeedGrid').attr('data-cols', activeTab === 'eligible' ? '2' : '3');
        // İskelet `:empty` kuralıyla çiziliyor; boş sonuçta sonsuza dek parlardı — sınıf her boyamada düşer.
        $('#FeedGrid').removeClass('apya-skel-cards').html(items.map(feedCard).join(''));
        // Hiç açık çağrı yoksa "Tüm açık hibeler" sekmesi de boş kartı gösterir, boş ızgara değil.
        $('#FeedEmpty').toggleClass('d-none', items.length > 0 || activeTab === 'bookmarked' || filteredOut);
        $('#BookmarkEmpty').toggleClass('d-none', items.length > 0 || activeTab !== 'bookmarked' || filteredOut);
        $('#FilterEmpty').toggleClass('d-none', !filteredOut);
        $('#BookmarkHint').toggleClass('d-none', activeTab !== 'bookmarked' || items.length === 0);
        $('#FeedSortLabel').text(l('Grants:Feed:SortByFit'));

        // 12a · Kova sayıları tek satır.
        var buckets = [0, 1, 2].map(function (b) { return filtered.filter(function (r) { return r.bucket === b; }).length; });
        $('#FeedBuckets').toggleClass('d-none', activeTab !== 'all' || filtered.length === 0).html(
            '<span class="apya-feed-bucket is-positive">' + esc(l('Grants:Feed:Bucket:Eligible', buckets[0])) + '</span>' +
            '<span class="apya-feed-bucket is-warning">' + esc(l('Grants:Feed:Bucket:Conditional', buckets[1])) + '</span>' +
            '<span class="apya-feed-bucket is-neutral">' + esc(l('Grants:Feed:Bucket:Ineligible', buckets[2])) + '</span>');

        // 13a · Eşiğin altındakiler gizlenmez; altta tek cümleyle çağrılır.
        var below = filtered.filter(function (r) { return !r.isDismissed; }).length - eligible.length;
        $('#FeedMore').toggleClass('d-none', activeTab !== 'eligible' || below === 0);
        $('#FeedMoreText').text(l('Grants:Feed:More:Text', below));
    }

    $('#FeedMoreBtn').on('click', function () { $('.apya-tenant-tab[data-tab="all"]').trigger('click'); });

    $('#FeedGrid').on('click', '[data-why]', function () {
        var id = $(this).data('why');
        var row = feed.filter(function (r) { return r.grantCallId === id; })[0];
        if (row) { apya.grantWhy.show(apya.grantWhy.fromFeed(row), row.grantName); }
    });

    // Yer imi: kartın köşesindeki düğme; ikinci basış takipten çıkarır.
    $('#FeedGrid').on('click', '[data-mark]', function () {
        var id = $(this).data('mark');
        var $btn = $(this).prop('disabled', true);
        recoSvc.toggleBookmark(id).then(function (on) {
            var row = feed.filter(function (r) { return r.grantCallId === id; })[0];
            if (row) { row.isBookmarked = on; if (!on) { row.bookmarkNote = null; row.bookmarkedAt = null; row.bookmarkedByName = null; } else { row.bookmarkedAt = new Date().toISOString(); } }
            paintHeading();
            paintFeed();
        }).always(function () { $btn.prop('disabled', false); });
    });

    // "İlgilenmiyorum" / "Geri al": sonuç akışın yeniden okunmasıyla çizilir (öneri durumu sunucuda değişir).
    $('#FeedGrid').on('click', '[data-dismiss-call]', function () {
        var id = $(this).data('dismiss-call');
        apya.grantDismiss.ask().then(function (answer) {
            if (!answer) { return; }
            recoSvc.dismissRecommendation({ grantCallId: id, reason: answer.reason, note: answer.note }).then(function () {
                abp.notify.success(l('Grants:Today:Opportunity:Dismissed'));
                loadFeed();
            });
        });
    });

    $('#FeedGrid').on('click', '[data-restore]', function () {
        var $btn = $(this).prop('disabled', true);
        recoSvc.restoreRecommendation($btn.data('restore')).then(function () {
            abp.notify.success(l('Grants:Dismiss:Restored'));
            loadFeed();
        }).always(function () { $btn.prop('disabled', false); });
    });

    // 13b · Takip notu.
    $('#FeedGrid').on('click', '[data-note]', function () {
        bookmarkNoteCallId = $(this).data('note');
        var row = feed.filter(function (r) { return r.grantCallId === bookmarkNoteCallId; })[0];
        $('#BookmarkNoteCall').text(row ? row.grantName : '');
        $('#BookmarkNoteText').val(row && row.bookmarkNote ? row.bookmarkNote : '');
        bookmarkNoteModal.show();
    });

    $('#BookmarkNoteForm').on('submit', function (e) {
        e.preventDefault();
        if (!bookmarkNoteCallId) { return; }
        // 🔴 $.trim YOK: libs'teki jQuery 4.0.0 (install-libs) kaldırdı; String.prototype.trim kullanılır.
        var note = ($('#BookmarkNoteText').val() || '').trim();
        var $submit = $(this).find('button[type=submit]').prop('disabled', true);
        recoSvc.setBookmarkNote({ grantCallId: bookmarkNoteCallId, note: note || null }).then(function () {
            var row = feed.filter(function (r) { return r.grantCallId === bookmarkNoteCallId; })[0];
            if (row) { row.bookmarkNote = note || null; }
            bookmarkNoteModal.hide();
            paintFeed();
        }).always(function () { $submit.prop('disabled', false); });
    });

    // 10c/13a · Başlık cümlesi: kaç uygun çağrı, en yakın son tarih hangi kartta.
    function paintHeading() {
        var eligible = sorted(feed.filter(isActiveRecommendation));
        $('#FeedHeading').removeClass('apya-skel-num').text(eligible.length
            ? l('Grants:Feed:Heading', eligible.length) : l('Grants:Feed:Heading:None'));
        var nearest = null, nearestIndex = -1;
        eligible.forEach(function (r, i) {
            if (r.daysRemaining != null && r.daysRemaining >= 0 && (nearest == null || r.daysRemaining < nearest.daysRemaining)) { nearest = r; nearestIndex = i; }
        });
        var lead = [];
        if (eligible.length) { lead.push(l('Grants:Feed:Lead:Sorted')); }
        if (nearest) {
            lead.push(nearest.daysRemaining === 0
                ? l('Grants:Feed:Lead:NearestToday', nearest.grantName, nearestIndex + 1)
                : l('Grants:Feed:Lead:Nearest', nearest.daysRemaining, nearest.grantName, nearestIndex + 1));
        }
        $('#FeedLead').text(lead.join(' ')).toggleClass('d-none', lead.length === 0);
    }

    // ---------- Başvurularım ----------
    // Yalnız açılışta ve Tekrar dene ile çağrılır (düğme basılınca pasifleşir): bilet gerekmez.
    // Yükleme hatası ABP penceresi değil satır içi kart (Faz 4 kararı 2).
    function loadApplications() {
        return Promise.resolve(appSvc.getMyApplications({ abpHandleError: false })).then(function (items) {
            var $l = $('#AppsList').empty();
            $('#AppsEmpty').toggleClass('d-none', items.length > 0);
            items.forEach(function (a) {
                var tone = stageTone[a.stage] || 'neutral';
                var detail = (a.tranches || []).map(function (t) {
                    return '<div>#' + t.sequenceNo + ' · ' + money(t.amount) + ' · ' +
                        trancheStatusLabels[t.status] + ' · ' + fmtDate(t.dueDate) + '</div>';
                }).concat((a.milestones || []).map(function (m) {
                    return '<div>' + esc(m.title) + ' · ' +
                        l(m.isCompleted ? 'Grants:Feed:Apps:MilestoneDone' : 'Grants:Feed:Apps:MilestonePending') +
                        ' · ' + fmtDate(m.dueDate) + '</div>';
                })).join('');
                $l.append(
                    '<div class="card"><div class="card-body py-2">' +
                    '<div class="d-flex align-items-center justify-content-between gap-2 flex-wrap">' +
                    // H-16 · Başvuru adı başvurunun kendisine götürür (kart eskiden tıklanamıyordu).
                    '<div><a class="fw-semibold" href="/Grants/Wizard?id=' + a.id + '">' + esc(a.grantName || '-') + '</a> ' +
                    '<span class="text-muted small">' + esc(a.period || '') + '</span></div>' +
                    '<div class="d-flex align-items-center gap-2">' +
                    (a.approvedAmount != null
                        ? '<span class="apya-numeric small fw-semibold">' + money(a.approvedAmount) + '</span>' : '') +
                    '<span class="apya-chip apya-chip-' + tone + '">' + (stageLabels[a.stage] || '') + '</span>' +
                    '<span class="text-muted small">' + fmtDate(a.appliedDate) + '</span></div>' +
                    '</div>' +
                    (detail ? '<div class="small text-muted mt-1">' + detail + '</div>' : '') +
                    '</div></div>');
            });
        }, function (err) {
            $('#AppsList').html(apya.loadState.errorHtml(l('Grants:Mine:LoadFailed'), 'js-grants-apps-retry', err));
            $('#AppsEmpty').addClass('d-none');
        });
    }

    $('#AppsList').on('click', '.js-grants-apps-retry', function () {
        $(this).prop('disabled', true);
        loadApplications();
    });

    // Akış kendi biletiyle yüklenir ve profil formuna DOKUNMAZ: akışın Tekrar dene'si açık
    // editördeki kaydedilmemiş girdiyi ezmez, yalnız "N çağrı ölçülebilir" cümlesini yeniler.
    // Hata dalı da çözülür ve cümleyi boşaltır (eski sayı kalmasın). Yükleme hatası ABP
    // penceresi değil kutu (Faz 4 kararı 2); nedeni kutunun açıklaması söyler.
    $('#FeedExportForm').on('submit', function () {
        var $form = $(this);
        $form.find('input[name="callIds"]').remove();
        paintedItems.forEach(function (r) {
            $('<input type="hidden" name="callIds">').val(r.grantCallId).appendTo($form);
        });
    });

    function loadFeed() {
        var isLatest = nextFeed();
        feedLoaded = false;
        return Promise.resolve(recoSvc.getOpenCalls({ abpHandleError: false })).then(function (items) {
            if (!isLatest()) { return; }
            feedFailed = false;
            feedLoaded = true;
            feed = items || [];
            fillFilterOptions();
            paintHeading();
            paintFeed();
            paintGain();
        }, function (err) {
            if (!isLatest()) { return; }
            feedFailed = true;
            $('#FeedHeading').removeClass('apya-skel-num');
            $('#FeedEmpty, #BookmarkEmpty, #BookmarkHint, #FeedMore, #FeedBuckets').addClass('d-none');
            $('#FeedGrid').removeClass('apya-skel-cards')
                .html(apya.loadState.errorHtml(l('Grants:Feed:LoadFailed'), 'js-grants-feed-retry', err));
            paintGain();
        });
    }

    // Kayıt ucu profili ve etiketleri TAM değiştirir: yüklenmemiş boş form kaydedilirse profil
    // ve tüm etiketler silinir. Form istek BAŞINDA kilitlenir, kilidi yalnız son isteğin başarılı
    // profil okuması açar; hata dalı kilitli tutup Tekrar dene basar. load() bileti profil adımını
    // korur: kayıt sonrası yeniden yükleme ile yarışan eski yanıt çizilmez.
    // Akış ve profil PARALEL okunur: kilit yavaş ya da düşen akışı beklemez. Akışa bağlı tek şey
    // "N çağrı ölçülebilir" cümlesi; hangisi sonra gelirse paintGain onu boyar. Dönen söz yalnız
    // profil okumasıdır, Kaydet de akışı beklemez.
    // ---------- Eksik veri asistanı ----------
    // Liste sunucudan faydaya göre sıralı gelir; yalnız en az bir çağrı kazandıran ilk üçü gösterilir.
    // Okuma düşerse panel sessizce gizli kalır: asistan yardımcıdır, akışı engellemez.
    function loadGaps() {
        Promise.resolve(firmDataSvc.getMyGaps({ abpHandleError: false })).then(function (gaps) {
            var top = (gaps || []).filter(function (g) { return g.unlockCount > 0; }).slice(0, 3);
            $('#DataGapRows').html(top.map(function (g) {
                return '<div class="d-flex flex-wrap align-items-start gap-2" data-gap="' + esc(g.code) + '">' +
                    '<div class="flex-grow-1" style="min-width:0">' +
                    '<div><span class="fw-medium">' + esc(g.name) + '</span>' +
                    (g.isStale ? ' <span class="apya-chip apya-chip-warning">' + esc(l('Grants:DataGap:Stale')) + '</span>' : '') +
                    ' <span class="apya-cat-sub">· ' + esc(l('Grants:DataGap:Unlock', g.unlockCount)) + '</span></div>' +
                    (g.description ? '<div class="small text-muted">' + esc(g.description) + '</div>' : '') +
                    '</div>' +
                    '<a class="btn btn-sm btn-outline-primary js-data-gap-link" href="' + esc(g.url) + '">' +
                    esc(l('Grants:DataGap:Complete')) + '</a>' +
                    '</div>';
            }).join(''));
            $('#DataGapPanel').toggleClass('d-none', top.length === 0);
        }, function () {
            $('#DataGapPanel').addClass('d-none');
        });
    }

    // Hibe profilindeki bilgi bu sayfada girilir: bağlantı sayfayı yenilemeden düzenleyiciyi açar.
    $('#DataGapRows').on('click', '.js-data-gap-link', function (e) {
        if ($(this).attr('href') !== '/Grants#profil') { return; }
        e.preventDefault();
        $('#ProfileEditor').removeClass('d-none')[0].scrollIntoView({ block: 'start' });
    });

    function load() {
        var isLatest = nextLoad();
        loadGaps();
        $('#ProfileForm').prop('disabled', true);
        // Yükleniyor kutusu yalnız profil henüz boyanmamışken: açık editörde her Kaydet'te formu itmesin.
        if (!profile) { $('#ProfileLoadState').html(apya.loadState.loadingHtml(l('Grants:Feed:Profile:Loading'))); }
        loadFeed();
        return Promise.resolve(profileSvc.getMyProfile({ abpHandleError: false })).then(function (p) {
            if (!isLatest()) { return; }
            paintProfile(p);
            $('#ProfileLoadState').empty();
            // Yazma izni yoksa profil okunur ama alanlar kapalı kalır.
            $('#ProfileForm').prop('disabled', !canWrite);
        }, function (err) {
            if (!isLatest()) { return; }
            profile = null;
            $('#ProfileLoadState').html(apya.loadState.errorHtml(l('Grants:Feed:Profile:LoadFailed'), 'js-grants-load-retry', err));
        });
    }

    $(document).on('click', '.js-grants-load-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    $('#FeedGrid').on('click', '.js-grants-feed-retry', function () {
        $(this).prop('disabled', true);
        loadFeed();
    });

    load();
    loadApplications();
});
