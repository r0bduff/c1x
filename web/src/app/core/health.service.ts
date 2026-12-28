import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { filter, take } from 'rxjs';
import type { Health } from '../api/models';

/**
 * What GET /api/v1/health returns (EP-Release-Pipeline/ST-01), from the API's description. Every
 * field but `status` is optional here so an older API, or a bad response, simply shows nothing.
 */
export type HealthResponse = Partial<Health> & Pick<Health, 'status'>;

/** What the banner and the footer show (ST-04): a UAT/Development banner, or the production version. */
export type BuildDisplay =
  | { kind: 'banner'; text: string; builtAt: string }
  | { kind: 'version'; text: string }
  | { kind: 'none' };

/**
 * Calls GET /api/v1/health once per page load and keeps the result for the session
 * (EP-Release-Pipeline/ST-04 Req 1). A failure leaves `build` as `none`: the page never waits
 * for this call and never shows an error for it.
 */
@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);
  private readonly health = signal<HealthResponse | null>(null);
  private requested = false;
  private readonly answered = signal(false);

  /**
   * True on the live site, and until health has answered or if it fails, so production never flashes what only UAT shows
   * (EP-Site-Shell/CR-13, SS-D26). What only UAT shows reads `showDrafts`.
   */
  readonly isProduction = computed(() => {
    const environment = text(this.health()?.environment).toLowerCase();
    return environment === '' || environment === 'production';
  });
  readonly showDrafts = computed(() => !this.isProduction());

  /** Resolves once health has answered or failed, so a route guard can wait for the environment. */
  readonly settled = toObservable(this.answered).pipe(filter(Boolean), take(1));

  /** What to show for the running build; `none` until (and unless) health answers with a version. */
  readonly build = computed(() => toBuildDisplay(this.health()));

  /**
   * Starts the one health call. Safe to call more than once; only the first call does anything.
   * Relative URL: in dev, proxy.conf.json forwards /api to the API; in production the API
   * serves this app, so it is the same origin.
   */
  load(): void {
    if (this.requested) return;
    this.requested = true;
    this.http.get<HealthResponse>('/api/v1/health').subscribe({
      next: (response) => {
        this.health.set(response);
        this.answered.set(true);
      },
      error: () => {
        this.health.set(null); // no banner, no version, no message (ST-04 Req 4)
        this.answered.set(true);
      },
    });
  }
}

/** Decides banner vs footer version vs nothing from a health response. Exported for tests. */
export function toBuildDisplay(health: HealthResponse | null): BuildDisplay {
  const version = text(health?.version);
  const environment = text(health?.environment);
  if (!version || !environment) return { kind: 'none' };

  // ASP.NET environment names are case-insensitive, so "production" is production too.
  if (environment.toLowerCase() === 'production') return { kind: 'version', text: `v${version}` };

  const parts = [environment, version, text(health?.commit)].filter((p) => p !== '');
  return { kind: 'banner', text: parts.join(' · '), builtAt: text(health?.builtAt) };
}

function text(value: unknown): string {
  return typeof value === 'string' ? value.trim() : '';
}
