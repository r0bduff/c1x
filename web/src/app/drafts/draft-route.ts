import { inject } from '@angular/core';
import { CanMatchFn } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { HealthService } from '../core/health.service';

/**
 * Put on a draft page's route (EP-Site-Shell/CR-13, SS-D18). Outside production the route matches; in production
 * it doesn't, so the address falls through to the 404 page. It waits for health, so a deep link to a draft page
 * opened in UAT isn't turned away while the environment is still unknown.
 */
export const draftRoute: CanMatchFn = async () => {
  const health = inject(HealthService);
  health.load();
  await firstValueFrom(health.settled);
  return health.showDrafts();
};
