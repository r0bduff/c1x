// @ts-check
/*
 * STAND-IN for the tote-wall@1 generator (docs/superpowers/specs/2026-12-06-plan-engine-design.md §5.3).
 * The real one is C# in Plans.Core; this exists only so the 3D model can be built and reviewed on its own.
 * It returns the same shape the spec describes: parts with part numbers, roles, stock, sizes and positions.
 *
 * Construction: a front frame and a back frame, each a 2x4 stringer laid flat under the bottom row and over
 * the top row with 2x4 uprights on edge between them (Robert, 2026-12-06: the rack must stand on its own).
 * Rails (CLAUDE.md §6) tie the frames together: a 2x4 ripped
 * in half, one against each upright inside the bay, lip of the tote riding on the rail top.
 * Coordinates: inches, Y up, origin = floor at the back-left corner, X along the wall, Z out into the room.
 *
 * Open design questions are inputs here, with Robert's build as the defaults, not decisions:
 * rack depth (= tote depth) and saw kerf.
 */

/** @typedef {{ x: number, y: number, z: number }} Vec3 */

/**
 * @typedef {object} Part
 * @property {string} id            unique within the build, stable across resizes ("rail-b2-r3-L")
 * @property {string} partNumber    shared by identical parts ("R-01")
 * @property {string} name          "Rail", "Bin · Bay 2 · Row 3"
 * @property {'cut' | 'reference'} role   cut = lumber you cut; reference = shown, not built (totes)
 * @property {string} stock         "2x4", "2x4, ripped", tote model
 * @property {number} length        along the grain / longest
 * @property {number} width
 * @property {number} thickness
 * @property {Vec3} min             lowest corner, world axes
 * @property {Vec3} size            extent along world axes (orientation already applied)
 * @property {'lumber' | 'container'} appearance
 * @property {'grow' | 'drop' | 'slide-in'} assemble
 * @property {number} step          assembly step that installs it
 * @property {{ lipHeight: number, rim: number, bottomInset: { x: number, z: number } }} [container]
 *           container shape hints (visual only; reference parts are not cut)
 */

/** Greenmade 27 gal (Costco), measured from Robert's build (CLAUDE.md §6). */
export const GREENMADE_27 = {
  name: 'Greenmade 27 gal (Costco)',
  rimWidth: 20.25,
  depth: 30,
  height: 14.5, // with lid
  lipHeight: 12.875, // bottom to underside of lip
  rim: 1.25,
  bottomInset: { x: 1, z: 1.25 }, // taper, per side (visual)
};

export const LUMBER = { thickness: 1.5, width: 3.5, kerf: 0.125 };

export const DEFAULTS = {
  bays: 5,
  rows: 5,
  /**
   * One even clearance: above the bottom stringer, between stacked totes, and under the top stringer.
   * 1 1/2 in matches SnapFind's spacing (16 3/4 in rail pitch for a 15 1/4 in tote) and slides comfortably.
   */
  gap: 1.5,
  bayOpening: 21,
  rackDepth: GREENMADE_27.depth,
  tote: GREENMADE_27,
};

/**
 * @param {Partial<typeof DEFAULTS>} [input]
 */
export function generateToteWall(input = {}) {
  const p = { ...DEFAULTS, ...input };
  const { bays, rows, gap, bayOpening, rackDepth, tote } = p;
  const s = LUMBER;

  const pitch = s.thickness + bayOpening;
  const railWidth = (s.width - s.kerf) / 2;
  const overallWidth = (bays + 1) * s.thickness + bays * bayOpening;
  // Front and back frames: a 2x4 stringer laid flat under the bottom row and over the top row, uprights
  // standing between them. The same gap sits under the bottom tote, between totes and over the top tote.
  const base = s.thickness; // top of the bottom stringer
  const railTops = Array.from({ length: rows }, (_, n) => base + gap + tote.lipHeight + n * (tote.height + gap));
  const topStringerBottom = railTops[rows - 1] + (tote.height - tote.lipHeight) + gap;
  const uprightLength = topStringerBottom - base;
  const overallHeight = topStringerBottom + s.thickness;

  /** @type {Part[]} */
  const parts = [];

  for (const side of /** @type {const} */ (['back', 'front'])) {
    const z = side === 'back' ? 0 : rackDepth - s.width;
    for (const level of /** @type {const} */ (['bottom', 'top'])) {
      parts.push({
        id: `stringer-${level}-${side}`,
        partNumber: 'S-01',
        name: `Stringer · ${level} ${side}`,
        role: 'cut',
        stock: '2x4',
        length: overallWidth,
        width: s.width,
        thickness: s.thickness,
        min: { x: 0, y: level === 'bottom' ? 0 : topStringerBottom, z },
        size: { x: overallWidth, y: s.thickness, z: s.width },
        appearance: 'lumber',
        assemble: level === 'bottom' ? 'slide-in' : 'drop',
        step: 1,
      });
    }
    for (let i = 0; i <= bays; i++) {
      parts.push({
        id: `upright-${i}-${side}`,
        partNumber: 'U-01',
        name: 'Upright',
        role: 'cut',
        stock: '2x4',
        length: uprightLength,
        width: s.width,
        thickness: s.thickness,
        min: { x: i * pitch, y: base, z },
        size: { x: s.thickness, y: uprightLength, z: s.width },
        appearance: 'lumber',
        assemble: 'grow',
        step: 1,
      });
    }
  }

  for (let b = 0; b < bays; b++) {
    const bayLeft = s.thickness + b * pitch;
    railTops.forEach((top, n) => {
      for (const side of /** @type {const} */ (['L', 'R'])) {
        parts.push({
          id: `rail-b${b + 1}-r${n + 1}-${side}`,
          partNumber: 'R-01',
          name: 'Rail',
          role: 'cut',
          stock: '2x4, ripped',
          length: rackDepth,
          width: railWidth,
          thickness: s.thickness,
          min: { x: side === 'L' ? bayLeft : bayLeft + bayOpening - s.thickness, y: top - railWidth, z: 0 },
          size: { x: s.thickness, y: railWidth, z: rackDepth },
          appearance: 'lumber',
          assemble: 'drop',
          step: 2,
        });
      }
      parts.push({
        id: `bin-b${b + 1}-r${n + 1}`,
        partNumber: 'B-01',
        name: `Bin · Bay ${b + 1} · Row ${n + 1}`,
        role: 'reference',
        stock: tote.name,
        length: tote.depth,
        width: tote.rimWidth,
        thickness: tote.height,
        min: { x: bayLeft + (bayOpening - tote.rimWidth) / 2, y: top - tote.lipHeight, z: 0 },
        size: { x: tote.rimWidth, y: tote.height, z: tote.depth },
        appearance: 'container',
        assemble: 'slide-in',
        step: 3,
        container: { lipHeight: tote.lipHeight, rim: tote.rim, bottomInset: tote.bottomInset },
      });
    });
  }

  return {
    plan: 'tote-wall@1 (stand-in)',
    inputs: p,
    parts,
    summary: {
      overallWidth,
      overallHeight,
      overallDepth: rackDepth,
      railTops,
      bins: bays * rows,
    },
  };
}

/** Inches to the nearest 1/16, e.g. 13.375 → "13 3/8". Stand-in for the Plans.Core formatter. */
export function inches(value) {
  const sixteenths = Math.round(value * 16);
  const whole = Math.floor(sixteenths / 16);
  let num = sixteenths % 16;
  let den = 16;
  while (num && num % 2 === 0) {
    num /= 2;
    den /= 2;
  }
  return `${num ? (whole ? `${whole} ${num}/${den}` : `${num}/${den}`) : whole}″`;
}
