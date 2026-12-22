// File cabinet workbench: the 0.6.0 draft model, built to match the spec in
// docs/requirements/EP-File-Cabinet-Workbench (ST-01 parts, ST-02 steps, decisions FC-D3 to FC-D46).
// Inches; floor at y = 0; back of the boxes at z = 0; x runs left to right along the front.
import { part, inches } from '../lib/c1x-core.js';

// Stock (FC-D4, FC-D17, FC-D43): 3/4 birch plywood is really 23/32; 3/4 MDF; 1/16 laminate; 4x4 feet; 2x4 base; 1x2 trim.
const P = 23 / 32, Tm = 0.75, Tl = 1 / 16, F = 3.5, R = 3.5, t2 = 1.5, bt = 0.75, bw = 1.5;
const c = 1 / 16; // clearance each side of a cabinet
const a = 0.25; // least clearance over a cabinet
const ORDS = ['first', 'second', 'third', 'fourth', 'fifth', 'sixth', 'seventh', 'eighth']; // cross pieces, counted from the left
const s = 4; // strip depth
const K = 3; // toe kick: the base stops this far behind the box front (FC-D44)
const HALF = Math.floor((48 - 1 / 8) / 2 * 16) / 16; // half a sheet less a kerf: 23 15/16 (FC-D43)
const up16 = (x) => Math.ceil(x * 16 - 1e-9) / 16;
const down16 = (x) => Math.floor(x * 16 + 1e-9) / 16;
const S = (L, p) => Math.max(2, Math.ceil((L - 4) / p - 1e-9) + 1); // screws along a joint (FC-D30)
const perim = (L, D) => 2 * S(L, 8) + 2 * (S(D, 8) - 2);

const base = { cw: 15, cd: 19, ch: 27.5, bT: 7 }; // Robert's own cabinets and base (FC-D43, FC-D44)

export const HARDWARE = {
  'wall-screw': '1/4" x 3 1/2" flat-head structural screws',
  'pocket-screw-1-1-4in': '#8 x 1 1/4" coarse-thread pocket screws',
  'wood-screw-1-5-8in': '#8 x 1 5/8" flat-head wood screws',
  'wood-screw-2in': '#8 x 2" flat-head wood screws',
  'wood-screw-1-1-4in': '#8 x 1 1/4" flat-head wood screws',
  'brad-1-1-4in': '1 1/4" brad nails, 18 gauge',
  'contact-cement': 'Contact cement',
  'wood-glue': 'Wood glue',
  'saw-bolt': '5/16" x 3" bolts, each with two washers and a lock nut',
};

export default {
  id: 'file-cabinet-workbench',
  title: 'File cabinet workbench',
  short: 'File cabinet workbench',
  price: '$15',
  skill: 'Building a plywood box to fit things you already own, with a frame base and a laminate work top',
  mount: 'floor',
  gearLabel: 'Cabinets and saw',
  blurb: 'Draft for 0.6.0, built from the plan spec: every part, size and build step here is what the plan engine will make. Bought filing cabinets slide into birch plywood boxes on a 2x4 base, under an MDF top wrapped in 1x2 trim and faced with laminate. Play the steps on the model and check the cut list beside it.',
  sizes: [
    { id: 'saw', label: 'Miter Saw Station', params: { ...base, n: 3, layout: 'two-units-saw', G: 30, sd: 3.75 }, default: true },
    { id: 'two', label: '6 cabinets', params: { ...base, n: 6, layout: 'one-unit' } },
    { id: 'one', label: '3 cabinets', params: { ...base, n: 3, layout: 'one-unit' } },
    { id: 'two-cab', label: '2 cabinets', params: { ...base, n: 2, layout: 'one-unit' } },
    { id: 'low', label: 'Low base', params: { ...base, n: 3, layout: 'one-unit', bT: 3.5 } },
    { id: 'min', label: 'Smallest', params: { cw: 12, cd: 18, ch: 24, bT: 7, n: 1, layout: 'two-units-saw', G: 24, sd: 2 } },
    { id: 'max', label: 'Largest', params: { cw: 12, cd: 30, ch: 30, bT: 10, n: 7, layout: 'two-units-saw', G: 36, sd: 6 } },
  ],
  visualQA: [
    'Draft for review: sizes follow the 0.6.0 spec (PR 387) and its golden cases at 23/32" plywood, with your own 15 x 19 x 27 1/2" cabinets as the default.',
    'Cabinets are generic stand-ins; the saw is drawn after a 12" DeWalt sliding miter saw and the vac after a Ridgid 16 gallon wet/dry vac, in C1X orange and without their marks.',
  ],
  generate,
};

export function geom(i) {
  const n = i.n, u = i.layout === 'one-unit' ? 1 : 2, saw = i.layout === 'two-units-saw';
  const G = saw ? i.G : 0, sd = saw ? i.sd : 0;
  const cw = i.cw, cd = i.cd, ch = i.ch;
  const D = Math.max(cd, HALF); // box depth (FC-D43)
  const sw = cw + 2 * c;
  const W = up16((n + 1) * P + n * sw);
  const hs = up16(P + ch + a);
  const bT = i.bT ?? 7; // base height (FC-D44)
  const sT = bT + hs;
  const H = sT + P + Tm + Tl;
  const gap = Math.max(G, 2 * bt);
  const g = { n, u, saw, G, sd, cw, cd, ch, D, sw, W, hs, bT, H, sT, tY: sT + P + Tm, ls: down16(hs - P), bottom: W - 2 * P,
    // a foot in each inside corner; over 6 ft wide, a pair against the (n/2 + 1)th cross piece too (FC-D52)
    mid: bT === R || W <= 72 ? 0 : Math.floor(n / 2),
    feet: bT === R ? 0 : (W > 72 ? 6 : 4),
    Bd: D - K, gap, length: u * W + (u - 1) * gap + 2 * bt, depth: D + bt,
    top: W + 2 * bt }; // laminate top and front trim length
  g.split = g.top > 96; g.half = up16(g.top / 2); // past 8 ft they come in two halves meeting in the middle (FC-D49)
  g.x0 = (k) => bt + k * (W + gap);
  if (saw) { g.xa = bt + W; g.xb = bt + W + G; g.cline = down16(hs + P - sd); g.shY = bT + g.cline; g.ss = g.shY + Tm + Tl; }
  return g;
}

function unitHw(g) {
  const { n, D, W } = g; const strips = 2 * (n - 1);
  return {
    frame: { 'wall-screw': 4 * (n + 1) },
    feet: { 'wall-screw': 4 * g.feet },
    sides: { 'pocket-screw-1-1-4in': 2 * S(D, 6) }, // pocket holes, FC-D50
    strips: { 'pocket-screw-1-1-4in': 2 * strips },
    top: { 'pocket-screw-1-1-4in': 2 * S(D, 6) + 2 * strips },
    base: { 'wood-screw-2in': 4 * n },
    mdf: { 'wood-screw-1-1-4in': perim(W, D) },
    trim: { 'brad-1-1-4in': (g.split ? 2 * S(g.half, 8) : S(g.top, 8)) + 2 * S(D + bt, 8) },
  };
}
const addHw = (t, h) => { for (const [k, v] of Object.entries(h)) t[k] = (t[k] ?? 0) + v; return t; };
const lst = (items) => { items = items.filter(Boolean); return items.length === 1 ? items[0] : items.slice(0, -1).join(', ') + ' and ' + items[items.length - 1]; };

/** Steps in ST-02's order with its drop rules, captions, checks, cautions, people and hardware. */
function buildSteps(g, qty) {
  const { n, D, W, G, saw } = g;
  const two = g.u === 2;
  const hw = unitHw(g);
  const f = inches;
  const q = (L) => qty[L] ?? 0;
  const bmarks = []; const tmarks = []; const xmarks = [];
  for (let k = 1; k < n; k++) { const m = k * g.sw + (k - 1) * P; bmarks.push(m); tmarks.push(m + P); xmarks.push(P + k * g.sw + (k - 1) * P + P / 2); }
  const out = [];
  const st = (key, phase, title, o = {}) => { if (o.keep === false) return; out.push({ key, phase, title, people: o.people ?? 1, hardware: o.hardware ?? {}, cuts: o.cuts ?? [], ...o.d }); };
  const ov = 0.5, dl = D + bt + ov;

  st('measure', 'Prepare', 'Measure your cabinets', { d: { show: 'cabinet', text: `Measure every cabinet and use the largest: ${f(g.cw)} wide, ${f(g.cd)} deep and ${f(g.ch)} tall. Same numbers? Carry on.`, check: 'Different numbers: change the cabinet sizes on the plan before you cut.' } });
  st('measure-saw', 'Prepare', 'Measure your saw', { keep: saw, d: { show: 'saw', text: `Measure your miter saw from the bottom of its base to the top of its table: ${f(g.sd)}. Same number? Carry on.`, check: 'Different number: change the saw drop on the plan before you cut.' } });
  st('rip', 'Cut', 'Rip the plywood', { cuts: ['A', 'B', 'C', 'D'].filter(q), d: { text: `Rip the plywood into strips ${f(D)}${n > 1 ? ` and ${f(s)}` : ''} wide, as the sheet layout shows.`, caution: 'Long rips: support both sides of the cut and run the saw against a straight guide.' } });
  const box = [`${q('A')} sides (A) at ${f(g.hs)}`, q('B') > 1 ? `${q('B')} bottoms (B) at ${f(g.bottom)}` : `the bottom (B) at ${f(g.bottom)}`,
    q('C') > 1 ? `${q('C')} tops (C) at ${f(W)}` : `the top (C) at ${f(W)}`];
  if (q('D')) box.push(`${q('D')} strips (D) at ${f(g.ls)}`);
  st('crosscut', 'Cut', 'Crosscut the box parts', { cuts: ['A', 'B', 'C', 'D'].filter(q), d: { text: `Crosscut ${lst(box)}.` } });
  const mdf = q('Q') > 1 ? `${q('Q')} MDF tops (Q) ${f(W)} by ${f(D)}` : `the MDF top (Q) ${f(W)} by ${f(D)}`;
  st('mdf-cut', 'Cut', 'Cut the MDF tops', { cuts: ['Q', 'E'].filter(q), d: { text: `Rip the MDF in half, ${f(D)} wide, and cut ${mdf}${saw ? `, and the saw shelf (E) at ${f(G)} from what's left.` : '.'}` } });
  const lam = g.split ? `${q('F')} laminate halves (F) ${f(g.half + ov / 2)} by ${f(dl)}, square and clean on the end where they meet`
    : q('F') > 1 ? `${q('F')} laminate tops (F) ${f(g.top + ov)} by ${f(dl)}` : `the laminate top (F) ${f(g.top + ov)} by ${f(dl)}`;
  st('lam-cut', 'Cut', 'Cut the laminate', { cuts: ['F', 'G'].filter(q), d: { text: `Cut ${lam}${saw ? `, and the shelf laminate (G) ${f(G + ov)} by ${f(dl)}` : ''}. Each is 1/2" bigger than its top both ways${g.split ? ' at its outside edges' : ''}, so you can trim it flush later.`, caution: 'Laminate chips and splinters: cut it with a fine-tooth blade, face down under a circular saw, and wear eye protection.' } });
  st('base-cut', 'Cut', 'Cut the 2x4 base parts', { cuts: ['H', 'J', 'K'].filter(q), d: { text: `From 2x4, cut ${q('H')} base rails (H) at ${f(W)} and ${q('J')} cross pieces (J) at ${f(g.Bd - 2 * t2)}${saw ? `, and 2 shelf cleats (K) at ${f(D)}.` : '.'}` } });
  st('feet-cut', 'Cut', 'Cut the feet', { keep: g.feet > 0, cuts: ['L'], d: { text: `From 4x4, cut ${q('L')} feet (L), each ${f(g.bT)} long.`, caution: "Short blocks: clamp the 4x4 to the saw's fence and keep your hands clear of the blade." } });
  const fr = g.split ? `${q('M')} front trim halves (M) at ${f(g.half)}, square where they meet in the middle,`
    : q('M') > 1 ? `${q('M')} front trims (M) at ${f(g.top)}` : `the front trim (M) at ${f(g.top)}`;
  st('trim-cut', 'Cut', 'Cut the trim', { cuts: ['M', 'T', 'N'].filter(q), d: { text: `From 1x2, cut ${fr} and ${q('T')} end trims (T) at ${f(D + bt)}, mitered 45 degrees where they meet at the front corners, lengths to the long point${saw ? `. Cut the shelf band (N) square at ${f(G)}.` : '.'}` } });
  const mid = n > 1 ? ` and one centered at ${lst(xmarks.map((x) => f(x)))} from the left end` : '';
  st('frame', 'Base', 'Build the base frame', { hardware: hw.frame, d: { text: `Set two base rails (H) on edge and fit a cross piece (J) between them at each end${mid}, so the frame is ${f(g.Bd)} deep. Drive two 3 1/2" screws through the rail into each end of each cross piece.`, check: 'Measure both diagonals. They should match within 1/16".' } });
  st('feet', 'Base', 'Screw in the feet', { keep: g.feet > 0, hardware: hw.feet, d: { text: `Turn the frame upside down on a flat floor. Stand a foot (L) ${g.mid ? `in each inside corner and two more against the right side of the ${ORDS[g.mid]} cross piece (J) from the left, one at each rail, all flat on the floor` : 'in each inside corner, flat on the floor'}. Drive two 3 1/2" screws through the rail and two through the cross piece into each foot.`, check: 'Turn it over where the bench will go. It should sit flat without rocking.' } });
  const holes = [`${S(D, 6)} along each end of the bottom (B) on its underside`, `${S(D, 6)} along the top edge of each side (A) on its inside face`];
  if (n > 1) holes.push('two at each end of every strip (D) on one face');
  st('pocket', 'Box', 'Drill the pocket holes', { d: { glow: ['A', 'B', 'D'], text: `Set the pocket hole jig for 3/4" stock and drill ${lst(holes)}.`, check: 'Lay the parts out. Every hole should be on a face the base, the top or a cabinet will hide.' } });
  st('lines', 'Box', 'Mark the strip lines', { keep: n > 1, d: { glow: ['B', 'C'], text: `Square a line across the inside face of the bottom (B) at ${lst(bmarks.map((m) => f(m)))} from its left end, and of the top (C) at ${lst(tmarks.map((m) => f(m)))}. Each line is a strip's left face.` } });
  st('sides', 'Box', 'Join the sides to the bottom', { hardware: addHw({ ...hw.sides }, { 'wood-glue': 1 }), d: { text: `Work with the box lying on its back. Glue each end of the bottom (B) to the inside face of a side (A), flush at the bottom, front and back, and drive ${hw.sides['pocket-screw-1-1-4in'] / 2} pocket screws 1 1/4" long into each side.`, check: 'Hold a framing square in each corner. Each side should be square to the bottom.' } });
  st('strips', 'Box', 'Set in the strips', { keep: n > 1, hardware: hw.strips, d: { text: 'Glue a strip (D) on edge at each line, one flush with the front and one flush with the back, its pocket holes facing the same way. Drive two pocket screws 1 1/4" long through each strip into the bottom.', check: 'Hold a square against each strip. It should stand square to the bottom.' } });
  st('top', 'Box', 'Screw on the top', { hardware: hw.top, d: { text: n > 1 ? 'Glue the top edges of the sides and strips and set the top (C) on them, flush all round. Drive pocket screws through every hole in the sides and strips into the top.' : 'Glue the top edges of the sides and set the top (C) on them, flush all round. Drive pocket screws through every hole in the sides into the top.', check: 'Measure both diagonals of the front. They should match within 1/16".' } });
  st('box-base', 'Box', 'Fix the box to the base', { people: 2, hardware: hw.base, d: { glow: ['A', 'B', 'C', 'D'], text: `With a helper, stand the box up and set it on the base, flush at the back and both ends. The base stops ${f(K)} short of the box's front, leaving room for your toes. Drive two 2" screws down through the bottom into each rail in every bay.` } });
  st('mdf', 'Top', 'Glue down the MDF top', { hardware: hw.mdf, d: { text: `Spread glue on the top (C) and set the MDF top (Q) on it, flush all round. Screw it down with ${hw.mdf['wood-screw-1-1-4in']} screws 1 1/4" long, 1" in from the edges and no more than 8" apart, heads countersunk flush.`, check: 'Run a hand over every screw head. None should stand proud, or it will show through the laminate.' } });
  st('trim', 'Top', 'Nail on the trim', { hardware: hw.trim, d: { text: `${g.split ? 'Glue and nail the front trim halves (M) across the front, butted tight at the middle, and' : 'Glue and nail the front trim (M) across the front and'} an end trim (T) on each end, miters closed and tops flush with the MDF (Q), with ${hw.trim['brad-1-1-4in']} brad nails 1 1/4" long. Leave the back bare.`, check: 'Slide a straightedge across each joint. The trim should sit flush with the MDF; sand down any high spot.' } });
  st('laminate', 'Top', 'Glue down the laminate', { hardware: { 'contact-cement': 1 }, d: { text: g.split ? 'Brush contact cement on the MDF and trim and on the back of both laminate halves (F), and let it dry. Over dowels, lay the first half with its clean end on the middle, then the second butted tight to it, pulling the dowels out as you go. Roll both down hard with a J-roller, middle out.' : "Brush contact cement on the MDF and trim and on the back of the laminate (F), and let both dry until they don't stick to a knuckle. Lay dowels across the top, set the laminate on them overhanging all round, and pull them out from the middle. Roll it down hard with a J-roller, middle out.", check: 'Tap the top all over. A hollow sound is a loose spot: roll it again, pressing harder.', caution: 'Contact cement fumes: open the door and keep flames away. The laminate grabs on first touch, so place it once.' } });
  st('flush', 'Top', 'Trim the laminate flush', { d: { glow: ['F'], text: 'Run a router with a flush-trim bit round the edge, its bearing on the trim and the back of the MDF, until the laminate is flush all round. Ease the sharp edge with a file.', caution: "Wear eye protection, and feed the router counterclockwise round the top so it doesn't pull away from you." } });
  st('cabinets', 'Cabinets', 'Slide in the cabinets', { people: 2, d: { text: `With a helper, slide a cabinet into each bay, its front flush with the front of the box.${D > g.cd ? ` Each leaves ${f(D - g.cd)} free at the back.` : ''}`, check: n > 1 ? 'Each drawer should open without touching the strips or the trim.' : 'Each drawer should open without touching the sides or the trim.' } });
  if (two) {
    const u2 = {};
    for (const k of ['frame', 'feet', 'sides', 'strips', 'top', 'base', 'mdf', 'trim']) { if ((k === 'strips' && n === 1) || (k === 'feet' && !g.feet)) continue; addHw(u2, hw[k]); }
    st('unit2', 'Second unit', 'Build the second unit', { people: 2, hardware: u2, d: { text: '' } });
  }
  if (saw) {
    const ph = 'Miter saw station';
    st('set-apart', ph, 'Set the units apart', { people: 2, d: { text: `With a helper, stand the second unit's box ${f(G)} from the first's, fronts in line. Lay the saw shelf (E) flat on the floor between them as a spacer, then lift it out.`, check: 'Lay a level across both counters. Shim under the base until it reads level.' } });
    st('cleats', ph, 'Screw on the shelf cleats', { hardware: { 'wood-screw-2in': 2 * S(D, 6) }, d: { text: `Mark a line ${f(g.cline)} up from the bottom edge of each side (A) facing the station. Glue and screw a cleat (K) on edge with its top on the line, flush front and back, with ${S(D, 6)} screws 2" long.`, caution: 'Use 2" screws here. Longer ones come through the side into the cabinet bay.' } });
    st('shelf-band', ph, 'Nail on the shelf band', { hardware: { 'brad-1-1-4in': S(G, 8) }, d: { text: `Lift the saw shelf (E) onto sawhorses. Glue its front edge and nail the shelf band (N) across it with ${S(G, 8)} brad nails 1 1/4" long, its top flush with the shelf.` } });
    st('shelf-lam', ph, 'Laminate the saw shelf', { d: { text: 'Glue the shelf laminate (G) to the shelf and its band with contact cement and roll it down hard, as on the top. Trim it flush all round with the router.' } });
    st('shelf', ph, 'Fit the saw shelf', { hardware: { 'wood-screw-1-5-8in': 2 * S(D, 6) }, d: { glow: ['E', 'N', 'G'], text: `Set the saw shelf (E) on the cleats (K), flush front and back, and drive ${S(D, 6)} screws 1 5/8" long down into each cleat.`, check: 'Lay a level on the shelf. It should read level both ways.' } });
    st('saw', ph, 'Bolt down the saw', { hardware: { 'saw-bolt': 4 }, d: { text: 'Center the saw on the shelf and mark through the 4 holes in its base. Drill a 3/8" hole at each mark and bolt the saw down with 5/16" by 3" bolts, a washer each side and a lock nut under the shelf.', check: 'Lay a straightedge from one counter across the saw table to the other. It should touch all three.', caution: 'Unplug the saw before you drill or bolt it down.' } });
    st('vac', ph, 'Park the shop vac', { d: { text: 'Park the shop vac in the open bay under the saw shelf.' } });
  }
  out.forEach((x, i) => { x.n = i + 1; x.layout = x.phase === 'Prepare' || x.phase === 'Cut'; }); // cut steps show the pieces laid out, not the bench
  if (two) {
    const keys = out.map((x) => x.key);
    const u2 = out.find((x) => x.key === 'unit2');
    u2.text = `Build the second unit the same way, steps ${keys.indexOf('frame') + 1} to ${keys.indexOf('cabinets') + 1}, with another ${n} cabinet${n > 1 ? 's' : ''}.`;
  }
  return out;
}

export function generate(input) {
  const g = geom(input);
  const { n, D, W, G, saw } = g;
  const parts = [];
  const qty = {};
  const count = (L) => { qty[L] = (qty[L] ?? 0) + 1; };
  // pass 1: count parts per letter (for the cut captions), pass 2: build with step numbers
  const layout = (emit) => {
    for (let u = 1; u <= g.u; u++) unit(emit, g, u, g.x0(u - 1));
    if (saw) station(emit, g);
  };
  layout((L) => count(L));
  const steps = buildSteps(g, qty);
  const at = Object.fromEntries(steps.map((x) => [x.key, x.n]));
  layout((L, o, key, unitNo) => parts.push(part({ ...o, letter: L, step: unitNo === 2 && at.unit2 ? at.unit2 : at[key] })));
  for (let u = 1; u <= g.u; u++) for (let k = 1; k <= n; k++) cabinet(parts, g, u, k, g.x0(u - 1) + P + (k - 1) * (g.sw + P) + c, u === 2 && at.unit2 ? at.unit2 : at.cabinets);
  if (saw) { saw3d(parts, g, at.saw); vac(parts, g, at.vac); }

  const dims = [
    { a: [0, 0, g.depth], b: [g.length, 0, g.depth], off: [0, 0, 8] },
    { a: [g.length, 0, g.depth], b: [g.length, g.H, g.depth], off: [6, 0, 0] },
    { a: [g.length, g.H, 0], b: [g.length, g.H, g.depth], off: [6, 2, 0] },
  ];
  const totals = {};
  for (const x of steps) addHw(totals, x.hardware);

  const qaExpect = () => {
    const rows = [
      { label: 'Counter height', actual: g.H, expected: g.bT + up16(P + g.ch + a) + P + Tm + Tl },
      { label: 'Unit width', actual: W, expected: up16((n + 1) * P + n * g.sw) },
    ];
    if (saw) rows.push({ label: 'Saw table meets the counter', actual: g.ss + g.sd, expected: g.H, tol: 1 / 32 + 1e-9 });
    return rows;
  };

  return {
    parts, dims, steps, qaExpect, qaAllow: [['-trim-front', '-trim-left', 'mitered front corner (only the boxes overlap)'], ['-trim-front', '-trim-right', 'mitered front corner (only the boxes overlap)']], hardware: totals,
    notes: [
      'The cabinets are bought, not built: used filing cabinets often sell cheaply secondhand, there are no drawers to build, they are made to last, and they slide in and out of their bays.',
      'Sizes, parts, letters and steps follow the 0.6.0 spec. The cabinet, saw and vac are stand-ins drawn from the spec.',
      'Steps play on the finished pose: in the real build the box is put together lying on its back, then stood on the base (step "Fix the box to the base").',
      saw ? "The saw shelf drop is your saw's base-to-table height. Measure it and change it on the plan." : 'Two units can stand either side of a lowered miter saw shelf: pick "Miter Saw Station".',
    ],
    pivots: [{ id: 'drawer', type: 'slide', origin: [0, 0, 0], dir: [0, 0, 1], from: 0, to: g.cd * 0.62 }],
    motion: { label: 'Open a file drawer', start: 0 },
    facts: [
      { k: 'Counter', v: `${inches(g.length)} long, ${inches(g.depth)} deep, ${inches(up16(g.H))} high` }, // rounded up to the 1/16 (FC-D51)
      { k: 'Units', v: `${g.u} x ${n} cabinet${n > 1 ? 's' : ''}, each box ${inches(W)} wide and ${inches(D)} deep` },
      { k: 'Box', v: '3/4 birch plywood (23/32 real), strips front and back, joined with pocket screws' },
      { k: 'Base', v: g.feet ? `2x4 frame on edge with 4x4 feet up inside its corners${g.mid ? ' and a pair at the middle' : ''}, ${inches(g.bT)} high, set ${inches(K)} back for a toe kick` : `2x4 frame on edge, on the floor, set ${inches(K)} back for a toe kick` },
      { k: 'Top', v: `3/4 MDF on the plywood, wrapped front and ends in 1x2 trim, faced with laminate${g.split ? '; the laminate and front trim come in two halves, longer than 8 ft' : ''}` },
      ...(saw ? [{ k: 'Miter saw station', v: `${inches(G)} wide, saw table level with the counter` }] : []),
    ],
    view: [0.7, 0.45, 1],
    floor: true,
  };
}

function unit(emit, g, u, x0) {
  const { n, D, W, hs, bT, sT, sw, tY, Bd } = g;
  const id = `u${u}`;
  const sheet = (o) => ({ mat: 'ply', stock: 'birch-23/32', ...o });
  const lum = { mat: 'pine', stock: '2x4' };
  const y0 = bT - R; // rails on edge, their tops at the base top
  // base: rails, cross pieces (step "Build the base frame"), feet up inside the corners (step "Screw in the feet")
  emit('H', { id: `${id}-rail-back`, name: 'Base rail', ...lum, min: [x0, y0, 0], size: [W, R, t2], grain: 'x', explode: [0, -3, -8] }, 'frame', u);
  emit('H', { id: `${id}-rail-front`, name: 'Base rail', ...lum, min: [x0, y0, Bd - t2], size: [W, R, t2], grain: 'x', explode: [0, -3, 8] }, 'frame', u);
  const stripX = [];
  for (let k = 1; k < n; k++) stripX.push(x0 + P + k * sw + (k - 1) * P);
  const cross = [['left', x0], ...stripX.map((sx, k) => [String(k + 1), sx + P / 2 - t2 / 2]), ['right', x0 + W - t2]];
  for (const [nm, cx] of cross) emit('J', { id: `${id}-cross-${nm}`, name: 'Cross piece', ...lum, min: [cx, y0, t2], size: [t2, R, Bd - 2 * t2], grain: 'z', explode: [0, -3, 0] }, 'frame', u);
  if (g.feet) {
    const fx = [['left', x0 + t2], ['right', x0 + W - t2 - F]];
    if (g.mid) fx.push(['mid', cross[g.mid][1] + t2]);
    for (const [nx, x] of fx) for (const [nz, z] of [['back', t2], ['front', Bd - t2 - F]]) emit('L', { id: `${id}-foot-${nx}-${nz}`, name: 'Foot', mat: 'pine', stock: '4x4', min: [x, 0, z], size: [F, bT, F], grain: 'y', explode: [0, -6, 0] }, 'feet', u);
  }
  // box
  emit('B', sheet({ id: `${id}-bottom`, name: 'Box bottom', min: [x0 + P, bT, 0], size: [W - 2 * P, P, D], explode: [0, 2, 0] }), 'sides', u);
  emit('A', sheet({ id: `${id}-side-left`, name: 'Box side', min: [x0, bT, 0], size: [P, hs, D], explode: [-10, 2, 0] }), 'sides', u);
  emit('A', sheet({ id: `${id}-side-right`, name: 'Box side', min: [x0 + W - P, bT, 0], size: [P, hs, D], explode: [10, 2, 0] }), 'sides', u);
  stripX.forEach((sx, k) => {
    emit('D', sheet({ id: `${id}-strip-front-${k + 1}`, name: 'Strip between cabinets', min: [sx, bT + P, D - s], size: [P, g.ls, s], explode: [0, 0, 10] }), 'strips', u);
    emit('D', sheet({ id: `${id}-strip-back-${k + 1}`, name: 'Strip between cabinets', min: [sx, bT + P, 0], size: [P, g.ls, s], explode: [0, 0, -10] }), 'strips', u);
  });
  emit('C', sheet({ id: `${id}-top`, name: 'Box top', min: [x0, sT, 0], size: [W, P, D], explode: [0, 10, 0] }), 'top', u);
  // counter: MDF top, 1x2 trim front and ends (mitered at the front corners), laminate over both (FC-D38)
  emit('Q', { id: `${id}-mdf`, name: 'MDF top', mat: 'mdf', stock: 'mdf-3/4', min: [x0, sT + P, 0], size: [W, Tm, D], explode: [0, 15, 0] }, 'mdf', u);
  const trim = { mat: 'pine', stock: '1x2' };
  const y1 = tY - bw;
  if (g.split) { // two halves butted at the middle, square there, mitered at the corners (FC-D49)
    const xm = x0 - bt + g.half;
    emit('M', { id: `${id}-trim-front-1`, name: 'Front trim, half', ...trim, shape: 'profile', profile: { plane: 'xz', points: [[x0 - bt, D + bt], [xm, D + bt], [xm, D], [x0, D]] }, min: [x0 - bt, y1, D], size: [xm - x0 + bt, bw, bt], grain: 'x', explode: [-4, 13, 8] }, 'trim', u);
    emit('M', { id: `${id}-trim-front-2`, name: 'Front trim, half', ...trim, shape: 'profile', profile: { plane: 'xz', points: [[xm, D + bt], [x0 + W + bt, D + bt], [x0 + W, D], [xm, D]] }, min: [xm, y1, D], size: [x0 + W + bt - xm, bw, bt], grain: 'x', explode: [4, 13, 8] }, 'trim', u);
  } else emit('M', { id: `${id}-trim-front`, name: 'Front trim', ...trim, shape: 'profile', profile: { plane: 'xz', points: [[x0 - bt, D + bt], [x0 + W + bt, D + bt], [x0 + W, D], [x0, D]] }, min: [x0 - bt, y1, D], size: [W + 2 * bt, bw, bt], grain: 'x', explode: [0, 13, 8] }, 'trim', u);
  emit('T', { id: `${id}-trim-left`, name: 'End trim', ...trim, shape: 'profile', profile: { plane: 'xz', points: [[x0 - bt, 0], [x0, 0], [x0, D], [x0 - bt, D + bt]] }, min: [x0 - bt, y1, 0], size: [bt, bw, D + bt], grain: 'z', explode: [-8, 13, 0] }, 'trim', u);
  emit('T', { id: `${id}-trim-right`, name: 'End trim', ...trim, shape: 'profile', profile: { plane: 'xz', points: [[x0 + W, 0], [x0 + W + bt, 0], [x0 + W + bt, D + bt], [x0 + W, D]] }, min: [x0 + W, y1, 0], size: [bt, bw, D + bt], grain: 'z', explode: [8, 13, 0] }, 'trim', u);
  const lam = { name: 'Laminate top', mat: 'mdf', stock: 'laminate', color: 0x2b2d31, matOpts: { roughness: 0.35 } };
  if (g.split) {
    const xm = x0 - bt + g.half;
    emit('F', { id: `${id}-laminate-1`, ...lam, name: 'Laminate top, half', min: [x0 - bt, tY, 0], size: [xm - x0 + bt, Tl, D + bt], explode: [-4, 18, 0] }, 'laminate', u);
    emit('F', { id: `${id}-laminate-2`, ...lam, name: 'Laminate top, half', min: [xm, tY, 0], size: [x0 + W + bt - xm, Tl, D + bt], explode: [4, 18, 0] }, 'laminate', u);
  } else emit('F', { id: `${id}-laminate`, ...lam, min: [x0 - bt, tY, 0], size: [W + 2 * bt, Tl, D + bt], explode: [0, 18, 0] }, 'laminate', u);
}

function station(emit, g) {
  const { D, G, xa, xb, shY } = g;
  const lum = { mat: 'pine', stock: '2x4' };
  emit('K', { id: 'station-cleat-left', name: 'Saw shelf cleat', ...lum, min: [xa, shY - R, 0], size: [t2, R, D], grain: 'z', explode: [-4, 0, 0] }, 'cleats', 0);
  emit('K', { id: 'station-cleat-right', name: 'Saw shelf cleat', ...lum, min: [xb - t2, shY - R, 0], size: [t2, R, D], grain: 'z', explode: [4, 0, 0] }, 'cleats', 0);
  emit('E', { id: 'station-shelf', name: 'Saw shelf', mat: 'mdf', stock: 'mdf-3/4', min: [xa, shY, 0], size: [G, Tm, D], explode: [0, 8, 0] }, 'shelf-band', 0);
  emit('N', { id: 'station-band', name: 'Saw shelf band', mat: 'pine', stock: '1x2', min: [xa, shY + Tm - bw, D], size: [G, bw, bt], grain: 'x', explode: [0, 10, 8] }, 'shelf-band', 0);
  emit('G', { id: 'station-laminate', name: 'Saw shelf laminate', mat: 'mdf', stock: 'laminate', color: 0x2b2d31, matOpts: { roughness: 0.35 }, min: [xa, shY + Tm, 0], size: [G, Tl, D + bt], explode: [0, 12, 0] }, 'shelf-lam', 0);
}

// Cabinet Q-01 (ST-01 Req 8): a bought cabinet, drawn as body, three fronts and pulls, a lock, and the
// file drawer's box on every cabinet. Front flush with the box front (FC-D43); nothing here is built.
function cabinet(parts, g, u, k, x, step) {
  const id = `u${u}-cabinet-${k}`;
  const W = g.cw, H = g.ch, D = g.cd, y = g.bT + P, z = g.D - g.cd;
  const slides = u === 1 && k === 1;
  const b = { kind: 'gear', step, qa: { item: id }, explode: [0, 0, 0], dropFrom: [0, 0, g.cd + 8] }; // slides in from the front
  const steel = { color: 0x8a8e93, matOpts: { metalness: 0.35, roughness: 0.5 } };
  const face = { color: 0x969a9f, matOpts: { metalness: 0.3, roughness: 0.45 } };
  const chrome = { color: 0xc9ccd0, matOpts: { metalness: 0.8, roughness: 0.3 } };
  parts.push(part({ ...b, ...steel, id: `${id}-body`, name: 'File cabinet', min: [x, y, z], size: [W, H, D - 0.15] }));
  const fhs = [5.75, 5.75, H - 2 - 11.5 - 0.5];
  let top = y + H - 1.25;
  fhs.forEach((fh, d) => {
    const dy = top - fh; top = dy - 0.25;
    const piv = slides && d === 2 ? 'drawer' : null;
    parts.push(part({ ...b, ...face, id: `${id}-front-${d + 1}`, name: 'File cabinet', pivot: piv, min: [x + 0.4, dy, z + D - 0.15], size: [W - 0.8, fh, 0.15] }));
    const pw = Math.min(5, W * 0.34);
    parts.push(part({ ...b, ...chrome, id: `${id}-pull-${d + 1}`, name: 'File cabinet', pivot: piv, min: [x + W / 2 - pw / 2, dy + fh - 1.6, z + D], size: [pw, 0.55, 0.6] }));
    if (d === 2) {
      parts.push(part({ ...b, pivot: piv, id: `${id}-drawer`, name: 'File cabinet', color: 0x6e7176, matOpts: { metalness: 0.3, roughness: 0.5 }, min: [x + 0.9, dy + 0.6, z + 1.5], size: [W - 1.8, fh - 1.6, D - 1.65] }));
      if (slides) {
        const folders = Math.floor((D - 4) / 1.6);
        for (let fo = 0; fo < folders; fo++) parts.push(part({ ...b, pivot: piv, id: `${id}-folder-${fo}`, name: 'File cabinet', color: fo % 4 === 0 ? 0xf47a3c : 0xd8c9a3, min: [x + 1.3, dy + fh - 1.6, z + 2.5 + fo * 1.6], size: [W - 2.6, 1.2, 0.25] }));
      }
    }
  });
  parts.push(part({ ...b, ...chrome, id: `${id}-lock`, name: 'File cabinet', shape: 'cylinder', axis: 'z', min: [x + W - 2.1, y + H - 1.25, z + D - 0.15], size: [0.75, 0.75, 0.35] }));
}

// Miter saw M-01 (ST-01 Req 8): a 12" double-bevel sliding miter saw shaped after the DeWalt most people own
// (silver base, tall fences, twin slide rails, motor on the left, D-handle on top, dust bag at the back),
// its yellow parts in C1X orange (FC-D42, no maker's marks). Its table always lands at counter height.
function saw3d(parts, g, step) {
  const gb = { kind: 'gear', step, qa: { item: 'saw' }, explode: [0, 10, 0] };
  const orange = { color: 0xf47a3c, matOpts: { roughness: 0.45 } }; // C1X orange (FC-D42)
  const black = { color: 0x1e1f21, matOpts: { roughness: 0.6 } };
  const alu = { color: 0xc3c6ca, matOpts: { metalness: 0.55, roughness: 0.4 } };
  const cast = { color: 0x9a9ea3, matOpts: { metalness: 0.45, roughness: 0.45 } };
  const guardGrey = { color: 0x7f8388, matOpts: { metalness: 0.3, roughness: 0.5 } };
  const steel = { color: 0xd8dbde, matOpts: { metalness: 0.85, roughness: 0.25 } };
  const red = { color: 0xc8312b, matOpts: { roughness: 0.45 } };
  const cx = g.xa + g.G / 2, ss = g.ss, T = g.ss + g.sd; // T: the table top, level with the counter (within 1/32)
  const zF = g.depth, zc = zF - 9.5; // zc: the turntable's center, 9 1/2" back from the counter front
  const half = Math.min(12.5, g.G / 2 - bt - 0.25); // carry handles stop short of the end trims
  const hw = half - 2; // the base and its table wings
  const zf = zc - 5.5; // the fence face
  const add = (o) => parts.push(part({ ...gb, name: 'Miter saw', ...o }));
  const box = (id, look, x0, x1, y0, y1, z0, z1, o = {}) => add({ id: `saw-${id}`, ...look, min: [x0, y0, z0], size: [x1 - x0, y1 - y0, z1 - z0], ...o });
  const cyl = (id, look, axis, c, d, len, o = {}) => { // c: center [x,y,z]; d: diameter; len along the axis
    const size = [d, d, d]; size[AX3[axis]] = len;
    add({ id: `saw-${id}`, ...look, shape: 'cylinder', axis, min: [c[0] - size[0] / 2, c[1] - size[1] / 2, c[2] - size[2] / 2], size, ...o });
  };
  const arc = (a0, b0, r, d0, d1, n = 24) => Array.from({ length: n + 1 }, (_, i) => { const t = (d0 + (d1 - d0) * i / n) * Math.PI / 180; return [a0 + r * Math.cos(t), b0 + r * Math.sin(t)]; });
  const prof = (id, look, plane, pts, lo, hi, o = {}) => { // a flat shape in plane (a, b), given thickness lo..hi on the third axis
    const A = AX3[plane[0]], B = AX3[plane[1]], C = 3 - A - B;
    const mn = [0, 0, 0], sz = [0, 0, 0];
    const as = pts.map((q) => q[0]), bs = pts.map((q) => q[1]);
    mn[A] = Math.min(...as); sz[A] = Math.max(...as) - mn[A];
    mn[B] = Math.min(...bs); sz[B] = Math.max(...bs) - mn[B];
    mn[C] = lo; sz[C] = hi - lo;
    add({ id: `saw-${id}`, ...look, shape: 'profile', profile: { plane, points: pts, holes: o.holes ?? [] }, min: mn, size: sz });
  };

  // base: the silver casting on rubber feet, its fixed table wings and the round turntable
  box('base', alu, cx - hw, cx + hw, ss + 0.4, T - 0.9, zc - 9.5, zc + 6, { shape: 'rounded', radius: 0.5 });
  for (const [px, pz] of [[-1, -8.5], [1, -8.5], [-1, 4.5], [1, 4.5]]) box(`foot-${px}-${pz}`, black, cx + px * (hw - 1) - 0.7, cx + px * (hw - 1) + 0.7, ss, ss + 0.4, zc + pz - 0.7, zc + pz + 0.7);
  for (const sgn of [-1, 1]) box(`wing-${sgn}`, alu, sgn < 0 ? cx - hw : cx + 6.5, sgn < 0 ? cx - 6.5 : cx + hw, T - 0.9, T, zf - 0.6, zc + 3.5);
  cyl('turntable', cast, 'y', [cx, T - 0.45, zc], 13, 0.9);
  add({ id: 'saw-scale', ...steel, shape: 'profile', profile: { plane: 'xz', points: [...arc(cx, zc, 8, 35, 145), ...arc(cx, zc, 6.6, 145, 35)] }, min: [cx - 8, T - 0.95, zc + 6.6 * Math.sin(35 * Math.PI / 180)], size: [16, 0.1, 8 - 6.6 * Math.sin(35 * Math.PI / 180)] });
  // miter arm out the front, the orange kerf plate down the middle with its blade slot, the red lock and black handle
  box('miter-arm', cast, cx - 2.3, cx + 2.3, T - 0.9, T, zc + 6, zF - 1.2, { shape: 'rounded', radius: 0.3 });
  box('kerf-plate', orange, cx - 0.9, cx + 0.9, T, T + 0.04, zf, zF - 1.6);
  box('kerf-slot', black, cx - 0.12, cx + 0.12, T + 0.04, T + 0.06, zf, zF - 2);
  box('miter-lock', red, cx - 2.9, cx - 2.3, T - 0.8, T + 0.6, zF - 4.6, zF - 3.4);
  box('miter-handle', black, cx - 1.6, cx + 1.6, T - 1.9, T - 0.2, zF - 1.2, zF - 0.2, { shape: 'rounded', radius: 0.4 });
  // carry handles: silver tubes out each side to a black grip
  for (const sgn of [-1, 1]) {
    for (const dz of [-2.5, 3.5]) cyl(`tube-${sgn}-${dz}`, alu, 'x', [cx + sgn * (hw + (half - hw) / 2), ss + 1.6, zc + dz], 0.75, half - hw);
    box(`grip-${sgn}`, black, sgn < 0 ? cx - half : cx + half - 0.9, sgn < 0 ? cx - half + 0.9 : cx + half, ss + 1, ss + 2.5, zc - 4, zc + 5, { shape: 'rounded', radius: 0.35 });
  }
  // the saw's own tall fences, stepped down toward the blade
  for (const sgn of [-1, 1]) {
    const xo = cx + sgn * hw, xi = cx + sgn * 1.1, xm = cx + sgn * 5.5;
    prof(`fence-${sgn}`, alu, 'xy', [[xo, T], [xi, T], [xi, T + 1.2], [cx + sgn * 2.6, T + 3], [xm, T + 3], [xm + sgn * 1.2, T + 4.5], [xo, T + 4.5]], zf - 0.6, zf);
  }
  // back stop: a long fence that carries the saw's fence line 6" onto each counter (FC-D42)
  for (const sgn of [-1, 1]) {
    const x0 = sgn < 0 ? g.xa - 6 : cx + hw, x1 = sgn < 0 ? cx - hw : g.xb + 6;
    box(`stop-${sgn}`, alu, x0, x1, g.H, g.H + 3.25, zf - 0.6, zf);
  }
  // pivot: the post behind the fence, its orange bevel scale and red bevel locks
  box('pivot', cast, cx - 2.4, cx + 2.4, T - 0.9, T + 5, zc - 9.2, zf - 0.6, { shape: 'rounded', radius: 0.3 });
  prof('bevel-scale', orange, 'xy', [...arc(cx, T + 3, 2.4, 0, 180)], zf - 0.6, zf - 0.5);
  for (const sgn of [-1, 1]) box(`bevel-lock-${sgn}`, red, sgn < 0 ? cx - 3.1 : cx + 2.4, sgn < 0 ? cx - 2.4 : cx + 3.1, T + 1.2, T + 2.4, zc - 8.2, zc - 7);
  // slide: the rail housing on the post, two steel rails, and the head bracket at their front ends
  const hb = zc - 10.5; // the housing's back face
  box('housing', alu, cx - 2.6, cx + 2.6, T + 5, T + 8.4, hb, zf - 0.6, { shape: 'rounded', radius: 0.4 });
  for (const sgn of [-1, 1]) cyl(`rail-${sgn}`, steel, 'z', [cx + sgn * 1.3, T + 7.6, (Math.max(0.3, hb - 6) + zc - 2.8) / 2], 1.1, zc - 2.8 - Math.max(0.3, hb - 6));
  box('bracket', alu, cx - 2.4, cx + 2.4, T + 5.6, T + 9.2, zf - 0.6, zc - 2.8, { shape: 'rounded', radius: 0.4 });
  // head: the arm up to the arbor, the blade, the grey upper guard with its orange band, the dark lower guard
  const ay = T + 7.6, zb = zc + 0.6; // the arbor: the blade's bottom sits 1 5/8" over the table
  prof('arm', alu, 'zy', [[zc - 2.8, T + 6], [zc - 0.8, T + 6], [zb + 1.4, ay], [zb + 0.6, ay + 2], [zc - 2.8, T + 9.2]], cx + 1.4, cx + 2.6);
  cyl('blade', steel, 'x', [cx, ay, zb], 12, 0.1);
  cyl('teeth', { color: 0x3d4044 }, 'x', [cx, ay, zb], 12.3, 0.06);
  prof('guard', guardGrey, 'zy', [[zb, ay], ...arc(zb, ay, 6.8, 30, 215)], cx - 1.4, cx + 1.4);
  for (const sgn of [-1, 1]) prof(`guard-band-${sgn}`, orange, 'zy', [...arc(zb, ay, 6.85, 55, 200), ...arc(zb, ay, 5.6, 200, 55)], sgn < 0 ? cx - 1.5 : cx + 1.4, sgn < 0 ? cx - 1.4 : cx + 1.5);
  prof('lower-guard', { color: 0x2a2c2f, matOpts: { roughness: 0.3, transparent: true, opacity: 0.8 } }, 'zy', [[zb, ay], ...arc(zb, ay, 6.5, -70, 30)], cx - 1.1, cx + 1.1);
  for (let k = 0; k < 5; k++) { const t = (-60 + k * 18) * Math.PI / 180; box(`rib-${k}`, black, cx - 1.15, cx + 1.15, ay + 6.2 * Math.sin(t) - 0.12, ay + 6.2 * Math.sin(t) + 0.12, zb + 6.2 * Math.cos(t) - 0.5, zb + 6.2 * Math.cos(t) + 0.1); }
  cyl('hub', black, 'x', [cx + 1.6, ay, zb], 3.6, 0.5);
  // motor on the left: orange body, black vented end cap
  cyl('motor-mount', alu, 'x', [cx - 2.1, ay + 1.8, zb - 2.2], 4, 1.4);
  cyl('motor', orange, 'x', [cx - 5.2, ay + 1.8, zb - 2.2], 5.2, 4.8);
  cyl('motor-cap', black, 'x', [cx - 8, ay + 1.8, zb - 2.2], 4.6, 0.9);
  for (let k = 0; k < 3; k++) box(`vent-${k}`, black, cx - 7.2 + k * 1.3, cx - 6.6 + k * 1.3, ay + 4.35, ay + 4.45, zb - 3.6, zb - 0.8);
  // D-handle on top, with its black trigger
  const D = (pts) => pts.map(([dz, dy]) => [zb + dz, ay + dy]);
  prof('handle', orange, 'zy', D([[-3.4, 6.3], [1.2, 6.6], [3.4, 9.2], [5.8, 11.4], [5.2, 13], [-0.6, 13], [-3.8, 8.6]]), cx - 0.8, cx + 0.8, { holes: [D([[-2, 7.9], [0.7, 8.1], [2.6, 10], [3.7, 11.6], [-0.2, 11.7], [-2.4, 9.6]])] });
  box('trigger', black, cx - 0.35, cx + 0.35, ay + 11, ay + 11.7, zb + 0.6, zb + 2.2);
  // dust chute off the back of the guard into a black bag hanging at the back left
  cyl('chute', black, 'z', [cx - 0.6, ay + 1.6, zb - 7.9], 1.8, 2.4);
  box('chute-elbow', black, cx - 2.6, cx + 0.3, ay + 0.7, ay + 2.5, zb - 9.6, zb - 8.6);
  box('dust-bag', black, cx - 7.2, cx - 2.6, T + 3.6, ay + 3.8, zb - 13.5, zb - 8.6, { shape: 'rounded', radius: 1.2 });
}
const AX3 = { x: 0, y: 1, z: 2 };

// Shop vac V-01: a 16 gallon wet/dry vac in the shape of the common Ridgid one (no maker's marks):
// an orange tub on black caster feet, a charcoal lid, a black motor head with an orange switch and carry handle, a front hose port.
function vac(parts, g, step) {
  const gb = { kind: 'gear', step, qa: { item: 'vac' }, explode: [0, 0, 14], dropFrom: [0, 0, 26] }; // rolls in from the front
  const tub = { color: 0xf47a3c, matOpts: { roughness: 0.5 } }; // the orange tub, in C1X orange (FC-D42)
  const lid = { color: 0x4d5157, matOpts: { roughness: 0.55 } }; // charcoal gray lid
  const black = { color: 0x1c1d1f, matOpts: { roughness: 0.55 } };
  const hose = { color: 0x111213, matOpts: { roughness: 0.7 } };
  const cx = g.xa + g.G / 2, zc = Math.max(g.D / 2 + 1, 11);
  const add = (o) => parts.push(part({ ...gb, name: 'Shop vac', ...o }));
  const box = (id, look, x0, x1, y0, y1, z0, z1, more = {}) => add({ id: `vac-${id}`, ...look, ...more, min: [x0, y0, z0], size: [x1 - x0, y1 - y0, z1 - z0] });
  const cyl = (id, look, axis, c, d, len) => { const size = [d, d, d]; size[{ x: 0, y: 1, z: 2 }[axis]] = len; add({ id: `vac-${id}`, ...look, shape: 'cylinder', axis, min: [c[0] - size[0] / 2, c[1] - size[1] / 2, c[2] - size[2] / 2], size }); };
  // black caster base: a ring with four splayed feet, a swivel wheel under each
  cyl('base', black, 'y', [cx, 2.6, zc], 15.5, 1.4);
  for (const [dx, dz] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) {
    const fx = cx + dx * 6.4, fz = zc + dz * 6.4;
    box(`foot-${dx}-${dz}`, black, fx - 1.9, fx + 1.9, 1.9, 3.6, fz - 1.9, fz + 1.9, { shape: 'rounded', radius: 0.5 });
    cyl(`wheel-${dx}-${dz}`, black, 'x', [fx, 1, fz], 2, 1.1);
  }
  // the orange tub, a little wider at the top, with a rolled rim
  cyl('tub-low', tub, 'y', [cx, 7.8, zc], 16.4, 8.4);
  cyl('tub-high', tub, 'y', [cx, 14.4, zc], 17.2, 4.8);
  cyl('tub-rim', tub, 'y', [cx, 17.2, zc], 18.2, 0.8);
  cyl('drain', black, 'z', [cx, 5, zc + 8.4], 1.8, 1.2); // drain plug low on the front
  box('badge', black, cx - 4.2, cx + 4.2, 9.2, 11.4, zc + 8.1, zc + 8.4); // blank badge plate, no marks
  // hose port high on the front, and the hose looping down to the floor
  cyl('port', black, 'z', [cx + 3.6, 14.2, zc + 9.3], 3.2, 1.8);
  cyl('hose-out', hose, 'z', [cx + 3.6, 14.2, zc + 11.4], 2.6, 2.6);
  cyl('hose-down', hose, 'y', [cx + 3.6, 7.6, zc + 12.7], 2.6, 13.3);
  cyl('hose-floor', hose, 'x', [cx - 1.5, 1.3, zc + 12.7], 2.6, 12.8);
  // charcoal lid with side latches, overhanging the rim
  cyl('lid', lid, 'y', [cx, 18.6, zc], 19.6, 2);
  cyl('lid-top', lid, 'y', [cx, 19.9, zc], 16.4, 0.6);
  for (const sgn of [-1, 1]) box(`latch-${sgn}`, black, sgn < 0 ? cx - 10.4 : cx + 9.6, sgn < 0 ? cx - 9.6 : cx + 10.4, 15.6, 19.2, zc - 1.4, zc + 1.4);
  // black motor head, an orange switch on its front and the orange carry handle on top
  box('head', black, cx - 5.2, cx + 5.2, 20.2, 25, zc - 4.6, zc + 4.2, { shape: 'rounded', radius: 1.2 });
  box('head-nose', black, cx - 3.4, cx + 3.4, 20.2, 23.2, zc + 4.2, zc + 6.6, { shape: 'rounded', radius: 0.8 });
  box('switch', tub, cx - 1.1, cx + 1.1, 22.4, 24, zc + 4.6, zc + 5.4);
  box('handle-back', black, cx - 0.8, cx + 0.8, 25, 26.6, zc - 3.6, zc - 2.2);
  box('handle-front', black, cx - 0.8, cx + 0.8, 25, 26.6, zc + 1.8, zc + 3.2);
  box('handle', tub, cx - 1.1, cx + 1.1, 26.6, 27.8, zc - 4, zc + 3.6, { shape: 'rounded', radius: 0.4 });
}
