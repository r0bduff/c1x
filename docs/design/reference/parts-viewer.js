// C1X parts viewer: reference implementation from the design mockups.
// Plain three.js (tested against three@0.149). Port it into an Angular component; don't ship it as-is.
//
// The viewer is GENERIC (ADR 1): it draws a list of boxes. It knows nothing about tote walls.
// Map the API's Part model to ViewerBox in one adapter (Part length/width/thickness + rotation -> size on x/y/z).
//
// Coordinates match CLAUDE.md: inches, Y up, origin = floor at the back-left corner,
// X along the wall to the right, Z out from the wall into the room. No axis conversion.
//
// ViewerBox = {
//   id: string,
//   size: { x, y, z },        // inches, already rotated into world axes
//   min: { x, y, z },         // lowest corner, inches
//   kind: 'upright' | 'rail' | 'context-body' | 'context-lid' | string,
//   assemble: 'grow' | 'drop' | 'slide-in',   // load animation
//   delay: number             // seconds after load
// }
// "context-*" boxes are reference objects (the totes), not lumber: they never appear in cut lists.

import * as THREE from 'three';

const COLORS = {
  lumber: 0xc9a46a,      // --pine
  edge: 0x55575b,        // --graphite
  contextBody: 0x3a3b3f, // charcoal tote body
  contextLid: 0xf47a3c,  // --orange tote lid
  dimension: 0xf47a3c,   // --orange
  gridMajor: 0xd9d7d0,   // --hairline
  gridMinor: 0xe8e6e0,
};

/**
 * @param {HTMLCanvasElement} canvas
 * @param {{ boxes: object[], overallWidth: number, mode: 'hero' | 'drag', floorGrid?: boolean }} opts
 *   mode 'hero': home page. Slow auto-spin; scrolling adds spin; drag (mouse or finger) turns it.
 *                Auto-spin pauses while dragging and resumes 3 s after release.
 *                The drafting grid is the page's CSS background, so floorGrid defaults to false here.
 *   mode 'drag': configurator. Auto-spin until the first drag, then it stays put; setView() for presets.
 * setOffsetX(inches) shifts the model sideways (home desktop: 48 so it floats right of the title).
 */
export function createPartsViewer(canvas, { boxes, overallWidth, mode, floorGrid = mode === 'drag' }) {
  const reduced = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false;
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));

  const scene = new THREE.Scene();
  const cam = new THREE.PerspectiveCamera(30, 1, 1, 4000);
  scene.add(new THREE.HemisphereLight(0xffffff, 0xd9d7d0, 0.95));
  const sun = new THREE.DirectionalLight(0xffffff, 0.55);
  sun.position.set(120, 200, 160);
  scene.add(sun);
  if (floorGrid) scene.add(new THREE.GridHelper(240, 20, COLORS.gridMajor, COLORS.gridMinor));

  const rig = new THREE.Group();          // rotates around the model's centre
  const model = new THREE.Group();
  rig.add(model);
  scene.add(rig);

  const mat = (c) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.85, metalness: 0 });
  const materials = {
    upright: mat(COLORS.lumber), rail: mat(COLORS.lumber),
    'context-body': mat(COLORS.contextBody), 'context-lid': mat(COLORS.contextLid),
  };
  const edgeMat = new THREE.LineBasicMaterial({ color: COLORS.edge });
  let parts = [];

  function setBoxes(list, width) {
    model.clear();
    parts = list.map((b) => {
      const g = new THREE.BoxGeometry(b.size.x, b.size.y, b.size.z);
      const mesh = new THREE.Mesh(g, materials[b.kind] ?? materials.upright);
      mesh.add(new THREE.LineSegments(new THREE.EdgesGeometry(g), edgeMat));
      const holder = new THREE.Group();
      holder.position.set(b.min.x + b.size.x / 2, b.min.y + b.size.y / 2, b.min.z + b.size.z / 2);
      holder.add(mesh);
      model.add(holder);
      return { holder, home: holder.position.clone(), h: b.size.y, assemble: b.assemble, delay: b.delay ?? 0 };
    });
    // Orange dimension line on the floor, in front of the build.
    const z = -8, pts = [[0, z], [width, z], [0, z + 4], [0, z - 4], [width, z + 4], [width, z - 4]]
      .map(([x, zz]) => new THREE.Vector3(x, 0.2, zz));
    model.add(new THREE.LineSegments(new THREE.BufferGeometry().setFromPoints(pts),
      new THREE.LineBasicMaterial({ color: COLORS.dimension })));
    const box = new THREE.Box3().setFromObject(model);
    const c = box.getCenter(new THREE.Vector3());
    model.position.set(-c.x, 0, -c.z);     // spin around the footprint's centre
    start = performance.now();             // replay the assembly
  }

  // Keep the whole build in frame at any aspect ratio (phones pull the camera back).
  function fit() {
    const w = canvas.clientWidth || 1, h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    cam.aspect = w / h;
    const half = Math.tan((30 * Math.PI / 180) / 2);
    const dist = Math.max(330, 85 / (half * cam.aspect) + 40);
    cam.position.set(0, 95 * dist / 330, dist);
    cam.lookAt(0, 34, 0);
    cam.updateProjectionMatrix();
  }
  const ro = new ResizeObserver(fit);
  ro.observe(canvas);
  fit();

  // Rotation: slow auto-spin + scroll (home) or drag (configurator), eased.
  let angle = -0.5, extra = 0, touched = false, lastY = null, dragging = false, dragX = 0, idleUntil = 0, offsetX = 0;
  const onScroll = () => {
    const y = window.scrollY;
    if (lastY !== null) extra += (y - lastY) * 0.006;
    lastY = y;
  };
  const onDown = (e) => { dragging = true; touched = true; dragX = e.clientX; canvas.style.cursor = 'grabbing'; canvas.setPointerCapture(e.pointerId); };
  const onMove = (e) => { if (dragging) { extra += (e.clientX - dragX) * 0.01; dragX = e.clientX; idleUntil = performance.now() + 3000; } };
  const onUp = () => { dragging = false; canvas.style.cursor = 'grab'; idleUntil = performance.now() + 3000; };
  // pan-y: on phones a vertical swipe still scrolls the page; only sideways drags turn the model.
  canvas.style.touchAction = 'pan-y';
  canvas.style.cursor = 'grab';
  canvas.addEventListener('pointerdown', onDown);
  canvas.addEventListener('pointermove', onMove);
  canvas.addEventListener('pointerup', onUp);
  canvas.addEventListener('pointercancel', onUp);
  if (mode === 'hero') window.addEventListener('scroll', onScroll, { passive: true });

  // Pause when off-screen (the home hero scrolls away).
  let visible = true;
  const io = new IntersectionObserver(([e]) => { visible = e.isIntersecting; });
  io.observe(canvas);

  const ease = (k) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);
  let start = performance.now(), last = start, raf = 0;
  function tick(now) {
    raf = requestAnimationFrame(tick);
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!visible) return;
    const t = (now - start) / 1000;
    for (const p of parts) {
      const k = reduced ? 1 : ease((t - p.delay) / 0.55);
      p.holder.visible = k > 0;
      if (p.assemble === 'grow') { p.holder.scale.y = Math.max(k, 0.001); p.holder.position.y = (p.h / 2) * k; }
      else if (p.assemble === 'drop') p.holder.position.y = p.home.y + (1 - k) * 40;
      else if (p.assemble === 'slide-in') p.holder.position.z = p.home.z + (1 - k) * 60;
    }
    const spinning = mode === 'hero' ? !dragging && now > idleUntil : !touched;
    if (!reduced && spinning) angle += dt * 0.18;
    rig.rotation.y += (angle + extra - rig.rotation.y) * 0.08;
    rig.position.x += (offsetX - rig.position.x) * 0.1;
    renderer.render(scene, cam);
  }

  setBoxes(boxes, overallWidth);
  raf = requestAnimationFrame(tick);

  return {
    setBoxes,
    /** Sideways shift in inches (home desktop: 48; phones: 0). Eases into place. */
    setOffsetX(x) { offsetX = x; },
    /** Presets for the configurator's 3D / Front / Side buttons. */
    setView(name) {
      touched = true; extra = 0;
      angle = { iso: -0.5, front: 0, side: -Math.PI / 2 }[name] ?? angle;
    },
    dispose() {
      cancelAnimationFrame(raf);
      ro.disconnect(); io.disconnect();
      window.removeEventListener('scroll', onScroll);
      canvas.removeEventListener('pointerdown', onDown);
      canvas.removeEventListener('pointermove', onMove);
      canvas.removeEventListener('pointerup', onUp);
      canvas.removeEventListener('pointercancel', onUp);
      renderer.dispose();
    },
  };
}

// Demo data: the golden test case (5 bays x 5 rows, Greenmade 27 gal). DESIGN PREVIEW ONLY:
// production boxes come from the API's generated Part list, never from front-end math.
// The rail/upright sizes here are placeholders for open requirements (rack depth, rail width after the rip, upright height).
export function demoToteWallBoxes() {
  const bays = 5, rows = 5, up = 1.5, bay = 21, D = 30;
  const rails = Array.from({ length: rows }, (_, n) => 0.5 + 12.875 + n * 15.25); // 13.375 ... 74.375
  const H = rails[rows - 1] + 1.625 + 3;
  const out = [];
  const add = (id, size, min, kind, assemble, delay) => out.push({ id, size, min, kind, assemble, delay });
  for (let i = 0; i <= bays; i++) {
    const x = i * (up + bay);
    add(`up-back-${i}`, { x: up, y: H, z: 3.5 }, { x, y: 0, z: 0 }, 'upright', 'grow', i * 0.06);
    add(`up-front-${i}`, { x: up, y: H, z: 3.5 }, { x, y: 0, z: D - 3.5 }, 'upright', 'grow', i * 0.06 + 0.03);
  }
  for (let b = 0; b < bays; b++) {
    const x0 = up + b * (bay + up);
    rails.forEach((r, n) => {
      const d = 0.45 + n * 0.05 + b * 0.02;
      add(`rail-${b}-${n}-l`, { x: 1.5, y: 1.75, z: D }, { x: x0, y: r - 1.75, z: 0 }, 'rail', 'drop', d);
      add(`rail-${b}-${n}-r`, { x: 1.5, y: 1.75, z: D }, { x: x0 + bay - 1.5, y: r - 1.75, z: 0 }, 'rail', 'drop', d);
      const tx = x0 + (bay - 20.25) / 2, bot = r - 12.875, td = 0.95 + (b * rows + n) * 0.035;
      add(`tote-${b}-${n}`, { x: 17.75, y: 12.875, z: 28 }, { x: tx + 1.25, y: bot, z: 1 }, 'context-body', 'slide-in', td);
      add(`lid-${b}-${n}`, { x: 20.25, y: 1.625, z: 30 }, { x: tx, y: r, z: 0 }, 'context-lid', 'slide-in', td);
    });
  }
  return { boxes: out, overallWidth: (bays + 1) * up + bays * bay }; // 114
}
