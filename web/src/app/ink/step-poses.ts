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

interface Scene { picture: StepPicture; moves: Map<string, PictureMove>; props: Set<string>; from: THREE.Vector3 }

export type StepPoses = ReturnType<typeof stepPoses>;

export function stepPoses({ parts, steps }: Pick<ConfigureResponse, 'parts' | 'steps'>) {
  const scenes: Scene[] = steps.map(({ number, picture }) => {
    if (!picture) throw new Error(`Step ${number} has no picture.`);
    return {
      picture,
      moves: new Map(picture.moves.flatMap((m) => m.partIds.map((id) => [id, m] as const))),
      props: new Set(picture.props.map((p) => p.id)),
      from: picture.from ? vec(picture.from) : new THREE.Vector3(),
    };
  });
  // The drawing has its own wall and floor, so a plan's are left out.
  const pieces = [...parts.filter((p) => p.role !== 'context'), ...steps.flatMap((s) => s.picture!.props)].map(placed);
  const fixed = new Set(parts.map((p) => p.id));
  const installed = (p: Placed, i: number) => fixed.has(p.part.id) && (p.part.step == null || p.part.step <= steps[i].number);
  const drawn = (p: Placed, i: number) => scenes[i].props.has(p.part.id) || scenes[i].moves.has(p.part.id) || installed(p, i);

  /** What a step is about: the parts it adds, works on or holds up. */
  const fresh = steps.map((s, i) => new Set(
    pieces.filter((p) => drawn(p, i) && (p.part.step === s.number || s.worksOn?.includes(p.part.id) || scenes[i].props.has(p.part.id))).map((p) => p.part.id)));
  /** Those parts turn orange only when one kind of lettered part joins a build that is already there (Robert, 2026-12-26). */
  const glows = steps.map((_, i) => {
    const mine = pieces.filter((p) => fresh[i].has(p.part.id));
    // One kind: one letter, or one name with its number off (braces of two lengths have a letter each).
    const one = (word: (p: Placed) => string) => new Set(mine.map(word)).size === 1;
    return (one((p) => p.part.letter ?? '') || one((p) => p.part.name.split(',')[0].replace(/ \d+$/, ''))) && mine.every((p) => p.part.letter)
      && pieces.filter((p) => installed(p, i) && !fresh[i].has(p.part.id)).length >= 3;
  });
  /** Parts that show up at a step go in one after another, from the floor up and left to right. */
  const order = steps.map((_, i) => {
    const mine = pieces.filter((p) => drawn(p, i) && !(i && drawn(p, i - 1)))
      .sort((a, b) => a.home.y - b.home.y || a.home.x - b.home.x);
    return new Map(mine.map((p, k) => [p.part.id, mine.length > 1 ? k / (mine.length - 1) : 0]));
  });

  /** A part at `u` steps (6 is the seventh step done, 6.5 half way to the next); null when it isn't there. */
  function pose(p: Placed, u: number): Pose | null {
    const i = Math.min(Math.floor(u), steps.length - 1);
    const [t, j] = [u - i, Math.min(i + 1, steps.length - 1)];
    const [here, next] = [drawn(p, i), t > 0 ? drawn(p, j) : drawn(p, i)];
    if (!here && !next) return null;
    const [a, b] = [scenes[i].moves.get(p.part.id), scenes[j].moves.get(p.part.id)];
    const whole = p.part.appearance === 'container' || p.part.shape === 'tool';
    const sized = (n: number) => ({ scale: whole ? n : 1, long: whole ? 1 : n });
    if (here && next) return { ...(t ? moved(p, a, b, ease(t)) : moved(p, a, a, 0)), scale: 1, long: 1 };
    if (here) return { ...moved(p, a, a, 0), ...sized(1 - ease(clamp(t / 0.3))) };
    // It arrives: drawn along its length, then moved home the way it would really go in.
    const own = clamp((t - order[j].get(p.part.id)! * 0.5) / 0.5);
    const { pos, turn } = moved(p, b, b, 0);
    return { turn, pos: pos.addScaledVector(scenes[j].from, 1 - ease(clamp((own - 0.25) / 0.75))), ...sized(ease(clamp(own / (scenes[j].picture.from ? 0.4 : 1)))) };
  }

  /** 1 once the build stands where it belongs and casts its shadow, 0 while its parts lie on the page or the floor. */
  const stands = steps.map((_, i) => (pieces.some((p) => installed(p, i) && !scenes[i].moves.has(p.part.id)) ? 1 : 0));
  return {
    pieces, scenes, fresh, glows, pose,
    count: steps.length,
    standing(u: number): number {
      const i = Math.min(Math.floor(u), steps.length - 1);
      return lerp(stands[i], stands[Math.min(i + 1, steps.length - 1)], ease(clamp((u - i - 0.6) / 0.4)));
    },
  };
}
