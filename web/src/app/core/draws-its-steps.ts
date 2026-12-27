import { inject } from '@angular/core';
import { Router, type CanMatchFn } from '@angular/router';
import { map, take } from 'rxjs';
import { PlansService } from './plans.service';

/**
 * Matches the pages in the ink look for a plan version whose steps describe their own pictures (PE-D40). Any other plan,
 * and a build saved on an older version, keeps the pages below it in the routes.
 */
export const drawsItsSteps: CanMatchFn = (_, [planId]) => drawn(planId.path);

/** The step player's old address: such a plan's player is on its build page. */
export const stepsOnBuildPage: CanMatchFn = (_, [planId]) => {
  const router = inject(Router);
  const queryParams = router.currentNavigation()?.extractedUrl.queryParams;
  return drawn(planId.path).pipe(map((yes) => !yes || router.createUrlTree(['/', planId.path, 'build'], { queryParams, fragment: 'steps' })));
};

function drawn(id: string) {
  const asked = Number(inject(Router).currentNavigation()?.extractedUrl.queryParamMap.get('version') ?? Infinity);
  return inject(PlansService).plans$.pipe(
    take(1),
    map((plans) => plans.some((p) => p.id === id && p.picturesFrom != null && asked >= p.picturesFrom)),
  );
}
