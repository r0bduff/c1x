/*
 * What is on stage and how it changes (EP-Model-Viewer/ST-02 arrival, ST-07 changes, MV-D13).
 * A first build arrives part by part. A new build is matched to what is there by part id: kept parts
 * move and resize, new parts arrive with their own style, gone parts fade, and the framing (the camera
 * centre and fit, and the floor line) eases to the new extent. About 0.8 s, eased.
 * No renderer here, so unit tests can step it frame by frame. Only parts-scene.ts imports this file.
 */
import * as THREE from 'three';
import type { Extent, Part } from '../api/models';
import { Framing, blend, frameOf } from './framing';
import { Look, Motion, buildPart, motionFor } from './part-shapes';

const PART_SECONDS = 0.55; // one part's arrival
const LOAD_SECONDS = 2; // a first build: first part starting to last part landed
const CHANGE_SECONDS = 0.8; // a change: everything moving, arriving or fading, and the camera
const SLIDE_SECONDS = 0.4; // a container sliding out or back (ST-10)
const SLIDE_SHARE = 2 / 3; // how far out, as a share of its depth (MV-D15)
const HOVER_GLOW = 0xf47a3c; // --orange

const ease = (k: number) => 1 - Math.pow(1 - Math.min(Math.max(k, 0), 1), 3);

interface OnStage {
  id: string;
  holder: THREE.Group;
  /** Where the finished part's holder sits. */
  home: THREE.Vector3;
  motion: Motion;
  /** Seconds. Arrival start, or for a kept part the start of its move. */
  begin: number;
  /** How the drawn shape sits in its holder; worked out only when a part is carried over or has been. */
  rest?: Rest;
  /** Set on a kept part until its move ends: the drawn shape's centre and size it started from. */
  from?: { centre: THREE.Vector3; size: THREE.Vector3 };
  /** A container can be pulled out (ST-10): how far toward the room (+Z), else 0; and every other part can't. */
  reach: number;
  /** The pull-out so far along Z, where this slide started and where it is headed, and when it began (seconds). */
  slide: { now: number; from: number; to: number; begin: number };
}

/**
 * A part's drawn shape at rest (holder at the origin, scale 1): the middle and size of its box. This is the
 * shape, not the part's `size`: a turned part's box includes waste cut off its ends, and moving by the part's
 * box would make the drawing jump when one update follows another.
 */
interface Rest {
  offset: THREE.Vector3;
  size: THREE.Vector3;
}

function restOf(holder: THREE.Group): Rest {
  const probe = holder.clone(); // shares the geometry and has no parent, so its world is its own
  probe.position.set(0, 0, 0);
  probe.scale.set(1, 1, 1);
  probe.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(probe, true);
  // A flat shape has no size along one axis; keep it above zero because the morph divides by it.
  const size = box.getSize(new THREE.Vector3()).max(new THREE.Vector3(1e-6, 1e-6, 1e-6));
  return { offset: box.getCenter(new THREE.Vector3()), size };
}

interface Leaving {
  holder: THREE.Group;
  begin: number;
  /** This part's own copies of the materials, so fading it doesn't fade the shared ones. */
  fades: THREE.Material[];
}

/** Seconds each part waits before arriving: by build step, then as listed, so the last one lands at `total`. */
function arrivalDelays(list: Part[], total: number): number[] {
  const order = list.map((_, i) => i).sort((a, b) => list[a].step - list[b].step || a - b);
  const spread = Math.max(total - PART_SECONDS, 0) / Math.max(list.length - 1, 1);
  const delays: number[] = [];
  order.forEach((i, rank) => (delays[i] = rank * spread));
  return delays;
}

export class ModelStage {
  /** What the camera and floor line follow right now: eases to the new build's. Undefined with nothing on stage. */
  framing?: Framing;
  private parts: OnStage[] = [];
  private leaving: Leaving[] = [];
  private change?: { from: Framing; to: Framing; begin: number };
  /** The part under the pointer, with the materials to put back when it leaves. */
  private hovered?: { id: string; originals: Map<THREE.Mesh, THREE.Material> };

  /** `model` holds the parts. With `reduced` (reduced motion) every change lands in one frame. */
  constructor(
    private readonly model: THREE.Group,
    private readonly look: Look,
    private readonly reduced: boolean,
  ) {}

  /** `now` is in milliseconds, as performance.now() gives. No parts or no extent clears the stage (MV-D5). */
  setParts(list: Part[], extent: Extent | null, now: number): void {
    this.unhover(); // the highlighted holders are about to be replaced
    if (list.length === 0 || !extent) return this.clear();
    const t = now / 1000;
    const first = this.reduced || this.parts.length === 0;
    if (first) this.clear();
    const old = new Map(this.parts.map((p) => [p.id, p]));
    // A part that hasn't started arriving yet (an update came straight after the last) arrives again.
    const entering = list.filter((p) => !old.get(p.id)?.holder.visible);
    const waits = arrivalDelays(entering, first ? LOAD_SECONDS : CHANGE_SECONDS);
    const delays = new Map(entering.map((p, i) => [p.id, waits[i]]));

    const next = list.map((part): OnStage => {
      const holder = buildPart(part, this.look);
      this.model.add(holder);
      const stage: OnStage = {
        id: part.id,
        holder,
        home: holder.position.clone(),
        motion: motionFor(part),
        begin: t + (delays.get(part.id) ?? 0),
        // A pulled-out part that a change replaces starts here again, and its morph eases it back.
        reach: part.appearance === 'container' ? part.size.z * SLIDE_SHARE : 0,
        slide: { now: 0, from: 0, to: 0, begin: 0 },
      };
      const before = old.get(part.id);
      if (before?.holder.visible) {
        // Carry on from where the shape is drawn now, whatever it was doing: no jump (ST-07 requirement 3).
        // The new shape is drawn in the old shape's box and eases to its own size, so the end is exact.
        // shortcut: a turned part that changes size skews a little on the way, since scale follows
        // the world's axes; upgrade if a plan's turned parts change size a lot.
        const was = (before.rest ??= restOf(before.holder));
        const rest = (stage.rest = restOf(holder));
        stage.begin = t;
        stage.from = {
          centre: before.holder.position.clone().add(was.offset.clone().multiply(before.holder.scale)),
          size: was.size.clone().multiply(before.holder.scale),
        };
        holder.scale.copy(stage.from.size).divide(rest.size);
        holder.position.copy(stage.from.centre).sub(rest.offset.clone().multiply(holder.scale));
      } else {
        holder.visible = false; // the first tick shows it as its arrival starts
      }
      return stage;
    });

    // What was there: a kept part's old drawing is replaced; a gone part fades if it was showing.
    const kept = new Set(list.map((p) => p.id));
    for (const p of this.parts) {
      if (!kept.has(p.id) && p.holder.visible) this.leaving.push(this.fade(p.holder, t));
      else this.release(p.holder);
    }
    this.parts = next;
    this.prune();

    const target = frameOf(extent);
    if (first || !this.framing) {
      this.framing = target;
      this.change = undefined;
    } else {
      this.change = { from: this.framing, to: target, begin: t };
    }
    if (this.reduced) this.tick(now); // the end state, drawn at once
  }

  /** Call once a frame, before drawing. */
  tick(now: number): void {
    const t = now / 1000;
    for (const p of this.parts) {
      const h = p.holder;
      const s = p.slide;
      s.now = s.from + (s.to - s.from) * ease((t - s.begin) / SLIDE_SECONDS);
      if (p.from) {
        const e = this.reduced ? 1 : ease((t - p.begin) / CHANGE_SECONDS);
        if (e >= 1) {
          h.position.copy(p.home);
          h.scale.set(1, 1, 1);
          p.from = undefined;
        } else {
          const rest = p.rest!;
          h.scale.lerpVectors(p.from.size, rest.size, e).divide(rest.size);
          h.position
            .lerpVectors(p.from.centre, rest.offset.clone().add(p.home), e)
            .sub(rest.offset.clone().multiply(h.scale));
        }
        h.position.z += s.now;
        continue;
      }
      const k = this.reduced ? 1 : ease((t - p.begin) / PART_SECONDS);
      h.visible = k > 0;
      h.position.z = p.home.z + s.now;
      if (p.motion === 'grow') {
        // Scale about the floor (y = 0), so a part that starts above the floor rises with it.
        h.scale.y = Math.max(k, 0.001);
        h.position.y = p.home.y * k;
      } else if (p.motion === 'drop') {
        h.position.y = p.home.y + (1 - k) * 40;
      } else {
        h.position.z += (1 - k) * 60;
      }
    }

    const done = this.leaving.filter((l) => (t - l.begin) / CHANGE_SECONDS >= 1);
    for (const l of this.leaving) {
      const opacity = 1 - ease((t - l.begin) / CHANGE_SECONDS);
      l.fades.forEach((m) => (m.opacity = opacity));
    }
    if (done.length) {
      this.leaving = this.leaving.filter((l) => !done.includes(l));
      done.forEach((l) => this.release(l.holder, l.fades));
      this.prune();
    }

    if (this.change) {
      const e = ease((t - this.change.begin) / CHANGE_SECONDS);
      this.framing = e >= 1 ? this.change.to : blend(this.change.from, this.change.to, e);
      if (e >= 1) this.change = undefined;
    }
  }

  /**
   * Slides the container with this id out toward the room by two-thirds of its depth, and every other part back
   * (null: all back), about 0.4 s eased (ST-10). With reduced motion nothing moves.
   */
  pull(id: string | null, now: number): void {
    for (const p of this.parts) {
      const to = !this.reduced && p.id === id ? p.reach : 0;
      if (to !== p.slide.to) p.slide = { now: p.slide.now, from: p.slide.now, to, begin: now / 1000 };
    }
  }

  /** The id of the container the ray hits first, or null when it hits nothing or something that isn't one. */
  pick(ray: THREE.Raycaster): string | null {
    const owner = new Map<THREE.Object3D, OnStage>();
    for (const p of this.parts) {
      if (p.holder.visible) p.holder.traverse((o) => (o as THREE.Mesh).isMesh && owner.set(o, p));
    }
    const hit = ray.intersectObjects([...owner.keys()], false)[0];
    const part = hit && owner.get(hit.object);
    return part && part.reach > 0 ? part.id : null;
  }

  /** The holder drawn for this part id, if it is on stage. */
  holderOf(id: string): THREE.Group | undefined {
    return this.parts.find((p) => p.id === id)?.holder;
  }

  /** A faint glow on the container under the pointer (null: none), so people see it can be tapped. */
  hover(id: string | null): void {
    if (id === (this.hovered?.id ?? null)) return;
    this.unhover();
    const holder = id ? this.holderOf(id) : undefined;
    if (!id || !holder) return;
    const originals = new Map<THREE.Mesh, THREE.Material>();
    holder.traverse((o) => {
      if (!(o instanceof THREE.Mesh) || !(o.material instanceof THREE.MeshStandardMaterial)) return;
      originals.set(o, o.material);
      const glow = o.material.clone(); // its own copy: the original is shared by every part that looks alike
      glow.emissive.set(HOVER_GLOW);
      glow.emissiveIntensity = 0.25;
      o.material = glow;
    });
    this.hovered = { id, originals };
  }

  private unhover(): void {
    this.hovered?.originals.forEach((original, mesh) => {
      (mesh.material as THREE.Material).dispose();
      mesh.material = original;
    });
    this.hovered = undefined;
  }

  dispose(): void {
    this.clear();
  }

  private clear(): void {
    this.unhover();
    this.parts.forEach((p) => this.release(p.holder));
    this.leaving.forEach((l) => this.release(l.holder, l.fades));
    this.parts = [];
    this.leaving = [];
    this.framing = this.change = undefined;
    this.prune();
  }

  /** Swap a part's materials for its own transparent copies and keep it drawn while it fades. */
  private fade(holder: THREE.Group, begin: number): Leaving {
    const fades: THREE.Material[] = [];
    holder.traverse((o) => {
      if (!(o instanceof THREE.Mesh || o instanceof THREE.LineSegments)) return;
      const copy = (o.material as THREE.Material).clone();
      copy.transparent = true;
      copy.depthWrite = false;
      o.material = copy;
      fades.push(copy);
    });
    return { holder, begin, fades };
  }

  /** Take a part off the stage and free what only it used. Container pieces are shared, so `prune` frees those. */
  private release(holder: THREE.Group, fades: THREE.Material[] = []): void {
    const shared = new Set<THREE.BufferGeometry>();
    this.look.shapes.forEach((pieces) => pieces.forEach((p) => shared.add(p.geometry)));
    holder.traverse((o) => {
      if ((o instanceof THREE.Mesh || o instanceof THREE.LineSegments) && !shared.has(o.geometry)) {
        o.geometry.dispose();
      }
    });
    fades.forEach((m) => m.dispose());
    holder.removeFromParent();
  }

  /** Free container pieces that nothing on stage uses any more, so sizes no longer drawn don't pile up. */
  private prune(): void {
    const used = new Set<THREE.BufferGeometry>();
    this.model.traverse((o) => o instanceof THREE.Mesh && used.add(o.geometry));
    this.look.shapes.forEach((pieces, key) => {
      if (pieces.some((p) => used.has(p.geometry))) return;
      pieces.forEach((p) => p.geometry.dispose());
      this.look.shapes.delete(key);
    });
  }
}
