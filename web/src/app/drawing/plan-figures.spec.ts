// EP-Drawings/ST-03: the figures under the model. Which figures, their numbers and captions come from the plan's own
// views; the drawing comes from the build the page holds. jsdom has no layout, so the frame is given a width.
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import type { ConfigureResponse, PlanDetail, PlanView } from '../api/models';
import big from '../../testing/fixtures/tote-wall-5x5.json';
import small from '../../testing/fixtures/tote-wall-default.json';
import detailJson from '../../testing/fixtures/tote-wall-plan.json';
import { FigureFrame } from './figure-frame';
import { PlanFigures } from './plan-figures';

const views = (detailJson as unknown as PlanDetail).views;
const defaultBuild = small as unknown as ConfigureResponse;
const bigBuild = big as unknown as ConfigureResponse;

describe('PlanFigures', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe(): void {}
        disconnect(): void {}
      },
    );
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(300);
  });
  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  function show(v: PlanView[], build: ConfigureResponse) {
    const fixture = TestBed.createComponent(PlanFigures);
    fixture.componentRef.setInput('views', v);
    fixture.componentRef.setInput('build', build);
    fixture.detectChanges();
    return fixture;
  }
  const text = (el: Element) => el.textContent!.replace(/\s+/g, ' ').trim();

  it('ST03_AC1 the default build shows FIG_01 · Front elevation with its overall sizes and five rail heights', () => {
    const el: HTMLElement = show(views, defaultBuild).nativeElement;

    expect(el.querySelectorAll('app-figure-frame')).toHaveLength(1);
    expect(text(el.querySelector('figcaption')!)).toBe('FIG_01 · Front elevation');
    expect([...el.querySelectorAll('svg text')].map((t) => t.textContent)).toEqual(['91 1/2"', '84 1/2"', '15 7/8"', '31 7/8"', '47 7/8"', '63 7/8"', '79 7/8"']);
  });

  it('ST03_AC2 a plan with no views shows no figure and no empty box', () => {
    const fixture = show([], defaultBuild);

    expect(fixture.nativeElement.querySelector('app-figure-frame, section, svg')).toBeNull();
  });

  it('ST03_AC2 a made-up plan with one view shows FIG_01 and its title, and a second view is FIG_02', () => {
    const madeUp: PlanView = { id: 'shelf-front', title: 'Shelf from the front', direction: 'front', showReference: false, heightMarks: null };
    const el: HTMLElement = show([madeUp, { ...madeUp, id: 'shelf-front-2', title: 'Again' }], defaultBuild).nativeElement;

    expect([...el.querySelectorAll('figcaption')].map(text)).toEqual(['FIG_01 · Shelf from the front', 'FIG_02 · Again']);
    expect([...el.querySelectorAll('.tag')].map(text)).toEqual(['FIG_01', 'FIG_02']);
  });

  it('ST03_AC3 a new build is drawn in the same frame, with no old label left over', () => {
    const fixture = show(views, defaultBuild);
    const el: HTMLElement = fixture.nativeElement;
    const frame = el.querySelector('app-figure-frame');
    const label = () => [...el.querySelectorAll('svg text')].map((t) => t.textContent);
    expect(label()).toContain('91 1/2"');

    fixture.componentRef.setInput('build', bigBuild);
    fixture.detectChanges();

    expect(el.querySelector('app-figure-frame')).toBe(frame);
    expect(label()).toContain(bigBuild.extent!.widthText);
    expect(label()).not.toContain('91 1/2"');
  });

  it('ST03_AC4 a dimmed design keeps its drawing and dims the frame', () => {
    const fixture = show(views, defaultBuild);
    fixture.componentRef.setInput('dimmed', true);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('figure.dimmed svg')).not.toBeNull();
  });

  it('ST03_Req8 the frame takes any drawing, a number and a caption (the Home page can reuse it)', () => {
    @Component({
      imports: [FigureFrame],
      template: `<app-figure-frame [number]="3" caption="Whatever the home page says"><i class="drawing"></i></app-figure-frame>`,
    })
    class Host {}
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const el: HTMLElement = fixture.nativeElement;

    expect(text(el.querySelector('.tag')!)).toBe('FIG_03');
    expect(text(el.querySelector('figcaption')!)).toBe('FIG_03 · Whatever the home page says');
    expect(el.querySelector('.drawing')).not.toBeNull();
  });
});
