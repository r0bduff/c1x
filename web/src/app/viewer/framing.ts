/*
 * Where the camera looks and where the floor dimension line goes, from the engine's overall extent
 * (EP-Model-Viewer ST-06, MV-D11). The extent is the union of every part's finished outline, so a
 * turned part's cut-off waste isn't counted. No outline maths here: this only reads the extent.
 */
import type { Extent } from '../api/models';

export const FOV = 30; // degrees, top to bottom

export interface Framing {
  /** Middle of the build. The scene moves X and Z to the spin axis and aims the camera at Y. */
  centre: { x: number; y: number; z: number };
  /** Half the build's diagonal: a sphere around the centre that holds the build at any spin angle. */
  radius: number;
  /** The orange floor line, in front of the build: it runs along X at this Z. */
  line: { x0: number; x1: number; z: number };
}

export function frameOf(extent: Extent): Framing {
  const { min, size } = extent;
  return {
    centre: { x: min.x + size.x / 2, y: min.y + size.y / 2, z: min.z + size.z / 2 },
    radius: Math.hypot(size.x, size.y, size.z) / 2,
    line: { x0: min.x, x1: min.x + size.x, z: min.z - 8 },
  };
}

/** The framing `k` of the way from `a` to `b` (0 = a, 1 = b): how the camera and floor line ease to a new build (ST-07). */
export function blend(a: Framing, b: Framing, k: number): Framing {
  const mix = (from: number, to: number) => from + (to - from) * k;
  return {
    centre: { x: mix(a.centre.x, b.centre.x), y: mix(a.centre.y, b.centre.y), z: mix(a.centre.z, b.centre.z) },
    radius: mix(a.radius, b.radius),
    line: { x0: mix(a.line.x0, b.line.x0), x1: mix(a.line.x1, b.line.x1), z: mix(a.line.z, b.line.z) },
  };
}

/** How far back the camera sits so the whole sphere stays in frame at any aspect ratio (narrow screens pull back). */
export function cameraDistance(radius: number, aspect: number): number {
  const vertical = (FOV * Math.PI) / 180 / 2;
  const horizontal = Math.atan(Math.tan(vertical) * aspect);
  return (radius * 1.15) / Math.sin(Math.min(vertical, horizontal));
}
