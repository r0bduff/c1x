import { Component, computed, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map, of, switchMap } from 'rxjs';
import type { Extent, Part, PlanSummary, Vec3 } from '../api/models';
import { PlansService } from '../core/plans.service';
import { formatMoney } from '../core/format-money';
import { PartsViewer } from '../viewer/parts-viewer';
import { areaName } from './areas';

/**
 * One plan's card (EP-Home-and-About/CR-07): the whole card is one link to the plan's page. It shows a still 3D
 * picture of the default build (from the shared plans service), a price pill, the name as a heading, the blurb and
 * a button look. The `plans` form adds the area and the skill and time; the `home` form leaves them out. The page
 * sets the heading `level` and whether the card is `featured` (a bigger name; the page widens its grid cell).
 */
@Component({
  selector: 'app-plan-card',
  imports: [RouterLink, PartsViewer],
  templateUrl: './plan-card.html',
  styleUrl: './plan-card.css',
})
export class PlanCard {
  private readonly plans = inject(PlansService);

  readonly plan = input.required<PlanSummary>();
  readonly form = input<'plans' | 'home'>('plans');
  readonly level = input<2 | 3 | 4>(2);
  readonly featured = input(false);

  protected readonly path = computed(() => this.plans.pagePath(this.plan()));
  protected readonly free = computed(() => this.plan().access === 'free');
  protected readonly price = computed(() => {
    const cents = this.plan().priceNowCents;
    return cents == null ? '' : formatMoney(cents);
  });
  protected readonly fullPrice = computed(() => {
    const { priceCents, priceNowCents } = this.plan();
    return priceCents != null && priceNowCents != null && priceCents > priceNowCents ? formatMoney(priceCents) : '';
  });
  private readonly ownedPlanIds = toSignal(
    toObservable(this.free).pipe(switchMap((free) => free ? of<string[]>([]) : this.plans.ownedPlanIds$)),
    { initialValue: [] },
  );
  protected readonly action = computed(() => {
    if (this.free()) return 'Plan your build';
    if (this.ownedPlanIds().includes(this.plan().id)) return 'Unlocked';
    return this.price() ? 'Unlock · ' + this.price() : 'Unlock';
  });
  protected readonly area = computed(() => areaName(this.plan().area));
  protected readonly nameId = computed(() => `plan-card-${this.plan().id}`);

  /** The default build to draw: undefined while it loads, null when it failed, came back invalid or has nothing to draw. */
  protected readonly build = toSignal(
    toObservable(this.plan).pipe(
      switchMap((plan) => this.plans.defaultBuild(plan.id)),
      map((answer): { parts: Part[]; extent: Extent; defaultView: Vec3 } | null =>
        answer?.outcome === 'ok' && answer.parts.length && answer.extent
          ? { parts: answer.parts, extent: answer.extent, defaultView: answer.defaultView }
          : null,
      ),
    ),
  );
}
