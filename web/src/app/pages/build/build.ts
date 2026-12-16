import { Component, computed, inject, linkedSignal, effect, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, combineLatest, distinctUntilChanged, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import type { ConfigureResponse, PlanDetail } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';
import { CoffeeCard } from '../../about/coffee-card';
import { DraftSection } from '../../drafts/draft-section';
import { DIAGRAM_SAMPLE, type DiagramBoard } from '../../drafts/samples/diagram';
import { FINISH_SAMPLE, STEPS_SAMPLE } from '../../drafts/samples/steps';
import { TOOLS_SAMPLE, type Tool } from '../../drafts/samples/tools';
import { Length } from '../../length/length';
import { PartsViewer } from '../../viewer/parts-viewer';
import { NotFound } from '../not-found/not-found';
import { buildLive, designQuery, glanceCells, kickerText } from '../plan/plan-top';
import { buyRows, cutRows, mailto, progressKey, stepCards, type StepCard } from './build-data';

/** The plan detail, plus the `tools` field EP-Plan-Engine/CR-27 adds before the generated client has it. */
type Detail = PlanDetail & { tools?: Tool[] };

/** What the board draws of a sample board: each piece's place along the 600-wide board (x from 20), cuts between them. */
function drawBoard(b: DiagramBoard) {
  const scale = 600 / b.length;
  let at = 20;
  const pieces = b.pieces.map((p) => {
    const piece = { letter: p.letter, x: at, w: p.length * scale };
    at += piece.w;
    return piece;
  });
  return { ...b, pieces, offX: (at + 620) / 2, cutAt: pieces.map((p) => p.x + p.w).filter((x) => x < 620) };
}

/**
 * The build page every live plan uses (EP-Builds-and-Guide/ST-01): `/:planId/build` makes the plan page's configure call
 * from the same address and draws the overview, "Do you have everything?", tools, cut list and cutting diagram. It names
 * no plan. Sections whose data doesn't exist yet are drafts (SS-D18).
 */
@Component({
  selector: 'app-build',
  imports: [RouterLink, Length, PartsViewer, NotFound, DraftSection, CoffeeCard],
  templateUrl: './build.html',
  styleUrl: './build.css',
})
export class BuildPage {
  private readonly api = inject(PlansApi);
  private readonly plans = inject(PlansService);
  private readonly route = inject(ActivatedRoute);
  private readonly health = inject(HealthService);
  protected readonly viewer = viewChild(PartsViewer);
  protected readonly diagram = DIAGRAM_SAMPLE.map(drawBoard);
  protected readonly toolsSample = TOOLS_SAMPLE;
  protected readonly finishSample = FINISH_SAMPLE;

  /** The environment is known: until then the page behaves as production and shows nothing (SS-D18). */
  private readonly environment = toSignal(this.health.settled, { initialValue: undefined });
  private readonly planId$ = combineLatest([this.route.paramMap, this.route.queryParamMap]).pipe(
    map(([params, query]) => ({ id: params.get('planId')!, query: query.keys.map((k) => `${k}=${query.get(k)}`).join('&') })),
    distinctUntilChanged((a, b) => a.id === b.id && a.query === b.query),
    map(({ id }) => id),
  );
  /** Undefined while loading; 'missing' when the id isn't a live plan; else what loaded (null where a call failed). */
  private readonly loaded = toSignal(
    this.planId$.pipe(
      switchMap((id) =>
        this.plans.plans$.pipe(
          switchMap((list) => (list.some((p) => p.id === id && p.status === 'live') ? this.load(id) : of('missing' as const))),
          startWith(undefined),
        ),
      ),
    ),
  );
  /** What the page shows: nothing yet, the 404, or the build (its answer may be a failed one). */
  protected readonly page = computed(() => {
    const loaded = this.loaded();
    if (!loaded || !this.environment()) return undefined;
    if (loaded === 'missing') return 'missing' as const;
    // Not live yet (ST-01 req 1): a draft page, a 404 in production.
    if (loaded.result?.outcome === 'ok' && !buildLive(loaded.result) && !this.health.showDrafts()) return 'missing' as const;
    return loaded;
  });
  protected readonly detail = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.detail : null;
  });
  /** The engine's answer, an invalid one included; null where the call failed. */
  private readonly answer = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.result : null;
  });
  /** The answer when it can be built from; a failed call or an invalid answer is the "fix" page. */
  protected readonly result = computed(() => {
    const answer = this.answer();
    return answer?.outcome === 'ok' && answer.parts.length > 0 ? answer : null;
  });
  /** The checks of an invalid answer: all the failed page shows. */
  protected readonly failedChecks = computed(() => this.answer()?.checks ?? []);
  private readonly card = toSignal(
    this.planId$.pipe(switchMap((id) => this.plans.plans$.pipe(map((list) => list.find((p) => p.id === id))))),
  );
  protected readonly planId = computed(() => this.card()?.id ?? '');
  protected readonly name = computed(() => this.card()?.name ?? this.detail()?.name ?? '');
  protected readonly kicker = computed(() => kickerText(this.card()));
  protected readonly lead = computed(() => this.card()?.summary ?? '');
  /** The plan page's address for this design: the same query, so "Edit plan" lands on the same size. */
  protected readonly query = computed(() => designQuery(this.answer(), this.detail()));
  /** The plan page's size line. */
  protected readonly stamp = computed(() =>
    (this.result()?.summary ?? [])
      .filter((v) => v.kind === 'single')
      .map((v) => `${v.text} ${v.label}`)
      .join(' · '),
  );
  protected readonly glance = computed(() => glanceCells(this.detail(), this.result(), this.health.showDrafts()));
  protected readonly buy = computed(() => buyRows(this.result()));
  protected readonly cut = computed(() => cutRows(this.result()));
  protected readonly tools = computed(() => (this.detail() as Detail | null)?.tools);
  /** The steps the response captions, in phases; null when it has none, so UAT shows the sample (req 8). */
  protected readonly guide = computed(() => {
    const guide = stepCards(this.result());
    return guide.steps.length ? guide : null;
  });
  protected readonly stepsSample = computed(() => stepCards(this.result(), STEPS_SAMPLE));
  /** The next paid plans that are live, as the plans list sends them (req 4); none draws no card. */
  protected readonly nextBuilds = toSignal(
    this.plans.plans$.pipe(map((list) => list.filter((p) => p.status === 'live' && p.access === 'paid').slice(0, 2))),
    { initialValue: [] },
  );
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
    // The player (ST-04) keeps its own fields in the same object, so only `have` is replaced.
    if (key) writeStored(key, { ...readStored(key), have: [...next] });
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

  private load(id: string) {
    // Req 2: the address's query is the starting values, sent as is, exactly as the plan page does.
    const query = this.route.snapshot.queryParamMap;
    const inputs = Object.fromEntries(query.keys.map((key) => [key, query.get(key)!]));
    return forkJoin({
      detail: this.api.get(id).pipe(catchError(() => of<PlanDetail | null>(null))),
      result: this.api.configure(id, query.keys.length ? { inputs } : {}).pipe(catchError(() => of<ConfigureResponse | null>(null))),
    });
  }
}

interface Stored {
  have: string[];
  [other: string]: unknown;
}

function readStored(key: string | null): Stored {
  try {
    const value = key ? JSON.parse(localStorage.getItem(key) ?? 'null') : null;
    return value && typeof value === 'object' && Array.isArray(value.have) ? value : { ...value, have: [] };
  } catch {
    return { have: [] }; // private browsing or damaged text: start with nothing ticked
  }
}

function writeStored(key: string, value: Stored): void {
  try {
    localStorage.setItem(key, JSON.stringify(value));
  } catch {
    // shortcut: a full or blocked store loses the ticks on reload; the page still works.
  }
}
