import { Component, DestroyRef, ElementRef, computed, effect, inject, linkedSignal, signal, untracked, viewChild } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { Location } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, combineLatest, debounceTime, distinctUntilChanged, filter, forkJoin, map, of, startWith, switchMap, takeUntil, tap } from 'rxjs';
import type { ConfigureResponse, PlanDetail } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';
import { DraftSection } from '../../drafts/draft-section';
import { CAUTION_SAMPLE, INCLUDES_SAMPLE, PAID_SAMPLE_PRICE, PRICE_NOTES_SAMPLE, type PaidPlanExtras } from '../../drafts/samples/paid-plan';
import { areaName } from '../../plans/areas';
import { PlanFigures } from '../../drawing/plan-figures';
import { Length } from '../../length/length';
import { ShareLink } from '../../share/share-link';
import { PlanSettings, SETTINGS_HEADING, defaultText } from '../../settings/plan-settings';
import { ShoppingList } from '../../shopping/shopping-list';
import { ShoppingState } from '../../shopping/shopping-state';
import { PartsViewer } from '../../viewer/parts-viewer';
import { WatchBuild } from '../../viewer/watch-build';
import { NotFound } from '../not-found/not-found';
import { PlanTail } from './plan-tail';
import { assembly, buildLive, glanceCells } from './plan-top';

type Values = Record<string, string>;
/** What the latest change is doing: waiting for the engine, answered, or the call failed. */
type Update = { state: 'updating' } | { state: 'answered'; answer: ConfigureResponse } | { state: 'failed' };

/** How long the page waits after a change for the next one before asking the engine (ST-03 req 1). */
export const SETTLE_MS = 300;

/**
 * The page every live plan uses (EP-Plan-Page/ST-01, PP-D2): the address's one word is the plan's id, and
 * everything on the page comes from the plan's own description and the engine's answers. It names no plan, so a
 * new plan gets a working page without a front-end change. An id that isn't a live plan shows the site's 404.
 * Its drawings come from the plan's declared views (EP-Drawings/ST-03) and its settings from its inputs (ST-02).
 * Each change to a setting asks the engine again and the model, sizes and summary follow its answer (ST-03).
 * Checks and the shopping list arrive in later stories, each in its place in the layout (plan.css).
 */
@Component({
  selector: 'app-plan',
  imports: [RouterLink, Length, ShareLink, PartsViewer, WatchBuild, PlanFigures, PlanSettings, ShoppingList, NotFound, DraftSection, PlanTail],
  templateUrl: './plan.html',
  styleUrl: './plan.css',
})
export class PlanPage {
  private readonly api = inject(PlansApi);
  private readonly plans = inject(PlansService);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);
  protected readonly health = inject(HealthService);
  private readonly sample = !!this.route.snapshot.data['paidSample'];
  // A new query (a link to the same plan, DF-005) starts the page afresh too; its own address updates skip the router.
  private readonly planId$ = this.sample
    ? // The draft page /drafts/paid-plan (CR-14): no paid plan is served yet, so it draws the first live plan as if it cost a sample price.
      this.plans.plans$.pipe(
        map((list) => list.find((p) => p.status === 'live')?.id),
        filter((id): id is string => !!id),
        distinctUntilChanged(),
      )
    : combineLatest([this.route.paramMap, this.route.queryParamMap]).pipe(
        map(([params, query]) => ({ id: params.get('planId')!, query: query.keys.map((k) => `${k}=${query.get(k)}`).join('&') })),
        distinctUntilChanged((a, b) => a.id === b.id && a.query === b.query),
        map(({ id }) => id),
      );
  /** The model, for the Watch it build button under it (CR-16). */
  protected readonly viewer = viewChild(PartsViewer);
  /** Each change the person makes (and each "Try again"), with the values to send. */
  private readonly changes = new Subject<Values>();

  /** Undefined while loading; 'missing' when the id isn't a live plan; else what loaded (null where a call failed). */
  protected readonly page = toSignal(
    this.planId$.pipe(
      switchMap((id) =>
        this.plans.plans$.pipe(
          switchMap((list) => (list.some((p) => p.id === id && p.status === 'live') ? this.load(id) : of('missing' as const))),
          startWith(undefined), // a new id never shows the last plan while it loads
        ),
      ),
    ),
  );
  /** The engine's latest answer, an invalid one included: the controls, notices and errors follow it. */
  protected readonly answer = linkedSignal<ConfigureResponse | null>(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.result : null;
  });
  /**
   * The last answer with a model (MV-D5: an invalid or empty answer is no model). The model, figures and summary show
   * it; while the latest answer is invalid they keep it, dimmed (PP-D9). A new plan starts again from its first answer.
   */
  protected readonly result = linkedSignal<ConfigureResponse | null, ConfigureResponse | null>({
    source: this.answer,
    computation: (answer, previous) => (answer && buildable(answer) ? answer : answer ? (previous?.value ?? null) : null),
  });
  /** The latest answer has no model (invalid, or no parts), so the model on screen is an older one (ST-03 req 5). */
  protected readonly stale = computed(() => {
    const answer = this.answer();
    return !!this.result() && !!answer && !buildable(answer);
  });
  /** A call is out (the "Updating" cue), or the last one failed (the "Try again" message). */
  protected readonly updating = signal(false);
  protected readonly failed = signal(false);
  protected readonly name = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.detail?.name : undefined;
  });
  /** The plan's description, once it loaded. */
  protected readonly detail = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.detail : null;
  });
  /**
   * The page's one set of current settings (ST-02 req 6): input key → text. The settings write it, each change is sent
   * to the engine, and each answer puts back the values the engine used (ST-03 req 3); ST-04 keeps it in the address.
   */
  protected readonly values = linkedSignal<Values>(() => this.answer()?.inputs ?? {});
  /** The engine's tape-measure text (`1 1/2`) for each inch value it used, while the box still holds that value (AC3). */
  protected readonly inputText = computed(() => {
    const answer = this.answer();
    const values = this.values();
    return Object.fromEntries(
      Object.entries(answer?.inputText ?? {}).filter(([key]) => values[key] === answer!.inputs[key]),
    ) as Values;
  });
  /**
   * The latest answer's notices and the errors that name an input, each shown under its input until the person
   * changes that input (ST-03 req 4).
   */
  protected readonly notices = linkedSignal(() => this.answer()?.notices ?? []);
  protected readonly errors = linkedSignal(() =>
    (this.answer()?.validation ?? []).filter((v) => v.severity === 'error' && v.inputKey),
  );
  /** An invalid answer's errors that name no input, so have no box to sit under: shown with the dimmed model. */
  protected readonly planErrors = computed(() =>
    this.stale() ? (this.answer()?.validation ?? []).filter((v) => v.severity === 'error' && !v.inputKey) : [],
  );
  /** The views the plan declares, in its order; none when its description didn't load. */
  protected readonly views = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? (page.detail?.views ?? []) : [];
  });
  /**
   * Each size limit the engine's checks carry, for the model to draw as a box (ST-08). It is red when that check failed:
   * the page compares nothing itself (PP-D13). A check with no limit adds none.
   */
  protected readonly limits = computed(() =>
    (this.result()?.checks ?? []).flatMap((c) => (c.limit ? [{ ...c.limit, failed: c.status === 'fail' }] : [])),
  );
  /** This plan's row in the shared plans list: the kicker and lead line read it (CR-10 req 2). */
  private readonly card = toSignal(
    this.planId$.pipe(switchMap((id) => this.plans.plans$.pipe(map((list) => list.find((p) => p.id === id))))),
  );
  protected readonly kicker = computed(() => {
    const c = this.card();
    return c ? `${this.paid() ? `$${c.price ?? this.price()}` : 'Free plan'} · ${areaName(c.area)}` : '';
  });
  /** The price from the plan's description (whole dollars today; the sample page gives its own); a plan with none is free (CR-14 req 1). */
  protected readonly price = computed(() => (this.sample ? PAID_SAMPLE_PRICE : (this.detail()?.price ?? 0)));
  protected readonly paid = computed(() => this.price() > 0);
  /** UAT's "Sample owned" switch: the only way to see the after-buying page until 0.7.0 knows who owns what (req 9). */
  protected readonly owned = signal(false);
  /** A paid plan the visitor hasn't bought: common sizes only, two steps of Watch it build, no Build link (req 3, 4). */
  protected readonly preview = computed(() => this.paid() && !this.owned());
  protected readonly priceText = computed(() => `$${this.price().toFixed(2)}`);
  /** The fields the money epic adds to the plan's description (CR-14 reqs 5-7), until the generated client has them. */
  protected readonly extras = computed(() => this.detail() as (PlanDetail & PaidPlanExtras) | null);
  protected readonly priceNotesSample = PRICE_NOTES_SAMPLE;
  protected readonly cautionSample = CAUTION_SAMPLE;
  protected readonly includesSample = INCLUDES_SAMPLE;
  /** The buy button is an action draft until 0.7.0: it sends nothing and says so. */
  protected readonly buyMessage = signal('');
  protected readonly lead = computed(() => this.card()?.summary ?? '');
  /** The address's query for the design on screen: defaults left out, unknown keys dropped (ST-04). The build link carries it. */
  protected readonly queryParams = computed(() => {
    const answer = this.answer();
    const detail = this.detail();
    if (!answer || !detail) return {};
    return Object.fromEntries(
      Object.entries(answer.inputs).filter(([key, value]) => {
        const input = detail.inputs.find((i) => i.key === key);
        return input && value !== defaultText(input);
      }),
    );
  });
  /** The Build step and "Start building" show in UAT always, and in production once the build page can draw this plan (CR-10 req 1). */
  protected readonly showBuild = computed(
    () => !!this.answer() && !this.preview() && (this.health.showDrafts() || buildLive(this.result())),
  );
  protected readonly planId = computed(() => this.answer()?.plan.id);
  protected readonly glance = computed(() => glanceCells(this.detail(), this.result(), this.health.showDrafts()));
  protected readonly assembly = computed(() => assembly(this.result(), this.health.showDrafts()));
  /** The API's single summary values, shown as one line. */
  protected readonly summary = computed(() => (this.result()?.summary ?? []).filter((v) => v.kind === 'single'));
  /** The summary line as plain text, for the share panel. */
  protected readonly summaryText = computed(() => this.summary().map((v) => `${v.text} ${v.label}`).join(' · '));

  // The shopping list (CR-12): the last good answer's list. It stays while the latest answer fails, but as the "fix" line.
  protected readonly shopping = computed(() => this.result()?.shopping ?? null);
  protected readonly shoppingState = inject(ShoppingState);
  protected readonly settingsHeading = SETTINGS_HEADING;
  private readonly modelBox = viewChild<ElementRef<HTMLElement>>('model');
  /** The phone's estimate bar shows once the model has scrolled off the top, and not while a size input has focus (req 7). */
  protected readonly pastModel = signal(false);
  protected readonly typing = signal(false);

  constructor() {
    const title = inject(Title);
    // No route title: the router would set it again after this does.
    effect(() => {
      const page = this.page();
      if (page === 'missing') title.setTitle('Page not found · C1X');
      else title.setTitle(page && this.name() ? `${this.name()} · C1X` : 'C1X'); // plain while a new id loads
    });

    effect((onCleanup) => {
      const box = this.modelBox()?.nativeElement;
      if (!box) return;
      // A scroll listener, not an IntersectionObserver: with the model below the screen, a jump past it never
      // intersects, so the observer would not fire.
      const check = () => this.pastModel.set(box.getBoundingClientRect().bottom < 0);
      check();
      addEventListener('scroll', check, { passive: true });
      onCleanup(() => removeEventListener('scroll', check));
    });

    // ST-04 req 1-4: the address always holds the design on screen, defaults left out and unknown keys dropped. It
    // replaces the current history entry, so Back leaves the page rather than stepping through each change.
    effect(() => {
      const answer = this.answer();
      const detail = this.detail();
      if (!answer || !detail) return;
      const queryParams = this.queryParams();
      // Not the router: its scroll restoration would send the page to the top after every change.
      untracked(() =>
        this.location.replaceState(this.location.path().split('?')[0], new URLSearchParams(queryParams).toString()),
      );
    });

    // ST-03 req 1: wait for the last of a burst of changes, then ask the engine. switchMap drops an older call when a
    // newer one starts, and takeUntil drops it as soon as a newer change arrives, so a late answer never wins.
    // A new plan id starts afresh, with no cue or failure carried over from the last plan.
    this.planId$
      .pipe(
        tap(() => {
          this.updating.set(false);
          this.failed.set(false);
        }),
        switchMap((id) =>
          this.changes.pipe(
            debounceTime(SETTLE_MS),
            switchMap((values) =>
              this.api.configure(id, { inputs: values }).pipe(
                map((answer): Update => ({ state: 'answered', answer })),
                catchError(() => of<Update>({ state: 'failed' })),
                startWith<Update>({ state: 'updating' }),
                takeUntil(this.changes),
              ),
            ),
          ),
        ),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe((update) => {
        this.updating.set(update.state === 'updating');
        this.failed.set(update.state === 'failed'); // the settings keep the person's values (req 6)
        if (update.state === 'answered') this.answer.set(update.answer);
      });
  }

  /** The person changed a setting: its notice and error go, and the engine is asked again. */
  protected change(values: Values): void {
    const before = this.values();
    const changed = (key: string | null) => key !== null && before[key] !== values[key];
    this.notices.update((all) => all.filter((n) => !changed(n.inputKey)));
    this.errors.update((all) => all.filter((e) => !changed(e.inputKey)));
    this.values.set(values);
    this.failed.set(false);
    this.changes.next(values);
  }

  /** Focus moving into or out of the settings: a field with focus has the keyboard up, so the bar steps aside. */
  protected focusSettings(event: FocusEvent, entering: boolean): void {
    this.typing.set(entering && event.target instanceof HTMLElement && /^(INPUT|SELECT|TEXTAREA)$/.test(event.target.tagName));
  }

  /** "Try again": sends the current values once more. */
  protected retry(): void {
    this.failed.set(false);
    this.changes.next(this.values());
  }

  private load(id: string) {
    // ST-04 req 3: the address's query is the starting values, sent as is; the engine's notices explain any change.
    const query = this.route.snapshot.queryParamMap;
    const inputs = Object.fromEntries(query.keys.map((key) => [key, query.get(key)!]));
    return forkJoin({
      detail: this.api.get(id).pipe(catchError(() => of<PlanDetail | null>(null))),
      result: this.api.configure(id, query.keys.length ? { inputs } : {}).pipe(
        map((r): ConfigureResponse | null => (buildable(r) ? r : null)), // a first invalid answer is the empty state
        catchError(() => of(null)),
      ),
    });
  }
}

/** An answer with a model to show. */
function buildable(r: ConfigureResponse): boolean {
  return r.outcome === 'ok' && r.parts.length > 0;
}
