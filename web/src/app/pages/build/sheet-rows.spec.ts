import type { ConfigureResponse } from '../../api/models';
import { sheetRows } from './build-data';

it('PE41 parts lie where the engine put them on a sheet', () => {
  const part = (letter: string, length: number, width: number, along: number, across: number) => ({ letter, length, width, at: { along, across } });
  const [{ title, sheets: [[a, b]] }] = sheetRows({ parts: [], sheetLayout: [{
    stock: 'ply', length: 96, width: 48, sheets: [{ strips: [{ width: 48, parts: [part('A', 48, 24, 0, 0), part('B', 24, 4, 48, 30)] }] }],
  }] } as unknown as ConfigureResponse);
  expect(title).toContain('1 sheet, ');
  expect([a.left, a.top, a.wide, a.high, a.slim]).toEqual([0, 0, 50, 50, false]);
  expect([b.left, b.top, b.wide, b.slim]).toEqual([50, 62.5, 25, true]);
});
