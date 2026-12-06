import React, { useCallback, useEffect, useMemo, useRef, useState, Suspense } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { Dialog, DialogContent, Skeleton, Button, EmptyState, RetryButton, UnsavedChangesDialog } from '../../components/ui';
import { TaskDetailHeaderV3 } from './components/TaskDetailHeaderV3';
import { TaskMetadataGridV3 } from './components/TaskMetadataGridV3';
import { TaskFeatureNavbarV3 } from './components/TaskFeatureNavbarV3';
import { TaskFeatureRailV3 } from './components/TaskFeatureRailV3';
import { TaskSidePanelV3 } from './components/TaskSidePanelV3';
import { TaskGeneralTabV3 } from './components/TaskGeneralTabV3';
import { TaskDetailFooterV3 } from './components/TaskDetailFooterV3';
import { TaskUnbuiltTabV3 } from './components/TaskUnbuiltTabV3';
import { TaskTransferDialogV3 } from './components/TaskTransferDialogV3';
import { SubtaskSheetV3 } from './components/SubtaskSheetV3';
import { getPickerEntries, getVisibleTabs, TASK_FEATURE_REGISTRY } from '../TaskFeatureRegistry';
import { isUnbuilt } from './featureCatalogV3';
import { useTabOrder } from './hooks/useTabOrder';
import { useTaskDetail, isGranted } from '../hooks/useTaskDetail';
import { getTaskPermissions } from '../taskPermissions';
import { useDirtyGuard } from '../../lib/feedback/useDirtyGuard';
import { useTaskUrlSync, clearTaskUrl } from '../hooks/useTaskUrlSync';
import { usePageTitle } from '../hooks/usePageTitle';
import { useElementWidth, isGeneralStacked } from '../hooks/useElementWidth';
import { useTaskForm } from '../hooks/useTaskForm';
import { useTaskChecklist } from '../hooks/useTaskChecklist';
import { useAssigneeOptions } from '../hooks/useAssigneeOptions';
import { useProjectOptions } from '../hooks/useProjectOptions';
import { useBoardColumns } from '../hooks/useBoardColumns';
import { useTaskFeatures } from '../hooks/useTaskFeatures';
import { taskDetailStore } from '../taskDetailStore';
import { isTaskDerivedQuery } from '../../lib/api/dataChanged';
import { errorMessage, notifyError } from '../../lib/api/abpErrors';
import { t } from '../../lib/i18n';

const FULLSCREEN_KEY = 'apya.taskDetail.fullscreen';

const notify = {
    ok:   (m) => window?.abp?.notify?.success?.(m),
    info: (m) => window?.abp?.notify?.info?.(m),
    err:  (m) => window?.abp?.notify?.error?.(m),
};

/** Proje adından kod türetir (CreateProjectDto.Code zorunlu). */
function projectCodeFrom(name) {
    const slug = name
        .toLocaleUpperCase('tr-TR')
        .replace(/[^A-Z0-9]+/g, '-')
        .replace(/^-|-$/g, '')
        .slice(0, 40);
    return slug || `PRJ-${Date.now().toString().slice(-6)}`;
}

/** Oturumdaki kullanıcının görünen adı: ad + soyad (baş harf "YB"; yalnız ad "YA" veriyordu). */
function currentUserDisplayName() {
    const u = window?.abp?.currentUser;
    const full = [u?.name, u?.surName].filter((s) => s && String(s).trim()).join(' ').trim();
    return full || u?.userName || 'Ben';
}

export function TaskDetailRootV3({ taskId, presentation = 'modal', onClose, switchToTask }) {
    const [currentTaskId, setCurrentTaskId] = useState(taskId);
    /* isLoading DEĞİL isPending: kalıcılaştırılmış önbellek geri yüklenirken
       (PersistQueryClientProvider'ın `isRestoring` penceresi) TanStack sorguyu
       `fetchStatus:'idle'` gösterir → isLoading FALSE olur ama `task` hâlâ
       undefined'dır. Gövde o karede undefined görevle mount olurdu; önbellek
       dolu geldiği için (modalın ikinci açılışı) ardından iskelet aşaması hiç
       yaşanmaz, remount olmaz ve mount anında değerini yakalayan çocuklar
       (RichTextEditorV3'ün contentEditable'ı) sonsuza kadar BOŞ kalırdı. */
    const { data: task, isPending, isError, error, refetch } = useTaskDetail(currentTaskId);
    const queryClient = useQueryClient();
    const guard = useDirtyGuard();
    const form = useTaskForm(task);
    const assignees = useAssigneeOptions();
    const projects = useProjectOptions();
    /* Durum menüsü KAYITLI projenin kolonlarını gösterir: proje formda değiştirildiyse
       eski projenin kolonları geçersiz (sunucu o kayıtta kolon bağını zaten düşürür),
       seçenekler dört temel duruma döner. */
    const boardColumns = useBoardColumns(
        task?.projectId && form.values.projectId === task.projectId ? task.projectId : null);
    const features = useTaskFeatures(currentTaskId);
    const checklist = useTaskChecklist(currentTaskId);

    const [activeTabCode, setActiveTabCode] = useState('general');
    const [isSaving, setIsSaving] = useState(false);
    const [justSaved, setJustSaved] = useState(false);
    /* "Kaydet ve çık" düştü: pencere açık kalır, kullanıcı atabilir ya da düzenlemeye döner (TSK-04). */
    const [closeSaveFailed, setCloseSaveFailed] = useState(false);
    const [transfer, setTransfer] = useState(null);   // { mode } | null
    const [openSubtaskId, setOpenSubtaskId] = useState(null);
    const [isFavorite, setIsFavorite] = useState(false);
    const [isWatched, setIsWatched] = useState(false);
    const [fullscreen, setFullscreen] = useState(() => {
        try { return localStorage.getItem(FULLSCREEN_KEY) === 'true'; } catch { return false; }
    });

    /* Sayfa sunumunda ?task= EKLENMEZ: pushState fazladan bir geçmiş adımı açıyor, onClose
       (history.back) o adıma inip kullanıcıyı sayfada bırakıyordu — "Vazgeç", "Değişiklikleri
       at" ve "Kaydet ve çık" ilk basışta çıkarmıyordu (canlıda ölçüldü). */
    useTaskUrlSync(presentation === 'page' ? null : currentTaskId);
    usePageTitle(presentation === 'page' ? task?.title : null);
    /* QA-47: Genel sekmesinin kırılımı viewport'a değil KABA bakar. Sayfa kipinde görev, uygulama
       kenar çubuğu ve özellik rayının yanında ~580px'lik kapta yaşıyor: 1280px ekranda "geniş"
       sanılıp açıklama ve yorumlar 330px'lik Detaylar panelinin yanında 129px'e sıkışıyordu. */
    const [generalRef, generalWidth] = useElementWidth();
    const stackGeneral = isGeneralStacked(generalWidth);

    /* Sunucudan gelen favori/takip durumunu bir kez yerel state'e al — düğmeler
       optimistik çalışıyor, her refetch'te kullanıcının tıklaması geri alınmasın. */
    const [syncedTaskId, setSyncedTaskId] = useState(null);
    if (task?.id && task.id !== syncedTaskId) {
        setSyncedTaskId(task.id);
        setIsFavorite(Boolean(task.isFavorite));
        setIsWatched(Boolean(task.isWatched));
    }

    useEffect(() => {
        if (form.isDirty) guard.markDirty(); else guard.markClean();
    });

    /* STA-19 — adada yazma olduysa kapanışta liste/kanban tazelensin, olmadıysa
       tazelenmesin. Yazmanın ortak izi ardından gelen invalidateQueries; MutationCache
       'added' useMutation'lı hook yazmalarını istek BAŞLARKEN yakalar (modal istek
       uçuştayken kapatılsa bile). Kök işleyicileri ayrıca açıkça markChanged çağırır.
       Görev türevi (pano/takvim) sorgular sayılmaz: ortak oturum önbelleği bu istemciye
       de geri yüklenir ve QueryProvider'ın veri-değişti damgası onları geçersizler
       (invalidateOlderThanLastChange) — yazma değil; modal bu anahtarları hiç yazmaz. */
    useEffect(() => {
        const offQ = queryClient.getQueryCache().subscribe((e) => {
            if (e.type === 'updated' && e.action?.type === 'invalidate'
                && !isTaskDerivedQuery(e.query.queryKey)) taskDetailStore.markChanged();
        });
        const offM = queryClient.getMutationCache().subscribe((e) => {
            if (e.type === 'added') taskDetailStore.markChanged();
        });
        return () => { offQ(); offM(); };
    }, [queryClient]);

    const closeNow = useCallback(() => { clearTaskUrl(); onClose?.(); }, [onClose]);
    /* Kirliyken guard "kaydedilmemiş değişiklik" penceresini açar (aşağıda `overlays`). */
    const requestClose = useCallback(() => {
        if (isSaving) return;
        setCloseSaveFailed(false);
        guard.requestClose(closeNow);
    }, [guard, closeNow, isSaving]);

    /* Başka göreve geçiş (Çoğalt, alt görev "Tam detayda aç") de aynı kapıdan: kirli form
       uyarısız sıfırlanmasın. */
    const switchTask = (id) => {
        setCloseSaveFailed(false);
        guard.requestClose(() => (switchToTask ?? setCurrentTaskId)(id));
    };

    const toggleFullscreen = useCallback(() => {
        setFullscreen((prev) => {
            const next = !prev;
            try { localStorage.setItem(FULLSCREEN_KEY, String(next)); } catch { /* quota */ }
            return next;
        });
    }, []);

    /* ─── Sekmeler ─── */
    const visibleTabs = useMemo(
        () => getVisibleTabs(features.assignedCodes),
        [features.assignedCodes],
    );
    const tabOrder = useTabOrder(visibleTabs);

    /* "＋" düz liste menüsünün içeriği (FeaturePickerV3 modalının yerine).
       Menü kendi açık/kapalı durumunu yönetir (Radix); root yalnız veriyi ve
       seçim davranışını verir: ekli olana geç, olmayanı ekle (+geç). */
    const pickerEntries = useMemo(
        () => getPickerEntries(features.assignedCodes),
        [features.assignedCodes],
    );
    const handlePickFeature = (code, isAssigned) => {
        if (isAssigned) { setActiveTabCode(code); return; }
        handleAddFeature(code);
    };

    const counts = useMemo(() => ({
        subtasks:     task?.subTasks?.length ?? 0,
        files:        task?.attachments?.length ?? 0,
        dependencies: task?.predecessorIds?.length ?? 0,
        comments:     task?.comments?.length ?? 0,
        checklist:    checklist.items?.length ?? 0,
    }), [task, checklist.items]);

    const activeTabDef = TASK_FEATURE_REGISTRY.find((t) => t.code === activeTabCode);

    /* ─── İlerleme (kontrol listesi tamamlanma oranı) ─── */
    const clItems = checklist.items ?? [];
    const clDone = clItems.filter((c) => c.isDone).length;
    const progressPercent = clItems.length ? Math.round((clDone / clItems.length) * 100) : 0;

    /* ─── Doğrulama ─── Hata ilgili alanın altında gösterilir (başlık, başlangıç, son tarih);
       odak hatalı ilk alana verilir — yalnız bildirim çıkınca neyin yanlış olduğu anlaşılmıyordu. */
    const bodyRef = useRef(null);
    const [invalidTick, setInvalidTick] = useState(0);
    const validateForSave = () => {
        if (form.validate()) return true;
        notify.err(t('Tasks:Detail:Validation:Summary', 'Kaydedilemedi: işaretli alanları düzeltin.'));
        setInvalidTick((n) => n + 1);
        return false;
    };
    useEffect(() => {
        if (!invalidTick) return;
        const el = bodyRef.current?.querySelector('[aria-invalid="true"]');
        el?.focus();
        el?.scrollIntoView?.({ block: 'nearest' });
    }, [invalidTick]);

    /* ─── Kaydet ─── */
    const doSave = useCallback(async () => {
        if (!validateForSave()) return false;
        setIsSaving(true);
        try {
            const sent = form.values;
            const saved = await Promise.resolve(window.apya.platform.tasks.task.update(currentTaskId, form.toUpdateDto()));
            await queryClient.invalidateQueries({ queryKey: ['task-detail', currentTaskId] });
            /* Sunucunun normalize ettiği değerleri (etiket yazımı/sırası) forma işle;
               yoksa başarılı kayıttan sonra form sebepsiz "kirli" kalır. Birincil kaynak
               yeniden çekilen kayıt (GetAsync'in etiket sırası 'initial' ile birebir),
               çekme başarısızsa UpdateAsync'in döndürdüğü TaskDto. */
            const st = queryClient.getQueryState(['task-detail', currentTaskId]);
            form.commitSaved(sent, st?.status === 'success' ? st.data : saved);
            taskDetailStore.emitResult();
            setJustSaved(true);
            setTimeout(() => setJustSaved(false), 2000);
            notify.ok('Görev başarıyla güncellendi.');
            return true;
        } catch (err) {
            notifyError(err, 'Kaydedilemedi.');
            return false;
        } finally {
            setIsSaving(false);
        }
    }, [currentTaskId, form, queryClient]);

    /* ─── "Kaydedilmemiş değişiklik" penceresi ─── */
    const handleStay = () => {
        setCloseSaveFailed(false);
        guard.resolvePendingClose('stay');
    };
    const handleDiscard = () => {
        setCloseSaveFailed(false);
        form.reset();
        guard.resolvePendingClose('discard');
    };
    const handleSaveAndClose = async () => {
        setCloseSaveFailed(false);
        if (!validateForSave()) {
            /* Kullanıcı alanı düzeltsin: pencere kapanır, odak hatalı alana gider. */
            guard.resolvePendingClose('stay');
            return;
        }
        /* Kayıt düşerse hata ABP penceresinde (notifyError); bu pencere altta AÇIK kalır. */
        const ok = await doSave();
        if (ok) guard.resolvePendingClose('saved');
        else setCloseSaveFailed(true);
    };

    /* ─── Klavye: Ctrl/⌘+S kaydeder, Esc katman katman kapatır ─── */
    useEffect(() => {
        const onKey = (e) => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
                e.preventDefault();
                if (form.isDirty && !isSaving && !guard.pendingClose) doSave();
                return;
            }
            if (e.key !== 'Escape') return;
            /* Sıra: önce üstteki overlay. Alt görev paneli ve "＋" menüsü
               (Radix Popover) kendi Esc'lerini dinliyor, modalın Esc'ini Radix
               yönetiyor — burada yalnız aradaki transfer katmanı. */
            if (transfer) { e.stopPropagation(); setTransfer(null); }
        };
        window.addEventListener('keydown', onKey);
        return () => window.removeEventListener('keydown', onKey);
    }, [doSave, form.isDirty, isSaving, transfer, guard.pendingClose]);

    /* ─── ⋯ menüsü eylemleri ───
       Her yazma taskDetailStore.markChanged()'i İLK await'ten ÖNCE çağırır: istek
       uçuştayken modal kapatılsa da kanban/liste tazelenir. Başarısız yazmada en kötü
       sonuç fazladan bir yenileme. */
    const svc = () => window?.apya?.platform?.tasks?.task;

    const handleToggleFavorite = async () => {
        const next = !isFavorite;
        setIsFavorite(next);
        taskDetailStore.markChanged();
        try {
            await Promise.resolve(svc()?.toggleFavorite(currentTaskId));
        } catch (err) {
            setIsFavorite(!next);
            notifyError(err, 'Favori güncellenemedi.');
        }
    };

    /**
     * PDF olarak dışa aktar — sunucu QuestPDF ile üretir (ReportExporter.TaskDetailToPdf),
     * handler: /Tasks/Detail/{id}?handler=Pdf. İndirme XHR ile DEĞİL, gizli bir <a>
     * ile tetikleniyor: dosyayı belleğe almadan tarayıcının kendi indirme akışını
     * kullanır ve oturum çerezi doğal olarak gider.
     */
    const handleExportPdf = () => {
        if (!currentTaskId) return;
        const a = document.createElement('a');
        a.href = `/Tasks/Detail/${currentTaskId}?handler=Pdf`;
        a.rel = 'noopener';
        document.body.appendChild(a);
        a.click();
        a.remove();
    };

    const handleToggleWatch = async () => {
        const next = !isWatched;
        setIsWatched(next);
        taskDetailStore.markChanged();
        try {
            await Promise.resolve(svc()?.toggleWatch(currentTaskId));
            notify.info(next ? 'Görev takip ediliyor.' : 'Takip bırakıldı.');
        } catch (err) {
            setIsWatched(!next);
            notifyError(err, 'Takip durumu güncellenemedi.');
        }
    };

    const handleDuplicate = async () => {
        taskDetailStore.markChanged();
        try {
            const result = await Promise.resolve(svc()?.transfer(currentTaskId, {
                mode: 2, // Copy
                targetProjectIds: task?.projectId ? [task.projectId] : [],
                include: { subtasks: true, checklist: true, comments: false, files: true, keepAssignee: true, keepLinks: true, shiftDates: false },
            }));
            await queryClient.invalidateQueries({ queryKey: ['task-detail'] });
            notify.ok('Görev çoğaltıldı.');
            const newId = result?.createdTaskIds?.[0];
            if (newId) switchTask(newId);
        } catch (err) {
            notifyError(err, 'Görev çoğaltılamadı.');
        }
    };

    /* ⋯ menüsünün durum eylemi (İptal et) Kaydet'i beklemeden yazılır. İptal görev detayından
       yapılamıyordu (QA-19): rozet menüsü İptal'i bilerek göstermiyor ("⋯ menüsünden yapılır").
       "Arşivle" (= Tamamlandı) QA-20 kararıyla kaldırıldı. */
    const applyStatusNow = async (status, okText, failText, call) => {
        taskDetailStore.markChanged();
        try {
            await Promise.resolve(call ? call() : svc()?.updateStatus(currentTaskId, status));
            await queryClient.invalidateQueries({ queryKey: ['task-detail', currentTaskId] });
            /* Rebase kullanıcının kaydetmediği durum seçimini korur; Kaydet arşivi geri
               almasın diye eylemin yazdığı alan forma işlenir (diğer düzenlemeler kalır). */
            form.setField('status', status);
            /* Kolon bağı da sunucudakine eşitlenir: kullanıcının seçtiği özel kolon
               formda kalırsa Kaydet görevi o kolonun durumuna geri çekerdi. */
            form.setField('boardColumnId',
                queryClient.getQueryData(['task-detail', currentTaskId])?.boardColumnId ?? null);
            notify.info(okText);
        } catch (err) {
            notifyError(err, failText);
        }
    };
    /* Liste ve panoyla aynı: iptal nedeni sorulur (Faz 3: zorunlu, sunucu da reddeder) ve iptal kendi
       ucundan yapılır, neden görevin geçmişine yazılır. Vazgeçilirse hiçbir şey olmaz. */
    const handleCancelTask = async () => {
        let reason = null;
        if (window.Swal) {
            const answer = await window.Swal.fire({
                title: 'Görev iptal edilsin mi?',
                input: 'text',
                inputLabel: 'İptal nedeni',
                inputAttributes: { maxlength: 256 },
                inputValidator: (value) => ((value || '').trim() ? undefined : 'İptal nedeni yazılmalı.'),
                showCancelButton: true,
                confirmButtonText: 'İptal et',
                cancelButtonText: 'Vazgeç'
            });
            if (!answer.isConfirmed) return;
            reason = (answer.value || '').trim();
        }
        await applyStatusNow(0, 'Görev iptal edildi.', 'Görev iptal edilemedi.',
            () => svc()?.cancel(currentTaskId, reason));
    };

    const handleDelete = async () => {
        if (!window.confirm('Bu görev ve tüm alt görevleri kalıcı olarak silinecek. Devam edilsin mi?')) return;
        /* closeNow() → onClose → emitResultIfChanged zinciri bayrağı görmeli. */
        taskDetailStore.markChanged();
        try {
            await Promise.resolve(svc()?.delete(currentTaskId));
            notify.info('Görev silindi.');
            guard.markClean();
            closeNow();
        } catch (err) {
            notifyError(err, 'Görev silinemedi.');
        }
    };

    /* ─── Özellik ekleme / kaldırma ─── */
    const handleAddFeature = async (code) => {
        try {
            await features.addFeature(code);
            setActiveTabCode(code);
            notify.ok('Özellik başarıyla eklendi.');
        } catch (err) {
            notifyError(err, 'Özellik eklenemedi.');
        }
    };

    const handleRemoveFeature = async (code) => {
        try {
            await features.removeFeature(code);
            setActiveTabCode('general');
            notify.info('Özellik görevden kaldırıldı.');
        } catch (err) {
            notifyError(err, 'Özellik kaldırılamadı.');
        }
    };

    /* ─── Transfer ─── */
    const handleCreateProject = async (name) => {
        /* DİKKAT: ProjectAppService'in namespace'i `Apya.Platform.Application.Projects`
           (araya "Application" giriyor), bu yüzden ABP proxy'si
           `apya.platform.application.projects.project` altında — `tasks.task` deseniyle
           simetrik DEĞİL. İkinci yol, namespace ileride düzeltilirse diye yedek. */
        const projectSvc = window?.apya?.platform?.application?.projects?.project
            ?? window?.apya?.platform?.projects?.project;
        if (!projectSvc?.create) throw new Error('Proje servisi yüklenmedi.');
        const created = await Promise.resolve(projectSvc.create({
            name, code: projectCodeFrom(name), currency: 'TRY',
        }));
        await queryClient.invalidateQueries({ queryKey: ['task-detail', 'projects-lookup'] });
        notify.ok(`“${name}” projesi oluşturuldu.`);
        return created?.id ?? created;
    };

    const handleTransferConfirm = async ({ mode, targetProjectIds, include }) => {
        taskDetailStore.markChanged();
        try {
            const result = await Promise.resolve(svc()?.transfer(currentTaskId, {
                mode: mode === 'move' ? 1 : 2,
                targetProjectIds,
                include,
            }));
            await queryClient.invalidateQueries({ queryKey: ['task-detail', currentTaskId] });
            /* Taşımada görev ilk hedefe geçer (TaskManager.TransferAsync); arşivle ile aynı gerekçe. */
            if (mode === 'move') form.setField('projectId', targetProjectIds[0]);
            const names = targetProjectIds
                .map((id) => projects.options.find((p) => p.value === id)?.label)
                .filter(Boolean);
            const copies = result?.createdTaskIds?.length ?? 0;
            notify.ok(mode === 'move'
                ? (copies
                    ? `“${names[0]}” projesine taşındı, ${copies} projeye kopyalandı.`
                    : `Görev “${names[0]}” projesine taşındı.`)
                : (copies > 1 ? `${copies} projeye kopyalandı.` : `Kopya “${names[0]}” projesinde oluşturuldu.`));
            setTransfer(null);
        } catch (err) {
            notifyError(err, 'Transfer tamamlanamadı.');
        }
    };

    /* ─── Yetki ─── Sunucudaki kuralın aynısı (TaskAppService.EnsureCanMutateTaskAsync):
       uç izni + görevin sahibi (oluşturan/atanan) ya da ekip yöneticisi. Eskiden detay
       herkese düzenlenebilir çiziliyordu; stajyer değişiklik yapıp Kaydet'te 403 alıyordu.
       Hesap ortak yardımcıda: alt görev paneli aynı kuralı alt görevin kendi kaydına uygular. */
    const { canEdit, canChangeStatus, canDelete } = getTaskPermissions(task);

    /* ─── İçerik ─── */
    const isGeneral = activeTabCode === 'general';

    /* Genel: genişse Açıklama | Yorumlar iki sütun, kayıt bilgisi sol altta şerit
       (2026-12-06 — yorumlar 15" ekranda kaydırmadan görünsün). Darsa eski tek akış +
       Detaylar kartı altta. Genişlik ölçümü (generalRef) sarmalayıcıda kalır. */
    const tabContent = isGeneral ? (
        <div ref={generalRef} className={stackGeneral ? 'grid gap-5 grid-cols-[minmax(0,1fr)]' : 'h-full min-h-0'}>
            <TaskGeneralTabV3
                task={task}
                onFieldChange={form.setField}
                descriptionValue={form.values.description}
                checklist={checklist}
                readOnly={!canEdit}
                currentUserName={currentUserDisplayName()}
                twoColumn={!stackGeneral}
                details={stackGeneral ? null : <TaskSidePanelV3 task={task} nameById={assignees.nameById} compact />}
            />
            {stackGeneral && (
                <div className="w-full grid grid-cols-[repeat(auto-fit,minmax(280px,1fr))] gap-3.5">
                    <TaskSidePanelV3 task={task} nameById={assignees.nameById} />
                </div>
            )}
        </div>
    ) : isUnbuilt(activeTabCode) ? (
        <TaskUnbuiltTabV3
            code={activeTabCode}
            onRemoveFeature={handleRemoveFeature}
            pickerEntries={pickerEntries}
            onPickFeature={handlePickFeature}
            canRemove={canEdit && !activeTabDef?.isCore}
            canAdd={canEdit}
        />
    ) : (
        <Suspense fallback={<Skeleton className="h-48 w-full" />}>
            {activeTabDef?.component ? (
                <activeTabDef.component
                    taskId={currentTaskId}
                    task={task}
                    form={form}
                    nameById={assignees.nameById}
                    onOpenSubtask={setOpenSubtaskId}
                    readOnly={!canEdit}
                />
            ) : (
                <TaskUnbuiltTabV3
                    code={activeTabCode}
                    onRemoveFeature={handleRemoveFeature}
                    pickerEntries={pickerEntries}
                    onPickFeature={handlePickFeature}
                    canRemove={canEdit && !activeTabDef?.isCore}
                    canAdd={canEdit}
                />
            )}
        </Suspense>
    );

    /* TSK-23 — görev yok (404) ya da gizli (403): "Tekrar Dene" anlamsız; ne olduğunu söyleyen durum
       + çıkış. Metinler tam sayfayla (Pages/Tasks/Detail) aynı anahtarlar. Diğer hatalar aşağıda aynen.
       Durum useTaskDetail'de isteğin jqXHR'ından hataya yazılır. "Görevlere dön" birincil küçük düğme
       (tam sayfa _EmptyState ve apya.loadState.notFoundHtml ile aynı kural); modalın "Kapat"ı ikincil. */
    const unavailableStatus = isError && (error?.status === 404 || error?.status === 403) ? error.status : null;

    const body = isPending ? (
        <div className="p-8 space-y-4">
            <Skeleton className="h-8 w-1/3" />
            <Skeleton className="h-20 w-full" />
            <Skeleton className="h-64 w-full" />
        </div>
    ) : unavailableStatus ? (
        <EmptyState
            variant={unavailableStatus === 404 ? 'error' : 'locked'}
            icon={unavailableStatus === 404 ? <i className="fa fa-magnifying-glass" /> : undefined}
            title={unavailableStatus === 404
                ? t('Tasks:Detail:NotFound:Title', 'Bu görev bulunamadı')
                : t('Tasks:Detail:Forbidden:Title', 'Bu görevi görüntüleyemezsiniz')}
            description={unavailableStatus === 404
                ? t('Tasks:Detail:NotFound:Body', 'Görev silinmiş ya da bağlantı eskimiş olabilir.')
                : errorMessage(error)}
            action={presentation === 'page' ? (
                <Button asChild size="sm">
                    <a href="/Tasks">
                        <i className="fa fa-arrow-left" aria-hidden="true" />
                        {t('Tasks:Detail:BackToList', 'Görevlere dön')}
                    </a>
                </Button>
            ) : (
                <Button variant="secondary" size="sm" onClick={requestClose}>{t('Common:Close', 'Kapat')}</Button>
            )}
        />
    ) : isError && !task ? (
        /* Yalnız İLK yükleme hatası. Görev ekrandayken düşen tazeleme (odak dönüşü, kayıt sonrası
           yeniden çekme; oturum düşünce 401) formu sökmez: yazılanlar görünür kalır, sonraki
           başarılı tazeleme forma işlenir (useTaskForm rebase). */
        <div className="p-12 text-center flex flex-col items-center gap-3">
            <i className="fa-solid fa-triangle-exclamation text-3xl text-warning" />
            <p className="text-text-secondary font-medium">Görev detayları yüklenemedi.</p>
            <RetryButton onRetry={refetch} />
        </div>
    ) : (
        <div ref={bodyRef} className="flex flex-col flex-1 min-h-0 bg-surface-base">
            <TaskDetailHeaderV3
                task={task}
                presentation={presentation}
                onClose={requestClose}
                isFullscreen={fullscreen}
                onToggleFullscreen={toggleFullscreen}
                onFieldChange={form.setField}
                statusValue={form.values.status}
                boardColumns={boardColumns}
                boardColumnValue={form.values.boardColumnId}
                titleValue={task?.title}
                titleError={form.errors.title}
                isPrivateValue={form.values.isPrivate}
                isFavorite={isFavorite}
                onToggleFavorite={handleToggleFavorite}
                isWatched={isWatched}
                onToggleWatch={handleToggleWatch}
                onDuplicate={handleDuplicate}
                onCancelTask={handleCancelTask}
                onDelete={handleDelete}
                onOpenTransfer={(mode) => setTransfer({ mode })}
                onExportPdf={handleExportPdf}
                canEdit={canEdit}
                canChangeStatus={canChangeStatus}
                canDelete={canDelete}
            />

            {/* Pencere kaydırması YALNIZ son çare (2026-12-06): ızgara + sekme çubuğu sabit,
                sekme içeriği kalan yüksekliği alıp kendi içinde kayar. Kalan yer 380px'in
                altına düşerse (çok kısa ekran) bütün gövde kayar. */}
            <div className="flex-1 min-h-0 flex flex-col overflow-y-auto custom-scrollbar">
                <TaskMetadataGridV3
                    task={task}
                    assigneeOptions={isGranted('Platform.Tasks.Assign')
                        ? assignees.options
                        /* Atama izni yoksa yalnız kendisi + mevcut sorumlu (sunucu başkasını atamayı reddeder). */
                        : assignees.options.filter((o) => o.value === window?.abp?.currentUser?.id
                            || o.value === task?.assigneeId)}
                    projectOptions={projects.options}
                    onFieldChange={form.setField}
                    statusValue={form.values.status}
                    priorityValue={form.values.priority}
                    assigneeValue={form.values.assigneeId}
                    projectValue={form.values.projectId}
                    dueDateValue={form.values.dueDate}
                    startDateValue={form.values.startDate}
                    startDateError={form.errors.startDate}
                    dueDateError={form.errors.dueDate}
                    tagsValue={form.values.tagNames}
                    progressPercent={progressPercent}
                    progressNote={`${clDone}/${clItems.length} madde`}
                    onOpenTransfer={(mode) => setTransfer({ mode })}
                    readOnly={!canEdit}
                />

                <div className="flex flex-1 min-h-[380px] items-stretch min-w-0">
                    {presentation === 'page' && (
                        <TaskFeatureRailV3
                            activeTab={activeTabCode}
                            onTabChange={setActiveTabCode}
                            orderedTabs={tabOrder.orderedTabs}
                            draggingCode={tabOrder.draggingCode}
                            onDragStart={tabOrder.handleDragStart}
                            onDragEnd={tabOrder.handleDragEnd}
                            onReorderTo={tabOrder.reorderTo}
                            onReorderDrop={() => notify.info('Sekme sırası güncellendi.')}
                            pickerEntries={pickerEntries}
                            onPickFeature={handlePickFeature}
                            counts={counts}
                            canAdd={canEdit}
                        />
                    )}

                    <div className="flex flex-col min-w-0 min-h-0 flex-1">
                        {/* Tam sayfada üst çubuk gizlenir, yerini sol ray alır — ama
                            ≤860px'te ray gizlendiği için çubuk geri gelir. */}
                        <div className={presentation === 'page' ? 'gte-861:hidden' : ''}>
                            <TaskFeatureNavbarV3
                                activeTab={activeTabCode}
                                onTabChange={setActiveTabCode}
                                orderedTabs={tabOrder.orderedTabs}
                                draggingCode={tabOrder.draggingCode}
                                onDragStart={tabOrder.handleDragStart}
                                onDragEnd={tabOrder.handleDragEnd}
                                onReorderTo={tabOrder.reorderTo}
                                onReorderDrop={() => notify.info('Sekme sırası güncellendi.')}
                                pickerEntries={pickerEntries}
                                onPickFeature={handlePickFeature}
                                counts={counts}
                                isDirty={form.isDirty}
                                canAdd={canEdit}
                            />
                        </div>

                        <div className="flex-1 min-h-0 overflow-y-auto custom-scrollbar px-6 py-4 lt-860:px-4 bg-surface-raised">
                            {tabContent}
                        </div>
                    </div>
                </div>
            </div>

            <TaskDetailFooterV3
                lastSavedAt={task?.lastModificationTime}
                isDirty={form.isDirty}
                isSaving={isSaving}
                justSaved={justSaved}
                onCancel={requestClose}
                onSave={doSave}
                sticky={presentation === 'page'}
            />
        </div>
    );

    const overlays = (
        <>
            <TaskTransferDialogV3
                open={Boolean(transfer)}
                mode={transfer?.mode ?? 'move'}
                onClose={() => setTransfer(null)}
                onConfirm={handleTransferConfirm}
                projectOptions={projects.options}
                currentProjectId={form.values.projectId}
                counts={counts}
                onCreateProject={handleCreateProject}
            />
            {openSubtaskId && (
                <SubtaskSheetV3
                    subtaskId={openSubtaskId}
                    parentCode={task?.code}
                    onClose={() => setOpenSubtaskId(null)}
                    onOpenFull={(id) => { setOpenSubtaskId(null); switchTask(id); }}
                    onDeleted={() => queryClient.invalidateQueries({ queryKey: ['task-detail', currentTaskId] })}
                    currentUserName={currentUserDisplayName()}
                />
            )}
            {/* İki sunumda da (modal: görev penceresinin üstünde iç içe katman; sayfa: tek başına). */}
            <UnsavedChangesDialog
                open={guard.pendingClose}
                isSaving={isSaving}
                errorText={closeSaveFailed
                    ? t('Common:Unsaved:SaveFailed', 'Kaydedilemedi. Düzenlemeye dönebilir ya da değişiklikleri atabilirsiniz.')
                    : undefined}
                onStay={handleStay}
                onDiscard={handleDiscard}
                onSave={handleSaveAndClose}
            />
        </>
    );

    if (presentation === 'page') {
        return (
            <>
                <div className="flex flex-col w-full min-h-[calc(100vh-54px)] border-y border-subtle bg-surface-base">
                    {body}
                </div>
                {overlays}
            </>
        );
    }

    return (
        <>
            <Dialog open onOpenChange={(next) => { if (!next) requestClose(); }}>
                <DialogContent
                    title={task?.title ? `Görev Detayı: ${task.title}` : 'Görev Detayı'}
                    fullscreen={fullscreen}
                    /* short:h-[100svh] — yatay telefonda başlık+metadata+sekme
                       çubuğu+footer zaten ~220px yer kapladığı için %88'lik pay
                       içeriğe avuç içi kadar alan bırakıyordu; kısa viewport'ta
                       panel tüm yüksekliği alsın. */
                    className={fullscreen
                        ? 'p-0 rounded-xl border border-default shadow-xl short:h-[100svh]'
                        : 'w-[min(96vw,1180px)] h-[min(calc(100svh-24px),1000px)] max-w-none p-0 rounded-[18px] border border-default shadow-xl short:h-[100svh]'}
                    /* Transfer diyaloğu / alt görev paneli createPortal ile body'ye
                       basılıyor; Radix'in dismissable-layer yığınında olmadıkları için
                       içlerindeki HER tıklama "dışarı tıklama" sayılıp ana modalı kapatıyordu
                       (alt görev panelinde "Tamam"a basmak görev detayını kapatıyordu).
                       Üstte açık bir katman varsa dışarı tıklama yok sayılır. "＋" menüsü
                       Radix Popover olduğu için bu korumaya girmez — kendi katmanında.
                       "Kaydedilmemiş değişiklik" penceresi de üst katman: odağın ona geçmesi
                       burada "dışarı etkileşim" üretir, kapatma isteği sayılmaz. */
                    onInteractOutside={(e) => {
                        e.preventDefault();
                        if (transfer || openSubtaskId || guard.pendingClose) return;
                        if (e.target?.closest?.('[data-apya-overlay]')) return;
                        requestClose();
                    }}
                    onEscapeKeyDown={(e) => {
                        /* Üstte açık bir katman varsa modal kapanmasın — o katman
                           kendi Esc'ini zaten işliyor. */
                        if (transfer || openSubtaskId) { e.preventDefault(); return; }
                        /* Görevden açılan ABP modali (Gider/Gelir/Fatura ekle) Radix
                           yığınında değil; Esc'i Bootstrap kendisi işler. */
                        if (document.querySelector('.modal.show')) { e.preventDefault(); return; }
                        e.preventDefault();
                        requestClose();
                    }}
                >
                    {body}
                </DialogContent>
            </Dialog>
            {overlays}
        </>
    );
}
