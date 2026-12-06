import React from 'react';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, within } from '@testing-library/react';
import { TaskDetailHeaderV3 } from './TaskDetailHeaderV3';

const TASK = { id: 'task-1', title: 'Sözleşme taslağını hazırla', code: 'GRV-42' };

/** Header'i tum handler'lari casus (spy) olarak baglanmis halde render eder. */
function renderHeader(overrides = {}) {
    const spies = {
        onClose: vi.fn(),
        onToggleFullscreen: vi.fn(),
        onFieldChange: vi.fn(),
        onToggleFavorite: vi.fn(),
        onToggleWatch: vi.fn(),
        onDuplicate: vi.fn(),
        onCancelTask: vi.fn(),
        onDelete: vi.fn(),
        onOpenTransfer: vi.fn(),
        onExportPdf: vi.fn(),
    };
    render(<TaskDetailHeaderV3 task={TASK} titleValue={TASK.title} {...spies} {...overrides} />);
    return spies;
}

/** ⋯ menusunu acar ve istenen maddeye tiklar. */
function clickMenuItem(name) {
    fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
    fireEvent.click(screen.getByText(name));
}

beforeEach(() => {
    Object.assign(navigator, { clipboard: { writeText: vi.fn(() => Promise.resolve()) } });
});

describe('TaskDetailHeaderV3 / temel', () => {
    it('gorev basligini gosterir', () => {
        renderHeader();
        expect(screen.getByText(TASK.title)).toBeInTheDocument();
    });

    it('kapat dugmesi onClose u cagirir', () => {
        const spies = renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /kapat/i }));
        expect(spies.onClose).toHaveBeenCalledTimes(1);
    });

    it('tam ekran dugmesi onToggleFullscreen i cagirir', () => {
        const spies = renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /tam ekran/i }));
        expect(spies.onToggleFullscreen).toHaveBeenCalledTimes(1);
    });

    /* Oncelik cipi metadata izgarasina tasindi (TaskMetadataGridV3 "Oncelik" hucresi).
       Baslikta kalirsa rozet satiri sisip dar ekranda gorev adina yer birakmiyor. */
    it('oncelik cipini ARTIK gostermez', () => {
        renderHeader({ priorityValue: 2 });
        expect(screen.queryByText('Orta')).not.toBeInTheDocument();
    });

    /* Baslik, rozet/aksiyon satirinin KARDESI olmali; icine girerse sagdaki
       dugmeler kadar daralip mobilde iki-uc satira kiriliyor. */
    it('basligi rozet satirinin disinda, kendi tam genislikli satirinda render eder', () => {
        renderHeader();
        const title = screen.getByText(TASK.title);
        const badgeRow = screen.getByText(TASK.code).closest('button').parentElement;
        expect(badgeRow.contains(title)).toBe(false);
        expect(title.className).toContain('flex-1');
    });

    it('basligi duzenleyip odaktan cikinca title alanini gunceller', () => {
        const spies = renderHeader();
        const title = screen.getByText(TASK.title);
        title.textContent = 'Yeni baslik';
        fireEvent.blur(title);
        expect(spies.onFieldChange).toHaveBeenCalledWith('title', 'Yeni baslik');
    });

    /* CON-01: yalnız odak çıkışında yazılsaydı başlık odaktayken Esc formu "temiz" görür,
       modal uyarısız kapanır, yazılan kaybolurdu. */
    it('baslik yazildikca (input) kirpilmis metin forma islenir', () => {
        const spies = renderHeader();
        const title = screen.getByRole('textbox', { name: 'Görev başlığı' });
        title.textContent = '  Yeni baslik ';
        fireEvent.input(title);
        expect(spies.onFieldChange).toHaveBeenCalledTimes(1);
        expect(spies.onFieldChange).toHaveBeenCalledWith('title', 'Yeni baslik');
    });

    it('titleError: hata basligin altinda role=alert ile gorunur; baslik aria-invalid + aria-describedby', () => {
        renderHeader({ titleError: 'Başlık zorunlu.' });
        const title = screen.getByRole('textbox', { name: 'Görev başlığı' });
        expect(screen.getByRole('alert')).toHaveTextContent('Başlık zorunlu.');
        expect(title).toHaveAttribute('aria-invalid', 'true');
        expect(title).toHaveAccessibleDescription('Başlık zorunlu.');
        expect(title.className).toContain('border-negative');
        expect(title.className).not.toContain('border-transparent');
    });

    it('titleError yokken aria-invalid ve hata satiri basilmaz', () => {
        renderHeader();
        const title = screen.getByRole('textbox', { name: 'Görev başlığı' });
        expect(title).not.toHaveAttribute('aria-invalid');
        expect(title).not.toHaveAttribute('aria-describedby');
        expect(title).not.toHaveAttribute('aria-readonly');
        expect(screen.queryByRole('alert')).toBeNull();
        expect(title.className).toContain('border-transparent');
    });
});

/**
 * ⋯ menusu — hangi maddenin GERCEKTEN is yaptigini belgeler.
 * Asagidaki "stub" testleri bilerek yazildi: uc madde su an yalnizca bildirim
 * gosteriyor, arkalarinda islev YOK. Gercek islev geldiginde bu testler
 * guncellenmeli (kirilmalari, isin bittiginin isareti).
 */
describe('TaskDetailHeaderV3 / ⋯ menusu', () => {
    it('Cogalt gercek handler i cagirir', () => {
        const spies = renderHeader();
        clickMenuItem('Çoğalt');
        expect(spies.onDuplicate).toHaveBeenCalledTimes(1);
    });

    it('Baska projeye kopyala transfer i copy modunda acar', () => {
        const spies = renderHeader();
        clickMenuItem('Başka projeye kopyala');
        expect(spies.onOpenTransfer).toHaveBeenCalledWith('copy');
    });

    it('Tasi transfer i move modunda acar', () => {
        const spies = renderHeader();
        clickMenuItem('Taşı (başka proje)');
        expect(spies.onOpenTransfer).toHaveBeenCalledWith('move');
    });

    /* QA-20 · Kullanıcı kararı: "Arşivle" menüden kalktı (görevi Tamamlandı yapıp ilerlemeyi şişiriyordu). */
    it('Arsivle menude yok', () => {
        renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        expect(screen.queryByText('Arşivle')).not.toBeInTheDocument();
    });

    /* QA-19 · Görev detayından iptal; iptal edilmiş görevde madde çizilmez. */
    it('Gorevi iptal et gercek handler i cagirir', () => {
        const spies = renderHeader();
        clickMenuItem('Görevi iptal et');
        expect(spies.onCancelTask).toHaveBeenCalledTimes(1);
    });

    it('iptal edilmis gorevde Gorevi iptal et yok', () => {
        renderHeader({ task: { ...TASK, status: 0 } });
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        expect(screen.queryByText('Görevi iptal et')).toBeNull();
    });

    it('Sil gercek handler i cagirir', () => {
        const spies = renderHeader();
        clickMenuItem('Sil');
        expect(spies.onDelete).toHaveBeenCalledTimes(1);
    });

    it('Takip et watch toggle ini cagirir', () => {
        const spies = renderHeader();
        clickMenuItem('Takip et');
        expect(spies.onToggleWatch).toHaveBeenCalledTimes(1);
    });

    it('isWatched true iken madde Takibi birak yazar', () => {
        renderHeader({ isWatched: true });
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        expect(screen.getByText('Takibi bırak')).toBeInTheDocument();
    });

    /* REGRESYON: menu modalin ICINE portal ediliyor ve DialogContent overflow-hidden
       + kalici transform tasiyor -> kirpan kap O. Yukseklik sinirlanmazsa alcak
       ekranda son satirlar (kisayollar) gorunmez oluyordu. */
    it('menuyu Radix in bildirdigi kullanilabilir yukseklikle sinirlar ve kaydirilabilir yapar', () => {
        renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        const content = screen.getByText('Bağlantıyı kopyala').closest('button').parentElement;
        expect(content.className).toContain('max-h-[var(--radix-popover-content-available-height)]');
        expect(content.className).toContain('overflow-y-auto');
    });

    /* QA-17 · Kısayol bloğu yalnız TANIMLI kısayolları gösterir; "Bağlantı kopyala ⌘L" hiçbir
       yerde bağlı değildi. */
    it('kisayol bloğu yalniz tanimli uc kisayolu gosterir', () => {
        renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        ['Kaydet', 'Yorum gönder', 'Kapat / iptal'].forEach((label) => {
            expect(screen.getByText(label)).toBeInTheDocument();
        });
        expect(screen.queryByText('Bağlantı kopyala')).toBeNull();
    });

    it('PDF olarak disa aktar onExportPdf i cagirir', () => {
        const spies = renderHeader();
        clickMenuItem('PDF olarak dışa aktar');
        expect(spies.onExportPdf).toHaveBeenCalledTimes(1);
    });

    /* X-05 · Iki madde yalniz "yakinda" bildirimi gosteriyordu; islevi olmayan madde menude durmaz. */
    it('islevi olmayan Sablon olarak kaydet ve Alt goreve donustur menude yok', () => {
        renderHeader();
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        expect(screen.queryByText('Şablon olarak kaydet')).not.toBeInTheDocument();
        expect(screen.queryByText('Alt göreve dönüştür')).not.toBeInTheDocument();
    });
});

/**
 * Yetki (ROL-04 / TSK-06): menu ve alanlar sunucunun reddedecegi eylemi sunmamali.
 * Eskiden stajyer Cogalt/Tasi/Sil'e basip 403 aliyordu.
 */
describe('TaskDetailHeaderV3 / yetki', () => {
    const openMenuLabels = () => {
        fireEvent.click(screen.getByRole('button', { name: /diğer seçenekler/i }));
        return ['Çoğalt', 'Başka projeye kopyala', 'Taşı (başka proje)', 'Görevi iptal et', 'Sil']
            .filter((label) => screen.queryByText(label));
    };

    it('duzenleme yetkisi yoksa transfer maddeleri gizli, okuma maddeleri durur', () => {
        renderHeader({ canEdit: false });
        expect(openMenuLabels()).toEqual(['Görevi iptal et', 'Sil']);
        expect(screen.getByText('Bağlantıyı kopyala')).toBeInTheDocument();
        expect(screen.getByText('PDF olarak dışa aktar')).toBeInTheDocument();
        expect(screen.getByText('Takip et')).toBeInTheDocument();
    });

    it('durum ve silme yetkisi yoksa Iptal ve Sil gizli', () => {
        renderHeader({ canChangeStatus: false, canDelete: false });
        expect(openMenuLabels()).toEqual(['Çoğalt', 'Başka projeye kopyala', 'Taşı (başka proje)']);
    });

    it('duzenleme yetkisi yoksa baslik duzenlenemez ve Salt okunur rozeti gorunur', () => {
        const spies = renderHeader({ canEdit: false });
        const title = screen.getByText(TASK.title);
        expect(title.getAttribute('contenteditable')).toBe('false');
        expect(title).toHaveAttribute('aria-readonly', 'true');
        fireEvent.blur(title);
        fireEvent.input(title);
        expect(spies.onFieldChange).not.toHaveBeenCalled();
        expect(screen.getByText('Salt okunur')).toBeInTheDocument();
    });

    it('duzenleme yetkisi yoksa durum ve gizlilik tetikleyicileri kilitli', () => {
        renderHeader({ canEdit: false });
        expect(screen.getByText('Herkese açık').closest('button')).toBeDisabled();
        const statusButton = screen.getAllByRole('button').find((b) => b.querySelector('.animate-pulse'));
        expect(statusButton).toBeDisabled();
    });

    it('varsayilan (yetkili) durumda Salt okunur rozeti yok', () => {
        renderHeader();
        expect(screen.queryByText('Salt okunur')).not.toBeInTheDocument();
    });
});

/* Durum = projenin kanban kolonları: panoda eklenen özel kolon ("Test") Durum
   menüsünde de seçenektir; seçilince görev o kolona bağlanır, Status kolonun
   temel durumuna çekilir. */
describe('TaskDetailHeaderV3 / durum = proje kolonları (ızgaradan taşındı, 2026-12-06)', () => {
    const COLUMNS = [
        { id: 'c1', statusValue: 1, name: 'Yapılacak', colorClass: 'secondary', order: 0, isSystem: true },
        { id: 'c2', statusValue: 2, name: 'Sürüyor', colorClass: 'warning', order: 1, isSystem: true },
        { id: 'c3', statusValue: 3, name: 'Testte', colorClass: 'info', order: 2, isSystem: true },
        { id: 'c4', statusValue: 4, name: 'Tamamlandı', colorClass: 'success', order: 3, isSystem: true },
        { id: 'x9', statusValue: 3, name: 'Test', colorClass: 'primary', order: 4, isSystem: false },
    ];
    const statusMenu = () => screen.getByText('Durumu değiştir').parentElement;

    it('menü projenin kolonlarını pano sırasıyla listeler', () => {
        renderHeader({ boardColumns: COLUMNS, statusValue: 1, boardColumnValue: null });
        fireEvent.click(screen.getByRole('button', { name: /yapılacak/i }));
        const labels = within(statusMenu()).getAllByRole('button').map((b) => b.textContent.trim());
        expect(labels).toEqual(['Yapılacak', 'Sürüyor', 'Testte', 'Tamamlandı', 'Test']);
    });

    it('özel kolon seçilince kolon bağı ve temel durumu birlikte gider', () => {
        const { onFieldChange } = renderHeader({ boardColumns: COLUMNS, statusValue: 1, boardColumnValue: null });
        fireEvent.click(screen.getByRole('button', { name: /yapılacak/i }));
        fireEvent.click(within(statusMenu()).getByText('Test'));
        expect(onFieldChange).toHaveBeenCalledWith('status', 3);
        expect(onFieldChange).toHaveBeenCalledWith('boardColumnId', 'x9');
    });

    it('sistem durumu seçilince kolon bağı temizlenir', () => {
        const { onFieldChange } = renderHeader({ boardColumns: COLUMNS, statusValue: 3, boardColumnValue: 'x9' });
        fireEvent.click(screen.getByRole('button', { name: /^test$/i }));
        fireEvent.click(within(statusMenu()).getByText('Sürüyor'));
        expect(onFieldChange).toHaveBeenCalledWith('status', 2);
        expect(onFieldChange).toHaveBeenCalledWith('boardColumnId', null);
    });

    it('rozet görevin özel kolonunu gösterir (aynı temel durumdaki sistem kolonunu değil)', () => {
        renderHeader({ boardColumns: COLUMNS, statusValue: 3, boardColumnValue: 'x9' });
        expect(screen.getByRole('button', { name: /^test$/i })).toBeInTheDocument();
        expect(screen.queryByRole('button', { name: /testte/i })).not.toBeInTheDocument();
    });

    it('kolon yoksa (projesiz görev) dört temel durum', () => {
        renderHeader({ statusValue: 2 });
        fireEvent.click(screen.getByRole('button', { name: /sürüyor/i }));
        const labels = within(statusMenu()).getAllByRole('button').map((b) => b.textContent.trim());
        expect(labels).toEqual(['Yapılacak', 'Sürüyor', 'Testte', 'Tamamlandı']);
    });
});
