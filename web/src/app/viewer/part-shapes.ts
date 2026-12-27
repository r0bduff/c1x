/*
 * Turns one API part into three.js objects (EP-Model-Viewer/ST-02). No plan knowledge: everything
 * comes from the part's generic fields (docs/requirements/EP-Plan-Engine/paper-test.md §5.6).
 * No WebGL here, so unit tests can build parts and measure them.
 * The viewer loads this file lazily, so three.js stays out of the first download.
 * A container's shape is in container-shape.ts (CR-12).
 */
import * as THREE from 'three';
import type { Axis, Part, ToolFile } from '../api/models';
import { Paint, PieceCache, containerFits, containerMeshes } from './container-shape';
import { partOutline } from './part-outline';
import { beveledBlank } from './bevel-shape';
import { buildTool } from './tool-shapes';

// three.js needs numbers, not CSS variables. Each matches a brand token (web/src/styles/c1x-tokens.css).
const COLORS = {
  lumber: 0xc9a46a, // --pine
  lumberTreated: 0xb5a369, // --pine with a faint green tint (pressure-treated wood)
  sheet: 0xe1cdad, // --pine, paler (plywood)
  charcoal: 0x3a3b3f, // --hairline (dark)
  blade: 0x232325, // --blade
  slot: 0x3a2a20, // a dark shade of --orange, so tie-down slots read as holes
  orange: 0xf47a3c, // --orange
  edge: 0x55575b, // --graphite
  metal: 0x8a8c90, // --border-strong
  glazing: 0xece8df, // --paper-tint
  wall: 0xd9d7d0, // --hairline
  mdf: 0xb39672, // CR-19 requirement 5: brown MDF
  laminate: 0x2b2d31, // CR-19 requirement 5: dark countertop laminate
  brightMetal: 0xc3c6ca, // CR-19 requirement 5: silver pulls
};

const AXES: Axis[] = ['x', 'y', 'z'];
const UNIT: Record<Axis, THREE.Vector3> = {
  x: new THREE.Vector3(1, 0, 0),
  y: new THREE.Vector3(0, 1, 0),
  z: new THREE.Vector3(0, 0, 1),
};

export type Motion = 'grow' | 'drop' | 'slide-in';

/** The materials a build draws with. Make one per scene and dispose it with the scene. */
export interface Look {
  body: Record<string, THREE.Material>;
  lid: THREE.Material;
  glazing: THREE.Material;
  wall: THREE.Material;
  slot: THREE.Material;
  edge: THREE.LineBasicMaterial;
  contextEdge: THREE.LineBasicMaterial;
  ribs: THREE.LineBasicMaterial;
  /** Container, cylinder and tool pieces, built once and shared by identical parts. */
  shapes: PieceCache;
  /** A tool's file, when it has arrived. */
  tool: (id: string) => ToolFile | undefined;
  /** Tool piece materials, one per colour and finish. */
  finishes: Map<string, THREE.Material>;
  dispose(): void;
}

export function createLook(tool: Look['tool'] = () => undefined): Look {
  const material = (color: number, roughness = 0.85) =>
    new THREE.MeshStandardMaterial({ color, roughness, metalness: 0 });
  // Custom blending keeps context in the opaque render queue, where we can draw it before solid parts.
  const context = {
    opacity: 0.15,
    depthWrite: false,
    blending: THREE.CustomBlending,
    blendSrc: THREE.SrcAlphaFactor,
    blendDst: THREE.OneMinusSrcAlphaFactor,
    blendSrcAlpha: THREE.OneFactor,
  };
  const body = {
    lumber: material(COLORS.lumber),
    'lumber-treated': material(COLORS.lumberTreated),
    sheet: material(COLORS.sheet),
    container: material(COLORS.blade, 0.6),
    'reference-body': material(COLORS.charcoal),
    'reference-accent': material(COLORS.orange),
    metal: new THREE.MeshStandardMaterial({ color: COLORS.metal, roughness: 0.35, metalness: 0.2 }),
    // DF-009: a locked preview's rounded sizes can end MDF and the laminate on it at one height, so the MDF steps back.
    mdf: Object.assign(material(COLORS.mdf), { polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 }),
    laminate: material(COLORS.laminate, 0.35),
    'bright-metal': new THREE.MeshStandardMaterial({ color: COLORS.brightMetal, roughness: 0.4, metalness: 0.55 }),
  };
  const glazing = new THREE.MeshStandardMaterial({
    color: COLORS.glazing, transparent: true, opacity: 0.3, depthWrite: false, roughness: 0.45,
  });
  const wall = new THREE.MeshBasicMaterial({ color: COLORS.wall, ...context });
  const lid = material(COLORS.orange, 0.45);
  const slot = new THREE.MeshBasicMaterial({ color: COLORS.slot });
  const edge = new THREE.LineBasicMaterial({ color: COLORS.edge });
  const contextEdge = new THREE.LineBasicMaterial({ color: COLORS.edge, ...context });
  const ribs = new THREE.LineBasicMaterial({
    color: COLORS.edge, transparent: true, opacity: 0.25, depthWrite: false,
  });
  const shapes: PieceCache = new Map();
  const finishes = new Map<string, THREE.Material>();
  return {
    body,
    lid,
    glazing,
    wall,
    slot,
    edge,
    contextEdge,
    ribs,
    shapes,
    tool,
    finishes,
    dispose() {
      finishes.forEach((m) => m.dispose());
      Object.values(body).forEach((m) => m.dispose());
      lid.dispose();
      glazing.dispose();
      wall.dispose();
      slot.dispose();
      edge.dispose();
      contextEdge.dispose();
      ribs.dispose();
      shapes.forEach((pieces) => pieces.forEach((p) => p.geometry.dispose()));
    },
  };
}

/** A look the viewer doesn't know falls back to plain lumber. */
export function bodyMaterial(look: Look, appearance: string): THREE.Material {
  if (appearance === 'clear') return look.glazing;
  if (appearance === 'wall') return look.wall;
  return look.body[appearance] ?? look.body['lumber'];
}

/**
 * How a part arrives. An unknown style falls back to `drop`. A turned part never `grow`s: scaling
 * along the world's Y axis would skew it (paper test §5.6 item 4), so it drops instead.
 */
export function motionFor(part: Part): Motion {
  const style: string = part.assemble;
  if (style === 'slide-in') return 'slide-in';
  if (style === 'grow' && !part.rotation) return 'grow';
  return 'drop';
}

/** Which world axis the part's thickness runs along. */
function thicknessAxis(part: Part): Axis {
  return AXES.find((a) => part.orientation[a] === 'thickness') ?? 'z';
}

/** The turn applied to the blank in the finished pose, also used to undo it in the pile. */
export function turnQuaternion(part: Part): THREE.Quaternion {
  const turn = new THREE.Quaternion();
  if (!part.rotation) return turn;

  const { run, rise, about = 'thickness' } = part.rotation;
  const axis = AXES.find((a) => part.orientation[a] === about)!;
  const from = about === 'thickness' ? part.faceAxes.u
    : AXES.find((a) => part.orientation[a] === (about === 'length' ? 'width' : 'thickness'))!;
  // Positive right-handed turns go X to Y about Z, Y to Z about X, and Z to X about Y.
  const positiveFrom: Record<Axis, Axis> = { x: 'y', y: 'z', z: 'x' };
  const sign = from === positiveFrom[axis] ? 1 : -1;
  return turn.setFromAxisAngle(UNIT[axis], sign * Math.atan2(rise, run));
}

/** An outlined mesh: the shape's faces plus graphite edge lines. */
function solid(geometry: THREE.BufferGeometry, material: THREE.Material, edge: THREE.LineBasicMaterial): THREE.Mesh {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.add(new THREE.LineSegments(new THREE.EdgesGeometry(geometry), edge));
  return mesh;
}

const ROUND_SEGMENTS = 24;

function cylinder(part: Part, look: Look, material: THREE.Material, edge: THREE.LineBasicMaterial): THREE.Mesh {
  const radius = Math.min(part.width, part.thickness) / 2;
  const half = part.length / 2;
  const key = `cylinder|${radius}|${part.length}`;
  let pieces = look.shapes.get(key);
  if (!pieces) {
    const geometry = new THREE.CylinderGeometry(radius, radius, part.length, ROUND_SEGMENTS);
    pieces = [{ name: 'cylinder', paint: 'body', geometry }];
    look.shapes.set(key, pieces);
  }
  const mesh = new THREE.Mesh(pieces[0].geometry, material);
  const points: number[] = [];
  for (const y of [-half, half]) {
    for (let i = 0; i < ROUND_SEGMENTS; i++) {
      for (const end of [i, (i + 1) % ROUND_SEGMENTS]) {
        const angle = 2 * Math.PI * end / ROUND_SEGMENTS;
        points.push(radius * Math.sin(angle), y, radius * Math.cos(angle));
      }
    }
  }
  const first = points.length / 3;
  points.push(radius, -half, 0, radius, half, 0, -radius, -half, 0, -radius, half, 0);
  const positions = new THREE.Float32BufferAttribute(points, 3).setUsage(THREE.DynamicDrawUsage);
  const geometry = new THREE.BufferGeometry().setAttribute('position', positions);
  const outline = new THREE.LineSegments(geometry, edge);
  outline.frustumCulled = false;
  const eye = new THREE.Vector3();
  outline.onBeforeRender = (_renderer, _scene, camera) => {
    outline.worldToLocal(camera.getWorldPosition(eye));
    // On each side, use the generator of the 24-sided cylinder the camera sees in silhouette.
    const angle = Math.atan2(eye.x, eye.z);
    const tangent = Math.acos(Math.min(1, radius / Math.hypot(eye.x, eye.z)));
    const segment = 2 * Math.PI / ROUND_SEGMENTS;
    for (const [i, side] of [-1, 1].entries()) {
      const at = Math.round((angle + side * tangent) / segment) * segment;
      const x = radius * Math.sin(at);
      const z = radius * Math.cos(at);
      positions.setXYZ(first + 2 * i, x, -half, z);
      positions.setXYZ(first + 2 * i + 1, x, half, z);
    }
    positions.needsUpdate = true;
  };
  mesh.add(outline);
  const along = AXES.find((a) => part.orientation[a] === 'length')!;
  mesh.quaternion.setFromUnitVectors(UNIT.y, UNIT[along]);
  return mesh;
}

function roofRibs(part: Part, axis: Axis, material: THREE.LineBasicMaterial): THREE.LineSegments {
  const length = AXES.find((a) => part.orientation[a] === 'length')!;
  const width = AXES.find((a) => part.orientation[a] === 'width')!;
  const points: THREE.Vector3[] = [];
  for (let across = 2.6; across < part.width; across += 2.6) {
    for (const end of [-1, 1]) {
      const point = new THREE.Vector3();
      point[length] = end * part.length / 2;
      point[width] = across - part.width / 2;
      point[axis] = part.thickness / 2 + 0.001;
      points.push(point);
    }
  }
  const ribs = new THREE.LineSegments(new THREE.BufferGeometry().setFromPoints(points), material);
  ribs.renderOrder = 1; // the panel tint goes down before its fine lines
  return ribs;
}

/** Face outline pushed through the thickness, centred on the origin, axes lined up with the world's. */
function extrudedBlank(part: Part, axis: Axis): THREE.BufferGeometry {
  const { u, v } = part.faceAxes;
  // Pick the order that keeps the three axes right-handed, so no face ends up inside out.
  const swap = axis === 'y';
  const shape = new THREE.Shape(
    partOutline(part).map(([pu, pv]) =>
      swap ? new THREE.Vector2(pv, pu) : new THREE.Vector2(pu, pv),
    ),
  );
  const geometry = new THREE.ExtrudeGeometry(shape, { depth: part.thickness, bevelEnabled: false });
  geometry.translate(0, 0, -part.thickness / 2);
  geometry.applyMatrix4(
    new THREE.Matrix4().makeBasis(UNIT[swap ? v : u], UNIT[swap ? u : v], UNIT[axis]),
  );
  return geometry;
}

/**
 * Builds one part, ready to add to the model. The returned group sits at the part's centre
 * (`min + size / 2`); what's inside is turned about the selected part axis when the part has a rotation.
 */
export function buildPart(part: Part, look: Look): THREE.Group {
  const holder = new THREE.Group();
  holder.position.set(
    part.min.x + part.size.x / 2,
    part.min.y + part.size.y / 2,
    part.min.z + part.size.z / 2,
  );
  if (part.shape === 'tool') {
    holder.quaternion.copy(turnQuaternion(part));
    return buildTool(holder, part, look);
  }
  const axis = thicknessAxis(part);
  const upright = axis === 'y' && !part.rotation;
  const context = part.role === 'context';
  let appearance = part.appearance;
  if (context) appearance = 'wall';
  else if (part.role === 'hardware') appearance = 'metal';
  else if (appearance === 'wall' || (appearance === 'metal' && part.role !== 'reference')) appearance = 'lumber';

  if (part.shape !== 'cylinder' && appearance === 'container' && upright && containerFits(part)) {
    const paints: Record<Paint, THREE.Material> = {
      body: bodyMaterial(look, appearance),
      lid: look.lid,
      slot: look.slot,
    };
    holder.add(...containerMeshes(part, paints, look.shapes));
    return holder;
  }

  const material = bodyMaterial(look, appearance);
  const edge = context ? look.contextEdge : look.edge;
  const mesh = part.shape === 'cylinder'
    ? cylinder(part, look, material, edge)
    : solid(part.cuts.some((cut) => cut.kind !== 'clip')
      ? beveledBlank(part, axis) : extrudedBlank(part, axis), material, edge);
  if (appearance === 'clear') mesh.add(roofRibs(part, axis, look.ribs));
  if (context) {
    holder.renderOrder = -1;
    mesh.userData['context'] = true;
    mesh.traverse((object) => (object.renderOrder = -1));
  }
  if (part.rotation) mesh.quaternion.premultiply(turnQuaternion(part));
  holder.add(mesh);
  return holder;
}
