// EP-Home-and-About/ST-01: what the plan cards show for each kind of plan, and how they ask for it. Layout, the
// still picture itself and the drawing surfaces are measured in the browser (e2e/plan-cards.spec.ts); jsdom has
// neither layout nor WebGL, and here the viewer never counts as on screen, so nothing is drawn.
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import type { ConfigureResponse, PlanSummary } from '../api/models';
import defaultJson from '../../testing/fixtures/tote-wall-default.json';
import plansJson from '../../testing/fixtures/plans.json';
import { PlansService } from '../core/plans.service';
import { PartsViewer } from '../viewer/parts-viewer';
import { PlanCards } from './plan-cards';

const build = defaultJson as unknown as ConfigureResponse; // TW-GC-01, the default build
const live = (plansJson as unknown as PlanSummary[])[0];
const coming = (id: string, name: string): PlanSummary => ({
  id,
  version: 1,
  name,
  status: 'coming',
  access: 'free',
  category: 'Storage',
  summary: 'Plan being drawn up now.',
  area: 'workshop',
  price: null,
  skill: 'beginner',
  skillText: 'Beginner',
  time: 'One day',
});
const down = { status: 502, statusText: 'Bad Gateway' };
const configureUrl = `/api/v1/plans/${live.id}/configure`;

describe('Plan cards', () => {
  let http: HttpTestingController;

  beforeEach(() => {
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
  });

  afterEach(() => {
    http.verify();
    vi.unstubAllGlobals();
  });

  /** Lets the cards' own effects and requests run until nothing is left waiting. */
  async function settle(fixture: ReturnType<typeof TestBed.createComponent<PlanCards>>) {
    for (let i = 0; i < 3; i++) {
      fixture.detectChanges();
      await fixture.whenStable();
    }
  }

  /** The cards, with the list answered by `list` (or a failure) and the tote wall's build by `configure`. */
  async function render(list: PlanSummary[] | 'fail', configure?: ConfigureResponse | 'fail') {
    const fixture = TestBed.createComponent(PlanCards);
    fixture.detectChanges();
    const call = http.expectOne('/api/v1/plans');
    if (list === 'fail') call.flush('down', down);
    else call.flush(list);
    await settle(fixture);
    if (configure) {
      const request = http.expectOne(configureUrl);
      if (configure === 'fail') request.flush('down', down);
      else request.flush(configure);
      await settle(fixture);
    }
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('ST01_AC1 a live plan shows its tag, name, summary, a button to its page and a picture of the default build', async () => {
    const { fixture, el } = await render([live], build);
    const card = el.querySelector('li')!;

    expect(card.querySelector('.chip')!.textContent).toBe('Ready to plan');
    expect(card.querySelector('h2')!.textContent).toBe(live.name);
    expect(card.querySelector('.text p')!.textContent).toBe(live.summary);
    const button = card.querySelector('a')!;
    expect(button.textContent).toContain('Plan your build');
    expect(button.getAttribute('href')).toBe(`/${live.id}`);
    expect(card.textContent).toContain('PLAN_01');
    const viewer = fixture.debugElement.query(By.directive(PartsViewer));
    expect(viewer.componentInstance.parts()).toEqual(build.parts);
    expect(viewer.componentInstance.extent()).toEqual(build.extent);
    expect(viewer.componentInstance.mode()).toBe('still');
    expect(viewer.nativeElement.querySelector('canvas').getAttribute('aria-label')).toBe(`Model of the ${live.name}`);
  });

  it('ST01_AC2 a plan in the shop shows its tag, name, summary and a drawing, with no button or link', async () => {
    const { el } = await render([
      coming('drill-battery-wall', 'Power tool & battery rack'),
      coming('file-cabinet-workbench', 'File cabinet workbench'),
    ]);
    const cards = [...el.querySelectorAll('li')];

    expect(cards.map((c) => c.querySelector('.chip')!.textContent)).toEqual(['In the shop', 'In the shop']);
    expect(cards.map((c) => c.querySelector('h2')!.textContent)).toEqual(['Power tool & battery rack', 'File cabinet workbench']);
    expect(cards.map((c) => c.querySelector('.text p')!.textContent)).toEqual(['Plan being drawn up now.', 'Plan being drawn up now.']);
    expect(cards.map((c) => c.textContent)).toEqual([expect.stringContaining('PLAN_01'), expect.stringContaining('PLAN_02')]);
    expect(el.querySelectorAll('a, button')).toHaveLength(0);
    expect(cards.map((c) => c.querySelector('svg')?.getAttribute('aria-label'))).toEqual([
      expect.stringContaining('wall rack'),
      expect.stringContaining('file cabinets'),
    ]);
    http.expectNone(configureUrl); // nothing to draw, so nothing is asked for
  });

  it('ST01_AC2 a plan in the shop with an id that has no drawing shows the grid panel with its name', async () => {
    const { el } = await render([coming('something-new', 'Something new')]);
    const card = el.querySelector('li')!;

    expect(card.querySelector('svg')).toBeNull();
    expect(card.querySelector('.generic')!.textContent).toBe('Something new');
    expect(card.querySelector('.chip')!.textContent).toBe('In the shop');
    expect(card.querySelector('a')).toBeNull();
  });

  it('ST01_AC3 a default build the page already holds is not asked for again', async () => {
    const service = TestBed.inject(PlansService);
    service.defaultBuild(live.id).subscribe();
    http.expectOne(configureUrl).flush(build); // the page's first reader (the Home opener, say)

    const { fixture } = await render([live]);

    http.expectNone(configureUrl);
    expect(fixture.debugElement.query(By.directive(PartsViewer)).componentInstance.parts()).toEqual(build.parts);
  });

  it('ST01_AC4 when the plans list fails the area says so and nothing reaches the console', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const { el } = await render('fail');

    expect(el.querySelector('li')).toBeNull();
    expect(el.textContent).toContain('The plans are taking a break. Try again in a moment.');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('ST01_AC5 a live plan whose default build fails keeps its words and its button, and says the model is taking a break', async () => {
    const log = vi.spyOn(console, 'error').mockImplementation(() => {});
    const { el } = await render([live], 'fail');
    const card = el.querySelector('li')!;

    expect(card.querySelector('h2')!.textContent).toBe(live.name);
    expect(card.querySelector('.text p')!.textContent).toBe(live.summary);
    expect(card.querySelector('a')!.getAttribute('href')).toBe(`/${live.id}`);
    expect(card.textContent).toContain('The model is taking a break.');
    expect(log).not.toHaveBeenCalled();
    log.mockRestore();
  });

  it('ST01_AC5 a default build the engine calls invalid is the same: the card stays, the picture says so', async () => {
    const { el } = await render([live], { ...build, outcome: 'invalid', parts: [], extent: null });
    const card = el.querySelector('li')!;

    expect(card.querySelector('a')).not.toBeNull();
    expect(card.textContent).toContain('The model is taking a break.');
  });

  it('ST01 while the plans list loads the area holds its place, and the cards come in the list order', async () => {
    const fixture = TestBed.createComponent(PlanCards);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.holding')!.getAttribute('aria-busy')).toBe('true');

    http.expectOne('/api/v1/plans').flush([live, coming('a', 'A'), coming('b', 'B')]);
    await settle(fixture);
    http.expectOne(configureUrl).flush(build);
    await settle(fixture);

    expect(el.querySelector('.holding')).toBeNull();
    expect([...el.querySelectorAll('li h2')].map((h) => h.textContent)).toEqual([live.name, 'A', 'B']);
    expect([...el.querySelectorAll('.number')].map((n) => n.textContent)).toEqual(['PLAN_01', 'PLAN_02', 'PLAN_03']);
  });
});
