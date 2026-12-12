import { Component, DestroyRef, ElementRef, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { catchError, forkJoin, map, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { PlanDrawing } from '../../drawing/plan-drawing';

/**
 * A page that only holds the flat drawing, so browser tests can measure it at phone and desktop width
 * (EP-Drawings/ST-01.AC13). Nothing links here. EP-Drawings/ST-03 puts the drawing on the plan page;
 * this page can go then.
 */
@Component({
  selector: 'app-drawing-test',
  imports: [PlanDrawing],
  template: `
    <main #room>
      @if (build(); as b) {
        @if (width() > 0) {
          <app-plan-drawing [parts]="b.parts" [view]="b.view" [extent]="b.extent" [summary]="b.summary" [checks]="b.checks" [width]="width()" />
        }
      }
    </main>
  `,
  styles: `
    main {
      box-sizing: border-box;
      max-width: 1280px;
      margin: 0 auto;
      padding: var(--space-24) var(--space-16);
    }
    @media (min-width: 900px) {
      main {
        padding-inline: var(--space-40);
      }
    }
  `,
})
export class DrawingTest {
  private readonly api = inject(PlansApi);
  /** Undefined while loading; null if either call fails or the plan declares no view. */
  protected readonly build = toSignal(
    forkJoin([this.api.get('tote-wall'), this.api.configure('tote-wall')]).pipe(
      map(([plan, answer]) => (plan.views[0] ? { view: plan.views[0], parts: answer.parts, extent: answer.extent, summary: answer.summary, checks: answer.checks } : null)),
      catchError(() => of(null)),
    ),
  );
  /** The room the drawing may use: this page's content width, kept up to date as the screen turns or resizes. */
  protected readonly width = signal(0);
  private readonly room = viewChild.required<ElementRef<HTMLElement>>('room');

  constructor() {
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const main = this.room().nativeElement;
      const measure = () => {
        const style = getComputedStyle(main);
        this.width.set(main.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight));
      };
      const watch = new ResizeObserver(measure);
      watch.observe(main);
      measure();
      destroyRef.onDestroy(() => watch.disconnect());
    });
  }
}
