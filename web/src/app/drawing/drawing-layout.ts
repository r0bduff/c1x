/*
 * Turns a build's parts into a flat drawing (EP-Drawings/ST-01): one function, plain numbers in, screen
 * pixels out, so the same parts and width always give the same drawing. No plan knowledge (ADR 1) and no
 * three.js: the outline comes from viewer/part-outline.ts, which the 3D model uses too.
 */
import type { Axis, Check, Extent, Part, PlanView, SummaryValue } from '../api/models';
import { builtUp } from '../length/length';
import { partOutline } from '../viewer/part-outline';

/** Room in pixels around the build, for the sizes and height marks EP-Drawings/ST-02 writes there. */
export const MARGIN = { left: 72, right: 56, top: 16, bottom: 40 };

/** What the answer says besides the parts: its tables (for the height marks) and its checks (for the limit lines). */
export interface Notes {
  summary: SummaryValue[];
  checks: Check[];
}

/** 0.4 draws the front only (DR-D3); a plan that declares another direction gets no figure. */
export const canDraw = (view: PlanView): boolean => view.direction === 'front';

/** How a shape is painted: the 3D model's look for the part, or a reference outline (a part that is only there for scale). */
export type Paint = 'lumber' | 'lumber-treated' | 'sheet' | 'reference';

export interface Shape {
  id: string;
  paint: Paint;
  /** Corners in pixels, x right and y down from the drawing's top left. */
  points: [number, number][];
}

export interface Drawing {
  /** Exactly the width given. */
  width: number;
  height: number;
  /** Pixels per inch, the same across and up. */
  scale: number;
  /** Pixel position of the build's left and right edges, and of the floor (world y = 0). */
  left: number;
  right: number;
  floor: number;
  /** In paint order: farthest first, then the reference outlines last. */
  shapes: Shape[];
  /** The sizes, height marks and limit lines written on it, with the label text each one reads. */
  dimensions: Dimension[];
  slopeNotes: string[];
}

/** A line in pixels: x1, y1, x2, y2. */
export type Line = [number, number, number, number];

/** 12 px text centred on (x, y), `turned` a quarter turn up the page; `gap` is the paper-coloured patch behind it. */
export interface Label {
  /** The API's text, whole: what the screen reader says. */
  text: string;
  /** The same text with its fraction split out to draw built up (ST-07, DF-004); null when it has none. */
  frac: { before: string; gap: string; num: string; den: string; after: string } | null;
  x: number;
  y: number;
  turned: boolean;
  gap: { x: number; y: number; width: number; height: number } | null;
}

/** `size` an overall size and `mark` a height tick (both orange); `limit` a dashed graphite line; `over` the same in red. */
export interface Dimension {
  kind: 'size' | 'mark' | 'limit' | 'over';
  lines: Line[];
  /** Null when the API sent no text for it: the line stays and nothing is guessed. */
  label: Label | null;
}

const AXES: Axis[] = ['x', 'y', 'z'];
/** The two axes a turn about the key axis moves, in the order a positive turn carries the first toward the second. */
const TURNS: Record<Axis, [Axis, Axis]> = { x: ['y', 'z'], y: ['z', 'x'], z: ['x', 'y'] };
const LOOKS = ['lumber', 'lumber-treated', 'sheet'];
/** MDF and laminate are sheet goods (CR-19). */
const paintOf = (look: string): Paint =>
  look === 'mdf' || look === 'laminate' ? 'sheet' : LOOKS.includes(look) ? (look as Paint) : 'lumber';

/** A tilt out of the blank's face plane (CR-36). */
function tiltOf(part: Part) {
  const turn = part.rotation;
  return turn?.about === 'length' || turn?.about === 'width' ? turn : null;
}

/**
 * The part seen from the front, as world [x, y] corners. Face-on (thickness along z) it is the true outline,
 * turned and clipped as the 3D model draws it; otherwise the rectangle that covers the finished outline.
 */
function silhouette(part: Part): [number, number][] {
  if (tiltOf(part)) {
    const { x, y } = part.min;
    const right = x + part.size.x;
    const top = y + part.size.y;
    return [[x, y], [right, y], [right, top], [x, top]];
  }

  const axis = AXES.find((a) => part.orientation[a] === 'thickness') ?? 'z';
  const centre = { x: part.min.x + part.size.x / 2, y: part.min.y + part.size.y / 2, z: part.min.z + part.size.z / 2 };
  // Same turn as the 3D model (part-shapes.ts): the angle is about the thickness axis, and about y it runs the other way.
  const angle = part.rotation ? Math.atan2(part.rotation.rise, part.rotation.run) * (axis === 'y' ? -1 : 1) : 0;
  const [a, b] = TURNS[axis];
  const [cos, sin] = [Math.cos(angle), Math.sin(angle)];

  const corners = partOutline(part).map(([pu, pv]) => {
    const p: Record<Axis, number> = { x: 0, y: 0, z: 0 };
    p[part.faceAxes.u] = pu;
    p[part.faceAxes.v] = pv;
    [p[a], p[b]] = [p[a] * cos - p[b] * sin, p[a] * sin + p[b] * cos];
    return p;
  });
  if (axis === 'z') return corners.map((p) => [centre.x + p.x, centre.y + p.y]);

  // The face has no extent along its own thickness axis, so that side of the rectangle is half the thickness each way.
  const span = (k: 'x' | 'y') =>
    axis === k ? [-part.thickness / 2, part.thickness / 2] : [Math.min(...corners.map((p) => p[k])), Math.max(...corners.map((p) => p[k]))];
  const [[x0, x1], [y0, y1]] = [span('x'), span('y')];
  return [[centre.x + x0, centre.y + y0], [centre.x + x1, centre.y + y0], [centre.x + x1, centre.y + y1], [centre.x + x0, centre.y + y1]];
}

/** Depths in millionths of an inch, so float noise (1e-15) never decides an order. */
const depth = (z: number) => Math.round(z * 1e6);
/** Farther from the viewer first (front view: smaller z), so nearer parts paint over them (DR-D8). The id keeps ties in one order. */
const byDepth = (p: Part, q: Part) =>
  depth(p.min.z + p.size.z) - depth(q.min.z + q.size.z) || depth(p.min.z) - depth(q.min.z) || (p.id < q.id ? -1 : p.id > q.id ? 1 : 0);

/**
 * The drawing of `parts` seen as `view` says, `width` pixels wide, or null when there is nothing to draw
 * (no parts, no extent, a width too small for the margins, a direction 0.4 doesn't draw).
 */
export function layoutDrawing(
  parts: Part[],
  view: PlanView,
  extent: Extent | null,
  width: number,
  notes: Notes = { summary: [], checks: [] },
): Drawing | null {
  if (!canDraw(view) || !extent || parts.length === 0) return null;
  // A front view shows x (across) and y (up); a limit on z has nothing to draw. The drawing grows to hold a limit beyond the build.
  const limits = notes.checks.flatMap((c) => (c.limit && c.limit.axis !== 'z' && Number.isFinite(c.limit.value) ? [{ check: c, ...c.limit }] : []));
  const buildTop = extent.min.y + extent.size.y;
  const buildRight = extent.min.x + extent.size.x;
  const top = Math.max(buildTop, ...limits.filter((l) => l.axis === 'y').map((l) => l.value));
  const worldRight = Math.max(buildRight, ...limits.filter((l) => l.axis === 'x').map((l) => l.value));
  const scale = (width - MARGIN.left - MARGIN.right) / (worldRight - extent.min.x);
  if (!Number.isFinite(scale) || scale <= 0) return null;

  const bottom = Math.min(0, extent.min.y);
  const toPixels = ([x, y]: [number, number]): [number, number] => [
    MARGIN.left + (x - extent.min.x) * scale,
    MARGIN.top + (top - y) * scale,
  ];
  const shape = (part: Part, paint: Paint): Shape => ({ id: part.id, paint, points: silhouette(part).map(toPixels) });

  const cut = parts.filter((p) => p.role === 'cut').sort(byDepth);
  const reference = view.showReference ? parts.filter((p) => p.role === 'reference').sort(byDepth) : [];
  const left = MARGIN.left;
  const right = width - MARGIN.right;
  const floor = MARGIN.top + top * scale;
  const base = MARGIN.top + (top - bottom) * scale;
  return {
    width,
    height: base + MARGIN.bottom,
    scale,
    left,
    right,
    floor,
    shapes: [
      ...cut.map((p) => shape(p, paintOf(p.appearance))),
      ...reference.map((p) => shape(p, 'reference')),
    ],
    slopeNotes: [...new Set([...cut, ...reference].flatMap((p) => {
      const turn = tiltOf(p);
      if (!turn) return [];
      // Degrees, because only the ratio of rise to run means anything: a plan may send a sine and a cosine.
      const degrees = Math.abs((Math.atan2(turn.rise, turn.run) * 180) / Math.PI).toFixed(1);
      return [`${p.letter ?? p.partNumber} — Slope ${degrees}° about ${turn.about}`];
    }))],
    dimensions: [
      ...sizes(extent, { left, right: MARGIN.left + extent.size.x * scale, edge: right, base, top: MARGIN.top + (top - buildTop) * scale, bottom: MARGIN.top + (top - extent.min.y) * scale }),
      ...marks(view, notes.summary, left, floor, scale),
      ...limitLines(limits, { left, right, floor, base, scale, minX: extent.min.x }),
    ],
  };
}

/** Mono 12 px letters are 7.2 px wide; a label's gap adds 4 px each side. */
const LETTER = 7.2;
const PAD = 4;
const TICK = 4;
/** Built-up fraction digits are drawn at 0.7 of the text size and the slash at 0.8 (plan-drawing.ts). */
const textWidth = (text: string, frac?: Label['frac']) =>
  frac ? (frac.before.length + frac.after.length + 1) * LETTER + (frac.num.length + frac.den.length) * 0.7 * LETTER + 0.8 * LETTER : text.length * LETTER;

/** `core` is the length text the fraction is built from; `prefix` and `suffix` are plain words around it. */
function label(core: string, x: number, y: number, turned: boolean, gap: boolean, prefix = '', suffix = ''): Label | null {
  if (!core) return null;
  const text = prefix + core + suffix;
  const frac = labelFrac(core, prefix, suffix);
  const [w, h] = [textWidth(text, frac) + 2 * PAD, 16];
  const patch = turned ? { x: x - h / 2, y: y - w / 2, width: h, height: w } : { x: x - w / 2, y: y - h / 2, width: w, height: h };
  return { text, frac, x, y, turned, gap: gap ? patch : null };
}

const labelFrac = (core: string, prefix = '', suffix = ''): Label['frac'] => {
  const b = builtUp(core);
  return b ? { before: prefix + b.before, gap: b.gap, num: b.numerator, den: b.denominator, after: suffix } : null;
};

/** An orange line with a 45° tick across each end. */
const ticked = (x1: number, y1: number, x2: number, y2: number): Line[] => [
  [x1, y1, x2, y2],
  [x1 - TICK, y1 + TICK, x1 + TICK, y1 - TICK],
  [x2 - TICK, y2 + TICK, x2 + TICK, y2 - TICK],
];

/** The API's text for a size, with " in" added if it came without a unit (as the 3D model's labels do). */
const sizeText = (text: string) => (/\d$/.test(text) ? `${text} in` : text);

/** The overall width under the build and its height up the right side, outside every part. */
function sizes(extent: Extent, at: { left: number; right: number; edge: number; base: number; top: number; bottom: number }): Dimension[] {
  const y = at.base + 22;
  const x = at.edge + 24;
  return [
    { kind: 'size', lines: ticked(at.left, y, at.right, y), label: label(sizeText(extent.widthText), (at.left + at.right) / 2, y, false, true) },
    { kind: 'size', lines: ticked(x, at.top, x, at.bottom), label: label(sizeText(extent.heightText), x, (at.top + at.bottom) / 2, true, true) },
  ];
}

/** One tick and label on the left for each row of the view's named table, at that row's own height. */
function marks(view: PlanView, summary: SummaryValue[], left: number, floor: number, scale: number): Dimension[] {
  if (!view.heightMarks) return [];
  const { table, column } = view.heightMarks;
  const found = summary.find((s) => s.kind === 'table' && s.key === table);
  const index = found?.kind === 'table' ? found.columns.indexOf(column) : -1;
  if (found?.kind !== 'table' || index < 0) return [];
  return found.rows.flatMap((row): Dimension[] => {
    const cell = row[index];
    if (cell?.kind !== 'number') return [];
    const y = floor - cell.value * scale;
    return [{ kind: 'mark', lines: [[left - 10, y, left - 4, y]], label: label(cell.text, left - 14 - textWidth(cell.text, labelFrac(cell.text)) / 2, y, false, false) }];
  });
}

/** A dashed line for each size limit the engine's checks carry: red and marked "over" unless that check passes. */
function limitLines(
  limits: { check: Check; axis: Axis; value: number; valueText: string; label: string }[],
  at: { left: number; right: number; floor: number; base: number; scale: number; minX: number },
): Dimension[] {
  return limits.map(({ check, axis, value, valueText, label: name }): Dimension => {
    const over = check.status !== 'ok';
    const [prefix, suffix] = [`${name} `, over ? ' over' : ''];
    const gapWidth = textWidth(prefix + valueText + suffix, labelFrac(valueText, prefix, suffix)) + 2 * PAD;
    if (axis === 'y') {
      const y = at.floor - value * at.scale;
      const x = Math.max(at.right - gapWidth / 2, at.left + gapWidth / 2); // the right end of the line, inside the drawing
      return { kind: over ? 'over' : 'limit', lines: [[at.left - 8, y, at.right + 8, y]], label: label(valueText, x, y, false, true, prefix, suffix) };
    }
    const x = MARGIN.left + (value - at.minX) * at.scale;
    return { kind: over ? 'over' : 'limit', lines: [[x, MARGIN.top, x, at.base]], label: label(valueText, x, MARGIN.top + gapWidth / 2 + PAD, true, true, prefix, suffix) };
  });
}
