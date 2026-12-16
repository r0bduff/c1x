// EP-Drawings/ST-02: the sizes, rail heights and limit lines written on the drawing, measured without a screen.
// Numbers come from the epic's golden cases (loaded, never copied) and the recorded answers in src/testing/fixtures.
import { TestBed } from '@angular/core/testing';
import golden from '../../../../docs/requirements/EP-Drawings/golden-cases.json';
import oneByOne from '../../testing/fixtures/tote-wall-1x1.json';
import fiveByFive from '../../testing/fixtures/tote-wall-5x5.json';
import threeByFour from '../../testing/fixtures/tote-wall-3x4.json';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import plan from '../../testing/fixtures/tote-wall-plan.json';
import type { Check, ConfigureResponse, PlanView } from '../api/models';
import { Dimension, Drawing, Label, layoutDrawing } from './drawing-layout';
import { PlanDrawing } from './plan-drawing';

const answer = (json: unknown) => json as unknown as ConfigureResponse;
const fixtures = { 'TW-GC-01': answer(defaultWall), 'TW-GC-02': answer(oneByOne), 'TW-GC-03': answer(threeByFour), wide: answer(fiveByFive) };

function viewOf(id: string): PlanView {
  const { view } = golden.cases.find((c) => c.id === id)!;
  return { ...view, title: (plan.views as PlanView[]).find((v) => v.id === view.id)!.title } as PlanView;
}
const front = viewOf('DR-GC-01');

/** A passing or failing check that carries a size limit, as the engine sends it (EP-Plan-Engine CR-16). */
const limitCheck = (axis: 'x' | 'y', value: number, status: Check['status'], label = axis === 'y' ? 'Max height' : 'Max width'): Check => ({
  code: 'LIMIT',
  status,
  title: label,
  detail: null,
  inputKey: null,
  view: 'front',
  limit: { axis, value, valueText: `${value}"`, label },
  values: {},
  fix: null,
});

const draw = (r: ConfigureResponse, width = 343, view = front, checks: Check[] = r.checks) =>
  layoutDrawing(r.parts, view, r.extent, width, { summary: r.summary, checks })!;
const labels = (d: Drawing, ...kinds: Dimension['kind'][]) =>
  d.dimensions.filter((x) => kinds.includes(x.kind)).flatMap((x) => (x.label ? [x.label] : []));
const texts = (d: Drawing, ...kinds: Dimension['kind'][]) => labels(d, ...kinds).map((l) => l.text);

/** The box a label's text takes up on screen: 12 px tall, 7.2 px a letter. */
function box(l: Label) {
  const [w, h] = [l.text.length * 7.2, 12];
  return l.turned ? { x0: l.x - h / 2, x1: l.x + h / 2, y0: l.y - w / 2, y1: l.y + w / 2 } : { x0: l.x - w / 2, x1: l.x + w / 2, y0: l.y - h / 2, y1: l.y + h / 2 };
}
const meet = (a: ReturnType<typeof box>, b: ReturnType<typeof box>) => a.x0 < b.x1 && b.x0 < a.x1 && a.y0 < b.y1 && b.y0 < a.y1;

describe('ST-02 sizes and rail heights', () => {
  it('ST02_AC1 the default build: 91 1/2 under, 84 1/2 on the right, five rail heights bottom to top', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-01')!.expected.labels!;
    const d = draw(fixtures['TW-GC-01']);
    expect(texts(d, 'size')).toEqual([c.width, c.height]);
    expect(texts(d, 'mark')).toEqual(c.marks);
  });

  it('ST02_AC2 a different build shows its own sizes and none from the old one', () => {
    const r = fixtures['TW-GC-03'];
    const d = draw(r);
    expect(texts(d, 'size')).toEqual([r.extent!.widthText, r.extent!.heightText]);
    expect(texts(d, 'size')).not.toContain('91 1/2"');
    expect(texts(d, 'mark')).toHaveLength(4);
    expect(texts(d, 'mark')).not.toContain('79 7/8"');
  });

  it('ST02_AC3 the smallest build: 24, 20 1/2 and one mark 15 7/8', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-02')!.expected.labels!;
    const d = draw(fixtures['TW-GC-02'], 343, viewOf('DR-GC-02'));
    expect(texts(d, 'size')).toEqual([c.width, c.height]);
    expect(texts(d, 'mark')).toEqual(c.marks);
  });

  it('ST02_AC4 each mark sits at its table value above the floor, within 0.01 in', () => {
    for (const width of [343, 1200]) {
      const d = draw(fixtures['TW-GC-01'], width);
      const ys = d.dimensions.filter((x) => x.kind === 'mark').map((x) => (d.floor - x.lines[0][1]) / d.scale);
      ys.forEach((y, i) => expect(Math.abs(y - [15.875, 31.875, 47.875, 63.875, 79.875][i])).toBeLessThan(0.01));
    }
  });

  it('ST02_AC5 a view with no height marks has none; a mark with no text loses its label and no other moves', () => {
    const r = fixtures['TW-GC-01'];
    expect(draw(r, 343, { ...front, heightMarks: null }).dimensions.filter((x) => x.kind === 'mark')).toHaveLength(0);
    expect(draw(r, 343, { ...front, heightMarks: { table: 'noSuchTable', column: 'Rail top' } }).dimensions.filter((x) => x.kind === 'mark')).toHaveLength(0);

    const table = r.summary.find((s) => s.kind === 'table' && s.key === 'railHeights')!;
    const blanked = structuredClone(table);
    if (blanked.kind !== 'table') throw new Error('not a table');
    const cell = blanked.rows[2][1];
    if (cell.kind !== 'number') throw new Error('not a number');
    cell.text = '';
    const before = draw(r);
    const after = layoutDrawing(r.parts, front, r.extent, 343, { summary: r.summary.map((s) => (s === table ? blanked : s)), checks: r.checks })!;
    const marks = (d: Drawing) => d.dimensions.filter((x) => x.kind === 'mark');
    expect(marks(after)).toHaveLength(5);
    expect(marks(after).map((m) => m.label?.text)).toEqual(['15 7/8"', '31 7/8"', undefined, '63 7/8"', '79 7/8"']);
    expect(marks(after).map((m) => m.label?.y)).toEqual(marks(before).map((m, i) => (i === 2 ? undefined : m.label?.y)));
  });

  it('ST02_AC5 a size the API left blank has no label (nothing is guessed); one with no unit gets " in"', () => {
    const r = fixtures['TW-GC-01'];
    const blank = { ...r.extent!, widthText: '' };
    expect(texts(layoutDrawing(r.parts, front, blank, 343, { summary: [], checks: [] })!, 'size')).toEqual(['84 1/2"']);
    const bare = { ...r.extent!, widthText: '91.5' };
    expect(texts(layoutDrawing(r.parts, front, bare, 343, { summary: [], checks: [] })!, 'size')[0]).toBe('91.5 in');
  });

  it('ST02_AC6 each label sits on a paper-coloured gap, except the marks, which sit beside their tick', () => {
    const d = draw(fixtures['TW-GC-01']);
    expect(labels(d, 'size').every((l) => l.gap !== null)).toBe(true);
    expect(labels(d, 'mark').every((l) => l.gap === null)).toBe(true);
    // 45° ticks: the two end ticks of a size line have equal run and rise.
    const [, tickA] = d.dimensions[0].lines;
    expect(Math.abs(tickA[2] - tickA[0])).toBe(Math.abs(tickA[3] - tickA[1]));
  });

  it('ST02_AC7 at 343 px no label overlaps another, leaves the drawing or touches a part (default, smallest, widest)', () => {
    const cases: [ConfigureResponse, PlanView][] = [
      [fixtures['TW-GC-01'], front],
      [fixtures['TW-GC-02'], viewOf('DR-GC-02')],
      [fixtures.wide, front],
    ];
    for (const [r, view] of cases) {
      const d = draw(r, 343, view);
      const boxes = labels(d, 'size', 'mark').map(box);
      boxes.forEach((b, i) => {
        expect(b.x0).toBeGreaterThanOrEqual(0);
        expect(b.y0).toBeGreaterThanOrEqual(0);
        expect(b.x1).toBeLessThanOrEqual(d.width);
        expect(b.y1).toBeLessThanOrEqual(d.height);
        boxes.slice(i + 1).forEach((o) => expect(meet(b, o)).toBe(false));
        for (const s of d.shapes) {
          const xs = s.points.map((p) => p[0]);
          const ys = s.points.map((p) => p[1]);
          expect(meet(b, { x0: Math.min(...xs), x1: Math.max(...xs), y0: Math.min(...ys), y1: Math.max(...ys) })).toBe(false);
        }
      });
    }
  });

  it('ST02_AC7 no size or mark line touches a part either', () => {
    const d = draw(fixtures['TW-GC-01']);
    const parts = d.shapes.flatMap((s) => s.points);
    const [minX, maxX] = [Math.min(...parts.map((p) => p[0])), Math.max(...parts.map((p) => p[0]))];
    const [, , widthRight] = d.dimensions[0].lines[0];
    expect(widthRight).toBeLessThanOrEqual(maxX + 0.001);
    expect(d.dimensions[0].lines[0][1]).toBeGreaterThan(Math.max(...parts.map((p) => p[1])));
    expect(d.dimensions[1].lines[0][0]).toBeGreaterThan(maxX);
    d.dimensions.filter((x) => x.kind === 'mark').forEach((m) => expect(Math.max(...m.lines[0].filter((_, i) => i % 2 === 0))).toBeLessThan(minX));
  });
});

describe('ST-02 limit lines', () => {
  const tall = draw(fixtures['TW-GC-01'], 343, front, [limitCheck('y', 72, 'warn')]);

  it('ST02_AC10 a failing max height: dashed red line at 72 in, "over" in its words, the whole build still inside', () => {
    const c = golden.cases.find((g) => g.id === 'DR-GC-04')!.expected.limitLine!;
    const line = tall.dimensions.find((x) => x.kind === 'over')!;
    expect(c.colour).toBe('cut-red');
    expect(Math.abs((tall.floor - line.lines[0][1]) / tall.scale - c.at)).toBeLessThan(0.01);
    expect(line.label!.text).toBe('Max height 72" over');
    const ys = tall.shapes.flatMap((s) => s.points.map((p) => p[1]));
    expect(Math.min(...ys)).toBeGreaterThanOrEqual(0);
    expect(Math.max(...ys)).toBeLessThanOrEqual(tall.height);
    expect(texts(tall, 'size')).toContain('84 1/2"');
  });

  it('ST02_AC10 a passing limit: graphite line, no "over"; the drawing grows to hold a limit above the build', () => {
    const d = draw(fixtures['TW-GC-01'], 343, front, [limitCheck('y', 96, 'ok')]);
    const line = d.dimensions.find((x) => x.kind === 'limit')!;
    expect(d.dimensions.some((x) => x.kind === 'over')).toBe(false);
    expect(line.label!.text).toBe('Max height 96"');
    expect(line.lines[0][1]).toBeGreaterThanOrEqual(0);
    expect(Math.abs((d.floor - line.lines[0][1]) / d.scale - 96)).toBeLessThan(0.01);
    expect(d.height).toBeGreaterThan(draw(fixtures['TW-GC-01'], 343, front, []).height);
  });

  it('ST02_AC11 no limit, no line; a width limit of 72 is a vertical line 72 in from the left edge; a z limit draws nothing', () => {
    const r = fixtures['TW-GC-01'];
    expect(draw(r, 343, front, [])).toMatchObject({ dimensions: expect.not.arrayContaining([expect.objectContaining({ kind: 'limit' })]) });
    const d = draw(r, 343, front, [limitCheck('x', 72, 'ok')]);
    const line = d.dimensions.find((x) => x.kind === 'limit')!;
    const [x1, , x2] = line.lines[0];
    expect(x1).toBe(x2);
    // 72 in in the world's own x (the engine's limit); the build's left edge is a hair under 0 (the turned brace pokes out).
    expect(r.extent!.min.x + (x1 - d.left) / d.scale).toBeCloseTo(72, 4);
    const zLimit = { ...limitCheck('y', 72, 'ok'), limit: { axis: 'z' as const, value: 72, valueText: '72"', label: 'Max depth' } };
    expect(draw(r, 343, front, [zLimit]).dimensions).toHaveLength(7);
  });

  it('ST02_AC11 a width limit beyond the build widens the drawing so build and line both show', () => {
    const r = fixtures['TW-GC-01'];
    const d = draw(r, 343, front, [limitCheck('x', 120, 'warn')]);
    const x = d.dimensions.find((v) => v.kind === 'over')!.lines[0][0];
    expect(x).toBeLessThanOrEqual(d.right);
    expect(Math.max(...d.shapes.flatMap((s) => s.points.map((p) => p[0])))).toBeLessThan(x);
  });
});

describe('ST-02 the drawing component', () => {
  function render(r: ConfigureResponse, checks: Check[] = []) {
    const fixture = TestBed.createComponent(PlanDrawing);
    fixture.componentRef.setInput('parts', r.parts);
    fixture.componentRef.setInput('extent', r.extent);
    fixture.componentRef.setInput('summary', r.summary);
    fixture.componentRef.setInput('checks', checks);
    fixture.componentRef.setInput('view', front);
    fixture.componentRef.setInput('width', 343);
    fixture.detectChanges();
    return fixture;
  }
  const words = (el: HTMLElement) => [...el.querySelectorAll('text')].map((t) => t.textContent!.trim());

  it('ST02_AC8 a new build replaces every label; none of the old build is left', () => {
    const fixture = render(fixtures['TW-GC-01']);
    const el = fixture.nativeElement as HTMLElement;
    expect(words(el)).toEqual(['91 1/2"', '84 1/2"', '15 7/8"', '31 7/8"', '47 7/8"', '63 7/8"', '79 7/8"']);

    const r = fixtures['TW-GC-03'];
    fixture.componentRef.setInput('parts', r.parts);
    fixture.componentRef.setInput('extent', r.extent);
    fixture.componentRef.setInput('summary', r.summary);
    fixture.detectChanges();
    expect(words(el)).toEqual(texts(draw(r), 'size', 'mark'));
    expect(words(el)).not.toContain('91 1/2"');
  });

  it('ST02_AC9 the image name carries the sizes and the rail heights, and no label can be focused', () => {
    const svg = (render(fixtures['TW-GC-01']).nativeElement as HTMLElement).querySelector('svg')!;
    expect(svg.getAttribute('aria-label')).toBe('Front elevation, 91 1/2" wide by 84 1/2" tall, rail tops at 15 7/8", 31 7/8", 47 7/8", 63 7/8", 79 7/8"');
    expect(svg.querySelectorAll('a, button, [tabindex]')).toHaveLength(0);
  });

  it('ST02_AC10 a failing limit is drawn in a red group with "over", a passing one in a graphite group', () => {
    const over = (render(fixtures['TW-GC-01'], [limitCheck('y', 72, 'warn')]).nativeElement as HTMLElement).querySelector('g.over')!;
    expect(over.querySelector('text')!.textContent).toBe('Max height 72" over');
    const ok = (render(fixtures['TW-GC-01'], [limitCheck('y', 96, 'ok')]).nativeElement as HTMLElement).querySelector('g.limit')!;
    expect(ok.querySelector('text')!.textContent).toBe('Max height 96"');
  });
});
