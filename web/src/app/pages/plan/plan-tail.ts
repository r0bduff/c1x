import { Component, computed, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import type { PlanDetail } from '../../api/models';
import { PlansService } from '../../core/plans.service';
import { DraftSection } from '../../drafts/draft-section';
import { FINISHING_SAMPLE, type FinishingNote } from '../../drafts/samples/finishing';
import { QUESTIONS_SAMPLE, type Question } from '../../drafts/samples/questions';
import { TOOLS_SAMPLE, type Tool } from '../../drafts/samples/tools';
import { ShareLink } from '../../share/share-link';

/** The plan detail, plus the fields EP-Plan-Engine/CR-27 adds before the generated client has them. */
type Detail = PlanDetail & { tools?: Tool[]; finishing?: FinishingNote[]; questions?: Question[] };

const filled = <T>(list: T[] | undefined): T[] | null => (list?.length ? list : null);

/** The most other plans More plans shows. */
const MORE_PLANS = 3;

/**
 * Everything on the plan page below the shopping list (EP-Plan-Page/CR-13): the PDF box, Tools, Ready to build,
 * Finishing, Questions, More plans and Share this build. Tools, Finishing and Questions read the plan detail and, until
 * it has them, are UAT-only samples (SS-D18); the PDF box is an action draft; the rest are live. Nothing here names a plan.
 */
@Component({
  selector: 'app-plan-tail',
  imports: [RouterLink, DraftSection, ShareLink],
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

  protected readonly toolsSample = TOOLS_SAMPLE;
  protected readonly finishingSample = FINISHING_SAMPLE;
  protected readonly questionsSample = QUESTIONS_SAMPLE;
  // An empty list is not "has it": the sample or nothing shows until the plan sends something.
  private readonly content = computed(() => this.detail() as Detail | null);
  protected readonly tools = computed(() => filled(this.content()?.tools));
  protected readonly finishing = computed(() => filled(this.content()?.finishing));
  protected readonly questions = computed(() => filled(this.content()?.questions));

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

  /** Which PDF-box button was pressed: it then reads "Coming in a later release" and nothing is sent (CR-13 AC3). */
  protected readonly pressed = signal<'pdf' | 'email' | null>(null);
}
