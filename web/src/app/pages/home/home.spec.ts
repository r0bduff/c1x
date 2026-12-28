// EP-Home-and-About/HA-D20: Home's words and prices. jsdom has no WebGL, so this is the page without its drawing;
// the scroll through the wall is e2e/home.spec.ts.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import type { PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import { Home } from './home';

const wall = (plansJson as unknown as PlanSummary[])[0];
const paid = (id: string, priceNowCents: number): PlanSummary => ({ ...wall, id, name: `Plan ${id}`, access: 'paid', priceCents: 2000, priceNowCents });

describe('Home without its drawing', () => {
  async function render(list: PlanSummary[] | 'fail') {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const fixture = TestBed.createComponent(Home);
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    const request = http.expectOne('/api/v1/plans');
    if (list === 'fail') request.flush('down', { status: 502, statusText: 'Bad Gateway' });
    else request.flush(list);
    const el = fixture.nativeElement as HTMLElement;
    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.querySelector('main.plain')).not.toBeNull();
    });
    http.verify(); // no build is asked for when it can't be drawn
    return el;
  }
  const text = (el: Element | null) => el?.textContent?.replace(/\s+/g, ' ').trim();

  it('lists the tote wall first, then every plan with its price, and names the lowest', async () => {
    const el = await render([paid('a', 750), wall, paid('b', 500)]);
    expect([...el.querySelectorAll('li h3')].map(text)).toEqual([`${wall.name} Free`, 'Plan a $7.50', 'Plan b $5']);
    expect([...el.querySelectorAll('li a')].map((a) => a.getAttribute('href'))).toEqual(['/tote-wall', '/a', '/b']);
    expect(text(el)).toContain('The tote wall is free. Plans start at $5.');
  });

  it('names no price when only the free plan is listed, and keeps its words when the list fails', async () => {
    expect(text(await render([wall]))).not.toContain('Plans start at');
    TestBed.resetTestingModule();
    const el = await render('fail');
    expect(text(el.querySelector('h1'))).toBe('Build it to fit.');
    expect(el.querySelector('a.btn')!.getAttribute('href')).toBe('/plans');
  });
});
