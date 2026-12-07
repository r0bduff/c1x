import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';

/**
 * The JSON HealthController returns (EP-Release-Pipeline/ST-01): the app is up, and which build
 * it is. Every field but `status` is optional here so an older API, or a bad response, simply
 * shows nothing. Later this hand-written type is replaced by the generated OpenAPI client.
 */
export interface HealthResponse {
  status: string;
  version?: string;
  commit?: string;
  builtAt?: string;
  environment?: string;
}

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
      next: (response) => this.health.set(response),
      error: () => this.health.set(null), // no banner, no version, no message (ST-04 Req 4)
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
