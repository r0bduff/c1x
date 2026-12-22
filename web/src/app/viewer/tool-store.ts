/*
 * The library tools' files (EP-Model-Viewer/CR-19 requirement 1): fetched the first time a part names one, then kept
 * for the visit and shared by every viewer. No three.js here, so asking for a file downloads nothing else.
 */
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import type { ToolFile } from '../api/models';
import { PlansApi } from '../api/plans-api';

@Injectable({ providedIn: 'root' })
export class ToolStore {
  private readonly api = inject(PlansApi);
  private readonly files = new Map<string, ToolFile>();
  private readonly loading = new Map<string, Promise<void>>();

  get(id: string): ToolFile | undefined {
    return this.files.get(id);
  }

  /** Resolves when the request is over, whichever way. A failure is not kept, so a later build asks again. */
  load(id: string): Promise<void> {
    if (this.files.has(id)) return Promise.resolve();
    let request = this.loading.get(id);
    if (!request) {
      request = firstValueFrom(this.api.tool(id))
        // The part stays its footprint box (requirement 2): nothing to tell the person.
        .then((file) => void this.files.set(id, file), () => undefined)
        .finally(() => this.loading.delete(id));
      this.loading.set(id, request);
    }
    return request;
  }
}
