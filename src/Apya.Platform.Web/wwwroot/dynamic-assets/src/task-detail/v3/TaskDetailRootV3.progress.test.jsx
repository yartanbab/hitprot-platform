import React from 'react';
import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { render, screen } from '@testing-library/react';
import { QueryProvider } from '../../lib/api/QueryProvider';
import { TaskDetailRootV3 } from './TaskDetailRootV3';

/** APL-1190: kontrol listesi olmayan tamamlanmış görev "%0 · 0/0 madde" gösteriyordu. */

const TASK = {
    id: '11111111-2222-3333-4444-555555555555',
    title: 'Otel Konaklama Anlaşması',
    description: '', startDate: null, dueDate: null,
    status: 4, priority: 2, isPrivate: false,
    assigneeId: null, projectId: null, parentTaskId: null,
    predecessorIds: [], boardColumnId: null, tags: [],
    subTasks: [], comments: [], attachments: [],
    lastModificationTime: '2026-07-10T09:45:00Z',
};

beforeEach(() => {
    window.sessionStorage.clear();
    window.abp = {
        currentUser: { id: 'u1', tenantId: 't1', userName: 'ybaba' },
        auth: { isGranted: () => true },
        notify: { info: vi.fn(), error: vi.fn(), success: vi.fn() },
    };
    window.history.replaceState(null, '', '/Tasks');
});

afterEach(() => {
    delete window.abp;
    window.sessionStorage.clear();
});

async function openWith(status, items) {
    window.apya = {
        platform: {
            tasks: {
                task: {
                    get: vi.fn(() => Promise.resolve({ ...TASK, status })),
                    getUsersLookup: vi.fn(() => Promise.resolve({ items: [] })),
                    getProjectsLookup: vi.fn(() => Promise.resolve([])),
                    getFeatureAssignments: vi.fn(() => Promise.resolve([])),
                    getChecklistItems: vi.fn(() => Promise.resolve(items)),
                    getComments: vi.fn(() => Promise.resolve([])),
                },
            },
        },
    };
    render(
        <QueryProvider>
            <TaskDetailRootV3 taskId={TASK.id} presentation="modal" onClose={() => {}} />
        </QueryProvider>,
    );
    await screen.findByText(TASK.title);
}

const ITEMS = [
    { id: 'c1', text: 'Bir', isDone: true, order: 0 },
    { id: 'c2', text: 'İki', isDone: false, order: 1 },
];

describe('TaskDetailRootV3 — ilerleme göstergesi', () => {
    it('kontrol listesi olmayan tamamlanmış görev %100 gösterir', async () => {
        await openWith(4, []);
        expect(await screen.findByText('%100')).toBeInTheDocument();
        expect(screen.queryByText('0/0 madde')).not.toBeInTheDocument();
    });

    it('kontrol listesi olmayan süren görev %0 kalır', async () => {
        await openWith(2, []);
        expect(await screen.findByText('0/0 madde')).toBeInTheDocument();
        expect(screen.getByText('%0')).toBeInTheDocument();
    });

    it('tamamlanmış görevde açık madde kalsa da %100, sayaç gerçeği söyler', async () => {
        await openWith(4, ITEMS);
        expect(await screen.findByText('1/2 madde')).toBeInTheDocument();
        expect(screen.getByText('%100')).toBeInTheDocument();
    });

    it('süren görevde ilerleme kontrol listesinden gelir', async () => {
        await openWith(2, ITEMS);
        expect(await screen.findByText('%50')).toBeInTheDocument();
    });
});
