import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

// Matches the JSON HealthController returns: {"status":"ok"}.
// Later (M2) this hand-written type is replaced by the generated OpenAPI client.
export interface HealthResponse {
  status: string;
}

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  // Relative URL: in dev, proxy.conf.json forwards /api to the API; in production the
  // API serves this app, so it is the same origin. No CORS needed in either case.
  // Returns the Observable without subscribing; the caller decides when to run it.
  getHealth(): Observable<HealthResponse> {
    return this.http.get<HealthResponse>('/api/v1/health');
  }
}
