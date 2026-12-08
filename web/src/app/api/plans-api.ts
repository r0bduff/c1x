import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import type { paths } from './schema';

/** The 200 body the API description gives for a path and method. */
type OkBody<Path extends keyof paths, Method extends 'get' | 'post'> = paths[Path][Method] extends {
  responses: { 200: { content: { 'application/json': infer Body } } };
}
  ? Body
  : never;

/**
 * The plan endpoints, typed from the API's own description (EP-Model-Viewer/ST-01). Nothing here
 * names a plan. URLs are relative, so they work on the live site, in UAT and through the dev
 * server's proxy (proxy.conf.json). A failed call errors the Observable with an HttpErrorResponse.
 */
@Injectable({ providedIn: 'root' })
export class PlansApi {
  private readonly http = inject(HttpClient);

  /** The latest version of every plan. */
  list(): Observable<OkBody<'/api/v1/plans', 'get'>> {
    return this.http.get<OkBody<'/api/v1/plans', 'get'>>('/api/v1/plans');
  }

  /** One plan: its identity, inputs, catalog options and showcase builds. */
  get(id: string): Observable<OkBody<'/api/v1/plans/{id}', 'get'>> {
    return this.http.get<OkBody<'/api/v1/plans/{id}', 'get'>>(planUrl(id));
  }

  /**
   * Generates the model; with no request, the plan's default build. Bad input values are not an
   * HTTP error: the answer's `outcome` is `invalid` and `validation` says why.
   */
  configure(
    id: string,
    request: paths['/api/v1/plans/{id}/configure']['post']['requestBody']['content']['application/json'] = {},
  ): Observable<OkBody<'/api/v1/plans/{id}/configure', 'post'>> {
    return this.http.post<OkBody<'/api/v1/plans/{id}/configure', 'post'>>(
      `${planUrl(id)}/configure`,
      request,
    );
  }
}

function planUrl(id: string): string {
  return `/api/v1/plans/${encodeURIComponent(id)}`;
}
