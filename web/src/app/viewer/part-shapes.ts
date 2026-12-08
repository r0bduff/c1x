/*
 * Turns one API part into three.js objects (EP-Model-Viewer/ST-02). No plan knowledge: everything
 * comes from the part's generic fields (docs/requirements/EP-Plan-Engine/paper-test.md §5.6).
 * No WebGL here, so unit tests can build parts and measure them.
 * Only parts-scene.ts imports this file, lazily, so three.js stays out of the first download.
 */
import * as THREE from 'three';
import type { Axis, Part } from '../api/models';

// three.js needs numbers, not CSS variables. Each matches a brand token (web/src/styles/c1x-tokens.css).
const COLORS = {
  lumber: 0xc9a46a, // --pine
  lumberTreated: 0xb5a369, // --pine with a faint green tint (pressure-treated wood)
  sheet: 0xe1cdad, // --pine, paler (plywood)
  charcoal: 0x3a3b3f, // --hairline (dark)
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
  edge: THREE.LineBasicMaterial;
  dispose(): void;
}

export function createLook(): Look {
  const material = (color: number) =>
    new THREE.MeshStandardMaterial({ color, roughness: 0.85, metalness: 0 });
  const body = {
    lumber: material(COLORS.lumber),
    'lumber-treated': material(COLORS.lumberTreated),
    sheet: material(COLORS.sheet),
    container: material(COLORS.charcoal),
    'reference-body': material(COLORS.charcoal),
    'reference-accent': material(COLORS.orange),
  };
  const lid = material(COLORS.orange);
  const edge = new THREE.LineBasicMaterial({ color: COLORS.edge });
  return {
    body,
    lid,
    edge,
    dispose() {
      Object.values(body).forEach((m) => m.dispose());
      lid.dispose();
      edge.dispose();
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

/**
 * The face outline in the part's own frame: u along `faceAxes.u`, v along `faceAxes.v`, centred on
 * the part's centre. The blank's four corners, each clipped corner replaced by its clip line.
 */
export function partOutline(part: Part): [number, number][] {
  const size = { length: part.length, width: part.width, thickness: part.thickness };
  const a = size[part.orientation[part.faceAxes.u]];
  const b = size[part.orientation[part.faceAxes.v]];
  const clip = (corner: string) =>
    part.cuts.find((c) => c.kind === 'clip' && c.corner === corner) as
      { du: number; dv: number } | undefined;

  // Counter-clockwise from the minimum corner: each corner gives the point we arrive at, then leave from.
  const du = (corner: string) => clip(corner)?.du ?? 0;
  const dv = (corner: string) => clip(corner)?.dv ?? 0;
  const points: [number, number][] = [
    [0, dv('u-min-v-min')],
    [du('u-min-v-min'), 0],
    [a - du('u-max-v-min'), 0],
    [a, dv('u-max-v-min')],
    [a, b - dv('u-max-v-max')],
    [a - du('u-max-v-max'), b],
    [du('u-min-v-max'), b],
    [0, b - dv('u-min-v-max')],
  ];
  const outline = points.filter(([u, v], i) => {
    const [pu, pv] = points[(i + points.length - 1) % points.length];
    return Math.abs(u - pu) > 1e-9 || Math.abs(v - pv) > 1e-9; // a clip that spans the edge repeats a point
  });
  return outline.map(([u, v]) => [u - a / 2, v - b / 2]);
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

/** The hints leave a body and a lid with real size; if not, the container is drawn as a plain block. */
function hintsFit(part: Part): boolean {
  const h = part.containerHints;
  if (!h) return false;
  const { x, y, z } = part.size;
  return (
    h.lipHeight > 0 &&
    h.lipHeight < y &&
    x - 2 * h.rim - 2 * h.bottomInsetX > 0 &&
    z - 2 * h.rim - 2 * h.bottomInsetZ > 0
  );
}

/** A bin-like container: charcoal body narrowing toward the bottom, full-width lid from the lip up. */
function containerShape(part: Part, look: Look): THREE.Object3D[] {
  const hints = part.containerHints!;
  const { x, y, z } = part.size;
  const bodyHeight = hints.lipHeight;
  const body = new THREE.BoxGeometry(x - 2 * hints.rim, bodyHeight, z - 2 * hints.rim);
  const at = body.attributes['position'];
  for (let i = 0; i < at.count; i++) {
    if (at.getY(i) < 0) {
      at.setX(i, at.getX(i) * (1 - (2 * hints.bottomInsetX) / (x - 2 * hints.rim)));
      at.setZ(i, at.getZ(i) * (1 - (2 * hints.bottomInsetZ) / (z - 2 * hints.rim)));
    }
  }
  const bodyMesh = solid(body, bodyMaterial(look, part.appearance), look);
  bodyMesh.position.y = -y / 2 + bodyHeight / 2;
  const lidHeight = y - bodyHeight;
  const lidMesh = solid(new THREE.BoxGeometry(x, lidHeight, z), look.lid, look);
  lidMesh.position.y = -y / 2 + bodyHeight + lidHeight / 2;
  return [bodyMesh, lidMesh];
}

/**
 * Builds one part, ready to add to the model. The returned group sits at the part's centre
 * (`min + size / 2`); what's inside is turned about the thickness axis when the part has a rotation.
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
  if (part.appearance === 'container' && upright && hintsFit(part)) {
    holder.add(...containerShape(part, look));
    return holder;
  }

  const mesh = solid(extrudedBlank(part, axis), bodyMaterial(look, part.appearance), look);
  if (part.rotation) {
    const theta = Math.atan2(part.rotation.rise, part.rotation.run);
    // three.js turns a positive angle about Y from Z toward X, so the one axis whose faces go
    // X then Z turns the other way (paper test §5.6 item 2).
    mesh.rotation[axis] = axis === 'y' ? -theta : theta;
  }
  holder.add(mesh);
  return holder;
}
