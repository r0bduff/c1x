// EP-Builds-and-Guide/ST-03: the step player. Which plan it shows comes from the address; every step comes from the configure response.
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
import { HealthService } from '../../core/health.service';
import { stepCards } from '../build/build-data';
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
    http.expectOne('/api/v1/plans/tote-wall').flush(detail);
    http.expectOne('/api/v1/plans/tote-wall/configure').flush(result);
    harness.detectChanges();
  }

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
    expect(el.querySelector('app-coffee-card')).not.toBeNull();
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
    expect(el.querySelector('a.close')!.getAttribute('href')).toMatch(/^\/tote-wall\/build\?(.*&)?bays=3(&|$)/);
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

  it('ST03 without the Screen Wake Lock API nothing shows and nothing breaks', async () => {
    await open();
    expect(el.querySelector('.player')).not.toBeNull();
  });
});
