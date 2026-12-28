import * as THREE from 'three';
import type { ConfigureResponse, Part } from '../api/models';
import { stepCards } from '../pages/build/build-data';
import recorded from '../../testing/fixtures/bevels-and-hardware.json';
import { frameOf } from './framing';
import { ModelStage } from './model-stage';
import { buildPart, createLook } from './part-shapes';

const response = recorded as ConfigureResponse;
const part = (id: string) => response.parts.find((p) => p.id === id)!;
const surface = (group: THREE.Group) => group.children[0] as THREE.Mesh<THREE.BufferGeometry, THREE.MeshStandardMaterial>;

function vertices(geometry: THREE.BufferGeometry): THREE.Vector3[] {
  const position = geometry.getAttribute('position');
  return Array.from({ length: position.count }, (_, i) => new THREE.Vector3().fromBufferAttribute(position, i));
}

it('CR18_AC1 a 45 degree VMax bevel removes 3/4 inch from the back face and slopes the outline', () => {
  const cleat = part('cleat');
  const mesh = surface(buildPart(cleat, createLook()));
  const ends = vertices(mesh.geometry);
  const farEdge = (front: boolean) => Math.max(...ends
    .filter((v) => v.z === cleat.thickness / 2 * (front ? 1 : -1))
    .map((v) => v.y));
  expect(farEdge(true)).toBeCloseTo(cleat.width / 2, 2);
  expect(farEdge(true) - farEdge(false)).toBeCloseTo(0.75, 2);
  const outline = vertices((mesh.children[0] as THREE.LineSegments).geometry);
  expect(outline.some((a, i) => i % 2 === 0 && a.y !== outline[i + 1].y && a.z !== outline[i + 1].z)).toBe(true);
});

it('CR18_AC1 a shallow back bevel can cut across a slot while leaving the clipped corner', () => {
  const cleat = part('cleat');
  const mesh = surface(buildPart({ ...cleat, cuts: [
    { kind: 'bevel', edge: 'v-max', rise: 0.008727, run: 1, longFace: 'back', angleText: '0.5°' },
    { kind: 'clip', corner: 'u-min-v-min', du: 2, dv: 1, angleText: '' },
    { kind: 'slot', edge: 'v-max', length: 1, width: 1, center: cleat.length / 2 },
  ] }, createLook()));
  mesh.updateMatrixWorld(true);
  const points = vertices(mesh.geometry);
  const front = points.filter((p) => p.z === cleat.thickness / 2);
  expect(Math.max(...front.map((p) => p.y))).toBeCloseTo(cleat.width / 2 - 0.008727 * cleat.thickness, 5);
  const through = (x: number, y: number) => new THREE.Raycaster(
    new THREE.Vector3(x, y, 2), new THREE.Vector3(0, 0, -1),
  ).intersectObject(mesh, false);
  expect(through(0, cleat.width / 2 - 0.25)).toHaveLength(0); // open slot
  expect(through(-cleat.length / 2 + 0.25, -cleat.width / 2 + 0.25)).toHaveLength(0); // clipped corner
  expect(through(2, cleat.width / 2 - 0.25)).toHaveLength(1); // front face around the slot
});

it('CR18_AC2 the lag radius is 0.375 about Z through the blank centre and equal cylinders share geometry', () => {
  const look = createLook();
  const lag = part('lag');
  const group = buildPart(lag, look);
  const solid = surface(group);
  const dimensions = new THREE.Box3().setFromObject(group, true).getSize(new THREE.Vector3());
  expect(dimensions.x).toBeCloseTo(0.75);
  expect(dimensions.y).toBeCloseTo(0.75);
  expect(dimensions.z).toBeCloseTo(0.3);
  expect(group.position.toArray()).toEqual([lag.min.x + 0.375, lag.min.y + 0.375, lag.min.z + 0.15]);
  expect(solid.geometry).toBe(surface(buildPart(lag, look)).geometry);
  expect((solid.geometry as THREE.CylinderGeometry).parameters.radialSegments).toBe(24);
  expect((solid.children[0] as THREE.LineSegments).geometry.getAttribute('position').count).toBe(100);
});

it('CR18_AC3 hardware uses metal and a cut part cannot use it', () => {
  const look = createLook();
  expect(surface(buildPart(part('leaf-a'), look)).material).toBe(look.body['metal']);
  expect(surface(buildPart({ ...part('base'), appearance: 'metal' }, look)).material).toBe(look.body['lumber']);
  expect(surface(buildPart(part('grip'), look)).material).toBe(look.body['reference-body']);
});

it('CR18_AC4 context is faint, is drawn early without depth writes, and is excluded from picks and framing', () => {
  const look = createLook();
  const model = new THREE.Group();
  const stage = new ModelStage(model, look, true);
  const stud = part('stud-1');
  // The backdrop deliberately covers the build from the ray's viewpoint. Picking passes through it.
  const box: Part = { ...part('base'), id: 'box', appearance: 'container' };
  stage.setParts([stud, box], response.extent, 0);
  model.updateMatrixWorld(true);
  const context = surface(stage.holderOf(stud.id)!);
  const build = surface(stage.holderOf(box.id)!);
  expect(context.material.opacity).toBe(0.15);
  expect(context.material.depthWrite).toBe(false);
  expect(context.renderOrder).toBeLessThan(build.renderOrder);
  expect(context.castShadow || context.receiveShadow).toBe(false);
  const ray = (y: number) => new THREE.Raycaster(new THREE.Vector3(7, y, -20), new THREE.Vector3(0, 0, 1));
  expect(stage.pick(ray(10))).toBeNull();
  expect(stage.pick(ray(0.75))).toBe(box.id);
  expect(stage.framing).toEqual(frameOf(response.extent!));
});

it('CR18_AC7 the glazing is 30% opaque with full-strength edges and ribs 2.6 inches apart', () => {
  const panel = surface(buildPart(part('roof'), createLook()));
  expect(panel.castShadow).toBe(false);
  expect(panel.material.transparent).toBe(true);
  expect(panel.material.opacity).toBeCloseTo(0.3);
  expect(panel.material.depthWrite).toBe(false);
  const [edge, ribs] = panel.children as THREE.LineSegments<THREE.BufferGeometry, THREE.LineBasicMaterial>[];
  expect(edge.material.opacity).toBe(1);
  const [a, b, c] = vertices(ribs.geometry);
  expect(a.y).toBeCloseTo(part('roof').thickness / 2);
  expect(a.distanceTo(b)).toBeCloseTo(part('roof').length);
  expect(c.z - a.z).toBeCloseTo(2.6);
});

it('CR18_AC8 parts with a null or omitted step stay in place and are absent from step highlights', () => {
  const { step: _step, ...withoutStep } = part('stud-1');
  const fixed = [part('lag'), withoutStep as Part];
  const hinge = part('leaf-a');
  const parts = [...fixed, hinge, part('roof')];
  const steps = response.steps.map((s) => ({ ...s, worksOn: fixed.map((p) => p.id) }));
  const look = createLook();
  const stage = new ModelStage(new THREE.Group(), look, false);
  stage.setParts(parts, response.extent, 0);
  const holders = fixed.map((p) => stage.holderOf(p.id)!);
  const positions = holders.map((h) => h.position.clone());
  const paints = holders.map((h) => surface(h).material);
  expect(holders.every((h) => h.visible)).toBe(true);
  expect(stage.watch(steps, 0)).toBe(true);
  stage.tick(100);
  expect(stage.caption).toBe('');
  const waiting = stage.holderOf(hinge.id)!;
  expect(waiting.visible).toBe(true);
  expect(waiting.position.z).toBeGreaterThan(hinge.min.z + hinge.size.z / 2);
  stage.tick(500);
  expect(stage.caption).toContain('Step 1');
  holders.forEach((h, i) => {
    expect(h.visible).toBe(true);
    expect(h.position).toEqual(positions[i]);
    expect(surface(h).material).toBe(paints[i]);
  });
  const cards = stepCards({ ...response, parts, steps }).steps;
  expect(cards[0].uses.map((use) => use.name)).toEqual(['Leaf-a']);
  expect(cards[0].still.slice(0, 2)).toEqual(fixed);
  expect(cards[1].still.find((p) => p.id === 'roof')?.appearance).toBe('clear');
});
