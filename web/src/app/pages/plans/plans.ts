import { AsyncPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { olderVersion } from '../build/saved-progress';
import { AREAS } from '../../plans/areas';
import { PlanPicture } from '../../plans/plan-picture';
import { formatMoney } from '../../core/format-money';
import { CodeTicket } from '../share-build/ticket';
import type { PlanSummary } from '../../api/models';

/** EP-Home-and-About/ST-03, in the ink look (HA-D19): the plans on this device, then every plan as a card with an area filter. */
@Component({
  selector: 'app-plans-page',
  imports: [AsyncPipe, CodeTicket, PlanPicture, RouterLink],
  templateUrl: './plans.html',
  styleUrl: './plans.css',
})
export class PlansPage {
  private readonly plans = inject(PlansService);
  /** Undefined while the list loads; empty when it failed. */
  protected readonly all = toSignal(this.plans.plans$);
  protected readonly offer = toSignal(this.plans.offer$, { initialValue: false });
  protected readonly money = formatMoney;
  /** Undefined while it loads; null when it failed, and then the page says nothing about this device's plans. */
  protected readonly me = toSignal(inject(PlansApi).me().pipe(catchError(() => of(null))));
  protected readonly area = signal<PlanSummary['area'] | null>(null);

  /** The plans this device has: empty when it has none, null while that isn't known. */
  protected readonly mine = computed(() => {
    const all = this.all();
    const me = this.me();
    if (!all || !me) return null;
    const catalog = new Map(all.map((plan) => [plan.id, plan]));

    // One row per plan (DF-010 Req 8): the owned ones, then the rest being built. Both API lists are already newest first.
    const owned = me.plans.map((plan) => plan.planId);
    return [...new Set([...owned, ...me.builds.map((build) => build.planId)])].map((id) => {
      const listed = catalog.get(id);
      const plan = { id, name: listed?.name ?? id };
      const page = this.plans.pagePath({ id });
      const build = me.builds.find((b) => b.planId === id);
      if (!build) return { ...plan, path: [page], inputs: {}, note: of(listed?.access === 'free' ? 'Free plan' : 'Purchased'), action: 'Open plan', building: false };
      const inputs = Object.fromEntries(new URLSearchParams(build.query));
      const version = olderVersion(build, listed?.version);
      const step = Math.max(1, build.progress.last);
      return {
        ...plan,
        path: [page, 'build'],
        inputs: { ...inputs, ...(version ? { version } : {}) },
        note: this.plans.buildWith(id, inputs, version).pipe(
          map((answer) => `You're on step ${step}${answer?.steps.length ? ` of ${answer.steps.length}` : ''}`),
        ),
        action: 'Keep building',
        building: true,
      };
    });
  });

  protected path(plan: PlanSummary): string {
    return this.plans.pagePath(plan);
  }

  protected owned(plan: PlanSummary): boolean {
    return !!this.me()?.plans.some((mine) => mine.planId === plan.id);
  }

  protected onSale(plan: PlanSummary): boolean {
    return plan.priceCents != null && plan.priceNowCents != null && plan.priceCents > plan.priceNowCents;
  }

  /** One button per area that holds a plan, in the design's order. */
  protected readonly areas = computed(() =>
    AREAS.filter((a) => this.all()?.some((p) => p.area === a.id)),
  );
  protected readonly shown = computed(() => {
    const area = this.area();
    return area ? this.all()?.filter((p) => p.area === area) : this.all();
  });
  /** Nothing to filter when every plan is in one area (HA-D16). */
  protected readonly filterable = computed(() => this.areas().length > 1);
  protected readonly showing = computed(() => {
    const n = this.shown()?.length ?? 0;
    const chosen = this.areas().find((a) => a.id === this.area());
    const what = chosen ? `${chosen.name.toLowerCase()} ` : '';
    return `Showing ${chosen ? n : `all ${n}`} ${what}${n === 1 ? 'plan' : 'plans'}`;
  });
}
