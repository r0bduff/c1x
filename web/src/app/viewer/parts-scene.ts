/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import type { Extent, Part } from '../api/models';
import { FOV, cameraDistance } from './framing';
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

export interface PartsScene {
  /**
   * The parts to draw and the engine's extent of them: the camera and the floor line follow the extent.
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

/** `label` is the page element holding the floor line's text; the scene only moves it next to the line. */
export function createPartsScene(
  canvas: HTMLCanvasElement,
  mode: ViewerMode,
  label: HTMLElement,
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
  // The orange floor line in front of the build, with end ticks: three segments, moved as the framing eases.
  const linePoints = new THREE.BufferAttribute(new Float32Array(18), 3);
  const lineGeometry = new THREE.BufferGeometry().setAttribute('position', linePoints);
  const line = new THREE.LineSegments(lineGeometry, dimensionMaterial);
  line.frustumCulled = false; // its bounds are never recomputed as it moves
  model.add(line);
  const lineMiddle = new THREE.Vector3(); // the floor line's middle, in the model's own space

  function setParts(list: Part[], extent: Extent | null): void {
    stage.setParts(list, extent, performance.now());
    place();
  }

  // Put the build, the floor line and the camera where the stage's framing says. The framing is the engine's
  // extent (finished outlines), not the parts' boxes: a braced part's box includes waste cut off its ends
  // (MV-D11). It eases to a new build's, so the camera centres and refits as the model changes (ST-07).
  function place(): void {
    const f = stage.framing;
    line.visible = !!f;
    if (!f) return; // nothing to draw: no stand-in geometry (MV-D5)
    const { x0, x1, z } = f.line;
    [[x0, z], [x1, z], [x0, z + 4], [x0, z - 4], [x1, z + 4], [x1, z - 4]].forEach(([x, zz], i) =>
      linePoints.setXYZ(i, x, 0.2, zz),
    );
    linePoints.needsUpdate = true;
    lineMiddle.set((x0 + x1) / 2, 0.2, z);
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
    placeLabel();
  }

  // The floor line's text sits just below the line's middle on screen, so it follows the model as it
  // spins and always lies inside the canvas (the line is inside the framed sphere).
  const onScreen = new THREE.Vector3();
  function placeLabel(): void {
    if (!stage.framing) {
      label.style.opacity = '0'; // no model, no label
      return;
    }
    camera.updateMatrixWorld();
    model.localToWorld(onScreen.copy(lineMiddle)).project(camera);
    const x = ((onScreen.x + 1) / 2) * canvas.clientWidth;
    const y = ((1 - onScreen.y) / 2) * canvas.clientHeight;
    label.style.transform = `translate(${x}px, ${y}px) translate(-50%, 6px)`;
    label.style.opacity = String(rig.scale.x); // fades with the model when it's scaled away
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
      lineGeometry.dispose();
      look.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
    },
  };
}
