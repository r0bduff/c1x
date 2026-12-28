/*
 * Where every part is at each build step, read from the steps' own pictures (EP-Plan-Engine PE-D40). It knows no plan:
 * a step names the parts it moves, and everything else installed so far is where it ends up.
 */
import * as THREE from 'three';
import type { ConfigureResponse, Part, PictureMove, StepPicture, Vec3 } from '../api/models';
import { turnQuaternion } from '../viewer/part-shapes';
import { clamp, ease, lerp } from './ink-style';

const UNIT = { x: new THREE.Vector3(1, 0, 0), y: new THREE.Vector3(0, 1, 0), z: new THREE.Vector3(0, 0, 1) };
export const vec = ({ x, y, z }: Vec3): THREE.Vector3 => new THREE.Vector3(x, y, z);

export interface Placed {
  part: Part;
  /** Its middle and its own turn in the finished build. */
  home: THREE.Vector3;
  turn: THREE.Quaternion;
  /** The way its length runs before that turn: a board is drawn along it. */
  along: 'x' | 'y' | 'z';
}

export function placed(part: Part): Placed {
  const { min, size, orientation } = part;
  return {
    part,
    home: new THREE.Vector3(min.x + size.x / 2, min.y + size.y / 2, min.z + size.z / 2),
    turn: turnQuaternion(part),
    along: (['x', 'y', 'z'] as const).find((a) => orientation[a] === 'length') ?? 'x',
  };
}

/** Where a part is drawn: middle, turn, its size (0 to 1) and how much of its length is there. */
export interface Pose { pos: THREE.Vector3; turn: THREE.Quaternion; scale: number; long: number }

/** Moves a part's finished place part of the way (`e`) from one picture's move to another's; none is the finished place. */
function moved(p: Placed, a: PictureMove | undefined, b: PictureMove | undefined, e: number): Pick<Pose, 'pos' | 'turn'> {
  const at = (move: PictureMove | undefined, share: number, shift: THREE.Vector3) => {
    const pos = p.home.clone();
    const turn = p.turn.clone();
    if (move?.turn) {
      const { about, origin, degrees } = move.turn;
      const spin = new THREE.Quaternion().setFromAxisAngle(UNIT[about], THREE.MathUtils.degToRad(degrees * share));
      pos.sub(vec(origin)).applyQuaternion(spin).add(vec(origin));
      turn.premultiply(spin);
    }
    return { pos: pos.add(shift), turn };
  };
  const [from, to] = [a ? vec(a.shift) : new THREE.Vector3(), b ? vec(b.shift) : new THREE.Vector3()];
  // One of the two turns: the part swings round that line, so a frame is raised as one stiff piece.
  if (!a?.turn || !b?.turn) return at(a?.turn ? a : b, a?.turn ? 1 - e : b?.turn ? e : 0, from.lerp(to, e));
  const [start, end] = [at(a, 1, from), at(b, 1, to)];
  return { pos: start.pos.lerp(end.pos, e), turn: start.turn.slerp(end.turn, e) };
}

/** What a shadow falls from: how far it reaches along the wall, its height, and where it starts. */
export interface Ground { left: number; right: number; height: number; foot: number }

interface Scene { picture: StepPicture; moves: Map<string, PictureMove>; props: Set<string>; hides: Set<string> }

/** How far to the side a part slides when a step leaves it out of the picture, in inches. */
const ASIDE = 130;
/** How far above its place a part waits while what goes under it slides in. */
const CLEAR = 5;
const HERE: Vec3 = { x: 0, y: 0, z: 0 };

export type StepPoses = ReturnType<typeof stepPoses>;

/** The steps that have a picture: all of them, or the first few of a paid plan's preview. */
export function stepPoses({ parts, steps: all }: Pick<ConfigureResponse, 'parts' | 'steps'>) {
  const steps = all.filter((s) => s.picture);
  const scenes: Scene[] = steps.map((s) => {
    const picture = s.picture!;
    return {
      picture,
      moves: new Map(picture.moves.flatMap((m) => m.partIds.map((id) => [id, m] as const))),
      props: new Set(picture.props.map((p) => p.id)),
      hides: new Set(picture.hides),
    };
  });
  // The drawing has its own wall and floor, so a plan's are left out.
  const pieces = [...parts.filter((p) => p.role !== 'context'), ...new Map(scenes.flatMap((s) => s.picture.props.map((p) => [p.id, p] as const))).values()].map(placed);
  const fixed = new Set(parts.map((p) => p.id));
  const installed = (p: Placed, i: number) => fixed.has(p.part.id) && (p.part.step == null || p.part.step <= steps[i].number);
  const drawn = (p: Placed, i: number) =>
    scenes[i].props.has(p.part.id) || scenes[i].moves.has(p.part.id) || (installed(p, i) && !scenes[i].hides.has(p.part.id));

  const middle = (list: Part[]) => (Math.min(...list.map((p) => p.min.x)) + Math.max(...list.map((p) => p.min.x + p.size.x))) / 2;
  const centre = parts.length ? middle(parts) : 0;
  /** Which way each part left out of a step's picture slides: what stands together goes together, to its own side. */
  const aside = scenes.map(({ hides }) => {
    const groups: Part[][] = [];
    let end = -Infinity;
    for (const part of parts.filter((p) => hides.has(p.id)).sort((a, b) => a.min.x - b.min.x)) {
      if (part.min.x > end + 1) groups.push([]);
      groups.at(-1)!.push(part);
      end = Math.max(end, part.min.x + part.size.x);
    }
    return new Map(groups.flatMap((g) => g.map((p) => [p.id, middle(g) > centre + 1 ? ASIDE : -ASIDE] as const)));
  });

  /** What a step is about: the parts it adds, works on or holds up. */
  const fresh = steps.map((s, i) => new Set(
    pieces.filter((p) => drawn(p, i) && (p.part.step === s.number || s.worksOn?.includes(p.part.id) || scenes[i].props.has(p.part.id))).map((p) => p.part.id)));
  /** Nothing built is on the page at these steps: cuts, marks and parts still loose. */
  const loose = steps.map((_, i) => !pieces.some((p) => installed(p, i) && drawn(p, i)));

  /** Those parts turn orange only when one kind of lettered part joins a build that is already there (Robert, 2026-12-26). */
  const glows = steps.map((_, i) => {
    const mine = pieces.filter((p) => fresh[i].has(p.part.id));
    // The set a cutting step made counts by its letters, so the second box's trim glows like the first's.
    const letters = (f: Set<string>) => pieces.filter((p) => f.has(p.part.id)).map((p) => p.part.letter).sort().join();
    const together = fresh.slice(0, i).some((f, k) => (f.size === mine.length && mine.every((p) => f.has(p.part.id))) || (loose[k] && letters(f) === letters(fresh[i])));
    // One kind, or a few that an earlier step put together: one letter, or one name with its number off (braces of two lengths have a letter each).
    const one = (word: (p: Placed) => string) => new Set(mine.map(word)).size === 1;
    return (one((p) => p.part.letter ?? '') || one((p) => p.part.name.split(',')[0].replace(/ \d+$/, '')) || together) && mine.every((p) => p.part.letter)
      && scenes[i].picture.marks.every((m) => m.measure) && pieces.filter((p) => installed(p, i) && drawn(p, i) && !fresh[i].has(p.part.id)).length >= 3;
  });
  /** The pieces of one thing come and go as that one thing: a file cabinet and its drawers, or what a step brings in together. */
  const thing = (p: Placed, i: number) => {
    const move = scenes[i].moves.get(p.part.id);
    return move?.from ? move.partIds[0] : p.part.group ?? p.part.id;
  };
  /** The middle of each thing where it ends up. */
  const middles = steps.map((_, i) => {
    const boxes = new Map<string, THREE.Box3>();
    for (const p of pieces) boxes.set(thing(p, i), (boxes.get(thing(p, i)) ?? new THREE.Box3()).union(new THREE.Box3(vec(p.part.min), vec(p.part.min).add(vec(p.part.size)))));
    return new Map([...boxes].map(([id, box]) => [id, box.getCenter(new THREE.Vector3())]));
  });

  /** What shows up at a step goes in one after another: what is only there to help, the picture's moves in order, then from the floor up and left to right. */
  const order = steps.map((_, i) => {
    const mine = pieces.filter((p) => drawn(p, i) && !(i && (drawn(p, i - 1) || aside[i - 1].has(p.part.id))));
    const move = new Map(scenes[i].picture.moves.flatMap((m, k) => m.partIds.map((id) => [id, k] as const)));
    const place = (p: Placed) => (scenes[i].props.has(p.part.id) ? -1 : move.get(p.part.id) ?? move.size);
    const queue = [...new Set(mine.sort((a, b) => place(a) - place(b) || a.home.y - b.home.y || a.home.x - b.home.x).map((p) => thing(p, i)))];
    const share = new Map(mine.map((p) => [p.part.id, queue.indexOf(thing(p, i)) / Math.max(queue.length - 1, 1)]));
    // Two an earlier step put together (it worked on just them) go in as one (Robert, 2026-12-27).
    for (const { worksOn } of steps.slice(0, i)) {
      if (worksOn?.length === 2 && worksOn.every((id) => share.has(id))) share.set(worksOn[1], share.get(worksOn[0])!);
    }
    return share;
  });
  const same = (a?: PictureMove, b?: PictureMove) => JSON.stringify([a?.shift ?? HERE, a?.turn ?? null]) === JSON.stringify([b?.shift ?? HERE, b?.turn ?? null]);
  const stays = (p: Placed, j: number) => drawn(p, j - 1) && drawn(p, j);
  const shifts = steps.map((_, j) => (j ? pieces.filter((p) => stays(p, j) && !same(scenes[j - 1].moves.get(p.part.id), scenes[j].moves.get(p.part.id))) : []));

  /** Into a step that turns, moves or clears anything, that comes first and what is new goes in after (Robert, 2026-12-27). */
  const turns = steps.map((_, j) => order[j].size > 0 && j > 0
    && (shifts[j].length > 0 || (!loose[j - 1] && !loose[j] && pieces.some((p) => drawn(p, j - 1) !== drawn(p, j) && !order[j].has(p.part.id)))));

  /** Only helpers come in, such as the dowels under a sheet: they go first, and then what is there moves. */
  const helps = steps.map((_, j) => shifts[j].length > 0 && order[j].size > 0 && [...order[j].keys()].every((id) => scenes[j].props.has(id)));

  /**
   * When something left out for a while comes back to what is moving, they keep clear of each other: what goes straight up
   * or down waits above it (a box over its base), and what comes across goes in last (a shelf between two boxes).
   */
  const meets = steps.map((_, j): 'over' | 'across' | null => {
    if (!j || !pieces.some((p) => drawn(p, j) && !drawn(p, j - 1) && aside[j - 1].has(p.part.id)) || !shifts[j].length) return null;
    const pairs = shifts[j].map((p) => [scenes[j - 1].moves.get(p.part.id), scenes[j].moves.get(p.part.id)]);
    if (pairs.some(([a, b]) => a?.turn || b?.turn)) return null;
    return pairs.every(([a, b]) => Math.hypot((a?.shift.x ?? 0) - (b?.shift.x ?? 0), (a?.shift.z ?? 0) - (b?.shift.z ?? 0)) < 1) ? 'over' : 'across';
  });

  /** A part at `u` steps (6 is the seventh step done, 6.5 half way to the next); null when it isn't there. */
  function pose(p: Placed, u: number): Pose | null {
    const i = Math.min(Math.floor(u), steps.length - 1);
    const [t, j] = [u - i, Math.min(i + 1, steps.length - 1)];
    const [here, next] = [drawn(p, i), t > 0 ? drawn(p, j) : drawn(p, i)];
    if (!here && !next) return null;
    const [a, b] = [scenes[i].moves.get(p.part.id), scenes[j].moves.get(p.part.id)];
    const whole = p.part.appearance === 'container' || p.part.shape === 'tool';
    /** Drawn `n` of the way: a board along its length, a tool or a thing of many pieces from its middle. */
    const sized = (at: Pick<Pose, 'pos' | 'turn'>, step: number, n: number): Pose => {
      const home = middles[step].get(thing(p, step))!;
      if (home.distanceTo(p.home) < 0.01) return { ...at, scale: whole ? n : 1, long: whole ? 1 : n };
      const move = scenes[step].moves.get(p.part.id);
      const middle = moved({ ...p, home }, move, move, 0).pos;
      return { ...at, pos: at.pos.lerp(middle, 1 - n), scale: n, long: 1 };
    };
    const [first, last] = [clamp(t * 2), clamp(t * 2 - 1)];
    const soon = !turns[j] ? t : helps[j] ? last : first;
    if (here && next) {
      if (!t || !meets[j] || same(a, b)) return { ...(t ? moved(p, a, b, ease(soon)) : moved(p, a, a, 0)), scale: 1, long: 1 };
      const [from, to] = [vec(a?.shift ?? HERE), vec(b?.shift ?? HERE)];
      const over = meets[j] === 'over';
      const at = from.clone().lerp(to, ease(clamp((soon - 0.6) / 0.4)));
      at.y = over
        ? lerp(lerp(from.y, Math.max(from.y, to.y) + CLEAR, ease(clamp(soon / 0.35))), to.y, ease(clamp((soon - 0.7) / 0.3)))
        : lerp(from.y, to.y, ease(clamp((soon - 0.4) / 0.2)));
      return { turn: p.turn.clone(), pos: p.home.clone().add(at), scale: 1, long: 1 };
    }
    // Left out for a while: it slides off to its side, and back when it is wanted again, or in from where the picture says.
    const [off, back] = [here ? aside[j].get(p.part.id) : undefined, here ? undefined : aside[i].get(p.part.id)];
    if (off || back) {
      const { pos, turn } = off ? moved(p, a, a, 0) : moved(p, b, b, 0);
      const e = off ? soon : 1 - (meets[j] === 'over' ? clamp((soon - 0.3) / 0.4) : meets[j] ? clamp(soon * 2) : soon);
      return { turn, pos: pos.addScaledVector(back && b?.from ? vec(b.from) : new THREE.Vector3(off ?? back, 0, 0), ease(e)), scale: 1, long: 1 };
    }
    // Between such a page and another, the old picture clears before the new one comes in.
    const swap = loose[i] || loose[j];
    if (here) return swap && t >= 0.3 ? null : sized(moved(p, a, a, 0), i, 1 - ease(clamp(t / 0.3)));
    // It arrives: drawn along its length, then moved home the way it would really go in.
    const late = !turns[j] ? t : helps[j] ? first : last;
    const lag = order[j].get(p.part.id)!;
    const own = swap ? clamp((late - 0.45 - lag * 0.1) / 0.4) : clamp((late - lag * 0.5) / 0.5);
    if (swap && !own) return null;
    const from = b?.from ?? scenes[j].picture.from;
    const at = sized(moved(p, b, b, 0), j, ease(clamp(own / (from ? 0.4 : swap && whole ? 0.35 : 1))));
    if (from) at.pos.addScaledVector(vec(from), 1 - ease(clamp((own - 0.25) / 0.75)));
    return at;
  }

  /** What stands where it belongs at each step and casts a shadow; null while the parts lie on the page or the floor. */
  const stands = steps.map((_, i): Ground | null => {
    // A wall open to its studs has nothing for a shadow to fall on.
    if (scenes[i].picture.props.some((p) => p.appearance === 'wall')) return null;
    const up = pieces.filter((p) => installed(p, i) && drawn(p, i) && !scenes[i].moves.has(p.part.id)).map((p) => p.part);
    if (!up.some((p) => p.role === 'cut')) return null;
    const [left, right] = [Math.min(...up.map((p) => p.min.x)), Math.max(...up.map((p) => p.min.x + p.size.x))];
    return { left, right, height: Math.max(...up.map((p) => p.min.y + p.size.y)), foot: Math.min(...up.filter((p) => p.role === 'cut').map((p) => p.min.y)) };
  });
  return {
    pieces, steps, scenes, fresh, glows, turns, pose,
    count: steps.length,
    standing(u: number): Ground & { strength: number } {
      const i = Math.min(Math.floor(u), steps.length - 1);
      const [here, next, e] = [stands[i], stands[Math.min(i + 1, steps.length - 1)], ease(clamp((u - i - 0.6) / 0.4))];
      const [a, b] = [here ?? next, next ?? here];
      if (!a || !b) return { left: 0, right: 0, height: 0, foot: 0, strength: 0 };
      return { left: lerp(a.left, b.left, e), right: lerp(a.right, b.right, e), height: lerp(a.height, b.height, e), foot: lerp(a.foot, b.foot, e), strength: lerp(here ? 1 : 0, next ? 1 : 0, e) };
    },
  };
}
