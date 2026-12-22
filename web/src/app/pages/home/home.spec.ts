// EP-Home-and-About/ST-04: the home opener. The first live plan's default build, drawn from the API, resized by one
// orange handle that drives the plan's first number input. (The drawing itself, the layout at both sizes, the
// no-3D picture and reduced motion are browser tests: e2e/home.spec.ts.)
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse, PlanDetail, PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import planJson from '../../../testing/fixtures/tote-wall-plan.json';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import { PartsViewer } from '../../viewer/parts-viewer';
import { Home } from './home';

const plans = plansJson as unknown as PlanSummary[];
const plan = planJson as unknown as PlanDetail;
const build = defaultJson as unknown as ConfigureResponse; // TW-GC-01: 4 bays, 91 1/2" wide
const message = 'The model is taking a break. Try again in a moment.';
const down = { status: 502, statusText: 'Bad Gateway' };

/** The recorded default build as the engine would answer a different number of bays: the width text is the part that changes. */
function baysAnswer(bays: number): ConfigureResponse {
  return {
    ...build,
    inputs: { ...build.inputs, bays: String(bays) },
    extent: { ...build.extent!, widthText: `${bays * 20 + 11} 1/2"` },
  };
}

describe('Home opener', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Home>;
  let el: HTMLElement;

  beforeEach(() => {
    // jsdom has neither. The viewer never counts as on screen, so nothing is drawn here.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => {}, removeEventListener: () => {} }));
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
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  const viewer = (): PartsViewer | undefined => fixture.debugElement.query(By.directive(PartsViewer))?.componentInstance;
  const text = (selector: string) => el.querySelector(selector)?.textContent?.trim();
  const handle = () => el.querySelector<HTMLElement>('[role="slider"]');
  const configures = () => http.match((r) => r.method === 'POST' && r.url.endsWith('/configure'));

  /** Shows the page and answers the list, the plan's description and its default build. */
  function load(list: PlanSummary[] = plans, first: ConfigureResponse | 'fails' = build): void {
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/v1/plans').flush(list);
    if (list.length === 0) return fixture.detectChanges();
    http.expectOne('/api/v1/plans/tote-wall').flush(plan);
    const call = http.expectOne('/api/v1/plans/tote-wall/configure');
    expect(call.request.body).toEqual({}); // no inputs: the default build
    first === 'fails' ? call.flush(null, down) : call.flush(first);
    fixture.detectChanges();
  }

  /** The one configure call out, answered with this many bays; the page is checked after. */
  function answerBays(bays: number): void {
    const call = http.expectOne('/api/v1/plans/tote-wall/configure');
    expect(call.request.body).toEqual({ inputs: { bays: String(bays) } }); // everything else stays at its default
    call.flush(baysAnswer(bays));
    fixture.detectChanges();
  }

  function press(key: string): void {
    handle()!.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true }));
    fixture.detectChanges();
  }

  const width = (bays: number) => `${bays * 20 + 11} 1/2"`;
  const caption = (widthText: string) => `Fig. 1  Tote storage wall, ${widthText} wide`;

  it('ST04_AC1 opens on "Build it to fit." with the default build, its width label and its caption', () => {
    load();

    expect(text('h1')).toBe('Build it to fit.');
    expect(viewer()!.parts()).toEqual(build.parts);
    expect(viewer()!.extent()).toEqual(build.extent);
    expect(viewer()!.mode()).toBe('hero');
    expect(text('app-parts-viewer .dimension')).toBe('91 1/2"'); // the engine's text for 91.5 in
    expect(text('.caption')).toBe(caption('91 1/2"'));
    expect(el.querySelector('canvas')!.getAttribute('aria-label')).toBe(
      '3D model of the Tote storage wall, 91 1/2" wide. Drag to turn it.',
    );
    expect(text('.hint')).toBe('Drag the orange handle, or use the arrow keys, to change the width.');
  });

  // ---- EP-Home-and-About/ST-06: plans, About teaser, retired strips ----

  const anchors = () => [...el.querySelectorAll('a')];

  it('ST06_AC1 one live plan: heading, "All plans →" and one card with its pill and button', () => {
    load(); // the card and the opener share one default-build call (http.verify)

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
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/v1/plans').flush(four);
    fixture.detectChanges();
    http.expectOne('/api/v1/plans/a').flush(plan); // the opener's plan: the first live one
    for (const id of ['a', 'b', 'c']) http.expectOne(`/api/v1/plans/${id}/configure`).flush(build);
    fixture.detectChanges();

    const names = [...el.querySelectorAll('#projects .name')].map((n) => n.textContent?.trim());
    expect(names).toEqual(['Plan a', 'Plan b', 'Plan c']);
    expect(el.querySelectorAll('#projects h3').length).toBe(3);
  });

  it('ST06_AC2 the About teaser reads as designed and links to /about and /about#coffee', () => {
    load();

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
    load();

    expect(anchors().filter((a) => a.getAttribute('href')?.startsWith('/share'))).toEqual([]);
    for (const gone of ['Built with C1X', 'Be the first', 'What you take to the shop', 'Measure twice', 'Show us your build']) {
      expect(el.textContent).not.toContain(gone);
    }
  });

  it('ST04_AC1 loading shows no model and no apology yet', () => {
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    expect(viewer()).toBeUndefined();
    expect(el.textContent).not.toContain(message);
    http.expectOne('/api/v1/plans');
  });

  it('ST04_AC2 the eyebrow, the three steps and the button read as approved', () => {
    load();

    expect(text('.eyebrow')).toBe('Woodworking plans, drawn to your numbers');
    expect([...el.querySelectorAll('h1')]).toHaveLength(1);
    expect([...el.querySelectorAll('.steps li')].map((li) => li.textContent!.trim())).toEqual([
      '01Pick a plan to start your build.',
      '02Adjust it to your wall, ceiling and stock.',
      '03Download the cut list, shopping list and steps.',
    ]);
    const button = el.querySelector('.cta-row a')!;
    expect(button.textContent!.trim()).toBe('Plan your build');
    expect(button.getAttribute('href')).toBe('/plans');
    // The words come before the model in the page's reading order.
    const order = [...el.querySelectorAll('.opener > *')].map((e) => e.className);
    expect(order.indexOf('opener-text')).toBeLessThan(order.indexOf('model'));
  });

  it('ST04_AC3 the handle is a slider with the input\'s own label and limits, and says the width', () => {
    load();

    const slider = handle()!;
    expect(slider.getAttribute('aria-label')).toBe('Bays');
    expect(slider.getAttribute('aria-valuemin')).toBe('1');
    expect(slider.getAttribute('aria-valuemax')).toBe('8');
    expect(slider.getAttribute('aria-valuenow')).toBe('4');
    expect(slider.getAttribute('aria-valuetext')).toBe('4 bays, 91 1/2 in wide');
    expect(slider.tabIndex).toBe(0);
  });

  it('ST04_AC3 Right asks for one more bay, and the slider, the model and the caption follow the answer', () => {
    load();
    press('ArrowRight');

    answerBays(5);

    expect(handle()!.getAttribute('aria-valuenow')).toBe('5');
    expect(handle()!.getAttribute('aria-valuetext')).toBe(`5 bays, ${width(5).replace('"', ' in')} wide`);
    expect(text('.caption')).toBe(caption(width(5)));
    expect(viewer()!.extent()!.widthText).toBe(width(5));
  });

  it('ST04_AC3 End and Home jump to the limits, Page Up and Page Down step two', () => {
    load();

    press('End');
    answerBays(8);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('8');
    expect(text('.caption')).toBe(caption(width(8)));

    press('Home');
    answerBays(1);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('1');
    expect(text('.caption')).toBe(caption(width(1)));

    press('PageUp');
    answerBays(3);
    press('PageDown');
    expect(configures()).toHaveLength(0); // 1 again: already held
    expect(handle()!.getAttribute('aria-valuenow')).toBe('1');
  });

  it('ST04_AC3 a value already fetched makes no second request', () => {
    load();
    press('ArrowRight');
    answerBays(5);

    press('ArrowLeft'); // back to the default build, which the page already holds
    expect(configures()).toHaveLength(0);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('4');
    expect(text('.caption')).toBe(caption('91 1/2"'));

    press('ArrowRight'); // and 5 again
    expect(configures()).toHaveLength(0);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('5');
    expect(text('.caption')).toBe(caption(width(5)));
  });

  it('ST04_AC3 the limits hold: nothing is asked past 1 or 8', () => {
    load();
    press('End');
    answerBays(8);
    press('ArrowRight');
    press('PageUp');
    press('Home');
    answerBays(1);
    press('ArrowLeft');
    press('PageDown');
    expect(configures()).toHaveLength(0);
  });

  /** A pointer event as the handle gets it (jsdom has no PointerEvent). */
  function pointer(type: string, clientX: number): void {
    handle()!.dispatchEvent(new MouseEvent(type, { clientX, button: 0, bubbles: true }));
    fixture.detectChanges();
  }

  it('ST04_AC4 dragging two bay widths to the left drops the value by two and shows that build', () => {
    // The viewer says the 4-bay build is 400 px wide on screen: 100 px to a bay.
    vi.spyOn(PartsViewer.prototype, 'edge').mockReturnValue({ x: 700, y: 300, width: 400 });
    HTMLElement.prototype.setPointerCapture = () => {};
    load();

    pointer('pointerdown', 700);
    pointer('pointermove', 500); // two bay widths to the left
    pointer('pointerup', 500);
    answerBays(2);

    expect(handle()!.getAttribute('aria-valuenow')).toBe('2');
    expect(viewer()!.extent()!.widthText).toBe(width(2));
  });

  it('ST04_AC4 a drag to the right adds bays, and a drag too small for a bay changes nothing', () => {
    vi.spyOn(PartsViewer.prototype, 'edge').mockReturnValue({ x: 700, y: 300, width: 400 });
    HTMLElement.prototype.setPointerCapture = () => {};
    load();

    pointer('pointerdown', 700);
    pointer('pointermove', 740); // under half a bay
    expect(configures()).toHaveLength(0);
    pointer('pointermove', 910); // two bays and a bit
    pointer('pointerup', 910);
    answerBays(6);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('6');
  });

  it('ST04_AC5 two quick changes whose answers return out of order end on the later value', () => {
    load();
    press('ArrowRight');
    const first = http.expectOne('/api/v1/plans/tote-wall/configure');
    press('ArrowRight');
    const second = http.expectOne('/api/v1/plans/tote-wall/configure');
    expect([first.request.body, second.request.body]).toEqual([{ inputs: { bays: '5' } }, { inputs: { bays: '6' } }]);

    second.flush(baysAnswer(6));
    first.flush(baysAnswer(5)); // the older answer arrives last
    fixture.detectChanges();

    expect(handle()!.getAttribute('aria-valuenow')).toBe('6');
    expect(viewer()!.extent()!.widthText).toBe(width(6));
    expect(text('.caption')).toBe(caption(width(6)));
  });

  it('ST04_AC6 an empty plans list shows the quiet message, no handle and a working button', () => {
    const error = vi.spyOn(console, 'error');
    load([]);

    expect(text('app-parts-viewer .empty')).toBe(message);
    expect(handle()).toBeNull();
    expect(el.querySelector('.hint')).toBeNull();
    expect(el.querySelector('.cta-row a')!.getAttribute('href')).toBe('/plans');
    expect(error).not.toHaveBeenCalled();
  });

  it('ST04_AC6 a failing configure call shows the quiet message and no handle', () => {
    const error = vi.spyOn(console, 'error');
    load(plans, 'fails');

    expect(text('app-parts-viewer .empty')).toBe(message);
    expect(handle()).toBeNull();
    expect(error).not.toHaveBeenCalled();
  });

  it('ST04_AC6 a later value that fails keeps the build on screen and puts the handle back', () => {
    load();
    press('ArrowRight');
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(null, down);
    fixture.detectChanges();

    expect(handle()!.getAttribute('aria-valuenow')).toBe('4');
    expect(viewer()!.extent()).toEqual(build.extent);
    expect(el.textContent).not.toContain(message);
    press('ArrowRight'); // a failure isn't kept: asking for 5 again tries again
    answerBays(5);
    expect(handle()!.getAttribute('aria-valuenow')).toBe('5');
  });

  it('ST04_AC6 a plan whose description did not load still shows its model, without a handle', () => {
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
    http.expectOne('/api/v1/plans').flush(plans);
    http.expectOne('/api/v1/plans/tote-wall').flush(null, { status: 500, statusText: 'Server Error' });
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(build);
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(handle()).toBeNull();
  });

  it('ST04_AC4 the sway is held while the handle is hovered, focused or dragged, and goes on after', () => {
    HTMLElement.prototype.setPointerCapture = () => {};
    load();
    const fire = (type: string) => {
      handle()!.dispatchEvent(new MouseEvent(type, { button: 0, bubbles: false }));
      fixture.detectChanges();
    };
    expect(viewer()!.paused()).toBe(false);

    fire('pointerenter');
    expect(viewer()!.paused()).toBe(true);
    fire('pointerleave');
    expect(viewer()!.paused()).toBe(false);

    fire('focus');
    expect(viewer()!.paused()).toBe(true);
    fire('blur');
    expect(viewer()!.paused()).toBe(false);

    pointer('pointerdown', 0);
    expect(viewer()!.paused()).toBe(true);
    pointer('pointerup', 0);
    expect(viewer()!.paused()).toBe(false);
  });

  it('ST04_AC8 no plan switcher, arrows, dots or "01 / 03", and nothing cycles builds', () => {
    vi.useFakeTimers();
    load();
    vi.advanceTimersByTime(60_000); // ten of the old six-second turns
    fixture.detectChanges();

    expect(el.querySelector('.switcher, .arrow, .dots, .dot-btn')).toBeNull();
    expect(el.querySelector('.opener')!.textContent).not.toMatch(/\d\d \/ \d\d/);
    expect(viewer()!.parts()).toEqual(build.parts);
    // http.verify() in afterEach: no other call went out.
  });

  it('ST04_AC8 the opener reads the plan from the list: no plan name or input key is written in the page', () => {
    load(plans.map((p) => ({ ...p, name: 'Some other plan' })));
    expect(text('.caption')).toContain('Fig. 1  Some other plan, ');
  });

  // ---- EP-Home-and-About/ST-05: "How it works" and the Plan / Build band ----

  describe('ST-05 Plan it. Then build it.', () => {
    const fig1 = () => el.querySelector('.half.plan app-figure-frame')!;
    const fig2 = () => el.querySelector('.half.build app-figure-frame')!;
    const section = () => el.querySelector('app-home-explainer') as HTMLElement;
    const flat = (s: string) => s.replace(/\s+/g, ' ').trim();
    const labels = () => [...fig1().querySelectorAll('svg text')].map((t) => t.textContent);

    // The figure measures its room; jsdom has no layout, so give it one.
    beforeEach(() => vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(400));

    it('ST05_AC1 "How it works", both paragraphs and the h2 follow the opener, in that order', () => {
      load();
      const s = section();
      expect(el.querySelector('.opener')!.compareDocumentPosition(s) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
      expect(s.querySelector('.eyebrow')!.textContent).toBe('How it works');
      expect(flat(s.querySelector('.lead')!.textContent!)).toBe(
        'C1X gives you woodworking plans for your space. Enter your wall, your ceiling height and the stock you have, and the build resizes to match.',
      );
      expect(flat(s.querySelector('.sub')!.textContent!)).toBe(
        'See it in 3D before you buy a board, then build it from a guide drawn to your exact numbers. No guessing, no extra trips to the store.',
      );
      expect(s.querySelector('h2')!.textContent).toBe('Plan it.Then build it.');
      expect(s.querySelector('h2 .then')!.textContent).toBe('Then build it.');
    });

    it("ST05_AC2 FIG_01 is drawn from the build and its labels read the engine's text, none typed in", () => {
      load();
      expect(labels()).toContain(build.extent!.widthText);
      expect(labels()).toContain(build.extent!.heightText);
      expect(fig1().querySelectorAll('svg polygon').length).toBeGreaterThan(0);
      expect(fig1().querySelector('[role="group"]')!.getAttribute('aria-label')).toBe(
        'Front elevation of the tote storage wall, 91 1/2 by 84 1/2 inches',
      );
      expect(fig1().querySelector('figcaption')!.textContent).toBe('FIG_01 · overall elevation · redraws as you adjust');
      expect(fig1().querySelector('.tag')!.textContent).toBe('FIG_01');
    });

    it('ST05_AC3 a new build from the handle redraws FIG_01 with its width text and makes no request of its own', () => {
      load();
      press('ArrowRight');
      answerBays(5); // the one call is the opener's; http.verify() in afterEach finds none from FIG_01
      expect(labels()).toContain(width(5));
      expect(labels()).not.toContain(build.extent!.widthText);
    });

    it('ST05_AC4 a build that fails leaves FIG_01 saying so and the rest of the section unchanged', () => {
      load(plans, 'fails');
      expect(fig1().textContent).toContain('The drawing is taking a break.');
      expect(fig1().querySelector('svg')).toBeNull();
      // FIG_02 is drawn from the default build too (EP-Builds-and-Guide/ST-11), so it says the same.
      expect(fig2().textContent).toContain('The drawing is taking a break.');
      expect(section().querySelectorAll('dl .row').length).toBe(10);
    });

    it('ST05_AC5 all ten rows show with their notes, and nothing in the section says Soon', () => {
      load();
      const rows = [...section().querySelectorAll('dl .row')].map((r) => [
        r.querySelector('dt')!.textContent,
        r.querySelector('dd')!.textContent,
      ]);
      expect(rows).toEqual([
        ['Size it', 'bays, rows, gaps'],
        ['3D model and drawings', 'update live'],
        ['Problems caught early', 'before you buy'],
        ['Shopping list and estimate', 'your prices'],
        ['Save or share', 'one link'],
        ['Cut list', 'to 1/16 in'],
        ['Cutting diagram', 'every board'],
        ['Numbered steps', 'with drawings and 3D'],
        ['Track your progress', 'check off as you go'],
        ['Phone or print', 'PDF'],
      ]);
      expect(section().textContent).not.toMatch(/soon/i);
    });

    it('ST05_AC6 the Build half has no link or button, and FIG_02 is captioned exactly', () => {
      load();
      expect(el.querySelector('.half.build a, .half.build button')).toBeNull();
      expect(el.querySelector('.half.plan a')!.getAttribute('href')).toBe('/plans');
      expect(fig2().querySelector('figcaption')!.textContent).toBe('FIG_02 · cutting diagram · red dashes are your cuts');
      expect(fig2().querySelector('svg')!.getAttribute('aria-label')).toContain('Cutting diagram');
    });

    it('ST11_AC3 FIG_02 draws the default build\'s boards from the response', () => {
      load();
      expect(fig2().querySelectorAll('app-cut-diagram svg').length).toBeGreaterThan(1);
      expect(fig2().textContent).toContain('A · 81 1/2"');
    });
  });
});
