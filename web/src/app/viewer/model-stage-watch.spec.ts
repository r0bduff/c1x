// EP-Model-Viewer/CR-16: Watch it build, stepped frame by frame with no screen (the stage has no renderer). The default
// tote wall is the recorded response; AC8 plays a made-up plan with turned parts to show nothing is plan-specific.
import * as THREE from 'three';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import partsJson from '../../testing/fixtures/viewer-parts.json';
import type { AssemblyStep, ConfigureResponse, Extent, Part } from '../api/models';
import { watchSteps } from './build-watch';
import { frameOf } from './framing';
import { ModelStage } from './model-stage';
import { createLook } from './part-shapes';

const wall = defaultJson as unknown as ConfigureResponse;
const FRAME = 1000 / 60;
const EPS = 0.01;

function setup(response: { parts: Part[]; extent: Extent | null } = wall, reduced = false) {
  const model = new THREE.Group();
  const stage = new ModelStage(model, createLook(), reduced);
  stage.setParts(response.parts, response.extent, 0);
  return { model, stage, now: run(stage, 0, 3) };
}

/** Steps the stage at 60 frames a second for `seconds` from `from` (ms). Returns the time reached. */
function run(stage: ModelStage, from: number, seconds: number): number {
  let ms = from;
  while (ms < from + seconds * 1000) stage.tick((ms += FRAME));
  return ms;
}

const centreOf = (p: Part) => new THREE.Vector3(p.min.x + p.size.x / 2, p.min.y + p.size.y / 2, p.min.z + p.size.z / 2);
const inPlace = (stage: ModelStage, p: Part) => {
  const h = stage.holderOf(p.id)!;
  return h.visible && h.position.distanceTo(centreOf(p)) < EPS && h.quaternion.angleTo(new THREE.Quaternion()) < EPS;
};
const caption = (steps: AssemblyStep[], n: number) => `Step ${n} of ${steps.length}: ${steps.find((s) => s.number === n)!.title}`;
const rails = wall.parts.filter((p) => p.partNumber === 'R-01');

describe('Watch it build plays the steps in order (CR-16)', () => {
  it('CR16_AC1 the caption reads Step 1 of 15 with its title, and nothing is captioned before it', () => {
    const { stage, now } = setup();

    expect(stage.watch(wall.steps, now)).toBe(true);
    expect(stage.watching).toBe(true);
    const plan = watchSteps(wall.steps, wall.parts);
    let t = run(stage, now, 0.2);
    expect(stage.caption).toBe('');
    t = run(stage, t, plan[0].start - 0.2 + 0.3);
    expect(stage.caption).toBe('Step 1 of 15: Check your tote');
    expect(plan.length).toBe(15);
  });

  it('CR14_AC4 playing only the first two steps names the whole build in the caption and ends after step 2', () => {
    const { stage, now } = setup();

    expect(stage.watch(wall.steps.slice(0, 2), now, wall.steps.length)).toBe(true);
    const plan = watchSteps(wall.steps.slice(0, 2), wall.parts, wall.steps.length);
    expect(plan.map((s) => s.caption)).toEqual([caption(wall.steps, 1), caption(wall.steps, 2)]);
    run(stage, now, plan[1].end + 0.1);
    expect(stage.caption).toBe(caption(wall.steps, 2));

    run(stage, now + (plan[1].end + 0.1) * 1000, 2);
    expect(stage.watching).toBe(false);
    expect(wall.parts.every((p) => inPlace(stage, p))).toBe(true);
  });

  it('CR16_AC2 by "Fit the first pair of rails" two rails are in place and the other rails still wait in the pile', () => {
    const { stage, now } = setup();
    const plan = watchSteps(wall.steps, wall.parts);
    const step = plan[9];

    stage.watch(wall.steps, now);
    run(stage, now, step.end - 0.01);

    expect(stage.caption).toBe('Step 10 of 15: Fit the first pair of rails');
    const placed = rails.filter((p) => inPlace(stage, p));
    expect(placed.map((p) => p.step)).toEqual([10, 10]);
    const waiting = rails.filter((p) => !inPlace(stage, p));
    expect(waiting.length).toBe(38);
    // the pile is on the floor in front of the build
    waiting.forEach((p) => {
      const h = stage.holderOf(p.id)!;
      expect(h.position.z).toBeGreaterThan(wall.extent!.min.z + wall.extent!.size.z);
      expect(h.position.y).toBeLessThan(20);
    });
  });

  it('CR16_AC2 earlier parts stay put and a step that only works on parts moves nothing', () => {
    const { stage, now } = setup();
    const plan = watchSteps(wall.steps, wall.parts);
    stage.watch(wall.steps, now);
    const t = run(stage, now, plan[6].end - 0.01); // "Screw in the uprights", step 7
    const frames = wall.parts.filter((p) => p.step === 6);
    expect(frames.every((p) => inPlace(stage, p))).toBe(true);

    const before = stage.holderOf(rails[5].id)!.position.clone();
    run(stage, t, plan[8].end - plan[6].end); // steps 8 and 9: "Stand the frames" adds and works on nothing
    expect(stage.holderOf(rails[5].id)!.position.distanceTo(before)).toBeLessThan(EPS);
  });

  it('CR16_AC4 after the last step the caption clears and the model looks as it did before play', () => {
    const { stage, model, now } = setup();
    const framing = JSON.stringify(stage.framing);
    const plan = watchSteps(wall.steps, wall.parts);

    stage.watch(wall.steps, now);
    run(stage, now, plan[14].end + 0.6 + 1.2);

    expect(stage.watching).toBe(false);
    expect(stage.caption).toBe('');
    expect(wall.parts.every((p) => inPlace(stage, p))).toBe(true);
    expect(model.children.every((h) => h.visible && h.scale.distanceTo(new THREE.Vector3(1, 1, 1)) < EPS)).toBe(true);
    expect(JSON.stringify(stage.framing)).toBe(framing);
  });

  it('CR16_AC3 skipping puts every part in place at once and clears the caption', () => {
    const { stage, now } = setup();
    stage.watch(wall.steps, now);
    const t = run(stage, now, 7);
    expect(stage.watching).toBe(true);
    expect(wall.parts.some((p) => !inPlace(stage, p))).toBe(true);

    stage.finish(t);

    expect(stage.watching).toBe(false);
    expect(stage.caption).toBe('');
    expect(wall.parts.every((p) => inPlace(stage, p))).toBe(true);
  });

  it('CR16_AC6 a new build mid-play ends play with every part in place, and a pulled-out container is back in place', () => {
    const { stage, now } = setup();
    const container = wall.parts.find((p) => p.step === 15)!;
    stage.pull(container.id, now);
    const t = run(stage, now, 0.5);
    expect(stage.holderOf(container.id)!.position.z).toBeGreaterThan(container.min.z + container.size.z / 2 + 1);

    // Without the last step the container isn't moved by play, so it shows the slide back before step 1 appears.
    stage.watch(
      wall.steps.filter((s) => s.number !== 15),
      t,
    );
    run(stage, t, 0.5);
    expect(inPlace(stage, container)).toBe(true);

    stage.setParts(wall.parts, wall.extent, t + 600);
    expect(stage.watching).toBe(false);
    expect(wall.parts.every((p) => stage.holderOf(p.id)!.visible)).toBe(true);
  });

  it('CR16_AC1 pressing it while the build is still arriving shows every part, in the pile', () => {
    const model = new THREE.Group();
    const stage = new ModelStage(model, createLook(), false);
    stage.setParts(wall.parts, wall.extent, 0);
    const t = run(stage, 0, 0.3); // the load animation has only just begun

    stage.watch(wall.steps, t);
    run(stage, t, 1);

    expect(model.children.every((h) => h.visible && h.scale.distanceTo(new THREE.Vector3(1, 1, 1)) < EPS)).toBe(true);
  });

  it('CR16_AC3 skipping while the build was still arriving leaves every part in place on the next frame', () => {
    const stage = new ModelStage(new THREE.Group(), createLook(), false);
    stage.setParts(wall.parts, wall.extent, 0);
    let t = run(stage, 0, 0.3);
    stage.watch(wall.steps, t);
    t = run(stage, t, 0.3);

    stage.finish(t);
    run(stage, t, 0.01);

    expect(wall.parts.every((p) => inPlace(stage, p))).toBe(true);
  });

  it('CR16_AC7 with reduced motion nothing plays and no part moves', () => {
    const { stage, now } = setup(wall, true);

    expect(stage.watch(wall.steps, now)).toBe(false);
    run(stage, now, 3);

    expect(stage.watching).toBe(false);
    expect(wall.parts.every((p) => inPlace(stage, p))).toBe(true);
  });
});

describe('Watch it build keeps to the design timings and frames the pile (CR-16)', () => {
  const plan = watchSteps(wall.steps, wall.parts);
  const length = (i: number) => plan[i].end - plan[i].start;

  it('CR16_AC1 a step lasts 0.9 s plus 0.04 s a part up to 2.1 s, 1.1 s working only, 0.7 s with neither', () => {
    expect(length(5)).toBeCloseTo(0.98); // 2 parts added
    expect(length(6)).toBeCloseTo(1.1); // 5 parts: 0.9 + 0.2
    expect(length(11)).toBeCloseTo(2.1); // 38 parts: capped
    expect(length(0)).toBeCloseTo(1.1); // works on a container only
    expect(length(8)).toBeCloseTo(0.7); // nothing
    expect(plan[1].added).toEqual([]);
    expect(plan[1].works.length).toBe(40);
    plan.slice(1).forEach((s, i) => expect(s.start).toBeCloseTo(plan[i].end));
  });

  it('CR16_AC2 the parts a step adds leave the pile one after another across the step', () => {
    const delays = plan[11].added.map((a) => a.delay);
    expect(delays[0]).toBe(0);
    expect(delays[delays.length - 1]).toBeCloseTo(1.2);
    expect(delays).toEqual([...delays].sort((a, b) => a - b));
  });

  it('CR16_AC1 the camera takes in the pile as well as the build', () => {
    const { stage, now } = setup();
    const before = stage.framing!.hold.max.z;

    stage.watch(wall.steps, now);
    run(stage, now, 1.5);

    expect(stage.framing!.hold.max.z).toBeGreaterThan(before);
    expect(stage.framing!.max.z).toBeGreaterThan(frameOf(wall.extent!).max.z);
  });
});

describe('Watch it build uses no plan knowledge (CR-16)', () => {
  // A plan that isn't the tote wall: a square, three turned parts and a container, in four steps and one empty step.
  const parts = (partsJson as unknown as { parts: Part[] }).parts;
  const lo = { x: Math.min(...parts.map((p) => p.min.x)), y: 0, z: Math.min(...parts.map((p) => p.min.z)) };
  const hi = {
    x: Math.max(...parts.map((p) => p.min.x + p.size.x)),
    y: Math.max(...parts.map((p) => p.min.y + p.size.y)),
    z: Math.max(...parts.map((p) => p.min.z + p.size.z)),
  };
  const extent = { min: lo, size: { x: hi.x - lo.x, y: hi.y, z: hi.z - lo.z }, widthText: '', heightText: '', depthText: '' } as Extent;
  const steps: AssemblyStep[] = [1, 2, 3, 4, 5].map((n) => ({
    number: n,
    titleKey: `s${n}`,
    title: `Do ${n}`,
    partNumbers: [],
    hardwareCodes: [],
  }));

  it('CR16_AC8 plays its own steps with the right count, and every part ends in place', () => {
    const { stage, now } = setup({ parts, extent });
    const plan = watchSteps(steps, parts);

    expect(stage.watch(steps, now)).toBe(true);
    run(stage, now, plan[1].start + 0.1);
    expect(stage.caption).toBe(caption(steps, 2));
    run(stage, now, plan[4].end + 0.6 + 1);

    expect(stage.caption).toBe('');
    expect(parts.every((p) => inPlace(stage, p))).toBe(true);
  });

  it('CR30_AC8 a part with no step is in place from the start of play and never joins the pile', () => {
    const hinge: Part = { ...wall.parts[0], id: 'hinge', role: 'hardware', step: null };
    const { stage, now } = setup({ parts: [...wall.parts, hinge], extent: wall.extent });

    expect(stage.watch(wall.steps, now)).toBe(true);
    run(stage, now, 0.45);

    expect(inPlace(stage, hinge)).toBe(true);
    expect(watchSteps(wall.steps, [hinge]).every((s) => s.added.length === 0)).toBe(true);
  });

  it('CR16_AC8 cut parts wait flat on the floor, turned ones too, whichever axis they are turned about', () => {
    const { stage, now } = setup({ parts, extent });
    stage.watch(steps, now);
    run(stage, now, 0.45); // pile formed; the first step is only starting

    for (const p of parts.filter((q) => q.role === 'cut' && q.step! > 1)) {
      const h = stage.holderOf(p.id)!;
      h.updateMatrixWorld(true);
      const box = new THREE.Box3().setFromObject(h, true);
      expect(box.min.y, p.id).toBeGreaterThan(-0.05);
      expect(box.min.y, p.id).toBeLessThan(0.1);
      expect(box.max.y - box.min.y, p.id).toBeCloseTo(p.thickness, 1);
      expect(box.max.x - box.min.x, p.id).toBeGreaterThan(box.max.z - box.min.z - 0.01); // its length runs along X
    }
  });
});
