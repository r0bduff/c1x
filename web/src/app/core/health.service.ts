import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

// TODO(Robert): make this match the JSON your HealthController returns.
// Later (M2) this hand-written type is replaced by the generated OpenAPI client.
export interface HealthResponse {
  status: string;
}

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  // TODO(Robert): GET /api/v1/health and return the response as an Observable.
  //  - Use a relative URL ('/api/v1/health'), not http://localhost:5142.
  //    In dev, proxy.conf.json forwards /api to the API; in production the API serves
  //    this app, so it is the same origin. No CORS needed in either case.
  //  - Don't subscribe here; return the Observable and let the caller subscribe.
  getHealth(): Observable<HealthResponse> {
    throw new Error('Not implemented');
  }
}
