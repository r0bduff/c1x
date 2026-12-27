// EP-Site-Shell/ST-03: which link is current, and where "Plan your build" shows and goes.
// Sizes and layout are measured in the browser tests (e2e/site-header.spec.ts); jsdom has no layout.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import { SiteHeader } from './site-header';

const recorded = plansJson as unknown as PlanSummary[];
const plan = (id: string, status: PlanSummary['status'] = 'live'): PlanSummary => ({
  id,
  version: 1,
  name: `Plan ${id}`,
  status,
  access: 'free',
  category: 'Storage',
  summary: 'A plan made up for the tests.',
  area: 'workshop',
  build: 'builtAndTested',
  skill: 'beginner',
  skillText: 'Beginner',
  time: 'One day',
  released: true,
});

@Component({ template: '' })
class Page {}

@Component({ imports: [SiteHeader], template: '<app-site-header [floating]="floating()" />' })
class FloatingHost {
  floating = signal(true);
}

describe('SiteHeader', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '**', component: Page }]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
  });

  /** Renders the header on `url` and answers the one plan call with `answer`; 'fail' is a server error, 'pending' no answer yet. */
  async function render(url: string, answer: PlanSummary[] | 'fail' | 'pending' = recorded) {
    const fixture = TestBed.createComponent(SiteHeader);
    await TestBed.inject(Router).navigateByUrl(url);
    fixture.detectChanges();
    const call = http.expectOne('/api/v1/plans');
    if (answer === 'fail') call.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else if (answer !== 'pending') call.flush(answer);
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  const current = (el: HTMLElement) =>
    [...el.querySelectorAll('nav a.link')]
      .filter((a) => a.getAttribute('aria-current') === 'page')
      .map((a) => a.textContent?.trim());
  const button = (el: HTMLElement) => el.querySelector('.plan-button');

  it('ST03_AC1 shows the logo (linking home), the three links and the button, with Home current on /', async () => {
    const { el } = await render('/');

    const logo = el.querySelector<HTMLAnchorElement>('.logo-link')!;
    expect(logo.getAttribute('href')).toBe('/');
    expect(logo.querySelector('img')?.getAttribute('alt')).toBe('Cut Once');
    expect([...el.querySelectorAll('nav a.link')].map((a) => [a.textContent?.trim(), a.getAttribute('href')])).toEqual([
      ['Home', '/'],
      ['Plans', '/plans'],
      ['About', '/about'],
    ]);
    expect(current(el)).toEqual(['Home']);
    expect(button(el)?.textContent?.trim()).toBe('Plan your build');
  });

  it('ST03_AC4 goes to the live plan when exactly one plan is live', async () => {
    const { el } = await render('/');
    expect(button(el)?.getAttribute('href')).toBe('/tote-wall');
  });

  it('ST03_AC4 one live plan among coming ones still counts as one', async () => {
    const { el } = await render('/', [plan('a', 'coming'), plan('b'), plan('c', 'coming')]);
    expect(button(el)?.getAttribute('href')).toBe('/b');
  });

  // The plan list is shared for the whole page load, so each case gets its own test (a fresh TestBed).
  const toPlans: [string, PlanSummary[] | 'fail' | 'pending'][] = [
    ['two live plans', [plan('a'), plan('b')]],
    ['no live plan', [plan('a', 'coming')]],
    ['the call failing', 'fail'],
    ['the list not loaded yet', 'pending'],
  ];
  for (const [when, answer] of toPlans) {
    it(`ST03_AC4 goes to /plans with ${when}`, async () => {
      const { el } = await render('/', answer);
      expect(button(el)?.getAttribute('href')).toBe('/plans');
    });
  }

  const addresses: [string, string[]][] = [
    ['/', ['Home']],
    ['/tote-wall?bays=6', ['Plans']],
    ['/tote-wall/build', ['Plans']],
    ['/plans', ['Plans']],
    ['/plans?x=1#top', ['Plans']],
    ['/about', ['About']],
    ['/legal', []],
    ['/support', []],
    ['/no-such-page', []],
  ];
  for (const [url, links] of addresses) {
    it(`ST03_AC5 ${url} marks ${links.join() || 'no link'}`, async () => {
      const { el } = await render(url);
      expect(current(el)).toEqual(links);
      // The button is on Home and Plans only.
      expect(button(el) !== null).toBe(/^\/(plans.*)?$/.test(url));
    });
  }

  it('ST03_AC6 a made-up plan list: the button goes to that plan', async () => {
    const { el } = await render('/', [plan('bench-hook')]);
    expect(button(el)?.getAttribute('href')).toBe('/bench-hook');
  });

  it('ST03_AC6 a made-up plan list: its page is a plan page (no button, Plans current)', async () => {
    const { el } = await render('/bench-hook', [plan('bench-hook')]);
    expect(button(el)).toBeNull();
    expect(current(el)).toEqual(['Plans']);
  });

  it('with several live plans the button is not on the Plans page, where it already points', async () => {
    const { el } = await render('/plans', [plan('a'), plan('b')]);
    expect(button(el)).toBeNull();
  });

  it('PlansService loads the list once for the page, however many routes follow', async () => {
    const { fixture } = await render('/');
    const router = TestBed.inject(Router);
    for (const url of ['/about', '/tote-wall', '/']) {
      await router.navigateByUrl(url);
      await fixture.whenStable();
    }
    http.expectNone('/api/v1/plans');
  });

  it('CR11_AC1 "Plans" is one plain link to /plans: no toggle, no panel, nothing opens on hover, focus or click', async () => {
    const { el, fixture } = await render('/');
    const link = [...el.querySelectorAll<HTMLAnchorElement>('nav a.link')].find((a) => a.textContent?.trim() === 'Plans')!;
    expect(link.getAttribute('href')).toBe('/plans');
    expect(el.querySelector('nav button, [aria-expanded], ul')).toBeNull();

    const before = el.innerHTML;
    for (const type of ['mouseover', 'mouseenter', 'pointerover']) link.dispatchEvent(new MouseEvent(type, { bubbles: true }));
    link.focus();
    fixture.detectChanges();
    expect(el.innerHTML).toBe(before);

    link.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(TestBed.inject(Router).url).toBe('/plans');
  });

  it('CR11_AC3 "Plans" is current on /plans (aria-current) and on a plan page', async () => {
    const onPlans = await render('/plans');
    expect(current(onPlans.el)).toEqual(['Plans']);
    expect(onPlans.el.querySelector('nav a.current')?.textContent?.trim()).toBe('Plans');
  });

  it('CR11_AC3 "Plans" shows the current style on a plan page', async () => {
    const { el } = await render('/tote-wall');
    expect(el.querySelector('nav a.current')?.textContent?.trim()).toBe('Plans');
  });

  it('ST03_AC7 the floating placement is a switch on the header', async () => {
    const fixture = TestBed.createComponent(FloatingHost);
    fixture.detectChanges();
    http.expectOne('/api/v1/plans').flush(recorded);
    const header = (fixture.nativeElement as HTMLElement).querySelector('header')!;
    expect(header.classList).toContain('floating');

    fixture.componentInstance.floating.set(false);
    fixture.detectChanges();
    expect(header.classList).not.toContain('floating');
  });
});
