/* The tote wall's parts as ink pieces that Home and About can move one by one. */
import * as THREE from 'three';
import type { Part, Vec3 } from '../api/models';
import { type Ink, clippedBoard } from './ink-style';
import { BACK } from './ink-stage';

export type Kind = 'stringer' | 'upright' | 'rail' | 'brace' | 'tote';

export interface Spot {
  part: Part;
  /** The blank before any turn. */
  size: Vec3;
  /** Its middle, with the build centred on 0 and its back on the wall. */
  home: THREE.Vector3;
  /** Its turn on the wall, in radians: only the braces lean. */
  lean: number;
}

/** Every part by id, and the frame's width and height. Throws when a part isn't one this drawing knows. */
export function toteWall(parts: Part[]) {
  const frame = parts.filter((p) => kindOf(p.id) === 'stringer');
  const width = Math.max(...frame.map((p) => p.size.x));
  const height = Math.max(...frame.map((p) => p.min.y + p.size.y));
  if (!(width > 0 && height > 0)) throw new Error('This is not a tote wall.');
  const spots = new Map<string, Spot>();
  for (const part of parts) {
    const { min, size, rotation } = part;
    spots.set(part.id, {
      part,
      size: rotation ? { x: part.length, y: part.width, z: part.thickness } : size,
      home: new THREE.Vector3(min.x + size.x / 2 - width / 2, min.y + size.y / 2, min.z + size.z / 2 + BACK),
      lean: rotation ? Math.atan2(rotation.rise, rotation.run) : 0,
    });
  }
  return { width, height, spots };
}

export function kindOf(id: string): Kind {
  const kind = id.split('-')[0];
  if (!['stringer', 'upright', 'rail', 'brace', 'tote'].includes(kind)) throw new Error(`The drawing has no place for ${id}.`);
  return kind as Kind;
}

/** The numbers in an id: `rail-b2-r3-L` is bay 2, row 3; `upright-4-back` is 4. */
export const numbersIn = (id: string): number[] => (id.match(/\d+/g) ?? []).map(Number);

export function drawPiece(ink: Ink, { part, size, lean }: Spot, seed: number): THREE.Group {
  return kindOf(part.id) === 'tote' ? ink.tote(part) : ink.board(size, seed, lean ? clippedBoard(part, size) : undefined);
}
