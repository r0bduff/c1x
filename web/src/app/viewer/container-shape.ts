/*
 * The plastic-bin look for a `container` part (EP-Model-Viewer/CR-12, MV-D17): a tapered body with
 * raised side panels and skids, a lip flange, and a lid with a skirt, recessed deck, raised ribs and
 * tie-down slots. Drawn only from the part's size and container hints, and kept inside the part's
 * box. No WebGL here, so unit tests can measure it. Matches docs/requirements/EP-Model-Viewer/reference/.
 */
import * as THREE from 'three';
import type { Part } from '../api/models';

/** Which material a piece takes: charcoal body, orange lid, or the dark tie-down slots. */
export type Paint = 'body' | 'lid' | 'slot';
export interface Piece {
  name: string;
  paint: Paint;
  geometry: THREE.BufferGeometry;
}
/** Pieces built once per size and hints, shared by every identical container (CR-12.AC4). */
export type PieceCache = Map<string, Piece[]>;

const PROUD = 0.28; // how far a side panel stands off the wall
const PANELS = 2; // per side
const MIN_ROOM = 4; // the body's bottom must be at least this wide and deep to hold panels and skids

/** Wide enough for a body and a lid with real size; if not, the part is drawn as a plain block. */
export function containerFits(part: Part): boolean {
  const h = part.containerHints;
  if (!h) return false;
  const { x, y, z } = part.size;
  const inset = Math.max(h.rim, PROUD); // the body shrinks so a panel never passes the footprint
  return (
    h.lipHeight > 0 &&
    h.lipHeight < y &&
    x - 2 * inset - 2 * h.bottomInsetX > MIN_ROOM &&
    z - 2 * inset - 2 * h.bottomInsetZ > MIN_ROOM
  );
}

/** The meshes for one container, centred on the part's centre. Geometries come from `cache`. */
export function containerMeshes(
  part: Part,
  paints: Record<Paint, THREE.Material>,
  cache: PieceCache,
): THREE.Mesh[] {
  const h = part.containerHints!;
  const { x, y, z } = part.size;
  const key = [x, y, z, h.lipHeight, h.rim, h.bottomInsetX, h.bottomInsetZ].join('|');
  let pieces = cache.get(key);
  if (!pieces) cache.set(key, (pieces = containerPieces(part)));
  return pieces.map((p) => {
    const mesh = new THREE.Mesh(p.geometry, paints[p.paint]);
    mesh.name = p.name;
    return mesh;
  });
}

function roundedRect(w: number, d: number, radius: number): THREE.Shape {
  const r = Math.min(radius, w / 4, d / 4);
  const [x, y] = [-w / 2, -d / 2];
  const s = new THREE.Shape();
  s.moveTo(x + r, y);
  s.lineTo(x + w - r, y);
  s.quadraticCurveTo(x + w, y, x + w, y + r);
  s.lineTo(x + w, y + d - r);
  s.quadraticCurveTo(x + w, y + d, x + w - r, y + d);
  s.lineTo(x + r, y + d);
  s.quadraticCurveTo(x, y + d, x, y + d - r);
  s.lineTo(x, y + r);
  s.quadraticCurveTo(x, y, x + r, y);
  return s;
}

/** A shape pushed up from `y0` by `height`, standing flat. */
function slab(shape: THREE.Shape, height: number, y0: number): THREE.BufferGeometry {
  const g = new THREE.ExtrudeGeometry(shape, { depth: height, bevelEnabled: false, curveSegments: 6 });
  g.rotateX(-Math.PI / 2);
  g.translate(0, y0, 0);
  return g;
}

function block(w: number, h: number, d: number, at: [number, number, number], turn = 0) {
  const g = new THREE.BoxGeometry(w, h, d);
  g.rotateY(turn);
  g.translate(...at);
  return g;
}

/**
 * A flat shape (u across the wall, v up it) laid on a leaning wall and stood `PROUD` off it.
 * `wall(v)` is the wall's distance from the centre at height v; its back face lies on the wall.
 */
function onWall(
  shape: THREE.Shape,
  axis: 'x' | 'z',
  side: number,
  wall: (v: number) => number,
): THREE.BufferGeometry {
  const g = new THREE.ExtrudeGeometry(shape, { depth: PROUD, bevelEnabled: false });
  const p = g.attributes['position'];
  for (let i = 0; i < p.count; i++) {
    const [u, v] = [p.getX(i), p.getY(i)];
    const out = wall(v) + p.getZ(i);
    if (axis === 'x') p.setXYZ(i, side * out, v, -side * u);
    else p.setXYZ(i, side * u, v, side * out);
  }
  g.computeVertexNormals();
  return g;
}

function containerPieces(part: Part): Piece[] {
  const hints = part.containerHints!;
  const { x, y: height, z } = part.size;
  const lip = hints.lipHeight;
  const [ix, iz] = [hints.bottomInsetX, hints.bottomInsetZ];
  const inset = Math.max(hints.rim, PROUD);
  const [bw, bd] = [x - 2 * inset, z - 2 * inset]; // the body at the lip
  const pieces: Piece[] = [];
  const add = (name: string, paint: Paint, geometry: THREE.BufferGeometry) =>
    pieces.push({ name, paint, geometry });

  // Body: narrows toward the floor.
  const body = slab(roundedRect(bw, bd, 2.2), lip, 0);
  const at = body.attributes['position'];
  for (let i = 0; i < at.count; i++) {
    const k = 1 - at.getY(i) / lip;
    at.setX(i, at.getX(i) * (1 - (2 * ix * k) / bw));
    at.setZ(i, at.getZ(i) * (1 - (2 * iz * k) / bd));
  }
  body.computeVertexNormals();
  add('body', 'body', body);

  // Two low skids across the base.
  const skidZ = Math.max(bd / 2 - iz - 3, 0);
  for (const s of [-1, 1]) add('skid', 'body', block(bw - 2 * ix - 3, 0.35, 2, [0, 0.175, s * skidZ]));

  // Raised side panels, wider at the top, lying on the leaning walls.
  const lipThick = Math.min(0.6, lip / 4);
  const underLip = lip - lipThick;
  const panelTop = underLip - 0.3;
  const panelBottom = Math.min(3, lip * 0.25);
  if (panelTop - panelBottom > 0.1) {
    const walls = {
      x: { length: bd, wall: (v: number) => bw / 2 - ix * (1 - v / lip) },
      z: { length: bw, wall: (v: number) => bd / 2 - iz * (1 - v / lip) },
    };
    for (const axis of ['x', 'z'] as const) {
      const { length, wall } = walls[axis];
      const segment = (length - 3) / PANELS;
      const top = segment - Math.min(2.4, segment * 0.4); // less the gap between panels
      const bottom = top - Math.min(2, top * 0.5);
      for (const side of [-1, 1]) {
        for (let i = 0; i < PANELS; i++) {
          const c = -length / 2 + 1.5 + segment * (i + 0.5);
          const shape = new THREE.Shape();
          shape.moveTo(c - top / 2, panelTop);
          shape.lineTo(c + top / 2, panelTop);
          shape.lineTo(c + bottom / 2, panelBottom);
          shape.lineTo(c - bottom / 2, panelBottom);
          shape.closePath();
          add('panel', 'body', onWall(shape, axis, side, wall));
        }
      }
    }
  }

  // Lip flange: the full footprint.
  add('lip', 'body', slab(roundedRect(x, z, 2.6), lipThick, underLip));

  // Lid: skirt, recessed deck, then raised ribs and tie-down slots.
  const lidHeight = height - lip;
  const skirt = lidHeight * 0.45;
  const ribHeight = Math.min(0.32, lidHeight * 0.2);
  const deckY = lip + skirt;
  const deckHeight = lidHeight - skirt - ribHeight;
  add('lid-skirt', 'lid', slab(roundedRect(x, z, 2.6), skirt, lip));
  const [dw, dd] = [x - 2.2, z - 2.2];
  add('lid-deck', 'lid', slab(roundedRect(dw, dd, 2.2), deckHeight, deckY));
  const ribY = deckY + deckHeight + ribHeight / 2;
  const rib = (w: number, d: number, px: number, pz: number, turn = 0) =>
    add('lid-rib', 'lid', block(w, ribHeight, d, [px, ribY, pz], turn));
  for (const s of [-1, 1]) {
    rib(dw - 1, 0.8, 0, s * (dd / 2 - 0.9)); // perimeter frame
    rib(0.8, dd - 1, s * (dw / 2 - 0.9), 0);
  }
  rib(dw - 1.6, 0.7, 0, 0); // centre rib
  const [cw, cd] = [dw - 1.6, dd / 2 - 1.2];
  const [xLength, xTurn] = [Math.hypot(cw, cd), Math.atan2(cd, cw)];
  for (const half of [-1, 1]) for (const s of [-1, 1]) rib(xLength, 0.6, 0, half * (dd / 4), s * xTurn);
  const slotZ = Math.max(z / 2 - 5, z / 4);
  for (const s of [-1, 1])
    for (const q of [-1, 1])
      add('lid-slot', 'slot', block(1.6, 0.05, 0.45, [s * (x / 2 - 0.7), deckY + 0.03, q * slotZ], Math.PI / 2));

  pieces.forEach((p) => p.geometry.translate(0, -height / 2, 0)); // centred on the part's centre
  return pieces;
}
