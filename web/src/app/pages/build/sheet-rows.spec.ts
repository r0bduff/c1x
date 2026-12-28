import type { ConfigureResponse } from '../../api/models';
import { sheetRows } from './build-data';

it('PE41 parts lie where the engine put them on a sheet, and end to end along a plain strip', () => {
  const part = (letter: string, length: number, width: number, at?: { along: number; across: number }) => ({ letter, length, width, at });
  const [{ title, sheets: [sheet] }] = sheetRows({ parts: [], sheetLayout: [{
    stock: 'ply', length: 96, width: 48,
    sheets: [{ strips: [{ width: 24, parts: [part('A', 48, 24), part('B', 24, 12)] }, { width: 23, parts: [part('C', 24, 4, { along: 48, across: 6 })] }] }],
  }] } as unknown as ConfigureResponse);
  expect(title).toContain('1 sheet, ');
  const [a, b, c] = sheet;
  expect([a.left, a.top, a.wide, a.high]).toEqual([0, 0, 50, 50]);
  expect(b.left).toBeCloseTo(((48 + 1 / 8) / 96) * 100, 0);
  expect(c.left).toBe(50);
  expect(c.top).toBeCloseTo(((24 + 6) / 48) * 100, 0);
  expect([b.slim, c.slim]).toEqual([false, true]);
});
