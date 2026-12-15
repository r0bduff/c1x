// EP-Site-Shell/ST-03: which link is current, where "Plan your build" goes, and how the phone menu opens and closes.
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
  price: null,
  skill: 'beginner',
  skillText: 'Beginner',
  time: 'One day',
});

@Component({ template: '' })
class Page {}

@Component({ imports: [SiteHeader], template: '<app-site-header [floating]="floating()" />' })
class FloatingHost {
  floating = signal(true);
}

describe('SiteHeader', () => {
  let http: HttpTestingController;
  /** Fires the "window is now wide / narrow" change the header listens for. */
  let widen: (matches: boolean) => void;

  beforeEach(() => {
    // jsdom has no matchMedia. The header only listens for the 900px breakpoint.
    let listener: ((e: { matches: boolean }) => void) | undefined;
    vi.stubGlobal('matchMedia', () => ({
      matches: false,
      addEventListener: (_: string, fn: typeof listener) => (listener = fn),
      removeEventListener: () => (listener = undefined),
    }));
    widen = (matches) => listener?.({ matches });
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
    vi.unstubAllGlobals();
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
  const menu = (el: HTMLElement) => el.querySelector<HTMLButtonElement>('.menu-pill')!;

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
      // The button hides on a plan's page and on its build page.
      expect(button(el) === null).toBe(url.startsWith('/tote-wall'));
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

  it('PlansService loads the list once for the page, however many routes follow', async () => {
    const { fixture } = await render('/');
    const router = TestBed.inject(Router);
    for (const url of ['/about', '/tote-wall', '/']) {
      await router.navigateByUrl(url);
      await fixture.whenStable();
    }
    http.expectNone('/api/v1/plans');
  });

  it('ST03_AC2 Menu opens the links and reads Close; Close puts them away', async () => {
    const { el, fixture } = await render('/');
    const pill = menu(el);
    expect(pill.textContent?.trim()).toBe('Menu');
    expect(pill.getAttribute('aria-expanded')).toBe('false');
    expect(pill.getAttribute('aria-controls')).toBe('site-menu');
    expect(el.querySelector('#site-menu')).not.toBeNull();
    expect(el.querySelector('.open')).toBeNull();

    pill.click();
    fixture.detectChanges();
    expect(pill.textContent?.trim()).toBe('Close');
    expect(pill.getAttribute('aria-expanded')).toBe('true');
    expect(el.querySelector('.open #site-menu')).not.toBeNull();

    pill.click();
    fixture.detectChanges();
    expect(pill.textContent?.trim()).toBe('Menu');
    expect(el.querySelector('.open')).toBeNull();
  });

  it('ST03_AC3 Escape, a link tap and widening past 900 px each close the open menu', async () => {
    const { el, fixture } = await render('/');
    const open = () => {
      menu(el).click();
      fixture.detectChanges();
      expect(menu(el).getAttribute('aria-expanded')).toBe('true');
    };
    const isOpen = () => menu(el).getAttribute('aria-expanded') === 'true';

    open();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(isOpen(), 'Escape').toBe(false);

    open();
    el.querySelector<HTMLAnchorElement>('nav a[href="/about"]')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(isOpen(), 'a link').toBe(false);
    expect(TestBed.inject(Router).url).toBe('/about');

    open();
    el.querySelector<HTMLAnchorElement>('.plan-button')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(isOpen(), 'the button').toBe(false);

    open();
    widen(true);
    fixture.detectChanges();
    expect(isOpen(), 'widening').toBe(false);
  });

  it('ST03_AC3 any other move to a new address (the Back button) closes it too, and an Escape already handled is left alone', async () => {
    const { el, fixture } = await render('/');
    menu(el).click();
    fixture.detectChanges();
    const handled = new KeyboardEvent('keydown', { key: 'Escape', cancelable: true });
    handled.preventDefault();
    document.dispatchEvent(handled);
    fixture.detectChanges();
    expect(menu(el).getAttribute('aria-expanded')).toBe('true');

    await TestBed.inject(Router).navigateByUrl('/tote-wall');
    await fixture.whenStable();
    fixture.detectChanges();
    expect(menu(el).getAttribute('aria-expanded')).toBe('false');
  });

  // --- Plans menu (EP-Site-Shell/ST-04). Layout, the phone list and Tab order are in e2e/site-header.spec.ts. ---
  const toggle = (el: HTMLElement) => el.querySelector<HTMLButtonElement>('.plans-toggle')!;
  const isShown = (el: HTMLElement) => el.querySelector('.plans-item.shown') !== null;
  /** Each row of the plans list as its text, chip included. */
  const rowTexts = (el: HTMLElement) =>
    [...el.querySelectorAll('.plans-panel li')].map((li) => {
      const parts = [...li.querySelectorAll('.plan-row > span')];
      return parts.length ? parts.map((p) => p.textContent?.trim()).join(' ') : li.textContent?.trim();
    });
  const press = (el: HTMLElement, fixture: { detectChanges(): void }, what: () => void) => {
    what();
    fixture.detectChanges();
    return isShown(el);
  };

  it('ST04_AC1 the toggle opens the panel and closes it again; hover and focus alone open nothing', async () => {
    const { el, fixture } = await render('/');
    const button = toggle(el);
    expect(button.getAttribute('aria-label')).toBe('Show plans');
    expect(button.getAttribute('aria-controls')).toBe('plans-panel');
    expect(button.getAttribute('aria-expanded')).toBe('false');
    expect(el.querySelector('#plans-panel')).not.toBeNull();

    for (const type of ['mouseover', 'mouseenter', 'pointerover']) button.dispatchEvent(new MouseEvent(type, { bubbles: true }));
    button.focus();
    expect(press(el, fixture, () => el.querySelector<HTMLElement>('.plans-item .link')!.focus())).toBe(false);

    expect(press(el, fixture, () => button.click())).toBe(true);
    expect(button.getAttribute('aria-expanded')).toBe('true');
    expect(rowTexts(el)).toEqual(['Tote storage wall Ready', 'All plans →']);

    expect(press(el, fixture, () => button.click())).toBe(false);
    expect(button.getAttribute('aria-expanded')).toBe('false');
  });

  it('ST04_AC2 rows follow the API order; a live plan is a link, a coming plan is text with "In the shop"', async () => {
    const { el } = await render('/', [plan('a'), plan('b', 'coming'), plan('c', 'coming')]);
    expect(rowTexts(el)).toEqual(['Plan a Ready', 'Plan b In the shop', 'Plan c In the shop', 'All plans →']);

    const [live, ...coming] = [...el.querySelectorAll<HTMLElement>('.plan-row')];
    expect(live.tagName).toBe('A');
    expect(live.getAttribute('href')).toBe('/a');
    expect(live.querySelector('.chip-ready')?.textContent?.trim()).toBe('Ready');
    for (const row of coming) {
      expect(row.tagName).not.toBe('A');
      expect(row.getAttribute('href')).toBeNull();
      expect(row.getAttribute('aria-disabled')).toBe('true');
      expect(row.querySelector('.chip-shop')?.textContent?.trim()).toBe('In the shop');
    }
    expect(el.querySelector<HTMLAnchorElement>('.all-plans')?.getAttribute('href')).toBe('/plans');
  });

  for (const url of ['/a', '/a?x=1', '/a/build']) {
    it(`ST04_AC2 the row of the page you are on is marked on ${url}`, async () => {
      const { el } = await render(url, [plan('a'), plan('b')]);
      expect([...el.querySelectorAll('.plan-row.here > span:first-child')].map((r) => r.textContent?.trim())).toEqual(['Plan a']);
      expect(el.querySelector('.plan-row.here')?.getAttribute('aria-current')).toBe('page');
    });
  }

  it('ST04_AC3 Escape closes the panel and puts focus back on the toggle; the phone Menu is left alone', async () => {
    const { el, fixture } = await render('/');
    toggle(el).click();
    fixture.detectChanges();
    el.querySelector<HTMLElement>('.plan-row')!.focus();

    expect(press(el, fixture, () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' })))).toBe(false);
    expect(document.activeElement).toBe(toggle(el));
    expect(menu(el).getAttribute('aria-expanded')).toBe('false');
  });

  it('ST04_AC3 focus leaving the Plans pill, or a click elsewhere, closes the panel; focus moving inside does not', async () => {
    const { el, fixture } = await render('/');
    const open = () => press(el, fixture, () => toggle(el).click());
    const row = () => el.querySelector<HTMLElement>('.plan-row')!;

    expect(open()).toBe(true);
    expect(press(el, fixture, () => row().dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: toggle(el) })))).toBe(true);
    expect(press(el, fixture, () => row().dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: document.body })))).toBe(false);

    expect(open()).toBe(true);
    expect(press(el, fixture, () => el.querySelector<HTMLElement>('.plans-panel')!.click())).toBe(true);
    expect(press(el, fixture, () => document.body.click())).toBe(false);
  });

  it('ST04_AC4 the Plans link goes to /plans and leaves the panel as it was', async () => {
    const { el, fixture } = await render('/');
    const link = () => el.querySelector<HTMLAnchorElement>('.plans-item .link')!;
    expect(link().getAttribute('href')).toBe('/plans');

    for (const startOpen of [false, true]) {
      await TestBed.inject(Router).navigateByUrl('/');
      if (startOpen) toggle(el).click();
      fixture.detectChanges();
      expect(isShown(el)).toBe(startOpen);
      link().click();
      await fixture.whenStable();
      fixture.detectChanges();
      expect(TestBed.inject(Router).url).toBe('/plans');
      expect(isShown(el), startOpen ? 'open stays open' : 'closed stays closed').toBe(startOpen);
    }
  });

  it('ST04_AC4 choosing a plan or "All plans" goes there and puts the panel away', async () => {
    const { el, fixture } = await render('/', [plan('a')]);
    const router = TestBed.inject(Router);
    for (const [selector, url] of [['.plan-row', '/a'], ['.all-plans', '/plans']] as const) {
      await router.navigateByUrl('/');
      toggle(el).click();
      fixture.detectChanges();
      el.querySelector<HTMLElement>(selector)!.click();
      await fixture.whenStable();
      fixture.detectChanges();
      expect(router.url).toBe(url);
      expect(isShown(el)).toBe(false);
    }
  });

  const noPlans: [string, PlanSummary[] | 'fail' | 'pending'][] = [
    ['empty', []],
    ['failing', 'fail'],
    ['not answered yet', 'pending'],
  ];
  for (const [when, answer] of noPlans) {
    it(`ST04_AC5 with the plan list ${when} the panel holds only "All plans →", and no error shows`, async () => {
      const { el, fixture } = await render('/', answer);
      toggle(el).click();
      fixture.detectChanges();
      expect(rowTexts(el)).toEqual(['All plans →']);
      expect(el.querySelector('[role="alert"], .error')).toBeNull();
      expect(el.textContent).not.toMatch(/error|failed|try again/i);
    });
  }

  it('ST04_AC6 tapping a live plan in the phone Menu goes there and closes the Menu; a coming plan does nothing', async () => {
    const { el, fixture } = await render('/', [plan('a'), plan('b', 'coming')]);
    const router = TestBed.inject(Router);
    menu(el).click();
    fixture.detectChanges();

    el.querySelector<HTMLElement>('.plan-row.coming')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe('/');
    expect(menu(el).getAttribute('aria-expanded')).toBe('true');

    el.querySelector<HTMLElement>('a.plan-row')!.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(router.url).toBe('/a');
    expect(menu(el).getAttribute('aria-expanded')).toBe('false');
  });

  it('ST04_AC8 a made-up plan list shows that plan', async () => {
    const { el } = await render('/', [plan('bench-hook'), plan('mitre-box', 'coming')]);
    expect(rowTexts(el)).toEqual(['Plan bench-hook Ready', 'Plan mitre-box In the shop', 'All plans →']);
    expect(el.querySelector('a.plan-row')?.getAttribute('href')).toBe('/bench-hook');
  });

  it('ST04_AC1 crossing the 900 px breakpoint puts the open panel away', async () => {
    const { el, fixture } = await render('/');
    toggle(el).click();
    fixture.detectChanges();
    expect(isShown(el)).toBe(true);
    widen(false);
    fixture.detectChanges();
    expect(isShown(el)).toBe(false);
  });

  it('ST04_AC1 resizing the window puts the open panel away (where it hangs is worked out when it opens)', async () => {
    const { el, fixture } = await render('/');
    toggle(el).click();
    fixture.detectChanges();
    expect(isShown(el)).toBe(true);
    expect(press(el, fixture, () => window.dispatchEvent(new Event('resize')))).toBe(false);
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
