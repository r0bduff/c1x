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
  /** Half the build's diagonal: a sphere around the centre that holds the build at any spin angle. */
  radius: number;
  /** The extent's low and high corners, which the dimension lines are drawn just outside of. */
  min: Point;
  max: Point;
}

export function frameOf(extent: Extent): Framing {
  const { min, size } = extent;
  return {
    centre: { x: min.x + size.x / 2, y: min.y + size.y / 2, z: min.z + size.z / 2 },
    radius: Math.hypot(size.x, size.y, size.z) / 2,
    min: { x: min.x, y: min.y, z: min.z },
    max: { x: min.x + size.x, y: min.y + size.y, z: min.z + size.z },
  };
}

/** The framing `k` of the way from `a` to `b` (0 = a, 1 = b): how the camera and lines ease to a new build (ST-07). */
export function blend(a: Framing, b: Framing, k: number): Framing {
  const mix = (from: number, to: number) => from + (to - from) * k;
  const mixPoint = (p: Point, q: Point): Point => ({ x: mix(p.x, q.x), y: mix(p.y, q.y), z: mix(p.z, q.z) });
  return {
    centre: mixPoint(a.centre, b.centre),
    radius: mix(a.radius, b.radius),
    min: mixPoint(a.min, b.min),
    max: mixPoint(a.max, b.max),
  };
}

/** How far back the camera sits so the whole sphere stays in frame at any aspect ratio (narrow screens pull back). */
export function cameraDistance(radius: number, aspect: number): number {
  const vertical = (FOV * Math.PI) / 180 / 2;
  const horizontal = Math.atan(Math.tan(vertical) * aspect);
  return (radius * 1.15) / Math.sin(Math.min(vertical, horizontal));
}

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
