/* About's drawing: the first tote wall as it stands in Robert's basement, standing still beside the words.
   first-wall.json is that one build (walls and joists included), not the tote wall plan's. Inches, [x, y, z]. */
import * as THREE from 'three';
import type { Part } from '../../api/models';
import { BACK, createStage } from '../../ink/ink-stage';
import firstWall from './first-wall.json';

interface Piece {
  min: number[];
  size: number[];
  containerHints?: Part['containerHints'];
  look?: string;
}

export function createAboutScene(host: HTMLElement) {
  const stage = createStage(host, () => draw());
  const { ink } = stage;
  const { parts, room } = firstWall as { parts: Piece[]; room: Piece[] };
  const box = new THREE.Box3();
  for (const { min, size } of room) {
    const low = new THREE.Vector3(...min);
    box.expandByPoint(low).expandByPoint(low.clone().add(new THREE.Vector3(...size)));
  }
  // The room stands in the middle of the page with the rack's back on the paper.
  const off = new THREE.Vector3(-(box.min.x + box.max.x) / 2, 0, BACK);

  const all = new THREE.Group();
  [...parts, ...room].forEach(({ min, size: [x, y, z], containerHints, look }, n) => {
    const size = { x, y, z };
    // So many sides that no edge is drawn down a round one.
    const round = look === 'round' ? new THREE.CylinderGeometry(x / 2, x / 2, y, 400) : undefined;
    const obj = containerHints ? ink.tote({ size, containerHints } as Part) : ink.board(size, n % 7, round);
    const [face, hull] = obj.children as THREE.Mesh[];
    if (look && look !== 'joist') face.material = ink.tones[look === 'glass' ? 'clear' : look === 'wall' ? 'light' : 'grey'];
    // The wall on the near side is glass, so it hides nothing.
    if (look === 'glass') {
      hull.visible = false;
      face.castShadow = false;
    }
    obj.position.set(min[0] + x / 2, min[1] + y / 2, min[2] + z / 2).add(off);
    all.add(obj);
  });
  stage.scene.add(all);

  const view = {
    l: box.min.x + off.x, r: box.max.x + off.x, b: 0, t: box.max.y, k: box.min.z + off.z, f: box.max.z + off.z,
  };
  function draw(): void {
    const { w, h } = stage.size;
    const place = innerWidth < 900 ? { l: 12, r: w - 12, t: 12, b: h - 34 } : { l: w * 0.12, r: w * 0.95, t: h * 0.15, b: h * 0.87 };
    stage.aim(stage.fit([view], { ...place, az: 0.62, el: 0.3 }));
    stage.render();
  }
  draw();
  return stage;
}
