// What a camera at `distance` sees of a build, worked out by three.js itself, to check the fit rule (CR-20) against.
import * as THREE from 'three';
import type { Vec3 } from '../app/api/models';
import { Dimension, FOV, Framing, INSET, LabelSize, dimensionLines } from '../app/viewer/framing';

export const startView = (d: Vec3) => ({
  yaw: -Math.atan2(d.x, d.z),
  elevation: Math.atan2(d.y, Math.hypot(d.x, d.z)),
});

/** CR-20 replaces this: a sphere round the whole build, with a 15% margin. */
export function sphereDistance({ min, max }: Framing, aspect: number): number {
  const vertical = (FOV * Math.PI) / 360;
  const radius = Math.hypot(max.x - min.x, max.y - min.y, max.z - min.z) / 2;
  return (radius * 1.15) / Math.sin(Math.min(vertical, Math.atan(Math.tan(vertical) * aspect)));
}

export function corners(min: Vec3, max: Vec3): Vec3[] {
  return [min.x, max.x].flatMap((x) => [min.y, max.y].flatMap((y) => [min.z, max.z].map((z) => ({ x, y, z }))));
}

/** The share of the frame's width the box's corners span on screen. */
export function widthShare({ centre, hold }: Framing, aspect: number, elevation: number, yaw: number, distance: number): number {
  const camera = new THREE.PerspectiveCamera(FOV, aspect, 1, 1e5);
  camera.position.set(0, centre.y + distance * Math.sin(elevation), distance * Math.cos(elevation));
  camera.rotation.x = -elevation;
  camera.updateMatrixWorld();
  const xs = corners(hold.min, hold.max).map(
    (p) => new THREE.Vector3(p.x - centre.x, p.y, p.z - centre.z).applyAxisAngle(new THREE.Vector3(0, 1, 0), yaw).project(camera).x,
  );
  return (Math.max(...xs) - Math.min(...xs)) / 2;
}

/**
 * How far the furthest corner, line end or label reaches, as a share of the room the inset leaves: 1 is touching it,
 * more is past it.
 */
export function reach(
  framing: Framing,
  aspect: number,
  elevation: number,
  yaw: number,
  distance: number,
  lines: Partial<Record<Dimension, LabelSize>> = {},
  points: Vec3[] = corners(framing.hold.min, framing.hold.max),
): number {
  const { centre } = framing;
  const camera = new THREE.PerspectiveCamera(FOV, aspect, 1, 1e5);
  camera.position.set(0, centre.y + distance * Math.sin(elevation), distance * Math.cos(elevation));
  camera.rotation.x = -elevation;
  camera.updateMatrixWorld();
  const seen = (p: Vec3) =>
    new THREE.Vector3(p.x - centre.x, p.y, p.z - centre.z).applyAxisAngle(new THREE.Vector3(0, 1, 0), yaw).project(camera);
  const share = (p: Vec3, w = 0, h = 0) => {
    const at = seen(p);
    return Math.max(Math.abs(at.x) / (1 - 2 * INSET - w), Math.abs(at.y) / (1 - 2 * INSET - h));
  };
  const drawn = dimensionLines(framing);
  return Math.max(
    ...points.map((p) => share(p)),
    ...Object.entries(lines).flatMap(([name, label]) => {
      const { from, to } = drawn[name as Dimension];
      const middle = { x: (from.x + to.x) / 2, y: (from.y + to.y) / 2, z: (from.z + to.z) / 2 };
      return [share(from), share(to), share(middle, label.w, label.h)];
    }),
  );
}
