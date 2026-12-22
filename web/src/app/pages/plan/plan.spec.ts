// EP-Plan-Page/ST-01: the plan page frame. Which plan it shows comes from the address; every word comes from the API.
import { Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By, Title } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import type { Axis, Check, ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import detailJson from '../../../testing/fixtures/tote-wall-plan.json';
import plansJson from '../../../testing/fixtures/plans.json';
import threeByFourJson from '../../../testing/fixtures/tote-wall-3x4.json';
import snappedJson from '../../../testing/fixtures/tote-wall-gap-snapped.json';
import invalidJson from '../../../testing/fixtures/tote-wall-lip-invalid.json';
import overHeightJson from '../../../testing/fixtures/tote-wall-over-height.json';
import { HealthService } from '../../core/health.service';
import { PlanSettings } from '../../settings/plan-settings';
import { PartsViewer } from '../../viewer/parts-viewer';
import { PlanPage, SETTLE_MS } from './plan';

const build = defaultJson as unknown as ConfigureResponse;
const detail = detailJson as unknown as PlanDetail;
const plans = plansJson as unknown as PlanSummary[];
const message = 'The model is taking a break. Try again in a moment.';

describe('PlanPage', () => {
  /** CR-10: UAT (drafts show) or production. Production unless a test says otherwise. */
  const env = { drafts: false };
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let el: HTMLElement;

  beforeEach(() => {
    env.drafts = false;
    localStorage.clear(); // the shopping list keeps its store and prices there (CR-12)
    // jsdom has none. The viewer never counts as on screen, so nothing is drawn here.
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: ':planId', component: PlanPage }]),
        { provide: HealthService, useValue: { showDrafts: () => env.drafts } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  const clean = (e: Element) => e.textContent!.replace(/\s+/g, ' ').trim();
  const viewer = (): PartsViewer | undefined =>
    harness.fixture.debugElement.query(By.directive(PartsViewer))?.componentInstance;

  /** Opens the address and answers the plans list; the plan's own calls are left for the test. */
  async function open(url: string, list: PlanSummary[] = plans) {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(list);
  }
  /** Answers the plan's description and its default build. */
  function answer(id: string, plan: PlanDetail = detail, result: ConfigureResponse | 'down' = build) {
    http.expectOne(`/api/v1/plans/${id}`).flush(plan);
    const call = http.expectOne(`/api/v1/plans/${id}/configure`);
    expect(call.request.body).toEqual({}); // no inputs: the default build
    if (result === 'down') call.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else call.flush(result);
    harness.detectChanges();
  }

  it('ST01_AC1 the page shows the back link, the steps, the model, its hint and the summary pill, in order', async () => {
    await open('/tote-wall');
    expect(viewer()).toBeUndefined(); // loading: no model and no apology yet
    answer('tote-wall');

    const back = el.querySelector('a.back')!;
    expect(clean(back)).toBe('← See all plans');
    expect(back.getAttribute('href')).toBe('/plans');

    expect(el.querySelector('.steps ol')).not.toBeNull(); // the recorded answer has step captions and a board layout (CR-10 AC5)

    expect(clean(el.querySelector('h1')!)).toBe(detail.name);
    expect(viewer()!.parts()).toEqual(build.parts);
    expect(viewer()!.extent()).toEqual(build.extent);
    expect(viewer()!.mode()).toBe('drag');
    expect(clean(el.querySelector('.frame-hint')!)).toBe('Drag to turn');
    const singles = build.summary.filter((v) => v.kind === 'single');
    expect(clean(el.querySelector('.summary')!)).toBe(singles.map((v) => `${v.text} ${v.label}`).join(' · '));

    // In order: back link, model, hint, summary.
    const order = ['a.back', 'app-parts-viewer', '.frame-hint', '.summary'].map((s) => el.querySelector(s)!);
    order.slice(1).forEach((next, i) => {
      expect(order[i].compareDocumentPosition(next) & Node.DOCUMENT_POSITION_FOLLOWING, `${i}`).toBeTruthy();
    });
    // Outside the settings (ST-02): Share link (ST-06), its panel's Close and Copy link, then the hidden pop-up Close of the
    // model and of How it goes together's viewer: no Save design
    // (CR-09), no 3D / Front / Side (PP-D10)
    expect([...el.querySelectorAll('button:not(app-plan-settings button)')].map(clean)).toEqual([
      'Share link',
      '×',
      'Copy link',
      '×',
      '×',
      'Home Depot', // the shopping list's store switch (CR-12)
      "Lowe's",
      ...(detail.questions ?? []).map((question) => question.question + '+'),
      'Copy link', // Share this build, in the page (CR-13)
    ]);
  });

  it('CR09_AC2 no Save design button and no greyed Shopping list outline (the real list is CR-12)', async () => {
    await open('/tote-wall');
    answer('tote-wall');

    expect([...el.querySelectorAll('button')].map(clean)).not.toContain('Save design');
    expect(el.querySelector('.outline')).toBeNull();
  });

  it('CR09_AC3 no text on the page says "coming soon" or "coming in the next release"', async () => {
    await open('/tote-wall');
    answer('tote-wall');

    expect(el.textContent).not.toMatch(/coming soon|coming in the next release/i);
  });

  it('ST07_AC2 the summary draws its sizes with the fraction step and leaves the tote count as sent', async () => {
    await open('/tote-wall');
    answer('tote-wall');
    const drawn = [...el.querySelectorAll('.summary app-length [role="img"]')];
    expect(drawn.map((e) => e.getAttribute('aria-label'))).toEqual(['91 1/2"', '84 1/2"', '31 1/2"']);
    expect(el.querySelectorAll('.summary .frac')).toHaveLength(3);
    expect(clean(el.querySelector('.summary')!)).toContain('20 Totes');
  });

  it("ST02 the settings start from the engine's default answer and write the page's one set of values", async () => {
    await open('/tote-wall');
    answer('tote-wall');
    const settings = harness.fixture.debugElement.query(By.directive(PlanSettings)).componentInstance as PlanSettings;
    const boxes = [...el.querySelectorAll<HTMLInputElement>('app-plan-settings input[inputmode]')];

    expect(settings.values()).toEqual(build.inputs);
    // Each box shows the engine's text for an inch value (`1 1/2`), else the value itself (ST-03.AC3).
    const key = (b: HTMLInputElement) => b.id.replace('value-', '');
    expect(boxes.map((b) => b.value)).toEqual(boxes.map((b) => build.inputText[key(b)] ?? build.inputs[key(b)]));
    el.querySelector<HTMLButtonElement>('app-plan-settings button.step[aria-label^="Increase"]')!.click();
    harness.detectChanges();
    expect(settings.values()).not.toEqual(build.inputs); // the page's values: ST-03 sends them, ST-04 keeps them
  });

  it('ST01_AC2 an address that is not a live plan shows the 404 and asks for no plan', async () => {
    for (const url of ['/no-such-page', '/share']) {
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: ':planId', component: PlanPage }])],
      });
      http = TestBed.inject(HttpTestingController);
      await open(url);
      harness.detectChanges();

      expect(clean(el.querySelector('h1')!)).toBe('Measured twice. Still not here.');
      expect(el.querySelector('app-parts-viewer, a.back')).toBeNull();
      http.expectNone('/api/v1/plans/' + url.slice(1));
      http.expectNone('/api/v1/plans/' + url.slice(1) + '/configure');
    }
  });

  it('ST01_AC2 an announced plan that is not live yet shows the 404 and asks for no plan', async () => {
    await open('/coming-soon', [{ ...plans[0], id: 'coming-soon', status: 'coming' }]);
    harness.detectChanges();

    expect(clean(el.querySelector('h1')!)).toBe('Measured twice. Still not here.');
    http.expectNone('/api/v1/plans/coming-soon');
    http.expectNone('/api/v1/plans/coming-soon/configure');
  });

  it('ST01_AC3 a made-up plan with one input and one single summary value renders the same frame', async () => {
    const madeUp: PlanSummary = { id: 'made-up', version: 1, name: 'Made-up Shelf', status: 'live', access: 'free', category: 'Storage', summary: 'A shelf made up for the tests.', area: 'workshop', build: 'builtAndTested', skill: 'beginner', skillText: 'Beginner', time: 'One day', released: true };
    await open('/made-up', [madeUp]);
    answer(
      'made-up',
      { ...detail, ...madeUp, inputs: [detail.inputs[0]], showcase: [] },
      {
        ...build,
        summary: [{ kind: 'single', key: 'shelfArea', label: 'Shelf', value: 7, unit: 'sqft', text: '7 sq ft', isHeadline: true }],
      },
    );

    expect(clean(el.querySelector('h1')!)).toBe('Made-up Shelf');
    expect(clean(el.querySelector('a.back')!)).toBe('← See all plans');
    expect(viewer()!.parts()).toEqual(build.parts);
    expect(clean(el.querySelector('.summary')!)).toBe('7 sq ft Shelf');
  });

  it('ST01_Req1 the tab title is the plan\'s name, and plain "C1X" when its description does not load', async () => {
    await open('/tote-wall');
    answer('tote-wall');
    expect(TestBed.inject(Title).getTitle()).toBe('Tote storage wall · C1X');

    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: ':planId', component: PlanPage }])],
    });
    http = TestBed.inject(HttpTestingController);
    await open('/tote-wall');
    http.expectOne('/api/v1/plans/tote-wall').flush('down', { status: 500, statusText: 'Server Error' });
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(build);
    harness.detectChanges();
    expect(TestBed.inject(Title).getTitle()).toBe('C1X');
    expect(viewer()!.parts()).toEqual(build.parts); // the model still shows
    expect(el.querySelector('h1')).toBeNull();
  });

  const noModel = () => {
    expect(el.textContent).toContain(message);
    expect(el.querySelector('.summary, .frame-hint')).toBeNull();
    expect(el.querySelector('a.back')).not.toBeNull(); // the frame stays
  };

  it('ST01_AC4 a failed configure call shows the empty state in the model\'s place and no summary', async () => {
    await open('/tote-wall');
    answer('tote-wall', detail, 'down');

    noModel();
  });

  it('ST01_Req6 an answer the engine could not build counts as a failure', async () => {
    await open('/tote-wall');
    answer('tote-wall', detail, { ...build, outcome: 'invalid', parts: [] });

    noModel();
  });

  it('ST03_AC2 the page has no figures for a plan whose description declares no views', async () => {
    await open('/tote-wall');
    answer('tote-wall', { ...detail, views: [] });

    expect(el.querySelector('app-plan-figures section, app-figure-frame')).toBeNull();
    expect(viewer()!.parts()).toEqual(build.parts); // the model is unchanged
  });

  it('ST03_AC4 a first load with an invalid answer, or a failed one, shows no figure', async () => {
    await open('/tote-wall');
    answer('tote-wall', detail, { ...build, outcome: 'invalid', parts: [] });
    expect(el.querySelector('app-plan-figures, app-figure-frame')).toBeNull();
  });

  it('ST03_AC5 a failed configure call shows no figure and the page its own message', async () => {
    await open('/tote-wall');
    answer('tote-wall', detail, 'down');
    expect(el.querySelector('app-plan-figures, app-figure-frame')).toBeNull();
    expect(el.textContent).toContain(message);
  });

  it('ST03_AC1 the figure is in the figures place, after the model, and AC7 asks for nothing of its own', async () => {
    await open('/tote-wall');
    answer('tote-wall'); // http.verify() in afterEach fails on any request but the page's two

    const model = el.querySelector('.model')!;
    const figures = el.querySelector('app-plan-figures.figures')!;
    expect(figures.getAttribute('class')).toContain('figures');
    expect(model.compareDocumentPosition(figures) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(figures.querySelectorAll('app-figure-frame')).toHaveLength(1);
  });

  describe('ST-03 the model follows your changes', () => {
    // The answers are the endpoint's own, recorded for TW-GC-07 (gap snapped), TW-GC-10 (invalid) and TW-GC-04 (over
    // the max height) by ToteWallFixtureTests. Input keys are read from them, never written here.
    const snapped = snappedJson as unknown as ConfigureResponse;
    const invalid = invalidJson as unknown as ConfigureResponse;
    const overHeight = overHeightJson as unknown as ConfigureResponse;
    const threeByFour = threeByFourJson as unknown as ConfigureResponse;
    const gap = snapped.notices[0].inputKey;
    const configure = '/api/v1/plans/tote-wall/configure';

    beforeEach(async () => {
      await open('/tote-wall');
      answer('tote-wall');
      vi.useFakeTimers();
    });
    afterEach(() => vi.useRealTimers());

    /** Types into an input's box and leaves it, as a person does. */
    function type(key: string, text: string) {
      const box = el.querySelector<HTMLInputElement>(`#value-${key}`)!;
      box.value = text;
      box.dispatchEvent(new Event('change'));
      harness.detectChanges();
    }
    function wait(ms: number) {
      vi.advanceTimersByTime(ms);
      harness.detectChanges();
    }
    function reply(call: TestRequest, body: ConfigureResponse) {
      call.flush(body);
      harness.detectChanges();
    }
    const summaryOf = (r: ConfigureResponse) =>
      r.summary.filter((v) => v.kind === 'single').map((v) => `${v.text} ${v.label}`).join(' · ');

    it('ST03_AC1 five changes within 300 ms send one configure call, with the last values', () => {
      for (const text of ['1', '1.25', '1.75', '2', '2.25']) {
        type(gap, text);
        wait(50);
      }
      http.expectNone(configure);
      wait(SETTLE_MS);
      const call = http.expectOne(configure);
      expect(call.request.body).toEqual({ inputs: { ...build.inputs, [gap]: '2.25' } });
      expect(clean(el.querySelector('.updating')!)).toBe('Updating');
      reply(call, snapped);
      expect(clean(el.querySelector('.updating')!)).toBe('');
    });

    it('ST03_AC2 a newer change cancels the older call, so the page shows the newer answer', () => {
      type(gap, '1');
      wait(SETTLE_MS);
      const first = http.expectOne(configure);
      type(gap, '2');
      expect(first.cancelled).toBe(true); // its answer can never arrive late
      wait(SETTLE_MS);
      reply(http.expectOne(configure), threeByFour);

      expect(viewer()!.parts()).toEqual(threeByFour.parts);
      expect(clean(el.querySelector('.summary')!)).toBe(summaryOf(threeByFour));
    });

    it("ST03_AC3 the engine's notice shows beside Gap, Gap shows the value it used as 1 1/2, and the notice goes when Gap changes", () => {
      type(gap, snapped.notices[0].rawValue!);
      wait(SETTLE_MS);
      reply(http.expectOne(configure), snapped);

      const control = el.querySelector(`[data-key="${gap}"]`)!;
      const box = () => el.querySelector<HTMLInputElement>(`#value-${gap}`)!;
      expect(clean(control.querySelector('.notice')!)).toBe(snapped.notices[0].message);
      expect(box().value).toBe('1 1/2'); // the engine's text for the 1.5 it used (TW-GC-07)

      // + steps from the value the engine used, not from the text: 1.5 → 1.75, shown as sent until the answer.
      control.querySelector<HTMLButtonElement>('button.step[aria-label^="Increase"]')!.click();
      harness.detectChanges();
      expect(box().value).toBe('1.75');
      expect(el.querySelector(`[data-key="${gap}"] .notice`)).toBeNull();
    });

    it('ST03_AC4 an invalid answer keeps the last model and summary, dimmed, with its error beside its input', () => {
      const error = invalid.validation.find((v) => v.severity === 'error')!;
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), invalid);

      expect(viewer()!.parts()).toEqual(build.parts);
      expect(clean(el.querySelector('.summary')!)).toBe(summaryOf(build));
      expect(el.querySelector('.model')!.classList).toContain('stale');
      expect(clean(el.querySelector('.stale-note')!)).toBe('Showing your last working design');
      expect(clean(el.querySelector(`[data-key="${error.inputKey}"] .error`)!)).toBe(error.message);
      expect(el.querySelector('app-plan-figures')!.classList).toContain('stale'); // its sizes are the old build's too
    });

    it('CR10_AC7 an invalid answer keeps At a glance and Dimensions showing the last working design, faded', () => {
      const before = clean(el.querySelector('.glance')!);
      const sizes = clean(el.querySelector('.dims')!);
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), invalid);

      expect(clean(el.querySelector('.glance')!)).toBe(before);
      expect(clean(el.querySelector('.dims')!)).toBe(sizes);
      for (const part of ['.glance dl', '.dims', 'app-plan-figures']) expect(el.querySelector(part)!.closest('.stale, .glance.stale, .dims.stale') ?? el.querySelector(part + '.stale')).not.toBeNull();
    });

    it('CR10_AC7 an invalid answer keeps At a glance and Dimensions on the last working design, faded', () => {
      const glance = clean(el.querySelector('.glance')!);
      const dims = clean(el.querySelector('.dims')!);
      expect(el.querySelector('.glance.stale, .dims.stale')).toBeNull();
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), invalid);

      expect(clean(el.querySelector('.glance')!)).toBe(glance);
      expect(clean(el.querySelector('.dims')!)).toBe(dims);
      expect(el.querySelector('.glance')!.classList).toContain('stale');
      expect(el.querySelector('.dims')!.classList).toContain('stale');
    });

    it('ST03_Req5 an ok answer with no parts is no model either: the last one stays, dimmed', () => {
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), { ...threeByFour, parts: [] });

      expect(viewer()!.parts()).toEqual(build.parts);
      expect(el.querySelector('.model')!.classList).toContain('stale');
    });

    it('ST03_AC4 a build over the max height is an ordinary answer: the new model shows, not dimmed', () => {
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), overHeight);

      expect(overHeight.outcome).toBe('ok');
      expect(viewer()!.parts()).toEqual(overHeight.parts);
      expect(el.querySelector('.model')!.classList).not.toContain('stale');
      expect(el.querySelector('.stale-note')).toBeNull();
    });

    it('ST03_AC5 a failed call keeps the last model and the typed value, and Try again re-sends the current values', () => {
      type(gap, '2');
      wait(SETTLE_MS);
      http.expectOne(configure).flush('down', { status: 502, statusText: 'Bad Gateway' });
      harness.detectChanges();

      expect(viewer()!.parts()).toEqual(build.parts);
      expect(el.querySelector<HTMLInputElement>(`#value-${gap}`)!.value).toBe('2');
      const retry = [...el.querySelectorAll<HTMLButtonElement>('.failed button')].find((b) => clean(b) === 'Try again')!;
      expect(clean(el.querySelector('.failed p')!)).toBe("That update didn't go through.");

      retry.click();
      harness.detectChanges();
      expect(el.querySelector('.failed')).toBeNull();
      wait(SETTLE_MS);
      const again = http.expectOne(configure);
      expect(again.request.body).toEqual({ inputs: { ...build.inputs, [gap]: '2' } });
      reply(again, snapped);
    });

    it('ST03_AC6 a good answer goes to the same viewer, which changes in place rather than being made again', () => {
      const before = viewer();
      type(gap, '1');
      wait(SETTLE_MS);
      reply(http.expectOne(configure), threeByFour);

      expect(viewer()).toBe(before);
      expect(viewer()!.parts()).toEqual(threeByFour.parts);
      expect(viewer()!.extent()).toEqual(threeByFour.extent);
    });

    // EP-Plan-Page/ST-08: the limit box. The page hands the viewer each check's limit and whether that check failed.
    describe('limit box', () => {
      const limit = (axis: Axis, value: number, label: string) => ({
        axis,
        value,
        valueText: `${value}"`,
        label,
      });
      const check = (limitOf: Check['limit'], status: Check['status']): Check => ({
        code: 'MADE_UP',
        status,
        title: 'Made up',
        detail: null,
        inputKey: null,
        view: null,
        limit: limitOf,
        values: {},
        fix: null,
      });
      /** The default build with these made-up checks. */
      const withChecks = (...checks: Check[]): ConfigureResponse => ({ ...build, checks });
      function change(answer: ConfigureResponse, text = '1') {
        type(gap, text);
        wait(SETTLE_MS);
        reply(http.expectOne(configure), answer);
      }

      it('ST08_AC1 a check with a height limit gives the viewer a grey "Max height" limit', () => {
        const height = limit('y', 70, 'Max height');
        change(withChecks(check(height, 'ok')));

        expect(viewer()!.limits()).toEqual([{ ...height, failed: false }]);
      });

      it('ST08_AC2 the recorded over-height build gives a failed limit, and the model is not dimmed', () => {
        const failed = overHeight.checks.find((c) => c.status === 'fail' && c.limit)!;
        change(overHeight);

        expect(viewer()!.limits()).toEqual([{ ...failed.limit, failed: true }]);
        expect(el.querySelector('.model')!.classList).not.toContain('stale');
      });

      it('ST08_AC3 with both limits and only the width check failed, only the width limit is failed', () => {
        const height = limit('y', 90, 'Max height');
        const width = limit('x', 60, 'Max width');
        change(withChecks(check(height, 'ok'), check(width, 'fail')));

        expect(viewer()!.limits()).toEqual([
          { ...height, failed: false },
          { ...width, failed: true },
        ]);
      });

      it('ST08_AC4 a limit cleared by the next answer leaves no limits for the viewer', () => {
        change(overHeight);
        expect(viewer()!.limits()).toHaveLength(1);

        change(build, '2');
        expect(viewer()!.limits()).toEqual([]);
      });

      it('ST08_AC5 an answer whose checks carry no limit gives the viewer none', () => {
        expect(build.checks.every((c) => !c.limit)).toBe(true);
        expect(viewer()!.limits()).toEqual([]);
        expect(el.querySelectorAll('app-parts-viewer .limit:not([hidden])')).toHaveLength(0);
      });
    });
  });

  describe('ST-04 the address holds your design', () => {
    const threeByFour = threeByFourJson as unknown as ConfigureResponse;
    const snapped = snappedJson as unknown as ConfigureResponse;
    const configure = '/api/v1/plans/tote-wall/configure';
    // TW-GC-03's non-default values, read from the endpoint's own recording, in the engine's key order.
    const query = Object.entries(threeByFour.inputs)
      .filter(([k, v]) => v !== (build.inputs as Record<string, string>)[k])
      .map(([k, v]) => `${k}=${v}`)
      .join('&');
    const url = () => TestBed.inject(Location).path();

    /** Opens an address, answers the plan's two calls with `result`, and returns the body the configure call carried. */
    async function openWith(address: string, result: ConfigureResponse) {
      await open(address);
      http.expectOne('/api/v1/plans/tote-wall').flush(detail);
      const call = http.expectOne(configure);
      const body = call.request.body;
      call.flush(result);
      harness.detectChanges();
      await harness.fixture.whenStable();
      return body;
    }

    it('ST04_AC1 only default values leave the address with no query; a changed value adds its key', async () => {
      await openWith('/tote-wall', build);
      expect(url()).toBe('/tote-wall');

      vi.useFakeTimers();
      const box = el.querySelector<HTMLInputElement>('#value-bays')!;
      box.value = '3';
      box.dispatchEvent(new Event('change'));
      harness.detectChanges();
      vi.advanceTimersByTime(SETTLE_MS);
      vi.useRealTimers();
      http.expectOne(configure).flush({ ...build, inputs: { ...build.inputs, bays: '3' } });
      harness.detectChanges();
      await harness.fixture.whenStable();
      expect(url()).toBe('/tote-wall?bays=3');
    });

    it('ST04_AC2 an address with TW-GC-03 sends exactly those values first, and the settings show them', async () => {
      const body = await openWith(`/tote-wall?${query}`, threeByFour);
      expect(body).toEqual({ inputs: Object.fromEntries(query.split('&').map((p) => p.split('='))) });
      expect(el.querySelector<HTMLInputElement>('#value-bays')!.value).toBe('3');
      expect(el.querySelector<HTMLInputElement>('#value-rows')!.value).toBe('4');
      expect(url()).toBe(`/tote-wall?${query}`);
    });

    it("ST04_AC3 an address the engine changes shows the engine's value and notice, and no error", async () => {
      const clamped: ConfigureResponse = {
        ...build,
        inputs: { ...build.inputs, bays: '8' },
        notices: [{ ...snapped.notices[0], inputKey: 'bays', kind: 'clamped', rawValue: '99', usedValue: '8' }],
      };
      await openWith('/tote-wall?bays=99', clamped);
      expect(el.querySelector<HTMLInputElement>('#value-bays')!.value).toBe('8');
      expect(clean(el.querySelector('[data-key="bays"] .notice')!)).toBe(clamped.notices[0].message);
      expect(el.querySelector('app-not-found')).toBeNull();
      expect(url()).toBe('/tote-wall?bays=8');
    });

    it('ST04_AC4 changing the tote from Custom to a named one takes the custom sizes out of the address', async () => {
      const custom: ConfigureResponse = {
        ...build,
        inputs: { ...build.inputs, tote: 'custom', customDepth: '28' },
      };
      await openWith('/tote-wall?tote=custom&customDepth=28', custom);
      expect(url()).toBe('/tote-wall?tote=custom&customDepth=28');

      vi.useFakeTimers();
      const select = el.querySelector<HTMLSelectElement>('#value-tote')!;
      select.value = build.inputs['tote' as keyof typeof build.inputs] as string;
      select.dispatchEvent(new Event('change'));
      harness.detectChanges();
      vi.advanceTimersByTime(SETTLE_MS);
      vi.useRealTimers();
      http.expectOne(configure).flush(build); // the engine's answer for a named tote has no custom sizes
      harness.detectChanges();
      await harness.fixture.whenStable();
      expect(url()).toBe('/tote-wall');
    });

    it('ST04_AC5 an unknown key is dropped from the address after load', async () => {
      await openWith('/tote-wall?foo=1&bays=3', { ...build, inputs: { ...build.inputs, bays: '3' } });
      expect(url()).toBe('/tote-wall?bays=3');
    });

    it('ST04_AC6 several changes add no history entries, so Back leaves the page', async () => {
      await openWith('/tote-wall', build);
      const entries = history.length;
      for (const bays of ['3', '2']) {
        vi.useFakeTimers();
        const box = el.querySelector<HTMLInputElement>('#value-bays')!;
        box.value = bays;
        box.dispatchEvent(new Event('change'));
        harness.detectChanges();
        vi.advanceTimersByTime(SETTLE_MS);
        vi.useRealTimers();
        http.expectOne(configure).flush({ ...build, inputs: { ...build.inputs, bays } });
        harness.detectChanges();
        await harness.fixture.whenStable();
      }
      expect(url()).toBe('/tote-wall?bays=2');
      expect(history.length).toBe(entries);
    });
  });

  describe('CR-10 the top of the page: steps, at a glance, dimensions, how it goes together', () => {
    // The recorded answer has letters, step captions and a board layout (EP-Tote-Wall/CR-09); captions are set here too so these tests don't depend on it.
    const lettered: ConfigureResponse = { ...build, steps: build.steps.map((s) => ({ ...s, caption: 'Words.' })) };
    const drawable = lettered; // captions on every step, and the recorded answer already has a board layout
    const texts = (selector: string) => [...el.querySelectorAll(selector)].map(clean);
    const cellsOf = () => texts('.glance .cell dt');
    const cell = (key: string) => [...el.querySelectorAll('.glance .cell')].find((c) => clean(c.querySelector('dt')!).toLowerCase() === key);

    it('CR10_AC1 UAT: the top row, kicker, lead, At a glance, Dimensions and How it goes together show in the board order, samples tagged', async () => {
      env.drafts = true;
      await open('/tote-wall');
      answer('tote-wall', detail, build);

      expect(texts('.steps li').map((t) => t.replace(/^\d/, ''))).toEqual(['Plan', '', 'Build']);
      expect(el.querySelector('.steps [aria-current="step"]')).not.toBeNull();
      expect(clean(el.querySelector('.kicker')!)).toBe('Free plan · Garage and home'); // PP-D3: the list's own words
      expect(clean(el.querySelector('.lead')!)).toBe(plans[0].summary);
      expect([...el.querySelectorAll('button')].map(clean)).not.toContain('Save');
      const order = ['a.back', '.steps', '.kicker', 'h1', '.glance', '.dimensions', '.assembly'].map((s) => el.querySelector(s)!);
      order.slice(1).forEach((next, i) => {
        expect(order[i].compareDocumentPosition(next) & Node.DOCUMENT_POSITION_FOLLOWING, `${i}`).toBeTruthy();
      });
      expect(cellsOf()).toEqual(['size', 'holds', 'time', 'skill', 'people', 'cost']);
      expect(el.querySelectorAll('.glance [role="note"]')).toHaveLength(1); // Cost is still a sample
      expect(cell('time')!.querySelector('[role="note"]')).toBeNull();
      expect(el.querySelector('.assembly .letters [role="note"]')).toBeNull();
      expect(texts('.assembly .letter')).toEqual(['A', 'B', 'C', 'D', 'E']);
    });

    it('CR10_AC2 production: Size is the extent, Time and Skill the plan their own, and no People or Cost cell', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...build, glance: undefined });

      expect(cellsOf()).toEqual(['size', 'holds', 'time', 'skill']);
      const e = build.extent!;
      expect(clean(cell('size')!.querySelector('.value')!)).toBe(`${e.widthText} × ${e.heightText} × ${e.depthText}`);
      expect(clean(cell('time')!.querySelector('.value')!)).toBe(detail.time);
      expect(clean(cell('skill')!.querySelector('.value')!)).toBe(detail.skillText);
      expect(clean(cell('holds')!.querySelector('.value')!)).toBe('20 Totes');
      expect(el.querySelector('.glance [role="note"]')).toBeNull();
    });

    it('CR27_AC2 Holds uses the summary values marked by the plan', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, {
        ...build,
        summary: build.summary.map((value) =>
          value.kind === 'single' ? { ...value, showInHolds: value.key === 'boardLength' } : value,
        ),
      });

      expect(clean(cell('holds')!.querySelector('.value')!)).toBe("8' Boards");
    });

    it('CR10_Req3 a glance fact from the server replaces the plan-detail cell with its key and adds the others', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, {
        ...build,
        glance: [{ key: 'skill', value: 'Beginner+', note: 'A note.' }, { key: 'people', value: '2' }],
      } as ConfigureResponse);

      expect(cellsOf()).toEqual(['size', 'holds', 'time', 'skill', 'people']);
      expect(texts('.glance .cell').map((t) => t.replace(/\s/g, ''))).toContain('skillBeginner+Anote.');
      expect(el.querySelector('.glance [role="note"]')).toBeNull();
    });

    it('CR10_AC3 with letters, How it goes together lists each cut letter once, in order, with name and count, and no reference part', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...lettered, assembly: undefined });

      // One name for the parts of a letter, whatever their numbers and sides (the recorded part names are per part).
      expect(texts('.assembly .letter')).toEqual(['A', 'B', 'C', 'D', 'E']);
      expect(texts('.assembly .what')).toEqual(['Upright × 10', 'Rail × 40', 'Top stringer × 2', 'Bottom stringer × 2', 'Back brace × 2']);
      expect(el.querySelector('.assembly')!.textContent).not.toContain('Greenmade'); // the tote is a reference part
    });

    it('CR27_AC2 a shared cut names both jobs beside the combined quantity', async () => {
      await open('/tote-wall');
      const parts = lettered.parts.filter((p) => p.letter === 'C' || p.letter === 'B' && p.id.startsWith('rail-b1-r1-'));
      answer('tote-wall', detail, {
        ...lettered,
        parts: parts.map((p) => ({ ...p, partNumber: 'S-01', letter: 'C' })),
        assembly: undefined,
      });

      expect(texts('.assembly .what')).toEqual(['Top stringer / Left rail / Right rail × 4']);
    });

    it('CR10_AC3 two-letter names sort after single letters', async () => {
      await open('/tote-wall');
      let n = 0;
      answer('tote-wall', detail, { ...lettered, parts: lettered.parts.map((p) => (p.letter ? { ...p, letter: n++ ? p.letter : 'AA' } : p)) });

      expect(texts('.assembly .letter').at(-1)).toBe('AA');
    });

    it('CR10_AC4 UAT: Start building opens the build guide with the plan page\'s own query', async () => {
      env.drafts = true;
      await open('/tote-wall?bays=3');
      http.expectOne('/api/v1/plans/tote-wall').flush(detail);
      http.expectOne('/api/v1/plans/tote-wall/configure').flush({ ...build, inputs: { ...build.inputs, bays: '3' } });
      harness.detectChanges();
      await harness.fixture.whenStable();
      harness.detectChanges();

      const hrefs = [...el.querySelectorAll('a.start, .steps a')].map((a) => a.getAttribute('href'));
      expect(hrefs).toEqual(['/tote-wall/build?bays=3', '/tote-wall/build?bays=3', '/tote-wall/build?bays=3']);
      expect(TestBed.inject(Location).path()).toBe('/tote-wall?bays=3');
    });

    it('CR10_AC5 production: no Build link and no Start building until the answer has step captions and a board layout', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...build, steps: build.steps.map((s) => ({ ...s, caption: undefined })) }); // no step captions
      expect(el.querySelector('.steps, a.start')).toBeNull();
    });

    it('CR10_AC5 production: with captions and a board layout the Build step and Start building show, and nothing needs a draft', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, drawable);
      expect(el.querySelector('.steps a')!.getAttribute('href')).toBe('/tote-wall/build');
      expect(el.querySelector('a.start')!.textContent).toContain('Start building');
    });

    it('CR10_AC5 production: a board layout alone is not enough', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...drawable, boardLayout: [] });
      expect(el.querySelector('.steps, a.start')).toBeNull();
    });

    it('CR10_AC6 Dimensions lists every summary item in the response order, with the summary line\'s text', async () => {
      await open('/tote-wall');
      answer('tote-wall');

      const items = [...el.querySelectorAll('.dims > div')];
      expect(items.map((i) => clean(i.querySelector('dt')!))).toEqual(build.summary.map((v) => v.label));
      build.summary.forEach((v, i) => {
        if (v.kind === 'single') expect(clean(items[i].querySelector('dd')!)).toBe(v.text);
        else expect(items[i].querySelectorAll('tbody tr')).toHaveLength(v.rows.length);
      });
      // The summary line's own text, for the same singles.
      const line = clean(el.querySelector('.summary')!);
      for (const v of build.summary.filter((x) => x.kind === 'single')) expect(line).toContain(v.text);
    });

    it('CR10_Req6 a made-up plan gets every section with no front-end change', async () => {
      const madeUp: PlanSummary = { ...plans[0], id: 'made-up', name: 'Made-up Shelf', category: 'Storage', summary: 'A shelf.', area: 'workshop' };
      await open('/made-up', [madeUp]);
      answer('made-up', { ...detail, ...madeUp, inputs: [detail.inputs[0]], showcase: [] }, lettered);

      expect(clean(el.querySelector('.kicker')!)).toBe('Free plan · Workshop');
      expect(el.querySelector('.glance')).not.toBeNull();
      expect(el.querySelector('.dimensions')).not.toBeNull();
      expect(el.querySelector('.assembly')).not.toBeNull();
    });
  });

  describe('CR-12 shopping list and estimate', () => {
    const invalid = invalidJson as unknown as ConfigureResponse;
    const shop = build.shopping!;
    const configure = '/api/v1/plans/tote-wall/configure';
    const tables = () => [...el.querySelectorAll('app-shopping-list table')];
    const rows = (table: Element) => [...table.querySelectorAll('tbody tr')];
    const priceBox = (item: string) => el.querySelector<HTMLInputElement>(`app-shopping-list input[aria-label^="Price each, ${item}"]`)!;
    const links = () => [...el.querySelectorAll<HTMLAnchorElement>('app-shopping-list td.link a')].map((a) => a.getAttribute('href'));
    const estimate = () => clean(el.querySelector('app-shopping-list .amount')!);
    const bar = () => el.querySelector('.estimate-bar');
    const inCents = (cents: number) => '$' + (cents / 100).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    /** Types a price into its box and leaves it. */
    function price(box: HTMLInputElement, text: string) {
      box.value = text;
      box.dispatchEvent(new Event('change'));
      harness.detectChanges();
    }
    /** A fresh page, as after a reload: nothing is kept but the browser's storage. */
    async function reload() {
      http.verify();
      TestBed.resetTestingModule();
      TestBed.configureTestingModule({
        providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([{ path: ':planId', component: PlanPage }])],
      });
      http = TestBed.inject(HttpTestingController);
      await open('/tote-wall');
      answer('tote-wall');
    }

    it('CR12_AC1 one table per group shows its lines in order with quantity, item, use, price, line total and link', async () => {
      await open('/tote-wall');
      answer('tote-wall');

      expect(tables()).toHaveLength(shop.groups.length);
      expect([...el.querySelectorAll('app-shopping-list h3')].map(clean)).toEqual(
        shop.groups.map((g) => (g.note ? `${g.title} · ${g.note}` : g.title)),
      );
      shop.groups.forEach((g, i) => {
        const lines = rows(tables()[i]);
        expect(lines).toHaveLength(g.lines.length);
        g.lines.forEach((l, j) => {
          const cells = [...lines[j].children];
          expect(clean(cells[0])).toBe(String(l.quantity));
          expect(clean(cells[1])).toBe(l.use ? l.item + l.use : l.item); // two block lines, so no space between them in the text
          expect((cells[2].querySelector('input') as HTMLInputElement).value).toBe((l.priceEach! / 100).toFixed(2));
          expect(clean(cells[3])).toBe(inCents(l.quantity * l.priceEach!));
          const link = cells[4].querySelector('a')!;
          expect(link.getAttribute('href')).toBe(l.links.find((k) => k.store === 'home-depot')?.url ?? l.links[0].url);
          expect(link.getAttribute('target')).toBe('_blank');
          expect(clean(link)).toContain('(opens in a new tab)');
        });
      });
      expect(el.querySelector('app-shopping-list input')!.getAttribute('inputmode')).toBe('decimal');
    });

    it("CR12_AC2 Lowe's switches every link, and the choice is still there on a fresh page", async () => {
      await open('/tote-wall');
      answer('tote-wall');
      const lowes = [...el.querySelectorAll<HTMLButtonElement>('.segmented button')].find((b) => clean(b) === "Lowe's")!;
      lowes.click();
      harness.detectChanges();

      expect(lowes.getAttribute('aria-pressed')).toBe('true');
      shop.groups.flatMap((g) => g.lines).forEach((l, i) => {
        expect(links()[i]).toBe(l.links.find((k) => k.store === 'lowes')?.url ?? l.links[0].url);
      });
      expect(localStorage.getItem('c1x-store')).toBe('lowes');

      await reload();
      expect(clean(el.querySelector('app-shopping-list .segmented [aria-pressed="true"]')!)).toBe("Lowe's");
      expect(links()[0]).toBe(shop.groups[0].lines[0].links.find((k) => k.store === 'lowes')!.url);
    });

    it('CR12_AC3 a price set to 0 gives a $0.00 line, a lower estimate, and survives a reload', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      const first = shop.groups[0].lines[0];
      expect(estimate()).toBe('About $142.34');

      price(priceBox(first.item), '0');

      expect(clean(rows(tables()[0])[0].children[3])).toBe('$0.00');
      expect(estimate()).toBe(`About $${((shop.estimate - first.quantity * first.priceEach!) / 100).toFixed(2)}`);
      expect(clean(el.querySelector('.bar-amount')!)).toBe(estimate());
      expect(JSON.parse(localStorage.getItem('c1x-prices')!)).toEqual({ [first.id]: 0 });

      await reload();
      expect(priceBox(first.item).value).toBe('0.00');

      // "Reset prices" puts the server's guess back.
      el.querySelector<HTMLButtonElement>('.reset')!.click();
      harness.detectChanges();
      expect(priceBox(first.item).value).toBe((first.priceEach! / 100).toFixed(2));
      expect(estimate()).toBe('About $142.34');
      expect(el.querySelector('.reset')).toBeNull();
    });

    it('CR12_AC3 a price that is not dollars and cents is put back', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      const first = shop.groups[0].lines[0];
      const box = priceBox(first.item);
      price(box, 'cheap');
      expect(box.value).toBe((first.priceEach! / 100).toFixed(2));
      expect(localStorage.getItem('c1x-prices')).toBeNull();
    });

    it("CR12_AC4 with no edits the estimate is the response's, with cents, in the table and the bar", async () => {
      await open('/tote-wall');
      answer('tote-wall');

      const dollars = `About $${(shop.estimate / 100).toFixed(2)}`;
      expect(estimate()).toBe(dollars);
      expect(clean(el.querySelector('.bar-amount')!)).toBe(dollars);
    });

    it('CR12_AC5 the commission line shows once when affiliate is true', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...build, shopping: { ...shop, affiliate: true } });
      expect(el.textContent!.match(/C1X earns a small commission from these store links\./g)).toHaveLength(1);
    });

    it('CR12_AC5 no commission line when affiliate is false', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      expect(shop.affiliate).toBe(false);
      expect(el.textContent).not.toContain('C1X earns a small commission');
    });

    it('CR12_AC6 a failed answer replaces the tables and the bar with the fix line', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      vi.useFakeTimers();
      const box = el.querySelector<HTMLInputElement>('app-plan-settings input')!;
      box.value = '99';
      box.dispatchEvent(new Event('change'));
      harness.detectChanges();
      vi.advanceTimersByTime(SETTLE_MS);
      vi.useRealTimers();
      http.expectOne(configure).flush(invalid);
      harness.detectChanges();

      expect(clean(el.querySelector('.fix')!)).toBe('× Fix the problem under Size your tote wall to see this list.');
      expect(tables()).toHaveLength(0);
      expect(bar()).toBeNull();
      expect(clean(el.querySelector('app-shopping-list h2')!)).toBe('Shopping list');
    });

    it('CR12_AC7 the bar shows once the model has scrolled off, and hides while a size input has focus', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      // The bar follows the page's scroll: say where the model's bottom edge is, then scroll.
      const seen = (bottom: number) => {
        vi.spyOn(el.querySelector('.model')!, 'getBoundingClientRect').mockReturnValue({ bottom } as DOMRect);
        dispatchEvent(new Event('scroll'));
        harness.detectChanges();
      };
      const shown = () => bar()!.classList.contains('shown');
      expect(shown()).toBe(false); // the model is still in view

      seen(-20);
      expect(shown()).toBe(true);

      const input = el.querySelector<HTMLInputElement>('app-plan-settings input')!;
      input.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
      harness.detectChanges();
      expect(shown()).toBe(false);

      input.dispatchEvent(new FocusEvent('focusout', { bubbles: true }));
      harness.detectChanges();
      expect(shown()).toBe(true);

      seen(900); // below the model, not past it
      expect(shown()).toBe(false);
    });

    it('CR12_AC8 a response with no shopping draws no list and no bar', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...build, shopping: null });

      expect(el.querySelector('app-shopping-list')).toBeNull();
      expect(bar()).toBeNull();
    });
  });

  describe('CR-14 a paid plan: the buy panel, the preview limits and the after-buying page', () => {
    const pricing = { access: 'paid', priceCents: 1500, priceNowCents: 750, build: 'firstBuild' } as const;
    const paid: PlanDetail = { ...detail, ...pricing, priceNotes: ['Half off until the first build is done'] };
    const paidList = plans.map((p) => (p.id === 'tote-wall' ? { ...p, ...pricing } : p)) as PlanSummary[];
    const texts = (selector: string) => [...el.querySelectorAll(selector)].map(clean);
    const paidPage = async (extras: Partial<PlanDetail> = {}) => {
      env.drafts = true;
      await open('/tote-wall', paidList);
      answer('tote-wall', {
        ...paid,
        caution: { title: 'Check first', items: ['A stud wall.'] },
        includes: [{ figure: '9', text: 'parts' }],
        ...extras,
      }, { ...build, locked: !extras.owned });
    };
    const press = (label: string) => {
      [...el.querySelectorAll('button')].find((b) => clean(b) === label)!.click();
      harness.detectChanges();
    };

    it('CR15_AC4 CR14_AC1 a free plan draws no paid state, and the page is the free plan\'s', async () => {
      env.drafts = true;
      await open('/tote-wall');
      answer('tote-wall');

      for (const selector of ['.buy', '.caution', '.includes', '.corrections', '.owned-toggle', '.preview-note']) expect(el.querySelector(selector), selector).toBeNull();
      expect(clean(el.querySelector('.kicker')!)).toBe('Free plan · Garage and home');
      expect(el.querySelector('app-plan-settings')!.textContent).toContain('More options');
      expect(el.querySelector('a.start')).not.toBeNull();
      expect(viewer()!.watchLimit()).toBeNull();
    });

    it('CR14_AC2 The plan shows the price with cents, the buy button, the Stripe and refund text and the resend link', async () => {
      await paidPage();

      const buy = el.querySelector('.buy')!;
      expect(clean(buy.querySelector('h2')!)).toBe('The plan');
      expect(clean(buy.querySelector('.price')!)).toBe('$7.50');
      expect(clean(buy.querySelector('.buy-button')!)).toBe('Buy the plan · $7.50');
      expect(buy.textContent).toContain(
        "Stripe sells the plan for C1X and handles the payment and any sales tax. US and Canada for now. If the plan isn't what you expected, email within 30 days for a full refund.",
      );
      const resend = [...buy.querySelectorAll('a')].find((a) => clean(a) === 'Get my plans back')!;
      expect(resend.getAttribute('href')).toBe('/resend');
      expect(buy.textContent).toContain('Already bought?');
      expect(clean(buy.querySelector('.price-notes li')!)).toBe('Half off until the first build is done');
      expect(clean(el.querySelector('.kicker')!)).toBe('$7.50 · Garage and home');
      expect(clean(el.querySelector('.corrections a')!)).toBe('Corrections');
      expect(el.querySelector('.corrections a')!.getAttribute('href')).toBe('/corrections#tote-wall');
      expect(clean(el.querySelector('.includes h2')!)).toBe("What's in the plan");
      expect(clean(el.querySelector('.caution h2')!)).toBe('Check first');
    });

    it('CR14_Req5 the plan detail sends price notes, a caution and includes: they are shown as supplied', async () => {
      await paidPage({
        priceNotes: ['Launch price'],
        caution: { title: 'Before you buy', items: ['A stud wall.'] },
        includes: [{ figure: '9', text: 'parts' }],
      });

      expect(texts('.price-notes li')).toEqual(['Launch price']);
      expect(clean(el.querySelector('.caution h2')!)).toBe('Before you buy');
      expect(texts('.caution li')).toEqual(['A stud wall.']);
      expect(texts('.includes li span')).toEqual(['9', 'parts']);
      expect(el.querySelector('.buy [role="note"], .caution [role="note"], .includes [role="note"]')).toBeNull();
    });

    it('CR15_AC1 CR15_AC3 before buying the full size panel shows and build details stay hidden', async () => {
      await paidPage();

      const settings = el.querySelector('app-plan-settings')!;
      expect(settings.querySelector('.size-grid')).not.toBeNull();
      expect(clean(settings.querySelector('.preview-note')!)).toBe('Buy the plan for the cut list and build steps at this size.');
      expect(settings.querySelector('.stepper')).not.toBeNull();
      expect(settings.querySelector('.more')).not.toBeNull();
      expect(texts('.dimensions dt')).toEqual(['Wide', 'Tall', 'Deep']);
      expect(viewer()!.showPartDimensions()).toBe(false);
      expect(el.querySelector('a.start, .steps a')).toBeNull();
      expect(el.querySelector('[href$="/build"]')).toBeNull();
      expect(el.querySelector('#cut, .cut-list, [aria-labelledby="cutb-h"]')).toBeNull(); // the cut list lives on the build page
      expect(el.querySelector('#go-h')).toBeNull(); // no "Ready to build" card either
      // The model and shopping list are still the plan's (the same page as the free plan's, req 2).
      expect(viewer()!.parts()).toEqual(build.parts);
      expect(el.querySelector('app-shopping-list')).not.toBeNull();
      expect(el.querySelector('.dimensions')).not.toBeNull();
      expect(el.querySelector('.assembly')).not.toBeNull();
    });

    it('CR14_AC3 a paid plan whose description fails to load still previews, from the plans list price', async () => {
      env.drafts = true;
      await open('/tote-wall', paidList);
      http.expectOne('/api/v1/plans/tote-wall').flush('down', { status: 502, statusText: 'Bad Gateway' });
      http.expectOne('/api/v1/plans/tote-wall/configure').flush(build);
      harness.detectChanges();

      expect(el.querySelector('a.start, [href$="/build"]')).toBeNull();
      expect(viewer()!.watchLimit()).toBe(2);
    });

    it('CR14_AC4 watch is limited to two steps before purchase', async () => {
      await paidPage();
      expect(viewer()!.watchLimit()).toBe(2);
    });

    it('CR14_AC4 server ownership opens the plan and full watch sequence', async () => {
      await paidPage({ owned: true });
      expect(viewer()!.watchLimit()).toBeNull();
      expect(clean(el.querySelector('.buy')!)).toBe('You own this plan.');
      expect(el.querySelector('.buy-button, .includes, .preview-note, .owned-toggle')).toBeNull();
      expect(el.querySelector('app-plan-settings .stepper')).not.toBeNull();
      expect(clean(el.querySelector('a.start')!)).toBe('Start building →');
      expect(el.querySelector('.steps a')).not.toBeNull();
    });

    it('ST03_AC1 checkout failure leaves the plan in place with a retry message', async () => {
      await paidPage();
      press('Buy the plan · $7.50');
      expect(el.querySelector<HTMLButtonElement>('.buy-button')!.disabled).toBe(true);
      http.expectOne('/api/v1/plans/tote-wall/checkout').flush(null, { status: 502, statusText: 'Bad Gateway' });
      harness.detectChanges();
      expect(clean(el.querySelector('.buy-message')!)).toBe("Checkout didn't open. Try again.");
      expect(el.querySelector<HTMLButtonElement>('.buy-button')!.disabled).toBe(false);
    });

    it('ST03_AC1 a checkout conflict refreshes ownership and the design', async () => {
      await paidPage();
      press('Buy the plan · $7.50');
      http.expectOne('/api/v1/plans/tote-wall/checkout').flush(null, { status: 409, statusText: 'Conflict' });
      http.expectOne('/api/v1/plans/tote-wall').flush({ ...paid, owned: true });
      const refresh = http.expectOne('/api/v1/plans/tote-wall/configure');
      expect(refresh.request.body).toEqual({ inputs: build.inputs });
      refresh.flush({ ...build, locked: false });
      harness.detectChanges();
      expect(el.querySelector('a.start')).not.toBeNull();
      expect(el.querySelector('.buy-button')).toBeNull();
    });

    it('ST03_AC2 a missing claim removes its return ID and keeps the preview', async () => {
      await open('/tote-wall?session_id=cs_missing', paidList);
      answer('tote-wall', paid, { ...build, locked: true });
      http.expectOne('/api/v1/purchases/claim').flush(null, { status: 404, statusText: 'Not Found' });
      harness.detectChanges();
      expect(TestBed.inject(Location).path()).toBe('/tote-wall');
      expect(el.querySelector('.preview-note')).not.toBeNull();
      expect(clean(el.querySelector('.buy-message')!)).toBe('');
    });

    it('ST03_AC5 ST03_AC6 production shows the live buy panel with no sample toggle or paid samples', async () => {
      await open('/tote-wall', paidList);
      answer('tote-wall', paid, { ...build, locked: true });

      expect(clean(el.querySelector('.buy del')!)).toBe('$15.00');
      expect(clean(el.querySelector('.buy .price')!)).toBe('$7.50');
      expect(el.querySelector('.owned-toggle, .buy [role="note"], .corrections, .caution, .includes')).toBeNull();
      expect(el.querySelector('app-plan-settings .preview-note')).not.toBeNull();
      expect(el.querySelector('a.start, .steps a')).toBeNull();
    });
  });

  it('ST10_AC4 a wall-hung plan shows its notice word for word under the settings', async () => {
    await open('/tote-wall');
    answer('tote-wall', { ...detail, wallHung: true, wallHungNotice: 'The notice, as the server sends it.' } as PlanDetail);
    expect(clean(el.querySelector('app-plan-settings ~ .wall-notice')!)).toBe('The notice, as the server sends it.');
  });

  it('ST10_AC5 the tote wall shows no wall notice', async () => {
    await open('/tote-wall');
    answer('tote-wall');
    expect(el.querySelector('.wall-notice')).toBeNull();
  });

  describe('CR-13 tools, ready to build, finishing, questions, more plans, share and the PDF box', () => {
    const headings = () => [...el.querySelectorAll('main h2')].map(clean);
    const tag = (section: string) => el.querySelector(`${section} [role="note"]`);
    const other = (id: string, name: string, priceCents: number | null): PlanSummary =>
      ({ ...plans[0], id, name, summary: `About ${name}.`, access: priceCents === null ? 'free' : 'paid', priceCents, priceNowCents: priceCents }) as PlanSummary;
    const withoutContent = { ...detail, tools: undefined, finishing: undefined, questions: undefined };
    const withContent: PlanDetail = {
      ...detail,
      tools: [
        { name: 'Hand saw', needed: 'required', use: 'Cuts the boards.', cheaper: 'A borrowed saw.' },
        { name: 'Pencil', needed: 'helpful', use: 'Marks the boards.' },
      ],
      finishing: [{ title: 'Sand it.', text: 'Edges first.' }],
      questions: [{ question: 'Why?', answer: 'Because.' }],
    };

    it('CR13_AC1 UAT: with no tools, finishing or questions the sections show their samples tagged; production draws none of them or the PDF box', async () => {
      env.drafts = true;
      await open('/tote-wall');
      answer('tote-wall', withoutContent);
      expect(headings()).toEqual(expect.arrayContaining(['Get this sized plan as a PDF', 'Tools', 'Ready to build', 'Finishing', 'Questions', 'Share this build']));
      for (const s of ['.pdf', '[aria-labelledby="tools-h"]', '[aria-labelledby="fin-h"]', '[aria-labelledby="faq-h"]']) {
        expect(el.querySelector(s)?.parentElement?.querySelector('.sample-tag'), s).not.toBeNull();
      }
      // None on Ready to build, More plans or Share this build.
      expect(tag('[aria-labelledby="go-h"]')).toBeNull();
      expect(tag('[aria-labelledby="share-title-inline"]')).toBeNull();
      // Board order: the shopping list, the PDF box, Tools, Ready to build, Finishing, Questions, Share this build.
      const order = ['app-shopping-list', '.pdf', '[aria-labelledby="tools-h"]', '[aria-labelledby="go-h"]', '[aria-labelledby="fin-h"]', '[aria-labelledby="faq-h"]', '#share-build'];
      order.slice(1).forEach((s, i) => {
        expect(el.querySelector(order[i])!.compareDocumentPosition(el.querySelector(s)!) & Node.DOCUMENT_POSITION_FOLLOWING, s).toBeTruthy();
      });
    });

    it('CR13_AC1 production: Tools, Finishing, Questions and the PDF box are not drawn; Share this build is', async () => {
      await open('/tote-wall');
      answer('tote-wall', withoutContent);
      for (const h of ['Get this sized plan as a PDF', 'Tools', 'Finishing', 'Questions']) expect(headings(), h).not.toContain(h);
      expect(headings()).toContain('Share this build');
      expect(el.querySelector('.sample-tag')).toBeNull();
    });

    /** CR13_AC2 in either environment: the plan's own tools, finishing and questions, with no Sample tag on them. */
    async function showsPlanContent(drafts: boolean) {
      env.drafts = drafts;
      await open('/tote-wall');
      answer('tote-wall', withContent);
      const rows = [...el.querySelectorAll('[aria-labelledby="tools-h"] li')];
      expect(rows.map((r) => clean(r.querySelector('h3')!))).toEqual(['Hand saw', 'Pencil']);
      const parts = (row: Element) => [...row.querySelectorAll('h3, .need, p')].map(clean);
      expect(parts(rows[0])).toEqual(['Hand saw', 'Required', 'Cuts the boards.', 'Cheaper: A borrowed saw.']);
      expect(parts(rows[1])).toEqual(['Pencil', 'Helpful', 'Marks the boards.']); // no "Cheaper:" without one
      expect(clean(el.querySelector('[aria-labelledby="fin-h"] p')!)).toBe('Sand it. Edges first.');
      expect(clean(el.querySelector('.faq button span')!)).toBe('Why?');
      // Only the PDF box is still a draft, so it is the one Sample tag in UAT.
      expect(el.querySelectorAll('app-plan-tail .sample-tag')).toHaveLength(drafts ? 1 : 0);
      expect(el.querySelector('.pdf')?.parentElement?.querySelector('.sample-tag') != null).toBe(drafts);
    }
    it('CR13_AC2 a plan with tools shows one row each, "Cheaper:" only where there is one, no Sample tag (production)', () => showsPlanContent(false));
    it('CR13_AC2 a plan with tools shows one row each, "Cheaper:" only where there is one, no Sample tag (UAT)', () => showsPlanContent(true));

    it('CR13_AC3 UAT: pressing Download the PDF or Email it sends nothing and the button says it is coming', async () => {
      env.drafts = true;
      await open('/tote-wall');
      answer('tote-wall');
      const buttons = () => [...el.querySelectorAll<HTMLButtonElement>('.pdf button')];
      expect(buttons().map(clean)).toEqual(['Download the PDF', 'Email it']);
      expect(clean(el.querySelector('.pdf label')!)).toBe('Or email it to me');
      buttons()[0].click();
      harness.detectChanges();
      expect(buttons().map(clean)).toEqual(['Coming in a later release', 'Email it']);
      buttons()[1].click();
      harness.detectChanges();
      expect(buttons().map(clean)).toEqual(['Download the PDF', 'Coming in a later release']);
      // http.verify() in afterEach: no request was made.
    });

    it('CR13_AC4 More plans shows the other live plans with their names, words and prices, up to three, in the list order', async () => {
      const list = [plans[0], other('a', 'Plan A', 1000), { ...other('soon', 'Not yet', 500), status: 'coming' } as PlanSummary, other('b', 'Plan B', null), other('c', 'Plan C', 1500), other('d', 'Plan D', 2000)];
      await open('/tote-wall', list);
      answer('tote-wall');
      await harness.fixture.whenStable();
      for (const id of ['a', 'c']) http.expectOne(`/api/v1/plans/${id}/configure`).flush(build);
      const cards = [...el.querySelectorAll('[aria-labelledby="more-h"] .more > li')];
      const parts = (card: Element) => [...card.querySelectorAll('.pill, h3, p.blurb, .look, .see, .tile > p')].map(clean);
      expect(cards.map(parts)).toEqual([
        ['$10.00', 'Plan A', 'About Plan A.', 'Unlock · $10.00 →'],
        ['Plan B', 'About Plan B.', 'See the plan →'],
        ['$15.00', 'Plan C', 'About Plan C.', 'Unlock · $15.00 →'],
      ]);
      expect(cards[0].querySelector('a')!.getAttribute('href')).toBe('/a');
    });

    it('CR13_AC4 More plans is not drawn when no other plan is live', async () => {
      await open('/tote-wall', [plans[0], { ...other('soon', 'Not yet', 500), status: 'coming' } as PlanSummary]);
      answer('tote-wall');
      expect(headings()).not.toContain('More plans');
    });

    it('CR13_AC5 Copy link in Share this build copies the current address and says Copied, with the shared component', async () => {
      const writeText = vi.fn().mockResolvedValue(undefined);
      vi.stubGlobal('navigator', { ...navigator, clipboard: { writeText } });
      await open('/tote-wall');
      answer('tote-wall');
      const section = el.querySelector('#share-build')!;
      expect(clean(section.querySelector('h2')!)).toBe('Share this build');
      expect(clean(section.querySelector('.address')!)).toBe(document.location.href);
      section.querySelector<HTMLButtonElement>('.btn-orange')!.click();
      await harness.fixture.whenStable();
      harness.detectChanges();
      expect(writeText).toHaveBeenCalledWith(document.location.href);
      expect(clean(section.querySelector('.btn-orange')!)).toBe('Copied');
      expect(clean(section.querySelector('[role="status"]')!)).toBe('Copied');
    });

    it('CR13_AC6 a question opens its answer: aria-expanded true and the plus becomes a minus', async () => {
      env.drafts = true;
      await open('/tote-wall');
      answer('tote-wall');
      const first = el.querySelector<HTMLButtonElement>('.faq button')!;
      const answerOf = () => document.getElementById(first.getAttribute('aria-controls')!)!;
      expect(first.getAttribute('aria-expanded')).toBe('false');
      expect(answerOf().hidden).toBe(true);
      first.click();
      harness.detectChanges();
      expect(first.getAttribute('aria-expanded')).toBe('true');
      expect(answerOf().hidden).toBe(false);
      expect(clean(first.querySelector('.plus')!)).toBe('−');
      first.click();
      harness.detectChanges();
      expect(first.getAttribute('aria-expanded')).toBe('false');
    });

    it('CR13_Req3 Ready to build follows CR-10: it shows in UAT, and in production only once the build page can draw the plan', async () => {
      await open('/tote-wall');
      answer('tote-wall', detail, { ...build, steps: build.steps.map((s) => ({ ...s, caption: '' })) }); // no step words: no build page yet
      expect(headings()).not.toContain('Ready to build');
      expect([...el.querySelectorAll('a')].map(clean)).not.toContain('Start building →');
    });

    it('CR13_Req7 the top row keeps its Share link dialog; the page draws the same component inline for Share this build', async () => {
      await open('/tote-wall');
      answer('tote-wall');
      expect(el.querySelectorAll('app-share-link')).toHaveLength(2);
      expect(el.querySelectorAll('dialog')).toHaveLength(1);
      expect(el.querySelector('#share-build button.close')).toBeNull(); // no dialog chrome inline
    });
  });
});
