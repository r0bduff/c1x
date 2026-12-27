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
