import { inject } from '@angular/core';
import { RedirectCommand, Router, type CanActivateFn, type Params } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { PlansApi } from '../api/plans-api';
import { PlansService } from './plans.service';
import { olderVersion } from '../pages/build/saved-progress';

/**
 * An emailed link (PA-D33): join the device and go to the plan or build it was sent for, with no page in between.
 * A link that opens nothing lets the route draw the 404.
 */
export const openEmailedLink: CanActivateFn = (route) => {
  const router = inject(Router);
  const plans = inject(PlansService);
  // `replaceUrl`: the token leaves the address and the history.
  const to = (path: string[], queryParams: Params = {}) =>
    new RedirectCommand(router.createUrlTree(path, { queryParams }), { replaceUrl: true });

  return inject(PlansApi).confirmUnlock(route.paramMap.get('token')!).pipe(
    switchMap(({ matched, planId, query, version }) => {
      if (matched === false) return of(true);
      if (!planId) return of(to(['/plans']));
      const page = plans.pagePath({ id: planId });
      if (query == null) return of(to([page]));
      const inputs = Object.fromEntries(new URLSearchParams(query));
      return plans.plans$.pipe(map((all) => {
        const older = olderVersion({ version: Number(version) }, all.find((plan) => plan.id === planId)?.version);
        return to([page, 'build'], { ...inputs, ...(older ? { version: older } : {}) });
      }));
    }),
    catchError(() => of(true)),
  );
};
