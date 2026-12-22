// EP-Model-Viewer/ST-06: the camera and the floor line follow the engine's extent, measured without a screen.
import * as THREE from 'three';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import big from '../../testing/fixtures/tote-wall-5x5.json';
import fixtureJson from '../../testing/fixtures/viewer-parts.json';
import workbenchJson from '../../testing/fixtures/file-cabinet-workbench-default.json';
import type { ConfigureResponse, Extent, Part } from '../api/models';
import { reach, sphereDistance } from '../../testing/project';
import { DIMENSION_GAP, FOV, SWAY, TURN_LIMIT, dimensionLines, fitDistance, frameOf } from './framing';
import { startView } from './orbit';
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
    const { width } = dimensionLines(frame);

    expect(width.from.x).toBeCloseTo(extent.min.x, 6);
    expect(width.to.x).toBeCloseTo(extent.min.x + extent.size.x, 6);
    expect(width.to.x - width.from.x).toBeGreaterThan(box.max.x - box.min.x + 1);
    expect(frame.centre.y).toBeCloseTo(extent.min.y + extent.size.y / 2, 6);
    expect(frame.hold).toEqual({ min: frame.min, max: frame.max });
  });

  it('ST06_AC2 the default tote wall\'s floor line spans X 0 to 91.5, not the braces\' wider boxes', () => {
    const { width } = dimensionLines(frameOf(wall.extent!));

    expect(Math.abs(width.from.x - 0)).toBeLessThanOrEqual(SIXTEENTH);
    expect(Math.abs(width.to.x - 91.5)).toBeLessThanOrEqual(SIXTEENTH);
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
  // A one-bay, five-row rack is the tallest and narrowest the plan makes, so its lines come closest to the edge.
  const oneBay: Extent = { ...wall.extent!, size: { x: 25, y: 84.5, z: 31.5 } };
  for (const [size, width, height, extent] of [
    ['phone', 375, 812, wall.extent!],
    ['phone turned sideways', 812, 375, wall.extent!],
    ['desktop', 1280, 800, wall.extent!],
    ['phone, one bay', 375, 812, oneBay],
  ] as const) {
    it(`ST06_AC3 the whole rack is inside the picture on a ${size} canvas, at any spin`, () => {
      const frame = frameOf(extent);
      const aspect = width / height;
      const camera = new THREE.PerspectiveCamera(FOV, aspect, 1, 4000);
      const lines = { width: { w: 0, h: 0 }, height: { w: 0, h: 0 }, depth: { w: 0, h: 0 } };
      const dist = fitDistance(frame, aspect, Math.atan(0.29), [0, Math.PI * 2], lines);
      camera.position.set(0, frame.centre.y + dist * Math.sin(Math.atan(0.29)), dist * Math.cos(Math.atan(0.29)));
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
        // and the dimension lines' ends (ST-09), which sit just outside the build
        for (const [name, line] of Object.entries(dimensionLines(frame))) {
          for (const end of [line.from, line.to]) {
            const onScreen = model.localToWorld(new THREE.Vector3(end.x, end.y, end.z)).project(camera);
            expect(Math.abs(onScreen.x), `${name} line x at spin ${spin}`).toBeLessThanOrEqual(1);
            expect(Math.abs(onScreen.y), `${name} line y at spin ${spin}`).toBeLessThanOrEqual(1);
          }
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
      centre: box.getCenter(new THREE.Vector3()),
      radius: box.getSize(new THREE.Vector3()).length() / 2,
    };
    expect(frame.min).toEqual({ x: box.min.x, y: box.min.y, z: box.min.z });
    expect(frame.max).toEqual({ x: box.max.x, y: box.max.y, z: box.max.z });
    expect(frame.centre).toEqual({ x: old.centre.x, y: old.centre.y, z: old.centre.z });
  });
});

describe('the fit rule', () => {
  const workbench = workbenchJson as unknown as ConfigureResponse;
  const tote = { w: 0.2, h: 0.05 }; // a label, roughly, on a phone
  const all = { width: tote, height: tote, depth: tote };

  it('CR20_AC6 a long low box fits 30% closer than the sphere did, and no closer than the inset allows', () => {
    const frame = frameOf({ ...wall.extent!, min: { x: 0, y: 0, z: 0 }, size: { x: 128, y: 37, z: 25 } });
    const { yaw, elevation } = startView(wall.defaultView);
    const aspect = 16 / 9;
    for (const range of [[yaw, yaw], [yaw - 0.85, yaw + 0.85]] as const) {
      const distance = fitDistance(frame, aspect, elevation, range);
      const worst = (d: number) =>
        Math.max(...Array.from({ length: 41 }, (_, i) => reach(frame, aspect, elevation, range[0] + ((range[1] - range[0]) * i) / 40, d)));
      if (range[0] === range[1]) expect(distance).toBeLessThanOrEqual(sphereDistance(frame, aspect) * 0.7);
      expect(worst(distance)).toBeLessThanOrEqual(1.001);
      expect(worst(distance * 0.99)).toBeGreaterThan(1);
    }
  });

  it('CR20_AC3 following the spin, every corner and label stays in the picture every 15 degrees', () => {
    for (const response of [wall, workbench]) {
      const frame = frameOf(response.extent!);
      const { elevation } = startView(response.defaultView);
      for (const aspect of [1, 375 / 812]) {
        for (let degrees = 0; degrees < 360; degrees += 15) {
          const yaw = (degrees * Math.PI) / 180;
          const distance = fitDistance(frame, aspect, elevation, [yaw, yaw], all);
          expect(reach(frame, aspect, elevation, yaw, distance, all), `${degrees} degrees`).toBeLessThanOrEqual(1.001);
        }
      }
    }
  });

  it('CR20_AC4 the hero is closer than the sphere rule and nothing leaves over its whole sway', () => {
    for (const response of [wall, workbench]) {
      const frame = frameOf(response.extent!);
      const { yaw, elevation } = startView(response.defaultView);
      const line = { width: tote };
      for (const aspect of [1.4, 1]) {
        const around = SWAY + TURN_LIMIT;
        const distance = fitDistance(frame, aspect, elevation, [yaw - around, yaw + around], line);
        expect(distance).toBeLessThan(sphereDistance(frame, aspect));
        for (const turn of [yaw - around, yaw, yaw + around]) {
          expect(reach(frame, aspect, elevation, turn, distance, line)).toBeLessThanOrEqual(1.001);
        }
      }
    }
  });
});

describe('dimension lines', () => {
  const length = (a: { x: number; y: number; z: number }, b: { x: number; y: number; z: number }) =>
    Math.hypot(a.x - b.x, a.y - b.y, a.z - b.z);

  it('ST09_AC1 the default rack gets width, height and depth lines spanning the extent', () => {
    const extent = wall.extent!;
    const { width, height, depth } = dimensionLines(frameOf(extent));

    expect(Math.abs(length(width.from, width.to) - extent.size.x)).toBeLessThan(0.01);
    expect(Math.abs(length(height.from, height.to) - extent.size.y)).toBeLessThan(0.01);
    expect(Math.abs(length(depth.from, depth.to) - extent.size.z)).toBeLessThan(0.01);
    expect([extent.widthText, extent.heightText, extent.depthText]).toEqual(['91 1/2"', '84 1/2"', '31 1/2"']);
  });

  it('ST09_AC1 the lines sit outside the front and right of the build, at a fixed gap, and the front is away from the wall', () => {
    const extent = wall.extent!;
    const right = extent.min.x + extent.size.x;
    const front = extent.min.z + extent.size.z; // Z points out of the wall, so the back bracing is at low Z
    const { width, height, depth } = dimensionLines(frameOf(extent));

    expect(width.from.z).toBeCloseTo(front + DIMENSION_GAP, 6); // along the floor at the front
    expect(width.from.y).toBeLessThan(1);
    expect(height.from.x).toBeCloseTo(right + DIMENSION_GAP, 6); // up the front-right corner
    expect(height.from.z).toBeCloseTo(front + DIMENSION_GAP, 6);
    expect(height.from.y).toBeLessThan(1);
    expect(height.to.y).toBeCloseTo(extent.min.y + extent.size.y, 6);
    expect(depth.from.x).toBeCloseTo(right + DIMENSION_GAP, 6); // along the floor at the right side
    expect(depth.from.z).toBeCloseTo(extent.min.z, 6);
    expect(depth.to.z).toBeCloseTo(front, 6);
  });

  it('ST09_AC3 the lines follow a new extent: the 5 x 5 build is wider and taller', () => {
    const next = (big as unknown as ConfigureResponse).extent!;
    const before = dimensionLines(frameOf(wall.extent!));
    const after = dimensionLines(frameOf(next));

    expect(Math.abs(length(after.width.from, after.width.to) - next.size.x)).toBeLessThan(0.01);
    expect(Math.abs(length(after.height.from, after.height.to) - next.size.y)).toBeLessThan(0.01);
    expect(length(after.width.from, after.width.to)).toBeGreaterThan(length(before.width.from, before.width.to));
  });
});
