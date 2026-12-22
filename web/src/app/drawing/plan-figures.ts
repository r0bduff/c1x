import { Component, input } from '@angular/core';
import type { ConfigureResponse, PlanView } from '../api/models';
import { FigureFrame } from './figure-frame';
import { PlanDrawing } from './plan-drawing';

/**
 * One figure for each view a plan declares, in its order, drawn from the answer the page already holds
 * (EP-Drawings/ST-03). No views, no figures and no empty box. It names no plan: titles and shapes come from the
 * views and the build.
 */
@Component({
  selector: 'app-plan-figures',
  imports: [FigureFrame, PlanDrawing],
  template: `
    @if (views().length) {
      <section class="figures" aria-label="Drawings">
        @for (view of views(); track view.id; let i = $index) {
          <app-figure-frame #frame [number]="i + 1" [caption]="view.title" [dimmed]="dimmed()">
            @if (frame.width() > 0) {
              <app-plan-drawing
                [parts]="build().parts"
                [view]="view"
                [extent]="build().extent"
                [summary]="overallOnly() ? [] : build().summary"
                [checks]="overallOnly() ? [] : build().checks"
                [width]="frame.width()"
              />
            }
          </app-figure-frame>
        }
      </section>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .figures {
      display: flex;
      flex-direction: column;
      gap: var(--space-24);
    }
  `,
})
export class PlanFigures {
  readonly views = input.required<PlanView[]>();
  readonly build = input.required<ConfigureResponse>();
  readonly dimmed = input(false);
  readonly overallOnly = input(false);
}
