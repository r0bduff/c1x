import { AsyncPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { AREAS } from '../../plans/areas';
import { PlanCards } from '../../plans/plan-cards';
import type { PlanSummary } from '../../api/models';

/** EP-Home-and-About/ST-03: every plan as a card, with an area filter. The list comes from the shared service. */
@Component({
  selector: 'app-plans-page',
  imports: [AsyncPipe, PlanCards, RouterLink],
  templateUrl: './plans.html',
  styleUrl: './plans.css',
})
export class PlansPage {
  private readonly plans = inject(PlansService);
  /** Undefined while the list loads; empty when it failed. */
  protected readonly all = toSignal(this.plans.plans$);
  private readonly me = toSignal(inject(PlansApi).me().pipe(catchError(() => of(null))));
  protected readonly area = signal<PlanSummary['area'] | null>(null);

  protected readonly mine = computed(() => {
    const all = this.all();
    const me = this.me();
    if (!all || !me || !(me.plans.length || me.builds.length)) return null;
    const catalog = new Map(all.map((plan) => [plan.id, plan]));

    // Both API lists are already newest first.
    return {
      plans: me.plans.map(({ orderNumber, planId }) => ({
        orderNumber,
        name: catalog.get(planId)?.name ?? planId,
        path: this.plans.pagePath({ id: planId }),
      })),
      builds: me.builds.map(({ buildId, planId, query, progress }) => {
        const inputs = Object.fromEntries(new URLSearchParams(query));
        const size = this.plans.buildWith(planId, inputs).pipe(
          map((answer) => (answer?.summary ?? [])
            .filter((value) => value.kind === 'single')
            .map((value) => `${value.text} ${value.label}`)
            .join(' · ')),
        );
        return {
          buildId,
          name: catalog.get(planId)?.name ?? planId,
          free: catalog.get(planId)?.access === 'free',
          path: [this.plans.pagePath({ id: planId }), 'build'],
          inputs,
          size,
          last: Math.max(1, progress.last),
        };
      }),
    };
  });

  /** One button per area that holds a plan, in the design's order, with its count. */
  protected readonly areas = computed(() =>
    AREAS.map((a) => ({ ...a, count: (this.all() ?? []).filter((p) => p.area === a.id).length })).filter((a) => a.count),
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
  protected readonly count = computed(() => {
    const n = this.all()?.length;
    return n ? `${n} ${n === 1 ? 'plan' : 'plans'}` : '';
  });
}
