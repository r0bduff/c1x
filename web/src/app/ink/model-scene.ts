/* A whole build on the drafting paper: the plan page's big model, its front view with measurements, and the parts pulled
   apart. Turned by a drag, zoomed by the wheel, a pinch or buttons. Knows no plan. */
import * as THREE from 'three';
import type { ConfigureResponse, Extent, ToolFile } from '../api/models';
import { createModel, type Piece } from './ink-model';
import { HUNG, type Shot, type View, blend, createStage } from './ink-stage';
import { clamp } from './ink-style';

type Side = 'above' | 'below' | 'left' | 'right';
/** Words or a part letter on the drawing, in pixels. */
export interface Place { key: string; text: string; x: number; y: number; side: Side; letter: boolean }
/** `size`: the model with its width and height. `front`: seen flat, with every height mark. `apart`: pulled apart, with letters. */
export type Kind = 'size' | 'front' | 'apart';

export interface ModelSceneOptions {
  kind: Kind;
  still: boolean;
  /** A tool's file, once it is in: until then the tool isn't drawn. */
  tool: (id: string) => ToolFile | undefined;
  /** The part of the page the build may fill, in pixels. */
  room: () => Pick<Shot, 'l' | 'r' | 't' | 'b'>;
  /** After every picture: where its words go, how far in it is zoomed and whether it was turned or zoomed. */
  drawn: (at: { places: Place[]; zoom: number; moved: boolean }) => void;
}

export type ModelScene = ReturnType<typeof createModelScene>;

const VIEWS: Record<Kind, { az: number; el: number }> = { size: { az: 0.62, el: 0.3 }, front: { az: 0, el: 0 }, apart: { az: 0.78, el: 0.36 } };
const MIN_ZOOM = 0.5;
const MAX_ZOOM = 4;

export function createModelScene(host: HTMLElement, options: ModelSceneOptions) {
  const { kind, still } = options;
  const home = VIEWS[kind];
  const stage = createStage(host, () => fit(true));
  const model = createModel(stage, options.tool);
  const lines = new THREE.LineSegments(
    stage.ink.own(new THREE.BufferGeometry()),
    stage.ink.own(new THREE.LineBasicMaterial({ color: stage.ink.ink })),
  );
  lines.frustumCulled = false;
  model.rack.add(lines);

  let answer: ConfigureResponse | undefined;
  let box: Extent;
  let heights: { y: number; text: string }[] = [];
  let spots: { letter: string; piece: Piece; along: number }[] = [];
  let [cam, goal]: (View | undefined)[] = [];
  let { az, el } = home;
  let [apart, apartGoal] = kind === 'apart' ? [1, 1] : [0, 0];
  let [dirty, last, hidden] = [true, 0, false];
  const zoom = { m: 1, x: 0, y: 0 };
  const zoomGoal = { ...zoom };

  const exploded = ({ part, home: at }: Piece, t: number) =>
    part.explode ? at.clone().add(new THREE.Vector3(part.explode.x, part.explode.y, part.explode.z).multiplyScalar(t)) : at;

  function fit(now = false): void {
    if (!answer) return;
    let room = model.room(box);
    if (apartGoal) {
      const reach = new THREE.Box3();
      for (const p of model.pieces) {
        const { min, size, explode } = p.part;
        const low = new THREE.Vector3(min.x + (explode?.x ?? 0), min.y + (explode?.y ?? 0), min.z + (explode?.z ?? 0));
        reach.expandByPoint(low).expandByPoint(low.clone().add(new THREE.Vector3(size.x, size.y, size.z)));
      }
      room = model.room({ min: reach.min, size: reach.getSize(new THREE.Vector3()) });
    }
    const see = (turn: number) => stage.fit([room], { ...options.room(), az: turn, el: home.el }, (room.k + room.f) / 2);
    goal = see(home.az);
    // The pulled apart drawing keeps one size all the way round.
    if (kind === 'apart') for (const turn of [0, 0.4, 1.2, 1.57]) goal.d = Math.max(goal.d, see(turn).d);
    if (now || !cam || still) cam = goal;
    dirty = true;
  }

  /** One letter for each kind of part, on the one furthest to the front and right, moved along it off another letter. */
  function letters(): void {
    const best = new Map<string, Piece>();
    const near = (p: Piece) => exploded(p, 1).x + exploded(p, 1).z * 2;
    for (const p of model.pieces) {
      if (p.part.role === 'cut' && p.part.letter && (!best.has(p.part.letter) || near(p) > near(best.get(p.part.letter)!))) best.set(p.part.letter, p);
    }
    spots = [];
    stage.aim({ ...cam!, az, el });
    const taken: number[][] = [];
    for (const [letter, piece] of [...best].sort()) {
      const try_ = [0, -0.28, 0.28].map((along) => ({ along, at: model.screen(spot(piece, along)) }));
      const free = try_.find(({ at: [x, y] }) => taken.every(([a, b]) => Math.hypot(a - x, b - y) > 38)) ?? try_[0];
      taken.push(free.at);
      spots.push({ letter, piece, along: free.along });
    }
  }
  const spot = (p: Piece, along: number) =>
    new THREE.Vector3().setComponent('xyz'.indexOf(p.along), along * p.part.length).applyQuaternion(p.turn).add(exploded(p, 1));

  /** The measurements at this view: their lines, and where their words go. */
  function measure(px: number): Place[] {
    const { min, size, widthText, top } = box;
    const heightText = top?.text ?? box.heightText;
    const [l, r, b, t, f] = [min.x, min.x + size.x, top?.foot ?? min.y, top?.y ?? min.y + size.y, min.z + size.z];
    const at: THREE.Vector3[] = [];
    const v = (x: number, y: number, z: number) => new THREE.Vector3(x, y, z);
    const words: Place[] = [];
    const word = (key: string, text: string, where: THREE.Vector3, side: Side) => {
      const [x, y] = model.screen(where);
      words.push({ key, text, x, y, side, letter: false });
    };
    if (kind === 'front') {
      const [o, k, z] = [20 * px, 6 * px, f + 1];
      const w = b > HUNG ? t + o : b - o; // over a build that hangs, clear of what hangs under it
      at.push(v(l, w, z), v(r, w, z), v(l, w - k, z), v(l, w + k, z), v(r, w - k, z), v(r, w + k, z));
      at.push(v(r + o, b, z), v(r + o, t, z), v(r + o - k, b, z), v(r + o + k, b, z), v(r + o - k, t, z), v(r + o + k, t, z));
      word('w', widthText, v((l + r) / 2, w, z), b > HUNG ? 'above' : 'below');
      word('h', heightText, v(r + o, (b + t) / 2, z), 'right');
      for (const { y, text } of heights) {
        at.push(v(l - o * 0.9, y, z), v(l + 1.5, y, z));
        word(`m${y}`, text, v(l - o, y, z), 'left');
      }
    } else if (kind === 'size' && !apart && Math.cos(az) > 0.25 && el < 0.9) {
      const [z, side] = [f + 8, Math.sin(az) >= 0 ? -1 : 1]; // the height stands on the side you can see past
      const x = side < 0 ? l - 7 : r + 7;
      // The width: on the floor, or over a build that hangs.
      if (b > HUNG) {
        at.push(v(l, t + 4, f), v(r, t + 4, f), v(l, t + 2.5, f), v(l, t + 5.5, f), v(r, t + 2.5, f), v(r, t + 5.5, f));
        word('w', widthText, v((l + r) / 2, t + 5, f), 'above');
      } else {
        at.push(v(l, 0, z), v(r, 0, z), v(l, 0, z - 3), v(l, 0, z + 3), v(r, 0, z - 3), v(r, 0, z + 3));
        word('w', widthText, v((l + r) / 2, 0, f + 11), 'below');
      }
      at.push(v(x, b, f), v(x, t, f), v(x - 2.5, b, f), v(x + 2.5, b, f), v(x - 2.5, t, f), v(x + 2.5, t, f));
      word('h', heightText, v(x + side * 2, (b + t) / 2, f), side < 0 ? 'left' : 'right');
    }
    lines.visible = at.length > 0;
    lines.geometry.dispose();
    lines.geometry.deleteAttribute('position');
    lines.geometry.setFromPoints(at);
    return words;
  }

  function draw(): void {
    for (const p of model.pieces) model.place(p, { pos: exploded(p, apart), turn: p.turn, scale: 1, long: 1 });
    model.shadow(kind === 'size' ? 1 - clamp(apart * 6) : 0);
    const seen = { ...cam!, az, el, d: cam!.d / zoom.m, ox: cam!.ox - zoom.x, oy: cam!.oy - zoom.y };
    stage.aim(seen);
    const places = measure(1 / stage.ppi(seen));
    for (const { letter, piece, along } of kind === 'apart' ? spots : []) {
      const [x, y] = model.screen(spot(piece, along));
      places.push({ key: letter, text: letter, x, y, side: 'above', letter: true });
    }
    stage.render();
    options.drawn({
      places, zoom: zoomGoal.m,
      moved: Math.abs(az - home.az) > 0.01 || Math.abs(el - home.el) > 0.01 || Math.abs(zoomGoal.m - 1) > 0.01,
    });
  }

  function frame(time: number): void {
    const dt = Math.min(0.05, (time - last) / 1000);
    last = time;
    if (!cam || !goal || hidden) return;
    const near = (speed: number) => (still ? 1 : 1 - Math.exp(-dt * speed));
    if (cam !== goal) {
      cam = blend(cam, goal, near(22));
      if (Math.abs(cam.d - goal.d) < 0.5 && Math.abs(cam.ox - goal.ox) + Math.abs(cam.oy - goal.oy) < 0.3) cam = goal;
      dirty = true;
    }
    if (apart !== apartGoal) {
      apart = Math.abs(apartGoal - apart) < 0.002 ? apartGoal : apart + (apartGoal - apart) * near(7);
      dirty = true;
    }
    for (const k of ['m', 'x', 'y'] as const) {
      if (zoom[k] === zoomGoal[k]) continue;
      zoom[k] = Math.abs(zoomGoal[k] - zoom[k]) < (k === 'm' ? 0.002 : 0.3) ? zoomGoal[k] : zoom[k] + (zoomGoal[k] - zoom[k]) * near(14);
      dirty = true;
    }
    if (!dirty) return;
    dirty = false;
    draw();
  }

  /** Zooms toward a point of the page, or the middle of the build. */
  function zoomTo(to: number, at?: [number, number]): void {
    if (!cam) return;
    const m = clamp(to, MIN_ZOOM, MAX_ZOOM);
    const k = m / zoomGoal.m;
    const { w, h } = stage.size;
    const [cx, cy] = [w / 2 - cam.ox, h / 2 - cam.oy];
    const [mx, my] = at ?? [cx, cy];
    const room = Math.max(0, m - 1);
    zoomGoal.x = clamp(mx - cx + (zoomGoal.x - (mx - cx)) * k, (-room * w) / 2, (room * w) / 2);
    zoomGoal.y = clamp(my - cy + (zoomGoal.y - (my - cy)) * k, (-room * h) / 2, (room * h) / 2);
    zoomGoal.m = m;
    dirty = true;
  }
  function reset(): void {
    ({ az, el } = home);
    Object.assign(zoomGoal, { m: 1, x: 0, y: 0 });
    dirty = true;
  }

  const stop = kind === 'front' ? () => {} : gestures();
  function gestures(): () => void {
    const off = new AbortController();
    const on = <K extends keyof HTMLElementEventMap>(name: K, act: (e: HTMLElementEventMap[K]) => void, passive = true) =>
      host.addEventListener(name, act, { passive, signal: off.signal });
    let drag: [number, number] | null = null;
    let pinch: { d: number; x: number; y: number } | null = null;
    let held = 0;
    const tilt = (by: number) => (el = clamp(el + by * 0.006, 0.02, 1.35));
    on('pointerdown', (e) => {
      drag = [e.clientX, e.clientY];
      host.setPointerCapture(e.pointerId);
    });
    on('pointermove', (e) => {
      if (!drag || pinch) return;
      az -= (e.clientX - drag[0]) * 0.008;
      if (e.pointerType === 'mouse') tilt(e.clientY - drag[1]); // one finger up or down scrolls the page
      drag = [e.clientX, e.clientY];
      dirty = true;
    });
    for (const name of ['pointerup', 'pointercancel'] as const) on(name, () => (drag = null));
    on('dblclick', reset);
    if (kind !== 'size') return () => off.abort();

    // The wheel zooms in from the top of the page and back out to the full view; from there it scrolls the page, so nobody gets stuck.
    on('wheel', (e) => {
      if (e.shiftKey || (!e.ctrlKey && scrollY > 4)) return;
      const by = Math.exp(-clamp(e.deltaY * (e.deltaMode ? 33 : 1), -120, 120) * (e.ctrlKey ? 0.01 : 0.0011));
      if (by < 1 && zoomGoal.m <= 1 && !e.ctrlKey) {
        if (e.timeStamp - held < 260) {
          held = e.timeStamp;
          e.preventDefault();
        }
        return;
      }
      e.preventDefault();
      held = e.timeStamp;
      const box = host.getBoundingClientRect();
      zoomTo(by < 1 && !e.ctrlKey ? Math.max(1, zoomGoal.m * by) : zoomGoal.m * by, [e.clientX - box.left, e.clientY - box.top]);
    }, false);
    // Two fingers: apart or together zooms, up or down tilts.
    const two = ({ touches: [a, b] }: TouchEvent) => {
      const box = host.getBoundingClientRect();
      return { d: Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY), x: (a.clientX + b.clientX) / 2 - box.left, y: (a.clientY + b.clientY) / 2 - box.top };
    };
    on('touchstart', (e) => {
      if (e.touches.length !== 2) return;
      e.preventDefault();
      pinch = two(e);
      drag = null;
    }, false);
    on('touchmove', (e) => {
      if (!pinch || e.touches.length !== 2) return;
      e.preventDefault();
      const now = two(e);
      tilt(now.y - pinch.y);
      zoomTo((zoomGoal.m * now.d) / Math.max(1, pinch.d), [now.x, now.y]);
      pinch = now;
    }, false);
    for (const name of ['touchend', 'touchcancel'] as const) on(name, (e) => { if (e.touches.length < 2) pinch = null; });
    return () => off.abort();
  }

  const seen = new IntersectionObserver(([e]) => stage.loop(e.isIntersecting ? frame : null));
  seen.observe(host);

  return {
    /** The build to draw, and the heights the front view marks. */
    set(next: ConfigureResponse, marks: { y: number; text: string }[]): void {
      const first = !answer;
      answer = next;
      heights = marks;
      box = next.extent!;
      let parts = next.parts.filter((p) => p.role !== 'context');
      // Pulled apart shows only what you cut: the things the build holds hide the parts it is about.
      if (kind === 'apart') parts = parts.filter((p) => p.role === 'cut');
      model.set(parts, box);
      fit(first);
      if (kind === 'apart') letters();
    },
    apart(yes: boolean): void {
      apartGoal = yes ? 1 : 0;
      if (still) apart = apartGoal;
      fit();
    },
    zoomBy: (k: number) => zoomTo(zoomGoal.m * k),
    reset,
    refit: () => fit(true),
    /** Out of the way while the build steps play in the same place. */
    hide(yes: boolean): void {
      hidden = yes;
      stage.renderer.domElement.style.display = yes ? 'none' : 'block';
      dirty = true;
    },
    dispose(): void {
      stop();
      seen.disconnect();
      stage.dispose();
    },
  };
}
