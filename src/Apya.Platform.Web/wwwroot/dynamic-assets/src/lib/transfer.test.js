import { afterEach, describe, expect, it } from 'vitest';
import { canTransfer } from './transfer';

afterEach(() => { delete window.apyaTransfer; });

describe('canTransfer', () => {
  it('bayrak yoksa açık sayar (testler, başlıksız sayfa)', () => {
    expect(canTransfer('export')).toBe(true);
    expect(canTransfer('import')).toBe(true);
  });

  it('tema başlığının bayrağına uyar: kurumda ikisi de kapalı', () => {
    window.apyaTransfer = { export: false, import: false };
    expect(canTransfer('export')).toBe(false);
    expect(canTransfer('import')).toBe(false);
  });

  it('yönleri ayrı okur (host anahtarı açıkken yalnız biri izinli olabilir)', () => {
    window.apyaTransfer = { export: true, import: false };
    expect(canTransfer('export')).toBe(true);
    expect(canTransfer('import')).toBe(false);
  });
});
