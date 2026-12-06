$(function () {
    var service = apya.platform.grants.grantParameter;
    var templateService = apya.platform.grants.grantStageTemplate;
    var weightService = apya.platform.grants.grantMatchWeight;
    var l = abp.localization.getResource('Platform');
    var grantId = $('.apya-page').data('grant-id');
    var posterFileName = null;
    // Formda gösterilmeyen logo adresi: okunduğu gibi geri gönderilir, kayıt onu boşaltmasın.
    var logoUrl = null;

    var sizeKeys = { 1: 'Mikro', 2: 'Kucuk', 4: 'Orta', 8: 'Buyuk' };
    var partyKeys = ['Firma', 'Danisman', 'Ortak', 'Kurum'];
    var obligationKeys = ['Zorunlu', 'Kosullu'];
    var stageTemplates = [];
    var dimensionKeys = ['Sector', 'TechnicalMaturity', 'RdStaff', 'Region', 'ProjectHistory', 'Keyword', 'PriorityGroup', 'PriorityTopic', 'DesiredProgram'];

    var trlMin = null;
    var trlMax = null;
    var previewTimer = null;
    var loading = true;
    var lastDraftCount = 0;
    var lastMissing = [];
    var canCreateCall = abp.auth.isGranted('Platform.Grants.Create');

    function esc(t) { return $('<div>').text(t == null ? '' : t).html(); }
    function num(sel) {
        // Maskeli tutar alanında .val() "1.234,56" döndürür; Number() NaN verir.
        var el = $(sel)[0];
        if (el && el.__apyaMoney) { return apya.moneyInput.getValue(el); }
        var v = $(sel).val(); return v === '' || v == null ? null : Number(v);
    }
    function setNum(sel, v) {
        var el = $(sel)[0];
        if (el && el.__apyaMoney) { apya.moneyInput.setValue(el, v); return; }
        $(sel).val(v == null ? '' : v);
    }

    // ---------- Etiket (chip) girişi ----------
    // Bölge (data-kind=1) il sözlüğünden gelir (_ProvinceList): yazım resmi ada çevrilir.
    // TurkeyProvinces.Key ile aynı kural — sunucu da aynı adı kabul eder. Tenant.js'te eşi var.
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
    // kayıt sunucuda reddedileceği için host onu görüp kaldırabilmeli.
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

    // Ajans seçimi: o ajansın tüm illeri etiket olur, seçim kutusu başa döner.
    $('#ParamRegionAgency').on('change', function () {
        var $input = $('.apya-tag-input[data-kind="1"]');
        String($(this).val() || '').split('|').forEach(function (p) { addTag($input, p); });
        $(this).val('');
        schedulePreview();
    });

    function readTags(kind) {
        return $('.apya-tag-input[data-kind="' + kind + '"] .apya-tag-chip')
            .map(function () { return $(this).contents().first().text().trim(); }).get();
    }

    $(document).on('keydown', '.apya-tag-entry', function (e) {
        if (e.key === 'Enter' || e.key === ',') {
            e.preventDefault();
            addTag($(this).closest('.apya-tag-input'), $(this).val());
            $(this).val('');
            schedulePreview();
        }
    });
    $(document).on('blur', '.apya-tag-entry', function () {
        addTag($(this).closest('.apya-tag-input'), $(this).val());
        $(this).val('');
        schedulePreview();
    });
    $(document).on('click', '.apya-tag-remove', function () {
        $(this).closest('.apya-tag-chip').remove();
        schedulePreview();
    });

    // ---------- Ölçek chip'leri ----------
    $('#ParamThematic').on('click', '.apya-choice', function () {
        $(this).toggleClass('is-on');
        schedulePreview();
    });

    $('#ParamSizes').on('click', '.apya-choice', function () {
        $(this).toggleClass('is-on');
        schedulePreview();
    });

    // ---------- Başvurabilecek kurum türleri ----------
    // "Platforma kapalı" ile tür seçimi birbirini dışlar: kapalı programda tür anlamsızdır.
    $('#ParamOrgTypes').on('click', '.apya-choice', function () {
        $(this).toggleClass('is-on');
        $('#ParamClosedToPlatform').removeClass('is-on');
        schedulePreview();
    });

    $('#ParamClosedToPlatform').on('click', function () {
        $(this).toggleClass('is-on');
        if ($(this).hasClass('is-on')) { $('#ParamOrgTypes .apya-choice').removeClass('is-on'); }
        schedulePreview();
    });

    // ---------- Platform dışı başvuranlar ----------
    // Yalnız bilgi: eşleştirmeye girmez, kurum türleriyle ve "platforma kapalı" ile çakışmaz.
    $('#ParamExternalApplicants').on('click', '.apya-choice', function () {
        $(this).toggleClass('is-on');
        schedulePreview();
    });

    function fillExternalApplicants(mask) {
        $('#ParamExternalApplicants .apya-choice').each(function () {
            $(this).toggleClass('is-on', ((mask || 0) & Number($(this).data('external'))) !== 0);
        });
    }

    function fillOrgTypes(dto) {
        $('#ParamOrgTypes .apya-choice').each(function () {
            $(this).toggleClass('is-on', (dto.eligibleApplicantTypes & Number($(this).data('orgtype'))) !== 0);
        });
        $('#ParamClosedToPlatform').toggleClass('is-on', !!dto.closedToPlatformApplicants);
    }

    // ---------- TRL aralığı ----------
    // Tek tıklama tek seviye seçer; ikinci tıklama aralığı o yöne genişletir.
    // Seçili tek segmente tekrar tıklamak seçimi temizler ("şart yok").
    $('#ParamTrl').on('click', '.apya-trl-seg', function () {
        var n = Number($(this).data('trl'));
        if (trlMin === null) {
            trlMin = trlMax = n;
        } else if (n < trlMin) {
            trlMin = n;
        } else if (n > trlMax) {
            trlMax = n;
        } else if (trlMin === trlMax && n === trlMin) {
            trlMin = trlMax = null;
        } else {
            trlMin = trlMax = n;
        }
        paintTrl();
        schedulePreview();
    });

    function paintTrl() {
        $('#ParamTrl .apya-trl-seg').each(function () {
            var n = Number($(this).data('trl'));
            $(this).toggleClass('is-on', trlMin !== null && n >= trlMin && n <= trlMax);
        });
    }

    // ---------- Harcama kalemleri ----------
    $('#ParamCostItems').on('click', '.apya-cost-tile', function () {
        var $tile = $(this);
        $tile.toggleClass('is-open');
        paintCostTile($tile);
        schedulePreview();
    });
    // Limit kutusuna tıklamak kalemi kapatmasın. (Değer değişimini aşağıdaki
    // genel 'input change' dinleyicisi zaten yakalıyor.)
    $('#ParamCostItems').on('click', '.apya-cost-limit', function (e) { e.stopPropagation(); });

    function paintCostTile($tile) {
        var open = $tile.hasClass('is-open');
        $tile.find('.apya-cost-tile-state').toggleClass('d-none', open);
        $tile.find('.apya-cost-limit').toggleClass('d-none', !open);
    }

    // ---------- Konsorsiyum ----------
    $('#ParamConsortium').on('change', function () {
        $('#ParamMinPartners').prop('disabled', !this.checked);
        if (!this.checked) { $('#ParamMinPartners').val(''); }
    });

    // ---------- Eş finansman (türetilmiş) ----------
    $('#ParamSupportRate').on('input', paintCoFinancing);
    function paintCoFinancing() {
        var rate = num('#ParamSupportRate');
        $('#ParamCoFinancing').val(rate == null ? '' : 100 - rate);
    }

    // ---------- "Duyuruda belirtilmemiş" ----------
    // İşaret ve değer birlikte durmaz: işaret kutuyu boşaltıp kilitler (sunucu da değer gelince işareti düşürür).
    // Doğrudan işleyici, panellerdeki ortak önizleme işleyicisinden ÖNCE çalışır; önizleme boş değeri görür.
    $('[data-unspecified-for]').on('change', function () {
        paintUnspecified($(this));
        paintCoFinancing();
    });
    function paintUnspecified($box) {
        var $field = $($box.data('unspecified-for'));
        if ($box.is(':checked')) { $field.val(''); }
        $field.prop('disabled', $box.is(':checked'));
    }

    // ---------- Sekme grubu (10b) ----------
    // Seçili sekme adreste (#eligibility) durur: kaydet sonrası yenilemede kullanıcı yerinde kalır.
    function showTab(name) {
        var $btn = $('.apya-param-tabs [data-tab="' + name + '"]');
        if (!$btn.length) {
            name = 'eligibility';
            $btn = $('.apya-param-tabs [data-tab="eligibility"]');
        }
        $('.apya-param-tabs [data-tab]').removeClass('is-active').attr('aria-selected', 'false');
        $btn.addClass('is-active').attr('aria-selected', 'true');
        $('.apya-param-panel').each(function () {
            $(this).prop('hidden', $(this).data('panel') !== name);
        });
        try { history.replaceState(null, '', '#' + name); } catch (e) { /* yoksay */ }
    }

    $('.apya-param-tabs').on('click', '[data-tab]', function () { showTab($(this).data('tab')); });
    showTab((window.location.hash || '').replace('#', ''));

    // ---------- Şart kartları (10b) ----------
    // Kart = şartın tek satırlık özeti; tıklayınca altındaki alan açılır (11c "dolu alan tek
    // satır özet"). Kart GÖRÜNÜR: şart konmuşsa ya da editörü açıksa. Konmamış şartlar
    // "Şart ekle" menüsünde durur. Özet metni formun GÜNCEL değerinden kurulur (kaydetmeden).
    var SOURCE = { Metinden: 0, Elle: 1, MetindenFarkli: 2, OnayBekliyor: 3 };
    var ruleSources = {};   // GrantEligibilityRule → GrantRuleSourceDto (son kayda göre)
    var lastImpacts = {};   // GrantEligibilityRule → GrantRuleImpactDto (canlı önizleme)
    var lastTotal = 0;
    var openRows = {};      // kart anahtarı → editörü açık mı

    function tagValues(s, kind) {
        return (s.criteriaTags || []).filter(function (t) { return t.kind === kind; })
            .map(function (t) { return t.value; });
    }

    function listText(values) {
        var shown = values.slice(0, 3).join(' · ');
        return values.length > 3 ? shown + ' ' + l('Grants:Parameters:Value:More', values.length - 3) : shown;
    }

    function rangeText(min, max, prefix, fmt) {
        fmt = fmt || function (x) { return x; };
        if (min != null && max != null) { return l(prefix + 'Range', fmt(min), fmt(max)); }
        if (min != null) { return l(prefix + 'Min', fmt(min)); }
        return l(prefix + 'Max', fmt(max));
    }

    function moneyText(v) { return Math.round(v).toLocaleString('tr-TR'); }

    // rule: GrantEligibilityRule (firmayı ELEYEN şartlar) · null: yalnız uyum puanını etkiler.
    var RULES = [
        { key: 'orgtype', rule: 8, label: 'Grants:Parameters:ApplicantTypes',
          isSet: function (s) { return !!s.closedToPlatformApplicants || s.eligibleApplicantTypes !== 0; },
          text: function (s) {
              if (s.closedToPlatformApplicants) { return l('Grants:OrgType:Closed'); }
              return $('#ParamOrgTypes .apya-choice').filter(function () {
                  return (s.eligibleApplicantTypes & Number($(this).data('orgtype'))) !== 0;
              }).map(function () { return $(this).text(); }).get().join(', ');
          } },
        { key: 'size', rule: 0, label: 'Grants:Parameters:CompanySizes',
          isSet: function (s) { return s.eligibleCompanySizes !== 0; },
          text: function (s) {
              return [1, 2, 4, 8].filter(function (x) { return (s.eligibleCompanySizes & x) !== 0; })
                  .map(function (x) { return l('Grants:Size:' + sizeKeys[x]); }).join(', ');
          } },
        { key: 'age', rule: 1, label: 'Grants:Parameters:CompanyAge',
          isSet: function (s) { return s.minCompanyAgeYears != null || s.maxCompanyAgeYears != null; },
          text: function (s) { return rangeText(s.minCompanyAgeYears, s.maxCompanyAgeYears, 'Grants:Parameters:Value:Years'); } },
        { key: 'trl', rule: 2, label: 'Grants:Parameters:Trl',
          isSet: function (s) { return s.minTrl != null; },
          text: function (s) {
              return s.maxTrl != null && s.maxTrl !== s.minTrl
                  ? l('Grants:Parameters:Value:TrlRange', s.minTrl, s.maxTrl)
                  : l('Grants:Parameters:Value:Trl', s.minTrl);
          } },
        { key: 'staff', rule: 3, label: 'Grants:Parameters:StaffCount',
          isSet: function (s) { return s.minStaffCount != null; },
          text: function (s) { return l('Grants:Parameters:Value:PeopleMin', s.minStaffCount); } },
        { key: 'rdstaff', rule: 4, label: 'Grants:Parameters:RdStaffCount',
          isSet: function (s) { return s.minRdStaffCount != null; },
          text: function (s) { return l('Grants:Parameters:Value:PeopleMin', s.minRdStaffCount); } },
        { key: 'revenue', rule: 5, label: 'Grants:Parameters:Revenue',
          isSet: function (s) { return s.minRevenue != null || s.maxRevenue != null; },
          text: function (s) { return rangeText(s.minRevenue, s.maxRevenue, 'Grants:Parameters:Value:Money', moneyText); } },
        { key: 'consortium', rule: 6, label: 'Grants:Rule:Consortium',
          isSet: function (s) { return !!s.requiresConsortium; },
          text: function (s) {
              return s.minConsortiumPartners
                  ? l('Grants:Parameters:Value:ConsortiumPartners', s.minConsortiumPartners)
                  : l('Grants:Parameters:Value:Consortium');
          } },
        { key: 'nace', rule: null, label: 'Grants:Parameters:Nace',
          isSet: function (s) { return tagValues(s, 3).length > 0; },
          text: function (s) { return listText(tagValues(s, 3)); } },
        { key: 'sector', rule: null, label: 'Grants:Parameters:Sector',
          isSet: function (s) { return tagValues(s, 0).length > 0; },
          text: function (s) { return listText(tagValues(s, 0)); } },
        { key: 'region', rule: 7, label: 'Grants:Parameters:Region',
          isSet: function (s) { return tagValues(s, 1).length > 0; },
          text: function (s) { return listText(tagValues(s, 1)); } },
        { key: 'keyword', rule: null, label: 'Grants:Parameters:Keyword',
          isSet: function (s) { return tagValues(s, 2).length > 0; },
          text: function (s) { return listText(tagValues(s, 2)); } },
        { key: 'thematic', rule: null, label: 'Grants:Parameters:Thematic',
          isSet: function (s) { return tagValues(s, 4).length > 0; },
          text: function (s) {
              return listText(tagValues(s, 4).map(function (v) { return l('Grants:Thematic:' + v); }));
          } },
        { key: 'priority', rule: null, label: 'Grants:Parameters:Priorities',
          isSet: function (s) { return s.prefersFemaleEntrepreneur || s.prefersYoungEntrepreneur; },
          text: function (s) {
              var parts = [];
              if (s.prefersFemaleEntrepreneur) { parts.push(l('Grants:Parameters:PrefersFemale')); }
              if (s.prefersYoungEntrepreneur) { parts.push(l('Grants:Parameters:PrefersYoung')); }
              return parts.join(' · ');
          } },
        { key: 'minscore', rule: null, label: 'Grants:Parameters:MinMatchScore',
          isSet: function (s) { return s.minMatchScore > 0; },
          text: function (s) { return l('Grants:Parameters:Value:MinScore', s.minMatchScore); } }
    ];

    function ruleDef(rule) { return RULES.filter(function (r) { return r.rule === rule; })[0]; }

    function setSources(dto) {
        ruleSources = {};
        (dto.ruleSources || []).forEach(function (s) { ruleSources[s.rule] = s; });
    }

    // Satır başına TEK sinyal: çelişki > onay bekliyor > eksik veri > kaynak.
    function paintSource($row, r) {
        var src = r.rule == null ? null : ruleSources[r.rule];
        var impact = r.rule == null ? null : lastImpacts[r.rule];
        var tone = '', icon = '', text = '';

        if (src && src.source === SOURCE.MetindenFarkli) {
            tone = 'is-conflict'; icon = 'fa-code-compare'; text = l('Grants:Parameters:Source:Conflict');
        } else if (src && src.source === SOURCE.OnayBekliyor) {
            tone = 'is-suggest'; icon = 'fa-highlighter'; text = l('Grants:Parameters:Source:Pending');
        } else if (impact && impact.missingDataCount > 0) {
            tone = 'is-attention'; icon = 'fa-circle-exclamation';
            text = l('Grants:Parameters:Source:MissingData', impact.missingDataCount);
        } else if (src && src.source === SOURCE.Metinden) {
            text = l('Grants:Parameters:Source:Text');
        } else if (r.rule != null) {
            text = l('Grants:Parameters:Source:Manual');
        }

        $row.removeClass('is-conflict is-suggest is-attention').addClass(tone);
        $row.find('[data-rule-source]').html(
            (icon ? '<i class="fa ' + icon + '" aria-hidden="true"></i>' : '') + esc(text));
    }

    function paintImpact($row, r, maxImpact) {
        var $imp = $row.find('[data-rule-impact]').removeClass('is-score is-medium is-heavy');
        var $bar = $imp.find('.apya-rule-bar > span');

        if (r.rule == null) {
            $imp.addClass('is-score').find('.apya-rule-impact-text').text(l('Grants:Parameters:Impact:Score'));
            $bar.css('width', 0);
            return;
        }

        var i = lastImpacts[r.rule];
        var n = i ? i.eliminatedCount : null;
        // Eşik firma SAYISI değil PAYI: kiracı sayısı büyüdükçe mutlak eşik anlamını yitirir.
        var share = n && lastTotal ? n / lastTotal : 0;
        $imp.toggleClass('is-heavy', share >= 0.25).toggleClass('is-medium', share >= 0.12 && share < 0.25);
        $imp.find('.apya-rule-impact-text').text(
            n == null ? '—' : n === 0 ? l('Grants:Parameters:Impact:None') : l('Grants:Parameters:Impact:Firms', n));
        $bar.css('width', maxImpact && n ? Math.round((n / maxImpact) * 100) + '%' : 0);
    }

    function paintRules() {
        var s = collect();
        s.minTrl = trlMin;
        s.maxTrl = trlMax;

        var maxImpact = 0;
        RULES.forEach(function (r) {
            var i = r.rule == null ? null : lastImpacts[r.rule];
            if (i && i.eliminatedCount > maxImpact) { maxImpact = i.eliminatedCount; }
        });

        var visible = 0;
        var addable = [];
        RULES.forEach(function (r) {
            var $row = $('.apya-rule[data-rule-key="' + r.key + '"]');
            var set = r.isSet(s);
            var show = set || !!openRows[r.key];
            $row.prop('hidden', !show);
            if (!show) {
                addable.push(r);
                return;
            }
            visible++;
            $row.find('[data-rule-value]')
                .text(set ? r.text(s) : l('Grants:Parameters:Value:NotSet'))
                .toggleClass('is-empty', !set);
            paintSource($row, r);
            paintImpact($row, r, maxImpact);
        });

        $('#NavEligibilityBadge').text(visible);
        paintAddMenu(addable);
        paintConflicts(s);
    }

    function toggleRow($row, open) {
        var key = $row.data('rule-key');
        if (open) { openRows[key] = true; } else { delete openRows[key]; }
        $row.toggleClass('is-open', open);
        $row.find('.apya-rule-summary').attr('aria-expanded', open ? 'true' : 'false');
        $row.find('.apya-rule-editor').prop('hidden', !open);
    }

    $('#RuleList').on('click', '.apya-rule-summary', function () {
        var $row = $(this).closest('.apya-rule');
        toggleRow($row, !$row.hasClass('is-open'));
        paintRules();
    });

    function paintAddMenu(addable) {
        var $menu = $('#RuleAddMenu').empty();
        if (!addable.length) {
            $menu.append('<li><span class="dropdown-item-text">' + esc(l('Grants:Parameters:AddRule:Empty')) + '</span></li>');
            return;
        }
        addable.forEach(function (r) {
            $menu.append('<li><button type="button" class="dropdown-item" data-add-rule="' + r.key + '">' +
                esc(l(r.label)) + '</button></li>');
        });
    }

    function openRule(key) {
        var $row = $('.apya-rule[data-rule-key="' + key + '"]');
        toggleRow($row, true);
        paintRules();
        if ($row[0] && $row[0].scrollIntoView) { $row[0].scrollIntoView({ behavior: 'smooth', block: 'center' }); }
        $row.find('.apya-rule-editor').find('input:not([disabled]), button').first().trigger('focus');
    }

    $('#RuleAddMenu').on('click', '[data-add-rule]', function () { openRule($(this).data('add-rule')); });

    // ---------- Eksik zorunlu alan → alanın kendisi ----------
    // Anahtarlar GrantParameterAppService.Field* sabitleridir (GrantParametersMissingJump_Tests kilitler).
    // Hedefleme etiketinin tek alanı yok — beş türden biri yeter; en genel tür olan Sektör açılır.
    var MISSING_TARGETS = {
        Issuer: { tab: 'identity', field: '#ParamIssuer' },
        SupportRatePercent: { tab: 'financial', field: '#ParamSupportRate' },
        ProjectDurationMonths: { tab: 'financial', field: '#ParamDuration' },
        CriteriaTags: { tab: 'eligibility', rule: 'sector' }
    };

    // Alt çubuktaki ad da "Eksik Alana Git" düğmesi de buraya gelir.
    function jumpToMissing(key) {
        var target = MISSING_TARGETS[key];
        showTab(target.tab);
        if (target.rule) { openRule(target.rule); return; }
        // Alt çubuk yapışkan: odak kaydırması alanı çubuğun altına itmesin, ortaya kaydırılır.
        var el = $(target.field)[0];
        el.focus({ preventScroll: true });
        el.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }

    $('#ParamMissingText').on('click', '[data-missing-field]', function () { jumpToMissing($(this).data('missing-field')); });

    // ---------- Çelişki: resmî metin ↔ program değeri ----------
    function paintConflicts(s) {
        var $box = $('#RuleConflicts').empty();
        Object.keys(ruleSources).forEach(function (k) {
            var src = ruleSources[k];
            var def = ruleDef(src.rule);
            if (!def || src.source !== SOURCE.MetindenFarkli || !src.sourceValues) { return; }

            // Metindeki değer, programın değeriyle AYNI biçimlendiriciden geçer.
            var v = src.sourceValues;
            var fromText = {
                eligibleCompanySizes: v.eligibleCompanySizes, minCompanyAgeYears: v.minCompanyAgeYears,
                maxCompanyAgeYears: null, minTrl: v.minTrl, maxTrl: v.maxTrl,
                minRdStaffCount: v.minRdStaffCount, requiresConsortium: v.requiresConsortium, minConsortiumPartners: null
            };
            var textValue = def.isSet(fromText) ? def.text(fromText) : l('Grants:Parameters:Value:NotSet');
            var current = def.isSet(s) ? def.text(s) : l('Grants:Parameters:Value:NotSet');

            $box.append(
                '<div class="apya-rule-conflict" role="status">' +
                '<i class="fa fa-code-compare" aria-hidden="true"></i>' +
                '<div class="apya-rule-conflict-text"><strong>' + esc(l('Grants:Parameters:Conflict:Title')) + '</strong> ' +
                esc(l('Grants:Parameters:Conflict:Text', l(def.label), textValue, current)) + '</div>' +
                '<div class="apya-rule-conflict-actions">' +
                '<button type="button" class="btn btn-danger apya-conflict-apply" data-rule="' + src.rule + '">' +
                esc(l('Grants:Parameters:Conflict:Apply')) + '</button>' +
                '<button type="button" class="btn btn-outline-secondary apya-conflict-keep" data-rule="' + src.rule + '">' +
                esc(l('Grants:Parameters:Conflict:Keep')) + '</button>' +
                '</div></div>');
        });
    }

    // Metne dönülen şartın alanları sunucunun geri yazdığı değerle doldurulur. Formun kalanı
    // YENİDEN YÜKLENMEZ: kaydedilmemiş başka değişiklikler kaybolmasın.
    function setRuleFromDto(rule, dto) {
        switch (rule) {
            case 0:
                $('#ParamSizes .apya-choice').each(function () {
                    $(this).toggleClass('is-on', (dto.eligibleCompanySizes & Number($(this).data('size'))) !== 0);
                });
                break;
            case 1:
                setNum('#ParamMinAge', dto.minCompanyAgeYears);
                break;
            case 2:
                trlMin = dto.minTrl == null ? null : dto.minTrl;
                trlMax = dto.maxTrl == null ? trlMin : dto.maxTrl;
                paintTrl();
                break;
            case 4:
                setNum('#ParamMinRdStaff', dto.minRdStaffCount);
                break;
            case 6:
                $('#ParamConsortium').prop('checked', !!dto.requiresConsortium);
                $('#ParamMinPartners').prop('disabled', !dto.requiresConsortium);
                break;
        }
    }

    $('#RuleConflicts').on('click', '.apya-conflict-apply, .apya-conflict-keep', function () {
        var rule = Number($(this).data('rule'));
        var toText = $(this).hasClass('apya-conflict-apply');
        var $buttons = $(this).closest('.apya-rule-conflict').find('button').prop('disabled', true);

        (toText ? service.applySourceValue(grantId, rule) : service.keepOwnValue(grantId, rule))
            .then(function (dto) {
                if (toText) { setRuleFromDto(rule, dto); }
                setSources(dto);
                paintRules();
                if (toText) { schedulePreview(); }
            })
            .always(function () { $buttons.prop('disabled', false); });
    });

    // ---------- Evrak & Belgeler ----------
    function docRow(d) {
        var opts = function (keys, prefix, selected) {
            return keys.map(function (k, i) {
                return '<option value="' + i + '"' + (selected === i ? ' selected' : '') + '>' +
                    esc(l(prefix + k)) + '</option>';
            }).join('');
        };
        return $(
            '<div class="apya-doc-row apya-doc-item">' +
            '  <input type="text" class="form-control form-control-sm apya-doc-name" maxlength="128" ' +
            '         placeholder="' + esc(l('Grants:Parameters:Documents:NamePlaceholder')) + '" />' +
            '  <select class="form-select form-select-sm apya-doc-obligation">' +
                   opts(obligationKeys, 'Grants:Obligation:', d.obligation) + '</select>' +
            '  <select class="form-select form-select-sm apya-doc-uploader">' +
                   opts(partyKeys, 'Grants:Party:', d.uploaderParty) + '</select>' +
            '  <span class="form-check mb-0"><input class="form-check-input apya-doc-esign" type="checkbox" /></span>' +
            '  <span class="form-check mb-0"><input class="form-check-input apya-doc-wet" type="checkbox" aria-label="' +
                   esc(l('Grants:Parameters:Documents:WetSignature')) + '" /></span>' +
            '  <span class="form-check mb-0"><input class="form-check-input apya-doc-stamp" type="checkbox" aria-label="' +
                   esc(l('Grants:Parameters:Documents:Stamp')) + '" /></span>' +
            '  <button type="button" class="apya-doc-remove" title="' + esc(l('Grants:Parameters:Documents:Remove')) + '">' +
            '    <i class="fa fa-xmark"></i></button>' +
            '</div>')
            .find('.apya-doc-name').val(d.name || '').end()
            .find('.apya-doc-esign').prop('checked', !!d.requiresESignature).end()
            .find('.apya-doc-wet').prop('checked', !!d.requiresWetSignature).end()
            .find('.apya-doc-stamp').prop('checked', !!d.requiresStamp).end();
    }

    $('#ParamAddDocument').on('click', function () {
        $('#ParamDocuments').append(docRow({ obligation: 0, uploaderParty: 0 }));
        refreshDocMeta();
        schedulePreview();
    });

    $('#ParamDocuments').on('click', '.apya-doc-remove', function () {
        $(this).closest('.apya-doc-item').remove();
        refreshDocMeta();
        schedulePreview();
    });

    function refreshDocMeta() {
        var n = $('#ParamDocuments .apya-doc-item').length;
        $('#ParamDocumentsEmpty').toggleClass('d-none', n > 0);
        $('#NavDocumentsBadge').text(n);
    }

    function readDocuments() {
        return $('#ParamDocuments .apya-doc-item').map(function (i) {
            var $r = $(this);
            return {
                order: i,
                name: $r.find('.apya-doc-name').val(),
                obligation: Number($r.find('.apya-doc-obligation').val()),
                uploaderParty: Number($r.find('.apya-doc-uploader').val()),
                requiresESignature: $r.find('.apya-doc-esign').is(':checked'),
                requiresWetSignature: $r.find('.apya-doc-wet').is(':checked'),
                requiresStamp: $r.find('.apya-doc-stamp').is(':checked')
            };
        }).get();
    }

    // ---------- Süreç şablonu ----------
    $('#ParamStageTemplate').on('change', paintStageMeta);

    function paintStageMeta() {
        var id = $('#ParamStageTemplate').val();
        var t = stageTemplates.find(function (x) { return x.id === id; });
        $('#ParamStageStepCount')
            .toggleClass('d-none', !t)
            .text(t ? l('Grants:Parameters:Process:StepCount', t.steps.length) : '');
        // Rozet şablon ADINI değil aşama SAYISINI taşır: 236px'lik navda uzun ad
        // satır kaydırıyordu ve tasarımın rozetleri de kısa ('8 aşama').
        $('#NavProcessBadge')
            .toggleClass('apya-chip-neutral', !t)
            .toggleClass('apya-chip-accent', !!t)
            .text(t ? l('Grants:Parameters:Process:StepCount', t.steps.length) : l('Grants:Parameters:Process:NoneShort'));
    }

    // ---------- Form ↔ DTO ----------
    function collect() {
        var sizes = 0;
        $('#ParamSizes .apya-choice.is-on').each(function () { sizes |= Number($(this).data('size')); });
        var orgTypes = 0;
        $('#ParamOrgTypes .apya-choice.is-on').each(function () { orgTypes |= Number($(this).data('orgtype')); });
        var externals = 0;
        $('#ParamExternalApplicants .apya-choice.is-on').each(function () { externals |= Number($(this).data('external')); });

        var tags = [];
        [0, 1, 2, 3].forEach(function (kind) {
            readTags(kind).forEach(function (v) { tags.push({ kind: kind, value: v }); });
        });
        $('#ParamThematic .apya-choice.is-on').each(function () {
            tags.push({ kind: 4, value: String($(this).data('area')) });
        });

        var costItems = [];
        $('#ParamCostItems .apya-cost-tile.is-open').each(function () {
            var limit = $(this).find('.apya-cost-limit').val();
            costItems.push({
                kind: Number($(this).data('kind')),
                limitPercent: limit === '' || limit == null ? null : Number(limit)
            });
        });

        return {
            name: $('#ParamName').val(),
            issuer: $('#ParamIssuer').val(),
            description: $('#ParamSummary').val(),
            sourceUrl: $('#ParamSourceUrl').val(),
            logoUrl: logoUrl,
            objective: $('#ParamObjective').val(),
            priorities: $('#ParamPriorities').val(),
            eligibleApplicants: $('#ParamEligibleApplicants').val(),
            eligibleCompanySizes: sizes,
            eligibleApplicantTypes: orgTypes,
            closedToPlatformApplicants: $('#ParamClosedToPlatform').hasClass('is-on'),
            externalApplicantTypes: externals,
            turkeyParticipation: Number($('#ParamTurkeyParticipation').val() || 0),
            geographicScope: Number($('#ParamGeographicScope').val() || 0),
            callCycle: Number($('#ParamCallCycle').val() || 0),
            minCompanyAgeYears: num('#ParamMinAge'),
            maxCompanyAgeYears: num('#ParamMaxAge'),
            minTrl: trlMin,
            maxTrl: trlMax,
            minStaffCount: num('#ParamMinStaff'),
            minRdStaffCount: num('#ParamMinRdStaff'),
            minRevenue: num('#ParamMinRevenue'),
            maxRevenue: num('#ParamMaxRevenue'),
            requiresConsortium: $('#ParamConsortium').is(':checked'),
            minConsortiumPartners: num('#ParamMinPartners'),
            prefersFemaleEntrepreneur: $('#ParamPrefersFemale').is(':checked'),
            prefersYoungEntrepreneur: $('#ParamPrefersYoung').is(':checked'),
            criteriaTags: tags,
            // Para birimi her kayıtta gönderilir: DTO'dan düşerse alan TRY'ye sıfırlanır.
            currency: $('#ParamCurrency').val() || 'TRY',
            minAmount: num('#ParamMinAmount'),
            maxAmount: num('#ParamMaxAmount'),
            supportRatePercent: num('#ParamSupportRate'),
            projectDurationMonths: num('#ParamDuration'),
            supportRateUnspecified: $('#ParamSupportRateUnspecified').is(':checked'),
            projectDurationUnspecified: $('#ParamDurationUnspecified').is(':checked'),
            repaymentType: Number($('#ParamRepayment').val()),
            supportType: Number($('#ParamSupportType').val() || 0),
            hasAdvancePayment: $('#ParamAdvance').is(':checked'),
            requiresGuaranteeLetter: $('#ParamGuarantee').is(':checked'),
            eligibleCostItems: costItems,
            documentRequirements: readDocuments(),
            stageTemplateId: $('#ParamStageTemplate').val() || null,
            minMatchScore: num('#ParamMinScore') || 0
        };
    }

    function fill(dto) {
        loading = true;

        $('#ParamName').val(dto.name || '');
        $('#ParamIssuer').val(dto.issuer || '');
        $('#ParamTitle').text(dto.name || '');
        $('#ParamIssuerText').text(dto.issuer || '');
        paintLead(dto);
        setSources(dto);
        $('#ParamSummary').val(dto.description || '');
        $('#ParamSourceUrl').val(dto.sourceUrl || '');
        $('#ParamSourceUrlText').text(dto.sourceUrl || '');
        $('#ParamObjective').val(dto.objective || '');
        $('#ParamPriorities').val(dto.priorities || '');
        $('#ParamEligibleApplicants').val(dto.eligibleApplicants || '');
        posterFileName = dto.posterFileName || null;
        logoUrl = dto.logoUrl || null;
        paintPoster();

        fillOrgTypes(dto);
        $('#ParamSizes .apya-choice').each(function () {
            $(this).toggleClass('is-on', (dto.eligibleCompanySizes & Number($(this).data('size'))) !== 0);
        });
        setNum('#ParamMinAge', dto.minCompanyAgeYears);
        setNum('#ParamMaxAge', dto.maxCompanyAgeYears);

        trlMin = dto.minTrl == null ? null : dto.minTrl;
        trlMax = dto.maxTrl == null ? trlMin : dto.maxTrl;
        paintTrl();

        setNum('#ParamMinStaff', dto.minStaffCount);
        setNum('#ParamMinRdStaff', dto.minRdStaffCount);
        setNum('#ParamMinRevenue', dto.minRevenue);
        setNum('#ParamMaxRevenue', dto.maxRevenue);
        setNum('#ParamMinScore', dto.minMatchScore);

        $('#ParamConsortium').prop('checked', !!dto.requiresConsortium);
        $('#ParamMinPartners').prop('disabled', !dto.requiresConsortium);
        setNum('#ParamMinPartners', dto.minConsortiumPartners);
        $('#ParamPrefersFemale').prop('checked', !!dto.prefersFemaleEntrepreneur);
        $('#ParamPrefersYoung').prop('checked', !!dto.prefersYoungEntrepreneur);

        $('.apya-tag-input .apya-tag-chips').empty();
        // Tematik alan sabit listeden seçilir; serbest metin kutusu yoktur.
        var thematic = (dto.criteriaTags || [])
            .filter(function (t) { return t.kind === 4; })
            .map(function (t) { return t.value; });
        $('#ParamThematic .apya-choice').each(function () {
            $(this).toggleClass('is-on', thematic.indexOf(String($(this).data('area'))) >= 0);
        });
        (dto.criteriaTags || []).filter(function (t) { return t.kind !== 4; }).forEach(function (t) {
            addTag($('.apya-tag-input[data-kind="' + t.kind + '"]'), t.value, true);
        });

        $('#ParamCurrency').val(dto.currency || 'TRY');
        setNum('#ParamMinAmount', dto.minAmount);
        setNum('#ParamMaxAmount', dto.maxAmount);
        setNum('#ParamSupportRate', dto.supportRatePercent);
        setNum('#ParamDuration', dto.projectDurationMonths);
        // Değer varsa işaret yok sayılır (kaynaktan değer uygulanmış olabilir): değer silinmesin.
        $('#ParamSupportRateUnspecified').prop('checked', !!dto.supportRateUnspecified && dto.supportRatePercent == null);
        $('#ParamDurationUnspecified').prop('checked', !!dto.projectDurationUnspecified && dto.projectDurationMonths == null);
        $('[data-unspecified-for]').each(function () { paintUnspecified($(this)); });
        $('#ParamRepayment').val(String(dto.repaymentType || 0));
        $('#ParamSupportType').val(String(dto.supportType || 0));
        $('#ParamTurkeyParticipation').val(String(dto.turkeyParticipation || 0));
        $('#ParamGeographicScope').val(String(dto.geographicScope || 0));
        $('#ParamCallCycle').val(String(dto.callCycle || 0));
        fillExternalApplicants(dto.externalApplicantTypes);
        $('#ParamAdvance').prop('checked', !!dto.hasAdvancePayment);
        $('#ParamGuarantee').prop('checked', !!dto.requiresGuaranteeLetter);
        paintCoFinancing();

        var openKinds = {};
        (dto.eligibleCostItems || []).forEach(function (c) { openKinds[c.kind] = c.limitPercent; });
        $('#ParamCostItems .apya-cost-tile').each(function () {
            var kind = Number($(this).data('kind'));
            var open = Object.prototype.hasOwnProperty.call(openKinds, kind);
            $(this).toggleClass('is-open', open);
            $(this).find('.apya-cost-limit').val(open && openKinds[kind] != null ? openKinds[kind] : '');
            paintCostTile($(this));
        });

        var $docs = $('#ParamDocuments').empty();
        (dto.documentRequirements || []).forEach(function (d) { $docs.append(docRow(d)); });
        refreshDocMeta();

        $('#ParamStageTemplate').val(dto.stageTemplateId || '');
        paintStageMeta();

        $('#NavFinancialBadge').text((dto.eligibleCostItems || []).length);

        paintStatus(dto);
        paintRules();
        loading = false;
        // Kayıt ucu TAM güncellemedir: "Taslağı kaydet" yalnız form sunucu değerleriyle dolunca
        // açılır (işaretlemede kilitli). Yükleme düşünce boş form kaydedilip parametreler silinirdi.
        $('#ParamSaveBtn').prop('disabled', false);
        refreshPreview();
    }

    // Başlık cümlesi: resmî metinden kaç alan okundu, kaçı onay bekliyor + şartların etkisi.
    function paintLead(dto) {
        var read = dto.draftFieldCount || 0;
        var pending = dto.draftPendingCount || 0;
        var lead = read === 0 ? ''
            : (pending ? l('Grants:Parameters:Lead:Read', read, pending) : l('Grants:Parameters:Lead:ReadApproved', read)) + ' ';
        $('#ParamLead').text(lead + l('Grants:Parameters:Lead:Hint'));
    }

    $('#ParamName').on('input', function () { $('#ParamTitle').text($(this).val()); paintPoster(); });
    $('#ParamIssuer').on('input', function () { $('#ParamIssuerText').text($(this).val()); paintPoster(); });

    // Tamamlanma + eksik zorunlu alan + yayın kapısı; hem kayıt dönüşü hem canlı
    // önizleme aynı alanları taşıdığı için tek boyayıcı yeterli.
    function paintStatus(s) {
        $('#ParamCompletionText').text('%' + (s.completionPercent || 0));
        $('#ParamCompletionBar').css('width', (s.completionPercent || 0) + '%');

        var missing = s.missingRequiredFields || [];
        var drafts = s.draftCallCount || 0;
        lastMissing = missing;
        lastDraftCount = drafts;
        if (missing.length) {
            // Her ad kendi alanına götüren düğmedir; hedefi bilinmeyen anahtar düz metin kalır.
            var names = missing.map(function (f) {
                var name = esc(l('Grants:Field:' + f));
                return MISSING_TARGETS[f]
                    ? '<button type="button" class="apya-param-missing-link" data-missing-field="' + f + '">' + name + '</button>'
                    : name;
            }).join(' · ');
            $('#ParamMissingText')
                .removeClass('text-muted').addClass('text-warning')
                .html(esc(l('Grants:Parameters:MissingRequired', missing.length)) + ' — ' + names);
        } else {
            // Alanlar dolu ama taslak çağrı yoksa Yayınla yine kapalı: nedeni ipucunda değil burada yazar.
            $('#ParamMissingText')
                .removeClass('text-warning').addClass('text-muted')
                .text(l(drafts ? 'Grants:Parameters:AllRequiredFilled' : 'Grants:Parameters:NoDraftCallHint'));
        }

        // Kapı kapalıyken tek bir sonraki adım gösterilir: önce eksik alan, sonra taslak çağrı.
        $('#ParamGoMissingBtn').toggleClass('d-none', missing.length === 0);
        $('#ParamAddCallBtn').toggleClass('d-none', missing.length > 0 || drafts > 0 || !canCreateCall);

        $('#ParamDraftInfo')
            .toggleClass('d-none', drafts === 0)
            .text(l('Grants:Parameters:DraftCallCount', drafts));

        $('#ParamPublishBtn')
            .prop('disabled', !s.canPublish)
            .attr('title', s.canPublish
                ? ''
                : (missing.length
                    ? l('Grants:Parameters:PublishBlocked', missing.length)
                    : l('Grants:Parameters:NoDraftCall')));
    }

    // ---------- Canlı eşleşme ----------
    function schedulePreview() {
        if (loading) { return; }
        // Kart özeti beklemeden güncellenir; firma sayıları 300ms sonra sunucudan gelir.
        paintRules();
        clearTimeout(previewTimer);
        previewTimer = setTimeout(refreshPreview, 300);
    }

    function refreshPreview() {
        // "Belge ekle" boş satır açar ve önizlemeyi tetikler; adı yazılmamış satır sunucunun
        // "Belge adı zorunludur" doğrulamasına takılıp satır başına bir hata penceresi açıyordu.
        // Önizleme zaten yalnız adlı belgeleri sayar; kural kayıtta (Kaydet/Yayınla) geçerli kalır.
        var input = collect();
        input.documentRequirements = input.documentRequirements.filter(function (d) {
            return (d.name || '').trim() !== '';
        });
        // Önizleme arka plan isteğidir: yazarken yarım kalan alan (silinmiş program adı, aralık
        // dışı sayı) hata penceresi açmaz, panel son geçerli sonucu gösterir. Hata Kaydet'te çıkar.
        service.previewMatch(grantId, input, { abpHandleError: false }).then(paintPreview);
    }

    function paintPreview(p) {
        paintStatus(p);

        $('#MatchCount').text(p.matchingFirms);
        $('#MatchTotal').text(l('Grants:Parameters:MatchOf', p.totalFirms));
        $('#MatchBar').css('width', p.totalFirms ? Math.round((p.matchingFirms / p.totalFirms) * 100) + '%' : 0);

        // En çok eleyen şart ayrı bir kutuda değil, kartların etki sütununda görünür (10b).
        lastTotal = p.totalFirms || 0;
        lastImpacts = {};
        (p.ruleImpacts || []).forEach(function (i) { lastImpacts[i.rule] = i; });
        paintRules();
    }

    // ---------- Kaydet / Yayınla ----------
    $('#ParamSaveBtn').on('click', function () {
        var $btn = $(this).prop('disabled', true);
        service.update(grantId, collect())
            .then(function (dto) {
                abp.notify.success(l('Grants:Parameters:Saved'));
                fill(dto);
            })
            .always(function () { $btn.prop('disabled', false); });
    });

    $('#ParamPublishBtn').on('click', function () {
        // Yayınlanan çağrı sayısı işlemden SONRA sıfırlanır (taslak kalmaz) —
        // mesaj için önceki sayaç kullanılır.
        var published = lastDraftCount;
        $(this).prop('disabled', true);
        // Yayın kaydedilmiş değerlere göre çalışır — önce kaydet, sonra yayınla.
        service.update(grantId, collect())
            .then(function () { return service.publish(grantId); })
            .then(function (dto) {
                abp.notify.success(l('Grants:Parameters:Published', published));
                // Düğmenin yeni durumunu paintStatus belirler; burada elle açılmaz.
                fill(dto);
            })
            .fail(refreshPreview);
    });

    // ---------- Yayın kapısı kapalıyken sonraki adım ----------
    $('#ParamGoMissingBtn').on('click', function () { jumpToMissing(lastMissing[0]); });

    // Kaydedince taslak sayısı sunucudan yeniden okunur; Yayınla kendiliğinden açılır.
    $('#ParamAddCallBtn').on('click', function () {
        apyaGrantCallModal.open(grantId, null, refreshPreview);
    });

    // Alan değişimlerinde canlı panel yenilensin (300ms debounce).
    $('.apya-param-panels').on('input change', 'input, select, textarea', schedulePreview);

    // ---------- Eşleştirme ağırlıkları özeti (4b'ye köprü) ----------
    function paintWeights(w) {
        $('#ParamWeightLink').attr('href', '/Grants/MatchWeights?id=' + w.grantId);
        // Rozet KISA hâli taşır: 236px'lik navda "bu programa özel" satır kaydırıyordu.
        $('#NavWeightsBadge')
            .toggleClass('apya-chip-neutral', w.isInherited)
            .toggleClass('apya-chip-accent', !w.isInherited)
            .text(w.isInherited ? l('Grants:Weights:InheritedShort') : l('Grants:Weights:OverriddenShort'));

        var $sum = $('#ParamWeightSummary').empty();
        (w.dimensions || []).forEach(function (d) {
            var off = d.multiplier === 0;
            var label = l('Grants:Dimension:' + dimensionKeys[d.dimension]) + ' ' +
                (off ? l('Grants:Weights:Off') : '×' + String(d.multiplier).replace('.', ','));
            $sum.append('<span class="apya-chip ' + (off ? 'apya-chip-neutral' : 'apya-chip-accent') +
                '">' + esc(label) + '</span>');
        });
    }

    // Yan özet: yükleme hatası ABP penceresi açmaz (Faz 4 kararı 2); rozet "—" kalır, bağlantı çalışır.
    Promise.resolve(weightService.get(grantId, { abpHandleError: false })).then(paintWeights, function () {
        $('#NavWeightsBadge').text('—');
    });

    // ---------- 12b · Program afişi ----------
    // Tasarım ölçüsü: 16:9, en az 1280×720, JPG/PNG. Boyut ve tür sunucuda da denetlenir;
    // çözünürlük yalnız burada (sunucuda görsel çözücü yok, paket eklenmedi).
    var POSTER_MIN_W = 1280, POSTER_MIN_H = 720, POSTER_MAX_BYTES = 5 * 1024 * 1024;

    function paintPoster() {
        var issuer = $('#ParamIssuer').val() || '';
        $('#PosterPreview').attr('style', apyaGrantPoster.style(issuer, posterFileName));
        $('#PosterPreviewIssuer').text(issuer);
        $('#PosterPreviewName').text($('#ParamName').val() || '');
        $('#PosterStatus').text(posterFileName
            ? l('Grants:Parameters:Poster:Uploaded')
            : issuer ? l('Grants:Parameters:Poster:None', issuer) : l('Grants:Parameters:Poster:NoneNoIssuer'));
        $('#PosterRemoveBtn').toggleClass('d-none', !posterFileName);
    }

    function posterError(x, fallbackKey) {
        var body = x.responseJSON;
        return (body && body.error && body.error.message) || (typeof body === 'undefined' && x.responseText) || l(fallbackKey);
    }

    function posterRequest(handler, form) {
        return $.ajax({
            url: '?handler=' + handler + '&id=' + grantId,
            type: 'POST',
            data: form || new FormData(),
            processData: false,
            contentType: false
        });
    }

    $('#PosterUploadBtn').on('click', function () { $('#PosterFile').val('').trigger('click'); });

    $('#PosterFile').on('change', function () {
        var file = this.files && this.files[0];
        if (!file) { return; }
        if (!/^image\/(png|jpeg)$/.test(file.type)) { abp.message.warn(l('Grants:Parameters:Poster:Unsupported')); return; }
        if (file.size > POSTER_MAX_BYTES) { abp.message.warn(l('Grants:Parameters:Poster:TooLarge')); return; }

        var objectUrl = URL.createObjectURL(file);
        var img = new Image();
        img.onerror = function () {
            URL.revokeObjectURL(objectUrl);
            abp.message.warn(l('Grants:Parameters:Poster:Unsupported'));
        };
        img.onload = function () {
            URL.revokeObjectURL(objectUrl);
            if (img.naturalWidth < POSTER_MIN_W || img.naturalHeight < POSTER_MIN_H) {
                abp.message.warn(l('Grants:Parameters:Poster:TooSmall', img.naturalWidth, img.naturalHeight));
                return;
            }
            var form = new FormData();
            form.append('file', file);
            var $btn = $('#PosterUploadBtn').prop('disabled', true);
            posterRequest('UploadPoster', form).done(function (res) {
                posterFileName = res.posterFileName;
                paintPoster();
                abp.notify.success(l('Grants:Parameters:Poster:Saved'));
            }).fail(function (x) {
                abp.message.error(posterError(x, 'Grants:Parameters:Poster:Failed'));
            }).always(function () { $btn.prop('disabled', false); });
        };
        img.src = objectUrl;
    });

    $('#PosterRemoveBtn').on('click', function () {
        abp.message.confirm(l('Grants:Parameters:Poster:RemoveConfirm')).then(function (ok) {
            if (!ok) { return; }
            posterRequest('RemovePoster').done(function () {
                posterFileName = null;
                paintPoster();
                abp.notify.success(l('Grants:Parameters:Poster:Removed'));
            }).fail(function (x) {
                abp.message.error(posterError(x, 'Grants:Parameters:Poster:Failed'));
            });
        });
    });

    // Şablon listesi önce yüklenir: seçim kutusu dolmadan fill() değeri atayamaz. Tek ret dalı iki
    // adımı da kapsar — şablon listesi düşerse de kilit açılmaz (boş seçimle kayıt aşama şablonunu
    // temizlerdi). Yükleme hatası ABP penceresi değil satır içi kart (Faz 4 kararı 2). Seçenekler
    // her denemede boşaltılarak doldurulur (Tekrar dene çoğaltmasın).
    function load() {
        var $sel = $('#ParamStageTemplate');
        // İşaretlemedeki kilidi JS de kurar: Firefox form durumu geri yüklemesi (F5) açık bırakabilir.
        // fill() Kaydet'i, paintStatus Yayınla'yı yeniden açar.
        $('#ParamSaveBtn, #ParamPublishBtn').prop('disabled', true);
        return Promise.resolve(templateService.getList({ abpHandleError: false })).then(function (list) {
            stageTemplates = list || [];
            $sel.empty().append($('<option>').val('').text(l('Grants:Parameters:Process:None')));
            stageTemplates.forEach(function (t) {
                $sel.append($('<option>').val(t.id).text(t.name));
            });
            return service.get(grantId, { abpHandleError: false });
        }).then(function (dto) {
            fill(dto);
            $('#ParamLoadState').empty();
            $('.apya-param-tabs, .apya-param-panels').removeClass('d-none');
        }, function (err) {
            // Veri yokken boş editör etkileşimli kalmasın (sekmeler, "Şart ekle"); Kaydet/Yayınla zaten kilitli.
            $('.apya-param-tabs, .apya-param-panels').addClass('d-none');
            $('#ParamLoadState').html(apya.loadState.errorHtml(l('Grants:Parameters:LoadFailed'), 'js-params-retry', err));
        });
    }

    $('#ParamLoadState').on('click', '.js-params-retry', function () {
        $(this).prop('disabled', true);
        load();
    });

    load();
});
