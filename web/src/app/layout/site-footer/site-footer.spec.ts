// EP-Site-Shell/ST-05, trimmed by EP-Paid-Plans/ST-05: what the footer lists and where its links go. Sizes and layout are measured in the browser
// tests (e2e/site-footer.spec.ts); jsdom has no layout. The "no plan named in the source" check is in
// scripts/viewer-generic.test.mjs (ST05_AC7).
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { HealthService } from '../../core/health.service';
import { SiteFooter } from './site-footer';

describe('SiteFooter', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  /** The plan list the footer's offer link waits on. */
  const answerPlans = (access: 'free' | 'paid' = 'free') => http.expectOne('/api/v1/plans').flush([{ id: 'p', access }]);

  /** Renders the footer and answers the health call with `health`. */
  async function render(health?: { environment: string; version: string }, access: 'free' | 'paid' = 'free') {
    const fixture = TestBed.createComponent(SiteFooter);
    if (health) TestBed.inject(HealthService).load();
    fixture.detectChanges();
    answerPlans(access);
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

  it('ST05_AC1 the columns come in the order Plans, Site, Legal, after the brand block', async () => {
    const el = await render();
    expect([...el.querySelectorAll('.col h2')].map((h) => h.textContent?.trim())).toEqual(['Plans', 'Site', 'Legal']);
    const logo = el.querySelector<HTMLAnchorElement>('.brand-logo')!;
    expect(logo.getAttribute('href')).toBe('/');
    expect(logo.querySelector('img')?.getAttribute('alt')).toBe('C1X');
    expect(el.querySelector('.tagline')?.textContent?.trim()).toBe('Woodworking plans, drawn to your numbers.');
    expect(el.querySelector('.copyright')?.textContent).toContain('© 2026 C1X · Cut Once');
    const safety = el.querySelector<HTMLAnchorElement>('.safety a')!;
    expect(safety.textContent?.trim()).toBe('Safety notes');
    expect(safety.getAttribute('href')).toBe('/legal#safety');
  });

  it('ST05_AC3 the columns list what the Footer board lists, and no single plan', async () => {
    const el = await render();
    expect(items(column(el, 'Plans'))).toEqual([['All plans', '/plans']]);
    expect(items(column(el, 'Site'))).toEqual([['Home', '/'], ['About', '/about'], ['Get my plans back', '/resend'], ['Support', '/support']]);
    expect(items(column(el, 'Legal'))).toEqual([['Legal and privacy', '/legal']]);
  });

  it('ST05_AC4 production shows v0.4.0 in the footer text style', async () => {
    const el = await render({ environment: 'Production', version: '0.4.0' });
    const version = el.querySelector('.version');
    expect(version?.textContent?.trim()).toBe('v0.4.0');
    expect(version?.classList).toContain('type-small');
  });

  it('ST05_AC4 UAT shows no version', async () => {
    const el = await render({ environment: 'UAT', version: '0.4.0-rc.1' });
    expect(el.querySelector('.version')).toBeNull();
  });

  it('ST05_AC4 a failed health call shows no version', async () => {
    const fixture = TestBed.createComponent(SiteFooter);
    TestBed.inject(HealthService).load();
    fixture.detectChanges();
    answerPlans();
    http.expectOne('/api/v1/health').flush('down', { status: 502, statusText: 'Bad Gateway' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.version')).toBeNull();
  });

  it('ST19_AC1 with a paid plan listed "Show us your build" follows About in the Site column', async () => {
    const el = await render(undefined, 'paid');
    expect(items(column(el, 'Site')).slice(1, 3)).toEqual([['About', '/about'], ['Show us your build', '/share']]);
  });

  it('ST19_AC3 with no paid plan the footer has no "Show us your build"', async () => {
    const el = await render();
    expect(el.textContent).not.toMatch(/show us your build/i);
    expect(el.querySelector('a[href^="/share"]')).toBeNull();
  });
});
