import { HttpClient, HttpErrorResponse, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, throwError } from 'rxjs';
import type { SupportReply, SupportRequest } from './models';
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

  checkout(id: string, query: string): Observable<OkBody<'/api/v1/plans/{id}/checkout', 'post'>> {
    const url = planUrl(id);
    return url
      ? this.http.post<OkBody<'/api/v1/plans/{id}/checkout', 'post'>>(`${url}/checkout`, { query })
      : notAPlan(id);
  }

  claim(sessionId: string): Observable<HttpResponse<OkBody<'/api/v1/purchases/claim', 'post'>>> {
    return this.http.post<OkBody<'/api/v1/purchases/claim', 'post'>>(
      '/api/v1/purchases/claim', { sessionId }, { observe: 'response' },
    );
  }

  me(): Observable<OkBody<'/api/v1/me', 'get'>> {
    return this.http.get<OkBody<'/api/v1/me', 'get'>>('/api/v1/me');
  }

  saveBuild(request: paths['/api/v1/builds']['post']['requestBody']['content']['application/json']) {
    return this.http.post<OkBody<'/api/v1/builds', 'post'>>('/api/v1/builds', request);
  }

  /** Moves a build to another size; `startOver` clears its steps and shopping ticks (DF-010). */
  changeBuild(id: string, request: paths['/api/v1/builds/{id}']['put']['requestBody']['content']['application/json']) {
    return this.http.put<void>(`/api/v1/builds/${encodeURIComponent(id)}`, request);
  }

  saveProgress(id: string, progress: paths['/api/v1/builds/{id}/progress']['put']['requestBody']['content']['application/json']) {
    return this.http.put<void>(`/api/v1/builds/${encodeURIComponent(id)}/progress`, progress);
  }

  checkUnlock(token: string): Observable<OkBody<'/api/v1/unlock/check', 'post'>> {
    return this.http.post<OkBody<'/api/v1/unlock/check', 'post'>>('/api/v1/unlock/check', { token });
  }

  confirmUnlock(token: string, email: string): Observable<OkBody<'/api/v1/unlock/confirm', 'post'>> {
    return this.http.post<OkBody<'/api/v1/unlock/confirm', 'post'>>('/api/v1/unlock/confirm', { token, email });
  }

  plansBack(email: string): Observable<string> {
    return this.http.post('/api/v1/plans-back', { email }, { responseType: 'text' });
  }

  supportConfig(): Observable<OkBody<'/api/v1/support/config', 'get'>> {
    return this.http.get<OkBody<'/api/v1/support/config', 'get'>>('/api/v1/support/config');
  }

  sendSupport(request: SupportRequest): Observable<SupportReply> {
    return this.http.post<SupportReply>('/api/v1/support', request);
  }

  /** The plans this device can show us a build of (EP-Site-Shell/ST-16). */
  shareYourBuild(): Observable<OkBody<'/api/v1/share-your-build', 'get'>> {
    return this.http.get<OkBody<'/api/v1/share-your-build', 'get'>>('/api/v1/share-your-build');
  }

  /** The multipart form (ST-16 Req 4). The browser sets the content type and its boundary. */
  sendBuild(form: FormData): Observable<SupportReply> {
    return this.http.post<SupportReply>('/api/v1/share-your-build', form);
  }

  /** A library tool's model: the file a `tool` part names (EP-Plan-Engine CR-38). */
  tool(id: string): Observable<OkBody<'/api/v1/tools/{id}', 'get'>> {
    return this.http.get<OkBody<'/api/v1/tools/{id}', 'get'>>(`/api/v1/tools/${encodeURIComponent(id)}`);
  }

  /** One plan: its identity, inputs, catalog options and showcase builds; the newest version unless one is asked for. */
  get(id: string, version?: number): Observable<OkBody<'/api/v1/plans/{id}', 'get'>> {
    const url = planUrl(id);
    return url ? this.http.get<OkBody<'/api/v1/plans/{id}', 'get'>>(url, version ? { params: { version } } : {}) : notAPlan(id);
  }

  /**
   * The build as a PDF (EP-Builds-and-Guide/ST-08). A failed call's `error` is a Blob too; a 403 one holds the code
   * `PDF_NEEDS_EMAIL`.
   */
  pdf(id: string, request: paths['/api/v1/plans/{id}/pdf']['post']['requestBody']['content']['application/json'] = {}): Observable<Blob> {
    const url = planUrl(id);
    return url ? this.http.post(`${url}/pdf`, request, { responseType: 'blob' }) : notAPlan(id);
  }

  /** Emails the PDF of this size with a link to the build (EP-Builds-and-Guide/ST-12). An owned plan takes no email. */
  emailPdf(id: string, request: paths['/api/v1/plans/{id}/pdf/email']['post']['requestBody']['content']['application/json']) {
    const url = planUrl(id);
    return url
      ? this.http.post<paths['/api/v1/plans/{id}/pdf/email']['post']['responses'][202]['content']['application/json']>(`${url}/pdf/email`, request)
      : notAPlan(id);
  }

  /**
   * Generates the model; with no request, the plan's default build. Bad input values are not an
   * HTTP error: the answer's `outcome` is `invalid` and `validation` says why.
   */
  configure(
    id: string,
    request: paths['/api/v1/plans/{id}/configure']['post']['requestBody']['content']['application/json'] = {},
  ): Observable<OkBody<'/api/v1/plans/{id}/configure', 'post'>> {
    const url = planUrl(id);
    return url
      ? this.http.post<OkBody<'/api/v1/plans/{id}/configure', 'post'>>(`${url}/configure`, request)
      : notAPlan(id);
  }
}

/**
 * The plan's URL, or null when the id would leave /api/v1/plans/{id}. `encodeURIComponent` keeps
 * `/`, `?` and `#` inside the segment, but the URL parser still rewrites an empty id, `.` or `..`
 * (`/api/v1/plans/..` becomes `/api/v1/`). No plan id can be one of those.
 */
function planUrl(id: string): string | null {
  return id === '' || id === '.' || id === '..' ? null : `/api/v1/plans/${encodeURIComponent(id)}`;
}

/** Fails like an unknown plan, without sending anything. */
function notAPlan(id: string): Observable<never> {
  return throwError(
    () =>
      new HttpErrorResponse({ status: 404, statusText: 'Not Found', url: `/api/v1/plans/${id}` }),
  );
}
