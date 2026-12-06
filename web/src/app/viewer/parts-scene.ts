/*
 * The three.js scene behind PartsViewer. Ported from docs/design/reference/parts-viewer.js, then built out:
 *   - parts keep their id across updates, so a resize morphs each part to its new size and position
 *     (new parts assemble in, removed parts shrink away) instead of rebuilding and replaying the scene;
 *   - pine with a procedural grain that runs along each board's long axis, tapered tote bodies, soft shadows;
 *   - in 'drag' mode: hover highlights a part's whole group, click picks it (the rest goes see-through),
 *     vertical mouse drags tilt, the wheel zooms, double-click resets the camera.
 * Only parts-viewer.ts imports this file, and it does so lazily (dynamic import), so three.js
 * stays out of the first download and only loads when a viewer is about to appear.
 */
import * as THREE from 'three';
import { ViewerBox, ViewerMode, ViewerPreset } from './viewer-box';

// three.js needs numbers, not CSS variables. Each matches a brand token (docs/design/brand/tokens.json).
const COLORS = {
  lumber: '#c9a46a', // --pine
  edge: 0x55575b, // --graphite
  contextBody: 0x3a3b3f, // charcoal tote body
  contextLid: 0xf47a3c, // --orange
  highlight: 0xf47a3c, // --orange
  dimension: 0xf47a3c, // --orange
  gridMajor: 0xd9d7d0, // --hairline
  gridMinor: 0xe8e6e0,
};

const AUTO_SPIN = 0.18; // radians per second
const START_ANGLE = -0.5;
const PRESETS: Record<ViewerPreset, { angle: number; pitch: number }> = {
  iso: { angle: -0.5, pitch: 0.19 },
  front: { angle: 0, pitch: 0.1 },
  side: { angle: -Math.PI / 2, pitch: 0.1 },
};
const FOV = 30;
const ASSEMBLE_S = 0.55;
const MORPH_S = 0.35;
const LEAVE_S = 0.25;
/** Grain texture tile, in inches: along the board, and across it. */
const GRAIN_ALONG = 40;
const GRAIN_ACROSS = 8;

export interface PartsScene {
  setBoxes(boxes: ViewerBox[], overallWidth: number): void;
  setView(preset: ViewerPreset): void;
  /** Sideways shift in inches (home desktop: 48, phones: 0). Eases into place. */
  setOffsetX(inches: number): void;
  /** Scale the model away (true) or back (false), e.g. when the home switcher shows a plan that isn't ready. */
  setHidden(hidden: boolean): void;
  /** Spotlight one group (every part of the same cut); the rest goes see-through. Null clears it. */
  setSelected(group: string | null): void;
  /** Drag mode: called when a part is clicked, with its group (null = empty space). */
  onPick(callback: (group: string | null) => void): void;
  /** Back to the starting tilt and zoom. */
  resetCamera(): void;
  dispose(): void;
}

type Phase = 'assemble' | 'morph' | 'idle';
type Look = 'base' | 'hover' | 'selected' | 'ghost';

interface Part {
  box: ViewerBox;
  holder: THREE.Group;
  mesh: THREE.Mesh;
  edges: THREE.LineSegments;
  seed: number;
  /** The size the geometry was built at; while morphing, mesh.scale stretches it to the shown size. */
  builtSize: THREE.Vector3;
  builtTaper: string;
  /** What's on screen now, and where it's heading. */
  centre: THREE.Vector3;
  size: THREE.Vector3;
  fromCentre: THREE.Vector3;
  fromSize: THREE.Vector3;
  phase: Phase;
  start: number; // ms
  delay: number; // s
}

interface LeavingPart {
  holder: THREE.Group;
  start: number;
}

const isLumber = (kind: ViewerBox['kind']) => kind === 'upright' || kind === 'rail';
const centreOf = (b: ViewerBox) =>
  new THREE.Vector3(b.min.x + b.size.x / 2, b.min.y + b.size.y / 2, b.min.z + b.size.z / 2);
const sizeOf = (b: ViewerBox) => new THREE.Vector3(b.size.x, b.size.y, b.size.z);

/** Small, stable string hash, so a board keeps the same piece of grain from one update to the next. */
function hash(text: string): number {
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619);
  return (h >>> 0) / 4294967296;
}

/** Seeded random numbers: the grain texture comes out the same on every load. */
function seededRandom(seed: number): () => number {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

/** Pine: soft growth bands plus fine wavy grain lines that run along u. Tiles seamlessly both ways. */
function grainTexture(maxAnisotropy: number): THREE.CanvasTexture {
  const w = 1024;
  const h = 256;
  const canvas = document.createElement('canvas');
  canvas.width = w;
  canvas.height = h;
  const g = canvas.getContext('2d')!;
  const rand = seededRandom(7);
  g.fillStyle = COLORS.lumber;
  g.fillRect(0, 0, w, h);

  const wavy = (y0: number, amp: number, cycles: number, phase: number) => {
    g.beginPath();
    for (let x = 0; x <= w; x += 8) {
      const y = y0 + Math.sin((x / w) * cycles * Math.PI * 2 + phase) * amp;
      if (x === 0) g.moveTo(x, y);
      else g.lineTo(x, y);
    }
    g.stroke();
  };
  // Draw each stroke three times (shifted a full tile up and down) so the top and bottom edges meet.
  const tiled = (draw: (dy: number) => void) => [-h, 0, h].forEach(draw);

  for (let i = 0; i < 16; i++) {
    const y0 = rand() * h;
    const amp = 2 + rand() * 5;
    const cycles = 1 + Math.floor(rand() * 2);
    const phase = rand() * Math.PI * 2;
    g.lineWidth = 6 + rand() * 16;
    g.strokeStyle = `rgba(160, 112, 58, ${0.05 + rand() * 0.07})`;
    tiled((dy) => wavy(y0 + dy, amp, cycles, phase));
  }
  for (let i = 0; i < 80; i++) {
    const y0 = rand() * h;
    const amp = 1 + rand() * 3;
    const cycles = 1 + Math.floor(rand() * 3);
    const phase = rand() * Math.PI * 2;
    g.lineWidth = 0.6 + rand() * 1.4;
    g.strokeStyle = `rgba(122, 82, 40, ${0.08 + rand() * 0.18})`;
    tiled((dy) => wavy(y0 + dy, amp, cycles, phase));
  }

  const texture = new THREE.CanvasTexture(canvas);
  texture.wrapS = THREE.RepeatWrapping;
  texture.wrapT = THREE.RepeatWrapping;
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = maxAnisotropy;
  return texture;
}

/**
 * A box at its real size. Taper pulls the top or bottom face in. Lumber gets UVs that lay the grain
 * along the board's longest side on every long face, at a fixed scale in inches.
 */
function buildGeometry(box: ViewerBox, size: THREE.Vector3, seed: number): THREE.BufferGeometry {
  const geometry = new THREE.BoxGeometry(size.x, size.y, size.z);
  const pos = geometry.attributes['position'] as THREE.BufferAttribute;

  if (box.taper) {
    for (let i = 0; i < pos.count; i++) {
      const inset = pos.getY(i) < 0 ? box.taper.bottom : box.taper.top;
      if (!inset) continue;
      pos.setX(i, pos.getX(i) * (Math.max(size.x - 2 * inset.x, 0.01) / size.x));
      pos.setZ(i, pos.getZ(i) * (Math.max(size.z - 2 * inset.z, 0.01) / size.z));
    }
    geometry.computeVertexNormals(); // BoxGeometry has its own vertices per face, so faces stay flat
  }

  if (isLumber(box.kind)) {
    const normal = geometry.attributes['normal'] as THREE.BufferAttribute;
    const uv = geometry.attributes['uv'] as THREE.BufferAttribute;
    const dims = [size.x, size.y, size.z];
    const along = dims.indexOf(Math.max(...dims));
    const axis = (a: THREE.BufferAttribute, i: number, k: number) => (k === 0 ? a.getX(i) : k === 1 ? a.getY(i) : a.getZ(i));
    const offsetAlong = seed * GRAIN_ALONG * 3;
    const offsetAcross = (seed * 97) % GRAIN_ACROSS;
    for (let i = 0; i < pos.count; i++) {
      const n = [Math.abs(normal.getX(i)), Math.abs(normal.getY(i)), Math.abs(normal.getZ(i))];
      const facing = n.indexOf(Math.max(...n));
      if (facing === along) {
        // End grain: squeeze a sliver of the texture onto it so it reads darker and denser.
        const [a, b] = [0, 1, 2].filter((k) => k !== along);
        uv.setXY(i, axis(pos, i, a) / 2 + seed, axis(pos, i, b) / 2);
      } else {
        const across = 3 - along - facing;
        uv.setXY(i, (axis(pos, i, along) + offsetAlong) / GRAIN_ALONG, (axis(pos, i, across) + offsetAcross) / GRAIN_ACROSS);
      }
    }
  }
  return geometry;
}

export function createPartsScene(canvas: HTMLCanvasElement, mode: ViewerMode): PartsScene {
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
  const interactive = mode === 'drag';
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(FOV, 1, 1, 4000);
  // The reference was tuned on three r149. Newer three uses physical light units, so scale by π.
  scene.add(new THREE.HemisphereLight(0xffffff, 0xd9d7d0, 0.82 * Math.PI));
  const sun = new THREE.DirectionalLight(0xffffff, 0.62 * Math.PI);
  sun.position.set(120, 220, 170);
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);
  sun.shadow.bias = -0.0004;
  sun.shadow.normalBias = 0.4;
  scene.add(sun, sun.target);
  const fill = new THREE.DirectionalLight(0xfff4e8, 0.22 * Math.PI); // lifts the faces the sun misses
  fill.position.set(-160, 70, 90);
  scene.add(fill);

  // Home draws its grid in CSS behind the canvas, so only the configurator gets a 3D floor grid.
  if (interactive) scene.add(new THREE.GridHelper(360, 30, COLORS.gridMajor, COLORS.gridMinor));
  // An invisible floor that only shows the shadows.
  const floor = new THREE.Mesh(new THREE.PlaneGeometry(1200, 1200), new THREE.ShadowMaterial({ opacity: 0.13 }));
  floor.rotation.x = -Math.PI / 2;
  floor.position.y = 0.05;
  floor.receiveShadow = true;
  scene.add(floor);

  const rig = new THREE.Group(); // spins around the model's centre
  const model = new THREE.Group();
  rig.add(model);
  scene.add(rig);

  // Materials: one set of four looks per kind.
  const grain = grainTexture(renderer.capabilities.getMaxAnisotropy());
  const baseMaterials: Record<ViewerBox['kind'], THREE.MeshStandardMaterial> = {
    upright: new THREE.MeshStandardMaterial({ map: grain, roughness: 0.82, metalness: 0 }),
    rail: new THREE.MeshStandardMaterial({ map: grain, roughness: 0.82, metalness: 0 }),
    'context-body': new THREE.MeshStandardMaterial({ color: COLORS.contextBody, roughness: 0.55, metalness: 0 }),
    'context-lid': new THREE.MeshStandardMaterial({ color: COLORS.contextLid, roughness: 0.5, metalness: 0 }),
  };
  const looks = {} as Record<ViewerBox['kind'], Record<Look, THREE.MeshStandardMaterial>>;
  for (const [kind, base] of Object.entries(baseMaterials) as [ViewerBox['kind'], THREE.MeshStandardMaterial][]) {
    const hover = base.clone();
    hover.emissive.set(COLORS.highlight);
    hover.emissiveIntensity = 0.22;
    const selected = base.clone();
    selected.emissive.set(COLORS.highlight);
    selected.emissiveIntensity = 0.32;
    const ghost = base.clone();
    ghost.transparent = true;
    ghost.opacity = 0.14;
    ghost.depthWrite = false;
    looks[kind] = { base, hover, selected, ghost };
  }
  const edgeMaterial = new THREE.LineBasicMaterial({ color: COLORS.edge, transparent: true, opacity: 0.6 });
  const ghostEdgeMaterial = new THREE.LineBasicMaterial({ color: COLORS.edge, transparent: true, opacity: 0.12, depthWrite: false });
  const selectedEdgeMaterial = new THREE.LineBasicMaterial({ color: 0xa84a1a }); // --orange-ink
  const dimensionMaterial = new THREE.LineBasicMaterial({ color: COLORS.dimension });

  // Orange dimension line on the floor in front of the build, with end ticks. Unit length, scaled to the width.
  const dimension = new THREE.LineSegments(
    new THREE.BufferGeometry().setFromPoints(
      [[0, 0], [1, 0], [0, 4], [0, -4], [1, 4], [1, -4]].map(([x, z]) => new THREE.Vector3(x, 0.2, z)),
    ),
    dimensionMaterial,
  );
  model.add(dimension);

  let parts = new Map<string, Part>();
  let leaving: LeavingPart[] = [];
  const partByMesh = new Map<THREE.Object3D, Part>();
  let hoverGroup: string | null = null;
  let selectedGroup: string | null = null;
  let pickCallback: ((group: string | null) => void) | null = null;

  // Framing targets, eased toward each frame so a resize glides instead of jumping.
  const target = { width: 0, centreX: 0, centreZ: 0, depth: 0, radius: 60, centreY: 30 };
  const shown = { ...target };
  let hasModel = false;

  function lookFor(part: Part): Look {
    const group = part.box.group;
    if (selectedGroup !== null && group === selectedGroup) return 'selected';
    if (hoverGroup !== null && group === hoverGroup) return 'hover';
    if (selectedGroup !== null) return 'ghost';
    return 'base';
  }

  /** Apply hover/selection to every part's material, edges and shadow. */
  function paint(): void {
    for (const part of parts.values()) {
      const look = lookFor(part);
      part.mesh.material = looks[part.box.kind][look];
      part.mesh.castShadow = look !== 'ghost';
      part.edges.material =
        look === 'ghost' ? ghostEdgeMaterial : look === 'selected' ? selectedEdgeMaterial : edgeMaterial;
    }
  }

  function rebuild(part: Part): void {
    part.mesh.geometry.dispose();
    part.edges.geometry.dispose();
    part.mesh.geometry = buildGeometry(part.box, part.size, part.seed);
    part.edges.geometry = new THREE.EdgesGeometry(part.mesh.geometry);
    part.builtSize.copy(part.size);
    part.builtTaper = JSON.stringify(part.box.taper ?? null);
    part.mesh.scale.set(1, 1, 1);
  }

  function createPart(box: ViewerBox, now: number, delay: number): Part {
    const seed = hash(box.id);
    const size = sizeOf(box);
    const geometry = buildGeometry(box, size, seed);
    const mesh = new THREE.Mesh(geometry, looks[box.kind].base);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    const edges = new THREE.LineSegments(new THREE.EdgesGeometry(geometry), edgeMaterial);
    mesh.add(edges);
    const holder = new THREE.Group();
    holder.add(mesh);
    model.add(holder);
    const centre = centreOf(box);
    const part: Part = {
      box, holder, mesh, edges, seed,
      builtSize: size.clone(), builtTaper: JSON.stringify(box.taper ?? null),
      centre, size, fromCentre: centre.clone(), fromSize: size.clone(),
      phase: 'assemble', start: now, delay,
    };
    partByMesh.set(mesh, part);
    return part;
  }

  function removePart(part: Part, now: number): void {
    partByMesh.delete(part.mesh);
    leaving.push({ holder: part.holder, start: now });
  }

  function disposeHolder(holder: THREE.Group): void {
    holder.traverse((o) => {
      if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) o.geometry.dispose();
    });
    holder.removeFromParent();
  }

  function setBoxes(boxes: ViewerBox[], overallWidth: number): void {
    const now = performance.now();
    const first = !hasModel;
    const next = new Map<string, Part>();

    for (const box of boxes) {
      const existing = parts.get(box.id);
      if (existing && existing.box.kind === box.kind) {
        // Morph from wherever it is now to the new size and place.
        existing.fromCentre.copy(existing.phase === 'assemble' ? centreOf(existing.box) : existing.centre);
        existing.fromSize.copy(existing.phase === 'assemble' ? sizeOf(existing.box) : existing.size);
        if (existing.phase === 'assemble') {
          existing.holder.visible = true;
          existing.holder.scale.set(1, 1, 1);
        }
        existing.box = box;
        existing.phase = 'morph';
        existing.start = now;
        existing.delay = 0;
        next.set(box.id, existing);
      } else {
        if (existing) removePart(existing, now);
        // First load uses the plan's staggered assembly; parts added by a resize just pop in.
        next.set(box.id, createPart(box, now, first ? box.delay : 0));
      }
    }
    for (const [id, part] of parts) if (!next.has(id)) removePart(part, now);
    parts = next;
    hasModel = true;

    // Framing: the footprint centre sits on the spin axis; the camera fits the bounding sphere.
    const min = new THREE.Vector3(Infinity, Infinity, Infinity);
    const max = new THREE.Vector3(-Infinity, -Infinity, -Infinity);
    for (const b of boxes) {
      min.min(new THREE.Vector3(b.min.x, b.min.y, b.min.z));
      max.max(new THREE.Vector3(b.min.x + b.size.x, b.min.y + b.size.y, b.min.z + b.size.z));
    }
    if (boxes.length === 0) {
      min.set(0, 0, 0);
      max.set(1, 1, 1);
    }
    target.width = overallWidth;
    target.centreX = (min.x + max.x) / 2;
    target.centreZ = (min.z + max.z) / 2;
    target.depth = max.z;
    target.centreY = (min.y + max.y) / 2;
    target.radius = max.clone().sub(min).length() / 2;
    if (first) Object.assign(shown, target);

    const reach = target.radius * 1.5;
    Object.assign(sun.shadow.camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 1, far: 1200 });
    sun.shadow.camera.updateProjectionMatrix();

    paint();
  }

  // Camera: orbit distance fits the model's bounding sphere at any aspect ratio, times the user's zoom.
  let pitch = PRESETS.iso.pitch;
  let targetPitch = pitch;
  let zoom = 1;
  let targetZoom = 1;
  function placeCamera(): void {
    const halfV = (FOV * Math.PI) / 180 / 2;
    const halfH = Math.atan(Math.tan(halfV) * camera.aspect);
    const distance = (shown.radius / Math.sin(Math.min(halfV, halfH))) * (interactive ? 1.06 : 1.18) * zoom; // hero keeps the design's framing
    const lookY = shown.centreY * 0.88;
    camera.position.set(0, lookY + Math.sin(pitch) * distance, Math.cos(pitch) * distance);
    camera.lookAt(0, lookY, 0);
  }

  function fit(): void {
    const w = canvas.clientWidth || 1;
    const h = canvas.clientHeight || 1;
    renderer.setSize(w, h, false);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
  }
  const resizeObserver = new ResizeObserver(fit);
  resizeObserver.observe(canvas);
  fit();

  // Picking: what part is under the pointer?
  const raycaster = new THREE.Raycaster();
  const pointer = new THREE.Vector2();
  function partAt(clientX: number, clientY: number): Part | null {
    const rect = canvas.getBoundingClientRect();
    pointer.set(((clientX - rect.left) / rect.width) * 2 - 1, -((clientY - rect.top) / rect.height) * 2 + 1);
    raycaster.setFromCamera(pointer, camera);
    const meshes = [...parts.values()].filter((p) => p.holder.visible).map((p) => p.mesh);
    const hits = raycaster.intersectObjects(meshes, false);
    // See-through parts don't block the spotlighted ones behind them.
    const solid = hits.find((h) => lookFor(partByMesh.get(h.object)!) !== 'ghost');
    const hit = solid ?? hits[0];
    return hit ? (partByMesh.get(hit.object) ?? null) : null;
  }
  function setHover(group: string | null): void {
    if (group === hoverGroup) return;
    hoverGroup = group;
    canvas.style.cursor = group ? 'pointer' : 'grab';
    paint();
  }

  // Rotation: slow auto-spin, plus drag (both modes) and scroll (hero), eased toward the target.
  let angle = START_ANGLE;
  let extra = 0;
  let touched = false;
  let lastScrollY: number | null = null;
  let dragging = false;
  let dragX = 0;
  let dragY = 0;
  let travel = 0; // how far the pointer moved since it went down; a click barely moves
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
    dragY = e.clientY;
    travel = 0;
    canvas.style.cursor = 'grabbing';
    canvas.setPointerCapture(e.pointerId);
  };
  const onMove = (e: PointerEvent) => {
    if (!dragging) {
      if (interactive && e.pointerType === 'mouse') setHover(partAt(e.clientX, e.clientY)?.box.group ?? null);
      return;
    }
    const dx = e.clientX - dragX;
    const dy = e.clientY - dragY;
    travel += Math.abs(dx) + Math.abs(dy);
    extra += dx * 0.01;
    // Tilt with the mouse only: on touch screens a vertical swipe scrolls the page (touch-action: pan-y).
    if (interactive && e.pointerType === 'mouse') targetPitch = Math.min(1.25, Math.max(0.02, targetPitch + dy * 0.005));
    dragX = e.clientX;
    dragY = e.clientY;
    idleUntil = performance.now() + 3000;
  };
  const onUp = (e: PointerEvent) => {
    if (dragging && interactive && travel < 6 && e.type === 'pointerup') {
      pickCallback?.(partAt(e.clientX, e.clientY)?.box.group ?? null);
    }
    dragging = false;
    canvas.style.cursor = hoverGroup ? 'pointer' : 'grab';
    idleUntil = performance.now() + 3000;
  };
  const onLeave = () => {
    if (!dragging) setHover(null);
  };
  const onWheel = (e: WheelEvent) => {
    e.preventDefault();
    targetZoom = Math.min(1.8, Math.max(0.35, targetZoom * Math.exp(e.deltaY * 0.0012)));
  };
  const resetCamera = () => {
    targetZoom = 1;
    targetPitch = PRESETS.iso.pitch;
  };

  // pan-y: on phones a vertical swipe still scrolls the page; only sideways drags turn the model.
  canvas.style.touchAction = 'pan-y';
  canvas.style.cursor = 'grab';
  canvas.addEventListener('pointerdown', onDown);
  canvas.addEventListener('pointermove', onMove);
  canvas.addEventListener('pointerup', onUp);
  canvas.addEventListener('pointercancel', onUp);
  canvas.addEventListener('pointerleave', onLeave);
  if (interactive) {
    canvas.addEventListener('wheel', onWheel, { passive: false });
    canvas.addEventListener('dblclick', resetCamera);
  }
  if (mode === 'hero') window.addEventListener('scroll', onScroll, { passive: true });

  // Skip rendering while off-screen.
  let visible = true;
  const intersectionObserver = new IntersectionObserver(([entry]) => (visible = entry.isIntersecting));
  intersectionObserver.observe(canvas);

  const ease = (k: number) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);
  const toward = (from: number, to: number, rate: number) => (reduced ? to : from + (to - from) * rate);
  let last = performance.now();
  let frame = 0;

  function animateParts(now: number): void {
    for (const part of parts.values()) {
      const t = (now - part.start) / 1000 - part.delay;
      const goalCentre = centreOf(part.box);
      const goalSize = sizeOf(part.box);

      if (part.phase === 'assemble') {
        const k = reduced ? 1 : ease(t / ASSEMBLE_S);
        part.centre.copy(goalCentre);
        part.size.copy(goalSize);
        part.holder.visible = k > 0;
        part.holder.position.copy(goalCentre);
        part.holder.scale.set(1, 1, 1);
        if (part.box.assemble === 'grow') {
          // Grow up from the part's own bottom face.
          part.holder.scale.y = Math.max(k, 0.001);
          part.holder.position.y = part.box.min.y + (goalSize.y / 2) * k;
        } else if (part.box.assemble === 'drop') {
          part.holder.position.y += (1 - k) * 40;
        } else {
          part.holder.position.z += (1 - k) * 60;
        }
        if (k >= 1) part.phase = 'idle';
      } else if (part.phase === 'morph') {
        const k = reduced ? 1 : ease(t / MORPH_S);
        part.centre.lerpVectors(part.fromCentre, goalCentre, k);
        part.size.lerpVectors(part.fromSize, goalSize, k);
        part.holder.position.copy(part.centre);
        part.mesh.scale.set(
          part.size.x / part.builtSize.x,
          part.size.y / part.builtSize.y,
          part.size.z / part.builtSize.z,
        );
        if (k >= 1) {
          part.phase = 'idle';
          // Rebuild at the final size, so the grain isn't stretched and the edges are exact.
          if (!part.builtSize.equals(goalSize) || part.builtTaper !== JSON.stringify(part.box.taper ?? null)) rebuild(part);
        }
      }
    }

    leaving = leaving.filter((p) => {
      const k = reduced ? 1 : ease((now - p.start) / 1000 / LEAVE_S);
      p.holder.scale.setScalar(Math.max(1 - k, 0.001));
      if (k < 1) return true;
      disposeHolder(p.holder);
      return false;
    });
  }

  function tick(now: number): void {
    frame = requestAnimationFrame(tick);
    const dt = Math.min((now - last) / 1000, 0.05);
    last = now;
    if (!visible) return;

    animateParts(now);

    // Ease the framing toward the latest model, so resizes glide.
    for (const key of Object.keys(target) as (keyof typeof target)[]) shown[key] = toward(shown[key], target[key], 0.1);
    model.position.set(-shown.centreX, 0, -shown.centreZ);
    dimension.position.z = shown.depth + 10;
    dimension.scale.x = Math.max(shown.width, 0.001);

    const spinning = mode === 'hero' ? !dragging && now > idleUntil : !touched;
    if (!reduced && spinning) angle += dt * AUTO_SPIN;
    rig.rotation.y += (angle + extra - rig.rotation.y) * 0.08;
    rig.position.x += (offsetX - rig.position.x) * 0.1;
    const scale = reduced ? targetScale : rig.scale.x + (targetScale - rig.scale.x) * 0.15;
    rig.scale.setScalar(Math.max(scale, 0.001));
    pitch = toward(pitch, targetPitch, 0.12);
    zoom = toward(zoom, targetZoom, 0.12);
    placeCamera();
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
      angle = PRESETS[preset].angle;
      targetPitch = PRESETS[preset].pitch;
      targetZoom = 1;
    },
    setSelected(group) {
      selectedGroup = group;
      paint();
    },
    onPick(callback) {
      pickCallback = callback;
    },
    resetCamera,
    dispose() {
      cancelAnimationFrame(frame);
      resizeObserver.disconnect();
      intersectionObserver.disconnect();
      window.removeEventListener('scroll', onScroll);
      canvas.removeEventListener('pointerdown', onDown);
      canvas.removeEventListener('pointermove', onMove);
      canvas.removeEventListener('pointerup', onUp);
      canvas.removeEventListener('pointercancel', onUp);
      canvas.removeEventListener('pointerleave', onLeave);
      canvas.removeEventListener('wheel', onWheel);
      canvas.removeEventListener('dblclick', resetCamera);
      for (const part of parts.values()) disposeHolder(part.holder);
      for (const p of leaving) disposeHolder(p.holder);
      dimension.geometry.dispose();
      floor.geometry.dispose();
      (floor.material as THREE.Material).dispose();
      Object.values(looks).forEach((set) => Object.values(set).forEach((m) => m.dispose()));
      grain.dispose();
      [edgeMaterial, ghostEdgeMaterial, selectedEdgeMaterial, dimensionMaterial].forEach((m) => m.dispose());
      renderer.dispose();
    },
  };
}
