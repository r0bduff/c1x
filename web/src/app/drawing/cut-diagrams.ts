// What the cutting diagram draws (EP-Builds-and-Guide/ST-11), from the response's layouts. The layout itself is the
// engine's: this only places its pieces in order, with the saw kerf between them. Nothing here names a plan.
import type { ConfigureResponse, Part } from '../api/models';
import { inchText } from '../length/length';
import { commonName } from '../pages/plan/plan-top';

/** The engine's saw kerf (EP-Cut-Optimizer ST-01 Req 2); the layouts don't send it. */
const KERF = 0.125;
/** The stock's length is drawn 600 units wide, from x 20; a board's width is drawn 48 high (not to scale). */
const X = 20;
const WIDE = 600;
const TOP = 4;
const BOARD_HIGH = 48;
/** One character of the mono label font, per unit of font size. */
const CHAR = 0.62;

export interface Box {
  x: number;
  y: number;
  w: number;
  h: number;
}

export interface Label {
  x: number;
  y: number;
  text: string;
  size: number;
  /** Written up the drawing, along a strip that runs across the sheet. */
  turn?: boolean;
}

export interface Drawing {
  head: string;
  aria: string;
  treated: boolean;
  stock: Box;
  /** One box per piece; a ripped piece has one per strip, so every strip is one cut part. */
  boxes: Box[];
  labels: Label[];
  hatch: string;
  cuts: string;
  dim: Label;
  height: number;
}

const feet = (inches: number) => (inches % 12 === 0 ? `${inches / 12} ft` : inchText(inches));
const fits = (text: string, size: number, width: number) => text.length * size * CHAR <= width - 4;

/** The room a label has along and across the way it is written. */
const room = ({ w, h }: Box, turn: boolean) => (turn ? { long: h, short: w } : { long: w, short: h });

/** Diagonal lines filling a box, as one path (no SVG pattern ids, which break under a base href). */
function hatch({ x, y, w, h }: Box): string {
  let d = '';
  for (let c = 6; c < w + h; c += 6) {
    d += `M${x + Math.max(0, c - h)} ${y + Math.min(h, c)}L${x + Math.min(w, c)} ${y + Math.max(0, c - w)}`;
  }
  return d;
}

/** Identical ones once, with how many there are. */
function counted<T>(list: readonly T[]): [T, number][] {
  const groups = new Map<string, [T, number]>();
  for (const item of list) {
    const key = JSON.stringify(item);
    groups.set(key, [item, (groups.get(key)?.[1] ?? 0) + 1]);
  }
  return [...groups.values()];
}

/** "A Upright, B Rail" for the parts on one board or sheet, in the order they are cut. */
function names(partNumbers: string[], parts: Part[]): string {
  return [...new Set(partNumbers)]
    .map((n) => {
      const mine = parts.filter((p) => p.partNumber === n);
      return mine.length ? [mine[0].letter, commonName(mine.map((p) => p.name))].filter(Boolean).join(' ') : n;
    })
    .join(', ');
}

/** The drawing's parts that don't depend on board or sheet: its stock outline, dimension line and words. */
function finish(
  d: Pick<Drawing, 'treated' | 'boxes' | 'labels' | 'hatch' | 'cuts'>,
  head: string,
  cutWords: string[],
  high: number,
  size: string,
  unlabelled: string[],
): Drawing {
  const under = TOP + high;
  const one = unlabelled.length ? `${size} · offcut ${unlabelled.join(', ')}` : size;
  // Too many offcuts for the dimension line: they go on lines of their own under it, so none runs off the drawing.
  const lines: string[] = [];
  if (!fits(one, 13, WIDE)) {
    for (const offcut of unlabelled) {
      const longer = `${lines.at(-1)}, ${offcut}`;
      if (lines.length && fits(longer, 13, WIDE)) lines[lines.length - 1] = longer;
      else lines.push(`offcut ${offcut}`);
    }
  }
  return {
    ...d,
    head,
    aria: `Cutting diagram: ${head}. Cuts: ${cutWords.join(', ')}.`,
    stock: { x: X, y: TOP, w: WIDE, h: high },
    labels: [...d.labels, ...lines.map((text, i) => ({ x: X + WIDE / 2, y: under + 56 + i * 18, text, size: 13 }))],
    dim: { x: X + WIDE / 2, y: under + 36, text: lines.length ? size : one, size: 13 },
    height: under + 44 + lines.length * 18,
  };
}

function boardDrawings(result: ConfigureResponse): Drawing[] {
  return (result.boardLayout ?? []).flatMap((stock) => {
    const spec = result.reference?.stock?.[stock.stock];
    const scale = WIDE / stock.boardLength;
    return counted(stock.boards).map(([board, count]) => {
      const boxes: Box[] = [];
      const labels: Label[] = [];
      const words: string[] = [];
      const unlabelled: string[] = [];
      let hatched = '';
      let cuts = '';
      let at = 0;
      const below = TOP + BOARD_HIGH + 16;
      for (const piece of board.pieces) {
        const x = X + at * scale;
        const w = piece.length * scale;
        const letter = piece.letter ?? piece.partNumber;
        const length = inchText(piece.length);
        words.push(`${piece.parts > 1 ? `${piece.parts} × ` : ''}${letter} at ${length}`);
        if (piece.parts > 1) {
          // Ripped (Req 4): equal strips along the length, a kerf between them, any spare width along the far edge.
          const width = result.parts.find((p) => p.partNumber === piece.partNumber)!.width;
          const across = spec?.actualWidth ?? piece.parts * (width + KERF) - KERF;
          const high = (width / across) * BOARD_HIGH;
          const step = ((width + KERF) / across) * BOARD_HIGH;
          for (let i = 0; i < piece.parts; i++) {
            const y = TOP + i * step;
            boxes.push({ x, y, w, h: high });
            labels.push({ x: x + w / 2, y: y + high / 2, text: letter, size: 13 });
          }
          const used = piece.parts * step - (KERF / across) * BOARD_HIGH;
          if (BOARD_HIGH - used > 0.5) hatched += hatch({ x, y: TOP + used, w, h: BOARD_HIGH - used });
          labels.push({ x: x + w / 2, y: below, text: length, size: 13 });
        } else {
          boxes.push({ x, y: TOP, w, h: BOARD_HIGH });
          const text = `${letter} · ${length}`;
          const middle = { x: x + w / 2, y: TOP + BOARD_HIGH / 2 };
          // shortcut: two very short pieces side by side can crowd their lengths; stagger them if a plan cuts such.
          if (fits(text, 13, w)) labels.push({ ...middle, text, size: 13 });
          else labels.push({ ...middle, text: letter, size: 12 }, { x: middle.x, y: below, text: length, size: 12 });
        }
        at += piece.length + KERF;
        const end = X + Math.min(at - KERF / 2, stock.boardLength) * scale;
        cuts += `M${end} ${TOP - 4}V${TOP + BOARD_HIGH + 4}`;
      }
      if (board.leftover > 0) {
        const x = X + Math.min(at, stock.boardLength) * scale;
        const off = { x, y: TOP, w: Math.max(0, X + WIDE - x), h: BOARD_HIGH };
        hatched += hatch(off);
        const text = `offcut ${inchText(board.leftover)}`;
        if (fits(text, 13, off.w)) labels.push({ x: x + off.w / 2, y: TOP + BOARD_HIGH / 2, text, size: 13 });
        else unlabelled.push(inchText(board.leftover));
      }
      const head = `${names(board.pieces.map((p) => p.partNumber), result.parts)} · ${stock.stock.replace(/-/g, ' ')} × ${feet(stock.boardLength)} · × ${count}`;
      return finish({ treated: !!spec?.treated, boxes, labels, hatch: hatched, cuts }, head, words, BOARD_HIGH, feet(stock.boardLength), unlabelled);
    });
  });
}

function sheetDrawings(result: ConfigureResponse): Drawing[] {
  return (result.sheetLayout ?? []).flatMap((stock) => {
    const spec = result.reference?.stock?.[stock.stock];
    const scale = WIDE / stock.length;
    const high = stock.width * scale;
    return counted(stock.sheets).map(([sheet, count]) => {
      const boxes: Box[] = [];
      const labels: Label[] = [];
      const words: string[] = [];
      const unlabelled: string[] = [];
      let hatched = '';
      let cuts = '';
      // Cut first across (CR-14): strips run across the sheet's width and follow one another along its length.
      const turned = stock.cutFirst === 'across';
      const [run, span] = turned ? [stock.width, stock.length] : [stock.length, stock.width];
      /** Where something lies, from how far it is along its strip and across the strips. */
      const place = (along: number, over: number, length: number, width: number): Box => {
        const [x, y, w, h] = turned ? [over, along, width, length] : [along, over, length, width];
        return { x: X + x * scale, y: TOP + y * scale, w: w * scale, h: h * scale };
      };
      /** A straight cut from one point to another, in the same two distances. */
      const cut = (along: number, over: number, toAlong: number, toOver: number) => {
        const a = place(along, over, 0, 0);
        const b = place(toAlong, toOver, 0, 0);
        cuts += `M${a.x} ${a.y}` + (a.y === b.y ? `H${b.x}` : `V${b.y}`);
      };
      let across = 0;
      const offcut = (box: Box, length: number, width: number) => {
        hatched += hatch(box);
        const size = `${inchText(length)} × ${inchText(width)}`;
        const text = `offcut ${size}`;
        const turn = turned && box.h > box.w;
        const { long, short } = room(box, turn);
        if (short >= 16 && fits(text, 12, long)) labels.push({ x: box.x + box.w / 2, y: box.y + box.h / 2, text, size: 12, turn });
        else unlabelled.push(size);
      };
      for (const strip of sheet.strips) {
        let at = 0;
        for (const part of strip.parts) {
          const box = place(at, across, part.length, part.width);
          const letter = part.letter ?? part.partNumber;
          const text = `${letter} · ${inchText(part.length)} × ${inchText(part.width)}`;
          words.push(`${letter} at ${inchText(part.length)} by ${inchText(part.width)}`);
          boxes.push(box);
          // shortcut: a very small part gets very small print; add a key under the sheet if a plan cuts such.
          const turn = turned && box.h > box.w;
          const { long, short } = room(box, turn);
          const size = Math.max(6, Math.min(13, (long - 4) / (text.length * CHAR), short * 0.8));
          labels.push({ x: box.x + box.w / 2, y: box.y + box.h / 2, text, size, turn });
          // A part narrower than its strip leaves waste beside it.
          const spare = strip.width - part.width - KERF;
          if (spare > 0) offcut(place(at, across + part.width + KERF, part.length, spare), part.length, spare);
          at += part.length + KERF;
          if (at - KERF < run) cut(at - KERF / 2, across, at - KERF / 2, across + strip.width);
        }
        const left = run - at + KERF;
        if (left > KERF) offcut(place(at, across, Math.max(0, run - at), strip.width), left, strip.width);
        across += strip.width + KERF;
        if (across - KERF < span) cut(0, across - KERF / 2, run, across - KERF / 2);
      }
      const wide = span - across + KERF;
      if (wide > KERF) offcut(place(0, across, run, Math.max(0, span - across)), run, wide);
      const size = `${feet(stock.length)} × ${feet(stock.width)}`;
      const partNumbers = sheet.strips.flatMap((s) => s.parts.map((p) => p.partNumber));
      const head = `${names(partNumbers, result.parts)} · ${spec?.displayName ?? stock.stock.replace(/-/g, ' ')} · × ${count}`;
      return finish({ treated: !!spec?.treated, boxes, labels, hatch: hatched, cuts }, head, words, high, size, unlabelled);
    });
  });
}

/** Every board, then every sheet; empty when the response sends neither layout (Req 6). */
export function cutDiagrams(result: ConfigureResponse | null | undefined): Drawing[] {
  return result ? [...boardDrawings(result), ...sheetDrawings(result)] : [];
}
