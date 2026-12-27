import { BufferGeometry, Float32BufferAttribute, ShapeUtils, Vector2 } from 'three';
import { difference, intersection } from 'polyclip-ts';
import type { Axis, Cut, Part } from '../api/models';
import { partOutline } from './part-outline';

type Slot = Extract<Cut, { kind: 'slot' }>;
type Hole = Extract<Cut, { kind: 'hole' }>;
type Point = [number, number, number];
type Ring = [number, number][];
type Height = (u: number, v: number) => number;

const EPSILON = 1e-8;

/** Clips a convex polygon, keeping the positive side of a line. */
function clip(points: Ring, distance: (u: number, v: number) => number): Ring {
  return points.flatMap((end, i) => {
    const start = points[(i + points.length - 1) % points.length];
    const a = distance(...start);
    const b = distance(...end);
    const inside = b >= -EPSILON;
    const result: Ring = [];
    if ((a >= -EPSILON) !== inside) {
      const t = a / (a - b);
      result.push([start[0] + t * (end[0] - start[0]), start[1] + t * (end[1] - start[1])]);
    }
    if (inside) result.push(end);
    return result;
  });
}

function slotOutline(slot: Slot, u: number, v: number): Ring {
  const alongU = slot.edge.startsWith('v');
  const min = slot.edge.endsWith('min');
  const centre = slot.center - (alongU ? u : v);
  const edge = (alongU ? v : u) * (min ? -1 : 1);
  const radius = slot.width / 2;
  const points: Ring = [[-radius, -1]];
  for (let i = 0; i <= 12; i++) {
    const angle = Math.PI * i / 12;
    points.push([-radius * Math.cos(angle), slot.length - radius + radius * Math.sin(angle)]);
  }
  points.push([radius, -1]);
  return points.map(([across, depth]) => {
    const inward = edge + (min ? depth : -depth);
    return alongU ? [centre + across, inward] : [inward, centre + across];
  });
}

function holeOutline(hole: Hole, u: number, v: number): Ring {
  return Array.from({ length: 24 }, (_, i) => {
    const angle = Math.PI * i / 12;
    return [hole.u - u + Math.cos(angle) * hole.diameter / 2, hole.v - v + Math.sin(angle) * hole.diameter / 2];
  });
}

/** Flat and sloped faces bound the height over the clipped, slotted and drilled footprint in (u, v). */
export function beveledBlank(part: Part, thicknessAxis: Axis): BufferGeometry {
  const u = part[part.orientation[part.faceAxes.u]] / 2;
  const v = part[part.orientation[part.faceAxes.v]] / 2;
  const half = part.thickness / 2;
  const rectangle: Ring = [[-u, -v], [u, -v], [u, v], [-u, v]];
  const lower: Height[] = [() => -half];
  const upper: Height[] = [() => half];
  const open: Ring[][] = [];
  for (const cut of part.cuts) {
    if (cut.kind === 'slot') open.push([slotOutline(cut, u, v)]);
    if (cut.kind === 'hole') open.push([holeOutline(cut, u, v)]);
    if (cut.kind !== 'bevel') continue;
    const acrossU = cut.edge.startsWith('u');
    const atMin = cut.edge.endsWith('min');
    const inset = (x: number, y: number) =>
      ((acrossU ? u : v) + (atMin ? 1 : -1) * (acrossU ? x : y)) * cut.run / cut.rise;
    if (cut.longFace === 'front') lower.push((x, y) => half - inset(x, y));
    else upper.push((x, y) => -half + inset(x, y));
  }
  const profile = difference([partOutline(part)], ...open);
  const vertices: number[] = [];
  const world = ([u, v, thickness]: Point) => {
    const point = { [part.faceAxes.u]: u, [part.faceAxes.v]: v, [thicknessAxis]: thickness };
    return [point['x'], point['y'], point['z']];
  };
  // The face axes are alphabetical. For thickness along Y they form a left-handed basis.
  const triangle = (a: Point, b: Point, c: Point) => {
    if (thicknessAxis === 'y') [b, c] = [c, b];
    vertices.push(...world(a), ...world(b), ...world(c));
  };

  // Each cap is visible where its height satisfies every other cap's bound.
  for (const [caps, top] of [[lower, false], [upper, true]] as const) {
    for (const cap of caps) {
      let area = rectangle;
      for (const floor of lower) {
        if (floor !== cap) area = clip(area, (x, y) => cap(x, y) - floor(x, y));
      }
      for (const ceiling of upper) {
        if (ceiling !== cap) area = clip(area, (x, y) => ceiling(x, y) - cap(x, y));
      }
      if (area.length < 3) continue;
      for (const polygon of intersection(profile, [area])) {
        const [outline, ...holes] = polygon.map((ring) => ring.map(([x, y]) => new Vector2(x, y)));
        const faces = ShapeUtils.triangulateShape(outline, holes);
        const points = [outline, ...holes].flat().map(({ x, y }): Point => [x, y, cap(x, y)]);
        for (const [a, b, c] of faces) {
          triangle(points[a], points[top ? b : c], points[top ? c : b]);
        }
      }
    }
  }

  // Vertical faces along the footprint (including the sides of the slots and holes).
  for (const polygon of profile) {
    for (const ring of polygon) {
      for (let i = 1; i < ring.length; i++) {
        const [x, y] = ring[i - 1];
        const [endX, endY] = ring[i];
        const xAt = (t: number) => x + (endX - x) * t;
        const yAt = (t: number) => y + (endY - y) * t;
        let side: Ring = [[0, -half], [1, -half], [1, half], [0, half]];
        for (const floor of lower) side = clip(side, (t, z) => z - floor(xAt(t), yAt(t)));
        for (const ceiling of upper) side = clip(side, (t, z) => ceiling(xAt(t), yAt(t)) - z);
        const points = side.map(([t, z]): Point => [xAt(t), yAt(t), z]);
        for (let n = 2; n < points.length; n++) triangle(points[0], points[n - 1], points[n]);
      }
    }
  }

  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute(vertices, 3));
  geometry.computeVertexNormals();
  return geometry;
}
