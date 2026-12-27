/* The build steps' drawing: one camera and one set of parts per step, and the way from each to the next. Knows no plan. */
import * as THREE from 'three';
import { LineMaterial } from 'three/addons/lines/LineMaterial.js';
import { LineSegments2 } from 'three/addons/lines/LineSegments2.js';
import { LineSegmentsGeometry } from 'three/addons/lines/LineSegmentsGeometry.js';
import type { ConfigureResponse, ToolFile } from '../api/models';
import { createModel } from './ink-model';
import { type Shot, type View, blend, createStage } from './ink-stage';
import { clamp, ease } from './ink-style';
import { stepPoses, vec } from './step-poses';


/** A step's words on the drawing: a measurement's beside its middle, a drawn line's at its end, bare words where they belong. */
export interface Label { text: string; x: number; y: number; side: 'above' | 'below' | 'left' | 'right' | 'on' }
export interface Tag { letter: string; x: number; y: number; small?: boolean }

export interface StepSceneOptions {
  still: boolean;
  /** The part of the page a step's picture may fill, in pixels. */
  room: (step: number) => Pick<Shot, 'l' | 'r' | 't' | 'b'>;
  /** The drawing has come to rest on a step (null while it moves): where its letters and words go. */
  rest: (at: { tags: Tag[]; labels: Label[] } | null) => void;
  /** A tool's file, once it is in: until then the tool isn't drawn. */
  tool: (id: string) => ToolFile | undefined;
  /** How long a step takes to go together. */
  ms?: number;
}

export type StepScene = ReturnType<typeof createStepScene>;

export function createStepScene(host: HTMLElement, answer: ConfigureResponse, first: number, options: StepSceneOptions) {
  const poses = stepPoses(answer);
  const stage = createStage(host, () => refit());
  const model = createModel(stage, options.tool);
  const build = () => model.set(poses.pieces.map((p) => p.part), answer.extent!);
  build();

  // Measurements are thin and black; what the builder draws, cuts or screws is thick and orange (Robert, 2026-12-27).
  const measures = new THREE.LineSegments(
    stage.ink.own(new THREE.BufferGeometry()),
    stage.ink.own(new THREE.LineBasicMaterial({ color: stage.ink.ink, depthTest: false })),
  );
  const strokes = new LineSegments2(new LineSegmentsGeometry(), stage.ink.own(new LineMaterial({ color: stage.ink.mark, linewidth: 4, depthTest: false })));
  const lines = new THREE.Group().add(measures, strokes);
  for (const o of [measures, strokes]) {
    o.renderOrder = 9;
    o.frustumCulled = false;
  }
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

  const ray = new THREE.Raycaster();
  ray.params.Line.threshold = 0;
  /** A point on a part's middle line: its middle, or `n` of the way to one end or the other. */
  const along = (p: (typeof model.pieces)[number], n: number) =>
    new THREE.Vector3().setComponent('xyz'.indexOf(p.along), (n * p.part.length) / 2).applyQuaternion(p.obj.quaternion).add(p.obj.position);
  /** Nothing stands between the page and that point of this part. */
  const inSight = (p: (typeof model.pieces)[number], n = 0) => {
    const from = stage.camera.position;
    ray.set(from, along(p, n).add(model.rack.position).sub(from).normalize());
    let hit: THREE.Object3D | null | undefined = ray.intersectObjects(model.pieces.filter((o) => o.obj.visible).map((o) => o.obj))[0]?.object;
    while (hit && hit !== p.obj) hit = hit.parent;
    return !!hit;
  };

  function tags(words: Label[]): Tag[] {
    const letters = [...new Set(model.pieces.filter((p) => poses.fresh[shown].has(p.part.id)).map((p) => p.part.letter))].filter((l) => !!l).sort() as string[];
    const out: Tag[] = [];
    // Parts laid out on a sheet each say which they are.
    const sheet = model.pieces.filter((p) => p.part.letter && poses.scenes[shown].props.has(p.part.id));
    if (sheet.length > letters.length) {
      for (const p of sheet) {
        const [x, y] = model.screen(p.obj.position);
        // Narrow strips side by side share one letter where there is no room for each.
        if (!out.some((o) => o.letter === p.part.letter && Math.hypot(o.x - x, o.y - y) < 20)) out.push({ letter: p.part.letter!, x, y, small: true });
      }
      return out;
    }
    for (const letter of letters) {
      const all = named(letter);
      const open = all.filter((p) => inSight(p));
      // Only an end of it shows.
      const end = open.length ? null : all.flatMap((p) => [-0.999, 0.999].map((n) => ({ p, n }))).find(({ p, n }) => inSight(p, n));
      if (end) {
        const [x, y] = model.screen(along(end.p, end.n));
        out.push({ letter, x, y });
        continue;
      }
      const spots = (open.length ? open : all).map((p) => ({ p, at: model.screen(p.obj.position) }));
      if (!spots.length) continue;
      const near = Math.min(...spots.map((s) => s.at[2]));
      const front = spots.filter((s) => s.at[2] < near + 1);
      const { p } = front[Math.floor(front.length / 2)];
      // On its middle, or a little along it when that is off the page or another letter or a measurement is there.
      const step = (n: number) => model.screen(along(p, n * 0.6));
      const { l, r } = options.room(shown);
      const room = ([x, y]: number[]) => (x < l || x > r ? -1 : Math.min(41, ...[...out, ...words].map((o) => Math.hypot(o.x - x, o.y - y))));
      const at = [0, -1, 1, -1.5, 1.5].map(step).reduce((best, next) => (room(best) < 40 && room(next) > room(best) + 1 ? next : best));
      out.push({ letter, x: at[0], y: at[1] });
    }
    return out;
  }

  function labels(): Label[] {
    return poses.scenes[shown].picture.marks.filter((m) => m.text).map((m): Label => {
      const [a, b] = [vec(m.from), vec(m.to)];
      const [x, y] = model.screen(m.measure ? a.clone().lerp(b, 0.5) : b);
      if (!m.measure) return { text: m.text, x, y, side: a.equals(b) ? 'on' : 'right' };
      // A measurement drawn upward has its words to the left, one drawn to the right has them above; drawn the other way, the other side.
      const [[ax, ay], [bx, by]] = [model.screen(a), model.screen(b)];
      return { text: m.text, x, y, side: Math.abs(by - ay) > Math.abs(bx - ax) ? (by < ay ? 'left' : 'right') : bx > ax ? 'above' : 'below' };
    });
  }

  function mark(): void {
    const { marks, view, focus } = poses.scenes[shown].picture;
    const { x, y, z } = (focus ?? answer.extent!).size;
    const tick = Math.min(1.2, Math.max(x, y, z) / 40);
    const thin = marks.filter((m) => m.measure || m.dashed).flatMap((m) => {
      const [a, b] = [vec(m.from), vec(m.to)];
      if (m.dashed) {
        const n = 2 * Math.ceil(a.distanceTo(b) / tick / 2) + 1;
        return Array.from({ length: n + 1 }, (_, i) => a.clone().lerp(b, i / n));
      }
      // Its two end ticks lie across it, as seen from this view.
      const across = b.clone().sub(a).cross(vec(view)).setLength(tick);
      return [a, b, ...[a, b].flatMap((end) => [end.clone().sub(across), end.clone().add(across)])];
    });
    const thick = marks.filter((m) => !m.measure && !m.dashed && !vec(m.from).equals(vec(m.to))).flatMap((m) => [m.from, m.to]).flatMap((p) => [p.x, p.y, p.z]);
    // A new buffer: three.js writes a shorter list over the old one and keeps its tail.
    measures.geometry.dispose();
    measures.geometry.deleteAttribute('position');
    measures.geometry.setFromPoints(thin);
    measures.visible = thin.length > 0;
    strokes.geometry.dispose();
    strokes.geometry = new LineSegmentsGeometry();
    if (thick.length) strokes.geometry.setPositions(thick);
    strokes.visible = thick.length > 0;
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
    const ground = poses.standing(u);
    model.shadow(ground.strength, ground);
    lines.visible = !move && poses.scenes[shown].picture.marks.length > 0;
    stage.aim(t ? blend(views[i], views[i + 1], ease(clamp(t * 1.25))) : views[i]);
    stage.render();
  }

  function frame(time: number): void {
    if (move) {
      const k = clamp((time - (move.start ??= time)) / ((options.ms ?? 1900) * (poses.turns[Math.ceil(Math.max(move.from, move.to))] ? 1.6 : 1) * Math.abs(move.to - move.from)));
      u = k === 1 ? move.to : move.from + (move.to - move.from) * k;
      if (k === 1) {
        move = null;
        dirty = true;
      } else return draw();
    }
    if (!dirty) return;
    dirty = false;
    draw();
    const words = labels();
    options.rest({ tags: tags(words), labels: words });
  }

  refit();
  mark();
  // Off the screen it draws nothing.
  const seen = new IntersectionObserver(([e]) => stage.loop(e.isIntersecting ? frame : null));
  seen.observe(host);

  return {
    /** Whether a step's picture reaches past its room to the left, as a close-up does: there the words need a page of their own. */
    crowded(step: number): boolean {
      stage.aim(views[step]);
      const edge = options.room(step).l - 40;
      // shortcut: a part that lies turned is measured as it finally stands; no close-up shows one.
      return poses.pieces.some((p) => {
        const at = poses.pose(p, step)?.pos;
        const { x, y, z } = p.part.size;
        return !!at && [-0.5, 0.5].some((a) => [-0.5, 0.5].some((b) => [-0.5, 0.5].some((c) => model.screen(at.clone().add(new THREE.Vector3(x * a, y * b, z * c)))[0] < edge)));
      });
    },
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
    /** The tools are in: draw them too. */
    redraw(): void {
      build();
      dirty = true;
    },
    dispose(): void {
      seen.disconnect();
      strokes.geometry.dispose();
      stage.dispose();
    },
  };
}
