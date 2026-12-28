/* About's drawing: the finished tote wall, standing still beside the words. */
import * as THREE from 'three';
import type { ConfigureResponse } from '../../api/models';
import { BACK, createStage } from '../../ink/ink-stage';
import { drawPiece, toteWall } from '../../ink/tote-pieces';

export function createAboutScene(host: HTMLElement, { parts }: Pick<ConfigureResponse, 'parts'>) {
  const stage = createStage(host, () => draw());
  const wall = toteWall(parts);
  const rack = new THREE.Group();
  [...wall.spots.values()].forEach((spot, n) => {
    const obj = drawPiece(stage.ink, spot, n % 7);
    obj.position.copy(spot.home);
    obj.rotation.z = spot.lean;
    rack.add(obj);
  });
  stage.shadow(rack).floor(wall.width, wall.height, BACK, BACK + 31.5);
  stage.scene.add(rack);

  const half = wall.width / 2;
  const room = { l: -half, r: half, b: 0, t: wall.height, k: BACK, f: BACK + 31.5 };
  function draw(): void {
    const { w, h } = stage.size;
    const place = innerWidth < 900 ? { l: 34, r: w - 34, t: 20, b: h - 40 } : { l: w * 0.16, r: w * 0.93, t: h * 0.17, b: h * 0.87 };
    stage.aim(stage.fit([room], { ...place, az: 0.62, el: 0.3 }));
    stage.render();
  }
  draw();
  return stage;
}
