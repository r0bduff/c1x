// What the build page draws, worked out from the configure response (EP-Builds-and-Guide/ST-01). Nothing here names a plan.
import type { ConfigureResponse } from '../../api/models';
import { commonName } from '../plan/plan-top';

export interface CutRow {
  letter: string;
  name: string;
  count: number;
  length: string;
  thickness: string;
  width: string;
  /** Which stock and boards it comes from, worked out from the board layout; empty when the layout has no such part. */
  from: string;
}

export interface BuyRow {
  /** Stable across sizes, so a tick stays with its item. */
  id: string;
  item: string;
  detail: string;
  qty: string;
}

/** "5 to 8" for a run of three or more, else the numbers one by one. */
function numbers(list: number[]): string {
  const out: string[] = [];
  for (let i = 0; i < list.length; ) {
    let j = i;
    while (list[j + 1] === list[j] + 1) j++;
    if (j - i >= 2) out.push(`${list[i]} to ${list[j]}`);
    else out.push(...list.slice(i, j + 1).map(String));
    i = j + 1;
  }
  return out.join(', ');
}

const stockName = (stock: string) => stock.replace(/-/g, ' ');
const feet = (inches: number) => (inches % 12 === 0 ? `${inches / 12} ft` : `${inches} in`);

/** Where a part number's pieces are cut: its stock and board numbers, and how many come from each board. */
function fromBoards(result: ConfigureResponse, partNumber: string): string {
  for (const stock of result.boardLayout) {
    const boards: number[] = [];
    let per = 0;
    stock.boards.forEach((board, i) => {
      // A board can hold several pieces of one part, each ripped into `parts`: the board gives their sum.
      const here = board.pieces.filter((p) => p.partNumber === partNumber).reduce((n, p) => n + p.parts, 0);
      if (!here) return;
      boards.push(i + 1);
      per = Math.max(per, here);
    });
    if (boards.length) {
      return `${stockName(stock.stock)} × ${feet(stock.boardLength)}, ${boards.length === 1 ? 'board' : 'boards'} ${numbers(boards)}${per > 1 ? ` · ${per} per board` : ''}`;
    }
  }
  return '';
}

/**
 * The cut list: one row per lettered cut part number, in letter order (A to Z, then AA). A part with no letter or no
 * length text is left out, so a response without them draws no cut list (AC9).
 */
export function cutRows(result: ConfigureResponse | null): CutRow[] {
  const groups = new Map<string, ConfigureResponse['parts']>();
  for (const p of result?.parts ?? []) {
    if (p.role === 'cut' && p.letter && p.lengthText) groups.set(p.partNumber, [...(groups.get(p.partNumber) ?? []), p]);
  }
  return [...groups]
    .map(([partNumber, parts]) => ({
      letter: parts[0].letter!,
      name: commonName(parts.map((p) => p.name)),
      count: parts.length,
      length: parts[0].lengthText,
      thickness: parts[0].thicknessText,
      width: parts[0].widthText,
      from: fromBoards(result!, partNumber),
    }))
    .sort((a, b) => a.letter.length - b.letter.length || a.letter.localeCompare(b.letter));
}

/** "Do you have everything?": the boards to buy, then the hardware. The shopping list's `use` words are the detail when it has them. */
export function buyRows(result: ConfigureResponse | null): BuyRow[] {
  if (!result) return [];
  const use = new Map((result.shopping?.groups ?? []).flatMap((g) => g.lines.map((l) => [l.id, l.use ?? ''] as const)));
  return [
    ...result.buyList.map((b) => ({
      id: `board:${b.stock}:${b.length}`,
      item: `${stockName(b.stock)} × ${feet(b.length)}`,
      detail: use.get(b.stock) ?? '',
      qty: `× ${b.count}`,
    })),
    ...result.hardware.map((h) => ({
      id: `hardware:${h.code}`,
      item: h.name,
      detail: h.note ?? use.get(h.code) ?? '',
      qty: `× ${h.quantity}${h.unit === 'ft' ? ' ft' : ''}`,
    })),
  ];
}

/** Local storage key for a build's progress (ST-04 req 1): the same build always gets the same key. */
export function progressKey(result: ConfigureResponse, query: Record<string, string>): string {
  return `c1x-steps:${result.plan.id}@${result.plan.version}?${new URLSearchParams(query).toString()}`;
}
