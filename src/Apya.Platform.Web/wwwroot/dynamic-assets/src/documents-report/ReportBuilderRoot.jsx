import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Button, EmptyState, SkeletonList } from '../components/ui';
import { DocsPageHeader, ProcessRibbon } from '../components/documents';
import { abpAuth } from '../deliveries/api';
import { canTransfer } from '../lib/transfer';
import {
  SECTION_LABEL, abpAppPath, abpNotify, createTemplate, deleteTemplate,
  duplicateTemplate, exportTemplateUrl, getProjects, getTemplates, importTemplate, updateSections,
} from './api';
import { ensureDraftPackage } from './draftPackage';
import { PreviewTab } from './PreviewTab';
import { DistributionTab } from './DistributionTab';
import { TemplatePicker } from './TemplatePicker';

/**
 * Rapor derleyici — Bölümler / Önizleme / Dağıtım.
 *
 * Sol kolon şablon listesi, sağ kolon seçilen sekmenin içeriği. Şablon seçimi
 * üç sekmede de ORTAK: kullanıcı bölümü açıp hemen önizleyebilmeli, sekme
 * değiştirmek seçimi sıfırlamamalı.
 */

const cn = (...c) => c.filter(Boolean).join(' ');

const TABS = [
  { key: 'sections', label: 'Bölümler' },
  { key: 'preview', label: 'Önizleme' },
  { key: 'distribution', label: 'Dağıtım' },
];

function SectionRow({ section, onToggle, onMove, isFirst, isLast, busy, readOnly }) {
  const label = SECTION_LABEL[section.sectionKey] ?? `Bölüm ${section.sectionKey}`;

  return (
    <div className="apya-doc-check-row" style={{ gridTemplateColumns: '34px minmax(0,1fr) auto auto' }}>
      <input
        type="checkbox"
        checked={section.isEnabled}
        disabled={busy || readOnly || !section.isAvailable}
        onChange={(e) => onToggle(section.id, e.target.checked)}
        aria-label={`${label} bölümünü aç/kapa`}
      />

      <span style={{ minWidth: 0 }}>
        <span className="d-block text-truncate"
          style={{ fontSize: 12.5, opacity: section.isAvailable ? 1 : 0.55 }}>
          {label}
        </span>
        {!section.isAvailable && (
          <span style={{ fontSize: 10.5, color: 'var(--apya-text-tertiary)' }}>
            verisi henüz yok — açılamaz
          </span>
        )}
      </span>

      <span className="apya-numeric" style={{ fontSize: 11, color: 'var(--apya-text-tertiary)' }}>
        {section.order}
      </span>

      <span className="d-flex gap-1">
        <button type="button" className="apya-doc-linkbtn" disabled={busy || readOnly || isFirst}
          onClick={() => onMove(section.id, -1)} aria-label="Yukarı taşı">↑</button>
        <button type="button" className="apya-doc-linkbtn" disabled={busy || readOnly || isLast}
          onClick={() => onMove(section.id, +1)} aria-label="Aşağı taşı">↓</button>
      </span>
    </div>
  );
}

export function ReportBuilderRoot() {
  const params = new URLSearchParams(window.location.search);

  const [templates, setTemplates] = useState([]);
  const [projects, setProjects] = useState([]);
  const [selectedId, setSelectedId] = useState(null);
  // GUID'i küçük harfe indiriyoruz: Razor menüsünden gelen bağlantı BÜYÜK harfli
  // ("...?projectId=3A2326E2-..."), sunucu ise küçük harfli döner. Eşleşmeyince
  // <select> hiçbir seçeneği seçili gösteremiyordu.
  const [projectId, setProjectId] = useState((params.get('projectId') || '').toLowerCase());
  const [tab, setTab] = useState('sections');
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  // Alt akışta hangi düğmenin çalıştığı: 'save' | 'deliver' | null.
  const [flowBusy, setFlowBusy] = useState(null);
  const projectSelectRef = useRef(null);

  const canGenerate = abpAuth('Platform.Documents.GenerateReports');

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [t, p] = await Promise.all([getTemplates(), getProjects()]);
      setTemplates(t ?? []);
      setProjects(p ?? []);
      setSelectedId((prev) => prev ?? (t?.[0]?.id ?? null));
    } catch (e) {
      abpNotify('error', 'Şablonlar yüklenemedi.');
      console.error('[ReportBuilder] load', e);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  const selected = useMemo(
    () => templates.find((t) => t.id === selectedId) ?? null,
    [templates, selectedId],
  );

  // Bölümler yalnız şablonun SAHİBİ bağlamında değişir: ortak (host) şablonu bütün kiracılar
  // paylaşır, kiracı onu kopyalayıp kopyasını düzenler. Sunucu da aynı kuralı uygular.
  const canEditSections = selected
    ? (selected.tenantId ?? null) === (window.abp?.currentTenant?.id ?? null)
    : false;

  const orderedSections = useMemo(
    () => (selected ? [...selected.sections].sort((a, b) => a.order - b.order) : []),
    [selected],
  );

  /** Bölüm değişikliklerini tek çağrıda gönderir — sunucu sırayı normalize eder. */
  const persistSections = async (sections) => {
    if (!selected || !canEditSections) return;
    setBusy(true);
    try {
      const updated = await updateSections({
        templateId: selected.id,
        sections: sections.map((s, i) => ({ sectionId: s.id, order: i + 1, isEnabled: s.isEnabled })),
      });
      setTemplates((prev) => prev.map((t) => (t.id === updated.id ? updated : t)));
    } catch (e) {
      abpNotify('error', 'Bölümler kaydedilemedi.');
      console.error('[ReportBuilder] persistSections', e);
    } finally {
      setBusy(false);
    }
  };

  const handleToggle = (sectionId, isEnabled) =>
    persistSections(orderedSections.map((s) => (s.id === sectionId ? { ...s, isEnabled } : s)));

  const handleMove = (sectionId, delta) => {
    const list = [...orderedSections];
    const i = list.findIndex((s) => s.id === sectionId);
    const j = i + delta;
    if (i < 0 || j < 0 || j >= list.length) return;
    [list[i], list[j]] = [list[j], list[i]];
    persistSections(list);
  };

  const handleCreate = async () => {
    const name = window.prompt('Şablon adı:');
    if (!name) return;

    setBusy(true);
    try {
      const created = await createTemplate({ name, recipient: 1, issuer: null, order: templates.length + 1 });
      await load();
      setSelectedId(created.id);
    } catch (e) {
      abpNotify('error', 'Şablon oluşturulamadı.');
    } finally {
      setBusy(false);
    }
  };

  const handleDuplicate = async (id) => {
    setBusy(true);
    try {
      const copy = await duplicateTemplate(id);
      await load();
      setSelectedId(copy.id);
    } catch (e) {
      abpNotify('error', 'Şablon kopyalanamadı.');
    } finally {
      setBusy(false);
    }
  };

  /* Başka hesaptan/ortamdan indirilmiş şablon .json'u YENİ şablon olarak açılır. */
  const importInputRef = useRef(null);
  const handleImport = async (file) => {
    if (!file) return;
    setBusy(true);
    try {
      const result = await importTemplate(file);
      if (result.ok) {
        abpNotify('success', result.message);
        await load();
        setSelectedId(result.id);
      } else {
        abpNotify('error', result.message);
      }
    } catch (e) {
      abpNotify('error', 'Dosya işlenemedi. Lütfen tekrar deneyin.');
    } finally {
      setBusy(false);
      if (importInputRef.current) importInputRef.current.value = '';
    }
  };

  const handleDelete = async (id) => {
    if (!window.confirm('Bu şablon silinsin mi? Üretilmiş paketler etkilenmez.')) return;
    setBusy(true);
    try {
      await deleteTemplate(id);
      setSelectedId(null);
      await load();
    } catch (e) {
      abpNotify('error', 'Şablon silinemedi.');
    } finally {
      setBusy(false);
    }
  };

  /* --- Alt akış: Taslak kaydet | Önizle | Üret ve teslime geç ---
     Taslak = seçili şablona bağlı TASLAK teslim paketi (bkz. draftPackage.js).
     Asıl üretim Teslim adımında, üretim öncesi kontrolden geçerek yapılır. */
  const deliveriesHref = (packageId) => `${abpAppPath()}Documents/Deliveries?projectId=${projectId}`
    + (packageId ? `&packageId=${packageId}` : '');

  const saveDraft = async ({ silent = false } = {}) => {
    setFlowBusy(silent ? 'deliver' : 'save');
    try {
      const { pkg, created } = await ensureDraftPackage({ projectId, template: selected });
      if (!silent) {
        abpNotify(created ? 'success' : 'info', created
          ? `Taslak kaydedildi: ${pkg.name}`
          : `Bu şablonun taslağı zaten kayıtlı: ${pkg.name}`);
      }
      return pkg;
    } catch (e) {
      abpNotify('error', 'Taslak kaydedilemedi.');
      console.error('[ReportBuilder] saveDraft', e);
      return null;
    } finally {
      setFlowBusy(null);
    }
  };

  const produceAndDeliver = async () => {
    // Paket açma yetkisi olmayan kullanıcı Teslim ekranına yalnız bakmaya gider.
    if (!canGenerate || !selected) {
      window.location.assign(deliveriesHref(null));
      return;
    }

    const pkg = await saveDraft({ silent: true });
    if (pkg) window.location.assign(deliveriesHref(pkg.id));
  };

  /** Boş durumdaki "Proje seç": başlıktaki seçiciye götürür, destekleyen tarayıcıda açar. */
  const focusProjectPicker = () => {
    const select = projectSelectRef.current;
    if (!select) return;
    select.focus();
    try {
      select.showPicker?.();
    } catch {
      // showPicker desteklenmiyorsa odak yeterli.
    }
  };

  if (loading) return <div className="p-4"><SkeletonList rows={8} /></div>;

  return (
    <div className="apya-fade-in px-4 py-4 sm:px-7 sm:py-7 mx-auto" style={{ maxWidth: 1560 }}>
      {/* Buton kuralı: bu ekranın birincil düğmesi alt akış şeridindeki
          "Üret ve teslime geç"; başlık yalnız proje seçiciyi ve ⋯ menüsünü taşır. */}
      <DocsPageHeader
        title="Rapor derleyici"
        description="Şablonun bölümlerini seç, önizle, alıcıya dağıt"
        aside={(
          <select
            ref={projectSelectRef}
            className="apya-doc-select"
            value={projectId}
            onChange={(e) => setProjectId(e.target.value)}
            aria-label="Proje bağlamı"
          >
            <option value="">Proje seçin…</option>
            {projects.map((p) => (
              <option key={p.id} value={p.id}>{p.code ? `${p.code} · ${p.name}` : p.name}</option>
            ))}
          </select>
        )}
        menuItems={[
          { key: 'new-template', label: 'Yeni şablon', icon: 'fa-plus', disabled: busy, onSelect: handleCreate },
          ...(canGenerate && canTransfer('import') ? [{
            key: 'import-template', label: 'Şablonu içe aktar (JSON)', icon: 'fa-file-import', disabled: busy,
            onSelect: () => importInputRef.current?.click(),
          }] : []),
        ]}
      />
      <input ref={importInputRef} type="file" accept=".json,application/json" className="d-none" aria-hidden="true"
        tabIndex={-1} data-testid="template-import-input" onChange={(e) => handleImport(e.target.files?.[0])} />

      <ProcessRibbon active="report" projectId={projectId || null} />

      <div className="apya-doc-tabs mb-3" role="tablist">
        {TABS.map((t) => (
          <button
            key={t.key}
            type="button"
            role="tab"
            aria-selected={tab === t.key}
            className={cn('apya-doc-tab', tab === t.key && 'is-active')}
            onClick={() => setTab(t.key)}
          >
            {t.label}
          </button>
        ))}
      </div>

      <div className="apya-doc-subflow">
        <span className="apya-doc-subflow-text">
          {projectId
            ? 'Bu ekranda: bölümleri seç ve sırala → önizle → üret. Ürettiğin rapor Teslim adımına geçer.'
            : 'Önce yukarıdan bir proje seçin — taslak ve teslim proje bağlamında çalışır.'}
        </span>
        <div className="apya-doc-subflow-actions" role="group" aria-label="Rapor akışı">
          {canGenerate && (
            <Button
              variant="secondary"
              size="sm"
              isLoading={flowBusy === 'save'}
              disabled={!projectId || !selected || flowBusy !== null}
              onClick={() => saveDraft()}
            >
              Taslak kaydet
            </Button>
          )}
          <Button variant="secondary" size="sm" disabled={tab === 'preview'} onClick={() => setTab('preview')}>
            Önizle
          </Button>
          <Button
            variant="primary"
            size="sm"
            isLoading={flowBusy === 'deliver'}
            disabled={!projectId || flowBusy !== null}
            trailingIcon={<i className="fa fa-arrow-right" aria-hidden="true" />}
            onClick={produceAndDeliver}
          >
            {canGenerate ? 'Üret ve teslime geç' : 'Teslime geç'}
          </Button>
        </div>
      </div>

      <div className="apya-doc-reportgrid">
        {/* Sol: şablonlar — aranabilir, kuruma göre gruplu */}
        <TemplatePicker templates={templates} selectedId={selectedId} onSelect={setSelectedId} />

        {/* Sağ: sekme içeriği */}
        {tab === 'sections' && (
          <div className="apya-doc-check-card">
            {!selected ? (
              <EmptyState icon={<i className="fa fa-list-check" />} title="Şablon seçin"
                description="Soldan bir şablon seçerek bölümlerini düzenleyin." />
            ) : (
              <>
                <div className="apya-doc-check-head">
                  <span style={{ fontSize: 13.5, fontWeight: 600 }}>{selected.name}</span>
                  <span className="d-flex gap-2">
                    <button type="button" className="apya-doc-linkbtn" disabled={busy}
                      onClick={() => handleDuplicate(selected.id)}>Kopyala</button>
                    {canTransfer('export') && (
                      <a className="apya-doc-linkbtn" href={exportTemplateUrl(selected.id)} download
                        title="Şablonun künyesini ve bölüm düzenini .json olarak indir">JSON</a>
                    )}
                    {!selected.isSystem && (
                      <button type="button" className="apya-doc-linkbtn" disabled={busy}
                        onClick={() => handleDelete(selected.id)}>Sil</button>
                    )}
                  </span>
                </div>

                {!canEditSections ? (
                  <div style={{ fontSize: 11.5, color: 'var(--apya-text-tertiary)', marginBottom: 6 }}>
                    Sistem şablonu tüm kiracılarda paylaşılır; bölümleri ve künyesi buradan değiştirilemez.
                    Kendinize uyarlamak için <strong>Kopyala</strong>'yı kullanın.
                  </div>
                ) : selected.isSystem && (
                  <div style={{ fontSize: 11.5, color: 'var(--apya-text-tertiary)', marginBottom: 6 }}>
                    Sistem şablonu tüm kiracılarda paylaşılır; künyesi düzenlenemez.
                    Burada yaptığınız bölüm değişikliği bütün kiracıların raporuna yansır.
                  </div>
                )}

                {orderedSections.map((s, i) => (
                  <SectionRow
                    key={s.id}
                    section={s}
                    busy={busy}
                    readOnly={!canEditSections}
                    isFirst={i === 0}
                    isLast={i === orderedSections.length - 1}
                    onToggle={handleToggle}
                    onMove={handleMove}
                  />
                ))}
              </>
            )}
          </div>
        )}

        {tab === 'preview' && (
          <PreviewTab projectId={projectId} template={selected} onPickProject={focusProjectPicker} />
        )}

        {tab === 'distribution' && (
          <DistributionTab projectId={projectId} onPickProject={focusProjectPicker} />
        )}
      </div>
    </div>
  );
}
