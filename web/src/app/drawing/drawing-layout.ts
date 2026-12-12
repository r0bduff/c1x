/*
 * Turns a build's parts into a flat drawing (EP-Drawings/ST-01): one function, plain numbers in, screen
 * pixels out, so the same parts and width always give the same drawing. No plan knowledge (ADR 1) and no
 * three.js: the outline comes from viewer/part-outline.ts, which the 3D model uses too.
 */
import type { Axis, Extent, Part, PlanView } from '../api/models';
import { partOutline } from '../viewer/part-outline';

/** Room in pixels around the build, for the sizes and height marks EP-Drawings/ST-02 writes there. */
export const MARGIN = { left: 56, right: 56, top: 16, bottom: 40 };

/** 0.4 draws the front only (DR-D3); a plan that declares another direction gets no figure. */
export const canDraw = (view: PlanView): boolean => view.direction === 'front';

/** How a shape is painted: the 3D model's look for the part, or a reference outline (a part that is only there for scale). */
export type Paint = 'lumber' | 'lumber-treated' | 'sheet' | 'reference';

export interface Shape {
  id: string;
  paint: Paint;
  /** Corners in pixels, x right and y down from the drawing's top left. */
  points: [number, number][];
}

export interface Drawing {
  /** Exactly the width given. */
  width: number;
  height: number;
  /** Pixels per inch, the same across and up. */
  scale: number;
  /** Pixel position of the build's left and right edges, and of the floor (world y = 0). */
  left: number;
  right: number;
  floor: number;
  /** In paint order: farthest first, then the reference outlines last. */
  shapes: Shape[];
}

const AXES: Axis[] = ['x', 'y', 'z'];
/** The two axes a turn about the key axis moves, in the order a positive turn carries the first toward the second. */
const TURNS: Record<Axis, [Axis, Axis]> = { x: ['y', 'z'], y: ['z', 'x'], z: ['x', 'y'] };
const LOOKS = ['lumber', 'lumber-treated', 'sheet'];

/**
 * The part seen from the front, as world [x, y] corners. Face-on (thickness along z) it is the true outline,
 * turned and clipped as the 3D model draws it; otherwise the rectangle that covers the finished outline.
 */
function silhouette(part: Part): [number, number][] {
  const axis = AXES.find((a) => part.orientation[a] === 'thickness') ?? 'z';
  const centre = { x: part.min.x + part.size.x / 2, y: part.min.y + part.size.y / 2, z: part.min.z + part.size.z / 2 };
  // Same turn as the 3D model (part-shapes.ts): the angle is about the thickness axis, and about y it runs the other way.
  const angle = part.rotation ? Math.atan2(part.rotation.rise, part.rotation.run) * (axis === 'y' ? -1 : 1) : 0;
  const [a, b] = TURNS[axis];
  const [cos, sin] = [Math.cos(angle), Math.sin(angle)];

  const corners = partOutline(part).map(([pu, pv]) => {
    const p: Record<Axis, number> = { x: 0, y: 0, z: 0 };
    p[part.faceAxes.u] = pu;
    p[part.faceAxes.v] = pv;
    [p[a], p[b]] = [p[a] * cos - p[b] * sin, p[a] * sin + p[b] * cos];
    return p;
  });
  if (axis === 'z') return corners.map((p) => [centre.x + p.x, centre.y + p.y]);

  // The face has no extent along its own thickness axis, so that side of the rectangle is half the thickness each way.
  const span = (k: 'x' | 'y') =>
    axis === k ? [-part.thickness / 2, part.thickness / 2] : [Math.min(...corners.map((p) => p[k])), Math.max(...corners.map((p) => p[k]))];
  const [[x0, x1], [y0, y1]] = [span('x'), span('y')];
  return [[centre.x + x0, centre.y + y0], [centre.x + x1, centre.y + y0], [centre.x + x1, centre.y + y1], [centre.x + x0, centre.y + y1]];
}

/** Depths in millionths of an inch, so float noise (1e-15) never decides an order. */
const depth = (z: number) => Math.round(z * 1e6);
/** Farther from the viewer first (front view: smaller z), so nearer parts paint over them (DR-D8). The id keeps ties in one order. */
const byDepth = (p: Part, q: Part) =>
  depth(p.min.z + p.size.z) - depth(q.min.z + q.size.z) || depth(p.min.z) - depth(q.min.z) || (p.id < q.id ? -1 : p.id > q.id ? 1 : 0);

/**
 * The drawing of `parts` seen as `view` says, `width` pixels wide, or null when there is nothing to draw
 * (no parts, no extent, a width too small for the margins, a direction 0.4 doesn't draw).
 */
export function layoutDrawing(parts: Part[], view: PlanView, extent: Extent | null, width: number): Drawing | null {
  if (!canDraw(view) || !extent || parts.length === 0) return null;
  const scale = (width - MARGIN.left - MARGIN.right) / extent.size.x;
  if (!Number.isFinite(scale) || scale <= 0) return null;

  const top = extent.min.y + extent.size.y;
  const bottom = Math.min(0, extent.min.y);
  const toPixels = ([x, y]: [number, number]): [number, number] => [
    MARGIN.left + (x - extent.min.x) * scale,
    MARGIN.top + (top - y) * scale,
  ];
  const shape = (part: Part, paint: Paint): Shape => ({ id: part.id, paint, points: silhouette(part).map(toPixels) });

  const cut = parts.filter((p) => p.role === 'cut').sort(byDepth);
  const reference = view.showReference ? parts.filter((p) => p.role === 'reference').sort(byDepth) : [];
  return {
    width,
    height: MARGIN.top + (top - bottom) * scale + MARGIN.bottom,
    scale,
    left: MARGIN.left,
    right: width - MARGIN.right,
    floor: MARGIN.top + top * scale,
    shapes: [
      ...cut.map((p) => shape(p, LOOKS.includes(p.appearance) ? (p.appearance as Paint) : 'lumber')),
      ...reference.map((p) => shape(p, 'reference')),
    ],
  };
}
