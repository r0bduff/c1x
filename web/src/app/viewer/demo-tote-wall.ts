import { ViewerBox } from './viewer-box';

/*
 * DEMO DATA, DESIGN PREVIEW ONLY. From docs/design/reference/parts-viewer.js.
 *
 * This file is front-end plan geometry, which ADR 1 says must not exist. It's here so the screens can be
 * built and reviewed before the engine (M1) and configure endpoint (M2) exist. When they do:
 *   - the parameter list below becomes the plan's parameter schema (ADR 2, CLAUDE.md §5 PlanParameter),
 *   - the viewer gets its boxes from the API's Part list (one adapter: Part -> ViewerBox),
 *   - rail heights, totals, warnings and fraction labels come from the API's response,
 *   - and this file is deleted.
 *
 * It's written the way the C# generator should be: every part's size and position is derived from named
 * inputs (the parameters, the tote spec and the lumber spec), never from a literal. Change any input and
 * every part that depends on it resizes. Each part group lists the inputs that drive it ("drivenBy").
 *
 * Placeholders for open requirements: rack depth, the rip/kerf rail size, top clearance and the top plates.
 */

// ---------------------------------------------------------------------------------------------------------
// Reference data (ADR 5: this lives in the database later)
// ---------------------------------------------------------------------------------------------------------

export interface ToteSpec {
  name: string;
  /** Overall width including the rim. */
  rimWidth: number;
  depth: number;
  /** Height with the lid on. */
  height: number;
  /** Bottom of the tote to the underside of the lip. The lip rides on the rail top. */
  lipHeight: number;
  /** How far the rim sticks out past the body on each side. */
  rim: number;
  /** How much narrower the bottom is than the top of the body, per side (totes taper so they nest). */
  bottomInset: { x: number; z: number };
}

/** Robert's tote; CLAUDE.md §6. */
export const GREENMADE_27: ToteSpec = {
  name: 'Greenmade 27 gal (Costco)',
  rimWidth: 20.25,
  depth: 30,
  height: 14.5,
  lipHeight: 12.875,
  rim: 1.25,
  bottomInset: { x: 1, z: 1.25 },
};

export const TOTES: ToteSpec[] = [GREENMADE_27];

/** Actual (not nominal) lumber sizes. */
export const LUMBER = {
  twoByFour: { thickness: 1.5, width: 3.5, label: '2x4' },
  /** Table saw blade kerf, lost when a 2x4 is ripped into two rails. */
  kerf: 0.125,
} as const;

// ---------------------------------------------------------------------------------------------------------
// Parameters (ADR 2: the plan declares its schema; the form is built from it)
// ---------------------------------------------------------------------------------------------------------

export type ToteRackKey = 'bays' | 'rows' | 'floorGap' | 'toteGap' | 'bayOpening' | 'rackDepth' | 'topClearance';

export interface ToteRackParameter {
  key: ToteRackKey;
  label: string;
  hint: string;
  unit: 'count' | 'in';
  min: number;
  max: number;
  step: number;
  default: number;
}

export const TOTE_RACK_PARAMETERS: ToteRackParameter[] = [
  { key: 'bays', label: 'Bays', hint: 'Columns of totes.', unit: 'count', min: 1, max: 8, step: 1, default: 5 },
  { key: 'rows', label: 'Rows', hint: 'Totes per column.', unit: 'count', min: 1, max: 6, step: 1, default: 5 },
  { key: 'floorGap', label: 'Floor gap', hint: 'Space under the bottom tote.', unit: 'in', min: 0, max: 6, step: 0.125, default: 0.5 },
  { key: 'toteGap', label: 'Tote gap', hint: 'Air between stacked totes.', unit: 'in', min: 0.25, max: 3, step: 0.125, default: 0.75 },
  { key: 'bayOpening', label: 'Bay opening', hint: 'Clear space between uprights.', unit: 'in', min: 20.5, max: 24, step: 0.125, default: 21 },
  { key: 'rackDepth', label: 'Rack depth', hint: 'Front of the uprights to the wall; also the rail length.', unit: 'in', min: 18, max: 36, step: 0.5, default: 30 },
  { key: 'topClearance', label: 'Top clearance', hint: 'Room above the top lid, under the top plate.', unit: 'in', min: 0.5, max: 12, step: 0.25, default: 1.5 },
];

export type ToteRackParams = Record<ToteRackKey, number> & { tote: ToteSpec };

export const DEFAULT_PARAMS: ToteRackParams = {
  ...(Object.fromEntries(TOTE_RACK_PARAMETERS.map((p) => [p.key, p.default])) as Record<ToteRackKey, number>),
  tote: GREENMADE_27,
};

/** Snap to the parameter's step and keep it inside its limits. Bad input falls back to the default. */
export function clampParam(p: ToteRackParameter, value: number): number {
  if (!Number.isFinite(value)) return p.default;
  const snapped = Math.round(value / p.step) * p.step;
  return Math.min(p.max, Math.max(p.min, snapped));
}

// ---------------------------------------------------------------------------------------------------------
// Output
// ---------------------------------------------------------------------------------------------------------

/** One line of the parts list: every part in a group is the same cut. */
export interface PartGroup {
  group: string;
  name: string;
  stock: string;
  qty: number;
  /** Along the grain. */
  length: number;
  width: number;
  thickness: number;
  /** The parameters that change this part's size or count, by label. */
  drivenBy: string[];
  /** Reference objects (totes) that you buy, not cut. */
  context?: boolean;
}

export interface DemoToteWall {
  params: ToteRackParams;
  boxes: ViewerBox[];
  parts: PartGroup[];
  railTops: number[];
  overallWidth: number;
  overallHeight: number;
  overallDepth: number;
  /** Advisory only (ADR 7 calls these Warning-severity validation messages). */
  warnings: string[];
}

// ---------------------------------------------------------------------------------------------------------
// The generator
// ---------------------------------------------------------------------------------------------------------

export function demoToteWall(input: Partial<ToteRackParams> = {}): DemoToteWall {
  const p: ToteRackParams = { ...DEFAULT_PARAMS, ...input };
  const { bays, rows, floorGap, toteGap, bayOpening, rackDepth, topClearance, tote } = p;
  const stud = LUMBER.twoByFour;

  // Derived dimensions. Each is one line, named, so the C# port is mechanical.
  const pitch = stud.thickness + bayOpening; // upright to upright
  const rowPitch = tote.height + toteGap;
  const railThickness = stud.thickness; // across the bay (X)
  const railWidth = (stud.width - LUMBER.kerf) / 2; // up the wall (Y): half a 2x4 after the rip
  const railLength = rackDepth; // back upright to front upright
  const railTops = Array.from({ length: rows }, (_, n) => floorGap + tote.lipHeight + n * rowPitch); // CLAUDE.md §6
  const lidAboveLip = tote.height - tote.lipHeight;
  const uprightHeight = railTops[rows - 1] + lidAboveLip + topClearance;
  const overallWidth = (bays + 1) * stud.thickness + bays * bayOpening;
  const overallHeight = uprightHeight + stud.thickness; // top plates lie flat on the uprights
  const bodyTopWidth = tote.rimWidth - 2 * tote.rim;
  const betweenRails = bayOpening - 2 * railThickness;
  const lipBearing = (tote.rimWidth - betweenRails) / 2; // how much lip rests on each rail

  const boxes: ViewerBox[] = [];
  const add = (box: ViewerBox) => boxes.push(box);

  // Uprights: a 2x4 on edge at the back (against the wall) and one at the front of every line.
  for (let i = 0; i <= bays; i++) {
    const x = i * pitch;
    const size = { x: stud.thickness, y: uprightHeight, z: stud.width };
    add({ id: `up-back-${i}`, group: 'upright', kind: 'upright', size, min: { x, y: 0, z: 0 }, assemble: 'grow', delay: i * 0.06 });
    add({
      id: `up-front-${i}`, group: 'upright', kind: 'upright', size,
      min: { x, y: 0, z: rackDepth - stud.width }, assemble: 'grow', delay: i * 0.06 + 0.03,
    });
  }

  for (let b = 0; b < bays; b++) {
    const bayLeft = stud.thickness + b * pitch;
    railTops.forEach((top, n) => {
      // Rails: one against each upright, inside the bay, top edge at the rail height.
      const railDelay = 0.45 + n * 0.05 + b * 0.02;
      const railSize = { x: railThickness, y: railWidth, z: railLength };
      add({ id: `rail-${b}-${n}-l`, group: 'rail', kind: 'rail', size: railSize, min: { x: bayLeft, y: top - railWidth, z: 0 }, assemble: 'drop', delay: railDelay });
      add({
        id: `rail-${b}-${n}-r`, group: 'rail', kind: 'rail', size: railSize,
        min: { x: bayLeft + bayOpening - railThickness, y: top - railWidth, z: 0 }, assemble: 'drop', delay: railDelay,
      });

      // Tote (context): centred in the bay, lip on the rails, pushed to the back.
      const toteLeft = bayLeft + (bayOpening - tote.rimWidth) / 2;
      const toteDelay = 0.95 + (b * rows + n) * 0.035;
      add({
        id: `tote-${b}-${n}`, group: 'tote', kind: 'context-body', assemble: 'slide-in', delay: toteDelay,
        size: { x: bodyTopWidth, y: tote.lipHeight, z: tote.depth - 2 * tote.rim },
        min: { x: toteLeft + tote.rim, y: top - tote.lipHeight, z: tote.rim },
        taper: { bottom: tote.bottomInset },
      });
      add({
        id: `lid-${b}-${n}`, group: 'tote', kind: 'context-lid', assemble: 'slide-in', delay: toteDelay,
        size: { x: tote.rimWidth, y: lidAboveLip, z: tote.depth },
        min: { x: toteLeft, y: top, z: 0 },
        taper: { top: { x: 0.75, z: 0.75 } },
      });
    });
  }

  // Top plates: a 2x4 laid flat across the tops of the back uprights and the front uprights.
  const plateSize = { x: overallWidth, y: stud.thickness, z: stud.width };
  const plateDelay = 0.45 + rows * 0.05 + bays * 0.02;
  add({ id: 'plate-back', group: 'top-plate', kind: 'rail', size: plateSize, min: { x: 0, y: uprightHeight, z: 0 }, assemble: 'drop', delay: plateDelay });
  add({
    id: 'plate-front', group: 'top-plate', kind: 'rail', size: plateSize,
    min: { x: 0, y: uprightHeight, z: rackDepth - stud.width }, assemble: 'drop', delay: plateDelay + 0.05,
  });

  const parts: PartGroup[] = [
    {
      group: 'upright', name: 'Upright', stock: stud.label, qty: (bays + 1) * 2,
      length: uprightHeight, width: stud.width, thickness: stud.thickness,
      drivenBy: ['Bays', 'Rows', 'Floor gap', 'Tote gap', 'Top clearance', 'Tote'],
    },
    {
      group: 'rail', name: 'Rail', stock: `${stud.label}, ripped`, qty: bays * rows * 2,
      length: railLength, width: railWidth, thickness: railThickness,
      drivenBy: ['Bays', 'Rows', 'Rack depth'],
    },
    {
      group: 'top-plate', name: 'Top plate', stock: stud.label, qty: 2,
      length: overallWidth, width: stud.width, thickness: stud.thickness,
      drivenBy: ['Bays', 'Bay opening'],
    },
    {
      group: 'tote', name: 'Tote', stock: tote.name, qty: bays * rows,
      length: tote.depth, width: tote.rimWidth, thickness: tote.height,
      drivenBy: ['Bays', 'Rows', 'Tote'], context: true,
    },
  ];

  const warnings: string[] = [];
  if (betweenRails < bodyTopWidth + 0.125) {
    warnings.push(`The tote body is ${fmt(bodyTopWidth)} wide but the rails leave only ${fmt(betweenRails)}. Widen the bay opening.`);
  } else if (lipBearing <= 0) {
    warnings.push(`The rails are ${fmt(betweenRails)} apart, wider than the ${fmt(tote.rimWidth)} tote rim, so totes fall through. Narrow the bay opening.`);
  } else if (lipBearing < 0.5) {
    warnings.push(`Only ${fmt(lipBearing)} of the tote lip rests on each rail. Narrow the bay opening.`);
  }
  if (rackDepth < tote.depth * 0.75) {
    warnings.push(`Rails are ${fmt(railLength)} long under a ${fmt(tote.depth)} tote, so the front hangs off when it's pushed in.`);
  }

  return { params: p, boxes, parts, railTops, overallWidth, overallHeight, overallDepth: rackDepth, warnings };
}

const fmt = (inches: number) => demoInches(inches);

/**
 * TEMPORARY display helper: inches to "13 3/8 in", nearest 1/16. The real formatter is Robert's,
 * in Plans.Core (M1, ADR 3); once the API sends formatted values this goes away with the rest of the file.
 */
export function demoInches(value: number, unit = true): string {
  const sixteenths = Math.round(value * 16);
  const whole = Math.floor(sixteenths / 16);
  let num = sixteenths % 16;
  let den = 16;
  while (num > 0 && num % 2 === 0) {
    num /= 2;
    den /= 2;
  }
  const text = num === 0 ? `${whole}` : whole === 0 ? `${num}/${den}` : `${whole} ${num}/${den}`;
  return unit ? `${text} in` : text;
}
