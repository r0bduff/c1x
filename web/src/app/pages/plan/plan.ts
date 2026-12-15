import { Component, computed, effect, inject, linkedSignal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, forkJoin, map, of, startWith, switchMap } from 'rxjs';
import type { ConfigureResponse, PlanDetail } from '../../api/models';
import { PlansApi } from '../../api/plans-api';
import { PlansService } from '../../core/plans.service';
import { PlanFigures } from '../../drawing/plan-figures';
import { PlanSettings } from '../../settings/plan-settings';
import { PartsViewer } from '../../viewer/parts-viewer';
import { NotFound } from '../not-found/not-found';

/**
 * The page every live plan uses (EP-Plan-Page/ST-01, PP-D2): the address's one word is the plan's id, and
 * everything on the page comes from the plan's own description and its default build. It names no plan, so a
 * new plan gets a working page without a front-end change. An id that isn't a live plan shows the site's 404.
 * Its drawings come from the plan's declared views (EP-Drawings/ST-03) and its settings from its inputs (ST-02).
 * Checks and the shopping list arrive in later stories, each in its place in the layout (plan.css).
 */
@Component({
  selector: 'app-plan',
  imports: [RouterLink, PartsViewer, PlanFigures, PlanSettings, NotFound],
  templateUrl: './plan.html',
  styleUrl: './plan.css',
})
export class PlanPage {
  private readonly api = inject(PlansApi);
  private readonly plans = inject(PlansService);

  /** Undefined while loading; 'missing' when the id isn't a live plan; else what loaded (null where a call failed). */
  protected readonly page = toSignal(
    inject(ActivatedRoute).paramMap.pipe(
      map((params) => params.get('planId')!),
      switchMap((id) =>
        this.plans.plans$.pipe(
          switchMap((list) => (list.some((p) => p.id === id && p.status === 'live') ? this.load(id) : of('missing' as const))),
          startWith(undefined), // a new id never shows the last plan while it loads
        ),
      ),
    ),
  );
  /** The default build when it is one to show (MV-D5: a failed or invalid answer is no model at all). */
  protected readonly result = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? page.result : null;
  });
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
   * The page's one set of current settings (ST-02 req 6): input key → text, as the engine answered them. The settings
   * write it; ST-03 sends it and puts the engine's next answer back; ST-04 keeps it in the address.
   */
  protected readonly values = linkedSignal<Record<string, string>>(() => this.result()?.inputs ?? {});
  /** The views the plan declares, in its order; none when its description didn't load. */
  protected readonly views = computed(() => {
    const page = this.page();
    return page && page !== 'missing' ? (page.detail?.views ?? []) : [];
  });
  /** Save design is a wireframe (ST-07, PP-D6): pressing it only shows a note. */
  protected readonly saveNote = signal(false);
  /** The API's single summary values as one line. */
  protected readonly summary = computed(() =>
    (this.result()?.summary ?? [])
      .filter((v) => v.kind === 'single')
      .map((v) => `${v.text} ${v.label}`)
      .join(' · '),
  );

  constructor() {
    const title = inject(Title);
    // No route title: the router would set it again after this does.
    effect(() => {
      const page = this.page();
      if (page === 'missing') title.setTitle('Page not found · C1X');
      else title.setTitle(page && this.name() ? `${this.name()} · C1X` : 'C1X'); // plain while a new id loads
    });
  }

  private load(id: string) {
    return forkJoin({
      detail: this.api.get(id).pipe(catchError(() => of<PlanDetail | null>(null))),
      result: this.api.configure(id).pipe(
        map((r): ConfigureResponse | null => (r.outcome === 'ok' && r.parts.length ? r : null)),
        catchError(() => of(null)),
      ),
    });
  }
}
