/*
 * Turns one API part into three.js objects (EP-Model-Viewer/ST-02). No plan knowledge: everything
 * comes from the part's generic fields (docs/requirements/EP-Plan-Engine/paper-test.md §5.6).
 * No WebGL here, so unit tests can build parts and measure them.
 * The viewer loads this file lazily, so three.js stays out of the first download.
 * A container's shape is in container-shape.ts (CR-12).
 */
import * as THREE from 'three';
import type { Axis, Part } from '../api/models';
import { Paint, PieceCache, containerFits, containerMeshes } from './container-shape';
import { partOutline } from './part-outline';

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
  slot: THREE.Material;
  edge: THREE.LineBasicMaterial;
  /** Container pieces, built once per size and hints and shared by identical containers. */
  shapes: PieceCache;
  dispose(): void;
}

export function createLook(): Look {
  const material = (color: number, roughness = 0.85) =>
    new THREE.MeshStandardMaterial({ color, roughness, metalness: 0 });
  const body = {
    lumber: material(COLORS.lumber),
    'lumber-treated': material(COLORS.lumberTreated),
    sheet: material(COLORS.sheet),
    container: material(COLORS.blade, 0.6),
    'reference-body': material(COLORS.charcoal),
    'reference-accent': material(COLORS.orange),
  };
  const lid = material(COLORS.orange, 0.45);
  const slot = new THREE.MeshBasicMaterial({ color: COLORS.slot });
  const edge = new THREE.LineBasicMaterial({ color: COLORS.edge });
  const shapes: PieceCache = new Map();
  return {
    body,
    lid,
    slot,
    edge,
    shapes,
    dispose() {
      Object.values(body).forEach((m) => m.dispose());
      lid.dispose();
      slot.dispose();
      edge.dispose();
      shapes.forEach((pieces) => pieces.forEach((p) => p.geometry.dispose()));
    },
  };
}

/** A look the viewer doesn't know falls back to plain lumber. */
export function bodyMaterial(look: Look, appearance: string): THREE.Material {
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
function solid(geometry: THREE.BufferGeometry, material: THREE.Material, look: Look): THREE.Mesh {
  const mesh = new THREE.Mesh(geometry, material);
  mesh.add(new THREE.LineSegments(new THREE.EdgesGeometry(geometry), look.edge));
  return mesh;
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
  const axis = thicknessAxis(part);
  const upright = axis === 'y' && !part.rotation;
  if (part.appearance === 'container' && upright && containerFits(part)) {
    const paints: Record<Paint, THREE.Material> = {
      body: bodyMaterial(look, part.appearance),
      lid: look.lid,
      slot: look.slot,
    };
    holder.add(...containerMeshes(part, paints, look.shapes));
    return holder;
  }

  const mesh = solid(extrudedBlank(part, axis), bodyMaterial(look, part.appearance), look);
  if (part.rotation) mesh.quaternion.copy(turnQuaternion(part));
  holder.add(mesh);
  return holder;
}
