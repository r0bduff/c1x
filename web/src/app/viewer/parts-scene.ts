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
  /** Sideways shift in inches (home desktop: 48, phones: 0). Eases into place. */
  setOffsetX(inches: number): void;
  /** Scale the model away (true) or back (false), e.g. when the home switcher shows a plan that isn't ready. */
  setHidden(hidden: boolean): void;
  dispose(): void;
}

/**
 * `labels` are the page elements holding each dimension's text; the scene only moves them onto their lines.
 * The home hero draws just the width line; the configurator draws all three, by view (ST-09, MV-D14).
 */
export function createPartsScene(
  canvas: HTMLCanvasElement,
  mode: ViewerMode,
  labels: Record<Dimension, HTMLElement>,
): PartsScene {
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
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
  const shows = (d: Dimension) => (mode === 'hero' ? d === 'width' : SHOWN[view].includes(d));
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

  const onScroll = () => {
    const y = window.scrollY;
    if (lastScrollY !== null) extra += (y - lastScrollY) * 0.006;
    lastScrollY = y;
  };
  const onDown = (e: PointerEvent) => {
    dragging = true;
    touched = true;
    dragX = e.clientX;
    canvas.style.cursor = 'grabbing';
    canvas.setPointerCapture(e.pointerId);
  };
  const onMove = (e: PointerEvent) => {
    if (!dragging) return;
    extra += (e.clientX - dragX) * 0.01;
    dragX = e.clientX;
    idleUntil = performance.now() + 3000;
  };
  const onUp = () => {
    dragging = false;
    canvas.style.cursor = 'grab';
    idleUntil = performance.now() + 3000;
  };

  // pan-y: on phones a vertical swipe still scrolls the page; only sideways drags turn the model.
  canvas.style.touchAction = 'pan-y';
  canvas.style.cursor = 'grab';
  canvas.addEventListener('pointerdown', onDown);
  canvas.addEventListener('pointermove', onMove);
  canvas.addEventListener('pointerup', onUp);
  canvas.addEventListener('pointercancel', onUp);
  if (mode === 'hero') window.addEventListener('scroll', onScroll, { passive: true });

  // Skip rendering while off-screen.
  let visible = true;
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
    if (!visible) return;

    stage.tick(now);
    place();

    const spinning = mode === 'hero' ? !dragging && now > idleUntil : !touched;
    if (!reduced && spinning) angle += dt * AUTO_SPIN;
    // Reduced motion lands every move at once, like the scale below; the easing is per frame, so on a slow
    // (software) renderer it would keep the picture changing for seconds after the model is up.
    rig.rotation.y = reduced ? angle + extra : rig.rotation.y + (angle + extra - rig.rotation.y) * 0.08;
    rig.position.x = reduced ? offsetX : rig.position.x + (offsetX - rig.position.x) * 0.1;
    const scale = reduced ? targetScale : rig.scale.x + (targetScale - rig.scale.x) * 0.15;
    rig.scale.setScalar(Math.max(scale, 0.001));
    renderer.render(scene, camera);
    placeLabels();
  }

  // Each label is centred on its line's middle on screen, so it follows the model as it spins and always
  // upright. It is hidden when its line isn't shown, or (on /tote-wall) when part of the model is between it and the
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
  frame = requestAnimationFrame(tick);

  return {
    setParts,
    setOffsetX(inches) {
      offsetX = inches;
    },
    setHidden(hidden) {
      targetScale = hidden ? 0 : 1;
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
      canvas.removeEventListener('pointerdown', onDown);
      canvas.removeEventListener('pointermove', onMove);
      canvas.removeEventListener('pointerup', onUp);
      canvas.removeEventListener('pointercancel', onUp);
      stage.dispose();
      DIMENSIONS.forEach((d) => lines[d].geometry.dispose());
      look.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
    },
  };
}
