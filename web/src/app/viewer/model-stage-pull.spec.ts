// EP-Model-Viewer/ST-10: a container slides out and back, and a ray tells containers from everything else.
// Stepped frame by frame with no screen, like model-stage.spec.ts.
import * as THREE from 'three';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import type { ConfigureResponse, Part } from '../api/models';
import { ModelStage } from './model-stage';
import { createLook } from './part-shapes';

const wall = defaultJson as unknown as ConfigureResponse;
const FRAME = 1000 / 60;
const containers = wall.parts.filter((p) => p.appearance === 'container');

function setup(reduced = false) {
  const model = new THREE.Group();
  const look = createLook();
  const stage = new ModelStage(model, look, reduced);
  stage.setParts(wall.parts, wall.extent, 0);
  return { model, look, stage, now: run(stage, 0, 3) };
}

function run(stage: ModelStage, from: number, seconds: number): number {
  let ms = from;
  while (ms < from + seconds * 1000) stage.tick((ms += FRAME));
  return ms;
}

/** How far the part's drawing sits from its place along Z. */
const out = (stage: ModelStage, p: Part) => stage.holderOf(p.id)!.position.z - (p.min.z + p.size.z / 2);

/** A ray from far in front of the part, through its middle, straight at the back wall. */
function frontOn(p: Part): THREE.Raycaster {
  const middle = new THREE.Vector3(p.min.x + p.size.x / 2, p.min.y + p.size.y / 2, 0);
  return new THREE.Raycaster(middle.setZ(1000), new THREE.Vector3(0, 0, -1));
}

describe('ModelStage pulls a container out (ST-10)', () => {
  it('ST10_AC1 the default build has twenty containers, 30 in deep', () => {
    expect(containers.length).toBe(20);
    expect(containers.every((p) => p.size.z === 30)).toBe(true);
  });

  it('ST10_AC1 a pulled container ends 20 in further out in +Z (two-thirds of 30) and the rest stay put', () => {
    const { stage, now } = setup();
    const [first, second] = containers;

    stage.pull(first.id, now);
    const done = run(stage, now, 0.5);

    expect(Math.abs(out(stage, first) - 20)).toBeLessThan(0.01);
    expect(Math.abs(out(stage, second))).toBeLessThan(0.01);
    expect(done).toBeGreaterThan(now);
  });

  it('ST10_AC1 the slide is smooth: part way after 0.2 s, not there at once', () => {
    const { stage, now } = setup();

    stage.pull(containers[0].id, now);
    run(stage, now, 0.2);

    const moved = out(stage, containers[0]);
    expect(moved).toBeGreaterThan(1);
    expect(moved).toBeLessThan(19);
  });

  it('ST10_AC2 pulling null sends it back, and pulling another swaps them', () => {
    const { stage, now } = setup();
    const [first, second] = containers;
    stage.pull(first.id, now);
    let t = run(stage, now, 0.5);

    stage.pull(second.id, t);
    t = run(stage, t, 0.5);
    expect(Math.abs(out(stage, first))).toBeLessThan(0.01);
    expect(Math.abs(out(stage, second) - 20)).toBeLessThan(0.01);

    stage.pull(null, t);
    run(stage, t, 0.5);
    expect(Math.abs(out(stage, second))).toBeLessThan(0.01);
  });

  it('ST10_AC2 a new build while one is out eases it back instead of snapping', () => {
    const { stage, now } = setup();
    stage.pull(containers[0].id, now);
    const t = run(stage, now, 0.5);

    stage.setParts(wall.parts, wall.extent, t);
    stage.tick(t + FRAME);
    expect(out(stage, containers[0])).toBeGreaterThan(10); // still near where it was, on its way in
    run(stage, t, 1.5);
    expect(Math.abs(out(stage, containers[0]))).toBeLessThan(0.01);
  });

  it('ST10_AC5 with reduced motion nothing moves', () => {
    const { stage, now } = setup(true);

    stage.pull(containers[0].id, now);
    run(stage, now, 0.5);

    expect(out(stage, containers[0])).toBe(0);
  });
});

describe('ModelStage tells containers from other parts (ST-10)', () => {
  it('ST10_AC1 a ray at a container from the front picks that container', () => {
    const { model, stage } = setup();
    model.updateMatrixWorld(true);

    expect(stage.pick(frontOn(containers[0]))).toBe(containers[0].id);
    expect(stage.pick(frontOn(containers[13]))).toBe(containers[13].id);
  });

  it('ST10_AC3 a ray at the top of the highest part, which is not a container, picks nothing', () => {
    const { model, stage } = setup();
    model.updateMatrixWorld(true);
    const top = [...wall.parts].sort((a, b) => b.min.y + b.size.y - (a.min.y + a.size.y))[0];
    expect(top.appearance).not.toBe('container');

    const down = new THREE.Raycaster(
      new THREE.Vector3(top.min.x + top.size.x / 2, 1000, top.min.z + top.size.z / 2),
      new THREE.Vector3(0, -1, 0),
    );

    expect(stage.pick(down)).toBeNull();
  });

  it('ST10_AC3 a ray that hits nothing picks nothing', () => {
    const { model, stage } = setup();
    model.updateMatrixWorld(true);

    expect(stage.pick(new THREE.Raycaster(new THREE.Vector3(5000, 5000, 1000), new THREE.Vector3(0, 0, -1)))).toBeNull();
  });
});

describe('ModelStage glows the container under the pointer (ST-10)', () => {
  const glow = (stage: ModelStage, id: string) => {
    const lit: number[] = [];
    stage.holderOf(id)!.traverse((o) => {
      const m = (o as THREE.Mesh).material as THREE.MeshStandardMaterial | undefined;
      if (m?.emissive) lit.push(m.emissiveIntensity * (m.emissive.getHex() === 0 ? 0 : 1));
    });
    return Math.max(...lit);
  };

  it('ST10_AC1 hover lights only that container and putting it down restores the shared look', () => {
    const { stage, look } = setup();
    const [first, second] = containers;
    const sharedBody = look.body['container'] as THREE.MeshStandardMaterial;

    stage.hover(first.id);
    expect(glow(stage, first.id)).toBeGreaterThan(0);
    expect(glow(stage, second.id)).toBe(0);
    expect(sharedBody.emissive.getHex()).toBe(0); // the material the others share is untouched

    stage.hover(null);
    expect(glow(stage, first.id)).toBe(0);
  });
});
