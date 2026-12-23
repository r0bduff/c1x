/*
 * What is on stage and how it changes (EP-Model-Viewer/ST-02 arrival, ST-07 changes, MV-D13).
 * A first build arrives part by part. A new build is matched to what is there by part id: kept parts
 * move and resize, new parts arrive with their own style, gone parts fade, and the framing (the camera
 * centre and fit, and the floor line) eases to the new extent. About 0.8 s, eased.
 * No renderer here, so unit tests can step it frame by frame. Only parts-scene.ts imports this file.
 */
import * as THREE from 'three';
import type { AssemblyStep, Extent, Part } from '../api/models';
import { FLIGHT_SECONDS, LEAD_SECONDS, Placement, TAIL_SECONDS, WatchStep, pileFor, watchSteps } from './build-watch';
import { Framing, VIEW_SECONDS, blend, ease, frameOf } from './framing';
import { MOVE_SECONDS, easeInOut, poseMover, sweptExtent } from './moving-parts';
import type { Move, ViewerPose } from './viewer-types';
import { Look, Motion, buildPart, motionFor } from './part-shapes';
import { arrived } from './tool-shapes';

const PART_SECONDS = 0.55; // one part's arrival
const LOAD_SECONDS = 2; // a first build: first part starting to last part landed
const CHANGE_SECONDS = 0.8; // a change: everything moving, arriving or fading, and the camera
const SLIDE_SECONDS = 0.4; // a container sliding out or back (ST-10)
const SLIDE_SHARE = 2 / 3; // how far out, as a share of its depth (MV-D15)
const HOVER_GLOW = 0xf47a3c; // --orange
const STEP_GLOW = 0.4; // how strongly the parts of the current step glow while a build plays (CR-16)
const LIFT: Record<Motion, number> = { grow: 4, drop: 14, 'slide-in': 3 }; // inches a part rises on its way into place
const APPROACH = 20; // inches a sliding part comes in from the front

interface OnStage {
  id: string;
  part: Part;
  /** While a build plays: where this part waits until its step. */
  pile?: Placement;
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
  fades: { material: THREE.Material; opacity: number }[];
}

/** Seconds each part waits before arriving: by build step, then as listed, so the last one lands at `total`. */
function arrivalDelays(list: Part[], total: number): number[] {
  const order = list.map((_, i) => i).sort((a, b) => list[a].step! - list[b].step! || a - b);
  const spread = Math.max(total - PART_SECONDS, 0) / Math.max(list.length - 1, 1);
  const delays: number[] = [];
  order.forEach((i, rank) => (delays[i] = rank * spread));
  return delays;
}

function buildsInStep(part: Part): boolean {
  return part.role !== 'context' && part.step != null;
}

export class ModelStage {
  /** What the camera and floor line follow right now: eases to the new build's. Undefined with nothing on stage. */
  framing?: Framing;
  private parts: OnStage[] = [];
  private leaving: Leaving[] = [];
  private change?: { from: Framing; to: Framing; begin: number };
  /** The part under the pointer, with the materials to put back when it leaves. */
  private hovered?: { id: string; originals: Map<THREE.Mesh, THREE.Material> };
  /** Watch it build (CR-16): the build is playing by its steps. */
  private show?: {
    steps: WatchStep[];
    begin: number;
    /** Seconds into play that each moving part leaves the pile. */
    leaves: Map<string, number>;
    /** The parts glowing now, with the materials to put back. */
    lit: Map<string, Map<THREE.Mesh, THREE.Material>>;
    glows: Map<THREE.Material, THREE.MeshStandardMaterial>;
  };
  private extent: Extent | null = null;
  private explodedFrame?: Framing;
  /** What the camera holds with the moving parts open: every pose from closed to open (CR-17, CR-20). */
  private openFrame?: Framing;
  private pose: ViewerPose = 'assembled';
  private poseMove?: { from: number; begin: number };
  explosion = 0;
  /** The pivots' and slides' nodes (CR-17), by id; the parts that ride on one hang under it. */
  private nodes = new Map<string, { node: THREE.Group; move: Move }>();
  /** How far open the moving parts are drawn (0 closed, 1 open), where they are headed, and the move under way. */
  private openness = 0;
  private openTo = 0;
  private swing?: { from: number; begin: number };
  /** Where the camera and lines belong for this build, once any easing is done. */
  private target?: Framing;

  get cameraFraming(): Framing | undefined {
    if (!this.framing) return undefined;
    if (this.explodedFrame && this.explosion > 0) return blend(this.framing, this.explodedFrame, this.explosion);
    // A lid can reach furthest part of the way, so the frame has opened fully by a quarter of the move.
    if (this.openFrame && this.openness > 0) return blend(this.framing, this.openFrame, Math.min(this.openness * 4, 1));
    return this.framing;
  }

  setPose(pose: ViewerPose, now: number, animate = true): void {
    if (pose === this.pose && animate) return;
    this.pose = pose;
    if (pose === 'exploded') this.setOpen(false, now); // the exploded view starts from closed (CR-17)
    if (!animate || this.reduced || this.parts.length === 0) {
      this.poseMove = undefined;
      this.explosion = pose === 'exploded' ? 1 : 0;
    } else {
      this.poseMove = { from: this.explosion, begin: now / 1000 + this.swingLeft(now / 1000) };
    }
  }

  /** True while the moving parts are on their way (or waiting to set off). */
  get moving(): boolean {
    return !!this.swing;
  }

  /** Opens or closes every pivot and slide together, about 0.9 s eased; with reduced motion it jumps (CR-17). */
  setOpen(open: boolean, now: number): void {
    if (open) this.setPose('assembled', now);
    const to = open ? 1 : 0;
    if (to === this.openTo) return;
    this.openTo = to;
    // Already there: Open was taken back while it still waited for the exploded parts, so there is nothing to wait for.
    if (this.reduced || this.nodes.size === 0 || this.openness === to) {
      this.openness = to;
      this.swing = undefined;
      this.poseNodes();
      return;
    }
    // Opening out of the exploded view waits for the parts to come back together first.
    const wait = open && this.poseMove ? Math.max(this.poseMove.begin + VIEW_SECONDS - now / 1000, 0) : 0;
    this.swing = { from: this.openness, begin: now / 1000 + wait };
  }

  /** Seconds until the moving parts get where they are headed. */
  private swingLeft(t: number): number {
    return this.swing ? Math.max(this.swing.begin + MOVE_SECONDS - t, 0) : 0;
  }

  private poseNodes(): void {
    this.nodes.forEach(({ node, move }) => poseMover(node, move, this.openness));
  }
  /** The caption for the step playing: empty before the first step and after play. */
  caption = '';

  /** True while a build plays. */
  get watching(): boolean {
    return !!this.show;
  }

  /** `model` holds the parts. With `reduced` (reduced motion) every change lands in one frame. */
  constructor(
    private readonly model: THREE.Group,
    private readonly look: Look,
    private readonly reduced: boolean,
  ) {}

  /** `now` is in milliseconds, as performance.now() gives. No parts or no extent clears the stage (MV-D5). */
  setParts(list: Part[], extent: Extent | null, now: number, moves: Move[] = []): void {
    this.unhover(); // the highlighted holders are about to be replaced
    this.finish(now); // a new build ends play, with every part back in place to morph from
    this.extent = extent;
    if (list.length === 0 || !extent) return this.clear();
    const t = now / 1000;
    const first = this.reduced || this.parts.length === 0;
    if (first) this.clear();
    const old = new Map(this.parts.map((p) => [p.id, p]));
    // A part that hasn't started arriving yet (an update came straight after the last) arrives again.
    const entering = list.filter((p) => buildsInStep(p) && !old.get(p.id)?.holder.visible);
    const waits = arrivalDelays(entering, first ? LOAD_SECONDS : CHANGE_SECONDS);
    const delays = new Map(entering.map((p, i) => [p.id, waits[i]]));
    const oldNodes = this.nodes;
    this.nodes = new Map(moves.map((move) => [move.id, { node: new THREE.Group(), move }]));
    this.nodes.forEach(({ node }) => this.model.add(node));
    this.poseNodes();

    const next = list.map((part): OnStage => {
      const holder = buildPart(part, this.look);
      const node = part.role === 'context' ? undefined : this.nodes.get(part.movesWith ?? '')?.node;
      (node ?? this.model).add(holder);
      const stage: OnStage = {
        id: part.id,
        part,
        holder,
        home: holder.position.clone(),
        motion: motionFor(part),
        begin: t + (delays.get(part.id) ?? 0),
        // A pulled-out part that a change replaces starts here again, and its morph eases it back.
        reach: part.appearance === 'container' && part.role !== 'hardware' && part.role !== 'context' ? part.size.z * SLIDE_SHARE : 0,
        slide: { now: 0, from: 0, to: 0, begin: 0 },
      };
      const before = old.get(part.id);
      if (!buildsInStep(part)) return stage;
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
        const offset = before.part.explode;
        if (offset) stage.from.centre.addScaledVector(new THREE.Vector3(offset.x, offset.y, offset.z), -this.explosion);
        // A part on an open pivot or slide is drawn through its node: carry its place from the old node to the new one.
        const oldNode = oldNodes.get(before.part.movesWith ?? '')?.node;
        if (oldNode) stage.from.centre.applyMatrix4(oldNode.matrix);
        if (node) stage.from.centre.applyMatrix4(node.matrix.clone().invert());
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
      if (!kept.has(p.id) && p.holder.visible && buildsInStep(p.part)) {
        if (p.holder.parent !== this.model) this.model.attach(p.holder); // fades where it is, open or not
        this.leaving.push(this.fade(p.holder, t));
      } else this.release(p.holder);
    }
    oldNodes.forEach(({ node }) => node.removeFromParent());
    this.parts = next;
    this.setOpen(false, now); // a new build closes what was open, as it morphs (CR-17)
    this.prune();

    this.explodedFrame = undefined;
    if (list.some((p) => p.role !== 'context' && p.explode != null)) {
      const boxes = new THREE.Box3();
      // Context parts (a wall, studs) never widen the frame (CR-30), the same as the server's extent.
      for (const { min, size, explode } of list.filter((p) => p.role !== 'context')) {
        const corner = new THREE.Vector3(min.x, min.y, min.z);
        if (explode) corner.add(new THREE.Vector3(explode.x, explode.y, explode.z));
        boxes.expandByPoint(corner);
        boxes.expandByPoint(corner.add(new THREE.Vector3(size.x, size.y, size.z)));
      }
      this.explodedFrame = frameOf({ ...extent, min: boxes.min, size: boxes.getSize(new THREE.Vector3()) });
    }
    const target = frameOf(extent);
    this.openFrame = undefined;
    if (moves.length) {
      // Open, the camera holds every pose (CR-17); the dimension lines stay on the closed build's extent, as the engine says it.
      const { centre, hold } = frameOf(sweptExtent(extent, list, moves));
      this.openFrame = { ...target, centre, hold };
    }
    this.target = target;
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
    const target = this.pose === 'exploded' ? 1 : 0;
    if (this.poseMove) {
      const k = ease((now / 1000 - this.poseMove.begin) / VIEW_SECONDS);
      this.explosion = THREE.MathUtils.lerp(this.poseMove.from, target, k);
      if (k === 1) this.poseMove = undefined;
    }
    if (this.swing) {
      const k = (now / 1000 - this.swing.begin) / MOVE_SECONDS;
      this.openness = THREE.MathUtils.lerp(this.swing.from, this.openTo, easeInOut(k));
      this.poseNodes();
      if (k >= 1) this.swing = undefined;
    }
    this.fillTools();
    this.placeParts(now);
    for (const { part, holder } of this.parts) {
      if (part.role === 'context' || !part.explode || this.explosion === 0) continue;
      holder.position.x += part.explode.x * this.explosion;
      holder.position.y += part.explode.y * this.explosion;
      holder.position.z += part.explode.z * this.explosion;
    }
  }

  /** A tool whose file has arrived takes its box's place (CR-19 requirement 2), highlighted as the box was. */
  private fillTools(): void {
    for (const p of this.parts) {
      if (!arrived(p.holder, p.part, this.look)) continue;
      this.show?.lit.delete(p.id); // `advance` lights the new meshes this same frame
      if (this.hovered?.id !== p.id) continue;
      this.unhover();
      this.hover(p.id);
    }
  }

  private placeParts(now: number): void {
    const t = now / 1000;
    for (const p of this.parts) {
      const h = p.holder;
      const s = p.slide;
      s.now = s.from + (s.to - s.from) * ease((t - s.begin) / SLIDE_SECONDS);
      if (this.show && p.pile) {
        this.place(p, t - this.show.begin);
        continue;
      }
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
      const k = this.reduced || !buildsInStep(p.part) ? 1 : ease((t - p.begin) / PART_SECONDS);
      h.visible = k > 0;
      h.position.copy(p.home);
      h.position.z += s.now;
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

    if (this.show) this.advance(t);

    const done = this.leaving.filter((l) => (t - l.begin) / CHANGE_SECONDS >= 1);
    for (const l of this.leaving) {
      const opacity = 1 - ease((t - l.begin) / CHANGE_SECONDS);
      l.fades.forEach((fade) => (fade.material.opacity = fade.opacity * opacity));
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
   * Plays the build by its steps (CR-16): the parts a step adds wait in a pile on the floor, then each step lifts its
   * parts into place with its caption, the parts it adds or works on glowing. False (nothing started) when no step adds
   * or works on a part, or with reduced motion. `now` is in milliseconds.
   */
  watch(steps: AssemblyStep[], now: number, total = steps.length): boolean {
    const extent = this.extent;
    const staged = this.parts.filter((p) => buildsInStep(p.part));
    const movers = staged.filter((p) => steps.some((s) => s.number === p.part.step));
    const plan = watchSteps(steps, staged.map((p) => p.part), total);
    // Work-only steps still play, including the cutting steps at the start of a build (CR-14).
    const nothing = !plan.some((s) => s.added.length || s.works.length);
    if (this.reduced || this.show || !extent || !this.framing || nothing) return false;
    const t = now / 1000;
    this.unhover();
    this.pull(null, now); // a pulled-out container slides back while the pile forms
    this.setOpen(false, now); // moving parts close before step 1 shows (CR-17)
    const start = t + this.swingLeft(t);
    const moving = movers.map((p) => p.part);
    const pile = pileFor(moving, extent);
    const leaves = new Map<string, number>();
    plan.forEach((s) => s.added.forEach((a) => leaves.set(a.id, s.start + a.delay)));
    movers.forEach((p) => (p.pile = pile.places.get(p.id)));
    this.show = { steps: plan, begin: start, leaves, lit: new Map(), glows: new Map() };
    this.caption = '';
    // The camera takes in the pile as well as the build.
    const size = { x: pile.max.x - pile.min.x, y: pile.max.y - pile.min.y, z: pile.max.z - pile.min.z };
    this.change = { from: this.framing, to: frameOf({ ...extent, min: pile.min, size }), begin: start };
    return true;
  }

  /** Ends play at once: every part in place, the glow off, the camera back on the build (eased when `now` is given). */
  finish(now?: number): void {
    const show = this.show;
    if (!show) return;
    this.unlight(new Set());
    this.show = undefined;
    this.caption = '';
    show.glows.forEach((glow) => glow.dispose());
    for (const p of this.parts) {
      if (!p.pile) continue;
      p.pile = undefined;
      p.begin = -Infinity; // landed: an arrival that play cut short must not start again
      p.holder.visible = true;
      p.holder.quaternion.identity();
      p.holder.scale.set(1, 1, 1);
      p.holder.position.copy(p.home);
      p.holder.position.z += p.slide.now;
    }
    if (!this.target) return;
    if (this.framing && now !== undefined) this.change = { from: this.framing, to: this.target, begin: now / 1000 };
    else {
      this.framing = this.target;
      this.change = undefined;
    }
  }

  /** One part's place `seconds` into play: leaving its place for the pile, waiting there, then flying into place. */
  private place(p: OnStage, seconds: number): void {
    const h = p.holder;
    const pile = p.pile!;
    h.visible = true; // a part still arriving when play began shows too
    h.scale.set(1, 1, 1);
    const k = ease((seconds - this.show!.leaves.get(p.id)!) / FLIGHT_SECONDS);
    const to = p.home.clone();
    to.z += p.slide.now;
    if (k <= 0) {
      const e = ease(seconds / LEAD_SECONDS);
      h.position.lerpVectors(to, pile.position, e);
      h.quaternion.identity().slerp(pile.quaternion, e);
      return;
    }
    h.position.lerpVectors(pile.position, to, k);
    h.quaternion.slerpQuaternions(pile.quaternion, new THREE.Quaternion(), k);
    h.position.y += Math.sin(Math.PI * k) * LIFT[p.motion];
    if (p.motion === 'slide-in') h.position.z += (1 - k) * APPROACH;
  }

  /** The caption and glow for the step playing, and the end of play. */
  private advance(t: number): void {
    const show = this.show!;
    const clock = t - show.begin;
    const last = show.steps[show.steps.length - 1];
    if (!last || clock >= last.end + TAIL_SECONDS) return this.finish(t * 1000);
    const current = show.steps.filter((s) => clock >= s.start).pop();
    this.caption = current?.caption ?? '';
    const glowing = new Set(current && clock < current.end ? [...current.added.map((a) => a.id), ...current.works] : []);
    this.unlight(glowing);
    for (const id of glowing) if (!show.lit.has(id)) this.light(id);
  }

  /** Puts the highlight on one part, keeping the materials to put back. */
  private light(id: string): void {
    const show = this.show!;
    const holder = this.holderOf(id);
    if (!holder) return;
    const originals = new Map<THREE.Mesh, THREE.Material>();
    holder.traverse((o) => {
      if (!(o instanceof THREE.Mesh) || !(o.material instanceof THREE.MeshStandardMaterial)) return;
      originals.set(o, o.material);
      let glow = show.glows.get(o.material);
      if (!glow) {
        glow = o.material.clone(); // its own copy: the original is shared by every part that looks alike
        glow.emissive.set(HOVER_GLOW);
        glow.emissiveIntensity = STEP_GLOW;
        show.glows.set(o.material, glow);
      }
      o.material = glow;
    });
    show.lit.set(id, originals);
  }

  /** Takes the highlight off every part that isn't in `keep`. */
  private unlight(keep: Set<string>): void {
    for (const [id, originals] of this.show?.lit ?? []) {
      if (keep.has(id)) continue;
      originals.forEach((original, mesh) => (mesh.material = original));
      this.show!.lit.delete(id);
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

  /** A tool highlights when tapped or pointed at, but doesn't slide out (CR-19 requirement 4). */
  isTool(id: string): boolean {
    return this.parts.some((p) => p.id === id && p.part.shape === 'tool');
  }

  /** The id of the container or tool the ray hits first, or null when it hits nothing or something that is neither. */
  pick(ray: THREE.Raycaster): string | null {
    const owner = new Map<THREE.Object3D, OnStage>();
    for (const p of this.parts) {
      if (p.part.role !== 'context' && p.holder.visible) p.holder.traverse((o) => (o as THREE.Mesh).isMesh && owner.set(o, p));
    }
    const hit = ray.intersectObjects([...owner.keys()], false)[0];
    const part = hit && owner.get(hit.object);
    return part && (part.reach > 0 || part.part.shape === 'tool') ? part.id : null;
  }

  /** The holder drawn for this part id, if it is on stage. */
  holderOf(id: string): THREE.Group | undefined {
    return this.parts.find((p) => p.id === id)?.holder;
  }

  /** A faint glow on the container or tool under the pointer (null: none), so people see it can be tapped. */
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
    this.finish();
    this.clear();
  }

  private clear(): void {
    this.unhover();
    this.parts.forEach((p) => this.release(p.holder));
    this.leaving.forEach((l) => this.release(l.holder, l.fades));
    this.parts = [];
    this.leaving = [];
    this.nodes.forEach(({ node }) => node.removeFromParent());
    this.nodes = new Map();
    this.openness = this.openTo = 0;
    this.swing = undefined;
    this.framing = this.change = this.explodedFrame = this.openFrame = this.target = undefined;
    this.prune();
  }

  /** Swap a part's materials for its own transparent copies and keep it drawn while it fades. */
  private fade(holder: THREE.Group, begin: number): Leaving {
    const fades: Leaving['fades'] = [];
    holder.traverse((o) => {
      if (!(o instanceof THREE.Mesh || o instanceof THREE.LineSegments)) return;
      const copy = (o.material as THREE.Material).clone();
      copy.transparent = true;
      copy.depthWrite = false;
      o.material = copy;
      fades.push({ material: copy, opacity: copy.opacity });
    });
    return { holder, begin, fades };
  }

  /** Take a part off the stage and free what only it used. Container pieces are shared, so `prune` frees those. */
  private release(holder: THREE.Group, fades: Leaving['fades'] = []): void {
    const shared = new Set<THREE.BufferGeometry>();
    this.look.shapes.forEach((pieces) => pieces.forEach((p) => shared.add(p.geometry)));
    holder.traverse((o) => {
      if ((o instanceof THREE.Mesh || o instanceof THREE.LineSegments) && !shared.has(o.geometry)) {
        o.geometry.dispose();
      }
    });
    fades.forEach(({ material }) => material.dispose());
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
