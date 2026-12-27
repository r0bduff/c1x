/* The build steps' drawing: one camera and one set of parts per step, and the way from each to the next. Knows no plan. */
import * as THREE from 'three';
import type { ConfigureResponse, ToolFile } from '../api/models';
import { createModel } from './ink-model';
import { type Shot, type View, blend, createStage } from './ink-stage';
import { clamp, ease } from './ink-style';
import { stepPoses, vec } from './step-poses';

const STEP_MS = 1900;

/** A step's words on the drawing: a measurement's beside its middle, a pencil mark's at its end. */
export interface Label { text: string; x: number; y: number; side: 'above' | 'left' | 'right' }
export interface Tag { letter: string; x: number; y: number }

export interface StepSceneOptions {
  still: boolean;
  /** The part of the page a step's picture may fill, in pixels. */
  room: (step: number) => Pick<Shot, 'l' | 'r' | 't' | 'b'>;
  /** The drawing has come to rest on a step (null while it moves): where its letters and words go. */
  rest: (at: { tags: Tag[]; labels: Label[] } | null) => void;
  tool?: (id: string) => ToolFile | undefined;
}

export type StepScene = ReturnType<typeof createStepScene>;

export function createStepScene(host: HTMLElement, answer: ConfigureResponse, first: number, options: StepSceneOptions) {
  const poses = stepPoses(answer);
  const stage = createStage(host, () => refit());
  const model = createModel(stage, options.tool);
  model.set(poses.pieces.map((p) => p.part), answer.extent!);

  const lines = new THREE.LineSegments(
    stage.ink.own(new THREE.BufferGeometry()),
    stage.ink.own(new THREE.LineBasicMaterial({ color: stage.ink.mark, depthTest: false })),
  );
  lines.renderOrder = 9;
  lines.frustumCulled = false;
  model.rack.add(lines);

  let views: View[] = [];
  let [u, shown, lit, dirty] = [first, first, '', true];
  let move: { from: number; to: number; start?: number } | null = null;

  function refit(): void {
    views = poses.scenes.map(({ picture }, i) => {
      const room = model.room(picture.focus ?? answer.extent!);
      const v = vec(picture.view).normalize();
      return stage.fit([room], { ...options.room(i), az: Math.atan2(v.x, v.z), el: Math.asin(v.y) }, (room.k + room.f) / 2);
    });
    dirty = true;
  }

  /** The parts a letter means at this step: the ones the step is about, or else all of them. */
  const named = (letter: string) => {
    const all = model.pieces.filter((p) => p.obj.visible && p.part.letter === letter);
    const mine = all.filter((p) => poses.fresh[shown].has(p.part.id));
    return mine.length ? mine : all;
  };

  function tags(): Tag[] {
    const letters = [...new Set(model.pieces.filter((p) => poses.fresh[shown].has(p.part.id)).map((p) => p.part.letter))].filter((l) => !!l).sort() as string[];
    const out: Tag[] = [];
    for (const letter of letters) {
      const spots = named(letter).map((p) => ({ p, at: model.screen(p.obj.position) }));
      if (!spots.length) continue;
      const near = Math.min(...spots.map((s) => s.at[2]));
      const front = spots.filter((s) => s.at[2] < near + 1);
      const { p } = front[Math.floor(front.length / 2)];
      // On its middle, or a little along it when another letter is there.
      const half = p.part.length * 0.3;
      const step = (n: number) => model.screen(new THREE.Vector3().setComponent('xyz'.indexOf(p.along), n * half).applyQuaternion(p.obj.quaternion).add(p.obj.position));
      const at = [0, -1, 1].map(step).find(([x, y]) => out.every((o) => Math.hypot(o.x - x, o.y - y) > 40)) ?? step(0);
      out.push({ letter, x: at[0], y: at[1] });
    }
    return out;
  }

  function labels(): Label[] {
    return poses.scenes[shown].picture.marks.map((m): Label => {
      const [a, b] = [vec(m.from), vec(m.to)];
      const [x, y] = model.screen(m.measure ? a.clone().lerp(b, 0.5) : b);
      const upright = Math.abs(b.y - a.y) > Math.abs(b.x - a.x);
      return { text: m.text, x, y, side: !m.measure ? 'right' : upright ? 'left' : 'above' };
    });
  }

  function mark(): void {
    const at = poses.scenes[shown].picture.marks.flatMap((m) => {
      const [a, b] = [vec(m.from), vec(m.to)];
      const tick = Math.abs(b.y - a.y) > Math.abs(b.x - a.x) ? new THREE.Vector3(1, 0, 0) : new THREE.Vector3(0, 1.25, 0);
      return [a, b, ...(m.measure ? [a, b].flatMap((end) => [end.clone().sub(tick), end.clone().add(tick)]) : [])];
    });
    // A new buffer: three.js writes a shorter list over the old one and keeps its tail.
    lines.geometry.dispose();
    lines.geometry.deleteAttribute('position');
    lines.geometry.setFromPoints(at);
    lines.visible = at.length > 0;
  }

  function draw(): void {
    const i = Math.min(Math.floor(u), poses.count - 1);
    const t = u - i;
    const now = t > 0.12 ? i + 1 : i;
    const picked = lit && !move ? new Set(named(lit)) : null;
    for (const p of model.pieces) {
      model.place(p, poses.pose(p, u));
      p.paint(picked ? picked.has(p) : poses.glows[now] && poses.fresh[now].has(p.part.id));
    }
    model.shadow(poses.standing(u));
    lines.visible = !move && poses.scenes[shown].picture.marks.length > 0;
    stage.aim(t ? blend(views[i], views[i + 1], ease(clamp(t * 1.25))) : views[i]);
    stage.render();
  }

  function frame(time: number): void {
    if (move) {
      const k = clamp((time - (move.start ??= time)) / (STEP_MS * Math.abs(move.to - move.from)));
      u = k === 1 ? move.to : move.from + (move.to - move.from) * k;
      if (k === 1) {
        move = null;
        dirty = true;
      } else return draw();
    }
    if (!dirty) return;
    dirty = false;
    draw();
    options.rest({ tags: tags(), labels: labels() });
  }

  refit();
  mark();
  // Off the screen it draws nothing.
  const seen = new IntersectionObserver(([e]) => stage.loop(e.isIntersecting ? frame : null));
  seen.observe(host);

  return {
    /** Play to a step: one step plays through, a jump further plays only the last part. */
    go(to: number): void {
      shown = to;
      lit = '';
      mark();
      dirty = true;
      if (options.still || to === u) {
        u = to;
        move = null;
        return;
      }
      options.rest(null);
      if (Math.abs(to - u) > 1.5) u = to - Math.sign(to - u);
      move = { from: u, to };
    },
    /** Light the parts a letter names; '' puts them back. */
    light(letter: string): void {
      lit = letter;
      dirty = true;
    },
    refit,
    dispose(): void {
      seen.disconnect();
      stage.dispose();
    },
  };
}
