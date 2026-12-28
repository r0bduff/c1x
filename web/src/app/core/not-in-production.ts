import { inject } from '@angular/core';
import { CanMatchFn } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { HealthService } from './health.service';

/**
 * On a route that only UAT and local builds may open. In production it doesn't match, so the address falls through to
 * the 404 page. It waits for health, so a deep link in UAT isn't turned away while the environment is still unknown.
 */
export const notInProduction: CanMatchFn = async () => {
  const health = inject(HealthService);
  health.load();
  await firstValueFrom(health.settled);
  return health.showDrafts();
};
