// EP-Model-Viewer/ST-03: the home page's plans and hero model come from the API.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse, PlanSummary } from '../../api/models';
import plansJson from '../../../testing/fixtures/plans.json';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import { PartsViewer } from '../../viewer/parts-viewer';
import { Home } from './home';

const plans = plansJson as unknown as PlanSummary[];
const build = defaultJson as unknown as ConfigureResponse;
const message = 'The model is taking a break. Try again in a moment.';
const down = { status: 502, statusText: 'Bad Gateway' };

describe('Home', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<Home>;
  let el: HTMLElement;

  beforeEach(() => {
    // jsdom has neither. The viewer never counts as on screen, so nothing is drawn here.
    vi.stubGlobal('matchMedia', () => ({
      matches: true,
      addEventListener: () => {},
      removeEventListener: () => {},
    }));
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(Home);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  const listCall = () => http.expectOne('/api/v1/plans');
  const configureCall = (id = 'tote-wall') => http.expectOne(`/api/v1/plans/${id}/configure`);
  const viewer = (): PartsViewer | undefined =>
    fixture.debugElement.query(By.directive(PartsViewer))?.componentInstance;
  const text = (selector: string) => el.querySelector(selector)?.textContent?.trim();
  const arrow = (name: string) =>
    el.querySelector<HTMLButtonElement>(`button[aria-label="${name} plan"]`)!;

  function answer(list: PlanSummary[] = plans, result: ConfigureResponse = build): void {
    listCall().flush(list);
    configureCall().flush(result);
    fixture.detectChanges();
  }

  it('ST06_AC2 the hero viewer is given the response\'s own extent to frame by', () => {
    answer();
    expect(viewer()!.extent()).toEqual(build.extent);
  });

  it('ST03_AC1 the hero viewer receives exactly the parts of the default build', () => {
    listCall().flush(plans);
    const call = configureCall();
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual({}); // no inputs: the default build
    fixture.detectChanges();
    expect(viewer()).toBeUndefined(); // loading: no model and no apology yet
    expect(el.textContent).not.toContain(message);

    call.flush(build);
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(viewer()!.mode()).toBe('hero');
    expect(viewer()!.offsetX()).toBe(48);
  });

  it('ST03_AC2 one live plan shows with the two placeholders, captioned 01 / 03', () => {
    answer();

    const dots = [...el.querySelectorAll('.dot-btn')].map((d) => d.getAttribute('aria-label'));
    expect(dots).toEqual(['Tote Wall', 'Workbench (in the shop)', 'Lumber cart (in the shop)']);
    expect(text('.caption')).toBe('01 / 03 · Tote Wall');
    expect(el.querySelector('.cta-row a')!.getAttribute('href')).toBe('/tote-wall');
    expect(text('.cta-row a')).toBe('Configure the tote wall');
  });

  it('ST03_AC2 coming plans in the catalog are not listed (MV-D6)', () => {
    answer([...plans, { ...plans[0], id: 'later', name: 'Later', status: 'coming' }]);

    expect(text('.caption')).toBe('01 / 03 · Tote Wall');
  });

  it('ST03_Req1 other live plans are fetched when picked, then kept', () => {
    answer([...plans, { ...plans[0], id: 'cart', name: 'Cart' }]);
    http.expectNone('/api/v1/plans/cart/configure');

    arrow('Next').click();
    const cartParts = build.parts.slice(0, 2);
    configureCall('cart').flush({ ...build, parts: cartParts });
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(cartParts);

    arrow('Previous').click(); // back to the first: no second call (http.verify)
    arrow('Next').click();
    fixture.detectChanges();
    expect(viewer()!.parts()).toEqual(cartParts);
  });

  it('ST03_Req3 a coming plan scales the model away and swaps the button for "in the shop"', () => {
    answer();

    arrow('Previous').click(); // wraps to the last one
    fixture.detectChanges();

    expect(text('.caption')).toBe('03 / 03 · Lumber cart · in the shop');
    expect(viewer()!.hidden()).toBe(true);
    expect(text('.soon-name')).toBe('Lumber cart');
    expect(el.querySelector('.cta-row a')).toBeNull();
  });

  it('ST03_AC3 a failed configure call shows the empty state', () => {
    listCall().flush(plans);
    configureCall().flush('down', down); // an unhandled error would fail the test run
    fixture.detectChanges();

    expect(el.textContent).toContain(message);
    expect(el.querySelector('.cta-row a')).not.toBeNull();
    arrow('Next').click(); // the rest of the page still works
    fixture.detectChanges();
    expect(text('.soon-name')).toBe('Workbench');
  });

  it('ST03_Req5 an invalid result shows the empty state', () => {
    answer(plans, { ...build, outcome: 'invalid', parts: [] });

    expect(el.textContent).toContain(message);
  });

  it('ST03_Req5 a failed plan list shows the empty state and no switcher', () => {
    listCall().flush('down', down);
    fixture.detectChanges();

    expect(el.textContent).toContain(message);
    expect(el.querySelector('.switcher-row')).toBeNull();
    expect(el.querySelector('h1')).not.toBeNull();
  });
});
