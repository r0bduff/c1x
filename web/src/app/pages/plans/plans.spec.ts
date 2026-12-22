// EP-Home-and-About/ST-03: the Plans page's words, count, area filter and showing line. Layout is in e2e/plans.spec.ts.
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

  afterEach(() => vi.unstubAllGlobals());

  async function open(list: PlanSummary[] | 'fail') {
    const fixture = TestBed.createComponent(PlansPage);
    fixture.detectChanges();
    http.expectOne('/api/v1/me').flush({ plans: [], builds: [] });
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

  it('ST03_AC1 one plan: count "1 plan", the h1, the introduction, a featured card, no filter and no showing line', async () => {
    const { el, text } = await open([tote]);

    expect(text('.count')).toBe('1 plan');
    expect(el.querySelectorAll('h1')).toHaveLength(1);
    expect(text('h1')).toBe('Plans');
    expect(text('.lede')).toBe('Pick a plan, set your numbers, and get a build guide drawn to match.');
    expect(el.querySelector('.filter')).toBeNull();
    expect(el.querySelector('.showing')).toBeNull();
    expect(el.querySelectorAll('li.featured')).toHaveLength(1);
  });

  it('ST03_AC2 four plans: counted buttons in order, All pressed; Workshop leaves one card and says so', async () => {
    const { el, buttons, press, text } = await open([
      plan('a', 'garage-and-home'),
      plan('b', 'garage-and-home'),
      plan('c', 'workshop'),
      plan('d', 'garden-and-yard'),
    ]);

    expect(buttons().map((b) => b.textContent!.replace(/\s+/g, ' ').trim())).toEqual([
      'All plans 4',
      'Garage and home 2',
      'Workshop 1',
      'Garden and yard 1',
    ]);
    expect(el.querySelector('.filter')!.getAttribute('aria-label')).toBe('Show plans for');
    expect(buttons()[0].getAttribute('aria-pressed')).toBe('true');
    expect(text('.showing')).toBe('Showing all 4 plans');

    await press('Workshop');
    expect(el.querySelectorAll('li')).toHaveLength(1);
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

  it('ST03_AC4 a failed list: heading and introduction, no count or filter, the quiet message, clean console', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const { el, text } = await open('fail');

    expect(text('h1')).toBe('Plans');
    expect(text('.lede')).toBeTruthy();
    expect(text('.count')).toBe('');
    expect(el.querySelector('.filter')).toBeNull();
    expect(el.textContent).toContain('The plans are taking a break. Try again in a moment.');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('ST03_AC5 each card name is an h2, after the one h1', async () => {
    const { el } = await open([tote, plan('b', 'workshop')]);
    expect([...el.querySelectorAll('h1, h2, h3')].map((h) => h.tagName)).toEqual(['H1', 'H2', 'H2']);
  });
});
