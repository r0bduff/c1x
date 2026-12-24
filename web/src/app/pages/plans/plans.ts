import { AsyncPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { olderVersion } from '../build/saved-progress';
import { AREAS } from '../../plans/areas';
import { PlanCards } from '../../plans/plan-cards';
import { OFFER_WORDS } from '../../share-offer/share-offer';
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
  protected readonly offer = toSignal(this.plans.offer$, { initialValue: false });
  protected readonly offerWords = OFFER_WORDS;
  private readonly me = toSignal(inject(PlansApi).me().pipe(catchError(() => of(null))));
  protected readonly area = signal<PlanSummary['area'] | null>(null);

  protected readonly mine = computed(() => {
    const all = this.all();
    const me = this.me();
    if (!all || !me || !(me.plans.length || me.builds.length)) return null;
    const catalog = new Map(all.map((plan) => [plan.id, plan]));

    // One card per plan (DF-010 Req 8): the bought ones, then the rest being built. Both API lists are already newest first.
    const owned = new Set(me.plans.map((plan) => plan.planId));
    return [...new Set([...owned, ...me.builds.map((build) => build.planId)])].map((planId) => {
      const plan = { planId, name: catalog.get(planId)?.name ?? planId };
      const page = this.plans.pagePath({ id: planId });
      const build = me.builds.find((b) => b.planId === planId);
      if (!build) return { ...plan, state: 'Owned', path: [page], inputs: {}, size: of(''), action: 'Open the plan →' };
      const inputs = Object.fromEntries(new URLSearchParams(build.query));
      const free = catalog.get(planId)?.access === 'free';
      const version = olderVersion(build, catalog.get(planId)?.version);
      return {
        ...plan,
        state: owned.has(planId) ? 'Owned · building' : free ? 'Building · free' : 'Building',
        path: [page, 'build'],
        inputs: { ...inputs, ...(version ? { version } : {}) },
        size: this.plans.sizeLine(planId, inputs, version),
        action: `Pick up at step ${Math.max(1, build.progress.last)} →`,
      };
    });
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
