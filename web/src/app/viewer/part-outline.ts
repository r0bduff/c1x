/*
 * A part's finished face outline (EP-Model-Viewer/ST-02, moved here by EP-Drawings/ST-01). No three.js
 * import, so the flat drawing and the 3D viewer share one outline without the drawing downloading three.js.
 */
import type { Part } from '../api/models';

/**
 * The face outline in the part's own frame: u along `faceAxes.u`, v along `faceAxes.v`, centred on
 * the part's centre. The blank's four corners, each clipped corner replaced by its clip line.
 */
export function partOutline(part: Part): [number, number][] {
  const size = { length: part.length, width: part.width, thickness: part.thickness };
  const a = size[part.orientation[part.faceAxes.u]];
  const b = size[part.orientation[part.faceAxes.v]];
  const clip = (corner: string) =>
    part.cuts.find((c) => c.kind === 'clip' && c.corner === corner) as
      { du: number; dv: number } | undefined;

  // Counter-clockwise from the minimum corner: each corner gives the point we arrive at, then leave from.
  const du = (corner: string) => clip(corner)?.du ?? 0;
  const dv = (corner: string) => clip(corner)?.dv ?? 0;
  const points: [number, number][] = [
    [0, dv('u-min-v-min')],
    [du('u-min-v-min'), 0],
    [a - du('u-max-v-min'), 0],
    [a, dv('u-max-v-min')],
    [a, b - dv('u-max-v-max')],
    [a - du('u-max-v-max'), b],
    [du('u-min-v-max'), b],
    [0, b - dv('u-min-v-max')],
  ];
  const outline = points.filter(([u, v], i) => {
    const [pu, pv] = points[(i + points.length - 1) % points.length];
    return Math.abs(u - pu) > 1e-9 || Math.abs(v - pv) > 1e-9; // a clip that spans the edge repeats a point
  });
  return outline.map(([u, v]) => [u - a / 2, v - b / 2]);
}
