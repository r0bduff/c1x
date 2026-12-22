// EP-Drawings/ST-01: the flat drawing's shapes, measured without a screen. Numbers come from the epic's golden cases
// (loaded, never copied) and the recorded answers in src/testing/fixtures.
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';
import golden from '../../../../docs/requirements/EP-Drawings/golden-cases.json';
import oneByOne from '../../testing/fixtures/tote-wall-1x1.json';
import threeByFour from '../../testing/fixtures/tote-wall-3x4.json';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import onTheWall from '../../testing/fixtures/tote-wall-on-the-wall.json';
import plan from '../../testing/fixtures/tote-wall-plan.json';
import type { ConfigureResponse, Part, PlanView } from '../api/models';
import { buildPart, createLook } from '../viewer/part-shapes';
import { Drawing, MARGIN, layoutDrawing } from './drawing-layout';
import { PlanDrawing } from './plan-drawing';

const answer = (json: unknown) => json as unknown as ConfigureResponse;
const fixtures = { 'TW-GC-02': answer(oneByOne), 'TW-GC-01': answer(defaultWall), 'TW-GC-03': answer(threeByFour), 'TW-GC-13': answer(onTheWall) };

/** The golden case's own view declaration, with the title the plan's recorded `views` gives it. */
function viewOf(id: string): PlanView {
  const { view } = golden.cases.find((c) => c.id === id)!;
  const title = (plan.views as PlanView[]).find((v) => v.id === view.id)!.title;
  return { ...view, title } as PlanView;
}

const front = viewOf('DR-GC-01');
const draw = (r: ConfigureResponse, width = 1200, view = front) => layoutDrawing(r.parts, view, r.extent, width)!;
const paints = (d: Drawing) => (paint: string) => d.shapes.filter((s) => (paint === 'lumber' ? s.paint !== 'reference' : s.paint === paint));

/** The shape's corners back in inches from the floor's left edge, as { x0, x1, y0, y1 } in world coordinates. */
function worldBox(d: Drawing, r: ConfigureResponse, points: [number, number][]) {
  const xs = points.map(([x]) => r.extent!.min.x + (x - d.left) / d.scale);
  const ys = points.map(([, y]) => (d.floor - y) / d.scale);
  return { x0: Math.min(...xs), x1: Math.max(...xs), y0: Math.min(...ys), y1: Math.max(...ys) };
}

/** A made-up board with no plan behind it: thickness along z, so it is seen face-on from the front. */
function board(id: string, min: { x: number; y: number; z: number }, size: { x: number; y: number; z: number }): Part {
  return {
    id,
    partNumber: id,
    name: id,
    role: 'cut',
    stock: 'any',
    length: size.x,
    width: size.y,
    thickness: size.z,
    min,
    orientation: { x: 'length', y: 'width', z: 'thickness' },
    rotation: null,
    cuts: [],
    appearance: 'lumber',
    assemble: 'drop',
    shape: 'box',
    step: 1,
    group: null,
    containerHints: null,
    size,
    faceAxes: { u: 'x', v: 'y' },
    lengthText: '',
    widthText: '',
    thicknessText: '',
  };
}

describe('ST-01 the flat drawing from the parts', () => {
  it('ST01_AC1 the default build: 56 lumber shapes, 20 dashed outlines, 91.5 by 84.5 in', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-01')!.expected;
    const d = draw(fixtures['TW-GC-01']);
    const of = paints(d);
    expect(of('lumber')).toHaveLength(c.lumberShapes!);
    expect(of('reference')).toHaveLength(c.referenceOutlines!);
    expect(d.shapes).toHaveLength(c.lumberShapes! + c.referenceOutlines!);

    const lumber = worldBox(d, fixtures['TW-GC-01'], of('lumber').flatMap((s) => s.points));
    const { width, height, tolerance } = c.lumberSpan!;
    expect(Math.abs(lumber.x1 - lumber.x0 - width)).toBeLessThanOrEqual(tolerance);
    expect(Math.abs(lumber.y1 - lumber.y0 - height)).toBeLessThanOrEqual(tolerance);
  });

  it('ST01_AC2 rail R-01 seen from the front is 1 1/2 in wide and 1 11/16 in tall', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-01')!.expected.railEndSeenFromFront!;
    const r = fixtures['TW-GC-01'];
    const d = draw(r);
    const rail = r.parts.find((p) => p.partNumber === c.partNumber)!;
    const box = worldBox(d, r, d.shapes.find((s) => s.id === rail.id)!.points);
    expect(box.x1 - box.x0).toBeCloseTo(c.width, 4);
    expect(box.y1 - box.y0).toBeCloseTo(c.height, 4);
  });

  it('ST01_AC3 a view facing back, left or right draws nothing', () => {
    for (const direction of ['back', 'left', 'right'] as const) {
      const r = fixtures['TW-GC-01'];
      expect(layoutDrawing(r.parts, { ...front, direction }, r.extent, 343)).toBeNull();
    }
  });

  it('ST01_AC5 a nearer part paints after a farther one, whatever order the parts come in', () => {
    const far = board('far', { x: 0, y: 0, z: 0 }, { x: 10, y: 10, z: 2 });
    const near = board('near', { x: 5, y: 5, z: 2 }, { x: 10, y: 10, z: 2 });
    const extent = { min: { x: 0, y: 0, z: 0 }, size: { x: 15, y: 15, z: 4 }, widthText: '', heightText: '', depthText: '' };
    const a = layoutDrawing([far, near], front, extent, 343)!;
    const b = layoutDrawing([near, far], front, extent, 343)!;
    expect(a.shapes.map((s) => s.id)).toEqual(['far', 'near']);
    expect(b).toEqual(a);
  });

  it('ST01_AC5 reference outlines paint last, whatever their depth', () => {
    const r = fixtures['TW-GC-01'];
    const ids = draw(r).shapes.map((s) => s.paint === 'reference');
    expect(ids.indexOf(true)).toBe(ids.filter((x) => !x).length);
    expect(ids.slice(ids.indexOf(true)).every(Boolean)).toBe(true);
  });

  it('ST01_AC6 with showReference off no outline is drawn', () => {
    const d = draw(fixtures['TW-GC-01'], 1200, { ...front, showReference: false });
    expect(d.shapes.filter((s) => s.paint === 'reference')).toHaveLength(0);
    expect(d.shapes).toHaveLength(56);
  });

  it('ST01_AC6 the on-the-wall build (DR-GC-03) has 54 lumber shapes and 20 outlines', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-03')!.expected;
    const of = paints(draw(fixtures['TW-GC-13'], 1200, viewOf('DR-GC-03')));
    expect(of('lumber')).toHaveLength(c.lumberShapes!);
    expect(of('reference')).toHaveLength(c.referenceOutlines!);
  });

  it('DF004_AC3 the smallest build (DR-GC-02) has 11 lumber shapes, 1 outline and the corrected 24.0245 by 20.5 in span', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-02')!.expected;
    const d = draw(fixtures['TW-GC-02'], 343, viewOf('DR-GC-02'));
    const of = paints(d);
    expect([of('lumber').length, of('reference').length]).toEqual([c.lumberShapes, c.referenceOutlines]);
    const lumber = worldBox(d, fixtures['TW-GC-02'], of('lumber').flatMap((s) => s.points));
    const { width, height, tolerance } = c.lumberSpan!;
    expect(Math.abs(lumber.x1 - lumber.x0 - width)).toBeLessThanOrEqual(tolerance);
    expect(Math.abs(lumber.y1 - lumber.y0 - height)).toBeLessThanOrEqual(tolerance);
  });

  it('ST01_AC8 the width is the width given, and inches are the same size across and up', () => {
    const r = fixtures['TW-GC-01'];
    const c = golden.cases.find((g) => g.id === 'DR-GC-01')!.expected.lumberSpan!;
    for (const width of [343, 1200]) {
      const d = draw(r, width);
      expect(d.width).toBe(width);
      const lumber = paints(d)('lumber').flatMap((s) => s.points);
      const [w, h] = [Math.max(...lumber.map(([x]) => x)) - Math.min(...lumber.map(([x]) => x)), Math.max(...lumber.map(([, y]) => y)) - Math.min(...lumber.map(([, y]) => y))];
      expect(w / h).toBeCloseTo(c.width / c.height, 2);
      expect(w).toBeCloseTo(width - MARGIN.left - MARGIN.right, 0);
    }
  });

  it('ST01_AC8 the same parts and width always give the same drawing', () => {
    const r = fixtures['TW-GC-01'];
    expect(draw(r, 343)).toEqual(draw(r, 343));
  });

  it('ST01_AC10 no parts, no extent, or a width the margins fill: nothing to draw', () => {
    const r = fixtures['TW-GC-01'];
    expect(layoutDrawing([], front, r.extent, 343)).toBeNull();
    expect(layoutDrawing(r.parts, front, null, 343)).toBeNull();
    expect(layoutDrawing(r.parts, front, r.extent, MARGIN.left + MARGIN.right)).toBeNull();
  });

  it('ST01_AC11 a made-up plan with two parts and one view draws', () => {
    const parts = [board('a', { x: 0, y: 0, z: 0 }, { x: 4, y: 2, z: 1 }), board('b', { x: 4, y: 0, z: 0 }, { x: 4, y: 2, z: 1 })];
    const extent = { min: { x: 0, y: 0, z: 0 }, size: { x: 8, y: 2, z: 1 }, widthText: '8"', heightText: '2"', depthText: '1"' };
    const d = layoutDrawing(parts, { id: 'v', title: 'V', direction: 'front', showReference: true, heightMarks: null }, extent, 343)!;
    expect(d.shapes.map((s) => s.id)).toEqual(['a', 'b']);
    expect(d.height).toBe(MARGIN.top + 2 * d.scale + MARGIN.bottom);
  });

  it('ST01_AC11 treated lumber and sheet keep their own paint', () => {
    const treated = { ...board('a-treated', { x: 0, y: 0, z: 0 }, { x: 4, y: 2, z: 1 }), appearance: 'lumber-treated' as const };
    const sheet = { ...board('b-sheet', { x: 4, y: 0, z: 0 }, { x: 4, y: 2, z: 1 }), appearance: 'sheet' as const };
    const extent = { min: { x: 0, y: 0, z: 0 }, size: { x: 8, y: 2, z: 1 }, widthText: '', heightText: '', depthText: '' };
    const d = layoutDrawing([treated, sheet], front, extent, 343)!;
    expect(d.shapes.map((s) => s.paint)).toEqual(['lumber-treated', 'sheet']);
  });

  it('CR36_Req6 a tilted part notes its slope in degrees, however its run and rise are scaled', () => {
    const extent = { min: { x: 0, y: 0, z: 0 }, size: { x: 4, y: 2, z: 1 }, widthText: '', heightText: '', depthText: '' };
    const flat = board('a', { x: 0, y: 0, z: 0 }, { x: 4, y: 2, z: 1 });
    const notes = (run: number, rise: number) =>
      layoutDrawing([{ ...flat, rotation: { run, rise, about: 'length' } }], front, extent, 343)!.slopeNotes;
    expect(notes(4, 3)).toEqual(['a — Slope 36.9° about length']);
    expect(notes(0.8, -0.6)).toEqual(['a — Slope 36.9° about length']);
    expect(layoutDrawing([flat], front, extent, 343)!.slopeNotes).toEqual([]);
  });

  // The drawing and the 3D model must agree (EP-Drawings anti-goal): every cut part's drawn outline covers the same
  // x and y range as the model's own mesh for it, including the turned and clipped parts.
  it('ST01_AC1 every cut part covers the same ground in the drawing as in the 3D model', () => {
    const r = fixtures['TW-GC-01'];
    const d = draw(r);
    expect(r.parts.some((p) => p.rotation)).toBe(true); // the braces are turned: the check below covers them
    const look = createLook();
    for (const part of r.parts.filter((p) => p.role === 'cut')) {
      const model = new THREE.Box3().setFromObject(buildPart(part, look), true);
      const drawn = worldBox(d, r, d.shapes.find((s) => s.id === part.id)!.points);
      const where = `${part.partNumber} ${part.id}`;
      expect({ where, v: drawn.x0 }).toEqual({ where, v: expect.closeTo(model.min.x, 4) });
      expect({ where, v: drawn.x1 }).toEqual({ where, v: expect.closeTo(model.max.x, 4) });
      expect({ where, v: drawn.y0 }).toEqual({ where, v: expect.closeTo(model.min.y, 4) });
      expect({ where, v: drawn.y1 }).toEqual({ where, v: expect.closeTo(model.max.y, 4) });
    }
    look.dispose();
  });
});

describe('DF-004 fractions in the drawing labels', () => {
  const labelsOf = (id: 'DR-GC-01' | 'DR-GC-02', r: ConfigureResponse) =>
    layoutDrawing(r.parts, viewOf(id), r.extent, 343, { summary: r.summary, checks: r.checks })!.dimensions.flatMap((d) => (d.label ? [d.label] : []));

  it('DF004_AC1 every label on DR-GC-01 and DR-GC-02 with a fraction draws its parts, and plain ones stay text', () => {
    for (const [id, r] of [['DR-GC-01', fixtures['TW-GC-01']], ['DR-GC-02', fixtures['TW-GC-02']]] as const) {
      const expected = golden.cases.find((g) => g.id === id)!.expected.labels!;
      const labels = labelsOf(id, r);
      for (const text of [expected.width!, expected.height!, ...(expected.marks ?? [])]) {
        const l = labels.find((x) => x.text === text || x.text === `${text} in`)!;
        expect(l, text).toBeDefined();
        expect(l.frac !== null).toBe(/\d+\/\d+"/.test(text));
      }
    }
    const mark = labelsOf('DR-GC-02', fixtures['TW-GC-02']).find((l) => l.text === '15 7/8"')!;
    expect(mark.frac).toEqual({ before: '15', gap: ' ', num: '7', den: '8', after: '' });
  });

  it('DF004_AC1 the component draws the fraction as raised and lowered tspans, with the API text as the name', () => {
    const fixture = TestBed.createComponent(PlanDrawing);
    const r = fixtures['TW-GC-02'];
    fixture.componentRef.setInput('parts', r.parts);
    fixture.componentRef.setInput('extent', r.extent);
    fixture.componentRef.setInput('view', viewOf('DR-GC-02'));
    fixture.componentRef.setInput('summary', r.summary);
    fixture.componentRef.setInput('width', 343);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect([...el.querySelectorAll('text')].some((t) => t.textContent === '15 7/8"')).toBe(true);
    expect(el.querySelectorAll('tspan.n').length).toBeGreaterThanOrEqual(4);
    expect(el.querySelector('svg')!.getAttribute('aria-label')).toContain('15 7/8"');
  });
});

describe('ST-01 the drawing component', () => {
  function render(r: ConfigureResponse | null, width = 343, view = front) {
    const fixture = TestBed.createComponent(PlanDrawing);
    fixture.componentRef.setInput('parts', r?.parts ?? []);
    fixture.componentRef.setInput('extent', r?.extent ?? null);
    fixture.componentRef.setInput('view', view);
    fixture.componentRef.setInput('width', width);
    fixture.detectChanges();
    return fixture;
  }
  const shapes = (el: HTMLElement) => [...el.querySelectorAll('polygon')].map((p) => p.getAttribute('points'));

  it('ST01_AC4 a new build replaces the old one: none of the first build is left', () => {
    const fixture = render(fixtures['TW-GC-01']);
    const el = fixture.nativeElement as HTMLElement;
    expect(shapes(el)).toHaveLength(76);

    fixture.componentRef.setInput('parts', fixtures['TW-GC-03'].parts);
    fixture.componentRef.setInput('extent', fixtures['TW-GC-03'].extent);
    fixture.detectChanges();
    expect(shapes(el)).toEqual(draw(fixtures['TW-GC-03'], 343).shapes.map((s) => s.points.join(' ')));
    expect(shapes(el)).toHaveLength(49);
  });

  it('ST01_AC8 it redraws when the width changes, and the svg is exactly that wide', () => {
    const fixture = render(fixtures['TW-GC-01'], 343);
    const svg = () => (fixture.nativeElement as HTMLElement).querySelector('svg')!;
    expect(svg().getAttribute('width')).toBe('343');
    const before = shapes(fixture.nativeElement);
    fixture.componentRef.setInput('width', 1200);
    fixture.detectChanges();
    expect(svg().getAttribute('width')).toBe('1200');
    expect(svg().getAttribute('viewBox')).toBe(`0 0 1200 ${draw(fixtures['TW-GC-01'], 1200).height}`);
    expect(shapes(fixture.nativeElement)).not.toEqual(before);
  });

  it('ST01_AC9 it is one image named for its view and sizes, with nothing focusable inside', () => {
    const el = render(fixtures['TW-GC-01']).nativeElement as HTMLElement;
    const svg = el.querySelector('svg')!;
    expect(svg.getAttribute('role')).toBe('img');
    expect(svg.getAttribute('aria-label')).toBe('Front elevation, 91 1/2" wide by 84 1/2" tall');
    expect(svg.querySelectorAll('a, button, [tabindex]')).toHaveLength(0);
  });

  it('ST01_AC10 with no parts it says so and draws no shape', () => {
    const el = render(null).nativeElement as HTMLElement;
    expect(el.textContent).toContain('Nothing to draw yet.');
    expect(el.querySelectorAll('polygon, svg')).toHaveLength(0);
  });

  it('ST01_AC3 a view facing back draws no figure and no message', () => {
    const el = render(fixtures['TW-GC-01'], 343, { ...front, direction: 'back' }).nativeElement as HTMLElement;
    expect(el.textContent!.trim()).toBe('');
    expect(el.querySelector('svg')).toBeNull();
  });
});
