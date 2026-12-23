/*
 * Parts that ride on a pivot or a slide (EP-Model-Viewer CR-17). The response draws them closed; this says where a
 * pivot's or slide's node sits part of the way open. No renderer here, so unit tests can measure it.
 */
import * as THREE from 'three';
import type { Extent, Part } from '../api/models';
import type { Move } from './viewer-types';

export const MOVE_SECONDS = 0.9;
export const easeInOut = (k: number) => {
  const t = Math.min(Math.max(k, 0), 1);
  return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(2 - 2 * t, 3) / 2;
};

const SAMPLES = 12; // poses along the way that the framing takes in

/**
 * Puts a node `open` of the way (0 closed, 1 open). Closed is no transform at all, so the parts under it sit exactly
 * where the response put them; a pivot turns about its axis through its origin, a slide moves along its axis.
 */
export function poseMover(node: THREE.Object3D, move: Move, open: number): void {
  const axis = new THREE.Vector3();
  axis[move.axis] = 1;
  if ('openDistance' in move) {
    node.position.copy(axis).multiplyScalar(move.openDistance * open);
  } else {
    const origin = new THREE.Vector3(move.origin.x, move.origin.y, move.origin.z);
    node.quaternion.setFromAxisAngle(axis, THREE.MathUtils.degToRad(move.openAngle) * open);
    node.position.copy(origin).sub(origin.clone().applyQuaternion(node.quaternion));
  }
  node.updateMatrix();
}

/** The extent grown to hold the moving parts all the way from closed to open (a lid can rise above both ends). */
export function sweptExtent(extent: Extent, parts: Part[], moves: Move[]): Extent {
  const boxOf = ({ min, size }: Pick<Part, 'min' | 'size'>) =>
    new THREE.Box3(
      new THREE.Vector3(min.x, min.y, min.z),
      new THREE.Vector3(min.x + size.x, min.y + size.y, min.z + size.z),
    );
  const all = boxOf(extent);
  const node = new THREE.Object3D();
  for (const move of moves) {
    for (const part of parts.filter((p) => p.role !== 'context' && p.movesWith === move.id)) {
      for (let i = 1; i <= SAMPLES; i++) {
        node.quaternion.identity();
        poseMover(node, move, i / SAMPLES);
        all.union(boxOf(part).applyMatrix4(node.matrix));
      }
    }
  }
  return { ...extent, min: all.min, size: all.getSize(new THREE.Vector3()) };
}
