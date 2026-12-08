import type { Part } from '../api/models';

/*
 * DEMO DATA, DESIGN PREVIEW ONLY. From docs/design/reference/parts-viewer.js.
 *
 * This file is front-end plan geometry, which ADR 1 says must not exist. It stays outside the viewer
 * folder, and only until the home page and /tote-wall draw the API's real parts (EP-Model-Viewer
 * ST-03 and ST-04), which delete it. It now hands the viewer the same Part shape the API sends.
 * Rack depth, rail size after the rip and upright height are placeholders for open requirements.
 * Floor gap 1/2 in and tote gap 3/4 in are fixed to the golden case.
 */

export interface DemoToteWall {
  parts: Part[];
  overallWidth: number;
  railTops: number[];
}

type Vec = { x: number; y: number; z: number };

/** An unturned block: length along X, width along Y, thickness along Z, which is all the viewer needs. */
function block(
  id: string,
  size: Vec,
  min: Vec,
  appearance: Part['appearance'],
  assemble: Part['assemble'],
  step: number,
): Part {
  return {
    id,
    partNumber: id,
    name: id,
    role: 'cut',
    stock: 'demo',
    length: size.x,
    width: size.y,
    thickness: size.z,
    min,
    orientation: { x: 'length', y: 'width', z: 'thickness' },
    rotation: null,
    cuts: [],
    appearance,
    assemble,
    step,
    group: null,
    containerHints: null,
    size,
    faceAxes: { u: 'x', v: 'y' },
    lengthText: '',
    widthText: '',
    thicknessText: '',
  };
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
  const parts: Part[] = [];

  for (let i = 0; i <= bays; i++) {
    const x = i * (UPRIGHT + BAY);
    parts.push(
      block(
        `up-back-${i}`,
        { x: UPRIGHT, y: height, z: 3.5 },
        { x, y: 0, z: 0 },
        'lumber',
        'grow',
        1,
      ),
    );
    parts.push(
      block(
        `up-front-${i}`,
        { x: UPRIGHT, y: height, z: 3.5 },
        { x, y: 0, z: DEPTH - 3.5 },
        'lumber',
        'grow',
        1,
      ),
    );
  }
  for (let b = 0; b < bays; b++) {
    const x0 = UPRIGHT + b * (BAY + UPRIGHT);
    railTops.forEach((r, n) => {
      parts.push(
        block(
          `rail-${b}-${n}-l`,
          { x: 1.5, y: 1.75, z: DEPTH },
          { x: x0, y: r - 1.75, z: 0 },
          'lumber',
          'drop',
          2,
        ),
      );
      parts.push(
        block(
          `rail-${b}-${n}-r`,
          { x: 1.5, y: 1.75, z: DEPTH },
          { x: x0 + BAY - 1.5, y: r - 1.75, z: 0 },
          'lumber',
          'drop',
          2,
        ),
      );
      const tote = block(
        `tote-${b}-${n}`,
        { x: 20.25, y: 14.5, z: 30 },
        { x: x0 + (BAY - 20.25) / 2, y: r - TOTE_LIP, z: 0 },
        'container',
        'slide-in',
        3,
      );
      parts.push({
        ...tote,
        containerHints: { lipHeight: TOTE_LIP, rim: 1.25, bottomInsetX: 1, bottomInsetZ: 1.25 },
      });
    });
  }
  return { parts, overallWidth: (bays + 1) * UPRIGHT + bays * BAY, railTops };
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
