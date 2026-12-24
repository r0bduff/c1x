// EP-Home-and-About/CR-07: what the plan cards show and how they ask for it. Layout, the still picture itself and the
// drawing surfaces are measured in the browser (e2e/plan-cards.spec.ts); jsdom has neither layout nor WebGL.
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse, PlanSummary } from '../api/models';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import plansJson from '../../testing/fixtures/plans.json';
import { DeviceKey, deviceKeyInterceptor } from '../core/device-key';
import { PlansService } from '../core/plans.service';
import { formatMoney } from '../core/format-money';
import { PartsViewer } from '../viewer/parts-viewer';
import { PlanCards } from './plan-cards';

const build = defaultJson as unknown as ConfigureResponse; // TW-GC-01, the default build
const live = (plansJson as unknown as PlanSummary[])[0];
const paid: PlanSummary = { ...live, id: 'paid-plan', name: 'Paid plan', access: 'paid', priceCents: 1500, priceNowCents: 750, build: 'firstBuild' };
const down = { status: 502, statusText: 'Bad Gateway' };
const configureUrl = `/api/v1/plans/${live.id}/configure`;

describe('Plan cards', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([deviceKeyInterceptor])), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
    vi.unstubAllGlobals();
  });

  async function settle(fixture: ReturnType<typeof TestBed.createComponent<PlanCards>>) {
    for (let i = 0; i < 3; i++) {
      fixture.detectChanges();
      await fixture.whenStable();
    }
  }

  /** The cards for `list` in `form`, with the tote wall's default build answered by `configure`. */
  async function render(
    list: PlanSummary[] | undefined,
    { form = 'plans', configure }: { form?: 'plans' | 'home'; configure?: ConfigureResponse | 'fail' } = {},
  ) {
    const fixture = TestBed.createComponent(PlanCards);
    fixture.componentRef.setInput('plans', list);
    fixture.componentRef.setInput('form', form);
    await settle(fixture);
    if (configure) {
      const request = http.expectOne(configureUrl);
      if (configure === 'fail') request.flush('down', down);
      else request.flush(configure);
      await settle(fixture);
    }
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('CR07_AC1 the Plans form shows the pill, area, name, summary, skill and time, button, and one link to the plan', async () => {
    const { fixture, el } = await render([live], { configure: build });
    const card = el.querySelector('li')!;

    expect(card.querySelector('.pill')!.textContent).toBe('Free plan');
    expect(card.querySelector('.area')!.textContent).toBe('Garage and home');
    expect(card.querySelector('h2')!.textContent).toBe(live.name);
    expect(card.querySelector('.blurb')!.textContent).toBe(live.summary);
    expect(card.querySelector('.facts')!.textContent).toBe('Beginner · One weekend');
    expect(card.querySelector('.look')!.textContent).toContain('Plan your build');
    expect(card.querySelector('a')!.getAttribute('href')).toBe(`/${live.id}`);
    const viewer = fixture.debugElement.query(By.directive(PartsViewer));
    expect(viewer.componentInstance.parts()).toEqual(build.parts);
    expect(viewer.componentInstance.mode()).toBe('still');
    expect(viewer.nativeElement.querySelector('canvas').getAttribute('aria-label')).toBe(
      '3D model of the tote storage wall at its default size',
    );
  });

  it('CR07_AC2 the Home form shows "Free" and the button, and no area or skill line', async () => {
    const { el } = await render([live], { form: 'home', configure: build });
    const card = el.querySelector('li')!;

    expect(card.querySelector('.pill')!.textContent).toBe('Free');
    expect(card.querySelector('.name')!.textContent).toBe(live.name);
    expect(card.querySelector('.look')!.textContent).toContain('Plan your build');
    expect(card.querySelector('.area')).toBeNull();
    expect(card.querySelector('.facts')).toBeNull();
  });

  async function renderPaid(plan: PlanSummary = paid) {
    const result = await render([plan]);
    http.expectOne(`/api/v1/plans/${plan.id}/configure`).flush(build);
    return result;
  }

  it('CR09_AC1 CR12_AC1 shows cents, the full price struck through, and New project', async () => {
    const { el } = await renderPaid();
    expect(el.querySelector('.pill > span')!.textContent).toBe('$7.50');
    expect(el.querySelector('.pill del')!.textContent).toBe('was $15.00');
    expect(el.querySelector('.status')!.textContent).toBe('New project');
    expect(el.textContent).not.toContain('First build');
  });

  it('CR09_AC2 CR12_AC3 shows the full current price and quiet stamp with no strike-through', async () => {
    const { el } = await renderPaid({ ...paid, priceCents: 1000, priceNowCents: 1000, build: 'builtAndTested' });
    expect(el.querySelector('.pill')!.textContent).toBe('$10.00');
    expect(el.querySelector('del')).toBeNull();
    expect(el.querySelector('.status.quiet')!.textContent).toBe('Built and tested');
  });

  it('CR09_AC3 formats US dollars with two decimals and grouping', () => {
    expect([750, 1000, 125000].map(formatMoney)).toEqual(['$7.50', '$10.00', '$1,250.00']);
  });

  it('CR09_AC4 keeps the tote wall free in both card forms', async () => {
    const { fixture, el } = await render([live], { configure: build });
    expect(el.querySelector('.pill')!.textContent).toBe('Free plan');
    expect(el.querySelector('del, .status')).toBeNull();
    expect(el.querySelector('.look')!.textContent!.trim()).toBe('Plan your build →');
    fixture.componentRef.setInput('form', 'home');
    await settle(fixture);
    expect(el.querySelector('.pill')!.textContent).toBe('Free');
    http.expectNone('/api/v1/me');
  });

  it('CR09_AC5 a built and tested card shows only the tested stamp', async () => {
    const { el } = await renderPaid({ ...paid, build: 'builtAndTested' });
    expect([...el.querySelectorAll('.status')].map((badge) => badge.textContent)).toEqual(['Built and tested']);
  });

  it('CR09_AC6 shares the device lookup and updates the one link when ownership changes', async () => {
    const device = TestBed.inject(DeviceKey);
    device.store('test-device');
    const { fixture, el } = await render([
      { ...paid, priceNowCents: 500 },
      { ...paid, id: 'other-paid-plan', priceNowCents: 500 },
    ]);
    for (const id of [paid.id, 'other-paid-plan']) http.expectOne(`/api/v1/plans/${id}/configure`).flush(build);
    const actions = () => [...el.querySelectorAll('.look')].map((label) => label.textContent!.trim());
    const me = http.expectOne('/api/v1/me');
    expect(me.request.headers.get('X-Device-Key')).toBe('test-device');
    me.flush({ plans: [], builds: [] });
    await settle(fixture);
    expect(actions()).toEqual(['Unlock · $5.00 →', 'Unlock · $5.00 →']);

    device.store('test-device'); // claiming another purchase can return the same key
    await settle(fixture);
    http.expectOne('/api/v1/me').flush({ plans: [{ planId: paid.id, orderNumber: 'C1X-1' }], builds: [] });
    await settle(fixture);
    expect(actions()).toEqual(['Unlocked →', 'Unlock · $5.00 →']);
    expect([...el.querySelectorAll('li a')].map((link) => link.getAttribute('href'))).toEqual(['/paid-plan', '/other-paid-plan']);
  });

  it('CR07_AC4 each card is exactly one link and has no button', async () => {
    const { el } = await render([live], { configure: build });

    expect(el.querySelectorAll('li a')).toHaveLength(1);
    expect(el.querySelectorAll('button:not(.popup button)')).toHaveLength(0); // the viewer's popup is hidden in a still
    expect(el.querySelector('a')!.getAttribute('aria-labelledby')).toBe(el.querySelector('h2')!.id);
  });

  it('CR07_AC6 (ST01_AC3) a default build the page already holds is not asked for again', async () => {
    TestBed.inject(PlansService).defaultBuild(live.id).subscribe();
    http.expectOne(configureUrl).flush(build);

    const { fixture } = await render([live]);

    http.expectNone(configureUrl);
    expect(fixture.debugElement.query(By.directive(PartsViewer)).componentInstance.parts()).toEqual(build.parts);
  });

  it('CR07_AC6 (ST01_AC4) an empty list says the plans are taking a break; a list still loading holds its place', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const empty = await render([]);
    expect(empty.el.querySelector('li')).toBeNull();
    expect(empty.el.textContent).toContain('The plans are taking a break. Try again in a moment.');

    const loading = await render(undefined);
    expect(loading.el.querySelector('.holding')!.getAttribute('aria-busy')).toBe('true');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('CR07_AC6 (ST01_AC5) a default build that fails keeps the words and the link, and the picture says so', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const { el } = await render([live], { configure: 'fail' });
    const card = el.querySelector('li')!;

    expect(card.querySelector('h2')!.textContent).toBe(live.name);
    expect(card.querySelector('a')!.getAttribute('href')).toBe(`/${live.id}`);
    expect(card.textContent).toContain('The model is taking a break.');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('CR07_AC6 (ST01_AC5) a build the engine calls invalid is the same', async () => {
    const { el } = await render([live], { configure: { ...build, outcome: 'invalid', parts: [], extent: null } });
    expect(el.textContent).toContain('The model is taking a break.');
    expect(el.querySelector('a')).not.toBeNull();
  });

  it('CR07 featureFree spans only free plans', async () => {
    const fixture = TestBed.createComponent(PlanCards);
    fixture.componentRef.setInput('plans', [live, paid]);
    fixture.componentRef.setInput('featureFree', true);
    await settle(fixture);
    http.match(() => true).forEach((r) => r.flush(build));

    const items = [...(fixture.nativeElement as HTMLElement).querySelectorAll('li')];
    expect(items.map((li) => li.classList.contains('featured'))).toEqual([true, false]);
  });
});
