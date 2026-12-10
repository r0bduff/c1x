// EP-Model-Viewer/ST-04: /tote-wall shows the default build from the API.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse } from '../../api/models';
import defaultJson from '../../../testing/fixtures/tote-wall-default.json';
import { PartsViewer } from '../../viewer/parts-viewer';
import { ToteWall } from './tote-wall';

const build = defaultJson as unknown as ConfigureResponse;
const message = 'The model is taking a break. Try again in a moment.';

describe('ToteWall', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<ToteWall>;
  let el: HTMLElement;

  beforeEach(() => {
    // jsdom has none. The viewer never counts as on screen, so nothing is drawn here.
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
    fixture = TestBed.createComponent(ToteWall);
    el = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  const call = () => http.expectOne('/api/v1/plans/tote-wall/configure');
  const answer = (result: ConfigureResponse = build) => {
    call().flush(result);
    fixture.detectChanges();
  };
  const viewer = (): PartsViewer | undefined =>
    fixture.debugElement.query(By.directive(PartsViewer))?.componentInstance;
  const clean = (e: Element) => e.textContent!.replace(/\s+/g, ' ').trim();
  const all = (selector: string) => [...el.querySelectorAll(selector)].map(clean);

  it('ST06_AC2 the viewer is given the response\'s own extent to frame by', () => {
    answer();
    expect(viewer()!.extent()).toEqual(build.extent);
  });

  it('ST04_AC1 the viewer gets the parts and the summary shows every value, in order', () => {
    const request = call();
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({}); // no inputs: the default build
    expect(viewer()).toBeUndefined(); // loading: no model and no apology yet
    request.flush(build);
    fixture.detectChanges();

    expect(viewer()!.parts()).toEqual(build.parts);
    expect(viewer()!.mode()).toBe('drag');

    const singles = build.summary.filter((v) => v.kind === 'single');
    const tables = build.summary.filter((v) => v.kind === 'table');
    expect(all('.summary li')).toEqual(singles.map((v) => `${v.text} ${v.label}`));
    expect(all('.tables h2')).toEqual(tables.map((v) => v.label));
    expect(all('.tables th')).toEqual(tables.flatMap((v) => v.columns));
    expect(all('.tables td')).toEqual(tables.flatMap((v) => v.rows.flat().map((c) => c.text)));
  });

  it('ST04_AC2 the reach warning shows with the API message', () => {
    answer();

    const warning = build.validation.find((m) => m.code === 'REACH_HIGH')!;
    expect(all('.notice p')).toEqual([`Heads up: ${warning.message}`]);
  });

  it('ST04_AC3 a made-up summary of one single value and one table is rendered', () => {
    answer({
      ...build,
      validation: [],
      summary: [
        {
          kind: 'single',
          key: 'shelfArea',
          label: 'Shelf',
          value: 7,
          unit: 'sqft',
          text: '7 sq ft',
          isHeadline: true,
        },
        {
          kind: 'table',
          key: 'pegs',
          label: 'Peg spots',
          columns: ['Peg', 'Height'],
          rows: [[{ kind: 'text', text: 'Left' }, { kind: 'number', value: 3, unit: 'in', text: '3"' }]],
          isHeadline: false,
        },
      ],
    });

    expect(all('.summary li')).toEqual(['7 sq ft Shelf']);
    expect(all('.tables h2')).toEqual(['Peg spots']);
    expect(all('.tables th, .tables td')).toEqual(['Peg', 'Height', 'Left', '3"']);
    expect(el.querySelector('.notice')).toBeNull();
  });

  const hidden = () => {
    expect(el.textContent).toContain(message);
    expect(el.querySelector('.summary, .tables, .notice, .frame-hint')).toBeNull();
    expect(el.querySelector('.shop')).not.toBeNull();
  };

  it('ST04_AC4 a failed configure call shows the empty state and no summary', () => {
    call().flush('down', { status: 502, statusText: 'Bad Gateway' });
    fixture.detectChanges();

    hidden();
  });

  it('ST04_Req6 an invalid result counts as a failure', () => {
    answer({ ...build, outcome: 'invalid', parts: [] });

    hidden();
  });

  it('ST04_Req1 the view buttons wait for the model, so no press is lost', () => {
    const off = () =>
      [...el.querySelectorAll<HTMLButtonElement>('.view-btn')].map((b) => b.disabled);
    expect(off()).toEqual([true, true, true]);

    answer();

    expect(off()).toEqual([false, false, false]);
  });

  it('ST04_Req4 the inputs are off, show no numbers and say why', () => {
    answer();

    const inputs = el.querySelector<HTMLFieldSetElement>('fieldset')!;
    expect(inputs.disabled).toBe(true);
    expect(inputs.textContent).toContain('Adjusting comes next');
    expect([...inputs.querySelectorAll('input')].map((i) => i.value)).toEqual(['', '']);
    expect([...inputs.querySelectorAll('.value')].map(clean)).toEqual(['', '']);
  });
});
