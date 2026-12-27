/*
 * The tote wall's moves on Home, as numbers from 0 to 1: it changes from the first size to the second, comes apart into its
 * boards laid flat on the page, and goes back together. No WebGL here.
 */
import * as THREE from 'three';
import { clamp, ease, lerp } from '../../ink/ink-style';
import { type Kind, kindOf, numbersIn, type Spot, toteWall } from '../../ink/tote-pieces';

export type Wall = ReturnType<typeof toteWall>;
export interface Pose { pos: THREE.Vector3; turn: THREE.Quaternion }

/** How far `p` is from `a` to `b`. */
export const span = (p: number, a: number, b: number): number => clamp((p - a) / (b - a));
/** The height of the flat layout's middle, and what the camera looks at. */
export const MIDDLE = 44;

const X = new THREE.Vector3(1, 0, 0);
const Y = new THREE.Vector3(0, 1, 0);
const Z = new THREE.Vector3(0, 0, 1);
const quarter = (axis: THREE.Vector3, sign = 1) => new THREE.Quaternion().setFromAxisAngle(axis, (sign * Math.PI) / 2);

/** Every part of the wall laid flat, lined up by kind, with where each kind's words go. `tall` is a phone's page. */
export function layFlat({ width: W, spots }: Wall, tall: boolean) {
  // Each kind keeps the order it has in the wall, so parts never have to cross each other on the way.
  const place = (id: string): number => {
    const [n, row] = numbersIn(id);
    switch (kindOf(id)) {
      case 'stringer': return ['stringer-top-front', 'stringer-top-back', 'stringer-bottom-front', 'stringer-bottom-back'].indexOf(id);
      case 'brace': return -n;
      case 'upright': return n * 2 + +id.endsWith('front');
      case 'rail': return +(row < 3) * 24 + (n - 1) * 4 + +id.endsWith('R') * 2 + (row % 2);
      case 'tote': return tall ? (4 - row) * 6 + n : (row % 2) * 12 + +(row < 3) * 6 + n; // the top two rows go left, the bottom two right
    }
  };
  const of = (kind: Kind) => [...spots.keys()].filter((id) => kindOf(id) === kind).sort((a, b) => place(a) - place(b));
  const poses = new Map<string, Pose>();
  const words = {} as Record<Kind, [number, number]>;
  const put = (id: string, x: number, y: number, turn = new THREE.Quaternion()) => poses.set(id, { pos: new THREE.Vector3(x, y, 0), turn });

  const uprights = of('upright');
  const long = spots.get(uprights[0])!.size.y;
  const brace = spots.get(of('brace')[0])!.size.x;
  const width = tall ? 152 : 268;
  const left = -width / 2;
  let y = 0;
  words.stringer = [left, y];
  of('stringer').forEach((id, i) => put(id, left + W / 2, y - 7 - i * 5.6, quarter(X)));
  if (tall) y -= 34;
  const braceLeft = tall ? left : left + W + 12;
  words.brace = [braceLeft, y];
  of('brace').forEach((id, i) => put(id, braceLeft + brace / 2, y - 7 - i * 5.6));
  y -= tall ? 23 : 38;
  words.upright = [left, y];
  uprights.forEach((id, i) => put(id, left + 2 + i * 5.2, y - 5 - long / 2, quarter(Y)));
  const railLeft = left + uprights.length * 5.2 + 7;
  words.rail = [railLeft, y];
  of('rail').forEach((id, i) => put(id, railLeft + 1 + (i % 24) * 2.95, y - 5 - 15 - Math.floor(i / 24) * 34, quarter(X, -1)));
  y -= long + 17;
  words.tote = [left, y];
  const totes = of('tote');
  const across = tall ? 6 : 12;
  totes.forEach((id, i) => put(id, left + 10.125 + ((i % across) * (width - 20.25)) / (across - 1), y - 12.5 - Math.floor(i / across) * 17.5));
  const bottom = y - 12.5 - (Math.ceil(totes.length / across) - 1) * 17.5 - 8;
  const shift = MIDDLE - bottom / 2;
  for (const { pos } of poses.values()) pos.y += shift;
  for (const at of Object.values(words)) at[1] += shift;
  /** Clear page to the right of the rails, where a wide page has its heading. */
  return { poses, words, clear: railLeft + 24 * 2.95, top: words.rail[1] };
}
export type Flat = ReturnType<typeof layFlat>;

const DEPTH: Record<string, number> = { tote: 34, rail: 33, 'stringer-bottom-front': 6, 'stringer-bottom-back': -6 };

/**
 * Takes a part from standing (`pose`) to its place on the flat page. Parts slide toward you first, each kind to its own
 * depth, so they pass in front of each other and never through: totes, then rails, then the frame.
 */
function unpack(id: string, u: number, flat: Pose, tall: boolean, pose: Pose): void {
  const kind = kindOf(id);
  const [n, row] = numbersIn(id);
  const part = (a: number, b: number) => ease(span(u, a, b));
  let z = DEPTH[id] ?? DEPTH[kind] ?? pose.pos.z;
  let [out, x, y, turn] = [1, 0, 0, 0];
  if (kind === 'tote') {
    const lag = (n - 1) * 0.018 + (4 - row) * 0.008;
    out = part(lag, 0.17 + lag);
    x = part(0.27, 0.48);
    y = tall || row < 3 ? part(0.27, 0.5) : part(0.4, 0.62);
    z += 32 * part(0.26, 0.38); // well clear before the rails come out behind them
  } else if (kind === 'rail') {
    out = part(0.38, 0.5);
    x = y = part(0.6, 0.78);
    turn = part(0.7 + n * 0.018, 0.8 + n * 0.018);
  } else if (kind === 'brace') {
    x = y = n === 2 ? part(0.42, 0.58) : part(0.53, 0.7);
    turn = n === 2 ? part(0.5, 0.64) : x; // the first is clear of its twin before it turns
  } else if (kind === 'stringer') {
    out = part(0.42, 0.5);
    x = y = turn = id.includes('top') ? part(0.46, 0.64) : part(0.5, 0.68);
  } else {
    x = y = part(0.62, 0.84);
    turn = part(0.72, 0.86);
  }
  const { pos } = pose;
  pos.set(lerp(pos.x, flat.pos.x, x), lerp(pos.y, flat.pos.y, y), lerp(lerp(pos.z, z, out), 0, part(0.88, 1)));
  pose.turn.slerp(flat.turn, turn);
}

/** The frame at `p` of the story: its size, and how far apart it is (0 standing, 1 flat on the page). */
export function wallAt(p: number, a: Wall, b: Wall) {
  const size = ease(span(p, 0.19, 0.275));
  return {
    size,
    width: lerp(a.width, b.width, size),
    height: lerp(a.height, b.height, size),
    leave: span(p, 0.165, 0.205), // the top row goes, the frame gets lower and wider, then the new bays fill up
    fill: span(p, 0.25, 0.32),
    apart: p < 0.63 ? span(p, 0.37, 0.58) : 1 - span(p, 0.68, 0.88), // going back together is the same moves in reverse
  };
}
export type Now = ReturnType<typeof wallAt>;

/** Where a part is, given its spot in the first size, the second or both; its scale is 0 when it isn't there. */
export function poseOf(id: string, a: Spot | undefined, b: Spot | undefined, walls: [Wall, Wall], now: Now, flat: Flat, tall: boolean) {
  const base = (b ?? a)!;
  const kind = kindOf(id);
  const [n, row] = numbersIn(id);
  const { width: W, height: H, size } = now;
  let grown = 1;
  let x = base.home.x + (b ? walls[1] : walls[0]).width / 2; // from the left end, at whatever size the frame is now
  let y = base.home.y;
  const upright = H - 3;
  if (kind === 'stringer') {
    x = W / 2;
    if (id.includes('top')) y = H - 0.75;
  } else if (kind === 'upright') {
    x = Math.min(x, W - 0.75); // new uprights ride out with the end of the frame
    y = 1.5 + upright / 2;
  } else if (kind === 'brace' && a && b) {
    x = lerp(a.home.x + walls[0].width / 2, x, size);
    y = lerp(a.home.y, y, size);
  }
  if (!b) grown = 1 - clamp(now.leave * 1.6 - (4 - n) * 0.2) ** 3;
  else if (!a && row) grown = 1 - (1 - clamp(now.fill * 2 - (n - 5) * 0.4 - (row - 1) * 0.2)) ** 3;
  else if (!a && kind === 'upright' && size === 0) grown = 0;
  if (grown <= 0.12) grown = 0;

  const scale = new THREE.Vector3(1, 1, 1);
  if (kind === 'stringer') scale.x = W / base.size.x;
  else if (kind === 'upright') scale.y = upright / base.size.y;
  else if (kind === 'brace' && a && b) scale.x = lerp(a.size.x, b.size.x, size) / (size > 0.5 ? b : a).size.x;
  else if (kind === 'rail') scale.z = grown || 1;
  else scale.setScalar(grown || 1);
  const pose = {
    pos: new THREE.Vector3(x - W / 2, y, base.home.z),
    turn: new THREE.Quaternion().setFromAxisAngle(Z, a && b ? lerp(a.lean, b.lean, size) : 0),
  };
  const place = flat.poses.get(id);
  if (now.apart > 0 && place) unpack(id, now.apart, place, tall, pose);
  return { ...pose, scale, shown: grown > 0 };
}
