import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import type { ConfigureResponse, PlanDetail, PlanSummary } from './models';
import { PlansApi } from './plans-api';

// The sample responses are typed from the API's description, so a renamed or missing field in them
// fails the type check. The plan is made up: nothing in the client knows a real one.
const summary: PlanSummary = {
  id: 'test-shelf',
  version: 1,
  name: 'Test shelf',
  status: 'live',
  access: 'free',
  category: 'storage',
  summary: 'A shelf made up for the tests.',
  area: 'workshop',
  build: 'builtAndTested',
  skill: 'beginner',
  skillText: 'Beginner',
  time: 'One day',
  released: true,
};

const detail: PlanDetail = {
  ...summary,
  inputs: [
    {
      type: 'bool',
      key: 'braced',
      label: 'Braced',
      group: 'Frame',
      order: 1,
      help: null,
      visibleWhen: null,
      default: true,
    },
  ],
  groups: [{ name: 'Frame', collapsed: false }],
  catalogs: { totes: null },
  showcase: [{ name: 'Small', inputs: { width: '24' } }],
  views: [],
  commonSizes: [],
  priceNotes: [],
  includes: [],
};

/** One part: a turned brace with a clipped corner. */
const configured: ConfigureResponse = {
  plan: { id: 'test-shelf', version: 1 },
  outcome: 'ok',
  defaultView: { x: 0.6, y: 0.35, z: 1 },
  inputs: { width: '30' },
  inputText: { width: '30' },
  notices: [],
  validation: [],
  checks: [],
  reference: { totes: {}, stock: {}, choices: {} },
  boardLayout: [],
  buyList: [],
  shopping: null,
  parts: [
    {
      id: 'brace-1',
      partNumber: 'B-01',
      name: 'Brace',
      role: 'cut',
      stock: '2x4',
      length: 40,
      width: 3.5,
      thickness: 1.5,
      min: { x: 0, y: 0, z: 0 },
      orientation: { x: 'length', y: 'width', z: 'thickness' },
      rotation: { run: 4, rise: 3 },
      cuts: [{ kind: 'clip', corner: 'u-min-v-max', du: 2, dv: 1.5, angleText: '53.1°' }],
      appearance: 'lumber-treated',
      assemble: 'slide-in',
      shape: 'box',
      step: 1,
      group: null,
      containerHints: null,
      size: { x: 34.1, y: 26.8, z: 1.5 },
      faceAxes: { u: 'x', v: 'y' },
      lengthText: '40"',
      widthText: '3 1/2"',
      thicknessText: '1 1/2"',
    },
  ],
  hardware: [],
  steps: [],
  summary: [],
  extent: null,
};

describe('PlansApi (EP-Model-Viewer/ST-01)', () => {
  let api: PlansApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(PlansApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify()); // no call we didn't expect

  it('ST01_AC2 list() gets /api/v1/plans and returns the plans', () => {
    let result: PlanSummary[] | undefined;
    api.list().subscribe((plans) => (result = plans));

    const req = http.expectOne('/api/v1/plans');
    expect(req.request.method).toBe('GET');
    req.flush([summary]);

    expect(result?.[0].status).toBe('live');
  });

  it('ST01_AC2 get(id) gets /api/v1/plans/{id} and returns the plan', () => {
    let result: PlanDetail | undefined;
    api.get('test-shelf').subscribe((plan) => (result = plan));

    const req = http.expectOne('/api/v1/plans/test-shelf');
    expect(req.request.method).toBe('GET');
    req.flush(detail);

    expect(result?.inputs[0].type).toBe('bool');
    expect(result?.showcase[0].inputs['width']).toBe('24');
  });

  it('ST01_AC2 configure(id) posts to .../configure and returns a part with rotation and cuts', () => {
    let result: ConfigureResponse | undefined;
    api
      .configure('test-shelf', { inputs: { width: '30' } })
      .subscribe((response) => (result = response));

    const req = http.expectOne('/api/v1/plans/test-shelf/configure');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ inputs: { width: '30' } });
    req.flush(configured);

    const part = result!.parts[0];
    expect(part.rotation).toEqual({ run: 4, rise: 3 });
    expect(part.appearance).toBe('lumber-treated');
    expect(part.assemble).toBe('slide-in');
    const cut = part.cuts[0];
    // `kind` narrows the union: `corner` only exists on a clip.
    expect(cut.kind === 'clip' && cut.corner).toBe('u-min-v-max');
  });

  it('ST01_AC2 configure(id) with no request sends an empty body: the default build', () => {
    api.configure('test-shelf').subscribe();

    const req = http.expectOne('/api/v1/plans/test-shelf/configure');
    expect(req.request.body).toEqual({});
    req.flush(configured);
  });

  it('ST01_Req3 an id cannot reach another path', () => {
    api.get('a/../b?x').subscribe();

    http.expectOne('/api/v1/plans/a%2F..%2Fb%3Fx').flush(detail);
  });

  it('ST01_Req3 an empty, "." or ".." id fails like an unknown plan and sends nothing', () => {
    const statuses: number[] = [];
    const failed = { error: (error: HttpErrorResponse) => statuses.push(error.status) };
    for (const id of ['', '.', '..']) {
      api.get(id).subscribe(failed);
      api.configure(id).subscribe(failed);
    }

    http.expectNone(() => true); // `/api/v1/plans/..` would have become `/api/v1/`
    expect(statuses).toEqual([404, 404, 404, 404, 404, 404]);
  });

  it('ST01_Req3 an unknown plan errors with the status', () => {
    let status: number | undefined;
    api.get('nope').subscribe({ error: (error: HttpErrorResponse) => (status = error.status) });

    http.expectOne('/api/v1/plans/nope').flush('', { status: 404, statusText: 'Not Found' });

    expect(status).toBe(404);
  });
});
