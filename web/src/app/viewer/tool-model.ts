/*
 * A tool's finished model (EP-Model-Viewer/CR-19, PE-D42): one .glb file, a skin painted at its corners and the ink lines
 * on it. Read once for the visit into a geometry for each colour, centred on the tool's own middle, shared by every drawing.
 */
import * as THREE from 'three';

/** Its ink lines, and the shape its heavy outline grows from: on the first colour's geometry, as `userData`. */
export interface ToolDrawing { lines: THREE.BufferGeometry; hull: THREE.BufferGeometry | null }
/** A type, not an interface, so a piece of one reads like a piece of a tool file. */
export type ToolSkin = { color: string; geometry: THREE.BufferGeometry; metalness?: number; roughness?: number; opacity?: number };

const models = new Map<string, ToolSkin[]>();

export const toolModel = (url: string): ToolSkin[] | undefined => models.get(url);

export async function loadToolModel(url: string): Promise<void> {
  if (models.has(url)) return;
  const { GLTFLoader } = await import('three/addons/loaders/GLTFLoader.js');
  const { scene } = await new GLTFLoader().loadAsync(url);
  models.set(url, readToolModel(scene));
}

/** The attribute as plain inches, one entry for each corner of each triangle or line. */
function spread(o: THREE.Mesh | THREE.LineSegments, name: string, place?: THREE.Matrix4): Float32Array {
  const { index, attributes } = o.geometry;
  const from = attributes[name];
  const count = index?.count ?? from.count;
  const out = new Float32Array(count * 3);
  const v = new THREE.Vector3();
  for (let i = 0; i < count; i++) {
    v.fromBufferAttribute(from as THREE.BufferAttribute, index ? index.getX(i) : i);
    if (place) v.applyMatrix4(place);
    v.toArray(out, i * 3);
  }
  return out;
}

const geometry = (attributes: Record<string, Float32Array>) => {
  const made = new THREE.BufferGeometry();
  for (const [name, list] of Object.entries(attributes)) made.setAttribute(name, new THREE.BufferAttribute(list, 3));
  return made;
};

export function readToolModel(scene: THREE.Object3D): ToolSkin[] {
  scene.updateMatrixWorld(true);
  let skin: THREE.Mesh | undefined;
  let ink: THREE.LineSegments | undefined;
  scene.traverse((o) => {
    if (o instanceof THREE.LineSegments) ink = o;
    else if (o instanceof THREE.Mesh) skin = o;
  });
  if (!skin || !ink) throw new Error('A tool model needs a skin and its lines.');

  const centred = new THREE.Matrix4().makeTranslation(new THREE.Box3().setFromObject(skin).getCenter(new THREE.Vector3()).negate());
  const place = (o: THREE.Object3D) => centred.clone().multiply(o.matrixWorld);
  const position = spread(skin, 'position', place(skin));
  const lines = geometry({ position: spread(ink, 'position', place(ink)) });
  const normal = spread(skin, 'normal');
  const paint = spread(skin, 'color');

  // The outline goes one shared way from each corner, or it would split open along hard edges.
  const away = new Map<string, THREE.Vector3>();
  const corner = (i: number) => [0, 1, 2].map((k) => position[i * 3 + k].toFixed(3)).join();
  const v = new THREE.Vector3();
  for (let i = 0; i < position.length / 3; i++) away.set(corner(i), (away.get(corner(i)) ?? new THREE.Vector3()).add(v.fromArray(normal, i * 3)));
  const push = new Float32Array(position.length);
  for (let i = 0; i < position.length / 3; i++) v.copy(away.get(corner(i))!).normalize().multiplyScalar(0.05).toArray(push, i * 3);

  const byColor = new Map<string, number[]>();
  const color = new THREE.Color();
  for (let i = 0; i < position.length; i += 9) {
    const name = color.setRGB(paint[i], paint[i + 1], paint[i + 2]).getStyle();
    if (!byColor.has(name)) byColor.set(name, []);
    byColor.get(name)!.push(i);
  }
  const pick = (list: Float32Array, at: number[]) => Float32Array.from(at.flatMap((i) => [...list.subarray(i, i + 9)]));
  const skins = [...byColor].map(([name, at]) => ({ color: name, geometry: geometry({ position: pick(position, at), normal: pick(normal, at) }) }));
  skins.forEach((s, i) => {
    const drawing: ToolDrawing = i ? { lines: geometry({ position: new Float32Array() }), hull: null } : { lines, hull: geometry({ position, push }) };
    s.geometry.userData = drawing;
  });
  return skins;
}
