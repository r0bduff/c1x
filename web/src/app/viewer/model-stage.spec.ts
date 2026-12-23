// EP-Model-Viewer/ST-07: a new build morphs in place and the framing re-centres, stepped frame by
// frame with no screen (the stage has no renderer, so no WebGL is needed).
import * as THREE from 'three';
import biggerJson from '../../testing/fixtures/tote-wall-5x5.json';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import type { ConfigureResponse, Part } from '../api/models';
import { FOV, fitDistance, frameOf } from './framing';
import { ModelStage } from './model-stage';
import { createLook } from './part-shapes';

const small = defaultJson as unknown as ConfigureResponse;
const big = biggerJson as unknown as ConfigureResponse;
const FRAME = 1000 / 60;
const EPS = 0.001;

function setup(reduced = false) {
  const model = new THREE.Group();
  const look = createLook();
  return { model, look, stage: new ModelStage(model, look, reduced) };
}

/** Steps the stage at 60 frames a second for `seconds` from `from` (ms). Returns the time reached. */
function run(stage: ModelStage, from: number, seconds: number): number {
  let ms = from;
  while (ms < from + seconds * 1000) stage.tick((ms += FRAME));
  return ms;
}

const centreOf = (p: Part) =>
  new THREE.Vector3(p.min.x + p.size.x / 2, p.min.y + p.size.y / 2, p.min.z + p.size.z / 2);

/** A holder that has finished arriving: at its part's place, at full size. */
const landed = (holder: THREE.Object3D, p: Part) =>
  holder.position.distanceTo(centreOf(p)) < EPS && holder.scale.distanceTo(new THREE.Vector3(1, 1, 1)) < EPS;

/** Every holder on stage is where its part says, at full size, in the order the parts were given. */
function expectDrawn(model: THREE.Group, parts: Part[]): void {
  expect(model.children.length).toBe(parts.length);
  parts.forEach((p, i) => {
    const holder = model.children[i];
    expect(holder.position.distanceTo(centreOf(p)), p.id).toBeLessThan(EPS);
    expect(holder.scale.distanceTo(new THREE.Vector3(1, 1, 1)), p.id).toBeLessThan(EPS);
    expect(holder.visible, p.id).toBe(true);
  });
}

/** The box each visible part is drawn in, as six numbers each (a part's scale is relative to its own size, so compare boxes). */
function states(model: THREE.Group): number[][] {
  model.updateMatrixWorld(true);
  return model.children
    .filter((h) => h.visible)
    .map((h) => {
      const { min, max } = new THREE.Box3().setFromObject(h, true);
      return [min.x, min.y, min.z, max.x, max.y, max.z];
    });
}

const clone = <T>(value: T): T => JSON.parse(JSON.stringify(value));

const biggestStep = (before: number[][], after: number[][]) =>
  Math.max(...before.map((b, i) => Math.max(...b.map((n, k) => Math.abs(n - after[i][k])))));

describe('ModelStage changes in place', () => {
  it('ST07_AC1 a 5 x 5 build after the default: every part ends where the new result puts it', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    const done = run(stage, 0, 3);

    stage.setParts(big.parts, big.extent, done);
    run(stage, done, 1.5);

    expectDrawn(model, big.parts);
  });

  it('ST07_AC1 shared parts slide and stretch on the way, and new parts wait their turn', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    const done = run(stage, 0, 3);
    const grew = big.parts.findIndex((p) => {
      const before = small.parts.find((q) => q.id === p.id);
      return before && Math.abs(before.size.x - p.size.x) > 1;
    });
    expect(grew).toBeGreaterThanOrEqual(0);
    const before = small.parts.find((q) => q.id === big.parts[grew].id)!;

    stage.setParts(big.parts, big.extent, done);
    run(stage, done, 0.2);

    const scale = model.children[grew].scale.x;
    const ends = [before.size.x / big.parts[grew].size.x, 1];
    expect(scale).toBeGreaterThan(Math.min(...ends));
    expect(scale).toBeLessThan(Math.max(...ends));
    const added = big.parts.map((p, i) => [p, i] as const).filter(([p]) => !small.parts.some((q) => q.id === p.id));
    expect(added.length).toBeGreaterThan(0);
    expect(added.some(([, i]) => !model.children[i].visible)).toBe(true); // the last ones haven't started
  });

  it('ST07_AC1 going back to the smaller build fades the extra parts out and leaves none behind', () => {
    const { model, stage } = setup();
    stage.setParts(big.parts, big.extent, 0);
    const done = run(stage, 0, 3);

    stage.setParts(small.parts, small.extent, done);
    const mid = run(stage, done, 0.3);
    const fading = model.children.filter((h) => {
      let faint = false;
      h.traverse((o) => {
        const m = o instanceof THREE.Mesh ? (o.material as THREE.Material) : undefined;
        if (m?.transparent && m.opacity > 0 && m.opacity < 1) faint = true;
      });
      return faint;
    });
    expect(fading.length).toBe(big.parts.length - small.parts.length);

    run(stage, mid, 1);
    expectDrawn(model, small.parts);
  });

  it('ST07_AC1 fading one part leaves the materials every other part shares alone', () => {
    const { look, stage } = setup();
    stage.setParts(big.parts, big.extent, 0);
    const done = run(stage, 0, 3);
    stage.setParts(small.parts, small.extent, done);
    run(stage, done, 0.3);

    expect(Object.values(look.body).every((m) => !m.transparent && m.opacity === 1)).toBe(true);
    expect(look.lid.transparent).toBe(false);
  });

  it('ST07_AC1 changing back and forth does not pile up container pieces', () => {
    const { look, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    const pieces = look.shapes.size;
    let at = run(stage, 0, 3);
    for (const next of [big, small, big, small]) {
      stage.setParts(next.parts, next.extent, at);
      at = run(stage, at, 1.5);
    }
    expect(look.shapes.size).toBe(pieces);
  });

  it('ST07_AC1 no parts clears the stage (no stand-in geometry)', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    stage.setParts([], null, 100);

    expect(model.children.length).toBe(0);
    expect(stage.framing).toBeUndefined();
  });
});

describe('ModelStage framing', () => {
  it('ST07_AC2 the camera centre and fit end on the new extent, and ease there rather than jump', () => {
    const { stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    expect(stage.framing).toEqual(frameOf(small.extent!));
    const done = run(stage, 0, 3);

    stage.setParts(big.parts, big.extent, done);
    expect(stage.framing).toEqual(frameOf(small.extent!)); // nothing moves until the frames run
    const soon = run(stage, done, 0.2);
    const mid = stage.framing!;
    expect(mid.centre.x).toBeGreaterThan(frameOf(small.extent!).centre.x);
    expect(mid.centre.x).toBeLessThan(frameOf(big.extent!).centre.x);

    run(stage, soon, 1);
    const end = stage.framing!;
    const want = frameOf(big.extent!);
    for (const axis of ['x', 'y', 'z'] as const) {
      expect(Math.abs(end.centre[axis] - want.centre[axis]), axis).toBeLessThan(0.01);
    }
    expect(end.hold).toEqual(want.hold);
    expect(end.min).toEqual(want.min); // the dimension lines are drawn from these
    expect(end.max).toEqual(want.max);
  });

  it('ST07_AC2 going back to the smaller build re-centres and zooms in again', () => {
    const { stage } = setup();
    stage.setParts(big.parts, big.extent, 0);
    const done = run(stage, 0, 3);

    stage.setParts(small.parts, small.extent, done);
    run(stage, done, 1.5);

    expect(stage.framing).toEqual(frameOf(small.extent!));
    expect(stage.framing!.hold.max.x).toBeLessThan(frameOf(big.extent!).hold.max.x);
  });
});

describe('ModelStage keeps the model in view', () => {
  // New parts arrive from outside the picture by design (they drop, grow or slide in), so this follows the
  // parts both builds share (already there and changing) and the new parts once they have landed.
  for (const [size, width, height] of [
    ['phone', 375, 812],
    ['desktop', 1280, 800],
  ] as const) {
    for (const [name, from, to] of [
      ['bigger', small, big],
      ['smaller', big, small],
    ] as const) {
      it(`ST07_AC2 the shared parts stay inside a ${size} canvas through the whole change to a ${name} build, at any spin`, () => {
        const { model, stage } = setup();
        stage.setParts(from.parts, from.extent, 0);
        let at = run(stage, 0, 3);
        stage.setParts(to.parts, to.extent, at);
        const shared = to.parts.map((p) => from.parts.some((q) => q.id === p.id));
        const camera = new THREE.PerspectiveCamera(FOV, width / height, 1, 4000);
        const rig = new THREE.Group(); // the scene's spinning group
        const centred = new THREE.Group(); // with the model centred inside it
        rig.add(centred);

        for (let frame = 0; frame < 60; frame++) {
          stage.tick((at += FRAME));
          const f = stage.framing!;
          const distance = fitDistance(f, width / height, Math.atan(0.29), [0, Math.PI * 2]);
          camera.position.set(0, f.centre.y + distance * 0.29, distance); // as the scene places it
          camera.lookAt(0, f.centre.y, 0);
          camera.updateMatrixWorld();
          centred.position.set(-f.centre.x, 0, -f.centre.z);
          // Holders added by this change come after any that are fading out.
          const boxes = model.children
            .slice(-to.parts.length)
            .filter((holder, i) => shared[i] || landed(holder, to.parts[i]))
            .map((holder) => new THREE.Box3().setFromObject(holder, true));
          for (const spin of [0, 1, 2, 3, 4, 5, 6, 7]) {
            rig.rotation.y = (spin / 8) * Math.PI * 2;
            rig.updateMatrixWorld(true);
            // The worst corner of every box, checked once: an expect per corner is slow enough to time out.
            let across = 0;
            let upDown = 0;
            for (const box of boxes)
              for (const x of [box.min.x, box.max.x])
                for (const y of [box.min.y, box.max.y])
                  for (const z of [box.min.z, box.max.z]) {
                    const onScreen = centred.localToWorld(new THREE.Vector3(x, y, z)).project(camera);
                    across = Math.max(across, Math.abs(onScreen.x));
                    upDown = Math.max(upDown, Math.abs(onScreen.y));
                  }
            expect(across, `frame ${frame} spin ${spin}: across`).toBeLessThanOrEqual(1);
            expect(upDown, `frame ${frame} spin ${spin}: up and down`).toBeLessThanOrEqual(1);
          }
        }
      });
    }
  }
});

describe('ModelStage update in mid-animation', () => {
  /** The largest step any part or the camera makes in one frame while a change runs on its own. */
  function normalStep(): number {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    let at = run(stage, 0, 3);
    stage.setParts(big.parts, big.extent, at);
    let worst = 0;
    let last = states(model);
    for (let i = 0; i < 60; i++) {
      stage.tick((at += FRAME));
      const now = states(model);
      if (now.length === last.length) worst = Math.max(worst, biggestStep(last, now));
      last = now;
    }
    return worst;
  }

  it('ST07_AC3 a second update starts from where everything is now, with no jump', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    let at = run(stage, 0, 3);
    stage.setParts(big.parts, big.extent, at);
    at = run(stage, at, 0.3); // part way: moving, arriving, and the camera on its way

    const beforeParts = states(model);
    const beforeFraming = clone(stage.framing);
    stage.setParts(small.parts, small.extent, at); // back again, no queue

    expect(stage.framing).toEqual(beforeFraming);
    const afterParts = states(model);
    for (const b of beforeParts) {
      const same = afterParts.some((a) => b.every((n, k) => Math.abs(n - a[k]) < 0.01));
      expect(same, `a part at ${b.join(', ')} jumped`).toBe(true);
    }
  });

  it('ST07_AC3 and the frames after it move no further than one normal step', () => {
    const limit = normalStep();
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    let at = run(stage, 0, 3);
    stage.setParts(big.parts, big.extent, at);
    at = run(stage, at, 0.3);
    stage.setParts(small.parts, small.extent, at);

    let last = states(model);
    let lastFraming = clone(stage.framing!);
    for (let i = 0; i < 40; i++) {
      stage.tick((at += FRAME));
      const now = states(model);
      expect(now.length).toBe(last.length);
      expect(biggestStep(last, now)).toBeLessThanOrEqual(limit + 0.01);
      const f = stage.framing!;
      expect(Math.abs(f.centre.x - lastFraming.centre.x)).toBeLessThanOrEqual(limit);
      expect(Math.abs(f.hold.max.x - lastFraming.hold.max.x)).toBeLessThanOrEqual(limit);
      last = now;
      lastFraming = clone(f);
    }
    run(stage, at, 1.5);
    expectDrawn(model, small.parts);
    expect(stage.framing).toEqual(frameOf(small.extent!));
  });
});

describe('ModelStage with reduced motion', () => {
  it('ST07_AC4 a change draws its end state at once, centred', () => {
    const { model, stage } = setup(true);
    stage.setParts(small.parts, small.extent, 0);
    expectDrawn(model, small.parts); // no tick needed: the first build is whole too
    expect(stage.framing).toEqual(frameOf(small.extent!));

    stage.setParts(big.parts, big.extent, 10);
    expectDrawn(model, big.parts);
    expect(stage.framing).toEqual(frameOf(big.extent!));

    stage.setParts(small.parts, small.extent, 20);
    expectDrawn(model, small.parts); // and nothing is left fading
    expect(stage.framing).toEqual(frameOf(small.extent!));
  });
});

describe('EP-Builds-and-Guide ST-07 exploded pose', () => {
  const explodedParts = small.parts.map((part) => {
    const offset = part.explode;
    return offset ? { ...part, min: {
      x: part.min.x + offset.x,
      y: part.min.y + offset.y,
      z: part.min.z + offset.z,
    } } : part;
  });

  it('BG_ST07_AC2 moves every part by its own offset in 0.6 seconds and returns it', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    stage.tick(3000);
    stage.setPose('exploded', 3000);
    stage.tick(3300);
    expect(stage.explosion).toBeCloseTo(0.875);
    stage.tick(3600);
    expectDrawn(model, explodedParts);
    stage.setPose('assembled', 3600);
    stage.tick(4200);
    expectDrawn(model, small.parts);
    expect(stage.cameraFraming).toEqual(frameOf(small.extent!));
  });

  it('BG_ST07 Watch it build eases an exploded model back together instead of jumping', () => {
    const { model, stage } = setup();
    stage.setParts(small.parts, small.extent, 0);
    stage.tick(3000);
    stage.setPose('exploded', 3000);
    stage.tick(4000);
    const before = model.children.map((holder) => holder.position.clone());
    expect(stage.watch(small.steps, 4000)).toBe(true);
    stage.setPose('assembled', 4000);
    stage.tick(4000);
    model.children.forEach((holder, i) => expect(holder.position.distanceTo(before[i])).toBeLessThan(EPS));
    stage.tick(4600);
    expect(stage.explosion).toBe(0);
    stage.finish();
    stage.tick(4700);
    expectDrawn(model, small.parts);
  });

  it('BG_ST07_AC3 reduced motion jumps to the exploded pose and back on the next draw', () => {
    const { model, stage } = setup(true);
    stage.setParts(small.parts, small.extent, 0);
    stage.setPose('exploded', 1);
    stage.tick(1);
    expectDrawn(model, explodedParts);
    stage.setPose('assembled', 2);
    stage.tick(2);
    expectDrawn(model, small.parts);
  });

  it('CR30_AC3 context parts do not widen the exploded frame', () => {
    const frameWith = (parts: Part[]) => {
      const { stage } = setup(true);
      stage.setPose('exploded', 0);
      stage.setParts(parts, small.extent, 0);
      return stage.cameraFraming;
    };
    const studs: Part = { ...small.parts[0], id: 'studs', role: 'context', step: null, min: { x: -200, y: 0, z: -4 }, size: { x: 400, y: 96, z: 4 } };

    expect(frameWith([...small.parts, studs])).toEqual(frameWith(small.parts));
  });

  it('BG_ST07_AC4 the camera fits all exploded boxes at phone and desktop proportions', () => {
    const { stage } = setup(true);
    stage.setPose('exploded', 0);
    stage.setParts(small.parts, small.extent, 0);
    const f = stage.cameraFraming!;
    const centre = new THREE.Vector3(f.centre.x, f.centre.y, f.centre.z);
    const direction = new THREE.Vector3(small.defaultView.x, small.defaultView.y, small.defaultView.z).normalize();
    for (const aspect of [375 / 812, 1280 / 800]) {
      const camera = new THREE.PerspectiveCamera(FOV, aspect, 1, 4000);
      const elevation = Math.asin(direction.y);
      const yaw = -Math.atan2(direction.x, direction.z);
      camera.position.copy(centre).addScaledVector(direction, fitDistance(f, aspect, elevation, [yaw, yaw]));
      camera.lookAt(centre);
      camera.updateMatrixWorld();
      for (const { min, size } of explodedParts) {
        for (const x of [min.x, min.x + size.x]) {
          for (const y of [min.y, min.y + size.y]) {
            for (const z of [min.z, min.z + size.z]) {
              const point = new THREE.Vector3(x, y, z).project(camera);
              expect(Math.max(Math.abs(point.x), Math.abs(point.y))).toBeLessThan(1);
            }
          }
        }
      }
    }
  });
});
