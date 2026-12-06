import { describe, it, expect } from 'vitest';
import { dueUrgency } from './taskMetaV3';

const today = new Date(2026, 11, 6);
const past = '2026-04-27T00:00:00';

describe('dueUrgency', () => {
    it('açık görevde geçmiş son tarih gecikme olarak işaretlenir', () => {
        expect(dueUrgency(past, today, 2)).toEqual({ tone: 'text-negative', hint: '223 gün gecikti' });
    });

    it('durum verilmezse eski davranış korunur', () => {
        expect(dueUrgency(past, today).hint).toBe('223 gün gecikti');
    });

    it('tamamlanmış görevde gecikme uyarısı yoktur', () => {
        expect(dueUrgency(past, today, 4)).toEqual({ tone: 'text-text-tertiary', hint: '' });
    });

    it('iptal edilmiş görevde gecikme uyarısı yoktur', () => {
        expect(dueUrgency(past, today, 0)).toEqual({ tone: 'text-text-tertiary', hint: '' });
    });

    it('tamamlanmış görevde yaklaşan son tarih de uyarı vermez', () => {
        expect(dueUrgency('2026-12-07T00:00:00', today, 4).hint).toBe('');
    });
});
