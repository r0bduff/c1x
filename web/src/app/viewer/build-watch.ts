/*
 * Watch it build (EP-Model-Viewer/CR-16): the plan for playing a build by its steps, and where cut parts wait before
 * their step. No renderer, so unit tests can read it. Only model-stage.ts imports this file.
 * Everything comes from the configure response's steps and parts (a part says which step adds it): no plan knowledge.
 */
import * as THREE from 'three';
import type { Axis, AssemblyStep, Part } from '../api/models';

const AXES: Axis[] = ['x', 'y', 'z'];
const UNIT: Record<Axis, THREE.Vector3> = {
  x: new THREE.Vector3(1, 0, 0),
  y: new THREE.Vector3(0, 1, 0),
  z: new THREE.Vector3(0, 0, 1),
};

// The design's timings (revised Plan page, watch()).
export const LEAD_SECONDS = 0.4; // before the first step
export const FLIGHT_SECONDS = 0.6; // one part from the pile into place
const STEP_BASE = 0.9;
const PER_PART = 0.04;
const STEP_CAP = 2.1;
const WORK_ONLY = 1.1; // a step that only works on parts
const NOTHING = 0.7; // a step with neither
/** Seconds the last step's lights stay on before play ends. */
export const TAIL_SECONDS = 0.6;

export interface WatchStep {
  caption: string;
  start: number;
  end: number;
  /** Parts this step puts in place, each with the seconds after the step starts that it leaves the pile. */
  added: { id: string; delay: number }[];
  /** Parts it works on where they are (they glow, they don't move). */
  works: string[];
}

export interface Placement {
  position: THREE.Vector3;
  quaternion: THREE.Quaternion;
}

/** The step timeline, in seconds from the start of play. A step adds the parts whose own `step` is its number. */
export function watchSteps(steps: AssemblyStep[], parts: Part[], total = steps.length): WatchStep[] {
  let t = LEAD_SECONDS;
  return steps.map((s) => {
    const mine = parts.filter((p) => p.step === s.number);
    const works = (s.worksOn ?? []).filter((id) => !mine.some((p) => p.id === id));
    const seconds = mine.length ? Math.min(STEP_BASE + PER_PART * mine.length, STEP_CAP) : works.length ? WORK_ONLY : NOTHING;
    const spread = seconds - STEP_BASE; // the parts leave the pile one after another across it
    const step: WatchStep = {
      caption: `Step ${s.number} of ${total}: ${s.title}`,
      start: t,
      end: t + seconds,
      added: mine.map((p, k) => ({ id: p.id, delay: mine.length > 1 ? (spread * k) / (mine.length - 1) : 0 })),
      works,
    };
    t += seconds;
    return step;
  });
}

// The pile: cut parts lie flat in stacks on the floor in front of the build; reference parts (what the build holds,
// not what it is made of) keep their stance in stacks beside it. All sizes are inches.
const GAP = 3; // between the build and the pile, and between kinds of part
const SPACE = 0.5; // between parts
const MAX_LAYERS = 8;
const MAX_STACK = 70; // the tallest a stack of reference parts may stand

interface Cell {
  x: number;
  y: number;
  z: number;
}

/** The rotation that lays a part's length along X, thickness along Y and width along Z, undoing any turn it has. */
function laidFlat(part: Part): THREE.Quaternion {
  const along = (dimension: string) => AXES.find((a) => part.orientation[a] === dimension) ?? 'x';
  const rows = [UNIT[along('length')].clone(), UNIT[along('thickness')].clone(), UNIT[along('width')].clone()];
  const matrix = () =>
    new THREE.Matrix4().set(rows[0].x, rows[0].y, rows[0].z, 0, rows[1].x, rows[1].y, rows[1].z, 0, rows[2].x, rows[2].y, rows[2].z, 0, 0, 0, 0, 1);
  if (matrix().determinant() < 0) rows[1].negate(); // a board turned over is the same board; a mirror isn't a rotation
  const q = new THREE.Quaternion().setFromRotationMatrix(matrix());
  if (part.rotation) {
    // part-shapes.ts turns the drawn shape about the thickness axis (Y the other way); cancel that turn.
    const axis = along('thickness');
    const theta = Math.atan2(part.rotation.rise, part.rotation.run);
    const shape = new THREE.Quaternion().setFromAxisAngle(UNIT[axis], axis === 'y' ? -theta : theta);
    q.multiply(shape.invert());
  }
  return q;
}

/** Where every part in `movers` waits: its centre and turn. `at` is the finished build's box. */
export function pileFor(
  movers: Part[],
  at: { min: Cell; size: Cell },
): { places: Map<string, Placement>; min: Cell; max: Cell } {
  const places = new Map<string, Placement>();
  const min = { ...at.min };
  const max = { x: at.min.x + at.size.x, y: at.min.y + at.size.y, z: at.min.z + at.size.z };
  const centreX = at.min.x + at.size.x / 2;

  // Like parts (same kind, number and size) go in one group.
  const groups = new Map<string, Part[]>();
  for (const p of movers) {
    const key = [p.role, p.partNumber, p.length, p.width, p.thickness, p.size.x, p.size.y, p.size.z].join('|');
    groups.set(key, [...(groups.get(key) ?? []), p]);
  }

  let frontZ = max.z + GAP; // the next free row in front of the build
  let sideX = max.x + GAP; // the next free column beside it
  for (const group of groups.values()) {
    const first = group[0];
    const flat = first.role !== 'reference';
    const cell: Cell = flat
      ? { x: first.length, y: first.thickness, z: first.width }
      : { x: first.size.x, y: first.size.y, z: first.size.z };
    const layers = Math.max(1, Math.min(MAX_LAYERS, flat ? MAX_LAYERS : Math.floor(MAX_STACK / cell.y)));
    const perLayer = Math.ceil(group.length / layers);
    // Cut parts spread across the build's width; a reference group is two stacks wide, beside the build.
    const across = Math.max(1, Math.min(perLayer, flat ? Math.floor(at.size.x / (cell.x + SPACE)) : 2));
    const rows = Math.ceil(perLayer / across);
    const width = across * (cell.x + SPACE) - SPACE;
    const x0 = flat ? centreX - width / 2 : sideX;
    const z0 = flat ? frontZ : at.min.z;
    group.forEach((p, i) => {
      const layer = Math.floor(i / perLayer);
      const slot = i % perLayer;
      places.set(p.id, {
        position: new THREE.Vector3(
          x0 + (slot % across) * (cell.x + SPACE) + cell.x / 2,
          layer * (cell.y + 0.05) + cell.y / 2,
          z0 + Math.floor(slot / across) * (cell.z + SPACE) + cell.z / 2,
        ),
        quaternion: flat ? laidFlat(p) : new THREE.Quaternion(),
      });
    });
    const top = Math.ceil(group.length / perLayer) * (cell.y + 0.05);
    const depth = rows * (cell.z + SPACE) - SPACE;
    min.x = Math.min(min.x, x0);
    max.x = Math.max(max.x, x0 + width);
    max.z = Math.max(max.z, z0 + depth);
    max.y = Math.max(max.y, top);
    if (flat) frontZ += depth + GAP;
    else sideX += width + GAP;
  }
  return { places, min, max };
}
