// EP-Builds-and-Guide/CR-14: sheets cut across first, fed by the power wall's golden layouts.
import golden from '../../../../docs/requirements/EP-Power-Wall/golden-cases.json';
import type { ConfigureResponse } from '../api/models';
import { inchText } from '../length/length';
import { cutDiagrams } from './cut-diagrams';

function drawn(id: string) {
  const { sheets } = golden.cases.find((c) => c.id === id)!.expected as unknown as {
    sheets: { stock: string; cutFirst: 'along' | 'across'; layout: { width: number; parts: { letter: string; width: number; length: number }[] }[][] };
  };
  const sheetLayout = [
    { stock: sheets.stock, cutFirst: sheets.cutFirst, width: 48, length: 96, sheetCount: sheets.layout.length, sheets: sheets.layout.map((strips) => ({ strips })) },
  ];
  const result = { parts: [], sheetLayout } as unknown as ConfigureResponse;
  return { cutFirst: sheets.cutFirst, strips: sheets.layout[0], drawing: cutDiagrams(result)[0] };
}

/** The sheet is 600 units for 96". */
const SCALE = 600 / 96;

it("CR14_AC1 cut across: the first cuts run across the 48\" width and every part's letter and length are shown", () => {
  const { cutFirst, strips, drawing } = drawn('PW-GC-01');
  expect(cutFirst).toBe('across');

  // The cut after the first strip runs the sheet's whole 48" width, that strip's width along the 96" length.
  expect(drawing.cuts).toContain(`M${20 + (strips[0].width + 0.0625) * SCALE} 4V304`);
  // The first strip's parts follow one another down the sheet; the next strip starts beside it.
  const [first, second] = drawing.boxes;
  expect([second.x, second.y]).toEqual([first.x, 4 + (strips[0].parts[0].length + 0.125) * SCALE]);
  expect(drawing.boxes[strips[0].parts.length].x).toBe(20 + (strips[0].width + 0.125) * SCALE);
  for (const box of drawing.boxes) {
    expect(box.x + box.w).toBeLessThanOrEqual(620);
    expect(box.y + box.h).toBeLessThanOrEqual(304);
  }

  const written = drawing.labels.map((l) => l.text);
  for (const p of strips.flatMap((s) => s.parts)) expect(written).toContain(`${p.letter} · ${inchText(p.length)} × ${inchText(p.width)}`);
  expect(drawing.labels.find((l) => l.text.startsWith('C · '))!.turn).toBe(true); // a tall part, written along its strip
  // The offcuts too small to write in don't fit on the dimension line: they wrap under it, inside the drawing.
  expect(drawing.dim.text).toBe('8 ft × 4 ft');
  const under = drawing.labels.filter((l) => l.y > drawing.dim.y);
  expect(under.length).toBeGreaterThan(1);
  for (const l of under) expect(l.text.length * l.size * 0.62).toBeLessThanOrEqual(600);
});

it('CR14_AC2 cut along: parts run along the length and no label is turned', () => {
  const { cutFirst, strips, drawing } = drawn('PW-GC-06');
  expect(cutFirst).toBe('along');
  const [first] = strips[0].parts;
  expect(drawing.boxes[0]).toEqual({ x: 20, y: 4, w: first.length * SCALE, h: first.width * SCALE });
  expect(drawing.cuts).toContain(`M20 ${4 + (strips[0].width + 0.0625) * SCALE}H620`);
  expect(drawing.labels.some((l) => l.turn)).toBe(false);
});
