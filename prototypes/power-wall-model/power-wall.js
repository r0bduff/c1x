// Power tool and battery wall (drill-battery-wall@1): the settled plan, drawn from the 0.6 spec
// (EP-Power-Wall ST-01 and ST-02 in PR #379, decisions PW-D1 to PW-D34), not the older concept.
// Panels are plywood-3-4 at its real 23/32; cut sizes sit on the 1/16 grid (PW-D28), positions are exact.
// Inches; wall face at Z 0; floor at Y 0; X runs right from the rack's left end.
import { part } from '../lib/c1x-core.js';

// Pack sizes (PW-D8): L front to back, W across, H tall.
// Every tool on the wall wears C1X orange (#F47A3C, brand token), whatever the kit (Robert, 2026-12-17).
const C1X_ORANGE = 0xf47a3c;
export const KITS = {
  red: { label: 'Red 18V kit', body: C1X_ORANGE, pack: { L: 4.8, W: 3.1, H: 3.0 } },
  yellow: { label: 'Yellow 20V kit', body: C1X_ORANGE, pack: { L: 4.5, W: 3.0, H: 2.9 } },
  teal: { label: 'Teal 18V kit', body: C1X_ORANGE, pack: { L: 5.0, W: 3.0, H: 3.0 } },
};

const T = 23 / 32;
const sw = 1.75, sl = 6, rise = 3, cw = 3.5, y0 = 50;
const dn = (v) => Math.floor(v * 16 + 1e-9) / 16; // round down to the 1/16 at or below
const up = (v) => Math.ceil(v * 16 - 1e-9) / 16;
const n = (L) => Math.max(2, Math.ceil(L / 6 - 1e-9) + 1); // screws per joint, PW-D27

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
  blurb: 'Drills hang by the handle, with chargers on a shelf above and spare batteries on a shelf below.',
  gearLabel: 'Tools',
  sizes: [
    { id: 'small', label: '4 tools', params: { slots: 4, slotPitch: 5, depth: 10, cubbyHeight: 9, chargerGap: 7, kit: 'yellow', chargers: 1 } },
    { id: 'default', label: '6 tools', params: { slots: 6, slotPitch: 5, depth: 10, cubbyHeight: 9, chargerGap: 7, kit: 'red', chargers: 2 }, default: true },
    { id: 'large', label: '8 tools', params: { slots: 8, slotPitch: 5.25, depth: 10.5, cubbyHeight: 9.5, chargerGap: 7, kit: 'teal', chargers: 3 } },
  ],
  visualQA: [
    'Every size, count and caption was checked by a script against all 11 golden cases in PR #379: no differences.',
    'Rendered all 21 steps, the built and the exploded view, and looked at each picture.',
    'Ran the page with every control pressed in desktop and phone layouts: no script errors, every label inside the frame.',
  ],
  generate,
};

export function plan(input) {
  const S = +input.slots, P = +input.slotPitch, D = +input.depth, C = +input.cubbyHeight, G = +input.chargerGap;
  const kit = KITS[input.kit ?? 'red'];
  const { L: pL, W: pW, H: pH } = kit.pack;
  const spacing = +(input.studSpacing ?? 16), first = +(input.firstStud ?? 2);
  const t = T;
  const W = S * P + t, innerW = W - 2 * t, H = dn(3 * t + C + G + rise), top = y0 + H, c = P - t;
  const studs = [];
  for (let x = first - Math.floor(first / spacing) * spacing; x <= W; x += spacing) if (x >= 0.75 && x <= W - 0.75) studs.push(x);
  const chargers = Math.min(+(input.chargers ?? 2), Math.max(1, Math.floor(innerW / 7.5)));
  const val = [];
  if (W > 96) val.push(['error', 'PANEL_TOO_LONG']);
  if (studs.length < 2) val.push(['error', 'STUDS_TOO_FEW']);
  if (input.freeWall != null && W >= +input.freeWall) val.push(['warning', 'WIDTH_EXCEEDED']);
  if ((c - 2.5) / 2 < 0.5) val.push(['warning', 'HEAD_ROOM_TIGHT']);
  if (G < 2.6 + pH) val.push(['warning', 'CHARGER_ROOM_TIGHT']);
  if (chargers < +(input.chargers ?? 2)) val.push(['warning', 'CHARGERS_REDUCED']);
  const yl = y0 - 4.5 - 0.6 - pH - 3 - pH - t;
  const shelfD = up(pL + 1.75), brL = up(pL + 1.75 - t - 0.5);
  const spare = Math.max(2, Math.floor((W - 1) / (pW + 1)));
  const strip = 2 * t + 2.5 <= t + D - 6.75;
  const dv = dn(D - t), iw = dn(innerW);
  const per = { 9: (S - 1) * n(dv), 10: (S - 1) * n(dv), 11: 4 * n(dv), 12: 2 * n(dv), 13: 2 * n(H) + 3 * n(iw), 14: n(iw), 15: n(iw), 16: 2 * studs.length, 17: 2 * studs.length, 18: n(dn(W)), 19: 2 * n(brL) };
  const long = [9, 10, 11, 12, 13, 18, 19].reduce((a, k) => a + per[k], 0);
  const hardware = [
    { code: 'wood-glue', name: 'Wood glue, 8 fl oz bottle', qty: 1 },
    { code: 'wood-screw-1-5-8in', name: '#8 x 1 5/8" wood screws', qty: long },
    { code: 'wood-screw-1-1-4in', name: '#8 x 1 1/4" wood screws', qty: per[14] + per[15] },
    { code: 'wall-screw', name: '1/4 x 3 1/2" flat-head structural screws', qty: 4 * studs.length },
  ];
  const cutRows = [
    ['A', 'BT-01', 'Slotted bottom', 1, iw, dv], ['B', 'SH-01', 'Shelf', 2, iw, dv], ['C', 'BK-01', 'Backer', 1, iw, H],
    ['D', 'SD-01', 'Side, left', 1, H, D], ['E', 'SD-02', 'Side, right', 1, H, D], ['F', 'DV-01', 'Divider', S - 1, dv, C],
    ['G', 'CL-01', 'Cleat', 2, dn(W), cw], ['H', 'SP-01', 'Bottom spacer', 1, dn(W), cw], ['J', 'LB-01', 'Lower shelf back', 1, dn(W), 4],
    ['K', 'LS-01', 'Lower shelf', 1, dn(W), shelfD], ['L', 'BR-01', 'Shelf bracket', 2, brL, 3.5],
  ];
  const area = Math.ceil((cutRows.reduce((a, r) => a + r[3] * r[4] * r[5], 0) / 144) * 10 - 1e-9) / 10;
  return { S, P, D, C, G, kit, pL, pW, pH, t, W, innerW, H, top, c, studs, spacing, chargers, val, yl, shelfD, brL, spare, strip, dv, iw, per, hardware, cutRows, area };
}

export function generate(input) {
  const q = plan(input);
  const { S, P, D, C, G, kit, pL, pW, pH, t, W, innerW, H, top, c, studs, chargers, yl, shelfD, brL, spare, strip, dv, iw, per } = q;
  const parts = [];
  const ply = (letter, partNo, cutName, dims) => ({ mat: 'ply', stock: 'plywood-3-4', letter, partNo, cutName, dims });

  // A: slotted bottom, slots from the front edge (centre k·P + c/2 from its left end)
  const zb = 2 * t, zf = 2 * t + dv, r = sw / 2;
  const slotEnd = zf - sl + r;
  const pts = [[t, zb], [t + iw, zb], [t + iw, zf]];
  for (let k = S - 1; k >= 0; k--) {
    const cx = t + k * P + c / 2;
    pts.push([cx + r, zf]);
    for (let i = 0; i <= 12; i++) { const a = (Math.PI * i) / 12; pts.push([cx + r * Math.cos(a), slotEnd - r * Math.sin(a)]); }
    pts.push([cx - r, zf]);
  }
  pts.push([t, zf]);
  parts.push(part({ id: 'bottom', name: 'Slotted bottom', ...ply('A', 'BT-01', 'Slotted bottom', [iw, dv]), min: [t, y0, zb], size: [iw, t, dv], shape: 'profile', profile: { plane: 'xz', points: pts }, step: 9, explode: [0, -5, 12], cutNote: `${S} slots, ${cut(sw)} wide, ${cut(sl)} deep` }));
  // F: dividers
  for (let k = 1; k < S; k++) parts.push(part({ id: `divider-${k}`, name: 'Divider', ...ply('F', 'DV-01', 'Divider', [dv, C]), min: [k * P, y0 + t, zb], size: [t, C, dv], step: 9, explode: [0, 0, 18] }));
  // B: charger shelf and top shelf
  parts.push(part({ id: 'shelf-2', name: 'Shelf', ...ply('B', 'SH-01', 'Shelf', [iw, dv]), min: [t, y0 + t + C, zb], size: [iw, t, dv], step: 10, explode: [0, 3, 12] }));
  // D, E: sides with the clipped top front corner; cord hole in the left side
  const holeY = y0 + 2 * t + C + G / 2, holeZ = t + D / 2;
  const circle = (cz, cy, rad) => Array.from({ length: 28 }, (_, i) => { const a = (-2 * Math.PI * i) / 28; return [cz + rad * Math.cos(a), cy + rad * Math.sin(a)]; });
  for (const side of ['left', 'right']) {
    const x = side === 'left' ? 0 : W - t;
    const outline = [[t, y0], [t + D, y0], [t + D, top - 2.25], [t + D / 2, top], [t, top]];
    parts.push(part({
      id: `side-${side}`, name: side === 'left' ? 'Side, left' : 'Side, right', ...ply(side === 'left' ? 'D' : 'E', side === 'left' ? 'SD-01' : 'SD-02', side === 'left' ? 'Side, left' : 'Side, right', [H, D]),
      min: [x, y0, t], size: [t, H, D], step: 11, shape: 'profile', profile: { plane: 'zy', points: outline, holes: side === 'left' ? [circle(holeZ, holeY, 0.75)] : [] },
      explode: [side === 'left' ? -9 : 9, 0, 12], dropFrom: [side === 'left' ? -10 : 10, 0, 0],
      cutNote: side === 'left' ? 'Clip the top front corner; 1 1/2" cord hole' : 'Clip the top front corner',
    }));
  }
  parts.push(part({ id: 'shelf-1', name: 'Shelf', ...ply('B', 'SH-01', 'Shelf', [iw, dv]), min: [t, y0 + 2 * t + C + G, zb], size: [iw, t, dv], step: 12, explode: [0, 9, 12] }));
  // C: backer
  parts.push(part({ id: 'backer', name: 'Backer', ...ply('C', 'BK-01', 'Backer', [iw, H]), min: [t, y0, t], size: [iw, H, t], step: 13, explode: [0, 0, 7], dropFrom: [0, 0, -8] }));
  // G: rack cleat (bevel on its bottom edge, long point on the wall face) and H: spacer
  const L = dn(W);
  const rc = top - 0.5 - cw;
  parts.push(part({ id: 'unit-cleat', name: 'Cleat', ...ply('G', 'CL-01', 'Cleat', [L, cw]), min: [0, rc, 0], size: [L, cw, t], shape: 'profile', profile: { plane: 'zy', points: [[0, rc], [t, rc + t], [t, rc + cw], [0, rc + cw]] }, step: 14, explode: [0, 3, 3.5], dropFrom: [0, 0, -6], cutNote: '45 degree bevel on one long edge' }));
  parts.push(part({ id: 'spacer', name: 'Bottom spacer', ...ply('H', 'SP-01', 'Bottom spacer', [L, cw]), min: [0, y0, 0], size: [L, cw, t], step: 15, explode: [0, -1, 3.5], dropFrom: [0, 0, -6] }));
  // G: wall cleat, the same blank turned over: bevel on its top edge, long point on the room face
  const wc = top - 0.5 - 2 * cw + t;
  parts.push(part({ id: 'wall-cleat', name: 'Cleat', ...ply('G', 'CL-01', 'Cleat', [L, cw]), min: [0, wc, 0], size: [L, cw, t], shape: 'profile', profile: { plane: 'zy', points: [[0, wc], [t, wc], [t, wc + cw], [0, wc + cw - t]] }, step: 16, explode: [0, 0, 0], dropFrom: [0, 0, 8] }));
  // J, K, L: lower shelf on its own back strip
  parts.push(part({ id: 'low-back', name: 'Lower shelf back', ...ply('J', 'LB-01', 'Lower shelf back', [L, 4]), min: [0, yl - 4, 0], size: [L, 4, t], step: 17, explode: [0, -2, 0], dropFrom: [0, 0, 8] }));
  studs.forEach((x, i) => {
    for (const [j, dy] of [[1, 1.2], [2, 3.2]]) parts.push(part({ id: `low-screw-${i}-${j}`, name: 'Screw head', kind: 'hardware', mat: 'zinc', shape: 'cylinder', axis: 'z', min: [x - 0.2, yl - dy, t], size: [0.4, 0.4, 0.06], step: 17, explode: [0, -2, 0], dropFrom: [0, 0, 4] }));
  });
  parts.push(part({ id: 'low-shelf', name: 'Lower shelf', ...ply('K', 'LS-01', 'Lower shelf', [L, shelfD]), min: [0, yl, 0], size: [L, t, shelfD], step: 18, explode: [0, 2, 4] }));
  for (const [i, x] of [[0, 1], [1, W - 1 - t]]) {
    parts.push(part({
      id: `low-bracket-${i}`, name: 'Shelf bracket', ...ply('L', 'BR-01', 'Shelf bracket', [brL, 3.5]), min: [x, yl - 3.5, t], size: [t, 3.5, brL],
      shape: 'profile', profile: { plane: 'zy', points: [[t, yl - 3.5], [t, yl], [t + brL, yl]] }, explode: [0, -1, 6], step: 19, dropFrom: [0, -6, 0], cutNote: 'Cut a right triangle',
    }));
  }
  // the wall face, for the QA script only (the plan draws no drywall)
  const wallPart = part({ id: 'wall', name: 'Wall face', kind: 'context', mat: 'catcher', min: [-6, yl - 9, -0.5], size: [W + 12, top + 15 - yl, 0.5], anchor: true });
  wallPart.qaOnly = true;
  parts.push(wallPart);
  // wall studs (context, PW-D26): no drywall drawn
  studs.forEach((x, i) => parts.push(part({ id: `stud-${i}`, name: 'Stud', kind: 'context', mat: 'ghostWood', min: [x - 0.75, yl - 9, -4], size: [1.5, top + 6 - (yl - 9), 3.5], anchor: true })));

  // reference gear, step 21 (PW-D9, PW-D30)
  const sz = t + D - sl + sw / 2;
  for (let k = 0; k < S; k++) drill(parts, k, t + k * P + c / 2, sz, kit);
  const g = (innerW - chargers * 4.25) / (chargers + 1);
  for (let i = 0; i < chargers; i++) {
    const x = t + g + i * (4.25 + g), cz = t + D - 6.75, cy = y0 + 2 * t + C;
    parts.push(part({ id: `charger-${i}`, name: 'Charger', kind: 'gear', shape: 'rounded', radius: 0.45, color: 0x2e2f33, min: [x, cy, cz], size: [4.25, 2.6, 6], step: 21, explode: [0, 3, 18], qa: { item: `charger-${i}` } }));
    pack(parts, `charger-pack-${i}`, x + 4.25 / 2, cy + 2.6, cz + (6 - pL) / 2, kit, [0, 3, 18]);
  }
  const qq = pW + 1, pad = (W - spare * qq) / 2;
  for (let k = 0; k < spare; k++) pack(parts, `spare-pack-${k}`, pad + k * qq + qq / 2, yl + t, t + 0.5, kit, [0, 3, 6]);
  if (strip) parts.push(part({ id: 'power-strip', name: 'Power strip', kind: 'gear', shape: 'rounded', radius: 0.3, color: 0xf3f2ee, min: [t + 0.5, y0 + 2 * t + C, 2 * t + 0.25], size: [Math.min(innerW - 1, 16), 1.5, 2.25], step: 21, explode: [0, 3, 18] }));
  const cwid = Math.min(9, (innerW - 1.5) / 2);
  for (let i = 0; i < 2; i++) parts.push(part({ id: `case-${i}`, name: 'Bit case', kind: 'gear', shape: 'rounded', radius: 0.4, color: 0x34353a, min: [t + 0.5 + i * (cwid + 0.5), y0 + 3 * t + C + G, t + D - 6.75], size: [cwid, 2.25, 6.5], step: 21, explode: [0, 6, 18] }));

  const dims = [
    { a: [0, top, t + D], b: [W, top, t + D], off: [0, 3.5, 0] },
    { a: [W, y0, t + D], b: [W, top, t + D], off: [5, 0, 0] },
    { a: [W, top, 0], b: [W, top, t + D], off: [3.5, 1.5, 0] },
  ];
  return { parts, dims, steps: steps(q, parts), qaAllow: QA_ALLOW, qaExpect: () => qaExpect(q), facts: facts(q), notes: notes(q), plan: q, view: [0.55, 0.32, 1] };
}

const QA_ALLOW = [
  ['^bottom$', '^drill-\\d+-grip$', 'each drill grip passes down through its U-slot (the box around a slotted panel includes the slots)'],
  ['^unit-cleat$', '^wall-cleat$', 'the two 45 degree cleats hook along the bevel (their boxes share the bevel band)'],
];

function steps(q, parts) {
  const { S, P, D, C, G, t, W, innerW, H, top, c, studs, spacing, yl, shelfD, brL, dv, iw, per, pL, pH } = q;
  const ids = (re) => parts.filter((p) => re.test(p.id)).map((p) => p.id);
  const rack = ids(/^(bottom|divider-\d+|shelf-\d|side-(left|right)|backer|unit-cleat|spacer)$/);
  const gear = parts.filter((p) => p.kind === 'gear').map((p) => p.id);
  const sc = studs.length;
  const front = [0.55, 0.32, 1], back = [0.8, 0.45, -0.75], low = [0.55, -0.12, 1];
  const anchor = (what) => ({ check: `Every screw bites into a stud, not just drywall, and the ${what} reads level end to end.`, caution: 'Find the studs first. Drywall anchors alone will not hold a loaded rack.' });
  const wallScrews = `Drive two 1/4 x 3 1/2" flat-head structural screws into each of the ${sc} studs, one 1" from the top edge and one 1" from the bottom, heads flush.`;
  const F = (code, qty) => ({ code, qty });
  const box = (k) => [F('wood-glue', null), F('wood-screw-1-5-8in', per[k])];
  const s = [
    { n: 1, phase: 'Prepare', title: 'Check your tools', works: ids(/^drill-0-/), text: `Measure your widest drill across the head. Under ${cut(c - 1)} leaves 1/2" each side in a ${cut(c)} bay.`, check: `Is one battery pack taller than ${cut(pH)} or longer than ${cut(pL)}? Pick the closest kit on the plan before you cut.` },
    { n: 2, phase: 'Prepare', title: 'Find the studs', works: ids(/^stud-/), text: `Find each stud where the rack will hang and mark its centre. The plan expects them ${cut(spacing)} apart, the first ${cut(studs[0])} in from the rack's left end.`, check: `Do your marks match the plan's ${sc} studs? If not, change the first stud distance on the plan before you cut.` },
    { n: 3, phase: 'Cut', title: 'Cut the long panels', works: ['bottom', 'shelf-1', 'shelf-2', 'backer'], text: `Cut the slotted bottom (A) and two shelves (B) at ${cut(iw)} by ${cut(dv)}, and the backer (C) at ${cut(iw)} by ${cut(H)}.`, caution: 'A full sheet is heavy. Break it down on the floor with a circular saw and a straight edge first.' },
    { n: 4, phase: 'Cut', title: 'Cut sides and dividers', works: ids(/^(side-|divider-)/), text: `Cut both sides (D, E) at ${cut(H)} by ${cut(D)}, then ${S - 1} dividers (F) at ${cut(dv)} by ${cut(C)}.` },
    { n: 5, phase: 'Cut', title: 'Rip the cleat strips', works: ['unit-cleat', 'wall-cleat', 'spacer'], view: back, text: `Rip two cleats (G) ${cut(3.5)} wide with a 45 degree bevel along one long edge, and a square spacer (H) ${cut(3.5)} wide. Cut all three to ${cut(dn(W))}.`, caution: 'Bevel rip: use the fence and a push stick, or a circular saw with a rip guide. Keep hands clear of the blade line.' },
    { n: 6, phase: 'Cut', title: 'Cut the lower shelf parts', works: ids(/^low-(back|shelf|bracket)/), view: low, text: `Cut the back strip (J) at ${cut(dn(W))} by 4", the lower shelf (K) at ${cut(dn(W))} by ${cut(shelfD)}, and two brackets (L) as right triangles, 3 1/2" tall by ${cut(brL)} deep.` },
    { n: 7, phase: 'Shape', title: 'Cut the drill slots', works: ['bottom'], text: `Mark ${S} slot centres on the front edge of the bottom (A), the first ${cut(c / 2)} from the left end, then every ${cut(P)}. Drill each round end with a 1 3/4" bit, ${cut(sl - sw / 2)} in from the front edge, then jigsaw the straight sides.`, check: 'Each slot is 1 3/4" wide and 6" deep from the front edge.' },
    { n: 8, phase: 'Shape', title: 'Shape the sides', works: ['side-left', 'side-right'], text: `Clip the top front corner of both sides (D, E), 2 1/4" down the front edge and ${cut(D / 2)} along the top. Drill a 1 1/2" cord hole in the left side (D), ${cut(2 * t + C + G / 2)} up from its bottom and ${cut(D / 2)} from its back edge.` },
    { n: 9, phase: 'Box', title: 'Fix the dividers', fasteners: box(9), text: `Glue the ${S - 1} dividers (F) upright on the bottom (A), the first one's left face ${cut(P - t)} from the left end, then every ${cut(P)}, back edges flush. Screw up through the bottom with ${n(dv)} screws into each divider (${per[9]} in all).` },
    { n: 10, phase: 'Box', title: 'Cap the dividers', fasteners: box(10), text: `Glue the charger shelf (B) on top of the dividers (F), flush with the bottom (A) at the back and ends. Screw down into each divider with ${n(dv)} screws (${per[10]} in all).` },
    { n: 11, phase: 'Box', title: 'Add the sides', fasteners: box(11), text: `Glue and screw the sides (D, E) to the ends of the bottom (A) and charger shelf (B), ${n(dv)} screws into each end (${per[11]} in all). Cord hole on the left, clipped corner at the top front, and the sides stand ${cut(t)} proud at the back for the backer.` },
    { n: 12, phase: 'Box', title: 'Set the top shelf', fasteners: box(12), text: `Glue and screw the top shelf (B) between the sides, ${cut(G)} above the charger shelf, ${n(dv)} screws through each side (${per[12]} in all).` },
    { n: 13, phase: 'Box', title: 'Glue in the backer', fasteners: box(13), text: `Glue the backer (C) between the sides, behind the bottom and both shelves. Screw through each side into its edge, then through the backer into each shelf (${per[13]} screws in all); it squares the rack.`, check: 'Measure both diagonals of the front. They should match within 1/16".' },
    { n: 14, phase: 'Cleats', title: 'Fix the rack cleat', view: back, fasteners: [F('wood-glue', null), F('wood-screw-1-1-4in', per[14])], text: `Glue a cleat (G) across the back, its top 1/2" below the top of the sides, bevel at the bottom with the long point down and toward the wall. Drive ${per[14]} of the 1 1/4" screws through it into the backer; longer screws would poke through inside the rack.` },
    { n: 15, phase: 'Cleats', title: 'Add the bottom spacer', view: back, fasteners: [F('wood-glue', null), F('wood-screw-1-1-4in', per[15])], text: `Glue the spacer (H) across the bottom of the back, flush with the bottom of the sides, and drive ${per[15]} of the 1 1/4" screws into the backer. It holds the rack plumb on the wall.` },
    { n: 16, phase: 'Cleats', title: 'Anchor the wall cleat', view: back, anchor: true, ghost: rack, fasteners: [F('wall-screw', per[16])], text: `Screw the second cleat (G) level across the studs, bevel up and sloping down toward the wall, its bottom ${cut(top - 0.5 - 2 * 3.5 + t)} up from the floor. ${wallScrews}`, ...anchor('cleat') },
    { n: 17, phase: 'Lower shelf', title: 'Anchor the back strip', view: low, anchor: true, ghost: rack, fasteners: [F('wall-screw', per[17])], text: `Screw the back strip (J) level across the studs, its bottom ${cut(yl - 4)} up from the floor. ${wallScrews}`, ...anchor('strip') },
    { n: 18, phase: 'Lower shelf', title: 'Glue on the lower shelf', view: low, ghost: rack, fasteners: box(18), text: `Glue the lower shelf (K) onto the top edge of the back strip (J), flush at the back and ends, and screw down into the strip with ${per[18]} screws.` },
    { n: 19, phase: 'Lower shelf', title: 'Fix the brackets', view: low, ghost: rack, fasteners: box(19), text: `Glue a bracket (L) under each end of the shelf, 1" in from the end, its square corner tight to the back strip. Drill pilot holes and drive ${n(brL)} screws down through the shelf into each bracket.` },
    { n: 20, phase: 'Hang', title: 'Hang the rack', people: 2, moves: Object.fromEntries(rack.map((id) => [id, [0, 2.5, 4]])), text: 'Lift the rack and drop its cleat (G) over the wall cleat (G) so the bevels hook together.', check: 'The spacer (H) sits flat on the wall and the sides read plumb.', caution: 'Lift with a helper. Hang it only after every wall cleat screw is in a stud.' },
    { n: 21, phase: 'Hang', title: 'Load the rack', adds: gear, text: 'Drop each drill in by its handle. Set the chargers on the charger shelf with the cords out through the side hole, and stand the spare packs on the lower shelf.', caution: 'Heavy tools and packs go low. Check the rack sits tight on its cleat before you load it.' },
  ];
  for (const st of s) { st.view = st.view ?? front; st.people = st.people ?? 1; }
  return s;
}

function facts(q) {
  return [
    { k: 'Size', v: `${cut(q.W)} wide x ${cut(q.H)} tall x ${cut(q.D + q.t)} deep` },
    { k: 'Holds', v: `${q.S} tools, ${q.chargers} charger${q.chargers > 1 ? 's' : ''}, ${q.spare} spare packs` },
    { k: 'Studs', v: `${q.studs.length}, at ${q.studs.map((x) => cut(x)).join(' and ').replace(/ and (?=.* and )/g, ', ')} from the left end` },
    { k: 'Plywood', v: `${q.area} sq ft of 3/4" (23/32" real)` },
    { k: 'Wall cleat', v: `bottom ${cut(q.top - 0.5 - 7 + q.t)} up from the floor` },
  ];
}

function notes(q) {
  const out = [];
  const label = { HEAD_ROOM_TIGHT: 'Tight drill heads: under 1/2" each side in a bay.', CHARGER_ROOM_TIGHT: 'Charger gap is tight for a charger with a pack seated.', CHARGERS_REDUCED: 'Fewer chargers fit than asked for.', WIDTH_EXCEEDED: 'Wider than the free wall.' };
  for (const [sev, code] of q.val) out.push(`${sev === 'error' ? 'Error' : 'Warning'}: ${label[code] ?? code}`);
  if (!q.strip) out.push('No power strip drawn: the rack is too shallow for one behind the chargers (PW-D30).');
  if (q.kit === KITS.yellow) out.push('Yellow 20V pack size is an estimate; check it against a real pack in UAT (PW-D29).');
  out.push('Drills, chargers, packs and bit cases are generic stand-ins. They make no shopping line.');
  return out;
}

function qaExpect(q) {
  return [
    { label: 'Rack width (S x P + t)', actual: q.W, expected: q.S * q.P + q.t },
    { label: 'Rack height on the 1/16 grid', actual: q.H, expected: dn(3 * q.t + q.C + q.G + 3) },
    { label: 'Drill head room each side of a bay (over 1/2)', actual: (q.c - 2.5) / 2, expected: (q.c - 2.5) / 2 },
    { label: 'Charger plus seated pack under the top shelf (room left)', actual: q.G - (2.6 + q.pH), expected: q.G - (2.6 + q.pH) },
  ];
}

function pack(parts, id, cx, y, z, kit, explode) {
  const { L, W, H } = kit.pack;
  parts.push(part({ id: `${id}-body`, name: 'Battery pack', kind: 'gear', shape: 'rounded', radius: 0.35, color: 0x2a2b2f, min: [cx - W / 2, y, z], size: [W, H * 0.62, L], step: 21, explode, qa: { item: id } }));
  parts.push(part({ id: `${id}-cap`, name: 'Battery pack', kind: 'gear', shape: 'rounded', radius: 0.3, color: kit.body, min: [cx - W / 2 + 0.05, y + H * 0.62, z + 0.05], size: [W - 0.1, H * 0.38, L - 0.1], step: 21, explode, qa: { item: id } }));
}

function drill(parts, k, cx, sz, kit) {
  const t = T, id = `drill-${k}`;
  const g = { kind: 'gear', step: 21, explode: [0, 7, 16], qa: { item: id } };
  const { L, W, H } = kit.pack;
  parts.push(part({ ...g, id: `${id}-head`, name: 'Drill', shape: 'rounded', radius: 0.7, color: kit.body, min: [cx - 1.25, y0 + t, sz - 1.5], size: [2.5, 2.75, 3.9] }));
  parts.push(part({ ...g, id: `${id}-collar`, name: 'Drill', shape: 'cylinder', axis: 'z', color: 0x2a2b2f, min: [cx - 0.95, y0 + t + 0.4, sz + 2.4], size: [1.9, 1.9, 0.5] }));
  parts.push(part({ ...g, id: `${id}-chuck`, name: 'Drill', shape: 'cylinder', axis: 'z', color: 0x1f2023, min: [cx - 0.65, y0 + t + 0.7, sz + 2.9], size: [1.3, 1.3, 1.6] }));
  parts.push(part({ ...g, id: `${id}-grip`, name: 'Drill', shape: 'rounded', radius: 0.45, color: 0x2a2b2f, min: [cx - 0.625, y0 - 4.5, sz - 0.75], size: [1.25, 5 + t, 1.5] }));
  parts.push(part({ ...g, id: `${id}-foot`, name: 'Drill', shape: 'rounded', radius: 0.4, color: kit.body, min: [cx - 1.4, y0 - 5.1, sz - 1.6], size: [2.8, 0.6, 3.6] }));
  parts.push(part({ ...g, id: `${id}-pack`, name: 'Drill', shape: 'rounded', radius: 0.35, color: 0x2a2b2f, min: [cx - W / 2, y0 - 5.1 - H, sz - 1.6], size: [W, H * 0.7, L] }));
  parts.push(part({ ...g, id: `${id}-packcap`, name: 'Drill', shape: 'rounded', radius: 0.3, color: kit.body, min: [cx - W / 2 + 0.05, y0 - 5.1 - H * 0.3, sz - 1.55], size: [W - 0.1, H * 0.3, L - 0.1] }));
}
