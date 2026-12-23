// EP-Model-Viewer/CR-17: parts on pivots and slides, measured without a screen, against the endpoint's recording of the
// engine's moving-parts test plan (one lid on a pivot, one drawer on a slide).
import * as THREE from 'three';
import type { AssemblyStep, Extent, Part, Pivot, Slide } from '../api/models';
import recorded from '../../testing/fixtures/moving-parts.json';
import tote from '../../testing/fixtures/tote-wall-default.json';
import { LEAD_SECONDS } from './build-watch';
import { frameOf } from './framing';
import { ModelStage } from './model-stage';
import { poseMover, sweptExtent } from './moving-parts';
import { createLook } from './part-shapes';
import type { Move } from './viewer-types';

const parts = recorded.parts as unknown as Part[];
const extent = recorded.extent as unknown as Extent;
const [hinge] = recorded.pivots as unknown as Pivot[];
const [slide] = recorded.slides as unknown as Slide[];
const moves: Move[] = [hinge, slide];
const steps = recorded.steps as unknown as AssemblyStep[];

function stageWith(reduced = false) {
  const model = new THREE.Group();
  const stage = new ModelStage(model, createLook(), reduced);
  stage.setParts(parts, extent, 0, moves);
  stage.tick(5000); // the arrival is over
  return { model, stage };
}

/** The part's box as drawn, in the model's space. */
function boxOf(model: THREE.Group, stage: ModelStage, id: string) {
  model.updateMatrixWorld(true);
  return new THREE.Box3().setFromObject(stage.holderOf(id)!, true);
}
const boxes = (model: THREE.Group, stage: ModelStage) => parts.map((p) => boxOf(model, stage, p.id));

function expectSame(a: THREE.Box3[], b: THREE.Box3[]) {
  a.forEach((box, i) => {
    expect(box.min.distanceTo(b[i].min)).toBeLessThan(0.001);
    expect(box.max.distanceTo(b[i].max)).toBeLessThan(0.001);
  });
}

/** Where the lid and drawer belong open: the lid turned about x through (y 12, z 0), the drawer out along z. */
function expectOpen(model: THREE.Group, stage: ModelStage, closed: THREE.Box3[]) {
  const [back, lid, drawer] = boxes(model, stage);
  const turn = new THREE.Matrix4()
    .makeTranslation(0, 12, 0)
    .multiply(new THREE.Matrix4().makeRotationX(THREE.MathUtils.degToRad(hinge.openAngle)))
    .multiply(new THREE.Matrix4().makeTranslation(0, -12, 0));
  const expected = [
    closed[0],
    closed[1].clone().applyMatrix4(turn),
    closed[2].clone().translate(new THREE.Vector3(0, 0, slide.openDistance)),
  ];
  expectSame([back, lid, drawer], expected);
}

describe('CR-17 moving parts', () => {
  it('CR17_AC2 a 90 degree pivot about x through a point turns a point about that point', () => {
    const node = new THREE.Group();
    poseMover(node, { id: 'p', axis: 'x', origin: { x: 0, y: 10, z: 2 }, openAngle: 90 }, 1);
    const at = new THREE.Vector3(3, 10, 6).applyMatrix4(node.matrix); // 4 in front of the axis
    expect(at.distanceTo(new THREE.Vector3(3, 6, 2))).toBeLessThan(1e-9); // right-hand rule: +z turns to -y
    poseMover(node, { id: 'p', axis: 'x', origin: { x: 0, y: 10, z: 2 }, openAngle: 90 }, 0);
    expect(node.matrix.equals(new THREE.Matrix4())).toBe(true);
  });

  it('CR17_AC2 a slide moves along its axis by its distance', () => {
    const node = new THREE.Group();
    poseMover(node, { id: 's', axis: 'z', openDistance: 14.5 }, 1);
    expect(new THREE.Vector3(1, 2, 3).applyMatrix4(node.matrix)).toEqual(new THREE.Vector3(1, 2, 17.5));
  });

  it('CR17_AC1 the model is first drawn closed, every part where the response put it', () => {
    const { model, stage } = stageWith();
    for (const p of parts) {
      const box = boxOf(model, stage, p.id);
      expect(box.min.distanceTo(new THREE.Vector3(p.min.x, p.min.y, p.min.z))).toBeLessThan(0.001);
    }
    expect(stage.holderOf('back')!.parent).toBe(model);
    expect(stage.holderOf('lid')!.parent).not.toBe(model);
    expect(stage.holderOf('drawer')!.parent).not.toBe(model);
  });

  it('CR17_AC2 CR17_AC3 open moves the lid and drawer over 0.9 s, and closing puts every part back', () => {
    const { model, stage } = stageWith();
    const closed = boxes(model, stage);
    stage.setOpen(true, 5000);
    stage.tick(5450);
    expect(stage.moving).toBe(true);
    expect(boxOf(model, stage, 'drawer').min.z).toBeCloseTo(closed[2].min.z + slide.openDistance / 2); // half way
    stage.tick(5900);
    expect(stage.moving).toBe(false);
    expectOpen(model, stage, closed);

    stage.setOpen(false, 6000);
    stage.tick(6900);
    expectSame(boxes(model, stage), closed);
  });

  it('CR17_AC4 with no pivots or slides the scene graph has only the parts', () => {
    const model = new THREE.Group();
    const stage = new ModelStage(model, createLook(), false);
    stage.setParts(tote.parts as unknown as Part[], tote.extent as unknown as Extent, 0, []);
    expect(model.children.length).toBe(tote.parts.length);
    expect(model.children).toEqual(tote.parts.map((p) => stage.holderOf(p.id)));
  });

  it('CR17_AC5 with reduced motion the parts jump to the other pose', () => {
    const { model, stage } = stageWith(true);
    const closed = boxes(model, stage);
    stage.setOpen(true, 6000);
    expect(stage.moving).toBe(false);
    expectOpen(model, stage, closed);
    stage.setOpen(false, 6000);
    expectSame(boxes(model, stage), closed);
  });

  it('CR17_AC6 Watch it build closes the moving parts before step 1 shows', () => {
    const { model, stage } = stageWith();
    const closed = boxes(model, stage);
    stage.setOpen(true, 5000);
    stage.tick(6000);
    expect(stage.watch(steps, 6000)).toBe(true);
    stage.tick(6890);
    expect(stage.caption).toBe('');
    expectSame(boxes(model, stage), closed); // closed, and not yet off to the pile
    stage.tick(6901 + LEAD_SECONDS * 1000);
    expect(stage.caption).toContain('Step 1');
    stage.finish();
    expectSame(boxes(model, stage), closed);
  });

  it('CR17 req 5: the exploded view waits for the parts to close', () => {
    const { stage } = stageWith();
    stage.setOpen(true, 5000);
    stage.tick(6000);
    stage.setPose('exploded', 6000);
    stage.tick(6890);
    expect(stage.explosion).toBe(0);
    stage.tick(7600);
    expect(stage.explosion).toBe(1);
    expect(stage.moving).toBe(false);
  });

  it('CR17 req 5: Open from the exploded view waits for the parts to come together', () => {
    const { model, stage } = stageWith();
    const closed = boxes(model, stage);
    stage.setPose('exploded', 5000);
    stage.tick(5700);
    expect(stage.explosion).toBe(1);

    stage.setOpen(true, 6000);
    stage.tick(6500);
    expectSame(boxes(model, stage), closed); // the lid and drawer hold still until the parts are together
    stage.tick(6610);
    expect(stage.explosion).toBe(0);
    stage.tick(7600);
    expectOpen(model, stage, closed);
  });

  it('CR17 req 5: going back to the exploded view before Open has started does not wait', () => {
    const { stage } = stageWith();
    stage.setPose('exploded', 5000);
    stage.tick(5700);
    stage.setOpen(true, 6000);
    stage.tick(6200);
    stage.setPose('exploded', 6200);
    expect(stage.moving).toBe(false);
    stage.tick(6810);
    expect(stage.explosion).toBe(1);
  });

  it('CR17 req 5: a new build closes what was open, starting from where the parts are drawn', () => {
    const { model, stage } = stageWith();
    const closed = boxes(model, stage);
    stage.setOpen(true, 5000);
    stage.tick(6000);
    const open = boxes(model, stage);

    // The same build with its hinge line elsewhere: the lid must not jump, then ends up closed.
    stage.setParts(parts, extent, 6000, [{ ...hinge, origin: { x: 0, y: 12, z: 6 } }, slide]);
    stage.tick(6000);
    expectSame(boxes(model, stage), open);
    stage.tick(7000);
    expectSame(boxes(model, stage), closed);
  });

  it('CR17 req 4 CR20_AC8: the camera holds the build closed and the whole swing open, the dimension lines the closed build', () => {
    const { stage } = stageWith();
    const swept = sweptExtent(extent, parts, moves);
    expect(swept.min.y + swept.size.y).toBeGreaterThan(27); // the lid's far edge, past straight up
    expect(swept.min.z + swept.size.z).toBeCloseTo(30.5); // the drawer out: 1 in, 15 deep, 14.5 of travel
    expect(stage.cameraFraming!.hold).toEqual(frameOf(extent).hold);
    stage.setOpen(true, 5000);
    stage.tick(5900);
    expect(stage.cameraFraming!.hold).toEqual(frameOf(swept).hold);
    expect(stage.cameraFraming!.max).toEqual({ x: 24, y: 13, z: 16 });
    stage.setOpen(false, 6000);
    stage.tick(6900);
    expect(stage.cameraFraming!.hold).toEqual(frameOf(extent).hold);
  });

  it('CR20_AC8 nothing leaves what the camera holds on the way open', () => {
    const { model, stage } = stageWith();
    stage.setOpen(true, 5000);
    for (let at = 5000; at <= 5900; at += 25) {
      stage.tick(at);
      const { min, max } = stage.cameraFraming!.hold;
      const held = new THREE.Box3(new THREE.Vector3(min.x, min.y, min.z), new THREE.Vector3(max.x, max.y, max.z)).expandByScalar(0.75);
      for (const box of boxes(model, stage)) expect(held.containsBox(box), `${at} ms`).toBe(true);
    }
  });
});
