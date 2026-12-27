// EP-Model-Viewer/CR-19: library tools and the new looks, on the API's own recorded test plan and tool files
// (EP-Plan-Engine CR-38). No screen: parts are built and measured.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';
import horse from '../../../../tests/Plans.Api.Tests/Fixtures/CR38/sawhorse.json';
import recorded from '../../../../tests/Plans.Api.Tests/Fixtures/CR38/tools-and-looks.json';
import arrow from '../../../../tests/Plans.Api.Tests/Fixtures/CR38/arrow-down.json';
import type { ConfigureResponse, Part, ToolFile } from '../api/models';
import { layoutDrawing } from '../drawing/drawing-layout';
import { stepCards } from '../pages/build/build-data';
import { ModelStage } from './model-stage';
import { buildPart, createLook } from './part-shapes';
import { ToolStore } from './tool-store';

const response = recorded as unknown as ConfigureResponse;
const files: Record<string, ToolFile> = { [horse.id]: horse as ToolFile, [arrow.id]: arrow as ToolFile };
const part = (id: string) => response.parts.find((p) => p.id === id)!;
/** A frame with a square hole through it, and a bar across its front. */
const block = {
  id: 'block', version: 1, name: 'Block', footprint: { width: 2, height: 6, depth: 8 }, pieces: [
    { id: 'frame', shape: 'profile', min: [0, 0, 0], size: [2, 6, 7], color: '#f47a3c',
      profile: { plane: 'zy', points: [[0, 0], [7, 0], [7, 6], [0, 6]], holes: [[[2, 2], [2, 4], [5, 4], [5, 2]]] } },
    { id: 'front', shape: 'box', min: [0, 0, 7], size: [2, 1, 1], color: '#2f3034' },
  ],
} as unknown as ToolFile;
const loaded = () => createLook((id) => files[id]);

type Surface = THREE.Mesh<THREE.BufferGeometry, THREE.MeshStandardMaterial>;
function meshes(of: THREE.Object3D): Surface[] {
  const found: Surface[] = [];
  of.traverse((o) => o instanceof THREE.Mesh && found.push(o as Surface));
  return found;
}
const colours = (of: THREE.Object3D) => meshes(of).map((m) => m.material.color.getHex());
const piece = (of: THREE.Object3D, name: string) => meshes(of).find((m) => m.name === name)!;
/** The box round the drawn meshes. */
function drawnBox(holder: THREE.Object3D): THREE.Box3 {
  holder.updateMatrixWorld(true);
  return meshes(holder).reduce((box, m) => box.union(new THREE.Box3().setFromObject(m, true)), new THREE.Box3());
}
const blank = (p: Part) => new THREE.Box3(
  new THREE.Vector3(p.min.x, p.min.y, p.min.z),
  new THREE.Vector3(p.min.x + p.size.x, p.min.y + p.size.y, p.min.z + p.size.z),
);
function expectBox(actual: THREE.Box3, expected: THREE.Box3) {
  for (const end of ['min', 'max'] as const) {
    for (const axis of ['x', 'y', 'z'] as const) expect(Math.abs(actual[end][axis] - expected[end][axis])).toBeLessThan(0.01);
  }
}

function store() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return { tools: TestBed.inject(ToolStore), http: TestBed.inject(HttpTestingController) };
}

it('CR19_AC1 two parts with one tool make one request and one geometry build', async () => {
  const { tools, http } = store();
  const both = Promise.all([tools.load(arrow.id), tools.load(arrow.id)]); // two viewers at once
  http.expectOne(`/api/v1/tools/${arrow.id}`).flush(arrow);
  await both;
  await tools.load(arrow.id); // and a later one
  http.verify();

  const look = createLook((id) => tools.get(id));
  const first = buildPart(part('arrow'), look);
  const second = buildPart({ ...part('arrow'), id: 'arrow-2' }, look);
  expect(look.shapes.size).toBe(1);
  expect(meshes(second).map((m) => m.geometry)).toEqual(meshes(first).map((m) => m.geometry));
  expect(piece(second, 'arrow').geometry).toBe(piece(first, 'arrow').geometry);
  expect(piece(second, 'arrow').material).toBe(piece(first, 'arrow').material);
});

it('CR19_AC2 a tool facing +x fills its blank, with its front at the high-X side', () => {
  const p: Part = { ...part('arrow'), tool: block.id, size: { x: 8, y: 6, z: 2 } };
  const holder = buildPart(p, createLook(() => block));
  expectBox(drawnBox(holder), blank(p));
  const centre = new THREE.Box3().setFromObject(piece(holder, 'front'), true).getCenter(new THREE.Vector3());
  expect(centre.x).toBeGreaterThan(p.min.x + p.size.x * 0.8);
});

it('CR19_AC2 every facing puts both turned models inside their blanks', () => {
  for (const id of ['horse', 'arrow']) {
    const file = files[part(id).tool!];
    const { width, height, depth } = file.footprint;
    for (const facing of ['+z', '-z', '+x', '-x'] as const) {
      const turned = facing.endsWith('x');
      const p: Part = { ...part(id), facing, size: { x: turned ? depth : width, y: height, z: turned ? width : depth } };
      const box = drawnBox(buildPart(p, loaded()));
      expect(blank(p).expandByScalar(0.01).containsBox(box), `${id} ${facing}`).toBe(true);
    }
  }
});

it('CR19_AC3 a hole in a profile is open', () => {
  const p: Part = { ...part('horse'), tool: block.id, size: { x: 2, y: 6, z: 8 } };
  const holder = buildPart(p, createLook(() => block));
  holder.updateMatrixWorld(true);
  // Across the extrusion (X), from each side; facing +z, so tool space is the blank's own.
  const through = (z: number, y: number, from: 1 | -1) => new THREE.Raycaster(
    new THREE.Vector3(p.min.x + p.size.x / 2 + from * 40, p.min.y + y, p.min.z + z),
    new THREE.Vector3(-from, 0, 0),
  ).intersectObject(piece(holder, 'frame'), false);
  for (const from of [1, -1] as const) {
    expect(through(3, 3, from)).toHaveLength(0);
    expect(through(1, 1, from).length).toBeGreaterThan(0); // the frame itself, faces outward
  }
});

it('CR19_AC4 the step player draws a new tool all in orange, and in its own colours at the next step', () => {
  const look = loaded();
  const parts = [part('horse'), { ...part('arrow'), step: 2 }];
  const steps = [1, 2].map((number) => ({ ...response.steps[0], number, caption: 'Place it' }));
  const cards = stepCards({ ...response, parts, steps }).steps;
  const horseAt = (i: number) => buildPart(cards[i].still.find((p) => p.id === 'horse')!, look);

  expect(new Set(meshes(horseAt(0)).map((m) => m.material))).toEqual(new Set([look.body['reference-accent']]));
  expect(colours(horseAt(1))).toEqual(horse.pieces.map((x) => new THREE.Color(x.color).getHex()));
});

it('CR19_AC4 Watch it build lights every mesh of the tool in its step, even one that arrives mid-step', () => {
  let arrivedYet = false;
  const look = createLook((id) => (arrivedYet ? files[id] : undefined));
  const model = new THREE.Group();
  const stage = new ModelStage(model, look, false);
  const parts = [part('horse'), { ...part('arrow'), step: 2 }];
  stage.setParts(parts, response.extent, 0);
  let ms = 0;
  const run = (seconds: number) => {
    for (const end = ms + seconds * 1000; ms < end;) stage.tick((ms += 1000 / 60));
  };
  run(3);
  stage.watch([1, 2].map((number) => ({ ...response.steps[0], number })), ms);
  const lit = () => meshes(stage.holderOf('horse')!).map((m) => m.material.emissiveIntensity > 0 && m.material.emissive.getHex() !== 0);

  run(0.6); // step 1 under way, still the box
  expect(lit()).toEqual([true]);
  arrivedYet = true;
  run(0.1);
  expect(lit()).toHaveLength(horse.pieces.length);
  expect(lit().every(Boolean)).toBe(true);
  run(1.2); // step 2
  expect(lit().some(Boolean)).toBe(false);
  expect(colours(stage.holderOf('horse')!)).toEqual(horse.pieces.map((x) => new THREE.Color(x.color).getHex()));
});

it('CR19_AC5 a failed request leaves the footprint box, the rest still draws, and a later build asks again', async () => {
  const { tools, http } = store();
  const failing = tools.load(horse.id);
  http.expectOne(`/api/v1/tools/${horse.id}`).flush('no', { status: 500, statusText: 'Server Error' });
  await failing;

  const look = createLook((id) => tools.get(id));
  const model = new THREE.Group();
  const stage = new ModelStage(model, look, true);
  stage.setParts(response.parts, response.extent, 0);
  stage.tick(16);
  const holder = stage.holderOf('horse')!;
  const [box, ...more] = meshes(holder);
  expect(more).toHaveLength(0);
  expect(box.material).toBe(look.body['reference-body']);
  expectBox(drawnBox(holder), blank(part('horse')));
  expect(meshes(model).length).toBeGreaterThanOrEqual(response.parts.length);

  void tools.load(horse.id);
  http.expectOne(`/api/v1/tools/${horse.id}`).flush(horse);
});

it('CR19_AC6 the new looks draw in their colours', () => {
  const look = loaded();
  const colour = (p: Part) => colours(buildPart(p, look))[0];
  expect(colour(part('mdf'))).toBe(0xb39672);
  expect(colour(part('laminate'))).toBe(0x2b2d31);
  expect(colour(part('bright-metal'))).toBe(0xc3c6ca);
  expect(colour(part('metal'))).toBe(0x8a8c90);
  // Only a reference part (or hardware) wears metal; a cut one still falls back to wood.
  expect(colour({ ...part('metal'), role: 'cut' })).toBe(colour({ ...part('metal'), appearance: 'lumber' }));
});

it('CR19_AC6 the flat drawing paints mdf and laminate as sheet goods and a tool as a reference box', () => {
  const view = { key: 'front', title: 'Front', direction: 'front', showReference: true, heightMarks: null };
  const drawing = layoutDrawing(response.parts, view as never, response.extent, 600)!;
  const paint = (id: string) => drawing.shapes.find((s) => s.id === id)!.paint;
  expect([paint('mdf'), paint('laminate'), paint('horse'), paint('arrow')]).toEqual(['sheet', 'sheet', 'reference', 'reference']);
  const xs = drawing.shapes.find((s) => s.id === 'arrow')!.points.map(([x]) => x);
  expect((Math.max(...xs) - Math.min(...xs)) / drawing.scale).toBeCloseTo(part('arrow').size.x);
});

it('DF009 a tool has no outline once its file is in, and MDF gives way to the laminate on it', () => {
  const look = loaded();
  for (const id of ['horse', 'arrow']) {
    const lines: THREE.Object3D[] = [];
    buildPart(part(id), look).traverse((o) => o instanceof THREE.LineSegments && lines.push(o));
    expect(lines).toEqual([]);
  }
  const mdf = look.body['mdf'];
  expect([mdf.polygonOffset, mdf.polygonOffsetFactor > 0, mdf.polygonOffsetUnits > 0]).toEqual([true, true, true]);
  expect(look.body['laminate'].polygonOffset).toBe(false);
});
