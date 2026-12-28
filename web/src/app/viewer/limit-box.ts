import * as THREE from 'three';
import type { Framing } from './framing';
import { ViewerLimit } from './viewer-types';

export type LimitAxis = 'x' | 'y';
const LIMIT_AXES: LimitAxis[] = ['x', 'y'];
const PLANE_OPACITY = 0.07; // a faint tint (ST-08)
const EASE = 0.15; // per frame, like the model's own easing

/** `tint` colours the plane while every limit fits; `fits` and `failed` colour the edges, and `failed` the plane too. */
interface LimitColors {
  tint: number;
  fits: number;
  failed: number;
}

/**
 * The limit box (ST-08): a faint plane at the back of the build with dashed edges at the width (x) and height (y) limits,
 * built the first time a limit is drawn, so a plan with none runs none of this. The scene draws the labels, at `labels`.
 */
export class LimitBox {
  private limits: (ViewerLimit & { axis: LimitAxis })[] = [];
  /** Each limit's value as drawn: it eases to the engine's value (a new one appears at once). */
  private readonly shown: Partial<Record<LimitAxis, number>> = {};
  private readonly labelAt: Record<LimitAxis, THREE.Vector3> = { x: new THREE.Vector3(), y: new THREE.Vector3() };
  private box: { group: THREE.Group; plane: THREE.Mesh; edges: Record<LimitAxis, THREE.LineSegments> } | undefined;

  constructor(
    private readonly model: THREE.Group,
    private readonly colors: LimitColors,
    private readonly reduced: boolean,
  ) {}

  set(next: ViewerLimit[]): void {
    this.limits = next.filter((l): l is ViewerLimit & { axis: LimitAxis } => l.axis !== 'z');
    for (const a of LIMIT_AXES) {
      const value = this.limits.find((l) => l.axis === a)?.value;
      if (value === undefined) delete this.shown[a];
      else if (this.reduced || this.shown[a] === undefined) this.shown[a] = value;
    }
  }

  ease(): void {
    for (const l of this.limits) {
      const now = this.shown[l.axis] ?? l.value;
      this.shown[l.axis] = Math.abs(l.value - now) < 0.01 ? l.value : now + (l.value - now) * EASE;
    }
  }

  /** Puts the box around the build's framing; none hides it. */
  place(f: Framing | null | undefined): void {
    if (!f || this.limits.length === 0) {
      if (this.box) this.box.group.visible = false; // no box is built for a plan with no limits
      return;
    }
    this.box ??= this.build();
    const { group, plane, edges } = this.box;
    const { shown } = this;
    const middle = (f.min.x + f.max.x) / 2; // the closed build's middle: moving parts can shift the camera's centre
    const left = middle - (shown.x ?? f.max.x - f.min.x) / 2;
    const right = middle + (shown.x ?? f.max.x - f.min.x) / 2;
    const bottom = f.min.y;
    const top = shown.y ?? f.max.y;
    const z = f.min.z;
    const failed = (a: LimitAxis) => this.limits.some((l) => l.axis === a && l.failed);

    group.visible = true;
    plane.position.set((left + right) / 2, (bottom + top) / 2, z);
    plane.scale.set(right - left, top - bottom, 1);
    (plane.material as THREE.MeshBasicMaterial).color.set(failed('x') || failed('y') ? this.colors.failed : this.colors.tint);
    const set = (line: THREE.LineSegments, points: number[][]) => {
      const position = line.geometry.getAttribute('position') as THREE.BufferAttribute;
      points.forEach((p, i) => position.setXYZ(i, p[0], p[1], z));
      position.needsUpdate = true;
      line.computeLineDistances(); // a dashed line needs its lengths to know where the gaps go
    };
    set(edges.x, [[left, bottom], [left, top], [right, bottom], [right, top]]);
    set(edges.y, [[left, top], [right, top]]);
    for (const a of LIMIT_AXES) {
      edges[a].visible = shown[a] !== undefined;
      (edges[a].material as THREE.LineDashedMaterial).color.set(failed(a) ? this.colors.failed : this.colors.fits);
    }
    // Where each label sits: the height's at the middle of its top edge, the width's halfway up its right edge.
    this.labelAt.x.set(right, (bottom + top) / 2, z);
    this.labelAt.y.set((left + right) / 2, top, z);
  }

  /** The limits drawn now, each with where its label sits in the model's own space. */
  labels(): { axis: LimitAxis; at: THREE.Vector3 }[] {
    if (!this.box?.group.visible) return [];
    return LIMIT_AXES.filter((a) => this.shown[a] !== undefined).map((axis) => ({ axis, at: this.labelAt[axis] }));
  }

  dispose(): void {
    this.box?.group.traverse((o) => {
      if (o instanceof THREE.Mesh || o instanceof THREE.LineSegments) {
        o.geometry.dispose();
        (o.material as THREE.Material).dispose();
      }
    });
  }

  private build() {
    const group = new THREE.Group();
    const plane = new THREE.Mesh(
      new THREE.PlaneGeometry(1, 1),
      new THREE.MeshBasicMaterial({ transparent: true, opacity: PLANE_OPACITY, depthWrite: false, side: THREE.DoubleSide }),
    );
    group.add(plane);
    const edge = (count: number) => {
      const geometry = new THREE.BufferGeometry().setAttribute('position', new THREE.BufferAttribute(new Float32Array(count * 3), 3));
      // Drawn over the build, not hidden by it: an edge crossing the model is the point (ST-08).
      const line = new THREE.LineSegments(geometry, new THREE.LineDashedMaterial({ dashSize: 3, gapSize: 2, depthTest: false }));
      line.renderOrder = 1;
      line.frustumCulled = false; // its bounds are never recomputed as it moves
      group.add(line);
      return line;
    };
    this.model.add(group);
    return { group, plane, edges: { x: edge(4), y: edge(2) } };
  }
}
