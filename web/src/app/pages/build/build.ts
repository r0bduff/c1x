import { Component, computed, inject, linkedSignal, effect, viewChild } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, distinctUntilChanged, map, of, startWith, switchMap } from 'rxjs';
import { PlansApi } from '../../api/plans-api';
import { RouterLink } from '@angular/router';
import { money } from '../../shopping/shopping-state';
import { CoffeeCard } from '../../about/coffee-card';
import { DraftSection } from '../../drafts/draft-section';
import { FINISH_SAMPLE, STEPS_SAMPLE } from '../../drafts/samples/steps';
import { TOOLS_SAMPLE } from '../../drafts/samples/tools';
import { CutDiagram } from '../../drawing/cut-diagram';
import { Length } from '../../length/length';
import { PartsViewer } from '../../viewer/parts-viewer';
import { NotFound } from '../not-found/not-found';
import { glanceCells, kickerText } from '../plan/plan-top';
import { injectBuildSource } from './build-source';
import { injectGarage, readStored, updateStored } from './progress';
import { buyRows, cutRows, mailto, progressKey, stepCards, type StepCard } from './build-data';

/**
 * The build page every live plan uses (EP-Builds-and-Guide/ST-01): `/:planId/build` makes the plan page's configure call
 * from the same address and draws the overview, "Do you have everything?", tools, cut list and cutting diagram. It names
 * no plan. Sections whose data doesn't exist yet are drafts (SS-D18).
 */
@Component({
  selector: 'app-build',
  imports: [RouterLink, Length, PartsViewer, NotFound, DraftSection, CoffeeCard, CutDiagram],
  templateUrl: './build.html',
  styleUrl: './build.css',
})
export class BuildPage {
  protected readonly money = money;
  private readonly source = injectBuildSource();
  protected readonly health = this.source.health;
  protected readonly viewer = viewChild(PartsViewer);
  protected readonly toolsSample = TOOLS_SAMPLE;
  protected readonly finishSample = FINISH_SAMPLE;

  /** What the page shows: nothing yet, the 404, or the build (its answer may be a failed one). */
  protected readonly page = this.source.page;
  protected readonly detail = this.source.detail;
  private readonly api = inject(PlansApi);
  private readonly boughtPlan = computed(() => this.detail()?.owned ? this.detail()?.id : undefined);
  protected readonly orderNumber = toSignal(toObservable(this.boughtPlan).pipe(
    distinctUntilChanged(),
    switchMap((id) => id ? this.api.me().pipe(
      map((me) => me.plans.find((plan) => plan.planId === id)?.orderNumber),
      catchError(() => of(undefined)),
      startWith(undefined),
    ) : of(undefined)),
  ));
  private readonly answer = this.source.answer;
  protected readonly result = this.source.result;
  /** The checks of an invalid answer: all the failed page shows. */
  protected readonly failedChecks = computed(() => this.answer()?.checks ?? []);
  private readonly card = this.source.card;
  protected readonly planId = this.source.planId;
  protected readonly name = this.source.name;
  protected readonly kicker = computed(() => kickerText(this.card()));
  protected readonly lead = computed(() => this.card()?.summary ?? '');
  protected readonly query = this.source.query;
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
  /** The cutting diagram draws when the response sends a layout (ST-11 req 6). */
  protected readonly hasLayout = computed(() => !!(this.result()?.boardLayout?.length || this.result()?.sheetLayout?.length));
  protected readonly hasHardware = computed(() => (this.result()?.hardware.length ?? 0) > 0);

  // "Do you have everything?": ticks are kept on this device under the build's progress key (ST-04 req 1).
  private readonly key = computed(() => {
    const result = this.result();
    return result ? progressKey(result, this.query()) : null;
  });
  protected readonly have = linkedSignal<string | null, Set<string>>({
    source: this.key,
    computation: (key) => new Set(readStored(key).have),
  });
  /** Step numbers finished, from a tick here or Next in the player (req 2). */
  protected readonly done = linkedSignal<string | null, Set<number>>({
    source: this.key,
    computation: (key) => new Set(readStored(key).done ?? []),
  });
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
    this.have.set(next);
    const key = this.key();
    if (key) updateStored(key, { have: [...next] });
  }

  protected tick(n: number): void {
    const next = new Set(this.done());
    if (!next.delete(n)) next.add(n);
    this.done.set(next);
    const key = this.key();
    if (key) updateStored(key, { done: [...next] });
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
