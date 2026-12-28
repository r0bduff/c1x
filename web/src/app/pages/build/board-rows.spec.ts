import type { ConfigureResponse } from '../../api/models';
import defaultJson from '../../../testing/fixtures/drawn-default.json';
import { boardRows } from './build-data';

it('PE40 boards cut the same way are one row with their count, and every board is counted', () => {
  const build = defaultJson as unknown as ConfigureResponse;
  const rows = boardRows(build);
  expect(rows[0].title).toBe('21 boards, 2x4, 8 ft');
  expect(rows.map((s) => s.rows.reduce((n, r) => n + r.count, 0))).toEqual(build.boardLayout!.map((s) => s.boardCount));
  expect(new Set(rows[0].rows.map((r) => r.pieces.map((p) => p.letter + p.length).join())).size).toBe(rows[0].rows.length);
});
