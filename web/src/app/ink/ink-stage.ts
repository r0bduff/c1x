/* One ink drawing on a page: drafting paper up a wall and across the floor, the light, and a camera that fits a box to a place on the page. */
import * as THREE from 'three';
import { clamp, createInk, lerp } from './ink-style';

/** A build or a picture that starts higher than this over the floor, in inches, hangs: its shadow is on the wall. */
export const HUNG = 10;
/** Where the wall stands: every build's own back is at 0. */
export const BACK = -16.5;
const GRID = 1600;

/** A box in the room, in inches: left, right, bottom, top, back, front. */
export interface Room { l: number; r: number; b: number; t: number; k: number; f: number }
/** A place on the page, in pixels, and the turn and tilt to see it from. */
export interface Shot { l: number; r: number; t: number; b: number; az: number; el: number }
/** A camera: turn, tilt, the point it looks at, how far away, and how far the picture is moved on the page. */
export type View = Record<'az' | 'el' | 'x' | 'y' | 'z' | 'd' | 'ox' | 'oy', number>;

/** Whether this browser can draw in 3D at all. */
export function canDrawInk(): boolean {
  try {
    const gl = document.createElement('canvas').getContext('webgl2');
    gl?.getExtension('WEBGL_lose_context')?.loseContext();
    return !!gl;
  } catch {
    return false;
  }
}

export type InkStage = ReturnType<typeof createStage>;

export function createStage(host: HTMLElement, resized: () => void) {
  const ink = createInk();
  const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio || 1, 2));
  renderer.shadowMap.enabled = true;
  renderer.shadowMap.type = THREE.PCFSoftShadowMap;
  renderer.domElement.style.display = 'block';
  host.append(renderer.domElement);

  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(7, 1, 100, 14000); // narrow and far away, close to a drafted view
  const sun = new THREE.DirectionalLight('white', Math.PI * 0.38);
  sun.castShadow = true;
  sun.shadow.mapSize.setScalar(innerWidth < 700 ? 2048 : 4096);
  sun.shadow.normalBias = 0.35;
  scene.add(new THREE.AmbientLight('white', Math.PI * 0.62), sun, sun.target);

  // 6 in squares with a darker line every 24 in, drawn at real scale.
  const flat = { value: 0 };
  const facing = { value: 1 }; // 0 from behind the wall: its paper is gone and the floor's goes on under it
  const paper = (isFloor: boolean) => {
    const sheet = new THREE.Mesh(
      ink.own(new THREE.PlaneGeometry(2 * GRID, 2 * GRID)),
      ink.own(new THREE.ShaderMaterial({
        transparent: true, depthWrite: false, side: THREE.DoubleSide, uniforms: { uFlat: flat, uWall: facing, uInk: { value: ink.ink } },
        vertexShader: 'varying vec3 vW; void main(){ vec4 q = modelMatrix * vec4(position,1.); vW = q.xyz; gl_Position = projectionMatrix * viewMatrix * q; }',
        fragmentShader: `varying vec3 vW; uniform float uFlat, uWall; uniform vec3 uInk;
          float rule(vec2 q, float px){ vec2 d = abs(fract(q - .5) - .5) / fwidth(q); return 1. - clamp(min(d.x, d.y) - px + .5, 0., 1.); }
          void main(){ vec2 q = ${isFloor ? 'vec2(vW.x, vW.z + 16.55)' : 'vW.xy'} / 6.; vec2 f = fwidth(q);
            float a = max(rule(q, .55) * .085 * (1. - smoothstep(.12, .3, max(f.x, f.y))), rule(q / 4., .6) * .17);
            a *= ${isFloor ? '(1. - uFlat) * (vW.z < -16.6 ? 1. - uWall : 1.)' : 'uWall * (vW.y < 0. ? uFlat : 1.)'};
            gl_FragColor = vec4(uInk, a);
            #include <colorspace_fragment>
          }`,
      })),
    );
    if (isFloor) {
      sheet.rotation.x = -Math.PI / 2;
      sheet.position.set(0, -0.05, BACK - 0.05);
    } else sheet.position.z = BACK - 0.05;
    sheet.renderOrder = -2;
    scene.add(sheet);
    return sheet;
  };
  const papers = [paper(false), paper(true)];

  /** A shadow as one clean shape: six corners, `set` in inches. */
  function shadow(parent: THREE.Object3D) {
    const material = ink.own(new THREE.MeshBasicMaterial({ color: ink.ink, transparent: true, opacity: 0.13, depthWrite: false, side: THREE.DoubleSide }));
    const mesh = new THREE.Mesh(ink.own(new THREE.BufferGeometry()), material);
    mesh.geometry.setIndex([0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5]);
    mesh.frustumCulled = false;
    mesh.renderOrder = -1;
    parent.add(mesh);
    const set = (points: number[]) => mesh.geometry.setAttribute('position', new THREE.Float32BufferAttribute(points, 3));
    return {
      mesh,
      set,
      /** On the floor, cast the way the light falls, by a build this wide and high standing between `back` and `front`. */
      floor(width: number, height: number, back: number, front: number, strength = 1) {
        const [half, sx, sz] = [width / 2, height * 0.13, height * 0.38];
        mesh.visible = strength > 0.01;
        material.opacity = 0.13 * strength;
        set([-half, 0, front, half, 0, front, half + sx, 0, front - sz, half + sx, 0, back - sz, -half + sx, 0, back - sz, -half, 0, back]);
      },
      /** On the wall at `back`, by a build this wide and deep hung from `foot` to `high`. */
      wall(width: number, foot: number, high: number, depth: number, back = 0, strength = 1) {
        const [half, dx, dy, z] = [width / 2, depth * 0.2, -depth * 0.75, back + 0.1];
        mesh.visible = strength > 0.01;
        material.opacity = 0.13 * strength;
        set([-half, high, z, half, high, z, half + dx, high + dy, z, half + dx, foot + dy, z, -half + dx, foot + dy, z, -half, foot, z]);
      },
    };
  }

  const at = new THREE.Vector3();
  const size = { w: 1, h: 1 };
  const screen = (x: number, y: number, z: number): [number, number] => {
    at.set(x, y, z).project(camera);
    return [((at.x + 1) / 2) * size.w, ((1 - at.y) / 2) * size.h];
  };
  const look = (v: View) => {
    camera.position.set(v.x + Math.sin(v.az) * Math.cos(v.el) * v.d, v.y + Math.sin(v.el) * v.d, v.z + Math.cos(v.az) * Math.cos(v.el) * v.d);
    camera.lookAt(v.x, v.y, v.z);
    camera.updateMatrixWorld();
  };
  /** Pixels to an inch at the point the camera looks at. */
  const ppi = (v: View) => size.h / (2 * v.d * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)));
  /** Where a room's eight corners land on the page. */
  function spread(rooms: Room[]) {
    const out = { l: Infinity, r: -Infinity, t: Infinity, b: -Infinity };
    for (const q of rooms) {
      for (let i = 0; i < 8; i++) {
        const [x, y] = screen(i & 1 ? q.l : q.r, i & 2 ? q.b : q.t, i & 4 ? q.k : q.f);
        out.l = Math.min(out.l, x);
        out.r = Math.max(out.r, x);
        out.t = Math.min(out.t, y);
        out.b = Math.max(out.b, y);
      }
    }
    return out;
  }
  /** The camera that makes these rooms fill the shot. */
  function fit(rooms: Room[], shot: Shot, z = 0): View {
    const low = Math.min(...rooms.map((b) => b.b));
    const v: View = {
      az: shot.az, el: shot.el, z, d: 1500, ox: 0, oy: 0,
      x: (Math.min(...rooms.map((b) => b.l)) + Math.max(...rooms.map((b) => b.r))) / 2,
      y: ((low > HUNG ? low : Math.min(0, low)) + Math.max(...rooms.map((b) => b.t))) / 2,
    };
    camera.clearViewOffset();
    for (let n = 0; n < 7; n++) {
      look(v);
      const s = spread(rooms);
      v.ox = (s.l + s.r - shot.l - shot.r) / 2;
      v.oy = (s.t + s.b - shot.t - shot.b) / 2;
      const off = Math.max((s.r - s.l) / (shot.r - shot.l), (s.b - s.t) / (shot.b - shot.t));
      if (!Number.isFinite(off) || Math.abs(off - 1) < 0.001) break;
      v.d *= off;
    }
    return v;
  }
  /** Points the camera. Lines on the page keep the width they have at that distance. */
  function aim(v: View) {
    camera.clearViewOffset();
    look(v);
    camera.setViewOffset(size.w, size.h, v.ox, v.oy, size.w, size.h);
    camera.updateMatrixWorld();
    const n = ppi(v);
    ink.heavy.uniforms['uW'].value = clamp(n * 0.15, 0.5, 1.15);
    ink.ribs.opacity = clamp(v.el / 0.28) * clamp((n - 1) / 4); // the ribs fade out before they can crowd a lid seen edge on
    flat.value = 1 - clamp((v.el - 0.01) / 0.09);
    facing.value = clamp((Math.cos(v.az) - 0.02) / 0.25);
    for (const p of papers) p.position.x = Math.round(v.x / 24) * 24;
  }
  /** The light moves along with the view, and its shadows reach this far to each side of it. */
  function light(x: number, reach: number) {
    sun.position.set(x - 70, 304, 205);
    sun.target.position.set(x, 44, 0);
    const c = sun.shadow.camera;
    if (c.right === reach) return;
    Object.assign(c, { left: -reach, right: reach, top: 170, bottom: -170, near: 10, far: 900 });
    c.updateProjectionMatrix();
  }
  light(0, 190);

  function measure() {
    size.w = host.clientWidth || 1;
    size.h = host.clientHeight || 1;
    renderer.setSize(size.w, size.h);
    camera.aspect = size.w / size.h;
    camera.updateProjectionMatrix();
    ink.pixel.value.set(2 / size.w, 2 / size.h);
  }
  measure();
  const watch = new ResizeObserver(() => {
    if ((host.clientWidth || 1) === size.w && (host.clientHeight || 1) === size.h) return;
    measure();
    resized();
  });
  watch.observe(host);

  return {
    ink, renderer, scene, camera, size, shadow, screen, look, ppi, spread, fit, aim, light,
    render: () => renderer.render(scene, camera),
    loop: (frame: ((time: number) => void) | null) => renderer.setAnimationLoop(frame),
    dispose() {
      renderer.setAnimationLoop(null);
      watch.disconnect();
      ink.dispose();
      sun.shadow.map?.dispose();
      renderer.dispose();
      renderer.forceContextLoss(); // a browser keeps only a few 3D surfaces
      renderer.domElement.remove();
    },
  };
}

/** Part of the way from one camera to another; the distance goes evenly in steps of zoom. */
export function blend(a: View, b: View, t: number): View {
  const out = { ...a };
  for (const k of Object.keys(a) as (keyof View)[]) out[k] = k === 'd' ? Math.exp(lerp(Math.log(a.d), Math.log(b.d), t)) : lerp(a[k], b[k], t);
  return out;
}
