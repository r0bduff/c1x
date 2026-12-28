/*
 * The ink drawing look (EP-Site-Shell SS-D27) for three.js: flat tones with pine grain, a heavy outside line and thin
 * edges. Home and About draw with it. The plan and build pages keep the viewer's look until they are redrawn.
 */
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import type { Part, Vec3 } from '../api/models';
import { containerMeshes } from '../viewer/container-shape';

export const clamp = (v: number, a = 0, b = 1): number => Math.min(b, Math.max(a, v));
export const lerp = THREE.MathUtils.lerp;
/** Smooth at both ends. */
export const ease = (t: number): number => t * t * t * (t * (6 * t - 15) + 10);

/** The drawing's colours, from the brand tokens where there is one. */
const token = (name: string, fallback: string) => getComputedStyle(document.documentElement).getPropertyValue(name).trim() || fallback;
const hex = (value: number) => new THREE.Color(value);

export type Tone = 'wood' | 'ply' | 'white' | 'orange' | 'slot' | 'grey' | 'light' | 'dark' | 'black' | 'mdf' | 'hot' | 'clear';

/** Flat-sawn pine: long nested arches with a little wander, 64 in of board by 16 in across. Drawn once for the visit. */
let pine: HTMLCanvasElement | undefined;
function pineCanvas(): HTMLCanvasElement {
  if (pine) return pine;
  const [w, h] = [2048, 512];
  pine = document.createElement('canvas');
  pine.width = w;
  pine.height = h;
  const pen = pine.getContext('2d')!;
  const image = pen.createImageData(w, h);
  // A million pixels, so each wave's share along the board is worked out once per column and row and joined as
  // sin(x + y) = sin x cos y + cos x sin y. A sine per wave per pixel held up the first drawing.
  const across = new Float64Array(w * 8); // sine and cosine of four waves, for every column
  for (let i = 0; i < w; i++) {
    const x = (i / w) * 64;
    [x * 0.19, x * 0.43 + 2, x * 1.1, x * 0.6].forEach((a, n) => across.set([Math.sin(a), Math.cos(a)], i * 8 + n * 2));
  }
  for (let j = 0; j < h; j++) {
    const y = (j / h) * 16;
    const plank = Math.floor(y / 4);
    const v = y - plank * 4 - 1.7 + 0.5 * Math.sin(plank * 9);
    const s1 = Math.sin(y * 0.7), c1 = Math.cos(y * 0.7), s2 = Math.sin(y * -0.5), c2 = Math.cos(y * -0.5);
    const s3 = Math.sin(y * 1.7), c3 = Math.cos(y * 1.7), s4 = Math.sin(y * 3), c4 = Math.cos(y * 3);
    for (let i = 0; i < w; i++) {
      const x = (i / w) * 64;
      const n = i * 8;
      const along = (x - 14 - plank * 13) * 0.075;
      const wander = (across[n] * c1 + across[n + 1] * s1) * 0.5
        + (across[n + 2] * c2 + across[n + 3] * s2) * 0.24
        + (across[n + 4] * c3 + across[n + 5] * s3) * 0.07;
      const ring = Math.sqrt(v * v + along * along * 0.55 + 0.05) * 2.7 + wander * 0.55 + plank * 3.1;
      const f = ring - Math.floor(ring); // slow darkening, then a sharp late-wood line
      const line = f * f * f * f * f * (1 - Math.max(0, (f - 0.93) / 0.07));
      const fibre = 0.5 + 0.5 * Math.sin(y * 61 + (across[n + 6] * c4 + across[n + 7] * s4) * 1.4);
      const k = 1 - 0.36 * line - 0.05 * f - 0.025 * fibre;
      const o = (j * w + i) * 4;
      image.data[o] = 255 * Math.min(1, k * 1.03);
      image.data[o + 1] = 255 * (1 - (1 - k) * 1.22);
      image.data[o + 2] = 255 * (1 - (1 - k) * 1.5);
      image.data[o + 3] = 255;
    }
  }
  pen.putImageData(image, 0, 0);
  return pine;
}

/** The same grain as a picture, for boards drawn with CSS. */
export const pineImage = (): string => pineCanvas().toDataURL('image/jpeg', 0.8);

/** Lays the grain along the board at real scale, starting somewhere different on each board. */
export function layGrain(geo: THREE.BufferGeometry, size: Vec3, seed: number): void {
  const { position, normal, uv } = geo.attributes;
  const dims = [size.x, size.y, size.z];
  const long = dims.indexOf(Math.max(...dims));
  const at = (a: THREE.BufferAttribute | THREE.InterleavedBufferAttribute, i: number, k: number) => a.getComponent(i, k);
  for (let i = 0; i < position.count; i++) {
    const face = [0, 1, 2].find((k) => Math.abs(at(normal, i, k)) > 0.5) ?? 2;
    if (face === long) {
      const [a, b] = [0, 1, 2].filter((k) => k !== long);
      uv.setXY(i, at(position, i, a) / 64 + seed * 0.37, at(position, i, b) / 16 + seed * 0.21);
    } else {
      uv.setXY(i, at(position, i, long) / 64 + seed * 0.37, at(position, i, 3 - long - face) / 16 + 0.125 + seed * 0.25 + face * 0.07);
    }
  }
}

/** Only these attributes, every triangle its own, so pieces can be merged into one draw. */
export function bare(geo: THREE.BufferGeometry, keep: string[]): THREE.BufferGeometry {
  const out = geo.index ? geo.toNonIndexed() : geo.clone();
  for (const name of Object.keys(out.attributes)) if (!keep.includes(name)) out.deleteAttribute(name);
  out.clearGroups();
  return out;
}

/** Which way the heavy line grows from each point: away from the middle of the piece. */
export function pushOut(geo: THREE.BufferGeometry, size: Vec3, mid: Vec3 = { x: 0, y: 0, z: 0 }): THREE.BufferGeometry {
  const p = geo.attributes['position'];
  const push = new Float32Array(p.count * 3);
  for (let i = 0; i < p.count; i++) {
    push.set([(p.getX(i) - mid.x) / (size.x || 1), (p.getY(i) - mid.y) / (size.y || 1), (p.getZ(i) - mid.z) / (size.z || 1)], i * 3);
  }
  return geo.setAttribute('push', new THREE.BufferAttribute(push, 3));
}

/** A board as the plan cuts it: its clipped corners taken off. `size` is length, width and thickness. */
export function clippedBoard(part: Part, size: Vec3): THREE.BufferGeometry {
  const [x, y] = [size.x / 2, size.y / 2];
  const cut = new Map(part.cuts.flatMap((c) => (c.kind === 'clip' ? [[c.corner as string, [c.du, c.dv]] as const] : [])));
  const c = (corner: string) => cut.get(corner) ?? [0, 0];
  const points = [
    [-x, -y + c('u-min-v-min')[1]], [-x + c('u-min-v-min')[0], -y], [x - c('u-max-v-min')[0], -y], [x, -y + c('u-max-v-min')[1]],
    [x, y - c('u-max-v-max')[1]], [x - c('u-max-v-max')[0], y], [-x + c('u-min-v-max')[0], y], [-x, y - c('u-min-v-max')[1]],
  ];
  const corners = points.filter((q, i) => Math.hypot(q[0] - points[(i + 7) % 8][0], q[1] - points[(i + 7) % 8][1]) > 0.01);
  const shape = new THREE.Shape(corners.map(([a, b]) => new THREE.Vector2(a, b)));
  return new THREE.ExtrudeGeometry(shape, { depth: size.z, bevelEnabled: false }).translate(0, 0, -size.z / 2);
}

export type Ink = ReturnType<typeof createInk>;

/** One drawing's materials, boards and totes. Everything it made goes with `dispose`. */
export function createInk() {
  const ink = new THREE.Color(token('--blade', 'black'));
  const orange = new THREE.Color(token('--orange', 'orange'));
  const mark = new THREE.Color(token('--orange-ink', 'orange')); // what the builder draws, cuts or screws
  const made: { dispose(): void }[] = [];
  const own = <T extends { dispose(): void }>(thing: T): T => {
    made.push(thing);
    return thing;
  };

  const steps = own(new THREE.DataTexture(new Uint8Array([0, 0, 0, 0, 130, 255, 255, 255]), 8, 1, THREE.RedFormat));
  steps.needsUpdate = true;
  // A part in orange has a darker front than top: in one shade, a square edge reads as a slope.
  const hotSteps = own(new THREE.DataTexture(new Uint8Array([0, 0, 0, 0, 0, 90, 120, 255]), 8, 1, THREE.RedFormat));
  hotSteps.needsUpdate = true;
  const grain = own(new THREE.CanvasTexture(pineCanvas()));
  grain.wrapS = grain.wrapT = THREE.MirroredRepeatWrapping;
  grain.colorSpace = THREE.SRGBColorSpace;
  grain.anisotropy = 8;

  // Every face steps back a little, so the lines on its edges stay whole.
  const lift = { polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1 };
  const toon = (color: THREE.Color, map: THREE.Texture | null = null) => own(new THREE.MeshToonMaterial({ color, map, gradientMap: steps, ...lift }));
  const slotColor = hex(0x7a3512);
  const white = new THREE.Color('white');
  const tones: Record<Tone, THREE.Material> = {
    wood: toon(hex(0xecc98f), grain),
    ply: toon(hex(0xf6e0b8), grain),
    hot: Object.assign(toon(hex(0xf58a55), grain), { gradientMap: hotSteps }), // the part being talked about
    white: toon(white),
    orange: toon(orange),
    slot: toon(slotColor),
    grey: toon(hex(0xc4c5c4)),
    light: toon(hex(0xf4f4f1)),
    dark: toon(hex(0x46474b)),
    black: toon(hex(0x2f3034)),
    // DF-009: a locked preview's rounded sizes can end MDF and the laminate on it at one height, so the MDF steps back more.
    mdf: Object.assign(toon(hex(0xcfae7c)), { polygonOffsetFactor: 2, polygonOffsetUnits: 2 }),
    clear: own(new THREE.MeshBasicMaterial({ color: hex(0xe9eeec), transparent: true, opacity: 0.34, depthWrite: false })),
  };

  /** One pixel of the page, for lines that keep their width at any distance. */
  const pixel = { value: new THREE.Vector2(1, 1) };
  /** The heavy outside line: the shape again, inside out, pushed a few pixels wider. */
  const outline = () => own(new THREE.ShaderMaterial({
    side: THREE.BackSide,
    polygonOffset: true, polygonOffsetFactor: 3, polygonOffsetUnits: 3, // behind its own faces, however thin the part
    uniforms: { uInk: { value: ink }, uPx: pixel, uW: { value: 1 } },
    vertexShader: `uniform vec2 uPx; uniform float uW; attribute vec3 push;
      void main(){ vec4 p = projectionMatrix * modelViewMatrix * vec4(position,1.);
        vec4 q = projectionMatrix * modelViewMatrix * vec4(position + push, 1.);
        vec2 d = (q.xy / q.w - p.xy / p.w) / uPx; float l = length(d);
        if (l > .0001) p.xy += d / l * uPx * uW * p.w;
        gl_Position = p; }`,
    fragmentShader: `uniform vec3 uInk; void main(){ gl_FragColor = vec4(uInk,1.);
      #include <colorspace_fragment>
    }`,
  }));
  const heavy = outline();
  const thin = own(new THREE.LineBasicMaterial({ color: ink }));
  const ribs = own(new THREE.LineBasicMaterial({ color: hex(0xb04a17), transparent: true }));

  /** The three draws of a piece: its faces, the heavy line behind them and its thin edges. */
  const drawn = (face: THREE.BufferGeometry, hull: THREE.BufferGeometry, edges: THREE.BufferGeometry, tone: THREE.Material) => {
    const group = new THREE.Group();
    const mesh = new THREE.Mesh(face, tone);
    mesh.castShadow = mesh.receiveShadow = true;
    return group.add(mesh, new THREE.Mesh(hull, heavy), new THREE.LineSegments(edges, thin));
  };

  const boards = new Map<string, [THREE.BufferGeometry, THREE.BufferGeometry, THREE.BufferGeometry]>();
  /** A board centred on the origin; the same size and `seed` is drawn once. `shape` replaces the plain box. */
  function board(size: Vec3, seed: number, shape?: THREE.BufferGeometry): THREE.Group {
    const key = [size.x, size.y, size.z].map((v) => v.toFixed(2)).join('|') + `|${seed}|${!!shape}`;
    let set = boards.get(key);
    if (!set) {
      const face = own(shape ?? new THREE.BoxGeometry(size.x, size.y, size.z));
      layGrain(face, size, seed);
      set = [face, own(pushOut(bare(face, ['position']), size)), own(new THREE.EdgesGeometry(face))];
      boards.set(key, set);
    }
    return drawn(...set, tones.wood);
  }

  const totes = new Map<string, [THREE.BufferGeometry, THREE.BufferGeometry, THREE.BufferGeometry, THREE.BufferGeometry]>();
  const mixed = own(new THREE.MeshToonMaterial({ vertexColors: true, gradientMap: steps, ...lift }));
  /** A tote, in the live site's exact shape: white body, orange lid. */
  function tote(part: Part): THREE.Group {
    const { x, y, z } = part.size;
    const key = `${x}|${y}|${z}`;
    let set = totes.get(key);
    if (!set) {
      const pieces = containerMeshes(part, { body: tones.white, lid: tones.orange, slot: tones.slot }, new Map());
      const paint = new Map<unknown, THREE.Color>([[tones.white, white], [tones.orange, orange], [tones.slot, slotColor]]);
      const named = (...names: string[]) => pieces.filter((p) => names.includes(p.name)).map((p) => p.geometry);
      const edges = (...names: string[]) => own(mergeGeometries(named(...names).map((g) => new THREE.EdgesGeometry(g, 32))));
      const faces = pieces.filter((p) => p.name !== 'panel').map((p) => {
        const g = bare(p.geometry, ['position', 'normal']);
        const colors = new Float32Array(g.attributes['position'].count * 3);
        for (let i = 0; i < colors.length; i += 3) paint.get(p.material)!.toArray(colors, i);
        return g.setAttribute('color', new THREE.BufferAttribute(colors, 3));
      });
      set = [
        own(mergeGeometries(faces)),
        own(pushOut(mergeGeometries(named('body', 'lip', 'lid-skirt').map((g) => bare(g, ['position']))), part.size)),
        edges('body', 'lid-skirt'),
        edges('lid-rib'),
      ];
      totes.set(key, set);
    }
    return drawn(set[0], set[1], set[2], mixed).add(new THREE.LineSegments(set[3], ribs));
  }

  return { ink, mark, tones, pixel, outline, heavy, thin, ribs, board, tote, own, dispose: () => made.forEach((thing) => thing.dispose()) };
}
