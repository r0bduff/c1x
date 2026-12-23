// EP-Builds-and-Guide/ST-01 and ST-02: the build page. Which plan it shows comes from the address; every number comes from the configure response.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import type { ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import detailJson from '../../../testing/fixtures/tote-wall-plan.json';
import plansJson from '../../../testing/fixtures/plans.json';
import threeByFourJson from '../../../testing/fixtures/tote-wall-3x4.json';
import invalidJson from '../../../testing/fixtures/tote-wall-lip-invalid.json';
import { answerSavedBuild } from '../../../testing/saved-build';
import { HealthService } from '../../core/health.service';
import { BuildPage } from './build';
import { cutDiagrams } from '../../drawing/cut-diagrams';
import { inchText } from '../../length/length';
import { buildLive } from '../plan/plan-top';
import { PartsViewer } from '../../viewer/parts-viewer';
import { buyRows, cutRows, progressKey, stepCards } from './build-data';

const build = defaultJson as unknown as ConfigureResponse;
const threeByFour = threeByFourJson as unknown as ConfigureResponse;
const invalid = invalidJson as unknown as ConfigureResponse;
const detail = detailJson as unknown as PlanDetail;
const plans = plansJson as unknown as PlanSummary[];

it('CR30_AC8 a part with no step is in every step picture and in no step parts list', () => {
  const lag = { ...build.parts[0], id: 'lag', partNumber: 'LAG', name: 'Lag head', role: 'hardware' as const, step: null };
  const { steps } = stepCards({ ...build, parts: [...build.parts, lag] });

  expect(steps.length).toBeGreaterThan(0);
  expect(steps.every((s) => s.still.some((p) => p.id === 'lag'))).toBe(true);
  expect(steps.some((s) => s.uses.some((u) => u.name === 'Lag head'))).toBe(false);
});

it('CR30_AC5 the parts of a group count once in a step', () => {
  const number = stepCards(build).steps[0].number;
  const leaf = (id: string, group: string) =>
    ({ ...build.parts[0], id, partNumber: 'HINGE', name: 'Hinge', letter: null, role: 'hardware' as const, step: number, group });
  const parts = [...build.parts, leaf('a1', 'a'), leaf('a2', 'a'), leaf('b1', 'b'), leaf('b2', 'b')];

  expect(stepCards({ ...build, parts }).steps[0].uses.find((u) => u.name === 'Hinge')?.count).toBe(2);
});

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
    if (result !== 'down') answerSavedBuild(http, result, detail);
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

  it('CR15_AC1 a row shows its part\'s cut note under the name', async () => {
    const note = 'Miter both ends at 22 1/2°, parallel';
    await open('/tote-wall/build', { ...build, parts: build.parts.map((p) => (p.letter === 'C' ? { ...p, cutNote: note } : p)) });
    const row = [...el.querySelectorAll('.cut tbody tr')].find((r) => clean(r.querySelector('th')!) === 'C')!;
    expect(clean(row.querySelector('.name .cut-note')!)).toBe(note);
  });

  it('CR15_AC2 TW-GC-01 shows a note on the braces only, and the rest of the cut list is as before', () => {
    const before = cutRows({ ...build, parts: build.parts.map((p) => ({ ...p, cutNote: undefined })) });
    const rows = cutRows(build);
    expect(rows.filter((r) => r.note).map((r) => r.letter)).toEqual(['E']);
    expect(rows.map((r) => ({ ...r, note: '' }))).toEqual(before);
  });

  /** A sheet-only answer: one sheet cut twice, two parts on a strip with offcut beside and below them (AC2, AC7). */
  const sheetsOnly = (): ConfigureResponse => {
    const sheet = {
      strips: [
        {
          width: 24,
          parts: [
            { partNumber: 'P-01', letter: 'A', width: 24, length: 40, turned: false },
            { partNumber: 'P-02', letter: 'B', width: 11.25, length: 30, turned: false },
          ],
        },
      ],
    };
    return { ...build, boardLayout: [], sheetLayout: [{ stock: 'plywood', width: 48, length: 96, sheetCount: 2, sheets: [sheet, sheet] }] };
  };

  it('ST11_AC1 every board in boardLayout is drawn with each cut\'s letter, length and offcut, identical ones once with × N', async () => {
    await open('/tote-wall/build');
    const drawn = [...el.querySelectorAll('#diagram .one')];
    const boards = defaultJson.boardLayout.flatMap((s) => s.boards.map((b) => ({ s, b })));
    const unique = new Set(boards.map(({ s, b }) => `${s.stock} ${JSON.stringify(b)}`));
    expect(drawn.length).toBe(unique.size);
    const counts = drawn.map((d) => Number(clean(d.querySelector('.head')!).match(/× (\d+)$/)![1]));
    expect(counts.reduce((a, n) => a + n, 0)).toBe(boards.length);
    const words = clean(el.querySelector('#diagram')!);
    for (const { b } of boards) {
      for (const p of b.pieces) {
        expect(words).toContain(p.letter!);
        expect(words).toContain(build.parts.find((x) => x.partNumber === p.partNumber)!.lengthText);
      }
      if (b.leftover > 0) expect(words).toContain(inchText(b.leftover));
    }
  });

  it('ST11_AC6 a ripped piece is one piece split into lettered strips, the length once', () => {
    const rails = cutDiagrams(build).find((d) => d.head.startsWith('B '))!;
    const pieces = defaultJson.boardLayout.flatMap((s) => s.boards).find((b) => b.pieces[0].letter === 'B')!.pieces;
    expect(rails.boxes.length).toBe(pieces.reduce((n, p) => n + p.parts, 0));
    const [top, bottom] = rails.boxes;
    expect(top.x).toBe(bottom.x);
    expect(top.w).toBe(bottom.w);
    expect(bottom.y).toBeGreaterThan(top.y + top.h); // the kerf
    expect(rails.labels.filter((l) => l.text === 'B').length).toBe(rails.boxes.length);
    expect(rails.labels.filter((l) => l.text === '30"').length).toBe(pieces.length);
  });

  it('ST11_AC2 each sheet is drawn with its strips, cuts and offcuts', async () => {
    await open('/tote-wall/build', sheetsOnly());
    const sheets = el.querySelectorAll('#diagram .one');
    expect(sheets.length).toBe(1);
    expect(clean(sheets[0].querySelector('.head')!)).toMatch(/× 2$/);
    const words = clean(sheets[0]);
    expect(words).toContain('A · 40" × 24"');
    expect(words).toContain('B · 30" × 11 1/4"');
    // Left over as the engine counts it: kerfs between pieces only (ST-01).
    expect(words).toContain('25 7/8" × 24"'); // the end of the strip
    expect(words).toContain('96" × 24"'); // beside it
  });

  it('ST11_AC4 with no sheetLayout the boards still draw and no sheet drawing shows', () => {
    const boards = cutDiagrams({ ...build, sheetLayout: undefined });
    expect(boards.length).toBeGreaterThan(0);
    expect(boards).toEqual(cutDiagrams({ ...build, sheetLayout: [] }));
    expect(cutDiagrams({ ...build, boardLayout: [], sheetLayout: undefined })).toEqual([]);
  });

  it('ST11_AC5 production draws the diagram, with no Sample tag', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('#diagram svg')).not.toBeNull();
    expect(el.querySelector('.draft:has(#diagram)')).toBeNull();
  });

  it('ST11_AC7 sheets alone make the build page live; neither layout does not', async () => {
    expect(buildLive(sheetsOnly())).toBe(true);
    expect(buildLive(withoutLayout())).toBe(false);
    await open('/tote-wall/build', sheetsOnly());
    expect(el.querySelector('app-not-found')).toBeNull();
    expect(el.querySelector('#diagram svg')).not.toBeNull();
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

  it.each(['me', 'plan'])('ST10_AC1 a failed %s call says the build did not load, and asks for no email', async (failing) => {
    const down = { status: 503, statusText: 'Unavailable' };
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/tote-wall/build?bays=3');
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(plans);
    const plan = http.expectOne('/api/v1/plans/tote-wall');
    if (failing === 'plan') plan.flush('down', down);
    else plan.flush(detail);
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(threeByFour);
    harness.detectChanges();
    if (failing === 'me') http.expectOne('/api/v1/me').flush('down', down);
    harness.detectChanges();
    expect(clean(el)).toContain("This build didn't load. Reload the page to try again.");
    expect(el.querySelector('.model')).toBeNull();
  });

  it('CR27_AC1 the plan tools appear in production without a Sample tag', async () => {
    await open('/tote-wall/build');
    const tools = el.querySelector('.tools')!;
    expect(clean(tools)).toContain('Saw for crosscuts');
    expect(tools.parentElement?.querySelector('[role="note"]')).toBeNull();
  });

  it('ST01 the buy list is the boards then the hardware, each with a quantity', () => {
    const rows = buyRows(build);
    expect(rows.map((r) => r.qty)).toEqual([...build.buyList.map((b) => `× ${b.count}`), ...build.hardware.map((h) => `× ${h.quantity}`)]);
    expect(new Set(rows.map((r) => r.id)).size).toBe(rows.length);
    expect(rows[0]).toMatchObject({ item: '2x4 × 8 ft', detail: 'Uprights, rails and braces' });
  });

  it('ST01 a sheet to buy goes by its shopping name, not as a board', () => {
    const line = { ...build.shopping!.groups[0].lines[0], id: 'plywood-3-4@96', item: '3/4 plywood 4x8 ft sheet', use: 'Panels' };
    const rows = buyRows({
      ...build,
      buyList: [{ stock: 'plywood-3-4', kind: 'sheet', width: 48, length: 96, count: 2 }],
      shopping: { ...build.shopping!, groups: [{ ...build.shopping!.groups[0], lines: [line] }] },
    });
    expect(rows[0]).toMatchObject({ item: '3/4 plywood 4x8 ft sheet', detail: 'Panels', qty: '× 2' });
  });

  // ---- ST-02: steps, finish line and printing ----
  const phases = (r: ConfigureResponse, names: string[]): ConfigureResponse => ({ ...r, steps: r.steps.filter((x) => names.includes(x.phase!)) });
  const text = (e: Element | null) => (e ? clean(e) : '');
  const cards = () => [...el.querySelectorAll('.step-card')];
  const decoded = (href: string) => {
    const url = new URL(href);
    return { subject: url.searchParams.get('subject')!, body: url.searchParams.get('body')! };
  };
  /** Opens the page as UAT (drafts shown). */
  async function openUat(result: ConfigureResponse) {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: ':planId/build', component: BuildPage }]),
        { provide: HealthService, useValue: { showDrafts: () => true, load: () => {}, settled: of(true) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    await open('/tote-wall/build', result);
  }
  const captionsOnFirstTwo = (): ConfigureResponse => ({ ...build, steps: build.steps.map((x, i) => ({ ...x, caption: i < 2 ? x.caption : null })) });

  it('ST04_AC3 a step ticked on the build page is kept for the build and counts on its phase chip; garage mode sets the dark theme', async () => {
    const three = phases(build, ['Cut', 'Frames', 'Rails']);
    await open('/tote-wall/build', three);
    el.querySelector<HTMLInputElement>('#step-1 .tick input')!.click();
    harness.detectChanges();
    expect(JSON.parse(localStorage.getItem(progressKey(three, {}))!).done).toEqual([three.steps[0].number]);
    expect(text(el.querySelector('.phase-chip-count'))).toBe('1/5 done');
    const garage = [...el.querySelectorAll<HTMLElement>('button')].find((b) => text(b) === 'Garage mode')!;
    garage.click();
    harness.detectChanges();
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(garage.getAttribute('aria-pressed')).toBe('true');
    garage.click(); // the setting is shared by every test in this file
    localStorage.clear();
  });

  it('ST02_AC1 steps in three phases give three chips with their counts, and every step sits under its phase in order', async () => {
    const names = ['Cut', 'Frames', 'Rails'];
    const three = phases(build, names);
    await open('/tote-wall/build', three);
    const chips = [...el.querySelectorAll('.phase-chip')].map((c) => [text(c.querySelector('.phase-chip-name')), text(c.querySelector('.phase-chip-count'))]);
    expect(chips).toEqual([['Cut', '0/5 done'], ['Frames', '0/3 done'], ['Rails', '0/4 done']]);
    // A phase heading, then its steps, in the response's order.
    const order = [...el.querySelectorAll('.phase, .step-card')].map((e) => (e.classList.contains('phase') ? text(e.querySelector('.phase-name')) : e.id));
    const expected = three.steps.flatMap((x, i) => [
      ...(three.steps[i - 1]?.phase === x.phase ? [] : [`Phase ${names.indexOf(x.phase!) + 1}: ${x.phase}`]),
      `step-${x.number}`,
    ]);
    expect(order).toEqual(expected);
    expect(text(el.querySelector('#steps .cut-lead'))).toContain('12 steps in 3 phases');
    // "step N of M in this phase", the badge on the first of each phase, and a chip that jumps to its phase.
    expect(text(cards()[0].querySelector('.pill.mono'))).toBe('Step 1 of 5 in this phase');
    expect(cards().filter((c) => text(c).includes('First in')).length).toBe(3);
    expect(el.querySelector('.phase-chip')!.getAttribute('href')).toContain('#phase-1');
    expect(el.querySelector('#phase-3')).not.toBeNull();
  });

  it('ST02_AC2 a step with two people says "2 people"; no other step does', async () => {
    await open('/tote-wall/build');
    expect(text(cards().find((c) => c.id === 'step-9')!.querySelector('.people'))).toBe('2 people');
    expect(el.querySelectorAll('.people').length).toBe(build.steps.filter((x) => (x.people ?? 1) >= 2).length);
  });

  it('ST02_AC2 a step with a check and a caution shows both lines; one with only one shows only that', async () => {
    const both: ConfigureResponse = { ...build, steps: build.steps.map((x) => (x.number === 7 ? { ...x, check: 'Square it.', caution: 'Mind the screws.' } : x)) };
    await open('/tote-wall/build', both);
    const card = cards().find((c) => c.id === 'step-7')!;
    expect(text(card.querySelector('.check'))).toBe('Check: Square it.');
    expect(text(card.querySelector('.caution'))).toBe('Caution: Mind the screws.');
    const cautionOnly = cards().find((c) => c.id === 'step-13')!;
    expect(cautionOnly.querySelector('.check')).toBeNull();
    expect(text(cautionOnly.querySelector('.caution'))).toBe(`Caution: ${build.steps.find((x) => x.number === 13)!.caution}`);
  });

  it('ST02_AC3 a step that works on parts B and C lists B and C with their names', async () => {
    const byLetter = (letter: string) => build.parts.find((p) => p.letter === letter)!;
    const odd: ConfigureResponse = { ...build, steps: build.steps.map((x) => (x.number === 4 ? { ...x, worksOn: [byLetter('B').id, byLetter('C').id] } : x)) };
    await open('/tote-wall/build', odd);
    expect(text(cards().find((c) => c.id === 'step-4')!.querySelector('.uses'))).toMatch(/^USES · B · [\w ]+ ×1 · C · [\w ]+ ×1$/);
  });

  it('ST02_AC3 a step lists the parts it adds too, a row for each part number with its count', () => {
    const frame = stepCards(build).steps.find((x) => x.number === 7)!;
    expect(frame.uses.length).toBeGreaterThan(0);
    expect(frame.uses.every((u) => u.count > 0 && u.name)).toBe(true);
  });

  it('ST02_AC4 "Report a problem with this step" is a mailto to the support address with the plan name and step in the subject', async () => {
    await open('/tote-wall/build');
    const links = [...el.querySelectorAll<HTMLAnchorElement>('.step-card a.report')];
    expect(links.length).toBe(build.steps.length);
    expect(text(links[3])).toBe('Report a problem with this step');
    expect(links[3].getAttribute('href')).toMatch(/^mailto:support@cutonce\.build\?/);
    const mail = decoded(links[3].getAttribute('href')!);
    expect(mail.subject).toBe(`${plans[0].name}, step ${build.steps[3].number}`);
    expect(mail.body).toContain(window.location.href);
  });

  it('ST02_AC5 every step has a still-mode picture (printed as its image), and what print hides is marked', async () => {
    await open('/tote-wall/build');
    const viewers = harness.fixture.debugElement.queryAll(By.directive(PartsViewer)).map((d) => d.componentInstance as PartsViewer);
    // The live model first, then a still for each step and one for the finish line.
    expect(viewers.length).toBe(1 + build.steps.length + 1);
    expect(viewers.slice(1).every((v) => v.mode() === 'still')).toBe(true);
    expect(el.querySelector('.top')).not.toBeNull(); // the buttons: build.css hides .top and .model in print
    expect(el.querySelector('#steps .noprint')).not.toBeNull();
    expect(text(el.querySelector('.print-only'))).toBe(window.location.href);
  });

  it('CR11_AC1 the finish line has no coffee card', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('#coffee, app-coffee-card')).toBeNull();
    expect(el.querySelector('.next')).toBeNull(); // only a free plan is live: no "Your next build"
  });

  it('ST02 "Your next build" lists up to two live paid plans as the list sends them', async () => {
    const paid = (id: string, priceCents: number): PlanSummary => ({ ...plans[0], id, name: `Plan ${id}`, access: 'paid', priceCents, priceNowCents: priceCents, summary: `About ${id}` });
    await open('/tote-wall/build', build, [...plans, paid('a', 1000), paid('b', 1500), paid('c', 2000), { ...paid('d', 500), status: 'coming' }]);
    await harness.fixture.whenStable();
    for (const id of ['a', 'b']) http.expectOne(`/api/v1/plans/${id}/configure`).flush(build);
    const cards = [...el.querySelectorAll('.next app-plan-card')];
    expect(cards.map((card) => text(card.querySelector('h4')))).toEqual(['Plan a', 'Plan b']);
    expect(cards.map((card) => text(card.querySelector('.look')))).toEqual(['Unlock · $10.00 →', 'Unlock · $15.00 →']);
    expect(text(el.querySelector('.next > a'))).toBe('See the plans');
  });

  it('ST02_AC7 with reduced motion every step still is a still: drawn once, never played', async () => {
    vi.stubGlobal('matchMedia', (query: string) => ({ matches: true, media: query, addEventListener() {}, removeEventListener() {} }));
    await open('/tote-wall/build');
    const stills = harness.fixture.debugElement.queryAll(By.css('.step-card app-parts-viewer')).map((d) => d.componentInstance as PartsViewer);
    expect(stills.length).toBe(build.steps.length);
    expect(stills.every((v) => v.mode() === 'still' && !v.watching())).toBe(true);
  });

  it('ST02_AC8 only the steps with a caption are drawn, and a response with none draws no guide', () => {
    const guide = stepCards(captionsOnFirstTwo());
    expect(guide.steps.map((x) => x.number)).toEqual([1, 2]);
    expect(guide.phases).toEqual([{ id: 'phase-1', label: 'Cut', count: 2 }]);
    expect(stepCards(null)).toEqual({ phases: [], steps: [] });
  });

  it('ST02_AC8 in production captions on only the first two steps draw just those, not a failure', async () => {
    await open('/tote-wall/build', captionsOnFirstTwo());
    expect(el.querySelector('app-not-found')).toBeNull();
    expect(cards().map((c) => c.id)).toEqual(['step-1', 'step-2']);
  });

  it('ST02_AC8 on UAT captions on only some steps draw just those', async () => {
    await openUat(captionsOnFirstTwo());
    expect(cards().map((c) => c.id)).toEqual(['step-1', 'step-2']);
  });

  it('ST02 on UAT a response without step captions shows the sample steps and finish words under Sample tags', async () => {
    await openUat(withoutCaptions());
    expect(cards().length).toBeGreaterThan(0);
    expect(el.querySelector('.draft:has(#steps) [role="note"]')).not.toBeNull();
    expect(el.querySelector('#finish .draft [role="note"]')).not.toBeNull();
  });

  it('ST02 production draws no finish caption or lead (drafts until CR-27) but keeps the still', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('.finish-lead')).toBeNull();
    expect(el.querySelector('.finish-still')).not.toBeNull();
  });

  it('ST02_AC9 "Built it? Send a photo" is a mailto to the support address with the plan name in the subject and the page address in the body', async () => {
    await open('/tote-wall/build');
    const link = [...el.querySelectorAll<HTMLAnchorElement>('#finish a')].find((a) => text(a) === 'Built it? Send a photo')!;
    expect(link.getAttribute('href')).toMatch(/^mailto:support@cutonce\.build\?/);
    const mail = decoded(link.getAttribute('href')!);
    expect(mail.subject).toBe(`${plans[0].name}, my build`);
    expect(mail.body).toContain(window.location.href);
  });

  const wallHung = { ...detail, wallHung: true, wallHungNotice: 'The notice, as the server sends it.' } as PlanDetail;
  const anchored = { ...build, steps: build.steps.map((s) => ({ ...s, anchor: s.number === 7 })) };

  async function openWallHung() {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/tote-wall/build');
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(plans);
    http.expectOne('/api/v1/plans/tote-wall').flush(wallHung);
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(anchored);
    harness.detectChanges();
    answerSavedBuild(http, anchored, wallHung);
    harness.detectChanges();
  }

  it('ST10_AC1 an anchoring step card shows "Into the studs" and its one tick box, which marks the step finished', async () => {
    await openWallHung();
    const card = el.querySelector('#step-7')!;
    expect(clean(card.querySelector('.anchor-badge')!)).toBe('Into the studs');
    const boxes = card.querySelectorAll<HTMLInputElement>('input[type="checkbox"]');
    expect(boxes.length).toBe(1);
    expect(clean(boxes[0].closest('label')!)).toBe("I checked it's in the studs");
    expect(boxes[0].closest('.noprint')).toBeNull(); // printed, as an empty box
    boxes[0].click();
    expect(JSON.parse(localStorage.getItem(progressKey(anchored, {}))!).done).toEqual([7]);
    expect(el.querySelectorAll('.anchor-badge').length).toBe(1);
  });

  it('ST10_AC4 the build page shows the notice word for word above the steps', async () => {
    await openWallHung();
    const notice = el.querySelector('.wall-notice')!;
    expect(clean(notice)).toBe(wallHung.wallHungNotice);
    expect(notice.compareDocumentPosition(el.querySelector('#steps')!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('ST10_AC5 the tote wall shows no badge, studs tick or notice', async () => {
    await open('/tote-wall/build');
    expect(el.querySelector('.anchor-badge, .anchor-tick, .wall-notice')).toBeNull();
  });

  it('ST02 "Walk through it in 3D" goes to the step player with the same query', async () => {
    await open('/tote-wall/build?bays=3', threeByFour);
    const link = [...el.querySelectorAll<HTMLAnchorElement>('#steps a')].find((a) => text(a).startsWith('Walk through it in 3D'))!;
    expect(link.getAttribute('href')).toMatch(/^\/tote-wall\/build\/steps\?(.*&)?bays=3(&|$)/);
  });
});
