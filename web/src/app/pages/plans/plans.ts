import { AsyncPipe, Location } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, filter, map, of, repeat, startWith, switchMap, take, timeout } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { Cart } from '../../core/cart';
import { PlansService } from '../../core/plans.service';
import { olderVersion, progressOf } from '../build/saved-progress';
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
  private readonly api = inject(PlansApi);
  protected readonly cart = inject(Cart);
  private readonly paid = new Subject<void>();
  /** How a payment that came back from Stripe is doing (PA-D34). */
  protected readonly payment = signal('');
  /** Undefined while the list loads; empty when it failed. */
  protected readonly all = toSignal(this.plans.plans$);
  protected readonly offer = toSignal(this.plans.offer$, { initialValue: false });
  protected readonly money = formatMoney;
  /** Undefined while it loads; null when it failed, and then the page says nothing about this device's plans. */
  protected readonly me = toSignal(
    this.paid.pipe(startWith(undefined), switchMap(() => this.api.me().pipe(catchError(() => of(null))))),
  );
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
      const kind = listed?.access === 'free' ? 'Free plan' : 'Purchased';
      if (!build) {
        const size = this.cart.size(id); // bought from this browser's cart, so its size is known
        const note = of(kind === 'Purchased' ? 'Purchased, not started yet' : kind);
        return size
          ? { ...plan, path: [page, 'build'], inputs: size, note, action: 'Start building', building: false }
          : { ...plan, path: [page], inputs: {}, note, action: 'Open plan', building: false };
      }
      const inputs = Object.fromEntries(new URLSearchParams(build.query));
      const version = olderVersion(build, listed?.version);
      const done = progressOf(build).done?.length ?? 0;
      return {
        ...plan,
        path: [page, 'build'],
        inputs: { ...inputs, ...(version ? { version } : {}) },
        note: this.plans.buildWith(id, inputs, version).pipe(
          map((answer) => `${kind}, ${done ? `${done}${answer?.steps.length ? ` of ${answer.steps.length}` : ''} steps done` : 'not started yet'}`),
        ),
        action: done ? 'Keep building' : 'Start building',
        building: done > 0,
      };
    });
  });

  constructor() {
    const sessionId = inject(ActivatedRoute).snapshot.queryParamMap.get('session_id');
    if (sessionId) this.claim(sessionId, inject(Location));
  }

  /** Back from Stripe: asks until the payment is recorded, then the plans are this device's and leave the cart. */
  private claim(sessionId: string, location: Location): void {
    this.payment.set('Confirming your payment…');
    this.api.claim(sessionId).pipe(
      repeat({ delay: 2_000 }), // 202 while Stripe's word is on its way
      filter((response) => response.status !== 202),
      take(1),
      timeout({ first: 30_000 }),
      takeUntilDestroyed(),
    ).subscribe({
      next: ({ body }) => {
        location.replaceState('/plans');
        this.cart.remove(body!.planIds);
        this.payment.set(body!.planIds.length === 1
          ? `It's yours. We've emailed your link too. Order ${body!.orderNumber}`
          : `They're yours. We've emailed your links too. Order ${body!.orderNumber}`);
        this.paid.next();
      },
      error: (error: unknown) => {
        location.replaceState('/plans');
        this.payment.set(error instanceof HttpErrorResponse && error.status === 404
          ? '' : 'Your payment is still confirming. Your link is on its way by email.');
      },
    });
  }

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
