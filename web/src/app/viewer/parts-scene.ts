/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import type { AssemblyStep, Extent, Part, Vec3 } from '../api/models';
import {
  Dimension,
  FOV,
  Framing,
  LabelSize,
  SWAY,
  TURN_LIMIT,
  VIEW_SECONDS,
  dimensionLines,
  ease,
  fitDistance,
} from './framing';
import { ModelStage } from './model-stage';
import { clampZoom, ORBIT_SPEED, startView, tiltBy } from './orbit';
import { Look, createLook } from './part-shapes';
import { Move, ViewerLimit, ViewerMode, ViewerPose, ViewerPreset } from './viewer-types';

// three.js needs numbers, not CSS variables. Each matches a brand token (web/src/styles/c1x-tokens.css).
const COLORS = {
  dimension: 0xf47a3c, // --orange
  gridMajor: 0xd9d7d0, // --hairline
  gridMinor: 0xe8e6e0,
  limit: 0x55575b, // --graphite: a limit edge that fits
  failed: 0xe8192c, // --cut-red: a limit edge (and the plane) that doesn't
};
const LIMIT_PLANE_OPACITY = 0.07; // a faint tint (ST-08)
const LIMIT_EASE = 0.15; // per frame, like the model's own easing
type LimitAxis = 'x' | 'y';
const LIMIT_AXES: LimitAxis[] = ['x', 'y'];

const AUTO_SPIN = 0.18; // radians per second
const START = startView(null);
// The hero (EP-Home-and-About/ST-04) sways around the three-quarter front view instead of spinning, and a drag or the
// scroll can turn it only this far either way, so the front and the handle on the right edge stay in view.
const SWAY_RATE = 0.5; // radians per second of the sway's own cycle
const PRESETS: Record<ViewerPreset, number> = { iso: START.yaw, front: 0, side: -Math.PI / 2, top: 0 };
const DIMENSIONS: Dimension[] = ['width', 'height', 'depth'];
// Which dimension lines each view shows (ST-09): the ones that lie across the view, not along the line of sight.
const SHOWN: Record<ViewerPreset, Dimension[]> = {
  iso: DIMENSIONS,
  front: ['width', 'height'],
  side: ['depth', 'height'],
  top: ['width', 'depth'],
};

interface DrawnLine {
  points: THREE.BufferAttribute;
  geometry: THREE.BufferGeometry;
  object: THREE.LineSegments;
  /** In the model's own space: where the label sits. */
  middle: THREE.Vector3;
}

export interface PartsScene {
  /**
   * The parts to draw and the engine's extent of them: the camera and the dimension lines follow the extent.
   * The first build arrives part by part; a later one morphs from what is there, by part id (ST-07).
   */
  setParts(parts: Part[], extent: Extent | null, moves?: Move[]): void;
  /** Opens or closes the parts on pivots and slides (CR-17). */
  setOpen(open: boolean): void;
  setView(preset: ViewerPreset): void;
  setDirection(direction: Vec3 | null, animate?: boolean): void;
  resetView(direction: Vec3 | null): void;
  zoomBy(factor: number): void;
  /** How far the camera sits from what it looks at, and the fit's own distance (zoom 1), in inches. */
  cameraDistance(): { distance: number; fitted: number } | null;
  setPose(pose: ViewerPose, animate?: boolean): void;
  cameraDirection(): Vec3;
  project(point: Vec3): { x: number; y: number };
  /** The size limits to draw as a box behind the model (ST-08); none (or only depth) clears it. */
  setLimits(limits: ViewerLimit[]): void;
  /** `still` mode: the finished build as a PNG data URL, drawn once at the 3D view. Call it before `dispose`. */
  snapshot(): string;
  /** Sideways shift in inches (home desktop: 48, phones: 0). Eases into place. */
  setOffsetX(inches: number): void;
  /** Scale the model away (true) or back (false), e.g. when the home switcher shows a plan that isn't ready. */
  setHidden(hidden: boolean): void;
  /**
   * Plays the build by its steps (CR-16): false when there is nothing to play or motion is reduced. Play ends by itself,
   * on `endWatch`, on a new build and when the canvas leaves the screen; `TapTarget.caption` hears each step and the end.
   */
  watch(steps: AssemblyStep[], total?: number): boolean;
  /** Ends play at once, with everything in place. */
  endWatch(): void;
  /** Slides whatever is pulled out back in (the page closing its pop-up). */
  putBack(): void;
  /** An element kept on the build's right edge at mid-height as it turns and resizes (the home page's resize handle). */
  setFollow(element: HTMLElement | null): void;
  /** Holds the hero's sway still (the handle is hovered, focused or being dragged). */
  setPaused(paused: boolean): void;
  /** The build's right edge at mid-height and the build's width on screen, in canvas pixels; null with nothing drawn. */
  edge(): { x: number; y: number; width: number } | null;
  /** Where the part is on screen, in canvas pixels, or null when it isn't drawn. For browser tests. */
  screenPointOf(id: string): { x: number; y: number } | null;
  dispose(): void;
}

/**
 * What the page shows for a tapped container (ST-10): the scene moves `popup`, and `picked` says which part (null: none).
 * `lost` hears that the browser took the drawing surface away (the page then shows what it shows without 3D).
 */
export interface TapTarget {
  popup: HTMLElement;
  picked(id: string | null): void;
  /** The caption of the step playing (empty before the first step); null once play has ended (CR-16). */
  caption(text: string | null): void;
  lost(): void;
}

/** A touch or click that moves less than this many px is a tap; more is a drag (ST-10). */
const TAP_SLOP = 10;

/**
 * `labels` are the page elements holding each dimension's text; the scene only moves them onto their lines.
 * The home hero draws just the width line; the configurator draws all three, by view (ST-09, MV-D14).
 * In `drag` mode a tap on a container slides it out and `tap.picked` hears about it (ST-10); the hero has no taps.
 * `limitLabels` hold the text of the width (x) and height (y) limits, moved onto their edges (ST-08).
 */
export function createPartsScene(
  canvas: HTMLCanvasElement,
  mode: ViewerMode,
  labels: Record<Dimension, HTMLElement>,
  tap: TapTarget,
  limitLabels: Record<LimitAxis, HTMLElement>,
  stepCamera: boolean,
  tool: Look['tool'],
  zoomControls?: { element(): HTMLElement | undefined; changed(target: number): void },
): PartsScene {
  const still = mode === 'still';
  // A still lands its build in one frame, whatever the person's motion setting.
  const reduced = still || window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(FOV, 1, 1, 4000);
  // The reference was tuned on three r149. Newer three uses physical light units, so scale by π to match.
  scene.add(new THREE.HemisphereLight(0xffffff, 0xd9d7d0, 0.95 * Math.PI));
  const sun = new THREE.DirectionalLight(0xffffff, 0.55 * Math.PI);
  sun.position.set(120, 200, 160);
  scene.add(sun);
  // Home draws its grid in CSS behind the canvas, so only the configurator gets a 3D floor grid.
  if (mode === 'drag') scene.add(new THREE.GridHelper(240, 20, COLORS.gridMajor, COLORS.gridMinor));

  const rig = new THREE.Group(); // spins around the model's centre
  const model = new THREE.Group();
  rig.add(model);
  scene.add(rig);

  const look: Look = createLook(tool);
  const dimensionMaterial = new THREE.LineBasicMaterial({ color: COLORS.dimension });

  const stage = new ModelStage(model, look, reduced);
  // The orange dimension lines just outside the build, each with end ticks: three segments of two points and
  // four tick points, moved as the framing eases.
  let view: ViewerPreset = 'iso';
  // An extent with no size words is a step's own layout (EP-Builds-and-Guide/CR-16): no lines, and nothing to tap.
  let unmeasured = false;
  const shows = (d: Dimension) => (still || unmeasured || stage.watching || stage.moving || stage.explosion > 0 ? false : mode === 'hero' ? d === 'width' : SHOWN[view].includes(d));
  const lines = {} as Record<Dimension, DrawnLine>;
  for (const d of DIMENSIONS) {
    const points = new THREE.BufferAttribute(new Float32Array(18), 3);
    const geometry = new THREE.BufferGeometry().setAttribute('position', points);
    const object = new THREE.LineSegments(geometry, dimensionMaterial);
    object.frustumCulled = false; // its bounds are never recomputed as it moves
    model.add(object);
    lines[d] = { points, geometry, object, middle: new THREE.Vector3() };
  }

  // The limit box (ST-08): a faint plane at the back of the build with dashed edges at the width and height limits,
  // built the first time a limit arrives so a plan with none runs none of this. `shown` is each limit's value as drawn:
  // it eases to the engine's value (a new one appears at once).
  let limits: (ViewerLimit & { axis: LimitAxis })[] = [];
  const shown: Partial<Record<LimitAxis, number>> = {};
  let box: { group: THREE.Group; plane: THREE.Mesh; edges: Record<LimitAxis, THREE.LineSegments> } | undefined;

  function buildBox() {
    const group = new THREE.Group();
    const plane = new THREE.Mesh(
      new THREE.PlaneGeometry(1, 1),
      new THREE.MeshBasicMaterial({ transparent: true, opacity: LIMIT_PLANE_OPACITY, depthWrite: false, side: THREE.DoubleSide }),
    );
    group.add(plane);
    const edge = (count: number) => {
      const geometry = new THREE.BufferGeometry().setAttribute('position', new THREE.BufferAttribute(new Float32Array(count * 3), 3));
      // Drawn over the build, not hidden by it: an edge crossing the model is the point (ST-08).
      const line = new THREE.LineSegments(geometry, new THREE.LineDashedMaterial({ dashSize: 3, gapSize: 2, depthTest: false }));
      line.renderOrder = 1;
      line.frustumCulled = false; // its bounds are never recomputed as it moves
      group.add(line);
      return line;
    };
    model.add(group);
    return { group, plane, edges: { x: edge(4), y: edge(2) } };
  }

  function setLimits(next: ViewerLimit[]): void {
    limits = next.filter((l): l is ViewerLimit & { axis: LimitAxis } => l.axis !== 'z');
    for (const a of LIMIT_AXES) {
      const value = limits.find((l) => l.axis === a)?.value;
      if (value === undefined) delete shown[a];
      else if (reduced || shown[a] === undefined) shown[a] = value;
    }
    place();
  }

  function easeLimits(): void {
    for (const l of limits) {
      const now = shown[l.axis] ?? l.value;
      shown[l.axis] = Math.abs(l.value - now) < 0.01 ? l.value : now + (l.value - now) * LIMIT_EASE;
    }
  }

  function placeLimits(): void {
    const f = stage.framing;
    for (const a of LIMIT_AXES) limitLabels[a].style.visibility = 'hidden'; // placeLimitLabels shows the ones in view
    if (!f || limits.length === 0 || stage.watching || stage.explosion > 0) {
      if (box) box.group.visible = false; // no box is built for a plan with no limits
      return;
    }
    box ??= buildBox();
    const middle = (f.min.x + f.max.x) / 2; // the closed build's middle: moving parts can shift the camera's centre
    const left = middle - (shown.x ?? f.max.x - f.min.x) / 2;
    const right = middle + (shown.x ?? f.max.x - f.min.x) / 2;
    const bottom = f.min.y;
    const top = shown.y ?? f.max.y;
    const z = f.min.z;
    const failed = (a: LimitAxis) => limits.some((l) => l.axis === a && l.failed);
    const edgeColour = (a: LimitAxis) => (failed(a) ? COLORS.failed : COLORS.limit);

    box.group.visible = true;
    box.plane.position.set((left + right) / 2, (bottom + top) / 2, z);
    box.plane.scale.set(right - left, top - bottom, 1);
    (box.plane.material as THREE.MeshBasicMaterial).color.set(failed('x') || failed('y') ? COLORS.failed : COLORS.dimension);
    const set = (line: THREE.LineSegments, points: number[][]) => {
      const position = line.geometry.getAttribute('position') as THREE.BufferAttribute;
      points.forEach((p, i) => position.setXYZ(i, p[0], p[1], z));
      position.needsUpdate = true;
      line.computeLineDistances(); // a dashed line needs its lengths to know where the gaps go
    };
    set(box.edges.x, [[left, bottom], [left, top], [right, bottom], [right, top]]);
    set(box.edges.y, [[left, top], [right, top]]);
    for (const a of LIMIT_AXES) {
      box.edges[a].visible = shown[a] !== undefined;
      (box.edges[a].material as THREE.LineDashedMaterial).color.set(edgeColour(a));
    }
    // Where each label sits: the height's at the middle of its top edge, the width's halfway up its right edge.
    limitAt.x.set(right, (bottom + top) / 2, z);
    limitAt.y.set((left + right) / 2, top, z);
  }
  const limitAt: Record<LimitAxis, THREE.Vector3> = { x: new THREE.Vector3(), y: new THREE.Vector3() };

  function setParts(list: Part[], extent: Extent | null, moves?: Move[]): void {
    pulledId = null; // the stage's new parts start in place; the page closes its pop-up itself
    unmeasured = !!extent && !extent.widthText;
    stage.setParts(list, extent, performance.now(), moves);
    place();
  }

  // Put the build, the dimension lines and the camera where the stage's framing says. The framing is the engine's
  // extent (finished outlines), not the parts' boxes: a braced part's box includes waste cut off its ends
  // (MV-D11). It eases to a new build's, so the camera centres and refits as the model changes (ST-07).
  function place(step = false): void {
    const f = stage.cameraFraming;
    const drawn = stage.framing && dimensionLines(stage.framing);
    for (const d of DIMENSIONS) {
      lines[d].object.visible = !!drawn && shows(d); // nothing to draw: no stand-in geometry (MV-D5)
      if (!drawn) continue;
      const { from, to, ticks } = drawn[d];
      [from, to, ...ticks].forEach((p, i) => lines[d].points.setXYZ(i, p.x, p.y, p.z));
      lines[d].points.needsUpdate = true;
      lines[d].middle.set((from.x + to.x) / 2, (from.y + to.y) / 2, (from.z + to.z) / 2);
    }
    placeLimits();
    if (!f) {
      distance = undefined; // the next build is framed at once
      return;
    }
    model.position.set(-f.centre.x, 0, -f.centre.z); // the footprint's centre on the spin axis
    const want = refit(f);
    // Eases there with the frames, by the same share the turn does. A framing that is growing (a new size, Exploded,
    // Open) already eases, so the camera backs off quicker than that and no part leaves the frame on the way.
    // The zoom (CR-21) multiplies the fit.
    if (distance === undefined || reduced) distance = want;
    else if (step) distance += (want - distance) * (f !== framed && want > distance ? 0.3 : 0.08);
    framed = f;
    const away = distance * zoom;
    camera.position.set(0, f.centre.y + away * Math.sin(elevation), away * Math.cos(elevation));
    camera.rotation.x = -elevation;
  }

  // The camera's distance at zoom 1 (CR-20): as close as the fit rule allows. `wanted` is worked out again only when
  // something it depends on changes (`fittedFor`, and the view while following it); `distance` eases to it.
  let distance: number | undefined;
  let framed: Framing | undefined;
  let wanted = 0;
  let fittedFor = '';
  let fittedView = '';
  function refit(f: Framing): number {
    // A drag viewer that spins by itself (or moves to a step's view) follows the yaw it is drawn at. Once someone
    // takes over, turning and tilting (CR-21) hold it until the build, the frame or the view button changes.
    const yawNow = mode === 'drag' && (cameraMove || (!reduced && !touched)) ? rig.rotation.y : undefined;
    const sizes: Partial<Record<Dimension, LabelSize>> = {};
    for (const d of DIMENSIONS) {
      if (stage.framing && shows(d)) {
        sizes[d] = { w: labels[d].offsetWidth / (canvas.clientWidth || 1), h: labels[d].offsetHeight / (canvas.clientHeight || 1) };
      }
    }
    const key = JSON.stringify([f, camera.aspect, offsetX, sizes]);
    const viewNow = `${yawNow} ${elevation}`;
    if (key !== fittedFor || (yawNow !== undefined && viewNow !== fittedView)) {
      const reach = SWAY + TURN_LIMIT;
      const at = yawNow ?? angle + extra;
      wanted = fitDistance(f, camera.aspect, elevation, mode === 'hero' ? [angle - reach, angle + reach] : [at, at], sizes, offsetX);
      fittedFor = key;
      fittedView = viewNow;
    }
    return wanted;
  }

  function fit(): void {
    distance = undefined; // a new frame size is framed at once
    const w = canvas.clientWidth || 1;
    const h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
    place();
  }
  // Rotation: slow auto-spin, plus drag (both modes) and scroll (hero), eased toward the target.
  let angle = START.yaw;
  let extra = 0;
  let touched = stepCamera;
  let elevation = START.elevation;
  let cameraMove: { yaw: number; elevation: number; to: number; start: number } | undefined;
  let zoom = START.zoom;
  let zoomTarget = zoom;
  let zoomMove: { from: number; start: number; seconds: number } | undefined;
  const resizeObserver = new ResizeObserver(fit);
  resizeObserver.observe(canvas);
  fit();

  // The rig supplies the horizontal turn and the camera supplies the elevation.
  function setDirection(direction: Vec3 | null, animate = false): void {
    view = 'iso';
    extra = 0;
    orient(startView(direction), animate);
  }

  function orient({ yaw, elevation: pitch }: ReturnType<typeof startView>, animate: boolean): void {
    fittedFor = ''; // a new view is fitted afresh
    if (animate && !reduced) {
      const from = rig.rotation.y;
      const delta = yaw - from;
      angle = from + Math.atan2(Math.sin(delta), Math.cos(delta));
      cameraMove = { yaw: from, elevation, to: pitch, start: performance.now() };
    } else {
      cameraMove = undefined;
      angle = rig.rotation.y = yaw;
      elevation = pitch;
      distance = undefined;
      place();
    }
  }

  function stopSpin(): void {
    if (touched) return;
    touched = true;
    angle = rig.rotation.y;
    // It stays where it is from here, unless it is still well on its way to another fit (an exploded view, a new size).
    if (distance !== undefined && Math.abs(wanted - distance) < 0.05 * wanted) wanted = distance;
  }

  function zoomTo(target: number, seconds = 0): void {
    stopSpin();
    if (target !== zoomTarget) zoomControls?.changed(target);
    zoomTarget = target;
    zoomMove = !reduced && seconds && zoom !== target
      ? { from: zoom, start: performance.now(), seconds }
      : undefined;
    if (!zoomMove) zoom = target;
  }

  function resetView(direction: Vec3 | null): void {
    const start = startView(direction);
    zoomTo(start.zoom, VIEW_SECONDS);
    view = 'iso';
    extra = 0;
    orient(start, true);
  }
  function cameraDirection(): Vec3 {
    return {
      x: -Math.sin(rig.rotation.y) * Math.cos(elevation),
      y: Math.sin(elevation),
      z: Math.cos(rig.rotation.y) * Math.cos(elevation),
    };
  }
  let lastScrollY: number | null = null;
  let drag: { id: number; x: number; y: number; start: { x: number; y: number } | null } | null = null;
  let idleUntil = 0; // hero: auto-spin waits until this time after a drag
  let offsetX = 0;
  let targetScale = 1;

  const turn = (by: number) => {
    extra += by;
    if (mode === 'hero') extra = Math.min(Math.max(extra, -TURN_LIMIT), TURN_LIMIT);
  };
  const onScroll = () => {
    const y = window.scrollY;
    if (lastScrollY !== null && !reduced) turn((y - lastScrollY) * 0.006); // reduced motion: no scroll-turning
    lastScrollY = y;
  };
  // Tapping (ST-10): a tap on a container slides it out; tapping it again, or anything else, slides it back.
  const picker = new THREE.Raycaster(); // its own: the label check below changes `far` on its raycaster
  const pointer = new THREE.Vector2();
  const corner = new THREE.Vector3();
  const partBox = new THREE.Box3();
  let pulledId: string | null = null;

  function pickAt(e: PointerEvent): string | null {
    const r = canvas.getBoundingClientRect();
    pointer.set(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1);
    picker.setFromCamera(pointer, camera);
    return unmeasured ? null : stage.pick(picker);
  }

  function pull(id: string | null): void {
    pulledId = id;
    stage.pull(id, performance.now());
    placePopup();
  }

  /** The part's box on screen, in canvas pixels. */
  function screenBox(id: string) {
    const holder = stage.holderOf(id);
    if (!holder || !holder.visible) return null;
    camera.updateMatrixWorld();
    partBox.setFromObject(holder);
    const b = { left: Infinity, right: -Infinity, top: Infinity, bottom: -Infinity };
    for (const x of [partBox.min.x, partBox.max.x]) {
      for (const y of [partBox.min.y, partBox.max.y]) {
        for (const z of [partBox.min.z, partBox.max.z]) {
          corner.set(x, y, z).project(camera);
          const px = ((corner.x + 1) / 2) * canvas.clientWidth;
          const py = ((1 - corner.y) / 2) * canvas.clientHeight;
          [b.left, b.right, b.top, b.bottom] = [Math.min(b.left, px), Math.max(b.right, px), Math.min(b.top, py), Math.max(b.bottom, py)];
        }
      }
    }
    return b;
  }

  let controls: { left: number; top: number; bottom: number; right: number } | null = null;
  function clearControls(x: number, y: number, w: number, h: number) {
    if (!controls || x >= controls.right || x + w <= controls.left || y >= controls.bottom || y + h <= controls.top) {
      return { x, y };
    }
    const left = controls.left - w - 4;
    const below = controls.bottom + 4;
    return left >= 0 && (below + h > canvas.clientHeight || x - left < below - y)
      ? { x: left, y }
      : { x, y: below };
  }

  // The pop-up follows the part as it slides and turns. On a phone CSS docks it as a bottom sheet.
  function placePopup(): void {
    const b = pulledId && screenBox(pulledId);
    if (!b) return;
    const { offsetWidth: w, offsetHeight: h } = tap.popup;
    const gap = 8;
    const side = b.right + gap + w <= canvas.clientWidth ? b.right + gap : Math.max(b.left - gap - w, 0);
    const middle = Math.min(Math.max((b.top + b.bottom) / 2 - h / 2, 0), Math.max(canvas.clientHeight - h, 0));
    const { x, y } = clearControls(side, middle, w, h);
    tap.popup.style.setProperty('--popup-x', `${x}px`);
    tap.popup.style.setProperty('--popup-y', `${y}px`);
  }

  const onDown = (e: PointerEvent) => {
    if (!e.isPrimary || e.button !== 0) return;
    hover(null); // a drag swings the hovered part away; the glow shouldn't follow it
    if (mode === 'drag') stopSpin();
    const { clientX: x, clientY: y } = e;
    drag = { id: e.pointerId, x, y, start: { x, y } };
    canvas.style.cursor = 'grabbing';
    canvas.setPointerCapture(e.pointerId);
  };
  const onMove = (e: PointerEvent) => {
    if (!drag) {
      if (mode === 'drag' && e.pointerType === 'mouse' && !stage.watching && stage.explosion === 0) hover(pickAt(e));
      return;
    }
    if (drag.id !== e.pointerId) return;
    const dx = e.clientX - drag.x;
    const dy = e.clientY - drag.y;
    if (mode === 'drag' && drag.start) {
      if (Math.hypot(dx, dy) < TAP_SLOP) return;
      // Leave a vertical touch to the browser until it cancels this pointer for page scroll.
      if (e.pointerType === 'touch' && Math.abs(dy) >= Math.abs(dx)) return;
      drag.start = null;
      takeOrbit();
    }
    turn(dx * ORBIT_SPEED);
    if (mode === 'drag' && e.pointerType !== 'touch' && dy) elevation = tiltBy(elevation, dy);
    drag.x = e.clientX;
    drag.y = e.clientY;
    idleUntil = performance.now() + 3000;
  };
  const endDrag = () => {
    drag = null;
    canvas.style.cursor = 'grab';
    idleUntil = performance.now() + 3000;
  };
  const onCancel = (e: PointerEvent) => {
    if (drag?.id === e.pointerId) endDrag();
  };
  const onRelease = (e: PointerEvent) => {
    if (drag?.id !== e.pointerId) return;
    const start = drag.start;
    endDrag();
    if (mode !== 'drag' || !start || stage.watching || stage.explosion > 0 || Math.hypot(e.clientX - start.x, e.clientY - start.y) >= TAP_SLOP) return;
    const hit = pickAt(e);
    if (hit && stage.isTool(hit)) {
      if (pulledId) {
        pull(null);
        tap.picked(null);
      }
      hover(hit); // the whole tool glows until the next press
      return;
    }
    const next = hit === pulledId ? null : hit; // the same one again puts it back
    if (next === pulledId) return; // nothing out, nothing hit
    pull(next);
    tap.picked(next);
  };
  // A finger "leaves" the moment it lifts, which would take a tapped tool's glow straight off.
  const onLeave = (e: PointerEvent) => e.pointerType === 'mouse' && hover(null);
  function hover(id: string | null): void {
    stage.hover(id);
    canvas.style.cursor = id ? 'pointer' : 'grab';
  }

  function takeOrbit(): void {
    stopSpin();
    if (!cameraMove) return;
    if (distance !== undefined) wanted = distance; // grabbed mid-move: it stays where it is
    angle = rig.rotation.y;
    extra = 0;
    cameraMove = undefined;
  }

  // Use touch events for a pair so a non-passive listener can take the gesture before the browser pans.
  // A single touch still uses pointer events and the browser's pan-y behaviour.
  function touchPair(touches: TouchList) {
    if (touches.length !== 2) return null;
    const [a, b] = [touches[0], touches[1]];
    return { y: (a.clientY + b.clientY) / 2, span: Math.hypot(a.clientX - b.clientX, a.clientY - b.clientY) };
  }
  let pair: ReturnType<typeof touchPair> = null;
  const onTouchChange = (e: TouchEvent) => {
    if (e.targetTouches.length >= 2) {
      endDrag(); // neither finger can become a tap, even if the other lifts first
      if (mode === 'drag' && e.cancelable) e.preventDefault();
    }
    pair = touchPair(e.targetTouches);
  };
  const onTouchMove = (e: TouchEvent) => {
    const next = touchPair(e.targetTouches);
    if (!pair || !next) return;
    e.preventDefault();
    takeOrbit();
    if (pair.span && next.span && pair.span !== next.span) zoomTo(clampZoom(zoom * pair.span / next.span));
    if (pair.y !== next.y) elevation = tiltBy(elevation, next.y - pair.y);
    pair = next;
  };
  const onWheel = (e: WheelEvent) => {
    if (!stage.framing || !e.deltaY || !e.cancelable) return;
    const notches = e.deltaY / (e.deltaMode === 1 ? 3 : e.deltaMode === 2 ? 1 : 100);
    const target = clampZoom(zoom * Math.pow(1.1, notches));
    if (target === zoom) return; // let the page scroll once the camera reaches this end
    e.preventDefault();
    zoomTo(target);
  };

  // pan-y: a vertical swipe with one finger still scrolls the page.
  // A still takes no input at all, so none of this is set up for it.
  const frameElement = canvas.parentElement ?? canvas;
  if (!still) {
    canvas.style.touchAction = 'pan-y';
    canvas.style.cursor = 'grab';
    canvas.addEventListener('pointerdown', onDown);
    canvas.addEventListener('pointermove', onMove);
    canvas.addEventListener('pointerup', onRelease);
    canvas.addEventListener('pointercancel', onCancel);
    canvas.addEventListener('lostpointercapture', onCancel);
    canvas.addEventListener('pointerleave', onLeave);
    canvas.addEventListener('touchstart', onTouchChange, { passive: mode !== 'drag' });
  }
  if (mode === 'drag') {
    canvas.addEventListener('touchmove', onTouchMove, { passive: false });
    canvas.addEventListener('touchend', onTouchChange);
    canvas.addEventListener('touchcancel', onTouchChange);
    frameElement.addEventListener('wheel', onWheel, { passive: false });
  }
  if (mode === 'hero') window.addEventListener('scroll', onScroll, { passive: true });

  // The browser took the drawing surface away: the page shows its no-3D picture instead.
  const onLost = (e: Event) => {
    e.preventDefault();
    tap.lost();
  };
  canvas.addEventListener('webglcontextlost', onLost);

  // Skip rendering while off-screen or in a hidden tab.
  let visible = true;
  let paused = false;
  let phase = 0; // the hero's sway: advances only while it is moving, so it resumes where it left off
  let follow: HTMLElement | null = null;
  const intersectionObserver = new IntersectionObserver(
    (entries) => {
      visible = entries.at(-1)!.isIntersecting; // a busy page gets several changes at once: the last is now
      if (!visible) endWatch(); // off screen: nobody is watching
    },
  );
  intersectionObserver.observe(canvas);

  // Watch it build (CR-16): the page hears each caption, and when play ends, however it ends.
  let told: string | null = null;
  function tellCaption(): void {
    const now = stage.watching ? stage.caption : null;
    if (now === told) return;
    told = now;
    tap.caption(now);
  }
  function endWatch(): void {
    stage.finish(performance.now());
    tellCaption();
  }

  let last = performance.now();
  let frame = 0;

  function tick(now: number): void {
    frame = requestAnimationFrame(tick);
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!visible || document.hidden) return;

    stage.tick(now);
    const move = cameraMove;
    const k = move ? ease((now - move.start) / (1000 * VIEW_SECONDS)) : 1;
    if (move) {
      elevation = THREE.MathUtils.lerp(move.elevation, move.to, k);
      if (k === 1) {
        cameraMove = undefined;
        fittedFor = ''; // fit the view it arrived at
      }
    }
    if (zoomMove) {
      const progress = ease((now - zoomMove.start) / (1000 * zoomMove.seconds));
      zoom = THREE.MathUtils.lerp(zoomMove.from, zoomTarget, progress);
      if (progress === 1) zoomMove = undefined;
    }
    tellCaption();
    easeLimits();

    let target = angle + extra;
    if (mode === 'hero') {
      if (!reduced && !paused && !drag && !stage.watching && now > idleUntil) phase += dt * SWAY_RATE;
      if (!reduced) target += SWAY * Math.sin(phase);
    } else if (!reduced && !touched) angle += dt * AUTO_SPIN;
    // Reduced motion lands every move at once, like the scale below; the easing is per frame, so on a slow
    // (software) renderer it would keep the picture changing for seconds after the model is up.
    rig.rotation.y = move
      ? THREE.MathUtils.lerp(move.yaw, target, k)
      : reduced ? target : rig.rotation.y + (target - rig.rotation.y) * 0.08;
    rig.position.x = reduced ? offsetX : rig.position.x + (offsetX - rig.position.x) * 0.1;
    const scale = reduced ? targetScale : rig.scale.x + (targetScale - rig.scale.x) * 0.15;
    rig.scale.setScalar(Math.max(scale, 0.001));
    place(true); // after the turn, so the fit is for the yaw being drawn
    renderer.render(scene, camera);
    const group = zoomControls?.element();
    controls = group?.offsetWidth ? {
      left: group.offsetLeft, right: group.offsetLeft + group.offsetWidth,
      top: group.offsetTop, bottom: group.offsetTop + group.offsetHeight,
    } : null;
    placeLabels();
    placePopup();
    placeFollow();
  }

  // The build's right edge at mid-height on its front face, and its width across the front, on screen. The handle
  // sits on the first and a drag counts steps in the second.
  const edgeAt = new THREE.Vector3();
  function screenOf(x: number, y: number, z: number): { x: number; y: number } {
    model.localToWorld(edgeAt.set(x, y, z));
    edgeAt.project(camera);
    return { x: ((edgeAt.x + 1) / 2) * canvas.clientWidth, y: ((1 - edgeAt.y) / 2) * canvas.clientHeight };
  }
  function edge(): { x: number; y: number; width: number } | null {
    const f = stage.framing;
    if (!f) return null;
    camera.updateMatrixWorld();
    const y = (f.min.y + f.max.y) / 2;
    const right = screenOf(f.max.x, y, f.max.z);
    const left = screenOf(f.min.x, y, f.max.z);
    return { x: right.x, y: right.y, width: Math.abs(right.x - left.x) };
  }
  function placeFollow(): void {
    const at = follow && edge();
    if (!follow || !at) return;
    follow.style.transform = `translate(${at.x}px, ${at.y}px) translate(-50%, -50%)`;
    follow.style.opacity = String(rig.scale.x); // fades with the model, like the labels
  }

  // Each label is centred on its line's middle on screen, so it follows the model as it spins and always
  // upright. It is hidden when its line isn't shown, or (in drag mode) when part of the model is between it and the
  // camera (ST-09). Kept inside the canvas whatever the spin, so a phone never clips it.
  const world = new THREE.Vector3();
  const onScreen = new THREE.Vector3();
  const toLabel = new THREE.Vector3();
  const raycaster = new THREE.Raycaster();
  const blockers: THREE.Object3D[] = [];
  function placeLabels(): void {
    camera.updateMatrixWorld();
    blockers.length = 0;
    model.traverseVisible((o) => {
      if ((o as THREE.Mesh).isMesh && !o.userData['context']) blockers.push(o);
    });
    for (const d of DIMENSIONS) {
      const label = labels[d];
      if (!stage.framing || !shows(d)) {
        label.style.visibility = 'hidden'; // no model, no label
        continue;
      }
      model.localToWorld(world.copy(lines[d].middle));
      toLabel.copy(world).sub(camera.position);
      raycaster.far = toLabel.length();
      raycaster.set(camera.position, toLabel.normalize());
      // drag only: the home hero keeps its always-shown floor label (ST-09 requirement 5)
      const behind = mode === 'drag' && raycaster.intersectObjects(blockers, false).length > 0;
      label.style.visibility = behind ? 'hidden' : 'visible';
      if (behind) continue;
      putLabel(label, world);
    }
    placeLimitLabels();
  }

  // The label centred on a point in the world, kept inside the canvas, and faded with the model.
  function putLabel(label: HTMLElement, at: THREE.Vector3): void {
    onScreen.copy(at).project(camera);
    if (onScreen.z > 1) {
      label.style.visibility = 'hidden'; // behind the camera (zoomed right in), where the projection is mirrored
      return;
    }
    const halfW = label.offsetWidth / 2;
    const halfH = label.offsetHeight / 2;
    const centreX = Math.min(Math.max(((onScreen.x + 1) / 2) * canvas.clientWidth, halfW), canvas.clientWidth - halfW);
    const centreY = Math.min(Math.max(((1 - onScreen.y) / 2) * canvas.clientHeight, halfH), canvas.clientHeight - halfH);
    const { x, y } = clearControls(centreX - halfW, centreY - halfH, halfW * 2, halfH * 2);
    label.style.transform = `translate(${x + halfW}px, ${y + halfH}px) translate(-50%, -50%)`;
    label.style.opacity = String(rig.scale.x); // fades with the model when it's scaled away
  }

  // The limit labels (ST-08) sit on their edges and show whenever their limit is drawn. The edges are behind the build,
  // so unlike the dimension labels they aren't hidden when the model is in front (they carry their own backing).
  function placeLimitLabels(): void {
    if (!box?.group.visible) return;
    for (const a of LIMIT_AXES) {
      if (shown[a] === undefined) continue;
      limitLabels[a].style.visibility = 'visible';
      putLabel(limitLabels[a], model.localToWorld(world.copy(limitAt[a])));
    }
  }
  if (!still) frame = requestAnimationFrame(tick); // a still is drawn once, by `snapshot`

  return {
    setParts,
    setOpen(open) {
      stage.setOpen(open, performance.now());
    },
    snapshot() {
      stage.tick(performance.now());
      place();
      rig.rotation.y = angle;
      renderer.render(scene, camera);
      return canvas.toDataURL(); // in the same task as the render, so the buffer is still there
    },
    setOffsetX(inches) {
      offsetX = inches;
    },
    setHidden(hidden) {
      targetScale = hidden ? 0 : 1;
    },
    setFollow(element) {
      follow = element;
    },
    setPaused(value) {
      paused = value;
    },
    edge,
    putBack() {
      if (pulledId) pull(null);
    },
    watch(steps, total) {
      if (pulledId) pull(null);
      const playing = stage.watch(steps, performance.now(), total);
      tellCaption();
      return playing;
    },
    endWatch,
    screenPointOf(id) {
      const b = screenBox(id);
      return b && { x: (b.left + b.right) / 2, y: (b.top + b.bottom) / 2 };
    },
    setLimits,
    setDirection,
    resetView,
    zoomBy(factor) {
      zoomTo(clampZoom(zoomTarget * factor), 0.3);
    },
    cameraDistance() {
      const f = stage.cameraFraming;
      if (!f || distance === undefined) return null;
      return { fitted: distance, distance: Math.hypot(camera.position.y - f.centre.y, camera.position.z) };
    },
    cameraDirection,
    project({ x, y, z }) {
      camera.updateMatrixWorld();
      model.localToWorld(edgeAt.set(x, y, z)).project(camera);
      return { x: (edgeAt.x + 1) * 50, y: (1 - edgeAt.y) * 50 };
    },
    setPose(pose, animate) {
      stage.setPose(pose, performance.now(), animate);
      if (pose === 'exploded') hover(null);
    },
    setView(preset) {
      cameraMove = undefined;
      elevation = preset === 'top' ? Math.atan2(0.98, 0.2) : START.elevation;
      touched = true;
      extra = 0;
      angle = PRESETS[preset];
      view = preset;
      fittedFor = '';
      place();
    },
    dispose() {
      cancelAnimationFrame(frame);
      resizeObserver.disconnect();
      intersectionObserver.disconnect();
      window.removeEventListener('scroll', onScroll);
      canvas.removeEventListener('webglcontextlost', onLost);
      canvas.removeEventListener('pointerdown', onDown);
      canvas.removeEventListener('pointermove', onMove);
      canvas.removeEventListener('pointerup', onRelease);
      canvas.removeEventListener('pointercancel', onCancel);
      canvas.removeEventListener('lostpointercapture', onCancel);
      canvas.removeEventListener('pointerleave', onLeave);
      canvas.removeEventListener('touchstart', onTouchChange);
      canvas.removeEventListener('touchmove', onTouchMove);
      canvas.removeEventListener('touchend', onTouchChange);
      canvas.removeEventListener('touchcancel', onTouchChange);
      frameElement.removeEventListener('wheel', onWheel);
      stage.dispose();
      DIMENSIONS.forEach((d) => lines[d].geometry.dispose());
      box?.group.traverse((o) => {
        if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) {
          o.geometry.dispose();
          (o.material as THREE.Material).dispose();
        }
      });
      look.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
      // A still's canvas stays on the page (hidden), so free its drawing surface now, not when the page goes.
      if (still) renderer.forceContextLoss();
    },
  };
}
