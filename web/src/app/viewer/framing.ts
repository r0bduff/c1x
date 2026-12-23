/*
 * Where the camera looks and where the dimension lines go, from the engine's overall extent
 * (EP-Model-Viewer ST-06, ST-09, MV-D11). The extent is the union of every part's finished outline, so a
 * turned part's cut-off waste isn't counted. No outline maths here: this only reads the extent.
 */
import type { Extent } from '../api/models';

export const FOV = 30; // degrees, top to bottom
export const VIEW_SECONDS = 0.6;
export const ease = (k: number) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);

interface Point {
  x: number;
  y: number;
  z: number;
}

export interface Framing {
  /** Middle of the build. The scene moves X and Z to the spin axis and aims the camera at Y. */
  centre: Point;
  /** The box the camera keeps in the picture: the extent, or wider with exploded or moving parts (CR-20). */
  hold: { min: Point; max: Point };
  /** The extent's low and high corners, which the dimension lines are drawn just outside of. */
  min: Point;
  max: Point;
}

export function frameOf(extent: Extent): Framing {
  const { min, size } = extent;
  const low = { x: min.x, y: min.y, z: min.z };
  const high = { x: min.x + size.x, y: min.y + size.y, z: min.z + size.z };
  return {
    centre: { x: min.x + size.x / 2, y: min.y + size.y / 2, z: min.z + size.z / 2 },
    hold: { min: low, max: high },
    min: low,
    max: high,
  };
}

/** The framing `k` of the way from `a` to `b` (0 = a, 1 = b): how the camera and lines ease to a new build (ST-07). */
export function blend(a: Framing, b: Framing, k: number): Framing {
  const mix = (from: number, to: number) => from + (to - from) * k;
  const mixPoint = (p: Point, q: Point): Point => ({ x: mix(p.x, q.x), y: mix(p.y, q.y), z: mix(p.z, q.z) });
  return {
    centre: mixPoint(a.centre, b.centre),
    hold: { min: mixPoint(a.hold.min, b.hold.min), max: mixPoint(a.hold.max, b.hold.max) },
    min: mixPoint(a.min, b.min),
    max: mixPoint(a.max, b.max),
  };
}

/** The hero's sway either side of its start angle, and how far drags and scrolling may turn it (radians). */
export const SWAY = 0.25;
export const TURN_LIMIT = 0.6;

export type Dimension = 'width' | 'height' | 'depth';

/** Inches between the build and its dimension lines, so a line never touches a part. */
export const DIMENSION_GAP = 8;

export interface DimensionLine {
  from: Point;
  to: Point;
  /** Two short marks at each end: from + a to from + b, then to + a to to + b. Seen from the side as well as the front. */
  ticks: [Point, Point, Point, Point];
}

/**
 * The three dimension lines (ST-09), just outside the finished build. The front is the side away from the wall
 * (the engine's Z points out of the wall, so the back bracing is at low Z): width runs along the floor at the
 * front, height up the front-right corner, depth along the floor at the right side.
 */
export function dimensionLines({ min, max }: Framing): Record<Dimension, DimensionLine> {
  const x = max.x + DIMENSION_GAP;
  const z = max.z + DIMENSION_GAP;
  const y = min.y + 0.2; // a hair above the floor grid
  const ticks = (from: Point, to: Point, a: Point, b: Point): DimensionLine['ticks'] => {
    const add = (p: Point, q: Point): Point => ({ x: p.x + q.x, y: p.y + q.y, z: p.z + q.z });
    return [add(from, a), add(from, b), add(to, a), add(to, b)];
  };
  const none = { x: 0, y: 0, z: 0 };
  const post = { x: 0, y: 6, z: 0 }; // floor lines: a short post up from each end
  // the height line: a mark across it at 45° in Front and Side; this diagonal (not x = z) stays across the screen in 3D
  const slash = { x: 3, y: 0, z: -3 };
  const unslash = { x: -3, y: 0, z: 3 };

  const width = { from: { x: min.x, y, z }, to: { x: max.x, y, z } };
  const height = { from: { x, y: min.y, z }, to: { x, y: max.y, z } };
  const depth = { from: { x, y, z: min.z }, to: { x, y, z: max.z } };
  return {
    width: { ...width, ticks: ticks(width.from, width.to, none, post) },
    height: { ...height, ticks: ticks(height.from, height.to, unslash, slash) },
    depth: { ...depth, ticks: ticks(depth.from, depth.to, none, post) },
  };
}

/** Clear space the fit keeps on each side, as a share of the frame (MV-D19). */
export const INSET = 0.06;
const YAW_STEP = (5 * Math.PI) / 180;

/** A dimension label's size as shares of the frame's width and height. */
export interface LabelSize {
  w: number;
  h: number;
}

/**
 * How far the camera sits from the point it looks at (0, the centre's height, 0): the closest distance at which the
 * corners of `framing.hold`, and the ends and label of each line in `lines`, stay inside the inset at every yaw from
 * `yaw[0]` to `yaw[1]` (CR-20). The build turns about its centre, then shifts sideways by `offsetX`, as the scene
 * places it. Found by bisection over the projection.
 */
export function fitDistance(
  framing: Framing,
  aspect: number,
  elevation: number,
  yaw: readonly [number, number],
  lines: Partial<Record<Dimension, LabelSize>> = {},
  offsetX = 0,
): number {
  const { centre, hold } = framing;
  const drawn = dimensionLines(framing);
  // Each point with the size of what is drawn around it.
  const points: { at: Point; w: number; h: number }[] = [];
  for (const x of [hold.min.x, hold.max.x])
    for (const y of [hold.min.y, hold.max.y])
      for (const z of [hold.min.z, hold.max.z]) points.push({ at: { x, y, z }, w: 0, h: 0 });
  for (const [name, label] of Object.entries(lines) as [Dimension, LabelSize][]) {
    const { from, to } = drawn[name];
    const middle = { x: (from.x + to.x) / 2, y: (from.y + to.y) / 2, z: (from.z + to.z) / 2 };
    points.push({ at: from, w: 0, h: 0 }, { at: to, w: 0, h: 0 }, { at: middle, ...label });
  }

  const tanV = Math.tan((FOV * Math.PI) / 360);
  const [sin, cos] = [Math.sin(elevation), Math.cos(elevation)];
  const steps = Math.ceil((yaw[1] - yaw[0]) / YAW_STEP);
  // Every point as the camera sees it: across, up, how much nearer than the target, and the room it has at depth 1.
  const seen: { x: number; y: number; near: number; limitX: number; limitY: number }[] = [];
  for (let i = 0; i <= steps; i++) {
    const turn = steps ? yaw[0] + ((yaw[1] - yaw[0]) * i) / steps : yaw[0];
    for (const { at, w, h } of points) {
      const dx = at.x - centre.x;
      const dz = at.z - centre.z;
      const x = dx * Math.cos(turn) + dz * Math.sin(turn) + offsetX;
      const z = dz * Math.cos(turn) - dx * Math.sin(turn);
      const y = at.y - centre.y;
      seen.push({
        x: Math.abs(x),
        y: Math.abs(y * cos - z * sin),
        near: y * sin + z * cos,
        // the frame spans -1 to 1; a label too big for it still leaves its middle some room
        limitX: Math.max(1 - 2 * INSET - w, 0.1) * tanV * aspect,
        limitY: Math.max(1 - 2 * INSET - h, 0.1) * tanV,
      });
    }
  }

  const fits = (d: number) => seen.every((p) => d > p.near && p.x <= p.limitX * (d - p.near) && p.y <= p.limitY * (d - p.near));
  let low = 0;
  let high = 100;
  while (!fits(high) && high < 1e6) high *= 2;
  for (let round = 0; round < 30; round++) {
    const middle = (low + high) / 2;
    if (fits(middle)) high = middle;
    else low = middle;
  }
  return high;
}
