// EP-Model-Viewer/ST-06: the camera and the floor line follow the engine's extent, measured without a screen.
import * as THREE from 'three';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import fixtureJson from '../../testing/fixtures/viewer-parts.json';
import type { ConfigureResponse, Extent, Part } from '../api/models';
import { FOV, cameraDistance, frameOf } from './framing';
import { buildPart, createLook } from './part-shapes';

const wall = defaultWall as unknown as ConfigureResponse;
const handMade = (fixtureJson as unknown as ConfigureResponse).parts;
const SIXTEENTH = 1 / 16;

/** What ST-02 framed by: the box around every part's own `min` and `size`. */
function boxOfParts(parts: Part[]): THREE.Box3 {
  const box = new THREE.Box3();
  for (const p of parts) {
    box.expandByPoint(new THREE.Vector3(p.min.x, p.min.y, p.min.z));
    box.expandByPoint(
      new THREE.Vector3(p.min.x + p.size.x, p.min.y + p.size.y, p.min.z + p.size.z),
    );
  }
  return box;
}

const extentOfBox = (box: THREE.Box3): Extent => ({
  min: { x: box.min.x, y: box.min.y, z: box.min.z },
  size: { x: box.max.x - box.min.x, y: box.max.y - box.min.y, z: box.max.z - box.min.z },
  widthText: '',
  heightText: '',
  depthText: '',
});

describe('framing by the finished outlines', () => {
  it('ST06_AC1 the camera and floor line follow an extent wider than the parts\' boxes', () => {
    const box = boxOfParts(handMade);
    // Make the engine's extent clearly wider (and deeper, taller) than anything the parts' boxes cover.
    const extent = extentOfBox(box.clone().expandByVector(new THREE.Vector3(10, 7, 5)));

    const frame = frameOf(extent);

    expect(frame.line.x0).toBeCloseTo(extent.min.x, 6);
    expect(frame.line.x1).toBeCloseTo(extent.min.x + extent.size.x, 6);
    expect(frame.line.x1 - frame.line.x0).toBeGreaterThan(box.max.x - box.min.x + 1);
    expect(frame.line.z).toBeCloseTo(extent.min.z - 8, 6);
    expect(frame.centre.y).toBeCloseTo(extent.min.y + extent.size.y / 2, 6);
    expect(frame.radius).toBeCloseTo(
      Math.hypot(extent.size.x, extent.size.y, extent.size.z) / 2,
      6,
    );
  });

  it('ST06_AC2 the default tote wall\'s floor line spans X 0 to 91.5, not the braces\' wider boxes', () => {
    const frame = frameOf(wall.extent!);

    expect(Math.abs(frame.line.x0 - 0)).toBeLessThanOrEqual(SIXTEENTH);
    expect(Math.abs(frame.line.x1 - 91.5)).toBeLessThanOrEqual(SIXTEENTH);
    // The reason for the story: the parts' boxes are wider than the rack because of the braces' waste.
    const boxes = boxOfParts(wall.parts);
    expect(boxes.max.x - boxes.min.x).toBeGreaterThan(91.5 + 1);
  });

  // The braces' ends are cut square to the uprights: what is *drawn* never passes the rack's ends.
  it('ST06_AC3 no brace of the default tote wall is drawn past X 0 or 91.5', () => {
    const look = createLook();
    const braces = wall.parts.filter((p) => p.rotation);
    expect(braces.length).toBeGreaterThan(0);

    for (const brace of braces) {
      const holder = buildPart(brace, look);
      holder.updateMatrixWorld(true);
      const drawn = new THREE.Box3().setFromObject(holder, true);
      expect(drawn.min.x, brace.id).toBeGreaterThanOrEqual(0 - SIXTEENTH);
      expect(drawn.max.x, brace.id).toBeLessThanOrEqual(91.5 + SIXTEENTH);
    }
    look.dispose();
  });

  // Phone and desktop canvases: every corner of the extent stays inside the picture however the model has spun.
  for (const [size, width, height] of [
    ['phone', 375, 812],
    ['phone turned sideways', 812, 375],
    ['desktop', 1280, 800],
  ] as const) {
    it(`ST06_AC3 the whole rack is inside the picture on a ${size} canvas, at any spin`, () => {
      const extent = wall.extent!;
      const frame = frameOf(extent);
      const aspect = width / height;
      const camera = new THREE.PerspectiveCamera(FOV, aspect, 1, 4000);
      const dist = cameraDistance(frame.radius, aspect);
      camera.position.set(0, frame.centre.y + dist * 0.29, dist); // as the scene places it
      camera.lookAt(0, frame.centre.y, 0);
      camera.updateMatrixWorld();

      for (let spin = 0; spin < 16; spin++) {
        const rig = new THREE.Group(); // the scene's spinning group, with the model centred inside it
        const model = new THREE.Group();
        model.position.set(-frame.centre.x, 0, -frame.centre.z);
        rig.add(model);
        rig.rotation.y = (spin / 16) * Math.PI * 2;
        rig.updateMatrixWorld(true);

        for (const x of [extent.min.x, extent.min.x + extent.size.x])
          for (const y of [extent.min.y, extent.min.y + extent.size.y])
            for (const z of [extent.min.z, extent.min.z + extent.size.z]) {
              const onScreen = model.localToWorld(new THREE.Vector3(x, y, z)).project(camera);
              expect(Math.abs(onScreen.x), `x at spin ${spin}`).toBeLessThanOrEqual(1);
              expect(Math.abs(onScreen.y), `y at spin ${spin}`).toBeLessThanOrEqual(1);
            }
        // and the floor line's ends, where the label sits
        for (const x of [frame.line.x0, frame.line.x1]) {
          const onScreen = model.localToWorld(new THREE.Vector3(x, 0.2, frame.line.z)).project(camera);
          expect(Math.abs(onScreen.x), `line x at spin ${spin}`).toBeLessThanOrEqual(1);
          expect(Math.abs(onScreen.y), `line y at spin ${spin}`).toBeLessThanOrEqual(1);
        }
      }
    });
  }

  it('ST06_AC4 a build with no turned parts is framed exactly as ST-02 framed it', () => {
    const plain = wall.parts.filter((p) => !p.rotation);
    expect(plain.length).toBeGreaterThan(0);
    const box = boxOfParts(plain);
    // With nothing turned the engine's extent is the union of the boxes (EP-Plan-Engine CR-11.AC2).
    const frame = frameOf(extentOfBox(box));

    // ST-02's own numbers, worked out from the box the way it did.
    const old = {
      line: { x0: box.min.x, x1: box.max.x, z: box.min.z - 8 },
      centre: box.getCenter(new THREE.Vector3()),
      radius: box.getSize(new THREE.Vector3()).length() / 2,
    };
    expect(frame.line).toEqual(old.line);
    expect(frame.centre).toEqual({ x: old.centre.x, y: old.centre.y, z: old.centre.z });
    expect(frame.radius).toBeCloseTo(old.radius, 9);
  });
});
