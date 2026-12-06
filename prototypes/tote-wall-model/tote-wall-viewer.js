// @ts-check
/*
 * Standalone 3D model viewer for C1X plans. Plain ES module + three.js; no Angular, no plan-specific rules.
 * It draws whatever parts list the generator returns (see tote-wall-generator.js for the shape), so it can be
 * dropped into the site later behind one component.
 *
 * Modes
 *   'planner'  : no auto-spin. Drag to orbit, wheel/pinch to zoom, right-drag to pan. Click any part to select
 *                it (every part with the same part number lights up). Click a bin to see what it is and slide
 *                it out like a drawer; click it again to push it back. Dimensions can be toggled on.
 *   'showcase' : home page. Slow auto-spin, drag still turns it, no picking. Call setModel() with a new parts
 *                list at any time (e.g. a different bays × rows) and parts glide to their new places, new parts
 *                build in and removed parts shrink away, so the page can cycle sizes while it spins.
 *
 * API
 *   const viewer = createPlanViewer(hostElement, { mode: 'planner' });
 *   viewer.setModel(result)            // generator result: { parts, summary }
 *   viewer.setDimensionsVisible(true)  // overall W × H × D, plus the selected part's size
 *   viewer.onSelect(info => ...)       // info = { id, partNumber, name, role, stock, length, width, thickness, qty, open } | null
 *   viewer.select(id | null)
 *   viewer.resetView()
 *   viewer.dispose()
 */
import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import { CSS2DObject, CSS2DRenderer } from 'three/addons/renderers/CSS2DRenderer.js';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';

const COLOR = {
  pine: '#c9a46a',
  edge: 0x7a6142,
  body: 0x34353a,
  rim: 0x2b2c30,
  lid: 0xf47a3c,
  handle: 0x1f2023,
  highlight: 0xf47a3c,
  dimension: 0x55575b,
  dimensionSelected: 0xa84a1a,
  grid: 0xdedbd3,
};

const FOV = 32;
const MORPH_S = 0.55;
const ENTER_S = 0.6;
const LEAVE_S = 0.3;
const DRAWER_OUT = 0.62; // how far a bin slides out, as a share of its depth
const GRAIN_ALONG = 40; // inches per texture tile, along the board
const GRAIN_ACROSS = 8;

/** Default length format: nearest 1/16 inch. */
function formatInches(value) {
  const sixteenths = Math.round(value * 16);
  const whole = Math.floor(sixteenths / 16);
  let num = sixteenths % 16;
  let den = 16;
  while (num && num % 2 === 0) {
    num /= 2;
    den /= 2;
  }
  return `${num ? (whole ? `${whole} ${num}/${den}` : `${num}/${den}`) : whole}″`;
}

function hash(text) {
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619);
  return (h >>> 0) / 4294967296;
}

function seeded(seed) {
  return () => {
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

/** Procedural pine: soft growth bands and fine wavy grain running along u. Tiles both ways. */
function makeGrainTexture(anisotropy) {
  const w = 1024;
  const h = 256;
  const canvas = document.createElement('canvas');
  canvas.width = w;
  canvas.height = h;
  const g = /** @type {CanvasRenderingContext2D} */ (canvas.getContext('2d'));
  const rand = seeded(11);
  g.fillStyle = COLOR.pine;
  g.fillRect(0, 0, w, h);
  const wavy = (y0, amp, cycles, phase) => {
    g.beginPath();
    for (let x = 0; x <= w; x += 8) {
      const y = y0 + Math.sin((x / w) * cycles * Math.PI * 2 + phase) * amp;
      x === 0 ? g.moveTo(x, y) : g.lineTo(x, y);
    }
    g.stroke();
  };
  const strokes = (count, width, alpha, color) => {
    for (let i = 0; i < count; i++) {
      const y0 = rand() * h;
      const amp = 1 + rand() * 5;
      const cycles = 1 + Math.floor(rand() * 3);
      const phase = rand() * Math.PI * 2;
      g.lineWidth = width();
      g.strokeStyle = `rgba(${color}, ${alpha()})`;
      for (const dy of [-h, 0, h]) wavy(y0 + dy, amp, cycles, phase);
    }
  };
  strokes(18, () => 6 + rand() * 18, () => 0.05 + rand() * 0.07, '160, 110, 55');
  strokes(90, () => 0.6 + rand() * 1.4, () => 0.08 + rand() * 0.2, '118, 78, 38');
  // A few small knots.
  for (let i = 0; i < 3; i++) {
    const x = rand() * w;
    const y = 30 + rand() * (h - 60);
    const grad = g.createRadialGradient(x, y, 0, x, y, 7 + rand() * 6);
    grad.addColorStop(0, 'rgba(95, 60, 28, 0.55)');
    grad.addColorStop(1, 'rgba(95, 60, 28, 0)');
    g.fillStyle = grad;
    g.beginPath();
    g.ellipse(x, y, 16, 7, 0, 0, Math.PI * 2);
    g.fill();
  }
  const texture = new THREE.CanvasTexture(canvas);
  texture.wrapS = texture.wrapT = THREE.RepeatWrapping;
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = anisotropy;
  return texture;
}

/**
 * A box at real size. `taper` pulls the bottom or top face in (per side). `grain` lays UVs so the grain runs
 * along the longest side at a fixed scale in inches, with a per-part offset so boards don't look identical.
 */
function boxGeometry(sx, sy, sz, { taper, grainSeed } = {}) {
  const geometry = new THREE.BoxGeometry(sx, sy, sz);
  const pos = /** @type {THREE.BufferAttribute} */ (geometry.attributes.position);
  if (taper) {
    for (let i = 0; i < pos.count; i++) {
      const inset = pos.getY(i) < 0 ? taper.bottom : taper.top;
      if (!inset) continue;
      pos.setX(i, pos.getX(i) * (Math.max(sx - 2 * inset.x, 0.01) / sx));
      pos.setZ(i, pos.getZ(i) * (Math.max(sz - 2 * inset.z, 0.01) / sz));
    }
    geometry.computeVertexNormals();
  }
  if (grainSeed !== undefined) {
    const normal = /** @type {THREE.BufferAttribute} */ (geometry.attributes.normal);
    const uv = /** @type {THREE.BufferAttribute} */ (geometry.attributes.uv);
    const dims = [sx, sy, sz];
    const along = dims.indexOf(Math.max(...dims));
    const get = (a, i, k) => (k === 0 ? a.getX(i) : k === 1 ? a.getY(i) : a.getZ(i));
    for (let i = 0; i < pos.count; i++) {
      const n = [Math.abs(normal.getX(i)), Math.abs(normal.getY(i)), Math.abs(normal.getZ(i))];
      const facing = n.indexOf(Math.max(...n));
      if (facing === along) {
        const [a, b] = [0, 1, 2].filter((k) => k !== along);
        uv.setXY(i, get(pos, i, a) / 2 + grainSeed, get(pos, i, b) / 2); // end grain: dense
      } else {
        const across = 3 - along - facing;
        uv.setXY(
          i,
          (get(pos, i, along) + grainSeed * 120) / GRAIN_ALONG,
          (get(pos, i, across) + grainSeed * 37) / GRAIN_ACROSS,
        );
      }
    }
  }
  return geometry;
}

/**
 * @param {HTMLElement} host
 * @param {{ mode?: 'planner' | 'showcase', formatLength?: (inches: number) => string }} [options]
 */
export function createPlanViewer(host, options = {}) {
  const mode = options.mode ?? 'planner';
  const planner = mode === 'planner';
  const fmt = options.formatLength ?? formatInches;
  const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // ---- Renderer, scene, lights ------------------------------------------------------------------------
  if (getComputedStyle(host).position === 'static') host.style.position = 'relative';
  const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
  renderer.toneMapping = THREE.NeutralToneMapping;
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFShadowMap;
  renderer.domElement.style.cssText = 'display:block;width:100%;height:100%;touch-action:none;';
  host.appendChild(renderer.domElement);

  const labels = new CSS2DRenderer();
  labels.domElement.style.cssText = 'position:absolute;inset:0;pointer-events:none;';
  host.appendChild(labels.domElement);

  const scene = new THREE.Scene();
  const pmrem = new THREE.PMREMGenerator(renderer);
  const environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
  scene.environment = environment;
  scene.environmentIntensity = 0.55;

  scene.add(new THREE.HemisphereLight(0xffffff, 0xe4e0d6, 0.9));
  const sun = new THREE.DirectionalLight(0xfff6ea, 2.2);
  sun.position.set(140, 260, 200);
  sun.castShadow = true;
  sun.shadow.mapSize.set(2048, 2048);
  sun.shadow.radius = 4;
  sun.shadow.bias = -0.0004;
  sun.shadow.normalBias = 0.35;
  scene.add(sun, sun.target);

  const floor = new THREE.Mesh(new THREE.PlaneGeometry(2000, 2000), new THREE.ShadowMaterial({ opacity: 0.16 }));
  floor.rotation.x = -Math.PI / 2;
  floor.receiveShadow = true;
  scene.add(floor);
  /** @type {THREE.GridHelper | null} */
  let grid = null;

  const camera = new THREE.PerspectiveCamera(FOV, 1, 1, 5000);
  camera.position.set(160, 120, 300);

  const controls = new OrbitControls(camera, renderer.domElement);
  controls.enableDamping = true;
  controls.dampingFactor = 0.08;
  controls.maxPolarAngle = Math.PI / 2 - 0.03; // never below the floor
  controls.minDistance = 15;
  controls.maxDistance = 1200;
  controls.enablePan = planner;
  controls.enableZoom = planner;
  controls.autoRotate = !planner && !reduced;
  controls.autoRotateSpeed = 0.7;

  const root = new THREE.Group(); // the model, with its footprint centred on the origin
  scene.add(root);
  const dims = new THREE.Group();
  root.add(dims);

  // ---- Materials ----------------------------------------------------------------------------------------
  const grain = makeGrainTexture(renderer.capabilities.getMaxAnisotropy());
  /** @type {THREE.Material[]} */
  const allMaterials = [];
  /** Four looks per material: as drawn, hovered, same part number as the selection, the selection itself. */
  function looks(base) {
    const make = (intensity) => {
      const m = base.clone();
      if (intensity) {
        m.emissive = new THREE.Color(COLOR.highlight);
        m.emissiveIntensity = intensity;
      }
      allMaterials.push(m);
      return m;
    };
    allMaterials.push(base);
    return { base, hover: make(0.14), group: make(0.2), focus: make(0.42) };
  }
  const MAT = {
    lumber: looks(new THREE.MeshStandardMaterial({ map: grain, roughness: 0.78, metalness: 0 })),
    body: looks(new THREE.MeshStandardMaterial({ color: COLOR.body, roughness: 0.45, metalness: 0 })),
    rim: looks(new THREE.MeshStandardMaterial({ color: COLOR.rim, roughness: 0.45, metalness: 0 })),
    lid: looks(new THREE.MeshStandardMaterial({ color: COLOR.lid, roughness: 0.42, metalness: 0 })),
    handle: looks(new THREE.MeshStandardMaterial({ color: COLOR.handle, roughness: 0.6, metalness: 0 })),
  };
  const edgeMaterial = new THREE.LineBasicMaterial({ color: COLOR.edge, transparent: true, opacity: 0.35 });
  allMaterials.push(edgeMaterial);

  // ---- Parts --------------------------------------------------------------------------------------------
  /**
   * @typedef {object} Entry
   * @property {any} part
   * @property {THREE.Group} holder   positioned at the part's centre
   * @property {THREE.Group} slider   drawer offset (bins)
   * @property {THREE.Group} content  the meshes, built at builtSize and scaled while morphing
   * @property {THREE.Vector3} builtSize
   * @property {THREE.Vector3} centre  shown now
   * @property {THREE.Vector3} size    shown now
   * @property {THREE.Vector3} fromCentre
   * @property {THREE.Vector3} fromSize
   * @property {'enter' | 'morph' | 'idle'} phase
   * @property {number} start
   * @property {number} delay
   */
  /** @type {Map<string, Entry>} */
  let entries = new Map();
  /** @type {{ holder: THREE.Group, start: number }[]} */
  let leaving = [];
  /** @type {THREE.Mesh[]} */
  let pickable = [];
  let hasModel = false;
  let summary = null;

  const centreOf = (p) => new THREE.Vector3(p.min.x + p.size.x / 2, p.min.y + p.size.y / 2, p.min.z + p.size.z / 2);
  const sizeOf = (p) => new THREE.Vector3(p.size.x, p.size.y, p.size.z);

  function addMesh(parent, geometry, set, entryId, { edges = false } = {}) {
    const mesh = new THREE.Mesh(geometry, set.base);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    mesh.userData = { entryId, set };
    if (edges) mesh.add(new THREE.LineSegments(new THREE.EdgesGeometry(geometry), edgeMaterial));
    parent.add(mesh);
    return mesh;
  }

  /** Build a part's meshes at its real size, centred on the origin. */
  function buildContent(part, size) {
    const content = new THREE.Group();
    if (part.appearance === 'container' && part.container) {
      // Tapered body up to the lip, a rim flange the lip rides on, a lid with a bevelled top, end handles.
      const { lipHeight, rim, bottomInset } = part.container;
      const rimThickness = 0.375;
      const bottom = -size.y / 2;
      const bodyW = size.x - 2 * rim;
      const bodyD = size.z - 2 * rim;
      const body = addMesh(content, boxGeometry(bodyW, lipHeight, bodyD, { taper: { bottom: bottomInset } }), MAT.body, part.id);
      body.position.y = bottom + lipHeight / 2;
      const flange = addMesh(content, boxGeometry(size.x, rimThickness, size.z), MAT.rim, part.id);
      flange.position.y = bottom + lipHeight + rimThickness / 2;
      const lidH = Math.max(size.y - lipHeight - rimThickness, 0.25);
      const lid = addMesh(
        content,
        boxGeometry(size.x - 0.25, lidH, size.z - 0.25, { taper: { top: { x: 0.6, z: 0.6 } } }),
        MAT.lid,
        part.id,
      );
      lid.position.y = bottom + lipHeight + rimThickness + lidH / 2;
      for (const z of [-1, 1]) {
        const handle = addMesh(content, boxGeometry(Math.min(8, bodyW * 0.45), 1.1, 0.5), MAT.handle, part.id);
        handle.position.set(0, bottom + lipHeight - 1.6, z * (bodyD / 2 + 0.1));
      }
    } else {
      addMesh(content, boxGeometry(size.x, size.y, size.z, { grainSeed: hash(part.id) }), MAT.lumber, part.id, { edges: true });
    }
    return content;
  }

  function disposeObject(object) {
    object.traverse((o) => {
      if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) o.geometry.dispose();
    });
    object.removeFromParent();
  }

  function createEntry(part, now, delay) {
    const holder = new THREE.Group();
    const slider = new THREE.Group();
    const size = sizeOf(part);
    const content = buildContent(part, size);
    slider.add(content);
    holder.add(slider);
    root.add(holder);
    const centre = centreOf(part);
    holder.position.copy(centre);
    return {
      part, holder, slider, content,
      builtSize: size.clone(), centre, size, fromCentre: centre.clone(), fromSize: size.clone(),
      phase: /** @type {'enter'} */ ('enter'), start: now, delay,
    };
  }

  function rebuildContent(entry) {
    disposeObject(entry.content);
    entry.content = buildContent(entry.part, entry.size);
    entry.slider.add(entry.content);
    entry.builtSize.copy(entry.size);
    pickableDirty = true;
    paint();
  }

  let pickableDirty = true;
  function refreshPickable() {
    pickable = [];
    for (const e of entries.values()) e.content.traverse((o) => o instanceof THREE.Mesh && pickable.push(o));
    pickableDirty = false;
  }

  // ---- Framing ------------------------------------------------------------------------------------------
  const bounds = new THREE.Box3();
  const view = { centre: new THREE.Vector3(), radius: 60 };
  /** Camera glide when the model's size changes; cancelled as soon as the user grabs the view. */
  let glide = null;
  const homeDirection = new THREE.Vector3(0.5, 0.33, 1).normalize();

  function fitDistance(radius) {
    const halfV = THREE.MathUtils.degToRad(FOV / 2);
    const halfH = Math.atan(Math.tan(halfV) * camera.aspect);
    return (radius / Math.sin(Math.min(halfV, halfH))) * (planner ? 1.05 : 1.12);
  }

  function frame(instant) {
    const target = new THREE.Vector3(0, view.centre.y * 0.9, 0);
    const direction = instant ? homeDirection.clone() : camera.position.clone().sub(controls.target).normalize();
    const distance = fitDistance(view.radius);
    if (instant || reduced) {
      controls.target.copy(target);
      camera.position.copy(target).addScaledVector(direction, distance);
      glide = null;
      return;
    }
    glide = {
      start: performance.now(),
      fromTarget: controls.target.clone(),
      toTarget: target,
      fromDistance: camera.position.distanceTo(controls.target),
      toDistance: distance,
    };
  }
  controls.addEventListener('start', () => (glide = null));

  // ---- Model updates ------------------------------------------------------------------------------------
  function setModel(result) {
    const now = performance.now();
    const first = !hasModel;
    const next = new Map();
    const stepCounters = new Map();

    for (const part of result.parts) {
      const existing = entries.get(part.id);
      if (existing && existing.part.appearance === part.appearance) {
        existing.fromCentre.copy(existing.phase === 'enter' ? centreOf(existing.part) : existing.centre);
        existing.fromSize.copy(existing.phase === 'enter' ? sizeOf(existing.part) : existing.size);
        existing.holder.scale.set(1, 1, 1);
        existing.holder.visible = true;
        existing.part = part;
        existing.phase = 'morph';
        existing.start = now;
        existing.delay = 0;
        next.set(part.id, existing);
      } else {
        if (existing) leaving.push({ holder: existing.holder, start: now });
        // First load builds in step order with a stagger; later additions start right away.
        const n = stepCounters.get(part.step) ?? 0;
        stepCounters.set(part.step, n + 1);
        const delay = first ? (part.step - 1) * 0.45 + n * (part.step === 1 ? 0.05 : part.step === 2 ? 0.006 : 0.025) : 0;
        next.set(part.id, createEntry(part, now, Math.min(delay, 2.4)));
      }
    }
    for (const [id, entry] of entries) if (!next.has(id)) leaving.push({ holder: entry.holder, start: now });
    entries = next;
    pickableDirty = true;
    summary = result.summary ?? null;
    if (openId && !entries.has(openId)) openId = null;
    if (selectedId && !entries.has(selectedId)) setSelection(null, false);

    // Bounds of the whole build (target positions).
    bounds.makeEmpty();
    for (const part of result.parts) {
      bounds.expandByPoint(new THREE.Vector3(part.min.x, part.min.y, part.min.z));
      bounds.expandByPoint(new THREE.Vector3(part.min.x + part.size.x, part.min.y + part.size.y, part.min.z + part.size.z));
    }
    if (bounds.isEmpty()) bounds.set(new THREE.Vector3(), new THREE.Vector3(1, 1, 1));
    const centre = bounds.getCenter(new THREE.Vector3());
    rootTarget.set(-centre.x, 0, -centre.z);
    if (first) root.position.copy(rootTarget);
    view.centre.set(0, centre.y, 0);
    view.radius = bounds.getSize(new THREE.Vector3()).length() / 2;

    const reach = view.radius * 1.6;
    Object.assign(sun.shadow.camera, { left: -reach, right: reach, top: reach, bottom: -reach, near: 1, far: 2000 });
    sun.shadow.camera.updateProjectionMatrix();
    if (planner) {
      grid?.removeFromParent();
      grid?.geometry.dispose();
      const span = Math.ceil((Math.max(bounds.max.x - bounds.min.x, bounds.max.z - bounds.min.z) + 120) / 12) * 12;
      grid = new THREE.GridHelper(span, span / 12, COLOR.grid, COLOR.grid); // one line per foot
      /** @type {THREE.Material} */ (grid.material).transparent = true;
      /** @type {THREE.Material} */ (grid.material).opacity = 0.7;
      grid.position.y = 0.02;
      scene.add(grid);
    }

    hasModel = true;
    frame(first);
    paint();
    drawDimensions();
  }
  const rootTarget = new THREE.Vector3();

  // ---- Selection, hover, drawers ------------------------------------------------------------------------
  /** @type {string | null} */ let selectedId = null;
  /** @type {string | null} */ let hoverId = null;
  /** @type {string | null} */ let openId = null;
  /** @type {((info: any) => void) | null} */ let selectCallback = null;

  function lookFor(entry) {
    const selected = selectedId ? entries.get(selectedId) : null;
    if (entry.part.id === selectedId) return 'focus';
    // Light up every identical cut (all 50 rails), but not every bin: a bin is picked on its own.
    if (selected && selected.part.role === 'cut' && entry.part.partNumber === selected.part.partNumber) return 'group';
    if (entry.part.id === hoverId) return 'hover';
    return 'base';
  }

  function paint() {
    for (const entry of entries.values()) {
      const look = lookFor(entry);
      entry.content.traverse((o) => {
        if (o instanceof THREE.Mesh) o.material = o.userData.set[look];
      });
    }
  }

  function infoFor(id) {
    const entry = id ? entries.get(id) : null;
    if (!entry) return null;
    const p = entry.part;
    let qty = 0;
    for (const e of entries.values()) if (e.part.partNumber === p.partNumber) qty++;
    return {
      id: p.id, partNumber: p.partNumber, name: p.name, role: p.role, stock: p.stock,
      length: p.length, width: p.width, thickness: p.thickness, qty, open: openId === p.id,
    };
  }

  function setSelection(id, notify = true) {
    selectedId = id;
    paint();
    drawDimensions();
    if (notify) selectCallback?.(infoFor(id));
  }

  /** Planner click: bins toggle out/in and select; other parts select; empty space clears. */
  function clickPart(id) {
    const entry = id ? entries.get(id) : null;
    if (!entry) {
      openId = null;
      return setSelection(null);
    }
    if (entry.part.appearance === 'container') {
      if (openId === id) {
        openId = null;
        return setSelection(null);
      }
      openId = id;
      return setSelection(id);
    }
    openId = null;
    setSelection(selectedId === id ? null : id);
  }

  // ---- Dimensions ---------------------------------------------------------------------------------------
  let dimensionsVisible = false;
  const dimMaterials = {
    overall: new THREE.LineBasicMaterial({ color: COLOR.dimension }),
    selected: new THREE.LineBasicMaterial({ color: COLOR.dimensionSelected }),
  };
  allMaterials.push(dimMaterials.overall, dimMaterials.selected);

  function label(text, selected) {
    const el = document.createElement('div');
    el.textContent = text;
    el.style.cssText = [
      'font: 600 12px/1 "IBM Plex Mono", ui-monospace, monospace',
      'padding: 4px 7px',
      'border-radius: 999px',
      `background: ${selected ? '#f47a3c' : 'rgba(255,255,255,0.92)'}`,
      `color: ${selected ? '#000' : '#232325'}`,
      `border: 1px solid ${selected ? '#a84a1a' : '#d9d7d0'}`,
      'white-space: nowrap',
    ].join(';');
    return new CSS2DObject(el);
  }

  /** One dimension: extension lines from a and b along `offset`, a dimension line between, ticks and a label. */
  function dimension(a, b, offset, text, selected) {
    const tick = offset.clone().setLength(2);
    const a2 = a.clone().add(offset);
    const b2 = b.clone().add(offset);
    const ext = offset.clone().setLength(offset.length() + 2);
    const points = [
      a, a.clone().add(ext), b, b.clone().add(ext),
      a2, b2,
      a2.clone().sub(tick), a2.clone().add(tick),
      b2.clone().sub(tick), b2.clone().add(tick),
    ];
    const line = new THREE.LineSegments(
      new THREE.BufferGeometry().setFromPoints(points),
      selected ? dimMaterials.selected : dimMaterials.overall,
    );
    const tag = label(text, selected);
    tag.position.copy(a2).add(b2).multiplyScalar(0.5);
    dims.add(line, tag);
  }

  function drawDimensions() {
    dims.children.slice().forEach((child) => {
      if (child instanceof CSS2DObject) child.element.remove();
      disposeObject(child);
    });
    if (!dimensionsVisible || bounds.isEmpty()) return;
    const { min, max } = bounds;
    const V = (x, y, z) => new THREE.Vector3(x, y, z);
    const width = summary?.overallWidth ?? max.x - min.x;
    const height = summary?.overallHeight ?? max.y - min.y;
    const depth = summary?.overallDepth ?? max.z - min.z;
    dimension(V(min.x, 0, max.z), V(max.x, 0, max.z), V(0, 0, 12), `W ${fmt(width)}`, false);
    dimension(V(min.x, 0, max.z), V(min.x, max.y, max.z), V(-12, 0, 0), `H ${fmt(height)}`, false);
    dimension(V(max.x, 0, min.z), V(max.x, 0, max.z), V(12, 0, 0), `D ${fmt(depth)}`, false);

    const entry = selectedId ? entries.get(selectedId) : null;
    if (entry) {
      const p = entry.part;
      const slide = openId === p.id ? p.size.z * DRAWER_OUT : 0;
      const lo = V(p.min.x, p.min.y, p.min.z + slide);
      const hi = V(p.min.x + p.size.x, p.min.y + p.size.y, p.min.z + p.size.z + slide);
      // Label each world axis with the matching part dimension (length / width / thickness).
      const byAxis = [p.size.x, p.size.y, p.size.z];
      const named = [p.length, p.width, p.thickness];
      const text = (axisSize) => {
        const i = named.findIndex((n) => Math.abs(n - axisSize) < 1e-6);
        return fmt(i >= 0 ? named[i] : axisSize);
      };
      dimension(V(lo.x, hi.y, hi.z), V(hi.x, hi.y, hi.z), V(0, 4, 0), text(byAxis[0]), true);
      dimension(V(hi.x, lo.y, hi.z), V(hi.x, hi.y, hi.z), V(4, 0, 0), text(byAxis[1]), true);
      dimension(V(hi.x, hi.y, lo.z), V(hi.x, hi.y, hi.z), V(4, 4, 0).setLength(4), text(byAxis[2]), true);
    }
  }

  // ---- Pointer ------------------------------------------------------------------------------------------
  const raycaster = new THREE.Raycaster();
  const ndc = new THREE.Vector2();
  function entryAt(event) {
    if (pickableDirty) refreshPickable();
    const rect = renderer.domElement.getBoundingClientRect();
    ndc.set(((event.clientX - rect.left) / rect.width) * 2 - 1, -((event.clientY - rect.top) / rect.height) * 2 + 1);
    raycaster.setFromCamera(ndc, camera);
    const hit = raycaster.intersectObjects(pickable, false)[0];
    return hit ? /** @type {string} */ (hit.object.userData.entryId) : null;
  }

  let down = null;
  const onDown = (e) => (down = { x: e.clientX, y: e.clientY, t: performance.now() });
  const onUp = (e) => {
    if (!down) return;
    const still = Math.hypot(e.clientX - down.x, e.clientY - down.y) < 5 && performance.now() - down.t < 600;
    down = null;
    if (still && planner) clickPart(entryAt(e));
  };
  const onMove = (e) => {
    if (!planner || e.buttons || e.pointerType !== 'mouse') return;
    const id = entryAt(e);
    if (id === hoverId) return;
    hoverId = id;
    renderer.domElement.style.cursor = id ? 'pointer' : 'grab';
    paint();
  };
  const onLeave = () => {
    if (hoverId) {
      hoverId = null;
      paint();
    }
  };
  renderer.domElement.style.cursor = 'grab';
  renderer.domElement.addEventListener('pointerdown', onDown);
  renderer.domElement.addEventListener('pointerup', onUp);
  renderer.domElement.addEventListener('pointermove', onMove);
  renderer.domElement.addEventListener('pointerleave', onLeave);

  // ---- Size ---------------------------------------------------------------------------------------------
  function resize() {
    const w = host.clientWidth || 1;
    const h = host.clientHeight || 1;
    renderer.setSize(w, h, false);
    labels.setSize(w, h);
    camera.aspect = w / h;
    camera.updateProjectionMatrix();
  }
  const resizeObserver = new ResizeObserver(resize);
  resizeObserver.observe(host);
  resize();

  // ---- Animation ----------------------------------------------------------------------------------------
  const ease = (k) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);
  const easeInOut = (k) => (k < 0.5 ? 4 * k * k * k : 1 - Math.pow(-2 * k + 2, 3) / 2);

  function animate(now) {
    for (const e of entries.values()) {
      const goalCentre = centreOf(e.part);
      const goalSize = sizeOf(e.part);
      const t = (now - e.start) / 1000 - e.delay;

      if (e.phase === 'enter') {
        const k = reduced ? 1 : ease(t / ENTER_S);
        e.centre.copy(goalCentre);
        e.size.copy(goalSize);
        e.holder.visible = k > 0;
        e.holder.position.copy(goalCentre);
        e.holder.scale.set(1, 1, 1);
        if (e.part.assemble === 'grow') {
          e.holder.scale.y = Math.max(k, 0.001);
          e.holder.position.y = e.part.min.y + (goalSize.y / 2) * k;
        } else if (e.part.assemble === 'drop') {
          e.holder.position.y += (1 - k) * 30;
        } else {
          e.holder.position.z += (1 - k) * 50;
        }
        if (k >= 1) e.phase = 'idle';
      } else if (e.phase === 'morph') {
        const k = reduced ? 1 : easeInOut(Math.min(t / MORPH_S, 1));
        e.centre.lerpVectors(e.fromCentre, goalCentre, k);
        e.size.lerpVectors(e.fromSize, goalSize, k);
        e.holder.position.copy(e.centre);
        e.content.scale.set(e.size.x / e.builtSize.x, e.size.y / e.builtSize.y, e.size.z / e.builtSize.z);
        if (k >= 1) {
          e.phase = 'idle';
          if (!e.builtSize.equals(goalSize)) {
            e.size.copy(goalSize);
            rebuildContent(e);
          }
          e.content.scale.set(1, 1, 1);
        }
      }

      // Drawer: ease the slider out or back in.
      const slideGoal = e.part.id === openId ? e.part.size.z * DRAWER_OUT : 0;
      e.slider.position.z = reduced ? slideGoal : e.slider.position.z + (slideGoal - e.slider.position.z) * 0.14;
    }

    leaving = leaving.filter((l) => {
      const k = reduced ? 1 : ease((now - l.start) / 1000 / LEAVE_S);
      l.holder.scale.setScalar(Math.max(1 - k, 0.001));
      if (k < 1) return true;
      disposeObject(l.holder);
      return false;
    });

    root.position.lerp(rootTarget, reduced ? 1 : 0.08);

    if (glide) {
      const k = easeInOut(Math.min((now - glide.start) / 700, 1));
      const direction = camera.position.clone().sub(controls.target).normalize();
      controls.target.lerpVectors(glide.fromTarget, glide.toTarget, k);
      camera.position.copy(controls.target).addScaledVector(direction, THREE.MathUtils.lerp(glide.fromDistance, glide.toDistance, k));
      if (k >= 1) glide = null;
    }
  }

  renderer.setAnimationLoop((now) => {
    animate(now);
    controls.update();
    renderer.render(scene, camera);
    labels.render(scene, camera);
  });

  return {
    setModel,
    setDimensionsVisible(visible) {
      dimensionsVisible = visible;
      drawDimensions();
    },
    onSelect(callback) {
      selectCallback = callback;
    },
    select(id) {
      clickPart(id);
    },
    resetView() {
      camera.position.copy(controls.target).addScaledVector(homeDirection, camera.position.distanceTo(controls.target));
      frame(false);
    },
    dispose() {
      renderer.setAnimationLoop(null);
      resizeObserver.disconnect();
      controls.dispose();
      for (const e of entries.values()) disposeObject(e.holder);
      for (const l of leaving) disposeObject(l.holder);
      dimensionsVisible = false;
      drawDimensions(); // removes the label elements
      grid?.geometry.dispose();
      floor.geometry.dispose();
      /** @type {THREE.Material} */ (floor.material).dispose();
      allMaterials.forEach((m) => m.dispose());
      grain.dispose();
      environment.dispose();
      pmrem.dispose();
      renderer.dispose();
      renderer.domElement.remove();
      labels.domElement.remove();
    },
  };
}
