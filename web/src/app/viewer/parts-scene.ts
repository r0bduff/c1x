/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import type { Part } from '../api/models';
import { Look, Motion, buildPart, createLook, motionFor } from './part-shapes';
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
const FOV = 30; // degrees, top to bottom
const PART_SECONDS = 0.55; // one part's arrival
const LOAD_SECONDS = 2; // the whole build, first part starting to last part landed

export interface PartsScene {
  setParts(parts: Part[]): void;
  setView(preset: ViewerPreset): void;
  /** Sideways shift in inches (home desktop: 48, phones: 0). Eases into place. */
  setOffsetX(inches: number): void;
  /** Scale the model away (true) or back (false), e.g. when the home switcher shows a plan that isn't ready. */
  setHidden(hidden: boolean): void;
  dispose(): void;
}

interface AnimatedPart {
  holder: THREE.Group;
  home: THREE.Vector3;
  motion: Motion;
  delay: number;
}

export function createPartsScene(canvas: HTMLCanvasElement, mode: ViewerMode): PartsScene {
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

  let parts: AnimatedPart[] = [];
  let start = performance.now();
  let framing = { radius: 72.5, centreY: 38 }; // set from the parts in setParts

  function disposeModel(): void {
    model.traverse((o) => {
      if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) o.geometry.dispose();
    });
    model.clear();
    // Container pieces are shared per size; free them with the model so sizes no longer drawn don't pile up.
    look.shapes.forEach((pieces) => pieces.forEach((p) => p.geometry.dispose()));
    look.shapes.clear();
    parts = [];
  }

  function setParts(list: Part[]): void {
    disposeModel();
    if (list.length === 0) return; // nothing to draw, and no stand-in geometry (MV-D5)

    // Arrival order: by step, then as listed, spread evenly so the whole build lands in about 2 s.
    const order = list.map((_, i) => i).sort((a, b) => list[a].step - list[b].step || a - b);
    const spread = Math.max(LOAD_SECONDS - PART_SECONDS, 0) / Math.max(list.length - 1, 1);
    const rank = new Map(order.map((i, r) => [i, r]));
    parts = list.map((part, i) => {
      const holder = buildPart(part, look);
      model.add(holder);
      return {
        holder,
        home: holder.position.clone(),
        motion: motionFor(part),
        delay: rank.get(i)! * spread,
      };
    });

    // The box around every part: it sets the floor dimension line and the camera framing.
    const box = new THREE.Box3();
    for (const p of list) {
      box.expandByPoint(new THREE.Vector3(p.min.x, p.min.y, p.min.z));
      box.expandByPoint(
        new THREE.Vector3(p.min.x + p.size.x, p.min.y + p.size.y, p.min.z + p.size.z),
      );
    }
    // Orange dimension line on the floor in front of the build, with end ticks.
    const z = box.min.z - 8;
    const points = [
      [box.min.x, z],
      [box.max.x, z],
      [box.min.x, z + 4],
      [box.min.x, z - 4],
      [box.max.x, z + 4],
      [box.max.x, z - 4],
    ].map(([x, zz]) => new THREE.Vector3(x, 0.2, zz));
    model.add(
      new THREE.LineSegments(new THREE.BufferGeometry().setFromPoints(points), dimensionMaterial),
    );

    // Centre the footprint on the spin axis.
    const centre = box.getCenter(new THREE.Vector3());
    model.position.set(-centre.x, 0, -centre.z);
    framing = { radius: box.getSize(new THREE.Vector3()).length() / 2, centreY: centre.y };
    fit();
    start = performance.now(); // replay the assembly
  }

  // Keep the whole build in frame at any aspect ratio (narrow screens pull the camera back).
  function fit(): void {
    const w = canvas.clientWidth || 1;
    const h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    const vertical = (FOV * Math.PI) / 180 / 2;
    const horizontal = Math.atan(Math.tan(vertical) * camera.aspect);
    const dist = (framing.radius * 1.15) / Math.sin(Math.min(vertical, horizontal));
    camera.position.set(0, framing.centreY + dist * 0.29, dist);
    camera.lookAt(0, framing.centreY, 0);
    camera.updateProjectionMatrix();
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

  const ease = (k: number) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);
  let last = performance.now();
  let frame = 0;

  function tick(now: number): void {
    frame = requestAnimationFrame(tick);
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!visible) return;

    const t = (now - start) / 1000;
    for (const p of parts) {
      const k = reduced ? 1 : ease((t - p.delay) / PART_SECONDS);
      p.holder.visible = k > 0;
      if (p.motion === 'grow') {
        // Scale about the floor (y = 0), so a part that starts above the floor rises with it.
        p.holder.scale.y = Math.max(k, 0.001);
        p.holder.position.y = p.home.y * k;
      } else if (p.motion === 'drop') {
        p.holder.position.y = p.home.y + (1 - k) * 40;
      } else {
        p.holder.position.z = p.home.z + (1 - k) * 60;
      }
    }

    const spinning = mode === 'hero' ? !dragging && now > idleUntil : !touched;
    if (!reduced && spinning) angle += dt * AUTO_SPIN;
    rig.rotation.y += (angle + extra - rig.rotation.y) * 0.08;
    rig.position.x += (offsetX - rig.position.x) * 0.1;
    const scale = reduced ? targetScale : rig.scale.x + (targetScale - rig.scale.x) * 0.15;
    rig.scale.setScalar(Math.max(scale, 0.001));
    renderer.render(scene, camera);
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
      disposeModel();
      look.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
    },
  };
}
