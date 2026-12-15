import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map, of, switchMap } from 'rxjs';
import type { Extent, Part, PlanSummary } from '../api/models';
import { PlansService } from '../core/plans.service';
import { PartsViewer } from '../viewer/parts-viewer';
import { ShopDrawing } from './shop-drawing';

/**
 * One plan's card (EP-Home-and-About/ST-01), driven by the plan's status. A live plan shows a still 3D picture of
 * its default build, a "Ready to plan" tag and a button to its page; a plan in the shop shows a drawing, an "In the
 * shop" tag and no button or link. Everything on it comes from the plan list entry, except the picture, which comes
 * from the shared plans service. `number` is the plan's place in the list, shown as PLAN_01, PLAN_02, …
 */
@Component({
  selector: 'app-plan-card',
  imports: [RouterLink, PartsViewer, ShopDrawing],
  templateUrl: './plan-card.html',
  styleUrl: './plan-card.css',
})
export class PlanCard {
  private readonly plans = inject(PlansService);

  readonly plan = input.required<PlanSummary>();
  readonly number = input.required<number>();

  protected readonly label = computed(() => `PLAN_${String(this.number()).padStart(2, '0')}`);
  protected readonly path = computed(() => this.plans.pagePath(this.plan()));

  /** The default build to draw: undefined while it loads, null when it failed, came back invalid or has nothing to draw. */
  protected readonly build = toSignal(
    toObservable(this.plan).pipe(
      switchMap((plan) => (plan.status === 'live' ? this.plans.defaultBuild(plan.id) : of(undefined))),
      map((answer): { parts: Part[]; extent: Extent } | null | undefined => {
        if (answer === undefined) return undefined;
        return answer?.outcome === 'ok' && answer.parts.length && answer.extent
          ? { parts: answer.parts, extent: answer.extent }
          : null;
      }),
    ),
  );
}
