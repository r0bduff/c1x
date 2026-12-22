// EP-Site-Shell/ST-05: what the footer lists and where its links go. Sizes and layout are measured in the browser
// tests (e2e/site-footer.spec.ts); jsdom has no layout. The "no plan named in the source" check is in
// scripts/viewer-generic.test.mjs (ST05_AC7).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import { HealthService } from '../../core/health.service';
import { SiteFooter } from './site-footer';

const plan = (id: string, status: PlanSummary['status']): PlanSummary => ({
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

describe('SiteFooter', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** Renders the footer, answers the plan call with `plans` (or a failure for 'fail') and health with `health`. */
  async function render(plans: PlanSummary[] | 'fail', health?: { environment: string; version: string }) {
    const fixture = TestBed.createComponent(SiteFooter);
    if (health) TestBed.inject(HealthService).load();
    fixture.detectChanges();
    const call = http.expectOne('/api/v1/plans');
    if (plans === 'fail') call.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else call.flush(plans);
    if (health) http.expectOne('/api/v1/health').flush({ status: 'ok', ...health });
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  const column = (el: HTMLElement, label: string) =>
    [...el.querySelectorAll('.col')].find((c) => c.querySelector('h2')?.textContent?.trim() === label)!;
  const items = (col: Element) =>
    [...col.querySelectorAll('li')].map((li) => {
      const a = li.querySelector('a');
      return [li.textContent?.trim(), a ? a.getAttribute('href') : null];
    });

  it('ST05_AC1 the columns come in the order Plans, Site, Help, Legal, after the brand block', async () => {
    const el = await render([]);
    expect([...el.querySelectorAll('.col h2')].map((h) => h.textContent?.trim())).toEqual([
      'Plans',
      'Site',
      'Help',
      'Legal',
    ]);
    const logo = el.querySelector<HTMLAnchorElement>('.brand-logo')!;
    expect(logo.getAttribute('href')).toBe('/');
    expect(logo.querySelector('img')?.getAttribute('alt')).toBe('C1X');
    expect(el.querySelector('.tagline')?.textContent?.trim()).toBe('Woodworking plans, sized to you. Free. No account.');
    const coffee = el.querySelector<HTMLAnchorElement>('.brand .btn-outline')!;
    expect(coffee.textContent?.trim()).toBe('Buy me a coffee');
    expect(coffee.getAttribute('href')).toBe('/about#coffee');
    expect(el.querySelector('.copyright')?.textContent).toContain('© 2026 C1X · Cut Once');
    const safety = el.querySelector<HTMLAnchorElement>('.safety a')!;
    expect(safety.textContent?.trim()).toBe('Safety notes');
    expect(safety.getAttribute('href')).toBe('/legal#safety');
  });

  it('ST05_AC2 a live plan is a link, coming plans are plain text, in the API order, then All plans', async () => {
    const el = await render([plan('b', 'coming'), plan('a', 'live'), plan('c', 'coming')]);
    expect(items(column(el, 'Plans'))).toEqual([
      ['Plan b', null],
      ['Plan a', '/a'],
      ['Plan c', null],
      ['All plans →', '/plans'],
    ]);
  });

  it('ST05_AC2 an empty or failed plan list leaves only All plans', async () => {
    expect(items(column(await render([]), 'Plans'))).toEqual([['All plans →', '/plans']]);
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    expect(items(column(await render('fail'), 'Plans'))).toEqual([['All plans →', '/plans']]);
  });

  it('ST05_AC3 Site, Help and Legal go where the story says', async () => {
    const el = await render([]);
    expect(items(column(el, 'Site'))).toEqual([['Home', '/'], ['About', '/about']]);
    expect(items(column(el, 'Help'))).toEqual([
      ['Support', '/support'],
      ['support@cutonce.build', 'mailto:support@cutonce.build'],
    ]);
    expect(items(column(el, 'Legal'))).toEqual([
      ['Safety', '/legal#safety'],
      ['Terms', '/legal#terms'],
      ['Privacy', '/privacy'],
    ]);
  });

  it('CR14_AC5 production (and before health answers) lists no link to the draft pages', async () => {
    const el = await render([], { environment: 'Production', version: '0.5.0' });
    expect(items(column(el, 'Legal')).map(([, href]) => href)).toEqual(['/legal#safety', '/legal#terms', '/privacy']);
  });

  it('CR14_AC5 UAT adds Resend my unlock link and Corrections to the Legal column', async () => {
    const el = await render([], { environment: 'UAT', version: '0.5.0-rc.1' });
    expect(items(column(el, 'Legal')).slice(3)).toEqual([
      ['Resend my unlock link', '/resend'],
      ['Corrections', '/corrections'],
    ]);
  });

  it('ST05_AC4 production shows v0.4.0 in the footer text style', async () => {
    const el = await render([], { environment: 'Production', version: '0.4.0' });
    const version = el.querySelector('.version');
    expect(version?.textContent?.trim()).toBe('v0.4.0');
    expect(version?.classList).toContain('type-small');
  });

  it('ST05_AC4 UAT shows no version', async () => {
    const el = await render([], { environment: 'UAT', version: '0.4.0-rc.1' });
    expect(el.querySelector('.version')).toBeNull();
  });

  it('ST05_AC4 a failed health call shows no version', async () => {
    const fixture = TestBed.createComponent(SiteFooter);
    TestBed.inject(HealthService).load();
    fixture.detectChanges();
    http.expectOne('/api/v1/plans').flush([]);
    http.expectOne('/api/v1/health').flush('down', { status: 502, statusText: 'Bad Gateway' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.version')).toBeNull();
  });

  it('ST05_AC6 the footer has no "Show us your build"', async () => {
    const el = await render([plan('a', 'live')]);
    expect(el.textContent).not.toMatch(/show us your build/i);
    expect(el.querySelector('a[href^="/share"]')).toBeNull();
  });

  it('ST05_AC7 a made-up plan list: the footer lists that plan', async () => {
    const el = await render([plan('bench-hook', 'live')]);
    expect(items(column(el, 'Plans'))[0]).toEqual(['Plan bench-hook', '/bench-hook']);
  });
});
