/*
 * Home's drawing: one tote wall that the page's scroll changes, takes apart and puts back, then every plan along the same
 * wall. The words are the page's; this moves them. `story.ts` says where the parts are, `plan-loop.ts` how the plans slide.
 */
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import type { Part, ToolFile } from '../../api/models';
import { drawPlan, type InkPlan } from '../../ink/ink-plan';
import { BACK, type Room, type Shot, type View, blend, createStage } from '../../ink/ink-stage';
import { bare, clamp, clippedBoard, ease, lerp } from '../../ink/ink-style';
import { type Kind, type Spot, drawPiece, kindOf, toteWall } from '../../ink/tote-pieces';
import { PlanLoop } from './plan-loop';
import { MIDDLE, layFlat, poseOf, span, wallAt } from './story';

/** Screens of scroll: the story, then the step back to all the plans. */
export const STORY = 7.2;
export const STEP_BACK = 1;
/** Where the down arrow stops, in screens. */
const SLIDES = [0, 2.42, 4.55, 7.12];

export interface ShelfBuild { parts: Part[]; tool: (id: string) => ToolFile | undefined }

export interface HomeSceneOptions {
  root: HTMLElement;
  /** The tote wall's two sizes, first and second. */
  walls: [Part[], Part[]];
  /** The last slide with every plan is part of the page. */
  shelf: boolean;
  /** Reduced motion: the drawing follows the scroll and nothing moves by itself. */
  still: boolean;
  /** The reader is far enough down that the other plans are worth loading. Called once. */
  near: () => void;
  /** The plan in the middle of the last slide, by its place in the list. */
  name: (index: number) => void;
}

/** Inches to the nearest 1/16, as the drawing writes them: 91 1/2″. */
export function inches(value: number): string {
  const all = Math.round(value * 16);
  let [top, under] = [all % 16, 16];
  while (top && top % 2 === 0) [top, under] = [top / 2, under / 2];
  const whole = Math.floor(all / 16);
  return `${[whole || !top ? whole : '', top ? `${top}/${under}` : ''].filter((x) => x !== '').join(' ')}″`;
}

interface Item { id: string; kind: Kind; a?: Spot; b?: Spot; obj: THREE.Group; sizes?: [THREE.Group, THREE.Group] }
interface Hung { plan: InkPlan; group: THREE.Group; shade: ReturnType<ReturnType<typeof createStage>['shadow']> }

export function createHomeScene({ root, walls: [first, second], shelf, still, near, name }: HomeSceneOptions) {
  const $ = <T extends HTMLElement = HTMLElement>(s: string) => root.querySelector<T>(s)!;
  const [scroller, sticky, flood, next, free, shelfEl, shelfWords, dimW, dimH] =
    ['.scroller', '.sticky', '.flood', '.next', '.free', '.shelf', '.shelf p', '.dim-w', '.dim-h'].map((s) => $(s));
  const chapters = [...root.querySelectorAll<HTMLElement>('.chapter')];
  const notes = [...root.querySelectorAll<HTMLElement>('.note')];
  const html = document.documentElement;
  const over = new AbortController(); // every listener goes with the scene
  const on = { signal: over.signal };

  const [A, B] = [toteWall(first), toteWall(second)];
  let dirty = true;
  let distance = 0; // the camera's, kept from frame to frame so each only corrects it
  let plan: Layout | null = null; // the last slide, worked out again when the window changes
  const stage = createStage($('.canvas'), () => remeasure());
  const { ink, scene, camera, size: page } = stage;
  let tall = page.w / page.h < 0.85;
  let flat = layFlat(B, tall);
  function remeasure() {
    tall = page.w / page.h < 0.85;
    flat = layFlat(B, tall);
    distance = 0;
    plan = null;
    dirty = true;
  }

  // ---- the tote wall ----
  const rack = new THREE.Group();
  const loose = new THREE.Group();
  const floor = stage.shadow(rack);
  scene.add(rack.add(loose));
  const items = [...new Set([...A.spots.keys(), ...B.spots.keys()])].map((id, n): Item => {
    const [a, b, kind] = [A.spots.get(id), B.spots.get(id), kindOf(id)];
    // A brace is cut for its size, so there are two of each, and the page shows the nearer one.
    const sizes = kind === 'brace' && a && b
      ? ([a, b].map((s) => ink.board(s.size, n % 7, clippedBoard(s.part, s.size))) as [THREE.Group, THREE.Group]) : undefined;
    const obj = sizes ? new THREE.Group().add(...sizes) : drawPiece(ink, (b ?? a)!, n % 7);
    loose.add(obj);
    return { id, kind, a, b, obj, sizes };
  });
  const dims = new THREE.LineSegments(ink.own(new THREE.BufferGeometry()), ink.thin);
  dims.frustumCulled = false;
  scene.add(dims);

  // The finished wall as a few big pieces: hundreds of draws become about ten, which keeps the last slide smooth on a phone.
  let whole: THREE.Group | null = null;
  function bake() {
    const groups = new Map<string, { like: THREE.Mesh | THREE.LineSegments; list: THREE.BufferGeometry[] }>();
    for (const { b, obj, sizes } of items) {
      if (!b) continue;
      const at = new THREE.Matrix4().compose(b.home, new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 0, 1), b.lean), new THREE.Vector3(1, 1, 1));
      for (const child of (sizes?.[1] ?? obj).children as (THREE.Mesh | THREE.LineSegments)[]) {
        const material = child.material as THREE.MeshToonMaterial;
        const keep = material as THREE.Material === ink.heavy ? ['position', 'push']
          : child instanceof THREE.LineSegments ? ['position'] : ['position', 'normal', material.vertexColors ? 'color' : 'uv'];
        const g = bare(child.geometry, keep).applyMatrix4(at);
        (g.attributes['push'] as THREE.BufferAttribute | undefined)?.applyMatrix3(new THREE.Matrix3().setFromMatrix4(at));
        const key = `${material.uuid}|${child.type}`;
        if (!groups.has(key)) groups.set(key, { like: child, list: [] });
        groups.get(key)!.list.push(g);
      }
    }
    const out = new THREE.Group();
    for (const { like, list } of groups.values()) {
      const geometry = ink.own(mergeGeometries(list));
      const merged = like instanceof THREE.LineSegments ? new THREE.LineSegments(geometry, like.material) : new THREE.Mesh(geometry, like.material);
      merged.castShadow = like.castShadow;
      merged.receiveShadow = like.receiveShadow;
      merged.frustumCulled = false;
      out.add(merged);
    }
    out.visible = false;
    rack.add(out);
    return out;
  }

  // ---- words on the drawing ----
  const laid: Record<Kind, [string, string]> = (() => {
    const of = (kind: Kind) => [...B.spots.values()].filter((s) => kindOf(s.part.id) === kind);
    const word = (kind: Kind, long?: string): [string, string] => [`${of(kind).length} ${kind}s`, long ?? inches(of(kind)[0]?.part.length ?? 0)];
    return { stringer: word('stringer'), brace: word('brace'), upright: word('upright'), rail: word('rail'), tote: word('tote', '27 gallon') };
  })();
  for (const note of notes) {
    const [count, long] = laid[note.dataset['kind'] as Kind];
    note.firstElementChild!.textContent = count;
    note.lastElementChild!.textContent = long;
  }
  const moveTo = (e: HTMLElement, [x, y]: [number, number], more = '') => (e.style.transform = `translate(${x}px, ${y}px) ${more}`);

  // ---- where to look from ----
  /** Each stop's turn, tilt and the place on the page the model has to stay inside. */
  function shots(): Shot[] {
    const { w, h } = page;
    const under = (i: number, sel: string) => {
      const e = chapters[i].querySelector<HTMLElement>(sel)!;
      return chapters[i].offsetTop + e.offsetTop + e.offsetHeight + 16;
    };
    return tall ? [
      { az: 0.6, el: 0.3, l: 22, t: Math.max(h * 0.4, under(0, 'p')), r: w - 22, b: h - 116 },
      { az: 0.34, el: 0.16, l: 88, t: h * 0.33, r: w - 22, b: h * 0.76 },
      { az: 0, el: 0, l: 18, t: h * 0.265, r: w - 18, b: h - 72 },
      { az: -0.6, el: 0.3, l: 22, t: Math.max(h * 0.4, under(3, '.btn')), r: w - 22, b: h - 96 },
    ] : [
      { az: 0.62, el: 0.3, l: w * 0.505, t: 104, r: w * 0.965, b: h - 36 },
      { az: 0.36, el: 0.15, l: w * 0.22, t: h * (h < 500 ? 0.24 : 0.35), r: w * 0.94, b: h - Math.min(142, h * 0.25) },
      { az: 0, el: 0, l: w * 0.07, t: 62, r: w * 0.93, b: h - 78 },
      { az: -0.6, el: 0.28, l: w * 0.04, t: Math.max(h * 0.14, 120), r: w * 0.5, b: h - 78 },
    ];
  }
  const corner = new THREE.Vector3();
  /** What the parts cover on the page right now, in pixels. */
  function covered() {
    const out = { l: Infinity, t: Infinity, r: -Infinity, b: -Infinity };
    for (const { obj, a, b } of items) {
      if (!obj.visible) continue;
      const { x, y, z } = (b ?? a)!.size;
      obj.updateMatrixWorld();
      for (let i = 0; i < 8; i++) {
        corner.set((i & 1 ? 0.5 : -0.5) * x, (i & 2 ? 0.5 : -0.5) * y, (i & 4 ? 0.5 : -0.5) * z).applyMatrix4(obj.matrixWorld);
        const [sx, sy] = stage.screen(corner.x, corner.y, corner.z);
        out.l = Math.min(out.l, sx);
        out.r = Math.max(out.r, sx);
        out.t = Math.min(out.t, sy);
        out.b = Math.max(out.b, sy);
      }
    }
    return out;
  }
  /** The camera for `p` of the story, eased between the four shots, from as far as the parts need. */
  function follow(p: number): View {
    const s = shots();
    const c = { ...s[0] };
    const legs = [ease(span(p, 0.065, 0.165)), ease(span(p, 0.36, 0.5)), ease(span(p, 0.77, 0.89))];
    legs.forEach((t, n) => {
      for (const k of Object.keys(c) as (keyof Shot)[]) c[k] = lerp(c[k], s[n + 1][k], t);
    });
    const v: View = { az: c.az, el: c.el, x: 0, y: MIDDLE, z: 0, d: distance || 1600, ox: 0, oy: 0 };
    camera.clearViewOffset();
    let box = { l: 0, t: 0, r: 0, b: 0 };
    for (let n = 0; n < 4; n++) {
      stage.look(v);
      box = covered();
      const off = Math.max((box.r - box.l) / (c.r - c.l), (box.b - box.t) / (c.b - c.t));
      if (!Number.isFinite(off) || Math.abs(off - 1) < 0.002) break;
      v.d *= off;
    }
    distance = v.d;
    v.ox = (box.l + box.r - c.l - c.r) / 2;
    v.oy = (box.t + box.b - c.t - c.b) / 2;
    return v;
  }

  // ---- the last slide: every plan along the same wall, the tote wall first ----
  interface Layout { cam: View; loop: PlanLoop; middle: number[]; half: number[]; fit: number[]; grow: number[]; lean: number[]; wait: number }
  const hung: Hung[] = [];
  let pins: HTMLElement[] = [];
  let grown: number[] = []; // how much of its little extra size each build has now
  let shown = 0; // how far the step back has come
  let named = -1;
  const toteRoom = (): Room => ({ l: -B.width / 2, r: B.width / 2, b: 0, t: B.height, k: BACK, f: BACK + 31.5 });
  const roomOf = ({ plan: p }: Hung): Room => ({ l: -p.width / 2, r: p.width / 2, b: p.low, t: p.high, k: BACK, f: BACK + p.depth });
  /** A build that hangs grows around its middle; one that stands, from the floor. */
  const lift = (h: Hung, s: number) => (h.plan.hangs ? ((h.plan.low + h.plan.high) / 2) * (1 - s) : 0);

  /**
   * The builds stand in a loop, and the view goes from one to the next at one steady size. The loop has to be longer than
   * what the page shows plus the widest build, so nothing is seen jumping from one end to the other.
   */
  function layPlans(home: View): Layout {
    const { w, h } = page;
    const side = shots()[3];
    const foot = h - shelfEl.offsetHeight - (tall ? 24 : h < 500 ? 12 : 40) - (h < 500 ? 8 : 22);
    const last = chapters[4].querySelector<HTMLElement>('p')!;
    // A phone keeps the angle and size of the slide before, so the view only moves sideways.
    const cam = tall
      ? stage.fit([toteRoom()], { ...side, t: chapters[4].offsetTop + last.offsetTop + last.offsetHeight + 30, b: foot })
      : stage.fit([{ l: -220, r: 220, b: 0, t: B.height, k: BACK, f: 15 }], { az: -0.52, el: 0.3, l: 0, r: w, t: h < 500 ? 84 : Math.max(h * 0.3, 230), b: foot });
    const rooms = [toteRoom(), ...hung.map(roomOf)];
    const slant = Math.tan(-cam.az);
    const seen = rooms.map((b) => b.r - b.l + (b.f - BACK) * slant); // the width you see, side included
    // Small builds are drawn larger and big ones held to the tote wall's size, so any plan fits the same space.
    const fit = rooms.map((b, i) => (i ? Math.min(Math.max(1, Math.sqrt(seen[0] / seen[i])), seen[0] / seen[i], B.height / (b.t - b.b)) : 1));
    const half = rooms.map((b, i) => ((b.r - b.l) / 2) * fit[i]);
    const lean = rooms.map((b, i) => (((b.f - BACK) * fit[i] - (rooms[0].f - BACK)) * slant) / 2);
    const across = stage.ppi(cam) * Math.cos(cam.az);
    const gap = Math.max(tall ? 46 : 34, (w / across + seen[0] + 60 - seen.reduce((sum, x, i) => sum + x * fit[i], 0)) / rooms.length);
    const middle = [0];
    for (let k = 1; k < rooms.length; k++) middle.push(middle[k - 1] + seen[k - 1] * fit[k - 1] - half[k - 1] + gap + half[k]);
    const end = rooms.length - 1;
    const length = middle[end] + seen[end] * fit[end] - half[end] + gap + half[0];
    const edge = (w - (side.l + side.r) / 2) / (stage.ppi(home) * Math.cos(side.az));
    return {
      cam, middle, half, fit, lean,
      loop: new PlanLoop(middle.map((x, i) => x + lean[i]), length, still),
      grow: seen.map((x, i) => clamp((w - 14) / (x * fit[i] * across) / 1.07 - 1, 0, 0.1)), // slightly, and never past the edges
      wait: Math.max(0, edge + half[1] + (tall ? 30 : 80) - middle[1]), // how far off the page the others wait
    };
  }
  function shade({ plan: p, shade: s }: Hung): void {
    if (!p.hangs) return s.floor(p.width, p.high, 0, p.depth);
    const [half, dx, dy, z] = [p.width / 2, p.depth * 0.2, -p.depth * 0.75, 0.1];
    s.set([-half, p.high, z, half, p.high, z, half + dx, p.high + dy, z, half + dx, p.foot + dy, z, -half + dx, p.foot + dy, z, -half, p.foot, z]);
  }
  function leaveShelf() {
    shown = 0;
    plan = null;
    grown.fill(0);
    rack.scale.setScalar(1);
    rack.position.set(0, 0, 0);
    rack.visible = loose.visible = true;
    if (whole) whole.visible = false;
    for (const h of hung) h.group.visible = false;
    shelfEl.style.visibility = 'hidden';
    for (const pin of pins) pin.style.visibility = 'hidden';
    stage.light(0, 190);
  }
  /** The last slide, `q` of the way into it, `home` being the camera of the slide before. Gives back the camera. */
  function alongTheWall(home: View, q: number, dt: number): View {
    plan ??= layPlans(home);
    whole ??= bake();
    whole.visible = !(loose.visible = false);
    const { cam: far, loop, middle, half, fit, grow, lean, wait } = plan;
    const want = ease(clamp((q - 0.03) / (tall ? 0.38 : 0.55)));
    if (want === 1) {
      settle();
      loop.step(dt);
    } else loop.rewind(dt);
    const to = loop.roll ? 1 : want;
    shown = still || Math.abs(to - shown) < 5e-4 ? to : lerp(shown, to, 1 - Math.exp(-dt * 14));
    if (want === 1 || loop.roll || shown !== to) dirty = true; // keep moving without a scroll
    const cam = blend(home, { ...far, x: far.x + loop.roll }, shown);

    // The ones to the right wait past the right edge until the view steps back, the ones to the left past the left.
    const xs = middle.map((x, i) => {
      const at = x + loop.length * Math.round((loop.roll - x) / loop.length);
      return at + (i && shown < 1 ? Math.sign(at - loop.roll) * wait * (1 - shown) : 0);
    });
    const off = (i: number) => Math.abs(xs[i] + lean[i] - loop.roll);
    const one = loop.held >= 0 ? loop.held : xs.reduce((best, _, i) => (off(i) < off(best) ? i : best), 0);
    const sizes = xs.map((_, i) => {
      const big = shown < 1 ? 0 : loop.held >= 0 ? +(loop.held === i) : ease(clamp(1.25 - off(i) / 48));
      grown[i] = still ? big : lerp(grown[i], big, 1 - Math.exp(-dt * 7));
      return fit[i] * (1 + grown[i] * grow[i]);
    });
    rack.scale.setScalar(sizes[0]);
    rack.position.set(xs[0], 0, BACK * (1 - sizes[0]));
    const ppi = stage.ppi(cam);
    hung.forEach((h, k) => {
      h.group.scale.setScalar(sizes[k + 1]);
      h.group.position.set(xs[k + 1], lift(h, sizes[k + 1]), BACK);
      h.plan.lines(ppi);
    });
    stage.light(cam.x, tall ? 190 : 340);

    stage.aim(cam);
    const show = span(shown, 0.86, 0.99);
    xs.forEach((x, i) => { // each link covers its whole drawing
      const h = hung[i - 1];
      const s = sizes[i];
      const b = h ? roomOf(h) : toteRoom();
      const y = h ? lift(h, s) : 0;
      const box = stage.spread([{ l: x - (h ? h.plan.width / 2 : half[0]) * s, r: x + (h ? h.plan.width / 2 : half[0]) * s, b: y + b.b * s, t: y + b.t * s, k: BACK, f: BACK + (b.f - BACK) * s }]);
      const onPage = box.r > -40 && box.l < page.w + 40;
      (h?.group ?? rack).visible = onPage;
      const pin = pins[i];
      pin.style.visibility = show > 0.9 && onPage ? 'visible' : 'hidden';
      moveTo(pin, [box.l, box.t]);
      pin.style.width = `${box.r - box.l}px`;
      pin.style.height = `${box.b - box.t}px`;
    });
    shelfEl.style.visibility = show > 0.02 ? 'visible' : 'hidden';
    shelfEl.style.opacity = `${show}`;
    if (one !== named) { // the words fade out, change and fade back in; the button never moves
      named = one;
      const put = () => {
        if (over.signal.aborted || named !== one) return;
        name(one);
        shelfWords.style.opacity = '1';
      };
      if (show < 0.1 || still) put();
      else {
        shelfWords.style.opacity = '0';
        setTimeout(put, 160);
      }
    }
    return cam;
  }

  // ---- mouse, finger and keyboard on the last slide ----
  // Only a mouse that really moves picks a build: another one sliding in under a still mouse must not start the next slide.
  let aimed: { i: number; since: number } | null = null; // the build the mouse just reached
  let spot: [number, number] | null = null; // where the mouse was when it was picked
  let finger: { x: number; at: number; start: number; speed: number } | null = null;
  let swiped = false;
  /** Not when the mouse only passes over a build on its way to a button. */
  function settle() {
    if (!aimed || performance.now() - aimed.since < 120) return;
    plan!.loop.pick(aimed.i);
    aimed = null;
  }
  const pinAt = (e: Event) => pins.indexOf((e.target as Element).closest<HTMLElement>('.pin')!);
  sticky.addEventListener('pointermove', (e) => {
    if (e.pointerType !== 'mouse' || finger || !plan) return;
    const { loop } = plan;
    const i = pinAt(e);
    if (loop.gliding) { // one slide finishes before the next is picked
      spot = [e.clientX, e.clientY];
      loop.leave(i < 0);
      return;
    }
    if (i === loop.held) aimed = null;
    else if (loop.held >= 0 && spot && Math.hypot(e.clientX - spot[0], e.clientY - spot[1]) < 12) return;
    else if (i < 0) {
      loop.leave();
      aimed = null;
    } else if (aimed?.i !== i) {
      aimed = { i, since: performance.now() };
      spot = [e.clientX, e.clientY];
    }
  }, on);
  sticky.addEventListener('pointerleave', () => {
    plan?.loop.leave();
    aimed = null;
  }, on);
  sticky.addEventListener('pointerdown', (e) => {
    swiped = false;
    if (shown !== 1 || !plan || !e.isPrimary || e.button !== 0) return;
    finger = { x: e.clientX, at: e.timeStamp, start: e.clientX, speed: 0 };
    plan.loop.grab();
  }, on);
  addEventListener('pointermove', (e) => {
    if (!finger || !plan || !e.isPrimary) return;
    if (!swiped && Math.abs(e.clientX - finger.start) < 7) return;
    if (swiped) { // the first few pixels only decide that this is a swipe
      const inch = -(e.clientX - finger.x) / (stage.ppi(plan.cam) * Math.cos(plan.cam.az));
      plan.loop.drag(inch);
      finger.speed = lerp(finger.speed, clamp(inch / (Math.max(1, e.timeStamp - finger.at) / 1000), -400, 400), 0.5);
    }
    swiped = true;
    aimed = null;
    finger.x = e.clientX;
    finger.at = e.timeStamp;
    dirty = true;
  }, on);
  const letGo = (e: PointerEvent) => {
    if (!finger || !e.isPrimary) return;
    const speed = e.timeStamp - finger.at > 80 ? 0 : finger.speed;
    finger = null;
    plan?.loop.letGo(speed, swiped);
  };
  addEventListener('pointerup', letGo, on);
  addEventListener('pointercancel', letGo, on);
  sticky.addEventListener('click', (e) => {
    const wasSwipe = swiped;
    swiped = false;
    if (wasSwipe) return void (e.preventDefault(), e.stopPropagation());
    // A click while the picked build slides away from under the mouse still opens that build.
    const held = plan?.loop.held ?? -1;
    const at = (e.target as Element).closest<HTMLElement>('.pin, a, button');
    if (!e.isTrusted || held < 0 || at === pins[held] || (at && !pins.includes(at))) return;
    e.preventDefault();
    e.stopPropagation();
    pins[held].click();
  }, { ...on, capture: true });
  sticky.addEventListener('dragstart', (e) => e.preventDefault(), on);
  const rest = (is: boolean) => plan && (plan.loop.resting = is);
  shelfEl.addEventListener('pointerenter', (e) => rest(e.pointerType === 'mouse'), on);
  shelfEl.addEventListener('pointerleave', () => rest(false), on);
  shelfEl.addEventListener('focusin', (e) => (e.target as Element).matches(':focus-visible') && rest(true), on);
  shelfEl.addEventListener('focusout', () => rest(false), on);
  shelfEl.querySelectorAll('button').forEach((button, i) => button.addEventListener('click', () => {
    aimed = null;
    plan?.loop.nudge(i ? 1 : -1);
    dirty = true;
  }, on));

  // ---- the down arrow plays the page's own scroll to the next slide, and lets go the moment you scroll yourself ----
  let gliding = 0;
  const pageTop = () => parseFloat(getComputedStyle(sticky).top) || 0; // the test site's banner
  const screens = () => (pageTop() - scroller.getBoundingClientRect().top) / innerHeight;
  const end = STORY + (shelf ? STEP_BACK : 0);
  const slides = shelf ? [...SLIDES, end] : SLIDES;
  next.addEventListener('click', () => {
    const from = screens();
    const to = slides.find((s) => s > from + 0.15);
    if (to === undefined) return;
    const [start, began, ms] = [scrollY, performance.now(), still ? 1 : 1650 * (to - from) + 450];
    cancelAnimationFrame(gliding);
    const step = (now: number) => {
      const t = clamp((now - began) / ms);
      scrollTo({ top: start + (to - from) * t * t * (3 - 2 * t) * innerHeight, behavior: 'instant' });
      gliding = t < 1 ? requestAnimationFrame(step) : 0;
      dirty = true;
    };
    gliding = requestAnimationFrame(step);
  }, on);
  for (const e of ['wheel', 'touchstart', 'keydown', 'pointerdown'] as const) {
    addEventListener(e, () => {
      cancelAnimationFrame(gliding);
      gliding = 0;
      dirty = true;
    }, { ...on, passive: true });
  }

  // ---- every frame ----
  let seen = -1; // the scroll the drawing has reached; it follows the page's a little behind
  let lastTime = 0;
  let asked = false;
  let headerAt = '';
  function frame(time: number) {
    const dt = Math.min(0.05, (time - lastTime) / 1000);
    lastTime = time;
    const { top, bottom } = scroller.getBoundingClientRect();
    const down = pageTop();
    // The header stays over the drawing, then goes up with it.
    const at = `${Math.round(down + Math.min(0, bottom - innerHeight))}px`;
    if (at !== headerAt) html.style.setProperty('--home-header-top', (headerAt = at));
    if (bottom < 0) return;
    const target = clamp((down - top) / innerHeight, 0, end);
    if (seen === target && !dirty) return;
    dirty = false;
    seen = seen < 0 || still || Math.abs(target - seen) < 7e-4 ? target : lerp(seen, target, 0.14);
    const p = clamp(seen / STORY);
    const q = hung.length ? Math.max(0, (seen - STORY) / STEP_BACK) : 0;
    if (p > 0.3 && !asked) {
      asked = true;
      near();
    }

    const now = wallAt(p, A, B);
    for (const { id, a, b, obj, sizes } of items) {
      const pose = poseOf(id, a, b, [A, B], now, flat, tall);
      obj.visible = pose.shown;
      sizes?.forEach((s, i) => (s.visible = +(now.size > 0.5) === i));
      obj.position.copy(pose.pos);
      obj.quaternion.copy(pose.turn);
      obj.scale.copy(pose.scale);
    }
    floor.floor(now.width, now.height, -15, 15, 1 - span(now.apart, 0.02, 0.16));

    let cam = follow(p);
    if (q > 0) cam = alongTheWall(cam, q, dt);
    else {
      leaveShelf();
      stage.aim(cam);
    }

    // the wall's size, beside it
    const sizing = span(p, 0.14, 0.165) * (1 - span(p, 0.35, 0.365));
    dims.visible = sizing > 0;
    dimW.style.opacity = dimH.style.opacity = `${sizing}`;
    if (sizing > 0) {
      const { width: W, height: H, size } = now;
      const [x, z, side] = [W / 2, 24, -W / 2 - 7];
      dims.geometry.setAttribute('position', new THREE.Float32BufferAttribute([
        -x, 0, z, x, 0, z, -x, 0, z - 4, -x, 0, z + 4, x, 0, z - 4, x, 0, z + 4,
        side, 0, 15, side, H, 15, side - 3, 0, 15, side + 3, 0, 15, side - 3, H, 15, side + 3, H, 15,
      ], 3));
      const round = (n: number) => inches(size === 0 || size === 1 ? n : Math.round(n * 2) / 2);
      dimW.textContent = round(W);
      dimH.textContent = round(H);
      moveTo(dimW, stage.screen(0, 0, z + 9), 'translate(-50%,-10%)');
      const [hx, hy] = stage.screen(side - 3, H / 2, 15);
      moveTo(dimH, [Math.max(hx, dimH.offsetWidth * 1.12 + 6), hy], 'translate(-112%,-50%)');
    }
    // the names on the flat layout, and its heading in the clear part of a wide page
    const naming = span(p, 0.575, 0.6) * (1 - span(p, 0.67, 0.685));
    for (const note of notes) {
      note.style.opacity = `${naming}`;
      if (naming) moveTo(note, stage.screen(...flat.words[note.dataset['kind'] as Kind], 0), 'translate(0,-60%)');
    }
    if (tall) free.style.transform = '';
    else if (p > 0.5 && p < 0.72) moveTo(free, stage.screen(flat.clear + 10, flat.top - 4, 0));

    // the orange page slides over, then away
    flood.style.transform = `translateY(${(1 - ease(span(p, 0.065, 0.15)) - ease(span(p, 0.34, 0.415))) * 100}%)`;
    const slide = q > 0.3 ? 4 : q > 0.03 ? -1 : p < 0.075 ? 0 : p > 0.15 && p < 0.35 ? 1 : p > 0.57 && p < 0.685 ? 2 : p > 0.865 ? 3 : -1;
    chapters.forEach((e, i) => e.classList.toggle('on', i === slide));
    const done = target >= end - 0.15 || q > 0.3; // gone as soon as the last slide's words are up
    (next as HTMLButtonElement).disabled = done;
    next.classList.toggle('off', done || !!gliding);
    root.classList.toggle('no-header', p > 0.085 && p < 0.865); // the menu leaves for the drawings and is back for the last stop
    stage.render();
  }
  stage.loop(frame);
  frame(0);

  return {
    /** The other plans, in the list's order after the tote wall. Their links are on the page already. */
    addPlans(builds: ShelfBuild[]) {
      for (const { parts, tool } of builds) {
        const drawn = drawPlan(parts, ink, tool);
        const group = drawn.group;
        const h: Hung = { plan: drawn, group, shade: stage.shadow(group) };
        shade(h);
        group.visible = false;
        scene.add(group);
        hung.push(h);
      }
      pins = [...root.querySelectorAll<HTMLElement>('.pin')];
      grown = pins.map(() => 0);
      plan = null;
      dirty = true;
    },
    dispose() {
      over.abort();
      cancelAnimationFrame(gliding);
      html.style.removeProperty('--home-header-top');
      stage.dispose();
    },
  };
}
