import { HttpInterceptorFn, HttpResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { tap } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class DeviceKey {
  private current: string | null = null;
  private memoryOnly = false;
  private readonly storedRevision = signal(0);
  readonly stored = this.storedRevision.asReadonly();

  read(): string | null {
    if (this.memoryOnly) return this.current;
    try {
      this.current = localStorage.getItem('c1x-device');
    } catch {
      // Some browsers block storage. Keep the key in memory for this visit.
    }
    return this.current;
  }

  store(key: string): void {
    this.current = key;
    try {
      localStorage.setItem('c1x-device', key);
      this.memoryOnly = false;
    } catch {
      this.memoryOnly = true;
    }
    this.storedRevision.update((revision) => revision + 1);
  }
}

export const deviceKeyInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/v1/')) return next(request);

  const device = inject(DeviceKey);
  const key = device.read();
  return next(key ? request.clone({ setHeaders: { 'X-Device-Key': key } }) : request).pipe(
    tap((event) => {
      if (event instanceof HttpResponse) {
        const body: unknown = event.body;
        if (body && typeof body === 'object' && 'deviceKey' in body &&
            typeof body.deviceKey === 'string' && body.deviceKey) {
          device.store(body.deviceKey);
        }
      }
    }),
  );
};