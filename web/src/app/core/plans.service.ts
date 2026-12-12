import { Injectable, inject } from '@angular/core';
import { catchError, of, shareReplay } from 'rxjs';
import { PlansApi } from '../api/plans-api';
import type { PlanSummary } from '../api/models';

/**
 * The one list of plans the site shows (EP-Site-Shell/ST-03): the header, the Plans menu and the
 * footer all read it, and later pages extend this service rather than write another. Nothing here
 * names a plan.
 */
@Injectable({ providedIn: 'root' })
export class PlansService {
  /**
   * The plans in the API's order. The call goes out when the first reader subscribes, once per page
   * load; every later reader gets the same answer. A failed call is an empty list, never an error.
   */
  readonly plans$ = inject(PlansApi)
    .list()
    .pipe(
      catchError(() => of<PlanSummary[]>([])),
      shareReplay(1),
    );

  /** Where a plan's page lives. The only place that decides it. */
  pagePath(plan: Pick<PlanSummary, 'id'>): string {
    return `/${plan.id}`;
  }
}
