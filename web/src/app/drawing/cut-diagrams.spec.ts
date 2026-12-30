// EP-Builds-and-Guide/ST-11: a sheet's strips, fed by the power wall's golden layout.
import golden from '../../../../docs/requirements/EP-Power-Wall/golden-cases.json';
import type { ConfigureResponse } from '../api/models';
import { cutDiagrams } from './cut-diagrams';

function drawn(id: string) {
  const { sheets } = golden.cases.find((c) => c.id === id)!.expected as unknown as {
    sheets: { stock: string; layout: { width: number; parts: { letter: string; width: number; length: number }[] }[][] };
  };
  const sheetLayout = [
    { stock: sheets.stock, width: 48, length: 96, sheetCount: sheets.layout.length, sheets: sheets.layout.map((strips) => ({ strips })) },
  ];
  const result = { parts: [], sheetLayout } as unknown as ConfigureResponse;
  return { strips: sheets.layout[0], drawing: cutDiagrams(result)[0] };
}

/** The sheet is 600 units for 96". */
const SCALE = 600 / 96;

it('CR14_AC2 parts run along the length', () => {
  const { strips, drawing } = drawn('PW-GC-06');
  const [first] = strips[0].parts;
  expect(drawing.boxes[0]).toEqual({ x: 20, y: 4, w: first.length * SCALE, h: first.width * SCALE });
  expect(drawing.cuts).toContain(`M20 ${4 + (strips[0].width + 0.0625) * SCALE}H620`);
});
