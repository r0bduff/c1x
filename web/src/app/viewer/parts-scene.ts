/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import type { Extent, Part } from '../api/models';
import { Dimension, FOV, cameraDistance, dimensionLines } from './framing';
import { ModelStage } from './model-stage';
import { Look, createLook } from './part-shapes';
import { ViewerMode, ViewerPreset } from './viewer-types';

// three.js needs numbers, not CSS variables. Each matches a brand token (web/src/styles/c1x-tokens.css).
const COLORS = {
  dimension: 0xf47a3c, // --orange
  gridMajor: 0xd9d7d0, // --hairline
  gridMinor: 0xe8e6e0,
};

const AUTO_SPIN = 0.18; // radians per second
const START_ANGLE = -0.5;
// The hero (EP-Home-and-About/ST-04) sways around the three-quarter front view instead of spinning, and a drag or the
// scroll can turn it only this far either way, so the front and the handle on the right edge stay in view.
const SWAY = 0.25; // radians either side of the start angle
const SWAY_RATE = 0.5; // radians per second of the sway's own cycle
const TURN_LIMIT = 0.6; // radians either side, from drags and scrolling together
const PRESETS: Record<ViewerPreset, number> = { iso: -0.5, front: 0, side: -Math.PI / 2 };
const DIMENSIONS: Dimension[] = ['width', 'height', 'depth'];
// Which dimension lines each view shows (ST-09): the ones that lie across the view, not along the line of sight.
const SHOWN: Record<ViewerPreset, Dimension[]> = {
  iso: DIMENSIONS,
  front: ['width', 'height'],
  side: ['depth', 'height'],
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
  setParts(parts: Part[], extent: Extent | null): void;
  setView(preset: ViewerPreset): void;
  /** `still` mode: the finished build as a PNG data URL, drawn once at the 3D view. Call it before `dispose`. */
  snapshot(): string;
  /** Sideways shift in inches (home desktop: 48, phones: 0). Eases into place. */
  setOffsetX(inches: number): void;
  /** Scale the model away (true) or back (false), e.g. when the home switcher shows a plan that isn't ready. */
  setHidden(hidden: boolean): void;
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
  lost(): void;
}

/** A touch or click that moves less than this many px is a tap; more is a drag (ST-10). */
const TAP_SLOP = 10;

/**
 * `labels` are the page elements holding each dimension's text; the scene only moves them onto their lines.
 * The home hero draws just the width line; the configurator draws all three, by view (ST-09, MV-D14).
 * In `drag` mode a tap on a container slides it out and `tap.picked` hears about it (ST-10); the hero has no taps.
 */
export function createPartsScene(
  canvas: HTMLCanvasElement,
  mode: ViewerMode,
  labels: Record<Dimension, HTMLElement>,
  tap: TapTarget,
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

  const look: Look = createLook();
  const dimensionMaterial = new THREE.LineBasicMaterial({ color: COLORS.dimension });

  const stage = new ModelStage(model, look, reduced);
  // The orange dimension lines just outside the build, each with end ticks: three segments of two points and
  // four tick points, moved as the framing eases.
  let view: ViewerPreset = 'iso';
  const shows = (d: Dimension) => (still ? false : mode === 'hero' ? d === 'width' : SHOWN[view].includes(d));
  const lines = {} as Record<Dimension, DrawnLine>;
  for (const d of DIMENSIONS) {
    const points = new THREE.BufferAttribute(new Float32Array(18), 3);
    const geometry = new THREE.BufferGeometry().setAttribute('position', points);
    const object = new THREE.LineSegments(geometry, dimensionMaterial);
    object.frustumCulled = false; // its bounds are never recomputed as it moves
    model.add(object);
    lines[d] = { points, geometry, object, middle: new THREE.Vector3() };
  }

  function setParts(list: Part[], extent: Extent | null): void {
    pulledId = null; // the stage's new parts start in place; the page closes its pop-up itself
    stage.setParts(list, extent, performance.now());
    place();
  }

  // Put the build, the dimension lines and the camera where the stage's framing says. The framing is the engine's
  // extent (finished outlines), not the parts' boxes: a braced part's box includes waste cut off its ends
  // (MV-D11). It eases to a new build's, so the camera centres and refits as the model changes (ST-07).
  function place(): void {
    const f = stage.framing;
    const drawn = f && dimensionLines(f);
    for (const d of DIMENSIONS) {
      lines[d].object.visible = !!drawn && shows(d); // nothing to draw: no stand-in geometry (MV-D5)
      if (!drawn) continue;
      const { from, to, ticks } = drawn[d];
      [from, to, ...ticks].forEach((p, i) => lines[d].points.setXYZ(i, p.x, p.y, p.z));
      lines[d].points.needsUpdate = true;
      lines[d].middle.set((from.x + to.x) / 2, (from.y + to.y) / 2, (from.z + to.z) / 2);
    }
    if (!f) return;
    model.position.set(-f.centre.x, 0, -f.centre.z); // the footprint's centre on the spin axis
    // Pull back far enough to keep the whole build in frame at any aspect ratio (narrow screens pull back).
    const dist = cameraDistance(f.radius, camera.aspect);
    camera.position.set(0, f.centre.y + dist * 0.29, dist);
    camera.lookAt(0, f.centre.y, 0);
  }

  function fit(): void {
    const w = canvas.clientWidth || 1;
    const h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
    place();
  }
  const resizeObserver = new ResizeObserver(fit);
  resizeObserver.observe(canvas);
  fit();

  // Rotation: slow auto-spin, plus drag (both modes) and scroll (hero), eased toward the target.
  let angle = START_ANGLE;
  let extra = 0;
  let touched = false;
  let lastScrollY: number | null = null;
  let dragging = false;
  let dragX = 0;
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
  let downAt: { x: number; y: number } | null = null;

  function pickAt(e: PointerEvent): string | null {
    const r = canvas.getBoundingClientRect();
    pointer.set(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1);
    picker.setFromCamera(pointer, camera);
    return stage.pick(picker);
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

  // The pop-up sits beside the part, on the side with room, and follows it as it slides and turns. On a phone the
  // page's CSS ignores these and docks it as a bottom sheet.
  function placePopup(): void {
    const b = pulledId && screenBox(pulledId);
    if (!b) return;
    const { offsetWidth: w, offsetHeight: h } = tap.popup;
    const gap = 8;
    const x = b.right + gap + w <= canvas.clientWidth ? b.right + gap : Math.max(b.left - gap - w, 0);
    const y = Math.min(Math.max((b.top + b.bottom) / 2 - h / 2, 0), Math.max(canvas.clientHeight - h, 0));
    tap.popup.style.setProperty('--popup-x', `${x}px`);
    tap.popup.style.setProperty('--popup-y', `${y}px`);
  }

  const onDown = (e: PointerEvent) => {
    hover(null); // a drag swings the hovered part away; the glow shouldn't follow it
    dragging = true;
    touched = true;
    dragX = e.clientX;
    // Only the main button or first finger can make a tap: not a right-click, and not the second finger of a pinch.
    downAt = e.isPrimary && e.button === 0 ? { x: e.clientX, y: e.clientY } : null;
    canvas.style.cursor = 'grabbing';
    canvas.setPointerCapture(e.pointerId);
  };
  const onMove = (e: PointerEvent) => {
    if (!dragging) {
      if (mode === 'drag' && e.pointerType === 'mouse') hover(pickAt(e));
      return;
    }
    // Once it has gone past the slop it is a drag, even if it ends back where it began.
    if (downAt && Math.hypot(e.clientX - downAt.x, e.clientY - downAt.y) >= TAP_SLOP) downAt = null;
    turn((e.clientX - dragX) * 0.01);
    dragX = e.clientX;
    idleUntil = performance.now() + 3000;
  };
  const onUp = () => {
    dragging = false;
    canvas.style.cursor = 'grab';
    idleUntil = performance.now() + 3000;
  };
  const onRelease = (e: PointerEvent) => {
    onUp();
    const start = downAt;
    downAt = null;
    if (mode !== 'drag' || !start || Math.hypot(e.clientX - start.x, e.clientY - start.y) >= TAP_SLOP) return;
    const hit = pickAt(e);
    const next = hit === pulledId ? null : hit; // the same one again puts it back
    if (next === pulledId) return; // nothing out, nothing hit
    pull(next);
    tap.picked(next);
  };
  const onLeave = () => hover(null);
  function hover(id: string | null): void {
    stage.hover(id);
    canvas.style.cursor = id ? 'pointer' : 'grab';
  }

  // pan-y: on phones a vertical swipe still scrolls the page; only sideways drags turn the model.
  // A still takes no input at all, so none of this is set up for it.
  if (!still) {
    canvas.style.touchAction = 'pan-y';
    canvas.style.cursor = 'grab';
    canvas.addEventListener('pointerdown', onDown);
    canvas.addEventListener('pointermove', onMove);
    canvas.addEventListener('pointerup', onRelease);
    canvas.addEventListener('pointercancel', onUp); // the browser took the touch to scroll the page: not a tap
    canvas.addEventListener('pointerleave', onLeave);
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
    ([entry]) => (visible = entry.isIntersecting),
  );
  intersectionObserver.observe(canvas);

  let last = performance.now();
  let frame = 0;

  function tick(now: number): void {
    frame = requestAnimationFrame(tick);
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!visible || document.hidden) return;

    stage.tick(now);
    place();

    let target = angle + extra;
    if (mode === 'hero') {
      if (!reduced && !paused && !dragging && now > idleUntil) phase += dt * SWAY_RATE;
      if (!reduced) target += SWAY * Math.sin(phase);
    } else if (!reduced && !touched) angle += dt * AUTO_SPIN;
    // Reduced motion lands every move at once, like the scale below; the easing is per frame, so on a slow
    // (software) renderer it would keep the picture changing for seconds after the model is up.
    rig.rotation.y = reduced ? target : rig.rotation.y + (target - rig.rotation.y) * 0.08;
    rig.position.x = reduced ? offsetX : rig.position.x + (offsetX - rig.position.x) * 0.1;
    const scale = reduced ? targetScale : rig.scale.x + (targetScale - rig.scale.x) * 0.15;
    rig.scale.setScalar(Math.max(scale, 0.001));
    renderer.render(scene, camera);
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
    model.traverseVisible((o) => (o as THREE.Mesh).isMesh && blockers.push(o));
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
      onScreen.copy(world).project(camera);
      const halfW = label.offsetWidth / 2;
      const halfH = label.offsetHeight / 2;
      const x = Math.min(Math.max(((onScreen.x + 1) / 2) * canvas.clientWidth, halfW), canvas.clientWidth - halfW);
      const y = Math.min(Math.max(((1 - onScreen.y) / 2) * canvas.clientHeight, halfH), canvas.clientHeight - halfH);
      label.style.transform = `translate(${x}px, ${y}px) translate(-50%, -50%)`;
      label.style.opacity = String(rig.scale.x); // fades with the model when it's scaled away
    }
  }
  if (!still) frame = requestAnimationFrame(tick); // a still is drawn once, by `snapshot`

  return {
    setParts,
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
    screenPointOf(id) {
      const b = screenBox(id);
      return b && { x: (b.left + b.right) / 2, y: (b.top + b.bottom) / 2 };
    },
    setView(preset) {
      touched = true;
      extra = 0;
      angle = PRESETS[preset];
      view = preset;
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
      canvas.removeEventListener('pointercancel', onUp);
      canvas.removeEventListener('pointerleave', onLeave);
      stage.dispose();
      DIMENSIONS.forEach((d) => lines[d].geometry.dispose());
      look.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
      // A still's canvas stays on the page (hidden), so free its drawing surface now, not when the page goes.
      if (still) renderer.forceContextLoss();
    },
  };
}
