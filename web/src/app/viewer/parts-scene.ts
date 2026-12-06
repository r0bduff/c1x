/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import { ViewerBox, ViewerMode, ViewerPreset } from './viewer-box';

// three.js needs numbers, not CSS variables. Each matches a brand token (docs/design/brand/tokens.json).
const COLORS = {
  lumber: 0xc9a46a, // --pine
  edge: 0x55575b, // --graphite
  contextBody: 0x3a3b3f, // charcoal tote body
  contextLid: 0xf47a3c, // --orange
  dimension: 0xf47a3c, // --orange
  gridMajor: 0xd9d7d0, // --hairline
  gridMinor: 0xe8e6e0,
};

const AUTO_SPIN = 0.18; // radians per second
const START_ANGLE = -0.5;
/** Bounding-sphere radius (in) of the golden 5 bay × 5 row wall plus its floor dimension line; the camera framing was tuned on it. */
const GOLDEN_RADIUS = 72.5;
const PRESETS: Record<ViewerPreset, number> = { iso: -0.5, front: 0, side: -Math.PI / 2 };

export interface PartsScene {
  setBoxes(boxes: ViewerBox[], overallWidth: number): void;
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
  height: number;
  assemble: ViewerBox['assemble'];
  delay: number;
}

export function createPartsScene(canvas: HTMLCanvasElement, mode: ViewerMode): PartsScene {
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(30, 1, 1, 4000);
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

  const material = (color: number) => new THREE.MeshStandardMaterial({ color, roughness: 0.85, metalness: 0 });
  const materials: Record<ViewerBox['kind'], THREE.Material> = {
    upright: material(COLORS.lumber),
    rail: material(COLORS.lumber),
    'context-body': material(COLORS.contextBody),
    'context-lid': material(COLORS.contextLid),
  };
  const edgeMaterial = new THREE.LineBasicMaterial({ color: COLORS.edge });
  const dimensionMaterial = new THREE.LineBasicMaterial({ color: COLORS.dimension });

  let parts: AnimatedPart[] = [];
  let start = performance.now();
  let fitScale = 1; // 1 = golden framing; set from the model's size in setBoxes

  function disposeModel(): void {
    model.traverse((o) => {
      if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) o.geometry.dispose();
    });
    model.clear();
  }

  function setBoxes(boxes: ViewerBox[], overallWidth: number): void {
    disposeModel();
    parts = boxes.map((b) => {
      const geometry = new THREE.BoxGeometry(b.size.x, b.size.y, b.size.z);
      const mesh = new THREE.Mesh(geometry, materials[b.kind] ?? materials.upright);
      mesh.add(new THREE.LineSegments(new THREE.EdgesGeometry(geometry), edgeMaterial));
      const holder = new THREE.Group();
      holder.position.set(b.min.x + b.size.x / 2, b.min.y + b.size.y / 2, b.min.z + b.size.z / 2);
      holder.add(mesh);
      model.add(holder);
      return { holder, home: holder.position.clone(), height: b.size.y, assemble: b.assemble, delay: b.delay };
    });

    // Orange dimension line on the floor in front of the build, with end ticks.
    const z = -8;
    const points = [
      [0, z], [overallWidth, z],
      [0, z + 4], [0, z - 4],
      [overallWidth, z + 4], [overallWidth, z - 4],
    ].map(([x, zz]) => new THREE.Vector3(x, 0.2, zz));
    model.add(new THREE.LineSegments(new THREE.BufferGeometry().setFromPoints(points), dimensionMaterial));

    // Centre the footprint on the spin axis.
    model.position.set(0, 0, 0);
    const bounds = new THREE.Box3().setFromObject(model);
    const centre = bounds.getCenter(new THREE.Vector3());
    model.position.set(-centre.x, 0, -centre.z);
    // Frame bigger builds by scaling the golden 5×5 framing; smaller ones keep it so they don't jump in close.
    fitScale = Math.max(1, bounds.getBoundingSphere(new THREE.Sphere()).radius / GOLDEN_RADIUS);
    fit();
    start = performance.now(); // replay the assembly
  }

  // Keep the whole build in frame at any aspect ratio (narrow screens pull the camera back).
  // The numbers were tuned on the golden 114 in, 5-row wall; fitScale grows them for bigger builds.
  function fit(): void {
    const w = canvas.clientWidth || 1;
    const h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    const half = Math.tan((30 * Math.PI) / 180 / 2);
    const dist = fitScale * Math.max(330, 85 / (half * camera.aspect) + 40);
    camera.position.set(0, (95 * dist) / 330, dist);
    camera.lookAt(0, 34 * fitScale, 0);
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
  const intersectionObserver = new IntersectionObserver(([entry]) => (visible = entry.isIntersecting));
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
      const k = reduced ? 1 : ease((t - p.delay) / 0.55);
      p.holder.visible = k > 0;
      if (p.assemble === 'grow') {
        p.holder.scale.y = Math.max(k, 0.001);
        p.holder.position.y = (p.height / 2) * k;
      } else if (p.assemble === 'drop') {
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
    setBoxes,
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
      Object.values(materials).forEach((m) => m.dispose());
      edgeMaterial.dispose();
      dimensionMaterial.dispose();
      renderer.dispose();
    },
  };
}
