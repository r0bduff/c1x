import { Component, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PlanCard } from '../../plans/plan-card';
import type { PlanDetail } from '../../api/models';
import { PlansService } from '../../core/plans.service';
import { ShareLink } from '../../share/share-link';
import { PdfBox, type PdfOffer } from './pdf-box';

const filled = <T>(list: T[] | null | undefined): T[] | null => (list?.length ? list : null);

/** The most other plans More plans shows. */
const MORE_PLANS = 3;

/**
 * Everything on the plan page below the shopping list (EP-Plan-Page/CR-13): the PDF box, Tools, Ready to build,
 * Finishing, Questions, More plans and Share this build. Tools, Finishing and Questions read the plan detail and
 * draw nothing until it has them. Nothing here names a plan.
 */
@Component({
  selector: 'app-plan-tail',
  imports: [RouterLink, ShareLink, PlanCard, PdfBox],
  templateUrl: './plan-tail.html',
  styleUrl: './plan-tail.css',
})
export class PlanTail {
  private readonly plans = inject(PlansService);

  readonly detail = input<PlanDetail | null>(null);
  readonly planId = input<string | undefined>();
  /** The Build page's address query, and whether its link shows (CR-10's rule, decided by the page). */
  readonly queryParams = input<Record<string, string>>({});
  readonly showBuild = input(false);
  /** The summary line, for the share sentence. */
  readonly summary = input('');
  /** What the PDF box asks for, or null for no box: a paid plan that isn't owned (ST-13 Req 3). */
  readonly pdf = input<PdfOffer | null>(null);

  protected readonly tools = computed(() => filled(this.detail()?.tools));
  protected readonly finishing = computed(() => filled(this.detail()?.finishing));
  protected readonly questions = computed(() => filled(this.detail()?.questions));

  /** Up to three other live plans, in the list's order. */
  private readonly list = toSignal(this.plans.plans$, { initialValue: [] });
  protected readonly others = computed(() =>
    this.list()
      .filter((p) => p.status === 'live' && p.id !== this.planId())
      .slice(0, MORE_PLANS),
  );
  protected path(plan: { id: string }): string {
    return this.plans.pagePath(plan);
  }

  /** Which question is open, by position. */
  protected readonly open = signal<ReadonlySet<number>>(new Set());
  protected toggle(i: number): void {
    this.open.update((set) => {
      const next = new Set(set);
      if (!next.delete(i)) next.add(i);
      return next;
    });
  }
}
