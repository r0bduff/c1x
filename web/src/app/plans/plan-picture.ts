import { Component, computed, inject, input, linkedSignal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { map, of, switchMap } from 'rxjs';
import type { ConfigureResponse, PlanSummary } from '../api/models';
import { PlansService } from '../core/plans.service';
import { PartsViewer } from '../viewer/parts-viewer';

type Drawable = ConfigureResponse & { extent: NonNullable<ConfigureResponse['extent']> };

/**
 * A plan's ink drawing (EP-Site-Shell SS-D27): the file `public/drawings/<plan id>.webp`, or its `-small` one, which is
 * drawn for small sizes. A plan with no file yet shows a still of its default build instead, so a new plan needs no change here.
 */
@Component({
  selector: 'app-plan-picture',
  imports: [PartsViewer],
  template: `
    @if (!noFile()) {
      <img [src]="'/drawings/' + plan().id + (small() ? '-small' : '') + '.webp'" [alt]="alt()" [attr.loading]="lazy() ? 'lazy' : null" (error)="noFile.set(true)" />
    } @else if (build(); as shown) {
      <app-parts-viewer mode="still" [parts]="shown.parts" [extent]="shown.extent" [direction]="shown.defaultView" [label]="alt()" />
    } @else if (build() === null) {
      <app-parts-viewer mode="still" [parts]="[]" [extent]="null" [failed]="true" />
    }
  `,
  styles: `
    :host { display: block; position: relative; overflow: hidden; aspect-ratio: 1200 / 760; background: var(--surface-raised); }
    img, app-parts-viewer { display: block; width: 100%; height: 100%; }
    img { object-fit: cover; }
  `,
})
export class PlanPicture {
  private readonly plans = inject(PlansService);
  readonly plan = input.required<Pick<PlanSummary, 'id' | 'name'>>();
  readonly small = input(false);
  readonly lazy = input(true);
  /** False where the name is right beside it. */
  readonly named = input(true);
  protected readonly alt = computed(() => (this.named() ? `Drawing of the ${this.plan().name.toLowerCase()}` : ''));
  protected readonly noFile = linkedSignal({ source: () => this.plan().id, computation: () => false });

  /** Undefined while it loads or isn't needed, null when there is nothing to draw. */
  protected readonly build = toSignal(
    toObservable(computed(() => (this.noFile() ? this.plan().id : ''))).pipe(
      switchMap((id) => (id ? this.plans.defaultBuild(id) : of(undefined))),
      map((answer) => answer && (answer.outcome === 'ok' && answer.parts.length && answer.extent ? (answer as Drawable) : null)),
    ),
  );
}
