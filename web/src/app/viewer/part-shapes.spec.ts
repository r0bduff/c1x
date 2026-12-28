// EP-Model-Viewer/ST-02: what the viewer draws for a part, measured without a screen (no WebGL needed).
import * as THREE from 'three';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import fixtureJson from '../../testing/fixtures/viewer-parts.json';
import turned from '../../testing/fixtures/turned-parts.json';
import type { Axis, ConfigureResponse, Part } from '../api/models';
import { pileFor } from './build-watch';
import { partOutline } from './part-outline';
import { bodyMaterial, buildPart, createLook, motionFor } from './part-shapes';

const EPS = 0.001;
const fixture = (fixtureJson as unknown as ConfigureResponse).parts;
const wall = (defaultWall as unknown as ConfigureResponse).parts;
const turns = (turned as unknown as ConfigureResponse).parts;
const part = (id: string) => fixture.find((p) => p.id === id)!;

const look = createLook();
afterAll(() => look.dispose());

const draw = (p: Part) => {
  const holder = buildPart(p, look);
  holder.updateMatrixWorld(true);
  return holder;
};
const boxOf = (holder: THREE.Object3D) => new THREE.Box3().setFromObject(holder, true);

function expectBoxEquals(box: THREE.Box3, p: Part): void {
  for (const a of ['x', 'y', 'z'] as Axis[]) {
    expect(box.min[a]).toBeCloseTo(p.min[a], 3);
    expect(box.max[a] - box.min[a]).toBeCloseTo(p.size[a], 3);
  }
}

/** Every corner of the drawn solid in world coordinates, once each. */
function drawnCorners(holder: THREE.Object3D): THREE.Vector3[] {
  const seen = new Map<string, THREE.Vector3>();
  holder.traverse((o) => {
    if (!(o instanceof THREE.Mesh) || o.parent instanceof THREE.Mesh) return;
    const at = o.geometry.attributes['position'];
    for (let i = 0; i < at.count; i++) {
      const v = new THREE.Vector3().fromBufferAttribute(at, i).applyMatrix4(o.matrixWorld);
      seen.set([v.x, v.y, v.z].map((n) => n.toFixed(3)).join(','), v);
    }
  });
  return [...seen.values()];
}

/** Where a turned part's outline corners should land, worked out by hand from the part's numbers. */
function expectedCorners(p: Part, outline: [number, number][]): THREE.Vector3[] {
  const { u, v } = p.faceAxes;
  const t = (['x', 'y', 'z'] as Axis[]).find((a) => p.orientation[a] === 'thickness')!;
  const theta = Math.atan2(p.rotation!.rise, p.rotation!.run);
  const centre = {
    x: p.min.x + p.size.x / 2,
    y: p.min.y + p.size.y / 2,
    z: p.min.z + p.size.z / 2,
  };
  return outline.flatMap(([cu, cv]) =>
    [-1, 1].map((side) => {
      const at = { ...centre };
      // Turn from the u axis toward the v axis, whichever world axes those are.
      at[u] += cu * Math.cos(theta) - cv * Math.sin(theta);
      at[v] += cu * Math.sin(theta) + cv * Math.cos(theta);
      at[t] += (side * p.thickness) / 2;
      return new THREE.Vector3(at.x, at.y, at.z);
    }),
  );
}

function expectSameCorners(actual: THREE.Vector3[], expected: THREE.Vector3[]): void {
  expect(actual).toHaveLength(expected.length);
  for (const e of expected) {
    expect(
      actual.some((a) => a.distanceTo(e) < EPS),
      `no corner near ${e.toArray()}`,
    ).toBe(true);
  }
}

describe('CR-36 tilted parts', () => {
  it.each(turns)('CR36_AC6 $id matches the recorded box and lies flat along X in the pile', (p) => {
    const holder = draw(p);
    const box = boxOf(holder);
    const size = box.getSize(new THREE.Vector3());
    for (const axis of ['x', 'y', 'z'] as const) {
      expect(Math.abs(box.min[axis] - p.min[axis])).toBeLessThanOrEqual(1e-6);
      expect(Math.abs(size[axis] - p.size[axis])).toBeLessThanOrEqual(1e-6);
    }

    const place = pileFor([p], p).places.get(p.id)!;
    holder.position.copy(place.position);
    holder.quaternion.copy(place.quaternion);
    const flat = boxOf(holder);
    expect(flat.min.y).toBeCloseTo(0, 6);
    expect(flat.max.y).toBeCloseTo(p.thickness, 6);
    expect(flat.max.x - flat.min.x).toBeCloseTo(p.length, 6);
    expect(flat.max.z - flat.min.z).toBeCloseTo(p.width, 6);
  });

  it.each(turns)('CR36_AC6 $id turns toward the second part axis with the signed rise', (p) => {
    const aboutLength = p.rotation!.about === 'length';
    const from = aboutLength ? new THREE.Vector3(0, 0, 1) : new THREE.Vector3(0, 1, 0);
    const toward = aboutLength ? new THREE.Vector3(0, 1, 0) : new THREE.Vector3(0, 0, 1);
    for (const sign of [1, -1]) {
      const holder = draw({ ...p, rotation: { ...p.rotation!, rise: sign * p.rotation!.rise } });
      const direction = from.clone().applyQuaternion(holder.children[0].quaternion);
      expect(Math.sign(direction.dot(toward))).toBe(sign);
    }
  });
});

describe('ST-02 generic parts viewer: placement', () => {
  it('ST02_AC1 an unclipped part is drawn exactly in its min and size', () => {
    for (const p of fixture.filter((p) => p.cuts.length === 0)) {
      expectBoxEquals(boxOf(draw(p)), p);
    }
  });

  it('ST02_AC1 a clipped part sits in its min and size too: its blank spans them, its clipped drawing stays inside', () => {
    // A clip removes corners, and a turned blank's bounding box reaches into those corners
    // (paper test §5.3), so the clipped drawing can be smaller than min/size but never bigger.
    for (const p of fixture.filter((p) => p.cuts.length > 0)) {
      expectBoxEquals(boxOf(draw({ ...p, cuts: [] })), p);
      const clipped = boxOf(draw(p));
      for (const a of ['x', 'y', 'z'] as Axis[]) {
        expect(clipped.min[a]).toBeGreaterThanOrEqual(p.min[a] - EPS);
        expect(clipped.max[a]).toBeLessThanOrEqual(p.min[a] + p.size[a] + EPS);
      }
      const centre = clipped.getCenter(new THREE.Vector3());
      for (const a of ['x', 'y', 'z'] as Axis[])
        expect(centre[a]).toBeCloseTo(p.min[a] + p.size[a] / 2, 3);
    }
  });

  it('ST02_AC1 every part of the default build is drawn in its min and size (clipped braces stay inside)', () => {
    expect(wall.length).toBeGreaterThan(0);
    for (const p of wall) {
      const box = boxOf(draw(p));
      if (p.cuts.length === 0) expectBoxEquals(box, p);
      else expectBoxEquals(boxOf(draw({ ...p, cuts: [] })), p);
    }
  });

  it.each([
    ['brace-z', 'Z'],
    ['turned-x', 'X'],
    ['turned-y', 'Y'],
  ])(
    'ST02_AC2 the part turned about %s is drawn with its corners where a hand calculation puts them (%s)',
    (id) => {
      const p = part(id);
      expectSameCorners(drawnCorners(draw(p)), expectedCorners(p, partOutline(p)));
    },
  );

  it('ST02_AC2 turning one way about Y, X toward Z, is the negative angle in three.js', () => {
    // run 4, rise 3 = 36.87° from X toward Z: the u edge's far end must sit on the +Z side.
    const p = part('turned-y');
    const corners = drawnCorners(draw(p));
    const centreX = p.min.x + p.size.x / 2;
    const farX = corners.filter((c) => c.x > centreX + 4.9 && c.y > p.min.y + p.thickness / 2);
    expect(farX.length).toBeGreaterThan(0);
    expect(farX.some((c) => c.z > p.min.z + p.size.z / 2)).toBe(true);
  });

  it('ST02_AC2 a turn the other way (negative rise) leans the other way', () => {
    const p = part('turned-x');
    expect(p.rotation!.rise).toBeLessThan(0);
    const flipped = { ...p, rotation: { run: p.rotation!.run, rise: -p.rotation!.rise } };
    const a = drawnCorners(draw(p));
    const b = drawnCorners(draw(flipped));
    expect(b.some((c) => a.every((o) => o.distanceTo(c) > 0.1))).toBe(true);
  });
});

describe('ST-02 generic parts viewer: clipped corners', () => {
  const brace = part('brace-z');

  it('ST02_AC3 a full-width clip at each end gives an angled end, not the blank corners', () => {
    const outline = partOutline(brace);
    const [a, b] = [brace.length / 2, brace.width / 2];
    expect(outline).toHaveLength(4);
    const has = ([u, v]: [number, number]) =>
      outline.some(([ou, ov]) => Math.hypot(ou - u, ov - v) < EPS);
    // The clip lines run from the blank's long points to du in from the far corners.
    expect(
      [
        [-a, -b],
        [a - 2.625, -b],
        [a, b],
        [-a + 2.625, b],
      ].every((c) => has(c as [number, number])),
    ).toBe(true);
    // The blank's top-left and bottom-right corners are gone.
    expect(has([-a, b])).toBe(false);
    expect(has([a, -b])).toBe(false);
  });

  it('ST02_AC3 a clip that does not span the face cuts one corner and keeps the other three', () => {
    const square = part('square');
    const clipped: Part = {
      ...square,
      cuts: [{ kind: 'clip', corner: 'u-min-v-min', du: 2, dv: 1, angleText: '63.4°' }],
    };
    const outline = partOutline(clipped); // 10 × 4 about its centre
    expect(outline).toHaveLength(5);
    const has = ([u, v]: [number, number]) =>
      outline.some(([ou, ov]) => Math.hypot(ou - u, ov - v) < EPS);
    expect(has([-3, -2])).toBe(true); // 2 along the long edge
    expect(has([-5, -1])).toBe(true); // 1 up the short edge
    expect(has([-5, -2])).toBe(false); // the blank corner
    expect(has([5, 2])).toBe(true);
  });

  it('ST02_AC3 a hole goes through the drawn part (MV-D3)', () => {
    const square = part('square');
    const withHole: Part = { ...square, cuts: [{ kind: 'hole', u: 5, v: 2, diameter: 1 }] };
    expect(partOutline(withHole)).toHaveLength(4);
    const corners = (p: Part) => { let n = 0; draw(p).traverse((o) => { n += (o as THREE.Mesh).geometry?.getAttribute('position').count ?? 0; }); return n; };
    expect(corners(withHole)).toBeGreaterThan(corners(square));
    expectBoxEquals(boxOf(draw(withHole)), square);
  });
});

describe('ST-02 generic parts viewer: look and arrival', () => {
  const hex = (m: THREE.Material) => (m as THREE.MeshStandardMaterial).color.getHex();

  it('ST02_AC4 each appearance has its own look, by the approved rules (MV-D9)', () => {
    const lumber = hex(bodyMaterial(look, 'lumber'));
    expect(hex(bodyMaterial(look, 'lumber-treated'))).not.toBe(lumber);
    expect(hex(bodyMaterial(look, 'lumber-treated'))).toBeLessThan(0xffffff);
    expect(hex(bodyMaterial(look, 'sheet'))).not.toBe(lumber);
    expect(hex(bodyMaterial(look, 'reference-body'))).toBe(0x3a3b3f); // charcoal
    expect(hex(bodyMaterial(look, 'reference-accent'))).toBe(0xf47a3c); // orange
    expect(hex(bodyMaterial(look, 'container'))).toBe(0x232325); // --blade (CR-12)
  });

  it('ST02_AC4 an appearance the viewer does not know is drawn as lumber', () => {
    expect(bodyMaterial(look, 'gold-plated')).toBe(bodyMaterial(look, 'lumber'));
    const odd = { ...part('square'), appearance: 'gold-plated' } as unknown as Part;
    expect(() => draw(odd)).not.toThrow();
  });

  it('ST02_AC4 a container is a body under an orange lid, from its hints (look: CR-12)', () => {
    const crate = part('crate');
    const meshes: THREE.Mesh[] = [];
    draw(crate).traverse((o) => {
      if (o instanceof THREE.Mesh) meshes.push(o);
    });
    const colours = new Set(meshes.map((m) => hex(m.material as THREE.Material)));
    expect(colours.has(0x232325) && colours.has(0xf47a3c)).toBe(true);
    const hints = crate.containerHints!;
    // The body narrows by the rim on each side and ends at the lip; the lid starts there.
    const bodyBox = new THREE.Box3().setFromObject(meshes.find((m) => m.name === 'body')!, true);
    expect(bodyBox.max.x - bodyBox.min.x).toBeCloseTo(crate.size.x - 2 * hints.rim, 3);
    expect(bodyBox.max.y - bodyBox.min.y).toBeCloseTo(hints.lipHeight, 3);
    const skirtBox = new THREE.Box3().setFromObject(meshes.find((m) => m.name === 'lid-skirt')!, true);
    expect(skirtBox.min.y - bodyBox.min.y).toBeCloseTo(hints.lipHeight, 3);
  });

  it('ST02_AC4 hints that do not fit the container draw it as a plain block, never broken geometry', () => {
    const crate = part('crate');
    const tooWide = { ...crate, containerHints: { ...crate.containerHints!, rim: 6 } }; // 9 wide, 12 of rim
    const tooTall = { ...crate, containerHints: { ...crate.containerHints!, lipHeight: 9 } }; // 8 tall
    for (const odd of [tooWide, tooTall]) expectBoxEquals(boxOf(draw(odd)), crate);
  });

  it('ST02_AC4 each arrival style maps to its own motion; an unknown one drops', () => {
    const base = part('square');
    expect(motionFor({ ...base, assemble: 'grow' })).toBe('grow');
    expect(motionFor({ ...base, assemble: 'drop' })).toBe('drop');
    expect(motionFor({ ...base, assemble: 'slide-in' })).toBe('slide-in');
    expect(motionFor({ ...base, assemble: 'spin' } as unknown as Part)).toBe('drop');
  });

  it('ST02_AC4 a turned part that should grow drops instead, so it is never skewed', () => {
    const brace = part('brace-z');
    expect(brace.assemble).toBe('grow');
    expect(motionFor(brace)).toBe('drop');
    expect(motionFor({ ...brace, assemble: 'slide-in' })).toBe('slide-in');
  });
});
