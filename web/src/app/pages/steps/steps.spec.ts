// EP-Builds-and-Guide/ST-03: the step player. Which plan it shows comes from the address; every step comes from the configure response.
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
import { answerSavedBuild } from '../../../testing/saved-build';
import { HealthService } from '../../core/health.service';
import { PartsViewer } from '../../viewer/parts-viewer';
import { progressKey, stepCards } from '../build/build-data';
import { designQuery } from '../plan/plan-top';
import { StepsPage } from './steps';

const build = defaultJson as unknown as ConfigureResponse;
const threeByFour = threeByFourJson as unknown as ConfigureResponse;
const detail = detailJson as unknown as PlanDetail;
const plans = plansJson as unknown as PlanSummary[];
const cards = stepCards(build).steps;

describe('StepsPage', () => {
  const env = { drafts: false };
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let el: HTMLElement;

  beforeEach(() => {
    localStorage.clear(); // progress is kept per build (ST-04): start each test with none
    env.drafts = false;
    vi.stubGlobal('IntersectionObserver', class { observe(): void {} disconnect(): void {} });
    vi.stubGlobal('ResizeObserver', class { observe(): void {} disconnect(): void {} });
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: ':planId/build/steps', component: StepsPage }]),
        { provide: HealthService, useValue: { showDrafts: () => env.drafts, load: () => {}, settled: of(true) } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
    Object.defineProperty(document, 'visibilityState', { value: 'visible', configurable: true });
  });

  const clean = (e: Element) => e.textContent!.replace(/\s+/g, ' ').trim();
  const click = (text: string) => {
    [...el.querySelectorAll<HTMLElement>('button, a')].find((b) => clean(b).includes(text))!.click();
    harness.detectChanges();
  };
  const title = () => clean(el.querySelector('h1')!);
  const announced = () => clean(el.querySelector('.sr')!);

  async function open(url = '/tote-wall/build/steps', result: ConfigureResponse = build, list: PlanSummary[] = plans) {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(list);
    const shown = { ...detail, owned: list.find((p) => p.id === detail.id)?.access === 'paid' };
    http.expectOne('/api/v1/plans/tote-wall').flush(shown);
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(result);
    harness.detectChanges();
    answerSavedBuild(http, result, shown);
    harness.detectChanges();
  }

  const model = () => harness.routeDebugElement!.query(By.directive(PartsViewer)).componentInstance as PartsViewer;
  const sheet = { ...build.parts[0], id: 'sheet', role: 'context' as const, step: null, appearance: 'lumber' as const, min: { x: 2, y: 0, z: 3 }, size: { x: 96, y: 0.75, z: 48 } };
  const withLayout: ConfigureResponse = {
    ...build,
    steps: build.steps.map((s, i) => (i === 1 ? { ...s, layout: [sheet, { ...sheet, id: 'offcut', min: { x: 100, y: 0, z: 3 } }] } : s)),
  };

  it('CR16_AC1 a step with a layout shows only the layout parts, solid, framed by their own box with no size words', async () => {
    await open(undefined, withLayout);
    click('Next');
    expect(model().parts().map((p) => [p.id, p.role])).toEqual([['layout:sheet', 'cut'], ['layout:offcut', 'cut']]);
    expect(model().extent()).toEqual({ min: { x: 2, y: 0, z: 3 }, size: { x: 194, y: 0.75, z: 48 }, widthText: '', heightText: '', depthText: '' });
  });

  it('CR16_AC2 the next and previous steps, and a jump, show the build with no layout part', async () => {
    await open(undefined, withLayout);
    const shows = (n: number) => {
      expect(model().parts()).toEqual(stepCards(withLayout).steps[n].still);
      expect(model().extent()).toEqual(build.extent);
    };
    click('Next');
    click('Next');
    shows(2);
    click('Back');
    click('Back');
    shows(0);
    click('Next');
    el.querySelectorAll<HTMLElement>('.phase')[1].click();
    harness.detectChanges();
    shows(cards.findIndex((c) => c.phaseId === 'phase-2'));
  });

  it('ST03_AC1 the player opens at step 1 of the response with its text', async () => {
    await open();
    expect(title()).toBe(cards[0].title);
    expect(clean(el.querySelector('.text')!)).toBe(cards[0].caption);
    expect(announced()).toBe(`Step 1 of ${cards.length}: ${cards[0].title}`);
  });

  it('ST03_AC1 in production a response without captions is the 404 page', async () => {
    await open('/tote-wall/build/steps', { ...build, steps: build.steps.map((s) => ({ ...s, caption: null })) });
    expect(el.querySelector('app-not-found')).not.toBeNull();
  });

  it('a size the engine can\'t build points back to the build guide instead of a blank page', async () => {
    await open('/tote-wall/build/steps', { ...build, outcome: 'invalid', parts: [] } as unknown as ConfigureResponse);
    expect(title()).toContain('Step player:');
    expect([...el.querySelectorAll('a')].some((a) => clean(a) === 'Back to the build guide')).toBe(true);
  });

  it('ST03_AC2 Next, the right arrow key and a left swipe on the card each go to the next step and announce it', async () => {
    await open();
    click('Next');
    expect(announced()).toBe(`Step 2 of ${cards.length}: ${cards[1].title}`);
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
    harness.detectChanges();
    expect(announced()).toBe(`Step 3 of ${cards.length}: ${cards[2].title}`);
    const card = el.querySelector('.card')!;
    card.dispatchEvent(new PointerEvent('pointerdown', { clientX: 300, clientY: 400 }));
    card.dispatchEvent(new PointerEvent('pointerup', { clientX: 120, clientY: 410 }));
    harness.detectChanges();
    expect(announced()).toBe(`Step 4 of ${cards.length}: ${cards[3].title}`);
    // A right swipe and the left arrow go back; a mostly vertical drag does nothing.
    card.dispatchEvent(new PointerEvent('pointerdown', { clientX: 100, clientY: 400 }));
    card.dispatchEvent(new PointerEvent('pointerup', { clientX: 300, clientY: 400 }));
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }));
    harness.detectChanges();
    expect(announced()).toBe(`Step 2 of ${cards.length}: ${cards[1].title}`);
    card.dispatchEvent(new PointerEvent('pointerdown', { clientX: 100, clientY: 100 }));
    card.dispatchEvent(new PointerEvent('pointerup', { clientX: 170, clientY: 400 }));
    harness.detectChanges();
    expect(announced()).toBe(`Step 2 of ${cards.length}: ${cards[1].title}`);
  });

  it('ST03_AC3 Next on the last step (it reads Finish) shows the finished screen, with the way back to the build guide', async () => {
    await open();
    for (let i = 0; i < cards.length - 1; i++) click('Next');
    expect(clean(el.querySelector('.nav .btn-orange')!)).toContain('Finish');
    click('Finish');
    expect(title()).toBe(`Finished: your ${detail.name}`);
    expect(clean(el.querySelector('.stamp')!)).toMatch(/^Built for: /);
    const back = [...el.querySelectorAll('a')].find((a) => clean(a) === 'Back to the build guide')!;
    expect(back.getAttribute('href')).toBe('/tote-wall/build');
  });

  it('ST03 "Your next build" never suggests the plan just built', async () => {
    const paid = (p: PlanSummary, id: string) => ({ ...p, id, name: id, status: 'live', access: 'paid' }) as PlanSummary;
    const base = plans.find((p) => p.id === 'tote-wall')!;
    await open('/tote-wall/build/steps', build, [paid(base, 'tote-wall'), paid(base, 'other-a'), paid(base, 'other-b')]);
    for (let i = 0; i < cards.length; i++) click(i === cards.length - 1 ? 'Finish' : 'Next');
    expect([...el.querySelectorAll('.next li strong')].map(clean)).toEqual(['other-a', 'other-b']);
  });

  it('ST03 the Build guide link and the address keep the design, and the configure call carries the address', async () => {
    harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/tote-wall/build/steps?bays=3');
    el = harness.routeNativeElement!;
    http.expectOne('/api/v1/plans').flush(plans);
    http.expectOne('/api/v1/plans/tote-wall').flush(detail);
    const call = http.expectOne('/api/v1/plans/tote-wall/configure');
    expect(call.request.body).toEqual({ inputs: { bays: '3' } });
    call.flush(threeByFour);
    harness.detectChanges();
    answerSavedBuild(http, threeByFour, detail);
    harness.detectChanges();
    expect(el.querySelector('a.close')!.getAttribute('href')).toMatch(/^\/tote-wall\/build\?(.*&)?bays=3(&|$)/);
  });

  describe('ST-04 progress and garage mode', () => {
    const seed = (r: ConfigureResponse, query: Record<string, string>, stored: object) =>
      localStorage.setItem(progressKey(r, query), JSON.stringify({ have: [], updated: Date.now(), ...stored }));
    const five = { done: cards.slice(0, 5).map((c) => c.number) };
    const resumeEl = () => el.querySelector('.resume');

    afterEach(() => {
      localStorage.clear();
      document.documentElement.removeAttribute('data-theme');
    });

    it('ST04_AC1 five finished steps for ?bays=3 offer "Pick up at step 6?"', async () => {
      seed(threeByFour, designQuery(threeByFour, detail), five); // the page's normalised address
      await open('/tote-wall/build/steps?bays=3', threeByFour);
      expect(clean(resumeEl()!.querySelector('.resume-q')!)).toBe('Pick up at step 6?');
    });

    it('ST04_AC2 the same steps finished offer nothing for ?bays=5, a different build', async () => {
      seed(threeByFour, designQuery(threeByFour, detail), five);
      await open('/tote-wall/build/steps?bays=5');
      expect(resumeEl()).toBeNull();
    });

    it('ST04_AC3 a step ticked on the build page counts as finished in the player', async () => {
      seed(build, {}, { done: [1] });
      await open();
      expect(clean(resumeEl()!.querySelector('.resume-q')!)).toBe('Pick up at step 2?');
    });

    it('ST04 Next finishes the step shown and keeps it on the device', async () => {
      await open();
      click('Next');
      expect(JSON.parse(localStorage.getItem(progressKey(build, {}))!).done).toEqual([cards[0].number]);
    });

    it('ST04_AC4 Start over, once confirmed, clears progress and opens at step 1', async () => {
      seed(build, {}, five);
      await open();
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      click('Start over');
      expect(JSON.parse(localStorage.getItem(progressKey(build, {}))!)).toMatchObject({ have: [], done: [], last: 0 });
      expect(resumeEl()).toBeNull();
      expect(announced()).toBe(`Step 1 of ${cards.length}: ${cards[0].title}`);
    });

    it('ST04 declining the Start over confirm keeps everything', async () => {
      seed(build, {}, five);
      await open();
      vi.spyOn(window, 'confirm').mockReturnValue(false);
      click('Start over');
      expect(localStorage.getItem(progressKey(build, {}))).not.toBeNull();
      expect(resumeEl()).not.toBeNull();
    });

    it('ST04 with every step finished the player opens on the finished screen', async () => {
      seed(build, {}, { done: cards.map((c) => c.number) });
      await open();
      expect(title()).toBe(`Finished: your ${detail.name}`);
      expect(resumeEl()).toBeNull();
    });

    it('ST04_AC5 garage mode sets data-theme="dark", keeps it, and print takes it off', async () => {
      await open();
      const garage = [...el.querySelectorAll<HTMLElement>('button')].find((b) => clean(b) === 'Garage mode')!;
      garage.click();
      harness.detectChanges();
      expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
      expect(garage.getAttribute('aria-pressed')).toBe('true');
      expect(localStorage.getItem('c1x-garage')).toBe('1');
      window.dispatchEvent(new Event('beforeprint'));
      expect(document.documentElement.hasAttribute('data-theme')).toBe(false);
      window.dispatchEvent(new Event('afterprint'));
      expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
      garage.click(); // leave the shared setting off for the next test
      harness.detectChanges();
      expect(document.documentElement.hasAttribute('data-theme')).toBe(false);
    });
  });

  describe('the screen wake lock', () => {
    const release = vi.fn(() => Promise.resolve());
    const request = vi.fn(() => Promise.resolve({ release }));
    const hide = (hidden: boolean) => {
      Object.defineProperty(document, 'visibilityState', { value: hidden ? 'hidden' : 'visible', configurable: true });
      document.dispatchEvent(new Event('visibilitychange'));
    };

    beforeEach(() => {
      release.mockClear();
      request.mockClear();
      Object.defineProperty(navigator, 'wakeLock', { value: { request }, configurable: true });
    });
    afterEach(() => Reflect.deleteProperty(navigator, 'wakeLock'));

    it('ST03_AC4 is held while the player is visible and released when the tab is hidden or the player closes', async () => {
      await open();
      await vi.waitFor(() => expect(request).toHaveBeenCalledWith('screen'));
      hide(true);
      expect(release).toHaveBeenCalledTimes(1);
      hide(false);
      await vi.waitFor(() => expect(request).toHaveBeenCalledTimes(2));
      TestBed.resetTestingModule(); // the page is destroyed
      await vi.waitFor(() => expect(release).toHaveBeenCalledTimes(2));
    });
  });

  describe('ST-10 wall-hung plans', () => {
    const wallHung = { ...detail, wallHung: true, wallHungNotice: 'The notice, as the server sends it.' } as PlanDetail;
    const anchored = { ...build, steps: build.steps.map((s) => ({ ...s, anchor: s.number === 7 })) };
    const at = cards.findIndex((c) => c.number === 7);
    const next = () => el.querySelector<HTMLButtonElement>('.nav .btn-orange')!;
    const box = () => el.querySelector<HTMLInputElement>('.anchor-tick input')!;
    const finished = () => JSON.parse(localStorage.getItem(progressKey(anchored, {}))!).done as number[];

    async function openWallHung() {
      harness = await RouterTestingHarness.create();
      await harness.navigateByUrl('/tote-wall/build/steps');
      el = harness.routeNativeElement!;
      http.expectOne('/api/v1/plans').flush(plans);
      http.expectOne('/api/v1/plans/tote-wall').flush(wallHung);
      http.expectOne('/api/v1/plans/tote-wall/configure').flush(anchored);
      harness.detectChanges();
      answerSavedBuild(http, anchored, wallHung);
      harness.detectChanges();
    }
    async function openAtAnchor() {
      await openWallHung();
      for (let i = 0; i < at; i++) click('Next');
    }

    it('ST10_AC1 ST10_AC4 the anchoring step shows the badge, and the notice word for word under its tick box', async () => {
      await openAtAnchor();
      expect(clean(el.querySelector('.anchor-badge')!)).toBe('Into the studs');
      expect(clean(el.querySelector('.anchor-tick + .wall-notice')!)).toBe(wallHung.wallHungNotice);
    });

    it('ST10_AC2 Next, the arrow key and a swipe stay put until the box is ticked; Back still moves', async () => {
      await openAtAnchor();
      expect(next().getAttribute('aria-disabled')).toBe('true');
      expect(clean(el.querySelector(`#${next().getAttribute('aria-describedby')}`)!)).toContain("I checked it's in the studs");
      next().click();
      window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }));
      const card = el.querySelector('.card')!;
      card.dispatchEvent(new PointerEvent('pointerdown', { clientX: 300, clientY: 400 }));
      card.dispatchEvent(new PointerEvent('pointerup', { clientX: 100, clientY: 400 }));
      harness.detectChanges();
      expect(title()).toBe(cards[at].title);

      box().click();
      harness.detectChanges();
      expect(next().getAttribute('aria-disabled')).toBe('false');
      expect(finished()).toContain(7);
      box().click(); // unticked again: not finished, held again
      harness.detectChanges();
      expect(finished()).not.toContain(7);
      expect(next().getAttribute('aria-disabled')).toBe('true');
      click('Back');
      expect(title()).toBe(cards[at - 1].title);
      click('Next');
      box().click();
      harness.detectChanges();
      click('Next');
      expect(title()).toBe(cards[at + 1].title);
    });

    it('ST10_AC3 with steps 1 to 6, 8 and 9 finished and anchoring step 7 not ticked, it offers "Pick up at step 7?"', async () => {
      localStorage.setItem(progressKey(anchored, {}), JSON.stringify({ have: [], done: [1, 2, 3, 4, 5, 6, 8, 9], updated: Date.now() }));
      await openWallHung();
      expect(clean(el.querySelector('.resume-q')!)).toBe('Pick up at step 7?');
    });

    it('ST10_AC5 the tote wall has no badge, gate or notice', async () => {
      await open();
      for (let i = 0; i < cards.length; i++) {
        expect(el.querySelector('.anchor-badge, .anchor-tick, .wall-notice, [aria-disabled="true"].btn-orange')).toBeNull();
        click(i === cards.length - 1 ? 'Finish' : 'Next');
      }
    });
  });

  it('ST03 without the Screen Wake Lock API nothing shows and nothing breaks', async () => {
    await open();
    expect(el.querySelector('.player')).not.toBeNull();
  });
});
