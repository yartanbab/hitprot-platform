import React from 'react';
import { describe, it, expect } from 'vitest';
import { render, screen } from '@testing-library/react';
import { TaskSidePanelV3 } from './TaskSidePanelV3';

// B-15 · Görevi izleyenler Detaylar kartında görünür (bildirimleri kimin aldığı).
describe('TaskSidePanelV3 · izleyenler', () => {
    it('izleyenlerin adlarını gösterir', () => {
        render(<TaskSidePanelV3 task={{ watcherNames: ['Can Öztürk', 'Elif Şahin'] }} />);
        expect(screen.getByText('İzleyenler')).toBeInTheDocument();
        expect(screen.getByText('Can Öztürk, Elif Şahin')).toBeInTheDocument();
    });

    it('izleyen yoksa bunu açıkça söyler', () => {
        render(<TaskSidePanelV3 task={{}} />);
        expect(screen.getByText('Kimse izlemiyor')).toBeInTheDocument();
    });
});

// 2026-12-06 · Genel sekmesi iki sütunken kayıt bilgisi tek şerit (sağ sütun yorumlara kaldı).
describe('TaskSidePanelV3 · compact şerit', () => {
    it('oluşturan ve izleyenleri tek şeritte gösterir, boş tip/sprint basılmaz', () => {
        render(<TaskSidePanelV3 compact task={{ creatorName: 'Ayşe Kaya', watcherNames: ['Can Öztürk'] }} />);
        const strip = screen.getByLabelText('Kayıt bilgisi');
        expect(strip).toHaveTextContent('Ayşe Kaya');
        expect(strip).toHaveTextContent('Can Öztürk');
        expect(screen.queryByText('Sprint')).not.toBeInTheDocument();
        expect(screen.queryByText('Detaylar')).not.toBeInTheDocument();
    });
});
