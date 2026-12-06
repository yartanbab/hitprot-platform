// Kurumsal Veriler'in başındaki hibe profili editörü (_GrantProfileEditor). Eskiden /Grants'ta
// "Profili Düzenle" ile açılan katlanır paneldi (Tenant.js); kurum bilgisi tek ekranda toplansın
// diye buraya taşındı. Sözleşmesi aynı: GrantFirmProfileEditorScript_Tests.
$(function () {
    if (!document.getElementById('hibe-profili')) { return; }

    var profileSvc = apya.platform.grants.firmProfile;
    var recoSvc = apya.platform.grants.grantRecommendation;
    var l = abp.localization.getResource('Platform');
    // Salt-okur kullanıcı (yalnız görme izni) yazma denetimlerini görmez; sunucu yazmayı zaten
    // reddeder. Firma: ManageApplications, danışman: Edit — ikisi taraf-özeldir, biri yeter.
    var canWrite = abp.auth.isGranted('Platform.Grants.ManageApplications') || abp.auth.isGranted('Platform.Grants.Edit');

    var feed = [];
    // Son akış okuması başarıyla geldi mi. Okuma sürerken ya da düştüyse false: "N çağrı" cümlesi
    // eldeki boş ya da eski diziyi sayıp "0 çağrı" veya yeni profille uyuşmayan sayı basmasın.
    var feedLoaded = false;
    var nextLoad = apya.latest();
    var nextFeed = apya.latest();
    // Son başarılı profil okuması; null = form henüz boyanmadı ya da okuma düştü.
    var profile = null;

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }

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

    // Olaylar bölüme bağlanır: sayfanın Kurumsal Veriler alanlarına karışmaz.
    var $editor = $('#hibe-profili');
    $editor.on('keydown', '.apya-tag-entry', function (e) {
        if (e.key === 'Enter' || e.key === ',') {
            e.preventDefault();
            addTag($(this).closest('.apya-tag-input'), $(this).val());
            $(this).val('');
        }
    });
    $editor.on('blur', '.apya-tag-entry', function () {
        addTag($(this).closest('.apya-tag-input'), $(this).val());
        $(this).val('');
    });
    $editor.on('click', '.apya-tag-remove', function () {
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
        $editor.find('[data-org-group="company"]').toggleClass('d-none', isNgo);
        $editor.find('[data-org-group="ngo"]').toggleClass('d-none', !isNgo);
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

    // Formdaki profil; kayıt isteği ve kaydedilmemiş değişiklik koruması aynı nesneyi kullanır.
    function collectProfile() {
        var consortium = $('#ProfileConsortium').val();
        var tags = [];
        [0, 1, 2, 3].forEach(function (kind) {
            getTags(kind).forEach(function (v) { tags.push({ kind: kind, value: v }); });
        });
        getThematic().forEach(function (v) { tags.push({ kind: 4, value: v }); });

        // İki grubun alanları da gönderilir; sunucu türe göre karşı grubu temizler.
        return {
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
        };
    }

    // Profil kendi API'siyle kaydolur (alanlarının adı yok, sayfanın POST'una karışmaz); kendi korumasındadır
    // ki form gönderilirken ya da sayfadan ayrılırken değişikliği sessizce kaybolmasın. Etiketler ve tematik
    // alan düğme olduğundan alan taraması onları görmez; anlık görüntü gönderilecek profildir.
    var guard = apya.dirtyGuard.watch($editor[0], {
        snapshot: function () { return JSON.stringify(collectProfile()); }
    });

    // Sayfanın TEK Kaydet'i (12-06 kararı): değişen profil ÖNCE kaydedilir, başarılıysa form gönderilir.
    // Profil kaydı düşerse form gönderilmez (ABP hatayı gösterir): kurum iki taraftaki değişikliği de korur.
    // Kurumsal verileri değiştiremeyen (yalnız hibe izni olan) kullanıcıda form hiç gönderilmez.
    // "Hâlâ güncel" (formaction) yalnız teyittir: araya girilmez, profil kirliyse tarayıcı sorar.
    var $form = $editor.closest('form');
    var formEditable = $form.attr('data-firm-data-editable') === 'true';
    $form.on('submit', function (e) {
        var submitter = e.originalEvent ? e.originalEvent.submitter : null;
        if (submitter && submitter.hasAttribute('formaction')) { return; }
        var back = !!submitter && submitter.name === 'ReturnToGrants';
        var profileDirty = canWrite && guard.isDirty();
        if (!profileDirty && formEditable) { return; }

        e.preventDefault();
        if (!profileDirty) {
            if (back) { location.href = '/Grants'; }
            return;
        }
        var $buttons = $form.find('[type="submit"]').prop('disabled', true);
        profileSvc.updateMyProfile(collectProfile()).then(function () {
            guard.reset();
            if (formEditable) {
                // Ertelenmiş gönderimde basılan düğmenin adı/değeri gitmez: dönüş isteği gizli alanla taşınır.
                if (back) { $('<input type="hidden" name="ReturnToGrants" value="true">').appendTo($form); }
                apya.dirtyGuard.allowUnload();
                $form[0].submit();
                return;
            }
            if (back) {
                location.href = '/Grants';
                return;
            }
            abp.notify.success(l('Grants:Sources:Saved'));
            $buttons.prop('disabled', false);
            // Profil değişince eşleşme de değişir — sayıyı yeniden kur.
            return load();
        }, function () { $buttons.prop('disabled', false); });
    });

    // "N çağrı daha ölçülebilir" sayısı için açık çağrılar okunur; kendi biletiyle ve profil
    // formuna DOKUNMADAN. Düşerse cümle boş kalır — editör çalışmaya devam eder.
    function loadFeed() {
        var isLatest = nextFeed();
        feedLoaded = false;
        return Promise.resolve(recoSvc.getOpenCalls({ abpHandleError: false })).then(function (items) {
            if (!isLatest()) { return; }
            feedLoaded = true;
            feed = items || [];
            paintGain();
        }, function () {
            if (!isLatest()) { return; }
            feed = [];
            paintGain();
        });
    }

    // Kayıt ucu profili ve etiketleri TAM değiştirir: yüklenmemiş boş form kaydedilirse profil
    // ve tüm etiketler silinir. Form istek BAŞINDA kilitlenir, kilidi yalnız son isteğin başarılı
    // profil okuması açar; hata dalı kilitli tutup Tekrar dene basar. Akış ve profil PARALEL okunur.
    function load() {
        var isLatest = nextLoad();
        $('#ProfileForm').prop('disabled', true);
        // Yükleniyor kutusu yalnız profil henüz boyanmamışken: her Kaydet'te formu itmesin.
        if (!profile) { $('#ProfileLoadState').html(apya.loadState.loadingHtml(l('Grants:Feed:Profile:Loading'))); }
        loadFeed();
        return Promise.resolve(profileSvc.getMyProfile({ abpHandleError: false })).then(function (p) {
            if (!isLatest()) { return; }
            paintProfile(p);
            // Sunucudan yeniden boyanan form temiz sayılır.
            guard.reset();
            $('#ProfileLoadState').empty();
            // Yazma izni yoksa profil okunur ama alanlar kapalı kalır.
            $('#ProfileForm').prop('disabled', !canWrite);
        }, function (err) {
            if (!isLatest()) { return; }
            profile = null;
            $('#ProfileLoadState').html(apya.loadState.errorHtml(l('Grants:Feed:Profile:LoadFailed'), 'js-grants-load-retry', err));
        });
    }

    $editor.on('click', '.js-grants-load-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    load();
});
