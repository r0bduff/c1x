import { Injectable, inject } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { Observable, catchError, map, of, shareReplay, startWith, switchMap } from 'rxjs';
import { PlansApi } from '../api/plans-api';
import type { ConfigureResponse, PlanSummary } from '../api/models';
import { DeviceKey } from './device-key';

/**
 * The one list of plans the site shows (EP-Site-Shell/ST-03): the header and the Plans menu read it,
 * and later pages extend this service rather than write another. Nothing here names a plan.
 */
@Injectable({ providedIn: 'root' })
export class PlansService {
  private readonly api = inject(PlansApi);
  private readonly device = inject(DeviceKey);
  private readonly builds = new Map<string, Observable<ConfigureResponse | null>>();

  /**
   * The plans in the API's order. The call goes out when the first reader subscribes, once per page
   * load; every later reader gets the same answer. A failed call is an empty list, never an error.
   */
  readonly plans$ = this.api.list().pipe(
    catchError(() => of<PlanSummary[]>([])),
    shareReplay(1),
  );

  /** "Show us your build" is offered only while a paid plan is listed (SS-D24): a code needs something to spend it on. */
  readonly offer$ = this.plans$.pipe(map((list) => list.some((p) => p.access === 'paid')));

  /** Paid cards share one lookup. Storing a key after a purchase refreshes the list. */
  readonly ownedPlanIds$ = toObservable(this.device.stored).pipe(
    switchMap(() => this.device.read() ? this.api.me().pipe(
      map(({ plans }) => plans.map(({ planId }) => planId)),
      catchError(() => of<string[]>([])),
      startWith([] as string[]),
    ) : of<string[]>([])),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  /**
   * A plan's default build (a configure call with no inputs), asked for once per page load and kept by
   * plan id (EP-Home-and-About/ST-01). A failed call is null, never an error.
   */
  defaultBuild(id: string): Observable<ConfigureResponse | null> {
    return this.buildWith(id, {});
  }

  /**
   * A plan's build with these inputs (the rest at their defaults), asked for once per page load for each distinct
   * set and kept (EP-Home-and-About/ST-04). A caller that stops listening doesn't cancel the call, so a value asked
   * for twice is never asked of the engine twice. A failed call is null, never an error; a failed build with inputs
   * is forgotten, so asking for that value again tries again (the default build keeps its one ask, ST-06.AC5).
   * `version` is for a saved build on an older one (CR-13).
   */
  buildWith(id: string, inputs: Record<string, string>, version?: number): Observable<ConfigureResponse | null> {
    const some = Object.keys(inputs).length > 0;
    const plan = version ? `${id}@${version}` : id;
    const key = some ? `${plan} ${JSON.stringify(inputs)}` : plan;
    let build = this.builds.get(key);
    if (!build) {
      build = this.api.configure(id, { ...(some ? { inputs } : {}), ...(version ? { version } : {}) }).pipe(
        catchError(() => {
          if (some) this.builds.delete(key);
          return of(null);
        }),
        shareReplay(1),
      );
      this.builds.set(key, build);
    }
    return build;
  }

  /** A saved build's size line, as the plan page words it; empty when it couldn't be worked out. */
  sizeLine(id: string, inputs: Record<string, string>, version?: number): Observable<string> {
    return this.buildWith(id, inputs, version).pipe(
      map((answer) => (answer?.summary ?? [])
        .filter((value) => value.kind === 'single')
        .map((value) => `${value.text} ${value.label}`)
        .join(' · ')),
    );
  }

  /** Where a plan's page lives. The only place that decides it. */
  pagePath(plan: Pick<PlanSummary, 'id'>): string {
    return `/${plan.id}`;
  }
}
