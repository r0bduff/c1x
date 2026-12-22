// Power tool and battery wall (drill-battery-wall@1), draft 2: Robert's review of 2026-12-17.
// - The charger shelf tilts toward you at a slope of 1 in 4 (about 14 degrees), with a lip, so packs slide on and off the chargers easily.
// - No separate lower battery shelf: spare packs stand on the charger shelf.
// - Tools hang through 1 1/2" open-front slots in the bottom. A 20V battery foot is 2 1/2" wide and a handle
//   1 1/4", so drills and impact drivers sit upright on their heads and multi-tools and grinders hang by the foot.
// - Tools are charcoal with C1X orange (#F47A3C) accents.
// Panels are plywood-3-4 at its real 23/32; cut sizes sit on the 1/16 grid, positions are exact.
// Inches; wall face at Z 0; floor at Y 0; X runs right from the rack's left end.
import { part } from '../lib/c1x-core.js';

const C1X_ORANGE = 0xf47a3c, CHAR = 0x2a2b2f, DARK = 0x1d1e21, METAL = 0xa7aaae;
// Pack sizes (PW-D8): L front to back, W across, H tall. Every tool, pack and charger is drawn charcoal with C1X orange.
export const KITS = {
  red: { label: 'Red 18V kit', pack: { L: 4.8, W: 3.1, H: 3.0 } },
  yellow: { label: 'Yellow 20V kit', pack: { L: 4.5, W: 3.0, H: 2.9 } },
  teal: { label: 'Teal 18V kit', pack: { L: 5.0, W: 3.0, H: 3.0 } },
};

const T = 23 / 32;
const RUN = 4, RISE = 1; // the charger shelf drops 1 in every 4 toward you (about 14 degrees): a slope, so the engine turn (CR-36) and the builder's marks stay simple
const TILT = (Math.atan2(RISE, RUN) * 180) / Math.PI;
const SLOT_W = 1.5, SLOT_D = 4, LIP = 1.5, cw = 3.5, rise = 3, y0 = 50;
const CH = { W: 4, H: 2.25, L: 5.5 }; // a 12V/20V charger like the photos
const TOOLS = ['drill', 'impact', 'multi', 'grinder', 'drill', 'impact', 'multi', 'grinder', 'drill', 'impact'];
const dn = (v) => Math.floor(v * 16 + 1e-9) / 16;
const up = (v) => Math.ceil(v * 16 - 1e-9) / 16; // marks the builder measures land on the 1/16 grid
const n = (L) => Math.max(2, Math.ceil(L / 6 - 1e-9) + 1); // screws per joint, PW-D27
const sin = RISE / Math.hypot(RUN, RISE), cos = RUN / Math.hypot(RUN, RISE);

/** Cut style (PE-D5): nearest 1/16, midpoint away from zero, inch mark ". */
export function cut(v) {
  const s = Math.round(v * 16 + (v >= 0 ? 1e-9 : -1e-9));
  const whole = Math.floor(s / 16);
  let num = s % 16, den = 16;
  while (num && num % 2 === 0) { num /= 2; den /= 2; }
  if (!whole) return `${num}/${den}"`;
  return num ? `${whole} ${num}/${den}"` : `${whole}"`;
}

export default {
  id: 'power-wall',
  title: 'Power tool and battery wall',
  short: 'Power tool wall',
  price: '$10',
  skill: 'Beginner plus',
  mount: 'wall',
  blurb: 'Tools hang through slots in the bottom, with chargers and spare packs on a shelf that tilts toward you.',
  gearLabel: 'Tools',
  sizes: [
    { id: 'small', label: '4 tools', params: { slots: 4, slotPitch: 4.5, depth: 10, toolHeight: 6, chargerGap: 6.5, kit: 'yellow', chargers: 1 } },
    { id: 'default', label: '6 tools', params: { slots: 6, slotPitch: 4.5, depth: 10, toolHeight: 6, chargerGap: 6.5, kit: 'red', chargers: 2 }, default: true },
    { id: 'large', label: '8 tools', params: { slots: 8, slotPitch: 4.5, depth: 10.5, toolHeight: 6, chargerGap: 6.5, kit: 'teal', chargers: 3 } },
  ],
  visualQA: [
    'Draft 2 after Robert\'s review: tilted charger shelf, no lower shelf, 1 1/2" tool slots, new tool models.',
    'Steps 3 to 5 show the plywood flat: the sheet cut across into strips, the strips cut to length, the cleat strip ripped at 45 degrees.',
    'Cuts made simpler: plain rectangular sides, shelf lines from two measured marks, both cleats from one bevel rip, the lip from a 1x2; slot and side marks drawn on their steps.',
    'Overlap, floating-part and stock checks pass in every size; all 17 steps and both views rendered and looked at.',
    'Ran the page with every control pressed in desktop and phone layouts: no script errors, every label inside the frame.',
  ],
  generate,
};

export function plan(input) {
  const S = +input.slots, P = +input.slotPitch, D = +input.depth, C = +input.toolHeight, G = +input.chargerGap;
  const kit = KITS[input.kit ?? 'red'];
  const { L: pL, W: pW, H: pH } = kit.pack;
  const spacing = +(input.studSpacing ?? 16), first = +(input.firstStud ?? 2);
  const t = T;
  const iw = S * P, W = iw + 2 * t, dv = dn(D - t);
  const s = dn((D - t - (t + LIP) * sin) / cos); // charger shelf, measured down its slope
  const ybk = y0 + up(t + C + s * sin); // back bottom edge of the charger shelf, on the 1/16 grid
  const yt = ybk + up(t * cos + G); // underside of the top shelf, on the 1/16 grid
  const hole = ybk + up(t * cos) + 1.75; // cord hole centre, 1 3/4 above the charger shelf at the back
  const H = dn(yt - y0 + t + rise), top = y0 + H;
  const studs = [];
  for (let x = first - Math.floor(first / spacing) * spacing; x <= W; x += spacing) if (x >= 0.75 && x <= W - 0.75) studs.push(x);
  const chargers = Math.min(+(input.chargers ?? 2), Math.max(1, Math.floor(iw / 7.5)));
  const spare = Math.max(0, Math.floor((iw - chargers * CH.W - (chargers + 1) * 0.5) / (pW + 0.5)));
  // highest point of a charger with a pack seated, at its back end, against the top shelf
  const back = s - t - 0.25 - CH.L + 0.2;
  const stackTop = ybk + (t + CH.H + pH) * cos - back * sin;
  const room = yt - stackTop;
  const val = [];
  if (W > 96) val.push(['error', 'PANEL_TOO_LONG']); // shortcut: the draft's step 3 strip drawing assumes W <= 48; the build guide draws the engine's sheet layout
  if (studs.length < 2) val.push(['error', 'STUDS_TOO_FEW']);
  if (input.freeWall != null && W >= +input.freeWall) val.push(['warning', 'WIDTH_EXCEEDED']);
  if (room < 1.5) val.push(['warning', 'CHARGER_ROOM_TIGHT']);
  if (chargers < +(input.chargers ?? 2)) val.push(['warning', 'CHARGERS_REDUCED']);
  const per = { 9: 2 * n(dv), 10: 2 * n(s), 11: n(iw), 12: 2 * n(dv), 13: 2 * n(H) + 3 * n(iw), 14: n(iw), 15: n(iw), 16: 2 * studs.length };
  const hardware = [
    { code: 'wood-glue', name: 'Wood glue, 8 fl oz bottle', qty: 1 },
    { code: 'wood-screw-1-5-8in', name: '#8 x 1 5/8" wood screws', qty: [9, 10, 11, 12, 13].reduce((a, k) => a + per[k], 0) },
    { code: 'wood-screw-1-1-4in', name: '#8 x 1 1/4" wood screws', qty: per[14] + per[15] },
    { code: 'wall-screw', name: '1/4 x 3 1/2" flat-head structural screws', qty: per[16] },
  ];
  const cutRows = [
    ['A', 'BT-01', 'Slotted bottom', 1, iw, dv], ['B', 'SH-01', 'Top shelf', 1, iw, dv], ['C', 'BK-01', 'Backer', 1, iw, H],
    ['D', 'SD-01', 'Side, left', 1, H, D], ['E', 'SD-02', 'Side, right', 1, H, D], ['F', 'CS-01', 'Charger shelf', 1, iw, s],
    ['G', 'CL-01', 'Cleat', 2, dn(W), cw], ['H', 'SP-01', 'Bottom spacer', 1, dn(W), cw], ['J', 'LP-01', 'Charger lip (1x2)', 1, iw, LIP],
  ];
  // Sheet layout (4 x 8, 1/8" kerf): cut the sheet across into strips, then each strip to length.
  // Each piece is [letter, name, along the 48" width, across (the strip it sits in)]; first fit, biggest first.
  const pieces = [
    ['C', 'Backer', iw, H], ['A', 'Slotted bottom', iw, dv], ['B', 'Top shelf', iw, dv], ['F', 'Charger shelf', iw, s],
    ['D', 'Side, left', D, H], ['E', 'Side, right', D, H], ['G', 'Cleat strip (both cleats)', dn(W), 6.5], ['H', 'Bottom spacer', dn(W), cw],
  ];
  const KERF = 0.125, strips = [];
  for (const [letter, name, a, b] of pieces) {
      // a piece joins an open strip only if it is exactly that strip's width, so a strip needs only crosscuts
    let home = null;
    for (const st of strips) for (const [len, wid] of [[a, b], [b, a]]) {
      if (!home && Math.abs(wid - st.w) < 1 / 32 && st.used + len + KERF <= 48 + 1e-9) home = [st, len, wid];
    }
    if (home) { const [st, len, wid] = home; st.pieces.push({ letter, name, len, wid }); st.used += len + KERF; continue; }
    const [len, wid] = a >= b ? [a, b] : [b, a];
    strips.push({ w: wid, used: len + KERF, pieces: [{ letter, name, len, wid }] });
  }
  const sheetUsed = strips.reduce((x, st) => x + st.w + KERF, 0);
  const area = Math.ceil((cutRows.filter((r) => r[0] !== 'J').reduce((a, r) => a + r[3] * r[4] * r[5], 0) / 144) * 10 - 1e-9) / 10;
  return { S, P, D, C, G, kit, pL, pW, pH, t, W, iw, dv, s, ybk, yt, hole, H, top, studs, spacing, chargers, spare, room, val, per, hardware, cutRows, area, strips, sheetUsed };
}

// a rounded rectangle as a polygon (a, b are the profile plane's two axes)
function rr(a0, b0, a1, b1, r, seg = 5) {
  const pts = [];
  const c = [[a1 - r, b0 + r, -90], [a1 - r, b1 - r, 0], [a0 + r, b1 - r, 90], [a0 + r, b0 + r, 180]];
  for (const [ca, cb, start] of c) for (let i = 0; i <= seg; i++) { const ang = ((start + (90 * i) / seg) * Math.PI) / 180; pts.push([ca + r * Math.cos(ang), cb + r * Math.sin(ang)]); }
  return pts;
}

export function generate(input) {
  const q = plan(input);
  const { S, P, D, C, G, kit, t, W, iw, dv, s, ybk, yt, hole, H, top, studs, chargers, spare } = q;
  const parts = [];
  const ply = (letter, partNo, cutName, dims) => ({ mat: 'ply', stock: 'plywood-3-4', letter, partNo, cutName, dims });
  const zb = 2 * t, zf = 2 * t + dv, r = SLOT_W / 2;

  // A: slotted bottom, open-front slots, centres P/2 + k·P from its left end
  const slotEnd = zf - SLOT_D + r;
  const pts = [[t, zb], [t + iw, zb], [t + iw, zf]];
  for (let k = S - 1; k >= 0; k--) {
    const cx = t + P / 2 + k * P;
    pts.push([cx + r, zf]);
    for (let i = 0; i <= 12; i++) { const a = (Math.PI * i) / 12; pts.push([cx + r * Math.cos(a), slotEnd - r * Math.sin(a)]); }
    pts.push([cx - r, zf]);
  }
  pts.push([t, zf]);
  parts.push(part({ id: 'bottom', name: 'Slotted bottom', ...ply('A', 'BT-01', 'Slotted bottom', [iw, dv]), min: [t, y0, zb], size: [iw, t, dv], shape: 'profile', profile: { plane: 'xz', points: pts }, step: 9, explode: [0, -6, 10], cutNote: `Cut as a rectangle, then ${S} slots ${cut(SLOT_W)} wide and ${cut(SLOT_D)} deep (steps 6 and 7)` }));

  // D, E: plain rectangular sides; cord hole in the left side behind the charger shelf
  const holeY = hole, holeZ = t + 2.25;
  const circle = (cz, cy, rad) => Array.from({ length: 28 }, (_, i) => { const a = (-2 * Math.PI * i) / 28; return [cz + rad * Math.cos(a), cy + rad * Math.sin(a)]; });
  for (const side of ['left', 'right']) {
    const x = side === 'left' ? 0 : W - t;
    const outline = [[t, y0], [t + D, y0], [t + D, top], [t, top]];
    const L = side === 'left';
    parts.push(part({
      id: `side-${side}`, name: L ? 'Side, left' : 'Side, right', ...ply(L ? 'D' : 'E', L ? 'SD-01' : 'SD-02', L ? 'Side, left' : 'Side, right', [H, D]),
      min: [x, y0, t], size: [t, H, D], step: 9, shape: 'profile', profile: { plane: 'zy', points: outline, holes: L ? [circle(holeZ, holeY, 0.75)] : [] },
      explode: [L ? -9 : 9, 0, 10], dropFrom: [L ? -10 : 10, 0, 0],
      cutNote: L ? 'Mark the shelf lines; 1 1/2" cord hole' : 'Mark the shelf lines',
    }));
  }

  // F: charger shelf and J: lip, on the tilt pivot (built flat, then turned down at 1 in 4 about its back bottom edge)
  const pivots = [{ id: 'tilt', origin: [0, ybk, zb], axis: 'x', from: TILT, to: TILT }];
  const tilt = { pivot: 'tilt' };
  parts.push(part({ id: 'charger-shelf', name: 'Charger shelf', ...ply('F', 'CS-01', 'Charger shelf', [iw, s]), ...tilt, min: [t, ybk, zb], size: [iw, t, s], step: 10, explode: [0, 3, 10] }));
  parts.push(part({ id: 'lip', name: 'Charger lip', mat: 'pine', stock: '1x2', letter: 'J', partNo: 'LP-01', cutName: 'Charger lip', dims: [iw, LIP], ...tilt, min: [t, ybk + t, zb + s - 0.75], size: [iw, LIP, 0.75], step: 11, explode: [0, 4, 13], cutNote: 'Cut from a 1x2' }));

  // B: top shelf
  parts.push(part({ id: 'top-shelf', name: 'Top shelf', ...ply('B', 'SH-01', 'Top shelf', [iw, dv]), min: [t, yt, zb], size: [iw, t, dv], step: 12, explode: [0, 9, 10] }));
  // C: backer
  parts.push(part({ id: 'backer', name: 'Backer', ...ply('C', 'BK-01', 'Backer', [iw, H]), min: [t, y0, t], size: [iw, H, t], step: 13, explode: [0, 0, 6], dropFrom: [0, 0, -8] }));
  // G: rack cleat (bevel on its bottom edge, long point on the wall face) and H: spacer
  const L = dn(W), rc = top - 0.5 - cw;
  parts.push(part({ id: 'unit-cleat', name: 'Cleat', ...ply('G', 'CL-01', 'Cleat', [L, cw]), min: [0, rc, 0], size: [L, cw, t], shape: 'profile', profile: { plane: 'zy', points: [[0, rc], [t, rc + t], [t, rc + cw], [0, rc + cw]] }, step: 14, explode: [0, 3, 3], dropFrom: [0, 0, -6], cutNote: 'Both cleats come from one 6 1/2" strip, ripped down the middle at 45 degrees' }));
  parts.push(part({ id: 'spacer', name: 'Bottom spacer', ...ply('H', 'SP-01', 'Bottom spacer', [L, cw]), min: [0, y0, 0], size: [L, cw, t], step: 15, explode: [0, -1, 3], dropFrom: [0, 0, -6] }));
  // G: wall cleat, the same blank turned over
  const wc = top - 0.5 - 2 * cw + t;
  parts.push(part({ id: 'wall-cleat', name: 'Cleat', ...ply('G', 'CL-01', 'Cleat', [L, cw]), min: [0, wc, 0], size: [L, cw, t], shape: 'profile', profile: { plane: 'zy', points: [[0, wc], [t, wc], [t, wc + cw], [0, wc + cw - t]] }, step: 16, explode: [0, 0, 0], dropFrom: [0, 0, 8] }));
  studs.forEach((x, i) => {
    for (const [j, dy] of [[1, 1], [2, cw - 1]]) parts.push(part({ id: `wall-screw-${i}-${j}`, name: 'Screw head', kind: 'hardware', mat: 'zinc', shape: 'cylinder', axis: 'z', min: [x - 0.2, wc + dy - 0.2, t - 0.06], size: [0.4, 0.4, 0.06], step: 16, dropFrom: [0, 0, 4] }));
  });
  const low = y0 - 16;
  const wallPart = part({ id: 'wall', name: 'Wall face', kind: 'context', mat: 'catcher', min: [-6, low, -0.5], size: [W + 12, top + 6 - low, 0.5], anchor: true });
  wallPart.qaOnly = true;
  parts.push(wallPart);
  studs.forEach((x, i) => parts.push(part({ id: `stud-${i}`, name: 'Stud', kind: 'context', mat: 'ghostWood', min: [x - 0.75, low, -4], size: [1.5, top + 6 - low, 3.5], anchor: true })));

  // reference gear, step 18
  const zc = zf - 2.1; // where a handle sits in its slot
  for (let k = 0; k < S; k++) tool(parts, TOOLS[k % TOOLS.length], k, t + P / 2 + k * P, zc, y0 + t);
  const zs = zb + s - t - 0.25; // front of the gear on the shelf, just behind the lip
  const gx = 0.5;
  for (let i = 0; i < chargers; i++) {
    const x = t + gx + i * (CH.W + gx);
    charger(parts, `charger-${i}`, x, ybk + t, zs - CH.L, tilt);
    pack(parts, `charger-pack-${i}`, x + CH.W / 2, ybk + t + CH.H, zs - CH.L + 0.2, kit, true, tilt);
  }
  const x0 = t + gx + chargers * (CH.W + gx);
  for (let k = 0; k < spare; k++) pack(parts, `spare-pack-${k}`, x0 + k * (q.pW + 0.5) + q.pW / 2, ybk + t, zs - q.pL, kit, false, tilt);
  // power strip on the backer behind the charger shelf, cord out through the left side
  const stripL = Math.min(iw - 1, 12);
  parts.push(part({ id: 'power-strip', name: 'Power strip', kind: 'gear', shape: 'rounded', radius: 0.3, color: 0xf3f2ee, min: [t + 0.5, ybk + t * cos + 0.4, 2 * t], size: [stripL, 2.25, 1.5], step: 18, explode: [0, 3, 18], qa: { item: 'strip' } }));
  parts.push(part({ id: 'power-strip-switch', name: 'Power strip', kind: 'gear', shape: 'rounded', radius: 0.12, color: C1X_ORANGE, min: [t + 0.5 + stripL - 1.4, ybk + t * cos + 0.9, 2 * t + 1.5], size: [0.9, 1.25, 0.2], step: 18, explode: [0, 3, 18], qa: { item: 'strip' } }));
  // bit cases on the top shelf: C1X orange base, clear lid, black latch, bits showing through
  const cwid = Math.min(8, (iw - 1.5) / 2);
  const clear = { transparent: true, opacity: 0.28, depthWrite: false, roughness: 0.08, metalness: 0 };
  for (let i = 0; i < 2; i++) {
    const x = t + 0.5 + i * (cwid + 0.5), y = yt + t, z = t + D - 7, cd = 6.25;
    const g = { kind: 'gear', step: 18, explode: [0, 6, 18], qa: { item: `case-${i}` }, name: 'Bit case' };
    parts.push(part({ ...g, id: `case-${i}`, shape: 'rounded', radius: 0.35, color: C1X_ORANGE, min: [x, y, z], size: [cwid, 1.1, cd] }));
    parts.push(part({ ...g, id: `case-${i}-lid`, shape: 'rounded', radius: 0.4, color: 0xe8eef0, matOpts: clear, min: [x + 0.05, y + 1.1, z + 0.05], size: [cwid - 0.1, 1.15, cd - 0.1] }));
    // black bit holders and gold bits inside
    const rows = 3, rw = (cwid - 1.2) / rows;
    for (let r = 0; r < rows; r++) {
      const rx = x + 0.6 + r * rw;
      parts.push(part({ ...g, id: `case-${i}-holder-${r}`, color: 0x1d1e21, min: [rx + 0.1, y + 0.6, z + 0.6], size: [rw - 0.2, 0.9, cd - 1.6] }));
      const nb = Math.max(2, Math.floor((rw - 0.4) / 0.45));
      for (let b = 0; b < nb; b++) parts.push(part({ ...g, id: `case-${i}-bit-${r}-${b}`, shape: 'cylinder', axis: 'z', color: r === 1 ? 0xc9a24a : 0xb3b6ba, matOpts: { metalness: 0.6, roughness: 0.35 }, min: [rx + 0.25 + b * 0.45, y + 1.5, z + 0.8], size: [0.3, 0.3, cd - 2.4] }));
    }
    parts.push(part({ ...g, id: `case-${i}-latch`, shape: 'rounded', radius: 0.12, color: 0x1d1e21, min: [x + cwid / 2 - 1.1, y + 0.7, z + cd], size: [2.2, 1.3, 0.3] }));
  }

  const dims = [
    { a: [0, top, t + D], b: [W, top, t + D], off: [0, 3.5, 0] },
    { a: [W, y0, t + D], b: [W, top, t + D], off: [5, 0, 0] },
    { a: [W, top, 0], b: [W, top, t + D], off: [3.5, 1.5, 0] },
  ];
  return { parts, pivots, dims, steps: steps(q, parts), qaAllow: QA_ALLOW, qaExpect: () => qaExpect(q), facts: facts(q), notes: notes(q), plan: q, view: [0.55, 0.32, 1] };
}

const QA_ALLOW = [
  ['^bottom$', '^tool-\\d+-(grip|trigger|neck|stripe-\\w+)$', 'each tool handle passes down through its open slot (the box around a slotted panel includes the slots)'],
  ['^wall-cleat$', '^wall-screw-', 'the wall screw heads sit flush in the wall cleat'],
  ['^unit-cleat$', '^wall-cleat$', 'the two 45 degree cleats hook along the bevel (their boxes share the bevel band)'],
];

/* ---------- reference gear ---------- */

function pack(parts, id, cx, y, z, kit, inverted, extra = {}) {
  const { L, W, H } = kit.pack;
  const g = { kind: 'gear', step: 18, explode: [0, 4, 16], qa: { item: id }, ...extra };
  // layers from the base up, when it stands connector up
  const layers = [
    ['base', CHAR, 0, 0.5 * H, W, L, 0, 0.3],
    ['house', C1X_ORANGE, 0.5 * H, 0.82 * H, W - 0.06, L - 0.06, 0.03, 0.3],
    ['rail', C1X_ORANGE, 0.82 * H, H, 0.62 * W, 0.78 * L, L * 0.22 - 0.06, 0.15],
    ['button', DARK, 0.82 * H, 0.95 * H, 0.8, 0.45, 0.12, 0.1],
  ];
  for (const [nm, color, a, b, w, l, dz, rad] of layers) {
    const y1 = inverted ? y + H - b : y + a, h = b - a;
    parts.push(part({ ...g, id: `${id}-${nm}`, name: 'Battery pack', shape: 'rounded', radius: rad, color, min: [cx - w / 2, y1, z + (inverted ? L - dz - l : dz)], size: [w, h, l] }));
  }
}

function charger(parts, id, x, y, z, extra) {
  const g = { kind: 'gear', step: 18, explode: [0, 3, 16], qa: { item: id }, ...extra };
  parts.push(part({ ...g, id, name: 'Charger', shape: 'rounded', radius: 0.45, color: CHAR, min: [x, y, z], size: [CH.W, CH.H - 0.15, CH.L] }));
  parts.push(part({ ...g, id: `${id}-dock`, name: 'Charger', shape: 'rounded', radius: 0.12, color: DARK, min: [x + 0.7, y + CH.H - 0.15, z + 0.2], size: [CH.W - 1.4, 0.15, CH.L - 1.6] }));
  parts.push(part({ ...g, id: `${id}-label`, name: 'Charger', shape: 'rounded', radius: 0.05, color: C1X_ORANGE, min: [x + CH.W - 1.6, y + CH.H - 0.15, z + CH.L - 1.3], size: [1.3, 0.06, 1.1] }));
}

/** One tool in slot k. Drills and impact drivers sit upright, head on the bottom, chuck toward the wall;
 *  multi-tools and grinders hang upside down by their battery foot. yr is the top of the slotted bottom. */
function tool(parts, kind, k, cx, zc, yr) {
  const id = `tool-${k}`;
  const g = { kind: 'gear', step: 18, explode: [0, 7, 16], qa: { item: id }, name: { drill: 'Drill', impact: 'Impact driver', multi: 'Multi-tool', grinder: 'Angle grinder' }[kind] };
  const box = (nm, color, x0, x1, ya, yb, za, zb, rad = 0.2, shape = 'rounded') => parts.push(part({ ...g, id: `${id}-${nm}`, shape, radius: rad, color, min: [cx + x0, Math.min(ya, yb), Math.min(za, zb)], size: [x1 - x0, Math.abs(yb - ya), Math.abs(zb - za)] }));
  const cyl = (nm, color, axis, dia, ya, yb, za, zb) => parts.push(part({ ...g, id: `${id}-${nm}`, shape: 'cylinder', axis, color, min: [cx - dia / 2, Math.min(ya, yb), Math.min(za, zb)], size: [dia, Math.abs(yb - ya), Math.abs(zb - za)] }));
  const prof = (nm, color, w, pts) => {
    const zs = pts.map((p) => p[0]), ys = pts.map((p) => p[1]);
    const mn = [cx - w / 2, Math.min(...ys), Math.min(...zs)];
    parts.push(part({ ...g, id: `${id}-${nm}`, shape: 'profile', color, min: mn, size: [w, Math.max(...ys) - mn[1], Math.max(...zs) - mn[2]], profile: { plane: 'zy', points: pts } }));
  };
  if (kind === 'drill' || kind === 'impact') {
    // local u runs toward the chuck (toward the wall, -Z), v up from the bottom's top face
    const Z = (u) => zc - u, Y = (v) => yr + v;
    const P = (pts) => pts.map(([u, v]) => [Z(u), Y(v)]);
    const front = kind === 'drill' ? 2.7 : 2.4;
    prof('head', C1X_ORANGE, 2.6, P(rr(-1.2, 0, front, 3.0, 0.75)).reverse());
    prof('cap', CHAR, 2.4, P(rr(-1.5, 0.2, -0.6, 2.8, 0.55)).reverse()); // motor end cap, toward you
    for (const v of [1.0, 1.5, 2.0]) box(`vent-${v * 2}`, DARK, -0.7, 0.7, Y(v), Y(v + 0.18), Z(-1.52), Z(-1.45), 0.03);
    for (const sx of [-1, 1]) box(`badge-${sx}`, DARK, sx < 0 ? -1.34 : 1.3, sx < 0 ? -1.3 : 1.34, Y(1.05), Y(2.35), Z(-0.9), Z(1.9), 0.02);
    if (kind === 'drill') {
      box('gearbox', CHAR, -1.15, 1.15, Y(0.35), Y(2.75), Z(2.6), Z(3.9), 0.35);
      cyl('clutch', DARK, 'z', 2.2, Y(0.45), Y(2.65), Z(3.9), Z(4.4));
      cyl('chuck', DARK, 'z', 1.55, Y(0.78), Y(2.33), Z(4.4), Z(5.7));
      cyl('tip', METAL, 'z', 0.9, Y(1.1), Y(2.0), Z(5.7), Z(6.0));
    } else {
      box('anvil', CHAR, -1.15, 1.15, Y(0.3), Y(2.7), Z(2.3), Z(3.4), 0.35);
      cyl('nose', METAL, 'z', 1.5, Y(0.75), Y(2.25), Z(3.4), Z(3.9));
      cyl('collet', DARK, 'z', 0.8, Y(1.1), Y(1.9), Z(3.9), Z(4.7));
    }
    prof('grip', CHAR, 1.25, P([[-0.95, 0.15], [0.95, 0.15], [1.1, -4.9], [-0.75, -4.9]]));
    box('trigger', DARK, -0.28, 0.28, Y(-0.45), Y(-1.5), Z(0.9), Z(1.45), 0.12);
    for (const sx of [-1, 1]) box(`stripe-${sx < 0 ? 'l' : 'r'}`, C1X_ORANGE, sx < 0 ? -0.66 : 0.62, sx < 0 ? -0.62 : 0.66, Y(-1.2), Y(-3.9), Z(-0.55), Z(0.25), 0.02);
    box('foot', C1X_ORANGE, -1.25, 1.25, Y(-5.7), Y(-4.85), Z(-1.5), Z(2.25), 0.3);
    box('rails', CHAR, -1.0, 1.0, Y(-5.95), Y(-5.7), Z(-1.3), Z(2.0), 0.08);
    return;
  }
  // hangs by the foot: foot on top of the bottom, neck down through the slot, body below
  const yb0 = yr - T; // underside of the bottom
  box('foot', C1X_ORANGE, -1.25, 1.25, yr, yr + 0.85, zc - 1.6, zc + 1.9, 0.3);
  box('rails', CHAR, -1.0, 1.0, yr + 0.85, yr + 1.05, zc - 1.4, zc + 1.6, 0.08);
  box('neck', CHAR, -0.625, 0.625, yb0 - 1.2, yr, zc - 0.9, zc + 0.9, 0.25);
  if (kind === 'multi') {
    box('body', CHAR, -0.85, 0.85, yb0 - 5.2, yb0 - 1.2, zc - 1.0, zc + 1.0, 0.5);
    box('stripe-l', C1X_ORANGE, -0.89, -0.85, yb0 - 4.6, yb0 - 1.8, zc - 0.5, zc + 0.3, 0.02);
    box('stripe-r', C1X_ORANGE, 0.85, 0.89, yb0 - 4.6, yb0 - 1.8, zc - 0.5, zc + 0.3, 0.02);
    box('motor', C1X_ORANGE, -1.0, 1.0, yb0 - 8.6, yb0 - 5.2, zc - 1.2, zc + 1.2, 0.6);
    for (const sx of [-1, 1]) box(`badge-${sx}`, DARK, sx < 0 ? -1.04 : 1.0, sx < 0 ? -1.0 : 1.04, yb0 - 7.9, yb0 - 5.9, zc - 0.8, zc + 0.8, 0.02);
    box('head', CHAR, -0.95, 0.95, yb0 - 10.0, yb0 - 8.6, zc - 1.2, zc + 1.7, 0.45);
    cyl('clamp', METAL, 'y', 1.1, yb0 - 10.35, yb0 - 10.0, zc + 0.2, zc + 1.3);
    box('blade', METAL, -0.65, 0.65, yb0 - 10.42, yb0 - 10.35, zc + 0.3, zc + 3.1, 0.02, 'box');
    return;
  }
  // grinder
  cyl('body', CHAR, 'y', 1.9, yb0 - 5.0, yb0 - 1.2, zc - 0.95, zc + 0.95);
  cyl('motor', C1X_ORANGE, 'y', 2.5, yb0 - 9.0, yb0 - 5.0, zc - 1.25, zc + 1.25);
  box('switch', DARK, -0.3, 0.3, yb0 - 8.6, yb0 - 6.8, zc + 1.15, zc + 1.4, 0.1);
  box('head', CHAR, -1.1, 1.1, yb0 - 10.6, yb0 - 9.0, zc - 1.3, zc + 1.6, 0.4);
  const yc = yb0 - 9.8, gr = 2.45;
  const half = [[cx + gr, yc]];
  for (let i = 1; i < 16; i++) { const a = (Math.PI * i) / 16; half.push([cx + gr * Math.cos(a), yc + gr * Math.sin(a)]); }
  half.push([cx - gr, yc]);
  parts.push(part({ ...g, id: `${id}-guard`, shape: 'profile', color: METAL, min: [cx - gr, yc, zc + 1.6], size: [2 * gr, gr, 0.3], profile: { plane: 'xy', points: half } }));
  cyl('wheel', DARK, 'z', 4.5, yc - 2.25, yc + 2.25, zc + 1.9, zc + 2.15);
  cyl('nut', METAL, 'z', 0.9, yc - 0.45, yc + 0.45, zc + 2.15, zc + 2.35);
}

/* ---------- steps, facts, notes ---------- */

function steps(q, parts) {
  const { S, P, D, C, G, t, W, iw, dv, s, ybk, yt, hole, H, top, studs, spacing, per, pL, pH, strips, sheetUsed } = q;
  const ids = (re) => parts.filter((p) => re.test(p.id)).map((p) => p.id);
  const rack = ids(/^(bottom|charger-shelf|lip|top-shelf|side-(left|right)|backer|unit-cleat|spacer)$/);
  const gear = parts.filter((p) => p.kind === 'gear').map((p) => p.id);
  const sc = studs.length;
  const front = [0.55, 0.32, 1], back = [0.8, 0.45, -0.75];
  const F = (code, qty) => ({ code, qty });
  const box = (k) => [F('wood-glue', null), F('wood-screw-1-5-8in', per[k])];
  // steps 3 to 5: the plywood laid flat on the floor, apart from the build (x along the sheet's 8 ft, z across its 4 ft)
  const z0 = 40, gx = 0.6, gz = 0.6, lay = (o) => part({ kind: 'context', mat: 'ply', ...o });
  const sheetLay = [], partLay = [], stripDims = [], partLabels = [];
  let x = 0;
  strips.forEach((st, i) => {
    sheetLay.push(lay({ id: `lay-strip-${i}`, name: 'Strip', min: [x, 0, z0], size: [st.w, t, 48] }));
    stripDims.push({ a: [x, t, z0 + 48], b: [x + st.w, t, z0 + 48], off: [0, 0, 3 + (i % 2) * 3.5] });
    let z = z0;
    st.pieces.forEach((pc, j) => {
      partLay.push(lay({ id: `lay-part-${i}-${j}`, name: pc.name, min: [x, 0, z], size: [st.w, t, pc.len] }));
      partLabels.push({ text: pc.letter, at: [x + st.w / 2, t + 0.1, z + pc.len / 2] });
      z += pc.len;
      z += gz;
    });
    if (z - z0 < 48) partLay.push(lay({ id: `lay-waste-${i}`, name: 'Offcut', mat: 'ghostWood', min: [x, 0, z], size: [st.w, t, Math.max(0.1, z0 + 48 + gz * (st.pieces.length - 1) - z)] }));
    x += st.w + gx;
  });
  if (sheetUsed < 96) sheetLay.push(lay({ id: 'lay-offcut', name: 'Offcut', mat: 'ghostWood', min: [x, 0, z0], size: [96 - sheetUsed, t, 48] }));
  // step 5: the cleat strip seen end-on with its 45 degree rip, and the 1x2 for the lip
  const Lc = dn(W), cz = z0, half = 3.5, gap = 0.8;
  const cleatLay = [
    lay({ id: 'lay-cleat-1', name: 'Cleat', min: [0, 0, cz], size: [Lc, t, half], shape: 'profile', profile: { plane: 'zy', points: [[cz, 0], [cz + half - t, 0], [cz + half, t], [cz, t]] } }),
    lay({ id: 'lay-cleat-2', name: 'Cleat', min: [0, 0, cz + half - t + gap], size: [Lc, t, 6.5 - half + t], shape: 'profile', profile: { plane: 'zy', points: [[cz + half - t + gap, 0], [cz + 6.5 + gap, 0], [cz + 6.5 + gap, t], [cz + half + gap, t]] } }),
    lay({ id: 'lay-lip', name: 'Charger lip', mat: 'pine', min: [0, 0, cz + 6.5 + gap + 3], size: [iw, 0.75, LIP] }),
  ];
  const cleatDims = [{ a: [0, t, cz], b: [0, t, cz + half], off: [-2.5, 0, 0], label: '3 1/2"' }, { a: [0, 0.75, cz + 9.5 + gap + LIP], b: [iw, 0.75, cz + 9.5 + gap + LIP], off: [0, 0, 2.5] }];
  const cleatLabels = [{ text: 'G', at: [Lc / 2, t + 0.1, cz + 1.6] }, { text: 'G', at: [Lc / 2, t + 0.1, cz + half + gap + 1.4] }, { text: 'J (1x2)', at: [iw * 0.2, 0.85, cz + 9.5 + gap + LIP / 2] }];
  const stripList = strips.map((st) => cut(st.w)).join(', ');
  const stripWords = strips.map((st) => {
    const by = new Map();
    for (const pc of st.pieces) { const k = cut(pc.len); by.set(k, [...(by.get(k) ?? []), pc]); }
    const NOUN = { A: 'bottom', B: 'top shelf', C: 'backer', D: 'side', E: 'side', F: 'charger shelf', G: 'cleat strip', H: 'spacer' };
    const parts2 = [...by].map(([len, list]) => {
      const L = list.map((pc) => pc.letter);
      const both = L.includes('D') && L.includes('E');
      const named = both ? [`both sides (D, E)`, ...list.filter((pc) => pc.letter !== 'D' && pc.letter !== 'E').map((pc) => `the ${NOUN[pc.letter]} (${pc.letter})`)] : list.map((pc) => `the ${NOUN[pc.letter]} (${pc.letter})`);
      return `${named.join(' and ')} at ${len}`;
    });
    return `the ${cut(st.w)} strip into ${parts2.join(', ')}`;
  });
  const tan = RISE / RUN;
  const backUp = ybk - y0 + t * tan, frontUp = ybk - y0 - (D - t) * tan, topUp = yt - y0;
  const holeUp = hole - y0;
  // steps 6 and 7: the bottom shown twice, first with only the drilled holes, then cut open with the waste slid out
  const yb = y0 + t + 0.03, zf = 2 * t + dv, r = SLOT_W / 2, hz = zf - SLOT_D + r, c0 = t + P / 2, cL = t + iw - P / 2;
  const bottom = parts.find((p) => p.id === 'bottom'), zb = 2 * t;
  const slab = (id, o) => lay({ id, name: 'Slotted bottom', min: [t, y0, zb], size: [iw, t, dv], shape: 'profile', ...o });
  const arc = (cx, a0, a1, steps) => Array.from({ length: steps + 1 }, (_, i) => { const a = a0 + ((a1 - a0) * i) / steps; return [cx + r * Math.cos(a), hz + r * Math.sin(a)]; });
  const centres = Array.from({ length: S }, (_, k) => c0 + k * P);
  const holeLay = [slab('lay-drilled', { profile: { plane: 'xz', points: [[t, zb], [t + iw, zb], [t + iw, zf], [t, zf]], holes: centres.map((cx) => arc(cx, 0, -2 * Math.PI, 28).slice(1)) } })];
  const openLay = [slab('lay-open', { profile: bottom.profile }),
    ...centres.map((cx, k) => lay({ id: `lay-slot-waste-${k}`, name: 'Offcut', mat: 'ghostWood', min: [cx - r, y0, hz + 2.5], size: [SLOT_W, t, SLOT_D], shape: 'profile',
      profile: { plane: 'xz', points: [[cx - r, zf + 2.5], ...arc(cx, Math.PI, 0, 12).map(([x, z]) => [x, z + 2.5]), [cx + r, zf + 2.5]] } }))];
  const holeDims = [
    { a: [t, yb, zf], b: [c0, yb, zf], off: [0, 0, 2] },
    { a: [c0, yb, zf], b: [c0 + P, yb, zf], off: [0, 0, 2] },
    { a: [cL, yb, zf], b: [cL, yb, hz], off: [P / 2 + 1.5, 0, 0] },
  ];
  const cutDims = [
    { a: [c0 - r, yb, zf], b: [c0 + r, yb, zf], off: [0, 0, 6] },
    { a: [cL + r, yb, zf], b: [cL + r, yb, zf - SLOT_D], off: [P / 2 + 3.5, 0, 0] },
  ];
  const holeLines = centres.flatMap((cx) => [[[cx, yb, zf], [cx, yb, hz - 0.5]], [[cx - 0.4, yb, hz], [cx + 0.4, yb, hz]]]);
  const cutLines = centres.flatMap((cx) => [cx - r, cx + r].map((x) => [[x, yb, zf], [x, yb, hz]]));
  // step 8: shelf lines on the right side's inside face, cord hole on the left side's outside face
  const xi = W - t - 0.03, zB = t, zF = t + D;
  const sideLines = [[[xi, y0 + backUp, zB], [xi, y0 + frontUp, zF]], [[xi, y0 + topUp, zB], [xi, y0 + topUp, zF]], [[-0.03, y0 + holeUp, t + 2.25 - 0.5], [-0.03, y0 + holeUp, t + 2.25 + 0.5]]];
  const sideDims = [
    { a: [xi, y0, zB], b: [xi, y0 + backUp, zB], off: [0, 0, -1.6] },
    { a: [xi, y0, zF], b: [xi, y0 + frontUp, zF], off: [0, 0, 1.6] },
    { a: [xi, y0, zF], b: [xi, y0 + topUp, zF], off: [0, 0, 3.6] },
    { a: [-0.03, y0 + holeUp, t], b: [-0.03, y0 + holeUp, t + 2.25], off: [0, 1.6, 0] },
  ];
  const st = [
    { n: 1, phase: 'Prepare', title: 'Check your tools', works: ids(/^tool-0-/), text: `Each tool hangs through a ${cut(SLOT_W)} slot: the handle drops in and the head or battery foot rests on the bottom. Check every handle is no wider than ${cut(SLOT_W - 0.25)} and every foot at least ${cut(2.5)} wide.`, check: `Is one battery pack taller than ${cut(pH)} or longer than ${cut(pL)}? Pick the closest kit on the plan before you cut.` },
    { n: 2, phase: 'Prepare', title: 'Find the studs', works: ids(/^stud-/), text: `Find each stud where the rack will hang and mark its centre. The plan expects them ${cut(spacing)} apart, the first ${cut(studs[0])} in from the rack's left end. Leave about 13" of clear wall below the rack for the hanging tools.`, check: `Do your marks match the plan's ${sc} studs? If not, change the first stud distance on the plan before you cut.` },
    { n: 3, phase: 'Cut', title: 'Cut the sheet into strips', works: [], solo: true, view: [0.05, 1, 0.55], layout: sheetLay, dims: stripDims, text: `Lay the plywood on the floor across a few 2x4s, good face down so the saw's splinters land on the back. Starting at one end, cut the sheet across its 4 ft width into ${strips.length} strips: ${stripList}. Measure each one from the fresh edge and saw on the waste side of your line.${sheetUsed <= 48 + 1e-9 ? ' Everything fits on a 4 x 4 half sheet.' : ''}`, check: 'Each strip measures the same at both ends.', caution: 'Use a straight edge clamped to the sheet as a saw guide. Many stores will make these cuts for you if you bring the list.' },
    { n: 4, phase: 'Cut', title: 'Cut the strips into parts', works: [], solo: true, view: [0.05, 1, 0.55], layout: partLay, labels: partLabels, text: `Cut each strip square to length: ${stripWords.join('; ')}. Pencil each part's letter on it. The bottom (A) stays a plain rectangle for now: its slots come in steps 6 and 7.`, check: 'Parts cut from the same strip are exactly the same width.' },
    { n: 5, phase: 'Cut', title: 'Rip the cleats, cut the lip', works: [], solo: true, view: [-0.75, 0.55, 0.6], layout: cleatLay, dims: cleatDims, labels: cleatLabels, text: `On the 6 1/2" cleat strip (G), mark 3 1/2" in from one edge. Tilt the saw blade to 45 degrees and rip along the mark: the two halves are both cleats, each with one sloped edge. Cut the lip (J) from a 1x2, ${cut(iw)} long.`, check: 'Lay the two cleats sloped edge to sloped edge: they should fit back together into the flat strip.', caution: 'Bevel rip: use the fence and a push stick, or a circular saw with a rip guide. Keep hands clear of the blade line.' },
    { n: 6, phase: 'Shape', title: 'Drill the slot holes', works: [], solo: true, view: [0.12, 1, 0.75], layout: holeLay, dims: holeDims, lines: holeLines, text: `Draw each slot's centre line square in from the front edge of the bottom (A): the first ${cut(P / 2)} from the left end, then every ${cut(P)}. Mark each line ${cut(SLOT_D - SLOT_W / 2)} in from the front edge. With scrap clamped underneath so the back face doesn't splinter, drill a ${cut(SLOT_W)} hole on each mark.`, check: `Each hole's far edge is ${cut(SLOT_D)} in from the front edge.` },
    { n: 7, phase: 'Shape', title: 'Cut the slots open', works: [], solo: true, view: [0.12, 1, 0.75], layout: openLay, dims: cutDims, lines: cutLines, text: `At each hole, draw two lines square in from the front edge, ${cut(SLOT_W / 2)} either side of the centre line, so they just touch the sides of the hole. Cut along both lines with a jigsaw, from the front edge into the hole. The waste drops out and the far half of the hole is the slot's round end.`, check: `Each slot is ${cut(SLOT_W)} wide and ${cut(SLOT_D)} deep from the front edge, with a round end.` },
    { n: 8, phase: 'Shape', title: 'Mark the sides', works: ['side-left', 'side-right'], solo: true, view: [-0.95, 0.4, 0.75], dims: sideDims, lines: sideLines, text: `The sides (D, E) are mirror images, so lay them inside face up with their back edges together before you mark. On each, measure up from the bottom edge: ${cut(backUp)} at the back edge and ${cut(frontUp)} at the front edge. Join the two marks with a straight edge: the charger shelf's underside sits on this line. Draw the top shelf line straight across, ${cut(topUp)} up. Drill a 1 1/2" cord hole through the left side (D), centred ${cut(holeUp)} up from the bottom and ${cut(2.25)} from the back edge.`, check: 'Hold the sides face to face: the lines should match exactly.' },
    { n: 9, phase: 'Box', title: 'Fix the bottom', fasteners: box(9), text: `Stand the sides on their back edges. Glue the slotted bottom (A) between them, flush at the bottom and front, ${cut(t)} in from the back for the backer, and screw through each side with ${n(dv)} screws (${per[9]} in all).` },
    { n: 10, phase: 'Box', title: 'Set the charger shelf', fasteners: box(10), text: `Glue the charger shelf (F) between the sides with its underside on the lines, back edge ${cut(t)} in from the back. Screw through each side with ${n(s)} screws (${per[10]} in all).`, check: 'The shelf drops toward you, 1" for every 4" of depth, and its front edge sits level side to side.' },
    { n: 11, phase: 'Box', title: 'Add the lip', fasteners: box(11), text: `Glue the lip (J) on edge along the front of the charger shelf, its face flush with the shelf's front edge, and screw up through the shelf with ${per[11]} screws. It stops chargers and packs sliding off.` },
    { n: 12, phase: 'Box', title: 'Set the top shelf', fasteners: box(12), text: `Glue and screw the top shelf (B) between the sides, ${cut(top - rise - t - y0)} up from the bottom and ${cut(t)} in from the back, ${n(dv)} screws through each side (${per[12]} in all).` },
    { n: 13, phase: 'Box', title: 'Glue in the backer', fasteners: box(13), text: `Glue the backer (C) between the sides, behind the bottom and both shelves. Screw through each side into its edge, then through the backer into the bottom and both shelves (${per[13]} screws in all); it squares the rack.`, check: 'Measure both diagonals of the front. They should match within 1/16".' },
    { n: 14, phase: 'Cleats', title: 'Fix the rack cleat', view: back, fasteners: [F('wood-glue', null), F('wood-screw-1-1-4in', per[14])], text: `Glue a cleat (G) across the back, its top 1/2" below the top of the sides, bevel at the bottom with the long point down and toward the wall. Drive ${per[14]} of the 1 1/4" screws through it into the backer; longer screws would poke through inside the rack.` },
    { n: 15, phase: 'Cleats', title: 'Add the bottom spacer', view: back, fasteners: [F('wood-glue', null), F('wood-screw-1-1-4in', per[15])], text: `Glue the spacer (H) across the bottom of the back, flush with the bottom of the sides, and drive ${per[15]} of the 1 1/4" screws into the backer. It holds the rack plumb on the wall.` },
    { n: 16, phase: 'Cleats', title: 'Anchor the wall cleat', view: back, anchor: true, ghost: rack, fasteners: [F('wall-screw', per[16])], text: `Screw the second cleat (G) level across the studs, bevel up and sloping down toward the wall, its bottom ${cut(top - 0.5 - 2 * cw + t)} up from the floor. Drive two 1/4 x 3 1/2" flat-head structural screws into each of the ${sc} studs, one 1" from the top edge and one 1" from the bottom, heads flush.`, check: 'Every screw bites into a stud, not just drywall, and the cleat reads level end to end.', caution: 'Find the studs first. Drywall anchors alone will not hold a loaded rack.' },
    { n: 17, phase: 'Hang', title: 'Hang the rack', people: 2, moves: Object.fromEntries(rack.map((id) => [id, [0, 2.5, 4]])), text: 'Lift the rack and drop its cleat (G) over the wall cleat (G) so the bevels hook together.', check: 'The spacer (H) sits flat on the wall and the sides read plumb.', caution: 'Lift with a helper. Hang it only after every wall cleat screw is in a stud.' },
    { n: 18, phase: 'Hang', title: 'Load the rack', adds: gear, text: 'Slide each tool in from the front: drills and impact drivers sit upright on their heads, chuck toward the wall; multi-tools and grinders hang by the battery foot. Set the chargers and spare packs on the charger shelf against the lip, cords out through the side hole, and cases on top.', caution: 'Take the battery off a tool before you hang it. Check the rack sits tight on its cleat before you load it.' },
  ];
  for (const x of st) { x.view = x.view ?? front; x.people = x.people ?? 1; }
  return st;
}

function facts(q) {
  return [
    { k: 'Size', v: `${cut(q.W)} wide x ${cut(q.H)} tall x ${cut(q.D + q.t)} deep` },
    { k: 'Holds', v: `${q.S} tools, ${q.chargers} charger${q.chargers > 1 ? 's' : ''}, ${q.spare} spare packs` },
    { k: 'Charger shelf', v: `drops 1" in 4" toward you, with a ${cut(LIP)} lip` },
    { k: 'Studs', v: `${q.studs.length}, at ${q.studs.map((x) => cut(x)).join(' and ').replace(/ and (?=.* and )/g, ', ')} from the left end` },
    { k: 'Plywood', v: `${q.area} sq ft of 3/4" (23/32" real)` },
  ];
}

function notes(q) {
  const out = [];
  const label = { CHARGER_ROOM_TIGHT: 'Little room over a charger with a pack seated.', CHARGERS_REDUCED: 'Fewer chargers fit than asked for.', WIDTH_EXCEEDED: 'Wider than the free wall.' };
  for (const [sev, code] of q.val) out.push(`${sev === 'error' ? 'Error' : 'Warning'}: ${label[code] ?? code}`);
  out.push('Draft 2: the written plan and golden cases in PR #379 still describe draft 1; they follow once this shape is right.');
  out.push('Tools, chargers and packs are stand-ins drawn from 20V tools: 2 1/2" battery foot, 1 1/4" handle. They make no shopping line.');
  return out;
}

function qaExpect(q) {
  return [
    { label: 'Rack width (S x P + 2t)', actual: q.W, expected: q.S * q.P + 2 * q.t },
    { label: 'Charger shelf front stays inside the sides', actual: Math.min(0, q.t + q.D - (2 * q.t + (q.t + LIP) * sin + q.s * cos)), expected: 0 },
    { label: 'Room over a seated pack (1 1/2" or more)', actual: Math.min(q.room, 1.5), expected: 1.5 },
  ];
}
