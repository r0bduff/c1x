import type { ConfigureResponse } from '../api/models';
import defaultJson from '../../testing/fixtures/drawn-default.json';
import { stepPoses } from './step-poses';

const build = defaultJson as unknown as ConfigureResponse;

it('PE40 each step shows what is built so far, a part the picture moves is elsewhere, and all are home at the end', () => {
  const poses = stepPoses(build);
  const at = (i: number) => poses.pieces.filter((p) => poses.pose(p, i));
  const { steps } = build;
  steps.forEach((s, i) => {
    const drawn = new Set(at(i).map((p) => p.part.id));
    const built = build.parts.filter((p) => p.role !== 'context' && p.step != null && p.step <= s.number);
    expect(built.filter((p) => !drawn.has(p.id)), s.title).toEqual([]);
    for (const move of s.picture!.moves) {
      if (!move.shift.x && !move.shift.y && !move.shift.z && !move.turn) continue;
      const p = poses.pieces.find((x) => x.part.id === move.partIds[0])!;
      expect(poses.pose(p, i)!.pos.distanceTo(p.home), s.title).toBeGreaterThan(0);
    }
  });
  for (const p of at(steps.length - 1)) expect(poses.pose(p, steps.length - 1)!.pos.distanceTo(p.home)).toBeCloseTo(0);
  // Orange is for a new kind of part joining the build, never for the cutting steps or a whole wall of loose parts.
  expect(steps.filter((_, i) => poses.glows[i]).map((s) => s.phase)).not.toContain('Cut');
  expect(poses.glows).toContain(true);
});

it('PE40 a part a picture hides slides off to its side, and is back at the next step without it', () => {
  const steps = structuredClone(build.steps);
  const last = steps.length - 1;
  const part = build.parts.find((p) => p.step === steps[0].number || (p.role !== 'context' && p.step != null && p.step < steps[last - 1].number))!;
  steps[last - 1].picture!.hides = [part.id];
  const poses = stepPoses({ ...build, steps });
  const piece = poses.pieces.find((p) => p.part.id === part.id)!;
  expect(poses.pose(piece, last - 1)).toBeNull();
  expect(Math.abs(poses.pose(piece, last - 1.4)!.pos.x - piece.home.x)).toBeGreaterThan(1);
  expect(poses.pose(piece, last)!.pos.distanceTo(piece.home)).toBeCloseTo(0);
});

it('PE40 between pages with nothing built yet, the old picture is gone before the new one comes in', () => {
  const poses = stepPoses(build);
  const loose = (i: number) => !poses.pieces.some((p) => p.part.step != null && p.part.step <= build.steps[i].number && poses.pose(p, i));
  const i = build.steps.findIndex((_, k) => k + 1 < poses.count && loose(k) && loose(k + 1));
  const only = (k: number, other: number) => poses.pieces.filter((p) => poses.pose(p, k) && !poses.pose(p, other));
  expect(only(i, i + 1).length + only(i + 1, i).length).toBeGreaterThan(0);
  for (const p of [...only(i, i + 1), ...only(i + 1, i)]) expect(poses.pose(p, i + 0.4), p.part.id).toBeNull();
});

/** A made-up step of the default build: these parts, drawn this way. */
const made = (number: number, picture: object) => {
  const step = build.steps[build.steps.length - 1];
  return { ...step, number, worksOn: [], picture: { ...step.picture!, moves: [], hides: [], props: [], marks: [], from: null, ...picture } };
};
const [one, two] = build.parts.filter((p) => p.role === 'cut');

it('PE40 what clears or moves goes first, and what is new comes in after it', () => {
  const [old, fresh] = [{ ...one, step: 1 }, { ...two, step: 2 }];
  const up = { partIds: [old.id], shift: { x: 0, y: 9, z: 0 }, turn: null, from: null };
  const poses = stepPoses({ parts: [old, fresh], steps: [made(1, { moves: [up] }), made(2, {})] });
  const [a, b] = [old, fresh].map((part) => poses.pieces.find((p) => p.part.id === part.id)!);
  expect(poses.pose(a, 0.5)!.pos.distanceTo(a.home)).toBeCloseTo(0);
  expect(poses.pose(b, 0.5)!.long).toBe(0);
  expect(poses.pose(b, 1)!.long).toBe(1);
});

it('PE40 the pieces of one thing keep their places in it all the way in', () => {
  const parts = [{ ...one, step: 1 }, ...build.parts.filter((p) => p.role === 'cut').slice(1, 4).map((p) => ({ ...p, step: 2, group: 'cabinet' }))];
  const poses = stepPoses({ parts, steps: [made(1, {}), made(2, { from: { x: 0, y: 0, z: 40 } })] });
  const [a, b] = poses.pieces.filter((p) => p.part.group);
  for (const u of [0.2, 0.5, 0.8, 1]) {
    const [at, by] = [poses.pose(a, u)!, poses.pose(b, u)!];
    expect(at.scale).toBeCloseTo(by.scale);
    expect(at.pos.distanceTo(by.pos)).toBeCloseTo(a.home.distanceTo(b.home) * at.scale);
  }
});

it('PE40 a part set down waits above its place while what goes under it slides in', () => {
  const [base, box] = [{ ...one, step: 1 }, { ...two, step: 2 }];
  const low = { partIds: [box.id], shift: { x: 0, y: -7, z: 0 }, turn: null, from: null };
  const poses = stepPoses({ parts: [base, box], steps: [made(1, {}), made(2, { moves: [low], hides: [base.id] }), made(3, {})] });
  const [under, over] = [base, box].map((part) => poses.pieces.find((p) => p.part.id === part.id)!);
  expect(poses.pose(over, 1.5)!.pos.y).toBeGreaterThan(over.home.y + 1);
  expect(Math.abs(poses.pose(under, 1.3)!.pos.x - under.home.x)).toBeGreaterThan(100);
  expect(poses.pose(under, 1.7)!.pos.distanceTo(under.home)).toBeCloseTo(0);
  expect(poses.pose(over, 2)!.pos.distanceTo(over.home)).toBeCloseTo(0);
});

it('PE40 a helper goes in before what is there moves onto it', () => {
  const sheet = { ...one, step: 1 };
  const dowel = { ...two, id: 'dowel', step: null };
  const up = (y: number) => [{ partIds: [sheet.id], shift: { x: 0, y, z: 0 }, turn: null, from: null }];
  const poses = stepPoses({ parts: [sheet], steps: [made(1, { moves: up(15) }), made(2, { moves: up(1), props: [dowel] })] });
  const [a, b] = [sheet.id, dowel.id].map((id) => poses.pieces.find((p) => p.part.id === id)!);
  expect(poses.pose(b, 0.5)!.long).toBe(1);
  expect(poses.pose(a, 0.5)!.pos.y).toBeCloseTo(a.home.y + 15);
  expect(poses.pose(a, 1)!.pos.y).toBeCloseTo(a.home.y + 1);
});
