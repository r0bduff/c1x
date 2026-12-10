// EP-Model-Viewer/CR-12: what the viewer draws for a container, measured without a screen.
import * as THREE from 'three';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import type { Axis, ConfigureResponse, Part } from '../api/models';
import { buildPart, createLook } from './part-shapes';

const EPS = 0.001;
const wall = (defaultWall as unknown as ConfigureResponse).parts;
const containers = wall.filter((p) => p.appearance === 'container');
const sample = containers[0];

const look = createLook();
afterAll(() => look.dispose());

const draw = (p: Part) => {
  const holder = buildPart(p, look);
  holder.updateMatrixWorld(true);
  return holder;
};
const meshesOf = (holder: THREE.Object3D) => {
  const found: THREE.Mesh[] = [];
  holder.traverse((o) => o instanceof THREE.Mesh && found.push(o));
  return found;
};
const named = (holder: THREE.Object3D, name: string) =>
  meshesOf(holder).filter((m) => m.name === name);
const hex = (m: THREE.Mesh) => (m.material as THREE.MeshBasicMaterial).color.getHex();

/** A container of the given size and hints, standing in the corner of the world. */
function container(x: number, y: number, z: number, hints: Partial<NonNullable<Part['containerHints']>> = {}) {
  return {
    ...sample,
    min: { x: 0, y: 0, z: 0 },
    size: { x, y, z },
    containerHints: { ...sample.containerHints!, ...hints },
  } as Part;
}

// The smallest and largest custom sizes (EP-Tote-Wall TW-D13), and the Greenmade size.
const sizes: [string, Part][] = [
  ['the default size', sample],
  ['the smallest custom size', container(14, 8, 18, { lipHeight: 6, rim: 0.5 })],
  ['the largest custom size', container(28, 24, 36, { lipHeight: 22, rim: 2 })],
];

describe('CR-12 totes that look like totes (containers)', () => {
  it('CR12_AC1 the default build draws a body, 2 panels per long side and per end, a lip and a ribbed lid', () => {
    expect(containers).toHaveLength(20);
    const holder = draw(sample);
    expect(named(holder, 'body')).toHaveLength(1);
    expect(named(holder, 'panel')).toHaveLength(8);
    expect(named(holder, 'lip')).toHaveLength(1);
    expect(named(holder, 'lid-skirt')).toHaveLength(1);
    expect(named(holder, 'lid-deck')).toHaveLength(1);
    expect(named(holder, 'lid-rib')).toHaveLength(9); // frame 4, centre 1, X 4
    expect(named(holder, 'lid-slot')).toHaveLength(4);
  });

  it('CR12_AC1 the body and panels are --blade, the lid is --orange', () => {
    const holder = draw(sample);
    for (const name of ['body', 'panel', 'lip', 'skid'])
      for (const m of named(holder, name)) expect(hex(m), name).toBe(0x232325);
    for (const name of ['lid-skirt', 'lid-deck', 'lid-rib'])
      for (const m of named(holder, name)) expect(hex(m), name).toBe(0xf47a3c);
  });

  it.each(sizes)('CR12_AC2 at %s every side panel lies on its wall (gap under 0.02 in)', (_, part) => {
    const holder = draw(part);
    const [bodyMesh] = named(holder, 'body');
    const bodyVerts = vertices(bodyMesh);
    const lip = Math.max(...bodyVerts.map((v) => v.y));
    const floor = Math.min(...bodyVerts.map((v) => v.y));
    // How far the body's wall is from the centre at a height, along an axis: it leans out linearly.
    const wallAt = (axis: Axis, y: number) => {
      const reach = (level: number) =>
        Math.max(...bodyVerts.filter((v) => Math.abs(v.y - level) < EPS).map((v) => Math.abs(v[axis])));
      const k = (y - floor) / (lip - floor);
      return reach(floor) + (reach(lip) - reach(floor)) * k;
    };

    const panels = named(holder, 'panel');
    expect(panels).toHaveLength(8);
    for (const panel of panels) {
      const verts = vertices(panel);
      const span = (a: Axis) => Math.max(...verts.map((v) => v[a])) - Math.min(...verts.map((v) => v[a]));
      const axis: Axis = span('x') < span('z') ? 'x' : 'z'; // the axis it stands off along
      for (const y of [Math.min(...verts.map((v) => v.y)), Math.max(...verts.map((v) => v.y))]) {
        const inner = Math.min(...verts.filter((v) => Math.abs(v.y - y) < EPS).map((v) => Math.abs(v[axis])));
        expect(Math.abs(inner - wallAt(axis, y))).toBeLessThan(0.02);
      }
    }
  });

  it.each(sizes)('CR12_AC3 at %s all the pieces fill the part\'s box and nothing passes it', (_, part) => {
    const box = new THREE.Box3().setFromObject(draw(part), true);
    for (const a of ['x', 'y', 'z'] as Axis[]) {
      expect(box.min[a]).toBeCloseTo(part.min[a], 3);
      expect(box.max[a] - box.min[a]).toBeCloseTo(part.size[a], 3);
    }
  });

  it('CR12_AC3 a rim thinner than a panel still keeps the panels inside the box', () => {
    const part = container(20.25, 14.5, 30, { rim: 0.05 });
    const box = new THREE.Box3().setFromObject(draw(part), true);
    expect(box.max.x - box.min.x).toBeCloseTo(20.25, 3);
    expect(box.max.z - box.min.z).toBeCloseTo(30, 3);
  });

  it('CR12_AC4 the twenty totes of the default build share one set of geometries', () => {
    const own = meshesOf(draw(sample)).length;
    const geometries = new Set<string>();
    for (const p of containers) meshesOf(draw(p)).forEach((m) => geometries.add(m.geometry.uuid));
    expect(geometries.size).toBe(own);
  });

  it('CR12_AC4 a different size gets its own geometries', () => {
    const other = draw(container(14, 8, 18, { lipHeight: 6, rim: 0.5 }));
    const ids = new Set(meshesOf(draw(sample)).map((m) => m.geometry.uuid));
    expect(meshesOf(other).every((m) => !ids.has(m.geometry.uuid))).toBe(true);
  });

  it('CR12_AC5 hints that leave no room for a body and lid draw a plain block of the part\'s size', () => {
    for (const odd of [
      container(20.25, 14.5, 30, { rim: 10 }), // no width left
      container(20.25, 14.5, 30, { lipHeight: 14.5 }), // no lid
      { ...sample, containerHints: null } as Part, // no hints at all
    ]) {
      const meshes = meshesOf(draw(odd));
      expect(meshes).toHaveLength(1);
      const box = new THREE.Box3().setFromObject(meshes[0], true);
      expect(box.max.x - box.min.x).toBeCloseTo(odd.size.x, 3);
      expect(box.max.y - box.min.y).toBeCloseTo(odd.size.y, 3);
    }
  });

  it.each(sizes)('CR12_Req1 at %s every piece is a closed solid with its faces turned outward', (_, part) => {
    for (const m of meshesOf(draw(part))) expect(signedVolume(m.geometry), m.name).toBeGreaterThan(0);
  });
});

/** A piece's corners relative to the container's centre (the pieces sit on it without moving). */
function vertices(mesh: THREE.Mesh): THREE.Vector3[] {
  const at = mesh.geometry.attributes['position'];
  return Array.from({ length: at.count }, (_, i) => new THREE.Vector3().fromBufferAttribute(at, i));
}

/** Positive when the triangles wind outward (the volume is counted as solid, not inside out). */
function signedVolume(g: THREE.BufferGeometry): number {
  const at = g.attributes['position'];
  const index = g.index;
  const count = index ? index.count : at.count;
  const point = (i: number) => new THREE.Vector3().fromBufferAttribute(at, index ? index.getX(i) : i);
  let volume = 0;
  for (let i = 0; i < count; i += 3) {
    volume += point(i).dot(point(i + 1).cross(point(i + 2))) / 6;
  }
  return volume;
}
