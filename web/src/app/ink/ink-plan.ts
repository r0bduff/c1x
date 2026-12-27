/* Any plan's finished build in the ink look, as a few merged draws: the builds that slide past at the end of Home. */
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import type { Part, ToolFile } from '../api/models';
import { buildPart, createLook } from '../viewer/part-shapes';
import { type Ink, type Tone, bare, clamp, layGrain, pushOut } from './ink-style';

const TONES: Record<string, Tone> = {
  lumber: 'wood', 'lumber-treated': 'wood', sheet: 'ply', metal: 'grey', 'bright-metal': 'light',
  'reference-body': 'dark', 'reference-accent': 'orange', mdf: 'mdf', laminate: 'dark', container: 'white',
};

export type InkPlan = ReturnType<typeof drawPlan>;

export function drawPlan(all: Part[], ink: Ink, tool: (id: string) => ToolFile | undefined) {
  const parts = all.filter((p) => p.role !== 'context'); // its own wall and floor: the drawing has one
  const look = createLook(tool);
  const toneOf = new Map<THREE.Material, Tone>([
    ...Object.entries(look.body).map(([k, m]) => [m, TONES[k] ?? 'wood'] as const),
    [look.lid, 'orange'], [look.slot, 'slot'], [look.glazing, 'clear'],
  ]);
  /** A tool's file carries its own colours; take the nearest of the drawing's few. */
  const nearest = (m: THREE.Material): Tone => {
    const { s, l } = (m as THREE.MeshStandardMaterial).color.getHSL({ h: 0, s: 0, l: 0 }, THREE.SRGBColorSpace);
    return s > 0.4 ? 'orange' : l > 0.7 ? 'light' : l > 0.45 ? 'grey' : 'dark';
  };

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
      const tone = toneOf.get(o.material) ?? nearest(o.material);
      const g = bare(o.geometry, ['position', 'normal', 'uv']);
      if (!g.attributes['normal']) g.computeVertexNormals();
      if (!g.attributes['uv']) g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(g.attributes['position'].count * 2), 2));
      g.computeBoundingBox();
      const size = g.boundingBox!.getSize(new THREE.Vector3());
      if (tone === 'wood' || tone === 'ply') layGrain(g, size, n % 7);
      lines[part.role === 'cut' ? 'main' : 'gear'].push(new THREE.EdgesGeometry(g, o.geometry.type.startsWith('Cyl') ? 50 : 30).applyMatrix4(o.matrixWorld));
      if (tone !== 'clear') {
        const hull = pushOut(bare(g, ['position']), size, g.boundingBox!.getCenter(new THREE.Vector3()));
        (hull.attributes['push'] as THREE.BufferAttribute).applyMatrix3(new THREE.Matrix3().setFromMatrix4(o.matrixWorld));
        hulls.push(hull.applyMatrix4(o.matrixWorld));
      }
      if (!faces.has(tone)) faces.set(tone, []);
      faces.get(tone)!.push(g.applyMatrix4(o.matrixWorld));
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
