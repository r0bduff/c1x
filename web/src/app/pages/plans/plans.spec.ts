// EP-Home-and-About/ST-03 and HA-D19: the Plans page's words, cards, prices, area filter and this device's plans. Layout is in e2e/plans.spec.ts.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import { PlansPage } from './plans';

const tote = (plansJson as unknown as PlanSummary[])[0];
const plan = (id: string, area: PlanSummary['area']): PlanSummary => ({ ...tote, id, name: id, area });

describe('Plans page', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.removeItem('c1x-cart');
  });

  async function open(list: PlanSummary[] | 'fail', me: object = { plans: [], builds: [] }) {
    const fixture = TestBed.createComponent(PlansPage);
    fixture.detectChanges();
    http.expectOne('/api/v1/me').flush(me);
    const call = http.expectOne('/api/v1/plans');
    if (list === 'fail') call.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else call.flush(list);
    for (let i = 0; i < 3; i++) {
      fixture.detectChanges();
      await fixture.whenStable();
    }
    http.match(() => true); // the cards' default builds are not this page's business
    const el = fixture.nativeElement as HTMLElement;
    const buttons = () => [...el.querySelectorAll<HTMLButtonElement>('.filter button')];
    const press = async (name: string) => {
      buttons()
        .find((b) => b.textContent!.includes(name))!
        .click();
      fixture.detectChanges();
      await fixture.whenStable();
    };
    return { el, buttons, press, text: (s: string) => el.querySelector(s)?.textContent?.trim() };
  }

  it('ST03_AC1 one plan: the h1, the introduction, a wide card, no filter and no showing line', async () => {
    const { el, text } = await open([tote]);

    expect(el.querySelectorAll('h1')).toHaveLength(1);
    expect(text('h1')).toBe('Plans');
    expect(text('.lede')).toBe('Pick a plan, set your numbers, and get a build guide drawn to match.');
    expect(el.querySelector('.filter')).toBeNull();
    expect(el.querySelector('.showing')).toBeNull();
    expect(el.querySelectorAll('li.wide')).toHaveLength(1);
  });

  it('ST03_AC2 four plans: buttons in order, All pressed; Workshop leaves one card and says so', async () => {
    const { el, buttons, press, text } = await open([
      plan('a', 'garage-and-home'),
      plan('b', 'garage-and-home'),
      plan('c', 'workshop'),
      plan('d', 'garden-and-yard'),
    ]);

    expect(buttons().map((b) => b.textContent!.replace(/\s+/g, ' ').trim())).toEqual([
      'All plans',
      'Garage and home',
      'Workshop',
      'Garden and yard',
    ]);
    expect(el.querySelector('.filter')!.getAttribute('aria-label')).toBe('Show plans for');
    expect(buttons()[0].getAttribute('aria-pressed')).toBe('true');
    expect(text('.showing')).toBe('Showing all 4 plans');

    await press('Workshop');
    expect(el.querySelectorAll('.cards li')).toHaveLength(1);
    expect(buttons().map((b) => b.getAttribute('aria-pressed'))).toEqual(['false', 'false', 'true', 'false']);
    expect(text('.showing')).toBe('Showing 1 workshop plan');

    await press('Garage and home');
    expect(text('.showing')).toBe('Showing 2 garage and home plans');
  });

  it('ST03_AC3 an area with no plan has no button', async () => {
    const { buttons } = await open([plan('a', 'garage-and-home'), plan('d', 'garden-and-yard')]);
    expect(buttons().map((b) => b.textContent)).toHaveLength(3);
    expect(buttons().some((b) => b.textContent!.includes('Workshop'))).toBe(false);
  });

  it('ST03_AC4 a failed list: heading and introduction, no filter, the quiet message, clean console', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const { el, text } = await open('fail');

    expect(text('h1')).toBe('Plans');
    expect(text('.lede')).toBeTruthy();
    expect(el.querySelector('.filter')).toBeNull();
    expect(el.textContent).toContain('The plans are taking a break. Try again in a moment.');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('ST03_AC5 each card name is an h2, after the one h1', async () => {
    const { el } = await open([tote, plan('b', 'workshop')]);
    expect([...el.querySelectorAll('h1, h2, h3')].map((h) => h.tagName)).toEqual(['H1', 'H2', 'H2', 'H2']);
  });

  const paid: PlanSummary = { ...plan('paid', 'workshop'), access: 'paid', priceCents: 1000, priceNowCents: 500, build: 'firstBuild' };

  it('HA-D19 a new project shows its price, the full price struck through and the sale in words; other plans only a price', async () => {
    const { el } = await open([tote, paid, { ...paid, id: 'tested', priceNowCents: 1000, build: 'builtAndTested' }]);
    const [free, sale, tested] = [...el.querySelectorAll('.cards li')];
    expect(free.querySelector('.tag')!.textContent).toBe('Free plan');
    expect(free.querySelector('.price')).toBeNull();
    expect(sale.querySelector('.tag')!.textContent).toBe('New project 50% off');
    expect(sale.querySelector('.price')!.textContent!.trim()).toMatch(/^\$5\.00\s+was \$10\.00$/);
    expect(sale.querySelector('.why')!.textContent).toBe('50% off for a limited time');
    expect(tested.querySelector('.tag, del, .why')).toBeNull();
    expect(tested.querySelector('.price')!.textContent!.trim()).toBe('$10.00');
  });

  it('HA-D19 an owned plan says Purchased instead of a price, and is in My plans', async () => {
    const { el } = await open([tote, paid], { plans: [{ planId: 'paid', orderNumber: 'C1X-1' }], builds: [] });
    expect(el.querySelector('.mine li')!.textContent).toMatch(/paid\s*Purchased, not started yet\s*Open plan/);
    expect(el.querySelectorAll('.cards .price')[0].textContent).toBe('Purchased');
    expect(el.querySelector('del')).toBeNull();
  });

  it('PAD34 a plan bought from this browser starts at the size it had in the cart; one in the cart says so', async () => {
    localStorage.setItem('c1x-cart', JSON.stringify({ ids: ['other'], sizes: { paid: { bays: '5' }, other: {} } }));
    const { el } = await open([tote, paid, { ...paid, id: 'other' }], { plans: [{ planId: 'paid', orderNumber: 'C1X-1' }], builds: [] });
    expect(el.querySelector('.mine li')!.textContent).toMatch(/Purchased, not started yet\s*Start building/);
    expect(el.querySelector('.mine li a')!.getAttribute('href')).toBe('/paid/build?bays=5');
    expect([...el.querySelectorAll('.cards .tag')].map((t) => t.textContent)).toEqual(['Free plan', 'New project 50% off', 'In your cart']);
  });

  it('HA-D19 a device with no plans is sent to get them back', async () => {
    const { el } = await open([tote, paid]);
    expect(el.querySelector('.none h2')!.textContent).toBe('Previously purchased or saved plans?');
    expect(el.querySelector('.none a')!.getAttribute('href')).toBe('/resend');
  });
});
