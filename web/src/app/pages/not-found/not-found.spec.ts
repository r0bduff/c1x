// EP-Site-Shell/ST-08: the page-not-found page, from the catch-all route and from another route.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../app.routes';
import { NotFound } from './not-found';

@Component({ template: '' })
class Blank {}

/** A route standing in for the plan page's unknown-plan case. */
const standIn = [{ path: 'plan-page', component: NotFound }];

describe('NotFound', () => {
  async function open(url: string, table = routes) {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [provideRouter(table), provideHttpClient(), provideHttpClientTesting()] });
    const harness = await RouterTestingHarness.create();
    const arrived = harness.navigateByUrl(url);
    // An address that could be a plan's waits for the plans list, which says which plan page it gets (PE-D40).
    await new Promise((tick) => setTimeout(tick));
    TestBed.inject(HttpTestingController).match('/api/v1/plans').forEach((call) => call.flush([]));
    await arrived;
    harness.detectChanges();
    return harness;
  }

  for (const [from, url, table] of [
    ['the catch-all route', '/no-such-page', routes],
    ['another route', '/plan-page', standIn],
  ] as const) {
    it(`ST08_AC1_shows_the_page_from_${from.replaceAll(' ', '_')}`, async () => {
      const harness = await open(url, table);
      const page: HTMLElement = harness.routeNativeElement!;
      expect(TestBed.inject(Router).url).toBe(url);
      expect(page.querySelector('h1')!.textContent).toBe('Measured twice. Still not here.');
      expect(page.querySelector('svg text')!.textContent).toBe('404');
      expect([...page.querySelectorAll('a.btn')].map((a) => a.textContent)).toEqual(['See the plans', 'Go home']);
    });
  }

  it('ST08_AC2_buttons_go_to_plans_and_home', async () => {
    const plansIndex = routes.findIndex((r) => r.path === ':planId'); // the plans index will sit above the plan page
    const harness = await open('/no-such-page', [
      ...routes.slice(0, plansIndex),
      { path: 'plans', component: Blank },
      ...routes.slice(plansIndex),
    ]);
    const [plans, home] = [...harness.routeNativeElement!.querySelectorAll('a.btn')] as HTMLAnchorElement[];
    expect(plans.getAttribute('href')).toBe('/plans');
    expect(home.getAttribute('href')).toBe('/');
    plans.click();
    await harness.fixture.whenStable();
    expect(TestBed.inject(Router).url).toBe('/plans');
  });

  it('ST08_AC3_unknown_deeper_addresses_show_the_page', async () => {
    for (const url of ['/tote-wall/extra', '/legal/x', '/support/x']) {
      const harness = await open(url);
      expect(TestBed.inject(Router).url).toBe(url);
      expect(harness.routeNativeElement!.querySelector('h1')!.textContent).toContain('Still not here');
    }
  });

  it('ST08_AC4_drawing_is_labelled_and_heading_is_the_only_h1', async () => {
    const page: HTMLElement = (await open('/nope')).routeNativeElement!;
    const drawing = page.querySelector('svg')!;
    expect(drawing.getAttribute('role')).toBe('img');
    expect(drawing.getAttribute('aria-label')).toBe('A dimension line labelled 404, with nothing between the marks');
    expect(page.querySelectorAll('h1').length).toBe(1);
  });

  it('ST08_AC6_no_catch_all_redirects_home', () => {
    expect(routes.filter((r) => r.redirectTo !== undefined).map((r) => r.path)).toEqual(['privacy']); // EP-Paid-Plans/ST-05
    const last = routes[routes.length - 1];
    expect(last.path).toBe('**');
    expect(last.title).toBe('Page not found · Cut Once');
  });
});
