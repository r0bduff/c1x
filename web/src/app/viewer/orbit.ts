import type { Vec3 } from '../api/models';

export const MIN_ZOOM = 0.25;
export const MAX_ZOOM = 2;
export const MAX_TILT = 89 * Math.PI / 180;
export const ORBIT_SPEED = 0.01;

export function tiltBy(elevation: number, dy: number): number {
  return Math.min(MAX_TILT, Math.max(0, elevation - dy * ORBIT_SPEED));
}

export function clampZoom(zoom: number): number {
  return Math.min(MAX_ZOOM, Math.max(MIN_ZOOM, zoom));
}

/** The plan or current step's camera, with the model at its fitted distance. */
export function startView(direction: Vec3 | null) {
  if (!direction || !(direction.x || direction.y || direction.z)) {
    return { yaw: -0.5, elevation: Math.atan(0.29), zoom: 1 };
  }
  return {
    yaw: -Math.atan2(direction.x, direction.z),
    elevation: Math.atan2(direction.y, Math.hypot(direction.x, direction.z)),
    zoom: 1,
  };
}
