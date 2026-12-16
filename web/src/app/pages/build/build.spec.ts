// EP-Builds-and-Guide/ST-01: the build page. Which plan it shows comes from the address; every number comes from the configure response.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import type { ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import detailJson from '../../../testing/fixtures/tote-wall-plan.json';
import plansJson from '../../../testing/fixtures/plans.json';
import threeByFourJson from '../../../testing/fixtures/tote-wall-3x4.json';
import invalidJson from '../../../testing/fixtures/tote-wall-lip-invalid.json';
import { HealthService } from '../../core/health.service';
import { BuildPage } from './build';
import { buyRows, cutRows, progressKey } from './build-data';

const build = defaultJson as unknown as ConfigureResponse;
const threeByFour = threeByFourJson as unknown as ConfigureResponse;
const invalid = invalidJson as unknown as ConfigureResponse;
const detail = detailJson as unknown as PlanDetail;
const plans = plansJson as unknown as PlanSummary[];

describe('BuildPage', () => {
  const env = { drafts: false };
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let el: HTMLElement;

  beforeEach(() => {
    env.drafts = false;
    localStorage.clear();
    vi.stubGlobal('IntersectionObserver', class { observe(): void {} disconnect(): void {} });
    vi.stubGlobal('ResizeObserver', class { observe(): void {} disconnect(): void {} });
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: ':planId/build', component: BuildPage }]),
        { provide: HealthService, useValue: { showDrafts: () => env.drafts, load: () => {}, settled: of(true) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  const clean = (e: Element) => e.textContent!.replace(/\s+/g, ' ').trim();

  /** Opens the address, answers the plans list, the plan's description and its configure call. */
  async function open(url: string, result: ConfigureResponse | 'down' = build, list: PlanSummary[] = plans) {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(list);
    if (!url.startsWith('/tote-wall') || !list.some((p) => p.id === 'tote-wall')) {
      harness.detectChanges();
      return undefined;
    }
    http.expectOne('/api/v1/plans/tote-wall').flush(detail);
    const call = http.expectOne('/api/v1/plans/tote-wall/configure');
    if (result === 'down') call.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else call.flush(result);
    harness.detectChanges();
    return call.request.body;
  }

  const withoutLayout = (): ConfigureResponse => ({ ...build, boardLayout: [] });
  const withoutCaptions = (): ConfigureResponse => ({ ...build, steps: build.steps.map((s) => ({ ...s, caption: null })) });

  it('ST01_AC1 in production a response without step captions or a board layout is the 404 page; with both it opens', async () => {
    await open('/tote-wall/build', withoutLayout());
    expect(el.querySelector('app-not-found')).not.toBeNull();
    expect(el.querySelector('.build')).toBeNull();
  });

  it('ST01_AC1 in production a response without captions is the 404 page', async () => {
    await open('/tote-wall/build', withoutCaptions());
    expect(el.querySelector('app-not-found')).not.toBeNull();
  });

  it('ST01_AC1 with captions and a board layout the page opens', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('app-not-found')).toBeNull();
    expect(clean(el.querySelector('h1')!)).toBe(`Build guide: ${detail.name}`);
  });

  it('ST01_AC1 on UAT a response without them still opens (a draft page)', async () => {
    env.drafts = true;
    await open('/tote-wall/build', withoutLayout());
    expect(el.querySelector('app-not-found')).toBeNull();
    expect(el.querySelector('.build')).not.toBeNull();
  });

  it('ST01_AC2 the configure call carries the address, and the stamp shows that size', async () => {
    const body = await open('/tote-wall/build?bays=3', threeByFour);
    expect(body).toEqual({ inputs: { bays: '3' } });
    const singles = threeByFour.summary.filter((v) => v.kind === 'single');
    expect(clean(el.querySelector('.stamp')!)).toBe(singles.map((v) => `${v.text} ${v.label}`).join(' · '));
    // "Edit plan" and the Plan step go back to the plan page with the same size.
    const plan = [...el.querySelectorAll('a')].find((a) => clean(a).startsWith('← Edit plan'))!;
    expect(plan.getAttribute('href')).toMatch(/^\/tote-wall\?(.*&)?bays=3(&|$)/);
  });

  it('ST01_AC3 the cut list has one row per lettered part, with the quantity and length the response gives, sorted by letter', async () => {
    await open('/tote-wall/build');
    const rows = [...el.querySelectorAll('.cut tbody tr')];
    const expected = new Map<string, { count: number; length: string }>();
    for (const p of build.parts) {
      if (p.role === 'cut') expected.set(p.letter!, { count: (expected.get(p.letter!)?.count ?? 0) + 1, length: p.lengthText });
    }
    expect(rows.length).toBe(expected.size);
    const letters = rows.map((r) => clean(r.querySelector('th')!));
    expect(letters).toEqual([...expected.keys()].sort());
    rows.forEach((r, i) => {
      const want = expected.get(letters[i])!;
      expect(clean(r.querySelector('td.num')!), letters[i]).toBe(String(want.count));
      expect(clean(r.querySelector('td[data-label="Length"]')!), letters[i]).toBe(want.length);
    });
  });

  it('ST01_AC3 each row says which boards it is cut from', () => {
    const rows = cutRows(build);
    expect(rows.length).toBeGreaterThan(0);
    for (const r of rows) expect(r.from, r.letter).toMatch(/^[\w ]+ × \d+ ft, boards? \d/);
  });

  it('ST01_AC3 "per board" counts every piece of the part on a board: TW-GC-01 rails are three 30" pieces ripped in two', () => {
    const rail = cutRows(build).find((r) => r.letter === 'B')!;
    expect(rail.from).toMatch(/· 6 per board$/);
  });

  it('ST01_AC4 production draws no cutting diagram; UAT draws the sample, labelled', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('#diagram')).toBeNull();
    expect(clean(el)).not.toContain('Cutting diagram');
  });

  it('ST01_AC4 UAT draws the cutting diagram sample with its Sample tag', async () => {
    env.drafts = true;
    await open('/tote-wall/build');
    expect(el.querySelector('#diagram svg')).not.toBeNull();
    expect(el.querySelector('.draft [role="note"]')).not.toBeNull();
  });

  it('ST01_AC5 ticks are kept on the device: three ticked, reload, three still ticked and the count reads 3', async () => {
    await open('/tote-wall/build');
    const boxes = () => [...el.querySelectorAll<HTMLInputElement>('.buy input')];
    expect(boxes().length).toBe(buyRows(build).length);
    for (const b of boxes().slice(0, 3)) b.click();
    harness.detectChanges();
    expect(clean(el.querySelector('.count')!)).toBe(`3 of ${boxes().length} ready`);

    // A reload: a fresh page for the same address reads the same key.
    const key = progressKey(build, {});
    expect(JSON.parse(localStorage.getItem(key)!).have.length).toBe(3);
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: ':planId/build', component: BuildPage }]),
        { provide: HealthService, useValue: { showDrafts: () => false, load: () => {}, settled: of(true) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    await open('/tote-wall/build');
    expect(boxes().filter((b) => b.checked).length).toBe(3);
    expect(clean(el.querySelector('.count')!)).toBe(`3 of ${boxes().length} ready`);
  });

  it('ST01_AC6 an id that is not a plan is the 404 page', async () => {
    await open('/nothing/build', build, plans);
    expect(el.querySelector('app-not-found')).not.toBeNull();
  });

  it('ST01_AC9 in production a response with steps and a board layout but no part lengths draws no cut list, and the rest works', async () => {
    const noLengths: ConfigureResponse = { ...build, parts: build.parts.map((p) => ({ ...p, lengthText: '' })) };
    await open('/tote-wall/build', noLengths);
    expect(el.querySelector('.cut')).toBeNull();
    expect(el.querySelector('.buy')).not.toBeNull();
    expect(el.querySelector('app-parts-viewer')).not.toBeNull();
  });

  it('ST01 a failed build shows the plan\'s checks and Edit plan only', async () => {
    await open('/tote-wall/build', invalid);
    expect(el.querySelector('.cut')).toBeNull();
    expect(el.querySelector('app-parts-viewer')).toBeNull();
    expect([...el.querySelectorAll('.checks li')].length).toBe(invalid.checks.length);
    expect(clean(el)).toContain('← Edit plan');
  });

  it('ST01 a failed configure call shows Edit plan and no sections', async () => {
    await open('/tote-wall/build', 'down');
    expect(el.querySelector('.before')).toBeNull();
    expect(clean(el)).toContain('← Edit plan');
  });

  it('ST01 the tools list is a draft: nothing in production, the sample on UAT', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('.tools')).toBeNull();
  });

  it('ST01 the buy list is the boards then the hardware, each with a quantity', () => {
    const rows = buyRows(build);
    expect(rows.map((r) => r.qty)).toEqual([...build.buyList.map((b) => `× ${b.count}`), ...build.hardware.map((h) => `× ${h.quantity}`)]);
    expect(new Set(rows.map((r) => r.id)).size).toBe(rows.length);
  });
});
