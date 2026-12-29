// What the build page draws, worked out from the configure response (EP-Builds-and-Guide/ST-01). Nothing here names a plan.
import type { AssemblyStep, ConfigureResponse, Extent, Part, Vec3 } from '../../api/models';
import { CONTACTS } from '../fine-print/fine-print';
import { inchText } from '../../length/length';
import { commonName } from '../plan/plan-top';
import { planKeys } from './progress';

export interface CutRow {
  letter: string;
  name: string;
  /** How to cut it when an end or edge is angled (the part's `cutNote`); empty otherwise. */
  note: string;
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

/** The saw's cut, in inches (EP-Cut-Optimizer ST-01 Req 2). */
const KERF = 0.125;
const stockName = (stock: string) => stock.replace(/-/g, ' ');
const feet = (inches: number) => (inches % 12 === 0 ? `${inches / 12} ft` : `${inches} in`);

/** Where a part number's pieces are cut: its stock and board numbers, and how many come from each board. */
function fromBoards(result: ConfigureResponse, partNumber: string): string {
  for (const stock of result.boardLayout ?? []) {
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
      note: parts[0].cutNote ?? '',
      count: parts.length,
      length: parts[0].lengthText,
      thickness: parts[0].thicknessText,
      width: parts[0].widthText,
      from: fromBoards(result!, partNumber),
    }))
    .sort((a, b) => a.letter.length - b.letter.length || a.letter.localeCompare(b.letter));
}

/**
 * "Do you have everything?": the boards and sheets to buy, then the hardware. The shopping list's `use` words are the
 * detail when it has them, and a sheet goes by its shopping name, which says its size ("3/4 plywood 4x8 ft sheet").
 */
export function buyRows(result: ConfigureResponse | null): BuyRow[] {
  if (!result) return [];
  const lines = new Map((result.shopping?.groups ?? []).flatMap((g) => g.lines.map((l) => [l.id, l] as const)));
  return [
    ...result.buyList.map((b) => {
      const line = lines.get(`${b.stock}@${b.length}`); // the server's id for a stock at a length
      return {
        id: `board:${b.stock}:${b.length}`,
        item: (b.kind === 'sheet' && line?.item) || `${stockName(b.stock)} × ${feet(b.length)}`,
        detail: line?.use ?? '',
        qty: `× ${b.count}`,
      };
    }),
    ...result.hardware.map((h) => ({
      id: `hardware:${h.code}`,
      item: h.name,
      detail: h.note ?? lines.get(h.code)?.use ?? '',
      qty: `× ${h.quantity}${h.unit === 'ft' ? ' ft' : ''}`,
    })),
  ];
}

const ODD: Record<string, string> = { foot: 'feet', shelf: 'shelves' };
const plural = (name: string) => name.replace(/(\w+)$/, (word) => ODD[word] ?? (word.endsWith('s') ? word : `${word}s`));

/** A part's name inside a sentence: "Back brace" to "back brace", "MDF top" as it is. */
export const lower = (name: string) => name.replace(/^[A-Z](?=[a-z])/, (c) => c.toLowerCase());

/** "1 rail", "4 rails", "8 strips between cabinets", "2 MDF tops". */
export function counted(count: number, name: string): string {
  const [what, ...where] = name.split(' between ');
  const many = count === 1 ? what : what.split(' and ').map(plural).join(' and ');
  return `${count} ${[many, ...where].join(' between ')}`;
}

interface CutPiece { letter: string; length: string; /** Share of the board, and where it starts, in percent. */ wide: number; at: number; ripped: boolean }

/** The boards to cut, the ones cut the same way drawn once with their number: a heading per stock and length. */
export function boardRows(result: ConfigureResponse | null) {
  return (result?.boardLayout ?? []).map(({ stock, boardLength, boardCount, boards }) => {
    const rows = new Map<string, { count: number; pieces: CutPiece[] }>();
    for (const board of boards) {
      const key = board.pieces.map((p) => `${p.partNumber}:${p.length}:${p.parts}`).join();
      const same = rows.get(key);
      if (same) {
        same.count++;
        continue;
      }
      let at = 0;
      const pieces = board.pieces.map((p) => {
        const wide = (p.length / boardLength) * 100;
        at += wide;
        return { letter: p.letter ?? '', length: inchText(p.length), wide, at: at - wide, ripped: p.parts > 1 };
      });
      rows.set(key, { count: 1, pieces });
    }
    return { title: `${counted(boardCount, 'board')}, ${stockName(stock)}, ${feet(boardLength)}`, rows: [...rows.values()] };
  });
}

/** The sheets to cut, each with its parts where the layout puts them, in percent of the sheet. */
export function sheetRows(result: ConfigureResponse | null) {
  return (result?.sheetLayout ?? []).map(({ stock, width, length, sheets }) => ({
    title: `${counted(sheets.length, 'sheet')}, ${result!.reference?.stock?.[stock]?.displayName ?? stockName(stock)}, ${width / 12} by ${length / 12} ft`,
    ratio: `${length} / ${width}`,
    look: result!.parts.find((p) => p.stock === stock)?.appearance ?? '',
    sheets: sheets.map(({ strips }) => {
      let across = 0;
      return strips.flatMap((strip) => {
        let along = 0;
        const from = across;
        across += strip.width + KERF;
        // shortcut: strips are ripped the long way; a plan with pictures and strips cut across needs its own turn here.
        return strip.parts.map((p) => {
          const at = p.at ?? { along, across: 0 };
          along += p.length + KERF;
          return {
            letter: p.letter ?? '', left: (at.along / length) * 100, top: ((from + at.across) / width) * 100,
            wide: (p.length / length) * 100, high: (p.width / width) * 100, slim: Math.min(p.length, p.width) < 6,
          };
        });
      });
    }),
  }));
}

/** Local storage key for a build's progress (ST-04 req 1): the same build always gets the same key. */
export function progressKey(result: ConfigureResponse, query: Record<string, string>): string {
  return `${planKeys(result.plan.id)}${result.plan.version}?${new URLSearchParams(query).toString()}`;
}

/** "Report a problem": the Support form with the message started. A mailto did nothing on a computer with no mail app (DF-013). */
export function reportLink(plan: string, step: { number: number; title: string }, address: string): string {
  return `/support?message=${encodeURIComponent(`${plan}, step ${step.number}: ${step.title}
${address}

What went wrong:
`)}`;
}

/** The support address the Legal page lists (EP-Site-Shell ST-06): where "Send a photo" writes to. */
export function mailto(subject: string, body: string): string {
  return `mailto:${CONTACTS[0].address}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(body)}`;
}

export interface UseRow {
  letter: string | null;
  name: string;
  count: number;
}

export interface StepCard {
  id: string;
  number: number;
  title: string;
  caption: string;
  people: number;
  check: string | null;
  caution: string | null;
  anchor: boolean;
  /** The parts it adds or works on, a row per part number. */
  uses: UseRow[];
  /** Where it sits: its phase, its place in it, and whether it opens the phase. */
  phaseId: string;
  phaseLabel: string;
  phaseNumber: number;
  place: number;
  of: number;
  first: boolean;
  /** What its still draws: the build so far, the step's own parts in the orange look. */
  still: Part[];
  view: Vec3 | null;
  /** The step's own parts, which the player draws instead of the build (CR-16); null draws the build. */
  layout: { parts: Part[]; extent: Extent } | null;
}

export interface PhaseChip {
  id: string;
  label: string;
  count: number;
}

export interface StepGuide {
  phases: PhaseChip[];
  steps: StepCard[];
}

/** The parts a step adds (their own `step`) and works on (`worksOn`), once each. */
function stepParts(step: AssemblyStep, parts: Part[]): Part[] {
  const works = new Set(step.worksOn ?? []);
  return parts.filter((p) => p.role !== 'context' && p.step != null && (p.step === step.number || works.has(p.id)));
}

/**
 * The model at a step: every part of an earlier step as it is, the step's own parts in the orange look. Containers keep
 * theirs (their shape depends on it). Nothing here names a plan: it reads `step` and `appearance`.
 */
function stillAt(step: AssemblyStep, parts: Part[]): Part[] {
  const mine = new Set(stepParts(step, parts).map((p) => p.id));
  return parts
    .filter((p) => mine.has(p.id) || p.role === 'context' || p.step == null || (p.step > 0 && p.step < step.number))
    .map((p) => (mine.has(p.id) && p.appearance !== 'container' && p.appearance !== 'clear'
      ? { ...p, appearance: 'reference-accent' as const } : p));
}

/**
 * A step's own layout (CR-16) and the box around it. The response marks these parts context, which the viewer would
 * ghost, so they are given back a solid role; their ids are marked so nothing morphs between them and the build.
 * The box has no size words, so the viewer draws it with no dimension lines.
 */
function layoutAt(layout: Part[]): { parts: Part[]; extent: Extent } {
  const parts = layout.map((p) => ({ ...p, id: `layout:${p.id}`, role: p.appearance === 'metal' ? ('reference' as const) : ('cut' as const) }));
  const low = (k: 'x' | 'y' | 'z') => Math.min(...parts.map((p) => p.min[k]));
  const high = (k: 'x' | 'y' | 'z') => Math.max(...parts.map((p) => p.min[k] + p.size[k]));
  const min = { x: low('x'), y: low('y'), z: low('z') };
  const size = { x: high('x') - min.x, y: high('y') - min.y, z: high('z') - min.z };
  return { parts, extent: { min, size, widthText: '', heightText: '', depthText: '' } };
}

/**
 * The step cards, grouped in phases in the order they first appear (ST-02 req 1, 2). A step with no `caption` isn't drawn
 * (AC8), so a response that carries them for some steps shows those and never fails.
 */
export function stepCards(result: ConfigureResponse | null): StepGuide {
  const shown = (result?.steps ?? []).filter((s) => !!s.caption);
  const label = (s: AssemblyStep) => s.phase || 'Steps';
  const names = [...new Set(shown.map(label))];
  const phases = names.map((name, i) => ({ id: `phase-${i + 1}`, label: name, count: shown.filter((s) => label(s) === name).length }));
  const placed = new Map<string, number>();
  const parts = result?.parts ?? [];
  const cards = shown.map((s) => {
    const phase = phases[names.indexOf(label(s))];
    const place = (placed.get(phase.id) ?? 0) + 1;
    placed.set(phase.id, place);
    const groups = new Map<string, Part[]>();
    for (const p of stepParts(s, parts)) groups.set(p.partNumber, [...(groups.get(p.partNumber) ?? []), p]);
    return {
      id: `step-${s.number}`,
      number: s.number,
      title: s.title,
      caption: s.caption!,
      people: s.people ?? 1,
      check: s.check ?? null,
      caution: s.caution ?? null,
      /** Fastens the build to the wall: badge and required tick (ST-10). */
      anchor: !!s.anchor,
      // In letter order (A to Z, then AA), parts with no letter last.
      // A group of parts (a hinge's two leaves) is one item, as the server counts it (CR-30).
      uses: [...groups.values()]
        .map((g) => ({ letter: g[0].letter ?? null, name: commonName(g.map((p) => p.name)), count: new Set(g.map((p) => p.group ?? p.id)).size }))
        .sort((a, b) => (a.letter ? 0 : 1) - (b.letter ? 0 : 1) || (a.letter?.length ?? 0) - (b.letter?.length ?? 0) || (a.letter ?? '').localeCompare(b.letter ?? '')),
      phaseId: phase.id,
      phaseLabel: phase.label,
      phaseNumber: names.indexOf(phase.label) + 1,
      place,
      of: phase.count,
      first: place === 1,
      still: stillAt(s, parts),
      layout: s.layout?.length ? layoutAt(s.layout) : null,
      view: s.view ?? null,
    };
  });
  return { phases, steps: cards };
}
