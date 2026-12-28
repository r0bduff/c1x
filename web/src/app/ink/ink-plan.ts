/* Any plan's parts in the ink look: a whole build as a few merged draws (the end of Home), or part by part (its pages). */
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import type { Part, ToolFile } from '../api/models';
import { buildPart, createLook } from '../viewer/part-shapes';
import type { ToolDrawing } from '../viewer/tool-model';
import { type Ink, type Tone, bare, clamp, layGrain, pushOut } from './ink-style';

const TONES: Record<string, Tone> = {
  lumber: 'wood', 'lumber-treated': 'wood', sheet: 'ply', metal: 'grey', 'bright-metal': 'light',
  'reference-body': 'dark', 'reference-accent': 'orange', mdf: 'mdf', laminate: 'dark', container: 'white',
};

/** The viewer's own shapes, and which of the drawing's tones each of their materials becomes. */
function createShapes(tool: (id: string) => ToolFile | undefined) {
  const look = createLook(tool);
  const toneOf = new Map<THREE.Material, Tone>([
    ...Object.entries(look.body).map(([k, m]) => [m, TONES[k] ?? 'wood'] as const),
    [look.lid, 'orange'], [look.slot, 'slot'], [look.glazing, 'clear'],
  ]);
  /** A tool's file carries its own colours; take the nearest of the drawing's few. */
  const nearest = (m: THREE.Material, finished: boolean): Tone => {
    const { s, l } = (m as THREE.MeshStandardMaterial).color.getHSL({ h: 0, s: 0, l: 0 }, THREE.SRGBColorSpace);
    return s > 0.4 ? 'orange' : l > (finished ? 0.85 : 0.7) ? 'light' : l > 0.45 ? 'grey' : finished && l < 0.24 ? 'black' : 'dark';
  };
  /** One mesh as its faces, its thin edges and the shape its heavy line grows from (none for glass). */
  const inked = (o: THREE.Mesh, seed: number) => {
    const tone = toneOf.get(o.material as THREE.Material) ?? nearest(o.material as THREE.Material, 'lines' in o.geometry.userData);
    const face = bare(o.geometry, ['position', 'normal', 'uv']);
    if (!face.attributes['normal']) face.computeVertexNormals();
    if (!face.attributes['uv']) face.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(face.attributes['position'].count * 2), 2));
    face.computeBoundingBox();
    const size = face.boundingBox!.getSize(new THREE.Vector3());
    if (tone === 'wood' || tone === 'ply') layGrain(face, size, seed);
    // A finished model brings its own lines and outline.
    const { lines, hull } = o.geometry.userData as Partial<ToolDrawing>;
    if (lines) return { tone, face, edges: lines.clone(), hull: hull?.clone() ?? null };
    return {
      tone, face,
      edges: new THREE.EdgesGeometry(face, o.geometry.type.startsWith('Cyl') ? 50 : 30),
      hull: tone === 'clear' ? null : pushOut(bare(face, ['position']), size, face.boundingBox!.getCenter(new THREE.Vector3())),
    };
  };
  return { look, inked };
}

export type InkPieces = ReturnType<typeof createPieces>;

/** Draws one part at a time, square to the room and centred on the origin, so a page can move and turn it. */
export function createPieces(ink: Ink, tool: (id: string) => ToolFile | undefined) {
  const { look, inked } = createShapes(tool);
  ink.own(look);
  const cache = new Map<string, { tone: Tone; face: THREE.BufferGeometry; edges: THREE.BufferGeometry; hull: THREE.BufferGeometry | null; at: THREE.Matrix4 }[]>();
  /** Two parts with the same key are drawn from the same shapes. */
  const keyOf = (part: Part, seed: number) => JSON.stringify(
    [part.length, part.width, part.thickness, part.orientation, part.cuts, part.appearance, part.shape, part.tool && tool(part.tool)?.version, part.tool, part.facing, part.containerHints, seed]);
  function draw(part: Part, seed: number): { obj: THREE.Group; paint: (hot: boolean) => void } {
    if (part.appearance === 'container') return { obj: ink.tote(part), paint: () => undefined };
    if (part.shape === 'tool' && !tool(part.tool ?? '')) return { obj: new THREE.Group(), paint: () => undefined };
    const key = keyOf(part, seed);
    let set = cache.get(key);
    if (!set) {
      set = [];
      const holder = buildPart({ ...part, rotation: null, role: part.role === 'context' ? 'cut' : part.role }, look);
      holder.position.set(0, 0, 0);
      holder.updateMatrixWorld(true);
      holder.traverse((o) => {
        // What stands in a wall behind the build is pale.
        if (o instanceof THREE.Mesh) set!.push({ ...inked(o, seed), ...(part.appearance === 'wall' && { tone: 'light' as const }), at: o.matrixWorld.clone() });
      });
      for (const { face, edges, hull } of set) [face, edges, hull].forEach((g) => g && ink.own(g));
      cache.set(key, set);
    }
    const obj = new THREE.Group();
    const faces: { mesh: THREE.Mesh; tone: Tone }[] = [];
    for (const { tone, face, edges, hull, at } of set) {
      const mesh = new THREE.Mesh(face, ink.tones[tone]);
      mesh.castShadow = mesh.receiveShadow = tone !== 'clear';
      faces.push({ mesh, tone });
      const group = new THREE.Group().add(mesh, new THREE.LineSegments(edges, ink.thin));
      if (hull) group.add(new THREE.Mesh(hull, ink.heavy));
      group.applyMatrix4(at);
      obj.add(group);
    }
    // Only wood takes the orange of the part being talked about.
    const paint = (hot: boolean) => faces.forEach(({ mesh, tone }) => (mesh.material = ink.tones[hot && (tone === 'wood' || tone === 'ply' || tone === 'mdf') ? 'hot' : tone]));
    return { obj, paint };
  }
  return { draw, keyOf };
}

export type InkPlan = ReturnType<typeof drawPlan>;

export function drawPlan(all: Part[], ink: Ink, tool: (id: string) => ToolFile | undefined) {
  const parts = all.filter((p) => p.role !== 'context'); // its own wall and floor: the drawing has one
  const { look, inked } = createShapes(tool);

  const ends = (axis: 'x' | 'y' | 'z') => [Math.min(...parts.map((p) => p.min[axis])), Math.max(...parts.map((p) => p.min[axis] + p.size[axis]))];
  const [x, y, z] = [ends('x'), ends('y'), ends('z')];
  const faces = new Map<Tone, THREE.BufferGeometry[]>();
  const hulls: THREE.BufferGeometry[] = [];
  const lines = { main: [] as THREE.BufferGeometry[], gear: [] as THREE.BufferGeometry[], ribs: [] as THREE.BufferGeometry[] };
  parts.forEach((part, n) => {
    const holder = buildPart(part, look);
    holder.position.x -= (x[0] + x[1]) / 2;
    holder.updateMatrixWorld(true);
    holder.traverse((o) => {
      if (o instanceof THREE.LineSegments) {
        if (o.material === look.ribs) lines.ribs.push(bare(o.geometry, ['position']).applyMatrix4(o.matrixWorld));
        return;
      }
      if (!(o instanceof THREE.Mesh)) return;
      const { tone, face, edges, hull } = inked(o, n % 7);
      lines[part.role === 'cut' ? 'main' : 'gear'].push(edges.applyMatrix4(o.matrixWorld));
      if (hull) {
        (hull.attributes['push'] as THREE.BufferAttribute).applyMatrix3(new THREE.Matrix3().setFromMatrix4(o.matrixWorld));
        hulls.push(hull.applyMatrix4(o.matrixWorld));
      }
      if (!faces.has(tone)) faces.set(tone, []);
      faces.get(tone)!.push(face.applyMatrix4(o.matrixWorld));
    });
  });
  look.dispose();

  const group = new THREE.Group();
  const add = <T extends THREE.Object3D>(o: T): T => {
    o.frustumCulled = false;
    group.add(o);
    return o;
  };
  const merge = (list: THREE.BufferGeometry[]) => ink.own(mergeGeometries(list));
  for (const [tone, list] of faces) {
    const mesh = add(new THREE.Mesh(merge(list), ink.tones[tone]));
    mesh.castShadow = mesh.receiveShadow = tone !== 'clear';
    if (tone === 'clear') mesh.renderOrder = 2;
  }
  const heavy = ink.outline();
  if (hulls.length) add(new THREE.Mesh(merge(hulls), heavy));
  const strokes = (Object.keys(lines) as (keyof typeof lines)[]).filter((k) => lines[k].length).map((k) => {
    const material = ink.own(new THREE.LineBasicMaterial({ color: ink.ink, transparent: true }));
    add(new THREE.LineSegments(merge(lines[k]), material)).renderOrder = 3;
    return { k, material };
  });

  const cut = parts.filter((p) => p.role === 'cut');
  return {
    group,
    width: x[1] - x[0], low: y[0], high: y[1], depth: z[1],
    /** Its lowest board: a build that hangs casts its shadow on the wall, from here. */
    foot: Math.min(...(cut.length ? cut : parts).map((p) => p.min.y)),
    hangs: y[0] > 10,
    /** Lines thin out with distance, the ones on tools and hardware first. */
    lines(ppi: number) {
      heavy.uniforms['uW'].value = clamp(ppi * 0.12, 0.45, 1.1);
      const shade = { main: clamp((ppi - 0.6) / 1.6, 0.25, 1), gear: clamp((ppi - 1.4) / 4), ribs: 0.3 * clamp((ppi - 1) / 3) };
      for (const { k, material } of strokes) material.opacity = shade[k];
    },
  };
}
