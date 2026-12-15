// EP-Model-Viewer/ST-03: the home page's plans and hero model come from the API.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import planJson from '../../../testing/fixtures/tote-wall-plan.json';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import threeByFourJson from '../../../testing/fixtures/tote-wall-3x4.json';
import fiveWideJson from '../../../testing/fixtures/tote-wall-5x5.json';
import onTheWallJson from '../../../testing/fixtures/tote-wall-on-the-wall.json';
import { PartsViewer } from '../../viewer/parts-viewer';
import { Home } from './home';

const plans = plansJson as unknown as PlanSummary[];
const plan = planJson as unknown as PlanDetail;
const build = defaultJson as unknown as ConfigureResponse;
/** The recorded answer for each showcase preset, by its name. */
const showcaseBuilds: Record<string, ConfigureResponse> = {
  Default: build,
  'Three by four': threeByFourJson as unknown as ConfigureResponse,
  'Five wide': fiveWideJson as unknown as ConfigureResponse,
  'On the wall': onTheWallJson as unknown as ConfigureResponse,
};
const message = 'The model is taking a break. Try again in a moment.';
const down = { status: 502, statusText: 'Bad Gateway' };

describe('Home', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Home>;
  let el: HTMLElement;
  let reducedMotion: boolean;

  beforeEach(() => {
    reducedMotion = false;
    // jsdom has neither. The viewer never counts as on screen, so nothing is drawn here.
    vi.stubGlobal('matchMedia', (query: string) => ({
      matches: query.includes('reduced-motion') ? reducedMotion : true,
      addEventListener: () => {},
      removeEventListener: () => {},
    }));
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    // These tests aren't about the showcase (ST-08 tests are below): answer its plan call with no builds.
    http
      .match((r) => r.method === 'GET' && /^\/api\/v1\/plans\/[^/]+$/.test(r.url))
      .forEach((r) => r.flush({ ...plan, showcase: [] }));
    http.verify();
    vi.useRealTimers();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  /** Shows the page. Tests that don't use `answer` call this first. */
  function open(): void {
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  }

  const listCall = () => http.expectOne('/api/v1/plans');
  const configureCall = (id = 'tote-wall') => http.expectOne(`/api/v1/plans/${id}/configure`);
  const viewer = (): PartsViewer | undefined =>
    fixture.debugElement.query(By.directive(PartsViewer))?.componentInstance;
  const text = (selector: string) => el.querySelector(selector)?.textContent?.trim();
  const arrow = (name: string) =>
    el.querySelector<HTMLButtonElement>(`button[aria-label="${name} plan"]`)!;

  function answer(list: PlanSummary[] = plans, result: ConfigureResponse = build): void {
    open();
    listCall().flush(list);
    configureCall().flush(result);
    fixture.detectChanges();
  }

  it('ST06_AC2 the hero viewer is given the response\'s own extent to frame by', () => {
    answer();
    expect(viewer()!.extent()).toEqual(build.extent);
  });

  it('ST03_AC1 the hero viewer receives exactly the parts of the default build', () => {
    open();
    listCall().flush(plans);
    const call = configureCall();
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual({}); // no inputs: the default build
    fixture.detectChanges();
    expect(viewer()).toBeUndefined(); // loading: no model and no apology yet
    expect(el.textContent).not.toContain(message);

    call.flush(build);
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(viewer()!.mode()).toBe('hero');
    expect(viewer()!.offsetX()).toBe(48);
  });

  it('ST03_AC2 one live plan shows with the two placeholders, captioned 01 / 03', () => {
    answer();

    const dots = [...el.querySelectorAll('.dot-btn')].map((d) => d.getAttribute('aria-label'));
    expect(dots).toEqual(['Tote storage wall', 'Workbench (in the shop)', 'Lumber cart (in the shop)']);
    expect(text('.caption')).toBe('01 / 03 · Tote storage wall');
    expect(el.querySelector('.cta-row a')!.getAttribute('href')).toBe('/tote-wall');
    expect(text('.cta-row a')).toBe('Configure the tote storage wall');
  });

  it('ST03_AC2 coming plans in the catalog are not listed (MV-D6)', () => {
    answer([...plans, { ...plans[0], id: 'later', name: 'Later', status: 'coming' }]);
    configureCall('later').flush(build); // its card on the page draws it; the switcher still skips it

    expect(text('.caption')).toBe('01 / 03 · Tote storage wall');
  });

  it('ST03_Req1 other live plans are fetched once (their card asks), and picking one reuses that', () => {
    answer([...plans, { ...plans[0], id: 'cart', name: 'Cart' }]);
    const cartCall = configureCall('cart'); // the plan's card on the page asks, once
    const cartParts = build.parts.slice(0, 2);
    cartCall.flush({ ...build, parts: cartParts });

    arrow('Next').click(); // no second call (http.verify)
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(cartParts);

    arrow('Previous').click(); // back to the first: no second call (http.verify)
    arrow('Next').click();
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(cartParts);
  });

  it('ST03_Req3 a coming plan scales the model away and swaps the button for "in the shop"', () => {
    answer();

    arrow('Previous').click(); // wraps to the last one
    fixture.detectChanges();

    expect(text('.caption')).toBe('03 / 03 · Lumber cart · in the shop');
    expect(viewer()!.hidden()).toBe(true);
    expect(text('.soon-name')).toBe('Lumber cart');
    expect(el.querySelector('.cta-row a')).toBeNull();
  });

  it('ST03_AC3 a failed configure call shows the empty state', () => {
    open();
    listCall().flush(plans);
    configureCall().flush('down', down); // an unhandled error would fail the test run
    fixture.detectChanges();

    expect(el.textContent).toContain(message);
    expect(el.querySelector('.cta-row a')).not.toBeNull();
    arrow('Next').click(); // the rest of the page still works
    fixture.detectChanges();
    expect(text('.soon-name')).toBe('Workbench');
  });

  it('ST03_Req5 an invalid result shows the empty state', () => {
    answer(plans, { ...build, outcome: 'invalid', parts: [] });

    expect(el.textContent).toContain(message);
  });

  it('ST03_Req5 a failed plan list shows the empty state and no switcher', () => {
    open();
    listCall().flush('down', down);
    fixture.detectChanges();

    expect(el.textContent).toContain(message);
    expect(el.querySelector('.switcher-row')).toBeNull();
    expect(el.querySelector('h1')).not.toBeNull();
  });

  // ---- EP-Home-and-About/ST-06: plans, About teaser, retired strips ----

  const anchors = () => [...el.querySelectorAll('a')];

  it('ST06_AC1 one live plan: heading, "All plans →" and one card with its pill and button', () => {
    answer();

    expect(text('#projects h2')).toBe('Projects to build with C1X');
    const all = anchors().find((a) => a.textContent?.trim() === 'All plans →')!;
    expect(all.getAttribute('href')).toBe('/plans');
    const cards = el.querySelectorAll('#projects app-plan-card');
    expect(cards.length).toBe(1);
    expect(cards[0].textContent).toContain('Free');
    expect(cards[0].textContent).toContain(plans[0].name);
    expect(cards[0].textContent).toContain(plans[0].summary);
    expect(cards[0].textContent).toContain('Plan your build');
  });

  it('ST06_AC1 a list of four shows exactly the first three, in list order', () => {
    const four = ['a', 'b', 'c', 'd'].map((id) => ({ ...plans[0], id, name: `Plan ${id}` }));
    open();
    listCall().flush(four);
    fixture.detectChanges();
    for (const id of ['a', 'b', 'c']) http.expectOne(`/api/v1/plans/${id}/configure`).flush(build);
    fixture.detectChanges();

    const names = [...el.querySelectorAll('#projects .name')].map((n) => n.textContent?.trim());
    expect(names).toEqual(['Plan a', 'Plan b', 'Plan c']);
    expect(el.querySelectorAll('#projects h3').length).toBe(3);
  });

  it('ST06_AC2 the About teaser reads as designed and links to /about and /about#coffee', () => {
    answer();

    expect(text('#about-c1x h2')).toBe('About');
    expect(text('#about-c1x .story')).toContain('C1X started with one wall of tote shelving in my own basement.');
    expect(text('#about-c1x .sign-off')).toBe('— Robert');
    const more = anchors().find((a) => a.textContent?.trim() === 'More about C1X →')!;
    expect(more.getAttribute('href')).toBe('/about');
    expect(text('#about-c1x h3')).toBe('Fueled by coffee.');
    const coffee = anchors().find((a) => a.textContent?.trim() === 'Buy me a coffee')!;
    expect(coffee.getAttribute('href')).toBe('/about#coffee');
  });

  it('ST06_AC3 no /share link and none of the retired words', () => {
    answer();

    expect(anchors().filter((a) => a.getAttribute('href')?.startsWith('/share'))).toEqual([]);
    for (const gone of ['Built with C1X', 'Be the first', 'What you take to the shop', 'Measure twice', 'Show us your build']) {
      expect(el.textContent).not.toContain(gone);
    }
  });

  // ---- EP-Model-Viewer/ST-08: the hero cycles the plan's showcase builds ----

  const planCall = () => http.expectOne('/api/v1/plans/tote-wall');
  /** Whether the page started its 6 s cycle (jsdom's own animation timers are ignored). */
  const cycleStarted = (spy: { mock: { calls: unknown[][] } }) =>
    spy.mock.calls.some(([, ms]) => ms === 6000);
  /** The configure call for one showcase preset: its own inputs in the request. */
  const presetCall = (name: string) => {
    const inputs = plan.showcase.find((p) => p.name === name)!.inputs;
    return http.expectOne(
      (r) => r.url.endsWith('/configure') && JSON.stringify(r.body) === JSON.stringify({ inputs }),
    );
  };

  /**
   * The page with the default build drawn and the plan's showcase answered, each other preset with its
   * recorded build unless `failing` names it. Fake timers are on before the cycle can start.
   */
  function showcase(names: string[], failing: string[] = []): void {
    vi.useFakeTimers();
    answer();
    planCall().flush({ ...plan, showcase: plan.showcase.filter((p) => names.includes(p.name)) });
    for (const name of names.slice(1)) {
      if (failing.includes(name)) presetCall(name).flush('down', down);
      else presetCall(name).flush(showcaseBuilds[name]);
    }
    fixture.detectChanges();
  }

  /** Lets 6 s pass and shows what the viewer was handed. */
  function nextBuild() {
    vi.advanceTimersByTime(6000);
    fixture.detectChanges();
    return viewer()!.parts();
  }

  it('ST08_AC1 every 6 s the viewer gets the next preset\'s parts, then back to the first', () => {
    showcase(['Default', 'Three by four', 'Five wide']);

    expect(viewer()!.parts()).toEqual(build.parts);
    vi.advanceTimersByTime(5999);
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(build.parts); // not yet
    expect(nextBuild()).toEqual(showcaseBuilds['Three by four'].parts);
    expect(viewer()!.extent()).toEqual(showcaseBuilds['Three by four'].extent);
    vi.advanceTimersByTime(6000);
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(showcaseBuilds['Five wide'].parts);
    expect(nextBuild()).toEqual(build.parts);
  });

  it('CR15_AC1 no caption names the build or its size while the showcase cycles', () => {
    showcase(['Default', 'Three by four', 'Five wide']);
    const switcher = () => text('.switcher');

    for (let i = 0; i < 3; i++) {
      expect(el.querySelector('.build-caption')).toBeNull();
      expect(switcher()).not.toMatch(/Default|Three by four|Five wide|totes|wide/);
      expect(text('.caption')).toBe('01 / 03 · Tote storage wall');
      nextBuild();
    }
  });

  it('ST08_AC2 a preset that fails is skipped and the cycle goes on without a console error', () => {
    const error = vi.spyOn(console, 'error');
    showcase(['Default', 'Three by four', 'Five wide'], ['Three by four']);

    expect(nextBuild()).toEqual(showcaseBuilds['Five wide'].parts);
    expect(nextBuild()).toEqual(build.parts);
    expect(error).not.toHaveBeenCalled();
  });

  it('ST08_Req4 a preset that comes back invalid is skipped', () => {
    vi.useFakeTimers();
    answer();
    planCall().flush({ ...plan, showcase: plan.showcase.slice(0, 3) });
    presetCall('Three by four').flush({ ...showcaseBuilds['Three by four'], outcome: 'invalid', parts: [] });
    presetCall('Five wide').flush(showcaseBuilds['Five wide']);
    fixture.detectChanges();

    expect(nextBuild()).toEqual(showcaseBuilds['Five wide'].parts);
  });

  it('ST08_Req4 with no other usable preset the default build stays and nothing cycles', () => {
    const timer = vi.spyOn(globalThis, 'setInterval');
    showcase(['Default', 'Three by four'], ['Three by four']);

    expect(cycleStarted(timer)).toBe(false);
    expect(nextBuild()).toEqual(build.parts);
  });

  it('ST08_Req4 a plan with no showcase shows the default build and nothing cycles', () => {
    const timer = vi.spyOn(globalThis, 'setInterval');
    answer();
    planCall().flush({ ...plan, showcase: [] });
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(cycleStarted(timer)).toBe(false);
  });

  it('ST08_Req4 a failed plan call leaves the default build', () => {
    answer();
    planCall().flush('down', down);
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
  });

  describe('ST08_AC3 a hidden page', () => {
    const tab = (hidden: boolean) => {
      Object.defineProperty(document, 'hidden', { configurable: true, get: () => hidden });
      document.dispatchEvent(new Event('visibilitychange'));
      fixture.detectChanges();
    };
    afterEach(() => delete (document as { hidden?: boolean }).hidden);

    it('asks for no showcase build and changes nothing until it is visible again', () => {
      vi.useFakeTimers();
      open();
      tab(true);
      listCall().flush(plans);
      configureCall().flush(build);
      fixture.detectChanges();
      http.expectNone('/api/v1/plans/tote-wall'); // no showcase call while hidden

      tab(false);
      planCall().flush({ ...plan, showcase: plan.showcase.slice(0, 2) });
      presetCall('Three by four').flush(showcaseBuilds['Three by four']);
      fixture.detectChanges();

      expect(nextBuild()).toEqual(showcaseBuilds['Three by four'].parts);
    });

    it('asks for the plan again after a failed call, once the page is seen again', () => {
      answer();
      planCall().flush('down', down);
      fixture.detectChanges();

      tab(true);
      tab(false);
      planCall().flush({ ...plan, showcase: [] }); // asked again (expectOne)
    });

    it('holds the current build while hidden and carries on from it', () => {
      showcase(['Default', 'Three by four', 'Five wide']);
      expect(nextBuild()).toEqual(showcaseBuilds['Three by four'].parts);

      tab(true);
      vi.advanceTimersByTime(60_000);
      fixture.detectChanges();
      expect(viewer()!.parts()).toEqual(showcaseBuilds['Three by four'].parts);

      tab(false);
      expect(nextBuild()).toEqual(showcaseBuilds['Five wide'].parts);
    });
  });

  it('ST08 switcher: visiting a coming plan and coming back keeps the build the live plan was on', () => {
    showcase(['Default', 'Three by four', 'Five wide']);
    expect(nextBuild()).toEqual(showcaseBuilds['Three by four'].parts);

    arrow('Previous').click(); // wraps to a coming plan: no model, no cycling
    fixture.detectChanges();
    arrow('Next').click();
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(showcaseBuilds['Three by four'].parts);
  });

  it('ST08_Req5 a hero scrolled out of view pauses the cycle and resumes where it left off', () => {
    let seen: (entries: { isIntersecting: boolean }[]) => void = () => {};
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        constructor(private readonly callback: typeof seen) {}
        // The viewer watches its canvas the same way; only the page's own watcher (on the stage) is wanted.
        observe(target: Element): void {
          if (target.classList.contains('stage')) seen = this.callback;
        }
        disconnect(): void {}
      },
    );
    showcase(['Default', 'Three by four', 'Five wide']);
    expect(nextBuild()).toEqual(showcaseBuilds['Three by four'].parts);

    seen([{ isIntersecting: false }]);
    fixture.detectChanges();
    vi.advanceTimersByTime(60_000);
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(showcaseBuilds['Three by four'].parts);

    seen([{ isIntersecting: true }]);
    fixture.detectChanges();
    expect(nextBuild()).toEqual(showcaseBuilds['Five wide'].parts);
  });

  it('ST08_AC4 reduced motion draws only the first preset and starts no timer', () => {
    reducedMotion = true;
    const timer = vi.spyOn(globalThis, 'setInterval');
    answer();
    planCall().flush(plan); // all four presets listed; none of the others is configured (http.verify)
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(cycleStarted(timer)).toBe(false);
  });
});
