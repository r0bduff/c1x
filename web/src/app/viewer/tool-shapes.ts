/*
 * Draws a tool part from its tool file (EP-Model-Viewer/CR-19): every piece in the tool's own space, the whole group
 * turned to the way the part faces. Until the file is in (or if it never arrives) the part is its footprint box.
 * No plan or tool knowledge: everything comes from the part and the file.
 */
import * as THREE from 'three';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import type { Part, ToolFile, ToolPiece } from '../api/models';
import type { Look } from './part-shapes';
import { type ToolDrawing, type ToolSkin, toolModel } from './tool-model';

/** The turn about Y that points the tool's front (+Z as stored) the way the part faces. */
const TURN: Record<string, number> = { '+z': 0, '-z': Math.PI, '+x': Math.PI / 2, '-x': -Math.PI / 2 };
const ROUND_SEGMENTS = 24;
/** For each profile plane: the axis its first and second numbers run along, then the one it is extruded along. */
const PLANES: Record<string, [number, number, number]> = { xy: [0, 1, 2], xz: [0, 2, 1], zy: [2, 1, 0] };

const unit = (axis: number) => new THREE.Vector3().setComponent(axis, 1);

/** A piece's geometry, in place in the tool's own space. */
function pieceGeometry(piece: ToolPiece): THREE.BufferGeometry {
  const { shape, min, size, profile } = piece;
  if (shape === 'profile' && profile) {
    const [a, b, c] = PLANES[profile.plane];
    const points = (list: number[][]) => list.map(([u, v]) => new THREE.Vector2(u, v));
    const outline = new THREE.Shape(points(profile.points));
    outline.holes = profile.holes.map((hole) => new THREE.Path(points(hole)));
    const geometry = new THREE.ExtrudeGeometry(outline, { depth: size[c], bevelEnabled: false });
    // A left-handed set of axes would turn the faces inside out: extrude backwards from the far side instead.
    const third = unit(c);
    const flip = unit(a).cross(unit(b)).dot(third) < 0;
    if (flip) third.negate();
    const start = unit(c).multiplyScalar(min[c] + (flip ? size[c] : 0));
    return geometry.applyMatrix4(new THREE.Matrix4().makeBasis(unit(a), unit(b), third).setPosition(start));
  }
  const [x, y, z] = size;
  let geometry: THREE.BufferGeometry;
  if (shape === 'cylinder') {
    const along = 'xyz'.indexOf(piece.axis ?? 'y');
    const radius = Math.min(...size.filter((_, i) => i !== along)) / 2;
    geometry = new THREE.CylinderGeometry(radius, radius, size[along], ROUND_SEGMENTS);
    if (along === 0) geometry.rotateZ(-Math.PI / 2);
    if (along === 2) geometry.rotateX(Math.PI / 2);
  } else if (shape === 'rounded') {
    geometry = new RoundedBoxGeometry(x, y, z, 3, piece.radius ?? 0);
  } else {
    geometry = new THREE.BoxGeometry(x, y, z);
  }
  return geometry.translate(min[0] + x / 2, min[1] + y / 2, min[2] + z / 2);
}

/** One material for each colour and finish, shared by every tool. */
function finish(look: Look, { color, metalness, roughness, opacity }: Pick<ToolPiece, 'color' | 'metalness' | 'roughness' | 'opacity'>): THREE.Material {
  const spec = { color, metalness: metalness ?? 0, roughness: roughness ?? 0.6, opacity: opacity ?? 1 };
  const key = Object.values(spec).join('|');
  let material = look.finishes.get(key);
  if (!material) {
    const through = spec.opacity < 1;
    material = new THREE.MeshStandardMaterial({ ...spec, transparent: through, depthWrite: !through });
    look.finishes.set(key, material);
  }
  return material;
}

/** A finished model lying the way its file says, such as a drill hung nose down, on its middle again (PE-D44). */
function turned(skins: ToolSkin[], [x, y, z]: number[]): ToolSkin[] {
  const turn = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(...[x, y, z].map(THREE.MathUtils.degToRad) as [number, number, number], 'YXZ'));
  const copies = skins.map(({ geometry, ...rest }) => ({ ...rest, geometry: geometry.clone().applyMatrix4(turn) }));
  const box = new THREE.Box3();
  for (const { geometry } of copies) box.union(new THREE.Box3().setFromBufferAttribute(geometry.attributes['position'] as THREE.BufferAttribute));
  const middle = box.getCenter(new THREE.Vector3()).negate();
  copies.forEach(({ geometry }, i) => {
    geometry.translate(...middle.toArray());
    const { lines, hull } = skins[i].geometry.userData as ToolDrawing;
    const own = (g: THREE.BufferGeometry) => g.clone().applyMatrix4(turn).translate(...middle.toArray());
    const outline = hull && own(hull);
    (outline?.attributes['push'] as THREE.BufferAttribute | undefined)?.applyMatrix3(new THREE.Matrix3().setFromMatrix4(turn));
    geometry.userData = { lines: own(lines), hull: outline } satisfies ToolDrawing;
  });
  return copies;
}

/** The tool's pieces, built once per tool and version and shared by every placement (look.shapes owns them). */
function model(file: ToolFile, part: Part, look: Look): THREE.Group {
  const key = `tool|${file.id}|${file.version}`;
  const finished = file.model ? toolModel(file.model) : undefined;
  let pieces = look.shapes.get(key);
  if (!pieces) {
    const { width, height, depth } = file.footprint;
    pieces = (finished && file.turn ? turned(finished, file.turn) : finished)?.map(({ color, geometry }) => ({ name: color, paint: 'body' as const, geometry })) ?? file.pieces.map((piece) => ({
      name: piece.id,
      paint: 'body' as const,
      geometry: pieceGeometry(piece).translate(-width / 2, -height / 2, -depth / 2),
    }));
    look.shapes.set(key, pieces);
  }
  const group = new THREE.Group();
  group.rotation.y = TURN[part.facing ?? '+z'] ?? 0;
  // A part the build guide marks as new is drawn all in the orange it marks with.
  const marked = part.appearance === 'reference-accent' ? look.body[part.appearance] : undefined;
  group.add(...pieces.map((p, i) => {
    const mesh = new THREE.Mesh(p.geometry, marked ?? finish(look, finished?.[i] ?? file.pieces[i]));
    mesh.name = p.name;
    return mesh;
  }));
  return group;
}

/** Puts the tool's model in its holder, or its footprint box while there is no file (`userData.waiting`). */
function fill(holder: THREE.Group, part: Part, look: Look): void {
  const file = look.tool(part.tool ?? '');
  holder.userData['waiting'] = !file;
  holder.add(file
    ? model(file, part, look)
    : new THREE.Mesh(
      new THREE.BoxGeometry(part.size.x, part.size.y, part.size.z),
      look.body[part.appearance] ?? look.body['reference-body'],
    ));
}

export function buildTool(holder: THREE.Group, part: Part, look: Look): THREE.Group {
  fill(holder, part, look);
  return holder;
}

/** Swaps a waiting part's box for its model, in place, once the file is in. True when it did. */
export function arrived(holder: THREE.Group, part: Part, look: Look): boolean {
  if (!holder.userData['waiting'] || !look.tool(part.tool ?? '')) return false;
  const box = holder.children[0] as THREE.Mesh; // waiting: the box is all it holds
  box.geometry.dispose();
  box.removeFromParent();
  fill(holder, part, look);
  return true;
}
