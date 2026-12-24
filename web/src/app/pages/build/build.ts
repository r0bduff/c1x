import { Component, computed, inject, effect, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { PlanCard } from '../../plans/plan-card';
import { ShareOffer } from '../../share-offer/share-offer';
import { DraftSection } from '../../drafts/draft-section';
import { FINISH_SAMPLE, STEPS_SAMPLE } from '../../drafts/samples/steps';
import { TOOLS_SAMPLE } from '../../drafts/samples/tools';
import { CutDiagram } from '../../drawing/cut-diagram';
import { Length } from '../../length/length';
import { PartsViewer } from '../../viewer/parts-viewer';
import { NotFound } from '../not-found/not-found';
import { glanceCells, kickerText } from '../plan/plan-top';
import { injectBuildSource } from './build-source';
import { injectGarage } from './progress';
import { injectSavedProgress } from './saved-progress';
import { buyRows, cutRows, mailto, stepCards, type StepCard } from './build-data';

/**
 * The build page every live plan uses (EP-Builds-and-Guide/ST-01): `/:planId/build` makes the plan page's configure call
 * from the same address and draws the overview, "Do you have everything?", tools, cut list and cutting diagram. It names
 * no plan. Sections whose data doesn't exist yet are drafts (SS-D18).
 */
@Component({
  selector: 'app-build',
  imports: [RouterLink, Length, PartsViewer, NotFound, DraftSection, CutDiagram, PlanCard, ShareOffer],
  templateUrl: './build.html',
  styleUrl: './build.css',
})
export class BuildPage {
  private readonly source = injectBuildSource();
  private readonly progress = injectSavedProgress(this.source);
  protected readonly health = this.source.health;
  protected readonly viewer = viewChild(PartsViewer);
  protected readonly toolsSample = TOOLS_SAMPLE;
  protected readonly finishSample = FINISH_SAMPLE;

  /** What the page shows: nothing yet, the 404, or the build (its answer may be a failed one). */
  protected readonly page = this.progress.page;
  protected readonly detail = this.source.detail;
  protected readonly orderNumber = computed(() =>
    this.progress.me()?.plans.find((plan) => plan.planId === this.detail()?.id)?.orderNumber,
  );
  private readonly answer = this.source.answer;
  protected readonly result = this.progress.result;
  /** The checks of an invalid answer: all the failed page shows. */
  protected readonly failedChecks = computed(() => (this.source.result() ? [] : (this.answer()?.checks ?? [])));
  private readonly card = this.source.card;
  protected readonly planId = this.source.planId;
  protected readonly name = this.source.name;
  protected readonly kicker = computed(() => kickerText(this.card()));
  protected readonly lead = computed(() => this.card()?.summary ?? '');
  protected readonly query = this.source.planQuery;
  protected readonly stayQuery = this.source.stayQuery;
  protected readonly stamp = this.source.stamp;
  protected readonly glance = computed(() => glanceCells(this.detail(), this.result(), this.health.showDrafts()));
  protected readonly buy = computed(() => buyRows(this.result()));
  protected readonly cut = computed(() => cutRows(this.result()));
  protected readonly tools = computed(() => this.detail()?.tools);
  /** The steps the response captions, in phases; null when it has none, so UAT shows the sample (req 8). */
  protected readonly guide = computed(() => {
    const guide = stepCards(this.result());
    return guide.steps.length ? guide : null;
  });
  protected readonly stepsSample = computed(() => stepCards(this.result(), STEPS_SAMPLE));
  /** The next paid plans that are live, as the plans list sends them (req 4); none draws no card. */
  protected readonly nextBuilds = this.source.nextBuilds;
  protected readonly offer = toSignal(this.source.plans.offer$, { initialValue: false });
  /** The cutting diagram draws when the response sends a layout (ST-11 req 6). */
  protected readonly hasLayout = computed(() => !!(this.result()?.boardLayout?.length || this.result()?.sheetLayout?.length));
  protected readonly hasHardware = computed(() => (this.result()?.hardware.length ?? 0) > 0);

  protected readonly elsewhere = computed(() => this.progress.build()?.elsewhere());
  protected readonly have = computed(() => new Set(this.progress.build()?.local().have));
  protected readonly done = computed(() => new Set(this.progress.build()?.local().done));
  protected readonly garage = injectGarage();
  protected readonly haveCount = computed(() => {
    const got = this.buy().filter((b) => this.have().has(b.id)).length;
    const all = this.buy().length;
    return got >= all ? `All ${all} ready` : `${got} of ${all} ready`;
  });

  constructor() {
    this.health.load();
    const title = inject(Title);
    effect(() => {
      const page = this.page();
      title.setTitle(page === 'missing' ? 'Page not found · C1X' : this.name() ? `Build guide: ${this.name()} · C1X` : 'C1X');
    });
  }

  protected toggle(id: string): void {
    const next = new Set(this.have());
    if (!next.delete(id)) next.add(id);
    this.progress.build()?.change({ have: [...next] });
  }

  protected tick(n: number): void {
    const next = new Set(this.done());
    if (!next.delete(n)) next.add(n);
    this.progress.build()?.change({ done: [...next] });
  }

  /** How many of a phase's steps are finished, for its chip (req 4). */
  protected phaseDone(phaseId: string): number {
    return (this.guide()?.steps ?? []).filter((s) => s.phaseId === phaseId && this.done().has(s.number)).length;
  }

  /** Where this page is, for the emails and the printed first page. */
  protected readonly address = () => window.location.href;

  protected report(step: StepCard): string {
    return mailto(`${this.name()}, step ${step.number}`, `${this.address()}

Step ${step.number}: ${step.title}

What went wrong:
`);
  }

  protected photo(): string {
    return mailto(`${this.name()}, my build`, `${this.address()}

`);
  }

  protected print(): void {
    window.print();
  }
}
