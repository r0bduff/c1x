import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { HealthResponse, HealthService, toBuildDisplay } from './core/health.service';

@Component({ template: '<p class="page">home page</p>' })
class HomeStub {}

@Component({ template: '<p class="page">other page</p>' })
class OtherStub {}

const uat: HealthResponse = {
  status: 'ok',
  version: '0.3.0-rc.2',
  commit: 'a1b2c3d',
  builtAt: '2026-12-07T15:00:00Z',
  environment: 'UAT',
};

const production: HealthResponse = {
  status: 'ok',
  version: '0.3.0',
  commit: 'f00ba12',
  builtAt: '2026-12-07T15:00:00Z',
  environment: 'Production',
};

describe('App', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    // jsdom has no matchMedia; the header listens for the 900px breakpoint.
    vi.stubGlobal('matchMedia', () => ({
      matches: false,
      addEventListener: () => {},
      removeEventListener: () => {},
    }));
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([
          { path: '', component: HomeStub },
          { path: 'tote-wall', component: OtherStub },
        ]),
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify(); // no health call left unanswered, and none we didn't expect
    vi.unstubAllGlobals();
  });

  /** Renders the app on `url`, answers the one health call with `respond`, and returns the root element. */
  async function render(
    url: string,
    respond: (req: ReturnType<HttpTestingController['expectOne']>) => void,
  ) {
    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl(url);
    fixture.detectChanges();
    const req = http.expectOne('/api/v1/health');
    expect(req.request.method).toBe('GET');
    respond(req);
    http.expectOne('/api/v1/plans').flush([]); // the header's plan list (ST-03)
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  const banner = (el: HTMLElement) => el.querySelector('.env-banner');
  const version = (el: HTMLElement) => el.querySelector('.site-footer .version');

  it('should create the app', async () => {
    const { fixture } = await render('/', (req) => req.flush(production));
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('ST04_AC1 shows the UAT banner on the home page and on another route', async () => {
    const { fixture, el } = await render('/', (req) => req.flush(uat));

    expect(el.querySelector('.page')?.textContent).toContain('home page');
    expect(banner(el)?.textContent?.trim()).toBe('UAT · 0.3.0-rc.2 · a1b2c3d');
    expect(banner(el)?.getAttribute('title')).toContain('2026-12-07T15:00:00Z');
    // The banner is above the header.
    const header = el.querySelector('app-site-header')!;
    expect(
      banner(el)!.compareDocumentPosition(header) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
    expect(version(el)).toBeNull();

    await TestBed.inject(Router).navigateByUrl('/tote-wall');
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('.page')?.textContent).toContain('other page');
    expect(banner(el)?.textContent?.trim()).toBe('UAT · 0.3.0-rc.2 · a1b2c3d');
  });

  it('HomeST04_Req2 the header floats over the Home opener and sits in the page everywhere else', async () => {
    const { fixture, el } = await render('/', (req) => req.flush(production));
    const header = () => el.querySelector('app-site-header header')!;
    await TestBed.inject(Router).navigateByUrl('/'); // a first navigation to Home ends on Home
    fixture.detectChanges();
    expect(header().classList).toContain('floating');

    await TestBed.inject(Router).navigateByUrl('/tote-wall');
    await fixture.whenStable();
    fixture.detectChanges();
    expect(header().classList).not.toContain('floating');

    await TestBed.inject(Router).navigateByUrl('/?from=link');
    await fixture.whenStable();
    fixture.detectChanges();
    expect(header().classList).toContain('floating');
  });

  it('ST04_AC2 in production shows no banner and "v0.3.0" in the footer', async () => {
    const { el } = await render('/', (req) => req.flush(production));

    expect(banner(el)).toBeNull();
    expect(version(el)?.textContent?.trim()).toBe('v0.3.0');
    expect(version(el)?.classList).toContain('type-small');
  });

  it('ST04_AC3 when the health call fails, the page renders with no banner, no version and no error', async () => {
    const { el } = await render('/', (req) =>
      req.flush('down', { status: 502, statusText: 'Bad Gateway' }),
    );

    expect(el.querySelector('.page')?.textContent).toContain('home page');
    expect(el.querySelector('.site-footer')).not.toBeNull();
    expect(banner(el)).toBeNull();
    expect(version(el)).toBeNull();
    expect(el.textContent).not.toMatch(/error|unreachable|fail/i);
  });

  it('ST04_AC4 calls health once per page load, not per route change', async () => {
    const { fixture } = await render('/', (req) => req.flush(uat));
    const router = TestBed.inject(Router);

    for (const url of ['/tote-wall', '/', '/tote-wall']) {
      await router.navigateByUrl(url);
      await fixture.whenStable();
      fixture.detectChanges();
    }

    TestBed.inject(HealthService).load(); // a second load() in the same page load does nothing

    http.expectNone('/api/v1/health'); // render() already took the one call
  });
});

describe('toBuildDisplay', () => {
  it('ST04_Req2 banner for any non-production environment', () => {
    expect(
      toBuildDisplay({
        ...uat,
        environment: 'Development',
        version: '0.2.0-local',
        commit: 'unknown',
      }),
    ).toEqual({
      kind: 'banner',
      text: 'Development · 0.2.0-local · unknown',
      builtAt: '2026-12-07T15:00:00Z',
    });
  });

  it('ST04_AC2 environment names are case-insensitive, like ASP.NET: "production" is production', () => {
    expect(toBuildDisplay({ ...production, environment: 'production' })).toEqual({
      kind: 'version',
      text: 'v0.3.0',
    });
  });

  it('ST04_Req4 nothing when the response has no version (an older API) or no response', () => {
    expect(toBuildDisplay({ status: 'ok' })).toEqual({ kind: 'none' });
    expect(toBuildDisplay({ ...uat, version: '' })).toEqual({ kind: 'none' });
    expect(toBuildDisplay(null)).toEqual({ kind: 'none' });
  });
});
