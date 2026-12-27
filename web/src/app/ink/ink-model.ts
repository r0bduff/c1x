/* A plan's build on the drafting paper, part by part: what the plan page and the build steps both draw. Knows no plan. */
import * as THREE from 'three';
import type { Extent, Part, ToolFile } from '../api/models';
import { createPieces } from './ink-plan';
import { BACK, HUNG, type InkStage, type Room } from './ink-stage';
import { type Ground, type Placed, type Pose, placed } from './step-poses';

export interface Piece extends Placed { obj: THREE.Group; paint: (hot: boolean) => void }

export type InkModel = ReturnType<typeof createModel>;

export function createModel(stage: InkStage, tool: (id: string) => ToolFile | undefined) {
  const rack = new THREE.Group();
  const shade = stage.shadow(rack);
  const shapes = createPieces(stage.ink, tool);
  stage.scene.add(rack);
  let pieces: Piece[] = [];
  let box: Extent = { min: { x: 0, y: 0, z: 0 }, size: { x: 1, y: 1, z: 1 }, widthText: '', heightText: '', depthText: '' };
  let kept = new Map<string, Piece>();

  const place = (p: Piece, pose: Pose | null) => {
    p.obj.visible = !!pose && pose.scale > 0.02 && pose.long > 0.02;
    if (!p.obj.visible) return;
    p.obj.position.copy(pose!.pos);
    p.obj.quaternion.copy(pose!.turn);
    p.obj.scale.setScalar(pose!.scale);
    p.obj.scale[p.along] = pose!.scale * pose!.long;
  };
  return {
    rack,
    get pieces() { return pieces; },
    get box() { return box; },
    place,
    /** The build to draw. A part drawn before at the same size keeps its drawing. */
    set(parts: Part[], extent: Extent): void {
      box = extent;
      const old = kept;
      kept = new Map();
      pieces = parts.map((part, n) => {
        const key = `${part.id} ${shapes.keyOf(part, n % 7)}`;
        const was = old.get(key);
        old.delete(key);
        const { obj, paint } = was ?? shapes.draw(part, n % 7);
        if (!was) rack.add(obj);
        const piece = { ...placed(part), obj, paint };
        kept.set(key, piece);
        return piece;
      });
      for (const { obj } of old.values()) {
        rack.remove(obj);
        obj.traverse((o) => (o as THREE.Mesh).geometry?.dispose()); // a changed size would otherwise pile up on the graphics card
      }
      // The build stands in the middle of the page with its back on the wall.
      rack.position.set(-(extent.min.x + extent.size.x / 2), 0, BACK - extent.min.z);
      for (const p of pieces) place(p, { pos: p.home, turn: p.turn, scale: 1, long: 1 });
    },
    /** A box of the plan's own coordinates as a room on the page. */
    room({ min, size }: Pick<Extent, 'min' | 'size'>): Room {
      const o = rack.position;
      return { l: min.x + o.x, r: min.x + size.x + o.x, b: min.y, t: min.y + size.y, k: min.z + o.z, f: min.z + size.z + o.z };
    },
    /** Where a point of the plan lands on the page, and how near it is (smaller is nearer). */
    screen(at: THREE.Vector3): [number, number, number] {
      const world = at.clone().add(rack.position);
      const [x, y] = stage.screen(world.x, world.y, world.z);
      return [x, y, world.distanceTo(stage.camera.position)];
    },
    shadow(strength: number, { left, right, height, foot }: Ground = { left: box.min.x, right: box.min.x + box.size.x, height: box.top?.y ?? box.min.y + box.size.y, foot: box.top?.foot ?? 0 }): void {
      shade.mesh.position.x = (left + right) / 2;
      if (foot > HUNG) shade.wall(right - left, foot, height, box.size.z, box.min.z, strength);
      else shade.floor(right - left, height, box.min.z, box.min.z + box.size.z, strength);
    },
  };
}
