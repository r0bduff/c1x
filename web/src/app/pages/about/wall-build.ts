/* The tote wall going together, step by step as its build guide has it: the drawing beside About's words. */
import * as THREE from 'three';
import type { ConfigureResponse } from '../../api/models';
import { BACK, type InkStage } from '../../ink/ink-stage';
import { clamp, ease, lerp } from '../../ink/ink-style';
import { drawPiece, kindOf, numbersIn, toteWall } from '../../ink/tote-pieces';

const X = new THREE.Vector3(1, 0, 0);
const Z = new THREE.Vector3(0, 0, 1);
interface Pose { pos: THREE.Vector3; turn: THREE.Quaternion }

export function drawWallBuild(stage: InkStage, { parts, steps }: Pick<ConfigureResponse, 'parts' | 'steps'>) {
  const { ink } = stage;
  const wall = toteWall(parts);
  const rack = new THREE.Group();
  const shade = stage.shadow(rack);
  stage.scene.add(rack);
  const stands = steps.findIndex((s) => s.titleKey === 'stand-frames');
  const first = steps.findIndex((s) => s.titleKey === 'screw-in-uprights');
  if (first < 0 || stands < first) throw new Error('The steps are not the ones this drawing knows.');

  // Parts of one step go in one after another: rails and totes from the floor up, left to right.
  const pieces = [...wall.spots.values()].map((spot, n) => {
    const obj = drawPiece(ink, spot, n % 7);
    rack.add(obj);
    const kind = kindOf(spot.part.id);
    return { ...spot, id: spot.part.id, kind, obj, nums: numbersIn(spot.part.id), step: steps.findIndex((s) => s.number === spot.part.step), turn: new THREE.Quaternion().setFromAxisAngle(Z, spot.lean), order: 0 };
  });
  type Piece = (typeof pieces)[number];
  for (let i = 0; i < steps.length; i++) {
    const mine = pieces.filter((p) => p.step === i);
    if (mine.every((p) => p.kind === 'rail' || p.kind === 'tote')) mine.sort((a, b) => a.nums[1] - b.nums[1] || a.nums[0] - b.nums[0]);
    mine.forEach((p, k) => (p.order = mine.length > 1 ? k / (mine.length - 1) : 0));
  }
  const inFrame = (p: Piece) => p.kind === 'upright' || p.kind === 'stringer';
  const lying = BACK + 16 + wall.height;
  const backZ = wall.spots.get('stringer-bottom-back')!.home.z;
  const gapZ = wall.spots.get('stringer-bottom-front')!.home.z - backZ;

  /** A frame part while its frame is raised: 0 lies on the floor in front of the wall, 1 stands where it belongs. */
  function raised(p: Piece, e: number): Pose {
    const lean = ((1 - e) * Math.PI) / 2;
    const across = p.id.endsWith('front') ? lerp(3.62, gapZ, ease(clamp(e * 1.4 - 0.4))) : 0;
    const [y, z] = [1.75 * Math.sin(lean), lerp(lying, backZ, e)];
    return {
      pos: new THREE.Vector3(p.home.x, y + p.home.y * Math.cos(lean) + across * Math.sin(lean), z - p.home.y * Math.sin(lean) + across * Math.cos(lean)),
      turn: new THREE.Quaternion().setFromAxisAngle(X, -lean),
    };
  }
  /** Where a part is once step `i` is done. */
  const placed = (p: Piece, i: number): Pose => (inFrame(p) && i < stands ? raised(p, 0) : { pos: p.home, turn: p.turn });
  const paint = (p: Piece, fresh: boolean) => {
    if (p.kind !== 'tote') (p.obj.children[0] as THREE.Mesh).material = ink.tones[fresh ? 'hot' : 'wood'];
  };

  /** The build at `u` steps: 6 is the seventh step done, 6.5 half way to the next. */
  function show(u: number): void {
    const i = Math.min(Math.floor(u), steps.length - 1);
    const t = u - i;
    for (const p of pieces) {
      p.obj.visible = p.step <= i || (t > 0 && p.step === i + 1);
      if (!p.obj.visible) continue;
      let pose = placed(p, i);
      let [scale, long] = [1, 1];
      if (p.step <= i) {
        if (t && i + 1 === stands && inFrame(p)) pose = raised(p, ease(t));
      } else { // it arrives: drawn along its length, then slid home the way it would really go in
        const home = placed(p, i + 1);
        const own = clamp((t - p.order * 0.5) / 0.5);
        const away = i + 1 < stands ? new THREE.Vector3(0, 26, 0) : new THREE.Vector3(0, 0, p.kind === 'brace' ? -40 : 44);
        pose = { pos: home.pos.clone().addScaledVector(away, 1 - ease(clamp((own - 0.25) / 0.75))), turn: home.turn };
        if (p.kind === 'tote') scale = ease(clamp(own / 0.35));
        else long = ease(clamp(own / 0.4));
        p.obj.visible = scale > 0.02 && long > 0.02;
      }
      p.obj.position.copy(pose.pos);
      p.obj.quaternion.copy(pose.turn);
      p.obj.scale.setScalar(scale);
      if (p.kind !== 'tote') p.obj.scale[p.kind === 'rail' ? 'z' : p.kind === 'upright' ? 'y' : 'x'] = long;
      paint(p, p.step === (t > 0.12 ? i + 1 : i));
    }
    shade.floor(wall.width, wall.height, BACK, BACK + 31.5, i >= stands ? 1 : i + 1 === stands ? ease(clamp((t - 0.6) / 0.4)) : 0);
  }

  const half = wall.width / 2;
  return {
    first,
    last: steps.length - 1,
    stands,
    show,
    /** What the camera has to hold: the frames on the floor, and the wall once it stands. */
    onFloor: { l: -half, r: half, b: 0, t: 8, k: lying - wall.height, f: lying },
    standing: { l: -half, r: half, b: 0, t: wall.height, k: BACK, f: BACK + 31.5 },
  };
}
