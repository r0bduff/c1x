// @ts-check
/*
 * STAND-IN generator for a cordless tool organizer (see README.md in this folder).
 * Prototype only: the real one would be C# in Plans.Core. Same part shape as ../tote-wall-model.
 *
 * Coordinates: inches, Y up. Origin = bottom of the unit at the back-left corner (the face against the wall),
 * X along the wall to the right, Z out into the room. Drills hang below y = 0 by design.
 */

/** @typedef {{ x: number, y: number, z: number }} Vec3 */
/** @typedef {'x' | 'y' | 'z'} Axis */

/**
 * Cuts made in a panel's blank. (u, v) are the part's two face axes: the world axes other than `faceAxis`,
 * taken in x → y → z order, measured from the part's `min`. The cut list still uses the rectangular blank.
 * @typedef {{ type: 'hole', u: number, v: number, diameter: number }
 *   | { type: 'slot', edge: 'v-max', u: number, width: number, length: number }
 *   | { type: 'clip', corner: 'u-max v-max', du: number, dv: number }} Feature
 */

/**
 * @typedef {object} Part
 * @property {string} id
 * @property {string} partNumber
 * @property {string} name
 * @property {'cut' | 'reference'} role
 * @property {string} stock
 * @property {number} length
 * @property {number} width
 * @property {number} thickness
 * @property {Vec3} min
 * @property {Vec3} size
 * @property {'sheet' | 'tool-body' | 'tool-battery'} appearance
 * @property {'grow' | 'drop' | 'slide-in'} assemble
 * @property {number} step
 * @property {Axis} [faceAxis]       thickness axis of a panel; required when `features` is present
 * @property {Feature[]} [features]
 */

/** @typedef {{ severity: 'error' | 'warning', key?: string, message: string }} Message */

export const LIMITS = {
  slots: { min: 2, max: 12, step: 1, label: 'Slots' },
  slotPitch: { min: 4, max: 8, step: 0.25, label: 'Slot spacing' },
  depth: { min: 8, max: 14, step: 0.25, label: 'Depth' },
  cubbyHeight: { min: 6, max: 12, step: 0.25, label: 'Cubby height' },
  chargerGap: { min: 5, max: 12, step: 0.25, label: 'Charger gap' },
  ply: { min: 0.5, max: 0.75, step: 0.125, label: 'Plywood' },
};

export const DEFAULTS = { slots: 6, slotPitch: 5, depth: 10, cubbyHeight: 9, chargerGap: 7, ply: 0.75 };

/** Claude's fixed choices for now (README "Fixed by Claude"). */
export const FIXED = {
  slotWidth: 1.75,
  slotLength: 6, // from the front edge to the far end of the round
  sideRise: 3, // above the top of Shelf 1, at the back
  cordHole: 1.5,
  clipDrop: 2.25,
};

/** Rough drill envelope, for the reference model only. */
const DRILL = {
  head: { width: 2.5, height: 2.75, behind: 1.5, ahead: 5 }, // ahead/behind = along z from the handle centre
  handle: { width: 1.25, depth: 1.5, below: 4.5, intoHead: 0.5 },
  battery: { width: 3, height: 3, behind: 1.5, ahead: 3 },
};

/**
 * @param {Partial<typeof DEFAULTS>} [input]
 */
export function generateCordlessOrganizer(input = {}) {
  const p = { ...DEFAULTS, ...input };
  const { slots, slotPitch, depth, cubbyHeight, chargerGap, ply: t } = p;
  const f = FIXED;

  /** @type {Message[]} */
  const messages = [];
  const bayClear = slotPitch - t;
  const innerDepth = depth - t; // in front of the backer
  if (f.slotLength > innerDepth - 1) {
    messages.push({ severity: 'error', key: 'depth', message: `Slots are ${f.slotLength}″ long, so depth must be at least ${f.slotLength + 1 + t}″.` });
  }
  if (f.slotWidth >= bayClear) {
    messages.push({ severity: 'error', key: 'slotPitch', message: `Slot spacing leaves ${bayClear}″ per bay, too narrow for a ${f.slotWidth}″ slot.` });
  }
  if (bayClear < 3.5) {
    messages.push({ severity: 'warning', key: 'slotPitch', message: `Each bay is ${bayClear}″ clear; most drill heads need 3.5″ or more.` });
  }
  if (cubbyHeight < DRILL.head.height + 2) {
    messages.push({ severity: 'warning', key: 'cubbyHeight', message: `Cubbies under ${DRILL.head.height + 2}″ leave little room to lift a drill out.` });
  }

  const width = slots * slotPitch + t;
  const innerWidth = width - 2 * t;
  const shelf2Y = t + cubbyHeight;
  const shelf1Y = shelf2Y + t + chargerGap;
  const height = shelf1Y + t + f.sideRise;

  /** @type {Part[]} */
  const parts = [];
  const ply = `${t}″ plywood`;
  /** a horizontal panel between the sides, in front of the backer */
  const flat = (/** @type {number} */ y) => ({
    length: innerWidth, width: innerDepth, thickness: t,
    min: { x: t, y, z: t }, size: { x: innerWidth, y: t, z: innerDepth },
  });

  // Step 1: slotted bottom, dividers and Shelf 2 (the sub-assembly).
  parts.push({
    id: 'slotted-bottom', partNumber: 'B-01', name: 'Slotted bottom', role: 'cut', stock: ply,
    ...flat(0), appearance: 'sheet', assemble: 'drop', step: 1, faceAxis: 'y',
    features: Array.from({ length: slots }, (_, k) => ({
      type: /** @type {const} */ ('slot'), edge: /** @type {const} */ ('v-max'),
      u: k * slotPitch + bayClear / 2, width: f.slotWidth, length: f.slotLength,
    })),
  });
  for (let k = 1; k < slots; k++) {
    parts.push({
      id: `divider-${k}`, partNumber: 'V-01', name: 'Divider', role: 'cut', stock: ply,
      length: cubbyHeight, width: innerDepth, thickness: t,
      min: { x: t + k * slotPitch - t, y: t, z: t }, size: { x: t, y: cubbyHeight, z: innerDepth },
      appearance: 'sheet', assemble: 'grow', step: 1,
    });
  }
  parts.push({ id: 'shelf-2', partNumber: 'H-01', name: 'Shelf 2', role: 'cut', stock: ply, ...flat(shelf2Y), appearance: 'sheet', assemble: 'drop', step: 1 });

  // Step 2: Shelf 1 and the sides.
  parts.push({ id: 'shelf-1', partNumber: 'H-01', name: 'Shelf 1', role: 'cut', stock: ply, ...flat(shelf1Y), appearance: 'sheet', assemble: 'drop', step: 2 });
  const clip = { type: /** @type {const} */ ('clip'), corner: /** @type {const} */ ('u-max v-max'), du: f.clipDrop, dv: depth / 2 };
  for (const side of /** @type {const} */ (['left', 'right'])) {
    parts.push({
      id: `side-${side}`, partNumber: side === 'left' ? 'S-01' : 'S-02', name: side === 'left' ? 'Side, left' : 'Side, right',
      role: 'cut', stock: ply, length: height, width: depth, thickness: t,
      min: { x: side === 'left' ? 0 : width - t, y: 0, z: 0 }, size: { x: t, y: height, z: depth },
      appearance: 'sheet', assemble: 'slide-in', step: 2, faceAxis: 'x',
      // u = y (height), v = z (depth)
      features: side === 'left'
        ? [clip, { type: 'hole', u: shelf2Y + t + chargerGap / 2, v: depth / 2, diameter: f.cordHole }]
        : [clip],
    });
  }

  // Step 3: backer.
  parts.push({
    id: 'backer', partNumber: 'K-01', name: 'Backer', role: 'cut', stock: ply,
    length: height, width: innerWidth, thickness: t,
    min: { x: t, y: 0, z: 0 }, size: { x: innerWidth, y: height, z: t },
    appearance: 'sheet', assemble: 'grow', step: 3,
  });

  // Step 4: tools (reference only).
  const slotEndZ = depth - f.slotLength + f.slotWidth / 2; // centre of the slot's round end
  const d = DRILL;
  for (let k = 0; k < slots; k++) {
    const cx = t + k * slotPitch + bayClear / 2;
    /** @param {string} piece @param {Vec3} min @param {Vec3} size @param {Part['appearance']} appearance */
    const tool = (piece, min, size, appearance) => parts.push({
      id: `drill-${k + 1}-${piece}`, partNumber: 'T-01', name: `Drill · Slot ${k + 1}`, role: 'reference', stock: 'Cordless drill',
      length: size.z, width: size.x, thickness: size.y, min, size, appearance, assemble: 'drop', step: 4,
    });
    tool('head', { x: cx - d.head.width / 2, y: t, z: slotEndZ - d.head.behind },
      { x: d.head.width, y: d.head.height, z: d.head.behind + d.head.ahead }, 'tool-body');
    tool('handle', { x: cx - d.handle.width / 2, y: -d.handle.below, z: slotEndZ - d.handle.depth / 2 },
      { x: d.handle.width, y: d.handle.below + t + d.handle.intoHead, z: d.handle.depth }, 'tool-body');
    tool('battery', { x: cx - d.battery.width / 2, y: -d.handle.below - d.battery.height, z: slotEndZ - d.battery.behind },
      { x: d.battery.width, y: d.battery.height, z: d.battery.behind + d.battery.ahead }, 'tool-battery');
  }

  const cut = parts.filter((x) => x.role === 'cut');
  return {
    plan: 'cordless-organizer@0 (prototype)',
    inputs: p,
    parts,
    messages,
    summary: {
      overallWidth: width,
      overallHeight: height,
      overallDepth: depth,
      bayClear,
      shelfTops: { slottedBottom: t, shelf2: shelf2Y + t, shelf1: shelf1Y + t },
      tools: slots,
      plywoodSqFt: cut.reduce((a, x) => a + x.length * x.width, 0) / 144,
    },
  };
}

/** Inches to the nearest 1/16, e.g. 13.375 → "13 3/8″". Same as the tote-wall stand-in. */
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
