import { ViewerBox } from './viewer-box';

/*
 * DEMO DATA, DESIGN PREVIEW ONLY. From docs/design/reference/parts-viewer.js.
 *
 * This file is front-end plan geometry, which ADR 1 says must not exist. It's here so the screens can be
 * built and reviewed before the engine (M1) and configure endpoint (M2) exist. When they do:
 *   - the viewer gets its boxes from the API's Part list (one adapter: Part -> ViewerBox),
 *   - rail heights, totals, warnings and fraction labels come from the API's response,
 *   - and this file is deleted.
 * Rack depth, rail size after the rip and upright height are placeholders for open requirements.
 * Floor gap 1/2 in and tote gap 3/4 in are fixed to the golden case.
 */

export interface DemoToteWall {
  boxes: ViewerBox[];
  overallWidth: number;
  railTops: number[];
}

const UPRIGHT = 1.5;
const BAY = 21;
const DEPTH = 30;
const FLOOR_GAP = 0.5;
const TOTE_LIP = 12.875; // bottom of tote to underside of lip
const ROW_PITCH = 14.5 + 0.75; // tote height with lid + tote gap

export function demoToteWall(bays = 5, rows = 5): DemoToteWall {
  const railTops = Array.from({ length: rows }, (_, n) => FLOOR_GAP + TOTE_LIP + n * ROW_PITCH); // 13.375, 28.625, ...
  const height = railTops[rows - 1] + 1.625 + 3;
  const boxes: ViewerBox[] = [];
  const add = (
    id: string,
    size: ViewerBox['size'],
    min: ViewerBox['min'],
    kind: ViewerBox['kind'],
    assemble: ViewerBox['assemble'],
    delay: number,
  ) => boxes.push({ id, size, min, kind, assemble, delay });

  for (let i = 0; i <= bays; i++) {
    const x = i * (UPRIGHT + BAY);
    add(`up-back-${i}`, { x: UPRIGHT, y: height, z: 3.5 }, { x, y: 0, z: 0 }, 'upright', 'grow', i * 0.06);
    add(`up-front-${i}`, { x: UPRIGHT, y: height, z: 3.5 }, { x, y: 0, z: DEPTH - 3.5 }, 'upright', 'grow', i * 0.06 + 0.03);
  }
  for (let b = 0; b < bays; b++) {
    const x0 = UPRIGHT + b * (BAY + UPRIGHT);
    railTops.forEach((r, n) => {
      const railDelay = 0.45 + n * 0.05 + b * 0.02;
      add(`rail-${b}-${n}-l`, { x: 1.5, y: 1.75, z: DEPTH }, { x: x0, y: r - 1.75, z: 0 }, 'rail', 'drop', railDelay);
      add(`rail-${b}-${n}-r`, { x: 1.5, y: 1.75, z: DEPTH }, { x: x0 + BAY - 1.5, y: r - 1.75, z: 0 }, 'rail', 'drop', railDelay);
      const toteX = x0 + (BAY - 20.25) / 2;
      const toteDelay = 0.95 + (b * rows + n) * 0.035;
      add(`tote-${b}-${n}`, { x: 17.75, y: 12.875, z: 28 }, { x: toteX + 1.25, y: r - 12.875, z: 1 }, 'context-body', 'slide-in', toteDelay);
      add(`lid-${b}-${n}`, { x: 20.25, y: 1.625, z: 30 }, { x: toteX, y: r, z: 0 }, 'context-lid', 'slide-in', toteDelay);
    });
  }
  return { boxes, overallWidth: (bays + 1) * UPRIGHT + bays * BAY, railTops };
}

/**
 * TEMPORARY display helper: inches to "13 3/8 in", nearest 1/16. The real formatter is Robert's,
 * in Plans.Core (M1, ADR 3); once the API sends formatted values this goes away with the rest of the file.
 */
export function demoInches(value: number): string {
  const sixteenths = Math.round(value * 16);
  const whole = Math.floor(sixteenths / 16);
  let num = sixteenths % 16;
  let den = 16;
  while (num > 0 && num % 2 === 0) {
    num /= 2;
    den /= 2;
  }
  return num === 0 ? `${whole} in` : `${whole} ${num}/${den} in`;
}
